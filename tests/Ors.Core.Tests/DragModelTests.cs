using Ors.Core.Numerics;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que la velocidad terminal que informa <see cref="DragModel"/> use
/// el mismo criterio de area que el arrastre que integra el simulador, incluido
/// el multiplicador de paracaidas de la atmosfera del cuerpo.
/// </summary>
public class DragModelTests
{
    private const double Mass = 4.7;
    private const double Gravity = 9.8;
    private const double Density = 0.004;
    private const double Area = 1.0;
    private const double ParachuteArea = 6.0;

    /// <summary>Multiplicador de paracaidas de la Tierra en el sistema por defecto.</summary>
    private const double EarthMultiplier = 1.8;

    /// <summary>
    /// Fija la velocidad de descenso con paracaidas contra la de la referencia
    /// (item 391). La referencia suma al arrastre del casco una fuerza por campana
    /// de <c>v2*curva(estado)*densidad</c>, con la curva en 250 para la apertura
    /// total. ORS escribe <c>1.5*A*v2*densidad</c>, asi que una campana de 6 m^2
    /// equivale a 250/1.5 = 166,67 m^2 de area frontal, es decir 27,78 m^2 por
    /// cada m^2 de campana.
    ///
    /// Calculo con 4 t en la superficie de la Tierra (g = 9,8; densidad = 0,005;
    /// sin area de casco):
    ///   v = sqrt(m*g / (1.5*A*densidad)) = sqrt(4*9,8 / (250*0,005))
    ///     = sqrt(39,2 / 1,25) = sqrt(31,36) = 5,6 m/s.
    /// Con el factor anterior, 12,0, el area era 6*12 = 72 m^2 y
    ///   v = sqrt(39,2 / 0,54) = 8,52 m/s, un 52 % mas rapido.
    ///
    /// La media apertura no necesita un factor propio: la fraccion 25/250 ya
    /// multiplica el area de la campana, que es la misma que convierte el
    /// factor, asi que el descenso parcial queda en sqrt(10) veces el total,
    /// igual que en la referencia (curva 25 contra 250).
    /// </summary>
    [Fact]
    public void LaVelocidadDeDescensoConParacaidas_EsLaDelOriginal()
    {
        const double mass = 4.0;        // toneladas
        const double gravity = 9.8;     // m/s2, la Tierra del sistema por defecto
        const double density = 0.005;   // densidad de superficie de la Tierra
        const double chuteArea = 6.0;   // parachute_2x1 del catalogo

        // Curva de la referencia en apertura total: F = 250*v2*densidad.
        double original = System.Math.Sqrt(mass * gravity / (250.0 * density));
        Assert.Equal(5.6, original, 9);

        double total = DragModel.TerminalVelocity(
            mass, gravity, density, area: 0, parachuteArea: chuteArea);
        Assert.Equal(original, total, 6);

        // Media apertura: la fraccion 25/250 de la curva, sin factor extra.
        double parcial = DragModel.TerminalVelocity(
            mass, gravity, density, area: 0, parachuteArea: chuteArea * ParachuteRules.PartialAreaFraction);
        double originalParcial = System.Math.Sqrt(mass * gravity / (25.0 * density));
        Assert.Equal(originalParcial, parcial, 6);
        Assert.Equal(17.71, parcial, 2);
    }

    [Fact]
    public void LaVelocidadTerminalConParacaidas_CoincideConLaIntegrada()
    {
        // Criterio que debe usar el modelo: el area del casco mas la del
        // paracaidas escalada por el multiplicador de la atmosfera. El factor
        // por m2 de campana ya no es 12,0: lo fija la prueba
        // LaVelocidadDeDescensoConParacaidas_EsLaDelOriginal contra la referencia,
        // y aca solo se verifica que la terminal y la integrada usen el mismo.
        double expectedArea = Area + ParachuteArea * DragModel.ParachuteAreaFactor * EarthMultiplier;
        double expected = System.Math.Sqrt(
            Mass * Gravity / (DragModel.DragConstant * expectedArea * Density));

        double terminal = DragModel.TerminalVelocity(
            Mass, Gravity, Density, Area, ParachuteArea, EarthMultiplier);

        double relativeToSpec = System.Math.Abs(terminal - expected) / expected;
        Assert.True(
            relativeToSpec < 1e-12,
            $"terminal={terminal:0.000000} m/s no aplica el multiplicador: esperada={expected:0.000000} m/s");

        // Descenso desde el reposo con la misma fuerza que aplica el simulador:
        // v' = g - |F_arrastre| / m. Paso de 1e-4 s durante 20 s: el error del
        // integrador decae como e^(-2*g*t/vt) ~ 1e-14, asi que 1e-6 relativo
        // solo cubre el redondeo acumulado de las 200000 sumas.
        const double dt = 1e-4;
        double speed = 0;
        for (int i = 0; i < 200_000; i++)
        {
            var drag = DragModel.Compute(
                new Vec2d(0, -speed), Density, Area, ParachuteArea, EarthMultiplier);
            speed += (Gravity - drag.Force.Magnitude / Mass) * dt;
        }

        double relativeError = System.Math.Abs(speed - terminal) / terminal;
        Assert.True(
            relativeError < 1e-6,
            $"terminal={terminal:0.000000} m/s, integrada={speed:0.000000} m/s, error relativo={relativeError:E2}");
    }

    [Fact]
    public void SinParacaidas_LaVelocidadTerminalNoCambia()
    {
        // Antes de la correccion: v = sqrt(m*g / (1.5*A*rho)), sin area extra.
        double expected = System.Math.Sqrt(Mass * Gravity / (DragModel.DragConstant * Area * Density));

        double sinArea = DragModel.TerminalVelocity(Mass, Gravity, Density, Area);
        double conMultiplicadorSinArea = DragModel.TerminalVelocity(
            Mass, Gravity, Density, Area, parachuteArea: 0, parachuteMultiplier: EarthMultiplier);

        Assert.Equal(expected, sinArea, 12);
        Assert.Equal(expected, conMultiplicadorSinArea, 12);
    }

    [Fact]
    public void ConElParacaidasCerrado_LaTerminalEsLaDeLaNaveSola()
    {
        double sola = DragModel.TerminalVelocity(Mass, Gravity, Density, Area);
        double cerrada = DragModel.TerminalVelocity(
            Mass, Gravity, Density, Area, parachuteArea: 0, parachuteMultiplier: EarthMultiplier);

        Assert.Equal(sola, cerrada, 12);
    }
}
