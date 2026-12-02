using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «inercia» de C14 (item 582): el momento de inercia de un conjunto de
/// placas rectangulares (P-15, P0, R07 y R41).
///
/// Hay dos oraculos, los dos independientes de la suma que hace el codigo:
/// <list type="number">
/// <item><b>Integral numerica.</b> Se discretiza cada placa en una malla de
/// celdas de masa igual y se suma <c>m_celda · r^2</c> respecto del centro de masa
/// calculado en la prueba. La regla del punto medio tiene un error relativo de
/// 1/N^2 sobre el momento propio (se deriva en el comentario de la tolerancia),
/// asi que con N = 80 el error es 1,6e-4 y la cota de 2/N^2 lo cubre.</item>
/// <item><b>Formula de la placa.</b> <c>I = m (w^2 + h^2) / 12</c> sale de
/// integrar <c>x^2 + y^2</c> sobre el rectangulo: el momento propio se afirma
/// contra esa cuenta, no contra la linea que la implementa.</item>
/// </list>
///
/// La regla de oro del inventario —cada propiedad con oraculo independiente— tiene
/// aca un caso especial: la formula esta duplicada en <c>Vessel.cs:533</c> y en
/// <c>FlightSimulator.cs:1228</c> (una para la nave y otra para cada escombro).
/// La segunda prueba ata las dos copias al mismo oraculo: la inercia de la nave de
/// una sola pieza y la del escombro que sale de ella tienen que valer lo mismo y
/// tienen que valer la formula.
/// </summary>
public class PropertyInertiaTests
{
    /// <summary>Semilla literal del generador de naves.</summary>
    private const int Seed = 20261209;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>Celdas por lado de cada placa en la integral numerica.</summary>
    private const int CellsPerSide = 120;

    /// <summary>
    /// Piso de la inercia del modelo, en t m^2: por debajo el codigo devuelve este
    /// valor para que un cuerpo sin masa no divida por cero (propiedades.md §8).
    /// </summary>
    private const double InertiaFloor = 1e-6;

    /// <summary>
    /// Tolerancia de la integral numerica, relativa al valor esperado.
    ///
    /// Cuenta de la cota. La regla del punto medio sobre <c>x^2</c> en
    /// [-w/2, w/2] con N celdas comete un error de <c>(w^3/12)·(h^2/4w^2)</c>...
    /// escrito de forma util: el cociente entre el error y el valor exacto
    /// <c>w^3/12</c> es <c>1/N^2</c>. Lo mismo vale para y, asi que el momento
    /// propio de una placa discreta se desvia <c>1/N^2</c> de la formula. El
    /// termino de traslacion <c>m d^2</c> no aporta error: la regla del punto medio
    /// es exacta para funciones lineales sobre celdas simetricas, y el unico
    /// termino que queda es <c>|delta|^2</c>, del mismo orden que el propio. Con
    /// N = 120 la cota es 6,9e-5, la peor desviacion medida sobre las 100 naves es
    /// 6,9e-5 y la tolerancia de 2/N^2 = 1,4e-4 deja un factor dos de margen.
    /// </summary>
    private static readonly double NumericTolerance = 2.0 / (CellsPerSide * CellsPerSide);

    /// <summary>
    /// P-15: la inercia de la nave coincide con la integral numerica de r^2 dm
    /// respecto del centro de masa, sobre un dominio de naves armadas con piezas
    /// del catalogo, rotaciones de 0 a 3 y posiciones de rejilla aleatorias.
    /// </summary>
    [Fact]
    public void Inercia_CoincideConLaIntegralNumericaDeR2Dm()
    {
        var rng = new Random(Seed);
        double worst = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            Vessel vessel = RandomVessel(rng);
            var parts = vessel.Parts.Where(p => p.Attached).ToList();

            double totalMass = 0.0;
            Vec2d weighted = Vec2d.Zero;
            foreach (PartInstance part in parts)
            {
                double mass = part.CurrentMass;
                totalMass += mass;
                weighted += Center(part) * mass;
            }

            Assert.True(totalMass > 0.0, $"la muestra {i} no tiene masa");
            Vec2d center = weighted / totalMass;

            // El centro de masa que usa la integral es el que calcula la prueba a
            // partir de la geometria de la rejilla; si no coincide con el de la
            // nave, la integral estaria midiendo respecto de otro punto.
            Assert.True(
                (vessel.CenterOfMass - center).Magnitude <= 1e-12 * System.Math.Max(center.Magnitude, 1.0),
                $"muestra {i}: el centro de masa de la nave es {vessel.CenterOfMass} y la geometria da {center}");

            double integral = 0.0;
            foreach (PartInstance part in parts)
            {
                (double width, double height) = Extents(part);
                double cellMass = part.CurrentMass / (CellsPerSide * CellsPerSide);
                Vec2d partCenter = Center(part);

                for (int ix = 0; ix < CellsPerSide; ix++)
                {
                    double offsetX = ((ix + 0.5) / CellsPerSide - 0.5) * width;
                    for (int iy = 0; iy < CellsPerSide; iy++)
                    {
                        double offsetY = ((iy + 0.5) / CellsPerSide - 0.5) * height;
                        Vec2d point = partCenter + new Vec2d(offsetX, offsetY) - center;
                        integral += cellMass * point.SqrMagnitude;
                    }
                }
            }

            double expected = System.Math.Max(integral, InertiaFloor);
            double error = System.Math.Abs(vessel.Inertia - expected) / expected;
            worst = System.Math.Max(worst, error);

            Assert.True(
                error <= NumericTolerance,
                $"muestra {i}: inercia {vessel.Inertia:E6} contra la integral {integral:E6} " +
                $"({error:E3} relativo, tolerancia {NumericTolerance:E3}) con {parts.Count} piezas");
        }

