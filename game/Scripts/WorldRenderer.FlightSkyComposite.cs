using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Game;

// Una textura reutilizable de baja resolución para evitar tres capas de
// mezcla a resolución de pantalla. No hay lectura de GPU ni cambio físico.
public partial class WorldRenderer
{
    private const int CompositeWidth = 448;
    private const int CompositeHeight = 224;
    private readonly byte[] _skyCompositePixels = new byte[CompositeWidth * CompositeHeight * 4];
    private readonly Color[] _skyCompositeTintFar = new Color[CompositeWidth];
    private readonly Color[] _skyCompositeTintNear = new Color[CompositeWidth];
    private ImageTexture? _skyComposite;
    private (FlightSkyState Sky, FlightCloudLayer Far, FlightCloudLayer Near)? _skyCompositeKey;

    private bool TryPaintComposedSky(CelestialBody body, Vec2d position, double altitude, Vector2 size, FlightSkyState sky)
    {
        if (FlightCloudsOff || FlightCloudsDisabledForTest || body.CodeName != "Earth") return false;
        var far = ResolveFlightCloudLayer(body, position, altitude, Sim.Time, sky, false);
        var near = ResolveFlightCloudLayer(body, position, altitude, Sim.Time, sky, true);
        bool showFar = far.Opacity > .001f && far.Top < 1;
        bool showNear = near.Opacity > .001f && near.Top < 1;
        if (!showFar && !showNear) return false;
        if (showFar && _flightCloudFar is null)
        {
            _flightCloudFar = CreateFlightCloudTexture(false);
            FlightCloudTexturesForTest++;
        }
        if (showNear && _flightCloudNear is null)
        {
            _flightCloudNear = CreateFlightCloudTexture(true);
            FlightCloudTexturesForTest++;
        }

        // Reutilizar exactamente un cuadro si no ha cambiado el estado de
        // simulación. Durante el vuelo se recompone con las posiciones reales.
        var key = (sky, far, near);
        if (_skyComposite is null || _skyCompositeKey != key)
        {
            FillSkyComposite(sky, far, near, showFar, showNear);
            using var image = Image.CreateFromData(CompositeWidth, CompositeHeight, false, Image.Format.Rgba8, _skyCompositePixels);
            if (_skyComposite is null) _skyComposite = ImageTexture.CreateFromImage(image);
            else _skyComposite.Update(image);
            _skyCompositeKey = key;
        }

        DrawTextureRect(_skyComposite, new Rect2(Vector2.Zero, size), false);
        FlightCloudDrawsForTest++;
        return true;
    }

    private void FillSkyComposite(FlightSkyState sky, FlightCloudLayer far, FlightCloudLayer near,
        bool showFar, bool showNear)
    {
        for (int x = 0; x < CompositeWidth; x++)
        {
            float u = (x + .5f) / CompositeWidth;
            if (showFar) _skyCompositeTintFar[x] = RibbonTint(u, sky, far, false);
            if (showNear) _skyCompositeTintNear[x] = RibbonTint(u, sky, near, true);
        }

        for (int y = 0; y < CompositeHeight; y++)
        {
            float v = (y + .5f) / CompositeHeight;
            float gy = v * SkyRows;
            int iy = Math.Min((int)gy, SkyRows - 1);
            float fy = gy - iy;
            for (int x = 0; x < CompositeWidth; x++)
            {
                float u = (x + .5f) / CompositeWidth;
                float gx = u * SkyColumns;
                int ix = Math.Min((int)gx, SkyColumns - 1);
                float fx = gx - ix;
                int a = iy * (SkyColumns + 1) + ix, b = a + SkyColumns + 1;
                // Interpolación de los dos triángulos del gradiente original.
                Color ca = _flightSkyGrid[a], cb = _flightSkyGrid[a+1];
                Color cc = _flightSkyGrid[b+1], cd = _flightSkyGrid[b];
                Color baseColor = fx >= fy
                    ? Weighted(ca, 1-fx, cb, fx-fy, cc, fy)
                    : Weighted(ca, 1-fy, cc, fx, cd, fy-fx);
                float alpha = baseColor.A;
                float r = baseColor.R * alpha, g = baseColor.G * alpha, bl = baseColor.B * alpha;
                if (showFar) BlendCloud(_flightCloudFar!, far, _skyCompositeTintFar[x], u, v, ref r, ref g, ref bl, ref alpha);
                if (showNear) BlendCloud(_flightCloudNear!, near, _skyCompositeTintNear[x], u, v, ref r, ref g, ref bl, ref alpha);
                int i = 4 * (y * CompositeWidth + x);
                float inv = alpha > 0 ? 1 / alpha : 0;
                _skyCompositePixels[i] = Byte(r * inv);
                _skyCompositePixels[i + 1] = Byte(g * inv);
                _skyCompositePixels[i + 2] = Byte(bl * inv);
                _skyCompositePixels[i + 3] = Byte(alpha);
            }
        }
    }

    private static Color Weighted(Color a, float wa, Color b, float wb, Color c, float wc)
        => new(a.R*wa+b.R*wb+c.R*wc, a.G*wa+b.G*wb+c.G*wc,
               a.B*wa+b.B*wb+c.B*wc, a.A*wa+b.A*wb+c.A*wc);

    private static Color RibbonTint(float u, FlightSkyState sky, FlightCloudLayer layer, bool near)
    {
        float seam = 1 - layer.Phase;
        if (u < seam)
            return CloudTint(0, sky, layer.Opacity, near).Lerp(CloudTint(seam, sky, layer.Opacity, near), u / seam);
        return CloudTint(seam, sky, layer.Opacity, near).Lerp(CloudTint(1, sky, layer.Opacity, near),
            (u - seam) / Math.Max(1 - seam, .000001f));
    }

    private static void BlendCloud(FlightCloudAtlas atlas, FlightCloudLayer layer, Color tint, float u, float v,
        ref float r, ref float g, ref float b, ref float a)
    {
        float q = (v - layer.Top) / layer.Height;
        if (q < 0 || q >= 1) return;
        float p = u + layer.Phase;
        p -= MathF.Floor(p);
        float px = Mathf.Clamp(p * FlightCloudWidth - .5f, 0, FlightCloudWidth - 1f);
        float py = Mathf.Clamp(q * FlightCloudHeight - .5f, 0, FlightCloudHeight - 1f);
        int x = (int)px, y = (int)py;
        int x2 = Math.Min(x + 1, FlightCloudWidth - 1), y2 = Math.Min(y + 1, FlightCloudHeight - 1);
        int i0 = 4 * (y * FlightCloudWidth + x), i1 = 4 * (y * FlightCloudWidth + x2);
        int i2 = 4 * (y2 * FlightCloudWidth + x), i3 = 4 * (y2 * FlightCloudWidth + x2);
        float dx = px - x, dy = py - y;
        var pixels = atlas.Pixels;
        float opacity = Sample(3) * tint.A;
        if (opacity <= 0) return;
        float light = Sample(0);
        r = r * (1 - opacity) + light * tint.R * opacity;
        g = g * (1 - opacity) + light * tint.G * opacity;
        b = b * (1 - opacity) + light * tint.B * opacity;
        a = a * (1 - opacity) + opacity;
        float Sample(int channel) => Mathf.Lerp(Mathf.Lerp(pixels[i0+channel], pixels[i1+channel], dx),
            Mathf.Lerp(pixels[i2+channel], pixels[i3+channel], dx), dy) / 255f;
    }

    private static byte Byte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0, 1) * 255);
}
