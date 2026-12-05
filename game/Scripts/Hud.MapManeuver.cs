using System;
using System.Globalization;
using Godot;
using Ors.Core.Orbital;

namespace Ors.Game;

public partial class Hud
{
    private Func<bool>? _hasProjectedTrace;
    private PanelContainer _mapManeuver = null!;
    private Label _mapManeuverTitle = null!;
    private Label _mapManeuverData = null!;
    private Label _mapManeuverBudget = null!;
    private Label _mapManeuverResult = null!;
    private Label _mapManeuverCurrent = null!;
    private Label _mapManeuverForecast = null!;
    private Label _mapManeuverPlanned = null!;
    private Label _mapManeuverTransfer = null!;

    private void InstallMapManeuverCard(Container menu)
    {
        _mapManeuver = new PanelContainer { Name = "MapManeuverPreview", Visible = false };
        _mapManeuver.AddThemeStyleboxOverride("panel", MapSurface(new Color(.07f, .11f, .175f)));
        menu.AddChild(_mapManeuver);

        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 3);
        _mapManeuver.AddChild(rows);
        _mapManeuverTitle = MapLabel("MapManeuverTitle");
        rows.AddChild(_mapManeuverTitle);
        _mapManeuverData = MapLabel("MapManeuverData");
        _mapManeuverData.AddThemeFontSizeOverride("font_size", 13);
        _mapManeuverData.MouseFilter = Control.MouseFilterEnum.Pass;
        rows.AddChild(_mapManeuverData);
        _mapManeuverBudget = MapLabel("MapManeuverBudget");
        _mapManeuverBudget.AddThemeFontSizeOverride("font_size", 12);
        _mapManeuverBudget.MouseFilter = Control.MouseFilterEnum.Pass;
        rows.AddChild(_mapManeuverBudget);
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

    private void RefreshMapManeuverCard(MapHudView view, bool es, CultureInfo culture)
    {
        var node = Node;
        _mapManeuver.Visible = view == MapHudView.Orbital && node is not null;
        if (!_mapManeuver.Visible || node is null) return;

        _mapManeuverTitle.Text = es ? "Maniobra seleccionada" : "Selected maneuver";
        static string Number(double n, CultureInfo format)
            => double.IsFinite(n) ? n.ToString("0.#", format) : "—";

        double wait = node.TimeUntil(Sim.Time);
        string clock = wait < 0
            ? (es ? "Ya pasó" : "Time passed")
            : $"{(es ? "En" : "In")} {Number(System.Math.Ceiling(wait), culture)} s";
        _mapManeuverData.Text = $"Δv {Number(node.TotalDeltaV, culture)} m/s · {clock}";
        _mapManeuverData.TooltipText = node.ReferenceOrbit.IsClosed
            ? (es ? "Arrastra el anillo del nodo por la órbita para cambiar su momento. No ejecuta la quema."
                : "Drag the node ring along the orbit to change its time. Does not execute the burn.")
            : (es ? "La trayectoria abierta no permite recolocar el nodo por vueltas."
                : "Open trajectories do not support moving the node by revolutions.");
        var budget = ManoeuvreBudget.Evaluate(node, Vessel);
        _mapManeuverBudget.TooltipText = es
            ? "Estimación ideal al activar los motores líquidos libres de la etapa. No incluye giro, gravedad, cambios de etapa ni consumo de sólidos."
            : "Ideal estimate with usable liquid engines in the current stage enabled. Excludes turning, gravity, staging and solid fuel consumption.";
        _mapManeuverBudget.Text = budget.State switch
        {
            ManoeuvreBudgetState.Ready => FormatReady(),
            ManoeuvreBudgetState.InsufficientFuel => $"{(es ? "Reserva insuficiente" : "Insufficient reserve")} · −{Number(-budget.RemainingMargin!.Value, culture)} m/s",
            ManoeuvreBudgetState.NoFuel => es ? "Sin combustible líquido" : "No liquid fuel",
            ManoeuvreBudgetState.NoEngine => es ? "Sin motor líquido libre" : "No usable liquid engine",
            ManoeuvreBudgetState.NoControl => es ? "Sin control de la nave" : "No vessel control",
            ManoeuvreBudgetState.AlreadyZero => es ? "No requiere quema" : "No burn needed",
            _ => es ? "Sin estimación de quema" : "No burn estimate"
        };
        bool ready = budget.State is ManoeuvreBudgetState.Ready or ManoeuvreBudgetState.AlreadyZero;
        _mapManeuverBudget.AddThemeColorOverride("font_color", ready
            ? new Color(.83f, .94f, 1f) : new Color(1f, .79f, .4f));

        string FormatReady()
        {
            double until = budget.StartTime!.Value - Sim.Time;
            string reserve = double.IsPositiveInfinity(budget.AvailableDeltaV!.Value)
                ? "∞" : Number(budget.AvailableDeltaV.Value, culture);
            string start = until < 0
                ? (es ? "inicio pasado" : "start passed")
                : $"{(es ? "inicia en" : "start in")} {Number(System.Math.Ceiling(until), culture)} s";
            string margin = double.IsPositiveInfinity(budget.RemainingMargin!.Value)
                ? "∞" : Number(budget.RemainingMargin.Value, culture);
            return $"{(es ? "Reserva" : "Reserve")} {reserve} (+{margin}) m/s\n"
                + $"{(es ? "Quema" : "Burn")} {Number(budget.Duration!.Value, culture)} s · {start}"
                + (budget.RequiresEngineEnable ? (es ? "\nRequiere encender motor" : "\nRequires engine activation") : "");
        }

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
        _mapManeuverCurrent.Visible = Sim.CurrentOrbit is not null;
        _mapManeuverCurrent.Text = es ? "━━  Órbita actual" : "━━  Current orbit";
        _mapManeuverForecast.Visible = _hasProjectedTrace?.Invoke() == true;
        _mapManeuverForecast.Text = es ? "– –  Tramo futuro" : "– –  Future segment";
        _mapManeuverPlanned.Visible = predicted is not null;
        _mapManeuverPlanned.Text = es ? "–·–  Resultado de la maniobra" : "–·–  Maneuver result";
        _mapManeuverTransfer.Visible = Transfer is not null;
        _mapManeuverTransfer.Text = es ? "━━  Transferencia propuesta" : "━━  Proposed transfer";
    }
}
