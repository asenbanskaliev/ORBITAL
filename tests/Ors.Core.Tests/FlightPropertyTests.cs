using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Segunda prueba de propiedades del ciclo (regla 8) sobre el integrador de
/// vuelo: en lugar de un caso cocinado, se recorre un dominio declarado y
/// acotado de estados y se exige que la invariante valga en todas las muestras.
/// La semilla es un literal, asi que un rojo se reproduce con el numero de
/// muestra que aparece en el mensaje.
///
/// Dominio, sobre el sistema por defecto y la Luna (cuerpo sin atmosfera: su
/// densidad es cero, de modo que el arrastre, la sustentacion del globo y las
/// superficies de control no aportan fuerza):
/// <list type="bullet">
/// <item>radio de periapsis rp = 86500 * (1,2 + 0,8u) con u uniforme en [0, 1),
/// o sea entre 103.800 m y 173.000 m; por encima del terreno y muy por debajo
/// del borde de la esfera de influencia, asi que el vuelo no cambia de cuerpo
/// ni toca el suelo dentro del tramo medido.</item>
/// <item>excentricidad e = 0,2 + 0,4u en [0,2, 0,6): el apoapsis mas lejano del
/// dominio es 8 * 86500 = 692.000 m, todavia dentro de la esfera de influencia
/// de la Luna.</item>
/// <item>argumento del periapsis uniforme en [0, 2pi) y anomalia verdadera
/// uniforme en (-pi, pi]; sentido directo o retrogrado.</item>
/// </list>
/// Los estados se construyen con la formula de libro de la conica que ya vive en
/// <see cref="OrbitalPropertyTests.FromElements"/>: escribirla de nuevo aca
/// dejaria dos generadores que pueden divergir.
/// </summary>
public class FlightPropertyTests
{
    /// <summary>Semilla literal del generador: cambia el orden de las muestras, no la regla.</summary>
    private const int Seed = 20261130;

    /// <summary>
    /// Muestras por prueba. El dominio esta acotado por construccion; con 20
    /// muestras de 200 pasos cada una, la prueba corre en decenas de
    /// milisegundos, que es lo que una prueba de propiedades puede costar.
    /// </summary>
    private const int Samples = 20;

    /// <summary>
    /// Pasos por muestra. Es el tramo que pide la prueba: 200 pasos cortos de
    /// 10 s simulados, medio por ciento de un periodo del dominio.
    /// </summary>
    private const int Steps = 200;

    /// <summary>
    /// Paso de integracion documentado, en segundos simulados. Es un literal fijo
    /// de la prueba. Antes se leia de <see cref="FlightSimulator.MaxPhysicsStep"/>,
    /// o sea que la prueba leia la constante que debia vigilar: mutado el paso a
    /// 0,5 s la prueba se adaptaba en vez de caer (el mismo diente corto del item
    /// 270). Fijarlo no alcanza por si solo, porque
    /// <c>AdvancePhysics(t)</c> usa <c>min(t, MaxPhysicsStep)</c>: pedir
    /// exactamente este valor deja la constante fuera de la cuenta en las dos
    /// direcciones. Por eso el bucle mide tambien tramos de
    /// <see cref="ChunkSeconds"/>, donde el tope del simulador es el que decide.
    /// </summary>
    private const double StepSeconds = 0.05;

    /// <summary>
    /// Pasos documentados que entran en un tramo pedido al simulador. Diez.
    /// </summary>
    private const int StepsPerChunk = 10;

    /// <summary>
    /// Tramo que se le pide al simulador en cada llamada, en segundos simulados:
    /// diez <see cref="StepSeconds"/>, o sea 0,5 s. Es mayor que el paso a
    /// proposito: con <c>AdvancePhysics(t)</c> el dt real es
    /// <c>min(t, MaxPhysicsStep)</c>, asi que solo pidiendo mas que un paso el
    /// tope del simulador decide cuantos subpasos se dan y un cambio de paso se
    /// ve en la energia. El total medido no cambia: 20 tramos de 0,5 s son los
    /// mismos 200 pasos de 0,05 s y los mismos 10 s simulados.
    /// </summary>
    private const double ChunkSeconds = StepsPerChunk * StepSeconds;

