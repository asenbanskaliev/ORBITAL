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
        string id = System.Environment.GetEnvironmentVariable("ORS_EDITOR_TANK_VARIANT") ?? "tank_2x4";
        var definition = PartCatalog.Require(id);
        Need(TryMountedTankStyle(id, out var style), "No hay un acabado montado para el tanque solicitado.");
        _vessel = new Vessel(DeckText("Muestra · volumen de tanque", "Sample · tank volume"));
        var capsule = _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 2 + definition.Height);
        var tank = _vessel.AddPart(definition, (2 - definition.Width) * .5, 2);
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
        Need(a.GetSize() == native && b.GetSize() == native, "El raster no coincide con la ventana.");
        float scale = (float)native.X / logical.X;
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        Rect2 tankArea = At(Area(tank)), footprint = At(Area(tank).Grow(2));
        Need(Changed(a, b, tankArea) > Math.Max(280, tankArea.Area * .11f) && Changed(a, b, At(Area(capsule))) == 0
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
        float center = Tone(Sample(.41f, .52f)), shadow = Tone(Sample(.91f, .52f));
        float nearTop = Tone(Sample(.42f, .048f)), nearBottom = Tone(Sample(.42f, .953f));
        Need(center - shadow > .10f && center - nearTop > .07f && center - nearBottom > .07f
            && center < .94f, "El volumen no tiene curvatura o las uniones no proyectan sombra mate.");
        Need(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds && mass == _vessel.TotalMass,
            "La mejora alteró edición, masa o plano.");

        SaveCrop(a, "detalle-anterior");
        SaveCrop(b, "detalle-volumen");
        _tankVolumeNoReliefForAudit = true;
        using var paintOnly = await CaptureEditorPieceArt("montaje-volumen-sin-relieve");
        _tankVolumeNoReliefForAudit = false;
        int reliefPixels = Changed(paintOnly, b, tankArea);
        Need(reliefPixels > Math.Max(45, tankArea.Area * .012f) && Changed(paintOnly, b, At(Area(capsule))) == 0
            && Changed(paintOnly, b, At(Area(hawk))) == 0,
            "El relieve no se distingue de una simple textura o salió de la pieza.");
        SaveCrop(paintOnly, "detalle-sin-relieve");
        GD.Print($"TANQUERELIEVE OK id={id} pixels={reliefPixels} aro=True cordon=True tapa={style.HasHatch}");
        GD.Print(FormattableString.Invariant($"TANQUEVOLUMEN OK size={native.X}x{native.Y} escala={scale:F2} curvatura={center - shadow:F3} extremos={center - nearTop:F3}/{center - nearBottom:F3} capsula=True hawk=True icono=True plano=True"));

        _vessel = new Vessel(DeckText("Muestra · espejos", "Sample · mirrored tanks"));
        _vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 8);
        _vessel.AddPart(PartCatalog.Require("tank_4x8"), -2, 0);
        var pair = _vessel.AddMirrored(definition, 2, 3, 1, 0);
        UpdateStatus();
        _geometryPreview.Refresh(_vessel);
        Need(pair.First.Rotation == 1 && pair.Second.Rotation == 3 && TankAssemblyContacts(pair.First) == 1
            && TankAssemblyContacts(pair.Second) == 1, "La prueba no montó simetría y sombra de contacto con ambos giros.");
        var mirrorPlan = VesselDesignStore.ToJson(_vessel);
        _tankVolumeClassicForAudit = true;
        using var mirrorA = await CaptureEditorPieceArt("espejos-anterior");
        _tankVolumeClassicForAudit = false;
        using var mirrorB = await CaptureEditorPieceArt("espejos-volumen");
        foreach (var piece in new[] { pair.First, pair.Second })
        {
            Rect2 zone = At(Area(piece));
            int x = (int)zone.GetCenter().X;
            float upper = Tone(mirrorB.GetPixel(x, (int)(zone.Position.Y + zone.Size.Y * .23f)));
            float lower = Tone(mirrorB.GetPixel(x, (int)(zone.Position.Y + zone.Size.Y * .80f)));
            Need(Changed(mirrorA, mirrorB, zone) > Math.Max(200, zone.Area * .10f) && upper - lower > .06f,
                "Al girar o reflejar, la luz dejó de venir del taller.");
        }
        int cached = _tankVolumeTextureBuilds;
        double a1 = await Measure(true), b1 = await Measure(false), b2 = await Measure(false), a2 = await Measure(true);
        double perfA = Math.Max(a1, a2), perfB = Math.Max(b1, b2);
        Need(_tankVolumeTextureBuilds == cached && cached >= 1 && cached <= (style.Slot == 3 ? 5 : 4),
            "Se regeneraron texturas durante el dibujo del tanque.");
        Need(perfB < perfA * 1.65 + 3 && mirrorPlan == VesselDesignStore.ToJson(_vessel),
            "El tanque afectó rendimiento o alteró la simetría en el plano.");
        GD.Print(FormattableString.Invariant($"TANQUEJUNTAS OK giro=True espejo=True texturas={cached} p95={perfA:F2}/{perfB:F2}"));

        async Task<double> Measure(bool classic)
        {
            _tankVolumeClassicForAudit = classic;
            for (int i = 0; i < 7; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double[] elapsed = new double[42];
            for (int i = 0; i < elapsed.Length; i++)
            {
                long t = System.Diagnostics.Stopwatch.GetTimestamp();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                elapsed[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            }
            Array.Sort(elapsed);
            return elapsed[39];
        }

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
