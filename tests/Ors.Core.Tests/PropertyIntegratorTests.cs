using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «integrador» de C14 (item 582): el orden de Euler semi-implicito
/// (P-14, P0) y la ecuacion del cohete contrastada con la integral de la
/// aceleracion.
///
/// El oraculo del orden no es la estabilidad: es la identidad de un paso. Con
/// aceleracion <c>a</c> y paso <c>dt</c>, el esquema semi-implicito devuelve
/// <c>v' = v + a dt</c> y <c>r' = r + v' dt = r + v dt + a dt^2</c>, mientras que
/// el explicito devuelve <c>r' = r + v dt</c>. La diferencia entre los dos es
/// <c>a dt^2</c>, que en el borde mas debil del dominio (r = 6 R) vale 1,9e-10
/// relativo a |r|: unas doscientas veces la tolerancia de la identidad, asi que
/// la prueba distingue el orden y no solo la estabilidad.
///
/// <c>RigidBody2D.Step</c> se usa directo, con la gravedad calculada en la prueba
/// (g = -mu r_hat / r^2), asi que la aceleracion que entra al paso no viene del
/// simulador.
/// </summary>
public class PropertyIntegratorTests
{
    /// <summary>Semilla literal del generador del paso unico.</summary>
    private const int StepSeed = 20261203;

    /// <summary>Semilla literal del generador de la deriva de energia.</summary>
    private const int DriftSeed = 20261204;

    /// <summary>Semilla literal del generador del delta-v.</summary>
    private const int DeltaVSeed = 20261205;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>
    /// Muestras de la deriva de energia. Son veinte y no cien porque cada una
    /// integra <see cref="DriftSteps"/> pasos: cuatro mil pasos por muestra ya
    /// separa las dos familias y cien muestras solo repetirian la misma cuenta.
    /// </summary>
    private const int DriftSamples = 20;

    /// <summary>
    /// Factor minimo entre la deriva del explicito y la desviacion del
    /// semi-implicito. Medido: el semi-implicito se desvia 1,9e-9 relativo de la
    /// energia inicial y el explicito gana al menos 1,8e-4, o sea un factor
    /// 92 531. El umbral de 100 deja tres ordenes de margen y sigue separando los
    /// dos esquemas, que es lo unico que la regla pide.
    /// </summary>
    private const double MinimumDriftRatio = 100.0;

    /// <summary>
    /// Pasos de la corrida de deriva. Cuatro mil pasos de <see cref="StepSeconds"/>
    /// son 200 s simulados, un 13 % del periodo de la orbita mas baja del
    /// dominio: suficiente para que el explicito acumule su ganancia sin que la
    /// orbita se deforme hasta salir del dominio.
    /// </summary>
    private const int DriftSteps = 4_000;

    /// <summary>
    /// Paso de integracion documentado, en segundos simulados. Literal fijo: es
    /// el paso que el modelo declara (<c>FlightSimulator.MaxPhysicsStep = 0.05</c>)
    /// y la prueba no lo lee de la constante, porque una mutacion del paso
    /// moveria tambien el valor esperado.
    /// </summary>
    private const double StepSeconds = 0.05;

    /// <summary>Radio de la Luna: literal de <c>DefaultSolarSystem</c>.</summary>
    private const double MoonRadius = 86_500.0;

    /// <summary>Parametro gravitacional de la Luna: mu = g0 R^2 con g0 = 1,42 m/s^2.</summary>
    private const double MoonMu = 1.42 * MoonRadius * MoonRadius;

    /// <summary>
    /// Tolerancia de la identidad del paso, relativa a la magnitud de la
    /// posicion o de la velocidad.
    ///
    /// Cuenta de la cota: la identidad tiene tres terminos (r, v dt, a dt^2) y
    /// cada uno arrastra el redondeo de un producto, ~1,1e-16 relativo a su
    /// propia magnitud. El termino dominante es r, de 1e5 m, asi que el error
    /// absoluto es ~1e-11 m y el relativo ~1e-16. La tolerancia de 1e-12 deja
    /// cuatro ordenes de margen, y la diferencia entre los dos ordenes
    /// (|a| dt^2 / r, del orden de 2,5e-8 en el dominio) sigue siendo 250 veces
    /// mayor que ella: la prueba no puede dejar de distinguir el orden.
    /// </summary>
    private const double StepTolerance = 1e-12;

