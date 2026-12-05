using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class FleetAlarmTests
{
    private static VesselFleet Create()
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var fleet = new VesselFleet(world);
        foreach (double radius in new[] { 400_000d, 500_000d })
        {
            var orbit = ConicOrbit.Circular(radius, body.Mass);
            fleet.Add(TestVessels.SingleStage(), body, orbit.Origin);
        }
        return fleet;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(13)]
    public void LaAlarma_NoSeSobrepasaYDetieneTodaLaFlota(int index)
    {
        var fleet = Create();
        fleet.Warp.SetIndex(index);
        Assert.True(fleet.TrySetAlarm(1.37));

        fleet.Advance(10);

        Assert.Equal(VesselFleet.WarpStopReason.Alarm, fleet.LastWarpStop);
        Assert.Null(fleet.AlarmTime);
        Assert.Equal(0, fleet.Warp.Index);
        Assert.True(fleet.IsSynchronized);
        Assert.All(fleet.Vessels, ship =>
        {
            Assert.Equal(1.37, ship.Time, 6);
            Assert.Equal(FlightMode.Physics, ship.Mode);
        });
    }

    [Fact]
    public void CancelarYReprogramar_NoDejaAlarmasOcultas()
    {
        var fleet = Create();
        Assert.False(fleet.TrySetAlarm(double.NaN));
        Assert.False(fleet.TrySetAlarm(-1));
        Assert.True(fleet.TrySetAlarm(10));
        Assert.True(fleet.TrySetAlarm(20));
        Assert.Equal(20d, fleet.AlarmTime);
        fleet.CancelAlarm();
        fleet.Advance(1);
        Assert.Null(fleet.AlarmTime);
        Assert.Equal(VesselFleet.WarpStopReason.None, fleet.LastWarpStop);
        fleet.TrySetAlarm(30);
        fleet.Clear();
        Assert.Null(fleet.AlarmTime);
    }
}
