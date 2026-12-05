using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el encuadre del mapa del sistema: que todos los cuerpos entren en
/// pantalla, que el centro sea el correcto y que la escala no se rompa con
/// sistemas degenerados.
/// </summary>
public class SystemMapFrameTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    [Fact]
    public void TodosLosCuerposEntranEnPantalla()
    {
        const double width = 1280;
        const double height = 720;

        var frame = new SystemMapFrame(World, 0, width, height);
        double half = System.Math.Min(width, height) * 0.5;

        foreach (var body in World.Bodies)
        {
            double pixels = (frame.PositionOf(body).Magnitude + body.Radius) * frame.Scale;
            Assert.True(pixels <= half + 1e-6, $"{body.CodeName}: {pixels:0.0} px de {half:0.0}");
        }
    }

    /// <summary>
    /// El extremo se mide hasta el borde del cuerpo, no hasta su centro.
    ///
    /// En el sistema de fabrica el radio del cuerpo mas lejano es del orden de
    /// 1e-6 de su semieje, y la asercion en pixeles lo cancela contra la misma
    /// <see cref="SystemMapFrame.Scale"/>: la clausula del borde desaparece. Por
    /// eso se usa un sistema sintetico donde el radio es comparable a la
    /// distancia, y se afirma <see cref="SystemMapFrame.FarthestRadius"/> con el
    /// valor exacto escrito a mano.
    /// </summary>
    [Fact]
    public void ElExtremoSeMideHastaElBordeDelCuerpo()
    {
        var synthetic = new SolarSystem { Name = "Sintetico" };
        CelestialBody sun = synthetic.Add("Sol", 1_000_000.0, 100.0);
        CelestialBody rock = synthetic.Add("Roca", 800_000.0, 1.0);
        rock.Parent = sun;
        rock.Orbit = ConicOrbit.Circular(2_000_000.0, sun.Mass);
        synthetic.Seal();

        var frame = new SystemMapFrame(synthetic, 0, 1280, 720);

        // 2 000 000 m del centro al centro de la roca, mas 800 000 m de radio:
        // su borde queda a 2 800 000 m, por fuera del radio del Sol (1 000 000 m).
        Assert.Equal(2_800_000.0, frame.FarthestRadius, 3);
    }

    /// <summary>
    /// El margen del encuadre se ve como pixeles libres en el borde: el cuerpo
    /// mas lejano no queda pegado al borde de la pantalla.
    ///
    /// La cifra se escribe a mano para que el margen no quede escondido en una
    /// constante relativa que absorba cualquier cambio de geometria.
    /// </summary>
    [Fact]
    public void ElMargenQuedaEnPixelesLibres()
    {
        const double width = 1280;
        const double height = 720;
        const double minimoLibre = 24.0; // borde exigido, escrito a mano

        double half = System.Math.Min(width, height) * 0.5; // 360 px de medio lado
        var frame = new SystemMapFrame(World, 0, width, height);
        double libre = half - frame.FarthestRadius * frame.Scale;

        Assert.True(libre >= minimoLibre,
            $"el cuerpo mas lejano deja {libre:0.0} px libres de {half:0.0}");

        // El margen se pide desde afuera y sobresale tal cual en pixeles: el
        // 10 % de 360 px son 36 px, sin que la geometria del sistema los absorba.
        var diezPorCiento = new SystemMapFrame(World, 0, width, height, margin: 0.10);

        Assert.Equal(half * 0.10, half - diezPorCiento.FarthestRadius * diezPorCiento.Scale, 3);
    }

    /// <summary>
    /// Ampliar el lado largo del viewport no cambia la escala: el encuadre mide
    /// con el lado menor y nada mas. Es la garantia de que un circulo se dibuja
    /// como un circulo (ver el comentario de <see cref="SystemMapFrame"/>).
    /// </summary>
    [Fact]
    public void AgrandarElLadoLargo_NoCambiaLaEscala()
    {
        // Las tres ventanas tienen 720 px de lado menor, asi que la cuenta usa
        // los mismos operandos y el resultado tiene que ser identico.
        double cuadrada = new SystemMapFrame(World, 0, 720, 720).Scale;
        double ancha = new SystemMapFrame(World, 0, 1920, 720).Scale;
        double alta = new SystemMapFrame(World, 0, 720, 1920).Scale;

        Assert.Equal(cuadrada, ancha);
        Assert.Equal(cuadrada, alta);
    }

    /// <summary>
    /// Con una ventana ancha el mapa sigue siendo cuadrado y centrado: la escala
    /// sale del lado menor y las franjas laterales quedan vacias a proposito.
    ///
    /// El motivo es geometrico. El mapa dibuja orbitas circulares; escalar cada
    /// eje con su propio lado convertiria esos circulos en elipses de 2,67:1
    /// (1920/720), y una elipse falsa no sirve para juzgar una transferencia.
    /// Se prefiere un circulo rodeado de franjas a un circulo estirado.
    /// </summary>
    [Fact]
    public void VentanaAncha_ElMapaSigueSiendoCuadradoYCentrado()
    {
        const double width = 1920;
        const double height = 720;

        var frame = new SystemMapFrame(World, 0, width, height);

        // Caja cuadrada en pixeles: 331,2 px, la mitad util del alto.
        double medioUtil = height * 0.5 * (1.0 - SystemMapFrame.DefaultMargin);
        Assert.Equal(medioUtil, frame.FarthestRadius * frame.Scale, 6);

        // Las franjas laterales quedan vacias: 960 - 331,2 = 628,8 px por lado.
        double franjaLateral = width * 0.5 - frame.FarthestRadius * frame.Scale;
        Assert.True(franjaLateral >= 600.0, $"la franja lateral es de {franjaLateral:0.0} px");

        Assert.True(frame.PositionOf(frame.Focus).Magnitude < 1.0, "el foco no queda en el centro");
        AfirmarQueTodoEntraEnElCuadrado(frame, medioUtil);
    }

    /// <summary>
    /// El caso espejado: con una ventana alta la escala sale del ancho y las
    /// franjas vacias quedan arriba y abajo, tambien por la forma del circulo.
    /// </summary>
    [Fact]
    public void VentanaAlta_ElMapaSigueSiendoCuadradoYCentrado()
    {
        const double width = 720;
        const double height = 1920;

        var frame = new SystemMapFrame(World, 0, width, height);

        // Caja cuadrada en pixeles: 331,2 px, la mitad util del ancho.
        double medioUtil = width * 0.5 * (1.0 - SystemMapFrame.DefaultMargin);
        Assert.Equal(medioUtil, frame.FarthestRadius * frame.Scale, 6);

        // Las franjas quedan arriba y abajo: 960 - 331,2 = 628,8 px por lado.
        double franjaVertical = height * 0.5 - frame.FarthestRadius * frame.Scale;
        Assert.True(franjaVertical >= 600.0, $"la franja vertical es de {franjaVertical:0.0} px");

        Assert.True(frame.PositionOf(frame.Focus).Magnitude < 1.0, "el foco no queda en el centro");
        AfirmarQueTodoEntraEnElCuadrado(frame, medioUtil);
    }

    /// <summary>
    /// Todo lo encuadrado entra en el cuadrado del lado menor, con su radio y
    /// medido en forma radial: lo que se conserva es la forma del circulo.
    ///
    /// Se afirma sobre el nivel que dibuja el mapa -el foco y sus hijos
    /// directos- y no sobre el sistema entero: con foco en un cuerpo los nietos
    /// quedan fuera por disenio (ver <see cref="ConFocoEnUnCuerpo_EncuadraSusHijos"/>).
    /// </summary>
    private static void AfirmarQueTodoEntraEnElCuadrado(SystemMapFrame frame, double medioUtil)
    {
        Assert.True(frame.Focus.Radius * frame.Scale <= medioUtil + 1e-6,
            $"{frame.Focus.CodeName}: el foco se sale del cuadrado");

        foreach (var body in World.Bodies)
        {
            if (body.Parent != frame.Focus)
            {
                continue;
            }

            double pixels = (frame.PositionOf(body).Magnitude + body.Radius) * frame.Scale;
            Assert.True(pixels <= medioUtil + 1e-6,
                $"{body.CodeName}: {pixels:0.0} px de {medioUtil:0.0}");
        }
    }

    [Fact]
    public void ElCentroEsLaRaizDelSistema()
    {
        var frame = new SystemMapFrame(World, 0, 800, 600);

        Assert.True(frame.Center.IsApproximately(World.Root.SolarSystemPosition(0), 1.0));
        Assert.True(frame.PositionOf(World.Root).Magnitude < 1.0);
    }

    [Fact]
    public void LasPosicionesCoincidenConElSistemaSolar()
    {
        const double time = 12_345.0;
        var frame = new SystemMapFrame(World, time, 800, 600);

        foreach (var body in World.Bodies)
        {
            Vec2d expected = body.SolarSystemPosition(time) - frame.Center;
            Assert.True(frame.PositionOf(body).IsApproximately(expected, 1.0), body.CodeName);
        }
    }

    [Fact]
    public void LaEscalaEsPositivaYFinita()
    {
        var frame = new SystemMapFrame(World, 0, 800, 600);

        Assert.True(frame.Scale > 0);
        Assert.True(double.IsFinite(frame.Scale));
        Assert.True(frame.FarthestRadius > 0);
    }

    [Fact]
    public void ElRadioEnPantalla_EsMayorParaCuerposMayores()
    {
        float sun = SystemMapFrame.PixelRadius(World.Require("Sun"));
        float earth = SystemMapFrame.PixelRadius(World.Require("Earth"));
        float moon = SystemMapFrame.PixelRadius(World.Require("Moon"));

        Assert.True(sun > earth);
        Assert.True(earth > moon);
        Assert.True(moon >= 2.0f);
        Assert.True(sun <= 16.0f);
    }

    [Fact]
    public void SistemaDeUnSoloCuerpo_NoRompeLaEscala()
    {
        var single = new SolarSystem { Name = "Solo" };
        single.Add("Sun", 1_000_000.0, 100.0);
        single.Seal();

        var frame = new SystemMapFrame(single, 0, 800, 600);

        Assert.True(frame.Scale > 0);
        Assert.True(double.IsFinite(frame.Scale));
        Assert.True(frame.PositionOf(single.Root).Magnitude < 1.0);
    }

    [Fact]
    public void ViewportVacio_NoProduceEscalaInvalida()
    {
        var frame = new SystemMapFrame(World, 0, 0, 0);

        Assert.True(frame.Scale > 0);
        Assert.True(double.IsFinite(frame.Scale));
    }

    [Fact]
    public void ConFocoEnUnCuerpo_EncuadraSusHijos()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");

        var frame = new SystemMapFrame(World, 0, 1280, 720, focus: earth);

        Assert.Same(earth, frame.Focus);
        Assert.True(frame.PositionOf(earth).Magnitude < 1.0, "el foco queda en el centro");

        double moonPixels = (frame.PositionOf(moon).Magnitude + moon.Radius) * frame.Scale;
        Assert.True(moonPixels <= 360.0 + 1e-6, $"la Luna queda a {moonPixels:0} px");

        // Y no encuadra el sistema entero: Neptuno queda fuera de cuadro.
        double neptunePixels = frame.PositionOf(World.Require("Neptune")).Magnitude * frame.Scale;
        Assert.True(neptunePixels > 360.0);
    }

    [Fact]
    public void FocoLejano_NoPierdeMetrosNiVelocidadPorCancelarElAncestro()
    {
        // Prueba deliberadamente fuera de la escala del catálogo. La órbita
        // local está dentro de la precisión del double, pero no la suma con
        // una posición absoluta a 1e18 m.
        var root = new CelestialBody("Raíz", 1e8, 100);
        var planet = new CelestialBody("Planeta", 10, 10)
        {
            Parent = root, Orbit = ConicOrbit.Circular(1e18, root.Mass)
        };
        var moon = new CelestialBody("Luna", 1, 1)
        {
            Parent = planet, Orbit = ConicOrbit.Circular(40, planet.Mass)
        };
        var local = moon.Orbit!.PositionAt(0);
        Assert.Equal(Vec2d.Zero, moon.SolarSystemPosition(0) - planet.SolarSystemPosition(0));
        Assert.Equal(local, moon.PositionRelativeTo(planet, 0));
        Assert.Equal(-local, planet.PositionRelativeTo(moon, 0));
        Assert.Equal(moon.Orbit.VelocityAt(0), moon.VelocityRelativeTo(planet, 0));
        Assert.Equal(Vec2d.Zero, moon.PositionRelativeTo(moon, 0));
        Assert.Equal(Vec2d.Zero, moon.VelocityRelativeTo(moon, 0));
    }

    [Fact]
    public void MarcosDelCatalogo_CoincidenYConservanAntisimetria()
    {
        const double time = 123_456;
        foreach (var a in World.Bodies)
        foreach (var b in World.Bodies)
        {
            Vec2d expected = a.SolarSystemPosition(time) - b.SolarSystemPosition(time);
            Vec2d actual = a.PositionRelativeTo(b, time);
            Assert.True(actual.IsApproximately(expected, .01), $"{a.CodeName}/{b.CodeName}");
            Assert.True(actual.IsApproximately(-b.PositionRelativeTo(a, time), .01));
            Vec2d expectedVelocity = a.SolarSystemVelocity(time) - b.SolarSystemVelocity(time);
            Assert.True(a.VelocityRelativeTo(b, time).IsApproximately(expectedVelocity, 1e-6));
        }
    }

    [Fact]
    public void ElMapaCambiaConElTiempo()
    {
        var atZero = new SystemMapFrame(World, 0, 800, 600);
        var later = new SystemMapFrame(World, 86_400, 800, 600);

        var earth = World.Require("Earth");
        double moved = (later.PositionOf(earth) - atZero.PositionOf(earth)).Magnitude;

        Assert.True(moved > 1.0, $"la Tierra deberia haberse movido, se movio {moved:0} m");
    }
}
