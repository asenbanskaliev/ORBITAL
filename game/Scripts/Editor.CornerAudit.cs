using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private static bool CornerAuditEnabled
        => System.Environment.GetEnvironmentVariable("ORS_EDITOR_CORNER_EVIDENCE") == "1";

    private static Vessel CornerAuditVessel(int mount)
    {
        var vessel = new Vessel("Banco de uniones");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        // Un puerto se monta por rejilla como las otras piezas del hangar.
        // Su acoplamiento en vuelo conserva su propia regla y no se simula aquí.
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), mount == 1 ? 0 : 2, 8);
        if (mount == 2)
            vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 7);
        return vessel;
    }

    private async Task<bool> ReportCornerReview()
    {
        if (!CornerAuditEnabled) return true;
        var ready = _vessel;
        string originalNotice = _notice;
        string originalPath = _designPath;
        var window = GetWindow();
        Vector2I initialSize = window.Size, initialContent = window.ContentScaleSize;
        string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE");
        string folder = Path.Combine(Path.GetTempPath(), $"ors-qa-esquinas-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        _designPath = Path.Combine(folder, "plano-previo.json");
        try
        {
            _editorReview.Hide();
            _vessel = CornerAuditVessel(0);
            VesselDesignStore.Save(_vessel, _designPath);
            byte[] baseline = File.ReadAllBytes(_designPath);
            var expected = new Vec2d(2, 8);
            _notice = string.Empty;
            UpdateStatus();
            QueueRedraw();
            await Frames();
            Color before = await Pixel(expected);
            Click(_editorBrief.GetGlobalRect().GetCenter());
            await Frames();
            Color after = await Pixel(expected);
            bool corner = _editorBrief.Text == DeckText("Aviso", "Notice")
                && _reviewWeakCorners.SequenceEqual(new[] { expected }) && VisibleReview()
                && after.R > .86f && after.G is > .52f and < .90f && after.B < .65f
                && Math.Abs(before.R - after.R) + Math.Abs(before.G - after.G) + Math.Abs(before.B - after.B) > .10f
                && await Capture("esquina");
            PressKey(Key.Escape);
            await Frames();
            Color closedPixel = await Pixel(expected);
            bool hidden = !_editorReview.Visible && Math.Abs(closedPixel.R - before.R)
                + Math.Abs(closedPixel.G - before.G) + Math.Abs(closedPixel.B - before.B) < .02f;

            _vessel = CornerAuditVessel(1);
            _notice = string.Empty;
            UpdateStatus();
            bool face = _vessel.Validate().IsValid && _reviewWeakCorners.Length == 0
                && _editorBrief.Text == DeckText("Listo", "Ready");
            _vessel = CornerAuditVessel(2);
            UpdateStatus();
            bool alternate = _vessel.Validate().IsValid && _reviewWeakCorners.Length == 0
                && _editorBrief.Text == DeckText("Listo", "Ready");

            PressKey(Key.F9);
            await Frames();
            bool reopened = _vessel.Parts.Count == 4 && _vessel.Validate().IsValid
                && File.ReadAllBytes(_designPath).SequenceEqual(baseline)
                && _reviewWeakCorners.SequenceEqual(new[] { expected });
            var reduced = new Vector2I(960, 540);
            window.ContentScaleSize = reduced;
            window.Size = reduced;
            await Frames(12);
            Click(_editorBrief.GetGlobalRect().GetCenter());
            await Frames();
            bool narrow = window.Size == reduced && VisibleReview() && await Capture("esquina-estrecha");
            GD.Print($"EDITORCORNER corner={corner} closes={hidden} face={face} alternate={alternate} reopen={reopened} narrow={narrow}");
            return corner && hidden && face && alternate && reopened && narrow;

            bool VisibleReview() => _editorReview.IsVisibleInTree()
                && _reviewSteps.Count == 1 && _reviewSteps[_reviewIndex].Code == "corner"
                && _reviewTitle.Text == DeckText("Unión por esquina.", "Corner-only joint.")
                && !_reviewNavigation.Visible && _editorReview.Size.Y <= 112
                && GetViewportRect().Encloses(_editorReview.GetGlobalRect())
                && _reviewTitle.GetLineCount() + _reviewAction.GetLineCount() <= 3;

            async Task Frames(int n = 4)
            {
                for (int i = 0; i < n; i++)
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            async Task<Color> Pixel(Vec2d grid)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image image = GetViewport().GetTexture().GetImage();
                var pt = ToScreen(grid.X, grid.Y);
                return image.GetPixel(Mathf.RoundToInt(pt.X), Mathf.RoundToInt(pt.Y));
            }

            async Task<bool> Capture(string name)
            {
                if (string.IsNullOrWhiteSpace(evidence)) return false;
                string dir = Path.Combine(evidence, "esquinas");
                Directory.CreateDirectory(dir);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image image = GetViewport().GetTexture().GetImage();
                return image.SavePng(Path.Combine(dir, name + ".png")) == Error.Ok;
            }
        }
        finally
        {
            _editorReview.Hide();
            _vessel = ready;
            _notice = originalNotice;
            _designPath = originalPath;
            window.ContentScaleSize = initialContent;
            window.Size = initialSize;
            UpdateStatus();
            QueueRedraw();
            Directory.Delete(folder, recursive: true);
            for (int i = 0; i < 4; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private bool ReportCornerLaunch()
    {
        // Prueba terminal: el clic real ejecuta Launch y puede salir del hangar.
        // Su archivo QA independiente se elimina sin tocar el último plano.
        _vessel = CornerAuditVessel(0);
        _notice = string.Empty;
        UpdateStatus();
        if (!_vessel.Validate().IsValid || _reviewWeakCorners.Length != 1
            || CareerLaunchRejection().Length != 0)
            return false;
        string folder = Path.Combine(Path.GetTempPath(), $"ors-qa-esquina-lanzar-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        _designPath = Path.Combine(folder, "lanzamiento.json");
        try
        {
            var pending = _vessel;
            Click(_editorLaunch.GetGlobalRect().GetCenter());
            bool launch = ReferenceEquals(GameFlow.PendingVessel, pending)
                && File.Exists(_designPath)
                && VesselDesignStore.LoadFile(_designPath).Parts.Count == 4;
            GD.Print($"EDITORCORNER_LAUNCH launch={launch} optional=True");
            return launch;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
