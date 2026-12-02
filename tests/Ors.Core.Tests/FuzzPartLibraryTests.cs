using System.Diagnostics;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector del catálogo de piezas (ítem 583).
///
/// El contrato de <see cref="PartLibraryLoader.FromJson"/> es que un archivo
/// inválido se rechaza con <see cref="PartLibraryException"/> y que una pieza
/// aceptada tiene todos sus números finitos y sus capacidades no negativas: una
/// pieza con un valor no finito contamina el vuelo en silencio.
/// </summary>
public class FuzzPartLibraryTests
{
    /// <summary>Biblioteca válida de dos piezas, armada con el escritor real.</summary>
    private static string ValidLibrary()
    {
        var file = new PartLibraryFile
        {
            Version = PartLibraryLoader.CurrentVersion,
            Name = "Prueba",
            Parts =
            {
                new PartFile
                {
                    Id = "motor_prueba",
                    DisplayName = "Motor de prueba",
                    Category = PartCategory.Engine,
                    Width = 2,
                    Height = 2,
                    DryMass = 1.5,
                    Thrust = 40,
                    Isp = 300,
                    GimbalRange = 0.0698,
                    HeatTolerance = 1200,
                },
                new PartFile
                {
                    Id = "tanque_prueba",
                    DisplayName = "Tanque de prueba",
                    Category = PartCategory.FuelTank,
                    Width = 2,
                    Height = 4,
                    DryMass = 0.4,
                    FuelCapacity = 12,
                },
            },
        };

        return PartLibraryLoader.ToJson(file);
    }

