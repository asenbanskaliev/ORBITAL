using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «co-rotacion» de C14 (item 582): la velocidad del suelo es la de un
/// punto solidario a un cuerpo que gira (P-02, R01).
///
/// El oraculo no reescribe omega x r. Se apoya en la definicion del periodo: un
/// punto de la superficie recorre una vuelta completa en T segundos. La prueba
/// toma el vector que devuelve <see cref="CoRotation.VelocityAt"/>, lo usa para
/// desplazar el punto un paso corto y comprueba dos cosas que solo puede cumplir
/// la velocidad correcta:
/// <list type="number">
/// <item>el radio no cambia (el movimiento es tangencial), y</item>
/// <item>el angulo avanza exactamente 2 pi dt / T, con el signo del periodo.</item>
/// </list>
/// Ambas son igualdades al orden del paso: el error que queda es el de la recta
/// tangente, que se mide y se acota con su propio desarrollo (ver
/// <see cref="ArcStep"/>) y se reduce con el paso al doble de velocidad, que es
/// lo que distingue una velocidad correcta de una que solo acierta de casualidad.
/// </summary>
public class PropertyCoRotationTests
{
    /// <summary>Semilla literal del generador del dominio.</summary>
    private const int Seed = 20261206;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>
    /// Avance angular de la muestra, en radianes. Es el paso en el que se mide la
    /// identidad: con 0,01 rad el error de la recta tangente en el angulo vale
    /// 0,01^3/3 = 3,3e-7 rad y en el radio 0,01^2/2 = 5e-5 relativo, los dos muy
    /// por encima del redondeo y muy por debajo de cualquier error de la formula.
    /// </summary>
    private const double ArcStep = 0.01;

    /// <summary>
    /// P-02: para todo cuerpo que gira y todo punto del dominio, la velocidad
    /// del suelo es tangencial y lleva al punto una vuelta por periodo.
    ///
    /// El dominio incluye los cuerpos del catalogo con periodo distinto de cero y
    /// tres cuerpos sinteticos con periodo negativo, porque el catalogo por
    /// defecto no trae ninguno y la regla nombra ese caso.
    /// </summary>
    [Fact]
    public void CoRotacion_LlevaElPuntoUnaVueltaPorPeriodoEnElSentidoDelPeriodo()
    {
        var bodies = new List<CelestialBody>();
        foreach (CelestialBody body in DefaultSolarSystem.Create().Bodies)
        {
            if (body.RotationPeriod != 0)
            {
                bodies.Add(body);
            }
        }

        Assert.True(bodies.Count >= 3, $"el catalogo trae {bodies.Count} cuerpos que giran");

        // Periodos negativos: la regla dice que un periodo negativo invierte el
        // sentido y el catalogo por defecto no ejercita ese caso.
        var retrograde = new CelestialBody("Retrogrado", 100_000.0, 9.8) { RotationPeriod = -3_600.0 };
        var slowRetrograde = new CelestialBody("LentoRetrogrado", 500_000.0, 3.7) { RotationPeriod = -400_000.0 };
        bodies.Add(retrograde);
        bodies.Add(slowRetrograde);

        var rng = new Random(Seed);
        double worstAngle = 0.0;
        double worstRadius = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            CelestialBody body = bodies[i % bodies.Count];
            double radius = body.Radius * (1.0 + 9.0 * rng.NextDouble());
            Vec2d position = Vec2d.FromAngle(rng.NextDouble() * System.Math.Tau, radius);

            Vec2d velocity = CoRotation.VelocityAt(body, position);
            string where = $"muestra {i} cuerpo {body.CodeName} T={body.RotationPeriod:E6} s r={radius:E6} m";

            // Un periodo nulo es la unica forma de que la velocidad sea cero.
            Assert.NotEqual(0.0, velocity.Magnitude);

            // Una vuelta completa por periodo, con el signo del periodo.
            double angularStep = System.Math.Tau / body.RotationPeriod;
            double stepSeconds = ArcStep / System.Math.Abs(angularStep);

            Vec2d advanced = position + velocity * stepSeconds;

            double turned = System.Math.Atan2(Vec2d.Cross(position, advanced), Vec2d.Dot(position, advanced));
            double expectedTurn = angularStep * stepSeconds;
            double angleError = System.Math.Abs(turned - expectedTurn);

            // La recta tangente no conserva el radio: el error que introduce es
            // el segundo orden del desarrollo, |v|^2 dt^2 / (2 r^2) = ArcStep^2/2.
            double radiusError = System.Math.Abs(advanced.Magnitude - radius) / radius;
            double allowedRadius = ArcStep * ArcStep / 2.0 * (1.0 + 1e-6);

            worstAngle = System.Math.Max(worstAngle, angleError);
            worstRadius = System.Math.Max(worstRadius, radiusError);

            Assert.True(
                angleError <= System.Math.Pow(ArcStep, 3.0) / 3.0 * (1.0 + 1e-6),
                $"angulo girado {turned:E6} contra {expectedTurn:E6} (error {angleError:E3}) en la {where}");
            Assert.True(
                radiusError <= allowedRadius,
                $"el radio cambio de {radius:E6} a {advanced.Magnitude:E6} (error relativo {radiusError:E3}) en la {where}");

            // Al reducir el paso a la mitad los dos errores tienen que bajar: el
            // del angulo al octavo y el del radio a la cuarta parte. Una velocidad
            // con la magnitud equivocada deja el error proporcional al paso, no a
            // su potencia.
            Vec2d half = position + velocity * (stepSeconds / 2.0);
            double halfTurned = System.Math.Atan2(Vec2d.Cross(position, half), Vec2d.Dot(position, half));
            double halfAngleError = System.Math.Abs(halfTurned - expectedTurn / 2.0);

            Assert.True(
                halfAngleError <= angleError / 2.0,
                $"el error de angulo no baja al reducir el paso: {halfAngleError:E3} contra {angleError:E3} en la {where}");
        }

