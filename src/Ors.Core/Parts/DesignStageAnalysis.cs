using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>Estimación ideal por etapa, reservando su combustible a su propio motor.</summary>
public readonly record struct DesignStageEstimate(int Index, int Parts, double MassAtIgnition,
    double DeltaV, double ThrustToWeightAtOneG, double BurnSeconds, double? ThrustOffset,
    bool NeedsUpperLiquid, int CoveredEngines)
{
    public Vec2d CenterOfMassAtIgnition { get; init; }
    public Vec2d? ThrustCenterAtIgnition { get; init; }
}

public static class DesignStageAnalysis
{
    private readonly record struct Burn(double Thrust, double Flow, double Seconds, Vec2d Center);

    /// <summary>
    /// Calcula una secuencia ideal a plena potencia, sin consumir el plano.
    /// El líquido de etapas superiores queda reservado; el simulador real
    /// permite drenarlo antes. Incluye sólidos con su duración declarada.
    /// La estimación no suma pérdidas de gravedad, aire o separadores.
    /// </summary>
    public static IReadOnlyList<DesignStageEstimate> Evaluate(Vessel design)
    {
        ArgumentNullException.ThrowIfNull(design);
        var copy = design.Clone();
        var result = new List<DesignStageEstimate>();
        // Este presupuesto es para una nave en construcción, no una partida.
        for (int i = 0; i < copy.Stages.Count; i++)
        {
            var stage = copy.Stages[i];
            var parts = stage.Parts.Where(p => p.Attached).ToArray();
            if (parts.Length == 0) { copy.AdvanceStage(); continue; }

            double mass = copy.TotalMass;
            var engines = parts.Where(p => p.IsEngine).ToArray();
            var free = engines.Where(p => !CoverageRules.IsCovered(copy, p)).ToArray();
            var liquid = free.Where(p => !p.Definition.SolidFuel && p.Definition.MaxMassFlow > 0).ToArray();
            double localFuel = parts.Where(p => !p.Definition.SolidFuel).Sum(p => p.Fuel);
            double liquidFlow = liquid.Sum(p => p.Definition.MaxMassFlow);
            double liquidThrust = liquid.Sum(p => p.Definition.Thrust);
            bool needsUpper = liquidFlow > 0 && localFuel <= 0
                && copy.Parts.Any(p => p.Attached && p.StageIndex > i && !p.Definition.SolidFuel && p.Fuel > 0);

            var burns = new List<Burn>();
            if (localFuel > 0 && liquidFlow > 0 && liquidThrust > 0)
                burns.Add(new(liquidThrust, liquidFlow, localFuel / liquidFlow,
                    liquid.Aggregate(Vec2d.Zero, (sum, p) => sum + p.LocalCenter * p.Definition.Thrust) / liquidThrust));
            foreach (var solid in free.Where(p => p.Definition.SolidFuel && p.Fuel > 0))
            {
                double flow = solid.Definition.BurnSeconds > 0
                    ? solid.Definition.FuelCapacity / solid.Definition.BurnSeconds : 0;
                if (flow > 0)
                    burns.Add(new(solid.Definition.Thrust, flow, solid.Fuel / flow, solid.LocalCenter));
            }
            double thrust = burns.Sum(b => b.Thrust);
            Vec2d? thrustCenter = thrust > 0
                ? burns.Aggregate(Vec2d.Zero, (sum, b) => sum + b.Center * b.Thrust) / thrust : null;
            double? offset = thrustCenter is Vec2d center ? center.X - copy.CenterOfMass.X : null;

            // Tramos de empuje y caudal constantes entre agotamientos.
            // Se usa la masa de toda la nave que aún permanece unida.
            double dv = 0, remaining = mass, previous = 0;
            foreach (double end in burns.Select(b => b.Seconds).Distinct().OrderBy(x => x))
            {
                var active = burns.Where(b => b.Seconds > previous).ToArray();
                double flow = active.Sum(b => b.Flow);
                double force = active.Sum(b => b.Thrust) * MathUtil.G0;
                double next = remaining - flow * (end - previous);
                if (flow > 0 && next > 0 && next <= remaining)
                    dv += force / flow * Math.Log(remaining / next);
                remaining = next;
                previous = end;
            }
            result.Add(new(stage.Index, parts.Length, mass, dv, mass > 0 ? thrust / mass : 0,
                previous, offset, needsUpper, engines.Length - free.Length)
            {
                CenterOfMassAtIgnition = copy.CenterOfMass,
                ThrustCenterAtIgnition = thrustCenter,
            });

            // Sólo cambia la copia. La reserva de las etapas superiores
            // sigue intacta para evitar contarla dos veces.
            copy.AdvanceStage();
        }
        return result;
    }
}