    /// <summary>
    /// P-14: el paso del cuerpo rigido actualiza primero la velocidad y despues
    /// la posicion con la velocidad nueva.
    ///
    /// Se afirman las dos mitades por separado, porque una mutacion puede
    /// cambiar solo una: <c>v' = v + a dt</c> y <c>r' = r + v dt + a dt^2</c>. El
    /// mensaje de un rojo trae la muestra y su estado, asi que el caso se repite
    /// con la semilla literal.
    /// </summary>
    [Fact]
    public void PasoUnico_ActualizaLaVelocidadYDespuesLaPosicionConLaVelocidadNueva()
    {
        var rng = new Random(StepSeed);
        double smallestGap = double.PositiveInfinity;

        for (int i = 0; i < Samples; i++)
        {
            // Radio entre 1,2 y 6 radios lunares: por encima del terreno y lejos
            // de la singularidad de la gravedad.
            double radius = MoonRadius * (1.2 + 4.8 * rng.NextDouble());
            double angle = rng.NextDouble() * System.Math.Tau;
            double speed = System.Math.Sqrt(MoonMu / radius) * (0.7 + 0.6 * rng.NextDouble());
            int sense = rng.Next(2) == 0 ? 1 : -1;

            var position = Vec2d.FromAngle(angle, radius);
            var velocity = Vec2d.FromAngle(angle + sense * System.Math.PI / 2.0, speed);

            // Gravedad de libro, calculada aca: g = -mu r / |r|^3.
            Vec2d gravity = position * (-MoonMu / (radius * radius * radius));

            var body = new RigidBody2D(position, velocity, mass: 10.0, inertia: 1.0);
            body.Step(StepSeconds, gravity);

            string where = $"muestra {i} r={radius:E3} m v={speed:E3} m/s angulo={angle:0.####}";

            Vec2d expectedVelocity = velocity + gravity * StepSeconds;
            Vec2d expectedPosition = position + expectedVelocity * StepSeconds;

            Assert.True(
                (body.Velocity - expectedVelocity).Magnitude <= StepTolerance * velocity.Magnitude,
                $"velocidad {body.Velocity} contra {expectedVelocity} en la {where}");
            Assert.True(
                (body.Position - expectedPosition).Magnitude <= StepTolerance * position.Magnitude,
                $"posicion {body.Position} contra {expectedPosition} en la {where}");

            // El explicito habria dejado la posicion en r + v dt. La distancia
            // entre las dos predicciones es |a| dt^2 y se guarda el minimo de la
            // corrida: es lo que mide si la prueba puede distinguir el orden.
            double gap = (expectedPosition - (position + velocity * StepSeconds)).Magnitude;
            smallestGap = System.Math.Min(smallestGap, gap / position.Magnitude);
        }

        Assert.True(
            smallestGap > 20.0 * StepTolerance,
            $"la diferencia entre los dos ordenes baja a {smallestGap:E3} relativo: la prueba no distingue el orden");
    }

