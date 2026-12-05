using Godot;

namespace Ors.Game;

public partial class Editor
{
    private static Color PlanInk(string rgb) => new(rgb);

    private static StyleBoxFlat NamedPlanBox(string fill, string edge, int radius = 8, int pad = 10)
    {
        var box = new StyleBoxFlat { BgColor = PlanInk(fill), BorderColor = PlanInk(edge) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(radius);
        box.ContentMarginLeft = box.ContentMarginRight = pad;
        box.ContentMarginTop = box.ContentMarginBottom = pad * .48f;
        return box;
    }

    private static StyleBoxFlat NamedPlanHighlight(StyleBoxFlat box, float delta)
    {
        var copy = (StyleBoxFlat)box.Duplicate();
        copy.BgColor = delta > 0 ? box.BgColor.Lightened(delta) : box.BgColor.Darkened(-delta);
        return copy;
    }

    private void StyleNamedPlans(VBoxContainer stack, Label title, Label hint, HBoxContainer body,
        HBoxContainer saveRow, HBoxContainer actionRow)
    {
        var surface = NamedPlanBox("#111f2a", "#476071", 15);
        surface.ShadowColor = PlanInk("#040910b8");
        surface.ShadowSize = 12;
        surface.ShadowOffset = new Vector2(0, 6);
        _namedPlansPanel.AddThemeStyleboxOverride("panel", surface);
        _namedPlansPanel.AccessibilityName = DeckText("Mis planos", "My blueprints");
        stack.OffsetLeft = stack.OffsetTop = 18;
        stack.OffsetRight = stack.OffsetBottom = -18;
        stack.AddThemeConstantOverride("separation", 10);

        var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        header.AddThemeConstantOverride("separation", 10);
        stack.AddChild(header);
        stack.MoveChild(header, 0);
        var badge = new Panel { CustomMinimumSize = new Vector2(36, 36), MouseFilter = Control.MouseFilterEnum.Ignore };
        badge.AddThemeStyleboxOverride("panel", NamedPlanBox("#173542", "#3b6776", 9));
        header.AddChild(badge);
        badge.Draw += () =>
        {
            Color ink = PlanInk("#a7edf2");
            badge.DrawPolyline([new(11, 9), new(21, 9), new(26, 14), new(26, 27), new(11, 27), new(11, 9)], ink, 1.4f, true);
            badge.DrawPolyline([new(21, 9), new(21, 14), new(26, 14)], ink, 1.4f, true);
            badge.DrawLine(new(15, 19), new(22, 19), ink, 1.4f, true);
            badge.DrawLine(new(15, 23), new(20, 23), ink, 1.4f, true);
        };
        var legend = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        legend.AddThemeConstantOverride("separation", 1);
        header.AddChild(legend);
        title.Reparent(legend);
        hint.Reparent(legend);
        var font = ThemeDB.FallbackFont;
        var medium = new FontVariation { BaseFont = font, VariationEmbolden = .35f };
        var aside = new FontVariation { BaseFont = font, VariationTransform = new Transform2D(new(1, 0), new(-.12f, 1), Vector2.Zero) };
        title.Text = DeckText("Biblioteca de planos", "Blueprint library");
        title.AddThemeFontOverride("font", medium);
        title.AddThemeFontSizeOverride("font_size", 17);
        title.AddThemeColorOverride("font_color", PlanInk("#edf7fc"));
        hint.AddThemeFontOverride("font", aside);
        hint.AddThemeFontSizeOverride("font_size", 12);
        hint.AddThemeColorOverride("font_color", PlanInk("#aec2d2"));

        body.AddThemeConstantOverride("separation", 10);
        _namedPlanItems.AddThemeStyleboxOverride("panel", NamedPlanBox("#0b1722", "#2d485b", 9));
        _namedPlanItems.AddThemeStyleboxOverride("selected", NamedPlanBox("#163f50", "#5d9bb2", 7, 8));
        _namedPlanItems.AddThemeStyleboxOverride("selected_focus", NamedPlanBox("#1b4f61", "#88e0eb", 7, 8));
        _namedPlanItems.AddThemeStyleboxOverride("hovered", NamedPlanBox("#122b39", "#35576a", 7, 8));
        _namedPlanItems.AddThemeConstantOverride("v_separation", 10);
        _namedPlanItems.AddThemeFontOverride("font", medium);
        _namedPlanItems.AddThemeFontSizeOverride("font_size", 15);
        _namedPlanItems.AddThemeColorOverride("font_color", PlanInk("#cbdde8"));
        _namedPlanItems.AddThemeColorOverride("font_selected_color", PlanInk("#ffffff"));
        _namedPlanPreview.CustomMinimumSize = new Vector2(188, 0);
        _namedPlanPreview.AddThemeStyleboxOverride("panel", NamedPlanBox("#0b1823", "#29495a", 9));
        var tag = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _namedPlanPreview.AddChild(tag);
        tag.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        tag.OffsetTop = -31;
        tag.OffsetBottom = -6;
        tag.OffsetLeft = 8;
        tag.OffsetRight = -8;
        tag.AddThemeStyleboxOverride("panel", NamedPlanBox("#162c38", "#2d4d60", 6, 6));
        _namedPlanPartsTag = new Label { Name = "PlansPartsTag", MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center };
        _namedPlanPartsTag.AddThemeFontSizeOverride("font_size", 12);
        _namedPlanPartsTag.AddThemeColorOverride("font_color", PlanInk("#b7d5e5"));
        tag.AddChild(_namedPlanPartsTag);

        _namedPlansNotice.AddThemeColorOverride("font_color", PlanInk("#e6bc89"));
        _namedPlansNotice.AddThemeFontSizeOverride("font_size", 13);
        saveRow.AddThemeConstantOverride("separation", 8);
        _namedPlanName.CustomMinimumSize = new Vector2(0, 38);
        _namedPlanName.AddThemeStyleboxOverride("normal", NamedPlanBox("#0d1a26", "#3b586e"));
        _namedPlanName.AddThemeStyleboxOverride("focus", NamedPlanBox("#122634", "#77c5d6"));
        _namedPlanName.AddThemeColorOverride("font_placeholder_color", PlanInk("#a6bacb"));
        _namedPlanName.AddThemeFontSizeOverride("font_size", 14);

        actionRow.Alignment = BoxContainer.AlignmentMode.End;
        actionRow.AddThemeConstantOverride("separation", 8);
        actionRow.MoveChild(_namedPlanClose, 0);
        _namedPlanPrimaryStyle = NamedPlanBox("#a3e6ee", "#b8f1f7");
        _namedPlanConfirmStyle = NamedPlanBox("#efd098", "#fae5be");
        var subdued = NamedPlanBox("#172c3a", "#405d70");
        StyleNamedPlanButton(_namedPlanSave, NamedPlanBox("#24434f", "#527991"), medium, false, 120);
        StyleNamedPlanButton(_namedPlanClose, subdued, medium, false, 80);
        StyleNamedPlanButton(_namedPlanOpen, _namedPlanPrimaryStyle, medium, true, 146);
    }

    private static void StyleNamedPlanButton(Button button, StyleBoxFlat face, Font font, bool primary, int width)
    {
        button.CustomMinimumSize = new Vector2(width, 38);
        button.Alignment = HorizontalAlignment.Center;
        button.AddThemeFontOverride("font", font);
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeStyleboxOverride("normal", face);
        button.AddThemeStyleboxOverride("hover", NamedPlanHighlight(face, .08f));
        button.AddThemeStyleboxOverride("pressed", NamedPlanHighlight(face, -.08f));
        button.AddThemeStyleboxOverride("disabled", NamedPlanBox("#182632", "#35434f"));
        var focus = NamedPlanBox("#00000000", "#f0f8ff");
        focus.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", focus);
        string ink = primary ? "#12232d" : "#e2eff8";
        foreach (string key in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" })
            button.AddThemeColorOverride(key, PlanInk(ink));
        button.AddThemeColorOverride("font_disabled_color", PlanInk("#9bacb9"));
    }
}
