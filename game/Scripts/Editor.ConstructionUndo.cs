using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Editor
{
    // One edit, this scene only. Do not copy player files, career, launch or
    // flight state, and never write the snapshot to disk.
    private sealed record ConstructionSnapshot(Vessel Model, string[] TutorialSteps, int PreviewStage);
    private ConstructionSnapshot? _constructionUndo;
    private Button _constructionUndoButton = null!;

    private void BuildConstructionUndo()
    {
        _constructionUndoButton = new Button
        {
            Name = "ConstructionUndo",
            Disabled = true,
            FocusMode = Control.FocusModeEnum.None, // Enter remains the launch shortcut.
            Size = new Vector2(192, 34),
        };
        _constructionUndoButton.Pressed += UndoConstructionEdit;
        AddChild(_constructionUndoButton);
    }

    private void LayoutConstructionUndo(Vector2 viewport)
        => _constructionUndoButton.Position = new Vector2(viewport.X - 204f, viewport.Y - 180f);

    private void RefreshConstructionUndo()
    {
        _constructionUndoButton.Text = Localization.Get("editor.constructionUndo.button");
        _constructionUndoButton.Disabled = _constructionUndo is null;
    }

    private void RememberConstructionEdit()
    {
        _constructionUndo = new ConstructionSnapshot(
            _vessel.Clone(),
            _buildTutorial.Steps.Where(s => _buildTutorial.IsCompleted(s.Id)).Select(s => s.Id).ToArray(),
            _previewStageIndex);
    }

    private void UndoConstructionEdit()
    {
        if (_constructionUndo is not { } prior || _shop.IsOpen)
            return;

        _constructionUndo = null;
        _vessel = prior.Model;
        _previewStageIndex = prior.PreviewStage;
        _buildTutorial = BuildTutorial.Create();
        foreach (string step in prior.TutorialSteps)
            _buildTutorial.TryComplete(step);

        // A tutorial completion already recorded for the player is not revoked.
        _notice = Localization.Get("editor.constructionUndo.restored");
        UpdateStatus();
        QueueRedraw();
    }
}
