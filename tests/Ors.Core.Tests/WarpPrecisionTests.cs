using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class WarpPrecisionTests
{
    private static FlightSimulator Circular(out SolarSystem world, out ConicOrbit orbit)
    {
        world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        orbit = ConicOrbit.Circular(body.Radius + 300_000, body.Mass);
        return new FlightSimulator(world, TestVessels.SingleStage(), body,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void MismoTramo_ConservaPosicionYVelocidad(int index)
    {
        var sim = Circular(out _, out var orbit);
        sim.Warp.SetIndex(index);
        const double duration = 10;
        // Todos los factores cubren exactamente el mismo tiempo simulado.
        sim.Advance(duration / sim.Warp.Speed);
        var expected = orbit.StateAt(duration);

        Assert.Equal(duration, sim.Time, 6);
        Assert.Equal(index <= 3 ? FlightMode.Physics : FlightMode.OnRails, sim.Mode);
        // En física se admite el error del paso de 0,05 s; en rieles no.
        Assert.InRange((sim.RigidBody.Position - expected.Position).Magnitude, 0, index <= 3 ? .3 : .01);
        Assert.InRange((sim.RigidBody.Velocity - expected.Velocity).Magnitude, 0, index <= 3 ? .002 : 1e-5);
    }

    [Fact]
    public void CambiosAleatoriosDeFactor_ConservanRelojYContinuidad()
    {
        var sim = Circular(out _, out _);
        var random = new Random(20261205);
        const double frame = 1.0 / 60;
        for (int i = 0; i < 500; i++)
        {
            var reference = sim.CurrentOrbit!;
            double before = sim.Time;
            int index = random.Next(0, 9);
            sim.Warp.SetIndex(index);
            double expectedTime = before + frame * sim.Warp.Speed;
            var expected = reference.StateAt(expectedTime);
            sim.Advance(frame);

            Assert.Equal(expectedTime, sim.Time, 6);
            Assert.Equal(index <= 3 ? FlightMode.Physics : FlightMode.OnRails, sim.Mode);
            Assert.InRange((sim.RigidBody.Position - expected.Position).Magnitude, 0, .01);
            Assert.InRange((sim.RigidBody.Velocity - expected.Velocity).Magnitude, 0, .001);
        }
    }

    [Fact]
    public void EscaleraDeRieles_NoReservaMemoriaPorConsulta()
    {
        // Calentamiento fuera de la medición; no se mide el tiempo del equipo.
        for (int i = 0; i < 1000; i++) _ = TimeWarpController.RailsSpeed(i % 11);
        double total = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 11_000; i++) total += TimeWarpController.RailsSpeed(i % 11);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.Equal(7_853_131_000d, total);
    }
}
