using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class FleetWarpTests
{
    private static FlightSimulator AddCircular(VesselFleet fleet, CelestialBody body, double altitude)
    {
        var orbit = ConicOrbit.Circular(body.Radius + altitude, body.Mass);
        return fleet.Add(TestVessels.SingleStage(), body,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UnaNaveBajoElLimite_FrenaTodaLaFlotaAntesDeAvanzar(bool lowFirst)
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        body.TimewarpHeight = 25_000;
        world.Seal();
        var fleet = new VesselFleet(world);
        AddCircular(fleet, body, lowFirst ? 10_000 : 300_000);
        AddCircular(fleet, body, lowFirst ? 300_000 : 10_000);
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);

        fleet.Advance(.1);

        Assert.Equal(0, fleet.Warp.Index);
        Assert.True(fleet.IsSynchronized);
        Assert.All(fleet.Vessels, ship =>
        {
            Assert.Equal(0, ship.Warp.Index);
            Assert.Equal(FlightMode.Physics, ship.Mode);
            Assert.Equal(.1, ship.Time, 6);
        });
    }

    [Fact]
    public void LimiteDeFisicaPersonalizado_ConservaElFactorRealDeTodasLasNaves()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var fleet = new VesselFleet(world);
        AddCircular(fleet, body, 300_000);
        AddCircular(fleet, body, 400_000);
        fleet.Warp.SetMaxPhysicsIndex(1);
        fleet.Warp.SetIndex(2);
        Assert.Equal(5.0, fleet.Warp.Speed);

        fleet.Advance(.5);

        Assert.True(fleet.IsSynchronized);
        Assert.All(fleet.Vessels, ship =>
        {
            Assert.Equal(1, ship.Warp.MaxPhysicsIndex);
            Assert.Equal(FlightMode.OnRails, ship.Mode);
            Assert.Equal(5.0, ship.Warp.Speed);
            Assert.Equal(2.5, ship.Time, 6);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PrimerCruceDuranteElSalto_DetieneTodasLasNaves(bool riskFirst)
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        body.TimewarpHeight = 25_000;
        world.Seal();
        var fleet = new VesselFleet(world);
        double apoapsis = body.Radius + 500_000;
        double periapsis = body.TimewarpRadiusDescend - 1;
        double semiMajor = (apoapsis + periapsis) * .5;
        double speed = System.Math.Sqrt(body.Mass * (2 / apoapsis - 1 / semiMajor));
        FlightSimulator AddRisk() => fleet.Add(TestVessels.SingleStage(), body,
            new OrbitalState(0, new Vec2d(apoapsis, 0), new Vec2d(0, speed)));
        FlightSimulator safe, risk;
        if (riskFirst)
        {
            risk = AddRisk();
            safe = AddCircular(fleet, body, 300_000);
        }
        else
        {
            safe = AddCircular(fleet, body, 300_000);
            risk = AddRisk();
        }
        var reference = safe.CurrentOrbit!;
        double period = risk.CurrentOrbit!.Period;
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);

        fleet.Advance(period * 2.37 / fleet.Warp.Speed);

        Assert.True(fleet.IsSynchronized);
        Assert.Equal(0, fleet.Warp.Index);
        Assert.InRange(risk.Time, 0, period * .5);
        Assert.InRange(risk.RigidBody.Position.Magnitude,
            body.TimewarpRadiusDescend - .1, body.TimewarpRadiusDescend + .1);
        Assert.InRange((safe.RigidBody.Position - reference.PositionAt(risk.Time)).Magnitude, 0, .01);
        Assert.All(fleet.Vessels, ship =>
        {
            Assert.Equal(FlightMode.Physics, ship.Mode);
            Assert.Equal(0, ship.Warp.Index);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EncuentroBreveEntreNaves_FrenaAntesDelContacto(bool reverse)
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        const double radius = 500_000;
        double speed = Math.Sqrt(body.Mass / radius);
        var a = ConicOrbit.Circular(radius, body.Mass);
        var b = new OrbitalState(0, new Vec2d(-radius, 0), new Vec2d(0, speed));
        var fleet = new VesselFleet(world);
        var first = fleet.Add(TestVessels.SingleStage(), body, reverse ? b : a.Origin);
        var second = fleet.Add(TestVessels.SingleStage(), body, reverse ? a.Origin : b);
        double limit = VesselCollision.BoundingRadius(first.Vessel)
            + VesselCollision.BoundingRadius(second.Vessel) + VesselFleet.RailsProximityMargin;
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);

        fleet.Advance(a.Period * 3.43 / fleet.Warp.Speed);

        Assert.True(fleet.IsSynchronized);
        Assert.Equal(VesselFleet.WarpStopReason.VesselProximity, fleet.LastWarpStop);
        Assert.Equal(0, fleet.Warp.Index);
        Assert.InRange(first.Time, a.Period * .249, a.Period * .25);
        Assert.InRange((first.RigidBody.Position - second.RigidBody.Position).Magnitude, limit - .01, limit + .01);
        Assert.All(fleet.Vessels, ship => Assert.Equal(FlightMode.Physics, ship.Mode));
    }

    [Fact]
    public void NaveUnicaBajoElLimite_NoRepiteElSaltoRechazado()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        body.TimewarpHeight = 25_000;
        world.Seal();
        var fleet = new VesselFleet(world);
        var ship = AddCircular(fleet, body, 10_000);
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);

        fleet.Advance(.1);

        Assert.Equal(0, fleet.Warp.Index);
        Assert.Equal(VesselFleet.WarpStopReason.Restriction, fleet.LastWarpStop);
        fleet.Advance(.1);
        Assert.Equal(VesselFleet.WarpStopReason.None, fleet.LastWarpStop);
        Assert.Equal(.2, ship.Time, 6);
    }

    [Fact]
    public void RelojesDistintos_NoSePropaganIndependientementeEnRieles()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var fleet = new VesselFleet(world);
        var first = AddCircular(fleet, body, 300_000);
        var orbit = ConicOrbit.Circular(body.Radius + 400_000, body.Mass, 20);
        var second = fleet.Add(TestVessels.SingleStage(), body, orbit.Origin);
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);

        fleet.Advance(.1);

        Assert.Equal(0, fleet.Warp.Index);
        Assert.Equal(VesselFleet.WarpStopReason.ClockMismatch, fleet.LastWarpStop);
        Assert.False(fleet.IsSynchronized);
        Assert.Equal(.1, first.Time, 6);
        Assert.Equal(20.1, second.Time, 6);
    }

    [Fact]
    public void UnaNaveDestruida_NoInvalidaElRelojDeLasVivas()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var fleet = new VesselFleet(world);
        var ship = AddCircular(fleet, body, 300_000);
        var destroyed = AddCircular(fleet, body, 400_000);
        destroyed.RestoreState(0, destroyed.RigidBody.Position, destroyed.RigidBody.Velocity, 0,
            FlightMode.Destroyed, 0);

        fleet.Advance(.5);
        Assert.True(fleet.IsSynchronized);
        fleet.Warp.SetIndex(fleet.Warp.MaxIndex);
        fleet.Advance(.01);

        Assert.True(fleet.IsSynchronized);
        Assert.Equal(FlightMode.OnRails, ship.Mode);
        Assert.Equal(0, destroyed.Time);
    }
}
