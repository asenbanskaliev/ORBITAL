using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class FlightArchiveTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ors-archives-{Guid.NewGuid():N}");
    private string Library => Path.Combine(_root, "library");
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    public FlightArchiveTests() => Directory.CreateDirectory(_root);
    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static FlightSimulator Flight(string name, double time)
    {
        var earth = World.Require("Earth");
        var vessel = TestVessels.SingleStage();
        vessel.Name = name;
        var sim = new FlightSimulator(World, vessel, earth,
            new OrbitalState(time, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
        sim.SetOrbit(100_000);
        return sim;
    }

    [Fact]
    public void RanurasConElMismoNombre_NoSePisanNiCambianElGuardadoRapido()
    {
        string quick = Path.Combine(_root, "partida.json");
        var first = Flight("Primera", 10);
        var second = Flight("Segunda", 20);
        SaveSlotService.Save(first, null, quick);
        byte[] before = File.ReadAllBytes(quick);
        var one = FlightArchiveStore.SaveManual(Library, "Mi vuelo", first, null);
        var two = FlightArchiveStore.SaveManual(Library, "Mi vuelo", second, null);
        Assert.NotEqual(one.Id, two.Id);
        Assert.Equal(2, FlightArchiveStore.List(Library).Entries.Count);
        Assert.Equal(0, FlightArchiveStore.List(Library).UnreadableCount);
        Assert.Equal("Primera", FleetSaveService.Restore(
            FleetSaveService.FromJson(FlightArchiveStore.Open(Library, one.Id).FlightJson), World)[0].Vessel.Name);
        Assert.Equal("Segunda", FleetSaveService.Restore(
            FleetSaveService.FromJson(FlightArchiveStore.Open(Library, two.Id).FlightJson), World)[0].Vessel.Name);
        Assert.Equal(before, File.ReadAllBytes(quick));
        Assert.Equal("Earth", one.Body);
        Assert.Equal(first.Time, one.MissionSeconds, 6);
        Assert.Equal(TimeSpan.Zero, one.SavedAtUtc.Offset);
    }

    [Fact]
    public void ExportarEImportar_ConservaElVueloSinSobrescribirNiEjecutarNada()
    {
        var first = Flight("Primera", 10);
        var second = Flight("Segunda", 20);
        var fleet = new VesselFleet(World);
        fleet.Adopt(first);
        fleet.Adopt(second);
        var one = FlightArchiveStore.SaveManual(Library, "Flota", first, fleet);
        string external = Path.Combine(_root, "export.json");
        FlightArchiveStore.Export(Library, one.Id, external);
        byte[] bytes = File.ReadAllBytes(external);
        Assert.ThrowsAny<IOException>(() => FlightArchiveStore.Export(Library, one.Id, external));
        Assert.Equal(bytes, File.ReadAllBytes(external));
        var imported = FlightArchiveStore.Import(Library, external, settings => DefaultSolarSystem.Create(settings));
        Assert.NotEqual(one.Id, imported.Id);
        Assert.Equal(2, imported.VesselCount);
        Assert.Equal(FlightArchiveStore.Open(Library, one.Id).FlightJson,
            FlightArchiveStore.Open(Library, imported.Id).FlightJson);
    }

    [Fact]
    public void AlterarUnDatoSinActualizarLaSuma_RechazaLaImportacion()
    {
        var sim = Flight("Original", 10);
        var slot = FlightArchiveStore.SaveManual(Library, "Nombre", sim, null);
        string external = Path.Combine(_root, "altered.json");
        FlightArchiveStore.Export(Library, slot.Id, external);
        string valid = File.ReadAllText(external);
        string changed = valid.Replace("Original", "Alterado", StringComparison.Ordinal);
        Assert.NotEqual(valid, changed);
        File.WriteAllText(external, changed);
        Assert.ThrowsAny<IOException>(() => FlightArchiveStore.Import(Library, external,
            settings => DefaultSolarSystem.Create(settings)));
        Assert.Single(FlightArchiveStore.List(Library).Entries);
    }

    [Fact]
    public async Task AutoguardadoAsincrono_ConservaLaFotoTomadaAntesDeCambiarLaNave()
    {
        var sim = Flight("Antes", 10);
        var pending = FlightArchiveStore.SaveAutomaticAsync(Library, sim, null);
        sim.Vessel.Name = "Después";
        sim.AdvancePhysics(1);
        var summary = await pending;
        var saved = FleetSaveService.FromJson(FlightArchiveStore.Open(Library, summary.Id).FlightJson);
        Assert.Equal("Antes", saved.Vessels[0].Vessel.Name);
        Assert.Equal(10, saved.Vessels[0].Time, 6);
        Assert.Equal(Guid.Empty, summary.Id);
    }

    [Fact]
    public void AutoguardadoAsincrono_RechazaCapturaInvalidaAntesDelTrabajador()
    {
        var sim = Flight("Sin piezas unidas", 10);
        foreach (var piece in sim.Vessel.Parts)
            piece.Attached = false;
        Assert.Throws<FleetSaveException>(() =>
        {
            _ = FlightArchiveStore.SaveAutomaticAsync(Library, sim, null);
        });
        Assert.False(Directory.Exists(Library));
    }

    [Fact]
    public async Task AutoguardadoAsincrono_NoOcultaErroresDeEscritura()
    {
        File.WriteAllText(Library, "obstáculo");
        var sim = Flight("Nave", 10);
        await Assert.ThrowsAnyAsync<IOException>(() => FlightArchiveStore.SaveAutomaticAsync(Library, sim, null));
        Assert.Equal("obstáculo", File.ReadAllText(Library));
    }

    [Fact]
    public void Autoguardado_RotaSoloSuPropiaRanuraYRecuperaElRespaldo()
    {
        var manual = FlightArchiveStore.SaveManual(Library, "Manual", Flight("Manual", 0), null);
        var one = FlightArchiveStore.SaveAutomatic(Library, Flight("Auto anterior", 10), null);
        var two = FlightArchiveStore.SaveAutomatic(Library, Flight("Auto actual", 20), null);
        Assert.Equal(Guid.Empty, one.Id);
        Assert.Equal(one.Id, two.Id);
        Assert.NotEqual(manual.Id, one.Id);
        string autoPath = Path.Combine(Library, $"{Guid.Empty:N}.json");
        File.WriteAllText(autoPath, "{ roto");
        Assert.Equal(2, FlightArchiveStore.List(Library).Entries.Count);
        var recovered = FlightArchiveStore.Open(Library, Guid.Empty);
        Assert.True(recovered.FromBackup);
        Assert.Equal("Auto anterior", FleetSaveService.FromJson(recovered.FlightJson).Vessels[0].Vessel.Name);
        Assert.Equal("Manual", FleetSaveService.FromJson(
            FlightArchiveStore.Open(Library, manual.Id).FlightJson).Vessels[0].Vessel.Name);
    }

    [Fact]
    public void Autoguardado_RespetaTiempoRealConfiguracionYNoAcumulaRafagas()
    {
        var clock = new AutoSaveClock();
        Assert.False(clock.Advance(1000, 0));
        Assert.False(clock.Advance(59, 60));
        Assert.True(clock.Advance(1, 60));
        Assert.False(clock.Advance(0.1, 60));
        Assert.True(clock.Advance(600, 60));
        Assert.False(clock.Advance(1, 60));
        Assert.False(clock.Advance(double.PositiveInfinity, 60));
        Assert.False(clock.Advance(59, 180));
        Assert.False(clock.Advance(120, 180));
        Assert.True(clock.Advance(1, 180));
        var settings = new Ors.Core.Settings.GameSettings { AutoSaveIntervalSeconds = 180 };
        Assert.Equal(180, Ors.Core.Settings.GameSettingsStore.FromJson(
            Ors.Core.Settings.GameSettingsStore.ToJson(settings)).AutoSaveIntervalSeconds);
        settings.AutoSaveIntervalSeconds = 12;
        Assert.Equal(0, settings.Clamped().AutoSaveIntervalSeconds);
        Assert.Equal(0, Ors.Core.Settings.GameSettingsStore.FromJson("{\"Muted\":true}").AutoSaveIntervalSeconds);
    }
}
