using System.Text.Json;
using System.Text.RegularExpressions;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Los datos por pieza del item 494 suben la version del formato (item 502).
///
/// El 494 agrego <c>Isp</c> y <c>DryMass</c> a <see cref="PartSave"/> y a
/// <see cref="DesignPart"/> sin subir ninguna de las dos versiones, y eso
/// contradice la regla que el propio archivo declara
/// (<see cref="SaveGameService.CurrentVersion"/>): la compatibilidad es
/// asimetrica, porque una compilacion anterior acepta el archivo por el rango de
/// versiones y al volver a guardar lo reescribe con las piezas que conoce, de
/// modo que las cifras propias desaparecen y la nave Realista vuelve a Normal.
///
/// La medicion se hace con el esquema de la version anterior modelado en la
/// prueba (<see cref="LecturaDeLaVersion3"/>, <see cref="LecturaDelPlanoV1"/>):
/// es exactamente lo que esas dos compilaciones deserializaban y volvian a
/// escribir. No se ejecutan dos compilaciones: se ejecuta la propiedad que las
/// separa, que es el numero de version que viaja en el archivo.
/// </summary>
public class VersionDatosPorPiezaTests
{
    /// <summary>Vuelo en Realista, la unica dificultad que separa la pieza del catalogo.</summary>
    private static FlightSimulator EscaladoEnVuelo(out SolarSystem system)
    {
        system = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Realistic });
        CelestialBody earth = system.Require("Earth");
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);

        var vessel = new Vessel("Escalada");
        vessel.AddPart(preset.Apply(PartCatalog.Require("engine_hawk")), 0, 0);
        vessel.AddPart(preset.Apply(PartCatalog.Require("tank_2x4")), 0, 2);

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
    }

    /// <summary>Devuelve el texto con la version de la raiz forzada a la indicada.</summary>
    private static string ConVersion(string json, int version)
        => Regex.Replace(json, "\"Version\":\\s*\\d+", $"\"Version\": {version}");

    // ---------------------------------------------------------------- partida

    [Fact]
    public void UnArchivoV3ConCifrasPorPieza_AlPasarPorElLectorDeLaVersion3_PierdeLasCifras()
    {
        // Asi salio el archivo del 494: las cifras por pieza viajaban escritas y
        // la version seguia declarando la 3.
        FlightSimulator sim = EscaladoEnVuelo(out _);
        string comoLoEscribioElCuatroNoventaYCuatro =
            ConVersion(SaveGameService.ToJson(SaveGameService.Capture(sim)), 3);

        Assert.Contains("\"Isp\"", comoLoEscribioElCuatroNoventaYCuatro, System.StringComparison.Ordinal);
        Assert.Contains("\"DryMass\"", comoLoEscribioElCuatroNoventaYCuatro, System.StringComparison.Ordinal);

        // El lector de la version 3 lo acepta —la 3 esta en su rango— y al
        // reescribir solo escribe el esquema que conoce.
        string reguardado = LecturaDeLaVersion3.Write(
            LecturaDeLaVersion3.Read(comoLoEscribioElCuatroNoventaYCuatro));

        Assert.DoesNotContain("\"Isp\"", reguardado, System.StringComparison.Ordinal);
        Assert.DoesNotContain("\"DryMass\"", reguardado, System.StringComparison.Ordinal);
    }

    [Fact]
    public void LaPartidaEscritaPorEstaCompilacion_ElLectorDeLaVersion3LaRechaza()
    {
        // El punto de subir la version: la compilacion anterior tiene que
        // negarse a leer lo que no entiende, en vez de aceptarlo y vaciarlo al
        // siguiente guardado.
        FlightSimulator sim = EscaladoEnVuelo(out _);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        var error = Assert.Throws<SaveGameException>(() => LecturaDeLaVersion3.Read(json));

        Assert.Contains("no soportada", error.Message, System.StringComparison.Ordinal);

        // El mensaje dice que version declaro el archivo, que es la que este
        // lector no entiende. No se fija el numero: la compilacion lo sube
        // cuando el formato cambia y esta prueba no tiene que perseguirlo.
        Assert.Contains(
            SaveGameService.CurrentVersion.ToString(),
            error.Message,
            System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnaPartidaV3SinCifrasPropias_SigueAbriendoConLasDelCatalogo()
    {
        // Compatibilidad hacia atras: la 3 es legitima y no trae los campos
        // porque ese archivo no los tenia. Abre con las cifras del catalogo, que
        // es lo que registro. Por eso el piso del rango no sube.
        const string json = """
            {
              "Version": 3,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "World": { "Difficulty": "Realistic", "TerrainSeed": 0 },
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "engine_hawk" },
                  { "DefinitionId": "tank_2x4" }
                ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        PartInstance engine = loaded.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(PartCatalog.Require("engine_hawk").Isp, engine.Definition.Isp, 9);
        Assert.Equal(PartCatalog.Require("engine_hawk").DryMass, engine.Definition.DryMass, 9);
        Assert.Equal(PartCatalog.Require("tank_2x4").DryMass, tank.Definition.DryMass, 9);
    }

    // ------------------------------------------------------------------ plano

    [Fact]
    public void UnPlanoV1ConCifrasPropias_AlPasarPorElLectorDeLaVersion1_LasPierde()
    {
        // El mismo patron en el plano: el 494 escribio las cifras declarando la
        // version 1, que era la que el lector de esa compilacion aceptaba.
        FlightSimulator sim = EscaladoEnVuelo(out _);
        string comoLoEscribioElCuatroNoventaYCuatro =
            ConVersion(VesselDesignStore.ToJson(sim.Vessel), 1);

        Assert.Contains("\"Isp\"", comoLoEscribioElCuatroNoventaYCuatro, System.StringComparison.Ordinal);
        Assert.Contains("\"DryMass\"", comoLoEscribioElCuatroNoventaYCuatro, System.StringComparison.Ordinal);

        string reguardado = LecturaDelPlanoV1.Write(
            LecturaDelPlanoV1.Read(comoLoEscribioElCuatroNoventaYCuatro));

        Assert.DoesNotContain("\"Isp\"", reguardado, System.StringComparison.Ordinal);
        Assert.DoesNotContain("\"DryMass\"", reguardado, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ElPlanoEscritoPorEstaCompilacion_ElLectorDeLaVersion1LoRechaza()
    {
        FlightSimulator sim = EscaladoEnVuelo(out _);
        string json = VesselDesignStore.ToJson(sim.Vessel);

        var error = Assert.Throws<DesignException>(() => LecturaDelPlanoV1.Read(json));

        Assert.Contains("no soportada", error.Message, System.StringComparison.Ordinal);
        Assert.Contains("2", error.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnPlanoDeLaVersion1_SeSigueAbriendoYUnaPosteriorALaDos_SeRechaza()
    {
        // El plano valida por rango desde el 502: la 1 se sigue aceptando —no trae
        // las cifras y las toma del catalogo, que es lo que registro— y una
        // version posterior a la 2 se rechaza en vez de descartar lo que no
        // entiende.
        const string planoV1 = """
            {
              "Version": 1,
              "Name": "Viejo",
              "Parts": [ { "DefinitionId": "tank_2x4", "GridX": 0, "GridY": 0 } ]
            }
            """;

        Vessel loaded = VesselDesignStore.FromJson(planoV1);

        Assert.Equal(PartCatalog.Require("tank_2x4").DryMass, loaded.Parts[0].Definition.DryMass, 9);

        var error = Assert.Throws<DesignException>(
            () => VesselDesignStore.FromJson(ConVersion(planoV1, 3)));

        Assert.Contains("no soportada", error.Message, System.StringComparison.Ordinal);
        Assert.Contains("3", error.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnPlanoConColorPropio_AlPasarPorElLectorDeLaVersion1_ConservaElColor()
    {
        // El otro lado del criterio escrito en DesignPart.CustomColor: el color
        // no sube la version del plano porque esta desde la version 1, que es la
        // mas vieja del rango, y ese lector ya lo conoce y lo vuelve a escribir.
        // Sin perdida medida el numero no se mueve, y esta prueba es la medicion.
        var vessel = new Vessel("Pintada");
        PartInstance part = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        part.CustomColor = new PartColor(28, 94, 186);

        string plano = ConVersion(VesselDesignStore.ToJson(vessel), 1);
        Assert.Contains("\"CustomColor\": \"#1C5EBA\"", plano, System.StringComparison.Ordinal);

        string reguardado = LecturaDelPlanoV1.Write(LecturaDelPlanoV1.Read(plano));

        Assert.Contains("\"CustomColor\": \"#1C5EBA\"", reguardado, System.StringComparison.Ordinal);
    }

    // --------------------------------------------------------------- versiones
    [Fact]
    public void EstaCompilacion_DeclaraLaVersionNuevaEnLaPartidaYEnElPlano()
    {
        FlightSimulator sim = EscaladoEnVuelo(out _);

        string partida = SaveGameService.ToJson(SaveGameService.Capture(sim));
        string plano = VesselDesignStore.ToJson(sim.Vessel);

        Assert.Contains("\"Version\": 8", partida, System.StringComparison.Ordinal);
        Assert.Contains("\"Version\": 2", plano, System.StringComparison.Ordinal);
    }

    // ------------------------------------------- esquemas de las compilaciones
    //                                                  anteriores (solo lectura)

    /// <summary>
    /// Esquema de pieza que conocia la compilacion de la version 3: los campos de
    /// <see cref="PartSave"/> sin <c>Isp</c> ni <c>DryMass</c>, que son los que el
    /// 494 agrego sin subir la version. Un lector fuertemente tipado descarta lo
    /// que su esquema no declara, y al reescribir no lo devuelve.
    /// </summary>
    private sealed class PartSaveV3
    {
        public string DefinitionId { get; set; } = string.Empty;

        public double GridX { get; set; }

        public double GridY { get; set; }

        public int Rotation { get; set; }

        public Dictionary<string, double>? Resources { get; set; }

        public bool EngineOn { get; set; }

        public bool ParachuteDeployed { get; set; }

        public bool Attached { get; set; } = true;

        public int StageIndex { get; set; }

        public double Temperature { get; set; }

        public double Integrity { get; set; } = 1.0;

        public string? CustomColor { get; set; }
    }

    /// <summary>Nave de la version 3: la misma forma de <see cref="VesselSave"/>.</summary>
    private sealed class VesselSaveV3
    {
        public string Name { get; set; } = "Nave";

        public int ActiveStageIndex { get; set; }

        public List<PartSaveV3> Parts { get; set; } = new();
    }

    /// <summary>Partida de la version 3, con la raiz y la nave que esa version leia.</summary>
    private sealed class SaveGameV3
    {
        public int Version { get; set; }

        public double Time { get; set; }

        public string BodyCodeName { get; set; } = "Earth";

        public double PositionX { get; set; }

        public double PositionY { get; set; }

        public double VelocityX { get; set; }

        public double VelocityY { get; set; }

        public double Angle { get; set; }

        public string Mode { get; set; } = "Physics";

        public int WarpIndex { get; set; }

        public VesselSaveV3 Vessel { get; set; } = new();
    }

    /// <summary>
    /// Lector de la compilacion anterior: rango 1..3 y esquema sin las cifras por
    /// pieza. Es la traduccion literal de <c>SaveGame.cs:913</c> con
    /// <c>CurrentVersion</c> en 3.
    /// </summary>
    private static class LecturaDeLaVersion3
    {
        public const int FirstSupportedVersion = 1;

        public const int CurrentVersion = 3;

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        public static SaveGameV3 Read(string json)
        {
            SaveGameV3? save = JsonSerializer.Deserialize<SaveGameV3>(json, Options)
                               ?? throw new SaveGameException("La partida guardada esta vacia.");

            if (save.Version < FirstSupportedVersion || save.Version > CurrentVersion)
            {
                throw new SaveGameException(
                    $"Version de partida {save.Version} no soportada (se aceptan de "
                    + $"{FirstSupportedVersion} a {CurrentVersion}).");
            }

            return save;
        }

        public static string Write(SaveGameV3 save) => JsonSerializer.Serialize(save, Options);
    }

    /// <summary>Pieza de un plano de la version 1, sin cifras propias.</summary>
    private sealed class DesignPartV1
    {
        public string DefinitionId { get; set; } = string.Empty;

        public double GridX { get; set; }

        public double GridY { get; set; }

        public int Rotation { get; set; }

        public string? CustomColor { get; set; }
    }

    /// <summary>Plano de la version 1.</summary>
    private sealed class VesselDesignV1
    {
        public int Version { get; set; }

        public string Name { get; set; } = "Nave";

        public List<DesignPartV1> Parts { get; set; } = new();
    }

    /// <summary>
    /// Lector del plano de la compilacion anterior: validaba por igualdad contra
    /// la 1 (<c>VesselDesignStore.cs:77</c> en la base de esta unidad).
    /// </summary>
    private static class LecturaDelPlanoV1
    {
        public const int CurrentVersion = 1;

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        public static VesselDesignV1 Read(string json)
        {
            VesselDesignV1? design = JsonSerializer.Deserialize<VesselDesignV1>(json, Options)
                                     ?? throw new DesignException("El disenio guardado esta vacio.");

            if (design.Version != CurrentVersion)
            {
                throw new DesignException(
                    $"Version de disenio {design.Version} no soportada (se esperaba {CurrentVersion}).");
            }

            return design;
        }

        public static string Write(VesselDesignV1 design) => JsonSerializer.Serialize(design, Options);
    }
}
