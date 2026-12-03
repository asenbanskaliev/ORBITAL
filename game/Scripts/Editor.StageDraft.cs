using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    // Private to this editor session: never used by Vessel or any serializer.
    private Dictionary<int, int>? _stageDraft;
    private PartInstance? _stageDraftSelection;
    private (int PartId, int Before)? _stageDraftPrevious;
    private PanelContainer _stageDraftPanel = null!;
    private Button _stageDraftToggle = null!;
    private Label _stageDraftInfo = null!;
    private HBoxContainer _stageDraftActions = null!;
    private Button _stageDraftEarlier = null!;
    private Button _stageDraftLater = null!;
    private Button _stageDraftUndo = null!;
    private bool StageDraftActive => _stageDraft is not null;

    private void BuildStageDraft()
    {
        _stageDraftPanel = new PanelContainer { Visible = false };
        var surface = new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.08f, 0.15f, 0.97f),
            BorderColor = new Color(0.53f, 0.36f, 0.72f),
            BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1, BorderWidthLeft = 1,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 8, ContentMarginBottom = 8,
        };
        _stageDraftPanel.AddThemeStyleboxOverride("panel", surface);
        var column = new VBoxContainer();
        _stageDraftToggle = DraftButton("StageDraftToggle", ToggleStageDraft);
        _stageDraftInfo = new Label
        {
            Name = "StageDraftInfo", Visible = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _stageDraftInfo.AddThemeFontSizeOverride("font_size", 14);
        _stageDraftActions = new HBoxContainer { Visible = false };
        _stageDraftEarlier = DraftButton("StageDraftEarlier", () => MoveDraftStage(-1));
        _stageDraftLater = DraftButton("StageDraftLater", () => MoveDraftStage(1));
        _stageDraftUndo = DraftButton("StageDraftUndo", UndoDraftStage);
        _stageDraftActions.AddChild(_stageDraftEarlier);
        _stageDraftActions.AddChild(_stageDraftLater);
        _stageDraftActions.AddChild(_stageDraftUndo);
        column.AddChild(_stageDraftToggle);
        column.AddChild(_stageDraftInfo);
        column.AddChild(_stageDraftActions);
        _stageDraftPanel.AddChild(column);
        AddChild(_stageDraftPanel);
    }

    private static Button DraftButton(string name, System.Action action)
    {
        var button = new Button { Name = name, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += () => action();
        return button;
    }

    private void LayoutStageDraft(Vector2 viewport)
    {
        float width = System.Math.Clamp(viewport.X * 0.5f - (float)(GridHalfWidth * PixelsPerUnit) - 25f, 260f, 375f);
        _stageDraftPanel.Position = new Vector2(viewport.X - width - 12f, viewport.Y - (StageDraftActive ? 335f : 226f));
        _stageDraftPanel.Size = new Vector2(width, 0f);
    }

    private void ToggleStageDraft()
    {
        if (StageDraftActive)
        {
            CancelStageDraft();
            return;
        }
        if (_shop.IsOpen || _vessel.Stages.Count < 2 || !_vessel.Validate().IsValid)
            return;

        _stageDraft = _vessel.Stages
            .SelectMany(stage => stage.Parts.Where(p => p.Attached).Select(p => (p.Id, stage.Index)))
            .ToDictionary(entry => entry.Id, entry => entry.Index);
        UpdateStatus();
        QueueRedraw();
    }

    private void CancelStageDraft()
    {
        _stageDraft = null;
        _stageDraftSelection = null;
        _stageDraftPrevious = null;
        UpdateStatus();
        QueueRedraw();
    }

    private void MoveDraftStage(int direction)
    {
        if (_stageDraft is not { } assignments || _stageDraftSelection is not { } selected)
            return;
        int previous = assignments[selected.Id];
        int next = previous + direction;
        if (next < 0 || next >= _vessel.Stages.Count)
            return;

        _stageDraftPrevious = (selected.Id, previous);
        assignments[selected.Id] = next;
        UpdateStageDraft(_vessel.Validate());
    }

    private void UndoDraftStage()
    {
        if (_stageDraft is not { } assignments || _stageDraftPrevious is not { } edit)
            return;
        assignments[edit.PartId] = edit.Before;
        _stageDraftPrevious = null;
        _stageDraftSelection = _vessel.Parts.First(p => p.Id == edit.PartId);
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private void UpdateStageDraft(StructureReport report)
    {
        bool eligible = report.IsValid && _vessel.Stages.Count > 1;
        _stageDraftPanel.Visible = eligible;
        _constructionUndoButton.Visible = !StageDraftActive;
        _stageDraftInfo.Visible = eligible && StageDraftActive;
        _stageDraftActions.Visible = _stageDraftInfo.Visible;
        _stageDraftToggle.Text = Localization.Get(StageDraftActive ? "editor.stageDraft.cancel" : "editor.stageDraft.open");
        _stageDraftEarlier.Text = Localization.Get("editor.stageDraft.earlier");
        _stageDraftLater.Text = Localization.Get("editor.stageDraft.later");
        _stageDraftUndo.Text = Localization.Get("editor.stageDraft.undo");
        _stageDraftUndo.Disabled = _stageDraftPrevious is null;
        LayoutStageDraft(GetViewportRect().Size);
        if (_stageDraft is not { } assignments)
            return;

        string selected = Localization.Get("editor.stageDraft.pick");
        int draft = -1;
        if (_stageDraftSelection is { } part)
        {
            draft = assignments[part.Id];
            selected = string.Format(Localization.Get("editor.stageDraft.selected"), part.Definition.DisplayName,
                part.StageIndex + 1, draft + 1);
        }
        _stageDraftEarlier.Disabled = draft < 1;
        _stageDraftLater.Disabled = draft < 0 || draft + 1 >= _vessel.Stages.Count;
        _stageDraftInfo.Text = Localization.Get("editor.stageDraft.scope") + "\n" + selected;
    }

    private bool HandleStageDraftInput(InputEvent input)
    {
        if (!StageDraftActive)
            return false;
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            CancelStageDraft();
        }
        else if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse)
        {
            var part = PartAt(ToGrid(mouse.Position));
            _stageDraftSelection = part is not null && (part.IsEngine || part.Definition.IsDecoupler) ? part : null;
            UpdateStageDraft(_vessel.Validate());
            QueueRedraw();
        }
        // While rehearsing, a canvas click selects; Enter/Delete/F5 do not
        // launch, modify or save the blueprint behind the rehearsal.
        GetViewport().SetInputAsHandled();
        return true;
    }

    private void DrawStageDraftSelection(Vector2[] corners, int partId)
    {
        if (StageDraftActive && _stageDraftSelection?.Id == partId)
            DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] },
                new Color(0.82f, 0.54f, 1f), 3f);
    }
}
