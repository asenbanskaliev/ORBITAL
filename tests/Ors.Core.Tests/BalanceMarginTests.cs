using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;
using Xunit.Abstractions;

namespace Ors.Core.Tests;

/// <summary>
/// Banco de margen del balance de masas.
///
/// La corrección de masas contra el referencia subió la cápsula de 1 a 4 t, y con
/// eso la pila más chica que la carrera pone en el aire quedó cerca del borde:
/// el primer desafío de la carrera son 10 km y la pila mínima cruza esa marca
/// sin sobrante cómodo. Ese hallazgo no puede quedar en una medición suelta de
/// una sesión de trabajo, porque cualquier ajuste futuro de masa lo mueve y
/// nadie se enteraría hasta que el jugador no llegue al primer objetivo.
///
/// Estas dos pruebas convierten ese riesgo en un número vigilado:
///
/// 1. Vuelan la pila mínima con el piloto real del núcleo y el mismo perfil de
///    despegue que <see cref="NewPartsCareerTests"/>, y comprueban que el margen
///    sobre los 10 km es el de referencia (11 174 m, banda de ±150 m), no
///    solamente que sea positivo. Si el alcance se rompe o el balance se mueve
///    lo suficiente, la prueba cae.
/// 2. Miden el delta-v por etapa de la pila mínima y de la nave de la partida
///    rápida, y comprueban que esa nave supera con holgura lo que cuesta
///    poner una nave en órbita en la Tierra del sistema por defecto, con su
///    radio y su atmósfera reales.
///
/// Ninguna medición queda escondida detrás de un <c>Assert.True</c> pelado: cada
/// una imprime su línea con el número, y el mismo número viaja en el mensaje de
/// la aserción que la vigila. El margen vigilado no se copia del vuelo: se
/// deriva de las constantes del balance y se compara contra el vuelo.
/// </summary>
public class BalanceMarginTests
{
    /// <summary>
    /// Altura del primer desafío de la carrera, en metros sobre el terreno, que
    /// es como la mide <see cref="MinimumAltitudeStep"/>.
    /// </summary>
    private const double AlturaDelDesafio = 10_000.0;

    /// <summary>
    /// Altura a la que el piloto corta el motor: el objetivo del apogeo que
    /// persigue <see cref="AscentGuidance"/>, en metros. La usan el vuelo y la
    /// derivación del margen, así que cambiarla mueve el margen vigilado y el
    /// vuelo a la vez.
    /// </summary>
    private const double AlturaDeCorteDelPiloto = 25_000.0;

    /// <summary>
    /// Lo que el arrastre se come del apogeo que persigue el piloto durante el
    /// costeo, en metros.
    ///
    /// Es una MEDICIÓN DECLARADA del perfil, no una constante del catálogo: el
    /// piloto corta cuando el apoapsis calculado llega a <see
    /// cref="AlturaDeCorteDelPiloto"/>, pero el tramo costero sigue dentro de la
    /// atmósfera y pierde altura. Con la pila de referencia (TWR 1,55) esa
    /// pérdida es de 3 826 m (medida 3 825,7 m con el vuelo), o sea el 15,3 %
    /// del apogeo objetivo.
    ///
    /// La pérdida bajó de 5 551 m con el ítem 562: el despegue devuelve a la
    /// nave la velocidad de la superficie del cuerpo, así que la pila sale del
    /// suelo de la Tierra con los 46 m/s de su rotación en vez de arrancar
    /// quieta en el marco del cuerpo. El costeo pierde menos altura porque el
    /// vehículo ya lleva velocidad horizontal: el apogeo sobre el terreno sube
    /// de 19 449 a 21 174 m y el margen vigilado pasa de 9 449 a 11 174 m. La
    /// pérdida se volvió a medir con el mismo vuelo; la banda y la derivación
    /// del margen no cambian.
    ///
    /// El valor había bajado de 11 127 m con el ítem 403: la silueta expuesta
    /// dejó de contarse con una sombra binaria —una pieza tapa o no tapa— y
    /// pasó a ser la unión geométrica de los rectángulos. La pila mínima expone
    /// 3 m de frente (1,5 m²) y 3,25 m a 5° (1,625 m²) en vez de 4,25 m
    /// (2,123 m²), así que el arrastre del ascenso baja y el apogeo sobre el
    /// terreno sube de 13 873 a 19 449 m.
    ///
    /// El catálogo entra acá: menos empuje o más masa alargan el ascenso en aire
    /// denso y esta pérdida sube; con la cápsula de 5 t pasaba a 3 273 m con el
    /// área anterior.
    /// </summary>
    private const double PerdidaDelCosteo = 3_826.0;

