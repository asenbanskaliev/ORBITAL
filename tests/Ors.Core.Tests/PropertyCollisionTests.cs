using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «choque» de C14 (R17, tarea T-C14-13): el impulso inelastico conserva
/// el momento lineal total y su coeficiente de restitucion vale <c>e = 0</c>, el
/// valor que declara la regla.
///
/// El oraculo no llama a <see cref="VesselCollision"/>: el estado posterior se
/// reconstruye con la ley del choque perfectamente inelastico escrita aca. Un
/// choque con <c>e = 0</c> deja las dos naves con una sola velocidad normal
/// comun, la del centro de masa sobre esa normal, y no toca las componentes
/// tangenciales (el impulso es solo normal):
/// <code>
///   v*      = (m_A·u_A·n + m_B·u_B·n) / (m_A + m_B)
///   v_A'    = u_A + (v* − u_A·n)·n
///   v_B'    = u_B + (v* − u_B·n)·n      (v'·n = v*, tangencial intacta)
/// </code>
/// De ahi salen las dos afirmaciones: el momento total <c>m_A·v_A + m_B·v_B</c>
/// no cambia, y la restitucion medida
/// <c>e = −((v_B' − v_A')·n) / ((v_B − v_A)·n)</c> es cero exacto. Trucar el
/// impulso con un rebote (cualquier <c>e &gt; 0</c>) conserva el momento igual y
/// mueve la restitucion: por eso la propiedad afirma las dos cosas y no solo el
/// momento, que era el «diente corto» de <see cref="VesselCollisionTests"/>.
///
/// La normal y la penetracion no se afirman contra el codigo: el dominio las
/// fija con geometria propia. Las dos naves son capsulas de 2 x 2 m y el eje del
/// contacto se elige alternando una separacion solo en X y solo en Y, asi que la
/// normal es el eje de la separacion y la penetracion es <c>2 − separacion</c>;
/// ninguna de las dos sale del solucionador.
///
/// Dominio y cotas: 100 muestras, semilla literal <c>20261207</c>, masas en
/// <c>[1, 41] t</c> escritas en el cuerpo rigido (la ley del choque es una
/// funcion de esas masas, no de la nave), velocidades normales de acercamiento
/// en <c>[0.5, 12] m/s</c> y tangenciales en <c>[−8, 8] m/s</c>, separacion en
/// <c>[0.2, 1.8] m</c> sobre un ancho de 2 m. La tolerancia de las velocidades
/// es <c>1e-9</c> relativa: el impulso es una division y una suma, sin
/// integracion, y el peor residuo medido queda por debajo de <c>1e-13</c>.
/// </summary>
public class PropertyCollisionTests
{
    /// <summary>Semilla literal del generador de choques.</summary>
    private const int Seed = 20261207;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>Radio del cuerpo de prueba, en metros.</summary>
    private const double Radius = 100_000.0;

    /// <summary>Gravedad del cuerpo de prueba, en m/s2.</summary>
    private const double Gravity = 9.8;

    /// <summary>Ancho y alto de la capsula del dominio, en metros (dato del catalogo).</summary>
    private const double CapsuleWidth = 2.0;

    /// <summary>Restitucion declarada por el impulso inelastico de la regla.</summary>
    private const double ExpectedRestitution = 0.0;

    /// <summary>Cuerpo unico sin agua ni atmosfera: no hay contacto con el terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave de una capsula con la masa indicada escrita en el cuerpo rigido. La
    /// masa es la entrada de la ley del choque, no el resultado: por eso se fija
    /// aca y no se deduce de la nave.
    /// </summary>
    private static FlightSimulator CapsuleAt(
        SolarSystem system,
        Vec2d position,
        Vec2d velocity,
        double mass)
    {
        var vessel = new Vessel("Capsula");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        var simulator = new FlightSimulator(
            system,
            vessel,
            system.Require("Suelo"),
            new OrbitalState(0, position, velocity));

        simulator.RigidBody.Mass = mass;
        return simulator;
    }

