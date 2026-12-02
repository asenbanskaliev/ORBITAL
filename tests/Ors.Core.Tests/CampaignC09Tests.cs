using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña C-09 (riesgo R05): en <c>h = H</c>, el borde exacto de la atmósfera,
/// no hay aire y por lo tanto no hay fuerza de arrastre.
///
/// El número de la clase es el de la tarjeta «C-09 · Atmósfera en el borde del
/// arrastre» de <c>analisis/c19/C19-CAMPANAS.md</c>: los archivos
/// <c>CampaignCnnTests</c> se numeran por tarjeta y la tabla de equivalencias de
/// ese documento fija el riesgo de cada una.
///
/// **Oráculo independiente.** Tres afirmaciones con la ley y sus constantes,
/// escritas en la prueba:
/// <code>
/// rho(h) = (e^{−c·h/H} − e^{−c}) · rho_0      (con H = 30 000, rho_0 = 0,005, c = 10)
/// F(h)   = 1,5 · A · v² · rho(h)              (contra el aire relativo)
/// </code>
/// 1. <c>rho(30 000) = 0</c> exacto y <c>rho</c> nulo por encima del borde;
/// 2. <c>DragModel.Compute</c> con densidad nula devuelve fuerza y presión
///    dinámica nulas;
/// 3. en vuelo, un paso desde <c>h = H</c> deja la velocidad en
///    <c>v + g·dt</c> (ninguna componente de arrastre) y un paso desde
///    <c>h = H − 1 m</c> pierde exactamente el impulso de arrastre.
///
/// **Fixture.** La Tierra del catálogo (<c>DefaultSolarSystem.cs:164</c>) y una
/// nave de un solo tanque <c>tank_1x2</c> (<c>PartCatalog.cs:118-128</c>): masa
/// 0,5 t secas + 4,5 t de combustible = 5,0 t y área frontal 0,5 m² con el flujo
/// sobre +Y (<c>Vessel.cs:336</c>, <c>:362-363</c>). La nave vuela con velocidad
/// relativa al aire de 1000 m/s sobre el eje +Y, que es el eje del tanque: así el
/// área frontal es la del fixture y no la del costado.
///
/// **Tolerancia.** Los dos bordes exactos no llevan tolerancia: la densidad
/// resta la misma exponencial consigo misma (<c>CelestialBody.cs:73-74</c>), así
/// que el resultado es <c>+0,0</c> bit a bit, y la fuerza de arrastre se anula en
/// el corte de <c>DragModel.cs:86-89</c>, que es una comparación.
/// La identidad del paso en el borde es el redondeo de una suma, <c>1e-12</c>
/// relativa, la misma de <c>PropertyIntegratorTests.cs:90</c>.
/// La pérdida del control positivo a <c>H − 1 m</c> es <b>una diferencia de dos
/// velocidades de módulo 1050 m/s</b>, así que su piso de redondeo es
/// <c>u · 1050 = 1,2e-13 m/s</c> contra una pérdida de <c>5,676e-7 m/s</c>:
/// <c>2,05e-7</c> relativo. La tolerancia de <c>1e-5</c> deja 57× sobre el error
/// medido, que es <c>1,758e-7</c>. Una tolerancia de <c>1e-12</c> relativa no es
/// alcanzable en esa muestra —está cinco órdenes por debajo del ruido de la propia
/// resta—, y la tarjeta publicaba <c>1e-12</c> hasta que el ítem 666 la corrigió a
/// <c>1e-5</c> con esta misma cuenta al lado. El diente igual sobra: si el borde
/// dejara pasar la densidad de la superficie de la exponencial sin su término
/// constante, la pérdida sería <c>3000×</c> mayor y la desviación relativa quedaría
/// 8,5 órdenes por encima de la tolerancia.
/// </summary>
public class CampaignC09Tests
{
    /// <summary>Radio de la Tierra del juego, en metros: literal del catálogo.</summary>
    private const double RadioTierra = 314_970.0;

    /// <summary>Gravedad de superficie de la Tierra, en m/s²: literal del catálogo.</summary>
    private const double GravedadTierra = 9.8;

    /// <summary>Altura de la atmósfera de la Tierra, en metros: literal del catálogo.</summary>
    private const double AlturaAtmosfera = 30_000.0;

    /// <summary>Densidad en la superficie, en kg/m³: literal del catálogo.</summary>
    private const double DensidadSuperficie = 0.005;

