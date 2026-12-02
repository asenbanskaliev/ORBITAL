using Ors.Core.Numerics;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «calor» de C14 (item 582): los exponentes declarados del calor de
/// equilibrio (P-13, R15).
///
/// La reserva G-08 de la aceptacion de C00-A dice que esta propiedad tenia oraculo
/// parcial porque los exponentes 1,85 y 2,2 son las constantes del propio codigo y
/// la prueba puede leerlas. Aca la regla se fija asi:
/// <list type="number">
/// <item>los exponentes esperados son literales de la prueba, tomados de la
/// especificacion de la referencia y no de <c>ThermalModel</c>:
/// <c>T = v^1.85 rho^(1/2.2) / 1.47</c> (analisis/AERO-TERMICA.md, fila 7);</item>
/// <item>el termino constante <c>-500 (0,2 + bonus)</c> de la fila 8 se descuenta
/// como literal (-100 grados) antes de medir: el logaritmo de un monomio mas una
/// constante no es un monomio;</item>
/// <item>la medicion es una regresion log-log sobre las dos dimensiones, que es
/// una cuenta distinta de evaluar la potencia.</item>
/// </list>
/// Si la prueba leyera <c>ThermalModel.VelocityExponent</c> en vez de fijar 1,85,
/// una mutacion moveria los dos lados y el verde se mantendria; con el literal
/// externo, la mutacion de la constante cambia la pendiente medida.
///
/// Dominio: velocidades relativas al aire de 1,2 a 60 km/s y densidades de 1e-13
/// a 1e-5, en una malla logaritmica. De la malla se conservan los puntos donde el
/// modelo esta en su region pura, y la region se reconoce por la salida, no por la
/// formula: el valor tiene que quedar entre 1 y 1000 grados (lejos del suavizado
/// de 2000 de la fila 9) y tiene que cambiar cuando cambia la densidad (si no
/// cambia, el techo lineal de la fila 9 lo esta recortando).
/// </summary>
public class PropertyThermalTests
{
    /// <summary>Exponente de la velocidad de la referencia: 1,85 (analisis/AERO-TERMICA.md, fila 7).</summary>
    private const double VelocityExponent = 1.85;

    /// <summary>
    /// Exponente de la densidad: entra como raiz 2,2, o sea pendiente 1/2,2 =
    /// 0,454545... (analisis/AERO-TERMICA.md, fila 7). El nombre de la referencia
    /// es el indice de la raiz, no la pendiente.
    /// </summary>
    private const double DensityRootIndex = 2.2;

    /// <summary>
    /// Termino constante que resta el modelo, en grados: <c>-500 * (0,2 + bonus)</c>
    /// con el bonus de ascenso nulo, o sea -100 (analisis/AERO-TERMICA.md,
    /// fila 8).
    /// </summary>
    private const double OffsetDegrees = 500.0 * 0.2;

    /// <summary>
    /// Techo del dominio en grados: mil, cinco veces por debajo del umbral de
    /// suavizado de 2000 (fila 9). Un punto suavizado no es un monomio y no puede
    /// entrar en la regresion.
    /// </summary>
    private const double PureCeiling = 1_000.0;

    /// <summary>Piso del dominio en grados: un grado. Por debajo, el termino constante domina la medida.</summary>
    private const double PureFloor = 1.0;

    /// <summary>
    /// Tolerancia de cada pendiente medida, absoluta sobre el exponente.
    ///
    /// Cuenta de la cota: en la region pura el valor es exactamente
    /// <c>v^1.85 rho^(1/2.2)/1.47</c> menos 100 grados, y devolver los 100 grados
    /// deja el monomio con un error de una unidad de redondeo (~2e-13 relativo);
    /// la regresion divide diferencias de logaritmos de orden 1, asi que la
    /// pendiente arrastra ~1e-13. La cota de 1e-8 deja cinco ordenes de margen y
    /// sigue siendo cinco millones de veces mas fina que la mutacion mas chica
    /// que interesa detectar (1,85 a 1,9).
    /// </summary>
    private const double SlopeTolerance = 1e-8;

    /// <summary>Puntos minimos por grupo para que una pendiente signifique algo.</summary>
    private const int MinPointsPerGroup = 4;