    /// <summary>
    /// Impulso inelastico de libro sobre la normal del contacto: devuelve las dos
    /// velocidades posteriores sin tocar los simuladores.
    /// </summary>
    private static (Vec2d First, Vec2d Second) InelasticOracle(
        Vec2d firstVelocity,
        double firstMass,
        Vec2d secondVelocity,
        double secondMass,
        Vec2d normal)
    {
        double total = firstMass + secondMass;
        double common = (firstMass * Vec2d.Dot(firstVelocity, normal)
                         + secondMass * Vec2d.Dot(secondVelocity, normal)) / total;

        Vec2d first = firstVelocity + normal * (common - Vec2d.Dot(firstVelocity, normal));
        Vec2d second = secondVelocity + normal * (common - Vec2d.Dot(secondVelocity, normal));

        return (first, second);
    }

    /// <summary>
    /// Coeficiente de restitucion medido sobre la normal del contacto. Es
    /// negativo sobre velocidades que se acercan, por eso el signo.
    /// </summary>
    private static double Restitution(
        Vec2d firstVelocity,
        Vec2d secondVelocity,
        Vec2d firstAfter,
        Vec2d secondAfter,
        Vec2d normal)
    {
        double before = Vec2d.Dot(secondVelocity - firstVelocity, normal);
        double after = Vec2d.Dot(secondAfter - firstAfter, normal);
        return -after / before;
    }

    /// <summary>
    /// P-07/R17: sobre cualquier choque de frente, las dos velocidades quedan en
    /// el estado que predice la ley inelastica, el momento total no cambia y la
    /// restitucion medida es exactamente cero.
    /// </summary>
    [Fact]
    public void ChoqueInelastico_ConservaElMomentoYLaRestitucionValeCero()
    {
        var rng = new Random(Seed);
        var system = FlatWorld();

        for (int i = 0; i < Samples; i++)
        {
            // El eje alterna X e Y: la normal del contacto es ese eje porque las
            // dos capsulas miden lo mismo y la separacion es solo sobre el.
            bool alongX = i % 2 == 0;
            Vec2d axis = alongX ? new Vec2d(1, 0) : new Vec2d(0, 1);
            Vec2d tangent = alongX ? new Vec2d(0, 1) : new Vec2d(1, 0);

            double massFirst = 1.0 + 40.0 * rng.NextDouble();
            double massSecond = 1.0 + 40.0 * rng.NextDouble();

            double approachFirst = 0.5 + 11.5 * rng.NextDouble();
            double approachSecond = 1.0 + 11.0 * rng.NextDouble();
            double tangentFirst = -8.0 + 16.0 * rng.NextDouble();
            double tangentSecond = -8.0 + 16.0 * rng.NextDouble();

            Vec2d firstVelocity = axis * approachFirst + tangent * tangentFirst;
            Vec2d secondVelocity = -axis * approachSecond + tangent * tangentSecond;

            double separation = 0.2 + 1.6 * rng.NextDouble();

            Vec2d firstPosition = new Vec2d(Radius + 1000.0, 0.0);
            Vec2d secondPosition = firstPosition + axis * separation;

            FlightSimulator first = CapsuleAt(system, firstPosition, firstVelocity, massFirst);
            FlightSimulator second = CapsuleAt(system, secondPosition, secondVelocity, massSecond);

            Vec2d momentumBefore = massFirst * firstVelocity + massSecond * secondVelocity;

            CollisionOutcome outcome = VesselCollision.Resolve(first, second);

            string where =
                $"muestra {i} eje={(alongX ? "X" : "Y")} m1={massFirst:0.###} m2={massSecond:0.###} " +
                $"u1={approachFirst:0.###} u2={approachSecond:0.###} separacion={separation:0.###}";

            Assert.True(outcome.Collided, $"las dos capsulas se tocan: {where}");

            // La normal es el eje de la separacion y apunta de la primera a la
            // segunda nave; la penetracion es el ancho menos la separacion.
            Assert.True(
                Vec2d.Dot(outcome.Normal, axis) > 0.999_999,
                $"la normal tiene que ser el eje de la separacion: {outcome.Normal} en la {where}");
            Assert.True(
                System.Math.Abs(outcome.Penetration - (CapsuleWidth - separation)) <= 1e-9,
                $"la penetracion tiene que ser {CapsuleWidth - separation:0.###} m " +
                $"y fue {outcome.Penetration:0.###} m en la {where}");

            (Vec2d expectedFirst, Vec2d expectedSecond) = InelasticOracle(
                firstVelocity, massFirst, secondVelocity, massSecond, outcome.Normal);

            Vec2d actualFirst = first.RigidBody.Velocity;
            Vec2d actualSecond = second.RigidBody.Velocity;

            double firstScale = System.Math.Max(1.0, expectedFirst.Magnitude);
            double secondScale = System.Math.Max(1.0, expectedSecond.Magnitude);

            Assert.True(
                (actualFirst - expectedFirst).Magnitude <= 1e-9 * firstScale,
                $"la primera nave quedo en {actualFirst} y la ley inelastica pide {expectedFirst} en la {where}");
            Assert.True(
                (actualSecond - expectedSecond).Magnitude <= 1e-9 * secondScale,
                $"la segunda nave quedo en {actualSecond} y la ley inelastica pide {expectedSecond} en la {where}");

            // El momento total no cambia: es la mitad de la regla que ya tenia
            // diente, aca se afirma sobre el mismo estado reconstruido.
            Vec2d momentumAfter = massFirst * actualFirst + massSecond * actualSecond;
            double momentumScale = System.Math.Max(1.0, momentumBefore.Magnitude);

            Assert.True(
                (momentumAfter - momentumBefore).Magnitude <= 1e-9 * momentumScale,
                $"el momento total paso de {momentumBefore} a {momentumAfter} en la {where}");

            // Y la restitucion es el valor declarado, no un rebote cualquiera.
            double restitution = Restitution(
                firstVelocity, secondVelocity, actualFirst, actualSecond, outcome.Normal);

            Assert.True(
                System.Math.Abs(restitution - ExpectedRestitution) <= 1e-12,
                $"la restitucion medida es {restitution:E6} y la regla declara " +
                $"{ExpectedRestitution} en la {where}");
        }
    }

