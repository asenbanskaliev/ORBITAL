using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

// Sólo los perfiles de tanque ensamblado habilitados explícitamente. El icono de catálogo, la huella y la
// geometría de edición permanecen en la ruta anterior. Pintura explícita y
// piezas desconectadas conservan sus propios avisos y colores.
public partial class Editor
{
    private bool _tankVolumeClassicForAudit;
    private bool _tankVolumeNoReliefForAudit;
    private const int MountedTankCacheLimit = 12;
    private static readonly Dictionary<MountedTankKey, ImageTexture>?[] MountedTankTints = new Dictionary<MountedTankKey, ImageTexture>?[4];
    private readonly record struct MountedTankKey(int Rotation, uint Upper, uint Lower, bool Relief);
    private int _tankVolumeTextureBuilds;
    private const int MinimumPartsForTankFaceIndex = 12;
    private readonly Dictionary<TankFace, List<PartInstance>> _tankFaces = new();
    private readonly Stack<List<PartInstance>> _tankFaceLists = new();
    private bool _tankFacesReady;
    private bool _forceTankFaceIndexForAudit;
    private readonly record struct TankFace(int AxisSide, double Coordinate);

    // Se llama después de comprobar la geometría y antes de dibujar cada nave.
    // No depende del tiempo, del ID del plano ni de si cambió desde el último cuadro.
    private void ResetTankFaceIndex()
    {
        foreach (var list in _tankFaces.Values)
        {
            list.Clear();
            _tankFaceLists.Push(list);
        }
        _tankFaces.Clear();
        _tankFacesReady = false;
    }

    private void BuildTankFaceIndex()
    {
        foreach (var part in _vessel.Parts)
        {
            if (!part.Attached || _geometryPreview.IsDisconnected(part.Id)) continue;
            var bounds = GridRect.Of(part);
            Add(new TankFace(0, bounds.MinY), part);
            Add(new TankFace(1, bounds.MaxY), part);
            Add(new TankFace(2, bounds.MaxX), part);
            Add(new TankFace(3, bounds.MinX), part);
        }
        _tankFacesReady = true;

        void Add(TankFace face, PartInstance part)
        {
            if (!_tankFaces.TryGetValue(face, out var parts))
            {
                parts = _tankFaceLists.TryPop(out var recycled) ? recycled : new();
                _tankFaces.Add(face, parts);
            }
            parts.Add(part);
        }
    }

    private readonly record struct MountedTankStyle(int Slot, int WidthPx, int HeightPx,
        float JointLength, float Relief, float MatteGrain, bool HasHatch, float WeldAt);

    private static bool TryMountedTankStyle(string id, out MountedTankStyle style)
    {
        style = id switch
        {
            "tank_2x4" => new(0, 192, 384, 1, 1, 1, true, .70f),
            "tank_1x2" => new(1, 128, 256, 1.16f, .84f, .38f, false, .70f),
            "tank_2x8" => new(2, 192, 640, .60f, .92f, .46f, false, .54f),
            "tank_4x8" => new(3, 224, 448, .78f, .88f, .24f, true, .64f),
            _ => default
        };
        return style.WidthPx > 0;
    }

    private void DrawMountedTankVolume(PartInstance part, Rect2 target, MountedTankStyle style)
    {
        int rotation = part.Rotation & 3;
        var (upper, lower) = TankEndOverlap(part, _forceTankFaceIndexForAudit || _vessel.Parts.Count >= MinimumPartsForTankFaceIndex, out _);
        var key = new MountedTankKey(rotation, upper, lower, !_tankVolumeNoReliefForAudit);
        var textures = MountedTankTints[style.Slot] ??= new();
        if (!textures.TryGetValue(key, out var art))
        {
            if (textures.Count >= MountedTankCacheLimit)
            {
                using var oldest = textures.Keys.GetEnumerator();
                if (oldest.MoveNext()) textures.Remove(oldest.Current);
            }
            art = MakeMountedTankVolume(key, style);
            textures.Add(key, art);
            _tankVolumeTextureBuilds++;
        }
        DrawTextureRect(art, target, false);
    }

    private int TankAssemblyContacts(PartInstance part)
    {
        var (upper, lower) = TankEndOverlap(part);
        return (upper != 0 ? 1 : 0) | (lower != 0 ? 2 : 0);
    }

    private (uint Upper, uint Lower) TankEndOverlap(PartInstance part)
        => TankEndOverlap(part, false, out _);

