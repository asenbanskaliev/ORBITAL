using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña C-05 (riesgo R02): el estado que propaga la cónica de cada órbita
/// excéntrica del catálogo satisface la ecuación de Kepler
/// <c>M = E − e·sin E</c> con <c>M</c> avanzando a <c>n = sqrt(mu / a³)</c> por
/// segundo.
///
/// El número de la clase es el de la tarjeta «C-05 · Residuo de Kepler en las 12
/// órbitas excéntricas del catálogo» de <c>analisis/c19/C19-CAMPANAS.md</c>: los
/// archivos <c>CampaignCnnTests</c> se numeran por tarjeta y la tabla de
/// equivalencias de ese documento fija el riesgo de cada una.
///
/// **La regla <c>k</c> no se usa acá.** El encargo de la tanda la menciona junto
/// con este riesgo, pero la regla <c>k = ceil(300 · delta)</c> con
/// <c>delta = 30π·dt·sqrt(mu)/(rp^{3/2}(1−e)^{5/2})</c> pertenece a la tarjeta
/// «C-02 · Período medido contra T = 2π√(a³/mu)» de ese documento (riesgo R13):
/// elige el paso de integración para que la energía acumulada no arruine el
/// período **medido sobre el integrador**. Esta campaña mide la propagación
/// analítica (<see cref="ConicOrbit.StateAt"/>), que no tiene <c>dt</c>: no hay
/// paso que elegir y la regla no aplicaría a ninguna muestra. Esa tarjeta tiene su
/// propia campaña, <see cref="CampaignC02Tests"/>, que mide el período sobre
/// <see cref="RigidBody2D.Step"/> y sobre el tope del simulador.
///
/// **Oráculo independiente.** El mismo de <c>PropertyOrbitTests.cs:274-300</c>,
/// escrito acá con el <c>mu</c> del padre y con los elementos de la tabla
/// congelada, sin leer nada del propagador:
/// <code>
/// cos E = (1 − r/a) / e
/// sin E = (r · v) / (e · sqrt(mu · a))        (r · v = r · dr/dt, ya en el sentido del movimiento)
/// M     = E − e · sin E
/// M(t)  = n · t                               con n = sqrt(mu / a³)
/// </code>
/// La corrección de sentido no hace falta: <c>r · v</c> es la derivada de
/// <c>r</c> y ya tiene el signo del movimiento, así que la anomalía que sale es
/// la del sentido de giro de la órbita, igual que el <c>n·t</c> esperado.
///
/// **Fixture.** Las 12 filas con <c>e &gt; 0</c> de
/// <see cref="C19CatalogoCongelado"/>; instantes <c>t = k · T/8</c>, <c>k = 1..8</c>.
/// Las 27 órbitas con <c>e = 0</c> quedan fuera por construcción: la deducción
/// divide por la excentricidad.
///
/// **Tolerancia.** <c>1e-11</c> rad, con la cuenta de
/// <c>C19-CAMPANAS.md</c> §C-05 recalculada para el catálogo: el redondeo del
/// estado dividido por <c>e</c> se amplifica 500× en Nix (<c>e = 0,002</c>, el
/// mínimo) y da 1,1e-13; el término de la anomalía media aporta 1,4e-15; la suma
/// queda en 1,2e-13 y la tolerancia deja 83× de margen, cuatro órdenes por debajo
/// de <c>KeplerSolver.Tolerance = 1e-7</c>, que es la sensibilidad que se vigila.
/// </summary>
public class CampaignC05Tests
{
    /// <summary>Tolerancia del residuo de Kepler, en radianes.</summary>
    /// <remarks>
    /// El peor residuo medido sobre las 96 evaluaciones es <c>1,6e-14</c> rad
    /// (Mercurio, instante 1/8), por debajo de la cota derivada de
    /// <c>1,2e-13</c>: la tolerancia deja 630× sobre lo medido.
    /// </remarks>
    private const double ToleranciaResiduo = 1e-11;

    /// <summary>Instantes medidos por órbita, repartidos en el primer período.</summary>
    private const int Instantes = 8;

    /// <summary>
    /// Excentricidad mínima para considerar una órbita «excéntrica» del catálogo.
    /// La tabla declara 12 y las otras 27 tienen <c>e = 0</c> exacto en el
    /// catálogo; las circulares reconstruidas pueden quedar con una
    /// excentricidad de redondeo del orden de 1e-17, que este piso descarta.
    /// </summary>
    private const double ExcentricidadMinima = 1e-6;

