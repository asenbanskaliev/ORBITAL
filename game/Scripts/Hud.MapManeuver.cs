using System;
using System.Globalization;
using System.Collections.Generic;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Godot;

namespace Ors.Game;

public partial class Hud
{
    private Func<bool>? _hasProjectedTrace;
    private PanelContainer _mapManeuver = null!;
    private Label _mapManeuverTitle = null!;
    private Label _mapManeuverData = null!;
    private Label _mapManeuverResult = null!;
    private Label _mapManeuverCurrent = null!;
    private Label _mapManeuverForecast = null!;
    private Label _mapManeuverPlanned = null!;
    private Label _mapManeuverTransfer = null!;

    private ManoeuvreNode? _pickedMapNode;
    private Control _mapNodeLayer = null!;
    private Button _mapNodeHit = null!, _mapNodeDetail = null!;
    private bool _mapNodeExpanded;
    private Func<Vector2, Vec2d, Vector2>? _projectMapNode;
    private Func<bool>? _mapWindowTraceVisible;
    private readonly List<Rect2> _mapNodeSpace = new();

    internal void ConnectMapManeuverProjection(Func<Vector2, Vec2d, Vector2> project, Func<bool> transferTraceVisible)
        => (_projectMapNode, _mapWindowTraceVisible) = (project, transferTraceVisible);

    private void InstallMapManeuverCard()
    {
        _mapNodeLayer = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _compactMapControls.AddChild(_mapNodeLayer);
        _mapNodeHit = MapButton((Container)_mapNodeLayer, "MapNodeHit", () =>
        {
            _pickedMapNode = _pickedMapNode is null ? Node : null;
            _mapNodeExpanded = false;
        });
        _mapNodeHit.CustomMinimumSize = new Vector2(26, 26);
        foreach (string key in new[] { "normal", "hover", "pressed" })
        {
            var surface = MapSurface(key == "normal" ? Colors.Transparent : new Color(.22f, .14f, .09f, .35f));
            surface.SetBorderWidthAll(0);
            _mapNodeHit.AddThemeStyleboxOverride(key, surface);
        }
        _mapManeuver = new PanelContainer { Name = "MapManeuverPreview", Visible = false };
        _mapManeuver.AddThemeStyleboxOverride("panel", MapSurface(new Color(.07f, .11f, .175f)));
        _compactMapControls.AddChild(_mapManeuver);

        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 3);
        _mapManeuver.AddChild(rows);
        var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddChild(header);
        _mapManeuverTitle = MapLabel("MapManeuverTitle");
        _mapManeuverTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(_mapManeuverTitle);
        _mapNodeDetail = MapStepButton(header, "MapNodeDetail", "+", () => _mapNodeExpanded = !_mapNodeExpanded);
        MapStepButton(header, "MapNodeClose", "×", () => _pickedMapNode = null);
        _mapManeuverData = MapLabel("MapManeuverData");
        _mapManeuverData.AddThemeFontSizeOverride("font_size", 13);
        rows.AddChild(_mapManeuverData);
        _mapManeuverResult = MapLabel("MapManeuverResult");
        _mapManeuverResult.AddThemeFontSizeOverride("font_size", 12);
        _mapManeuverResult.MouseFilter = Control.MouseFilterEnum.Pass;
        rows.AddChild(_mapManeuverResult);

