using System;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

// Sólo el tanque 2×4 ensamblado. El icono de catálogo, la huella y la
// geometría de edición permanecen en la ruta anterior. Pintura explícita y
// piezas desconectadas conservan sus propios avisos y colores.
public partial class Editor
{
    private bool _tankVolumeClassicForAudit;
    private bool _tankVolumePlainForAudit;
    private static readonly ImageTexture?[] MountedTankPlainTints = new ImageTexture?[16];
    private static readonly ImageTexture?[] MountedTankTints = new ImageTexture?[16];
    private const int MountedTankWidthPx = 192;
    private const int MountedTankHeightPx = 384;

    private void DrawMountedTankVolume(PartInstance part, Rect2 target)
    {
        int rotation = part.Rotation & 3;
        var contacts = TankAssemblyContacts(part);
        int index = rotation * 4 + contacts;
        var cache = _tankVolumePlainForAudit ? MountedTankPlainTints : MountedTankTints;
        var art = cache[index] ??= MakeMountedTankVolume(rotation, contacts, !_tankVolumePlainForAudit);
        DrawTextureRect(art, target, false);
    }

    private int TankAssemblyContacts(PartInstance part)
    {
        GridRect current = GridRect.Of(part);
        int rotation = part.Rotation & 3;
        bool vertical = (rotation & 1) == 0;
        bool a = false, b = false;
        foreach (var other in _vessel.Parts)
        {
            if (other == part || !other.Attached || _geometryPreview.IsDisconnected(other.Id)) continue;
            var rect = GridRect.Of(other);
            if (vertical)
            {
                if (Math.Min(rect.MaxX, current.MaxX) <= Math.Max(rect.MinX, current.MinX)) continue;
                a |= rect.MinY == current.MaxY;
                b |= rect.MaxY == current.MinY;
            }
            else
            {
                if (Math.Min(rect.MaxY, current.MaxY) <= Math.Max(rect.MinY, current.MinY)) continue;
                a |= rect.MaxX == current.MinX;
                b |= rect.MinX == current.MaxX;
            }
            if (a && b) break;
        }
        // El extremo superior del arte gira con la pieza, no con la luz.
        if (rotation >= 2) (a, b) = (b, a);
        return (a ? 1 : 0) | (b ? 2 : 0);
    }

    // Aros delgados y placa de inspección siguiendo la curva del cuerpo.
    // No cambian la silueta, las bocas ni los puntos de apoyo.
    private static void AddTankIdentification(float x, float v, float forward, ref Color material, ref float value)
    {
        float bow = (1f - forward) * .014f;
        float z = Mathf.Min(v + bow, 1f - v - bow);
        float ring = Band(z, .105f, .148f, .003f);
        float lip = Band(z, .109f, .117f, .002f);
        float underside = Band(z, .139f, .148f, .002f);
        material = material.Lerp(new Color(.56f, .60f, .54f), ring * .65f);
        value *= 1f + lip * .115f - underside * .16f;

        float p = v - bow;
        float face = Band(x, -.29f, .34f, .019f) * Band(p, .403f, .573f, .010f);
        float inset = Band(x, -.25f, .30f, .021f) * Band(p, .423f, .552f, .008f);
        material = material.Lerp(new Color(.72f, .74f, .68f), face * .38f);
        material = material.Lerp(new Color(.42f, .48f, .43f), inset * .78f);
        float index = Band(x, -.17f, .16f, .018f)
            * (Band(p, .457f, .476f, .004f) + Band(p, .497f, .515f, .004f));
        value *= 1f + index * .29f;

        static float Band(float x, float from, float to, float edge) =>
            Mathf.SmoothStep(from, from + edge, x) * (1f - Mathf.SmoothStep(to - edge, to, x));
    }

    private static ImageTexture MakeMountedTankVolume(int rotation, int contacts, bool details = true)
    {
        var pixels = new byte[MountedTankWidthPx * MountedTankHeightPx * 4];
        var lightXY = new Vector2(-.49f, -.34f).Rotated(rotation * Mathf.Pi * .5f);
        var key = new Vector3(lightXY.X, lightXY.Y, .80f).Normalized();
        var fill = new Vector3(-key.X * .60f, .16f, .80f).Normalized();
        for (int iy = 0; iy < MountedTankHeightPx; iy++)
        {
            float v = (iy + .5f) / MountedTankHeightPx;
            float edge = Mathf.Min(v, 1 - v);
            // Los collares estrechos se leen como unión. El cuerpo sigue siendo
            // un cilindro casi continuo, no una colección de paneles recortados.
            float radius = Mathf.Lerp(.846f, .973f, Mathf.SmoothStep(.011f, .073f, edge));
            float endMask = Mathf.SmoothStep(.003f, .011f, edge);
            float joint = 1 - Mathf.SmoothStep(.018f, .068f, edge);
            float nearTop = (contacts & 1) != 0 ? 1 - Mathf.SmoothStep(.012f, .116f, v) : 0;
            float nearBottom = (contacts & 2) != 0 ? Mathf.SmoothStep(.879f, .992f, v) : 0;
            for (int ix = 0; ix < MountedTankWidthPx; ix++)
            {
                float x = 2 * (ix + .5f) / MountedTankWidthPx - 1;
                float alpha = endMask * (1 - Mathf.SmoothStep(radius - .009f, radius + .006f, Mathf.Abs(x)));
                if (alpha <= 0) continue;
                float lateral = Mathf.Clamp(x / radius, -1, 1);
                float forward = Mathf.Sqrt(Mathf.Max(0, 1 - lateral * lateral));
                float shoulder = (v < .5f ? -1 : 1) * (1 - Mathf.SmoothStep(.018f, .088f, edge)) * .39f;
                var normal = new Vector3(lateral, shoulder, forward).Normalized();
                float irradiance = .37f + .56f * Mathf.Max(0, normal.Dot(key)) + .074f * Mathf.Max(0, normal.Dot(fill));
                // Sólo difusión amplia y oclusión de contacto. No hay brillo
                // cromado ni una línea blanca artificial marcando el borde.
                float ao = 1 - nearTop * .18f - nearBottom * .21f;
                float curved = (1 - forward) * .0070f;
                float join = 1 - Mathf.SmoothStep(.0004f, .0030f, Mathf.Abs(edge - (.058f + curved)));
                float weld = 1 - Mathf.SmoothStep(.0005f, .0022f, Mathf.Abs(v - (.72f + curved * 1.4f)));
                float panelGrain = Grain(ix, iy) * .010f;
                float value = irradiance * ao * (1 - joint * .107f - join * .117f) - weld * .026f + panelGrain;
                Color ceramic = new Color(.90f, .897f, .844f).Lerp(new Color(.79f, .81f, .79f), joint * .64f + (1 - forward) * .11f);
                if (details) AddTankIdentification(x, v, forward, ref ceramic, ref value);
                int p = (iy * MountedTankWidthPx + ix) * 4;
                pixels[p] = Channel(ceramic.R * value);
                pixels[p + 1] = Channel(ceramic.G * value);
                pixels[p + 2] = Channel(ceramic.B * value);
                pixels[p + 3] = Channel(alpha);
            }
        }
        using var image = Image.CreateFromData(MountedTankWidthPx, MountedTankHeightPx, false, Image.Format.Rgba8, pixels);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);

        static byte Channel(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0, 1) * 255);
        static float Grain(int x, int y)
        {
            uint state = unchecked((uint)(x * 374761393 + y * 668265263));
            state = unchecked((state ^ (state >> 13)) * 1274126177u);
            return ((state ^ (state >> 16)) & 255) / 255f - .5f;
        }
    }
}