    /// <summary>
    /// La otra mitad de la regla: si las naves ya se separan sobre la normal, el
    /// contacto existe pero no hay impulso, asi que las dos velocidades quedan
    /// intactas. Sin este caso la propiedad solo miraria choques que se aplican.
    /// </summary>
    [Fact]
    public void ContactoQueSeSepara_NoAplicaImpulsoYDejaLasVelocidadesIntactas()
    {
        var rng = new Random(Seed + 1);
        var system = FlatWorld();

        for (int i = 0; i < Samples; i++)
        {
            double massFirst = 1.0 + 40.0 * rng.NextDouble();
            double massSecond = 1.0 + 40.0 * rng.NextDouble();

            // Velocidades sobre X, alejandose: la segunda nave va hacia +X y la
            // primera hacia -X, con la segunda a la derecha.
            Vec2d firstVelocity = new Vec2d(-0.5 - 6.0 * rng.NextDouble(), 0);
            Vec2d secondVelocity = new Vec2d(0.5 + 6.0 * rng.NextDouble(), 0);

            double separation = 0.2 + 1.6 * rng.NextDouble();
            Vec2d firstPosition = new Vec2d(Radius + 1000.0, 0.0);

            FlightSimulator first = CapsuleAt(system, firstPosition, firstVelocity, massFirst);
            FlightSimulator second = CapsuleAt(
                system, firstPosition + new Vec2d(separation, 0), secondVelocity, massSecond);

            CollisionOutcome outcome = VesselCollision.Resolve(first, second);

            string where = $"muestra {i} separacion={separation:0.###}";

            Assert.True(outcome.Collided, $"el contacto existe aunque se separen: {where}");
            Assert.Equal(firstVelocity, first.RigidBody.Velocity);
            Assert.Equal(secondVelocity, second.RigidBody.Velocity);
        }
    }
}