    private static (string, string)[] LibraryFamilies(string valid) => new[]
    {
        ("no-finito-Width", FuzzCorpus.ReplaceValue(valid, "Width", "1e400")),
        ("no-finito-Height", FuzzCorpus.ReplaceValue(valid, "Height", "-1e400")),
        ("no-finito-DryMass", FuzzCorpus.ReplaceValue(valid, "DryMass", "1e400")),
        ("no-finito-FuelCapacity", FuzzCorpus.ReplaceValue(valid, "FuelCapacity", "1e400")),
        ("no-finito-Thrust", FuzzCorpus.ReplaceValue(valid, "Thrust", "1e999999")),
        ("no-finito-Isp", FuzzCorpus.ReplaceValue(valid, "Isp", "1e400")),
        ("no-finito-ParachuteArea", FuzzCorpus.ReplaceValue(valid, "ParachuteArea", "1e400")),
        ("no-finito-BurnSeconds", FuzzCorpus.ReplaceValue(valid, "BurnSeconds", "1e400")),
        ("creados-negativos", FuzzCorpus.ReplaceValue(valid, "CrewCapacity", "-1")),
        ("creados-enormes", FuzzCorpus.ReplaceValue(valid, "CrewCapacity", "2147483647")),
        ("ancho-cero", FuzzCorpus.ReplaceValue(valid, "Width", "0")),
        ("alto-negativo", FuzzCorpus.ReplaceValue(valid, "Height", "-3")),
        ("masa-negativa", FuzzCorpus.ReplaceValue(valid, "DryMass", "-0.5")),
        ("sin-isp-con-empuje", FuzzCorpus.ReplaceValue(valid, "Isp", "0")),
        ("booster-sin-duracion", FuzzCorpus.ReplaceValue(
            FuzzCorpus.ReplaceValue(valid, "SolidFuel", "true"),
            "BurnSeconds",
            "0")),
        ("categoria-desconocida", FuzzCorpus.ReplaceValue(valid, "Category", "\"Cohete\"")),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "9", all: false)),
        ("sin-piezas", FuzzCorpus.ReplaceValue(valid, "Parts", "[]", all: false)),
        ("piezas-no-es-lista", FuzzCorpus.ReplaceValue(valid, "Parts", "\"x\"", all: false)),
        ("id-repetido", FuzzCorpus.ReplaceValue(valid, "Id", "\"motor_prueba\"")),
        ("id-vacio", FuzzCorpus.ReplaceValue(valid, "Id", "\"\"")),
    };

    [Fact]
    public void CampanaDeCatalogos_SoloRechazaConPartLibraryException()
    {
        string valid = ValidLibrary();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            LibraryFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, inspect: null);

        Assert.True(
            milliseconds < FuzzCorpus.CampaignBudget.TotalMilliseconds,
            $"la campaña tardó {milliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("PartLibraryLoader.FromJson", corpus, problems));
    }

    /// <summary>
    /// Segunda mitad del contrato (C15-7): cada catálogo que el lector acepta en
    /// los mismos 100 casos deja todos sus números finitos y sus magnitudes con
    /// sentido.
    /// </summary>
    [Fact]
    public void CampanaDeCatalogos_DejaCifrasValidas()
    {
        string valid = ValidLibrary();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            LibraryFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, CheckLibrary);

        Assert.True(
            milliseconds < FuzzCorpus.CampaignBudget.TotalMilliseconds,
            $"la campaña tardó {milliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("PartLibraryLoader.FromJson", corpus, problems));
    }

    private static (List<string> Problems, long Milliseconds) Run(
        IEnumerable<FuzzCorpus.Case> corpus,
        Action<string, PartLibrary, List<string>>? inspect)
    {
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                PartLibrary library = PartLibraryLoader.FromJson(one.Text);
                inspect?.Invoke(one.Family, library, problems);
            }
            catch (PartLibraryException)
            {
                // Error de validación controlado: es un resultado válido.
            }
            catch (Exception error)
            {
                problems.Add($"{one.Family}: excepción inesperada {error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        return (problems, watch.ElapsedMilliseconds);
    }

    /// <summary>
    /// C15-7 (R43, catálogo): el lector comprueba la finitud de todos los campos
    /// numéricos y el signo de todas las magnitudes, no solo el de la masa y el
    /// combustible. Una capacidad de tripulación negativa describe un cupo
    /// imposible; la misma regla alcanza a la tolerancia térmica, al rango de
    /// vectorización, al impulso de separación, al área del paracaídas, a la
    /// duración de combustión y a las tres cifras de energía.
    /// </summary>
    [Fact]
    public void UnaTripulacionNegativa_SeRechaza()
    {
        const string Text = """
                            {
                              "Version": 1,
                              "Name": "Prueba",
                              "Parts": [
                                { "Id": "capsula_prueba", "Category": "Command", "CrewCapacity": -1 }
                              ]
                            }
                            """;

        Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson(Text));
    }

    /// <summary>El catálogo del juego se sigue leyendo y reescribiendo igual.</summary>
    [Fact]
    public void ElCatalogoDeFabrica_SeSigueLeyendoIgualQueAntes()
    {
        string json = PartLibraryLoader.ToJson(PartCatalog.Default);
        PartLibrary library = PartLibraryLoader.FromJson(json);

        Assert.Equal(PartCatalog.All.Count, library.All.Count);

        foreach (PartDefinition part in library.All)
        {
            Assert.True(double.IsFinite(part.DryMass), $"la pieza '{part.Id}' perdió su masa seca");
            Assert.True(part.Width > 0 && part.Height > 0, $"la pieza '{part.Id}' perdió sus dimensiones");
        }
    }

    private static void CheckLibrary(string family, PartLibrary library, List<string> problems)
    {
        foreach (PartDefinition part in library.All)
        {
            foreach ((string field, double value) in Numbers(part))
            {
                if (!double.IsFinite(value))
                {
                    problems.Add($"{family}: la pieza '{part.Id}' quedó con {field} no finito ({value})");
                }
            }

            if (!(part.Width > 0) || !(part.Height > 0))
            {
                problems.Add($"{family}: la pieza '{part.Id}' quedó con dimensiones {part.Width}x{part.Height}");
            }

            if (part.DryMass < 0 || part.FuelCapacity < 0 || part.CrewCapacity < 0)
            {
                problems.Add($"{family}: la pieza '{part.Id}' quedó con masa {part.DryMass}, " +
                             $"combustible {part.FuelCapacity} o tripulación {part.CrewCapacity}");
            }
        }
    }

    private static IEnumerable<(string Field, double Value)> Numbers(PartDefinition part)
    {
        yield return ("el ancho", part.Width);
        yield return ("el alto", part.Height);
        yield return ("la masa seca", part.DryMass);
        yield return ("la capacidad de combustible", part.FuelCapacity);
        yield return ("el empuje", part.Thrust);
        yield return ("el ISP", part.Isp);
        yield return ("el rango de vectorización", part.GimbalRange);
        yield return ("la tolerancia térmica", part.HeatTolerance);
        yield return ("el impulso de separación", part.SeparationImpulse);
        yield return ("la tolerancia de impacto", part.CrashTolerance);
        yield return ("el almacenamiento de energía", part.PowerStorage);
        yield return ("la generación de energía", part.PowerGeneration);
        yield return ("el consumo de energía", part.PowerConsumption);
        yield return ("el área de paracaídas", part.ParachuteArea);
        yield return ("la duración de combustión", part.BurnSeconds);
    }
}
