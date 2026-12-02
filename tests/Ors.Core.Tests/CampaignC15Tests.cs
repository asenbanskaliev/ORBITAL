using Ors.Core.Numerics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-15 (R01): la normalización angular conserva el ángulo y declara su rango,
/// sobre un dominio que llega a 1e9 rad.
///
/// El oráculo son el rango documentado y <c>System.Math.Sin</c>/<c>Cos</c> del
/// ángulo <b>original</b>, cuya reducción de argumento es independiente de
/// <c>angle %= Tau</c> y no pasa por <see cref="MathUtil"/>. El valor esperado
/// nunca sale del código que se mide.
///
/// <para>
/// <b>La tarjeta C-15 está vencida en un borde.</b> La tarjeta de
/// <c>C19-CAMPANAS.md</c> afirma que <c>PositiveAngle(x)</c> devuelve
/// <c>Tau</c> cuando <c>x &lt; 0</c> y <c>|x|</c> es menor que media ulpa de
/// <c>Tau</c>, y por eso publica el rango <c>[0, Tau]</c>. El ítem 656 cambió
/// <c>MathUtil.PositiveAngle</c> para cerrar el borde superior: hoy hace
/// <c>wrapped &gt;= Tau ? 0.0 : wrapped</c> y <b>nunca devuelve Tau</b>. Medido
/// sobre el binario de este árbol, el rango real es <c>[0, Tau)</c>:
/// <c>PositiveAngle(-1e-20) = 0</c>, <c>PositiveAngle(-1e-16) = 0</c> y
/// <c>PositiveAngle(-4.4e-16) = 0</c>, y el primer negativo que sobrevive a la
/// suma devuelve <c>Tau − 2 ulp</c> (6.283185307178586 &lt; Tau). La campaña
/// fija el valor real, que además es el que el comentario de
/// <c>MathUtil.cs:44</c> declara (<c>[0, 2*pi)</c>), en vez del borde que la
/// tarjeta copió del código anterior al 656.
/// </para>
///
/// <para>
/// Tolerancias derivadas (C19-CAMPANAS.md §C-15):
/// </para>
/// <list type="bullet">
/// <item>afirmación 1 (rango): <b>0 exacto</b>; el corte es una comparación y
/// el borde superior es abierto.</item>
/// <item>afirmación 2 (<c>sin²(r) + cos²(r) = 1</c>): <b>4e-15</b>. Dos ulpas de
/// <c>sin</c>/<c>cos</c> (2.2e-16) más el redondeo de cada cuadrado (3.3e-16) y
/// el de la suma (1.1e-16) dan 7.7e-16; la tolerancia deja 5.2×.</item>
/// <item>afirmación 3 (<c>|sin(r) − sin(x)|</c> y <c>|cos(r) − cos(x)|</c>):
/// <b>1e-7</b>. El error dominante es de modelo: <c>Tau</c> es
/// <c>2·Math.PI</c> y difiere del <c>2π</c> exacto en 2.4493e-16, que
/// acumulado por las <c>k = floor(|x|/Tau) = 159 154 943</c> vueltas de
/// <c>x = 1e9</c> da <c>3.90e-8</c>; <c>sin</c> es 1-Lipschitz. Medido en este
/// árbol el peor punto da 3.838e-8 (cos) y 3.821e-8 (sin), o sea 2.6× de
/// margen. No se puede dejar aquí un orden de margen: el error crece con
/// <c>|x|</c> y no es de redondeo, así que toda tolerancia conserva la misma
/// relación con la cota. Discriminador: un <c>Tau</c> de 6.28 en vez de
/// 6.28318… acumula <c>k·3.185e-3 = 5.07e5</c> rad.</item>
/// <item>afirmación 4 (<c>AngleDifference</c> antisimétrica): <b>0 exacto</b>.
/// <c>to − from</c> y <c>from − to</c> son negaciones exactas (IEEE),
/// <c>%</c> es impar y el plegado conserva la imparidad. La excepción está
/// declarada: cuando <c>a − b ≡ ±π (mod Tau)</c> ambos lados valen <c>+π</c>.</item>
/// </list>
/// </summary>
public class CampaignC15Tests
{
    private static readonly double Pi = System.Math.PI;