    /// <summary>
    /// Masa cargada del vehículo de referencia, en toneladas, sumada pieza por
    /// pieza desde <see cref="PartCatalog"/>:
    ///
    /// motor Kolibri 0,50 secas + tanque 1×2 0,50 secas + 4,50 de combustible +
    /// cápsula pequeña 4,00 + paracaídas 0,40 + aleta 0,07 = 9,97 t cargada
    /// (5,47 t secas). El paracaídas pesa 0,40 t desde el ítem 398 (fila 487);
    /// antes eran 0,12 t.
    ///
    /// Se escribe como suma y no como 9,97 para que un cambio de catálogo se vea
    /// acá: 1 t de más en la cápsula ya baja el margen 1 145 m, y en ese punto el
    /// vuelo deja de ser el que produjo el número vigilado.
    /// </summary>
    private const double MasaCargadaDeReferencia =
        0.50 + 0.50 + 4.50 + 4.00 + 0.40 + 0.07;

    /// <summary>
    /// Margen vigilado sobre el desafío de los 10 km, en metros: el apogeo que
    /// persigue el piloto, menos lo que se come el arrastre en el costeo, menos
    /// la marca del desafío.
    ///
    /// Con las constantes de arriba: 25 000 − 3 826 − 10 000 = 11 174 m. Es el
    /// número que el vuelo tiene que reproducir, no un número que se lee del
    /// vuelo.
    /// </summary>
    private const double MargenDeReferencia =
        AlturaDeCorteDelPiloto - PerdidaDelCosteo - AlturaDelDesafio;

    /// <summary>
    /// Banda del margen, en metros. El vuelo es determinista (paso fijo de
    /// 0,1 s, sin azar), así que no hay ruido de medición que absorber: la banda
    /// existe para exigir que el balance no se mueva sin que nadie lo decida.
    ///
    /// 150 m es más fino que el escalón más chico que este banco tiene que
    /// oír —2 tf menos de Kolibri ya son 198 m, 3 tf son 257 m, 1 t de cápsula
    /// son 1 145 m— y deja aire de sobra para la diferencia de coma flotante
    /// entre plataformas, que es de metros.
    /// </summary>
    private const double ToleranciaDelMargen = 150.0;

    /// <summary>
    /// Pérdidas de ascenso que se le suman a la velocidad de inserción para
    /// estimar lo que cuesta llegar a órbita: gravedad y arrastre.
    ///
    /// Es una ELECCIÓN DECLARADA, no un dato derivado del modelo: el 20 % es el
    /// orden de magnitud de un ascenso vertical con giro progresivo y empuje
    /// cercano a 1,7 veces el peso, que es el perfil del bietapa de referencia.
    /// Se declara acá para que quien revise el balance vea contra qué número se
    /// está midiendo y pueda discutirlo, en vez de encontrar una constante
    /// enterrada en la comparación.
    /// </summary>
    private const double PerdidasDeAscenso = 0.20;

    /// <summary>
    /// Holgura exigida a la nave de la partida rápida sobre el requisito
    /// orbital. 1,5 deja un 50 % de sobrante: por debajo de eso el vuelo depende
    /// del piloto y del perfil, y un ajuste chico de masa lo saca de órbita sin
    /// que nadie lo note.
    ///
    /// Es un piso, no el número vigilado: la nave de referencia está muy por
    /// encima (2,54 veces el requisito), así que este piso sólo se rompe cuando
    /// el vehículo ya no llega. Lo que convierte un cambio de layout en rojo es
    /// <see cref="DeltaVDeReferencia"/>.
    /// </summary>
    private const double HolguraExigida = 1.50;

