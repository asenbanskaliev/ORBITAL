using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async Task RunMountedTankVolumeAudit(string output)
    {
        bool detail = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        Vector2I logical = new(1280, 720), native = detail ? new(1920, 1080) : logical;
        GetWindow().ContentScaleSize = logical;
        GetWindow().Size = native;
        Localization.SetLanguage(detail ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra · tanque 2×4", "Sample · 2×4 tank"));
        var capsule = _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        var tank = _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        var hawk = _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        Need(GetWindow().Size == native && GetViewportRect().Size == (Vector2)logical
            && !_geometryPreview.IsDisconnected(tank.Id) && TankAssemblyContacts(tank) == 3,
            "No se preparó la nave, la resolución o el contacto de los dos extremos.");

        // Las dos capturas usan el mismo botón del catálogo, el mismo plano y
        // las mismas zonas seleccionables. Sólo cambia el dibujo en montaje.
        var button = _editorPartLabels.Single(p => p.Value.Id == tank.Definition.Id).Key;
        _paletteScroll.EnsureControlVisible(button);
        MoveMouse(new Vector2(logical.X - 12, logical.Y - 12));
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        var icon = button.Icon;
        Need(icon is not null && _paletteScroll.GetGlobalRect().Intersects(button.GetGlobalRect()), "No se ve la miniatura.");

        _tankVolumeClassicForAudit = true;
        using var a = await CaptureEditorPieceArt("montaje-anterior");
        _tankVolumeClassicForAudit = false;
        using var b = await CaptureEditorPieceArt("montaje-volumen");
        _tankVolumePlainForAudit = true;
        using var smooth = await CaptureEditorPieceArt("montaje-liso");
        _tankVolumePlainForAudit = false;
        Need(a.GetSize() == native && b.GetSize() == native, "El raster no coincide con la ventana.");
        float scale = (float)native.X / logical.X;
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        Rect2 tankArea = At(Area(tank)), footprint = At(Area(tank).Grow(2));
        Need(Changed(a, b, tankArea) > 950 && Changed(a, b, At(Area(capsule))) == 0
            && Changed(a, b, At(Area(hawk))) == 0 && Changed(a, b, At(button.GetGlobalRect())) == 0
            && ReferenceEquals(icon, button.Icon), "El piloto no se limita al tanque montado.");
        var padded = footprint.Grow(3);
        byte[] left = a.GetData(), right = b.GetData();
        int channels = left.Length / (native.X * native.Y);
        for (int y = 0; y < native.Y; y++)
        for (int x = 0; x < native.X; x++)
        {
            if (padded.HasPoint(new Vector2(x, y))) continue;
            int pixel = channels * (y * native.X + x);
            for (int c = 0; c < channels; c++)
                Need(left[pixel + c] == right[pixel + c], "Alteró píxeles fuera de la huella del tanque.");
        }

        Color Sample(float x, float y)
        {
            Vector2 point = footprint.Position + footprint.Size * new Vector2(x, y);
            return b.GetPixel((int)point.X, (int)point.Y);
        }
        static float Tone(Color c) => .21f * c.R + .72f * c.G + .07f * c.B;
        // Dos cortes de chapa desnuda, a ambos lados de la placa. Los
        // detalles tienen su propia comprobación de contraste más abajo.
        float nearTop = Tone(Sample(.42f, .048f)), nearBottom = Tone(Sample(.42f, .953f));
        float curvature = float.PositiveInfinity, topShade = float.PositiveInfinity, bottomShade = float.PositiveInfinity;
        foreach (float row in new[] { .30f, .62f })
        {
            float center = Tone(Sample(.41f, row)), shadow = Tone(Sample(.91f, row));
            curvature = Mathf.Min(curvature, center - shadow);
            topShade = Mathf.Min(topShade, center - nearTop);
            bottomShade = Mathf.Min(bottomShade, center - nearBottom);
            Need(center - shadow > .10f && center - nearTop > .07f && center - nearBottom > .07f
                && center < .94f,
                FormattableString.Invariant($"No se lee el volumen mate en sección {row:F2}: curvatura={center - shadow:F3} apoyos={center - nearTop:F3}/{center - nearBottom:F3} centro={center:F3}."));
        }
        Need(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds && mass == _vessel.TotalMass,
            "La mejora alteró edición, masa o plano.");

        SaveCrop(a, "detalle-anterior");
        SaveCrop(b, "detalle-volumen");
        SaveCrop(smooth, "detalle-liso");
        int ornamentPixels = Changed(smooth, b, tankArea);
        Need(ornamentPixels > tankArea.Size.X * tankArea.Size.Y * .075f
            && Changed(smooth, b, At(Area(capsule))) == 0
            && Changed(smooth, b, At(Area(hawk))) == 0,
            "La placa y los aros no se distinguen en montaje normal o alteran las piezas vecinas.");
        // Un zoom de cámara del banco vuelve a rasterizar la escena: no se
        // amplía un PNG. El editor estándar no ofrece zoom de cuadrícula.
        var viewport = GetViewport();
        var camera = viewport.CanvasTransform;
        const float zoom = 1.35f;
        Vector2 focus = Area(tank).GetCenter();
        var magnifier = new Transform2D(new Vector2(zoom, 0), new Vector2(0, zoom), focus * (1f - zoom));
        int zoomDiff = 0;
        try
        {
            viewport.CanvasTransform = magnifier * camera;
            Rect2 sourceArea = Area(tank).Grow(5);
            Rect2 zoomed = At(new Rect2(magnifier * sourceArea.Position, sourceArea.Size * zoom));
            Need(zoomed.Size.Y > tankArea.Size.Y * 1.32f, "La cámara no amplía la pieza al rasterizar.");
            _tankVolumeClassicForAudit = true;
            using var za = await CaptureEditorPieceArt("zoom-anterior");
            _tankVolumeClassicForAudit = false;
            using var zb = await CaptureEditorPieceArt("zoom-volumen");
            Need(za.GetSize() == native && zb.GetSize() == native, "El zoom no conserva la ventana nativa.");
            byte[] p = za.GetData(), q = zb.GetData();
            int bpp = p.Length / (native.X * native.Y);
            for (int i = 0; i < p.Length; i += bpp)
            {
                bool differs = false;
                for (int c = 0; c < bpp; c++) differs |= p[i + c] != q[i + c];
                if (!differs) continue;
                int index = i / bpp;
                Need(zoomed.HasPoint(new Vector2(index % native.X, index / native.X)),
                    "La silueta ampliada invade el área de otra pieza.");
                zoomDiff++;
            }
            Need(zoomDiff > 1100 && design == VesselDesignStore.ToJson(_vessel)
                && TankAssemblyContacts(tank) == 3 && ReferenceEquals(icon, button.Icon),
                "El zoom no aisló el mismo acople, icono y plano.");
        }
        finally
        {
            viewport.CanvasTransform = camera;
            _tankVolumeClassicForAudit = false;
        }
        using var shape = MakeMountedTankVolume(0, 3).GetImage();
        using var plainShape = MakeMountedTankVolume(0, 3, false).GetImage();
        int width = shape.GetWidth(), height = shape.GetHeight();
        var originalShape = plainShape.GetData();
        var enhancedShape = shape.GetData();
        for (int i = 3; i < width * height * 4; i += 4)
            Need(originalShape[i] == enhancedShape[i], "Los adornos cambiaron el alfa de la silueta.");
        float PlateTone(Image texture, float u, float v) =>
            Tone(texture.GetPixel((int)(width * u), (int)(height * v)));
        float Relief(float u, float v) => PlateTone(plainShape, u, v) - PlateTone(shape, u, v);
        Need(Relief(.51f, .485f) > .09f && Relief(.51f, .132f) > .06f && Relief(.51f, .87f) > .06f
            && Mathf.Abs(Relief(.51f, .69f)) < .002f,
            "Placa, aros o zona de control sin detalle diferenciable.");
        GD.Print($"TANQUEDETALLE OK size={native.X}x{native.Y} placa=True aros=2 alfaIgual=True normal={ornamentPixels}");
        float Alpha(float x, float y) => shape.GetPixel((int)(width * x), (int)(height * y)).A;
        Need(Alpha(.5f, .03f) > .97f && Alpha(.5f, .97f) > .97f
            && Alpha(.06f, .03f) < .05f && Alpha(.06f, .5f) > .97f
            && Alpha(.94f, .97f) < .05f && Alpha(.94f, .5f) > .97f,
            "La silueta perdió hombros, extremos o volumen central.");
        GD.Print($"TANQUEZOOM OK size={native.X}x{native.Y} factor=1.35 exterior=0 silueta=True uniones=2 delta={zoomDiff}");
        GD.Print(FormattableString.Invariant($"TANQUEVOLUMEN OK size={native.X}x{native.Y} escala={scale:F2} curvatura={curvature:F3} extremos={topShade:F3}/{bottomShade:F3} capsula=True hawk=True icono=True plano=True"));

        void SaveCrop(Image source, string name)
        {
            var r = footprint.Grow(16 * scale);
            var pixel = new Rect2I((int)r.Position.X, (int)r.Position.Y, (int)r.Size.X, (int)r.Size.Y);
            using var crop = source.GetRegion(pixel);
            Need(!crop.IsEmpty() && crop.SavePng(Path.Combine(output, name + ".png")) == Error.Ok,
                "No se guardó detalle nativo.");
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
