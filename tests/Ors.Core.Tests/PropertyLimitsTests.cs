using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «limites» de C14 (item 582): los umbrales declarados son bordes, no
/// promedios (P-17, R09).
///
/// Cada umbral esperado es un literal de la especificacion y no la constante del
/// codigo: si la prueba leyera <c>ConicOrbit</c> o <c>ThermalModel</c>, una
/// mutacion de la constante moveria los dos lados de la comparacion y el verde se
/// mantendria (el diente corto del item 270).
///
/// Se cubren cuatro umbrales con los dos lados ejercitados en la misma muestra:
/// <list type="number">
/// <item>banda de la parabola: <c>|e - 1| &lt; 1e-9</c> rechaza
/// (<c>propiedades.md</c> §8);</item>
/// <item>calor: por debajo de 250 m/s el equilibrio es cero (fila 17 de la referencia);</item>
/// <item>arrastre: por debajo de 0,01 m/s de rapidez relativa no hay fuerza
/// (<c>propiedades.md</c> §8);</item>
/// <item>paracaidas: el 20 % de la altura maxima de despliegue es el paso de media
/// a apertura total y el limite es estricto (fila de <c>maxDeployHeight</c> del
/// la referencia).</item>
/// </list>
/// </summary>
public class PropertyLimitsTests
{
    /// <summary>Media anchura de la banda de la parabola: 1e-9 (propiedades.md §8).</summary>
    private const double ParabolaBand = 1e-9;

    /// <summary>Velocidad minima de calentamiento: 250 m/s (analisis/AERO-TERMICA.md, fila 17).</summary>
    private const double MinHeatVelocity = 250.0;

    /// <summary>Rapidez relativa por debajo de la cual no hay arrastre: 0,01 m/s (propiedades.md §8).</summary>
    private const double MinDragSpeed = 0.01;

    /// <summary>Altura maxima de despliegue de referencia del paracaidas: 2500 m (la referencia del modulo).</summary>
    private const double ParachuteMaxHeight = 2_500.0;

    /// <summary>Fraccion de esa altura en la que se completa la apertura: 0,2 (la referencia del modulo).</summary>
    private const double FullOpenFraction = 0.2;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>Parametro gravitacional de la Tierra del juego: mu = 9,8 R^2 con R = 314970 m.</summary>
    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;

    /// <summary>Radio de la Tierra del juego, en metros.</summary>
    private const double EarthR = 314_970.0;

    /// <summary>
    /// P-17, banda de la parabola: un estado con <c>|e - 1|</c> por dentro de la
    /// banda se rechaza y con la misma geometria por fuera se acepta. El margen del
    /// lado aceptado es del 1 % sobre el borde, muy por encima del redondeo con el
    /// que se construye la excentricidad.
    /// </summary>
    [Fact]
    public void BandaParabolica_RechazaDentroYAceptaFueraDelBorde()
    {
        var rng = new Random(20261210);

        for (int i = 0; i < Samples; i++)
        {
            double periapsis = EarthR * (1.1 + 2.0 * rng.NextDouble());
            int side = rng.Next(2) == 0 ? -1 : 1;
            string where = $"muestra {i} rp={periapsis:E6} m lado {side}";

            // Dentro de la banda: rechazo.
            double inside = 1.0 + side * ParabolaBand * 0.5 * rng.NextDouble();
            OrbitalState insideState = NearParabolicState(periapsis, inside);

            Assert.True(
                System.Math.Abs(MathOf(insideState) - 1.0) < ParabolaBand,
                $"la muestra {i} no cayo dentro de la banda (e deducida {MathOf(insideState):0.#################})");
            Assert.Null(ConicOrbit.TryCreate(insideState, EarthMu));

            // Fuera de la banda: aceptada.
            double outside = 1.0 + side * ParabolaBand * (1.01 + 0.98 * rng.NextDouble());
            OrbitalState outsideState = NearParabolicState(periapsis, outside);

            Assert.True(
                System.Math.Abs(MathOf(outsideState) - 1.0) > ParabolaBand,
                $"la muestra {i} no salio de la banda (e deducida {MathOf(outsideState):0.#################})");
            Assert.NotNull(ConicOrbit.TryCreate(outsideState, EarthMu));

            // El borde exacto tambien entra en la banda: la regla es estricta por
            // los dos lados y el limite mismo se rechaza.
            Assert.Null(ConicOrbit.TryCreate(NearParabolicState(periapsis, 1.0), EarthMu));
        }
    }

