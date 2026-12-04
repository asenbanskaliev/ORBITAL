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
    private Label _buildHeading = null!, _buildMetrics = null!, _buildState = null!,
        _buildMessage = null!, _buildPopoverTitle = null!, _buildPopoverText = null!;
    private Button _buildLaunch = null!, _buildHelp = null!, _buildDetails = null!, _buildPopoverClose = null!;
    private enum BuildPopover { Closed, Help, Details }
    private BuildPopover _buildPopoverMode;
    private string _buildHelpText = string.Empty, _buildDetailsText = string.Empty;

    private void BuildClearDeck()
    {
        _buildDeck = new PanelContainer { Name = "BuildDeck" };
        _buildDeck.AddThemeStyleboxOverride("panel", BuildDeckStyle("#101d2b", "#43566b", 9));
        AddChild(_buildDeck);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 3);
        _buildDeck.AddChild(content);
        _buildHeading = BuildDeckLabel(content, "BuildHeading", 14, "#a9c1d5");
        _buildMetrics = BuildDeckLabel(content, "BuildMetrics", 13, "#ecf4fc");
        _buildState = BuildDeckLabel(content, "BuildState", 15, "#ecf4fc");
        _buildMessage = BuildDeckLabel(content, "BuildMessage", 12, "#dce7f0");
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 6);
        content.AddChild(actions);
        _buildDetails = BuildDeckButton(actions, "BuildDetails", () => ToggleBuildPopover(BuildPopover.Details));
        _buildHelp = BuildDeckButton(actions, "BuildHelp", () => ToggleBuildPopover(BuildPopover.Help));
        _buildLaunch = BuildDeckButton(content, "BuildLaunch", () =>
        {
            CloseBuildPopover();
            if (!StageDraftActive && !_shop.IsOpen && !_workshopModal.Visible)
                Launch();
        });
        _buildLaunch.AddThemeStyleboxOverride("normal", BuildDeckStyle("#224968", "#6699bd", 0));
        _buildLaunch.AddThemeStyleboxOverride("hover", BuildDeckStyle("#325f81", "#9ac8e9", 0));
        _buildLaunch.AddThemeStyleboxOverride("pressed", BuildDeckStyle("#183951", "#6699bd", 0));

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
        float start = Math.Max(Origin.X + (float)(GridHalfWidth * PixelsPerUnit) + 18, view.X - 300);
        float width = Math.Max(0, view.X - start - 12);
        // En una ventana estrecha se conserva una zona útil junto a la rejilla.
        if (width < 195)
        {
            width = Math.Min(195, view.X * .33f);
            start = view.X - width - 8;
        }
        _buildDeck.Position = new Vector2(start, 12);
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
        _buildPopover.Position = new Vector2(deck.Position.X, y);
        _buildPopover.Size = new Vector2(deck.Size.X, Math.Clamp(GetViewportRect().Size.Y - y - 16, 110, 224));
    }

    private void RefreshClearDeck(StructureReport report, string state, string details, string notice, string tutorial, string selectedPart, string keys)
    {
        bool spanish = Localization.Current == Language.Spanish;
        bool sandbox = WorkshopActive;
        string? topError = report.Errors.FirstOrDefault();
        _buildHeading.Text = WorkshopText("Resumen de la nave", "Ship summary");
        var numbers = spanish ? CultureInfo.GetCultureInfo("es-ES") : CultureInfo.InvariantCulture;
        int count = _vessel.Parts.Count;
        double mass = _vessel.TotalMass;
        int stages = _vessel.Stages.Count;
        string partsWord = count == 1 ? WorkshopText("pieza", "part") : WorkshopText("piezas", "parts");
        string stagesWord = stages == 1 ? WorkshopText("etapa", "stage") : WorkshopText("etapas", "stages");
        _buildMetrics.Text = string.Format(numbers, "{0} {1} · {2:0.##} t · {3} {4}", count, partsWord, mass, stages, stagesWord);
        _buildState.Text = state;
        _buildState.AddThemeColorOverride("font_color", new Color(report.IsValid && !_launchSaveRefused ? "#e6f4ff" : "#ffd296"));
        string primaryReason = topError ?? details;
        string shortReason = notice.Length > 0 && !string.Equals(primaryReason, notice, StringComparison.Ordinal)
            ? primaryReason + "\n" + notice : primaryReason;
        _buildMessage.Text = shortReason;
        _buildMessage.TooltipText = details;
        _buildMessage.MouseFilter = Control.MouseFilterEnum.Pass;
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
            state + ": " + details, notice, selectedPart, performance,
            string.Format(numbers, Localization.Get("editor.status.funds"), _career.Funds, _career.CompletedMissions),
            string.Format(Localization.Get("editor.status.upgrades"), PurchasedUpgradesLine()),
            _cornerJoins.Count == 0 ? "" : string.Format(Localization.Get("editor.structure.cornerAdvice"), _cornerJoins.Count),
        }.Where(value => value.Length > 0).Distinct());
        if (StageDraftActive || _shop.IsOpen || _workshopModal.Visible)
            CloseBuildPopover();
        RefreshBuildPopover();
        LayoutClearDeck();
    }

    private void ToggleBuildPopover(BuildPopover choice)
    {
        _buildPopoverMode = _buildPopoverMode == choice ? BuildPopover.Closed : choice;
        RefreshBuildPopover();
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
        bool help = _buildPopoverMode == BuildPopover.Help;
        _buildPopoverTitle.Text = help ? _buildHelp.Text : _buildDetails.Text;
        _buildPopoverText.Text = help ? _buildHelpText : _buildDetailsText;
    }

    private void HandleBuildPopoverInput(InputEvent @event)
    {
        if (_buildPopoverMode == BuildPopover.Closed)
            return;
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            CloseBuildPopover();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } mouse
            || _buildDeck.GetGlobalRect().HasPoint(mouse.Position) || _buildPopover.GetGlobalRect().HasPoint(mouse.Position))
            return;
        CloseBuildPopover();
        // La primera pulsación sobre el lienzo sólo cierra la ficha, sin colocar ni borrar una pieza.
        float margin = (float)(GridHalfWidth * PixelsPerUnit);
        if (mouse.Position.X >= Origin.X - margin && mouse.Position.X <= Origin.X + margin)
            GetViewport().SetInputAsHandled();
    }
}
