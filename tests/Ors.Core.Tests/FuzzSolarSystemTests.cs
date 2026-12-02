using System.Diagnostics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector de sistemas solares (ítem 604, riesgo R06).
///
/// El contrato de <see cref="SolarSystemLoader.FromJson(string)"/> es rechazar
/// un archivo inválido con <see cref="SolarSystemException"/> y, cuando lo
/// acepta, devolver un sistema cerrado con jerarquía acíclica, una sola raíz y
/// magnitudes finitas. Un archivo truncado, con tipos cambiados o con un número
/// desbordado es el vector de un sistema escrito a mano.
///
/// Cada campaña recorre <see cref="FuzzCorpus.CasesPerCampaign"/> casos con la
/// semilla <see cref="FuzzCorpus.Seed"/>: válido, truncado, corrupto, vacío,
/// gigante y con números no finitos. Un error de validación controlado cuenta
/// como resultado válido; una excepción de otro tipo, un estado no finito, un
/// ciclo de jerarquía o pasarse del tope de tiempo cuentan como fallo.
/// </summary>
public class FuzzSolarSystemTests
{
    /// <summary>
    /// Sistema válido de dos cuerpos, armado con el escritor real: la raíz y una
    /// roca con órbita, mar y atmósfera, que son los bloques donde el archivo
    /// guarda números.
    /// </summary>
    private static string ValidSystem()
    {
        var system = new SolarSystem { Name = "Prueba" };

        CelestialBody sun = system.Add("Sun", 100_000, 100);
        sun.MaxTerrainHeight = 500;

        CelestialBody rock = system.Add("Rock", 5_000, 2);
        rock.DisplayName = "Roca";
        rock.MaxTerrainHeight = 120;
        rock.SeaLevel = 300;
        rock.Parent = sun;
        rock.Orbit = ConicOrbit.FromElements(
            5_000_000,
            0.1,
            0.0,
            trueAnomaly: 0.0,
            gravitationalParameter: sun.Mass,
            direction: 1);
        rock.Atmosphere = new AtmosphereModel
        {
            Height = 1_000,
            SurfaceDensity = 0.01,
            Curve = 8,
        };

        system.Seal();
        return SolarSystemLoader.ToJson(system);
    }

