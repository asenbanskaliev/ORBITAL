using System.Collections.Generic;
using Godot;

namespace Ors.Game;

// Sólo apariencia de los controles nativos. No interpreta ni cambia rangos,
// selección, multiplicadores, enlaces de tecla o guardado.
internal static class SettingsControlStyle
{
    internal static void Apply(OptionButton option)
    {
        MenuTheme.ApplyButton(option);
        option.AddThemeConstantOverride("arrow_margin", 12);
        option.AddThemeConstantOverride("modulate_arrow", 1);
        option.AddThemeStyleboxOverride("pressed", Frame(.20f, .72f));
        option.AddThemeStyleboxOverride("hover_pressed", Frame(.24f, .85f));
        if (Symbol("arrow", 16, 16, """<path d="M3 6l5 5 5-5" fill="none" stroke="#fff" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/>""") is { } arrow)
            option.AddThemeIconOverride("arrow", arrow);

        PopupMenu popup = option.GetPopup();
        popup.AddThemeFontSizeOverride("font_size", 15);
        popup.AddThemeColorOverride("font_color", MenuTheme.Ink);
        popup.AddThemeColorOverride("font_hover_color", Colors.White);
        popup.AddThemeConstantOverride("v_separation", 13);
        popup.AddThemeConstantOverride("h_separation", 9);
        popup.AddThemeConstantOverride("item_start_padding", 9);
        popup.AddThemeConstantOverride("item_end_padding", 9);
        popup.AddThemeStyleboxOverride("panel", Frame(.09f, .56f));
        var hover = Frame(.23f, .77f);
        hover.BorderWidthLeft = 3;
        popup.AddThemeStyleboxOverride("hover", hover);
        var selected = Symbol("selected", 16, 16, """<path d="M3.3 8.3l3.2 3.2 6.4-7" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>""");
        var notSelected = Symbol("not-selected", 16, 16, """<circle cx="8" cy="8" r="3" fill="none" stroke="#888" stroke-width="1"/>""");
        if (selected is not null && notSelected is not null)
        {
            foreach (string key in new[] { "radio_checked", "checked" })
                popup.AddThemeIconOverride(key, selected);
            foreach (string key in new[] { "radio_unchecked", "unchecked" })
                popup.AddThemeIconOverride(key, notSelected);
        }
    }

    internal static void Apply(HSlider slider, bool markRealSteps)
    {
        MenuTheme.ApplyControlFocus(slider);
        // Riel oscuro visible aunque el cursor esté al mínimo; el tramo
        // seleccionado usa otro grosor/contraste, y el asa lleva estrías.
        slider.AddThemeStyleboxOverride("slider", Rail(.38f, 4));
        slider.AddThemeStyleboxOverride("grabber_area", Rail(.73f, 4));
        slider.AddThemeStyleboxOverride("grabber_area_highlight", Rail(.86f, 4));
        slider.AddThemeConstantOverride("center_grabber", 1);
        if (Handle("handle", "#ddd") is { } handle
            && Handle("handle-focus", "#fff") is { } active
            && Handle("handle-disabled", "#777") is { } disabled)
        {
            slider.AddThemeIconOverride("grabber", handle);
            slider.AddThemeIconOverride("grabber_highlight", active);
            slider.AddThemeIconOverride("grabber_disabled", disabled);
        }
        if (!markRealSteps) return;
        slider.TickCount = (int)((slider.MaxValue - slider.MinValue) / slider.Step) + 1;
        slider.TicksOnBorders = true;
        slider.AddThemeConstantOverride("tick_offset", 5);
        if (Symbol("tick", 2, 4, """<rect width="2" height="4" fill="#aaa"/>""") is { } tick)
            slider.AddThemeIconOverride("tick", tick);
    }

    internal static void Apply(ScrollContainer container)
    {
        VScrollBar bar = container.GetVScrollBar();
        container.AddThemeConstantOverride("scrollbar_h_separation", 6);
        bar.Name = "SettingsKeyScrollbar";
        bar.FocusMode = Control.FocusModeEnum.All;
        MenuTheme.ApplyControlFocus(bar);
        bar.CustomMinimumSize = new Vector2(13, 0);
        bar.AddThemeStyleboxOverride("scroll", Gutter(.15f, .30f));
        bar.AddThemeStyleboxOverride("scroll_focus", Gutter(.16f, .79f));
        bar.AddThemeStyleboxOverride("grabber", Gutter(.60f, .80f));
        bar.AddThemeStyleboxOverride("grabber_highlight", Gutter(.80f, .95f));
        bar.AddThemeStyleboxOverride("grabber_pressed", Gutter(.92f, .96f));
    }

    private static StyleBoxFlat Frame(float fill, float border) =>
        MenuTheme.Plate(MenuTheme.Gray(fill), MenuTheme.Gray(border));

    private static StyleBoxFlat Gutter(float value, float edge)
    {
        var box = Frame(value, edge);
        box.ContentMarginLeft = box.ContentMarginRight = 5;
        box.ContentMarginTop = box.ContentMarginBottom = 5;
        return box;
    }

    private static StyleBoxFlat Rail(float value, int height)
    {
        var box = new StyleBoxFlat { BgColor = MenuTheme.Gray(value) };
        box.ContentMarginTop = box.ContentMarginBottom = height * .5f;
        box.SetCornerRadiusAll(2);
        return box;
    }

    private static Texture2D? Handle(string key, string fill) => Symbol(key, 17, 21, $"""
        <rect x="1" y="1" width="15" height="19" rx="4" fill="{fill}" stroke="#111" stroke-width="1.5"/>
        <path d="M6.5 7v7m4-7v7" stroke="#484848" stroke-width="1.2" stroke-linecap="round"/>
        """);

    private static readonly Dictionary<string, Texture2D> Symbols = new();

    private static Texture2D? Symbol(string key, int width, int height, string shape)
    {
        if (DisplayServer.GetName() == "headless") return null;
        if (Symbols.TryGetValue(key, out Texture2D? cached)) return cached;
        using var img = new Image();
        if (img.LoadSvgFromString($"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">
              {shape}
            </svg>
            """) != Error.Ok) return null;
        return Symbols[key] = ImageTexture.CreateFromImage(img);
    }
}