    /// <summary>
    /// P-14, segunda mitad: en una orbita circular el semi-implicito mantiene la
    /// energia en una banda que no crece, mientras que el explicito gana energia
    /// de forma acumulativa.
    ///
    /// El explicito no es codigo del repositorio: se escribe aca abajo, con la
    /// misma gravedad, para que la comparacion sea entre dos esquemas y no entre
    /// el simulador y si mismo. Es el oraculo que el inventario propone: el signo
    /// y la magnitud de la deriva distinguen el orden, la estabilidad sola no.
    ///
    /// Los numeros medidos estan en el comentario de la asercion; el umbral se
    /// fija con ellos pero se deriva del mecanismo (error por paso O(dt^2) con
    /// cancelacion de primer orden en el semi-implicito).
    /// </summary>
    [Fact]
    public void OrbitaCircular_ElSemiImplicitoAcotaLaEnergiaYElExplicitoLaGana()
    {
        var rng = new Random(DriftSeed);
        double worstSemi = 0.0;
        double worstRatio = double.PositiveInfinity;

        for (int i = 0; i < DriftSamples; i++)
        {
            double radius = MoonRadius * (1.2 + 1.8 * rng.NextDouble());
            var position = Vec2d.FromAngle(rng.NextDouble() * System.Math.Tau, radius);
            var velocity = new Vec2d(-position.Y, position.X) * (System.Math.Sqrt(MoonMu / radius) / radius);

            double energy0 = SpecificEnergy(position, velocity);
            Assert.True(energy0 < 0.0, $"la muestra {i} no arranca en una orbita cerrada");

            var semi = new RigidBody2D(position, velocity, mass: 10.0, inertia: 1.0);
            Vec2d explicitPosition = position;
            Vec2d explicitVelocity = velocity;

            double semiWorst = 0.0;
            double explicitPrevious = energy0;

            for (int step = 0; step < DriftSteps; step++)
            {
                // Semi-implicito: el del repositorio.
                semi.Step(StepSeconds, Gravity(semi.Position));

                // Explicito: posicion con la velocidad vieja, despues velocidad.
                Vec2d acceleration = Gravity(explicitPosition);
                explicitPosition += explicitVelocity * StepSeconds;
                explicitVelocity += acceleration * StepSeconds;

                double semiEnergy = SpecificEnergy(semi.Position, semi.Velocity);
                semiWorst = System.Math.Max(semiWorst, System.Math.Abs(semiEnergy - energy0) / System.Math.Abs(energy0));

                double explicitEnergy = SpecificEnergy(explicitPosition, explicitVelocity);
                Assert.True(
                    explicitEnergy > explicitPrevious,
                    $"el explicito no gano energia en la muestra {i} paso {step}: {explicitEnergy:E6} contra {explicitPrevious:E6}");
                explicitPrevious = explicitEnergy;
            }

            double explicitGain = (explicitPrevious - energy0) / System.Math.Abs(energy0);
            double ratio = explicitGain / System.Math.Max(semiWorst, 1e-300);

            worstSemi = System.Math.Max(worstSemi, semiWorst);
            worstRatio = System.Math.Min(worstRatio, ratio);

            Assert.True(
                ratio >= MinimumDriftRatio,
                $"muestra {i} r={radius:E3} m: el explicito gana {explicitGain:E3} relativo y el " +
                $"semi-implicito se desvia {semiWorst:E3}, factor {ratio:0.###} (minimo {MinimumDriftRatio:0})");
        }

        // El semi-implicito no acumula: su desviacion relativa se queda en el
        // orden del error por paso, no del tramo. Medido en la corrida: 1,9e-9
        // contra 1,8e-4 del explicito. La cota de 1e-6 es quinientas veces mas
        // laxa que lo medido y dos ordenes mas estricta que la deriva del
        // explicito.
        Assert.True(
            worstSemi <= 1e-6,
            $"el semi-implicito se desvio {worstSemi:E3} relativo de la energia inicial (cota 1,0E-006)");
        Assert.True(
            worstRatio >= MinimumDriftRatio,
            $"el factor minimo entre las dos derivas fue {worstRatio:0.###} (minimo {MinimumDriftRatio:0}) con semilla {DriftSeed}");
    }

