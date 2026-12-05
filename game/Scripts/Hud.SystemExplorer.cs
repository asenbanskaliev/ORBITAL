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
    private Label _systemContext = null!;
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
        _systemCard.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .95f)));
        _systemExplorer.AddChild(_systemCard);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 3);
        _systemCard.AddChild(column);
        _systemPath = MapLabel("SystemPath");
        _systemPath.AddThemeColorOverride("font_color", new Color(.82f, .90f, .98f));
        column.AddChild(_systemPath);
        _systemContext = MapLabel("SystemContext");
        _systemContext.AddThemeFontSizeOverride("font_size", 12);
        column.AddChild(_systemContext);
        _systemScale = MapLabel("SystemScale");
        _systemScale.AddThemeFontSizeOverride("font_size", 11);
        _systemScale.Modulate = new Color(.65f, .77f, .90f);
        column.AddChild(_systemScale);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 6);
        column.AddChild(row);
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
        foreach (var b in new[] { _systemHome, _systemWhole, _systemInner, _systemParent, _systemCenter, _systemTarget, _systemReference }) SetSystemFocusStyle(b);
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
        if (!active) return;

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
        _systemContext.Text = chosen is null
            ? (es ? "Selecciona un cuerpo para explorarlo" : "Select a body to explore")
            : fixedTarget ? (es ? "Destino fijado" : "Destination set") : (es ? "Vista previa • sin cambiar el vuelo" : "Preview • flight unchanged");
        var described = chosen ?? focus;
        int children = described == focus ? markers.Count - 1 : Sim.World.Bodies.Count(b => b.Parent == described);
        if (children > 0)
        {
            string bodies = children == 1 ? (es ? "1 cuerpo en órbita" : "1 orbiting body")
                : (es ? $"{children} cuerpos en órbita" : $"{children} orbiting bodies");
            _systemContext.Text += " · " + bodies;
        }
        _systemScale.Text = _systemRenderer.UsesSystemOverviewScale(size)
            ? (es ? "Distancias y tamaños esquemáticos" : "Schematic distances and sizes")
            : (es ? "Distancias proporcionales · tamaños esquemáticos" : "Proportional distances · schematic sizes");
        _systemHome.Visible = !showExtents;
        _systemHome.Text = home;
        _systemWhole.Visible = _systemInner.Visible = showExtents;
        _systemWhole.Text = es ? "Sistema completo" : "Whole system";
        _systemInner.Text = es ? "Planetas interiores" : "Inner planets";
        _systemWhole.TooltipText = es ? "Ver el sistema completo, sin cambiar el destino" : "Show the whole system without changing destination";
        _systemInner.TooltipText = es ? "Acercar la carta a Mercurio, Venus, Tierra y Marte" : "Frame Mercury, Venus, Earth and Mars";
        _systemWhole.SetPressedNoSignal(!inner);
        _systemInner.SetPressedNoSignal(inner);
        _systemParent.Visible = focus.Parent?.Parent is not null;
        _systemParent.Text = focus.Parent is { } parent && _systemParent.Visible
            ? "‹ " + WorldRenderer.LocalizedBodyName(parent) : "";
        _systemCenter.Text = es ? "Centrar" : "Focus";
        _systemCenter.Disabled = chosen is null || chosen == focus;
        bool reference = _systemRenderer.SystemReferenceChartActive;
        _systemReference.Visible = _systemRenderer.HasSystemReferenceChart;
        _systemReference.Text = reference ? (es ? "Mapa de vuelo" : "Flight map") : (es ? "Vista de planetas" : "Planet view");
        _systemReference.AccessibilityName = _systemReference.Text;
        _systemReference.TooltipText = es
            ? "Ver las posiciones de los planetas sin cambiar tu vuelo" : "See where the planets are without changing your flight";
        _systemTarget.Visible = !reference;
        if (reference)
        {
            _systemContext.Text = (es ? "JPL aprox. · 8 planetas · " : "Approx. JPL · 8 planets · ") + _systemRenderer.SystemChartDateLabel;
            _systemReference.TooltipText = es ? "Volver al mapa de vuelo para fijar destinos" : "Return to the flight map to set destinations";
            _systemScale.Text = es ? "Escala esquemática · resto de cuerpos del juego" : "Schematic scale · other bodies from the game";
        }
        _systemTarget.Text = fixedTarget
            ? (es ? "Quitar destino" : "Clear destination") : (es ? "Fijar destino" : "Set destination");
        _systemTarget.Disabled = !fixedTarget && (chosen is null || chosen.Parent is null || chosen == Sim.CurrentBody);
        _systemCard.Size = _systemCard.GetCombinedMinimumSize();
        _systemCard.Position = new Vector2(Mathf.Max(12, (size.X - _systemCard.Size.X) * .5f),
            Mathf.Max(0, size.Y - 12 - _systemCard.Size.Y));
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
        return b;
    }
}
