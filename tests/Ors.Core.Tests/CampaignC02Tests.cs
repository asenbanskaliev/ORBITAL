using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña C-02 (riesgo R13): el período de una órbita **medido sobre el
/// integrador** coincide con la tercera ley de Kepler
/// <c>T = 2π·sqrt(a³/mu)</c> dentro de lo que el paso permite, y el paso de la
/// mitad ajustada es el que elige la regla <c>k</c>.
///
/// El número de la clase es el de la tarjeta «C-02 · Período medido contra
/// T = 2π√(a³/mu)» de <c>analisis/c19/C19-CAMPANAS.md</c>: los archivos
/// <c>CampaignCnnTests</c> se numeran por tarjeta y la tabla de equivalencias de
/// ese documento fija el riesgo de cada una.
///
/// **Por qué es R13 y no R02.** La regla <c>k = ceil(300·δ)</c> pertenece al
/// período medido sobre el integrador: elige el paso para que la energía
/// acumulada no arruine la medición. El residuo de Kepler (R02) se mide sobre la
/// propagación analítica (<see cref="ConicOrbit.StateAt"/>), que no tiene
/// <c>dt</c> —en rieles no hay paso que elegir—, y esa campaña es
/// <see cref="CampaignC05Tests"/>. Acá el sujeto es <see cref="RigidBody2D.Step"/>
/// y el tope <see cref="FlightSimulator.MaxPhysicsStep"/>, que es lo que la fila
/// R13 manda mutar (`pre19-matriz.csv`, destino «mutación de `MaxPhysicsStep`»).
///
/// **Fixture.** Tres cuerpos centrales del catálogo con sus literales congelados
/// —Luna, Marte y Tierra— y, por cada uno, tres excentricidades
/// <c>e ∈ {0,1; 0,2; 0,4}</c> con <c>rp = rp_min</c> (§0.5-1 del documento). La
/// <c>e = 0</c> queda fuera: el detector del paso por el periapsis es el cambio de
/// signo de <c>r·v</c>, y en una circular <c>r·v ≡ 0</c> y el signo lo decide el
/// redondeo. El estado sale de
/// <see cref="OrbitalPropertyTests.FromElements"/> —la cónica de libro escrita en
/// la suite, que no pasa por <see cref="KeplerSolver"/>— con una semilla literal y
/// un orden de barrido fijo, así que la muestra es la misma en cada corrida.
///
/// **Oráculo independiente.**
/// <code>
/// T = 2π · sqrt(a³ / mu)      con a = rp_min / (1 − e) y mu = g · R² del catálogo
/// </code>
/// El período medido es el tiempo entre dos pasos consecutivos por el periapsis,
/// detectados por el cambio de signo de <c>r·v</c> de negativo a positivo e
/// interpolados linealmente entre las dos muestras que los encierran. Ni el
/// oráculo ni la detección leen <see cref="ConicOrbit.Period"/>.
///
/// **Tolerancia derivada.** La de §0.2 del documento, con sus dos términos:
/// <code>
/// δ(dt) = ΔT/T ≤ 30π·dt·sqrt(mu) / (rp^{3/2}·(1−e)^{5/2})  +  dt/T
/// </code>
/// El primero es <c>(3/2)·|dE|/|eps|</c> sobre un período; el segundo, la
/// resolución del cruce interpolado. Los dos son proporcionales a <c>dt</c>, así
/// que <c>δ(0,05/k) = δ(0,05)/k</c> es exacto y la regla
/// <c>k = ceil(1,5·δ(0,05)/0,005) = ceil(300·δ(0,05))</c> lleva la cota a
/// <c>δ(0,05)/k ≤ 0,5 %</c> con 1,5× de margen. La campaña afirma dos cosas
/// distintas con esa cuenta:
///
/// 1. que la regla cumple su objetivo: <c>δ(dt) ≤ 0,5 %</c> en las nueve muestras;
/// 2. que el integrador cumple lo que la cota promete, con un margen medido: la
///    cota de §0.2 es un techo pesimista —lo dice el propio documento en §7— y el
///    peor error medido con el <c>dt</c> de la regla es <c>3,53e-6</c> (Tierra,
///    <c>e = 0,1</c>), 320× por debajo de la cota. Por eso la mitad ajustada
///    compara contra <c>1e-5</c> (2,8× sobre lo medido) y no contra el 0,5 %: con
///    el 0,5 % la prueba no podría fallar por nada que el integrador haga, y con
///    <c>1e-5</c> sí muerde —quitar la regla (dt = 0,05) multiplica el error por
///    <c>k</c> y saca cinco de las nueve muestras de la cota, la peor por 7,6×—.
/// </summary>
public class CampaignC02Tests
{
    /// <summary>
    /// Paso documentado del simulador, en segundos: <c>FlightSimulator.MaxPhysicsStep</c>.
    /// </summary>
    private const double PasoDocumentado = 0.05;

