using Ors.Core.Numerics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el sistema de coordenadas y las utilidades angulares.
/// </summary>
public class MathTests
{
    private const double Tol = 1e-9;

    [Fact]
    public void Vec2d_SumaYEscala_ComponentesCorrectas()
    {
        var a = new Vec2d(1, 2);
        var b = new Vec2d(3, -5);

        Assert.Equal(new Vec2d(4, -3), a + b);
        Assert.Equal(new Vec2d(2, 4), a * 2);
        Assert.Equal(new Vec2d(-1, -2), -a);
    }

    [Fact]
    public void Vec2d_MagnitudYNormalizacion_DevuelveVectorUnitario()
    {
        var v = new Vec2d(3, 4);

        Assert.Equal(5.0, v.Magnitude, 12);
        Assert.True(v.Normalized.IsApproximately(new Vec2d(0.6, 0.8), 1e-12));
        Assert.Equal(1.0, v.Normalized.Magnitude, 12);
    }

    [Fact]
    public void Vec2d_VectorNulo_NormalizadoEsCero()
    {
        Assert.Equal(Vec2d.Zero, Vec2d.Zero.Normalized);
    }

    [Fact]
    public void Vec2d_Rotacion90Grados_ConvierteXEnY()
    {
        var rotated = Vec2d.Right.Rotate(System.Math.PI / 2.0);

        Assert.True(rotated.IsApproximately(Vec2d.Up, 1e-12));
    }

    [Fact]
    public void Vec2d_ProductoCruz_SignoIndicaSentidoDeGiro()
    {
        // Antihorario positivo.
        Assert.True(Vec2d.Cross(Vec2d.Right, Vec2d.Up) > 0);
        // Horario negativo.
        Assert.True(Vec2d.Cross(Vec2d.Up, Vec2d.Right) < 0);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(3.5, 3.5 - System.Math.Tau)]
    [InlineData(-3.5, -3.5 + System.Math.Tau)]
    [InlineData(System.Math.PI, System.Math.PI)]
    public void NormalizeAngle_QuedaEnRangoMenosPiPi(double input, double expected)
    {
        Assert.Equal(expected, MathUtil.NormalizeAngle(input), 12);
    }

    [Fact]
    public void PositiveAngle_QuedaEnRangoCeroTau()
    {
        Assert.Equal(0.5, MathUtil.PositiveAngle(-(System.Math.Tau - 0.5)), 12);
        Assert.Equal(0.0, MathUtil.PositiveAngle(System.Math.Tau), 12);
    }

    [Fact]
    public void AngleDifference_UsaElCaminoCorto()
    {
        // De 350 grados a 10 grados hay 20 grados, no 340.
        double from = 350.0 * MathUtil.Deg2Rad;
        double to = 10.0 * MathUtil.Deg2Rad;

        double diff = MathUtil.AngleDifference(from, to);

        Assert.Equal(20.0, diff * MathUtil.Rad2Deg, 9);
    }

    [Fact]
    public void LerpAngle_NoGiraPorElCaminoLargo()
    {
        double from = 350.0 * MathUtil.Deg2Rad;
        double to = 10.0 * MathUtil.Deg2Rad;

        double mid = MathUtil.LerpAngle(from, to, 0.5) * MathUtil.Rad2Deg;

        // El punto medio del camino corto es 0 grados (o 360), nunca 180.
        Assert.True(System.Math.Abs(mid) < 1e-6 || System.Math.Abs(mid - 360.0) < 1e-6, $"medio={mid}");
    }

    [Fact]
    public void RoundToMultiple_RedondeaAlMultiploMasCercano()
    {
        Assert.Equal(1.5, MathUtil.RoundToMultiple(1.4, 0.5), 12);
        Assert.Equal(1.5, MathUtil.RoundToMultiple(1.6, 0.5), 12);
        Assert.Equal(2.0, MathUtil.RoundToMultiple(1.75, 0.5), 12);
    }

    [Fact]
    public void Clamp_RespetaLimites()
    {
        Assert.Equal(5.0, MathUtil.Clamp(10, 0, 5));
        Assert.Equal(0.0, MathUtil.Clamp(-10, 0, 5));
        Assert.Equal(3.0, MathUtil.Clamp(3, 0, 5));
    }

    [Fact]
    public void SmoothStep_EsMonotonoYAcotado()
    {
        Assert.Equal(0.0, MathUtil.SmoothStep(0, 1, 0), 12);
        Assert.Equal(1.0, MathUtil.SmoothStep(0, 1, 1), 12);
        Assert.Equal(0.5, MathUtil.SmoothStep(0, 1, 0.5), 12);
        Assert.True(MathUtil.SmoothStep(0, 1, 0.3) < MathUtil.SmoothStep(0, 1, 0.7));
    }
}
