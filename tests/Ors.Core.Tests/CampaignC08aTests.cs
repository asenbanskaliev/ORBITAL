using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-08a (subtarea de C-08, tarjeta <c>C19-CAMPANAS.md:659-708</c>): el valor del
/// equilibrio termico, no solo su pendiente.
///
/// <b>Riesgo al que sirve.</b> <b>R15</b> (P1) de <c>pre19-matriz.csv:16</c>: hoy
/// solo se miden pendientes (<c>PropertyThermalTests.cs:37-75</c>) y una mutacion
/// de <c>HeatingScale</c> de 1,47 a 1,5 las deja intactas (<c>PRE19-F.md</c>
/// 2.2-4). <b>No depende de ninguna decision del propietario:</b> la mitad de
/// trayectoria (C-08b) es la que queda bloqueada por D-03/D-04;
/// <c>ThermalModel.Equilibrium</c> no usa <c>CoolingTau</c> ni el descuento de
/// ascenso, que solo aparecen en <c>Approach</c>, y la muestra es un descenso
/// radial.
///
/// <b>Oraculo independiente.</b> La formula de las filas 7 a 9, escrita en la
/// prueba con sus literales y evaluada en forma cerrada:
///
/// <code>
/// rho(h)  = (e^{-10 h / 30000} - e^{-10}) * 0.005
/// T_cruda = v^1.85 * rho^{1/2.2} / 1.47
/// T       = T_cruda - 500 * (0.2 + 0)
/// techo   = (v - 250) * 6
/// </code>
///
/// No se llama a <c>ThermalModel.Approach</c> ni se usan sus constantes para el
/// valor esperado; los tres literales (1,85 / 2,2 / 1,47) se congelan como tabla
/// y se contrastan con las constantes publicas, para que un cambio de alineacion
/// con la referencia lo diga el mensaje.
///
/// <b>Tolerancia derivada.</b> <c>1e-12</c> relativa: siete operaciones con
/// <c>pow</c> (menos de 2 ulps cada una) y una resta; la cota ronda 1,5e-15 y
/// deja 660x de margen (<c>C19-CAMPANAS.md:692-694</c>).
///
/// <b>Fixture.</b> Tierra a <c>h = 20 000 m</c> con descenso radial a 600 m/s
/// (esperado 300,98 grados) y la segunda muestra a <c>h = 0</c> con 300 m/s, donde
/// ata el techo (esperado 300,00).
/// </summary>
public class CampaignC08aTests
{
    /// <summary>Radio de la Tierra, literal de <c>DefaultSolarSystem.cs:164</c>.</summary>
    private const double EarthRadius = 314_970.0;

    /// <summary>Gravedad de superficie de la Tierra, literal de <c>DefaultSolarSystem.cs:164</c>.</summary>
    private const double EarthGravity = 9.8;

    /// <summary>Altura de la atmosfera terrestre, literal de <c>DefaultSolarSystem.cs:166</c>.</summary>
    private const double AtmosphereHeight = 30_000.0;

    /// <summary>Densidad de superficie, literal de <c>DefaultSolarSystem.cs:166</c>.</summary>
    private const double SurfaceDensity = 0.005;

    /// <summary>Curva de caida, literal de <c>DefaultSolarSystem.cs:166</c>.</summary>
    private const double DensityCurve = 10.0;

    /// <summary>Exponente de la velocidad, literal de <c>ThermalModel.cs:40</c>.</summary>
    private const double VelocityExponent = 1.85;

    /// <summary>Exponente de la densidad, literal de <c>ThermalModel.cs:46</c>.</summary>
    private const double DensityExponent = 2.2;

    /// <summary>Divisor de la potencia cruda, literal de <c>ThermalModel.cs:52</c>.</summary>
    private const double HeatingScale = 1.47;

    /// <summary>Termino constante negativo, literal de <c>ThermalModel.cs:59</c>.</summary>
    private const double OffsetFactor = -500.0;

    /// <summary>Acompañante del termino constante, literal de <c>ThermalModel.cs:66</c>.</summary>
    private const double OffsetBase = 0.2;

    /// <summary>Velocidad por debajo de la cual no hay calentamiento, <c>ThermalModel.cs:81</c>.</summary>
    private const double MinHeatVelocity = 250.0;

    /// <summary>Pendiente del techo, literal de <c>ThermalModel.cs:87</c>.</summary>
    private const double CeilingFactor = 6.0;

    /// <summary>Tolerancia relativa de la formula (<c>C19-CAMPANAS.md:692-694</c>).</summary>
    private const double Tolerance = 1e-12;

    /// <summary>
    /// La regla: el equilibrio devuelve el numero de la ley, en el descenso que
    /// resta los cien grados del termino constante y en la muestra donde el techo
    /// ata.
    /// </summary>
    [Fact]
    public void EquilibrioTermico_DaElValorDeLaLeyEnElDescensoYEnElTecho()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        AfirmarFixture(earth);

        // --- Muestra 1: h = 20 000 m, descenso radial a 600 m/s. ---
        const double height = 20_000.0;
        const double speed = 600.0;

