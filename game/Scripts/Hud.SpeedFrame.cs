using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Hud
{
    internal readonly record struct SpeedFrame(bool Surface, double Speed, double Vertical, double Horizontal);

    // Esta selección solo le pone un marco de referencia al dato mostrado.
    // No escribe la velocidad del cuerpo ni modifica el cálculo de impacto.
    internal static SpeedFrame ReadSpeedFrame(FlightSimulator sim)
    {
        // Fuera de la integración balística, las restricciones de rodadura
        // y agua ya integran movimiento respecto al terreno/agua del mapa.
        // Descontar aquí la rotación inventaría movimiento al quedar quieto.
        if (sim.Mode is FlightMode.Landed or FlightMode.Splashed)
            return new(true, sim.Speed, sim.VerticalSpeed, sim.HorizontalSpeed);

        bool surface = sim.Mode == FlightMode.Physics
            && (sim.AirDensity > ParachuteRules.MinDensity
                || (sim.VerticalSpeed < 0 && sim.CurrentOrbit is { } orbit
                    && orbit.Periapsis <= sim.CurrentBody.Radius));
        if (!surface)
            return new(false, sim.Speed, sim.VerticalSpeed, sim.HorizontalSpeed);

        var position = sim.RigidBody.Position;
        var velocity = CoRotation.AirRelativeVelocity(sim.CurrentBody, position, sim.RigidBody.Velocity);
        var up = position.Normalized;
        return new(true, velocity.Magnitude, Vec2d.Dot(velocity, up), Vec2d.Dot(velocity, up.Perpendicular));
    }
}
