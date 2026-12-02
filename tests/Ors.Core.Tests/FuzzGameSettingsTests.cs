using System.Diagnostics;
using Ors.Core.Settings;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector de ajustes (ítem 583, riesgo R43).
///
/// <see cref="GameSettingsStore.FromJson"/> declara que nunca lanza: ante
/// cualquier problema devuelve los valores de fábrica recortados. El contrato
/// que se ataca es ese: ningún texto lo hace lanzar y ninguna combinación deja
/// un valor fuera de rango, no finito o con un enum que esta compilación no
/// conoce. Un infinito en el volumen no rompe el juego, pero uno en el
/// multiplicador de calor sí contamina el vuelo para siempre.
/// </summary>
public class FuzzGameSettingsTests
{
    private static string ValidSettings() => GameSettingsStore.ToJson(GameSettings.Default);

    private static (string, string)[] SettingsFamilies(string valid) => new[]
    {
        ("no-finito-Volumen", FuzzCorpus.ReplaceValue(valid, "MasterVolume", "1e400", all: false)),
        ("no-finito-Calor", FuzzCorpus.ReplaceValue(valid, "HeatDifficulty", "1e400", all: false)),
        ("no-finito-Paracaidas", FuzzCorpus.ReplaceValue(valid, "ParachuteDifficulty", "1e400", all: false)),
        ("infinito-negativo-Volumen", FuzzCorpus.ReplaceValue(valid, "MasterVolume", "-1e400", all: false)),
        ("volumen-fuera-de-rango", FuzzCorpus.ReplaceValue(valid, "MasterVolume", "8", all: false)),
        ("warp-enorme", FuzzCorpus.ReplaceValue(valid, "MaxPhysicsTimewarpIndex", "2147483647", all: false)),
        ("warp-negativo", FuzzCorpus.ReplaceValue(valid, "MaxPhysicsTimewarpIndex", "-2147483648", all: false)),
        ("dificultad-fuera-del-enum", FuzzCorpus.ReplaceValue(valid, "Difficulty", "99", all: false)),
        ("idioma-fuera-del-enum", FuzzCorpus.ReplaceValue(valid, "UiLanguage", "99", all: false)),
        ("tipo-Muted", FuzzCorpus.ReplaceValue(valid, "Muted", "\"si\"", all: false)),
        ("resolucion-nula", FuzzCorpus.ReplaceValue(valid, "Resolution", "null", all: false)),
        ("resolucion-cero", FuzzCorpus.ReplaceValue(valid, "Resolution", "{\"Width\":0,\"Height\":0}", all: false)),
        ("resolucion-gigante", FuzzCorpus.ReplaceValue(
            valid,
            "Resolution",
            "{\"Width\":1e400,\"Height\":2147483647}",
            all: false)),
        ("raiz-lista", "[]"),
        ("raiz-texto", "\"ajustes\""),
        ("clave-desconocida", FuzzCorpus.ReplaceValue(valid, "MasterVolume", "0.5, \"VolumenFuturo\": 1e400", all: false)),
    };

    [Fact]
    public void CampanaDeAjustes_NuncaLanzaYDejaTodoDentroDeRango()
    {
        string valid = ValidSettings();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            SettingsFamilies(valid));

        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                GameSettings settings = GameSettingsStore.FromJson(one.Text);
                CheckSettings(one.Family, settings, problems);
            }
            catch (Exception error)
            {
                // La lectura tolerante no declara ninguna excepción: cualquier
                // excepción es un fallo del contrato.
                problems.Add($"{one.Family}: excepción inesperada {error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        Assert.True(
            watch.Elapsed < FuzzCorpus.CampaignBudget,
            $"la campaña tardó {watch.ElapsedMilliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("GameSettingsStore.FromJson", corpus, problems));
    }

    /// <summary>Un archivo válido sigue volviendo con los mismos valores.</summary>
    [Fact]
    public void UnosAjustesValidos_SeSiguenLeyendoIgualQueAntes()
    {
        var written = new GameSettings
        {
            MasterVolume = 0.35,
            Muted = true,
            MaxPhysicsTimewarpIndex = 1,
            HeatDifficulty = 2.0,
            ParachuteDifficulty = 0.5,
            Difficulty = Ors.Core.Career.Difficulty.Hard,
            Fullscreen = true,
            Resolution = new VideoResolution(1920, 1080),
            UiLanguage = Ors.Core.Text.Language.English,
        };

        GameSettings loaded = GameSettingsStore.FromJson(GameSettingsStore.ToJson(written));

        Assert.Equal(0.35, loaded.MasterVolume, 9);
        Assert.True(loaded.Muted);
        Assert.Equal(1, loaded.MaxPhysicsTimewarpIndex);
        Assert.Equal(2.0, loaded.HeatDifficulty, 9);
        Assert.Equal(0.5, loaded.ParachuteDifficulty, 9);
        Assert.Equal(Ors.Core.Career.Difficulty.Hard, loaded.Difficulty);
        Assert.True(loaded.Fullscreen);
        Assert.Equal(new VideoResolution(1920, 1080), loaded.Resolution);
        Assert.Equal(Ors.Core.Text.Language.English, loaded.UiLanguage);
    }

    private static void CheckSettings(string family, GameSettings settings, List<string> problems)
    {
        if (!double.IsFinite(settings.MasterVolume) || settings.MasterVolume < 0 || settings.MasterVolume > 1)
        {
            problems.Add($"{family}: el volumen quedó en {settings.MasterVolume}");
        }

        if (!double.IsFinite(settings.HeatDifficulty) || settings.HeatDifficulty < 0.25 || settings.HeatDifficulty > 3)
        {
            problems.Add($"{family}: el calor quedó en {settings.HeatDifficulty}");
        }

        if (!double.IsFinite(settings.ParachuteDifficulty) ||
            settings.ParachuteDifficulty < 0.25 ||
            settings.ParachuteDifficulty > 3)
        {
            problems.Add($"{family}: el paracaídas quedó en {settings.ParachuteDifficulty}");
        }

        if (settings.MaxPhysicsTimewarpIndex < 0 || settings.MaxPhysicsTimewarpIndex > 3)
        {
            problems.Add($"{family}: el warp físico quedó en {settings.MaxPhysicsTimewarpIndex}");
        }

        if (!Enum.IsDefined(settings.Difficulty))
        {
            problems.Add($"{family}: la dificultad quedó fuera del enum ({settings.Difficulty})");
        }

        if (!Enum.IsDefined(settings.UiLanguage))
        {
            problems.Add($"{family}: el idioma quedó fuera del enum ({settings.UiLanguage})");
        }

        if (!VideoModes.IsSupported(settings.Resolution))
        {
            problems.Add($"{family}: la resolución quedó en {settings.Resolution}");
        }
    }
}
