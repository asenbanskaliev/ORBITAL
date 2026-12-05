using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Malla bajo demanda. La posición de la nave, su nodo y el piloto no se alteran.
public partial class Hud
{
    private const int MapWindowSamples = 5;
    private Button _mapWindowsOpenButton = null!;
    private PanelContainer _mapWindowsCard = null!;
    private Label _mapWindowsTitle = null!, _mapWindowsEpoch = null!, _mapWindowsDetail = null!, _mapWindowsNote = null!;
    private Button _mapWindowsRefresh = null!, _mapWindowsBack = null!;
    private readonly Button[] _mapWindowButtons = new Button[MapWindowSamples * MapWindowSamples];
    private readonly Label[] _mapWindowDepartures = new Label[MapWindowSamples];
    private readonly Label[] _mapWindowDurations = new Label[MapWindowSamples];
    private Label _mapWindowsAxis = null!;
    private IReadOnlyList<LambertWindowCell> _mapWindowCells = Array.Empty<LambertWindowCell>();
    private FlightSimulator? _mapWindowFlight;
    private CelestialBody? _mapWindowTarget;
    private CelestialBody? _mapWindowBody;
    private double _mapWindowEpochSeconds;
    private int _mapWindowSelected = -1;
    private bool _mapWindowsOpen;
    private bool? _mapWindowsSpanish;
    internal LambertWindowCell? MapWindowSelection => _mapWindowSelected >= 0
        ? _mapWindowCells[_mapWindowSelected] : null;

