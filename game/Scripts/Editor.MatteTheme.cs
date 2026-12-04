using Godot;

namespace Ors.Game;

public partial class Editor
{
    private bool _editorMattePreview;
    private static readonly Color MatteIvory = new("#f0ece1");
    private static readonly Color MatteSecondary = new("#c3b9a9");
    private static readonly Color MatteWarning = new("#ffd18b");
    private static readonly Color MattePanel = new("#2c2825");
    private static readonly Color MatteButton = new("#38332f");
    private static readonly Color MatteHover = new("#454039");
    private static readonly Color MattePressed = new("#595045");
    private static readonly Color MatteFocus = new("#eee1c5");

    private void ApplyEditorMattePreview()
    {
        // La variante es optativa mientras se evalúa. No toca el tema del proyecto ni otros cuadros.
        _editorMattePreview = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--editor-matte-preview") >= 0;
        if (!_editorMattePreview)
            return;

        var theme = new Theme();
        string[] buttonStyles = ["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"];
        Color[] fills = [MatteButton, MatteHover, MattePressed, MattePressed, MattePanel, Colors.Transparent];
        for (int i = 0; i < buttonStyles.Length; i++)
        {
            string key = buttonStyles[i];
            var surface = MatteSurface(_editorLaunch.GetThemeStylebox(key), fills[i]);
            if (key == "focus")
            {
                surface.DrawCenter = false;
                surface.BorderColor = MatteFocus;
                surface.SetBorderWidthAll(2);
            }
            theme.SetStylebox(key, "Button", surface);
        }
        foreach (string key in new[] { "font_color", "font_hover_color", "font_pressed_color",
            "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(key, "Button", MatteIvory);
        theme.SetColor("font_disabled_color", "Button", new Color("#a49b8f"));
        theme.SetColor("font_color", "Label", MatteIvory);

        // Se reaprovechan los márgenes de los StyleBox anteriores, así la variante no mueve los blancos.
        var catalogBacking = MatteSurface(_paletteScroll.GetThemeStylebox("panel"), new Color(0.17f, 0.15f, 0.14f, 0.87f));
        _paletteScroll.AddThemeStyleboxOverride("panel", catalogBacking);
        foreach (PanelContainer panel in new[] { _editorDeck, _editorDetails })
        {
            panel.AddThemeStyleboxOverride("panel", MatteSurface(panel.GetThemeStylebox("panel"), MattePanel));
            panel.Theme = theme;
        }
        _paletteScroll.Theme = theme;
        foreach (Node node in _paletteScroll.GetChild(0).GetChildren())
        {
            if (node is Label label && label != _paletteTitle)
            {
                label.Modulate = Colors.White;
                label.AddThemeColorOverride("font_color", MatteSecondary);
            }
        }
    }

    private void ApplyEditorStatusTone(Label label, bool valid, bool brief)
    {
        if (_editorMattePreview)
        {
            label.Modulate = Colors.White;
            label.AddThemeColorOverride("font_color", valid ? MatteIvory : MatteWarning);
        }
        else
        {
            label.Modulate = valid
                ? brief ? new Color(0.76f, 0.96f, 0.83f) : new Color(0.7f, 1.0f, 0.7f)
                : brief ? new Color(1f, 0.79f, 0.66f) : new Color(1.0f, 0.75f, 0.65f);
        }
    }

    private static StyleBoxFlat MatteSurface(StyleBox previous, Color fill)
    {
        var surface = new StyleBoxFlat { BgColor = fill };
        surface.SetCornerRadiusAll(4);
        foreach (Side side in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
            surface.SetContentMargin(side, previous.GetMargin(side));
        return surface;
    }

    private async System.Threading.Tasks.Task<bool> ReportEditorThemePreview()
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_THEME_EVIDENCE") != "1")
            return true;

        var window = GetWindow();
        Vector2I initialSize = window.Size;
        Vector2I initialContentSize = window.ContentScaleSize;
        _editorLaunch.GrabFocus();
        KeyEvent(Key.Tab);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool keyboardFocus = _editorStages.HasFocus();
        bool focusPhoto = await CaptureEditorDeck("foco");
        KeyEvent(Key.Space);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        bool keyboardOpens = _editorDetails.IsVisibleInTree() && _editorStageList.IsVisibleInTree();
        if (_editorDetails.Visible)
            PressKey(Key.Escape);
        _editorStages.ReleaseFocus();

        var reduced = new Vector2I(960, 540);
        window.ContentScaleSize = reduced;
        window.Size = reduced;
        for (int index = 0; index < 8; index++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        bool reducedFits = window.Size == reduced && !UseEditorHangar(GetViewportRect().Size)
            && GetViewportRect().Encloses(_editorDeck.GetGlobalRect()) && _editorLaunch.IsVisibleInTree();
        bool reducedPhoto = await CaptureEditorDeck("reducido");
        window.ContentScaleSize = initialContentSize;
        window.Size = initialSize;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        bool themeIsLocal = _editorMattePreview
            ? _editorDeck.Theme is not null && _editorDeck.Theme == _paletteScroll.Theme
            : _editorDeck.Theme is null && _paletteScroll.Theme is null;
        GD.Print($"EDITORTHEME matte={_editorMattePreview} focus={keyboardFocus} keyboardStages={keyboardOpens} reduced={reducedFits} local={themeIsLocal}");
        return keyboardFocus && keyboardOpens && reducedFits && themeIsLocal && focusPhoto && reducedPhoto;

        static void KeyEvent(Key key)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
            Input.FlushBufferedEvents();
        }
    }
}
