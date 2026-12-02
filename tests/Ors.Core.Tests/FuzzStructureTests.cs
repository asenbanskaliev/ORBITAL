using System.Diagnostics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing de la estructura de la nave (ítem 604, riesgo R10).
///
/// El contrato de <see cref="PartStructure.Validate"/> no lanza: toda rejilla
/// termina en un informe válido o en un rechazo con motivo, y cuando el informe
/// es válido el componente conexo del módulo de mando es la nave completa
/// (<see cref="PartStructure.ConnectedTo"/>). El transporte de la rejilla es el
/// plano guardado: un plano es la rejilla escrita, y sus celdas son las que
/// llegan al validador. La marca de pieza desprendida no viaja en el plano, así
/// que esa mitad la cubre la campaña de la partida (C15-4).
///
/// Cada campaña recorre <see cref="FuzzCorpus.CasesPerCampaign"/> casos con la
/// semilla <see cref="FuzzCorpus.Seed"/>: válido, truncado, corrupto, vacío,
/// gigante y con números no finitos. Un rechazo del lector
/// (<see cref="DesignException"/>) cuenta como resultado válido; una excepción de
/// otro tipo, un informe incoherente, un estado no finito o pasarse del tope de
/// tiempo cuentan como fallo.
/// </summary>
public class FuzzStructureTests
{
    private const string Capsule = "capsule_small";
    private const string Tank = "tank_2x4";
    private const string TankSmall = "tank_1x2";
    private const string Engine = "engine_hawk";

    /// <summary>Motor, tanque y cápsula apilados: la rejilla válida de referencia.</summary>
    private static string ValidDesign()
    {
        var vessel = new Vessel("Apilada");
        vessel.AddPart(PartCatalog.Require(Engine), 0, 0);
        vessel.AddPart(PartCatalog.Require(Tank), 0, 2);
        vessel.AddPart(PartCatalog.Require(Capsule), 0, 6);

        return VesselDesignStore.ToJson(vessel);
    }

    /// <summary>Plano con la rejilla que arma <paramref name="build"/>.</summary>
    private static string Design(Action<Vessel> build)
    {
        var vessel = new Vessel("Prueba");
        build(vessel);
        return VesselDesignStore.ToJson(vessel);
    }

    private static PartDefinition Part(string id) => PartCatalog.Require(id);

