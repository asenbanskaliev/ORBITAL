using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña C-03 (riesgo R04): la órbita de cada cuerpo del sistema satisface la
/// vis-viva, el periapsis y la tercera ley con los elementos que el catálogo
/// declara, en todo instante.
///
/// El número de la clase es el de la tarjeta «C-03 · Cónica de los 39 cuerpos
/// por vis-viva» de <c>analisis/c19/C19-CAMPANAS.md</c>: los archivos
/// <c>CampaignCnnTests</c> se numeran por tarjeta y la tabla de equivalencias de
/// ese documento fija el riesgo de cada una.
///
/// **Oráculo independiente.** Tres identidades de libro, escritas en la prueba
/// con los literales congelados del catálogo y evaluadas con <c>r</c> y
/// <c>v</c> que devuelve <see cref="ConicOrbit.StateAt"/>:
/// <code>
/// vis-viva:   v² = mu · (2/r − 1/a)
/// periapsis:  r(ν = 0) = a · (1 − e)
/// período:    T = 2π · sqrt(a³ / mu)
/// </code>
/// con <c>mu = g_padre · R_padre²</c>. Los valores esperados salen todos de la
/// tabla congelada (<see cref="C19CatalogoCongelado"/>), no de los campos del
/// objeto propagado, así que la campaña contrasta la construcción del catálogo
/// contra la ley.
///
/// **Fixture.** Las 39 filas de la tabla. Instantes: <c>t = 0</c> y
/// <c>t = k · T/5</c>, <c>k = 1..4</c>, dentro del primer período. Los 27 cuerpos
/// con <c>e = 0</c> exacto se contrastan además con la invariante circular
/// (<c>r = a</c> y <c>|v| = sqrt(mu/a)</c> constantes): en ellos la vis-viva sola
/// no distingue una elipse de una circunferencia de igual semieje.
///
/// **Tolerancia.** <c>1e-12</c> relativa, derivada en <c>C19-CAMPANAS.md</c>
/// §0.4: ~20 operaciones de redondeo con factor de cancelación
/// <c>1/(1−e) ≤ 1,59</c> dan una cota de 3,5e-15; el margen es 285×. Se contrasta
/// contra el peor error relativo medido en la campaña vecina del mismo bloque de
/// conteo (2,3e-14, <c>PropertyOrbitTests.cs:89-100</c>), que confirma que la
/// cota no está subestimada y que un exponente cambiado en el período (≥ 5 %)
/// sigue estando diez órdenes por encima.
/// </summary>
public class CampaignC03Tests
{
    /// <summary>Tolerancia relativa de las tres identidades del bloque.</summary>
    /// <remarks>
    /// El error medido queda por debajo de <c>1e-15</c>: con la tolerancia
    /// bajada a ese valor la prueba sigue verde, así que la cota de <c>1e-12</c>
    /// tiene más de tres órdenes de margen real.
    /// </remarks>
    private const double Tolerancia = 1e-12;

    /// <summary>Instantes medidos dentro del primer período, incluido <c>t = 0</c>.</summary>
    private const int Instantes = 5;

    /// <summary>
    /// R04: vis-viva, periapsis y período de las 39 órbitas del catálogo, más la
    /// invariante circular de las 27 que tienen excentricidad nula.
    /// </summary>
    [Fact]
    public void VisVivaPeriapsisYPeriodo_EnLosCuerposDelCatalogo_CoincidenConLaLey()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();

        int conOrbita = sistema.Bodies.Count(cuerpo => cuerpo.Parent is not null);
        Assert.True(
            conOrbita == C19CatalogoCongelado.Cuerpos.Length,
            $"el catálogo tiene {conOrbita} cuerpos orbitando y la tabla congelada {C19CatalogoCongelado.Cuerpos.Length}: " +
            "el catálogo cambió y la campaña se revisa a mano");

        int circulares = C19CatalogoCongelado.Cuerpos.Count(fila => fila.E == 0.0);
        Assert.True(
            circulares == 27,
            $"la tabla congelada declara {circulares} órbitas con e = 0 y el catálogo especificado tiene 27");

