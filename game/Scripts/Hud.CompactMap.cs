using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Ors.Game;

public partial class Hud
{
    internal Func<bool>? ReadCompactMap { get; set; }
    private Label _compactMapAlert = null!;
    private bool _compactMapHud;
    internal bool CompactMapHud => _compactMapHud;
    internal bool MapKeyboardHintsVisible => _controls.Visible;

    private void RefreshCompactMapHud()
    {
        bool compact = ReadCompactMap?.Invoke() == true;
        if (_compactMapHud != compact)
        {
            _compactMapHud = compact;
            UpdateAtlasDetails();
        }

        string message = string.Empty;
        if (compact)
        {
            double peak = Sim.PeakTemperature;
            if (peak > 1)
            {
                double tolerance = Vessel.Parts.Where(p => p.Attached)
                    .Select(p => p.Definition.HeatTolerance).DefaultIfEmpty(400).Min();
                if (peak > tolerance * 0.7)
                    message = TelemetryLine("hud.telemetry.thermal", peak, tolerance)
                        + Localized("hud.telemetry.thermal.alarm");
            }
            string damage = DamageMark(Vessel).Trim();
            if (damage.Length > 0)
                message += (message.Length == 0 ? "" : "\n") + damage;
        }
        if (_compactMapAlert.Text != message)
            SetText(_compactMapAlert, message);
        _compactMapAlert.Visible = compact && message.Length > 0;
    }

    internal IEnumerable<Rect2> CompactMapNoticeBounds()
    {
        if (_message.IsVisibleInTree() && _message.Text.Length > 0)
            yield return new Rect2(_message.Position, _message.GetMinimumSize());
        if (_compactMapAlert.IsVisibleInTree())
            yield return new Rect2(_compactMapAlert.Position, _compactMapAlert.GetMinimumSize());
        if (_log.IsVisibleInTree())
            yield return new Rect2(_log.Position, _log.GetMinimumSize());
    }
}