    /// <summary>
    /// Familias de rejilla: las formas que el validador tiene que distinguir
    /// —apilada, flotante, solapada, sin mando, mando aislado, contacto sólo de
    /// esquina y una retícula— más las celdas y las rotaciones que un archivo
    /// editado a mano puede escribir.
    /// </summary>
    private static (string, string)[] StructureFamilies(string valid) => new[]
    {
        ("apilado", valid),
        ("solo-mando", Design(vessel => vessel.AddPart(Part(Capsule), 0, 0))),
        ("sin-mando", Design(vessel =>
        {
            vessel.AddPart(Part(Tank), 0, 0);
            vessel.AddPart(Part(Engine), 0, 4);
        })),
        ("flotante", Design(vessel =>
        {
            vessel.AddPart(Part(Capsule), 0, 0);
            vessel.AddPart(Part(Tank), 8, 0);
        })),
        ("solapado", Design(vessel =>
        {
            vessel.AddPart(Part(Capsule), 0, 0);
            vessel.AddPart(Part(Tank), 0, 0);
        })),
        ("contacto-de-esquina", Design(vessel =>
        {
            vessel.AddPart(Part(Capsule), 0, 0);
            vessel.AddPart(Part(TankSmall), 2, 2);
        })),
        ("mando-aislado", Design(vessel =>
        {
            vessel.AddPart(Part(Tank), 0, 0);
            vessel.AddPart(Part(Tank), 0, 4);
            vessel.AddPart(Part(Capsule), 8, 8);
        })),
        ("reticula", Design(vessel =>
        {
            for (int y = 0; y < 6; y += 2)
            {
                for (int x = 0; x < 3; x++)
                {
                    vessel.AddPart(Part(TankSmall), x, y);
                }
            }

            vessel.AddPart(Part(Capsule), 1, 6);
        })),
        ("no-finito-GridX", FuzzCorpus.ReplaceValue(valid, "GridX", "1e400")),
        ("no-finito-GridY", FuzzCorpus.ReplaceValue(valid, "GridY", "-1e400")),
        ("celda-enorme", FuzzCorpus.ReplaceValue(valid, "GridX", "1e160")),
        ("celda-fuera-de-cota", FuzzCorpus.ReplaceValue(valid, "GridX", "2147483647")),
        ("rotacion-enorme", FuzzCorpus.ReplaceValue(valid, "Rotation", "2147483647")),
        ("rotacion-negativa", FuzzCorpus.ReplaceValue(valid, "Rotation", "-1")),
        ("id-inexistente", FuzzCorpus.ReplaceValue(valid, "DefinitionId", "\"motor_fantasma\"")),
        ("pieza-nula", FuzzCorpus.ReplaceValue(
            valid, "DefinitionId", "null, \"DefinitionIdIgnorado\": \"engine_hawk\"")),
        ("nombre-nulo", FuzzCorpus.ReplaceValue(valid, "Name", "null", all: false)),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "3", all: false)),
        ("sin-piezas", FuzzCorpus.ReplaceValue(valid, "Parts", "[]")),
        ("tipo-Parts", FuzzCorpus.ReplaceValue(valid, "Parts", "\"x\"")),
        ("nulo-Parts", FuzzCorpus.ReplaceValue(valid, "Parts", "null")),
        ("raiz-es-lista", "[]"),
        ("raiz-es-numero", "42"),
    };

    [Fact]
    public void CampanaDeRejillas_ProduceEstructurasCoherentes()
    {
        string valid = ValidDesign();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            StructureFamilies(valid));

        var problems = new List<string>();
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            Vessel vessel;

            try
            {
                vessel = VesselDesignStore.FromJson(one.Text);
            }
            catch (DesignException)
            {
                // Rechazo controlado del plano: la rejilla no llega al validador.
                continue;
            }
            catch (Exception error)
            {
                problems.Add($"{one.Family}: excepción inesperada al leer el plano " +
                             $"{error.GetType().Name}: {error.Message}");
                continue;
            }

            reached.Add(one.Family);

            try
            {
                CheckStructure(one.Family, vessel, problems);
            }
            catch (Exception error)
            {
                // PartStructure.Validate declara que no lanza: una excepción acá
                // es una excepción inesperada, no un rechazo.
                problems.Add($"{one.Family}: excepción inesperada en PartStructure " +
                             $"{error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        // Guarda contra una campaña vacía: si el transporte dejara de aceptar los
        // planos, las cien entradas serían rechazos y la campaña pasaría sin
        // haber mirado una sola rejilla.
        List<string> faltantes = LayoutFamilies.Where(family => !reached.Contains(family)).ToList();

        Assert.True(
            faltantes.Count == 0,
            "la campaña no llegó al validador con las rejillas: " + string.Join(", ", faltantes));

        Assert.True(
            watch.Elapsed < FuzzCorpus.CampaignBudget,
            $"la campaña tardó {watch.ElapsedMilliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(
            problems.Count == 0,
            FuzzCorpus.Report("PartStructure.Validate", corpus, problems));
    }

    /// <summary>Las rejillas dirigidas que tienen que llegar al validador sí o sí.</summary>
    private static readonly string[] LayoutFamilies =
    {
        "apilado",
        "solo-mando",
        "sin-mando",
        "flotante",
        "solapado",
        "contacto-de-esquina",
        "mando-aislado",
        "reticula",
    };

    /// <summary>
    /// Lo que un informe promete: el veredicto coincide con la lista de motivos,
    /// la marca de mando coincide con las piezas unidas, un informe válido no
    /// lleva solapamientos ni piezas desconectadas, y el componente conexo del
    /// mando es la nave entera. Un informe válido deja además la nave con masa,
    /// inercia y centro de masa finitos: la celda entra en los tres.
    /// </summary>
    private static void CheckStructure(string family, Vessel vessel, List<string> problems)
    {
        StructureReport report = vessel.Validate();
        List<PartInstance> attached = vessel.Parts.Where(part => part.Attached).ToList();

        if (report.IsValid != (report.Errors.Count == 0))
        {
            problems.Add($"{family}: el informe dice válida={report.IsValid} con " +
                         $"{report.Errors.Count} motivo(s)");
        }

        bool hasCommand = attached.Any(part => part.Definition.Category == PartCategory.Command);

        if (report.HasCommandModule != hasCommand)
        {
            problems.Add($"{family}: el informe dice módulo de mando=" +
                         $"{report.HasCommandModule} y hay={hasCommand}");
        }

        if (report.IsValid && report.OverlappingPairs.Count > 0)
        {
            problems.Add($"{family}: el informe se acepta con " +
                         $"{report.OverlappingPairs.Count} par(es) solapado(s)");
        }

        if (report.IsValid && report.DisconnectedPartIds.Count > 0)
        {
            problems.Add($"{family}: el informe se acepta con " +
                         $"{report.DisconnectedPartIds.Count} pieza(s) desconectada(s)");
        }

        if (!report.IsValid)
        {
            // Un rechazo es un resultado válido; los motivos son los del informe.
            return;
        }

        PartInstance? command = attached.FirstOrDefault(
            part => part.Definition.Category == PartCategory.Command);

        if (command is null)
        {
            problems.Add($"{family}: el informe se acepta sin módulo de mando");
            return;
        }

        HashSet<int> component = PartStructure.ConnectedTo(vessel.Parts, command);
        HashSet<int> nave = attached.Select(part => part.Id).ToHashSet();

        if (!component.SetEquals(nave))
        {
            problems.Add($"{family}: el componente conexo del mando tiene " +
                         $"{component.Count} pieza(s) y la nave {nave.Count}");
        }

        if (!double.IsFinite(vessel.TotalMass) || !(vessel.TotalMass > 0))
        {
            problems.Add($"{family}: la nave aceptada quedó con masa {vessel.TotalMass}");
        }

        if (!double.IsFinite(vessel.Inertia) || !(vessel.Inertia > 0))
        {
            problems.Add($"{family}: la nave aceptada quedó con inercia {vessel.Inertia}");
        }

        if (!double.IsFinite(vessel.CenterOfMass.X) || !double.IsFinite(vessel.CenterOfMass.Y))
        {
            problems.Add($"{family}: la nave aceptada quedó con centro de masa " +
                         $"({vessel.CenterOfMass.X}, {vessel.CenterOfMass.Y})");
        }
    }

    /// <summary>
    /// La rejilla apilada sigue validándose igual que antes de la campaña: tres
    /// piezas, módulo de mando, sin desconectadas y sin solapamientos.
    /// </summary>
    [Fact]
    public void UnPlanoApilado_SeSigueValidandoIgualQueAntes()
    {
        Vessel vessel = VesselDesignStore.FromJson(ValidDesign());

        StructureReport report = vessel.Validate();

        Assert.True(report.IsValid, report.ToString());
        Assert.True(report.HasCommandModule);
        Assert.Empty(report.DisconnectedPartIds);
        Assert.Empty(report.OverlappingPairs);
        Assert.Equal(3, vessel.Parts.Count);
    }
}
