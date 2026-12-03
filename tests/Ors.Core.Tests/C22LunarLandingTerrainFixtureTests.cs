using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class C22LunarLandingTerrainFixtureTests
{
    [Fact]
    public void SameLunarLongitudeInTwoRepresentationsRequiresCanonicalTerrainQuery()
    {
        SolarSystem system = DefaultSolarSystem.Create(WorldSettings.Default);
        CelestialBody moon = system.Find("Moon")!;
        const double signedLongitude = -1.0;
        double canonicalLongitude = MathUtil.PositiveAngle(signedLongitude);
        Vec2d outward = Vec2d.FromAngle(signedLongitude);
        Assert.True((outward - Vec2d.FromAngle(canonicalLongitude)).Magnitude < 1e-12);
        double legacyRadius = system.SurfaceRadiusAt(moon, signedLongitude);
        double canonicalRadius = system.SurfaceRadiusAt(moon, canonicalLongitude);
        Assert.InRange(canonicalRadius - legacyRadius, 72.67, 72.68);
        Assert.False(system.IsWaterAt(moon, canonicalLongitude));

        // Caso unitario aislado: no se comparte estado con la escena E2E.
        var vessel = new Vessel("C22 contact fixture");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        Vec2d position = outward * (canonicalRadius + 0.01);
        Vec2d velocity = CoRotation.VelocityAt(moon, position) - outward * 1.5;
        var flight = new FlightSimulator(system, vessel, moon, new OrbitalState(0, position, velocity));
        flight.AdvancePhysics(1.0 / 60.0);

        Assert.Equal(FlightMode.Landed, flight.Mode);
        Assert.Same(moon, flight.CurrentBody);
        Assert.InRange(flight.LastImpactSpeed, 1.0, 2.0);
        Assert.True(flight.RigidBody.Position.AngleRadians < 0);
        double contactRadius = flight.RigidBody.Position.Magnitude;
        Assert.InRange(Math.Abs(flight.Altitude), 0, 0.01);
        Assert.True(Math.Abs(contactRadius - system.SurfaceRadiusAt(moon, flight.RigidBody.Position.AngleRadians)) > 70);
        Assert.True(Math.Abs(contactRadius -
            system.SurfaceRadiusAt(moon, MathUtil.PositiveAngle(flight.RigidBody.Position.AngleRadians))) < 0.01);
    }
}
