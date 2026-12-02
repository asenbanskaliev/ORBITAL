using System.Text;
using System.Text.Json;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Settings;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el limite de 1 MiB del item 713 cubra a los ocho lectores que el
/// item 709 ruteo por <see cref="PlayerFile.Read"/>. El 713 solo lo probo sobre
/// <c>partida.json</c>; el limite vive en la puerta, asi que deberia valer para
/// los ocho, pero ninguna prueba lo demostraba (item 719).
///
/// Los ocho lectores y su punto de paso por la puerta:
///
/// <list type="bullet">
/// <item><c>sistema.json</c>: <c>SolarSystemLoader.cs:453</c>.</item>
/// <item><c>ajustes.json</c>: <c>GameSettingsStore.cs:67</c>.</item>
/// <item><c>teclas.json</c>: <c>KeyBindingsStore.cs:197</c>.</item>
/// <item><c>diseno.json</c>: <c>VesselDesignStore.cs:221</c>.</item>
/// <item><c>piezas.json</c>: <c>PartLibraryFile.cs:263</c>.</item>
/// <item><c>carrera.json</c>: <c>CareerState.cs:150</c>.</item>
/// <item><c>desafios.json</c>: <c>ChallengeProgress.cs:133</c>.</item>
/// <item><c>mejoras.json</c>: <c>CareerUpgrades.cs:176</c>.</item>
/// </list>
///
/// Cada prueba cubre las dos mitades de la regla con el mismo documento valido:
/// un byte de mas sobre 1 MiB se rechaza con
/// <see cref="PlayerFileTooLargeException"/>, y exactamente 1 MiB carga. El
/// relleno es espacio en blanco de cola, que JSON ignora: el documento es el del
/// escritor real de cada formato, no uno armado a mano, y la unica diferencia
/// entre las dos mitades es el tamano. Ningun formato declara un tope propio
/// menor: la unica cota por bytes es <see cref="PlayerFile.MaxFileBytes"/>.
///
/// <c>ajustes.json</c> y <c>teclas.json</c> son la excepcion de contrato: su
/// <c>Load</c> atrapa <see cref="System.IO.IOException"/> —y
/// <see cref="PlayerFileTooLargeException"/> hereda de el— para no impedir jugar.
/// La puerta igual rechaza, y la prueba lo demuestra por dos vias: el rechazo
/// sale de <see cref="PlayerFile.Read"/> con el validador publico del lector, y
/// <c>Load</c> devuelve los valores de fabrica en vez de cargar el archivo. Con
/// el borde exacto, el mismo documento si carga: la diferencia es el tamano.
/// </summary>
public class PlayerFileReadersSizeLimitTests
{
    /// <summary>
    /// El limite medido, escrito como literal a proposito (mismo criterio que
    /// <see cref="PlayerFileSizeLimitTests"/>): si alguien mueve
    /// <see cref="PlayerFile.MaxFileBytes"/>, el rechazo deja de ocurrir y estas
    /// pruebas lo delatan.
    /// </summary>
    private const int MeasuredLimit = 1_048_576;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-limite719-{Guid.NewGuid():N}");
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

    // ---------------------------------------------------------------- sistema

