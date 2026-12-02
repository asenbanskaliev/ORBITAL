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
/// Verifica que los ocho archivos del jugador que no abrian su respaldo pasen
/// por la misma puerta que la partida y la flota (item 709, requisito R2 de
/// `analisis/DECISIONES-APROBADAS-02DIC.md` y fila de `C21-B-EJECUCION.md` §9:
/// «los 8 archivos sin lector de `.bak` destruyen la copia sana en el primer
/// guardado»).
///
/// La regla es una sola y vive en <see cref="PlayerFile.Read"/>: si el archivo
/// vivo no pasa el validador del lector, se intenta `nombre.json.bak` con ese
/// mismo validador. Nunca al reves: un vivo sano no abre el respaldo.
///
/// Los ocho archivos son `sistema.json`, `ajustes.json`, `teclas.json`,
/// `diseno.json`, `piezas.json`, `carrera.json`, `desafios.json` y
/// `mejoras.json`. Cada uno tiene su prueba de recuperacion y su control
/// negativo; las dos mitades usan el escritor real del archivo, para que el
/// `.bak` sea el que produce un guardado y no uno armado a mano.
/// </summary>
public class PlayerFileReadersBackupTests
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-bak709-{Guid.NewGuid():N}");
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

    /// <summary>`sistema.json`: el lector es <see cref="SolarSystemLoader.LoadFile(string, WorldSettings, out bool)"/>.</summary>
    [Fact]
    public void SistemaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("sistema.json");
        string backup = path + PlayerFile.BackupSuffix;

        SolarSystemLoader.Save(SystemOf(1), path);
        SolarSystemLoader.Save(SystemOf(2), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no es un sistema");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        SolarSystem loaded = SolarSystemLoader.LoadFile(path, WorldSettings.Default, out bool fromBackup);

        Assert.Equal(2, loaded.Bodies.Count);
        Assert.True(fromBackup, "la carga del sistema no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo del sistema: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void SistemaConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("sistema.json");
        string backup = path + PlayerFile.BackupSuffix;

        SolarSystemLoader.Save(SystemOf(1), path);
        SolarSystemLoader.Save(SystemOf(2), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        SolarSystem loaded = SolarSystemLoader.LoadFile(path, WorldSettings.Default, out bool fromBackup);

        Assert.Equal(3, loaded.Bodies.Count);
        Assert.False(fromBackup, "el sistema vivo valido y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // ---------------------------------------------------------------- ajustes

    /// <summary>
    /// `ajustes.json`: el lector es <see cref="GameSettingsStore.Load(string, out bool)"/>.
    /// El validador estricto existe porque <see cref="GameSettingsStore.FromJson"/>
    /// devuelve los valores de fabrica en vez de rechazar: con esa version la
    /// puerta no miraba el `.bak` (defecto del 630).
    /// </summary>
    [Fact]
    public void AjustesConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("ajustes.json");
        string backup = path + PlayerFile.BackupSuffix;

        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.25 }, path);
        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.75 }, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no son ajustes");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        GameSettings loaded = GameSettingsStore.Load(path, out bool fromBackup);

        Assert.Equal(0.25, loaded.MasterVolume, 6);
        Assert.True(fromBackup, "la carga de ajustes no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de ajustes: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void AjustesConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("ajustes.json");
        string backup = path + PlayerFile.BackupSuffix;

        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.25 }, path);
        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.75 }, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        GameSettings loaded = GameSettingsStore.Load(path, out bool fromBackup);

        Assert.Equal(0.75, loaded.MasterVolume, 6);
        Assert.False(fromBackup, "los ajustes vivos validos y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    /// <summary>
    /// Item 725: un `ajustes.json` vivo que es JSON valido y no trae ningun campo
    /// de preferencias (`{}`) no es una lectura, es un documento vacio. La puerta
    /// tiene que abrir el `.bak` sano que esta al lado.
    ///
    /// Antes de esta unidad el validador lo aceptaba, la deserializacion rellenaba
    /// todos los campos con los de fabrica y el respaldo no se abria nunca: el
    /// revisor lo midio como `volumen=0.8 fromBackup=False` con un `.bak` de 0.25
    /// intacto. Es la mitad del defecto del 630 que el 709 no cerro, porque el 709
    /// solo cubrio el texto que lanza.
    /// </summary>
    [Fact]
    public void AjustesConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("ajustes.json");
        string backup = path + PlayerFile.BackupSuffix;

        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.25 }, path);
        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.75 }, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{}");
        byte[] emptyBytes = System.IO.File.ReadAllBytes(path);

        GameSettings loaded = GameSettingsStore.Load(path, out bool fromBackup);

        // 0.25 es el respaldo: la fabrica es 0.8, asi que un valor de fabrica
        // delata que la puerta no miro el `.bak`.
        Assert.Equal(0.25, loaded.MasterVolume, 6);
        Assert.True(fromBackup, "el documento vacio devolvio fabrica sin abrir el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(emptyBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>
    /// La otra cara del 725: distinguir «vacio» de «viejo». Un `ajustes.json`
    /// escrito antes de que existieran pantalla completa, resolucion, paracaidas
    /// e idioma trae solo los cuatro campos de entonces (el mismo documento de
    /// `VideoSettingsTests.UnArchivoSinCamposDeVideo_ConservaLoDemas`). No esta
    /// vacio: es viejo, y la puerta tiene que aceptarlo sin abrir el respaldo.
    ///
    /// La segunda mitad fija el contrato tolerante que sigue valiendo: un
    /// documento vacio sin respaldo no lanza, devuelve fabrica.
    /// </summary>
    [Fact]
    public void AjustesDeUnaVersionAnterior_NoSeTomanPorVacios()
    {
        using var scratch = new Scratch();
        string path = scratch.File("ajustes.json");
        string backup = path + PlayerFile.BackupSuffix;

        // El respaldo lleva 0.25; si la puerta lo abriera, el volumen cargado
        // seria 0.25 y no el 0.35 del archivo viejo.
        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.25 }, path);
        GameSettingsStore.Save(new GameSettings { MasterVolume = 0.75 }, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(
            path,
            """
            { "MasterVolume": 0.35, "Muted": true, "MaxPhysicsTimewarpIndex": 1, "HeatDifficulty": 1.75 }
            """);

        GameSettings loaded = GameSettingsStore.Load(path, out bool fromBackup);

        Assert.Equal(0.35, loaded.MasterVolume, 9);
        Assert.True(loaded.Muted);
        Assert.Equal(1.75, loaded.HeatDifficulty, 9);
        Assert.False(loaded.Fullscreen, "un campo que el archivo viejo no tiene estrena su fabrica");
        Assert.False(fromBackup, "un archivo viejo no es un archivo vacio");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));

        // Sin respaldo al lado, el documento vacio sigue degradando a fabrica.
        string lonely = scratch.File("ajustes-sin-respaldo.json");
        System.IO.File.WriteAllText(lonely, "{}");

        GameSettings fabrica = GameSettingsStore.Load(lonely, out bool lonelyBackup);

        Assert.Equal(GameSettings.Default.MasterVolume, fabrica.MasterVolume, 9);
        Assert.False(lonelyBackup, "sin respaldo tampoco hay aviso de respaldo");
    }

    // ----------------------------------------------------------------- teclas

    /// <summary>`teclas.json`: el lector es <see cref="KeyBindingsStore.Load(string, out bool)"/> y su validador es <see cref="KeyBindingsStore.FromJson"/>.</summary>
    [Fact]
    public void TeclasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("teclas.json");
        string backup = path + PlayerFile.BackupSuffix;

        KeyBindingsStore.Save(KeyBindings.Default, path);
        KeyBindingsStore.Save(BindingsWithOne(), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no son teclas");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        KeyBindings loaded = KeyBindingsStore.Load(path, out bool fromBackup);

        Assert.Equal(KeyBindings.DefaultKeyFor(KeyAction.ZoomIn), loaded.KeyFor(KeyAction.ZoomIn));
        Assert.True(fromBackup, "la carga de teclas no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de teclas: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void TeclasConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("teclas.json");
        string backup = path + PlayerFile.BackupSuffix;

        KeyBindingsStore.Save(KeyBindings.Default, path);
        KeyBindingsStore.Save(BindingsWithOne(), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        KeyBindings loaded = KeyBindingsStore.Load(path, out bool fromBackup);

        Assert.Equal("1", loaded.KeyFor(KeyAction.ZoomIn));
        Assert.False(fromBackup, "las teclas vivas validas y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    /// <summary>
    /// Item 725: un `teclas.json` vivo con `{"Version": 1}` no trae la tabla de
    /// teclas. Es un documento vacio, no una lectura: la puerta tiene que abrir
    /// el `.bak` que tiene el remapeo del jugador.
    ///
    /// Antes de esta unidad la deserializacion dejaba el mapa en su valor inicial
    /// de fabrica y `Clamped` lo aceptaba, asi que el respaldo no se abria: el
    /// revisor lo midio como `zoom='Equal' fabrica='Equal' fromBackup=False` con
    /// un `.bak` de `ZoomIn='1'` intacto al lado.
    /// </summary>
    [Fact]
    public void TeclasConArchivoVivoVacioYRespaldoSano_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("teclas.json");
        string backup = path + PlayerFile.BackupSuffix;

        // El respaldo es el que tiene el remapeo; el vivo se reemplaza despues
        // por el documento vacio.
        KeyBindingsStore.Save(BindingsWithOne(), path);
        KeyBindingsStore.Save(KeyBindings.Default, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{\"Version\": 1}");
        byte[] emptyBytes = System.IO.File.ReadAllBytes(path);

        KeyBindings loaded = KeyBindingsStore.Load(path, out bool fromBackup);

        // "1" es el respaldo: la fabrica de ZoomIn es "Equal".
        Assert.Equal("1", loaded.KeyFor(KeyAction.ZoomIn));
        Assert.True(fromBackup, "el documento vacio devolvio fabrica sin abrir el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(emptyBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>
    /// La otra cara del 725: distinguir «vacio» de «viejo». Un `teclas.json` de
    /// cuando el mapa declaraba menos acciones trae `Version` y las filas de
    /// entonces. Es viejo, no vacio: se lee del vivo, no abre el respaldo, y las
    /// acciones que el archivo no nombra vuelven a su tecla de fabrica.
    ///
    /// La segunda mitad fija el contrato tolerante que sigue valiendo: un
    /// documento sin tabla y sin respaldo devuelve fabrica, no lanza.
    /// </summary>
    [Fact]
    public void TeclasDeUnaVersionAnteriorConMenosFilas_NoSeTomanPorVacias()
    {
        using var scratch = new Scratch();
        string path = scratch.File("teclas.json");
        string backup = path + PlayerFile.BackupSuffix;

        // El respaldo lleva ZoomIn "1"; si la puerta lo abriera, ZoomIn no seria
        // la tecla de fabrica "Equal" que deja este archivo viejo.
        KeyBindingsStore.Save(BindingsWithOne(), path);
        KeyBindingsStore.Save(KeyBindings.Default, path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\"}}");

        KeyBindings loaded = KeyBindingsStore.Load(path, out bool fromBackup);

        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal(KeyBindings.DefaultKeyFor(KeyAction.ZoomIn), loaded.KeyFor(KeyAction.ZoomIn));
        Assert.False(fromBackup, "un archivo viejo no es un archivo vacio");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));

        // Sin respaldo al lado, el documento sin tabla sigue degradando a fabrica.
        string lonely = scratch.File("teclas-sin-respaldo.json");
        System.IO.File.WriteAllText(lonely, "{\"Version\": 1}");

        KeyBindings fabrica = KeyBindingsStore.Load(lonely, out bool lonelyBackup);

        Assert.Equal(KeyBindings.DefaultKeyFor(KeyAction.ZoomIn), fabrica.KeyFor(KeyAction.ZoomIn));
        Assert.False(lonelyBackup, "sin respaldo tampoco hay aviso de respaldo");
    }

    // ---------------------------------------------------------------- diseno

    /// <summary>`diseno.json`: el lector es <see cref="VesselDesignStore.LoadFile(string, out bool)"/> y su validador es <see cref="VesselDesignStore.FromJson"/>.</summary>
    [Fact]
    public void DisenoConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("diseno.json");
        string backup = path + PlayerFile.BackupSuffix;

        VesselDesignStore.Save(NamedBoat("Buena"), path);
        VesselDesignStore.Save(NamedBoat("Nueva"), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no es un diseno");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        Vessel loaded = VesselDesignStore.LoadFile(path, out bool fromBackup);

        Assert.Equal("Buena", loaded.Name);
        Assert.True(fromBackup, "la carga del diseno no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo del diseno: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void DisenoConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("diseno.json");
        string backup = path + PlayerFile.BackupSuffix;

        VesselDesignStore.Save(NamedBoat("Buena"), path);
        VesselDesignStore.Save(NamedBoat("Nueva"), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        Vessel loaded = VesselDesignStore.LoadFile(path, out bool fromBackup);

        Assert.Equal("Nueva", loaded.Name);
        Assert.False(fromBackup, "el diseno vivo valido y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // ---------------------------------------------------------------- piezas

    /// <summary>`piezas.json`: el lector es <see cref="PartLibraryLoader.LoadFile(string, out bool)"/> y su validador es <see cref="PartLibraryLoader.FromJson"/>.</summary>
    [Fact]
    public void PiezasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("piezas.json");
        string backup = path + PlayerFile.BackupSuffix;

        PartLibraryLoader.Save(SmallLibrary(), path);
        PartLibraryLoader.Save(new PartLibrary(PartCatalog.All), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no son piezas");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        PartLibrary loaded = PartLibraryLoader.LoadFile(path, out bool fromBackup);

        Assert.Single(loaded.All);
        Assert.True(fromBackup, "la carga de piezas no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de piezas: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void PiezasConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("piezas.json");
        string backup = path + PlayerFile.BackupSuffix;

        PartLibraryLoader.Save(SmallLibrary(), path);
        PartLibraryLoader.Save(new PartLibrary(PartCatalog.All), path);
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        PartLibrary loaded = PartLibraryLoader.LoadFile(path, out bool fromBackup);

        Assert.Equal(PartCatalog.All.Count, loaded.All.Count);
        Assert.False(fromBackup, "las piezas vivas validas y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // --------------------------------------------------------------- carrera

    /// <summary>`carrera.json`: el lector es <see cref="CareerState.LoadFile(string, out bool)"/> y su validador es <see cref="CareerState.FromJson"/>.</summary>
    [Fact]
    public void CarreraConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, CareerWith(100).ToJson());
        PlayerFile.Write(path, CareerWith(200).ToJson());
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no es una carrera");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        CareerState loaded = CareerState.LoadFile(path, out bool fromBackup);

        Assert.Equal(100, loaded.Funds, 6);
        Assert.True(fromBackup, "la carga de carrera no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de carrera: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void CarreraConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, CareerWith(100).ToJson());
        PlayerFile.Write(path, CareerWith(200).ToJson());
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        CareerState loaded = CareerState.LoadFile(path, out bool fromBackup);

        Assert.Equal(200, loaded.Funds, 6);
        Assert.False(fromBackup, "la carrera viva valida y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // -------------------------------------------------------------- desafios

    /// <summary>`desafios.json`: el lector es <see cref="ChallengeProgress.LoadFile(string, out bool)"/> y su validador es <see cref="ChallengeProgress.FromJson"/>.</summary>
    [Fact]
    public void DesafiosConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("desafios.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, new ChallengeProgress().ToJson());
        PlayerFile.Write(path, OneChallengeProgress().ToJson());
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no son desafios");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        ChallengeProgress loaded = ChallengeProgress.LoadFile(path, out bool fromBackup);

        Assert.Empty(loaded.Challenges);
        Assert.True(fromBackup, "la carga de desafios no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de desafios: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void DesafiosConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("desafios.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, new ChallengeProgress().ToJson());
        PlayerFile.Write(path, OneChallengeProgress().ToJson());
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        ChallengeProgress loaded = ChallengeProgress.LoadFile(path, out bool fromBackup);

        Assert.Single(loaded.Challenges);
        Assert.False(fromBackup, "los desafios vivos validos y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // ---------------------------------------------------------------- mejoras

    /// <summary>`mejoras.json`: el lector es <see cref="CareerUpgrades.LoadFile(string, CareerState, out bool)"/> y su validador es <see cref="CareerUpgrades.FromJson"/>.</summary>
    [Fact]
    public void MejorasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("mejoras.json");
        string backup = path + PlayerFile.BackupSuffix;

        CareerState source = CareerRules.NewCareer();
        PlayerFile.Write(path, CareerUpgrades.ToJson(source));
        CareerUpgrades.Record(source, RootUpgrade());
        PlayerFile.Write(path, CareerUpgrades.ToJson(source));
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no son mejoras");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        CareerState career = CareerRules.NewCareer();
        CareerUpgrades.LoadFile(path, career, out bool fromBackup);

        Assert.Empty(CareerUpgrades.Ids(career));
        Assert.True(fromBackup, "la carga de mejoras no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>Control negativo de mejoras: el vivo sano no abre el respaldo.</summary>
    [Fact]
    public void MejorasConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("mejoras.json");
        string backup = path + PlayerFile.BackupSuffix;

        CareerState source = CareerRules.NewCareer();
        PlayerFile.Write(path, CareerUpgrades.ToJson(source));
        CareerUpgrades.Record(source, RootUpgrade());
        PlayerFile.Write(path, CareerUpgrades.ToJson(source));
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        CareerState career = CareerRules.NewCareer();
        CareerUpgrades.LoadFile(path, career, out bool fromBackup);

        Assert.Single(CareerUpgrades.Ids(career));
        Assert.False(fromBackup, "las mejoras vivas validas y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    // --------------------------------------------------------------- helpers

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