    private (uint Upper, uint Lower) TankEndOverlap(PartInstance part, bool indexed, out int visits)
    {
        visits = 0;
        GridRect current = GridRect.Of(part);
        int rotation = part.Rotation & 3;
        bool vertical = (rotation & 1) == 0;
        double low = vertical ? current.MinX : current.MinY;
        double high = vertical ? current.MaxX : current.MaxY;
        if (!(high > low)) return default;
        uint a = 0, b = 0;
        if (indexed)
        {
            if (!_tankFacesReady) BuildTankFaceIndex();
            var faceA = vertical ? new TankFace(0, current.MaxY) : new TankFace(2, current.MinX);
            var faceB = vertical ? new TankFace(1, current.MinY) : new TankFace(3, current.MaxX);
            if (_tankFaces.TryGetValue(faceA, out var first))
            {
                visits += first.Count;
                foreach (var other in first)
                    if (other != part) a |= Overlap(GridRect.Of(other));
            }
            if (_tankFaces.TryGetValue(faceB, out var second))
            {
                visits += second.Count;
                foreach (var other in second)
                    if (other != part) b |= Overlap(GridRect.Of(other));
            }
        }
        else
        {
            foreach (var other in _vessel.Parts)
            {
                visits++;
                if (other == part || !other.Attached || _geometryPreview.IsDisconnected(other.Id)) continue;
                var rect = GridRect.Of(other);
                bool faceA = vertical ? rect.MinY == current.MaxY : rect.MaxX == current.MinX;
                bool faceB = vertical ? rect.MaxY == current.MinY : rect.MinX == current.MaxX;
                if (!faceA && !faceB) continue;
                uint mask = Overlap(rect);
                if (faceA) a |= mask;
                if (faceB) b |= mask;
            }
        }
        return rotation >= 2 ? (b, a) : (a, b);

        uint Overlap(GridRect rect)
        {
            double near = vertical ? rect.MinX : rect.MinY;
            double far = vertical ? rect.MaxX : rect.MaxY;
            if (Math.Min(far, high) <= Math.Max(near, low)) return 0;
            double u = (near - low) / (high - low), v = (far - low) / (high - low);
            if (rotation >= 2) (u, v) = (1 - v, 1 - u);
            return OverlapBits(u, v);
        }
    }

    private static uint OverlapBits(double left, double right)
    {
        int start = (int)Math.Ceiling(Math.Clamp(left, 0, 1) * 32);
        int end = (int)Math.Floor(Math.Clamp(right, 0, 1) * 32);
        if (end <= start) return 0;
        uint top = end == 32 ? uint.MaxValue : (1u << end) - 1;
        uint bottom = (1u << start) - 1;
        return top & ~bottom;
    }

    private static float TankContactFade(uint mask, float u)
    {
        if (mask == 0) return 0;
        if (mask == uint.MaxValue) return 1;
        float column = Mathf.Clamp(u * 32, 0, 31.999f);
        int i = (int)column;
        if (((mask >> i) & 1) == 0) return 0;
        // Interpolación estrictamente interior: nunca sombrea un punto sin
        // contacto aunque se interpole/componga más de una zona vecina.
        float fade = 1;
        if (i > 0 && ((mask >> (i - 1)) & 1) == 0) fade = Mathf.SmoothStep(0, .86f, column - i);
        if (i < 31 && ((mask >> (i + 1)) & 1) == 0)
            fade *= Mathf.SmoothStep(0, .86f, i + 1 - column);
        return fade;
    }

    private static Vector3 AssemblyLightForGrid(int rotation)
    {
        Vector2 light = new Vector2(-.49f, -.34f).Rotated((rotation & 3) * Mathf.Pi * .5f);
        return new Vector3(light.X, light.Y, .80f).Normalized();
    }

