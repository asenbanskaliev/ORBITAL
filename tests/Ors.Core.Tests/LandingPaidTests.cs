using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// La marca del aterrizaje ya cobrado viaja con la partida (item 712).
///
/// La economia no se relee al cargar: el saldo vive en <c>carrera.json</c>, que
/// el aterrizaje ya actualizo, mientras que la partida guardada antes de ese
/// aterrizaje vuelve a dejar el vuelo en el aire. Sin una marca en el vuelo, el
/// observador de la escena vuelve a pagar el mismo aterrizaje y la mision se
/// cobra dos veces. La marca vive en el vuelo y por eso se guarda con el: la
/// partida de un vuelo que todavia no cobro no la escribe.
/// </summary>
public class LandingPaidTests
{
    private static FlightSimulator EnVuelo(out SolarSystem system)
    {
        system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), new Vec2d(0, 1_500.0));
        return new FlightSimulator(system, TestVessels.SingleStage(), earth, state);
    }

    [Fact]
    public void UnVueloConElAterrizajeCobrado_LoSigueDiciendoDespuesDeGuardarYCargar()
    {
        FlightSimulator simulator = EnVuelo(out SolarSystem system);
        simulator.LandingPaid = true;

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        Assert.Contains("\"LandingPaid\": true", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, system);

        Assert.True(loaded.LandingPaid);
    }

    [Fact]
    public void UnVueloSinCobrar_NoEscribeLaMarcaYVuelveSinElla()
    {
        FlightSimulator simulator = EnVuelo(out SolarSystem system);

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        // Una partida de un vuelo que no cobro ocupa los mismos bytes que antes
        // del item 712: el campo es opcional y solo viaja cuando vale.
        Assert.DoesNotContain("\"LandingPaid\"", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, system);

        Assert.False(loaded.LandingPaid);
    }

    [Fact]
    public void UnaPartidaAnteriorAlCampo_AbreSinLaMarca()
    {
        // Una v5 -la ultima que escribio esta compilacion antes de la marca- no
        // trae el campo y tiene que seguir abriendo, con el aterrizaje sin cobrar.
        const string json = """
            {
              "Version": 5,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": { "Name": "Vieja", "Parts": [ { "DefinitionId": "capsule_small" } ] }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.False(loaded.LandingPaid);
    }

    [Fact]
    public void LaFotoDeLaCarrera_ViajaEnLaPartidaYNoSeInventaEnLaVieja()
    {
        FlightSimulator simulator = EnVuelo(out SolarSystem system);
        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-misiones-{System.Guid.NewGuid():N}.json");

        try
        {
            // La partida que escribe esta compilacion declara las misiones de la
            // carrera al guardar: es la foto con la que F9 sabe que la economia
            // cobro un aterrizaje despues del archivo.
            SaveGameService.Save(simulator, path, tutorials: null, careerMissions: 3);

            FleetSaveService.LoadFile(path, system, out _, out int? declared);

            Assert.Equal(3, declared);

            // Una partida anterior al campo no declara la foto. La carga entrega
            // nulo y no compara: la partida vieja conserva su comportamiento.
            System.IO.File.WriteAllText(path, """
                {
                  "Version": 5,
                  "BodyCodeName": "Earth",
                  "PositionX": 7000000,
                  "PositionY": 0,
                  "VelocityX": 0,
                  "VelocityY": 0,
                  "Mode": "Physics",
                  "Vessel": { "Name": "Vieja", "Parts": [ { "DefinitionId": "capsule_small" } ] }
                }
                """);

            FleetSaveService.LoadFile(path, system, out _, out int? missing);

            Assert.Null(missing);
        }
        finally
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }
}
