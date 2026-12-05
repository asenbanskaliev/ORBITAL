using Godot;

namespace Ors.Game;

// Tema del menú, no de la simulación. Cada estilo se entrega por instancia para
// que ajustar los márgenes de un diálogo no cambie los demás controles.
internal enum MenuButtonRole { Primary, Secondary, Danger, Selector }

internal static class MenuTheme
{
    internal const int Gap = 8;
    internal const int TargetHeight = 36;
    internal static readonly Color Ink = Gray(.94f);
    internal static readonly Color QuietInk = Gray(.72f);
    internal static readonly Color Backdrop = Gray(.057f);
    internal static readonly Color Dim = Gray(.03f, .95f);
    internal static Color Gray(float value, float alpha = 1) => new(value, value, value, alpha);

    internal static void Heading(Label label, int size = 28)
    {
        Text(label, size);
        ApplyBold(label);
    }

    internal static void ApplyBold(Label label)
    {
        // El tema del control mantiene la referencia nativa; no retener una
        // fuente global al terminar la última escena.
        using var font = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .35f };
        label.AddThemeFontOverride("font", font);
    }

    internal static void Text(Label label, int size = 14, bool subdued = false)
    {
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", subdued ? QuietInk : Ink);
    }

    internal static StyleBoxFlat Surface(bool modal = false)
    {
        var box = Plate(modal ? Gray(.095f) : Gray(.078f, .97f), Gray(.28f));
        box.SetCornerRadiusAll(0);
        box.SetBorderWidthAll(modal ? 1 : 0);
        box.BorderWidthTop = 1;
        box.ContentMarginTop = box.ContentMarginBottom = modal ? 16 : 10;
        return box;
    }

    internal static void ApplyButton(Button button, MenuButtonRole role = MenuButtonRole.Secondary)
    {
        bool primary = role == MenuButtonRole.Primary;
        bool selector = role == MenuButtonRole.Selector;
        bool danger = role == MenuButtonRole.Danger;
        Color ink = primary ? Gray(.065f) : Ink;
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            button.AddThemeColorOverride(state, ink);
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
            button.AddThemeColorOverride("icon_" + state + "_color", ink);
        button.AddThemeColorOverride("font_disabled_color", Gray(.55f));
        // Los selectores varían por relleno y borde. El modo elegido debe tener
        // también nombre/estado, no depender del color.
        var normal = Plate(primary ? Gray(.88f) : selector ? Gray(.096f) : Gray(.12f),
            primary ? Gray(.88f) : danger ? Gray(.62f) : Gray(.42f));
        if (selector) normal.BorderWidthTop = normal.BorderWidthLeft = normal.BorderWidthRight = 0;
        if (danger) normal.BorderWidthLeft = 3;
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", Plate(primary ? Gray(.98f) : Gray(.22f), Gray(.72f)));
        button.AddThemeStyleboxOverride("pressed", Plate(primary ? Gray(.74f) : Gray(.29f), Ink));
        button.AddThemeStyleboxOverride("hover_pressed", Plate(primary ? Gray(.78f) : Gray(.31f), Ink));
        button.AddThemeStyleboxOverride("disabled", Plate(Gray(.11f), Gray(.25f)));
        button.AddThemeStyleboxOverride("focus", FocusRing());
    }

    internal static void ApplyControlFocus(Control control) => control.AddThemeStyleboxOverride("focus", FocusRing());

    internal static StyleBoxFlat FocusRing()
    {
        var ring = Plate(Colors.Transparent, Ink);
        ring.SetBorderWidthAll(2);
        ring.ExpandMarginLeft = ring.ExpandMarginRight = ring.ExpandMarginTop = ring.ExpandMarginBottom = 2;
        return ring;
    }

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Icons = new();

    internal static Texture2D? Icon(string role)
    {
        if (DisplayServer.GetName() == "headless") return null;
        if (Icons.TryGetValue(role, out Texture2D? cached)) return cached;
        string? strokes = role switch
        {
            "resume" => "M7 4l12 8-12 8z",
            "build" => "M12 3v18M3 12h18M5 5h4M5 5v4M19 19h-4M19 19v-4",
            "flight" => "M3 14c3 2 6 2 9-1l6-6 3-4-4 3-6 6c-3 3-3 6-1 9",
            "career" => "M4 20V4m1 1h14l-4 4 4 4H5",
            "settings" => "M4 6h16M4 12h16M4 18h16M8 3v6m8 0v6m-6 0v6",
            "difficulty" => "M4 20v-4h4v4m2 0V11h4v9m2 0V6h4v14",
            "exit" => "M11 4H4v16h7m1-8h9m-4-4 4 4-4 4",
            "examples" => "M5 5h14v11H5zM8 19h8m-7-9 3 3 3-3",
            "example-service" => "M12 3l4 6v8H8V9l4-6zm-4 8H5v7m11-7h3v7m-7-1v4",
            "example-cargo" => "M5 7l7-4 7 4v10l-7 4-7-4zm0 0 7 4 7-4m-7 4v10",
            _ => null,
        };
        if (strokes is null) return null;
        using var img = new Image();
        if (img.LoadSvgFromString($"""
            <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24">
              <path d="{strokes}" fill="none" stroke="white" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/>
            </svg>
            """) != Error.Ok) return null;
        return Icons[role] = ImageTexture.CreateFromImage(img);
    }

    internal static StyleBoxFlat Plate(Color fill, Color edge)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(3);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        box.ContentMarginTop = box.ContentMarginBottom = 6;
        return box;
    }
}
