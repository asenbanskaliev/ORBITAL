using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que una maniobra planificada se ejecute de verdad: que espere su
/// momento, que se oriente antes de encender, que corte al llegar al delta-v
/// pedido y que la orbita resultante coincida con la prevista.
/// </summary>
public class BurnAutopilotTests
{
    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;
    private const double ParkingAltitude = 100_000.0;

    private static FlightSimulator InCircularOrbit(out Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        vessel = TestVessels.TwoStage();
        vessel.SetEngines(true);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + ParkingAltitude, 0), Vec2d.Zero));

        sim.SetOrbit(ParkingAltitude);
        return sim;
    }

    private static ManoeuvreNode NodeFromSim(FlightSimulator sim, double prograde)
    {
        ConicOrbit orbit = sim.CurrentOrbit!;
        double time = orbit.NextTimeAtTrueAnomaly(sim.Time, System.Math.PI);
        return new ManoeuvreNode(orbit, time, prograde, 0);
    }

    /// <summary>Corre el piloto hasta que termine o se agote el presupuesto.</summary>
    private static void Run(FlightSimulator sim, BurnAutopilot pilot, int maxSteps = 120_000)
    {
        const double dt = 0.02;
        for (int i = 0; i < maxSteps && !pilot.IsFinished; i++)
        {
            pilot.Update(sim);
            sim.Advance(dt);
        }
    }

    [Fact]
    public void LaEsperaSobreRieles_NoSeCuentaComoImpulso()
    {
        var sim = InCircularOrbit(out _);
        var node = new ManoeuvreNode(sim.CurrentOrbit!, sim.Time + 100, 150, 0);
        sim.RigidBody.Angle = node.BurnDirection.AngleRadians - Math.PI / 2;
        var pilot = new BurnAutopilot(node, 0);
        pilot.Update(sim);
        sim.Warp.SetIndex(sim.Warp.MaxPhysicsIndex + 3);
        sim.Advance(1.0);
        Assert.True(sim.Time >= node.Time);
        Assert.Equal(Vec2d.Zero, sim.IntegratedEngineDeltaV);
        pilot.Update(sim);
        Assert.Equal(0d, pilot.ExecutedDeltaV);
        Assert.Equal(0d, sim.Throttle);
        Assert.True(sim.Warp.IsPhysicsMode);
        sim.Advance(.02);
        pilot.Update(sim);
        Assert.Equal(0d, pilot.ExecutedDeltaV);
        sim.Advance(.02);
        pilot.Update(sim);
        Assert.True(pilot.ExecutedDeltaV > 0);
        Assert.InRange((pilot.Report.DeliveredVector - sim.IntegratedEngineDeltaV).Magnitude, 0, 1e-8);
    }

    [Fact]
    public void LaPrimeraOrden_NoEntregaImpulsoHastaIntegrarFisica()
    {
        var sim = InCircularOrbit(out _);
        var node = new ManoeuvreNode(sim.CurrentOrbit!, sim.Time, 150, 0);
        sim.RigidBody.Angle = node.BurnDirection.AngleRadians - Math.PI / 2;
        var pilot = new BurnAutopilot(node, 10);
        pilot.Update(sim);
        Assert.Equal(BurnPhase.Burn, pilot.Phase);
        Assert.Equal(0d, pilot.ExecutedDeltaV);
        sim.AdvancePhysics(.1);
        pilot.Update(sim);
        Assert.True(pilot.ExecutedDeltaV > 0);
        Assert.Equal(sim.IntegratedEngineDeltaV, pilot.Report.DeliveredVector);
        Assert.NotNull(pilot.Report.StartTime);
        Assert.Equal(sim.Time, pilot.Report.EndTime);
    }

    [Fact]
    public void SinControl_NoAcreditaEmpujeAunqueHayaCombustible()
    {
        var sim = InCircularOrbit(out var vessel);
        vessel.HasControl = false;
        var node = new ManoeuvreNode(sim.CurrentOrbit!, sim.Time, 150, 0);
        var pilot = new BurnAutopilot(node, 10);
        pilot.Update(sim);
        Assert.Equal(BurnPhase.Aborted, pilot.Phase);
        Assert.Equal(BurnAbortReason.NoControl, pilot.AbortReason);
        Assert.Equal(0d, pilot.ExecutedDeltaV);
    }

    [Fact]
    public void EjecutaLaManiobraYLlegaAlDeltaVPedido()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);
        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);
        var pilot = new BurnAutopilot(node, burn);

        Run(sim, pilot);

        Assert.Equal(BurnPhase.Done, pilot.Phase);
        Assert.InRange(pilot.ExecutedDeltaV, node.TotalDeltaV - 1.0, node.TotalDeltaV + 1.0);
    }

    [Fact]
    public void LaOrbitaResultante_CoincideConLaPlanificada()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);
        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);
        var pilot = new BurnAutopilot(node, burn);

        Run(sim, pilot);

        ConicOrbit actual = sim.CurrentOrbit!;
        double planned = node.ResultingOrbit!.Apoapsis;
        double error = System.Math.Abs(actual.Apoapsis - planned) / planned;

        Assert.True(error < 0.02, $"apoapsis real {actual.Apoapsis:0} vs planificada {planned:0} ({error:P1})");
    }

    [Fact]
    public void NoQuemaAntesDelMomento()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);
        var pilot = new BurnAutopilot(node, estimatedBurnDuration: 10);

        // Muy lejos del nodo: tiene que esperar con el motor apagado.
        for (int i = 0; i < 100; i++)
        {
            pilot.Update(sim);
            sim.Advance(0.02);
        }

        Assert.Equal(BurnPhase.Waiting, pilot.Phase);
        Assert.Equal(0.0, sim.Throttle, 9);
        Assert.Equal(0.0, pilot.ExecutedDeltaV, 9);
    }

    [Fact]
    public void SiNoEstaAlineada_NoEnciende()
    {
        var sim = InCircularOrbit(out _);

        // Nodo en el instante actual: el piloto arranca de inmediato. La nave se
        // deja a 90 grados del objetivo para forzar la fase de alineacion.
        var node = new ManoeuvreNode(sim.CurrentOrbit!, sim.Time, 150, 0);
        sim.RigidBody.Angle = MathUtil.NormalizeAngle(node.BurnDirection.AngleRadians);

        var pilot = new BurnAutopilot(node, estimatedBurnDuration: 10);

        pilot.Update(sim);

        Assert.Equal(BurnPhase.Align, pilot.Phase);
        Assert.Equal(0.0, sim.Throttle, 9);
        Assert.True(pilot.AlignmentError > 1.0, $"error {pilot.AlignmentError}");
    }

    [Fact]
    public void SinCombustible_SeAborta()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);

        foreach (var part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        var pilot = new BurnAutopilot(node, estimatedBurnDuration: 10);
        pilot.Update(sim);

        Assert.Equal(BurnPhase.Aborted, pilot.Phase);
        Assert.True(pilot.IsFinished);
    }

    [Fact]
    public void ElCombustibleConsumido_CoincideConTsiolkovsky()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        double massBefore = vessel.TotalMass;
        var node = NodeFromSim(sim, 150);
        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);
        var pilot = new BurnAutopilot(node, burn);

        Run(sim, pilot);

        double expectedFinal = massBefore / System.Math.Exp(150.0 / (240.0 * MathUtil.G0));
        double actualFinal = vessel.TotalMass;

        Assert.Equal(expectedFinal, actualFinal, 1);
    }

    [Fact]
    public void ElDeltaVAplicado_NoDependeDeLaAceleracionTemporal()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);
        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);
        var pilot = new BurnAutopilot(node, burn);

        // Al doble de velocidad el simulador avanza el doble por fotograma. El
        // piloto deduce el paso del tiempo simulado, asi que el corte no cambia.
        sim.Warp.SetIndex(1);
        Assert.Equal(2.0, sim.Warp.Speed, 6);

        const double dt = 0.02;
        for (int i = 0; i < 120_000 && !pilot.IsFinished; i++)
        {
            pilot.Update(sim);
            sim.Advance(dt);
        }

        Assert.Equal(BurnPhase.Done, pilot.Phase);
        Assert.InRange(pilot.ExecutedDeltaV, node.TotalDeltaV - 1.0, node.TotalDeltaV + 1.0);
    }

    [Fact]
    public void SiElRelojRetrocede_NoRevientaNiQuema()
    {
        var sim = InCircularOrbit(out Vessel vessel);
        var node = NodeFromSim(sim, 150);
        var pilot = new BurnAutopilot(node, estimatedBurnDuration: 10);

        pilot.Update(sim);
        sim.AdvancePhysics(100.0);
        pilot.Update(sim);

        // Cargar una partida devuelve el reloj al pasado: el piloto del vuelo
        // anterior sigue vivo y recibe un paso negativo.
        sim.RestoreState(
            time: 0,
            position: sim.RigidBody.Position,
            velocity: sim.RigidBody.Velocity,
            angle: 0,
            mode: FlightMode.Physics,
            warpIndex: 0);

        pilot.Update(sim);

        Assert.Equal(0.0, sim.Throttle, 9);
        Assert.False(pilot.IsFinished);
    }

    [Fact]
    public void Cancelar_DetieneLaQuema()    {
        var sim = InCircularOrbit(out _);

        // Nodo en el instante actual, ya alineado: empieza a quemar enseguida.
        var node = new ManoeuvreNode(sim.CurrentOrbit!, sim.Time, 150, 0);
        sim.RigidBody.Angle = MathUtil.NormalizeAngle(node.BurnDirection.AngleRadians - System.Math.PI / 2.0);

        var pilot = new BurnAutopilot(node, estimatedBurnDuration: 10);

        for (int i = 0; i < 20 && pilot.Phase != BurnPhase.Burn; i++)
        {
            pilot.Update(sim);
            sim.Advance(0.02);
        }

        Assert.Equal(BurnPhase.Burn, pilot.Phase);

        pilot.Cancel();
        pilot.Update(sim);

        Assert.Equal(BurnPhase.Aborted, pilot.Phase);
        Assert.Equal(0.0, sim.Throttle, 9);
    }
}