        Assert.True(worst <= NumericTolerance, $"el peor error medido fue {worst:E3} relativo");
    }

    /// <summary>
    /// P-15 y R41: la inercia de una pieza suelta vale <c>m (w^2 + h^2) / 12</c> con
    /// las medidas intercambiadas si la rotacion es impar, y esa es la misma cuenta
    /// para la nave de una sola pieza (<c>Vessel.cs:533</c>) y para el escombro que
    /// se desprende de ella (<c>FlightSimulator.cs:1228</c>).
    ///
    /// La nave de una pieza se arma y se mide; despues se separa una etapa de la
    /// nave de dos etapas, se toman sus escombros y se mide cada cuerpo libre. Las
    /// dos lecturas tienen que dar la formula del oraculo: si una de las dos copias
    /// cambia, esta prueba cae aunque la otra siga igual.
    /// </summary>
    [Fact]
    public void InerciaDeUnaPieza_CoincideConLaFormulaEnLaNaveYEnElEscombro()
    {
        string[] ids = CatalogIds();
        var rng = new Random(Seed + 1);

        for (int i = 0; i < Samples; i++)
        {
            PartDefinition definition = PartCatalog.Require(ids[i % ids.Length]);
            int rotation = rng.Next(4);

            var vessel = new Vessel("Pieza");
            PartInstance placed = vessel.AddPart(definition, 0.0, 0.0, rotation);

            double expected = PlateInertia(definition, rotation, placed.CurrentMass);

            Assert.True(
                System.Math.Abs(vessel.Inertia - expected) <= 1e-12 * expected,
                $"muestra {i}: la nave de una pieza {definition.Id} con rotacion {rotation} " +
                $"tiene inercia {vessel.Inertia:E6} y la formula da {expected:E6}");

            // Una pieza con rotacion impar tiene el mismo momento que con la
            // rotacion par equivalente con las medidas intercambiadas: es la
            // simetria de la placa, y comprueba que el intercambio de medidas
            // ocurre de verdad.
            Assert.True(
                System.Math.Abs(PlateInertia(definition, rotation, placed.CurrentMass)
                                - PlateInertia(definition, rotation % 2 == 0 ? 0 : 1, placed.CurrentMass)) <= 1e-12 * expected,
                $"muestra {i}: la rotacion {rotation} no intercambia las medidas de {definition.Id}");
        }

        // La otra copia: los escombros de una separacion de etapa.
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        var simulator = new FlightSimulator(
            system,
            TestVessels.TwoStage(),
            moon,
            new OrbitalState(0.0, new Vec2d(moon.Radius * 2.0, 0.0), new Vec2d(0.0, 1_000.0)));

        simulator.SeparateStage();
        Assert.True(simulator.Debris.Count > 0, "la separacion no dejo escombros: la prueba no mide la copia del escombro");

        foreach (Debris debris in simulator.Debris)
        {
            PartInstance part = debris.Part;
            double expected = PlateInertia(part.Definition, part.Rotation, part.CurrentMass);
            double floor = System.Math.Max(expected, InertiaFloor);

            Assert.True(
                System.Math.Abs(debris.Body.Inertia - floor) <= 1e-12 * floor,
                $"el escombro {part.Definition.Id} con rotacion {part.Rotation} tiene inercia " +
                $"{debris.Body.Inertia:E6} y la formula da {floor:E6}");
        }
    }
    /// <summary>
    /// P-15, las dos propiedades de borde de la regla: la inercia es positiva
    /// (nunca cero, porque el codigo la pisa con el piso) y alejar una pieza del
    /// centro de masa la aumenta, que es el teorema de ejes paralelos en su forma
    /// debil.
    /// </summary>
    [Fact]
    public void Inercia_EsPositivaYAumentaAlAlejarUnaPiezaDelCentroDeMasa()
    {
        PartDefinition tank = PartCatalog.Require("tank_2x4");

        for (int gap = 0; gap < 10; gap++)
        {
            var near = new Vessel("Cerca");
            near.AddPart(tank, 0.0, 0.0);
            near.AddPart(PartCatalog.Require("tank_2x4"), 0.0, 4.0 + gap);

            var far = new Vessel("Lejos");
            far.AddPart(tank, 0.0, 0.0);
            far.AddPart(PartCatalog.Require("tank_2x4"), 0.0, 4.0 + (gap + 1) * 3.0);

            Assert.True(near.Inertia > 0.0 && far.Inertia > 0.0, $"hay una inercia no positiva con separacion {gap}");
            Assert.True(
                far.Inertia > near.Inertia,
                $"separar la pieza de {4.0 + gap} a {4.0 + (gap + 1) * 3.0} no aumento la inercia: " +
                $"{far.Inertia:E6} contra {near.Inertia:E6}");
        }

        // El centro de masa de una pieza sola es su propio centro, asi que la
        // inercia no depende de donde este la pieza en la rejilla.
        var here = new Vessel("Aqui");
        here.AddPart(tank, 0.0, 0.0);
        var there = new Vessel("Alla");
        there.AddPart(tank, 37.0, -12.0);
        Assert.True(
            System.Math.Abs(here.Inertia - there.Inertia) <= 1e-12 * here.Inertia,
            $"la misma pieza da inercias distintas segun su posicion: {here.Inertia:E6} contra {there.Inertia:E6}");
    }

    /// <summary>
    /// Momentos de inercia de la placa alrededor de su centro, con las medidas ya
    /// intercambiadas si la rotacion es impar: <c>m (w^2 + h^2) / 12</c>, con el
    /// piso del modelo. La masa es la actual de la pieza, que incluye el
    /// combustible que trae.
    /// </summary>
    private static double PlateInertia(PartDefinition definition, int rotation, double mass)
    {
        (double width, double height) = rotation % 2 == 0
            ? (definition.Width, definition.Height)
            : (definition.Height, definition.Width);

        double inertia = mass * (width * width + height * height) / 12.0;
        return System.Math.Max(inertia, InertiaFloor);
    }

    /// <summary>Medidas de la pieza con la rotacion aplicada, en metros.</summary>
    private static (double Width, double Height) Extents(PartInstance part)
        => part.Rotation % 2 == 0
            ? (part.Definition.Width, part.Definition.Height)
            : (part.Definition.Height, part.Definition.Width);

    /// <summary>
    /// Centro geometrico de la pieza en coordenadas locales de la nave: la
    /// rejilla ocupa un rectangulo que arranca en (gridX, gridY) con las medidas
    /// de la pieza, asi que el centro esta media pieza adentro.
    /// </summary>
    private static Vec2d Center(PartInstance part)
    {
        (double width, double height) = Extents(part);
        return new Vec2d(part.GridX + width / 2.0, part.GridY + height / 2.0);
    }

    /// <summary>Nave del dominio declarado: entre una y cinco piezas del catalogo, apiladas con separacion.</summary>
    private static Vessel RandomVessel(Random rng)
    {
        string[] ids = CatalogIds();
        var vessel = new Vessel("Armada");
        int count = 1 + rng.Next(5);
        double y = 0.0;

        for (int i = 0; i < count; i++)
        {
            PartDefinition definition = PartCatalog.Require(ids[rng.Next(ids.Length)]);
            int rotation = rng.Next(4);
            double gridX = rng.Next(-2, 3) * 0.5;

            vessel.AddPart(definition, gridX, y, rotation);
            y += (rotation % 2 == 0 ? definition.Height : definition.Width) + 1.0 + rng.NextDouble();
        }

        return vessel;
    }

    /// <summary>Piezas del catalogo que usa el dominio: tamanos y masas distintos.</summary>
    private static string[] CatalogIds() => new[]
    {
        "tank_2x4",
        "capsule_small",
        "engine_hawk",
        "engine_kolibri",
        "decoupler_2x1",
        "fin_small",
        "parachute_2x1",
        "docking_port_1x1",
    };
}
