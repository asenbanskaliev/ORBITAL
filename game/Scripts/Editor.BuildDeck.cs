using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private PanelContainer _buildDeck = null!, _buildPopover = null!;
    private Label _buildPopoverTitle = null!, _buildPopoverText = null!;
    private HBoxContainer _buildMenuActions = null!;
    private Button _buildLaunch = null!, _buildHelp = null!, _buildDetails = null!, _buildPopoverClose = null!,
        _buildMenu = null!, _buildStages = null!, _buildStatusButton = null!;
    private enum BuildPopover { Closed, Menu, Help, Details }
    private BuildPopover _buildPopoverMode;
    private bool _stageShelfOpen;
    private string _buildHelpText = string.Empty, _buildDetailsText = string.Empty;

    private void BuildClearDeck()
    {
        _buildDeck = new PanelContainer { Name = "BuildDeck" };
        var compact = BuildDeckStyle("#101d2b", "#43566b", 5);
        compact.ContentMarginLeft = compact.ContentMarginRight = 5;
        compact.ContentMarginTop = compact.ContentMarginBottom = 4;
        _buildDeck.AddThemeStyleboxOverride("panel", compact);
        AddChild(_buildDeck);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 3);
        _buildDeck.AddChild(content);
        _buildStatusButton = BuildDeckButton(content, "BuildStatus", () => ToggleBuildPopover(BuildPopover.Details));
        _buildStatusButton.ClipText = true;
        _buildStatusButton.Flat = true;
        _buildStatusButton.CustomMinimumSize = new Vector2(0, 20);
        _buildStatusButton.AddThemeFontSizeOverride("font_size", 11);
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 3);
        content.AddChild(actions);
        _buildStages = BuildDeckButton(actions, "BuildStages", ToggleStageShelf);
        _buildMenu = BuildDeckButton(actions, "BuildMenu", () => ToggleBuildPopover(BuildPopover.Menu));
        foreach (var icon in new[] { _buildStages, _buildMenu })
        {
            icon.CustomMinimumSize = new Vector2(27, 28);
            icon.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        }
        _buildStages.Text = "▤";
        _buildMenu.Text = "≡";
        _buildLaunch = BuildDeckButton(actions, "BuildLaunch", () =>
        {
            CloseBuildPopover();
            if (!StageDraftActive && !_shop.IsOpen && !_workshopModal.Visible)
                Launch();
        });
        foreach (var (name, fill, border) in new[] { ("normal", "#224968", "#6699bd"), ("hover", "#325f81", "#9ac8e9"), ("pressed", "#183951", "#6699bd") })
        {
            var launchStyle = BuildDeckStyle(fill, border, 0);
            launchStyle.ContentMarginLeft = launchStyle.ContentMarginRight = 4;
            _buildLaunch.AddThemeStyleboxOverride(name, launchStyle);
        }

        _buildPopover = new PanelContainer { Name = "BuildPopover", Visible = false, ZIndex = 5 };
        _buildPopover.AddThemeStyleboxOverride("panel", BuildDeckStyle("#152536", "#67849d", 12));
        AddChild(_buildPopover);
        var pane = new VBoxContainer();
        pane.AddThemeConstantOverride("separation", 5);
        _buildPopover.AddChild(pane);
        var top = new HBoxContainer();
        pane.AddChild(top);
        _buildPopoverTitle = BuildDeckLabel(top, "BuildPopoverTitle", 15, "#f2f7fc");
        _buildPopoverTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _buildPopoverClose = BuildDeckButton(top, "BuildPopoverClose", CloseBuildPopover);
        _buildPopoverClose.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        _buildMenuActions = new HBoxContainer();
        pane.AddChild(_buildMenuActions);
        _buildDetails = BuildDeckButton(_buildMenuActions, "BuildDetails", () => ToggleBuildPopover(BuildPopover.Details));
        _buildHelp = BuildDeckButton(_buildMenuActions, "BuildHelp", () => ToggleBuildPopover(BuildPopover.Help));
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        pane.AddChild(scroll);
        _buildPopoverText = BuildDeckLabel(scroll, "BuildPopoverText", 13, "#e3edf6");
        _buildPopoverText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        GetViewport().SizeChanged += LayoutClearDeck;
        var viewport = GetViewport();
        _buildDeck.TreeExiting += () => viewport.SizeChanged -= LayoutClearDeck;
        _buildDeck.Resized += LayoutBuildPopover;
        LayoutClearDeck();
    }

    private static StyleBoxFlat BuildDeckStyle(string fill, string edge, int shadow) => new()
    {
        BgColor = new Color(fill), BorderColor = new Color(edge),
        BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9,
        CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9,
        ContentMarginLeft = 10, ContentMarginRight = 10,
        ContentMarginTop = 7, ContentMarginBottom = 7,
        ShadowColor = new Color(0, 0, 0, .45f), ShadowSize = shadow, ShadowOffset = new Vector2(0, 4),
    };

    private static Label BuildDeckLabel(Container host, string name, int size, string ink)
    {
        var label = new Label
        {
            Name = name, MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(ink));
        host.AddChild(label);
        return label;
    }

    private Button BuildDeckButton(Container host, string name, Action action)
    {
        var button = new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(0, 28),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += () => action();
        host.AddChild(button);
        return button;
    }

    private void LayoutClearDeck()
    {
        Vector2 view = GetViewportRect().Size;
        const float width = 142;
        _buildDeck.Position = new Vector2(view.X - width - 12, 12);
        _buildDeck.Size = new Vector2(width, 0);
        LayoutBuildPopover();
    }

    private void LayoutBuildPopover()
    {
        if (_buildPopover is null)
            return;
        // La ficha se abre debajo del estado y nunca delante de la nave.
        Rect2 deck = _buildDeck.GetGlobalRect();
        float y = deck.End.Y + 7;
        Vector2 view = GetViewportRect().Size;
        float width = Math.Clamp(view.X * .5f - (float)(GridHalfWidth * PixelsPerUnit) - 25f, 224f, 288f);
        _buildPopover.Position = new Vector2(view.X - width - 12, y);
        _buildPopover.Size = new Vector2(width, _buildPopoverMode == BuildPopover.Menu ? 82
            : Math.Clamp(view.Y - y - 16, 110, 224));
    }

    private void RefreshClearDeck(StructureReport report, string state, string details, string notice, string tutorial, string selectedPart, string keys)
    {
        bool spanish = Localization.Current == Language.Spanish;
        bool sandbox = WorkshopActive;
        string? topError = report.Errors.FirstOrDefault();
        var numbers = spanish ? CultureInfo.GetCultureInfo("es-ES") : CultureInfo.InvariantCulture;
        int count = _vessel.Parts.Count;
        double mass = _vessel.TotalMass;
        int stages = _vessel.Stages.Count;
        string primaryReason = topError ?? details;
        _buildStatusButton.Text = !report.IsValid || _launchSaveRefused
            ? WorkshopText("Revisar nave ›", "Check ship ›")
            : StageDraftActive ? WorkshopText("Borrador de etapas", "Stage draft")
            : sandbox ? WorkshopText("Taller local", "Local workshop")
            : !_vessel.IsFlyable ? WorkshopText("No vuela ›", "Won’t fly ›")
            : notice.Length > 0 ? WorkshopText("Ver aviso ›", "See notice ›")
            : WorkshopText("Lista para lanzar", "Ready to launch");
        _buildStatusButton.TooltipText = state + ": " + primaryReason + (notice.Length == 0 ? "" : "\n" + notice);
        _buildStatusButton.AccessibilityName = _buildStatusButton.Text;
        _buildStatusButton.AccessibilityDescription = _buildStatusButton.TooltipText;
        _buildStatusButton.AddThemeColorOverride("font_color", new Color(report.IsValid && !_launchSaveRefused ? "#e6f4ff" : "#ffd296"));
        _buildStages.AccessibilityName = WorkshopText("Etapas", "Stages");
        _buildStages.TooltipText = WorkshopText("Ver o ensayar etapas (F3)", "View or rehearse stages (F3)");
        _buildMenu.AccessibilityName = WorkshopText("Menú del editor", "Editor menu");
        _buildMenu.TooltipText = WorkshopText("Detalles y ayuda (F4)", "Details and help (F4)");
        _buildStages.Disabled = _shop.IsOpen || _workshopModal.Visible;
        _buildDetails.Text = WorkshopText("Detalles", "Details");
        _buildHelp.Text = WorkshopText("Ayuda", "Help");
        _buildHelp.TooltipText = WorkshopText("Tutorial y atajos (F1)", "Tutorial and shortcuts (F1)");
        _buildDetails.TooltipText = WorkshopText("Pieza y estado (F2)", "Part and status (F2)");
        _buildLaunch.Text = WorkshopText("Lanzar", "Launch");
        _buildLaunch.Disabled = sandbox || StageDraftActive || _shop.IsOpen || _workshopModal.Visible;
        _buildPopoverClose.Text = WorkshopText("Cerrar", "Close");
        _buildHelpText = tutorial + "\n\n" + keys;
        double rated = _vessel.Parts.Where(p => p.Attached && p.IsEngine).Sum(p => p.Definition.Thrust);
        string performance = rated > 0 && mass > 0 ? string.Format(numbers,
            WorkshopText("Empuje nominal total: {0:0.##} tf · E/P nominal a 1 g: {1:0.##}. No es el empuje de la etapa activa.",
                "Total rated thrust: {0:0.##} tf · rated T/W at 1 g: {1:0.##}. Not the active stage thrust."),
            rated, rated / mass) : string.Empty;
        _buildDetailsText = string.Join("\n\n", new[]
        {
            state + ": " + details, notice,
            string.Format(numbers, WorkshopText("Piezas: {0} · Masa: {1:0.##} t · Etapas: {2}", "Parts: {0} · Mass: {1:0.##} t · Stages: {2}"), count, mass, stages),
            selectedPart, performance,
            string.Format(numbers, Localization.Get("editor.status.funds"), _career.Funds, _career.CompletedMissions),
            string.Format(Localization.Get("editor.status.upgrades"), PurchasedUpgradesLine()),
            _cornerJoins.Count == 0 ? "" : string.Format(Localization.Get("editor.structure.cornerAdvice"), _cornerJoins.Count),
        }.Where(value => value.Length > 0).Distinct());
        if (StageDraftActive || _shop.IsOpen || _workshopModal.Visible)
            CloseBuildPopover();
        if (_stageShelfOpen && (_buildStages.Disabled || _shop.IsOpen || _workshopModal.Visible))
            SetStageShelf(false);
        RefreshBuildPopover();
        LayoutClearDeck();
    }

    private void ToggleBuildPopover(BuildPopover choice)
    {
        if (_stageShelfOpen)
            SetStageShelf(false);
        LeaveMountedSelection();
        _buildPopoverMode = _buildPopoverMode == choice ? BuildPopover.Closed : choice;
        RefreshBuildPopover();
        RefreshMountedRotation();
        QueueRedraw();
    }

    private void CloseBuildPopover()
    {
        if (_buildPopoverMode == BuildPopover.Closed)
            return;
        _buildPopoverMode = BuildPopover.Closed;
        RefreshBuildPopover();
        QueueRedraw();
    }

    private void RefreshBuildPopover()
    {
        _buildPopover.Visible = _buildPopoverMode != BuildPopover.Closed;
        if (!_buildPopover.Visible)
            return;
        bool menu = _buildPopoverMode == BuildPopover.Menu;
        bool help = _buildPopoverMode == BuildPopover.Help;
        _buildMenuActions.Visible = menu;
        if (_buildPopoverText.GetParent() is ScrollContainer scroll)
            scroll.Visible = !menu;
        _buildPopoverTitle.Text = menu ? _buildMenu.AccessibilityName : help ? _buildHelp.Text : _buildDetails.Text;
        _buildPopoverText.Text = menu ? string.Empty : help ? _buildHelpText : _buildDetailsText;
        LayoutBuildPopover();
    }

    private void ToggleStageShelf()
    {
        if (!_buildStages.Disabled)
            SetStageShelf(!_stageShelfOpen);
    }

    private void SetStageShelf(bool open)
    {
        if (_stageShelfOpen == open)
            return;
        _stageShelfOpen = open;
        ResetStageSequence();
        _stageDraftSelection = null;
        _previewStageIndex = -1;
        CloseBuildPopover();
        LeaveMountedSelection();
        if (!open && StageDraftActive)
            CancelStageDraft();
        else
            UpdateStatus();
        QueueRedraw();
    }

    private void HandleBuildPopoverInput(InputEvent @event)
    {
        bool inPopover = _buildPopoverMode != BuildPopover.Closed;
        if (!inPopover && !_stageShelfOpen)
            return;
        if (@event is InputEventKey { Pressed: true, Echo: false } dragCancel && dragCancel.Keycode == Key.Escape && _sequenceDragId is not null)
        {
            ClearSequenceDrag();
            RefreshStageSequence(_vessel.Validate());
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is InputEventKey { Pressed: true, Echo: false } key
            && (key.Keycode == Key.Escape || _stageShelfOpen && StageDraftActive && key.Keycode == Key.F3))
        {
            if (_stageShelfOpen)
                SetStageShelf(false);
            else
                CloseBuildPopover();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } mouse
            || _buildDeck.GetGlobalRect().HasPoint(mouse.Position)
            || inPopover && _buildPopover.GetGlobalRect().HasPoint(mouse.Position)
            || _stageShelfOpen && (StageDraftActive && !_sequenceIsRehearsal || _stagePreviewPanel.Visible && _stagePreviewPanel.GetGlobalRect().HasPoint(mouse.Position)
                || _stageDraftPanel.Visible && _stageDraftPanel.GetGlobalRect().HasPoint(mouse.Position)))
            return;
        if (_stageShelfOpen)
            SetStageShelf(false);
        else
            CloseBuildPopover();
        // La primera pulsación sobre el lienzo sólo cierra la ficha, sin colocar ni borrar una pieza.
        float margin = (float)(GridHalfWidth * PixelsPerUnit);
        if (mouse.Position.X >= Origin.X - margin && mouse.Position.X <= Origin.X + margin)
            GetViewport().SetInputAsHandled();
    }
}