    /// <summary>
    /// P-13: en la region pura del modelo, el calor de equilibrio menos el termino
    /// constante declarado es un monomio con pendiente 1,85 en la velocidad.
    /// </summary>
    [Fact]
    public void CalorDeEquilibrio_TienePendienteUnoComaOchentaYCincoEnLaVelocidad()
    {
        Measure(out double[,] values, out double[] velocities, out double[] densities);

        int groups = 0;
        double worst = 0.0;

        for (int j = 0; j < densities.Length; j++)
        {
            var points = new List<(double X, double Y)>();

            for (int i = 0; i < velocities.Length; i++)
            {
                if (IsPure(values, velocities, densities, i, j))
                {
                    points.Add((System.Math.Log(velocities[i]), System.Math.Log(values[i, j] + OffsetDegrees)));
                }
            }

            if (points.Count < MinPointsPerGroup)
            {
                continue;
            }

            double slope = Slope(points);
            worst = System.Math.Max(worst, System.Math.Abs(slope - VelocityExponent));
            groups++;

            Assert.True(
                System.Math.Abs(slope - VelocityExponent) <= SlopeTolerance,
                $"con densidad {densities[j]:E3} la pendiente en la velocidad es {slope:0.############} " +
                $"y la especificacion fija {VelocityExponent} ({points.Count} puntos)");
        }

        Assert.True(groups >= 4, $"solo se midieron {groups} grupos de densidad: el dominio no llega a la region pura");
        Assert.True(worst <= SlopeTolerance, $"la peor desviacion de pendiente fue {worst:E3}");

        // Medido en la corrida con la malla declarada: 26 grupos de densidad con
        // una desviacion peor de 2,2e-15.
    }

    /// <summary>
    /// P-13: en la misma region, la pendiente en la densidad es 1/2,2, porque el
    /// la referencia llama 2,2 al indice de la raiz. Es la mitad de la regla que el
    /// inventario resumia como <c>rho^2.2</c>.
    /// </summary>
    [Fact]
    public void CalorDeEquilibrio_TienePendienteUnMedioComaDosEnLaDensidad()
    {
        Measure(out double[,] values, out double[] velocities, out double[] densities);

        double expected = 1.0 / DensityRootIndex;
        int groups = 0;
        double worst = 0.0;

        for (int i = 0; i < velocities.Length; i++)
        {
            var points = new List<(double X, double Y)>();

            for (int j = 0; j < densities.Length; j++)
            {
                if (IsPure(values, velocities, densities, i, j))
                {
                    points.Add((System.Math.Log(densities[j]), System.Math.Log(values[i, j] + OffsetDegrees)));
                }
            }

            if (points.Count < MinPointsPerGroup)
            {
                continue;
            }

            double slope = Slope(points);
            worst = System.Math.Max(worst, System.Math.Abs(slope - expected));
            groups++;

            Assert.True(
                System.Math.Abs(slope - expected) <= SlopeTolerance,
                $"a {velocities[i]:E3} m/s la pendiente en la densidad es {slope:0.############} " +
                $"y la especificacion fija 1/2,2 = {expected:0.############} ({points.Count} puntos)");
        }

        Assert.True(groups >= 4, $"solo se midieron {groups} grupos de velocidad: el dominio no llega a la region pura");
        Assert.True(worst <= SlopeTolerance, $"la peor desviacion de pendiente fue {worst:E3}");

        // Medido en la corrida con la malla declarada: 38 grupos de velocidad con
        // una desviacion peor de 4,4e-16.
    }