    /// <summary>
    /// Delta-v de la nave de la partida rápida, en m/s, escrito como la cuenta
    /// del cohete etapa por etapa con las masas del catálogo y no leído del
    /// vuelo:
    ///
    /// etapa 0 (Hawk, 240 s): 68,60 t al encender —dos tanques 2x4 cargados de
    /// 20 t cada uno más la etapa superior completa— y 32,60 t al agotarse;
    /// etapa 1 (Kolibri, 260 s): 24,70 t al encender, ya sin la masa seca de la
    /// etapa descartada (7,50 t) ni el separador (0,40 t, ítem 398), y 6,70 t al
    /// agotarse.
    ///
    /// Este es el número que convierte un cambio de layout en un rojo: si la
    /// nave de la partida rápida pierde o gana una pieza, la cuenta del vuelo se
    /// mueve y la referencia no. Se escribe como cuenta y no como 5074 para que
    /// un cambio de catálogo se vea acá, igual que
    /// <see cref="MasaCargadaDeReferencia"/>.
    /// </summary>
    private static readonly double DeltaVDeReferencia =
        240.0 * MathUtil.G0 * System.Math.Log(68.60 / 32.60)
        + 260.0 * MathUtil.G0 * System.Math.Log(24.70 / 6.70);

    /// <summary>
    /// Banda del delta-v vigilado, en m/s.
    ///
    /// El cálculo es determinista y de libros: no hay ruido de vuelo ni de coma
    /// flotante que absorber —los dos lados coinciden hasta la décima—, así que
    /// la banda sólo marca el escalón más chico que se quiere oír. El cambio más
    /// liviano que mueve la cuenta es el puerto de atraque del morro: 0,20 t que
    /// cuestan unos 54 m/s. Con 25 m/s ese escalón ya entra, y cualquier pieza de
    /// masa mayor también.
    /// </summary>
    private const double ToleranciaDelDeltaV = 25.0;

    /// <summary>Tope de pasos del vuelo: 600 s simulados a 0,1 s por paso.</summary>
    private const int TopeDePasos = 6_000;

    private readonly ITestOutputHelper _output;

    public BalanceMarginTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// La pila mínima de la carrera cruza el desafío de los 10 km con el margen
    /// que el balance le asigna, ni más ni menos.
    ///
    /// Se vuela de verdad: despegue desde suelo seco de la Tierra con
    /// <see cref="AscentGuidance"/>, el mismo piloto y el mismo perfil que usa
    /// <see cref="NewPartsCareerTests"/>. Esos tres puntos finos están
    /// documentados allí y se repiten acá sin cambios: un metro de aire bajo la
    /// nave para que la tobera no quede enterrada, actitud radial al restaurar
    /// el estado, y el giro del cuerpo rígido en cero en cada paso para medir
    /// altura y no actitud.
    ///
    /// El margen que se vigila es el del apogeo real del vuelo, no el de la
    /// primera lectura que pasa los 10 km: el desafío se cumple en el paso que
    /// cruza la marca, y esa lectura depende del tamaño del paso, así que
    /// tomarla como margen confunde la resolución de la simulación con lo que
    /// la nave puede subir.
    ///
    /// El valor que se vigila es <see cref="MargenDeReferencia"/>, no el signo:
    /// el vuelo tiene que dejar 11 174 m sobre la marca dentro de una banda de
    /// ±150 m. Un margen positivo suelto toleraba que la cápsula pasara de 4 a
    /// 5 t —el 25 % de la carga— sin ponerse rojo, y el aviso llegaba recién
    /// cuando el desafío ya no se cumplía. La derivación de ese número y el
    /// porqué de la banda están en las constantes de arriba.
    ///
    /// El número vigilado es el techo de este perfil, no el de la nave: el
    /// piloto corta el motor cuando el apoapsis calculado llega a los 25 km, así
    /// que con otra altura objetivo la pila subiría más. Sirve igual como piso,
    /// porque mide el vuelo que hace el jugador con el piloto del núcleo.
    /// </summary>
    [Fact]
    public void PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo()
    {
        VueloDePila vuelo = VolaLaPilaMinima();
        double margen = vuelo.AlturaMaxima - AlturaDelDesafio;

        _output.WriteLine(
            $"pila mínima: masa seca {vuelo.MasaSeca:F2} t, masa cargada {vuelo.MasaCargada:F2} t, "
            + $"delta-v {vuelo.DeltaV:F0} m/s");
        _output.WriteLine(
            $"pila mínima: cruce de los 10 000 m a {vuelo.AlturaDeCruce:F0} m "
            + $"en {vuelo.SegundosHastaElCruce:F1} s, desafío {vuelo.EstadoDelDesafio}");
        _output.WriteLine(
            $"pila mínima: altura máxima {vuelo.AlturaMaxima:F0} m en {vuelo.SegundosDeVuelo:F1} s, "
            + $"margen sobre 10 000 m {margen:F0} m");
        _output.WriteLine(
            $"pila mínima: margen vigilado {MargenDeReferencia:F0} m "
            + $"(apogeo del piloto {AlturaDeCorteDelPiloto:F0} m menos arrastre del costeo "
            + $"{PerdidaDelCosteo:F0} m menos desafío {AlturaDelDesafio:F0} m), "
            + $"banda ±{ToleranciaDelMargen:F0} m");

        Assert.True(
            vuelo.EstadoDelDesafio is ChallengeState.Completed,
            $"la pila mínima no cumplió el desafío de los 10 km: estado {vuelo.EstadoDelDesafio}, "
            + $"altura máxima {vuelo.AlturaMaxima:F0} m, delta-v {vuelo.DeltaV:F0} m/s, "
            + $"masa cargada {vuelo.MasaCargada:F2} t");

        Assert.True(
            vuelo.AlturaDeCruce > AlturaDelDesafio,
            $"el cruce quedó por debajo de la marca: {vuelo.AlturaDeCruce:F0} m contra {AlturaDelDesafio:F0} m");

        // El valor, no el signo: el margen tiene que ser el de referencia.
        double desvio = margen - MargenDeReferencia;
        Assert.True(
            System.Math.Abs(desvio) <= ToleranciaDelMargen,
            $"el margen sobre los 10 km se movió del valor vigilado: {margen:F0} m contra "
            + $"{MargenDeReferencia:F0} m de referencia, desvío {desvio:+0;-0;0} m fuera de "
            + $"±{ToleranciaDelMargen:F0} m (altura máxima {vuelo.AlturaMaxima:F0} m, "
            + $"masa cargada {vuelo.MasaCargada:F2} t contra {MasaCargadaDeReferencia:F2} t de referencia, "
            + $"delta-v {vuelo.DeltaV:F0} m/s)");

        // La segunda mitad de la derivación: el margen de referencia vale para
        // el vehículo del catálogo que lo produjo. Si la masa del vuelo no es la
        // suma de las piezas, el número de arriba dejó de hablar de esta nave.
        Assert.True(
            System.Math.Abs(vuelo.MasaCargada - MasaCargadaDeReferencia) <= 0.01,
            $"la pila mínima pesa {vuelo.MasaCargada:F2} t cargada y la referencia derivada del "
            + $"catálogo son {MasaCargadaDeReferencia:F2} t: el margen vigilado ya no es el de esta nave");
    }