    /// <summary>
    /// R02: en las 12 órbitas excéntricas del catálogo, la anomalía media
    /// deducida del estado propagado avanza exactamente a
    /// <c>n = sqrt(mu / a³)</c> por segundo.
    /// </summary>
    [Fact]
    public void ResiduoDeKepler_EnLasOrbitasExcentricasDelCatalogo_LaAnomaliaMediaAvanzaAN()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();

        var excentricosDelCatalogo = sistema.Bodies
            .Where(cuerpo => cuerpo.Parent is not null && (cuerpo.Orbit?.Eccentricity ?? 0.0) >= ExcentricidadMinima)
            .ToList();

        Assert.True(
            excentricosDelCatalogo.Count == 12,
            $"el catálogo tiene {excentricosDelCatalogo.Count} órbitas con e > 0 y la campaña espera 12: " +
            "el catálogo cambió y la campaña se revisa a mano");

        Assert.True(
            C19CatalogoCongelado.Excentricos.Count() == excentricosDelCatalogo.Count,
            $"la tabla congelada declara {C19CatalogoCongelado.Excentricos.Count()} órbitas excéntricas " +
            $"y el catálogo {excentricosDelCatalogo.Count}");

        var codigosCongelados = new HashSet<string>(C19CatalogoCongelado.Excentricos.Select(fila => fila.Code));
        foreach (CelestialBody cuerpo in excentricosDelCatalogo)
        {
            Assert.True(
                codigosCongelados.Contains(cuerpo.CodeName),
                $"la órbita excéntrica {cuerpo.CodeName} no está en la tabla congelada");
        }

        int medidos = 0;

        foreach (C19Cuerpo fila in C19CatalogoCongelado.Excentricos)
        {
            CelestialBody cuerpo = sistema.Require(fila.Code);
            ConicOrbit? orbita = cuerpo.Orbit;
            Assert.True(orbita is not null, $"{fila.Code} no tiene órbita construida ({fila.Where})");

            double mu = C19CatalogoCongelado.Mu(fila);
            double n = System.Math.Sqrt(mu / (fila.A * fila.A * fila.A));
            double periodo = C19CatalogoCongelado.Periodo(fila);

            for (int k = 1; k <= Instantes; k++)
            {
                double tiempo = periodo * k / Instantes;
                OrbitalState estado = orbita!.StateAt(tiempo);

                double radio = estado.Position.Magnitude;
                double energia = estado.Velocity.SqrMagnitude / 2.0 - mu / radio;
                double momento = Vec2d.Cross(estado.Position, estado.Velocity);

                // Guarda del fixture: el estado tiene que seguir sobre la misma
                // cónica. Si la excentricidad deducida se separa, lo que se mide
                // abajo no es la ecuación de Kepler y el rojo no sería de ella.
                double excentricidadMedida = System.Math.Sqrt(System.Math.Max(
                    1.0 + 2.0 * energia * momento * momento / (mu * mu),
                    0.0));

                string donde =
                    $"{fila.Code} ({fila.Where}) instante {k}/{Instantes} t={tiempo:E6} s " +
                    $"a={fila.A:E6} m e={fila.E} mu={mu:E6} m³/s²";

                Assert.True(
                    System.Math.Abs(excentricidadMedida - fila.E) <= 1e-9 * fila.E,
                    $"la excentricidad del estado propagado es {excentricidadMedida:0.############} y el catálogo " +
                    $"declara {fila.E:0.############}: el estado se salió de la cónica, en {donde}");

                double coseno = (1.0 - radio / fila.A) / fila.E;
                double seno = Vec2d.Dot(estado.Position, estado.Velocity) / (fila.E * System.Math.Sqrt(mu * fila.A));
                double anomaliaExcentrica = System.Math.Atan2(seno, coseno);
                double anomaliaMediaMedida = anomaliaExcentrica - fila.E * System.Math.Sin(anomaliaExcentrica);
                double anomaliaMediaEsperada = n * tiempo;
                double residuo = MathUtil.NormalizeAngle(anomaliaMediaMedida - anomaliaMediaEsperada);

                Assert.True(
                    System.Math.Abs(residuo) <= ToleranciaResiduo,
                    $"residuo de Kepler {residuo:E3} rad (tolerancia {ToleranciaResiduo:E1}) en {donde}: " +
                    $"M medido={anomaliaMediaMedida:E9} M esperado=n·t={anomaliaMediaEsperada:E9} " +
                    $"n={n:E9} rad/s r={radio:E9} m");

                medidos++;
            }
        }

        int esperados = Instantes * C19CatalogoCongelado.Excentricos.Count();
        Assert.True(medidos == esperados, $"se midieron {medidos} instantes y la tabla cubre {esperados}");
    }
}
