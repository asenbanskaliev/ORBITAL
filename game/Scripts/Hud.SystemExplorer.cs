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
    private Label _systemInfoTitle = null!;
    private Label _systemInfoBody = null!;
    private Button _systemInfo = null!;
    private Button _systemHome = null!;
    private Button _systemWhole = null!;
    private Button _systemInner = null!;
    private Button _systemParent = null!;
    private Label _systemScale = null!;
    private Button _systemCenter = null!;
    private Button _systemTarget = null!;
    private Button _systemReference = null!;
    private readonly Dictionary<CelestialBody, Button> _systemButtons = new();

    internal void InstallSystemExplorer(WorldRenderer renderer, Func<CelestialBody?> selected,
        Action<CelestialBody> select, Action<CelestialBody?> center, Action setDestination, Action<bool> setExtent, Action toggleReference)
    {
        _systemRenderer = renderer;
        _readSystemSelection = selected;
        _selectSystemBody = select;
        _centerSystemBody = center;
        _setSystemDestination = setDestination;
        _systemExplorer = new Control { Name = "SystemExplorer", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        AddChild(_systemExplorer);
        _systemCard = new PanelContainer { Name = "SystemSelection" };
        var dock = MapSurface(new Color(.042f, .073f, .120f, .98f));
        dock.ContentMarginTop = dock.ContentMarginBottom = 3;
        dock.BorderColor = new Color(.30f, .49f, .68f, .84f);
        _systemCard.AddThemeStyleboxOverride("panel", dock);
        _systemExplorer.AddChild(_systemCard);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 5);
        _systemCard.AddChild(row);

        _systemMode = MapLabel("SystemContext");
        _systemMode.AddThemeFontSizeOverride("font_size", 13);
        _systemMode.AddThemeColorOverride("font_color", new Color(.84f, .94f, 1f));
        _systemMode.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _systemMode.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_systemMode);
        _systemPath = MapLabel("SystemPath");
        _systemPath.AddThemeFontSizeOverride("font_size", 12);
        _systemPath.AddThemeColorOverride("font_color", new Color(.68f, .81f, .94f));
        _systemPath.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _systemPath.VerticalAlignment = VerticalAlignment.Center;
        _systemPath.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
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
        _systemReference = MapButton(row, "SystemReference", toggleReference);
        _systemInfo = MapButton(row, "SystemInfo", () => _systemInfoPanel.Visible = !_systemInfoPanel.Visible);
        foreach (var b in new[] { _systemHome, _systemWhole, _systemInner, _systemParent, _systemCenter, _systemTarget, _systemReference, _systemInfo })
        {
            SetSystemFocusStyle(b);
            b.CustomMinimumSize = new Vector2(26, 29);
            b.AddThemeFontSizeOverride("font_size", 13);
        }
        _systemInfo.CustomMinimumSize = new Vector2(32, 29);
        _systemInfo.Text = "ⓘ";
        _systemInfo.ToggleMode = true;

        // La explicación aparece sólo al pedirla y no mueve la barra ni el mapa.
        _systemInfoPanel = new PanelContainer { Name = "SystemInfoPanel", Visible = false };
        _systemInfoPanel.AddThemeStyleboxOverride("panel", MapSurface(new Color(.055f, .094f, .149f, .99f)));
        _systemExplorer.AddChild(_systemInfoPanel);
        var help = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        help.AddThemeConstantOverride("separation", 4);
        _systemInfoPanel.AddChild(help);
        _systemInfoTitle = MapLabel("SystemInfoTitle");
        help.AddChild(_systemInfoTitle);
        _systemInfoBody = MapLabel("SystemInfoBody");
        _systemInfoBody.AddThemeFontSizeOverride("font_size", 12);
        _systemInfoBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.AddChild(_systemInfoBody);
        _systemScale = MapLabel("SystemScale");
        _systemScale.AddThemeFontSizeOverride("font_size", 11);
        _systemScale.Modulate = new Color(.65f, .77f, .90f);
        help.AddChild(_systemScale);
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

        string home = es ? "Sistema Solar" : "Solar system";
        var route = new Stack<string>();
        for (CelestialBody? node = focus; node?.Parent is not null; node = node.Parent)
            route.Push(WorldRenderer.LocalizedBodyName(node));
        bool showExtents = focus == Sim.World.Root && _systemRenderer.HasSystemInnerPlanets;
        bool inner = _systemRenderer.IsInnerSystemFocus(focus);
        var names = new List<string> { inner ? (es ? "Planetas interiores" : "Inner planets") : home };
        names.AddRange(route);
        if (chosen is not null && chosen != focus) names.Add(WorldRenderer.LocalizedBodyName(chosen));
        _systemPath.Text = string.Join(" › ", names);
        _systemPath.TooltipText = _systemPath.Text;
        bool narrow = size.X < 740;
        _systemPath.Visible = !narrow;
        _systemMode.CustomMinimumSize = new Vector2(narrow ? 112 : 218, 0);
        _systemHome.Visible = !showExtents;
        _systemHome.Text = narrow ? (es ? "Sistema" : "System") : home;
        _systemWhole.Visible = _systemInner.Visible = showExtents;
        _systemWhole.Text = narrow ? (es ? "Todo" : "All") : (es ? "Sistema completo" : "Whole system");
        _systemInner.Text = narrow ? (es ? "Interior" : "Inner") : (es ? "Planetas interiores" : "Inner planets");
        _systemWhole.TooltipText = es ? "Ver el sistema completo, sin cambiar el destino" : "Show the whole system without changing destination";
        _systemInner.TooltipText = es ? "Acercar la carta a Mercurio, Venus, Tierra y Marte" : "Frame Mercury, Venus, Earth and Mars";
        _systemWhole.SetPressedNoSignal(!inner);
        _systemInner.SetPressedNoSignal(inner);
        _systemParent.Visible = focus.Parent?.Parent is not null;
        _systemParent.Text = focus.Parent is { } parent && _systemParent.Visible
            ? narrow ? "‹" : "‹ " + WorldRenderer.LocalizedBodyName(parent) : "";
        _systemParent.TooltipText = focus.Parent is { } parentBody
            ? (es ? "Volver a " : "Back to ") + WorldRenderer.LocalizedBodyName(parentBody) : "";
        _systemCenter.Text = es ? "Centrar" : "Focus";
        _systemCenter.Disabled = chosen is null || chosen == focus;
        bool reference = _systemRenderer.SystemReferenceChartActive;
        _systemReference.Visible = _systemRenderer.HasSystemReferenceChart;
        _systemReference.Text = reference
            ? (narrow ? (es ? "Vuelo" : "Flight") : (es ? "Mapa de vuelo" : "Flight map"))
            : (narrow ? (es ? "Ref." : "Ref.") : (es ? "Referencia" : "Reference"));
        _systemReference.TooltipText = reference
            ? (es ? "Volver al mapa de vuelo para fijar destinos" : "Return to the flight map to set destinations")
            : (es ? "Abrir el mapa de referencia sin alterar la partida" : "Open the reference map without changing the flight");
        _systemTarget.Visible = !reference;
        _systemMode.Text = reference
            ? (es ? "Mapa de referencia · " : "Reference map · ") + _systemRenderer.SystemChartDateLabel
            : (es ? "Mapa de vuelo" : "Flight map");
        _systemMode.TooltipText = _systemMode.Text;
        _systemMode.MouseFilter = Control.MouseFilterEnum.Pass;
        _systemMode.SizeFlagsHorizontal = narrow ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin;
        _systemScale.Text = _systemRenderer.UsesSystemOverviewScale(size)
            ? (es ? "Distancias y tamaños esquemáticos" : "Schematic distances and sizes")
            : (es ? "Distancias proporcionales · tamaños esquemáticos" : "Proportional distances · schematic sizes");
        _systemInfo.AccessibilityName = es ? "Información del mapa" : "Map information";
        _systemInfo.TooltipText = es ? "Información del mapa" : "Map information";
        _systemInfoTitle.Text = _systemInfo.AccessibilityName;
        _systemInfoBody.Text = reference
            ? (es ? "Posiciones aproximadas de ocho planetas, calculadas con datos JPL para la fecha simulada. Los demás cuerpos usan el modelo del juego. Para fijar destinos y ver la nave, abre el mapa de vuelo."
                  : "Approximate positions of eight planets, computed from JPL data for the simulated date. Other bodies use the game model. To set destinations and see your ship, open the flight map.")
            : (es ? "El mapa de vuelo muestra las posiciones del juego y permite fijar destinos. Selecciona un cuerpo para centrarlo. La vista de referencia no cambia tu vuelo."
                  : "The flight map shows in-game positions and lets you set destinations. Select a body to focus it. Reference view does not change your flight.");
        _systemInfo.AccessibilityDescription = _systemInfoBody.Text + " " + _systemScale.Text;
        _systemTarget.Text = fixedTarget
            ? (es ? "Quitar destino" : "Clear destination") : (es ? "Fijar destino" : "Set destination");
        _systemTarget.Disabled = !fixedTarget && (chosen is null || chosen.Parent is null || chosen == Sim.CurrentBody);
        float width = Math.Max(1f, Math.Min(size.X - 24f, 1030f));
        _systemCard.Size = new Vector2(width, _systemCard.GetCombinedMinimumSize().Y);
        _systemCard.Position = new Vector2((size.X - _systemCard.Size.X) * .5f,
            Mathf.Max(0, size.Y - 10 - _systemCard.Size.Y));
        _systemInfo.SetPressedNoSignal(_systemInfoPanel.Visible);
        if (_systemInfoPanel.Visible)
        {
            float helpWidth = Math.Min(358f, width);
            _systemInfoBody.CustomMinimumSize = new Vector2(Math.Max(1f, helpWidth - 18f), 0);
            _systemInfoPanel.Size = new Vector2(helpWidth, _systemInfoPanel.GetCombinedMinimumSize().Y);
            _systemInfoPanel.Position = new Vector2(_systemCard.Position.X + _systemCard.Size.X - _systemInfoPanel.Size.X,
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
