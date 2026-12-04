using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private void UpdateEditorReadiness(StructureReport report, string details)
    {
        string rejected = report.IsValid ? CareerLaunchRejection() : string.Empty;
        bool blocked = !report.IsValid || rejected.Length != 0;
        bool attention = blocked || !_vessel.IsFlyable || _vessel.HasDryLiquidEngine;
        bool notice = _notice.Length != 0;
        string label = attention ? DeckText("Revisar", "Review")
            : notice ? DeckText("Aviso", "Notice") : DeckText("Listo", "Ready");
        string reason = rejected.Length > 0
            ? string.Format(Ors.Core.Text.Localization.Get("editor.notice.launchRejected"), rejected)
            : details;
        _editorBrief.Text = label;
        _editorBrief.TooltipText = DeckText("Abrir motivo", "Open reason");
        _editorBrief.AccessibilityName = label;
        _editorBrief.AccessibilityDescription = _editorBrief.TooltipText;
        var color = attention ? new Color("#ffd299") : new Color("#ede6d9");
        foreach (string key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            _editorBrief.AddThemeColorOverride(key, color);
        _editorReason.Text = reason + (notice && _notice != reason ? "\n" + _notice : string.Empty);
    }

    private async System.Threading.Tasks.Task<bool> ReportEditorSpatialPreview()
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_SPATIAL_EVIDENCE") != "1")
            return true;

        var window = GetWindow();
        Vector2I initialSize = window.Size, initialContent = window.ContentScaleSize;
        var ready = _vessel;
        var selection = _selected;
        bool symmetry = _symmetry;
        int rotation = _rotation;
        int readyParts = ready.Parts.Count;

        bool readyLabel = _editorBrief.Text == DeckText("Listo", "Ready") && StatusFits();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool readyReason = _editorReason.IsVisibleInTree() && _editorReason.Text.Contains(LaunchNotice(), System.StringComparison.Ordinal);
        if (_editorDetails.Visible)
            PressKey(Key.Escape);

        _vessel = new Vessel("Banco de estructura sin piezas");
        _notice = string.Empty;
        UpdateStatus();
        QueueRedraw();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool blockedLabel = _editorBrief.Text == DeckText("Revisar", "Review") && StatusFits();
        Click(_editorBrief.GetGlobalRect().GetCenter());
        bool blockedReason = _editorReason.IsVisibleInTree() && _vessel.Validate().Errors.Any()
            && _vessel.Validate().Errors.All(error => _editorReason.Text.Contains(error, System.StringComparison.Ordinal));
        bool blockedImage = await CaptureEditorDeck("revisar");
        if (_editorDetails.Visible)
            PressKey(Key.Escape);
        var previousPending = GameFlow.PendingVessel;
        bool designExisted = System.IO.File.Exists(_designPath);
        byte[] previousDesign = designExisted ? System.IO.File.ReadAllBytes(_designPath) : [];
        Click(_editorLaunch.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool guard = GetTree().CurrentScene == this && GameFlow.PendingVessel == previousPending
            && System.IO.File.Exists(_designPath) == designExisted
            && (!designExisted || System.IO.File.ReadAllBytes(_designPath).SequenceEqual(previousDesign));

        _vessel = ready.Clone();
        _selected = PartCatalog.Require("tank_1x2");
        _symmetry = false;
        _rotation = 0;
        UpdateStatus();
        // La guía es decorativa: esta misma coordenada pasa por el encaje de producción.
        double top = ready.Parts.Where(part => part.Attached).Max(part => GridRect.Of(part).MaxY);
        Vector2 target = ToScreen(.5, top + .5);
        MoveMouse(target);
        QueueRedraw();
        bool ghostImage = await CaptureEditorDeck("colocar");
        Click(target);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool placed = _vessel.Parts.Count == readyParts + 1 && _vessel.Parts.Any(part =>
            part.Definition.Id == "tank_1x2" && part.Attached && GridRect.Of(part).MinY == top
            && GridRect.Of(part).MinX == 0.0);

        _vessel = ready;
        _selected = selection;
        _symmetry = symmetry;
        _rotation = rotation;
        _notice = string.Empty;
        UpdateStatus();
        var reduced = new Vector2I(960, 540);
        window.ContentScaleSize = reduced;
        window.Size = reduced;
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool reducedFits = window.Size == reduced && StatusFits() && !UseEditorHangar(GetViewportRect().Size)
            && GetViewportRect().Encloses(_editorDeck.GetGlobalRect());
        bool reducedImage = await CaptureEditorDeck("vista-reducida");
        window.ContentScaleSize = initialContent;
        window.Size = initialSize;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        using Image mask = _workSurfaceMask?.GetImage() ?? Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        bool softSurface = mask.GetWidth() == 64 && mask.GetPixel(0, 0).A < .001f
            && mask.GetPixel(32, 32).A is > .30f and < .40f;
        GD.Print($"EDITORSPATIAL ready={readyLabel && readyReason} blocked={blockedLabel && blockedReason} guard={guard} placement={placed} reduced={reducedFits} softField={softSurface}");
        return readyLabel && readyReason && blockedLabel && blockedReason && blockedImage && guard
            && ghostImage && placed && reducedFits && reducedImage && softSurface;

        bool StatusFits()
        {
            var font = _editorBrief.GetThemeFont("font");
            float width = font.GetStringSize(_editorBrief.Text, fontSize: _editorBrief.GetThemeFontSize("font_size")).X;
            var style = _editorBrief.GetThemeStylebox("normal");
            return _editorBrief.Size.X >= width + style.GetMargin(Side.Left) + style.GetMargin(Side.Right)
                && _editorDeck.GetGlobalRect().Encloses(_editorBrief.GetGlobalRect());
        }
    }
}