    /// <summary>Cota a la que la regla <c>k</c> lleva la derivación de §0.2: 0,5 %.</summary>
    private const double ObjetivoRegla = 0.005;

    /// <summary>
    /// Margen de la regla <c>k</c> sobre la cota objetivo. No es un gusto: la
    /// cuenta de §0.2 ya deja 3,5× sobre el peor caso del corchete, y este 1,5 es
    /// el que el documento declara.
    /// </summary>
    private const double MargenRegla = 1.5;

    /// <summary>
    /// Cota de la mitad ajustada, relativa al período. El peor error medido en las
    /// nueve muestras es <c>3,53e-6</c> (Tierra, <c>e = 0,1</c>, <c>k = 8</c>,
    /// <c>dt = 6,25e-3 s</c>): la tolerancia deja 2,8×. Es un margen de menos de un
    /// orden y se declara: la muestra es determinista —semilla y orden literales—
    /// y lo que se compra es el diente, porque con la regla desactivada
    /// (<c>k = 1</c>) el mismo barrido da <c>2,83e-5</c>, <c>2,33e-5</c> y
    /// <c>7,63e-5</c> en las muestras más flojas.
    /// </summary>
    private const double CotaAjustada = 1e-5;

    /// <summary>
    /// Tolerancia de la mitad a paso real, relativa al período. Medido con el tope
    /// en <c>0,05 s</c>: <c>−7,997e-5</c> en la Luna y <c>−3,531e-6</c> en Marte
    /// (3,8× y 85× de margen). Con el tope en <c>0,5 s</c> la Luna da
    /// <c>−7,986e-4</c> —10× el error de fábrica y 2,7× por encima de esta cota—,
    /// que es la mutación que la fila R13 manda hacer. El error es lineal en el
    /// paso (medido en el mismo estado: 0,05 → −8,0e-5 y 0,025 → −4,0e-5), y por
    /// eso la mutación del tope se ve.
    /// </summary>
    private const double CotaPasoReal = 3e-4;

    /// <summary>
    /// Pasos documentados por tramo en la mitad a paso real. El tramo se pide
    /// entero —<c>1 s</c> en los dos cuerpos, veinte veces el tope— para que
    /// <see cref="FlightSimulator.AdvancePhysics"/> lo parta con el tope y no con
    /// el pedido. Al ser múltiplo exacto del tope no queda un resto de paso
    /// distinto, así que la trayectoria es la de veinte pasos iguales. Medido: la
    /// resolución del cruce a 1 s da el mismo error que a 0,05 s hasta el séptimo
    /// dígito.
    /// </summary>
    private const int PasosPorTramo = 20;

    /// <summary>
    /// Semilla literal del generador del estado inicial. Fija la muestra: la
    /// anomalía, el argumento del periapsis y el sentido de giro son los mismos en
    /// cada corrida y en cada máquina.
    /// </summary>
    private const int Semilla = 20261201;

    /// <summary>
    /// Un cuerpo central del catálogo con los literales que la campaña congela:
    /// gravedad de superficie, radio y radio de periapsis mínimo (§0.5-1).
    /// </summary>
    /// <param name="Code">Código estable del cuerpo en el catálogo.</param>
    /// <param name="Where">Línea de <c>DefaultSolarSystem.cs</c> de los literales.</param>
    /// <param name="Gravedad">Gravedad de superficie, en m/s².</param>
    /// <param name="Radio">Radio, en metros.</param>
    /// <param name="PeriapsisMinima">
    /// <c>rp_min = max(1.2·R, R + 1.05·H, R + 1.05·max(20, 0.006·R))</c>: en los
    /// tres cuerpos manda el primer término.
    /// </param>
    private readonly record struct CuerpoCentral(
        string Code,
        string Where,
        double Gravedad,
        double Radio,
        double PeriapsisMinima);