        Vec2d position = Vec2d.FromAngle(0.37, EarthRadius + height);
        Vec2d airVelocity = -speed * position.Normalized;
        double density = Density(height);

        Assert.True(
            Relativo(density, earth.AtmosphericDensity(height)) <= Tolerance,
            $"fixture C-08a: la densidad a {height:0} m tiene que ser {density:0.#######E-0} kg/m^3 por la ley y el " +
            $"cuerpo da {earth.AtmosphericDensity(height):0.#######E-0} kg/m^3");

        double raw = RawTemperature(speed, density);
        double expected = raw + OffsetFactor * (OffsetBase + 0.0);
        double measured = ThermalModel.Equilibrium(airVelocity, position, density);

        Assert.True(
            Relativo(measured, expected) <= Tolerance,
            $"equilibrio C-08a a h = {height:0} m y {speed:0} m/s: la ley da {expected:0.######} grados " +
            $"(cruda {raw:0.######}), el modelo dio {measured:0.######}; rama: descenso radial sin bonus, " +
            $"termino constante {OffsetFactor * OffsetBase:0.###} y techo ({(speed - MinHeatVelocity) * CeilingFactor:0.###}) sin atar");

        // --- Muestra 2: h = 0, 300 m/s. El techo ata en 300 y la rama de
        // suavizado no entra. ---
        const double surfaceSpeed = 300.0;

        Vec2d surfacePosition = Vec2d.FromAngle(1.1, EarthRadius);
        Vec2d surfaceAir = -surfaceSpeed * surfacePosition.Normalized;
        double surfaceDensity = Density(0.0);

        double surfaceRaw = RawTemperature(surfaceSpeed, surfaceDensity) + OffsetFactor * OffsetBase;
        double ceiling = (surfaceSpeed - MinHeatVelocity) * CeilingFactor;

        Assert.True(
            surfaceRaw > ceiling,
            $"fixture C-08a: la muestra de superficie tiene que atar el techo: cruda {surfaceRaw:0.######} contra " +
            $"techo {ceiling:0.######}");

        double surfaceMeasured = ThermalModel.Equilibrium(surfaceAir, surfacePosition, surfaceDensity);

        Assert.True(
            Relativo(surfaceMeasured, ceiling) <= Tolerance,
            $"equilibrio C-08a a h = 0 m y {surfaceSpeed:0} m/s: el techo da {ceiling:0.######} grados " +
            $"(cruda {surfaceRaw:0.######}), el modelo dio {surfaceMeasured:0.######}; rama: techo lineal");

        // La segunda muestra tiene que ser distinta de la primera: si la rama del
        // techo devolviera la cruda, la primera asercion sola no lo veria.
        Assert.True(
            measured - surfaceMeasured > 0.5,
            $"C-08a: las dos muestras tienen que caer en ramas distintas; dieron {measured:0.######} y " +
            $"{surfaceMeasured:0.######}");
    }

    /// <summary>
    /// Contrasta el fixture y los tres literales de la formula con el catalogo y
    /// con las constantes publicas.
    /// </summary>
    private static void AfirmarFixture(CelestialBody earth)
    {
        Assert.Equal(EarthRadius, earth.Radius);
        Assert.Equal(EarthGravity, earth.SurfaceGravity);

        AtmosphereModel? atmosphere = earth.Atmosphere;
        Assert.NotNull(atmosphere);
        Assert.Equal(AtmosphereHeight, atmosphere.Height);
        Assert.Equal(SurfaceDensity, atmosphere.SurfaceDensity);
        Assert.Equal(DensityCurve, atmosphere.Curve);

        Assert.Equal(VelocityExponent, ThermalModel.VelocityExponent);
        Assert.Equal(DensityExponent, ThermalModel.DensityExponent);
        Assert.Equal(HeatingScale, ThermalModel.HeatingScale);
        Assert.Equal(OffsetFactor, ThermalModel.OffsetFactor);
        Assert.Equal(OffsetBase, ThermalModel.OffsetBase);
        Assert.Equal(MinHeatVelocity, ThermalModel.MinHeatVelocity);
        Assert.Equal(CeilingFactor, ThermalModel.CeilingFactor);
    }

    /// <summary>
    /// Densidad de la ley con los literales de la Tierra:
    /// <c>(e^{-curve h / H} - e^{-curve}) * rho_0</c>.
    /// </summary>
    private static double Density(double height)
        => (System.Math.Exp(-DensityCurve * height / AtmosphereHeight) - System.Math.Exp(-DensityCurve))
           * SurfaceDensity;

    /// <summary>
    /// Potencia cruda de la ley: <c>v^1.85 * rho^{1/2.2} / 1.47</c>.
    /// </summary>
    private static double RawTemperature(double speed, double density)
        => System.Math.Pow(speed, VelocityExponent)
           * System.Math.Pow(density, 1.0 / DensityExponent)
           / HeatingScale;

    /// <summary>Error relativo entre dos magnitudes del mismo orden.</summary>
    private static double Relativo(double medido, double esperado)
        => System.Math.Abs(medido - esperado) / System.Math.Abs(esperado);
}
