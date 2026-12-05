using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class ManoeuvreBudgetTests
{
    private static ManoeuvreNode Node(double dv) =>
        new(ConicOrbit.Circular(415_000, 9.8 * 315_000 * 315_000), 120, dv, 0);

    [Fact]
    public void Presupuesto_LeeMotoresYSituaElInicioSinModificarLaNave()
    {
        Vessel vessel = SampleVessel.Demo();
        vessel.SetEngines(true);
        var before = vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel)).ToArray();
        var node = Node(400);
        var estimate = ManoeuvreBudget.Evaluate(node, vessel);
        Assert.Equal(ManoeuvreBudgetState.Ready, estimate.State);
        Assert.Equal(vessel.DeltaV, estimate.AvailableDeltaV!.Value, 8);
        Assert.Equal(vessel.DeltaV - 400, estimate.RemainingMargin!.Value, 8);
        Assert.Equal(node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass),
            estimate.Duration!.Value, 8);
        Assert.Equal(node.Time - estimate.Duration.Value / 2, estimate.StartTime!.Value, 8);
        Assert.Equal(before, vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel)).ToArray());
    }

    [Fact]
    public void ImpulsoFueraDeReserva_NoPrometeDuracionNiInicio()
    {
        Vessel vessel = SampleVessel.Demo();
        vessel.SetEngines(true);
        var node = Node(vessel.DeltaV + 100);
        var estimate = ManoeuvreBudget.Evaluate(node, vessel);
        Assert.Equal(ManoeuvreBudgetState.InsufficientFuel, estimate.State);
        Assert.Equal(-100, estimate.RemainingMargin!.Value, 7);
        Assert.Null(estimate.Duration);
        Assert.Null(estimate.StartTime);
    }

    [Fact]
    public void MotorApagado_ElPlanNoLoEnciende()
    {
        Vessel vessel = SampleVessel.Demo();
        vessel.SetEngines(false);
        var estimate = ManoeuvreBudget.Evaluate(Node(100), vessel);
        Assert.Equal(ManoeuvreBudgetState.Ready, estimate.State);
        Assert.True(estimate.RequiresEngineEnable);
        Assert.NotNull(estimate.StartTime);
        Assert.All(vessel.Parts, p => Assert.False(p.EngineOn));
        vessel.SetEngines(true);
        var enabled = ManoeuvreBudget.Evaluate(Node(100), vessel);
        Assert.False(enabled.RequiresEngineEnable);
        Assert.Equal(enabled.AvailableDeltaV!.Value, estimate.AvailableDeltaV!.Value, 8);
        Assert.Equal(enabled.Duration!.Value, estimate.Duration!.Value, 8);
    }

    [Fact]
    public void CapsulaSinMotor_NoOfreceQuema()
    {
        Vessel vessel = new("Cápsula");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        Assert.Equal(ManoeuvreBudgetState.NoEngine, ManoeuvreBudget.Evaluate(Node(100), vessel).State);
    }

    [Fact]
    public void CombustibleInfinito_UsaMasaConstante()
    {
        Vessel vessel = SampleVessel.Demo();
        vessel.SetEngines(true);
        vessel.Sandbox = vessel.Sandbox with { InfiniteFuel = true };
        var estimate = ManoeuvreBudget.Evaluate(Node(400), vessel);
        Assert.Equal(ManoeuvreBudgetState.Ready, estimate.State);
        Assert.Equal(double.PositiveInfinity, estimate.AvailableDeltaV!.Value);
        Assert.Equal(400 / (vessel.EffectiveIsp * vessel.MassFlow * MathUtil.G0 / vessel.TotalMass),
            estimate.Duration!.Value, 8);
    }

    [Fact]
    public void SinControlONodoInvalido_NoHayPromesaDeQuema()
    {
        Vessel vessel = SampleVessel.Demo();
        vessel.SetEngines(true);
        vessel.HasControl = false;
        Assert.Equal(ManoeuvreBudgetState.NoControl, ManoeuvreBudget.Evaluate(Node(100), vessel).State);
        Assert.Equal(ManoeuvreBudgetState.Unavailable,
            ManoeuvreBudget.Evaluate(Node(double.PositiveInfinity), vessel).State);
    }
}