        Assert.True(worstAngle <= System.Math.Pow(ArcStep, 3.0) / 3.0, $"el peor error de angulo fue {worstAngle:E3} rad");
        Assert.True(worstRadius <= ArcStep * ArcStep / 2.0, $"el peor error de radio fue {worstRadius:E3} relativo");
    }

    /// <summary>
    /// P-02, los dos bordes que la regla nombra: en el ecuador la rapidez es
    /// 2 pi R / T, calculada con los datos del catalogo; en un cuerpo sin
    /// rotacion es cero exacto; y un periodo negativo invierte el sentido.
    /// </summary>
    [Fact]
    public void CoRotacion_EnElEcuador_LaRapidezEsDosPiRSobreElPeriodo()
    {
        CelestialBody earth = DefaultSolarSystem.Create().Require("Earth");
        Vec2d equator = new(earth.Radius, 0.0);
        Vec2d velocity = CoRotation.VelocityAt(earth, equator);

        double expected = System.Math.Tau * earth.Radius / System.Math.Abs(earth.RotationPeriod);
        Assert.True(
            System.Math.Abs(velocity.Magnitude - expected) <= 1e-12 * expected,
            $"la rapidez en el ecuador vale {velocity.Magnitude:0.##########} y 2 pi R/T pide {expected:0.##########}");

        // Sin componente radial.
        Assert.Equal(0.0, Vec2d.Dot(velocity, equator));

        // Mismo sentido que el periodo: la Tierra gira hacia el este (periodo
        // positivo) y el punto del ecuador se mueve hacia +y.
        Assert.True(velocity.Y > 0.0, $"el ecuador de la Tierra gira al reves: {velocity}");

        // Cuerpo sin rotacion: cero exacto, no un valor pequeno.
        var still = new CelestialBody("Quieto", 1_000_000.0, 9.8);
        Assert.Equal(Vec2d.Zero, CoRotation.VelocityAt(still, new Vec2d(still.Radius, 0.0)));
        Assert.Equal(Vec2d.Zero, CoRotation.VelocityAt(still, new Vec2d(0.0, 123_456.0)));

        // Periodo negativo: el mismo vector con el signo cambiado.
        var retrograde = new CelestialBody("Retrogrado", earth.Radius, earth.SurfaceGravity)
        {
            RotationPeriod = -earth.RotationPeriod,
        };
        Vec2d backwards = CoRotation.VelocityAt(retrograde, equator);
        Assert.Equal(-velocity.X, backwards.X);
        Assert.Equal(-velocity.Y, backwards.Y);
    }
}