    /// <summary>El otro dueño de <c>2π</c>: el literal, no el <c>Tau</c> del código.</summary>
    private static readonly double Tau = 2.0 * System.Math.PI;

    /// <summary>Tolerancia de <c>sin²(r) + cos²(r) = 1</c> (§C-15, afirmación 2).</summary>
    private const double IdentityTolerance = 4e-15;

    /// <summary>
    /// Tolerancia de la coincidencia del seno y el coseno del ángulo reducido y
    /// de la referencia (§C-15, afirmación 3): error de modelo por <c>Tau ≠ 2π</c>.
    /// </summary>
    private const double AngleTolerance = 1e-7;

    [Fact]
    public void NormalizacionAngular_ConservaElAnguloHastaMilMillonesDeRadianesYDeclaraSuRango()
    {
        List<double> samples = Muestras();
        Assert.Equal(1032, samples.Count);

        // Guarda contra una muestra vacua: el dominio tiene que incluir el
        // extremo grande, que es el que fija la cota de la afirmación 3.
        Assert.Contains(1e9, samples);
        Assert.Contains(-1e9, samples);

        // Afirmaciones 1, 2 y 3 sobre las dos rutas de normalización.
        foreach (double x in samples)
        {
            double normalizado = MathUtil.NormalizeAngle(x);
            double positivo = MathUtil.PositiveAngle(x);

            Assert.True(
                normalizado > -Pi && normalizado <= Pi,
                $"NormalizeAngle fuera de (-pi, pi]: x={x:R}, r={normalizado:R}, pi={Pi:R}");

            Assert.True(
                positivo >= 0.0 && positivo < Tau,
                $"PositiveAngle fuera de [0, Tau): x={x:R}, r={positivo:R}, Tau={Tau:R}");

            AssertReducedAngle(normalizado, x, "NormalizeAngle");
            AssertReducedAngle(positivo, x, "PositiveAngle");
        }

        // Afirmación 4: antisimetría exacta salvo en el corte a-b = +-pi mod Tau.
        AfirmacionAntisimetrica(samples);

        // Borde medido (ítem 656): la tarjeta publica Tan en este caso; el
        // valor real es 0 porque el rango superior es abierto.
        Assert.Equal(0.0, MathUtil.PositiveAngle(-1e-20));
        Assert.Equal(0.0, MathUtil.PositiveAngle(-1e-16));
        Assert.Equal(0.0, MathUtil.PositiveAngle(-4.4e-16));

        // Justo por encima de media ulpa de Tau la suma ya no redondea al
        // propio Tau, así que el resultado vuelve a ser un positivo cercano a
        // Tau. No se fija el número: se exige que esté dentro del rango abierto.
        double apenasPorEncima = MathUtil.PositiveAngle(-4.5e-16);
        Assert.True(
            apenasPorEncima > 0.0 && apenasPorEncima < Tau,
            $"PositiveAngle(-4.5e-16) tiene que caer en (0, Tau): dio {apenasPorEncima:R} con Tau={Tau:R}");

        // El borde simétrico que ya fija MathTests, ahora como contrato de rango.
        Assert.Equal(0.0, MathUtil.PositiveAngle(Tau));
        Assert.Equal(0.0, MathUtil.PositiveAngle(-Tau));
    }