    /// <summary>Tramos por muestra: los mismos <see cref="Steps"/> pasos documentados, agrupados de a diez.</summary>
    private const int Chunks = Steps / StepsPerChunk;

    /// <summary>
    /// Cuanto puede degradarse la energia del tramo pedido contra el mismo tramo
    /// medido paso a paso, o sea cuanto puede crecer el dt real antes de que la
    /// propiedad se queje. El error de energia de este esquema crece con dt a
    /// tramo fijo, asi que el cociente de las dos corridas es una medida directa
    /// del paso: el limite equivale a un paso real de hasta
    /// <c>MaxStepGrowth * StepSeconds</c> = 0,15 s.
    ///
    /// Se comparan las sumas de las 20 muestras y no el peor de cada corrida: el
    /// peor salta de muestra en muestra con el dt y su cociente no mide el paso.
    /// Medido con el paso documentado el cociente es 1,000; con 0,1 s (dos veces
    /// el paso) es 2,000 y con el tope mutado a 0,5 s es 9,995, porque el tramo
    /// entero colapsa en un solo paso. El limite de 3 deja pasar el doble del paso
    /// con un 50 % de margen y el borde cae en 0,15 s, que no es un paso que nadie
    /// elija: un cambio de paso se ve, y no por un pelo.
    /// </summary>
    private const double MaxStepGrowth = 3.0;

    /// <summary>Radio de la Luna en metros: literal del cuerpo del dominio, el mismo de <c>DefaultSolarSystem</c>.</summary>
    private const double MoonRadius = 86_500.0;

    /// <summary>Parametro gravitacional de la Luna, g0 * R^2 con g0 = 1,42 m/s^2: literal de <c>DefaultSolarSystem</c>.</summary>
    private const double MoonMu = 1.42 * MoonRadius * MoonRadius;

    /// <summary>Radio de periapsis minimo del dominio declarado: 1,2 * R.</summary>
    private const double MinPeriapsisRadius = 1.2 * MoonRadius;

    /// <summary>
    /// Tolerancia de la energia especifica, en J/kg. No es un gusto: sale de la
    /// cuenta que esta en el comentario de la prueba que la usa,
    /// 5 * T * dt * mu^2 / rp^4 con T = <see cref="Steps"/> * dt,
    /// dt = <see cref="StepSeconds"/> y rp = <see cref="MinPeriapsisRadius"/>.
    /// Vale 2,43 J/kg. Como referencia de escala, la energia del dominio llega a
    /// 3,9e4 J/kg en magnitud.
    ///
    /// Se escribe como formula y no como el 2,43 cocinado para que siga a los
    /// literales del dominio: si un dia la Luna cambia de radio o de gravedad, la
    /// cota se recalcula sola en vez de quedar mintiendo.
    /// </summary>
    private const double EnergyTolerance =
        5.0 * (Steps * StepSeconds) * StepSeconds * MoonMu * MoonMu
        / (MinPeriapsisRadius * MinPeriapsisRadius * MinPeriapsisRadius * MinPeriapsisRadius);

