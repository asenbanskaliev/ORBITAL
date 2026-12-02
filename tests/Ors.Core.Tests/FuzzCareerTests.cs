using System.Diagnostics;
using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing de los lectores de carrera (ítem 583, riesgo R43).
///
/// Son dos lectores del mismo archivo familiar: <see cref="CareerState.FromJson"/>
/// y <see cref="CareerUpgrades.FromJson"/>. Los dos rechazan un archivo inválido
/// con <see cref="CareerException"/> y los dos declaran que un estado aceptado no
/// deja fondos no finitos, ni negativos, ni identificadores que no existan en el
/// catálogo o en el árbol de mejoras.
/// </summary>
public class FuzzCareerTests
{
    private static string ValidCareer() => CareerRules.NewCareer().ToJson();

    private static string ValidUpgrades() => CareerUpgrades.ToJson(CareerRules.NewCareer());

    private static (string, string)[] CareerFamilies(string valid) => new[]
    {
        ("no-finito-Funds", FuzzCorpus.ReplaceValue(valid, "Funds", "1e400", all: false)),
        ("infinito-negativo-Funds", FuzzCorpus.ReplaceValue(valid, "Funds", "-1e400", all: false)),
        ("fondos-casi-infinitos", FuzzCorpus.ReplaceValue(valid, "Funds", "1e308", all: false)),
        ("fondos-negativos", FuzzCorpus.ReplaceValue(valid, "Funds", "-0.5", all: false)),
        ("misiones-negativas", FuzzCorpus.ReplaceValue(valid, "CompletedMissions", "-1", all: false)),
        ("misiones-enormes", FuzzCorpus.ReplaceValue(valid, "CompletedMissions", "2147483647", all: false)),
        ("desbloqueos-nulos", FuzzCorpus.ReplaceValue(valid, "UnlockedParts", "null", all: false)),
        ("desbloqueos-texto", FuzzCorpus.ReplaceValue(valid, "UnlockedParts", "\"x\"", all: false)),
        ("desbloqueo-inexistente", FuzzCorpus.ReplaceValue(
            valid,
            "UnlockedParts",
            "[\"capsule_small\", \"pieza_fantasma\"]",
            all: false)),
        ("desbloqueo-vacio", FuzzCorpus.ReplaceValue(
            valid,
            "UnlockedParts",
            "[\"capsule_small\", \"\"]",
            all: false)),
        ("desbloqueo-nulo", FuzzCorpus.ReplaceValue(
            valid,
            "UnlockedParts",
            "[\"capsule_small\", null]",
            all: false)),
        ("desbloqueo-repetido", FuzzCorpus.ReplaceValue(
            valid,
            "UnlockedParts",
            "[\"tank_1x2\", \"TANK_1X2\"]",
            all: false)),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "2", all: false)),
        ("raiz-lista", "[]"),
    };

    private static (string, string)[] UpgradeFamilies(string valid) => new[]
    {
        ("mejoras-nulas", FuzzCorpus.ReplaceValue(valid, "PurchasedUpgrades", "null", all: false)),
        ("mejoras-texto", FuzzCorpus.ReplaceValue(valid, "PurchasedUpgrades", "\"x\"", all: false)),
        ("mejora-inexistente", FuzzCorpus.ReplaceValue(valid, "PurchasedUpgrades", "[\"mejora_fantasma\"]", all: false)),
        ("mejora-vacia", FuzzCorpus.ReplaceValue(valid, "PurchasedUpgrades", "[\"\"]", all: false)),
        ("mejora-nula", FuzzCorpus.ReplaceValue(valid, "PurchasedUpgrades", "[null]", all: false)),
        ("mejora-repetida", FuzzCorpus.ReplaceValue(
            valid,
            "PurchasedUpgrades",
            "[\"upgrade_rcs\", \"UPGRADE_RCS\"]",
            all: false)),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("raiz-lista", "[]"),
    };

    [Fact]
    public void CampanaDeCarrera_SoloRechazaConCareerExceptionYDejaElEstadoValido()
    {
        string valid = ValidCareer();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            CareerFamilies(valid));

        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                CareerState career = CareerState.FromJson(one.Text);
                CheckCareer(one.Family, career, problems);
            }
            catch (CareerException)
            {
                // Error de validación controlado: es un resultado válido.
            }
            catch (Exception error)
            {
                problems.Add($"{one.Family}: excepción inesperada {error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        Assert.True(
            watch.Elapsed < FuzzCorpus.CampaignBudget,
            $"la campaña tardó {watch.ElapsedMilliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("CareerState.FromJson", corpus, problems));
    }

    [Fact]
    public void CampanaDeMejoras_SoloRechazaConCareerExceptionYDejaElArbolValido()
    {
        string valid = ValidUpgrades();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            UpgradeFamilies(valid));

        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            // El progreso se asocia a un estado de carrera: cada caso estrena uno
            // para que el archivo anterior no contamine al siguiente.
            CareerState career = CareerRules.NewCareer();

            try
            {
                CareerUpgrades.FromJson(one.Text, career);
                CheckUpgrades(one.Family, career, problems);
            }
            catch (CareerException)
            {
                // Error de validación controlado: es un resultado válido.
            }
            catch (Exception error)
            {
                problems.Add($"{one.Family}: excepción inesperada {error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        Assert.True(
            watch.Elapsed < FuzzCorpus.CampaignBudget,
            $"la campaña tardó {watch.ElapsedMilliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("CareerUpgrades.FromJson", corpus, problems));
    }

    /// <summary>Una carrera nueva sigue guardándose y leyéndose con los mismos cinco desbloqueos.</summary>
    [Fact]
    public void UnaCarreraNueva_SeSigueLeyendoIgualQueAntes()
    {
        CareerState career = CareerState.FromJson(ValidCareer());

        Assert.Equal(CareerRules.StartingFunds, career.Funds, 9);
        Assert.Equal(0, career.CompletedMissions);
        Assert.True(CareerRules.IsUnlocked(career, "capsule_small"));
        Assert.False(CareerRules.IsUnlocked(career, "engine_hawk"));
    }

    private static void CheckCareer(string family, CareerState career, List<string> problems)
    {
        if (!double.IsFinite(career.Funds) || career.Funds < 0)
        {
            problems.Add($"{family}: los fondos quedaron en {career.Funds}");
        }

        if (career.CompletedMissions < 0)
        {
            problems.Add($"{family}: las misiones completadas quedaron en {career.CompletedMissions}");
        }

        if (career.UnlockedParts is null)
        {
            problems.Add($"{family}: la lista de desbloqueos quedó nula");
            return;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string? id in career.UnlockedParts)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                problems.Add($"{family}: un desbloqueo quedó sin identificador");
                continue;
            }

            if (PartCatalog.Find(id) is null)
            {
                problems.Add($"{family}: el desbloqueo '{id}' no existe en el catálogo");
            }

            if (!seen.Add(id))
            {
                problems.Add($"{family}: el desbloqueo '{id}' quedó repetido");
            }
        }
    }

    private static void CheckUpgrades(string family, CareerState career, List<string> problems)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string id in CareerUpgrades.Ids(career))
        {
            if (UpgradeTree.Find(id) is null)
            {
                problems.Add($"{family}: la mejora '{id}' no existe en el árbol");
            }

            if (!seen.Add(id))
            {
                problems.Add($"{family}: la mejora '{id}' quedó repetida");
            }
        }
    }
}
