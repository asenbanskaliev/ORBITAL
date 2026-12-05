using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class LiquidThrustEnvironmentTests
{
    public static IEnumerable<object[]> LiquidEngines()
    {
        foreach (var engine in PartCatalog.All.Where(p => p.IsEngine && !p.SolidFuel))
        {
            yield return new object[] { engine.Id, true, .35 };
            yield return new object[] { engine.Id, true, 1.0 };
            yield return new object[] { engine.Id, false, 1.0 };
        }
    }

    [Theory]
    [MemberData(nameof(LiquidEngines))]
    public void CadaMotorLiquido_RespondeAlMandoYAlCorte(string id, bool enabled, double throttle)
    {
        const double dt = 1.0 / 120;
        var engine = PartCatalog.Require(id);
        var vessel = new Vessel("Banco de motor líquido");
        vessel.AddPart(engine, 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, engine.Height);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, engine.Height + 4);
        vessel.SetEngines(enabled);
        Assert.True(vessel.Validate().IsValid);
        var system = DefaultSolarSystem.Create();
        var body = system.Require("Earth");
        var position = new Vec2d(body.Radius + 200_000, 0);
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, Vec2d.Zero))
        {
            Throttle = throttle,
        };
        simulator.RigidBody.Angle = -Math.PI / 2;
        double mass = vessel.TotalMass, fuel = vessel.FuelMass;
        var gravity = body.GravityAt(position);

        simulator.AdvancePhysics(dt);

        double commanded = enabled ? throttle : 0;
        var acceleration = simulator.RigidBody.Velocity / dt;
        Assert.InRange((acceleration - gravity
            - new Vec2d(engine.Thrust * MathUtil.G0 * commanded / mass, 0)).Magnitude, 0, 1e-6);
        Assert.Equal(engine.MaxMassFlow * commanded * dt, fuel - vessel.FuelMass, 10);
    }

    [Theory]
    [InlineData("Earth", 3000, true)]
    [InlineData("Earth", 200000, false)]
    [InlineData("Moon", 3000, false)]
    public void LaAtmosferaCambiaFrenado_NoConsumoDelMotor(string bodyName, double altitude, bool hasDrag)
    {
        const double dt = 1.0 / 120;
        var system = DefaultSolarSystem.Create();
        var body = system.Require(bodyName);
        var position = new Vec2d(body.Radius + altitude, 0);
        var start = CoRotation.VelocityAt(body, position) + new Vec2d(0, 100);
        var withDrag = Run(false);
        var noDrag = Run(true);

        Assert.Equal(withDrag.Burned, noDrag.Burned, 10);
        Assert.Equal(withDrag.Velocity.X, noDrag.Velocity.X, 10);
        if (hasDrag)
            Assert.True(withDrag.Velocity.Y < noDrag.Velocity.Y);
        else
            Assert.Equal(withDrag.Velocity.Y, noDrag.Velocity.Y, 10);

        (Vec2d Velocity, double Burned) Run(bool noAtmosphericDrag)
        {
            var vessel = TestVessels.SingleStage();
            var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, start))
            {
                Throttle = .35,
                Sandbox = new SandboxOptions(NoAtmosphericDrag: noAtmosphericDrag),
            };
            simulator.RigidBody.Angle = -Math.PI / 2;
            double fuel = vessel.FuelMass;
            simulator.AdvancePhysics(dt);
            return (simulator.RigidBody.Velocity, fuel - vessel.FuelMass);
        }
    }

    // Paso único y sin velocidad respecto al aire: separa envío de empuje
    // de gravedad y arrastre. Solo usa piezas y escalas del videojuego.
    [Theory]
    [InlineData("Earth", 3000, 0, 0)]
    [InlineData("Earth", 3000, 0, .35)]
    [InlineData("Earth", 3000, 35, .35)]
    [InlineData("Earth", 200000, 0, .35)]
    [InlineData("Earth", 200000, 35, 1)]
    [InlineData("Moon", 3000, 0, .35)]
    [InlineData("Moon", 3000, 35, 1)]
    public void MandoMasaYEntorno_SeparanEmpujeConsumoYGravedad(
        string bodyName, double altitude, double payload, double throttle)
    {
        const double dt = 1.0 / 120;
        const double tilt = .24;
        var system = DefaultSolarSystem.Create();
        var body = system.Require(bodyName);
        var vessel = TestVessels.SingleStage();
        if (payload > 0) vessel.AddPart(PartCatalog.Require("tank_2x4") with { DryMass = payload, FuelCapacity = 0 }, 2, 2);
        var position = new Vec2d(body.Radius + altitude, 0);
        var velocity = CoRotation.VelocityAt(body, position);
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, velocity))
        {
            Throttle = throttle,
        };
        simulator.RigidBody.Angle = tilt - Math.PI / 2;
        double mass = vessel.TotalMass, fuel = vessel.FuelMass;
        var engine = PartCatalog.Require("engine_hawk");
        var gravity = body.GravityAt(position);
        Assert.True(gravity.X < 0);
        Assert.Equal(bodyName == "Earth" && altitude < 10_000, simulator.AirDensity > 0);

        simulator.AdvancePhysics(dt);

        Assert.Equal(FlightMode.Physics, simulator.Mode);
        var actualAcceleration = (simulator.RigidBody.Velocity - velocity) / dt;
        var expectedThrustAcceleration = Vec2d.FromAngle(tilt, engine.Thrust * MathUtil.G0 * throttle / mass);
        Assert.InRange((actualAcceleration - gravity - expectedThrustAcceleration).Magnitude, 0, 1e-6);
        Assert.Equal(engine.MaxMassFlow * throttle * dt, fuel - vessel.FuelMass, 10);
        Assert.Equal(mass - (fuel - vessel.FuelMass), vessel.TotalMass, 10);
    }
}