    /// <summary>
    /// P-14, ecuacion del cohete: el delta-v anunciado por la nave coincide con
    /// la integral numerica de <c>a(t) = F/m(t)</c> con
    /// <c>m(t) = m0 - m_dot t</c>, que es una cuenta distinta de
    /// <c>ln(m0/m1)</c>. Se recorre el dominio de relaciones de masa del catalogo
    /// (una y dos etapas) y se cierran los dos bordes que la regla nombra: sin
    /// motor encendido y sin combustible, el delta-v es cero.
    /// </summary>
    [Fact]
    public void DeltaV_CoincideConLaIntegralDeLaAceleracionDelCohete()
    {
        var rng = new Random(DeltaVSeed);

        for (int i = 0; i < Samples; i++)
        {
            // Se sortean dos naves del catalogo y se les deja una fraccion de
            // combustible: el dominio son las relaciones de masa alcanzables, no
            // una nave cocinada.
            Vessel vessel = i % 2 == 0 ? TestVessels.SingleStage() : TestVessels.TwoStage();
            FillFuel(vessel, 0.05 + 0.95 * rng.NextDouble());

            double massFlow = vessel.MassFlow;
            double isp = vessel.EffectiveIsp;
            Assert.True(massFlow > 0.0 && isp > 0.0, $"la muestra {i} no tiene motor activo");

            double mass0 = vessel.TotalMass;
            double mass1 = vessel.DryMass;
            double burnSeconds = (mass0 - mass1) / massFlow;

            // Integral de Simpson de a(t) = F/m(t). El empuje sale de la
            // definicion de ISP: F = ISP g0 m_dot, con g0 = 9,8 m/s^2.
            const int Intervals = 4_000;
            const double G0 = 9.8;
            double thrust = isp * G0 * massFlow;
            double step = burnSeconds / Intervals;
            double integral = 0.0;

            for (int k = 0; k <= Intervals; k++)
            {
                double weight = k == 0 || k == Intervals ? 1.0 : (k % 2 == 0 ? 2.0 : 4.0);
                double time = k * step;
                integral += weight * thrust / (mass0 - massFlow * time);
            }

            integral *= step / 3.0;

            double announced = vessel.DeltaV;
            string where =
                $"muestra {i} m0={mass0:0.####} t m1={mass1:0.####} t m_dot={massFlow:E3} t/s " +
                $"isp={isp:0.####} s quemado={burnSeconds:E3} s";

            Assert.True(
                System.Math.Abs(announced - integral) <= 1e-9 * integral,
                $"delta-v {announced:0.############} contra la integral {integral:0.############} en la {where}");
        }

        // Borde 1: sin motor encendido no hay ISP y el delta-v es cero.
        Vessel silent = TestVessels.SingleStage();
        silent.SetEngines(false);
        Assert.Equal(0.0, silent.DeltaV);

        // Borde 2: sin combustible la masa util se agota y el delta-v es cero.
        Vessel dry = TestVessels.SingleStage();
        FillFuel(dry, 0.0);
        Assert.Equal(0.0, dry.DeltaV);
    }

    /// <summary>Gravedad de libro en una posicion relativa al centro: g = -mu r / |r|^3.</summary>
    private static Vec2d Gravity(Vec2d position)
        => position * (-MoonMu / System.Math.Pow(position.Magnitude, 3.0));

    /// <summary>Energia especifica eps = v^2/2 - mu/r, escrita en la prueba.</summary>
    private static double SpecificEnergy(Vec2d position, Vec2d velocity)
        => velocity.SqrMagnitude / 2.0 - MoonMu / position.Magnitude;

    /// <summary>
    /// Deja la fraccion indicada del combustible original en cada tanque de la
    /// nave. El reparto es proporcional a la capacidad, que es la unica forma de
    /// llenar una nave de dos etapas sin cambiar su geometria de masa.
    /// </summary>
    private static void FillFuel(Vessel vessel, double fraction)
    {
        foreach (PartInstance part in vessel.Parts)
        {
            double capacity = part.Definition.FuelCapacity;
            if (capacity > 0)
            {
                part.Fuel = capacity * fraction;
            }
        }

        vessel.RecalculateMassProperties();
    }
}