    /// <summary>Factor de caída de la exponencial: literal del catálogo.</summary>
    private const double Curva = 10.0;

    /// <summary>Área frontal del <c>tank_1x2</c> con el flujo sobre +Y: 0,5 · 1 m.</summary>
    private const double AreaFrontal = 0.5;

    /// <summary>Masa cargada del <c>tank_1x2</c>: 0,5 t secas + 4,5 t de combustible.</summary>
    private const double Masa = 5.0;

    /// <summary>Velocidad de la nave relativa al aire, sobre el eje +Y del tanque.</summary>
    private const double VelocidadRelativa = 1000.0;

    /// <summary>
    /// Paso de integración documentado. Se pide exactamente este valor para que
    /// el tope del simulador no decida el dt
    /// (<c>FlightSimulator.cs:533</c>).
    /// </summary>
    private const double Paso = 0.05;

    /// <summary>Tolerancia de la identidad del paso libre de arrastre, relativa a |v|.</summary>
    private const double ToleranciaPasoLibre = 1e-12;

    /// <summary>
    /// Tolerancia de la pérdida del control positivo, relativa a la pérdida. Ver
    /// la cuenta del comentario de la clase: 49× sobre el piso de cancelación.
    /// </summary>
    private const double ToleranciaPerdida = 1e-5;

    /// <summary>
    /// R05: la fuerza de arrastre es nula en el borde exacto de la atmósfera y
    /// reaparece con la ley de densidad un metro por debajo.
    /// </summary>
    [Fact]
    public void Arrastre_EnElBordeDeLaAtmosfera_EsNuloYVuelveAlMetroDeAntes()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();
        CelestialBody tierra = sistema.Require("Earth");

        // El fixture tiene que ser el de la tarjeta: si el catálogo cambia, el
        // rojo lo dice acá y no se lee como un defecto del arrastre.
        Assert.Equal(RadioTierra, tierra.Radius);
        Assert.Equal(GravedadTierra, tierra.SurfaceGravity);
        Assert.True(tierra.Atmosphere is not null, "la Tierra del catálogo no declara atmósfera");
        Assert.Equal(AlturaAtmosfera, tierra.Atmosphere!.Height);
        Assert.Equal(DensidadSuperficie, tierra.Atmosphere.SurfaceDensity);
        Assert.Equal(Curva, tierra.Atmosphere.Curve);

        double radioBorde = RadioTierra + AlturaAtmosfera;
        double mu = GravedadTierra * RadioTierra * RadioTierra;

        // --- 1. El borde es cero exacto, y fuera del intervalo también --------
        double densidadBorde = tierra.AtmosphericDensity(AlturaAtmosfera);
        Assert.Equal(0.0, densidadBorde);
        Assert.Equal(0.0, tierra.AtmosphericDensity(AlturaAtmosfera + 1.0));
        Assert.Equal(0.0, tierra.AtmosphericDensity(AlturaAtmosfera * 10.0));

        // --- 2. Con densidad nula la cadena de arrastre devuelve None --------
        DragResult nulo = DragModel.Compute(new Vec2d(0.0, 5000.0), densidadBorde, AreaFrontal);
        Assert.Equal(Vec2d.Zero, nulo.Force);
        Assert.Equal(0.0, nulo.DynamicPressure);

        // --- 3a. En vuelo, un paso desde h = H no tiene arrastre ------------
        FlightSimulator enBorde = Crear(sistema, tierra, radioBorde, out Vessel naveBorde, out Vec2d velocidadBorde);

        Assert.Equal(0.0, enBorde.AirDensity);
        Assert.False(enBorde.Sandbox.NoAtmosphericDrag, "el fixture tiene el arrastre apagado por sandbox");
        Assert.True(
            System.Math.Abs(naveBorde.FrontalArea(Vec2d.Up) - AreaFrontal) <= 1e-12 * AreaFrontal,
            $"el área frontal del fixture es {naveBorde.FrontalArea(Vec2d.Up):E6} m² y la tarjeta declara {AreaFrontal}");
        Assert.Equal(Masa, naveBorde.TotalMass);

        enBorde.AdvancePhysics(Paso);

        Assert.Same(tierra, enBorde.CurrentBody);
        Assert.Equal(FlightMode.Physics, enBorde.Mode);