    /// <summary>
    /// `sistema.json`: el lector es
    /// <see cref="SolarSystemLoader.LoadFile(string, WorldSettings, out bool)"/>
    /// y pasa por la puerta en <c>SolarSystemLoader.cs:453</c>.
    /// </summary>
    [Fact]
    public void SistemaDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("sistema.json");
        string json = SolarSystemLoader.ToJson(SystemOf(1));

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            SolarSystemLoader.LoadFile(path, WorldSettings.Default, out _));

        Assert.Equal("sistema.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        SolarSystem loaded = SolarSystemLoader.LoadFile(path, WorldSettings.Default, out bool fromBackup);

        Assert.Equal(2, loaded.Bodies.Count);
        Assert.False(fromBackup, "el sistema vivo valido y la lectura miro el respaldo");
    }

    // ---------------------------------------------------------------- ajustes

    /// <summary>
    /// `ajustes.json`: el lector es <see cref="GameSettingsStore.Load(string, out bool)"/>
    /// y pasa por la puerta en <c>GameSettingsStore.cs:67</c>. Su `Load` atrapa
    /// <see cref="System.IO.IOException"/> (linea 69) para no impedir jugar, y
    /// por eso el rechazo se comprueba en la puerta y el efecto observable del
    /// lector es que devuelve los valores de fabrica en vez de cargar el archivo.
    /// </summary>
    [Fact]
    public void AjustesDe1MiBPorEncimaDelLimite_LaPuertaRechazaYElLectorQuedaEnFabrica()
    {
        using var scratch = new Scratch();
        string path = scratch.File("ajustes.json");
        string json = GameSettingsStore.ToJson(new GameSettings { MasterVolume = 0.25 });

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            PlayerFile.Read(path, GameSettingsStore.FromJson, out _));

        Assert.Equal("ajustes.json", System.IO.Path.GetFileName(error.FilePath));

        GameSettings desdeFabrica = GameSettingsStore.Load(path, out bool fromBackup);

        Assert.Equal(GameSettings.Default.MasterVolume, desdeFabrica.MasterVolume, 6);
        Assert.False(fromBackup, "el rechazo por tamano no puede abrir el respaldo");

        WriteJsonDeBytes(path, json, MeasuredLimit);

        GameSettings loaded = GameSettingsStore.Load(path, out bool bordeDesdeRespaldo);

        Assert.Equal(0.25, loaded.MasterVolume, 6);
        Assert.False(bordeDesdeRespaldo, "el archivo vivo valido y la lectura miro el respaldo");
    }

    // ----------------------------------------------------------------- teclas

    /// <summary>
    /// `teclas.json`: el lector es <see cref="KeyBindingsStore.Load(string, out bool)"/>
    /// y pasa por la puerta en <c>KeyBindingsStore.cs:197</c>. Igual que ajustes,
    /// su `Load` atrapa <see cref="System.IO.IOException"/> (linea 200): el
    /// rechazo se comprueba en la puerta y el lector queda en las teclas de
    /// fabrica.
    /// </summary>
    [Fact]
    public void TeclasDe1MiBPorEncimaDelLimite_LaPuertaRechazaYElLectorQuedaEnFabrica()
    {
        using var scratch = new Scratch();
        string path = scratch.File("teclas.json");
        string json = KeyBindingsStore.ToJson(BindingsWithOne());

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            PlayerFile.Read(path, KeyBindingsStore.FromJson, out _));

        Assert.Equal("teclas.json", System.IO.Path.GetFileName(error.FilePath));

        KeyBindings desdeFabrica = KeyBindingsStore.Load(path, out bool fromBackup);

        Assert.Equal(KeyBindings.DefaultKeyFor(KeyAction.ZoomIn), desdeFabrica.KeyFor(KeyAction.ZoomIn));
        Assert.False(fromBackup, "el rechazo por tamano no puede abrir el respaldo");

        WriteJsonDeBytes(path, json, MeasuredLimit);

        KeyBindings loaded = KeyBindingsStore.Load(path, out bool bordeDesdeRespaldo);

        Assert.Equal("1", loaded.KeyFor(KeyAction.ZoomIn));
        Assert.False(bordeDesdeRespaldo, "el archivo vivo valido y la lectura miro el respaldo");
    }

    // ---------------------------------------------------------------- diseno

    /// <summary>
    /// `diseno.json`: el lector es <see cref="VesselDesignStore.LoadFile(string, out bool)"/>
    /// y pasa por la puerta en <c>VesselDesignStore.cs:221</c>.
    /// </summary>
    [Fact]
    public void DisenoDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("diseno.json");
        string json = VesselDesignStore.ToJson(NamedBoat("Limite"));

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            VesselDesignStore.LoadFile(path, out _));

        Assert.Equal("diseno.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        Vessel loaded = VesselDesignStore.LoadFile(path, out bool fromBackup);

        Assert.Equal("Limite", loaded.Name);
        Assert.False(fromBackup, "el diseno vivo valido y la lectura miro el respaldo");
    }

    // ---------------------------------------------------------------- piezas

    /// <summary>
    /// `piezas.json`: el lector es <see cref="PartLibraryLoader.LoadFile(string, out bool)"/>
    /// y pasa por la puerta en <c>PartLibraryFile.cs:263</c>.
    /// </summary>
    [Fact]
    public void PiezasDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("piezas.json");
        string json = PartLibraryLoader.ToJson(SmallLibrary());

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            PartLibraryLoader.LoadFile(path, out _));

        Assert.Equal("piezas.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        PartLibrary loaded = PartLibraryLoader.LoadFile(path, out bool fromBackup);

        Assert.Single(loaded.All);
        Assert.False(fromBackup, "las piezas vivas validas y la lectura miro el respaldo");
    }

    // --------------------------------------------------------------- carrera

    /// <summary>
    /// `carrera.json`: el lector es <see cref="CareerState.LoadFile(string, out bool)"/>
    /// y pasa por la puerta en <c>CareerState.cs:150</c>.
    /// </summary>
    [Fact]
    public void CarreraDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string json = CareerWith(123).ToJson();

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            CareerState.LoadFile(path, out _));

        Assert.Equal("carrera.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        CareerState loaded = CareerState.LoadFile(path, out bool fromBackup);

        Assert.Equal(123, loaded.Funds, 6);
        Assert.False(fromBackup, "la carrera viva valida y la lectura miro el respaldo");
    }

    // -------------------------------------------------------------- desafios

    /// <summary>
    /// `desafios.json`: el lector es <see cref="ChallengeProgress.LoadFile(string, out bool)"/>
    /// y pasa por la puerta en <c>ChallengeProgress.cs:133</c>.
    /// </summary>
    [Fact]
    public void DesafiosDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("desafios.json");
        string json = OneChallengeProgress().ToJson();

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            ChallengeProgress.LoadFile(path, out _));

        Assert.Equal("desafios.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        ChallengeProgress loaded = ChallengeProgress.LoadFile(path, out bool fromBackup);

        Assert.Single(loaded.Challenges);
        Assert.False(fromBackup, "los desafios vivos validos y la lectura miro el respaldo");
    }

    // ---------------------------------------------------------------- mejoras

    /// <summary>
    /// `mejoras.json`: el lector es <see cref="CareerUpgrades.LoadFile(string, CareerState, out bool)"/>
    /// y pasa por la puerta en <c>CareerUpgrades.cs:176</c>.
    /// </summary>
    [Fact]
    public void MejorasDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("mejoras.json");

        CareerState source = CareerRules.NewCareer();
        CareerUpgrades.Record(source, RootUpgrade());
        string json = CareerUpgrades.ToJson(source);

        PlayerFileTooLargeException error = RechazoDeTamano(path, json, () =>
            CareerUpgrades.LoadFile(path, CareerRules.NewCareer(), out _));

        Assert.Equal("mejoras.json", System.IO.Path.GetFileName(error.FilePath));

        WriteJsonDeBytes(path, json, MeasuredLimit);

        CareerState career = CareerRules.NewCareer();
        CareerUpgrades.LoadFile(path, career, out bool fromBackup);

        Assert.Single(CareerUpgrades.Ids(career));
        Assert.False(fromBackup, "las mejoras vivas validas y la lectura miro el respaldo");
    }

    // --------------------------------------------------------------- helpers

    /// <summary>
    /// Escribe <paramref name="json"/> rellenado con espacios de cola hasta
    /// <paramref name="bytes"/> y comprueba el rechazo por tamano: el mensaje
    /// nombra el archivo y los dos numeros, y el archivo no se toca ni se aparta.
    /// </summary>
    private static PlayerFileTooLargeException RechazoDeTamano(
        string path, string json, Action leer)
    {
        WriteJsonDeBytes(path, json, MeasuredLimit + 1);
        byte[] before = System.IO.File.ReadAllBytes(path);

        PlayerFileTooLargeException error = Assert.Throws<PlayerFileTooLargeException>(leer);

        string name = System.IO.Path.GetFileName(path);
        Assert.Equal(
            $"{name} ocupa 1048577 bytes y el limite por archivo del jugador es 1048576 bytes (1 MiB); no se carga.",
            error.Message);
        Assert.Equal(MeasuredLimit + 1L, error.ActualBytes);
        Assert.Equal(MeasuredLimit, error.LimitBytes);
        Assert.Equal(before, System.IO.File.ReadAllBytes(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.BackupSuffix),
            $"un {name} rechazado por tamano no puede dejar respaldo");
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.DamagedSuffix),
            $"rechazar por tamano no aparta {name} como danado");

        return error;
    }

    /// <summary>
    /// Escribe el JSON valido y lo completa con espacios de cola hasta el tamano
    /// exacto en bytes. JSON ignora el espacio en blanco final, asi que el
    /// documento no cambia; se escribe con <see cref="System.IO.File.WriteAllText(string, string)"/>,
    /// que deja UTF-8 sin marca de orden.
    /// </summary>
    private static void WriteJsonDeBytes(string path, string json, long bytes)
    {
        int actuales = Encoding.UTF8.GetByteCount(json);
        Assert.True(
            actuales <= bytes,
            $"{System.IO.Path.GetFileName(path)}: el JSON del formato pesa {actuales} B y no cabe en {bytes} B");

        System.IO.File.WriteAllText(path, json + new string(' ', (int)(bytes - actuales)));

        Assert.Equal(bytes, new System.IO.FileInfo(path).Length);
    }

    /// <summary>Sistema con una estrella y <paramref name="moons"/> cuerpos hijos.</summary>
    private static SolarSystem SystemOf(int moons)
    {
        var file = new SolarSystemFile { Name = $"Sistema de {moons}" };
        file.Bodies.Add(new BodyFile
        {
            Code = "Sun",
            DisplayName = "Sol",
            Radius = 6.9634e8,
            Gravity = 274.0,
        });

        for (int index = 0; index < moons; index++)
        {
            file.Bodies.Add(new BodyFile
            {
                Code = $"Rock{index}",
                Radius = 1.0e6,
                Gravity = 1.0,
                Parent = "Sun",
                SemiMajorAxis = 1.0e8 * (index + 1),
            });
        }

        return SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(file));
    }

    private static Vessel NamedBoat(string name)
    {
        Vessel vessel = TestVessels.SingleStage();
        vessel.Name = name;
        return vessel;
    }

    private static PartLibrary SmallLibrary() => new(new[] { PartCatalog.All[0] });

    private static KeyBindings BindingsWithOne()
    {
        KeyBindings bindings = KeyBindings.Default;

        Assert.True(
            bindings.TryBind(KeyAction.ZoomIn, "1", out KeyRefusal refusal, out _),
            $"la prueba no pudo atar 1 a ZoomIn: {refusal}");

        return bindings;
    }

    private static string RootUpgrade()
        => UpgradeTree.All.First(upgrade => upgrade.Requires is null).Id;

    private static CareerState CareerWith(double funds)
    {
        CareerState career = CareerRules.NewCareer();
        career.Funds = funds;
        return career;
    }

    /// <summary>Progreso con un desafio empezado y su primer paso cumplido.</summary>
    private static ChallengeProgress OneChallengeProgress()
    {
        Challenge challenge = ChallengeCatalog.Require(ChallengeCatalog.Ids[0]);

        string json = JsonSerializer.Serialize(
            new
            {
                Version = ChallengeProgress.CurrentVersion,
                Challenges = new[]
                {
                    new
                    {
                        ChallengeId = challenge.Id,
                        CompletedSteps = new[] { challenge.Steps[0].Id },
                        Completed = challenge.Steps.Count == 1,
                        Failed = false,
                    },
                },
            },
            Indented);

        return ChallengeProgress.FromJson(json);
    }
}
