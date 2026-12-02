using Ors.Core.Numerics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el sistema solar: jerarquia, esferas de influencia, atmosferas,
/// terreno determinista y rotacion de los cuerpos.
/// </summary>
public class WorldTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    [Fact]
    public void SistemaSolarPorDefecto_TieneCuarentaCuerpos()
    {
        var system = Default;

        Assert.Equal(40, system.Bodies.Count);
        Assert.Equal("Sun", system.Root.CodeName);
    }

    [Fact]
    public void Tierra_OrbitaElSolConVelocidadCoherente()
    {
        var system = Default;
        var earth = system.Require("Earth");

        double speed = earth.Orbit!.VelocityAt(0).Magnitude;

        // v = sqrt(mu/a) con a = 7.48e9 m da unos 6.3 km/s.
        Assert.InRange(speed, 6_000.0, 6_700.0);
        Assert.True(earth.Orbit.Period > 0);
    }

    [Fact]
    public void EsferaDeInfluenciaLunar_QuedaEntreElRadioYLaDistancia()
    {
        var system = Default;
        var moon = system.Require("Moon");

        Assert.True(moon.SphereOfInfluence > moon.Radius,
            $"SOI={moon.SphereOfInfluence:0} radio={moon.Radius:0}");
        Assert.True(moon.SphereOfInfluence < moon.Orbit!.SemiMajorAxis);
    }

    [Fact]
    public void CuerpoRaiz_TieneEsferaDeInfluenciaInfinita()
    {
        Assert.True(double.IsPositiveInfinity(Default.Root.SphereOfInfluence));
    }

    [Fact]
    public void GetBodyAt_DevuelveElCuerpoQueContieneLaPosicion()
    {
        var system = Default;
        var earth = system.Require("Earth");

        var atEarth = system.GetBodyAt(earth.SolarSystemPosition(0), 0);
        Assert.Equal("Earth", atEarth.CodeName);

        // Muy lejos de todo: gana la raiz.
        var far = system.GetBodyAt(new Vec2d(1e15, 0), 0);
        Assert.Equal("Sun", far.CodeName);
    }

    [Fact]
    public void AtmosferaTerrestre_DecaeYSeAnulaEnElBorde()
    {
        var earth = Default.Require("Earth");

        double surface = earth.AtmosphericDensity(0);
        double mid = earth.AtmosphericDensity(15_000);
        double top = earth.AtmosphericDensity(30_000);
        double above = earth.AtmosphericDensity(30_001);

        Assert.Equal(0.005 * (1 - System.Math.Exp(-10)), surface, 9);
        Assert.True(mid > 0 && mid < surface);
        Assert.Equal(0.0, top, 12);
        Assert.Equal(0.0, above, 12);
    }

    [Fact]
    public void CuerposSinAtmosfera_NoTienenDensidad()
    {
        var moon = Default.Require("Moon");

        Assert.False(moon.HasAtmosphere);
        Assert.Equal(0.0, moon.AtmosphericDensity(0), 12);
        Assert.False(moon.IsInsideAtmosphere(new Vec2d(moon.Radius, 0)));
    }

    [Fact]
    public void Gravedad_SigueLaLeyDelCuadradoInverso()
    {
        var earth = Default.Require("Earth");

        Assert.Equal(9.8, earth.GravityAtRadius(earth.Radius), 6);

        double doubleRadius = earth.GravityAtRadius(earth.Radius * 2.0);
        Assert.Equal(9.8 / 4.0, doubleRadius, 6);

        // El vector apunta hacia el centro.
        var vector = earth.GravityAt(new Vec2d(earth.Radius, 0));
        Assert.True(vector.X < 0);
        Assert.Equal(0.0, vector.Y, 9);
    }

    [Fact]
    public void Terreno_EsDeterministaEntreInstancias()
    {
        var a = new TerrainGenerator("Earth", 2000);
        var b = new TerrainGenerator("Earth", 2000);

        foreach (double angle in new[] { 0.0, 0.7, 2.1, 4.4, 6.0 })
        {
            Assert.Equal(a.HeightAtAngle(angle), b.HeightAtAngle(angle), 12);
        }
    }

    [Fact]
    public void Terreno_QuedaDentroDelRangoYVaríaConElAngulo()
    {
        var terrain = new TerrainGenerator("Earth", 2000);

        var heights = new List<double>();
        for (int i = 0; i < 64; i++)
        {
            double h = terrain.HeightAtAngle(i * System.Math.Tau / 64.0);
            Assert.InRange(h, 0.0, 2000.0);
            heights.Add(h);
        }

        Assert.True(heights.Max() - heights.Min() > 200, "el terreno deberia tener relieve visible");
    }

    [Fact]
    public void Terreno_DistintosCuerposTienenDistintoRelieve()
    {
        var earth = new TerrainGenerator("Earth", 2000);
        var moon = new TerrainGenerator("Moon", 2000);

        double different = 0;
        for (int i = 0; i < 32; i++)
        {
            double angle = i * System.Math.Tau / 32.0;
            different += System.Math.Abs(earth.HeightAtAngle(angle) - moon.HeightAtAngle(angle));
        }

        Assert.True(different > 1.0);
    }

    [Fact]
    public void Rotacion_RecorreUnaVueltaEnUnPeriodo()
    {
        var earth = Default.Require("Earth");

        double start = earth.RotationAt(0);
        double half = earth.RotationAt(earth.RotationPeriod * 0.5);
        double full = earth.RotationAt(earth.RotationPeriod);

        Assert.Equal(start, full, 6);
        Assert.Equal(System.Math.PI, System.Math.Abs(MathUtil.AngleDifference(start, half)), 6);
    }

    /// <summary>
    /// Fija el angulo de superficie en instantes concretos: el inicial mas el
    /// tiempo recorrido sobre el periodo, normalizado a una vuelta. Lo que ata
    /// es que el angulo dependa de los dos datos del cuerpo -el inicial y el
    /// tiempo-, no solo del tiempo: sin <see cref="CelestialBody.InitialRotation"/>
    /// la superficie arrancaria siempre en cero.
    /// </summary>
    [Fact]
    public void Rotacion_FijaElAnguloEnDosInstantes()
    {
        var system = Default;
        var earth = system.Require("Earth");

        // Periodo 43 200 s. Se le pone un angulo inicial distinto de cero para
        // que la suma se vea: a 32 400 s van 3/4 de vuelta y a 54 000 s una y
        // cuarto, que da 1/4 despues de dar la vuelta entera.
        earth.InitialRotation = 0.5;

        Assert.Equal(43_200.0, earth.RotationPeriod, 9);
        Assert.Equal(0.5, earth.RotationAt(0.0), 9);
        Assert.Equal(5.212388980, earth.RotationAt(32_400.0), 9);
        Assert.Equal(2.070796327, earth.RotationAt(54_000.0), 9);
    }

    /// <summary>
    /// Un periodo negativo es rotacion retrograda, no ausencia de rotacion: el
    /// signo lleva el sentido, igual que en el arrastre atmosferico, que gira el
    /// aire al reves cuando el periodo es negativo (<c>FlightSimulator</c>). Venus
    /// del sistema por defecto es retrogrado, y el angulo tiene que avanzar al
    /// lado contrario del de la Tierra.
    /// </summary>
    [Fact]
    public void Rotacion_RetrogradaGiraEnSentidoContrario()
    {
        var venus = Default.Require("Venus");

        Assert.Equal(-20_995_200.0, venus.RotationPeriod, 9);
        Assert.Equal(0.0, venus.InitialRotation, 9);

        // Un cuarto de vuelta de tiempo recorrido deja la superficie a -90
        // grados, que normalizado es 3/4 de vuelta.
        double quarter = System.Math.Abs(venus.RotationPeriod) * 0.25;
        double angle = venus.RotationAt(quarter);

        Assert.Equal(System.Math.Tau * 0.75, angle, 6);
        Assert.Equal(-System.Math.PI / 2, MathUtil.AngleDifference(venus.InitialRotation, angle), 6);

        // Al completar la vuelta retrograda vuelve al angulo inicial.
        Assert.Equal(venus.InitialRotation, venus.RotationAt(System.Math.Abs(venus.RotationPeriod)), 6);
    }

    /// <summary>
    /// Periodo exactamente cero es la unica forma de decir "no rota": el Sol y
    /// los asteroides de la referencia lo declaran asi. La superficie queda fija en
    /// el angulo inicial para cualquier instante.
    /// </summary>
    [Fact]
    public void Rotacion_PeriodoCeroMantieneLaSuperficieFija()
    {
        var sun = Default.Require("Sun");
        sun.InitialRotation = 1.25;

        Assert.Equal(0.0, sun.RotationPeriod, 9);
        Assert.Equal(1.25, sun.RotationAt(0.0), 9);
        Assert.Equal(1.25, sun.RotationAt(86_400.0), 9);
        Assert.Equal(1.25, sun.RotationAt(1_000_000_000.0), 9);
    }

    [Fact]
    public void CuerposOrdenadosPorProfundidad_EmpiezanEnLaRaiz()
    {
        var ordered = Default.BodiesByDepth().ToList();

        Assert.Equal("Sun", ordered[0].CodeName);
        Assert.True(SolarSystem.Depth(Default.Require("Moon")) > SolarSystem.Depth(Default.Require("Earth")));
    }

    /// <summary>
    /// Entre hermanos manda el orden de declaracion, no el alfabetico. La
    /// consulta alimenta el dibujo del mapa, y donde dos hermanos se solapan
    /// quien va ultimo queda encima: desempatar por nombre cambiaba el disco
    /// visible en la vista heliocentrica, donde Tierra, Venus y Mercurio se
    /// tapan entre si. Se fijan las dos listas que dibuja el renderer.
    /// </summary>
    [Fact]
    public void CuerposOrdenadosPorProfundidad_ConservanElOrdenDeDeclaracionEntreHermanos()
    {
        var system = Default;

        // Vista heliocentrica: los planetas del Sol.
        Assert.Equal(
            new[] { "Earth", "Venus", "Mercury", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Ceres" },
            system.BodiesByDepth()
                .Where(body => body.Parent == system.Root)
                .Select(body => body.CodeName));

        // Vista de las lunas de Jupiter: el desempate alfabetico ponia a
        // Callisto primero y a Io cuarto.
        Assert.Equal(
            new[] { "Io", "Europa", "Ganymede", "Callisto", "Thebe" },
            system.BodiesByDepth()
                .Where(body => body.Parent == system.Require("Jupiter"))
                .Select(body => body.CodeName));
    }

    /// <summary>
    /// La consulta ordena por profundidad y no por el orden en que se agregaron
    /// los cuerpos. Un sistema armado con la luna antes de su planeta tiene que
    /// salir igual con el planeta primero: es lo que hace que el dibujo no tape
    /// la luna con el planeta, sin depender de como se construyo el sistema.
    /// </summary>
    [Fact]
    public void CuerposOrdenadosPorProfundidad_PonenElPadreAntesAunqueSeAgregueDespues()
    {
        var system = new SolarSystem();
        var moon = system.Add("Moon", 1_000.0, 1.0);
        var earth = system.Add("Earth", 10_000.0, 9.8);
        moon.Parent = earth;
        system.Seal();

        var ordered = system.BodiesByDepth().Select(body => body.CodeName);

        Assert.Equal(new[] { "Earth", "Moon" }, ordered);
        Assert.Equal(new[] { "Moon", "Earth" }, system.Bodies.Select(body => body.CodeName));
    }

    [Fact]
    public void RutaHaciaLaRaiz_IncluyeTodosLosAncestros()
    {
        var system = Default;
        var path = SolarSystem.PathToRoot(system.Require("Moon"));

        Assert.Equal(3, path.Count);
        Assert.Equal("Sun", path[0].CodeName);
        Assert.Equal("Earth", path[1].CodeName);
        Assert.Equal("Moon", path[2].CodeName);
    }

    [Fact]
    public void GravityAtRadius_ConRadioCeroOCercanoACero_NoDevuelveNaNNiInfinito()
    {
        var earth = Default.Require("Earth");

        double atZero = earth.GravityAtRadius(0.0);
        double atTiny = earth.GravityAtRadius(1e-9);

        Assert.True(double.IsFinite(atZero), $"GravityAtRadius(0) devolvio {atZero}");
        Assert.True(double.IsFinite(atTiny), $"GravityAtRadius(1e-9) devolvio {atTiny}");
        Assert.Equal(0.0, atZero, 12);
        Assert.Equal(0.0, atTiny, 12);
    }
}