    /// <summary>
    /// Delta-v por etapa de la pila mínima y de la nave de la partida rápida,
    /// contra lo que cuesta la órbita en la Tierra del sistema por defecto.
    ///
    /// La nave de referencia no se arma acá: sale del único origen del núcleo
    /// (<see cref="SampleVessel.Demo"/>), que es el mismo que consume el juego.
    /// Antes el banco volaba una copia local del layout, así que un cambio en la
    /// nave de la partida rápida pasaba por verde sin que nadie lo midiera
    /// (TODO.md, ítem 255). Por eso la prueba también nombra el vehículo y
    /// comprueba la pieza que la copia no tenía: el puerto de atraque del morro.
    ///
    /// <see cref="Vessel.DeltaV"/> es de una etapa por diseño: usa el ISP de la
    /// etapa activa y el combustible de toda la nave, así que aplicado a un
    /// bietapa completo sobreestima. Acá se recorren las etapas y se aplica la
    /// ecuación del cohete a cada una con su propio ISP y su propia masa, que es
    /// como se presupuesta el delta-v de un cohete por etapas.
    ///
    /// La comprobación de consistencia es la que sostiene el cálculo: con una
    /// sola etapa, la suma por etapa tiene que coincidir con la propiedad del
    /// núcleo hasta la sexta decimal. Si alguien cambia el reparto de etapas o
    /// el criterio del ISP, esa igualdad deja de valer y la prueba lo dice.
    /// </summary>
    [Fact]
    public void DeltaVPorEtapa_DejaMargenParaOrbita()
    {
        Vessel pila = PilaMinima();
        IReadOnlyList<MedidaDeEtapa> etapasPila = DeltaVPorEtapa(pila);
        double deltaVPila = etapasPila.Sum(medida => medida.DeltaV);

        _output.WriteLine(
            $"pila mínima: masa seca {pila.DryMass:F2} t, masa cargada {pila.TotalMass:F2} t, "
            + $"delta-v {deltaVPila:F0} m/s en {etapasPila.Count} etapa(s)");
        EscribirEtapas(etapasPila);

        // La pila mínima es de una sola etapa: acá el cálculo por etapa no puede
        // apartarse de la propiedad del núcleo.
        Assert.Equal(pila.DeltaV, deltaVPila, 6);

        Vessel bietapa = SampleVessel.Demo();
        IReadOnlyList<MedidaDeEtapa> etapasBietapa = DeltaVPorEtapa(bietapa);
        double deltaVBietapa = etapasBietapa.Sum(medida => medida.DeltaV);

        _output.WriteLine(
            $"nave de la partida rapida \"{bietapa.Name}\": masa seca {bietapa.DryMass:F2} t, "
            + $"masa cargada {bietapa.TotalMass:F2} t, "
            + $"delta-v {deltaVBietapa:F0} m/s en {etapasBietapa.Count} etapa(s)");
        EscribirEtapas(etapasBietapa);
        EscribirPiezas(bietapa);

        // El banco tiene que volar la nave del jugador, no una copia: el nombre
        // y el puerto de atraque son lo que distingue a la nave de la partida
        // rapida de la pila sin puerto que el banco medía antes.
        Assert.Equal(SampleVessel.DemoName, bietapa.Name);
        Assert.Contains(bietapa.Parts, part => part.Definition.Category == PartCategory.Docking);

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        // La órbita más baja que el modelo permite sostener es el techo de la
        // atmósfera: por debajo de eso el arrastre se come la nave.
        double techo = earth.Radius + earth.AtmosphereHeight;
        double velocidadDeInsercion = earth.CircularVelocityAt(techo);
        double requerido = velocidadDeInsercion * (1.0 + PerdidasDeAscenso);
        double factor = deltaVBietapa / requerido;

        _output.WriteLine(
            $"Tierra: radio {earth.Radius:F0} m, atmósfera {earth.AtmosphereHeight:F0} m, "
            + $"velocidad de inserción {velocidadDeInsercion:F0} m/s");
        _output.WriteLine(
            $"requerido con {PerdidasDeAscenso * 100.0:F0} % de pérdidas de ascenso: {requerido:F0} m/s; "
            + $"la nave de la partida rapida tiene {factor:F2} veces eso, holgura exigida {HolguraExigida:F2}");

        Assert.True(
            deltaVBietapa > requerido,
            $"la nave de la partida rapida no alcanza el requisito orbital: {deltaVBietapa:F0} m/s "
            + $"contra {requerido:F0} m/s (inserción {velocidadDeInsercion:F0} m/s más "
            + $"{PerdidasDeAscenso * 100.0:F0} % de pérdidas)");

        Assert.True(
            factor >= HolguraExigida,
            $"la nave de la partida rapida llega a órbita sin holgura: {deltaVBietapa:F0} m/s contra "
            + $"{requerido:F0} m/s requeridos, factor {factor:F2} por debajo del {HolguraExigida:F2} exigido");

        // El número vigilado: la cuenta de libros contra el delta-v medido. Si
        // el layout de la nave de la partida rápida cambió, el vehículo vuelve
        // un delta-v distinto y este desvío lo dice con el nombre y las piezas.
        double desvioDeltaV = deltaVBietapa - DeltaVDeReferencia;
        Assert.True(
            System.Math.Abs(desvioDeltaV) <= ToleranciaDelDeltaV,
            $"el delta-v de la nave de la partida rapida se movio del valor vigilado: "
            + $"{deltaVBietapa:F1} m/s contra {DeltaVDeReferencia:F1} m/s de referencia, "
            + $"desvio {desvioDeltaV:+0.0;-0.0;0.0} m/s fuera de ±{ToleranciaDelDeltaV:F0} m/s. "
            + $"Nave medida: {Descripcion(bietapa)}");

        // La otra mitad del balance: la primera nave de la carrera no llega a
        // órbita y no tiene que llegar. Si esto se invierte, el catálogo quedó
        // demasiado generoso en el escalón inicial.
        _output.WriteLine(
            $"pila mínima contra el requisito orbital: {deltaVPila:F0} m/s, "
            + $"{(deltaVPila / requerido) * 100.0:F0} % de lo necesario (no llega a órbita)");

        Assert.True(
            deltaVPila < requerido,
            $"la pila mínima ya alcanzaría para órbita: {deltaVPila:F0} m/s contra {requerido:F0} m/s requeridos");
    }

