using System.Diagnostics;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector de diseños guardados (ítem 583).
///
/// El contrato de <see cref="VesselDesignStore.FromJson"/> es rechazar un plano
/// inválido con <see cref="DesignException"/> y, cuando lo acepta, devolver una
/// nave con masa e inercia finitas y con cada pieza en una celda usable. Un
/// plano aceptado con una celda infinita deja el centro de masa en NaN y la nave
/// no se puede volar; una celda finita cuyo cuadrado desborda deja la inercia en
/// infinito y la nave pierde la autoridad de giro (ítem 597).
/// </summary>
public class FuzzVesselDesignTests
{
    /// <summary>
    /// Plano válido escalado por Realista: es el caso que además lleva las cifras
    /// propias por pieza, que es donde el archivo guarda números opcionales.
    /// </summary>
    private static string ValidDesign()
    {
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        var vessel = new Vessel("Escalada");
        vessel.AddPart(preset.Apply(PartCatalog.Require("engine_hawk")), 0, 0);
        vessel.AddPart(preset.Apply(PartCatalog.Require("tank_2x4")), 0, 2);
        vessel.AddPart(preset.Apply(PartCatalog.Require("capsule_small")), 0, 6);

        return VesselDesignStore.ToJson(vessel);
    }

    private static (string, string)[] DesignFamilies(string valid) => new[]
    {
        ("no-finito-GridX", FuzzCorpus.ReplaceValue(valid, "GridX", "1e400")),
        ("no-finito-GridY", FuzzCorpus.ReplaceValue(valid, "GridY", "-1e400")),
        // Celda finita cuyo cuadrado desborda: la finitud sola no la detiene
        // (H2 de C18, ítem 597). Se reemplaza una sola coordenada para que las
        // piezas queden a una distancia enorme y el término de ejes paralelos
        // desborde la inercia.
        ("celda-finita-enorme", FuzzCorpus.ReplaceValue(valid, "GridX", "1e160", all: false)),
        ("no-finito-Isp", FuzzCorpus.ReplaceValue(valid, "Isp", "1e400")),
        ("no-finito-DryMass", FuzzCorpus.ReplaceValue(valid, "DryMass", "1e400")),
        ("isp-negativo", FuzzCorpus.ReplaceValue(valid, "Isp", "-5")),
        ("masa-seca-negativa", FuzzCorpus.ReplaceValue(valid, "DryMass", "-1")),
        ("rotacion-enorme", FuzzCorpus.ReplaceValue(valid, "Rotation", "2147483647")),
        ("rotacion-negativa", FuzzCorpus.ReplaceValue(valid, "Rotation", "-2147483647")),
        ("color-invalido", FuzzCorpus.ReplaceValue(valid, "GridX", "0, \"CustomColor\": \"rojo\"")),
        ("color-a-medias", FuzzCorpus.ReplaceValue(valid, "GridX", "0, \"CustomColor\": \"#GGGGGG\"")),
        ("tipo-Parts", FuzzCorpus.ReplaceValue(valid, "Parts", "\"x\"", all: false)),
        ("nulo-Parts", FuzzCorpus.ReplaceValue(valid, "Parts", "null", all: false)),
        ("sin-piezas", FuzzCorpus.ReplaceValue(valid, "Parts", "[]", all: false)),
        ("id-vacio", FuzzCorpus.ReplaceValue(valid, "DefinitionId", "\"\"")),
        ("id-inexistente", FuzzCorpus.ReplaceValue(valid, "DefinitionId", "\"motor_fantasma\"")),
        ("pieza-nula", FuzzCorpus.ReplaceValue(
            valid,
            "DefinitionId",
            "null, \"DefinitionIdIgnorado\": \"engine_hawk\"")),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "3", all: false)),
        ("nombre-nulo", FuzzCorpus.ReplaceValue(valid, "Name", "null", all: false)),
        ("raiz-es-lista", "[]"),
        ("raiz-es-numero", "42"),
    };

    [Fact]
    public void CampanaDeDisenos_SoloRechazaConDesignException()
    {
        string valid = ValidDesign();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            DesignFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, inspect: null);

        Assert.True(
            milliseconds < FuzzCorpus.CampaignBudget.TotalMilliseconds,
            $"la campaña tardó {milliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("VesselDesignStore.FromJson", corpus, problems));
    }

    /// <summary>
    /// Segunda mitad del contrato (C15-6): cada plano que el lector acepta en
    /// los mismos 100 casos deja masa, inercia, centro de masa y celdas finitas.
    /// </summary>
    [Fact]
    public void CampanaDeDisenos_DejaLaNaveFinita()
    {
        string valid = ValidDesign();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            DesignFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, CheckVessel);

        Assert.True(
            milliseconds < FuzzCorpus.CampaignBudget.TotalMilliseconds,
            $"la campaña tardó {milliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("VesselDesignStore.FromJson", corpus, problems));
    }

    private static (List<string> Problems, long Milliseconds) Run(
        IEnumerable<FuzzCorpus.Case> corpus,
        Action<string, Vessel, List<string>>? inspect)
    {
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                Vessel vessel = VesselDesignStore.FromJson(one.Text);
                inspect?.Invoke(one.Family, vessel, problems);
            }
            catch (DesignException)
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
    /// C15-6 (R43, diseños): el lector rechaza una celda no finita, que dejaba la
    /// nave con el centro de masa y la inercia en NaN. Es el mismo hueco que
    /// C15-2 en la partida: la celda no se validaba en la puerta y
    /// <c>RecalculateMassProperties</c> promedia posiciones sin mirar si son
    /// finitas.
    /// </summary>
    [Fact]
    public void UnaCeldaNoFinita_SeRechaza()
    {
        const string Text = """
                            {
                              "Version": 2,
                              "Name": "Prueba",
                              "Parts": [
                                { "DefinitionId": "capsule_small", "GridX": 1e400, "GridY": 0, "Rotation": 0 }
                              ]
                            }
                            """;

        Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(Text));
    }

    /// <summary>
    /// H2 de la validación C18 (ítem 597) en el plano: la celda finita de
    /// <c>1e160</c> pasa la comprobación de finitud y desborda al elevarse al
    /// cuadrado, y la nave queda con la inercia en infinito. El plano se rechaza
    /// con la excepción del lector.
    /// </summary>
    [Fact]
    public void UnaCeldaFinitaEnorme_SeRechaza()
    {
        string text = FuzzCorpus.ReplaceValue(ValidDesign(), "GridX", "1e160", all: false);

        Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(text));
    }

    /// <summary>
    /// Ítem 603 (P1 de C18-bis §6.1) en el plano: la cota del 597 acota el
    /// producto de una pieza y el plano se arma sumando esos productos. Dos
    /// piezas de masa seca <c>1e8</c> en celdas opuestas de <c>1e150</c> pasan la
    /// puerta por separado y la suma deja la inercia en infinito. El plano se
    /// rechaza con la excepción del lector y con el motivo de la suma.
    /// </summary>
    [Fact]
    public void UnaInerciaSumadaQueDesborda_SeRechaza()
    {
        const string Text = """
                            {
                              "Version": 2,
                              "Name": "Prueba",
                              "Parts": [
                                { "DefinitionId": "capsule_small", "GridX": -1e150, "GridY": 0, "Rotation": 0, "DryMass": 1e8 },
                                { "DefinitionId": "capsule_small", "GridX": 1e150, "GridY": 0, "Rotation": 0, "DryMass": 1e8 }
                              ]
                            }
                            """;

        DesignException error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(Text));

        Assert.Contains("inercia", error.Message);
        Assert.Contains("la suma", error.Message);
        Assert.DoesNotContain("pieza", error.Message);
    }

    /// <summary>
    /// Piso de la cota de la celda: un plano con las piezas separadas por cien
    /// celdas se sigue leyendo con la inercia finita. La regla del ítem 597 no
    /// puede romper piezas reales.
    /// </summary>
    [Fact]
    public void UnPlanoConPiezasSeparadas_SeSigueLeyendo()
    {
        var vessel = new Vessel("Separada");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 100);

        Vessel loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(vessel));

        Assert.Equal(2, loaded.Parts.Count);
        Assert.True(double.IsFinite(loaded.Inertia), $"inercia={loaded.Inertia}");
        Assert.True(loaded.Inertia > 0.0);
    }

    /// <summary>Un plano válido sigue volviendo con la misma masa y las mismas piezas.</summary>
    [Fact]
    public void UnPlanoValido_SeSigueLeyendoIgualQueAntes()
    {
        Vessel original = VesselDesignStore.FromJson(ValidDesign());
        Vessel reloaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        Assert.Equal(original.Parts.Count, reloaded.Parts.Count);
        Assert.Equal(original.TotalMass, reloaded.TotalMass, 9);
        Assert.Equal(
            original.Parts.Select(p => p.Definition.Id),
            reloaded.Parts.Select(p => p.Definition.Id));
    }

    private static void CheckVessel(string family, Vessel vessel, List<string> problems)
    {
        if (!double.IsFinite(vessel.TotalMass) || !(vessel.TotalMass > 0))
        {
            problems.Add($"{family}: la nave quedó con masa {vessel.TotalMass}");
        }

        if (!double.IsFinite(vessel.Inertia))
        {
            problems.Add($"{family}: la nave quedó con inercia {vessel.Inertia}");
        }

        if (!double.IsFinite(vessel.CenterOfMass.X) || !double.IsFinite(vessel.CenterOfMass.Y))
        {
            problems.Add($"{family}: la nave quedó con centro de masa " +
                         $"({vessel.CenterOfMass.X}, {vessel.CenterOfMass.Y})");
        }

        foreach (PartInstance part in vessel.Parts)
        {
            if (!double.IsFinite(part.GridX) || !double.IsFinite(part.GridY))
            {
                problems.Add($"{family}: la pieza '{part.Definition.Id}' quedó en la celda " +
                             $"({part.GridX}, {part.GridY})");
            }
        }
    }
}
