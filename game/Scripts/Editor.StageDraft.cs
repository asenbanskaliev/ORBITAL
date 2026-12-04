using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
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
    private VBoxContainer _stageShelf = null!;
    private ScrollContainer _stageDraftScroll = null!;
    private Label _stageDraftInfo = null!;
    private HBoxContainer _stageDraftActions = null!;
    private Button _stageDraftEarlier = null!;
    private Button _stageDraftLater = null!;
    private Button _stageDraftUndo = null!;
    private Button _stageDraftKeep = null!;
    private Button _stageDraftStep = null!;
    private Button _stageDraftFlyPractice = null!;
    private Button _stageDraftFreeFlight = null!;
    private PracticeVirtualStageFlight? _stageDraftFlight;
    private Label _stageDraftStepResult = null!;
    private Label _stageLaunchModes = null!;
    private int _stageDraftStepIndex = -1;
    private HashSet<int> _stageDraftCuedParts = new();
    private Button _stageDraftAutomatic = null!;
    private BlueprintStageDraft? _savedStageDraft;
    private bool StageDraftActive => _stageDraft is not null;

    private void BuildStageDraft()
    {
        _stageDraftPanel = new PanelContainer { Visible = false };
        var surface = new StyleBoxFlat
        {
            BgColor = new Color("#111e29"),
            BorderColor = new Color("#385263"),
            BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1, BorderWidthLeft = 1,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 8, ContentMarginBottom = 8,
        };
        _stageDraftPanel.AddThemeStyleboxOverride("panel", surface);
        var frame = new VBoxContainer();
        frame.AddThemeConstantOverride("separation", 6);
        var header = new VBoxContainer();
        var column = new VBoxContainer();
        var footer = new VBoxContainer();
        var saveRow = new HBoxContainer();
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
        _stageDraftKeep = DraftButton("StageDraftKeep", KeepStageDraft);
        _stageDraftStep = DraftButton("StageDraftStep", AdvanceStageDraft);
        _stageDraftFlyPractice = DraftButton("StageDraftFlyPractice", OpenStageDraftFlight);
        _stageDraftFreeFlight = DraftButton("StageDraftFreeFlight", OpenFreeStageFlight);
        _stageDraftStepResult = new Label
        {
            Name = "StageDraftStepResult", Visible = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _stageDraftStepResult.AddThemeFontSizeOverride("font_size", 14);
        _stageDraftStepResult.AddThemeColorOverride("font_color", new Color(0.39f, 0.96f, 0.74f));
        _stageDraftAutomatic = DraftButton("StageDraftAutomatic", KeepAutomaticPlan);
        _stageLaunchModes = new Label
        {
            Name = "StageLaunchModes",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _stageLaunchModes.AddThemeFontSizeOverride("font_size", 13);
        _stageDraftActions.AddChild(_stageDraftEarlier);
        _stageDraftActions.AddChild(_stageDraftLater);
        _stageDraftActions.AddChild(_stageDraftUndo);
        BuildStageSequence(header, column, footer);
        saveRow.AddChild(_stageDraftToggle);
        saveRow.AddChild(_stageDraftKeep);
        saveRow.AddChild(_stageDraftAutomatic);
        footer.AddChild(saveRow);
        foreach (Button button in new[] { _stageDraftToggle, _stageDraftKeep, _stageDraftAutomatic })
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.AddChild(_stageDraftInfo);
        column.AddChild(_stageDraftActions);
        column.AddChild(_stageDraftStep);
        column.AddChild(_stageDraftStepResult);
        column.AddChild(_stageDraftFlyPractice);
        column.AddChild(_stageLaunchModes);
        column.AddChild(_stageDraftFreeFlight);
        column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _stageDraftScroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
        };
        _stageDraftScroll.AddChild(column);
        frame.AddChild(header);
        frame.AddChild(_stageDraftScroll);
        frame.AddChild(footer);
        _stageDraftPanel.AddChild(frame);
        _stageShelf = new VBoxContainer { Name = "StageShelf", MouseFilter = Control.MouseFilterEnum.Ignore };
        _stageShelf.AddThemeConstantOverride("separation", 6);
        _stageShelf.AddChild(_stageDraftPanel);
        AddChild(_stageShelf);
        column.MinimumSizeChanged += () => LayoutStageDraft(GetViewportRect().Size);
    }

    private static Button DraftButton(string name, System.Action action)
    {
        var button = new Button { Name = name, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += () => action();
        return button;
    }

    private void LayoutStageDraft(Vector2 viewport)
    {
        float width = System.Math.Clamp(viewport.X * 0.5f - (float)(GridHalfWidth * PixelsPerUnit) - 25f, 224f, 332f);
        // Un solo contenedor ordena los paneles después de medir su tamaño real.
        // Así un cambio de texto, idioma o etapa no deja botones tapados.
        float top = _buildDeck.GetGlobalRect().End.Y + 10f;
        float limit = System.Math.Max(110f, viewport.Y - top - 184f);
        // Cabecera y navegación fijas, solo se desplaza el contenido.
        float wanted = _stageDraftScroll.GetChild<Control>(0).GetCombinedMinimumSize().Y + 10f;
        float contentHeight = System.Math.Clamp(wanted, 64f, System.Math.Min(limit, 430f));
        if (System.Math.Abs(_stageDraftScroll.CustomMinimumSize.Y - contentHeight) > 1f)
            _stageDraftScroll.CustomMinimumSize = new Vector2(0, contentHeight);
        _stageShelf.Position = new Vector2(viewport.X - width - 12f, top);
        _stageShelf.Size = new Vector2(width, 0f);
    }

    private void ToggleStageDraft()
    {
        if (StageDraftActive)
        {
            CancelStageDraft();
            return;
        }
        if (WorkshopActive || _shop.IsOpen || _vessel.Stages.Count < 2 || !_vessel.Validate().IsValid)
            return;

        _stageShelfOpen = true;
        LeaveMountedSelection();
        _stageDraft = _vessel.Stages
            .SelectMany(stage => stage.Parts.Where(p => p.Attached).Select(p => (p.Id, stage.Index)))
            .ToDictionary(entry => entry.Id, entry => entry.Index);
        if (_savedStageDraft is { } saved)
        {
            foreach (var (partId, target) in saved.TargetByRuntimePart)
            {
                if (!_stageDraft.ContainsKey(partId) || target >= _vessel.Stages.Count)
                {
                    _notice = Localization.Get("editor.stageDraft.stale");
                    CancelStageDraft();
                    return;
                }
                _stageDraft[partId] = target;
            }
        }
        UpdateStatus();
        QueueRedraw();
    }

    private void CancelStageDraft()
    {
        _stageDraft = null;
        _sequenceFeedback = string.Empty;
        ClearSequenceDrag();
        _stageDraftSelection = null;
        _stageDraftPrevious = null;
        ResetStageDraftStep();
        UpdateStatus();
        QueueRedraw();
    }

    private void MoveDraftStage(int direction)
    {
        if (_stageDraftSelection is { } selected)
            MoveDraftTo(StageAssignment(selected) + direction);
    }

    private void MoveDraftTo(int target)
    {
        if (_sequenceIsRehearsal || _stageDraft is not { } assignments || _stageDraftSelection is not { } selected
            || !assignments.TryGetValue(selected.Id, out int previous) || target == previous
            || target < 0 || target >= _vessel.Stages.Count)
            return;
        _stageDraftPrevious = (selected.Id, previous);
        assignments[selected.Id] = target;
        _sequenceFeedback = StageText($"Movido a etapa {target + 1}. Puedes deshacerlo.", $"Moved to stage {target + 1}. You can undo it.");
        ResetStageDraftStep();
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private void UndoDraftStage()
    {
        if (_stageDraft is not { } assignments || _stageDraftPrevious is not { } edit)
            return;
        assignments[edit.PartId] = edit.Before;
        _sequenceFeedback = StageText("Orden anterior restaurado.", "Previous order restored.");
        ResetStageDraftStep();
        _stageDraftPrevious = null;
        _stageDraftSelection = _vessel.Parts.First(p => p.Id == edit.PartId);
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private void UpdateStageDraft(StructureReport report)
    {
        bool eligible = report.IsValid && _vessel.Stages.Count > 1;
        bool workshopFlight = WorkshopActive && report.IsValid && _vessel.HasAttachedEngine;
        _stageDraftPanel.Visible = _stageShelfOpen;
        _constructionUndoButton.Visible = !StageDraftActive;
        _stageDraftInfo.Visible = eligible && StageDraftActive && !_sequenceIsRehearsal;
        _stageDraftActions.Visible = _stageDraftInfo.Visible;
        _stageDraftStep.Visible = false;
        _stageDraftFlyPractice.Visible = _sequenceIsRehearsal && StageDraftActive;
        _stageDraftFreeFlight.Visible = _sequenceIsRehearsal && !StageDraftActive && (eligible || workshopFlight) && _vessel.Parts.Any(p => p.Attached && p.IsEngine);
        _stageDraftFreeFlight.Text = Localization.Get(_savedStageDraft is not null && !WorkshopActive
            ? "editor.stageDraft.testSavedOrder" : "editor.stageDraft.freeFlight");
        _stageDraftFreeFlight.TooltipText = Localization.Get("editor.stageDraft.freeFlightHint");
        _stageLaunchModes.Visible = false;
        _stageLaunchModes.Text = Localization.Get("editor.stageDraft.normalScope") + "\n" +
            Localization.Get(_savedStageDraft is null ? "editor.stageDraft.freeAutomaticScope" : "editor.stageDraft.freeSavedScope");
        _stageDraftFlyPractice.Text = Localization.Current == Language.English
            ? "Practice the draft (isolated)" : "Practicar el borrador (aislado)";
        _stageDraftStepResult.Visible = false;
        _stageDraftStep.Text = Localization.Get(_stageDraftStepIndex == _vessel.Stages.Count - 1
            ? "editor.stageDraft.restartSteps" : "editor.stageDraft.step");
        _stageDraftToggle.Visible = !_sequenceIsRehearsal && eligible && !WorkshopActive;
        _stageDraftToggle.Text = StageDraftActive ? StageText("Cancelar", "Cancel") : StageText("Personalizar", "Customize");
        _stageDraftToggle.TooltipText = StageText("Editar solo el borrador, sin cambiar el vuelo", "Edit the draft only, without changing flight");
        _stageDraftKeep.Text = StageText("Guardar borrador", "Save draft");
        _stageDraftKeep.Visible = _stageDraftInfo.Visible;
        _stageDraftKeep.Disabled = DraftChanges().Count == 0;
        _stageDraftAutomatic.Text = Localization.Get("editor.stageDraft.automatic");
        _stageDraftAutomatic.Visible = !_sequenceIsRehearsal && !StageDraftActive && _savedStageDraft is not null;
        _stageDraftAutomatic.Text = StageText("Automático", "Automatic");
        _stageDraftEarlier.Text = StageText("Subir", "Move up");
        _stageDraftEarlier.TooltipText = StageText("Subir una etapa (↑)", "Move up one stage (↑)");
        _stageDraftLater.Text = StageText("Bajar", "Move down");
        _stageDraftLater.TooltipText = StageText("Bajar una etapa (↓)", "Move down one stage (↓)");
        _stageDraftUndo.Text = StageText("Deshacer", "Undo");
        _stageDraftUndo.Disabled = _stageDraftPrevious is null;
        RefreshStageSequence(report);
        LayoutStageDraft(GetViewportRect().Size);
        if (_stageDraft is not { } assignments)
            return;

        string selected = Localization.Get("editor.stageDraft.pick");
        int draft = -1;
        if (_stageDraftSelection is { } part)
        {
            draft = assignments[part.Id];
            selected = StageText($"{part.Definition.DisplayName} · real {part.StageIndex + 1} · borrador {draft + 1}",
                $"{part.Definition.DisplayName} · live {part.StageIndex + 1} · draft {draft + 1}");
        }
        _stageDraftEarlier.Disabled = draft < 1;
        _stageDraftLater.Disabled = draft < 0 || draft + 1 >= _vessel.Stages.Count;
        _stageDraftInfo.Text = selected;
    }

    private void OpenStageDraftFlight()
    {
        if (_stageDraftFlight is not null || _stageDraft is not { } assignments ||
            !_vessel.Validate().IsValid || _vessel.Stages.Count < 2)
            return;
        ShowStageFlight(assignments, freeFlight: false);
    }

    private void OpenFreeStageFlight()
    {
        if (_stageDraftFlight is not null || StageDraftActive || _shop.IsOpen ||
            !_vessel.Validate().IsValid || _vessel.Stages.Count < (WorkshopActive ? 1 : 2))
            return;
        var assignments = _vessel.Stages.SelectMany(stage =>
            stage.Parts.Where(p => p.Attached).Select(p => (p.Id, stage.Index)))
            .ToDictionary(entry => entry.Id, entry => entry.Index);
        if (_savedStageDraft is { } saved)
        {
            foreach (var (id, target) in saved.TargetByRuntimePart)
            {
                if (!assignments.ContainsKey(id) || target < 0 || target >= _vessel.Stages.Count)
                {
                    _notice = Localization.Get("editor.stageDraft.stale");
                    UpdateStatus();
                    return;
                }
                assignments[id] = target;
            }
        }
        ShowStageFlight(assignments, freeFlight: true);
    }

    private void ShowStageFlight(Dictionary<int, int> assignments, bool freeFlight)
    {
        var flight = new PracticeVirtualStageFlight { Name = "PracticeVirtualStageFlight" };
        flight.Configure(_vessel, assignments, freeFlight);
        flight.Exited = () => _stageDraftFlight = null;
        _stageDraftFlight = flight;
        AddChild(flight);
    }

    private void ResetStageDraftStep()
    {
        _stageDraftStepIndex = -1;
        _stageDraftCuedParts.Clear();
        _stageDraftStepResult.Text = string.Empty;
    }

    private void AdvanceStageDraft()
    {
        if (_stageDraft is not { } assignments || _shop.IsOpen)
            return;
        if (_stageDraftStepIndex == _vessel.Stages.Count - 1)
        {
            ResetStageDraftStep();
        }
        else
        {
            ++_stageDraftStepIndex;
            // Rehearsal actions are canvas cues only. A scheduled separator
            // flashes like an engine; it never detaches a structural group.
            var parts = _vessel.Parts.Where(p => p.Attached && (p.IsEngine || p.Definition.IsDecoupler) &&
                assignments.TryGetValue(p.Id, out int step) && step == _stageDraftStepIndex).ToArray();
            _stageDraftCuedParts = parts.Select(p => p.Id).ToHashSet();
            string names = parts.Length == 0 ? Localization.Get("editor.stageDraft.noCues")
                : string.Join(", ", parts.Take(2).Select(p => p.Definition.DisplayName));
            if (parts.Length > 2)
                names += $" (+{parts.Length - 2})";
            _stageDraftStepResult.Text = string.Format(Localization.Get("editor.stageDraft.stepResult"), _stageDraftStepIndex + 1, names);
        }
        UpdateStageDraft(_vessel.Validate());
        QueueRedraw();
    }

    private Dictionary<int, int> DraftChanges()
        => _stageDraft is { } assignments
            ? _vessel.Parts.Where(p => p.Attached && assignments.TryGetValue(p.Id, out int target) && target != p.StageIndex)
                .ToDictionary(p => p.Id, p => assignments[p.Id])
            : new Dictionary<int, int>();

    private void KeepStageDraft()
    {
        if (!StageDraftActive || _shop.IsOpen)
            return;
        try
        {
            _savedStageDraft = VesselDesignStore.SaveStageDraft(_vessel, _designPath, DraftChanges(), _savedStageDraft);
            _constructionUndo = null;
            _notice = Localization.Get("editor.stageDraft.kept");
            CancelStageDraft();
        }
        catch (System.Exception error) when (error is DesignException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            _notice = string.Format(Localization.Get("editor.notice.designSaveFailed"), error.Message);
            UpdateStatus();
        }
    }

    private void KeepAutomaticPlan()
    {
        if (_savedStageDraft is null || StageDraftActive || _shop.IsOpen)
            return;
        try
        {
            // Drop only the proposal; visual opt-ins remain in the ordinary writer.
            // PlayerFile retains the preceding generation.
            VesselDesignStore.Save(_vessel, _designPath);
            _savedStageDraft = null;
            _constructionUndo = null;
            _notice = Localization.Get("editor.stageDraft.automaticKept");
        }
        catch (System.Exception error) when (error is DesignException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            _notice = string.Format(Localization.Get("editor.notice.designSaveFailed"), error.Message);
        }
        UpdateStatus();
    }

    private bool HandleStageDraftInput(InputEvent input)
    {
        if (_stageDraftFlight is not null)
        {
            GetViewport().SetInputAsHandled();
            return true;
        }
        if (!_stageShelfOpen)
            return false;
        if (input is InputEventKey { Pressed: true, Echo: false } stroke)
        {
            if (HandleStageSequenceKeys(stroke))
            {
                GetViewport().SetInputAsHandled();
                return true;
            }
            if (stroke.Keycode == Key.F3) SetStageShelf(false);
            else if (stroke.Keycode == Key.Escape) SetStageShelf(false);
            else if (stroke.Keycode == Key.Tab) return false;
            GetViewport().SetInputAsHandled();
            return true;
        }
        if (!StageDraftActive)
            return false;
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            CancelStageDraft();
        }
        else if (!_sequenceIsRehearsal && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse)
        {
            var part = PartAt(ToGrid(mouse.Position));
            _sequenceGroupSelection.Clear();
            _sequenceFeedback = string.Empty;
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
        DrawStageSequenceOutline(corners, partId);
    }
}
