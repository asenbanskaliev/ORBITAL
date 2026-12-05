using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class LiquidThrustEnvironmentTests
{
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
        var gravity = simulator.EffectiveGravityAt(position);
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