    /// <summary>
    /// Familias dirigidas a los campos que el lector copia sin rango: las
    /// magnitudes del cuerpo, los elementos orbitales, la atmósfera y la
    /// jerarquía. Los campos opcionales que el escritor omite cuando valen el
    /// defecto se agregan al lado de uno que sí se escribe.
    /// </summary>
    private static (string, string)[] SystemFamilies(string valid) => new[]
    {
        ("no-finito-Radius", FuzzCorpus.ReplaceValue(valid, "Radius", "1e400")),
        ("no-finito-Gravity", FuzzCorpus.ReplaceValue(valid, "Gravity", "1e400")),
        ("no-finito-SemiMajorAxis", FuzzCorpus.ReplaceValue(valid, "SemiMajorAxis", "1e400")),
        ("no-finito-Eccentricity", FuzzCorpus.ReplaceValue(valid, "Eccentricity", "1e400")),
        ("no-finito-ArgumentOfPeriapsis", FuzzCorpus.ReplaceValue(valid, "ArgumentOfPeriapsis", "1e400")),
        ("no-finito-TimewarpHeight", FuzzCorpus.ReplaceValue(valid, "TimewarpHeight", "1e400")),
        ("no-finito-RotationPeriod", FuzzCorpus.ReplaceValue(valid, "RotationPeriod", "1e400")),
        ("no-finito-MaxTerrainHeight", FuzzCorpus.ReplaceValue(valid, "MaxTerrainHeight", "1e400")),
        ("no-finito-SeaLevel", FuzzCorpus.ReplaceValue(valid, "SeaLevel", "1e400")),
        ("no-finito-AtmosphereHeight", FuzzCorpus.ReplaceValue(valid, "Height", "1e400")),
        ("no-finito-Density", FuzzCorpus.ReplaceValue(valid, "Density", "1e400")),
        ("no-finito-Curve", FuzzCorpus.ReplaceValue(valid, "Curve", "1e400")),
        ("no-finito-UpperAtmosphere", FuzzCorpus.ReplaceValue(valid, "UpperAtmosphere", "1e400")),
        ("no-finito-Shockwave", FuzzCorpus.ReplaceValue(valid, "ShockwaveIntensity", "1e400")),
        ("no-finito-Influencia", FuzzCorpus.ReplaceValue(
            valid, "MaxTerrainHeight", "500, \"SphereOfInfluenceMultiplier\": 1e400")),
        ("no-finito-Agua", FuzzCorpus.ReplaceValue(
            valid, "MaxTerrainHeight", "500, \"WaterImpactMultiplier\": 1e400")),
        ("no-finito-RotacionInicial", FuzzCorpus.ReplaceValue(
            valid, "MaxTerrainHeight", "500, \"InitialRotation\": 1e400")),
        ("no-finito-Paracaidas", FuzzCorpus.ReplaceValue(
            valid, "Curve", "8, \"ParachuteMultiplier\": 1e400")),
        ("no-finito-CalorMinimo", FuzzCorpus.ReplaceValue(
            valid, "Curve", "8, \"MinHeatingVelocityMultiplier\": 1e400")),
        ("radio-cero", FuzzCorpus.ReplaceValue(valid, "Radius", "0")),
        ("radio-negativo", FuzzCorpus.ReplaceValue(valid, "Radius", "-1")),
        ("gravedad-negativa", FuzzCorpus.ReplaceValue(valid, "Gravity", "-1")),
        ("gravedad-cero", FuzzCorpus.ReplaceValue(valid, "Gravity", "0")),
        ("semieje-cero", FuzzCorpus.ReplaceValue(valid, "SemiMajorAxis", "0")),
        ("semieje-negativo", FuzzCorpus.ReplaceValue(valid, "SemiMajorAxis", "-5")),
        ("padre-inexistente", FuzzCorpus.ReplaceValue(valid, "Parent", "\"Fantasma\"")),
        ("codigo-vacio", FuzzCorpus.ReplaceValue(valid, "Code", "\"\"")),
        ("codigo-repetido", FuzzCorpus.ReplaceValue(valid, "Code", "\"Sun\"")),
        ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
        ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "2", all: false)),
        ("cuerpos-vacio", FuzzCorpus.ReplaceValue(valid, "Bodies", "[]")),
        ("cuerpos-tipo", FuzzCorpus.ReplaceValue(valid, "Bodies", "\"x\"")),
        ("cuerpos-nulo", FuzzCorpus.ReplaceValue(valid, "Bodies", "null")),
        ("cuerpo-nulo", FuzzCorpus.ReplaceValue(valid, "Bodies", "[ null ]")),
        ("sin-padre-vacio", FuzzCorpus.ReplaceValue(valid, "Parent", "null")),
        ("ciclo-propio", FuzzCorpus.ReplaceValue(valid, "Bodies", TwoBodyFile(
            """{ "Code": "Rock", "Radius": 5000, "Gravity": 2, "Parent": "Rock", "SemiMajorAxis": 5000000 }"""))),
        ("ciclo-de-dos", FuzzCorpus.ReplaceValue(valid, "Bodies", TwoBodyFile(
            """{ "Code": "Rock", "Radius": 5000, "Gravity": 2, "Parent": "Moon", "SemiMajorAxis": 5000000 }""",
            """{ "Code": "Moon", "Radius": 1000, "Gravity": 1, "Parent": "Rock", "SemiMajorAxis": 500000 }"""))),
        ("dos-raices", FuzzCorpus.ReplaceValue(valid, "Bodies", TwoBodyFile(
            """{ "Code": "Rock", "Radius": 5000, "Gravity": 2 }"""))),
        ("raiz-es-lista", "[]"),
        ("raiz-es-numero", "42"),
    };

    /// <summary>Raíz del archivo de la familia más los cuerpos indicados.</summary>
    private static string TwoBodyFile(params string[] bodies)
        => "[ { \"Code\": \"Sun\", \"Radius\": 100000, \"Gravity\": 100 }, "
           + string.Join(", ", bodies) + " ]";

    /// <summary>
    /// Familias apartadas del corpus mientras el lector no cumplía el contrato.
    /// C17 cerró R06-1, R06-2 y R06-3, así que hoy está vacía: las cinco
    /// familias que reproducían el camino de <c>ConicOrbit.FromElements</c>
    /// (semieje mayor y argumento del periapsis no finitos, radio y gravedad no
    /// finitos de la raíz y gravedad cero con hijo) corren en las dos campañas.
    /// </summary>
    private static readonly string[] FamiliasAplazadas = Array.Empty<string>();

    private static (string, string)[] ActiveFamilies(string valid)
        => SystemFamilies(valid)
            .Where(family => !FamiliasAplazadas.Contains(family.Item1))
            .ToArray();

    [Fact]
    public void CampanaDeSistemas_SoloRechazaConSolarSystemException()
    {
        string valid = ValidSystem();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            ActiveFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, inspect: null);

        AssertWithinBudget(milliseconds);
        Assert.True(problems.Count == 0, FuzzCorpus.Report("SolarSystemLoader.FromJson", corpus, problems));
    }

    /// <summary>
    /// Segunda mitad del contrato: cada sistema que el lector acepta en los
    /// mismos 100 casos queda cerrado, con jerarquía acíclica, una sola raíz,
    /// magnitudes finitas y se puede volver a escribir.
    /// </summary>
    [Fact]
    public void CampanaDeSistemas_DejaUnSistemaFinito()
    {
        string valid = ValidSystem();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            ActiveFamilies(valid));

        (List<string> problems, long milliseconds) = Run(corpus, CheckSystem);

        AssertWithinBudget(milliseconds);
        Assert.True(problems.Count == 0, FuzzCorpus.Report("SolarSystemLoader.FromJson", corpus, problems));
    }

    /// <summary>Una vuelta completa a la campaña, con o sin inspección del sistema cargado.</summary>
    private static (List<string> Problems, long Milliseconds) Run(
        IEnumerable<FuzzCorpus.Case> corpus,
        Action<string, SolarSystem, List<string>>? inspect)
    {
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                SolarSystem system = SolarSystemLoader.FromJson(one.Text);
                inspect?.Invoke(one.Family, system, problems);
            }
            catch (SolarSystemException)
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

    /// <summary>
    /// Comprueba lo que un sistema aceptado promete: una sola raíz, ninguna
    /// cadena de padres que no termine —<see cref="SolarSystem.Depth"/> y
    /// <see cref="SolarSystem.BodiesByDepth"/> recorren los padres sin visitados,
    /// así que un ciclo los deja girando—, magnitudes finitas en cuerpos,
    /// órbitas y atmósferas, y un archivo que se puede volver a escribir.
    /// </summary>
    private static void CheckSystem(string family, SolarSystem system, List<string> problems)
    {
        if (system.Root is null || system.Bodies.Count == 0)
        {
            problems.Add($"{family}: el sistema aceptado quedó sin raíz");
            return;
        }

        int roots = system.Bodies.Count(body => body.Parent is null);

        if (roots != 1)
        {
            problems.Add($"{family}: el sistema aceptado tiene {roots} cuerpos sin padre");
        }

        foreach (CelestialBody body in system.Bodies)
        {
            if (HasCycle(body, system.Bodies.Count))
            {
                problems.Add($"{family}: la jerarquía de '{body.CodeName}' tiene un ciclo y Depth no termina");
            }

            CheckFinite(family, body.CodeName, "radio", body.Radius, problems);
            CheckFinite(family, body.CodeName, "gravedad", body.SurfaceGravity, problems);
            CheckFinite(family, body.CodeName, "masa", body.Mass, problems);
            CheckFinite(family, body.CodeName, "altura de warp", body.TimewarpHeight, problems);
            CheckFinite(family, body.CodeName, "período de rotación", body.RotationPeriod, problems);
            CheckFinite(family, body.CodeName, "relieve máximo", body.MaxTerrainHeight, problems);
            CheckFinite(family, body.CodeName, "rotación inicial", body.InitialRotation, problems);
            CheckFinite(family, body.CodeName, "multiplicador de esfera de influencia",
                body.SphereOfInfluenceMultiplier, problems);
            CheckFinite(family, body.CodeName, "multiplicador de agua", body.WaterImpactMultiplier, problems);

            if (body.SeaLevel is double level)
            {
                CheckFinite(family, body.CodeName, "nivel del mar", level, problems);
            }

            // La raíz declara la esfera de influencia en infinito a propósito
            // (Seal); un hijo no. Un NaN en cualquiera de las dos es una
            // geometría que no se puede resolver.
            if (double.IsNaN(body.SphereOfInfluence)
                || (body.Parent is not null && !double.IsFinite(body.SphereOfInfluence)))
            {
                problems.Add($"{family}: '{body.CodeName}' quedó con esfera de influencia " +
                             $"{body.SphereOfInfluence}");
            }

            if (body.Parent is not null && body.Orbit is null)
            {
                problems.Add($"{family}: '{body.CodeName}' quedó con padre y sin órbita");
            }

            if (body.Orbit is ConicOrbit orbit)
            {
                CheckFinite(family, body.CodeName, "semieje mayor", orbit.SemiMajorAxis, problems);
                CheckFinite(family, body.CodeName, "excentricidad", orbit.Eccentricity, problems);
                CheckFinite(family, body.CodeName, "argumento del periapsis",
                    orbit.ArgumentOfPeriapsis, problems);

                if (orbit.Direction is not (1 or -1))
                {
                    problems.Add($"{family}: '{body.CodeName}' quedó con dirección {orbit.Direction}");
                }
            }

            if (body.Atmosphere is AtmosphereModel atmosphere)
            {
                CheckFinite(family, body.CodeName, "altura de atmósfera", atmosphere.Height, problems);
                CheckFinite(family, body.CodeName, "densidad", atmosphere.SurfaceDensity, problems);
                CheckFinite(family, body.CodeName, "curva", atmosphere.Curve, problems);
                CheckFinite(family, body.CodeName, "atmósfera alta", atmosphere.UpperAtmosphere, problems);
                CheckFinite(family, body.CodeName, "frente de choque", atmosphere.ShockwaveIntensity, problems);
                CheckFinite(family, body.CodeName, "calor mínimo",
                    atmosphere.MinHeatingVelocityMultiplier, problems);
                CheckFinite(family, body.CodeName, "paracaídas", atmosphere.ParachuteMultiplier, problems);
            }
        }

        try
        {
            // Pérdida de datos: un sistema aceptado tiene que poder volver a
            // escribirse. El escritor rechaza un infinito, así que aceptar uno
            // deja un mundo que el propio formato no puede guardar.
            string again = SolarSystemLoader.ToJson(system);
            SolarSystemLoader.FromJson(again);
        }
        catch (Exception error)
        {
            problems.Add($"{family}: el sistema aceptado no se puede volver a guardar " +
                         $"({error.GetType().Name}: {error.Message})");
        }
    }

    private static void CheckFinite(
        string family, string body, string field, double value, List<string> problems)
    {
        if (!double.IsFinite(value))
        {
            problems.Add($"{family}: '{body}' quedó con {field} {value}");
        }
    }

    /// <summary>
    /// Recorre los padres con un tope de pasos: con un ciclo el recorrido del
    /// producto no termina, así que la comprobación no puede ser el recorrido
    /// del producto.
    /// </summary>
    private static bool HasCycle(CelestialBody body, int bodyCount)
    {
        CelestialBody? current = body.Parent;
        int steps = 0;

        while (current is not null && steps <= bodyCount)
        {
            steps++;
            current = current.Parent;
        }

        return current is not null;
    }

    /// <summary>Un sistema válido sigue leyéndose con la misma jerarquía y las mismas cifras.</summary>
    [Fact]
    public void UnSistemaValido_SeSigueLeyendoIgualQueAntes()
    {
        SolarSystem system = SolarSystemLoader.FromJson(ValidSystem());

        Assert.Equal("Prueba", system.Name);
        Assert.Equal(2, system.Bodies.Count);
        Assert.Equal("Sun", system.Root.CodeName);

        CelestialBody rock = system.Require("Rock");
        Assert.Equal("Sun", rock.Parent!.CodeName);
        Assert.Equal(5_000.0, rock.Radius, 3);
        Assert.Equal(2.0, rock.SurfaceGravity, 9);
        Assert.NotNull(rock.Orbit);
        Assert.NotNull(rock.Atmosphere);
        Assert.True(rock.SphereOfInfluence > 0 && double.IsFinite(rock.SphereOfInfluence));
    }

    /// <summary>
    /// R06-1 (P0): un cuerpo que se declara padre de sí mismo deja una jerarquía
    /// con ciclo. <c>Seal</c> sólo cuenta cuerpos sin padre, así que el ciclo
    /// pasaba como válido mientras existiera otra raíz, y después
    /// <c>SolarSystem.Depth</c> recorre padres sin visitados: el sistema aceptado
    /// colgaba cualquier pantalla que lo dibujara. El lector recorre los padres
    /// con visitados y rechaza el ciclo; el caso mínimo es un ciclo con un
    /// segundo cuerpo raíz.
    /// </summary>
    [Fact]
    public void UnCicloDeJerarquia_SeRechaza()
    {
        string text = """
                      {
                        "Version": 1,
                        "Bodies": [
                          { "Code": "Sun", "Radius": 100000, "Gravity": 100 },
                          { "Code": "Rock", "Radius": 5000, "Gravity": 2, "Parent": "Rock", "SemiMajorAxis": 5000000 }
                        ]
                      }
                      """;

        Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(text));
    }

    /// <summary>
    /// R06-2 (P1): un elemento orbital no finito escapaba como
    /// <see cref="InvalidOperationException"/> desde
    /// <c>ConicOrbit.FromElements</c>, que <c>FromFile</c> no traducía a
    /// <see cref="SolarSystemException"/>. El caso mínimo es el semieje mayor
    /// desbordado; el mismo camino corría con el argumento del periapsis y con la
    /// masa del padre, que se llevaba el radio o la gravedad del cuerpo raíz y la
    /// gravedad cero que el propio control del cuerpo permitía.
    /// </summary>
    [Fact]
    public void UnSemiejeMayorNoFinito_SeRechaza()
    {
        string text = """
                      {
                        "Version": 1,
                        "Bodies": [
                          { "Code": "Sun", "Radius": 100000, "Gravity": 100 },
                          { "Code": "Rock", "Radius": 5000, "Gravity": 2,
                            "Parent": "Sun", "SemiMajorAxis": 1e400 }
                        ]
                      }
                      """;

        SolarSystemException error = Assert.Throws<SolarSystemException>(
            () => SolarSystemLoader.FromJson(text));

        // El motivo es la mitad que el tipo de excepción no distingue: el
        // constructor de la orbita rechaza el mismo estado con otra frase, así
        // que sin esta aserción apagar el guarda del semieje mayor deja la
        // prueba en verde por el segundo camino.
        Assert.Contains("semieje mayor", error.Message, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// R06-3 (P1): un radio no finito pasaba el control <c>!(Radius &gt; 0)</c> y
    /// dejaba el cuerpo —y su masa— en infinito; lo mismo valía para la gravedad y
    /// todas las magnitudes del cuerpo que el lector copiaba sin mirar. El caso
    /// mínimo usa el relieve, que no entra en la órbita: el desbordamiento del
    /// radio terminaba en R06-2 por la masa del padre.
    /// </summary>
    [Fact]
    public void UnaMagnitudDelCuerpoNoFinita_SeRechaza()
    {
        string text = """
                      {
                        "Version": 1,
                        "Bodies": [ { "Code": "Sun", "Radius": 100000, "Gravity": 100, "MaxTerrainHeight": 1e400 } ]
                      }
                      """;

        Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(text));
    }

    /// <summary>
    /// R06-3 (P1), segunda punta: la atmósfera se copiaba campo por campo sin
    /// comprobar que sus magnitudes fueran finitas. El caso mínimo es la altura.
    /// </summary>
    [Fact]
    public void UnaAtmosferaNoFinita_SeRechaza()
    {
        string text = """
                      {
                        "Version": 1,
                        "Bodies": [
                          { "Code": "Sun", "Radius": 100000, "Gravity": 100,
                            "Atmosphere": { "Height": 1e400, "Density": 0.01, "Curve": 8 } }
                        ]
                      }
                      """;

        Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(text));
    }
}