    /// <summary>
    /// Afirmaciones 2 y 3: el ángulo reducido tiene la misma dirección que el
    /// original (seno y coseno a 1e-7) y sigue sobre la circunferencia unitaria
    /// (4e-15). El oráculo es <c>System.Math</c> sobre <paramref name="original"/>.
    /// </summary>
    private static void AssertReducedAngle(double reduced, double original, string path)
    {
        double sin = System.Math.Sin(reduced);
        double cos = System.Math.Cos(reduced);
        double identity = System.Math.Abs(sin * sin + cos * cos - 1.0);

        Assert.True(
            identity <= IdentityTolerance,
            $"{path}: sin^2(r)+cos^2(r) se aparta {identity:E3} de 1 con r={reduced:R}, x={original:R} "
            + $"(tolerancia {IdentityTolerance:E1})");

        double sinError = System.Math.Abs(sin - System.Math.Sin(original));
        Assert.True(
            sinError <= AngleTolerance,
            $"{path}: |sin(r)-sin(x)| = {sinError:E3} con r={reduced:R}, x={original:R} "
            + $"(tolerancia {AngleTolerance:E1}; cota de modelo 3.90e-8 en |x|=1e9)");

        double cosError = System.Math.Abs(cos - System.Math.Cos(original));
        Assert.True(
            cosError <= AngleTolerance,
            $"{path}: |cos(r)-cos(x)| = {cosError:E3} con r={reduced:R}, x={original:R} "
            + $"(tolerancia {AngleTolerance:E1})");
    }

    /// <summary>
    /// Afirmación 4: <c>AngleDifference(a, b) = −AngleDifference(b, a)</c> en
    /// todos los pares menos los que caen en el corte <c>a − b ≡ ±π (mod Tau)</c>,
    /// donde <see cref="MathUtil.NormalizeAngle"/> devuelve <c>+π</c> en los dos
    /// sentidos. El corte se reconoce con el rango del propio ángulo normalizado,
    /// no relajando la comparación: fuera de él la igualdad es bit a bit.
    /// </summary>
    private static void AfirmacionAntisimetrica(List<double> samples)
    {
        foreach (double a in samples)
        {
            foreach (double b in samples)
            {
                // El corte declarado: a - b es un múltiplo impar de pi.
                if (System.Math.Abs(MathUtil.NormalizeAngle(a - b)) == Pi)
                {
                    continue;
                }

                double directo = MathUtil.AngleDifference(a, b);
                double inverso = MathUtil.AngleDifference(b, a);

                // La negación de un double es exacta, así que la antisimetría se
                // exige como identidad, no como cota.
                if (directo != -inverso)
                {
                    Assert.Fail(
                        $"AngleDifference no es antisimétrica: a={a:R}, b={b:R}, "
                        + $"a->b={directo:R}, b->a={inverso:R}");
                }
            }
        }
    }

    /// <summary>
    /// Muestra fija de la tarjeta: doce bordes, las nueve magnitudes
    /// <c>±10^k</c> con <c>k = −12…−4</c>, <c>±1e9</c> y 1000 valores de
    /// <c>x_{n+1} = (1664525·x_n + 1013904223) mod 2^32</c> con
    /// <c>x_0 = 0x0C190015</c> llevados a <c>[−1e9, 1e9]</c>. La semilla es fija,
    /// así que la muestra es idéntica en cada corrida y en cada máquina.
    /// </summary>
    private static List<double> Muestras()
    {
        var samples = new List<double>(1032)
        {
            // Bordes: cero, los dos signos de pi, Tau y Tau/2, y (pi - 1 ulp).
            0.0,
            Pi,
            -Pi,
            Tau,
            -Tau,
            Tau / 2.0,
            -(Tau / 2.0),
            System.Math.BitDecrement(Pi),
            -System.Math.BitDecrement(Pi),

            // Los negativos que fuerzan el plegado de PositiveAngle.
            -1e-20,
            -1e-16,
            -4.4e-16,
        };

        for (int k = -12; k <= -4; k++)
        {
            double magnitude = System.Math.Pow(10.0, k);
            samples.Add(magnitude);
            samples.Add(-magnitude);
        }

        samples.Add(1e9);
        samples.Add(-1e9);

        // Generador congruencial lineal de la tarjeta, en aritmética uint.
        uint state = 0x0C190015u;
        for (int i = 0; i < 1000; i++)
        {
            state = unchecked(1664525u * state + 1013904223u);
            samples.Add(state / 4294967295.0 * 2.0e9 - 1.0e9);
        }

        return samples;
    }
}
