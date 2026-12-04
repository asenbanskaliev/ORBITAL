using Ors.Core.Physics;

namespace Ors.Game;

// Lecturas de la escena, sólo en el banco; no cambia ninguna acción.
public partial class Main
{
    internal FlightMode AuditMode => _sim.Mode;
    internal double AuditAltitude => _sim.AltitudeAboveSeaLevel;
    internal double AuditGroundHeight => _sim.Altitude;
    internal string AuditExpectedAltitudeText => Hud.AltitudeLine(_sim.Altitude);
    internal string AuditExpectedSurfacePause => Hud.PauseStatusLine(
        _sim.Altitude, _sim.Speed, _sim.CurrentOrbit, _sim.CurrentBody.Radius);
    internal bool AuditMap => _renderer.MapMode;
    internal bool AuditPaused => _pause.IsOpen;
    internal string AuditMessage => _hud.MessageText;
    internal (int Rows, float Width, float Height, float Opacity) AuditTelemetry
    {
        get
        {
            if (_hud.FindChild("FlightReadings", true, false) is Godot.PanelContainer { Visible: true } card)
            {
                var painted = card.GetThemeStylebox("panel") as Godot.StyleBoxFlat;
                return (2, card.Size.X, card.Size.Y, painted?.BgColor.A ?? 0);
            }
            var (text, _) = _hud.MeasureTelemetry();
            var (strip, color) = _hud.MeasureTelemetryStrip();
            return (text.Split('\n').Length, strip.Size.X, strip.Size.Y, color.A);
        }
    }
}
