using System.Diagnostics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;
using Xunit.Abstractions;

namespace Ors.Core.Tests;

public class FleetWarpEnduranceTests
{
    private readonly ITestOutputHelper _output;
    public FleetWarpEnduranceTests(ITestOutputHelper output) => _output = output;

    private static double AngularMomentum(OrbitalState s)
        => s.Position.X * s.Velocity.Y - s.Position.Y * s.Velocity.X;

    [Fact]
    public void OchoNavesEnRieles_ConservanRelojEnergiaYMomentoDuranteTresAnios()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var fleet = new VesselFleet(world);
        var references = new List<ConicOrbit>();
        for (int i = 0; i < 8; i++)
        {
            var orbit = ConicOrbit.Circular(body.Radius + 300_000 + i * 40_000, body.Mass, 0, i * .7);
            references.Add(orbit);
            fleet.Add(TestVessels.SingleStage(), body, orbit.Origin);
        }

        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);
        const double frame = .02;
        const int frames = 1000;
        double duration = frames * frame * fleet.Warp.Speed;
        Assert.True(duration > 3 * 365 * 86400);

        var watch = Stopwatch.StartNew();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < frames; i++) fleet.Advance(frame);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        watch.Stop();

        double maxPositionError = 0;
        double maxEnergyError = 0;
        double maxMomentumError = 0;
        for (int i = 0; i < references.Count; i++)
        {
            var ship = fleet.Vessels[i];
            var orbit = references[i];
            var initial = orbit.Origin;
            var state = new OrbitalState(ship.Time, ship.RigidBody.Position, ship.RigidBody.Velocity);
            maxPositionError = Math.Max(maxPositionError, (state.Position - orbit.PositionAt(duration)).Magnitude);
            maxEnergyError = Math.Max(maxEnergyError, Math.Abs((state.SpecificEnergy(body.Mass) -
                initial.SpecificEnergy(body.Mass)) / initial.SpecificEnergy(body.Mass)));
            maxMomentumError = Math.Max(maxMomentumError, Math.Abs((AngularMomentum(state) -
                AngularMomentum(initial)) / AngularMomentum(initial)));
            Assert.Equal(FlightMode.OnRails, ship.Mode);
            Assert.InRange(Math.Abs(duration - ship.Time), 0, 1e-6);
        }

        _output.WriteLine($"Naves=8 cuadros={frames} tiempo simulado={duration:R} s " +
            $"tiempo real={watch.Elapsed.TotalMilliseconds:F3} ms asignaciones={allocated} bytes");
        _output.WriteLine($"Error posición={maxPositionError:E3} m energía={maxEnergyError:E3} momento={maxMomentumError:E3}");
        Assert.True(fleet.IsSynchronized);
        Assert.InRange(maxPositionError, 0, .1);
        Assert.InRange(maxEnergyError, 0, 1e-10);
        Assert.InRange(maxMomentumError, 0, 1e-10);
    }
}
