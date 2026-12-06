using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class Hud
{
    private Control? _systemExplorer;
    private WorldRenderer? _systemRenderer;
    private Func<CelestialBody?>? _readSystemSelection;
    private Action<CelestialBody>? _selectSystemBody;
    private Action<CelestialBody?>? _centerSystemBody;
    private Action? _setSystemDestination;
    private PanelContainer _systemCard = null!;
    private Label _systemPath = null!;
    private Label _systemMode = null!;
    private PanelContainer _systemInfoPanel = null!;
    private Label _systemInfoBody = null!;
    private Button _systemInfo = null!;
    private Button _systemHome = null!;
    private Button _systemWhole = null!;
    private Button _systemInner = null!;
    private Button _systemParent = null!;
    private Label _systemScale = null!;
    private Button _systemCenter = null!;
    private Button _systemTarget = null!;
    private Button _systemDestinationSearch = null!;
    private PopupMenu _systemDestinationMenu = null!;
    private CelestialBody[] _searchableDestinations = [];
    internal bool SystemDestinationSearchOpen => _systemDestinationMenu?.Visible == true;
    private Button _systemReference = null!;
    private readonly Dictionary<CelestialBody, Button> _systemButtons = new();

    internal void InstallSystemExplorer(WorldRenderer renderer, Func<CelestialBody?> selected,
        Action<CelestialBody> select, Action<CelestialBody?> center, Action setDestination, Action<CelestialBody> pickDestination, Action<bool> setExtent, Action toggleReference)
    {
        _systemRenderer = renderer;
        _readSystemSelection = selected;
        _selectSystemBody = select;
        _centerSystemBody = center;
        _setSystemDestination = setDestination;
        _systemExplorer = new Control { Name = "SystemExplorer", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        AddChild(_systemExplorer);
        _systemCard = new PanelContainer { Name = "SystemSelection" };
        var dock = MapSurface(new Color(.034f, .060f, .100f, .94f));
        dock.ContentMarginTop = dock.ContentMarginBottom = 2;
        dock.ContentMarginLeft = dock.ContentMarginRight = 5;
        dock.SetCornerRadiusAll(9);
        dock.BorderColor = new Color(.29f, .45f, .61f, .73f);
        _systemCard.AddThemeStyleboxOverride("panel", dock);
        _systemExplorer.AddChild(_systemCard);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 3);
        _systemCard.AddChild(row);

        _systemPath = MapLabel("SystemPath");
        _systemPath.AddThemeFontSizeOverride("font_size", 12);
        _systemPath.AddThemeColorOverride("font_color", new Color(.68f, .81f, .94f));
        _systemPath.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _systemPath.VerticalAlignment = VerticalAlignment.Center;
        _systemPath.MouseFilter = Control.MouseFilterEnum.Pass;
        row.AddChild(_systemPath);

        _systemHome = MapButton(row, "SystemHome", () => _centerSystemBody!(null));
        _systemWhole = MapButton(row, "SystemWhole", () => setExtent(false));
        _systemInner = MapButton(row, "SystemInner", () => setExtent(true));
        foreach (var extent in new[] { _systemWhole, _systemInner }) extent.ToggleMode = true;
        _systemParent = MapButton(row, "SystemParent", () => _centerSystemBody!(_systemRenderer!.SystemFocusBody().Parent));
        _systemCenter = MapButton(row, "SystemCenter", () =>
        {
            if (_readSystemSelection!() is { } body) _centerSystemBody!(body);
        });
        _systemTarget = MapButton(row, "SystemTarget", () => _setSystemDestination!());
        _systemDestinationSearch = MapButton(row, "SystemDestinationSearch", ShowSystemDestinationSearch);
        _systemDestinationMenu = new PopupMenu
        {
            Name = "SystemDestinationMenu", SearchBarEnabled = true, SearchBarMinItemCount = 0,
            SearchBarFuzzySearchEnabled = false, ForceNative = false,
            ShrinkWidth = false,
        };
        var searchPanel = MapSurface(new Color(.047f, .083f, .136f, .98f));
        searchPanel.SetCornerRadiusAll(8);
        _systemDestinationMenu.AddThemeStyleboxOverride("panel", searchPanel);
        _systemDestinationMenu.AddThemeStyleboxOverride("hover", MapSurface(new Color(.126f, .254f, .387f)));
        _systemDestinationMenu.AddThemeColorOverride("font_color", new Color(.86f, .92f, .98f));
        _systemExplorer.AddChild(_systemDestinationMenu);
        _systemDestinationMenu.GuiFocusChanged += control =>
        {
            if (control is LineEdit searchBox)
            {
                searchBox.PlaceholderText = _systemDestinationSearch.AccessibilityName;
                searchBox.AccessibilityName = _systemDestinationSearch.AccessibilityName;
            }
        };
        _systemDestinationMenu.IdPressed += id =>
        {
            if (_systemDestinationSearch.IsVisibleInTree() && id >= 0 && id < _searchableDestinations.Length)
                pickDestination(_searchableDestinations[(int)id]);
        };
        _systemDestinationMenu.PopupHide += () =>
        {
            if (_systemDestinationSearch.IsVisibleInTree()) _systemDestinationSearch.CallDeferred(Control.MethodName.GrabFocus);
        };
        _systemReference = MapButton(row, "SystemReference", toggleReference);
        _systemInfo = MapButton(row, "SystemInfo", () => _systemInfoPanel.Visible = !_systemInfoPanel.Visible);
        TuneToolbarButton(_systemHome, "home");
        TuneToolbarButton(_systemWhole, "whole");
        TuneToolbarButton(_systemInner, "inner");
        TuneToolbarButton(_systemParent, "back");
        TuneToolbarButton(_systemCenter, "focus");
        TuneToolbarButton(_systemTarget, "target");
        TuneToolbarButton(_systemDestinationSearch, "search");
        _systemDestinationSearch.CustomMinimumSize = new Vector2(34, 29);
        TuneToolbarButton(_systemReference, "swap");
        TuneToolbarButton(_systemInfo, "info");
        _systemInfo.CustomMinimumSize = new Vector2(34, 29);
        _systemInfo.ToggleMode = true;

        // La explicación aparece sólo al pedirla y no mueve la barra ni el mapa.
        _systemInfoPanel = new PanelContainer { Name = "SystemInfoPanel", Visible = false };
        _systemInfoPanel.AddThemeStyleboxOverride("panel", MapSurface(new Color(.055f, .094f, .149f, .99f)));
        _systemExplorer.AddChild(_systemInfoPanel);
        var help = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        help.AddThemeConstantOverride("separation", 4);
        _systemInfoPanel.AddChild(help);
        _systemMode = MapLabel("SystemContext");
        _systemMode.AddThemeFontSizeOverride("font_size", 14);
        _systemMode.AddThemeColorOverride("font_color", new Color(.84f, .94f, 1f));
        help.AddChild(_systemMode);
        _systemInfoBody = MapLabel("SystemInfoBody");
        _systemInfoBody.AddThemeFontSizeOverride("font_size", 12);
        _systemInfoBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.AddChild(_systemInfoBody);
        _systemScale = MapLabel("SystemScale");
        _systemScale.AddThemeFontSizeOverride("font_size", 11);
        _systemScale.Modulate = new Color(.65f, .77f, .90f);
        help.AddChild(_systemScale);
    }

    private void ShowSystemDestinationSearch()
    {
        if (!_systemDestinationSearch.IsVisibleInTree() || _systemRenderer!.SystemReferenceChartActive) return;
        _searchableDestinations = Sim.World.Bodies
            .Where(body => body.Parent is not null && body != Sim.CurrentBody)
            .OrderBy(WorldRenderer.LocalizedBodyName, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        _systemDestinationMenu.Clear();
        for (int i = 0; i < _searchableDestinations.Length; i++)
            _systemDestinationMenu.AddItem(WorldRenderer.LocalizedBodyName(_searchableDestinations[i]), i);
        Vector2 size = GetViewport().GetVisibleRect().Size;
        _systemDestinationMenu.MaxSize = new Vector2I(272, Math.Min(176, (int)(size.Y * .38f)));
        var bounds = new Vector2I(Math.Min(256, (int)(size.X * .80f)), _systemDestinationMenu.MaxSize.Y);
        _systemDestinationMenu.PopupCenteredClamped(bounds, .85f);
        _systemDestinationMenu.Size = bounds;
        _systemDestinationMenu.MoveToCenter();
    }

    private static void TuneToolbarButton(Button button, string glyph)
    {
        SetSystemFocusStyle(button);
        button.CustomMinimumSize = new Vector2(34, 29);
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Icon = SystemToolbarIcon(glyph);
        button.AddThemeConstantOverride("h_separation", 5);
        button.AddThemeColorOverride("font_color", new Color(.82f, .90f, .98f));
        button.AddThemeColorOverride("font_disabled_color", new Color(.43f, .53f, .63f));
        button.AddThemeColorOverride("icon_disabled_color", new Color(.52f, .59f, .68f, .61f));

        StyleBoxFlat Surface(Color fill, Color edge)
        {
            var style = MapSurface(fill);
            style.ContentMarginLeft = style.ContentMarginRight = 7;
            style.ContentMarginTop = style.ContentMarginBottom = 3;
            style.BorderColor = edge;
            return style;
        }
        button.AddThemeStyleboxOverride("normal", Surface(Colors.Transparent, Colors.Transparent));
        button.AddThemeStyleboxOverride("disabled", Surface(Colors.Transparent, Colors.Transparent));
        button.AddThemeStyleboxOverride("hover", Surface(new Color(.100f, .183f, .286f), new Color(.31f, .48f, .64f)));
        button.AddThemeStyleboxOverride("pressed", Surface(new Color(.126f, .254f, .387f), new Color(.43f, .65f, .83f)));
        button.AddThemeStyleboxOverride("hover_pressed", Surface(new Color(.155f, .294f, .440f), new Color(.49f, .71f, .87f)));
    }

    private static readonly Dictionary<string, Texture2D> SystemToolbarIcons = new();

    private static Texture2D SystemToolbarIcon(string glyph)
    {
        if (SystemToolbarIcons.TryGetValue(glyph, out var cached)) return cached;
        string path = glyph switch
        {
            "home" => "M2 7.5 8 2l6 5.5V14h-4V9H6v5H2z",
            "whole" => "M14.4 8a6.4 6.4 0 1 1-12.8 0 6.4 6.4 0 1 1 12.8 0z M8.7 8a.7.7 0 1 1-1.4 0 .7.7 0 1 1 1.4 0z",
            "inner" => "M12.5 8a4.5 4.5 0 1 1-9 0 4.5 4.5 0 1 1 9 0z M8.7 8a.7.7 0 1 1-1.4 0 .7.7 0 1 1 1.4 0z",
            "back" => "M12 8H3l4-4M3 8l4 4",
            "focus" => "M2 6V2h4m4 0h4v4m0 4v4h-4m-4 0H2v-4 M8 6v4M6 8h4",
            "target" => "M8 14l-3.6-4.1a4.4 4.4 0 1 1 7.2 0L8 14z M8.8 6.8a.8.8 0 1 1-1.6 0 .8.8 0 1 1 1.6 0z",
            "search" => "M10.6 6.7a3.9 3.9 0 1 1-7.8 0 3.9 3.9 0 0 1 7.8 0z M9.6 9.6l3.6 3.6",
            "swap" => "M2.5 5h11l-2.7-2.7m2.7 2.7-2.7 2.7M13.5 11h-11l2.7-2.7M2.5 11l2.7 2.7",
            _ => "M14 8a6 6 0 1 1-12 0 6 6 0 1 1 12 0z M8 7.4v3.7m0-6.2v.1",
        };
        using var img = new Image();
        img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 16 16'><path d='{path}' fill='none' stroke='#9ec4e9' stroke-width='1.25' stroke-linecap='round' stroke-linejoin='round'/></svg>");
        var icon = ImageTexture.CreateFromImage(img);
        SystemToolbarIcons.Add(glyph, icon);
        return icon;
    }

    private static void SetSystemFocusStyle(Button button)
    {
        button.FocusMode = Control.FocusModeEnum.All;
        var focus = MapSurface(Colors.Transparent);
        focus.BorderColor = new Color(.57f, .82f, 1);
        focus.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", focus);
    }

    private void RefreshSystemExplorer(Vector2 size, bool active, bool es)
    {
        if (_systemRenderer is null || _systemExplorer is null) return;
        _systemExplorer.Visible = active;
        if (!active)
        {
            _systemInfoPanel.Hide();
            _systemDestinationMenu.Hide();
            return;
        }

        CelestialBody focus = _systemRenderer.SystemFocusBody();
        CelestialBody? chosen = _readSystemSelection!();
        bool fixedTarget = chosen is not null && chosen == Target;
        var markers = _systemRenderer.GetSystemMarkers(size);
        var visible = markers.Select(m => m.Body).ToHashSet();
        foreach (var old in _systemButtons.Keys.Where(b => !visible.Contains(b)).ToArray())
        {
            Button button = _systemButtons[old];
            _systemExplorer.RemoveChild(button);
            button.QueueFree();
            _systemButtons.Remove(old);
        }
        foreach (var marker in markers)
        {
            CelestialBody body = marker.Body;
            if (!_systemButtons.TryGetValue(body, out Button? b))
            {
                b = MapButtonProxy(body);
                _systemButtons.Add(body, b);
            }
            b.Text = WorldRenderer.LocalizedBodyName(body);
            b.Alignment = marker.Point.X > marker.Label.GetCenter().X
                ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            b.TooltipText = b.Text;
            b.Position = marker.Label.Position;
            b.Size = marker.Label.Size;
            b.SetPressedNoSignal(body == chosen);
        }

        string home = es ? "Sistema solar" : "Solar system";
        var route = new Stack<string>();
        for (CelestialBody? node = focus; node?.Parent is not null; node = node.Parent)
            route.Push(WorldRenderer.LocalizedBodyName(node));
        bool showExtents = focus == Sim.World.Root && _systemRenderer.HasSystemInnerPlanets;
        bool inner = _systemRenderer.IsInnerSystemFocus(focus);
        var names = new List<string>(route);
        if (chosen is not null && chosen != focus) names.Add(WorldRenderer.LocalizedBodyName(chosen));
        _systemPath.Text = string.Join(" › ", names);
        _systemPath.TooltipText = _systemPath.Text;
        bool narrow = size.X < 650;
        _systemPath.Visible = !narrow && names.Count > 0;
        _systemPath.CustomMinimumSize = new Vector2(Mathf.Clamp(12 + _systemPath.Text.Length * 7, 45, 154), 0);
        _systemHome.Visible = !showExtents;
        _systemHome.Text = narrow ? (es ? "Sistema" : "System") : home;
        _systemWhole.Visible = _systemInner.Visible = showExtents;
        _systemWhole.Text = narrow ? (es ? "Sistema" : "System") : (es ? "Sistema completo" : "Whole system");
        _systemInner.Text = narrow ? (es ? "Interiores" : "Inner planets") : (es ? "Planetas interiores" : "Inner planets");
        _systemWhole.TooltipText = es ? "Ver el sistema completo, sin cambiar el destino" : "Show the whole system without changing destination";
        _systemInner.TooltipText = es ? "Acercar la carta a Mercurio, Venus, Tierra y Marte" : "Frame Mercury, Venus, Earth and Mars";
        _systemWhole.SetPressedNoSignal(!inner);
        _systemInner.SetPressedNoSignal(inner);
        _systemParent.Visible = focus.Parent?.Parent is not null;
        _systemParent.Text = focus.Parent is { } parent && _systemParent.Visible
            ? narrow ? "" : WorldRenderer.LocalizedBodyName(parent) : "";
        _systemParent.AccessibilityName = focus.Parent is { } level
            ? (es ? "Volver a " : "Back to ") + WorldRenderer.LocalizedBodyName(level) : "";
        _systemParent.TooltipText = focus.Parent is { } parentBody
            ? (es ? "Volver a " : "Back to ") + WorldRenderer.LocalizedBodyName(parentBody) : "";
        _systemCenter.Text = es ? "Centrar" : "Focus";
        _systemCenter.Disabled = chosen is null || chosen == focus;
        _systemCenter.TooltipText = es ? "Centrar el cuerpo seleccionado" : "Focus the selected body";
        bool reference = _systemRenderer.SystemReferenceChartActive;
        _systemReference.Visible = _systemRenderer.HasSystemReferenceChart;
        _systemReference.Text = reference
            ? (narrow ? (es ? "Vuelo" : "Flight") : (es ? "Mapa de vuelo" : "Flight map"))
            : (narrow ? (es ? "Planetas" : "Planets") : (es ? "Vista de planetas" : "Planet view"));
        _systemReference.AccessibilityName = reference ? (es ? "Mapa de vuelo" : "Flight map")
            : (es ? "Vista de planetas" : "Planet view");
        _systemReference.TooltipText = reference
            ? (es ? "Volver al mapa de vuelo para fijar destinos" : "Return to the flight map to set destinations")
            : (es ? "Abrir el mapa de referencia sin alterar la partida" : "Open the reference map without changing the flight");
        _systemTarget.Visible = !reference;
        _systemDestinationSearch.Visible = !reference;
        _systemDestinationSearch.AccessibilityName = es ? "Buscar destino" : "Find destination";
        _systemDestinationSearch.TooltipText = _systemDestinationSearch.AccessibilityName;
        if (reference) _systemDestinationMenu.Hide();
        _systemMode.Text = reference
            ? (es ? "Mapa de referencia · " : "Reference map · ") + _systemRenderer.SystemChartDateLabel
            : (es ? "Mapa de vuelo" : "Flight map");
        _systemScale.Text = _systemRenderer.UsesSystemOverviewScale(size)
            ? (es ? "Distancias y tamaños esquemáticos" : "Schematic distances and sizes")
            : (es ? "Distancias proporcionales · tamaños esquemáticos" : "Proportional distances · schematic sizes");
        _systemInfo.AccessibilityName = es ? "Información del mapa" : "Map information";
        _systemInfo.TooltipText = es ? "Información del mapa" : "Map information";
        _systemInfoBody.Text = reference
            ? (es ? "Posiciones de ocho planetas: JPL aproximado.\nLos demás cuerpos usan el modelo del juego.\nLa nave y los destinos están en el mapa de vuelo."
                  : "Positions of eight planets: approximate JPL data.\nOther bodies use the game model.\nYour ship and destinations are on the flight map.")
            : (es ? "Centra un cuerpo o fíjalo como destino.\nLa vista de referencia no cambia tu vuelo."
                  : "Focus a body or set it as a destination.\nReference view does not change your flight.");
        _systemInfo.AccessibilityDescription = _systemMode.Text + ". " + _systemInfoBody.Text + " " + _systemScale.Text;
        _systemTarget.Text = fixedTarget
            ? (es ? "Quitar destino" : "Clear destination") : (es ? "Fijar destino" : "Set destination");
        _systemTarget.Disabled = !fixedTarget && (chosen is null || chosen.Parent is null || chosen == Sim.CurrentBody);
        Vector2 minimum = _systemCard.GetCombinedMinimumSize();
        _systemCard.Size = minimum;
        _systemCard.Position = new Vector2((size.X - _systemCard.Size.X) * .5f,
            Mathf.Max(0, size.Y - 10 - _systemCard.Size.Y));
        _systemInfo.SetPressedNoSignal(_systemInfoPanel.Visible);
        if (_systemInfoPanel.Visible)
        {
            float helpWidth = Math.Max(1f, Math.Min(330f, size.X - 24f));
            _systemInfoBody.CustomMinimumSize = new Vector2(Math.Max(1f, helpWidth - 18f), 0);
            _systemInfoPanel.Size = new Vector2(helpWidth, _systemInfoPanel.GetCombinedMinimumSize().Y);
            _systemInfoPanel.Position = new Vector2(Mathf.Clamp(_systemCard.Position.X + _systemCard.Size.X
                    - _systemInfoPanel.Size.X, 12f, Math.Max(12f, size.X - 12f - _systemInfoPanel.Size.X)),
                Mathf.Max(0, _systemCard.Position.Y - _systemInfoPanel.Size.Y - 6));
        }
    }

    private Button MapButtonProxy(CelestialBody body)
    {
        var b = new Button
        {
            Name = "Explore" + body.CodeName, ToggleMode = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        b.AddThemeFontSizeOverride("font_size", 13);
        var quiet = MapSurface(Colors.Transparent);
        quiet.BorderColor = Colors.Transparent;
        b.AddThemeStyleboxOverride("normal", quiet);
        b.AddThemeStyleboxOverride("hover", MapSurface(new Color(.078f, .139f, .214f, .88f)));
        b.AddThemeStyleboxOverride("pressed", MapSurface(new Color(.106f, .194f, .276f, .94f)));
        b.AddThemeColorOverride("font_color", new Color(.66f, .75f, .84f));
        b.AddThemeColorOverride("font_hover_color", new Color(.87f, .94f, 1f));
        b.AddThemeColorOverride("font_pressed_color", new Color(.91f, .96f, 1f));
        b.AddThemeColorOverride("font_outline_color", new Color(.01f, .025f, .042f, .96f));
        b.AddThemeConstantOverride("outline_size", 4);
        SetSystemFocusStyle(b);
        b.Pressed += () => _selectSystemBody!(body);
        _systemExplorer!.AddChild(b);
        _systemExplorer.MoveChild(b, _systemCard.GetIndex());
        return b;
    }
}
