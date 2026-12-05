using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private PanelContainer _editorDeck = null!;
    private PanelContainer _editorDetails = null!;
    private VBoxContainer _editorDeckColumn = null!;
    private Button _editorLaunch = null!;
    private Button _editorStages = null!;
    private Button _editorMenu = null!;
    private Button _editorBrief = null!;
    private Label _editorReason = null!;
    private Label _editorStageList = null!;
    private bool _editorShowsStages;

    private string DeckText(string es, string en) => Localization.Current == Language.Spanish ? es : en;

    private void BuildCompactDeck()
    {
        _editorDeck = DeckPanel("EditorCompactDeck");
        _editorDeckColumn = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _editorDeck.AddChild(_editorDeckColumn);
        var buttons = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _editorDeckColumn.AddChild(buttons);
        _editorLaunch = DeckButton(buttons, "EditorLaunch", "", () =>
        {
            if (!_shop.IsOpen)
                Launch();
        });
        _editorStages = DeckButton(buttons, "EditorStages", "", () => ToggleEditorDetails(true));
        _editorStages.Icon = GD.Load<Texture2D>("res://Assets/Editor/toolbar-stages.svg");
        _editorMenu = DeckButton(buttons, "EditorMenu", "", ToggleEditorUtility);
        _editorMenu.Icon = GD.Load<Texture2D>("res://Assets/Editor/toolbar-menu.svg");
        _editorBrief = new Button
        {
            Name = "EditorReadiness",
            Alignment = HorizontalAlignment.Left,
        };
        _editorBrief.AddThemeFontSizeOverride("font_size", 13);
        _editorBrief.Pressed += ToggleQuickReview;
        _editorDeckColumn.AddChild(_editorBrief);

        _editorDetails = DeckPanel("EditorDetailsPanel");
        _editorDetails.Visible = false;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _editorDetails.AddChild(scroll);
        var rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(rows);
        _editorReason = DeckReadout();
        _editorReason.Name = "EditorReadinessReason";
        rows.AddChild(_editorReason);
        _status = DeckReadout();
        _editorStageList = DeckReadout();
        _editorStageList.AddThemeFontSizeOverride("font_size", 12);
        rows.AddChild(_status);
        BuildAerodynamicReadout(rows);
        rows.AddChild(_editorStageList);
        BuildQuickReview();
        BuildEditorUtility();
        GetViewport().SizeChanged += LayoutCompactDeck;
        GetViewport().SizeChanged += LayoutEditorPalette;
        _editorDeck.Resized += LayoutCompactDeck;
        LayoutCompactDeck();
    }

    private PanelContainer DeckPanel(string name)
    {
        var panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Stop };
        var surface = new StyleBoxFlat
        {
            BgColor = new Color(0.055f, 0.086f, 0.133f, 0.98f),
            BorderColor = new Color(0.28f, 0.47f, 0.63f),
        };
        surface.SetCornerRadiusAll(6);
        surface.SetBorderWidthAll(1);
        surface.ContentMarginTop = surface.ContentMarginBottom = 5;
        surface.ContentMarginLeft = surface.ContentMarginRight = 5;
        panel.AddThemeStyleboxOverride("panel", surface);
        AddChild(panel);
        return panel;
    }

    private static Button DeckButton(HBoxContainer parent, string name, string text, System.Action action)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(26, 32) };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    private static Label DeckReadout()
    {
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    private void LayoutCompactDeck()
    {
        Vector2 size = GetViewportRect().Size;
        float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
        float free = size.X - gridRight - 20;
        float panelWidth = Mathf.Clamp(free, 138, 300);
        _editorDeck.Position = new Vector2(Mathf.Max(8, size.X - 12 - _editorDeck.Size.X), 12);
        _editorDetails.Position = new Vector2(size.X - 12 - panelWidth, _editorDeck.Position.Y + _editorDeck.Size.Y + 8);
        float available = Mathf.Max(56, size.Y - _editorDetails.Position.Y - 12);
        float desired = _editorShowsStages ? Mathf.Clamp(22 + 24 * _visibleStageRows, 65, 220) : 300;
        _editorDetails.Size = new Vector2(panelWidth, Mathf.Min(desired, available));
        LayoutQuickReview();
        LayoutEditorUtility();
    }

    private void ToggleEditorDetails(bool stages)
    {
        if (_shop.IsOpen)
            return;
        _editorReview.Hide();
        CloseEditorUtility();
        bool open = !_editorDetails.Visible || _editorShowsStages != stages;
        _editorShowsStages = stages;
        _editorReason.Visible = _status.Visible = !stages;
        _editorAeroReadout.Visible = !stages;
        if (open && !stages)
            _editorAeroReadout.Text = FormatAerodynamicReadout(_vessel);
        _editorStageList.Visible = stages;
        _editorDetails.Visible = open;
        LayoutCompactDeck();
    }

    private void UpdateCompactDeck(StructureReport report, string details)
    {
        _editorLaunch.Text = DeckText("Lanzar", "Launch");
        _editorLaunch.TooltipText = report.IsValid ? details : DeckText("Revisa la estructura", "Check the structure");
        RefreshEditorUtilityText();
        UpdateEditorReadiness(report, details);
        if (_editorDetails.Visible && !_editorShowsStages)
            _editorAeroReadout.Text = FormatAerodynamicReadout(_vessel);

        var stages = DesignStageAnalysis.Evaluate(_vessel);
        _firstStageBalance = stages.FirstOrDefault(s => s.Index == 0) is { MassAtIgnition: > 0 } initial
            ? initial : null;
        string header = DeckText("Etapas · Δv / E/P", "Stages · Δv / T/W");
        string[] lines = stages.Select(stage =>
            string.Format(DeckText("E{0}: {1:0} m/s · {2:0.00}×{3}", "S{0}: {1:0} m/s · {2:0.00}×{3}"),
                stage.Index + 1, stage.DeltaV, stage.ThrustToWeightAtOneG,
                stage.NeedsUpperLiquid || stage.CoveredEngines > 0 ? " !" : "")).ToArray();
        _editorStageList.MouseFilter = Control.MouseFilterEnum.Pass;
        _editorStageList.TooltipText = DeckText(
            "Δv ideal y empuje/peso a 1 g, reservando el combustible de cada etapa; sin pérdidas ni impulso de separación. ! Motor tapado o alimentación desde etapa superior.",
            "Ideal Δv and thrust/weight at 1 g, reserving each stage's fuel; excludes losses and separation impulse. ! Covered engine or upper-stage fuel.")
            + "\n" + string.Join("\n", stages.Select(s =>
                string.Format(DeckText("E{0}: {1} piezas · {2:0.##} t al encender · {3:0.#} s · desalineación {4}",
                    "S{0}: {1} parts · {2:0.##} t at ignition · {3:0.#} s · offset {4}"),
                    s.Index + 1, s.Parts, s.MassAtIgnition, s.BurnSeconds,
                    s.ThrustOffset is double offset ? $"{offset:0.##} m" : "—")));
        _editorStageList.AccessibilityName = _editorStageList.TooltipText;
        _visibleStageRows = 1 + Mathf.Max(1, lines.Length);
        _editorStageList.Text = header + "\n" + (lines.Length == 0
            ? DeckText("Sin etapas para mostrar.", "No stages to show.")
            : string.Join("\n", lines));
        LayoutCompactDeck();
    }

    private async System.Threading.Tasks.Task<bool> ReportCompactDeck()
    {
        var fixtureSize = default(Vector2I);
        Vessel? restore = null;
        string notice = _notice;
        Language oldLanguage = Localization.Current;
        if (!string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE")))
        {
            bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_SIZE") == "1920x1080";
            fixtureSize = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            GetWindow().ContentScaleSize = fixtureSize;
            GetWindow().Size = fixtureSize;
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            RefreshTexts();
            restore = _vessel;
            _vessel = new Vessel("Linterna");
            int y = 0;
            foreach (string id in new[] { "engine_hawk", "tank_2x4", "decoupler_2x1", "engine_hawk", "tank_2x4", "capsule_small" })
            {
                var definition = PartCatalog.Require(id);
                _vessel.AddPart(definition, 0, y);
                y += (int)definition.Height;
            }
            _notice = string.Empty;
            UpdateStatus();
            QueueRedraw();
            for (int i = 0; i < 10; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (GetWindow().Size != fixtureSize || !UseEditorHangar(GetViewportRect().Size)
                || !_vessel.Validate().IsValid || _vessel.Stages.Count != 2)
                throw new System.InvalidOperationException(
                    $"No se preparó la bahía de dos etapas: tamaño={GetWindow().Size}, deseado={fixtureSize}, etapas={_vessel.Stages.Count}, plano={_vessel.Validate()}");
        }
        // La prueba de idioma restaura el plano anterior; refrescar sus datos antes de medir.
        UpdateStatus(allowTutorialRecord: false);
        QueueRedraw();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        LayoutCompactDeck();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        int parts = _vessel.Parts.Count;
        var design = _vessel;
        Rect2 screen = GetViewportRect();
        float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
        bool closed = !_editorDetails.Visible && _editorLaunch.IsVisibleInTree()
            && !_editorAeroReadout.IsVisibleInTree()
            && screen.Encloses(_editorDeck.GetGlobalRect()) && _editorDeck.Position.X > gridRight;
        bool foldedImage = await CaptureEditorDeck("plegado");
        Click(_editorStages.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool stages = _editorStageList.IsVisibleInTree() && !_status.IsVisibleInTree()
            && !_editorAeroReadout.IsVisibleInTree()
            && screen.Encloses(_editorDetails.GetGlobalRect()) && _editorDetails.Position.X > gridRight;
        bool stagesImage = await CaptureEditorDeck("etapas");
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_SPATIAL_EVIDENCE") == "1")
        {
            bool marks = _massMarkDrawn && _thrustMarkDrawn;
            GD.Print($"EDITORBALANCE OK masa={_massMarkDrawn} empuje={_thrustMarkDrawn}");
            if (!marks) throw new System.InvalidOperationException("Marcas de equilibrio de etapa inicial ausentes.");
        }
        var detailsScroll = (ScrollContainer)_editorDetails.GetChild(0);
        bool stageFit = _visibleStageRows != 3 || (_editorStageList.GetLineCount() == 3 && !detailsScroll.GetVScrollBar().IsVisibleInTree());
        var estimates = DesignStageAnalysis.Evaluate(_vessel);
        stageFit &= estimates.Count == 0 || (_editorStageList.Text.Contains("m/s")
            && _editorStageList.Text.Contains("×") && _editorStageList.TooltipText.Contains("1 g") 
            && estimates.All(s => _editorStageList.Text.Contains($"{s.DeltaV:0} m/s")));
        GD.Print($"EDITORSTAGEBUDGET {(stageFit ? "OK" : "FALLO")} rows={estimates.Count} visible={stageFit} lines={_editorStageList.GetLineCount()} scroll={detailsScroll.GetVScrollBar().IsVisibleInTree()} width={_editorStageList.Size.X}");
        if (!stageFit)
            throw new System.InvalidOperationException($"Presupuesto no visible: filas={estimates.Count}, líneas={_editorStageList.GetLineCount()}, texto={_editorStageList.Text}");
        Click(_editorMenu.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool menu = EditorMenuFits() && _utilityItems.Visible && !_utilityHelp.Visible
            && _editorMenu.Icon is not null && _editorStages.Icon is not null;
        bool menuImage = await CaptureEditorDeck("menu");
        Click(_utilityShortcuts.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool controls = EditorMenuFits() && _utilityHelp.Visible && !_utilityItems.Visible && _helpFiles.Text.Contains("F5")
            && _editorUtility.GetGlobalRect().Encloses(_utilityBack.GetGlobalRect());
        bool helpImage = await CaptureEditorDeck("atajos");
        Click(_utilityBack.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        menu &= EditorMenuFits() && _utilityItems.Visible;
        Click(_utilityDetails.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool details = !_editorUtility.Visible && _status.IsVisibleInTree() && !_editorStageList.IsVisibleInTree()
            && _editorAeroReadout.IsVisibleInTree() && AerodynamicReadoutIsValid();
        bool detailsImage = await CaptureEditorDeck("datos-diseno") && await CaptureAerodynamicReadout();
        if (_editorDetails.Visible)
            PressKey(Key.Escape);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Click(_editorMenu.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        double funds = _career.Funds;
        Click(_utilityUpgrades.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool upgrades = _shop.IsOpen && !_editorUtility.Visible && _career.Funds == funds;
        if (_shop.IsOpen)
            PressKey(Key.Escape);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Click(_editorMenu.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool outsideWithoutBuild = EditorMenuFits();
        Click(ToScreen(.5, 16.5));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        outsideWithoutBuild &= !_editorUtility.Visible && ReferenceEquals(design, _vessel) && parts == _vessel.Parts.Count;
        bool restored = !_editorDetails.Visible && !_editorUtility.Visible && ReferenceEquals(design, _vessel) && parts == _vessel.Parts.Count;
        bool locale = _editorCategoryLabels.Count > 4 && EditorPaletteFits()
            && _editorPartLabels.Count == PartCatalog.All.Count
            && _editorPartLabels.Any(pair => pair.Value.Id == "capsule_small"
                && pair.Key.Text == DeckText("Cápsula pequeña", "Small capsule"));
        GD.Print($"EDITORMENUS menu={menu} controls={controls} details={details} upgrades={upgrades && !_shop.IsOpen} locale={locale} compactStages={stageFit} outsideSafe={outsideWithoutBuild}");
        bool spatial = await ReportEditorSpatialPreview();
        GD.Print($"EDITORDECK compact={closed} stages={stages} details={details} untouched={restored}");
        if (restore is not null)
        {
            bool capturedHangar = _editorHangar is not null;
            _vessel = restore;
            Localization.SetLanguage(oldLanguage);
            _notice = notice;
            UpdateStatus();
            QueueRedraw();
            GD.Print($"EDITORPHOTO size={fixtureSize} hangar={capturedHangar} twoStages=True");
            if (!capturedHangar)
                return false;
        }
        return closed && stages && details && restored && foldedImage && stagesImage && spatial && menu && controls && upgrades && !_shop.IsOpen && stageFit
            && locale && outsideWithoutBuild && menuImage && helpImage && detailsImage;
    }

    private async System.Threading.Tasks.Task<bool> CaptureEditorDeck(string label)
    {
        string? path = System.Environment.GetEnvironmentVariable("ORS_EDITOR_VISUAL_EVIDENCE");
        if (string.IsNullOrWhiteSpace(path))
            return true;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using Image image = GetViewport().GetTexture().GetImage();
        return image is not null && !image.IsEmpty()
            && image.SavePng(System.IO.Path.Combine(path, $"atlas-{image.GetWidth()}x{image.GetHeight()}-{label}.png")) == Error.Ok;
    }
}
