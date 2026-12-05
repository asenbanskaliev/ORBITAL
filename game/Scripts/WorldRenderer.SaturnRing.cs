using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const int SaturnPaintSlot = 6;
    private const float SaturnRingHalfWidth = 2.34f;
    private const float SaturnRingHalfHeight = 1.31f;
    private const float SaturnRingRoll = -.21f;
    private const float SaturnRingTilt = .40f;
    private const string SaturnRingPath = "res://Assets/PlanetMaps/Giants/Saturn/";
    private readonly record struct SaturnRingLayers(Texture2D Far, Texture2D Near, Texture2D Shadow);
    // Cajas alfa de los WebP sin modificar. La prueba nativa valida los
    // texeles decodificados y comprueba dos filtros, cámara normal y zoom.
    private readonly record struct SaturnSpriteSupport(Vector2I Raster, Rect2I OpaqueBounds);
    private static readonly SaturnSpriteSupport FarSupport = new(new(960, 538), new(21, 65, 920, 304));
    private static readonly SaturnSpriteSupport NearSupport = new(new(960, 538), new(19, 169, 920, 304));
    private static readonly SaturnSpriteSupport ShadowSupport = new(new(560, 560), new(2, 302, 227, 198));
    private const int SaturnSpriteFilterPad = 2;
    private SaturnRingLayers? _saturnRingLayers;
    private bool _saturnSpriteCropInThisDraw, _saturnRingExpectedRaster;
    internal bool SaturnRingForceFullSpriteForTest { get; set; }
    internal int SaturnRingSpriteCrops { get; private set; }
    private bool _saturnRingTried;
    internal bool SaturnRingEnabled { get; set; }
        = System.Environment.GetEnvironmentVariable("ORS_DIAG_SATURN_RING_OFF") != "1";
    internal bool SaturnRingForceUnavailableForTest { get; set; }
    internal bool SaturnRingShadowEnabled { get; set; } = true;
    internal int SaturnRingLoadAttempts { get; private set; }

    private SaturnRingLayers? GetSaturnRingLayers(CelestialBody body, Vector2 center, float radius, Vector2 size)
    {
        if (body.CodeName != "Saturn" || !SaturnRingEnabled || SaturnRingForceUnavailableForTest
            || !MapPlanetVolumeEnabled || MapPlanetVolumeForceUnavailableForTest || _mapPlanetLegacyLook
            || !center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || _mapPlanetTextures[SaturnPaintSlot] is null
            || center.X + radius * SaturnRingHalfWidth < 0 || center.X - radius * SaturnRingHalfWidth > size.X
            || center.Y + radius * SaturnRingHalfHeight < 0 || center.Y - radius * SaturnRingHalfHeight > size.Y)
            return null;

        var ring = Features.RingFor(body.CodeName);
        if (ring is null || System.Math.Abs(ring.InnerRadius / body.Radius - 1.2) > 1e-6
            || System.Math.Abs(ring.OuterRadius / body.Radius - 2.3) > 1e-6)
            return null;

        if (!_saturnRingTried)
        {
            _saturnRingTried = true;
            SaturnRingLoadAttempts++;
            var far = ResourceLoader.Load<Texture2D>(SaturnRingPath + "anillo-lejano.webp");
            var near = ResourceLoader.Load<Texture2D>(SaturnRingPath + "anillo-cercano.webp");
            var shadow = ResourceLoader.Load<Texture2D>(SaturnRingPath + "sombra-en-disco.webp");
            if (far is not null && near is not null && shadow is not null)
            {
                _saturnRingLayers = new(far, near, shadow);
                _saturnRingExpectedRaster = far.GetSize() == (Vector2)FarSupport.Raster
                    && near.GetSize() == (Vector2)NearSupport.Raster && shadow.GetSize() == (Vector2)ShadowSupport.Raster;
            }
        }
        _saturnSpriteCropInThisDraw = _saturnRingExpectedRaster
            && !SaturnRingForceFullSpriteForTest && SaturnRingSimpleFilter();
        return _saturnRingLayers;
    }

    private void DrawSaturnRingFar(SaturnRingLayers? layers, Vector2 center, float radius)
    {
        if (layers is not { } l) return;
        var extent = new Vector2(SaturnRingHalfWidth, SaturnRingHalfHeight) * radius;
        DrawSaturnRingSprite(l.Far, new Rect2(center - extent, extent * 2f), FarSupport);
    }

    private void DrawSaturnRingNear(SaturnRingLayers? layers, Vector2 center, float radius)
    {
        if (layers is not { } l) return;
        var disc = Vector2.One * radius;
        var extent = new Vector2(SaturnRingHalfWidth, SaturnRingHalfHeight) * radius;
        if (SaturnRingShadowEnabled)
            DrawSaturnRingSprite(l.Shadow, new Rect2(center - disc, disc * 2f), ShadowSupport);
        DrawSaturnRingSprite(l.Near, new Rect2(center - extent, extent * 2f), NearSupport);
    }

    private bool SaturnRingSimpleFilter()
    {
        // Un filtro con mipmaps puede leer texeles fuera de dos muestras
        // vecinas. En ese caso conservar el dibujo completo del original.
        for (CanvasItem? node = this; node is not null; node = node.GetParent() as CanvasItem)
        {
            if (node.TextureFilter == TextureFilterEnum.ParentNode) continue;
            return node.TextureFilter is TextureFilterEnum.Nearest or TextureFilterEnum.Linear;
        }
        return GetViewport().CanvasItemDefaultTextureFilter is
            Viewport.DefaultCanvasItemTextureFilter.Nearest or Viewport.DefaultCanvasItemTextureFilter.Linear;
    }

    private void DrawSaturnRingSprite(Texture2D texture, Rect2 full, SaturnSpriteSupport support)
    {
        if (!_saturnSpriteCropInThisDraw)
        {
            DrawTextureRect(texture, full, false);
            return;
        }
        var src = support.OpaqueBounds.Grow(SaturnSpriteFilterPad)
            .Intersection(new Rect2I(Vector2I.Zero, support.Raster));
        Vector2 scale = full.Size / (Vector2)support.Raster;
        var target = new Rect2(full.Position + scale * (Vector2)src.Position, scale * (Vector2)src.Size);
        // Conservar la textura original: no reconstruir muestras ni clampear
        // el filtro al borde artificial del recorte.
        DrawTextureRectRegion(texture, target, (Rect2)src, null, false, false);
        SaturnRingSpriteCrops++;
    }

    internal bool SaturnRingCropSourceBoundsMatchForTest()
    {
        if (_saturnRingLayers is not { } layers) return false;
        return Match(layers.Far, FarSupport) && Match(layers.Near, NearSupport) && Match(layers.Shadow, ShadowSupport);

        static bool Match(Texture2D texture, SaturnSpriteSupport support)
        {
            using var sprite = texture.GetImage();
            if (sprite is null || sprite.IsEmpty() || sprite.GetSize() != support.Raster) return false;
            if (sprite.IsCompressed() && sprite.Decompress() != Error.Ok) return false;
            return sprite.GetUsedRect() == support.OpaqueBounds;
        }
    }

    // Test de geometría independiente de los píxeles de los tres WebP.
    // La holgura se expresa en radios y cubre el filtrado lineal de borde.
    internal static (double Radius, double Depth, double ShadowRadius, double ShadowRay, double Day) SaturnRingProjection(Vector2 screen)
    {
        double cr = System.Math.Cos(SaturnRingRoll), sr = System.Math.Sin(SaturnRingRoll);
        double ct = System.Math.Cos(SaturnRingTilt), st = System.Math.Sin(SaturnRingTilt);
        double x = screen.X, y = -screen.Y;
        double u = cr * x + sr * y, v = (-sr * x + cr * y) / st;
        double radius = System.Math.Sqrt(u * u + v * v);
        double depth = -v * ct;

        var sun = new Vector3(-.56f, .63f, .60f).Normalized();
        var axis = new Vector3((float)(-ct * sr), (float)(ct * cr), (float)st);
        double z = System.Math.Sqrt(System.Math.Max(0, 1 - (x * x + y * y)));
        var p = new Vector3((float)x, (float)y, (float)z);
        double ray = -p.Dot(axis) / sun.Dot(axis);
        return (radius, depth, (p + sun * (float)ray).Length(), ray, p.Dot(sun));
    }
}
