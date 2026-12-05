using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>Primer corte: lectura del despliegue visual, sin añadir fuerzas ni guardar estado.</summary>
public static class RecoveryFloatBags
{
    public const int Count = 5;
    public const double DelaySeconds = .35;
    public const double InflationSeconds = 2.0;
    public const double StaggerSeconds = .12;

    public static double Inflation(FlightSimulator sim, PartInstance capsule, int index)
    {
        if (index < 0 || index >= Count || !capsule.Attached || capsule.Definition.Id != "capsule_small"
            || sim.Mode != FlightMode.Splashed || !OceanSurface.HasWaves(sim.CurrentBody)
            || !sim.World.IsWaterAt(sim.CurrentBody, sim.RigidBody.Position.AngleRadians))
            return 0;
        // Una partida cargada en el agua recupera el estado final sin repetir
        // la entrada ni la animación. El reloj de simulación gobierna el avance.
        if (sim.OceanContactTime is not double contact) return 1;
        double age = sim.Time - contact;
        if (!double.IsFinite(age)) return 0;
        double t = Math.Clamp((age - DelaySeconds - index * StaggerSeconds) / InflationSeconds, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