    private static ImageTexture MakeMountedTankVolume(MountedTankKey contact, MountedTankStyle style)
    {
        int width = style.WidthPx, height = style.HeightPx;
        var pixels = new byte[width * height * 4];
        var key = AssemblyLightForGrid(contact.Rotation);
        bool withRelief = contact.Relief;
        var fill = new Vector3(-key.X * .60f, .16f, .80f).Normalized();
        for (int iy = 0; iy < height; iy++)
        {
            float v = (iy + .5f) / height;
            float edge = Mathf.Min(v, 1 - v) / style.JointLength;
            // Los collares estrechos se leen como unión. El cuerpo sigue siendo
            // un cilindro casi continuo, no una colección de paneles recortados.
            float collarRise = Mathf.SmoothStep(.042f, .048f, edge) * (1 - Mathf.SmoothStep(.080f, .089f, edge));
            float radius = Mathf.Lerp(.846f, .973f, Mathf.SmoothStep(.011f, .073f, edge)) + (withRelief ? .014f * collarRise : 0);
            float endMask = Mathf.SmoothStep(.003f, .011f, edge);
            float joint = 1 - Mathf.SmoothStep(.018f, .068f, edge);
            float nearTop = 1 - Mathf.SmoothStep(.012f, .116f, v);
            float nearBottom = Mathf.SmoothStep(.879f, .992f, v);
            for (int ix = 0; ix < width; ix++)
            {
                float u = (ix + .5f) / width;
                float x = 2 * u - 1;
                float alpha = endMask * (1 - Mathf.SmoothStep(radius - .009f, radius + .006f, Mathf.Abs(x)));
                if (alpha <= 0) continue;
                float lateral = Mathf.Clamp(x / radius, -1, 1);
                float forward = Mathf.Sqrt(Mathf.Max(0, 1 - lateral * lateral));
                float shoulder = (v < .5f ? -1 : 1) * (1 - Mathf.SmoothStep(.018f, .088f, edge)) * .39f;
                float axialSlope = withRelief ? (Relief(lateral, v + .0021f) - Relief(lateral, v - .0021f)) / .0042f : 0;
                float arcSlope = withRelief ? (Relief(lateral + .012f, v) - Relief(lateral - .012f, v)) / .024f : 0;
                // Pendiente del relieve en el marco tangente de la propia
                // superficie, no un brillo pintado. Luz y giro siguen los
                // normales de cara, cordón, aro y tapa.
                var baseNormal = new Vector3(lateral, shoulder, forward).Normalized();
                var tangent = new Vector3(forward, 0, -lateral);
                var normal = (baseNormal - tangent * Mathf.Clamp(arcSlope, -.52f, .52f)
                    - Vector3.Up * Mathf.Clamp(axialSlope * .43f, -.55f, .55f)).Normalized();
                float irradiance = .37f + .56f * Mathf.Max(0, normal.Dot(key)) + .074f * Mathf.Max(0, normal.Dot(fill));
                // Sólo difusión amplia y oclusión de contacto. No hay brillo
                // cromado ni una línea blanca artificial marcando el borde.
                float ao = 1 - nearTop * .18f * TankContactFade(contact.Upper, u)
                    - nearBottom * .21f * TankContactFade(contact.Lower, u);
                float curved = (1 - forward) * .016f;
                float wrapped = edge + curved;
                // Un corto collar mate separa los extremos del paño, visible
                // a escala de montaje. El arco sigue la cara del cilindro,
                // no una línea recta dibujada encima de la silueta.
                float collar = Mathf.SmoothStep(.038f, .048f, wrapped) * (1 - Mathf.SmoothStep(.080f, .091f, wrapped));
                float seal = 1 - Mathf.SmoothStep(.0007f, .0045f, Mathf.Abs(wrapped - .087f));
                float weld = 1 - Mathf.SmoothStep(.0007f, .0031f, Mathf.Abs(v - (style.WeldAt + curved * .75f)));
                if (style.Slot == 3) weld = Mathf.Max(weld, .50f * (1 - Mathf.SmoothStep(.0007f, .0033f, Mathf.Abs(v - (.30f + curved)))));
                float brushed = Mathf.Sin(lateral * 51.4f + Mathf.Sin(v * 11.6f) * .16f) * .0035f;
                float raw = Grain(ix, iy) * .022f + Grain(ix / 3, iy / 5) * .010f;
                float contactVariation = collar * Mathf.Sin(lateral * 18 + .9f) * .013f;
                float plateTone = style.HasHatch ? 1 - Mathf.SmoothStep(.86f, 1.04f, PlateDistance(lateral, v)) : 0;
                float value = irradiance * ao * (1 - joint * .048f - collar * .13f - seal * .13f)
                    - weld * (.024f + .029f * forward) + (raw + brushed) * style.MatteGrain * (.63f + .37f * forward) + contactVariation - plateTone * .038f;
                Color ceramic = new Color(.90f, .885f, .834f).Lerp(new Color(.73f, .76f, .74f),
                    collar * .57f + joint * .23f + (1 - forward) * .09f);
                int p = (iy * width + ix) * 4;
                pixels[p] = Channel(ceramic.R * value);
                pixels[p + 1] = Channel(ceramic.G * value);
                pixels[p + 2] = Channel(ceramic.B * value);
                pixels[p + 3] = Channel(alpha);
            }
        }
        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, pixels);
        image.FixAlphaEdges();
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);

        static float PlateDistance(float s, float v)
        {
            float u = (s + .25f) * 7f;
            float w = (v - .562f) * 42f;
            return Mathf.Sqrt(u * u + w * w);
        }

        float Relief(float s, float v)
        {
            float front = Mathf.Sqrt(Mathf.Max(0, 1 - s * s));
            float d = Mathf.Min(v, 1 - v) / style.JointLength + (1 - front) * .016f;
            float rim = Mathf.SmoothStep(.039f, .051f, d) * (1 - Mathf.SmoothStep(.077f, .089f, d)) * .014f;
            float weldCenter = style.WeldAt + (1 - front) * .012f;
            float weld = (1 - Mathf.SmoothStep(0, .0045f, Mathf.Abs(v - weldCenter))) * .0049f;
            if (style.Slot == 3) weld += (1 - Mathf.SmoothStep(0, .0035f, Mathf.Abs(v - (.30f + (1 - front) * .012f)))) * .0024f;
            float plate = style.HasHatch ? (1 - Mathf.SmoothStep(.73f, 1f, PlateDistance(s, v))) * .009f : 0;
            return (rim + weld + plate) * style.Relief;
        }

        static byte Channel(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0, 1) * 255);
        static float Grain(int x, int y)
        {
            uint state = unchecked((uint)(x * 374761393 + y * 668265263));
            state = unchecked((state ^ (state >> 13)) * 1274126177u);
            return ((state ^ (state >> 16)) & 255) / 255f - .5f;
        }
    }
}