    /// <summary>
    /// Propiedad 1: en caida libre sin atmosfera, la energia especifica que se
    /// lee del cuerpo rigido se conserva entre el origen y el paso 200.
    ///
    /// Cuenta de la tolerancia. El integrador no es Euler hacia adelante:
    /// <c>RigidBody2D.Step</c> (src/Ors.Core/Physics/RigidBody2D.cs:83) primero
    /// actualiza la velocidad con la gravedad de la posicion vieja y despues la
    /// posicion con la velocidad nueva, o sea que es un esquema simplectico
    /// (Euler semiimplicito). Eso no es un detalle: el esquema conserva de forma
    /// exacta el momento angular h = r x v, porque la gravedad es central, y el
    /// primer orden del error de energia se cancela,
    /// <list type="number">
    /// <item>el termino de orden dt del cambio de velocidad es
    /// v.a dt = -mu (r.v)/r^3 dt, que es exactamente el cambio de -mu/r bajo
    /// dr/dt = (r.v)/r, asi que el termino O(dt) de la energia desaparece y el
    /// error por paso empieza en O(dt^2):</item>
    /// <item>expandiendo a segundo orden queda
    /// dE_paso = dt^2 * mu/(2 r^5) * (v^2 r^2 - mu r - 3 (r.v)^2) + O(dt^3).</item>
    /// </list>
    /// La cota del parentesis: con |r.v| &lt;= r v resulta
    /// |v^2 r^2 - mu r - 3(r.v)^2| &lt;= v^2 r^2 + mu r + 3 v^2 r^2, y en una
    /// elipse v^2 r^2 = mu r (2 - r/a) con r/a en [0,25, 1,6] para e &lt;= 0,6,
    /// de modo que el parentesis vale a lo sumo 10 mu r.
    /// <list type="number">
    /// <item>error por paso |dE_paso| &lt;= 5 dt^2 mu^2 / r^4, con r &gt;= rp
    /// &gt;= 1,2 * 86500 m = 103800 m en todo el tramo;</item>
    /// <item>200 pasos con el mismo signo, que es la suma mas desfavorable:
    /// |dE| &lt;= 200 * 5 dt^2 mu^2 / rp^4 = 5 T dt mu^2/rp^4 con T = 10 s;</item>
    /// <item>con mu = 1,42 * 86500^2 = 1,06248e10 m^3/s^2 y rp = 103800 m,
    /// mu^2/rp^4 = 0,9724, y la cota vale 5 * 10 * 0,05 * 0,9724 = 2,43 J/kg.</item>
    /// </list>
    /// La cota escala con dt: el error por paso es O(dt^2) y hay T/dt pasos, de
    /// modo que en un tramo de duracion fija el error total es O(dt). Eso es lo
    /// que distingue a este esquema de un Euler hacia adelante, cuyo error de
    /// energia no se cancela. Medido sobre el dominio, con dt = 0,05: el peor
    /// error de la corrida es 1,72e-2 J/kg, 141 veces por debajo de la cota; la
    /// muestra 0 sola pierde 1,47e-2. Como referencia, <c>OrbitalPropertyTests</c>
    /// exige 1e-8 J/kg al propagador de conicas, que no integra: alli solo hay
    /// redondeo.
    ///
    /// Costo medido del bucle: 26,7 ms para las 20 muestras de 200 pasos (4000
    /// pasos). La prueba hace esa cuenta dos veces por muestra, una por corrida,
    /// asi que cuesta el doble. La prueba no afirma el reloj: en la corrida
    /// completa las clases corren en paralelo y el mismo bucle se midio 542 ms con
    /// la maquina cargada, asi que un umbral de tiempo seria una prueba
    /// intermitente.
    ///
    /// El diente sobre el paso. La primera corrida impone dt = 0,05 s con
    /// <c>AdvancePhysics(0,05)</c>, o sea que no consulta el tope del simulador:
    /// <c>min(pedido, MaxPhysicsStep)</c> da 0,05 mientras el tope sea mayor, y
    /// con el tope mas chico da subpasos mas finos que solo mejoran la energia.
    /// Por eso sola no puede ver un cambio de paso, que es el defecto del item
    /// 339. La segunda corrida pide 0,5 s por llamada y el tope elige el dt real;
    /// se comparan las sumas del error de las 20 muestras de las dos corridas y se
    /// exige que no crezca mas de <see cref="MaxStepGrowth"/> veces. Medido: 1,000
    /// con el paso documentado, 2,000 con 0,1 s y 9,995 con el tope mutado a 0,5 s,
    /// porque la energia de este esquema crece con dt a tramo fijo. La tolerancia
    /// absoluta de 2,43 J/kg no sirve para esto: el peor error con dt = 0,5 s es
    /// 0,172 J/kg, catorce veces por debajo de la cota, asi que un integrador diez
    /// veces mas grueso seguiria dentro.
    /// </summary>
    [Fact]
    public void CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");

