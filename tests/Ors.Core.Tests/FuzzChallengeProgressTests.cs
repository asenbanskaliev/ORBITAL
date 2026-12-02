using System.Diagnostics;
using System.Text.Json;
using Ors.Core.Challenges;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector del progreso de desafíos (ítem 583, R24/R43).
///
/// <see cref="ChallengeProgress.FromJson"/> rechaza con
/// <see cref="ChallengeException"/> un archivo inválido o que contradice el
/// catálogo, y arma el progreso nuevo en lugar de completar el deserializado. El
/// contrato que se ataca es que un progreso aceptado tenga cada desafío del
/// catálogo, los pasos como prefijo exacto, la marca de completo coincidente y
/// ninguna entrada repetida: fuera de orden se regala progreso.
/// </summary>
public class FuzzChallengeProgressTests
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Desafío del catálogo con más pasos, para que el prefijo tenga margen.</summary>
    private static Challenge Sample() => ChallengeCatalog.Ids
        .Select(ChallengeCatalog.Require)
        .OrderByDescending(challenge => challenge.Steps.Count)
        .First();

    private static string ValidProgress()
    {
        Challenge challenge = Sample();

        return JsonSerializer.Serialize(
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
            Options);
    }

    private static string Repetido()
    {
        Challenge challenge = Sample();
        object entry = new
        {
            ChallengeId = challenge.Id,
            CompletedSteps = new[] { challenge.Steps[0].Id },
            Completed = challenge.Steps.Count == 1,
            Failed = false,
        };

        return JsonSerializer.Serialize(
            new
            {
                Version = ChallengeProgress.CurrentVersion,
                Challenges = new[] { entry, entry },
            },
            Options);
    }

    private static (string, string)[] ProgressFamilies(string valid)
    {
        Challenge challenge = Sample();

        var families = new List<(string, string)>
        {
            ("pasos-nulos", FuzzCorpus.ReplaceValue(valid, "CompletedSteps", "null", all: false)),
            ("pasos-texto", FuzzCorpus.ReplaceValue(valid, "CompletedSteps", "\"x\"", all: false)),
            ("paso-inexistente", FuzzCorpus.ReplaceValue(
                valid,
                "CompletedSteps",
                "[\"paso_fantasma\"]",
                all: false)),
            ("paso-vacio", FuzzCorpus.ReplaceValue(valid, "CompletedSteps", "[\"\"]", all: false)),
            ("paso-nulo", FuzzCorpus.ReplaceValue(valid, "CompletedSteps", "[null]", all: false)),
            ("completo-parcial", FuzzCorpus.ReplaceValue(valid, "Completed", "true", all: false)),
            ("cumplido-y-fallido", FuzzCorpus.ReplaceValue(valid, "Failed", "true", all: false)),
            ("id-vacio", FuzzCorpus.ReplaceValue(valid, "ChallengeId", "\"\"", all: false)),
            ("id-inexistente", FuzzCorpus.ReplaceValue(valid, "ChallengeId", "\"desafio_fantasma\"", all: false)),
            ("desafio-repetido", Repetido()),
            ("challenges-nulo", FuzzCorpus.ReplaceValue(valid, "Challenges", "null", all: false)),
            ("challenges-texto", FuzzCorpus.ReplaceValue(valid, "Challenges", "\"x\"", all: false)),
            ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
            ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "2", all: false)),
            ("raiz-lista", "[]"),
        };

        if (challenge.Steps.Count >= 2)
        {
            families.Add(("paso-fuera-de-orden", FuzzCorpus.ReplaceValue(
                valid,
                "CompletedSteps",
                $"[\"{challenge.Steps[1].Id}\"]",
                all: false)));

            string all = string.Join(", ", challenge.Steps.Select(step => $"\"{step.Id}\""));
            families.Add(("pasos-de-mas", FuzzCorpus.ReplaceValue(
                valid,
                "CompletedSteps",
                $"[{all}]",
                all: false)));
        }

        return families.ToArray();
    }

    [Fact]
    public void CampanaDeDesafios_SoloRechazaConChallengeExceptionYDejaElProgresoCoherente()
    {
        string valid = ValidProgress();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            ProgressFamilies(valid));

        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                ChallengeProgress progress = ChallengeProgress.FromJson(one.Text);
                CheckProgress(one.Family, progress, problems);
            }
            catch (ChallengeException)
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

        Assert.True(problems.Count == 0, FuzzCorpus.Report("ChallengeProgress.FromJson", corpus, problems));
    }

    /// <summary>Un progreso válido sigue volviendo con el mismo paso cumplido.</summary>
    [Fact]
    public void UnProgresoValido_SeSigueLeyendoIgualQueAntes()
    {
        Challenge challenge = Sample();
        ChallengeProgress progress = ChallengeProgress.FromJson(ValidProgress());

        Assert.Equal(1, progress.CompletedSteps(challenge.Id));
        Assert.False(progress.IsFailed(challenge.Id));
    }

    private static void CheckProgress(string family, ChallengeProgress progress, List<string> problems)
    {
        if (progress.Challenges is null)
        {
            problems.Add($"{family}: la lista de desafíos quedó nula");
            return;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (ChallengeProgress.Entry entry in progress.Challenges)
        {
            if (!seen.Add(entry.ChallengeId))
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' quedó repetido");
            }

            Challenge? challenge = ChallengeCatalog.Find(entry.ChallengeId);

            if (challenge is null)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' no existe en el catálogo");
                continue;
            }

            if (entry.Completed && entry.Failed)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' quedó cumplido y fallido a la vez");
            }

            if (entry.CompletedSteps is null)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' quedó sin lista de pasos");
                continue;
            }

            if (entry.CompletedSteps.Count > challenge.Steps.Count)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' quedó con " +
                             $"{entry.CompletedSteps.Count} pasos de {challenge.Steps.Count}");
                continue;
            }

            for (int index = 0; index < entry.CompletedSteps.Count; index++)
            {
                if (!string.Equals(entry.CompletedSteps[index], challenge.Steps[index].Id, StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add($"{family}: el desafío '{entry.ChallengeId}' cumple el paso " +
                                 $"'{entry.CompletedSteps[index]}' en la posición {index}");
                    break;
                }
            }

            if (entry.Completed && entry.CompletedSteps.Count != challenge.Steps.Count)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' quedó cumplido con " +
                             $"{entry.CompletedSteps.Count} de {challenge.Steps.Count} pasos");
            }

            if (!entry.Completed && entry.CompletedSteps.Count == challenge.Steps.Count)
            {
                problems.Add($"{family}: el desafío '{entry.ChallengeId}' cumple todos sus pasos " +
                             "y no quedó marcado como cumplido");
            }
        }
    }
}
