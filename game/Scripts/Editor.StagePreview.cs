using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private PanelContainer _stagePreviewPanel = null!;
    private Button _stagePreviewNext = null!;
    private Label _stagePreviewInfo = null!;
    private ScrollContainer _stagePreviewDetails = null!;
    private int _previewStageIndex = -1;
    private readonly HashSet<int> _previewStageParts = new();

    private void BuildStagePreview()
    {
        _stagePreviewPanel = new PanelContainer { Visible = false };
        var surface = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.09f, 0.14f, 0.97f),
            BorderColor = new Color(0.25f, 0.46f, 0.61f),
            BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1, BorderWidthLeft = 1,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 8, ContentMarginBottom = 8,
        };
        _stagePreviewPanel.AddThemeStyleboxOverride("panel", surface);
        var column = new VBoxContainer();
        _stagePreviewNext = new Button
        {
            Name = "StagePreviewNext",
            // Preview clicks do not capture Enter, the existing launch key.
            FocusMode = Control.FocusModeEnum.None,
        };
        _stagePreviewNext.Pressed += () =>
        {
            _previewStageIndex = _previewStageIndex + 1 < _vessel.Stages.Count ? _previewStageIndex + 1 : -1;
            UpdateStagePreview(_vessel.Validate());
            QueueRedraw();
        };
        _stagePreviewInfo = new Label
        {
            Name = "StagePreviewInfo",
            Visible = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxLinesVisible = 3,
        };
        _stagePreviewInfo.AddThemeFontSizeOverride("font_size", 15);
        _stagePreviewInfo.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _stagePreviewDetails = new ScrollContainer
        {
            Visible = false,
            CustomMinimumSize = new Vector2(0, 55),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
        };
        _stagePreviewDetails.AddChild(_stagePreviewInfo);
        column.AddChild(_stagePreviewNext);
        column.AddChild(_stagePreviewDetails);
        _stagePreviewPanel.AddChild(column);
        _stageShelf.AddChild(_stagePreviewPanel);
        _stageShelf.MoveChild(_stagePreviewPanel, 0);
        GetViewport().SizeChanged += LayoutStagePreview;
        LayoutStagePreview();
    }

    private void LayoutStagePreview()
    {
        Vector2 size = GetViewportRect().Size;
        LayoutConstructionUndo(size);
        LayoutMountedRotation(size);
        LayoutStageDraft(size);
    }

    public override void _ExitTree()
    {
        if (_stagePreviewPanel is not null) GetViewport().SizeChanged -= LayoutStagePreview;
    }

    private void UpdateStagePreview(StructureReport structure)
    {
        _previewStageParts.Clear();
        int count = _vessel.Stages.Count;
        bool canPreview = structure.IsValid && count > 1;
        // Se conserva el banco histórico; el jugador usa una sola ficha de etapas.
        _stagePreviewPanel.Visible = false;
        if (!canPreview || _previewStageIndex >= count)
            _previewStageIndex = -1;

        _stagePreviewInfo.Visible = _stagePreviewDetails.Visible = _stagePreviewPanel.Visible && _previewStageIndex >= 0;
        _stagePreviewNext.Text = _previewStageIndex < 0
            ? string.Format(Localization.Get("editor.stagePreview.open"), count)
            : Localization.Get(_previewStageIndex == count - 1 ? "editor.stagePreview.close" : "editor.stagePreview.next");
        if (!_stagePreviewInfo.Visible)
            return;

        // Vessel.Stages is assigned by the same model the flight uses.
        // Never call a transition or recalculate stages from the preview.
        VesselStage stage = _vessel.Stages[_previewStageIndex];
        var targets = stage.Parts.Where(p => p.Attached).ToList();
        _previewStageParts.UnionWith(targets.Select(p => p.Id));
        var entries = targets.GroupBy(p => p.Definition.DisplayName)
            .Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ×{g.Count()}").ToArray();
        string names = entries.Length == 0 ? Localization.Get("editor.stagePreview.empty")
            : string.Join(", ", entries.Take(3)) + (entries.Length > 3 ? ", …" : string.Empty);
        _stagePreviewInfo.Text = string.Format(Localization.Get("editor.stagePreview.detail"),
            stage.Index + 1, count, targets.Count, names);
    }

    private void DrawStagePreviewOutline(Vector2[] corners, int partId)
    {
        if (_previewStageParts.Contains(partId))
            DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] },
                new Color(0.32f, 0.86f, 1f), 3f);
    }
}
