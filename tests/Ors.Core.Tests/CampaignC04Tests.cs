using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña C-04 (riesgo R03): el momento angular específico de las 39 órbitas
/// del catálogo vale <c>h = sqrt(mu · p)</c> en todo instante.
///
/// El número de la clase es el de la tarjeta «C-04 · Momento angular específico
/// en rieles, catálogo completo» de <c>analisis/c19/C19-CAMPANAS.md</c>: los
/// archivos <c>CampaignCnnTests</c> se numeran por tarjeta y la tabla de
/// equivalencias de ese documento fija el riesgo de cada una.
///
/// **Oráculo independiente.** La ley con sus constantes, escrita en la prueba:
/// <c>h = sqrt(mu · p)</c> con <c>p = a · (1 − e²)</c> de la tabla congelada y
/// <c>mu = g · R²</c> del padre. El lado medido es el producto vectorial del
/// estado propagado, <c>r × v</c>. Ninguno de los dos lados lee
/// <see cref="ConicOrbit.SemiLatusRectum"/> ni <see cref="CelestialBody.Mass"/>:
/// la campaña contrasta la construcción del catálogo contra la ley, no la
/// construcción contra sí misma.
///
/// **Fixture.** Las 39 filas de <see cref="C19CatalogoCongelado"/>; los estados
/// salen de <see cref="ConicOrbit.StateAt"/> en <c>t = k · T/8</c>, <c>k = 1..8</c>,
/// y las tres órbitas con <c>e ≥ 0,2</c> (Mercurio, Plutón y el Asteroide
/// cercano) se miden además en un segundo período, para que el solver recorra la
/// rama de excentricidad alta fuera del tramo de la primera vuelta.
///
/// **Tolerancia.** <c>1e-12</c> relativa, derivada en
/// <c>C19-CAMPANAS.md</c> §0.4: dos productos, una resta, un producto y una raíz
/// (≈ 6 redondeos de <c>u = 1,1e-16</c>) dan 6,6e-16; el margen es 1500×. Es la
/// misma tolerancia y la misma justificación de
/// <c>PropertyOrbitTests.cs:89-100</c>, ampliada del dominio sintético de la
/// Tierra al catálogo entero.
/// </summary>
public class CampaignC04Tests
{
    /// <summary>
    /// Tolerancia relativa de <c>h</c>. El peor error medido por la prueba
    /// vecina sobre la misma clase de cuenta es 2,3e-14
    /// (<c>PropertyOrbitTests.cs:89-100</c>), así que la cota no está
    /// subestimada. En esta campaña el error medido queda por debajo de
    /// <c>1e-15</c>: con la tolerancia bajada a ese valor la prueba sigue verde.
    /// </summary>
    private const double ToleranciaMomento = 1e-12;

    /// <summary>
    /// R03: para cada cuerpo del catálogo y cada instante medido, el módulo de
    /// <c>r × v</c> vale <c>sqrt(mu · a · (1 − e²))</c> y su signo es el sentido
    /// de giro declarado.
    /// </summary>
    [Fact]
    public void MomentoAngularEspecifico_EnLosCuerposDelCatalogo_EsRaizDeMuPorP()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();

        int conOrbita = sistema.Bodies.Count(cuerpo => cuerpo.Parent is not null);
        Assert.True(
            conOrbita == C19CatalogoCongelado.Cuerpos.Length,
            $"el catálogo tiene {conOrbita} cuerpos orbitando y la tabla congelada {C19CatalogoCongelado.Cuerpos.Length}: " +
            "el catálogo cambió y la campaña se revisa a mano");

        int medidos = 0;

        foreach (C19Cuerpo fila in C19CatalogoCongelado.Cuerpos)
        {
            CelestialBody cuerpo = sistema.Require(fila.Code);
            CelestialBody padre = sistema.Require(fila.Parent);

            Assert.Same(padre, cuerpo.Parent);

            ConicOrbit? orbita = cuerpo.Orbit;
            Assert.True(orbita is not null, $"{fila.Code} no tiene órbita construida ({fila.Where})");

            (double gravedad, double radio, string dondePadre) = C19CatalogoCongelado.Padre(fila.Parent);
            double mu = C19CatalogoCongelado.Mu(fila);
            double esperado = System.Math.Sqrt(mu * C19CatalogoCongelado.SemiLatusRectum(fila));
            double periodo = C19CatalogoCongelado.Periodo(fila);

            Assert.True(esperado > 0.0, $"sqrt(mu p) no es positivo en {fila.Code}");

            // Las tres órbitas con e >= 0,2 se miden en un segundo período: el
            // solver recorre la rama de excentricidad alta y el barrido fuera del
            // período lo vigila.
            int ultimoInstante = fila.E >= 0.2 ? 16 : 8;

            for (int k = 1; k <= ultimoInstante; k++)
            {
                OrbitalState estado = orbita!.StateAt(periodo * k / 8.0);
                double momento = Vec2d.Cross(estado.Position, estado.Velocity);
                double error = System.Math.Abs(System.Math.Abs(momento) - esperado) / esperado;

                string donde =
                    $"{fila.Code} ({fila.Where}) instante {k}/8 con T={periodo:E6} s " +
                    $"mu={mu:E6} m³/s² (g={gravedad} R={radio:E6} m, {dondePadre}) e={fila.E}";

                Assert.True(
                    System.Math.Sign(momento) == fila.Direction,
                    $"el momento angular tiene el sentido contrario al declarado: h={momento:E6} " +
                    $"contra un sentido esperado {fila.Direction}, en {donde}");

                Assert.True(
                    System.Math.Abs(momento) > 0.0,
                    $"el momento angular se anuló (r y v alineados, fuera de la cónica) en {donde}");

                Assert.True(
                    error <= ToleranciaMomento,
                    $"h medido={System.Math.Abs(momento):E15} contra sqrt(mu p)={esperado:E15} " +
                    $"({error:E3} relativo, tolerancia {ToleranciaMomento:E1}) en {donde}");

                medidos++;
            }
        }

        // Cada cuerpo aporta sus 8 instantes y los tres excéntricos otros 8: 336.
        int esperados = 8 * C19CatalogoCongelado.Cuerpos.Length + 8 * C19CatalogoCongelado.Cuerpos.Count(fila => fila.E >= 0.2);
        Assert.True(medidos == esperados, $"se midieron {medidos} instantes y la tabla cubre {esperados}");
    }
}
