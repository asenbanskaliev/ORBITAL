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

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void GuardarYCargar_ConservaAlarmaYSeleccionSinReordenar(bool multi, bool archive)
    {
        var fleet = Create();
        if (!multi) fleet.Remove(fleet.Vessels[1]);
        if (multi) fleet.SetActive(1);
        for (int i = 0; i < fleet.Vessels.Count; i++)
            fleet.Vessels[i].Vessel.Name = $"Nave {i}";
        Assert.True(fleet.TrySetAlarm(1.37));
        string directory = Path.Combine(Path.GetTempPath(), $"ors-alarm-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var active = fleet.Active!;
            var world = active.World;
            List<FlightSimulator> vessels;
            double? alarm;
            int index;
            if (archive)
            {
                var slot = Ors.Core.Persistence.FlightArchiveStore.SaveManual(directory, "Alarma", active, fleet);
                var stored = Ors.Core.Persistence.FleetSaveService.FromJson(
                    Ors.Core.Persistence.FlightArchiveStore.Open(directory, slot.Id).FlightJson);
                vessels = Ors.Core.Persistence.FleetSaveService.Restore(stored, world);
                index = stored.ActiveIndex;
                alarm = stored.AlarmTime;
            }
            else
            {
                string path = Path.Combine(directory, "partida.json");
                Ors.Core.Persistence.SaveSlotService.Save(active, fleet, path);
                vessels = Ors.Core.Persistence.FleetSaveService.LoadFile(path, world,
                    out _, out _, out index, out alarm);
            }
            Assert.Equal(multi ? 1 : 0, index);
            Assert.Equal(1.37, alarm!.Value, 9);
            Assert.Equal("Nave 0", vessels[0].Vessel.Name);
            var restored = new VesselFleet(world);
            foreach (var vessel in vessels) restored.Adopt(vessel);
            restored.SetActive(index);
            restored.RestoreAlarm(alarm);
            Assert.Equal($"Nave {index}", restored.Active!.Vessel.Name);
            restored.Warp.SetIndex(restored.Warp.MaxIndex);
            restored.Advance(10);
            Assert.Equal(VesselFleet.WarpStopReason.Alarm, restored.LastWarpStop);
            Assert.Null(restored.AlarmTime);
            Assert.All(restored.Vessels, ship => Assert.Equal(1.37, ship.Time, 6));
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public void MetadatosInvalidos_SeRechazanYVersionesAntiguasNoInventanAlarmas()
    {
        var fleet = Create();
        var file = Ors.Core.Persistence.FleetSaveService.Capture(fleet);
        file.ActiveIndex = 99;
        Assert.Throws<Ors.Core.Persistence.FleetSaveException>(() =>
            Ors.Core.Persistence.FleetSaveService.Restore(file, fleet.Active!.World));
        file.ActiveIndex = 0;
        file.AlarmTime = -1;
        Assert.Throws<Ors.Core.Persistence.FleetSaveException>(() =>
            Ors.Core.Persistence.FleetSaveService.FromJson(Ors.Core.Persistence.FleetSaveService.ToJson(file)));
        file.AlarmTime = null;
        foreach (var ship in file.Vessels) ship.Version = 6;
        var legacy = Ors.Core.Persistence.FleetSaveService.FromJson(Ors.Core.Persistence.FleetSaveService.ToJson(file));
        Assert.Null(legacy.AlarmTime);
        Assert.Equal(0, legacy.ActiveIndex);
        Assert.Throws<ArgumentOutOfRangeException>(() => fleet.RestoreAlarm(double.NaN));
    }
}
