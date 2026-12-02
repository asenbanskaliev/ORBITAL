using Ors.Core.Numerics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Item 656: el contrato declarado de <see cref="MathUtil.PositiveAngle"/> es
/// [0, 2*pi) y el borde negativo que redondea a Tau lo rompia: -1e-16 devolvia
/// exactamente Tau. Estas pruebas fijan el rango en los bordes del dominio.
/// </summary>
/// <remarks>
/// Item 662: los dos hechos de cero y vuelta completa se quedan como estan, pero
/// se declara que no distinguen el signo ni la reduccion modular: <c>-0.0</c> pasa
/// <c>Assert.Equal(0.0, r, 12)</c> y <c>+-Tau</c> se anulan en el resto. El
/// contrato fija el valor del rango, no el signo del cero; por eso la suite no
/// afirma <c>PositiveAngle(-0.0)</c> con bit negativo ni positivo. Lo que si
/// fija es que la reduccion modular lleva al rango mas de una vuelta, y eso lo
/// cubren <see cref="PositiveAngle_MasDeUnaVuelta_ReduceAlRango"/> y
/// <see cref="PositiveAngle_TresVueltasNegativasMenosUnPoco_QuedaJustoDebajoDeTau"/>.
/// </remarks>
public class PositiveAngleBordeTests
{
    [Theory]
    [InlineData(-1e-16)]
    [InlineData(-1e-300)]
    public void PositiveAngle_NegativoQueRedondeaATau_QuedaEnRangoCeroTau(double entrada)
    {
        double r = MathUtil.PositiveAngle(entrada);

        Assert.True(r >= 0.0, $"entrada={entrada:R} r={r:R}: quedo por debajo de cero");
        Assert.True(r < MathUtil.Tau, $"entrada={entrada:R} r={r:R} r==Tau={r == MathUtil.Tau}: devolvio Tau");
    }

    [Fact]
    public void PositiveAngle_VueltasCompletas_DevuelvenCero()
    {
        Assert.Equal(0.0, MathUtil.PositiveAngle(0.0), 12);
        Assert.Equal(0.0, MathUtil.PositiveAngle(MathUtil.Tau), 12);
        Assert.Equal(0.0, MathUtil.PositiveAngle(-MathUtil.Tau), 12);
    }

    [Fact]
    public void PositiveAngle_CeroNegativo_QuedaEnCero()
    {
        double r = MathUtil.PositiveAngle(-0.0);

        Assert.Equal(0.0, r, 12);
        Assert.True(r >= 0.0 && r < MathUtil.Tau, $"r={r:R}");
    }

    [Theory]
    [InlineData(2.5 * MathUtil.Tau, 0.5 * MathUtil.Tau)]
    [InlineData(-2.5 * MathUtil.Tau, 0.5 * MathUtil.Tau)]
    [InlineData(7.75 * MathUtil.Tau, 0.75 * MathUtil.Tau)]
    [InlineData(-7.75 * MathUtil.Tau, 0.25 * MathUtil.Tau)]
    public void PositiveAngle_MasDeUnaVuelta_ReduceAlRango(double entrada, double esperado)
    {
        double r = MathUtil.PositiveAngle(entrada);

        Assert.True(r >= 0.0 && r < MathUtil.Tau, $"entrada={entrada:R} r={r:R}: fuera de [0, Tau)");

        // Solo la reduccion modular lleva estas entradas al rango: sin `angle %= Tau`
        // la vuelta positiva devuelve 0 (el borde superior cerrado) y la negativa
        // devuelve -1,5*Tau o -6,75*Tau, ninguna de las dos cerca del resto esperado.
        Assert.True(System.Math.Abs(r - esperado) < 1e-9,
            $"entrada={entrada:R} r={r:R} esperado={esperado:R}: no redujo al resto de una vuelta");
    }

    [Fact]
    public void PositiveAngle_TresVueltasNegativasMenosUnPoco_QuedaJustoDebajoDeTau()
    {
        // Restar Tau una sola vez desde -3*Tau - 1e-9 deja -2*Tau - 1e-9; el resto
        // modular deja -1e-9 y la correccion lo sube a Tau - 1e-9, justo debajo del
        // borde superior abierto. La entrada separa `% Tau` de un unico `-= Tau`.
        double entrada = -3.0 * MathUtil.Tau - 1e-9;

        double r = MathUtil.PositiveAngle(entrada);

        Assert.True(r >= 0.0, $"entrada={entrada:R} r={r:R}: quedo por debajo de cero");
        Assert.True(r < MathUtil.Tau, $"entrada={entrada:R} r={r:R}: devolvio Tau o mas");
        Assert.True(MathUtil.Tau - r < 1e-6,
            $"entrada={entrada:R} r={r:R} Tau-r={MathUtil.Tau - r:R}: no quedo justo debajo de Tau");
    }
}
