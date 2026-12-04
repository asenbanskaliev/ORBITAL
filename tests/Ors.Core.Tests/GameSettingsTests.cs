using Ors.Core.Career;
using Ors.Core.Settings;
using Ors.Core.Text;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica las preferencias: que se guarden, que se recorten a rango y que un
/// archivo roto no impida jugar.
/// </summary>
public class GameSettingsTests
{
    [Fact]
    public void LosValoresDeFabrica_SonLosEscritos()
    {
        var settings = GameSettings.Default;

        // Los literales van escritos a mano a propósito: comparar contra
        // GameSettings.Default es comparar el valor consigo mismo, y un rango
        // deja pasar un valor plausible pero equivocado (3 -> 2 seguía verde).
        // Cada campo con default propio tiene su valor exacto acá, así que
        // mover cualquier default, en cualquier dirección, rompe la prueba.
        Assert.Equal(0.8, settings.MasterVolume, 9);
        Assert.False(settings.Muted);
        Assert.False(settings.AtlasDialUsed);
        Assert.Equal(3, settings.MaxPhysicsTimewarpIndex);
        Assert.Equal(1.0, settings.HeatDifficulty, 9);
        Assert.Equal(Difficulty.Normal, settings.Difficulty);
    }

    [Fact]
    public void GuardarYCargar_ConservaTodo()
    {
        var original = new GameSettings
        {
            MasterVolume = 0.35,
            Muted = true,
            MaxPhysicsTimewarpIndex = 1,
            HeatDifficulty = 1.75,
        };

        var loaded = GameSettingsStore.FromJson(GameSettingsStore.ToJson(original));

        Assert.Equal(original.MasterVolume, loaded.MasterVolume, 9);
        Assert.Equal(original.Muted, loaded.Muted);
        Assert.Equal(original.MaxPhysicsTimewarpIndex, loaded.MaxPhysicsTimewarpIndex);
        Assert.Equal(original.HeatDifficulty, loaded.HeatDifficulty, 9);
    }

    [Fact]
    public void LaAyudaDelDialAtlas_AdmiteArchivosAnterioresYPersisteAlUsarlo()
    {
        var old = GameSettingsStore.FromJson("""{"MasterVolume":0.5}""");
        Assert.False(old.AtlasDialUsed);
        Assert.Equal(0.5, old.MasterVolume, 9);

        string path = Path.Combine(Path.GetTempPath(), $"ors-atlas-{Guid.NewGuid():N}.json");
        try
        {
            old.AtlasDialUsed = true;
            GameSettingsStore.Save(old, path);
            var reopened = GameSettingsStore.Load(path);
            Assert.True(reopened.AtlasDialUsed);
            Assert.Equal(0.5, reopened.MasterVolume, 9);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }

    }

    [Fact]
    public void Clamped_ConservaLaDificultadElegida()
    {
        var settings = new GameSettings { Difficulty = Difficulty.Realistic }.Clamped();

        Assert.Equal(Difficulty.Realistic, settings.Difficulty);
    }

    [Fact]
    public void Clamped_ConValorFueraDelEnum_CaeEnNormal()
    {
        // Un ajustes.json editado a mano puede traer un numero sin preset: el
        // recorte tiene que dejarlo en Normal en vez de llegar a DifficultyPresets.For.
        var settings = new GameSettings { Difficulty = (Difficulty)99 }.Clamped();

        Assert.Equal(Difficulty.Normal, settings.Difficulty);
    }

    [Fact]
    public void LosValoresFueraDeRango_SeRecortan()
    {
        var loca = new GameSettings
        {
            MasterVolume = 4.0,
            MaxPhysicsTimewarpIndex = 99,
            HeatDifficulty = -5.0,
        };

        var settings = loca.Clamped();

        Assert.Equal(1.0, settings.MasterVolume, 9);
        Assert.Equal(3, settings.MaxPhysicsTimewarpIndex);
        Assert.Equal(0.25, settings.HeatDifficulty, 9);
    }

    [Fact]
    public void UnArchivoRoto_DevuelveLosValoresDeFabrica()
    {
        var settings = GameSettingsStore.FromJson("{ esto no es json");

        Assert.Equal(GameSettings.Default.MasterVolume, settings.MasterVolume, 9);
        Assert.Equal(GameSettings.Default.MaxPhysicsTimewarpIndex, settings.MaxPhysicsTimewarpIndex);
    }

    [Fact]
    public void UnArchivoVacio_DevuelveLosValoresDeFabrica()
    {
        Assert.Equal(GameSettings.Default.MasterVolume, GameSettingsStore.FromJson(string.Empty).MasterVolume, 9);
        Assert.Equal(GameSettings.Default.MasterVolume, GameSettingsStore.FromJson("   ").MasterVolume, 9);
    }

    [Fact]
    public void UnArchivoInexistente_DevuelveLosValoresDeFabrica()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-no-existe-{Guid.NewGuid():N}.json");

        var settings = GameSettingsStore.Load(path);

        Assert.Equal(GameSettings.Default.MasterVolume, settings.MasterVolume, 9);
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-ajustes-{Guid.NewGuid():N}.json");

