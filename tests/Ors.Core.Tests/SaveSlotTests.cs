using System.Text.Json;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Ejerce la unica decision que cambia el formato de <c>partida.json</c> (item
/// 589, C17-b; hallazgo C1 de la revision C13): con mas de una nave se escribe
/// el sobre de flota, con una o con ninguna se escribe una partida individual.
///
/// Es una prueba de la puerta de produccion <see cref="SaveSlotService"/>, no de
/// una copia de la regla: la rama vive una sola vez en el nucleo y la escena la
/// llama en lugar de repetir el <c>Count &gt; 1</c>. Antes de esta prueba ninguna
/// capa la ejercia: las nueve llamadas de <c>--save-test</c> pasan flota nula y
/// la unica que pasa una flota le entrega una sola nave, asi que
/// <c>Count &gt; 1</c> nunca era verdadero.
/// </summary>
public class SaveSlotTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static FlightSimulator InOrbit(Vessel vessel, double altitude)
    {
        CelestialBody earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + altitude, 0), Vec2d.Zero);
        var simulator = new FlightSimulator(World, vessel, earth, state);
        simulator.SetOrbit(altitude);
        return simulator;
    }

    private static VesselFleet FleetOf(params FlightSimulator[] simulators)
    {
        var fleet = new VesselFleet(World);

        foreach (FlightSimulator simulator in simulators)
        {
            fleet.Adopt(simulator);
        }

        return fleet;
    }

    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-c17-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(Root);
        }

        public string Root { get; }

        public string File(string name) => System.IO.Path.Combine(Root, name);

        public void Dispose()
        {
            try
            {
                System.IO.Directory.Delete(Root, recursive: true);
            }
            catch (System.IO.IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    [Fact]
    public void GuardarSegundaNave_RestauraSeleccionSinCambiarOrden_YCompatible()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        FlightSimulator first = InOrbit(TestVessels.SingleStage(), 100_000);
        FlightSimulator second = InOrbit(TestVessels.TwoStage(), 200_000);
        first.AdvancePhysics(4.0);
        second.AdvancePhysics(9.0);
        VesselFleet fleet = FleetOf(first, second);

        SaveSlotService.Save(second, fleet, path, careerMissions: 3);
        List<FlightSimulator> loaded = FleetSaveService.LoadFile(path, World, out bool backup, out int? missions, out int active);
        Assert.False(backup);
        Assert.Equal(3, missions);
        Assert.Equal(1, active);
        Assert.Equal(4.0, loaded[0].Time, 6);
        Assert.Equal(9.0, loaded[active].Time, 6);

        string json = System.IO.File.ReadAllText(path);
        string legacy = FleetSaveService.ToJson(FleetSaveService.Capture(fleet));
        Assert.Null(FleetSaveService.FromJson(legacy).ActiveVesselIndex);
        System.IO.File.WriteAllText(path, legacy);
        FleetSaveService.LoadFile(path, World, out _, out _, out int legacyActive);
        Assert.Equal(0, legacyActive);
        string broken = json.Replace("\"ActiveVesselIndex\": 1", "\"ActiveVesselIndex\": 2");
        Assert.Throws<FleetSaveException>(() => FleetSaveService.FromJson(broken));

        string backupPath = path + PlayerFile.BackupSuffix;
        System.IO.File.WriteAllText(backupPath, json);
        System.IO.File.WriteAllText(path, broken);
        FleetSaveService.LoadFile(path, World, out bool recovered, out _, out int recoveredActive);
        Assert.True(recovered);
        Assert.Equal(1, recoveredActive);
        Assert.Equal(broken, System.IO.File.ReadAllText(path));
    }

    [Fact]
    public void Guardado_ConDosNaves_EscribeElSobreDeFlota()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        FlightSimulator first = InOrbit(TestVessels.SingleStage(), 100_000);
        FlightSimulator second = InOrbit(TestVessels.TwoStage(), 250_000);
        first.AdvancePhysics(4.0);
        second.AdvancePhysics(9.0);

        SaveSlotService.Save(first, FleetOf(first, second), path);

        using JsonDocument document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
        Assert.True(
            document.RootElement.TryGetProperty("Vessels", out JsonElement vessels),
            "con dos naves el archivo tiene que ser el sobre de flota");
        Assert.Equal(2, vessels.GetArrayLength());

        // Se carga por la puerta real de la escena: dos naves, con sus tiempos.
        List<FlightSimulator> loaded = FleetSaveService.LoadFile(path, World);
        Assert.Equal(2, loaded.Count);
        Assert.Equal(4.0, loaded[0].Time, 6);
        Assert.Equal(9.0, loaded[1].Time, 6);
    }

    [Fact]
    public void Guardado_ConUnaNave_EscribeUnaPartidaIndividual()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        FlightSimulator only = InOrbit(TestVessels.SingleStage(), 120_000);
        only.AdvancePhysics(6.0);

        SaveSlotService.Save(only, FleetOf(only), path);

        using (JsonDocument document = JsonDocument.Parse(System.IO.File.ReadAllText(path)))
        {
            Assert.False(
                document.RootElement.TryGetProperty("Vessels", out _),
                "una flota de una nave se guarda como partida individual");
            Assert.True(
                document.RootElement.TryGetProperty("BodyCodeName", out _),
                "la partida individual lleva el cuerpo en la raiz");
        }

        // La partida individual se abre igual desde la puerta de carga de flota,
        // que acepta las dos formas.
        Assert.Equal(6.0, SaveGameService.LoadFile(path, World).Time, 6);
        Assert.Single(FleetSaveService.LoadFile(path, World));
    }

    [Fact]
    public void Guardado_SinFlota_EscribeUnaPartidaIndividual()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        FlightSimulator only = InOrbit(TestVessels.TwoStage(), 90_000);
        only.AdvancePhysics(2.0);

        SaveSlotService.Save(only, null, path);

        using JsonDocument document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
        Assert.False(
            document.RootElement.TryGetProperty("Vessels", out _),
            "sin flota no hay sobre que escribir");
        Assert.Equal(2.0, SaveGameService.LoadFile(path, World).Time, 6);
    }

    [Fact]
    public void LaDecisionDeFormato_SeEscribeUnaSolaVezPorNave()
    {
        // La regla es "mas de una": con una nave no hay sobre, con dos si. Se
        // afirma sobre la puerta y no sobre el numero copiado en la prueba.
        Assert.False(SaveSlotService.WritesFleetEnvelope(null));
        Assert.False(SaveSlotService.WritesFleetEnvelope(
            FleetOf(InOrbit(TestVessels.SingleStage(), 100_000))));
        Assert.True(SaveSlotService.WritesFleetEnvelope(
            FleetOf(
                InOrbit(TestVessels.SingleStage(), 100_000),
                InOrbit(TestVessels.TwoStage(), 200_000))));
    }
}