    /// <summary>
    /// P-17, calor y arrastre: los dos bordes de velocidad se miden en la unidad de
    /// la regla. Por debajo del umbral la respuesta es cero exacto, por encima es
    /// positiva, y entre las dos no hay zona gris.
    /// </summary>
    [Fact]
    public void CalorYArrastre_RechazanPorDebajoDelUmbralYAceptanPorEncima()
    {
        var rng = new Random(20261212);

        for (int i = 0; i < Samples; i++)
        {
            double density = 1e-6 + 0.999 * rng.NextDouble();
            string where = $"muestra {i} rho={density:E6}";

            // Calor: por debajo de 250 m/s, cero exacto con cualquier densidad.
            double slow = MinHeatVelocity * (1.0 - 1e-6 * (1.0 + rng.NextDouble()));
            Assert.Equal(
                0.0,
                ThermalModel.Equilibrium(new Vec2d(slow, 0.0), new Vec2d(0.0, 1e6), density));

            // Arrastre: por debajo de 0,01 m/s, fuerza zero.
            double crawl = MinDragSpeed * (1.0 - 1e-6 * (1.0 + rng.NextDouble()));
            Assert.Equal(0.0, DragModel.Compute(new Vec2d(crawl, 0.0), density, 4.0).Force.Magnitude);

            // Por encima de los dos umbrales hay respuesta, con el aire denso de
            // la superficie terrestre.
            double warm = MinHeatVelocity * (1.0 + 1e-6 * (1.0 + rng.NextDouble())) + 1e-3;
            Assert.True(
                ThermalModel.Equilibrium(new Vec2d(warm, 0.0), new Vec2d(0.0, 1e6), 0.005) > 0.0,
                $"a {warm:0.######} m/s el calor sigue en cero en la {where}");

            double moving = MinDragSpeed * (1.0 + 1e-6 * (1.0 + rng.NextDouble())) + 1e-9;
            Assert.True(
                DragModel.Compute(new Vec2d(moving, 0.0), 0.005, 4.0).Force.Magnitude > 0.0,
                $"a {moving:E6} m/s el arrastre sigue en cero en la {where}");
        }
    }

    /// <summary>
    /// P-17, paracaidas: el paso de media apertura a apertura total ocurre justo en
    /// el 20 % de la altura maxima de despliegue y el limite es estricto, o sea que
    /// en el 20 % exacto todavia queda a media apertura. Se prueban tambien los
    /// multiplos de atmosfera, porque el umbral se escala con ellos.
    /// </summary>
    [Fact]
    public void Paracaidas_CambiaDeFaseJustoEnElVeintePorCientoDeLaAltura()
    {
        foreach (double multiplier in new[] { 0.5, 1.0, 2.5 })
        {
            double threshold = ParachuteMaxHeight * FullOpenFraction * multiplier;

            Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseAt(threshold, ParachuteMaxHeight, multiplier));
            Assert.Equal(
                ParachutePhase.Full,
                ParachuteRules.PhaseAt(threshold * (1.0 - 1e-9), ParachuteMaxHeight, multiplier));
            Assert.Equal(
                ParachutePhase.Partial,
                ParachuteRules.PhaseAt(threshold * (1.0 + 1e-9), ParachuteMaxHeight, multiplier));
            Assert.Equal(ParachutePhase.Full, ParachuteRules.PhaseAt(0.0, ParachuteMaxHeight, multiplier));
            Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseAt(ParachuteMaxHeight, ParachuteMaxHeight, multiplier));
        }

        // La media apertura aporta la decima parte del area (25/250 de la referencia) y
        // la apertura total, el area entera.
        Assert.Equal(0.1, ParachuteRules.AreaFraction(ParachutePhase.Partial), 12);
        Assert.Equal(1.0, ParachuteRules.AreaFraction(ParachutePhase.Full), 12);
    }

    /// <summary>
    /// Estado de una conica con la excentricidad pedida y la anomalia verdadera
    /// cero (periapsis), construido con las formulas de libro: en el periapsis la
    /// posicion es radial y la velocidad es tangencial de modulo
    /// <c>sqrt(mu (1 + e) / rp)</c>.
    /// </summary>
    private static OrbitalState NearParabolicState(double periapsis, double eccentricity)
    {
        var position = new Vec2d(periapsis, 0.0);
        double speed = System.Math.Sqrt(EarthMu * (1.0 + eccentricity) / periapsis);
        return new OrbitalState(0.0, position, new Vec2d(0.0, speed));
    }

    /// <summary>Excentricidad deducida del estado con la vis-viva y el momento angular.</summary>
    private static double MathOf(OrbitalState state)
    {
        double energy = state.Velocity.SqrMagnitude / 2.0 - EarthMu / state.Radius;
        double momentum = Vec2d.Cross(state.Position, state.Velocity);
        return System.Math.Sqrt(System.Math.Max(
            1.0 + 2.0 * energy * momentum * momentum / (EarthMu * EarthMu),
            0.0));
    }
}