    /// <summary>
    /// P-13, los dos bordes: por debajo de 250 m/s no hay calentamiento (el
    /// equilibrio es cero exacto, sea cual sea la densidad) y por encima, con aire
    /// denso, el equilibrio es positivo. El 250 es el literal de la fila 17 del
    /// la referencia, no la constante del modelo.
    /// </summary>
    [Fact]
    public void CalorDeEquilibrio_ArrancaEnLosDoscientosCincuentaMetrosPorSegundo()
    {
        var rng = new Random(20261211);

        for (int i = 0; i < 100; i++)
        {
            // Por debajo: cero exacto, aunque el aire sea denso.
            double slow = 1.0 + 248.999 * rng.NextDouble();
            double density = 1e-6 + 0.999 * rng.NextDouble();
            double cold = ThermalModel.Equilibrium(
                new Vec2d(slow, 0.0),
                new Vec2d(0.0, 1e6),
                density);

            Assert.Equal(0.0, cold);

            // Por encima: con la densidad de la superficie de la Tierra el aire
            // calienta. Es la condicion suficiente que la regla no afirma para
            // cualquier densidad, asi que se mide donde el modelo la cumple.
            double fast = 250.5 + 149.5 * rng.NextDouble();
            double hot = ThermalModel.Equilibrium(
                new Vec2d(fast, 0.0),
                new Vec2d(0.0, 1e6),
                0.005);

            Assert.True(
                hot > 0.0,
                $"a {fast:0.###} m/s y densidad 0,005 el calor de equilibrio es {hot:E3} y deberia ser positivo");
        }

        // Y en el mismo punto, con la velocidad de la muestra lenta, el borde no
        // depende de la densidad.
        Assert.Equal(0.0, ThermalModel.Equilibrium(new Vec2d(249.999, 0.0), new Vec2d(0.0, 1e6), 1.0));
        Assert.True(ThermalModel.Equilibrium(new Vec2d(250.001, 0.0), new Vec2d(0.0, 1e6), 1.0) > 0.0);
    }

    /// <summary>
    /// Evalua el calor de equilibrio en la malla logaritmica del dominio. La
    /// velocidad va sobre el eje x y la posicion sobre el eje y, asi que la
    /// componente vertical es cero y el bonus de ascenso no entra en la medida.
    /// </summary>
    private static void Measure(out double[,] values, out double[] velocities, out double[] densities)
    {
        velocities = LogGrid(1_200.0, 60_000.0, 40);
        densities = LogGrid(1e-13, 1e-5, 30);
        values = new double[velocities.Length, densities.Length];

        for (int i = 0; i < velocities.Length; i++)
        {
            for (int j = 0; j < densities.Length; j++)
            {
                values[i, j] = ThermalModel.Equilibrium(
                    new Vec2d(velocities[i], 0.0),
                    new Vec2d(0.0, 1e6),
                    densities[j]);
            }
        }
    }

    /// <summary>
    /// Indica si el punto de la malla esta en la region pura del modelo: valor
    /// dentro de la banda declarada y dependiente de la densidad. La segunda
    /// condicion detecta el recorte del techo lineal sin reescribir la formula: si
    /// al cambiar la densidad el valor no cambia, el techo lo esta fijando.
    /// </summary>
    private static bool IsPure(double[,] values, double[] velocities, double[] densities, int i, int j)
    {
        double value = values[i, j];

        if (!(value > PureFloor && value < PureCeiling))
        {
            return false;
        }

        if (j > 0 && values[i, j - 1] == value)
        {
            return false;
        }

        return j + 1 >= densities.Length || values[i, j + 1] != value;
    }

    /// <summary>Malla logaritmica de <paramref name="count"/> valores entre los dos extremos.</summary>
    private static double[] LogGrid(double from, double to, int count)
    {
        var grid = new double[count];
        for (int k = 0; k < count; k++)
        {
            grid[k] = from * System.Math.Pow(to / from, k / (count - 1.0));
        }

        return grid;
    }

    /// <summary>Pendiente de la recta de minimos cuadrados que pasa por los puntos.</summary>
    private static double Slope(List<(double X, double Y)> points)
    {
        double meanX = 0.0;
        double meanY = 0.0;
        foreach ((double x, double y) in points)
        {
            meanX += x;
            meanY += y;
        }

        meanX /= points.Count;
        meanY /= points.Count;

        double covariance = 0.0;
        double variance = 0.0;
        foreach ((double x, double y) in points)
        {
            covariance += (x - meanX) * (y - meanY);
            variance += (x - meanX) * (x - meanX);
        }

        Assert.True(variance > 0.0, "los puntos de la regresion comparten la coordenada x");
        return covariance / variance;
    }
}
