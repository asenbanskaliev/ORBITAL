using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private readonly List<(PartDefinition Part, Button Button, Label WidthGroup)> _atlasRows = new();
    private readonly List<(Label Header, PartCategory Category)> _atlasHeaders = new();
    private readonly List<(Label Header, PartCategory Category, double Width)> _atlasWidthGroups = new();
    private static readonly double[] AtlasWidths = PartCatalog.All.Select(part => part.Width).Distinct().Order().ToArray();
    private LineEdit _atlasSearch = null!;
    private OptionButton _atlasCategory = null!, _atlasWidth = null!;
    private bool AtlasFilterPopupVisible => _atlasCategory.GetPopup().Visible || _atlasWidth.GetPopup().Visible;
    private double? ChosenAtlasWidth => _atlasWidth.GetSelectedId() is int id && id > 0 && id <= AtlasWidths.Length
        ? AtlasWidths[id - 1] : null;
    private static CultureInfo AtlasNumbers => Localization.Current == Language.Spanish
        ? CultureInfo.GetCultureInfo("es-ES") : CultureInfo.InvariantCulture;
    private Button _atlasClear = null!, _atlasBuy = null!;
    private Label _atlasEmpty = null!, _atlasInspection = null!;
    private PartDefinition? _atlasInspected;
    private int _atlasLanguage = -1;

    private static readonly IReadOnlyDictionary<string, string> AtlasEnglishNames = new Dictionary<string, string>
    {
        ["capsule_small"] = "Small capsule", ["probe_core"] = "Probe core",
        ["tank_1x2"] = "Tank 1×2", ["tank_2x4"] = "Tank 2×4", ["tank_2x8"] = "Tank 2×8", ["tank_4x8"] = "Tank 4×8",
        ["engine_kolibri"] = "Kolibri engine", ["engine_hawk"] = "Hawk engine", ["engine_valiant"] = "Valiant engine",
        ["engine_frontier"] = "Frontier engine", ["engine_titan"] = "Titan engine",
        ["rcs_thruster"] = "RCS thruster", ["booster_solid_1x2"] = "Solid booster 1×2",
        ["strut_1x1"] = "Strut 1×1", ["strut_1x4"] = "Strut 1×4", ["gravity_ring_4x2"] = "Gravity ring 4×2",
        ["fuel_pipe_1x1"] = "Fuel pipe 1×1", ["wheel_1x1"] = "Wheel 1×1", ["escape_tower_1x2"] = "Escape tower 1×2",
        ["decoupler_2x1"] = "Decoupler 2×1", ["fairing_2x2"] = "Fairing 2×2", ["nose_cone_2x2"] = "Nose cone 2×2", ["fin_small"] = "Small fin",
        ["parachute_2x1"] = "Parachute 2×1", ["balloon_2x2"] = "Balloon 2×2", ["heat_shield_2x1"] = "Heat shield 2×1",
        ["landing_leg"] = "Landing leg", ["battery_1x1"] = "Battery 1×1", ["base_core_2x2"] = "Base module 2×2",
        ["docking_port_1x1"] = "Docking port 1×1",
    };

    private static string AtlasName(PartDefinition part)
        => Localization.Current == Language.English && AtlasEnglishNames.TryGetValue(part.Id, out string? name) ? name : part.DisplayName;

    private static string AtlasCategoryName(PartCategory category)
        => Localization.Get($"editor.atlas.{category}");

    private static string NormalizeAtlasText(string text)
        => string.Concat(text.Replace('×', 'x').Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    private void BuildAtlasControls()
    {
        _paletteTitle = new Label { Position = new Vector2(12, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        _paletteTitle.AddThemeFontSizeOverride("font_size", 16);
        _atlasCategory = new OptionButton
        {
            Name = "AtlasCategory", Position = new Vector2(12, 38), Size = new Vector2(135, 29),
            FitToLongestItem = false, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        _atlasWidth = new OptionButton
        {
            Name = "AtlasWidth", Position = new Vector2(153, 38), Size = new Vector2(99, 29),
            FitToLongestItem = false, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        _atlasCategory.AddThemeFontSizeOverride("font_size", 13);
        _atlasWidth.AddThemeFontSizeOverride("font_size", 13);
        _atlasCategory.ItemSelected += _ => FilterAtlas();
        _atlasWidth.ItemSelected += _ => FilterAtlas();
        _atlasSearch = new LineEdit
        {
            Name = "AtlasSearch", Position = new Vector2(12, 73), Size = new Vector2(170, 30), MaxLength = 72,
        };
        _atlasSearch.TextChanged += _ => FilterAtlas();
        _atlasClear = DraftButton("AtlasClear", () =>
        {
            _atlasSearch.Text = string.Empty;
            _atlasCategory.Select(0);
            _atlasWidth.Select(0);
            _atlasInspected = null;
            _atlasSearch.ReleaseFocus();
            _atlasCategory.ReleaseFocus();
            _atlasWidth.ReleaseFocus();
            RefreshAtlasInspection();
            FilterAtlas();
        });
        _atlasClear.Position = new Vector2(187, 73);
        _atlasClear.Size = new Vector2(65, 30);
        _atlasInspection = new Label
        {
            Name = "AtlasInspection", MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true,
        };
        _atlasInspection.AddThemeFontSizeOverride("font_size", 13);
        _atlasBuy = DraftButton("AtlasBuy", () =>
        {
            if (_atlasInspected is not { } part || !CanAtlasBuy(part)) return;
            SelectPart(part);
        });
        _atlasBuy.Visible = false;
        AddChild(_paletteTitle);
        AddChild(_atlasCategory);
        AddChild(_atlasWidth);
        AddChild(_atlasSearch);
        AddChild(_atlasClear);
        AddChild(_atlasInspection);
        AddChild(_atlasBuy);
    }

    private void LayoutAtlasCatalog(Vector2 viewport)
    {
        float height = System.Math.Max(0f, viewport.Y - 393f);
        _catalogScroll.CustomMinimumSize = new Vector2(240, height);
        _catalogScroll.Size = new Vector2(240, height);
        _atlasInspection.Position = new Vector2(12, viewport.Y - 279);
        _atlasInspection.Size = new Vector2(240, 64);
        _atlasBuy.Position = new Vector2(12, viewport.Y - 205);
        _atlasBuy.Size = new Vector2(240, 29);
    }

    private bool AtlasCatalogAvailable => !_shop.IsOpen && !StageDraftActive && !_workshopModal.Visible;

    private bool CanAtlasBuy(PartDefinition part)
        => AtlasCatalogAvailable && !WorkshopActive && !CareerRules.IsUnlocked(_career, part.Id)
            && UpgradeTree.UpgradeForPart(part.Id) is null;

    private void InspectAtlasPart(PartDefinition part)
    {
        if (!AtlasCatalogAvailable) return;
        _atlasSearch.ReleaseFocus();
        _atlasCategory.ReleaseFocus();
        _atlasWidth.ReleaseFocus();
        _atlasInspected = part;
        if (WorkshopActive || CareerRules.IsUnlocked(_career, part.Id))
            SelectPart(part);
        else
            RefreshAtlasInspection();
    }

    private void RefreshAtlasCatalog()
    {
        if (_atlasLanguage != (int)Localization.Current)
        {
            int selected = System.Math.Max(0, _atlasCategory.Selected);
            int width = System.Math.Max(0, _atlasWidth.Selected);
            _atlasCategory.Clear();
            _atlasCategory.AddItem(Localization.Get("editor.atlas.allShort"), 0);
            foreach (PartCategory category in Enum.GetValues<PartCategory>())
                _atlasCategory.AddItem(AtlasCategoryName(category), 1 + (int)category);
            _atlasCategory.Select(selected);
            _atlasWidth.Clear();
            _atlasWidth.AddItem(Localization.Get("editor.atlas.widthAny"), 0);
            for (int i = 0; i < AtlasWidths.Length; i++)
                _atlasWidth.AddItem(string.Format(AtlasNumbers, Localization.Get("editor.atlas.widthChoice"), AtlasWidths[i]), i + 1);
            _atlasWidth.Select(width);
            _atlasWidth.TooltipText = Localization.Get("editor.atlas.widthTip");
            _atlasSearch.PlaceholderText = Localization.Get("editor.atlas.search");
            _atlasClear.Text = Localization.Get("editor.atlas.clear");
            _atlasEmpty.Text = Localization.Get("editor.atlas.none");
            foreach (var row in _atlasRows) row.Button.Text = AtlasName(row.Part);
            foreach (var group in _atlasHeaders) group.Header.Text = AtlasCategoryName(group.Category);
            foreach (var group in _atlasWidthGroups)
            {
                group.Header.Text = string.Format(AtlasNumbers, Localization.Get("editor.atlas.widthGroup"), group.Width);
                group.Header.TooltipText = Localization.Get("editor.atlas.widthTip");
            }
            _atlasLanguage = (int)Localization.Current;
            FilterAtlas();
        }
        RefreshAtlasInspection();
    }

    private void FilterAtlas()
    {
        if (_atlasEmpty is null) return;
        int category = _atlasCategory.GetSelectedId();
        double? width = ChosenAtlasWidth;
        var tokens = NormalizeAtlasText(_atlasSearch.Text.Trim())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var (part, button, _) in _atlasRows)
        {
            var searchable = NormalizeAtlasText($"{part.DisplayName} {AtlasEnglishNames.GetValueOrDefault(part.Id, part.DisplayName)} {part.Id.Replace('_', ' ')}");
            button.Visible = (category <= 0 || category == 1 + (int)part.Category)
                && (width is null || part.Width == width.Value)
                && tokens.All(token => searchable.Contains(token, StringComparison.Ordinal));
        }
        foreach (var (header, kind) in _atlasHeaders)
            header.Visible = _atlasRows.Any(row => row.Part.Category == kind && row.Button.Visible);
        foreach (var (header, _, _) in _atlasWidthGroups)
            header.Visible = _atlasRows.Any(row => row.WidthGroup == header && row.Button.Visible);
        _atlasEmpty.Visible = !_atlasRows.Any(row => row.Button.Visible);
        if (_atlasInspected is { } inspected && !_atlasRows.Any(row => row.Part == inspected && row.Button.Visible))
        {
            _atlasInspected = null;
            RefreshAtlasInspection();
        }
        _catalogScroll.ScrollVertical = 0;
    }

    private void RefreshAtlasInspection()
    {
        _atlasBuy.Visible = _atlasInspected is { } part && CanAtlasBuy(part);
        if (_atlasInspected is not { } inspected)
        {
            _atlasInspection.Text = Localization.Get("editor.atlas.inspect");
            return;
        }
        string last;
        if (WorkshopActive || CareerRules.IsUnlocked(_career, inspected.Id))
            last = Localization.Get("editor.atlas.used");
        else if (UpgradeTree.UpgradeForPart(inspected.Id) is { } upgrade)
            last = string.Format(Localization.Get("editor.atlas.upgrade"), UpgradeText.Name(upgrade));
        else
            last = string.Format(Localization.Get("editor.atlas.locked"), CareerRules.PriceOf(inspected.Id));
        string size = string.Format(AtlasNumbers, "{0:g} × {1:g} m", inspected.Width, inspected.Height);
        _atlasInspection.Text = $"{AtlasName(inspected)}\n{AtlasCategoryName(inspected.Category)} · {size}\n{last}";
        _atlasBuy.Text = string.Format(Localization.Get("editor.atlas.buy"), CareerRules.PriceOf(inspected.Id));
    }
}
