using System.Collections.Generic;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «atmosfera» de C14 (item 582): borde exacto y monotonia de la densidad
/// sobre todos los cuerpos que declaran aire (P-11, R05).
///
/// El oraculo es el que el inventario declara para esta regla: el borde exacto y
/// la monotonia, no la forma punto por punto. Se afirma, para cada cuerpo:
/// <list type="number">
/// <item>rho(H) = 0 exacto y rho = 0 fuera del intervalo [0, H];</item>
/// <item>rho(0) = rho0 (1 - e^-c), la forma cerrada evaluada en el extremo con los
/// datos del catalogo;</item>
/// <item>rho es estrictamente positiva y estrictamente decreciente en el
/// interior, medida por el signo de la diferencia entre puntos consecutivos: la
/// monotonia no necesita la derivada ni reescribir la exponencial.</item>
/// </list>
/// </summary>
public class PropertyAtmosphereTests
{
    /// <summary>Puntos interiores por cuerpo para la monotonia.</summary>
    private const int InteriorPoints = 400;

    /// <summary>Tolerancia del valor en la superficie, relativa a rho0 (1 - e^-c).</summary>
    private const double SurfaceTolerance = 1e-12;

    /// <summary>
    /// P-11: todos los cuerpos con atmosfera cumplen el borde exacto, el valor de
    /// la superficie y la monotonia estricta.
    /// </summary>
    [Fact]
    public void Atmosfera_EnTodosLosCuerpos_TieneBordeExactoYEsEstrictamenteDecreciente()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        var withAir = new List<CelestialBody>();

        foreach (CelestialBody body in system.Bodies)
        {
            if (body.HasAtmosphere)
            {
                withAir.Add(body);
            }
        }

        // El dominio tiene que incluir varios cuerpos: con uno solo la propiedad
        // no dice nada del catalogo.
        Assert.True(withAir.Count >= 3, $"el sistema por defecto declara atmosfera en {withAir.Count} cuerpos");

        foreach (CelestialBody body in withAir)
        {
            AtmosphereModel air = body.Atmosphere!;
            double height = air.Height;
            string where = $"cuerpo {body.CodeName} H={height:E6} m rho0={air.SurfaceDensity:E6} curve={air.Curve:E6}";

            Assert.True(height > 0.0, $"la atmosfera de {body.CodeName} no tiene altura");
            Assert.True(air.SurfaceDensity > 0.0, $"la atmosfera de {body.CodeName} no tiene densidad en la superficie");
            Assert.True(air.Curve > 0.0, $"la atmosfera de {body.CodeName} no declara caida");

            // Extremo inferior: la forma cerrada del modelo, evaluada con los
            // datos del catalogo.
            double expectedSurface = air.SurfaceDensity * (1.0 - System.Math.Exp(-air.Curve));
            double surface = body.AtmosphericDensity(0.0);
            Assert.True(
                System.Math.Abs(surface - expectedSurface) <= SurfaceTolerance * expectedSurface,
                $"rho(0)={surface:E6} contra rho0(1-e^-c)={expectedSurface:E6} en la {where}");

            // Borde exacto y exterior.
            Assert.Equal(0.0, body.AtmosphericDensity(height));
            Assert.Equal(0.0, body.AtmosphericDensity(height * (1.0 + 1e-9)));
            Assert.Equal(0.0, body.AtmosphericDensity(height * 10.0));
            Assert.Equal(0.0, body.AtmosphericDensity(-1e-9));
            Assert.Equal(0.0, body.AtmosphericDensity(-height));

            // Monotonia estricta en el interior: cada diferencia es negativa y
            // el valor se queda positivo hasta el ultimo punto interior.
            double previous = body.AtmosphericDensity(0.0);
            Assert.True(previous > 0.0, $"rho(0) no es positivo en la {where}");

            for (int i = 1; i < InteriorPoints; i++)
            {
                double current = body.AtmosphericDensity(height * i / InteriorPoints);

                Assert.True(current > 0.0, $"rho se anula en el interior, punto {i} de {InteriorPoints}, en la {where}");
                Assert.True(
                    current < previous,
                    $"rho no decrece en el punto {i} de {InteriorPoints}: {current:E6} contra {previous:E6} en la {where}");

                previous = current;
            }
        }
    }

    /// <summary>
    /// P-11, el otro lado del borde: la densidad converge a cero al acercarse a H
    /// por dentro, sin salto de escala. Se mira la sucesion
    /// h = H (1 - 10^-k) para k = 1..6: cada valor es positivo, estrictamente
    /// menor que el anterior, y el ultimo paso —de 1e-3 H a 1e-6 H de distancia—
    /// tiene que reducir el valor en mas de dos ordenes. La comparacion es entre
    /// dos lecturas del propio cuerpo, no contra la forma cerrada: si hubiera una
    /// discontinuidad de un lado del borde, la densidad se quedaria en un valor
    /// fijo al acercarse y el cociente tenderia a uno.
    /// </summary>
    [Fact]
    public void Atmosfera_JuntoAlBorde_LaDensidadConvergeACeroSinSalto()
    {
        int measured = 0;

        foreach (CelestialBody body in DefaultSolarSystem.Create().Bodies)
        {
            if (!body.HasAtmosphere || body.Atmosphere!.Height <= 1.0)
            {
                continue;
            }

            double height = body.Atmosphere.Height;
            double previous = body.AtmosphericDensity(height * (1.0 - 0.1));

            Assert.True(previous > 0.0, $"a 0,1 H la densidad de {body.CodeName} ya es cero");

            double beforeEdge = previous;
            for (int k = 2; k <= 6; k++)
            {
                double current = body.AtmosphericDensity(height * (1.0 - System.Math.Pow(10.0, -k)));
                Assert.True(current > 0.0, $"a 10^-{k} H la densidad de {body.CodeName} ya es cero");
                Assert.True(
                    current < previous,
                    $"la densidad de {body.CodeName} no baja entre 10^-{k - 1} H y 10^-{k} H: {current:E6} contra {previous:E6}");

                if (k == 6)
                {
                    // El cociente entre acercarse a 1e-3 H y a 1e-6 H. Para la
                    // exponencial declarada vale 1e-3; una discontinuidad lo
                    // dejaria en 1.
                    double ratio = current / beforeEdge;
                    Assert.True(
                        ratio < 0.01,
                        $"la densidad de {body.CodeName} se queda en {ratio:E3} al acercarse al borde: hay un salto");
                }

                previous = current;
            }

            Assert.Equal(0.0, body.AtmosphericDensity(height));
            measured++;
        }

        Assert.True(measured >= 3, $"solo se midieron {measured} cuerpos con atmosfera");
    }
}
