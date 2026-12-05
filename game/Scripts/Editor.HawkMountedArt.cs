using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private bool _hawkMountedClassicForAudit;
    private static Texture2D? _mountedHawkArt;

    private static Texture2D? MountedHawkArt() =>
        _mountedHawkArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/engine-hawk-mounted.svg");

    private async Task RunMountedHawkAudit(string output)
    {
        bool detail = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        Vector2I logical = new(1280, 720), native = detail ? new(1920, 1080) : logical;
        GetWindow().ContentScaleSize = logical;
        GetWindow().Size = native;
        Localization.SetLanguage(detail ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra · Hawk montado", "Sample · Mounted Hawk"));
        var capsule = _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        var tank = _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        var main = _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        // El soporte del motor girado se orienta hacia el tanque. No se enciende.
        var turned = _vessel.AddPart(PartCatalog.Require("engine_hawk"), 2, 4, 1);
        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        Need(GetWindow().Size == native && GetViewportRect().Size == (Vector2)logical
            && !_geometryPreview.IsDisconnected(main.Id) && !_geometryPreview.IsDisconnected(turned.Id)
            && _vessel.Validate().IsValid && MountedHawkArt() is not null,
            "No se preparó el montaje, la textura o el tamaño esperado.");

        var button = _editorPartLabels.Single(p => p.Value.Id == main.Definition.Id).Key;
        _paletteScroll.EnsureControlVisible(button);
        MoveMouse(new Vector2(logical.X - 12, logical.Y - 12));
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        var icon = button.Icon;
        Need(icon is not null && _paletteScroll.GetGlobalRect().Intersects(button.GetGlobalRect()), "No se ve la miniatura.");

        _hawkMountedClassicForAudit = true;
        using var before = await CaptureEditorPieceArt("montaje-anterior");
        _hawkMountedClassicForAudit = false;
        using var after = await CaptureEditorPieceArt("montaje-hawk");
        Need(before.GetSize() == native && after.GetSize() == native, "El raster no coincide con la ventana.");
        float scale = (float)native.X / logical.X;
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        var mainArea = At(Area(main));
        var turnedArea = At(Area(turned));
        Need(Changed(before, after, mainArea) >= 300 && Changed(before, after, turnedArea) >= 300
            && Changed(before, after, At(Area(tank))) == 0 && Changed(before, after, At(Area(capsule))) == 0
            && Changed(before, after, At(button.GetGlobalRect())) == 0 && ReferenceEquals(icon, button.Icon),
            "No se aisló el cambio a las dos huellas montadas.");
        var mainExtent = mainArea.Grow(5 * scale);
        var turnedExtent = turnedArea.Grow(5 * scale);
        byte[] left = before.GetData(), right = after.GetData();
        int channels = left.Length / (native.X * native.Y);
        for (int y = 0; y < native.Y; y++)
        for (int x = 0; x < native.X; x++)
        {
            Vector2 point = new(x, y);
            if (mainExtent.HasPoint(point) || turnedExtent.HasPoint(point)) continue;
            int pixel = channels * (y * native.X + x);
            for (int c = 0; c < channels; c++)
                Need(left[pixel + c] == right[pixel + c], "Alteró píxeles fuera de las huellas de los Hawk.");
        }

        // El límite superior de la huella ya toca al tanque en el modelo.
        // Medimos el labio visible respecto al fondo que dejaba el SVG anterior.
        GridRect mainFootprint = GridRect.Of(main), tankFootprint = GridRect.Of(tank);
        Need(mainFootprint.MaxY == tankFootprint.MinY && mainFootprint.MinX == tankFootprint.MinX,
            "El control de junta exige un contacto lógico axial exacto.");
        Vector2 seam = ToScreen(mainFootprint.MinX, mainFootprint.MaxY) * scale;
        int seamX = (int)(mainArea.Position.X + mainArea.Size.X * .5f);
        int seamY = (int)Math.Ceiling(seam.Y) + 1;
        Color oldSeam = before.GetPixel(seamX, seamY), newSeam = after.GetPixel(seamX, seamY);
        float seamDelta = Math.Max(Math.Abs(newSeam.R - oldSeam.R),
            Math.Max(Math.Abs(newSeam.G - oldSeam.G), Math.Abs(newSeam.B - oldSeam.B)));
        Need(seamDelta > .035f, "El soporte no se distingue dentro de los dos primeros píxeles de la huella.");

        // La boca conserva profundidad al girar 90°. No se cambia ni se mide el empuje.
        float axial = Tone(mainArea, .5f, .52f) - Tone(mainArea, .5f, .93f);
        float lateral = Tone(turnedArea, .52f, .5f) - Tone(turnedArea, .93f, .5f);
        Need(axial > .16f && lateral > .16f, "La boca no se distingue de la campana al girar.");
        Need(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds && mass == _vessel.TotalMass,
            "Cambió la geometría, los fondos, la masa o el plano.");

        Rect2 cropArea = mainArea.Merge(turnedArea).Grow(8 * scale);
        var cropPixels = new Rect2I((int)cropArea.Position.X, (int)cropArea.Position.Y, (int)cropArea.Size.X, (int)cropArea.Size.Y);
        SaveCrop(before, "detalle-anterior");
        SaveCrop(after, "detalle-hawk");
        GD.Print(FormattableString.Invariant($"HAWKMONTADO OK size={native.X}x{native.Y} escala={scale:F2} boca={axial:F3}/{lateral:F3} junta={seamDelta:F3} capsula=True tanque=True icono=True plano=True"));

        float Tone(Rect2 area, float x, float y)
        {
            Vector2 point = area.Position + area.Size * new Vector2(x, y);
            Color c = after.GetPixel((int)point.X, (int)point.Y);
            return .21f * c.R + .72f * c.G + .07f * c.B;
        }
        void SaveCrop(Image source, string name)
        {
            using var crop = source.GetRegion(cropPixels);
            Need(!crop.IsEmpty() && crop.SavePng(System.IO.Path.Combine(output, name + ".png")) == Error.Ok,
                "No se guardó el recorte nativo.");
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