    /// <summary>Los tres cuerpos centrales del fixture, con sus literales.</summary>
    private static readonly CuerpoCentral[] Cuerpos =
    {
        new("Moon", "DefaultSolarSystem.cs:237", 1.42, 86_500.0, 103_800.0),
        new("Mars", "DefaultSolarSystem.cs:179", 3.61, 169_500.0, 203_400.0),
        new("Earth", "DefaultSolarSystem.cs:164", 9.8, 314_970.0, 377_964.0),
    };

    /// <summary>
    /// Excentricidades del fixture. La <c>e = 0</c> está excluida: en una órbita
    /// circular <c>r·v</c> vale cero y el cambio de signo que detecta el periapsis
    /// lo produce el redondeo.
    /// </summary>
    private static readonly double[] Excentricidades = { 0.1, 0.2, 0.4 };

    /// <summary>
    /// R13, mitad ajustada: con el paso que elige la regla <c>k</c>, el período
    /// medido sobre <see cref="RigidBody2D.Step"/> coincide con
    /// <c>T = 2π·sqrt(a³/mu)</c> dentro de <see cref="CotaAjustada"/>, y la regla
    /// deja la cota derivada por debajo del 0,5 %.
    /// </summary>
    [Fact]
    public void Periodo_ConElPasoQueEligeLaReglaK_CoincideConLaTerceraLey()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();
        var rng = new Random(Semilla);
        var fallas = new List<string>();

        foreach (CuerpoCentral fila in Cuerpos)
        {
            CelestialBody cuerpo = sistema.Require(fila.Code);
            AfirmarFixture(cuerpo, fila);

            double mu = fila.Gravedad * fila.Radio * fila.Radio;

            foreach (double excentricidad in Excentricidades)
            {
                double semieje = fila.PeriapsisMinima / (1.0 - excentricidad);
                double periodoLey = System.Math.Tau * System.Math.Sqrt(semieje * semieje * semieje / mu);

                // La regla k, escrita en la prueba: δ(0.05) y su reducción al 0,5 %.
                double delta = Delta(fila.PeriapsisMinima, excentricidad, mu, periodoLey, PasoDocumentado);
                int k = (int)System.Math.Ceiling(MargenRegla * delta / ObjetivoRegla);
                double dt = PasoDocumentado / k;
                double cota = delta / k;

                OrbitalState inicial = OrbitalPropertyTests.FromElements(mu, fila.PeriapsisMinima, excentricidad, rng);
                var cuerpoRigido = new RigidBody2D(inicial.Position, inicial.Velocity, 1.0, 1.0);

                double medido = MedirPeriodo(
                    inicial.Position,
                    inicial.Velocity,
                    () =>
                    {
                        cuerpoRigido.Step(dt, Gravedad(mu, cuerpoRigido.Position));
                        return (cuerpoRigido.Position, cuerpoRigido.Velocity, dt);
                    },
                    2.5 * periodoLey,
                    $"{fila.Code} ({fila.Where}) e={excentricidad} k={k} dt={dt:E3}");
                double error = (medido - periodoLey) / periodoLey;

                if (cota > ObjetivoRegla)
                {
                    fallas.Add(
                        $"{fila.Code} ({fila.Where}) e={excentricidad}: la regla k deja la cota en {cota:E3} " +
                        $"relativo, por encima de {ObjetivoRegla:E1} (delta(0.05)={delta:E3}, k={k})");
                }

                if (System.Math.Abs(error) > CotaAjustada)
                {
                    fallas.Add(
                        $"{fila.Code} ({fila.Where}) e={excentricidad}: período medido {medido:E12} s contra " +
                        $"T=2π·sqrt(a³/mu)={periodoLey:E12} s ({error:E3} relativo, tolerancia {CotaAjustada:E1}, " +
                        $"cota derivada {cota:E3}) con k={k}, dt={dt:E3} s, rp={fila.PeriapsisMinima:E6} m, " +
                        $"a={semieje:E6} m, mu={mu:E6} m³/s² y delta(0.05)={delta:E3}");
                }
            }
        }

