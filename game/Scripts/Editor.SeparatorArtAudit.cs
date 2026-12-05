using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Editor
{
    private async Task RunMountedSeparatorAudit(string output)
    {
        bool detail = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        Vector2I logical = new(1280, 720), native = detail ? new(1920, 1080) : logical;
        GetWindow().ContentScaleSize = logical;
        GetWindow().Size = native;
        Localization.SetLanguage(detail ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra · separador 2×1", "Sample · 2×1 separator"));
        var hawk = Add("engine_hawk", 0, 0);
        Add("tank_2x4", 0, 2);
        var joint = Add("decoupler_2x1", 0, 6);
        Add("tank_2x4", 0, 7);
        var capsule = Add("capsule_small", 0, 11);
        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        Need(GetWindow().Size == native && GetViewportRect().Size == (Vector2)logical
            && _vessel.Validate().IsValid && !_geometryPreview.IsDisconnected(joint.Id), "Muestra inválida.");

        var button = _editorPartLabels.Single(p => p.Value.Id == joint.Definition.Id).Key;
        _paletteScroll.EnsureControlVisible(button);
        MoveMouse(new Vector2(logical.X - 12, logical.Y - 12));
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var icon = button.Icon;
        Need(icon is not null && _paletteScroll.GetGlobalRect().Intersects(button.GetGlobalRect()), "Falta el icono visible.");
        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;

        _separatorClassicForAudit = true;
        using var a = await CaptureEditorPieceArt("montaje-anterior");
        _separatorClassicForAudit = false;
        using var b = await CaptureEditorPieceArt("montaje-separador");
        Need(a.GetSize() == native && b.GetSize() == native, "El raster no coincide con la ventana.");
        float scale = (float)native.X / logical.X;
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        var footprint = At(Area(joint).Grow(2));
        Need(Changed(a, b, At(Area(joint))) > 250 && Changed(a, b, At(Area(capsule))) == 0
            && Changed(a, b, At(Area(hawk))) == 0 && Changed(a, b, At(button.GetGlobalRect())) == 0
            && ReferenceEquals(icon, button.Icon), "El cambio no se limita al separador montado.");
        var allowed = footprint.Grow(3);
        byte[] left = a.GetData(), right = b.GetData();
        int channels = left.Length / (native.X * native.Y);
        for (int y = 0; y < native.Y; y++)
        for (int x = 0; x < native.X; x++)
        {
            if (allowed.HasPoint(new Vector2(x, y))) continue;
            int pixel = channels * (y * native.X + x);
            for (int c = 0; c < channels; c++)
                Need(left[pixel + c] == right[pixel + c], "Alteró píxeles fuera de la junta.");
        }

        float firstFace = Tone(.45f, .27f), secondFace = Tone(.45f, .74f), seam = Tone(.45f, .49f);
        Need(Mathf.Min(firstFace, secondFace) - seam > .10f && firstFace < .85f && secondFace < .85f,
            "No se separan las dos caras mates de la junta sombreada.");
        float fixtures = Mathf.Min(Tone(.281f, .265f) - Tone(.225f, .265f),
            Tone(.722f, .265f) - Tone(.766f, .265f));
        Need(fixtures > .055f && Tone(.648f, .80f) - Tone(.648f, .755f) > .05f,
            "No se ven los rebajes discretos en las dos caras.");
        Need(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds && mass == _vessel.TotalMass,
            "Cambió la geometría, carrera o masa.");
        SaveCrop(a, "detalle-anterior");
        SaveCrop(b, "detalle-separador");

        // El banco usa la maniobra de núcleo, no dibuja un hueco prefijado.
        // La quinta captura vuelve a mostrar en editor el conjunto que queda
        // unido. No pretende ser una captura del renderer de vuelo.
        var copied = VesselDesignStore.FromJson(design);
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var sim = new FlightSimulator(world, copied, earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), new Vec2d(0, 1200)));
        Need(sim.SeparateStage().Separated
             && copied.Parts.Any(p => p.Attached && p.Definition.Id == "capsule_small")
             && copied.Parts.Count(p => p.Attached && p.Definition.Id == "tank_2x4") == 1
             && !copied.Parts.Any(p => p.Attached && p.Definition.Id == "engine_hawk")
             && sim.Debris.Any(d => d.Part.Definition.Id == "engine_hawk"),
             "La separación no distinguió la etapa desprendida de la cápsula.");
        _vessel = copied;
        UpdateStatus();
        using var after = await CaptureEditorPieceArt("editor-conjunto-restante");
        Need(after.GetSize() == native && Changed(b, after, At(Area(hawk))) > 250, "No se ve el resultado de separar.");
        // Escenario independiente: el arte gira dentro de la huella y no
        // arrastra la dirección de la luz del hangar.
        _vessel = VesselDesignStore.FromJson(design);
        var lateral = _vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 2, 4, rotation: 1);
        UpdateStatus();
        _geometryPreview.Refresh(_vessel);
        Need(_vessel.Validate().IsValid && !_geometryPreview.IsDisconnected(lateral.Id),
            "No se preparó el montaje del separador girado.");
        var rotated = At(Area(lateral));
        _separatorClassicForAudit = true;
        using var classicTurn = await CaptureEditorPieceArt("giro-anterior");
        _separatorClassicForAudit = false;
        using var volumeTurn = await CaptureEditorPieceArt("giro-separador");
        Need(rotated.Size.Y > rotated.Size.X && Changed(classicTurn, volumeTurn, rotated) > 180,
            "El separador lateral no muestra el dibujo en su huella girada.");
        GD.Print(FormattableString.Invariant($"SEPARADORVOLUMEN OK size={native.X}x{native.Y} caras={firstFace:F3}/{secondFace:F3} junta={seam:F3} rebajes={fixtures:F3} icono=True plano=True separacion=True giro=True"));

        PartInstance Add(string id, int x, int y) => _vessel.AddPart(PartCatalog.Require(id), x, y);
        float Tone(float x, float y)
        {
            Vector2 point = footprint.Position + footprint.Size * new Vector2(x, y);
            Color c = b.GetPixel((int)point.X, (int)point.Y);
            return .21f * c.R + .72f * c.G + .07f * c.B;
        }
        void SaveCrop(Image source, string name)
        {
            var r = footprint.Grow(15 * scale);
            var pixel = new Rect2I((int)r.Position.X, (int)r.Position.Y, (int)r.Size.X, (int)r.Size.Y);
            using var crop = source.GetRegion(pixel);
            Need(!crop.IsEmpty() && crop.SavePng(Path.Combine(output, name + ".png")) == Error.Ok,
                "No se guardó el recorte nativo.");
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