    /// <summary>
    /// Pila mínima del catálogo: un motor, un tanque, la cápsula de 4 t, el
    /// paracaídas y la aleta. La disposición repite la de
    /// <see cref="NewPartsCareerTests"/> para que las dos pruebas vuelen la
    /// misma nave y no dos parecidas.
    /// </summary>
    private static Vessel PilaMinima()
    {
        var vessel = new Vessel("Pila mínima");

        foreach ((string partId, double gridX, double gridY) in new[]
        {
            ("engine_kolibri", 0.0, 0.0),
            ("tank_1x2", 0.0, 1.0),
            ("capsule_small", 0.0, 3.0),
            ("parachute_2x1", 0.0, 5.0),
        })
        {
            vessel.AddPart(PartCatalog.Require(partId), gridX, gridY);
        }

        // La aleta va al costado del tanque, como en el editor.
        vessel.AddPart(PartCatalog.Require("fin_small"), 2.0, 1.0);

        // El delta-v sólo aparece con los motores encendidos: EffectiveIsp
        // ignora las piezas apagadas, así que sin esto Vessel.DeltaV informa
        // cero aunque la nave esté cargada. Es el mismo estado que dejan los
        // constructores de TestVessels.
        vessel.SetEngines(true);

        return vessel;
    }

    /// <summary>
    /// Despega la pila mínima y devuelve lo medido del vuelo. El recorrido es el
    /// de <see cref="NewPartsCareerTests"/>: mismo piloto, mismo perfil, mismas
    /// tres precauciones. La única diferencia es que el vuelo no se corta al
    /// cumplir el desafío, porque el margen que interesa es el del apogeo.
    /// </summary>
    private static VueloDePila VolaLaPilaMinima()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);

        Vessel vessel = PilaMinima();
        double masaSeca = vessel.DryMass;
        double masaCargada = vessel.TotalMass;
        double deltaV = vessel.DeltaV;

        // Un metro de aire bajo la nave: el origen de la pila es el centro del
        // motor, así que apoyarla en el terreno dejaría la tobera enterrada.
        double radius = system.SurfaceRadiusAt(earth, angle) + 1.0;
        var state = new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero);
        var sim = new FlightSimulator(system, vessel, earth, state);

        // La actitud de una nave apoyada la fija quien la apoya: el eje del
        // motor mira al centro del cuerpo, así que el empuje sale radial.
        sim.RestoreState(
            0,
            Vec2d.FromAngle(angle, radius),
            Vec2d.Zero,
            angle - System.Math.PI / 2.0,
            FlightMode.Landed,
            0);
        sim.Launch();

        var pilot = new AscentGuidance
        {
            // La misma constante que compone MargenDeReferencia: si se cambia la
            // altura objetivo del piloto, la referencia se mueve con el vuelo.
            TargetAltitude = AlturaDeCorteDelPiloto,
            TurnEndAltitude = 60_000.0,
        };
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");

        double alturaMaxima = 0.0;
        double alturaDeCruce = double.NaN;
        double segundosHastaElCruce = double.NaN;
        double segundosDeVuelo = 0.0;

        for (int step = 0; step < TopeDePasos && sim.Mode is FlightMode.Physics; step++)
        {
            pilot.Update(sim);

            // El piloto fija la actitud pero no la sostiene: sin ruedas de
            // reacción la nave gira sola. Se mantiene el giro en cero para medir
            // una cosa por vez, la altura.
            sim.RigidBody.AngularVelocity = 0;

            sim.AdvancePhysics(0.1);
            challenge.Update(sim);

            // Altura sobre el terreno: es la que mide el desafío.
            double altura = sim.Altitude;
            if (challenge.Completed && double.IsNaN(alturaDeCruce))
            {
                alturaDeCruce = altura;
                segundosHastaElCruce = sim.Time;
            }

            alturaMaxima = System.Math.Max(alturaMaxima, altura);
            segundosDeVuelo = sim.Time;
        }

        return new VueloDePila(
            masaSeca,
            masaCargada,
            deltaV,
            alturaDeCruce,
            alturaMaxima,
            segundosHastaElCruce,
            segundosDeVuelo,
            challenge.State);
    }

    /// <summary>
    /// Delta-v de cada etapa, en el orden en que se encienden.
    ///
    /// La ecuación del cohete se aplica etapa por etapa con el ISP ponderado por
    /// empuje de sus motores, la masa que queda del vehículo al encenderla y la
    /// masa al agotar su combustible. Entre una etapa y la siguiente se descarta
    /// la masa seca de la anterior, que es lo que hace el separador en vuelo.
    ///
    /// Es un presupuesto en vacío: no descuenta gravedad ni arrastre. Eso es lo
    /// que se compara contra el requisito orbital, que sí lleva su propia
    /// provisión de pérdidas.
    /// </summary>
    private static IReadOnlyList<MedidaDeEtapa> DeltaVPorEtapa(Vessel vessel)
    {
        var medidas = new List<MedidaDeEtapa>();
        double masaEnLaIgnicion = vessel.TotalMass;

        for (int index = 0; index < vessel.Stages.Count; index++)
        {
            VesselStage stage = vessel.Stages[index];

            // Mismo criterio que Vessel.EffectiveIsp, acotado a la etapa que se
            // está midiendo en vez de a la etapa activa.
            double empuje = 0.0;
            double flujo = 0.0;
            foreach (PartInstance part in stage.Parts)
            {
                if (!part.Definition.IsEngine || part.Definition.Isp <= 0.0)
                {
                    continue;
                }

                empuje += part.Definition.Thrust;
                flujo += part.Definition.Thrust / part.Definition.Isp;
            }

            double isp = flujo > 0.0 ? empuje / flujo : 0.0;
            double masaAlAgotarse = masaEnLaIgnicion - stage.FuelMass;

            double deltaV = isp > 0.0 && masaEnLaIgnicion > 0.0 && masaAlAgotarse > 0.0
                ? isp * MathUtil.G0 * System.Math.Log(masaEnLaIgnicion / masaAlAgotarse)
                : 0.0;

            medidas.Add(new MedidaDeEtapa(index, isp, masaEnLaIgnicion, masaAlAgotarse, deltaV));

            masaEnLaIgnicion = masaAlAgotarse - stage.DryMass;
        }

        return medidas;
    }

    /// <summary>Una línea por etapa, para que el informe muestre de dónde sale la suma.</summary>
    private void EscribirEtapas(IReadOnlyList<MedidaDeEtapa> etapas)
    {
        foreach (MedidaDeEtapa etapa in etapas)
        {
            _output.WriteLine(
                $"  etapa {etapa.Indice}: Isp {etapa.Isp:F0} s, "
                + $"{etapa.MasaEnLaIgnicion:F2} t al encender, {etapa.MasaAlAgotarse:F2} t al agotarse, "
                + $"delta-v {etapa.DeltaV:F0} m/s");
        }
    }

    /// <summary>
    /// El nombre y la lista de piezas de la nave medida, en el orden en que se
    /// armaron. Es lo que permite que un rojo diga qué vehículo hay que
    /// arreglar, y lo que muestra que el banco voló la nave real y no una
    /// etiqueta genérica.
    /// </summary>
    private static string Descripcion(Vessel vessel)
        => $"\"{vessel.Name}\", {vessel.Parts.Count} piezas "
           + $"[{string.Join(", ", vessel.Parts.Select(part => part.Definition.Id))}], "
           + $"{vessel.TotalMass:F2} t cargadas";

    private void EscribirPiezas(Vessel vessel)
        => _output.WriteLine($"nave {Descripcion(vessel)}");

    /// <summary>Lo medido en el vuelo de la pila mínima.</summary>
    private readonly record struct VueloDePila(
        double MasaSeca,
        double MasaCargada,
        double DeltaV,
        double AlturaDeCruce,
        double AlturaMaxima,
        double SegundosHastaElCruce,
        double SegundosDeVuelo,
        ChallengeState EstadoDelDesafio);

    /// <summary>Lo medido en una etapa: con qué ISP quema y entre qué masas.</summary>
    private readonly record struct MedidaDeEtapa(
        int Indice,
        double Isp,
        double MasaEnLaIgnicion,
        double MasaAlAgotarse,
        double DeltaV);
}
