using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Orbital;

public enum ManoeuvreBudgetState
{
    Ready, AlreadyZero, NoControl, NoEngine, NoFuel, InsufficientFuel, Unavailable
}

/// <summary>Estimación ideal para los motores líquidos activables, sin maniobra de etapa.</summary>
public readonly record struct ManoeuvreBudget(
    ManoeuvreBudgetState State,
    double? AvailableDeltaV,
    double? RemainingMargin,
    double? Duration,
    double? StartTime)
{
    public bool RequiresEngineEnable { get; init; }

    public static ManoeuvreBudget Evaluate(ManoeuvreNode node, Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(vessel);
        static ManoeuvreBudget Block(ManoeuvreBudgetState state) => new(state, null, null, null, null);
        double need = node.TotalDeltaV, mass = vessel.TotalMass;
        if (!double.IsFinite(need) || !double.IsFinite(node.Time)
            || !double.IsFinite(mass) || mass <= 0)
            return Block(ManoeuvreBudgetState.Unavailable);
        if (need == 0) return new(ManoeuvreBudgetState.AlreadyZero, null, null, 0, node.Time);
        if (!vessel.HasControl) return Block(ManoeuvreBudgetState.NoControl);

        // La planificación no llama a SetEngines: consulta las mismas
        // condiciones que permitirían activarlos en la etapa actual.
        var engines = vessel.Parts.Where(p => p.Attached && p.IsEngine
            && !p.Definition.SolidFuel && p.StageIndex == vessel.ActiveStageIndex
            && !CoverageRules.IsCovered(vessel, p)).ToArray();
        double flow = engines.Sum(p => p.Definition.MaxMassFlow);
        double thrust = engines.Sum(p => p.Definition.Thrust);
        double isp = flow > 0 ? thrust / flow : 0;
        bool enable = engines.Any(p => !p.EngineOn);
        if (!double.IsFinite(flow) || !double.IsFinite(thrust) || !double.IsFinite(isp))
            return Block(ManoeuvreBudgetState.Unavailable);
        if (!(isp > 0) || !(flow > 0)) return Block(ManoeuvreBudgetState.NoEngine);

        // El grano sólido no alimenta motores líquidos. La masa de ese grano
        // sí pesa durante la estimación. No se enciende ni se separa nada.
        double liquid = vessel.Parts.Where(p => p.Attached && !p.Definition.SolidFuel).Sum(p => p.Fuel);
        if (!double.IsFinite(liquid) || liquid < 0 || liquid >= mass)
            return Block(ManoeuvreBudgetState.Unavailable);
        if (!vessel.Sandbox.InfiniteFuel && liquid <= 0)
            return new(ManoeuvreBudgetState.NoFuel, 0, -need, null, null);

        double available = vessel.Sandbox.InfiniteFuel
            ? double.PositiveInfinity : isp * MathUtil.G0 * Math.Log(mass / (mass - liquid));
        if (double.IsNaN(available) || available < 0 || (!vessel.Sandbox.InfiniteFuel && !double.IsFinite(available)))
            return Block(ManoeuvreBudgetState.Unavailable);
        double margin = available - need;
        if (margin < 0)
            return new(ManoeuvreBudgetState.InsufficientFuel, available, margin, null, null) { RequiresEngineEnable = enable };

        // Con combustible infinito el simulador no reduce la masa.
        double duration = vessel.Sandbox.InfiniteFuel
            ? need / (isp * flow * MathUtil.G0 / mass)
            : node.BurnDuration(isp, flow, mass);
        double start = node.Time - duration * .5;
        if (!double.IsFinite(duration) || duration < 0 || !double.IsFinite(start))
            return Block(ManoeuvreBudgetState.Unavailable);
        return new(ManoeuvreBudgetState.Ready, available, margin, duration, start) { RequiresEngineEnable = enable };
    }
}
