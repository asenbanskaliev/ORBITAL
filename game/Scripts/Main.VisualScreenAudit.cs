using Ors.Core.Physics;

namespace Ors.Game;

// Lecturas de la escena, sólo en el banco; no cambia ninguna acción.
public partial class Main
{
    internal FlightMode AuditMode => _sim.Mode;
    internal double AuditAltitude => _sim.AltitudeAboveSeaLevel;
    internal bool AuditMap => _renderer.MapMode;
    internal bool AuditPaused => _pause.IsOpen;
    internal string AuditMessage => _hud.MessageText;
}