        Assert.True(fallas.Count == 0, string.Join(System.Environment.NewLine, fallas));
    }

    /// <summary>
    /// R13, mitad a paso real: con el paso que elige
    /// <see cref="FlightSimulator.MaxPhysicsStep"/>, el período medido sobre
    /// <see cref="FlightSimulator.AdvancePhysics"/> coincide con la tercera ley
    /// dentro de <see cref="CotaPasoReal"/>.
    ///
    /// El paso no lo elige la prueba: se pide un tramo de
    /// <see cref="PasosPorTramo"/> pasos documentados —veinte veces el tope— y
    /// <see cref="FlightSimulator.AdvancePhysics"/> lo parte en subpasos de
    /// <c>min(tramo, MaxPhysicsStep)</c>. Por eso el tope manda, y por eso subirlo a
    /// 0,5 s multiplica el error de período por 10 sin que la prueba cambie una
    /// línea. La nave es un solo <c>tank_1x2</c> (5,0 t), sin empuje y en el vacío:
    /// la única fuerza del paso es la gravedad del cuerpo central.
    /// </summary>
    [Fact]
    public void Periodo_ConElPasoQueEligeElTope_CoincideConLaTerceraLey()
    {
        SolarSystem sistema = DefaultSolarSystem.Create();
        var rng = new Random(Semilla + 1);
        var fallas = new List<string>();

        // La excentricidad más alta del fixture: es donde el tope de fábrica deja el
        // error más grande y donde una mutación del tope se ve primero.
        const double excentricidad = 0.4;
        double tramo = PasosPorTramo * PasoDocumentado;

        foreach (CuerpoCentral fila in Cuerpos)
        {
            // La Tierra queda fuera de esta mitad por costo: el fenómeno es el mismo
            // y su período es el más largo de los tres.
            if (fila.Code == "Earth")
            {
                continue;
            }

            CelestialBody cuerpo = sistema.Require(fila.Code);
            AfirmarFixture(cuerpo, fila);

            double mu = fila.Gravedad * fila.Radio * fila.Radio;
            double semieje = fila.PeriapsisMinima / (1.0 - excentricidad);
            double periodoLey = System.Math.Tau * System.Math.Sqrt(semieje * semieje * semieje / mu);

            OrbitalState inicial = OrbitalPropertyTests.FromElements(mu, fila.PeriapsisMinima, excentricidad, rng);

            var nave = new Vessel("Tanque");
            nave.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
            var simulador = new FlightSimulator(sistema, nave, cuerpo, inicial);

            Assert.Equal(FlightMode.Physics, simulador.Mode);

            double medido = MedirPeriodo(
                inicial.Position,
                inicial.Velocity,
                () =>
                {
                    simulador.AdvancePhysics(tramo);
                    return (simulador.RigidBody.Position, simulador.RigidBody.Velocity, tramo);
                },
                2.5 * periodoLey,
                $"{fila.Code} ({fila.Where}) e={excentricidad} tramo={tramo}");

            // El fixture no puede haberse ido a otro cuerpo ni a otro modo: si eso
            // pasa, el período medido no es el de esta órbita.
            Assert.Same(cuerpo, simulador.CurrentBody);
            Assert.Equal(FlightMode.Physics, simulador.Mode);

            double error = (medido - periodoLey) / periodoLey;
            if (System.Math.Abs(error) > CotaPasoReal)
            {
                fallas.Add(
                    $"{fila.Code} ({fila.Where}) e={excentricidad}: período medido {medido:E12} s contra " +
                    $"T=2π·sqrt(a³/mu)={periodoLey:E12} s ({error:E3} relativo, tolerancia {CotaPasoReal:E1}) " +
                    $"con el tope en {PasoDocumentado} s, tramo {tramo} s, rp={fila.PeriapsisMinima:E6} m, " +
                    $"a={semieje:E6} m y mu={mu:E6} m³/s²");
            }
        }

        Assert.True(fallas.Count == 0, string.Join(System.Environment.NewLine, fallas));
    }

    /// <summary>
    /// Cota relativa del error de período de §0.2 del documento, escrita con sus
    /// dos términos: <c>(3/2)·|dE|/|eps|</c> sobre un período y la resolución de la
    /// interpolación del cruce.
    /// </summary>
    private static double Delta(double periapsis, double excentricidad, double mu, double periodo, double dt)
        => 30.0 * System.Math.PI * dt * System.Math.Sqrt(mu)
           / (System.Math.Pow(periapsis, 1.5) * System.Math.Pow(1.0 - excentricidad, 2.5))
           + dt / periodo;

    /// <summary>Gravedad de libro en una posición relativa al centro: g = −mu·r/|r|³.</summary>
    private static Vec2d Gravedad(double mu, Vec2d posicion)
        => posicion * (-mu / System.Math.Pow(posicion.Magnitude, 3.0));

    /// <summary>
    /// Tiempo entre dos pasos consecutivos por el periapsis. El paso por el
    /// periapsis se detecta por el cambio de signo de <c>r·v</c> de negativo a
    /// positivo, interpolado linealmente entre las dos muestras que lo encierran.
    /// </summary>
    /// <param name="posicionInicial">Posición de la primera muestra.</param>
    /// <param name="velocidadInicial">Velocidad de la primera muestra.</param>
    /// <param name="avanzar">
    /// Avanza una muestra y devuelve el estado nuevo con el intervalo usado.
    /// </param>
    /// <param name="topeTiempo">
    /// Tope de tiempo simulado: existe para que un rojo no cuelgue la suite, no
    /// como margen de búsqueda. Dos períodos y medio sobran para encontrar dos
    /// cruces, porque el primero cae a lo sumo un período después del inicio y el
    /// segundo uno después.
    /// </param>
    /// <param name="donde">Texto del caso, para el mensaje de un rojo.</param>
    private static double MedirPeriodo(
        Vec2d posicionInicial,
        Vec2d velocidadInicial,
        Func<(Vec2d Posicion, Vec2d Velocidad, double Intervalo)> avanzar,
        double topeTiempo,
        string donde)
    {
        double producto = Vec2d.Dot(posicionInicial, velocidadInicial);
        double tiempo = 0.0;
        double primerCruce = 0.0;
        double segundoCruce = 0.0;
        int cruces = 0;
        int muestras = 0;

        while (tiempo <= topeTiempo)
        {
            (Vec2d posicion, Vec2d velocidad, double intervalo) = avanzar();
            tiempo += intervalo;
            muestras++;

            double productoNuevo = Vec2d.Dot(posicion, velocidad);
            if (producto < 0.0 && productoNuevo >= 0.0)
            {
                double fraccion = -producto / (productoNuevo - producto);
                double cruce = tiempo - intervalo + fraccion * intervalo;

                if (cruces == 0)
                {
                    primerCruce = cruce;
                    cruces = 1;
                }
                else
                {
                    segundoCruce = cruce;
                    cruces = 2;
                    break;
                }
            }

            producto = productoNuevo;
        }

        Assert.True(
            cruces == 2,
            $"se encontraron {cruces} pasos por el periapsis en {muestras} muestras de {topeTiempo:E6} s de " +
            $"tope y la medición necesita dos: {donde}");

        return segundoCruce - primerCruce;
    }

    /// <summary>
    /// El catálogo del sistema tiene que seguir siendo el de la tabla congelada, y
    /// el periapsis mínimo tiene que quedar por encima del terreno y de la
    /// atmósfera: si no, la órbita atraviesa el aire y el arrastre mete una fuerza
    /// que la campaña no mide.
    /// </summary>
    private static void AfirmarFixture(CelestialBody cuerpo, CuerpoCentral fila)
    {
        Assert.Equal(fila.Radio, cuerpo.Radius);
        Assert.Equal(fila.Gravedad, cuerpo.SurfaceGravity);

        double terreno = fila.Radio + 1.05 * System.Math.Max(20.0, 0.006 * fila.Radio);
        double atmosfera = fila.Radio + 1.05 * (cuerpo.Atmosphere?.Height ?? 0.0);
        double esperado = System.Math.Max(System.Math.Max(1.2 * fila.Radio, terreno), atmosfera);

        Assert.Equal(esperado, fila.PeriapsisMinima);
    }
}