        // El dominio se declara con el cuerpo: sin atmosfera la densidad es cero,
        // y con el mando en cero la unica fuerza del paso es la gravedad. Si el
        // cuerpo tuviera aire, lo que se midiera abajo seria gravedad menos
        // arrastre y la propiedad no seria la que dice ser.
        Assert.False(moon.HasAtmosphere, "el cuerpo de la prueba tiene atmosfera: habria arrastre");

        var rng = new Random(Seed);
        double worst = 0.0;
        double totalError = 0.0;
        double totalChunked = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            OrbitalState state = Sample(rng, moon, out string family);
            var simulator = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);

            Assert.Equal(0.0, simulator.AirDensity);
            Assert.Equal(0.0, simulator.Throttle);

            double energy0 = Energy(simulator, moon.Mass);

            for (int step = 0; step < Steps; step++)
            {
                simulator.AdvancePhysics(StepSeconds);
            }

            // La propiedad solo dice algo si el tramo se midio en caida libre: un
            // cambio de cuerpo o de modo cambiaria la fuerza a mitad de camino.
            Assert.Same(moon, simulator.CurrentBody);
            Assert.Equal(FlightMode.Physics, simulator.Mode);

            double error = System.Math.Abs(Energy(simulator, moon.Mass) - energy0);
            worst = System.Math.Max(worst, error);
            totalError += error;

            Assert.True(
                error <= EnergyTolerance,
                $"muestra {i} ({family}) r={state.Radius:E3} m v={state.Speed:E3} m/s " +
                $"pierde {error:E3} J/kg de energia en {Steps} pasos de {StepSeconds} s " +
                $"(tolerancia {EnergyTolerance:E3} J/kg)");

            // El mismo tramo medido como lo pide el juego: tramos de ChunkSeconds,
            // donde el tope del simulador elige el dt real. Si ese tope crece, la
            // energia de esta corrida empeora y el cociente de abajo delata el
            // paso mas grueso; la corrida de arriba, que impone StepSeconds, no
            // puede verlo.
            var chunked = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
            double chunkedEnergy0 = Energy(chunked, moon.Mass);

            for (int chunk = 0; chunk < Chunks; chunk++)
            {
                chunked.AdvancePhysics(ChunkSeconds);
            }

            Assert.Same(moon, chunked.CurrentBody);
            Assert.Equal(FlightMode.Physics, chunked.Mode);

            totalChunked += System.Math.Abs(Energy(chunked, moon.Mass) - chunkedEnergy0);
        }

        // Se fija aparte el peor error de la corrida para que un cambio de
        // tolerancia no pueda pasar inadvertido por el mensaje de una sola muestra.
        Assert.True(
            worst <= EnergyTolerance,
            $"el peor error medido fue {worst:E3} J/kg con paso {StepSeconds} s (tolerancia {EnergyTolerance:E3} J/kg)");

        // El diente sobre el paso: pedir tramos de ChunkSeconds no puede costar mas
        // de MaxStepGrowth veces lo que cuesta imponer el paso documentado. Con el
        // paso documentado las dos corridas dan los mismos diez subpasos por tramo
        // y el cociente vale 1,000; con el paso real diez veces mas grueso el tramo
        // colapsa en un paso y el cociente vale 9,995.
        Assert.True(
            totalChunked <= MaxStepGrowth * totalError,
            $"el tramo de {ChunkSeconds} s suma {totalChunked:E3} J/kg contra {totalError:E3} J/kg " +
            $"en {Steps} pasos de {StepSeconds} s: factor {totalChunked / totalError:0.###} " +
            $"(limite {MaxStepGrowth:0.##}, o sea un paso real de hasta {StepSeconds * MaxStepGrowth:0.###} s)");
    }

    /// <summary>
    /// Propiedad 2: ninguno de los 200 pasos deja la posicion o la velocidad en
    /// NaN o en infinito, con el mismo dominio y la misma semilla. Se mira paso a
    /// paso y no solo al final: un NaN que aparece y se lava solo en un paso
    /// posterior tambien es un integrador roto.
    ///
    /// Item 376: la finitud sola no distingue un vuelo integrado de una recta.
    /// Ninguna mutacion natural del vuelo produce un no finito —cada division del
    /// camino esta guardada (<c>RigidBody2D.cs:85</c> masa y dt, <c>:97</c>
    /// inercia, <c>CelestialBody.cs:205</c> radio cerca de cero,
    /// <c>Vec2d.cs:52</c> vector nulo, <c>FlightSimulator.cs:376</c> dt acotado a
    /// <c>MaxPhysicsStep</c>, <c>:1322</c> masa de al menos 1e-6,
    /// <c>ThermalModel.cs:294</c> temperatura invalida)—, asi que la guarda se
    /// puso en rojo solo con una division inyectada. Para que muerda con una
    /// mutacion del vuelo se fija el valor medido del giro del vector velocidad
    /// de la muestra 0: 0,0089 rad en los 200 pasos. Quitar la gravedad lo deja
    /// en cero y duplicar el dt de la velocidad lo lleva a 0,0178: las dos cosas
    /// son un vuelo roto aunque el resultado sea finito.
    /// </summary>
    [Fact]
    public void DoscientosPasosDeVuelo_NoProducenPosicionNiVelocidadNoFinitas()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");

        var rng = new Random(Seed + 1);

        for (int i = 0; i < Samples; i++)
        {
            OrbitalState state = Sample(rng, moon, out string family);
            var simulator = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
            Vec2d initialVelocity = simulator.RigidBody.Velocity;

            for (int step = 0; step < Steps; step++)
            {
                simulator.AdvancePhysics(StepSeconds);

                string where = $"muestra {i} ({family}) paso {step}";
                Assert.True(MathUtil.IsFinite(simulator.RigidBody.Position), $"posicion {simulator.RigidBody.Position} no finita en la {where}");
                Assert.True(MathUtil.IsFinite(simulator.RigidBody.Velocity), $"velocidad {simulator.RigidBody.Velocity} no finita en la {where}");
                Assert.True(MathUtil.IsFinite(simulator.Time), $"tiempo {simulator.Time} no finito en la {where}");
            }

            if (i == 0)
            {
                // El giro del vector velocidad de la muestra 0 sobre los 200 pasos:
                // valor medido con el paso documentado, no una constante del
                // simulador. Es la unica lectura del vuelo que esta prueba mira
                // aparte de la finitud (item 376).
                double turn = System.Math.Atan2(
                    Vec2d.Cross(initialVelocity, simulator.RigidBody.Velocity),
                    Vec2d.Dot(initialVelocity, simulator.RigidBody.Velocity));
                Assert.Equal(0.0089, turn, 4);
            }
        }
    }

    /// <summary>Energia especifica del estado actual del vuelo alrededor del cuerpo.</summary>
    private static double Energy(FlightSimulator simulator, double mu)
        => new OrbitalState(simulator.Time, simulator.RigidBody.Position, simulator.RigidBody.Velocity)
            .SpecificEnergy(mu);

    /// <summary>
    /// Muestra del dominio declarado en el comentario de la clase. La familia se
    /// devuelve para el mensaje del rojo.
    /// </summary>
    private static OrbitalState Sample(Random rng, CelestialBody body, out string family)
    {
        double periapsisRadius = body.Radius * (1.2 + 0.8 * rng.NextDouble());
        double eccentricity = 0.2 + 0.4 * rng.NextDouble();
        family = $"e={eccentricity:0.###} rp={periapsisRadius:E3} m";

        OrbitalState state = OrbitalPropertyTests.FromElements(body.Mass, periapsisRadius, eccentricity, rng);

        // El dominio tiene que quedarse adentro del cuerpo y de su esfera: fuera
        // de eso el paso deja de ser caida libre alrededor de la Luna.
        double semiMajorAxis = periapsisRadius / (1.0 - eccentricity);
        double apoapsis = semiMajorAxis * (1.0 + eccentricity);
        Assert.True(periapsisRadius > body.Radius, $"la muestra {family} arranca bajo el suelo");
        Assert.True(apoapsis < body.SphereOfInfluence, $"la muestra {family} llega a {apoapsis:E3} m, fuera de la esfera de {body.CodeName}");

        return state;
    }
}
