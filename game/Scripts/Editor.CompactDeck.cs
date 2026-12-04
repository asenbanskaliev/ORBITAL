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
    private Label _editorBrief = null!;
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
        _editorStages = DeckButton(buttons, "EditorStages", "▤", () => ToggleEditorDetails(true));
        _editorMenu = DeckButton(buttons, "EditorDetails", "☰", () => ToggleEditorDetails(false));
        _editorBrief = new Label
        {
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _editorBrief.AddThemeFontSizeOverride("font_size", 13);
        _editorDeckColumn.AddChild(_editorBrief);

        _editorDetails = DeckPanel("EditorDetailsPanel");
        _editorDetails.Visible = false;
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _editorDetails.AddChild(scroll);
        var rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(rows);
        _status = DeckReadout();
        _editorStageList = DeckReadout();
        rows.AddChild(_status);
        rows.AddChild(_editorStageList);
        GetViewport().SizeChanged += LayoutCompactDeck;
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
        _editorDetails.Size = new Vector2(panelWidth, Mathf.Min(300, Mathf.Max(100, size.Y - _editorDetails.Position.Y - 12)));
    }

    private void ToggleEditorDetails(bool stages)
    {
        if (_shop.IsOpen)
            return;
        bool open = !_editorDetails.Visible || _editorShowsStages != stages;
        _editorShowsStages = stages;
        _status.Visible = !stages;
        _editorStageList.Visible = stages;
        _editorDetails.Visible = open;
        LayoutCompactDeck();
    }

    private void UpdateCompactDeck(StructureReport report, string state, string details)
    {
        _editorLaunch.Text = DeckText("Lanzar", "Launch");
        _editorLaunch.TooltipText = report.IsValid ? details : DeckText("Revisa la estructura", "Check the structure");
        _editorStages.TooltipText = DeckText("Ver etapas", "View stages");
        _editorMenu.TooltipText = DeckText("Detalles y ayuda", "Details and help");
        _editorBrief.Text = _notice.Length > 0 ? _notice : state;
        _editorBrief.TooltipText = _notice.Length > 0 ? _notice : details;
        _editorBrief.Modulate = report.IsValid ? new Color(0.76f, 0.96f, 0.83f) : new Color(1f, 0.79f, 0.66f);

        var stages = _vessel.Stages.Where(stage => !stage.Jettisoned && stage.Parts.Any(part => part.Attached));
        string header = DeckText("Etapas automáticas", "Automatic stages");
        string[] lines = stages.Select(stage =>
            string.Format(DeckText("Etapa {0} · {1} piezas · {2:0.##} t", "Stage {0} · {1} parts · {2:0.##} t"),
                stage.Index + 1, stage.Parts.Count(part => part.Attached), stage.WetMass)).ToArray();
        _editorStageList.Text = header + "\n" + (lines.Length == 0
            ? DeckText("Sin etapas para mostrar.", "No stages to show.")
            : string.Join("\n", lines));
        LayoutCompactDeck();
    }

    private async System.Threading.Tasks.Task<bool> ReportCompactDeck()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        LayoutCompactDeck();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        int parts = _vessel.Parts.Count;
        var design = _vessel;
        Rect2 screen = GetViewportRect();
        float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
        bool closed = !_editorDetails.Visible && _editorLaunch.IsVisibleInTree()
            && screen.Encloses(_editorDeck.GetGlobalRect()) && _editorDeck.Position.X > gridRight;
        bool foldedImage = await CaptureEditorDeck("plegado");
        Click(_editorStages.GetGlobalRect().GetCenter());
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool stages = _editorStageList.IsVisibleInTree() && !_status.IsVisibleInTree()
            && screen.Encloses(_editorDetails.GetGlobalRect()) && _editorDetails.Position.X > gridRight;
        bool stagesImage = await CaptureEditorDeck("etapas");
        Click(_editorMenu.GetGlobalRect().GetCenter());
        bool details = _status.IsVisibleInTree() && !_editorStageList.IsVisibleInTree();
        PressKey(Key.Escape);
        bool restored = !_editorDetails.Visible && ReferenceEquals(design, _vessel) && parts == _vessel.Parts.Count;
        GD.Print($"EDITORDECK compact={closed} stages={stages} details={details} untouched={restored}");
        return closed && stages && details && restored && foldedImage && stagesImage;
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
