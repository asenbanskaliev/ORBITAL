using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>Primer tramo marciano: costa solar continua a partir de una salida preparada.</summary>
public sealed class MarsEncounterTests
{
    // Semilla calculada con los cuerpos del juego, incluida la excentricidad
    // de Marte. No se impone el estado de llegada al simulador.
    private static (SolarSystem World, CelestialBody Mars, OrbitalState Start, double Arrival)
        Prepare()
    {
        var world = DefaultSolarSystem.Create();
        var sun = world.Root;
        var earth = world.Require("Earth");
        var mars = world.Require("Mars");
        var eo = earth.Orbit!;
        var mo = mars.Orbit!;
        double r1 = eo.SemiMajorAxis + earth.SphereOfInfluence * 1.10;
        double synodic = Math.Tau / Math.Abs(Math.Tau / eo.Period - Math.Tau / mo.Period);

        (double Error, double Radius, double Duration) At(double time)
        {
            double r2 = mo.SemiMajorAxis;
            double duration = 0;
            // Ajustar el apoapsis al radio real de Marte a la llegada.
            for (int i = 0; i < 80; i++)
            {
                double a = (r1 + r2) * .5;
                duration = Math.PI * Math.Sqrt(a * a * a / sun.Mass);
                double next = mo.PositionAt(time + duration).Magnitude;
                if (Math.Abs(next - r2) < .01) break;
                r2 = next;
            }
            double departureAngle = eo.PositionAt(time).AngleRadians;
            double error = MathUtil.AngleDifference(departureAngle + Math.PI,
                mo.PositionAt(time + duration).AngleRadians);
            return (error, r2, duration);
        }

        double previousTime = 0;
        var previous = At(0);
        for (int sample = 1; sample <= 512; sample++)
        {
            double t = 2 * synodic * sample / 512;
            var current = At(t);
            if (Math.Sign(previous.Error) != Math.Sign(current.Error)
                && Math.Abs(current.Error - previous.Error) < Math.PI)
            {
                double low = previousTime, high = t;
                for (int i = 0; i < 60; i++)
                {
                    double mid = low + (high - low) * .5;
                    if (Math.Sign(At(mid).Error) == Math.Sign(previous.Error)) low = mid;
                    else high = mid;
                }
                double departure = low + (high - low) * .5;
                var fit = At(departure);
                double angle = eo.PositionAt(departure).AngleRadians;
                double speed = Math.Sqrt(sun.Mass * (2 / r1 - 2 / (r1 + fit.Radius)));
                var start = new OrbitalState(departure, Vec2d.FromAngle(angle, r1),
                    Vec2d.FromAngle(angle + Math.PI / 2, speed));
                Assert.Same(sun, world.GetBodyAt(start.Position, departure));
                double arrival = departure + fit.Duration;
                var orbit = ConicOrbit.TryCreate(start, sun.Mass)!;
                Assert.InRange((orbit.PositionAt(arrival) - mo.PositionAt(arrival)).Magnitude,
                    0, mars.SphereOfInfluence * .01);
                return (world, mars, start, arrival);
            }
            previous = current;
            previousTime = t;
        }
        throw new InvalidOperationException("No se encontró una geometría solar de salida a Marte.");
    }

    [Fact]
    public void Marte_LaCostaSolarEntraEnSuEsferaSinRecargar()
    {
        var (world, mars, start, arrival) = Prepare();
        var vessel = TestVessels.SingleStage();
        var sim = new FlightSimulator(world, vessel, world.Root, start);
        var orbit = ConicOrbit.TryCreate(start, world.Root.Mass)!;
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        double fuel = vessel.FuelMass;
        int steps = 0;
        while (sim.CurrentBody == world.Root && sim.Time < arrival && steps++ < 200)
        {
            double before = sim.Time;
            var result = sim.Advance(.02);
            Assert.True(sim.Time > before);
            if (sim.CurrentBody != world.Root) Assert.True(result.SphereOfInfluenceChanged);
        }
        Assert.Same(mars, sim.CurrentBody);
        Assert.Same(vessel, sim.Vessel);
        Assert.InRange(sim.RigidBody.Position.Magnitude, 0, mars.SphereOfInfluence);
        Assert.InRange((mars.SolarSystemPosition(sim.Time) + sim.RigidBody.Position
            - orbit.PositionAt(sim.Time)).Magnitude, 0, 10);
        Assert.InRange((mars.SolarSystemVelocity(sim.Time) + sim.RigidBody.Velocity
            - orbit.VelocityAt(sim.Time)).Magnitude, 0, .01);
        Assert.Equal(fuel, vessel.FuelMass);
    }

    [Fact]
    public void Marte_ElMapaPrediceElEncuentroDeLaCostaReal()
    {
        var (world, mars, start, arrival) = Prepare();
        var segments = TrajectoryPredictor.Predict(world, world.Root, start);
        Assert.NotEmpty(segments);
        Assert.Same(mars, segments[0].NextBody);
        Assert.InRange(segments[0].EndTime, start.Time, arrival);
    }
}
