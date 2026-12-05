using Godot;

namespace Ors.Game;

public partial class Editor
{
    private Texture2D? _namedPlanShipInk;

    private void ComposeNamedPlansTable(VBoxContainer headerStack, Label title, Label hint,
        HBoxContainer body, HBoxContainer saveRow)
    {
        var slate = NamedPlanBox("#222325", "#46484b", 9);
        slate.ShadowColor = PlanInk("#08090ecc");
        slate.ShadowSize = 14;
        slate.ShadowOffset = new Vector2(0, 7);
        _namedPlansPanel.AddThemeStyleboxOverride("panel", slate);
        headerStack.OffsetLeft = headerStack.OffsetTop = 16;
        headerStack.OffsetRight = headerStack.OffsetBottom = -16;
        headerStack.AddThemeConstantOverride("separation", 8);

        var header = (HBoxContainer)title.GetParent().GetParent();
        header.GetChild<Control>(0).Hide();
        title.Text = DeckText("Mesa de diseño", "Design desk");
        title.AddThemeFontSizeOverride("font_size", 21);
        title.AddThemeColorOverride("font_color", PlanInk("#f5f2ea"));
        hint.Text = DeckText("Solo se guarda el diseño, no la partida.", "Saves the design only, not the current flight.");
        hint.AddThemeColorOverride("font_color", PlanInk("#bdc0bd"));

        var archive = new VBoxContainer { CustomMinimumSize = new Vector2(212, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        archive.AddThemeConstantOverride("separation", 6);
        body.AddChild(archive);
        _namedPlanItems.Reparent(archive);
        _namedPlanItems.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _namedPlanItems.CustomMinimumSize = new Vector2(0, 94);
        var archiveTitle = UtilityLabel(archive, "PlansArchiveHeading");
        archive.MoveChild(archiveTitle, 0);
        archiveTitle.Text = DeckText("PLANOS GUARDADOS", "SAVED BLUEPRINTS");
        archiveTitle.AddThemeFontSizeOverride("font_size", 11);
        archiveTitle.AddThemeColorOverride("font_color", PlanInk("#bdbfbe"));
        _namedPlanItems.AddThemeStyleboxOverride("panel", NamedPlanBox("#252628", "#393b3e", 4, 6));
        _namedPlanItems.AddThemeStyleboxOverride("selected", NamedPlanBox("#4b4133", "#9d805b", 4, 7));
        _namedPlanItems.AddThemeStyleboxOverride("selected_focus", NamedPlanBox("#584936", "#ebbd7a", 4, 7));
        _namedPlanItems.AddThemeStyleboxOverride("hovered", NamedPlanBox("#353437", "#545259", 4, 7));
        _namedPlanItems.AddThemeColorOverride("font_color", PlanInk("#d7d6d1"));
        _namedPlanItems.AddThemeColorOverride("font_selected_color", PlanInk("#fff5e3"));
        _namedPlanItems.AddThemeFontSizeOverride("font_size", 14);
        var icon = new Image();
        if (icon.LoadSvgFromString("""
            <svg xmlns="http://www.w3.org/2000/svg" width="17" height="19" viewBox="0 0 17 19">
              <path d="M8.5 2c2.4 2.2 3.2 5.2 3.2 8.6V14H5.3v-3.4C5.3 7.2 6.1 4.2 8.5 2Zm-3.2 9-2 2.8v1.5l2-1.3m6.4-3 2 2.8v1.5l-2-1.3M7 16h3"
                    fill="none" stroke="#ded4c2" stroke-width="1.15" stroke-linecap="round" stroke-linejoin="round"/>
              <circle cx="8.5" cy="8" r="1.25" fill="#eaba78"/>
            </svg>
            """) == Error.Ok)
            _namedPlanShipInk = ImageTexture.CreateFromImage(icon);

        _namedPlanPreview.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _namedPlanPreview.AddThemeStyleboxOverride("panel", NamedPlanBox("#181b1e", "#494b50", 5));
        var tag = (PanelContainer)_namedPlanPartsTag!.GetParent();
        tag.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        tag.OffsetLeft = -98;
        tag.OffsetRight = -8;
        tag.OffsetTop = -37;
        tag.OffsetBottom = -10;
        tag.AddThemeStyleboxOverride("panel", NamedPlanBox("#292825", "#554c41", 4, 6));
        _namedPlanPartsTag.AddThemeColorOverride("font_color", PlanInk("#f1cb96"));
        _namedPlanSheetTitle = new Label
        {
            Name = "PlansSheetName", MouseFilter = Control.MouseFilterEnum.Ignore,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        _namedPlanSheetTitle.AddThemeColorOverride("font_color", PlanInk("#f5f2ea"));
        _namedPlanSheetTitle.AddThemeFontOverride("font", new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .28f });
        _namedPlanSheetTitle.AddThemeFontSizeOverride("font_size", 17);
        _namedPlanPreview.AddChild(_namedPlanSheetTitle);
        _namedPlanSheetTitle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _namedPlanSheetTitle.OffsetLeft = 13;
        _namedPlanSheetTitle.OffsetRight = -105;
        _namedPlanSheetTitle.OffsetTop = -41;
        _namedPlanSheetTitle.OffsetBottom = -6;

        _namedPlanName.AddThemeStyleboxOverride("normal", NamedPlanBox("#1b1d1f", "#505053", 5));
        _namedPlanName.AddThemeStyleboxOverride("focus", NamedPlanBox("#262321", "#e7b679", 5));
        _namedPlanName.AddThemeColorOverride("font_placeholder_color", PlanInk("#c2c0bc"));
        saveRow.AddThemeConstantOverride("separation", 8);
        var font = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .22f };
        _namedPlanPrimaryStyle = NamedPlanBox("#eabe80", "#f7d8a4", 6, 12);
        _namedPlanConfirmStyle = NamedPlanBox("#efcd9e", "#fff1d2", 6, 12);
        StyleNamedPlanButton(_namedPlanOpen, _namedPlanPrimaryStyle, font, true, 146);
        StyleNamedPlanButton(_namedPlanClose, NamedPlanBox("#282a2d", "#55555a", 6), font, false, 80);
        StyleNamedPlanButton(_namedPlanSave, NamedPlanBox("#333335", "#626167", 6), font, false, 120);
    }

    private static void DrawNamedPlanDraftingPaper(Panel canvas, Vector2 space)
    {
        if (space.X < 42 || space.Y < 42)
            return;
        const int edge = 13, span = 15;
        var fine = PlanInk("#79869722");
        var major = PlanInk("#a3aab546");
        var amber = PlanInk("#d8ad7575");
        float cx = Mathf.Floor(space.X / 2) + .5f;
        float cy = Mathf.Floor(space.Y / 2) + .5f;
        for (int i = -(int)(cx - edge) / span; cx + i * span < space.X - edge; i++)
        {
            float x = cx + i * span;
            bool thick = i % 4 == 0;
            canvas.DrawLine(new(x, edge + 5), new(x, space.Y - edge), thick ? major : fine);
            canvas.DrawLine(new(x, edge), new(x, edge - (thick ? 6 : 3)), thick ? amber : major);
        }
        for (int i = -(int)(cy - edge) / span; cy + i * span < space.Y - edge; i++)
        {
            float y = cy + i * span;
            bool thick = i % 4 == 0;
            canvas.DrawLine(new(edge + 5, y), new(space.X - edge, y), thick ? major : fine);
            canvas.DrawLine(new(edge, y), new(edge - (thick ? 6 : 3), y), thick ? amber : major);
        }
        canvas.DrawLine(new(9, space.Y), new(space.X - 9, space.Y), major, 1);
    }
}