        Vec2d gravedad = new(-mu / (radioBorde * radioBorde), 0.0);
        Vec2d esperadaSinArrastre = new(
            velocidadBorde.X + gravedad.X * Paso,
            velocidadBorde.Y + gravedad.Y * Paso);
        double errorPaso = (enBorde.RigidBody.Velocity - esperadaSinArrastre).Magnitude / velocidadBorde.Magnitude;

        Assert.True(
            errorPaso <= ToleranciaPasoLibre,
            $"a h = H el paso cambió la velocidad más que la gravedad: medida {enBorde.RigidBody.Velocity} " +
            $"contra v + g·dt = {esperadaSinArrastre} ({errorPaso:E3} relativo, tolerancia {ToleranciaPasoLibre:E1}); " +
            $"rho(H)={densidadBorde:E3} kg/m³");

        // --- 3b. Control positivo: a h = H − 1 m la pérdida es la de la ley --
        double alturaControl = AlturaAtmosfera - 1.0;
        FlightSimulator bajoElBorde = Crear(sistema, tierra, RadioTierra + alturaControl, out _, out Vec2d velocidadControl);

        double densidadControl = bajoElBorde.AirDensity;
        double densidadEsperada = (System.Math.Exp(-Curva * (alturaControl / AlturaAtmosfera)) - System.Math.Exp(-Curva))
                                  * DensidadSuperficie;
        Assert.True(densidadControl > 0.0, $"a h = H − 1 m la densidad es {densidadControl:E3}: no hay control positivo");
        Assert.True(
            System.Math.Abs(densidadControl - densidadEsperada) <= 1e-12 * densidadEsperada,
            $"densidad del simulador {densidadControl:E15} contra la ley {densidadEsperada:E15} kg/m³ a h = H − 1 m");

        bajoElBorde.AdvancePhysics(Paso);
        Assert.Equal(FlightMode.Physics, bajoElBorde.Mode);

        // La gravedad no tiene componente Y en este montaje (la posición está
        // sobre el eje X), así que el eje Y mide arrastre puro.
        double perdidaMedida = velocidadControl.Y - bajoElBorde.RigidBody.Velocity.Y;
        double perdidaEsperada = 1.5 * AreaFrontal * VelocidadRelativa * VelocidadRelativa * densidadEsperada / Masa * Paso;
        double errorPerdida = System.Math.Abs(perdidaMedida - perdidaEsperada) / perdidaEsperada;

        Assert.True(
            perdidaMedida > 0.0,
            $"a h = H − 1 m la nave no perdió velocidad por arrastre: Δv={perdidaMedida:E6} m/s");

        Assert.True(
            errorPerdida <= ToleranciaPerdida,
            $"pérdida medida {perdidaMedida:E15} m/s contra 1,5·A·v²·rho·dt/m = {perdidaEsperada:E15} m/s " +
            $"({errorPerdida:E3} relativo, tolerancia {ToleranciaPerdida:E1}) con A={AreaFrontal} m², " +
            $"v={VelocidadRelativa} m/s, rho={densidadEsperada:E15} kg/m³, m={Masa} t y dt={Paso} s");
    }

    /// <summary>
    /// Monta la nave del fixture —un solo <c>tank_1x2</c>— en la posición
    /// <c>(radio, 0)</c> con velocidad sobre +Y: la componente de co-rotación del
    /// aire en ese punto más <see cref="VelocidadRelativa"/>. Así la velocidad
    /// relativa al aire apunta al eje +Y del tanque y el área frontal es
    /// <see cref="AreaFrontal"/>.
    /// </summary>
    private static FlightSimulator Crear(
        SolarSystem sistema,
        CelestialBody cuerpo,
        double radio,
        out Vessel nave,
        out Vec2d velocidad)
    {
        nave = new Vessel("Tanque");
        nave.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);

        // Co-rotación del aire en (radio, 0): el vector del cuerpo que gira,
        // w = Tau / período, es (0, w · radio). No se llama a la clase que la
        // calcula: la ley se escribe en la prueba.
        double aire = (System.Math.Tau / cuerpo.RotationPeriod) * radio;
        velocidad = new Vec2d(0.0, aire + VelocidadRelativa);

        return new FlightSimulator(
            sistema,
            nave,
            cuerpo,
            new OrbitalState(0.0, new Vec2d(radio, 0.0), velocidad));
    }
}