        int medidas = 0;

        foreach (C19Cuerpo fila in C19CatalogoCongelado.Cuerpos)
        {
            CelestialBody cuerpo = sistema.Require(fila.Code);
            Assert.Same(sistema.Require(fila.Parent), cuerpo.Parent);

            ConicOrbit? orbita = cuerpo.Orbit;
            Assert.True(orbita is not null, $"{fila.Code} no tiene órbita construida ({fila.Where})");

            double mu = C19CatalogoCongelado.Mu(fila);
            double periodo = C19CatalogoCongelado.Periodo(fila);
            double periapsis = fila.A * (1.0 - fila.E);
            string donde = $"{fila.Code} ({fila.Where}) a={fila.A:E6} m e={fila.E} mu={mu:E6} m³/s²";

            // --- Tercera ley, contra el período del objeto --------------------
            double errorPeriodo = System.Math.Abs(orbita!.Period - periodo) / periodo;
            Assert.True(
                errorPeriodo <= Tolerancia,
                $"período del objeto {orbita.Period:E15} s contra T = 2π·sqrt(a³/mu) = {periodo:E15} s " +
                $"({errorPeriodo:E3} relativo, tolerancia {Tolerancia:E1}) en {donde}");

            // --- Periapsis: r(ν = 0) = a (1 − e) -----------------------------
            double radioInicial = orbita.StateAt(0.0).Position.Magnitude;
            double errorPeriapsis = System.Math.Abs(radioInicial - periapsis) / periapsis;
            Assert.True(
                errorPeriapsis <= Tolerancia,
                $"r en el periapsis {radioInicial:E15} m contra a(1−e) = {periapsis:E15} m " +
                $"({errorPeriapsis:E3} relativo, tolerancia {Tolerancia:E1}) en {donde}");

            // --- Vis-viva en cinco instantes del primer período --------------
            for (int k = 0; k < Instantes; k++)
            {
                OrbitalState estado = orbita.StateAt(periodo * k / Instantes);
                double r = estado.Position.Magnitude;
                double velocidadCuadrado = estado.Velocity.SqrMagnitude;
                double esperado = mu * (2.0 / r - 1.0 / fila.A);
                double error = System.Math.Abs(velocidadCuadrado - esperado) / esperado;

                Assert.True(
                    esperado > 0.0,
                    $"la vis-viva da un cuadrado de velocidad no positivo en {donde}, instante {k}");

                Assert.True(
                    error <= Tolerancia,
                    $"vis-viva: v²={velocidadCuadrado:E15} contra mu(2/r − 1/a)={esperado:E15} " +
                    $"({error:E3} relativo, tolerancia {Tolerancia:E1}) en {donde}, instante {k} con " +
                    $"t={periodo * k / Instantes:E6} s r={r:E9} m");

                // Invariante circular de los 27 cuerpos con e = 0 exacto.
                if (fila.E == 0.0)
                {
                    double errorRadio = System.Math.Abs(r - fila.A) / fila.A;
                    double rapidez = estado.Velocity.Magnitude;
                    double rapidezEsperada = System.Math.Sqrt(mu / fila.A);
                    double errorRapidez = System.Math.Abs(rapidez - rapidezEsperada) / rapidezEsperada;

                    Assert.True(
                        errorRadio <= Tolerancia,
                        $"invariante circular: r={r:E15} m contra a={fila.A:E15} m " +
                        $"({errorRadio:E3} relativo, tolerancia {Tolerancia:E1}) en {donde}, instante {k}");

                    Assert.True(
                        errorRapidez <= Tolerancia,
                        $"invariante circular: |v|={rapidez:E15} m/s contra sqrt(mu/a)={rapidezEsperada:E15} m/s " +
                        $"({errorRapidez:E3} relativo, tolerancia {Tolerancia:E1}) en {donde}, instante {k}");
                }

                medidas++;
            }
        }

        Assert.True(
            medidas == Instantes * C19CatalogoCongelado.Cuerpos.Length,
            $"se midieron {medidas} instantes y la tabla cubre {Instantes * C19CatalogoCongelado.Cuerpos.Length}");
    }
}