        _mapManeuverCurrent = ManeuverLegend(rows, "MapCurrentTraceLegend", WorldRenderer.MapCurrentTraceInk);
        _mapManeuverForecast = ManeuverLegend(rows, "MapFutureTraceLegend", WorldRenderer.MapForecastTraceInk);
        _mapManeuverPlanned = ManeuverLegend(rows, "MapPlannedTraceLegend", WorldRenderer.MapManeuverTraceInk);
        _mapManeuverTransfer = ManeuverLegend(rows, "MapTransferLegend", WorldRenderer.MapTransferTraceInk);
    }

    private static Label ManeuverLegend(Container parent, string name, Color ink)
    {
        var label = MapLabel(name);
        label.AddThemeFontSizeOverride("font_size", 12);
        // En el panel se sube sólo la opacidad del texto, no de la trayectoria.
        label.AddThemeColorOverride("font_color", new Color(ink.R, ink.G, ink.B));
        parent.AddChild(label);
        return label;
    }

    private void RefreshContextualMapManeuver(MapHudView view, Vector2 viewport, bool es, CultureInfo culture)
    {
        var node = Node;
        if (view != MapHudView.Orbital || node is null || _projectMapNode is null)
        {
            _mapManeuver.Hide();
            _mapNodeLayer.Hide();
            _pickedMapNode = null;
            return;
        }

        _mapNodeSpace.Clear();
        ReserveMapSpace(_mapNodeSpace, false);
        ReserveMapWindowControls(_mapNodeSpace);
        Rect2 bounds = new(new Vector2(8, 8), viewport - new Vector2(16, 16));
        bool Fits(Rect2 rect) => bounds.Encloses(rect) && !_mapNodeSpace.Exists(item => rect.Intersects(item.Grow(3)));
        var hit = new Rect2(_projectMapNode(viewport, node.NodeState.Position) - new Vector2(13, 13), new Vector2(26, 26));
        _mapNodeLayer.Visible = Fits(hit);
        _mapNodeLayer.Position = hit.Position;
        _mapNodeHit.TooltipText = es ? "Ver maniobra planificada" : "Show planned maneuver";
        if (_pickedMapNode is null)
        {
            _mapManeuver.Hide();
            return;
        }

        _pickedMapNode = node;
        if (_mapNodeLayer.Visible) _mapNodeSpace.Add(hit);
        Vector2 ship = _projectMapNode(viewport, Sim.RigidBody.Position);
        _mapNodeSpace.Add(new Rect2(ship - new Vector2(21, 21), new Vector2(148, 42)));
        _mapNodeDetail.Text = _mapNodeExpanded ? "−" : "+";
        _mapNodeDetail.TooltipText = es ? "Detalles de la trayectoria" : "Trajectory details";
        _mapManeuverTitle.Text = es ? "Maniobra seleccionada" : "Selected maneuver";
        static string Number(double n, CultureInfo format)
            => double.IsFinite(n) ? n.ToString("0.#", format) : "—";

        double wait = node.TimeUntil(Sim.Time);
        string clock = wait < 0
            ? (es ? "Ya pasó" : "Time passed")
            : $"{(es ? "En" : "In")} {Number(System.Math.Ceiling(wait), culture)} s";
        _mapManeuverData.Text = $"Δv {Number(node.TotalDeltaV, culture)} m/s · {clock}";

        var predicted = node.ResultingOrbit;
        _mapManeuverResult.TooltipText = string.Empty;
        if (WorldRenderer.MapApsides(predicted, Sim.CurrentBody.Radius) is { } apsides)
        {
            _mapManeuverResult.Text = $"{(es ? "Resultado:" : "Result:")} "
                + $"{WorldRenderer.ApsisLabel(apsides.Pe, false)} · {WorldRenderer.ApsisLabel(apsides.Ap, true)}";
            _mapManeuverResult.TooltipText = PlainMapApsides(apsides, es, culture);
        }
        else
        {
            _mapManeuverResult.Text = predicted is null
                ? (es ? "No se calculó la trayectoria" : "No trajectory computed")
                : predicted.IsClosed
                    ? (es ? "Resultado: órbita cerrada" : "Result: closed orbit")
                    : (es ? "Resultado: trayectoria abierta" : "Result: open trajectory");
        }

        // La leyenda no simula una tercera línea en una órbita sin encuentro.
        _mapManeuverCurrent.Visible = _mapNodeExpanded && Sim.CurrentOrbit is not null;
        _mapManeuverCurrent.Text = es ? "━━  Órbita actual" : "━━  Current orbit";
        _mapManeuverForecast.Visible = _mapNodeExpanded && _hasProjectedTrace?.Invoke() == true;
        _mapManeuverForecast.Text = es ? "– –  Tramo futuro" : "– –  Future segment";
        _mapManeuverPlanned.Visible = _mapNodeExpanded && predicted is not null;
        _mapManeuverPlanned.Text = es ? "–·–  Resultado de la maniobra" : "–·–  Maneuver result";
        _mapManeuverTransfer.Visible = _mapNodeExpanded && _mapWindowTraceVisible?.Invoke() == true;
        _mapManeuverTransfer.Text = es ? "━━  Transferencia propuesta" : "━━  Proposed transfer";
        var size = _mapManeuver.GetCombinedMinimumSize();
        foreach (var candidate in new[] { new Vector2(viewport.X - size.X - 12, 57), new Vector2(16, 68),
            new Vector2(viewport.X - size.X - 12, viewport.Y - size.Y - 48), new Vector2(16, viewport.Y - size.Y - 48) })
        {
            if (!Fits(new Rect2(candidate, size))) continue;
            _mapManeuver.Position = candidate;
            _mapManeuver.Size = size;
            _mapManeuver.Show();
            return;
        }
        _mapManeuver.Hide();
    }
}