    private void InstallMapWindows(VBoxContainer actions, VBoxContainer detail)
    {
        _mapWindowsOpenButton = MapButton(detail, "MapWindowsOpen", OpenMapWindows);
        SetSystemFocusStyle(_mapWindowsOpenButton);
        _mapWindowsOpenButton.FocusMode = Control.FocusModeEnum.Click;
        _mapWindowsCard = new PanelContainer { Name = "MapWindowsCard", Visible = false };
        _mapWindowsCard.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .99f)));
        actions.AddChild(_mapWindowsCard);
        var rows = new VBoxContainer { CustomMinimumSize = new Vector2(322, 0) };
        rows.AddThemeConstantOverride("separation", 5);
        _mapWindowsCard.AddChild(rows);
        _mapWindowsTitle = AddLabel("MapWindowsTitle", 15);
        _mapWindowsEpoch = AddLabel("MapWindowsEpoch", 12);
        var grid = new GridContainer { Columns = MapWindowSamples + 1 };
        grid.AddThemeConstantOverride("h_separation", 3);
        grid.AddThemeConstantOverride("v_separation", 3);
        rows.AddChild(grid);
        _mapWindowsAxis = GridLabel();
        for (int j = 0; j < MapWindowSamples; j++) _mapWindowDurations[j] = GridLabel();
        for (int i = 0; i < MapWindowSamples; i++)
        {
            _mapWindowDepartures[i] = GridLabel();
            for (int j = 0; j < MapWindowSamples; j++)
            {
                int index = i * MapWindowSamples + j;
                var cell = MapButton(grid, "MapWindowCell" + index, () => SelectMapWindow(index));
                cell.CustomMinimumSize = new Vector2(47, 30);
                cell.AddThemeFontSizeOverride("font_size", 11);
                cell.FocusMode = Control.FocusModeEnum.Click;
                SetSystemFocusStyle(cell);
                cell.ToggleMode = true;
                _mapWindowButtons[index] = cell;
            }
        }
        _mapWindowsDetail = AddLabel("MapWindowsDetail", 12);
        _mapWindowsNote = AddLabel("MapWindowsNote", 11);
        _mapWindowsNote.AddThemeColorOverride("font_color", new Color(.83f, .87f, .94f));
        var buttons = new HBoxContainer();
        rows.AddChild(buttons);
        _mapWindowsRefresh = MapButton(buttons, "MapWindowsRefresh", RecalculateMapWindows);
        _mapWindowsBack = MapButton(buttons, "MapWindowsBack", CloseMapWindows);
        foreach (var b in new[] { _mapWindowsRefresh, _mapWindowsBack })
        {
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.FocusMode = Control.FocusModeEnum.Click;
            SetSystemFocusStyle(b);
        }

        Label AddLabel(string name, int size)
        {
            var label = MapLabel(name);
            label.AddThemeFontSizeOverride("font_size", size);
            rows.AddChild(label);
            return label;
        }

        Label GridLabel()
        {
            var label = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            label.AddThemeFontSizeOverride("font_size", 11);
            grid.AddChild(label);
            return label;
        }
    }

    private bool CanOpenMapWindows(Vector2 viewport)
        => viewport.X >= 720 && viewport.Y >= 540 && Target?.Parent == Sim.CurrentBody
            && Target.Orbit is { IsClosed: true } && Sim.CurrentOrbit is { IsClosed: true }
            && Transfer is { HasWindow: true } plan && double.IsFinite(plan.TransferTime)
            && plan.TransferTime > 0 && Sim.Mode is FlightMode.Physics or FlightMode.OnRails;

    private void OpenMapWindows()
    {
        if (!CanOpenMapWindows(GetViewport().GetVisibleRect().Size)) return;
        CloseMapObjectives(keepMenu: true);
        _mapDetailsOpen = false;
        _mapWindowsOpen = true;
        RecalculateMapWindows();
    }

    private void RecalculateMapWindows()
    {
        if (!_mapWindowsOpen || !CanOpenMapWindows(GetViewport().GetVisibleRect().Size)
            || Sim.CurrentOrbit is not { } ship || Target?.Orbit is not { } target || Transfer is not { } transfer)
        {
            CloseMapWindows();
            return;
        }
        _mapWindowFlight = Sim;
        _mapWindowTarget = Target;
        _mapWindowBody = Sim.CurrentBody;
        _mapWindowEpochSeconds = Sim.Time;
        // Fechas cercanas a la ventana circular; cada celda usa las órbitas
        // reales que el núcleo propaga en esas fechas, no la aproximación circular.
        double step = Math.Max(1, Math.Min(ship.Period / 8, transfer.TransferTime / 8));
        double first = Math.Max(Sim.Time + 30, transfer.NextWindowTime - 2 * step);
        try
        {
            _mapWindowCells = LambertWindowPlanner.Scan(ship, target, first, step, MapWindowSamples,
                transfer.TransferTime * .6, transfer.TransferTime * .2, MapWindowSamples, ship.Direction);
        }
        catch (ArgumentOutOfRangeException)
        {
            _mapWindowCells = Array.Empty<LambertWindowCell>();
        }
        _mapWindowSelected = -1;
        _mapWindowsSpanish = null;
        UpdateMapWindowLabels(Localization.Current != Language.English);
    }

    private void CloseMapWindows()
    {
        _mapWindowsOpen = false;
        _mapWindowSelected = -1;
        _mapWindowCells = Array.Empty<LambertWindowCell>();
        _mapWindowFlight = null;
        _mapWindowBody = _mapWindowTarget = null;
        if (_mapWindowsCard is not null) _mapWindowsCard.Hide();
    }

    private void SelectMapWindow(int index)
    {
        if (!_mapWindowsOpen || index < 0 || index >= _mapWindowCells.Count
            || !ReferenceEquals(Sim, _mapWindowFlight) || Target != _mapWindowTarget
            || Sim.CurrentBody != _mapWindowBody) return;
        var cell = _mapWindowCells[index];
        if (cell.DepartureTime <= Sim.Time || cell.TotalDeltaV is not double cost || !double.IsFinite(cost))
            return;
        _mapWindowSelected = index;
        UpdateMapWindowLabels(Localization.Current != Language.English);
    }

    private void RefreshMapWindows(MapHudView view, Vector2 viewport, bool spanish)
    {
        bool available = view == MapHudView.Orbital && CanOpenMapWindows(viewport);
        if (_mapWindowsOpen && (!available || !_mapMenuOpen || _objectivesOpen
            || !ReferenceEquals(Sim, _mapWindowFlight) || Target != _mapWindowTarget
            || Sim.CurrentBody != _mapWindowBody))
            CloseMapWindows();
        _mapWindowsOpenButton.Visible = available;
        _mapWindowsOpenButton.Text = spanish ? "Ventanas de viaje" : "Transfer windows";
        _mapWindowsCard.Visible = _mapWindowsOpen && _mapMenuOpen;
        if (!_mapWindowsCard.Visible) return;
        _compactMapMenu.Hide();
        if (_mapWindowsSpanish != spanish) UpdateMapWindowLabels(spanish);
        for (int i = 0; i < _mapWindowButtons.Length; i++)
        {
            _mapWindowButtons[i].Disabled = i >= _mapWindowCells.Count
                || _mapWindowCells[i].DepartureTime <= Sim.Time
                || _mapWindowCells[i].TotalDeltaV is not double dv || !double.IsFinite(dv);
        }
        if (MapWindowSelection is { } selected && selected.DepartureTime <= Sim.Time)
        {
            _mapWindowSelected = -1;
            UpdateMapWindowLabels(spanish);
        }
    }

    private void UpdateMapWindowLabels(bool es)
    {
        _mapWindowsSpanish = es;
        var culture = CultureInfo.GetCultureInfo(es ? "es-ES" : "en-US");
        string Number(double n, string format = "0") => n.ToString(format, culture);
        string Hours(double s) => Number(s / 3600, "0.00") + " h";
        _mapWindowsTitle.Text = es ? "Ventanas · coste ideal (m/s)" : "Windows · ideal cost (m/s)";
        _mapWindowsEpoch.Text = (es ? "Desde t = " : "From t = ") + Hours(_mapWindowEpochSeconds);
        _mapWindowsAxis.Text = es ? "Salida /\nviaje" : "Start /\nflight";
        _mapWindowsNote.Text = es
            ? "Menor coste = más claro. Aproximación al centro.\nNo incluye captura real ni evita impactos."
            : "Lower cost = brighter. Target-center estimate.\nNo real capture or impact avoidance.";
        _mapWindowsRefresh.Text = es ? "Recalcular" : "Refresh";
        _mapWindowsBack.Text = es ? "Volver" : "Back";
        var costs = _mapWindowCells.Select(c => c.TotalDeltaV).OfType<double>().Where(double.IsFinite).ToArray();
        double min = costs.DefaultIfEmpty(0).Min(), max = costs.DefaultIfEmpty(0).Max();

        for (int i = 0; i < MapWindowSamples; i++)
        {
            _mapWindowDepartures[i].Text = _mapWindowCells.Count > 0
                ? "+" + Number((_mapWindowCells[i * MapWindowSamples].DepartureTime - _mapWindowEpochSeconds) / 3600, "0.00") : "—";
            _mapWindowDurations[i].Text = _mapWindowCells.Count > 0
                ? Number((_mapWindowCells[i].ArrivalTime - _mapWindowCells[i].DepartureTime) / 3600, "0.00") : "—";
        }
        _mapWindowsAxis.TooltipText = es ? "Horas: salida desde t de la tabla / duración del viaje" : "Hours: start from table epoch / travel duration";
        for (int i = 0; i < _mapWindowButtons.Length; i++)
        {
            var button = _mapWindowButtons[i];
            bool valid = i < _mapWindowCells.Count && _mapWindowCells[i].TotalDeltaV is double dv && double.IsFinite(dv);
            double cost = valid ? _mapWindowCells[i].TotalDeltaV!.Value : 0;
            button.Text = valid ? cost >= 100_000 ? ">99k" : Number(cost) : "—";
            button.TooltipText = valid
                ? (es ? "Salida +" : "Start +") + Hours(_mapWindowCells[i].DepartureTime - _mapWindowEpochSeconds)
                    + " · " + (es ? "Viaje " : "Flight ") + Hours(_mapWindowCells[i].ArrivalTime - _mapWindowCells[i].DepartureTime)
                    + " · Δv " + Number(cost, "0.0") + " m/s"
                : es ? "Sin solución calculada" : "No computed solution";
            button.AccessibilityName = button.TooltipText;
            button.Disabled = !valid || _mapWindowCells[i].DepartureTime <= Sim.Time;
            float fraction = valid ? (float)((cost - min) / Math.Max(1, max - min)) : 1;
            Color ink = new Color(.18f, .36f, .38f).Lerp(new Color(.085f, .12f, .18f), fraction);
            button.AddThemeStyleboxOverride("normal", MapSurface(ink));
            button.SetPressedNoSignal(i == _mapWindowSelected);
        }
        if (MapWindowSelection is { } selected)
        {
            _mapWindowsDetail.Text = (es ? "Salida t = " : "Start t = ") + Hours(selected.DepartureTime)
                + " · " + (es ? "llegada " : "arrival ") + Hours(selected.ArrivalTime) + "\n"
                + (es ? "Salida " : "Depart ") + Number(selected.DepartureDeltaV!.Value) + " · "
                + (es ? "Llegada " : "Arrive ") + Number(selected.ArrivalDeltaV!.Value) + " m/s";
        }
        else
            _mapWindowsDetail.Text = es ? "Selecciona una casilla · ejes en horas" : "Select a cell · axes in hours";
    }
}