        try
        {
            var original = new GameSettings { MasterVolume = 0.2, HeatDifficulty = 2.5 };
            GameSettingsStore.Save(original, path);

            var loaded = GameSettingsStore.Load(path);

            Assert.Equal(0.2, loaded.MasterVolume, 9);
            Assert.Equal(2.5, loaded.HeatDifficulty, 9);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// El archivo de preferencias guarda exactamente los ajustes editables y el
    /// indicador persistente de uso del dial Atlas; ningún valor derivado (item 486).
    ///
    /// Antes cada archivo de dificultad vigilaba su propia lectura derivada con
    /// un `DoesNotContain`. Esas lecturas se retiraron y la regla que queda es la
    /// del formato: `ajustes.json` es dato del jugador y su forma cambia con
    /// cuidado. Esta lista es la unica que la fija, asi que un campo de mas
    /// -derivado o no- tiene que decidirse aca.
    /// </summary>
    [Fact]
    public void ElArchivoDeAjustes_GuardaSoloLosCamposGuardables()
    {
        string json = GameSettingsStore.ToJson(new GameSettings { Difficulty = Difficulty.Hard });

        using var document = System.Text.Json.JsonDocument.Parse(json);
        string[] names = document.RootElement.EnumerateObject()
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[]
            {
                "AtlasDialUsed",
                "Difficulty",
                "Fullscreen",
                "HeatDifficulty",
                "MasterVolume",
                "MaxPhysicsTimewarpIndex",
                "Muted",
                "ParachuteDifficulty",
                "Resolution",
                "UiLanguage",
            },
            names);
    }

    [Fact]
    public void AlGuardar_TambienSeRecorta()
    {
        string json = GameSettingsStore.ToJson(new GameSettings { MasterVolume = 9.0 });

        Assert.Contains("\"MasterVolume\": 1", json);
    }

    /// <summary>
    /// El idioma elegido tiene que sobrevivir a cerrar el juego: se guarda en el
    /// archivo de preferencias y se relee del archivo, no de la instancia que lo
    /// escribio. Se elige ingles y no el valor de fabrica para que una
    /// preferencia que no se escribiera se lea como espanol y la prueba lo diga.
    /// </summary>
    [Fact]
    public void ElIdiomaElegido_SeGuardaYSeReleeDelArchivo()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-idioma-{Guid.NewGuid():N}.json");

        try
        {
            GameSettingsStore.Save(new GameSettings { UiLanguage = Language.English }, path);

            var loaded = GameSettingsStore.Load(path);

            Assert.Contains("\"UiLanguage\"", File.ReadAllText(path));
            Assert.Equal(Language.English, loaded.UiLanguage);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Un `ajustes.json` editado a mano no puede dejar la interfaz sin idioma:
    /// un numero fuera del enum se recorta, y un texto que no es un idioma deja
    /// el archivo entero en los valores de fabrica. Se exige tambien que el
    /// resto de las preferencias caiga en fabrica en el segundo caso: el texto
    /// desconocido rompe la lectura completa, y eso es lo que se acepta.
    /// </summary>
    [Fact]
    public void UnIdiomaDesconocidoEnElArchivo_CaeEnEspanol()
    {
        var fueraDeRango = GameSettingsStore.FromJson("{\"UiLanguage\": 99}");

        Assert.Equal(Language.Spanish, fueraDeRango.UiLanguage);

        var textoDesconocido = GameSettingsStore.FromJson("{\"UiLanguage\": \"Klingon\", \"MasterVolume\": 0.2}");

        Assert.Equal(Language.Spanish, textoDesconocido.UiLanguage);
        Assert.Equal(GameSettings.Default.MasterVolume, textoDesconocido.MasterVolume, 9);
    }

    [Fact]
    public void ElIdiomaDeFabrica_EsEspanol()
    {
        Assert.Equal(Language.Spanish, GameSettings.Default.UiLanguage);
    }

    [Fact]
    public void UnArchivoSinPermisoDeLectura_DevuelveLosValoresDeFabrica()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string path = Path.Combine(Path.GetTempPath(), $"ors-perm-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, GameSettingsStore.ToJson(new GameSettings { MasterVolume = 0.25 }));

        var info = new FileInfo(path);
        var identity = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
        var denyRule = new System.Security.AccessControl.FileSystemAccessRule(
            identity,
            System.Security.AccessControl.FileSystemRights.ReadData,
            System.Security.AccessControl.AccessControlType.Deny);

        try
        {
            var security = info.GetAccessControl();
            security.AddAccessRule(denyRule);
            info.SetAccessControl(security);

            var loaded = GameSettingsStore.Load(path, out bool fromBackup);

            Assert.False(fromBackup);
            Assert.Equal(GameSettings.Default.MasterVolume, loaded.MasterVolume, 9);
            Assert.Equal(GameSettings.Default.UiLanguage, loaded.UiLanguage);
        }
        finally
        {
            try
            {
                var security = info.GetAccessControl();
                security.RemoveAccessRule(denyRule);
                info.SetAccessControl(security);
            }
            catch
            {
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
