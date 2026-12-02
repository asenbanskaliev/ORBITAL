using Ors.Core.Numerics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «gravedad» de C14 (item 582): ley del cuadrado inverso sobre todos los
/// cuerpos del sistema por defecto (P-10, R04).
///
/// El oraculo principal no lee ningun valor del codigo: si se triplica la
/// distancia, la gravedad cae a la novena parte, y ese cociente 9 sale de la ley
/// y nada mas. La escala absoluta se afirma aparte con la relacion declarada
/// mu = g0 R^2, y el valor en la superficie con g0 del catalogo.
///
/// El dominio es el sistema por defecto entero: los cuerpos que el juego
/// distribuye, no uno elegido a mano.
/// </summary>
public class PropertyGravityTests
{
    /// <summary>Tolerancia de la ley, relativa. El cociente de magnitudes no tiene mas error que el redondeo.</summary>
    private const double RatioTolerance = 1e-12;

    /// <summary>
    /// Tolerancia de la magnitud absoluta, relativa a mu/r^2. La cuenta del
    /// codigo es una division y una normalizacion; el error esperado es de dos
    /// unidades de redondeo. La cota deja tres ordenes de margen y sigue siendo
    /// cuatro ordenes mas fina que cualquier mutacion del exponente.
    /// </summary>
    private const double MagnitudeTolerance = 1e-12;

    /// <summary>
    /// P-10: para cada cuerpo del sistema y cada par de distancias, la magnitud
    /// de la gravedad cumple |g(r1)| / |g(r2)| = (r2/r1)^2; el vector apunta al
    /// centro; |g(R)| = g0; y |g(r)| = mu/r^2 con mu = g0 R^2.
    /// </summary>
    [Fact]
    public void Gravedad_EnTodosLosCuerpos_SigueLaLeyDelCuadradoInverso()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        var bodies = system.Bodies;

        // El dominio tiene que ser el sistema, no un cuerpo suelto: con menos de
        // diez la propiedad no dice nada del catalogo.
        Assert.True(bodies.Count >= 10, $"el sistema por defecto trae {bodies.Count} cuerpos");

        // Angulos para que la muestra no caiga siempre sobre el eje x.
        double[] angles = { 0.0, 0.7, 2.1, -1.3, 3.0 };

        foreach (CelestialBody body in bodies)
        {
            Assert.True(body.Radius > 0.0, $"el cuerpo {body.CodeName} no tiene radio");

            for (int a = 0; a < angles.Length; a++)
            {
                double near = body.Radius * (1.0001 + 0.5 * a);
                double far = near * 3.0;

                Vec2d nearPosition = Vec2d.FromAngle(angles[a], near);
                Vec2d farPosition = Vec2d.FromAngle(angles[a] + 0.4, far);

                Vec2d nearGravity = body.GravityAt(nearPosition);
                Vec2d farGravity = body.GravityAt(farPosition);

                string where = $"cuerpo {body.CodeName} angulo {angles[a]} r={near:E6} m";

                Assert.True(nearGravity.Magnitude > 0.0, $"gravedad nula en la {where}");
                Assert.True(farGravity.Magnitude > 0.0, $"gravedad nula a 3 r en la {where}");

                // Oracion de la ley, sin ningun valor del codigo: al triplicar la
                // distancia la magnitud cae a la novena parte.
                double ratio = nearGravity.Magnitude / farGravity.Magnitude;
                Assert.True(
                    System.Math.Abs(ratio - 9.0) <= RatioTolerance * 9.0,
                    $"el cociente |g(r)|/|g(3r)| vale {ratio:0.############} y la ley pide 9 en la {where}");

                // Escala declarada: mu = g0 R^2.
                double mu = body.SurfaceGravity * body.Radius * body.Radius;
                double expected = mu / (near * near);
                Assert.True(
                    System.Math.Abs(nearGravity.Magnitude - expected) <= MagnitudeTolerance * expected,
                    $"|g|={nearGravity.Magnitude:E6} contra mu/r^2={expected:E6} en la {where}");

                // Direccion: opuesta al vector posicion, sin componente lateral.
                Assert.True(
                    System.Math.Abs(Vec2d.Cross(nearPosition, nearGravity)) <= 1e-12 * nearPosition.Magnitude * nearGravity.Magnitude,
                    $"la gravedad no es radial en la {where}");
                Assert.True(
                    Vec2d.Dot(nearPosition.Normalized, nearGravity.Normalized) < -0.999999999999,
                    $"la gravedad no apunta al centro en la {where}");
            }

            // En la superficie la gravedad vale exactamente g0 del catalogo.
            Vec2d surface = new(body.Radius, 0.0);
            Assert.True(
                System.Math.Abs(body.GravityAt(surface).Magnitude - body.SurfaceGravity) <= MagnitudeTolerance * body.SurfaceGravity,
                $"la gravedad en la superficie de {body.CodeName} no vale g0={body.SurfaceGravity}");
        }
    }

    /// <summary>
    /// P-10, limite declarado: por debajo de r^2 = 1e-12 el codigo devuelve cero
    /// para no dividir por una singularidad. La prueba fija el borde por los dos
    /// lados con el literal de la especificacion (no con la constante del
    /// codigo): a 5e-7 m de distancia (r^2 = 2,5e-13) devuelve cero, y a 1e-5 m
    /// (r^2 = 1e-10) la ley sigue valiendo.
    /// </summary>
    [Fact]
    public void Gravedad_EnElCentro_DevuelveCeroYLaLeyVuelveAlPasarElBorde()
    {
        CelestialBody earth = DefaultSolarSystem.Create().Require("Earth");

        Assert.Equal(Vec2d.Zero, earth.GravityAt(Vec2d.Zero));
        Assert.Equal(Vec2d.Zero, earth.GravityAt(new Vec2d(0.0, 5e-7)));
        Assert.Equal(Vec2d.Zero, earth.GravityAt(new Vec2d(-5e-7, 0.0)));

        // Justo por encima del borde la ley se reanuda: el cero no es una rama
        // que tape el resto del dominio.
        foreach (double radius in new[] { 1e-5, 1e-3, 1.0 })
        {
            double expected = earth.Mass / (radius * radius);
            double measured = earth.GravityAt(new Vec2d(radius, 0.0)).Magnitude;
            Assert.True(
                System.Math.Abs(measured - expected) <= 1e-12 * expected,
                $"a {radius:E3} m la gravedad vale {measured:E6} y la ley pide {expected:E6}");
        }
    }
}
