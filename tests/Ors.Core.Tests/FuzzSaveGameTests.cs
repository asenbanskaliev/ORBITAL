using System.Diagnostics;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector de partidas guardadas (ítem 583, riesgo R19).
///
/// El contrato que se ataca es el de <see cref="SaveGameService"/>: una partida
/// inválida se rechaza con <see cref="SaveGameException"/> y sin estado parcial,
/// y una partida aceptada deja un vuelo con estado finito y se vuelve a escribir
/// sin perder lo que traía.
///
/// Cada campaña recorre <see cref="FuzzCorpus.CasesPerCampaign"/> casos con la
/// semilla <see cref="FuzzCorpus.Seed"/>: válido, truncado, corrupto, vacío,
/// gigante y con números no finitos. Un error de validación controlado cuenta
/// como resultado válido; una excepción de otro tipo, un estado no finito, una
/// pérdida de datos o pasarse del tope de tiempo cuentan como fallo.
/// </summary>
public class FuzzSaveGameTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static CelestialBody Earth => World.Require("Earth");

    /// <summary>Partida válida mínima, armada con el escritor real y no a mano.</summary>
    private static string ValidSave()
    {
        var sim = new FlightSimulator(
            World,
            TestVessels.TwoStage(),
            Earth,
            new OrbitalState(0, new Vec2d(Earth.Radius + 100_000.0, 0), Vec2d.Zero));

        sim.SetOrbit(100_000.0);

        return SaveGameService.ToJson(SaveGameService.Capture(sim));
    }

    /// <summary>
    /// Familias dirigidas a los campos que el lector declara opcionales o sin
    /// rango: los índices, la temperatura y la posición de rejilla son el vector
    /// de un archivo editado a mano. Las familias de rejilla se rechazan por
    /// finitud o por la cota del cuadrado (ítem 597), no por su valor nominal.
    /// </summary>
    private static (string, string)[] SaveFamilies(string valid) => new[]
    {
        ("no-finito-Time", FuzzCorpus.ReplaceValue(valid, "Time", "1e400", all: false)),
        ("infinito-negativo-Time", FuzzCorpus.ReplaceValue(valid, "Time", "-1e400", all: false)),
        ("no-finito-PositionX", FuzzCorpus.ReplaceValue(valid, "PositionX", "1e400", all: false)),
        ("no-finito-PositionY", FuzzCorpus.ReplaceValue(valid, "PositionY", "-1e400", all: false)),
        ("no-finito-VelocityX", FuzzCorpus.ReplaceValue(valid, "VelocityX", "1e400", all: false)),
        ("no-finito-VelocityY", FuzzCorpus.ReplaceValue(valid, "VelocityY", "1e400", all: false)),
        ("no-finito-Angle", FuzzCorpus.ReplaceValue(valid, "Angle", "1e400", all: false)),
        ("no-finito-Temperature", FuzzCorpus.ReplaceValue(valid, "Temperature", "1e400")),
        ("negativo-Integrity", FuzzCorpus.ReplaceValue(valid, "Integrity", "-1e400")),
        ("no-finito-GridX", FuzzCorpus.ReplaceValue(valid, "GridX", "1e400")),
        ("no-finito-GridY", FuzzCorpus.ReplaceValue(valid, "GridY", "-1e400")),
        // Celda finita cuyo cuadrado desborda: la finitud sola no la detiene
        // (H2 de C18, ítem 597). Se reemplaza una sola coordenada para que las
        // piezas queden a una distancia enorme y el término de ejes paralelos
        // desborde la inercia.
        ("celda-finita-enorme", FuzzCorpus.ReplaceValue(valid, "GridX", "1e160", all: false)),
        ("etapa-enorme", FuzzCorpus.ReplaceValue(valid, "StageIndex", "100000")),
        ("etapa-negativa", FuzzCorpus.ReplaceValue(valid, "StageIndex", "-2147483647")),
        ("etapa-activa-enorme", FuzzCorpus.ReplaceValue(valid, "ActiveStageIndex", "2147483647", all: false)),
        ("warp-enorme", FuzzCorpus.ReplaceValue(valid, "WarpIndex", "2147483647", all: false)),
        ("tipo-Vessel", FuzzCorpus.ReplaceValue(valid, "Vessel", "3")),
        ("nulo-Vessel", FuzzCorpus.ReplaceValue(valid, "Vessel", "null")),
        ("tipo-Parts", FuzzCorpus.ReplaceValue(valid, "Parts", "\"x\"")),
        ("tipo-World", FuzzCorpus.ReplaceValue(valid, "World", "[]")),
        ("tipo-GravityRing", FuzzCorpus.ReplaceValue(valid, "GravityRing", "0")),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "99", all: false)),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("modo-desconocido", FuzzCorpus.ReplaceValue(valid, "Mode", "\"Teletransporte\"", all: false)),
        ("cuerpo-inexistente", FuzzCorpus.ReplaceValue(valid, "BodyCodeName", "\"Marte\"", all: false)),
    };

    [Fact]
    public void CampanaDePartidas_SoloRechazaConSaveGameException()
    {
        string valid = ValidSave();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            SaveFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, inspect: null);

        AssertWithinBudget(milliseconds);
        Assert.True(problems.Count == 0, FuzzCorpus.Report("SaveGameService.Load", corpus, problems));
    }

    /// <summary>
    /// Segunda mitad del contrato (C15-1 a C15-5): cada partida que el lector
    /// acepta en los mismos 100 casos deja estado finito, una nave de masa
    /// positiva y se puede volver a escribir.
    /// </summary>
    [Fact]
    public void CampanaDePartidas_DejaEstadoFinito()
    {
        string valid = ValidSave();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            SaveFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, CheckLoadedState);

        AssertWithinBudget(milliseconds);
        Assert.True(problems.Count == 0, FuzzCorpus.Report("SaveGameService.Load", corpus, problems));
    }

    /// <summary>Una vuelta completa a la campaña, con o sin inspección del estado cargado.</summary>
    private static (List<string> Problems, long Milliseconds) Run(
        IEnumerable<FuzzCorpus.Case> corpus,
        Action<string, FlightSimulator, List<string>>? inspect)
    {
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                FlightSimulator loaded = SaveGameService.Load(one.Text, World);
                inspect?.Invoke(one.Family, loaded, problems);
            }
            catch (SaveGameException)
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

    private static void AssertWithinBudget(long milliseconds)
        => Assert.True(
            milliseconds < FuzzCorpus.CampaignBudget.TotalMilliseconds,
            $"la campaña tardó {milliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

    [Fact]
    public void CampanaDeAjustesDeMundo_SoloRechazaConSaveGameException()
    {
        string valid = ValidSave();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(valid, new Random(FuzzCorpus.Seed));
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                WorldSettings settings = SaveGameService.ReadWorld(one.Text);

                if (!Enum.IsDefined(settings.Difficulty))
                {
                    problems.Add($"{one.Family}: dificultad fuera del enum ({settings.Difficulty})");
                }
            }
            catch (SaveGameException)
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

        Assert.True(problems.Count == 0, FuzzCorpus.Report("SaveGameService.ReadWorld", corpus, problems));
    }

    [Fact]
    public void CampanaDeProgresoDeTutoriales_SoloRechazaConSaveGameException()
    {
        string valid = ValidSave();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(valid, new Random(FuzzCorpus.Seed));
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                TutorialProgress progress = SaveGameService.ReadTutorials(one.Text);

                foreach (string? id in progress.CompletedTutorials)
                {
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        problems.Add($"{one.Family}: un tutorial completado quedó sin identificador");
                    }
                }
            }
            catch (SaveGameException)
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

        Assert.True(problems.Count == 0, FuzzCorpus.Report("SaveGameService.ReadTutorials", corpus, problems));
    }

    /// <summary>
    /// La partida válida sigue leyéndose igual que antes de la campaña: la
    /// posición y el tiempo vuelven con la misma cifra y el texto se vuelve a
    /// escribir con el mismo tamaño de nave.
    /// </summary>
    [Fact]
    public void UnaPartidaValida_SeSigueLeyendoIgualQueAntes()
    {
        FlightSimulator original = SaveGameService.Load(ValidSave(), World);
        string again = SaveGameService.ToJson(SaveGameService.Capture(original));
        FlightSimulator reloaded = SaveGameService.Load(again, World);

        Assert.Equal(original.Time, reloaded.Time, 6);
        Assert.Equal(original.RigidBody.Position.X, reloaded.RigidBody.Position.X, 3);
        Assert.Equal(original.Vessel.Parts.Count, reloaded.Vessel.Parts.Count);
        Assert.Equal(original.CurrentBody.CodeName, reloaded.CurrentBody.CodeName);
    }

    /// <summary>
    /// Partida mínima: una sola pieza, sin bloque de mundo. Es el texto más corto
    /// que el lector acepta hoy, y por eso es la base de los casos reducidos de
    /// esta unidad. <paramref name="rootFields"/> agrega campos a la raíz.
    /// </summary>
    private static string MinimalSave(string part, string rootFields = "")
        => $$"""
             {
               "Version": 5,
               {{rootFields}}
               "BodyCodeName": "Earth",
               "Vessel": { "Name": "Prueba", "Parts": [ {{part}} ] }
             }
             """;

    private const string OnePart = "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0 }";

    /// <summary>
    /// C15-1 (R19): el estado del vuelo tiene que ser finito. Un <c>1e400</c> es
    /// JSON válido y desborda a infinito; aceptarlo dejaba la partida con el
    /// reloj en infinito y sin poder volver a guardarse, porque el escritor se
    /// niega a escribir un infinito. La misma regla alcanza a <c>PositionX</c>,
    /// <c>PositionY</c>, <c>VelocityX</c>, <c>VelocityY</c> y <c>Angle</c>.
    /// </summary>
    [Fact]
    public void UnTiempoNoFinito_SeRechaza()
    {
        string text = MinimalSave(OnePart, "\"Time\": 1e400,");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// C15-2 (R19): una pieza con la celda en infinito dejaba el centro de masa
    /// en NaN, porque <c>RecalculateMassProperties</c> promedia posiciones sin
    /// comprobar que sean finitas, y la nave cargada no se podía volar. La celda
    /// se rechaza en la puerta.
    /// </summary>
    [Fact]
    public void UnaCeldaNoFinita_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 1e400, \"GridY\": 0, \"Rotation\": 0 }");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// H2 de la validación C18 (ítem 597): una celda finita pero enorme pasa la
    /// comprobación de finitud y su cuadrado desborda. <c>RecalculateMassProperties</c>
    /// suma <c>m · d²</c> y la inercia queda en infinito: la partida se carga y se
    /// vuelve a guardar, pero todo par dividido por infinito da cero y la nave ya
    /// no gira. La celda tiene que dejar representables el cuadrado y el producto
    /// con la masa, no solo ser finita.
    /// </summary>
    [Fact]
    public void UnaCeldaFinitaEnorme_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0 }, " +
            "{ \"DefinitionId\": \"tank_2x4\", \"GridX\": 1e160, \"GridY\": 0, \"Rotation\": 0 }");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// Piso de la cota de la celda: una nave de un kilómetro de alto, con las
    /// piezas a mil celdas de distancia, se sigue leyendo con la inercia finita.
    /// La regla del ítem 597 no puede romper piezas reales.
    /// </summary>
    [Fact]
    public void UnaCeldaLejanaPeroUsable_SeSigueLeyendo()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0 }, " +
            "{ \"DefinitionId\": \"tank_2x4\", \"GridX\": 0, \"GridY\": 1000, \"Rotation\": 0 }");

        FlightSimulator loaded = SaveGameService.Load(text, World);

        Assert.True(double.IsFinite(loaded.Vessel.Inertia), $"inercia={loaded.Vessel.Inertia}");
        Assert.True(loaded.Vessel.Inertia > 0.0);
    }

    /// <summary>
    /// Ítem 603 (P1 de C18-bis §6.1): la cota del 597 acota el producto de **una**
    /// pieza; la inercia guardada es **la suma** de esos productos y dos celdas
    /// opuestas pasan la puerta por separado y la desbordan juntas. Con masa seca
    /// de <c>1e8</c> y celdas de <c>±1e150</c> cada término es <c>1e8 · 1e300 =
    /// 1e308</c>, que todavía cabe en un <c>double</c>; la suma de los dos no. La
    /// partida se aceptaba con la inercia en infinito y se volvía a guardar, y
    /// todo par dividido por infinito daba cero: la nave perdía el giro.
    /// </summary>
    [Fact]
    public void UnaInerciaSumadaQueDesborda_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": -1e150, \"GridY\": 0, \"Rotation\": 0, " +
            "\"DryMass\": 1e8 }, " +
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 1e150, \"GridY\": 0, \"Rotation\": 0, " +
            "\"DryMass\": 1e8 }");

        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));

        // El motivo tiene que ser el de la magnitud compuesta, no el de una
        // pieza: si el lector culpara a la pieza, estaría midiendo otra regla.
        Assert.Contains("inercia", error.Message);
        Assert.Contains("la suma", error.Message);
        Assert.DoesNotContain("pieza", error.Message);
    }

    /// <summary>
    /// Segunda mitad de la cota compuesta (ítem 603): la suma también se acota
    /// cuando queda **finita**. Con masa seca de <c>4e7</c> y celdas de
    /// <c>±1e150</c> cada término es <c>4e307</c> y la suma, <c>8e307</c>: cabe
    /// en un <c>double</c>, pero su invertido ya cae en el rango subnormal y el
    /// par dividido por ella pierde la respuesta. El tope es el de la
    /// representación, no la finitud sola.
    /// </summary>
    [Fact]
    public void UnaInerciaFinitaSobreElTope_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": -1e150, \"GridY\": 0, \"Rotation\": 0, " +
            "\"DryMass\": 4e7 }, " +
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 1e150, \"GridY\": 0, \"Rotation\": 0, " +
            "\"DryMass\": 4e7 }");

        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));

        Assert.Contains("tope", error.Message);
        Assert.Contains("la suma", error.Message);
        Assert.DoesNotContain("pieza", error.Message);
        Assert.DoesNotContain("no es un numero finito", error.Message);
    }

    /// <summary>
    /// Piso de la cota compuesta y techo de la regla del 597: una celda en el
    /// tope de la cota por pieza (<c>1e150</c>) se sigue leyendo, porque su
    /// término y su inercia quedan dentro de la representación. La cota del 603
    /// es otra magnitud y no puede tragarse el borde de la del 597.
    /// </summary>
    [Fact]
    public void UnaCeldaEnElTopeDeLaReglaDel597_SeSigueLeyendo()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0 }, " +
            "{ \"DefinitionId\": \"tank_2x4\", \"GridX\": 1e150, \"GridY\": 0, \"Rotation\": 0 }");

        FlightSimulator loaded = SaveGameService.Load(text, World);

        Assert.True(double.IsFinite(loaded.Vessel.Inertia), $"inercia={loaded.Vessel.Inertia}");
        Assert.True(loaded.Vessel.Inertia > 0.0);
        Assert.Equal(1e150, loaded.Vessel.Parts[1].GridX);
    }

    /// <summary>
    /// C15-3 (R19): la temperatura y la integridad de cada pieza siguen la misma
    /// regla que el gas, la carga y el ángulo de vectorización de esa pieza: un
    /// valor no finito deja la pieza ardiendo para siempre, así que se rechaza.
    /// </summary>
    [Fact]
    public void UnaTemperaturaNoFinita_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0, " +
            "\"Temperature\": 1e400 }");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// C15-4 (R19): una partida con todas las piezas desprendidas producía una
    /// nave de masa cero, que el simulador no puede volar. El archivo no puede
    /// venir de una sesión real: el vuelo siempre deja la etapa activa unida.
    /// </summary>
    [Fact]
    public void UnaPartidaSinPiezasUnidas_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0, " +
            "\"Attached\": false }");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// C15-5 (R19, bucle sin salida por memoria): la carga reconstruye una etapa
    /// por cada índice declarado (<c>RebuildStagesFromParts</c>), así que el
    /// índice de etapa de una pieza es una orden de reserva. Con el valor
    /// 2 147 483 647 la carga no termina y agota la memoria del proceso. La cota
    /// se comprueba antes de reservar: el caso usa 300 000 para que el rojo se
    /// pueda medir, y el lector lo rechaza sin llegar a asignar las etapas.
    /// </summary>
    [Fact]
    public void UnIndiceDeEtapaDesmedido_SeRechaza()
    {
        string text = MinimalSave(
            "{ \"DefinitionId\": \"capsule_small\", \"GridX\": 0, \"GridY\": 0, \"Rotation\": 0, " +
            "\"StageIndex\": 300000 }");

        Assert.Throws<SaveGameException>(() => SaveGameService.Load(text, World));
    }

    /// <summary>
    /// Comprueba lo que la carga promete conservar y el archivo puede romper:
    /// el estado del vuelo, las magnitudes de la nave y el estado de cada pieza
    /// tienen que ser finitos, y la partida tiene que poder volver a escribirse.
    /// </summary>
    private static void CheckLoadedState(string family, FlightSimulator loaded, List<string> problems)
    {
        if (!double.IsFinite(loaded.Time))
        {
            problems.Add($"{family}: el tiempo cargado no es finito ({loaded.Time})");
        }

        if (!MathUtil.IsFinite(loaded.RigidBody.Position) || !MathUtil.IsFinite(loaded.RigidBody.Velocity))
        {
            problems.Add($"{family}: la posición o la velocidad cargada no es finita " +
                         $"({loaded.RigidBody.Position.X}, {loaded.RigidBody.Position.Y}, " +
                         $"{loaded.RigidBody.Velocity.X}, {loaded.RigidBody.Velocity.Y})");
        }

        if (!double.IsFinite(loaded.RigidBody.Angle))
        {
            problems.Add($"{family}: la actitud cargada no es finita ({loaded.RigidBody.Angle})");
        }

        if (!double.IsFinite(loaded.Vessel.TotalMass) || !(loaded.Vessel.TotalMass > 0))
        {
            problems.Add($"{family}: la masa cargada no es un número positivo ({loaded.Vessel.TotalMass})");
        }

        if (!double.IsFinite(loaded.Vessel.Inertia))
        {
            problems.Add($"{family}: la inercia cargada no es finita ({loaded.Vessel.Inertia})");
        }

        if (loaded.Warp.Index < 0 || loaded.Warp.Index > loaded.Warp.MaxIndex)
        {
            problems.Add($"{family}: el warp cargado salió de rango ({loaded.Warp.Index})");
        }

        foreach (PartInstance part in loaded.Vessel.Parts)
        {
            if (!double.IsFinite(part.Temperature) || !double.IsFinite(part.Integrity))
            {
                problems.Add($"{family}: la pieza '{part.Definition.Id}' quedó con temperatura " +
                             $"{part.Temperature} o integridad {part.Integrity}");
            }

            foreach (ResourceId resource in Enum.GetValues<ResourceId>())
            {
                double amount = part.Amount(resource);

                if (!double.IsFinite(amount) || amount < 0.0)
                {
                    problems.Add($"{family}: la pieza '{part.Definition.Id}' quedó con " +
                                 $"{amount} de '{resource}'");
                }
            }
        }

        try
        {
            // Pérdida de datos: una partida que se acepta tiene que poder volver a
            // escribirse y leerse. Si el escritor la rechaza, la aceptación anterior
            // dejó un estado que el propio formato no puede representar.
            string again = SaveGameService.ToJson(SaveGameService.Capture(loaded));
            SaveGameService.Load(again, World);
        }
        catch (Exception error)
        {
            problems.Add($"{family}: la partida aceptada no se puede volver a guardar " +
                         $"({error.GetType().Name}: {error.Message})");
        }
    }
}
