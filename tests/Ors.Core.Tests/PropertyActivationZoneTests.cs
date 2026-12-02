using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «zona de activación» de C14 (R11, tarea T-C14-08): la matriz
/// estado x acción de <see cref="ActivationZones"/>.
///
/// Una pieza ofrece la zona de la acción que le falta y ninguna otra: un
/// paracaídas cerrado ofrece desplegar, un motor encendido no ofrece nada, un
/// globo inflado ofrece desinflar y un módulo de base anclado ofrece servicio o
/// suelte según su visitante. La zona se ofrece aunque la regla de vuelo vaya a
/// rechazar la acción (motor tapado, globo en el vacío, anillo sin batería,
/// base sin mando), así que la matriz tiene dos desenlaces por celda: la acción
/// ofrecida y el resultado de ejecutarla.
///
/// La tabla se afirma, no se infiere. Cada fila escribe su acción esperada, el
/// nombre que ve el jugador, si la ejecución ocurre y el motivo exacto; el
/// oráculo no consulta <see cref="ActivationZones"/> para decidir qué esperar.
/// Lo que la prueba toma del producto son los datos que la fila describe (el
/// nombre visible de la pieza que aparece en el motivo y el propio estado que
/// arma), no la decisión de la tabla.
///
/// Las combinaciones que no son válidas también se afirman: una nave anclada con
/// una visitante fuera de alcance, en otro cuerpo o que no está apoyada ofrece
/// soltar y no servicio (<c>analisis/</c> de la unidad 5 del diseño de bases), y
/// una pieza sin acción no recibe zona aunque tenga una regla que podría usarse.
///
/// Sobre el rechazo vale además <see cref="PropiedadDelRechazo"/>: la foto de
/// los observables —integridad, motor, paracaídas, globo, gas, batería, anclaje,
/// masa, combustible y cantidad de zonas— es la misma antes y después.
/// </summary>
public class PropertyActivationZoneTests
{
    /// <summary>Radio del cuerpo de prueba, en metros.</summary>
    private const double Radius = 100_000.0;

    /// <summary>Gravedad del cuerpo de prueba, en m/s2.</summary>
    private const double Gravity = 9.8;

    /// <summary>Altura de vuelo de las pruebas, dentro de la atmósfera y lejos del suelo.</summary>
    private const double Height = 500.0;

    /// <summary>Motivo con el que se rechaza una pieza que no ofrece zona.</summary>
    private const string SinAccion = "la pieza {parte} no tiene una acción disponible en vuelo";

    /// <summary>Motivo con el que se rechaza un motor tapado.</summary>
    private const string Tapada = "{parte} tiene encima {tapa}: una pieza tapada no se puede activar.";

    /// <summary>Motivo con el que se rechaza inflar un globo en el vacío.</summary>
    private const string SinAire = "no se puede inflar el globo en el vacío";

    /// <summary>Motivo con el que se rechaza inflar un globo sin reserva.</summary>
    private const string SinGas = "el globo no tiene gas para inflarse";

    /// <summary>Motivo con el que se rechaza girar el anillo sin batería.</summary>
    private const string SinBateria = "las baterias de la nave estan vacias";

    /// <summary>P-18 para esta familia: un rechazo no muta el estado.</summary>
    private const string PropiedadDelRechazo = "P-18";

    /// <summary>Estado armado para una fila de la matriz.</summary>
    private sealed record Escenario(
        Vessel Nave,
        PartInstance Pieza,
        FlightSimulator Simulador,
        VesselFleet? Flota,
        PartInstance? Tapa,
        FlightSimulator? Visitante);

    /// <summary>
    /// Fila de la matriz: el estado que arma, la acción que la zona debe ofrecer
    /// (<c>null</c> cuando no hay zona), su nombre, si la ejecución ocurre y el
    /// motivo exacto que devuelve.
    /// </summary>
    private sealed record Celda(
        string Estado,
        Func<Escenario> Construir,
        ActivationAction? Accion,
        string Nombre,
        bool Activa,
        string Motivo);

    /// <summary>
    /// La matriz completa: una fila por estado declarado y, por celda, la acción
    /// ofrecida, su nombre, si se ejecuta y el motivo exacto.
    /// </summary>
    private static Celda[] Matriz() => new[]
    {
        new Celda(
            "paracaídas cerrado dentro de la atmósfera",
            ParacaidasCerrado,
            ActivationAction.DeployParachute,
            "Desplegar paracaídas",
            true,
            string.Empty),

        new Celda(
            "paracaídas ya desplegado",
            ParacaidasDesplegado,
            null,
            string.Empty,
            false,
            SinAccion),

        new Celda(
            "motor apagado y descubierto",
            MotorApagado,
            ActivationAction.ToggleEngine,
            "Encender motor",
            true,
            string.Empty),

        new Celda(
            "motor ya encendido",
            MotorEncendido,
            null,
            string.Empty,
            false,
            SinAccion),

        new Celda(
            "motor tapado por un cono",
            MotorTapado,
            ActivationAction.ToggleEngine,
            "Encender motor",
            false,
            Tapada),

        new Celda(
            "carenado unido",
            Carenado,
            ActivationAction.SplitFairing,
            "Separar carenado",
            true,
            string.Empty),

        new Celda(
            "anillo de gravedad sin batería",
            AnilloSinBateria,
            ActivationAction.SpinGravityRing,
            "Hacer girar el anillo",
            false,
            SinBateria),

        new Celda(
            "anillo de gravedad con batería y detenido",
            AnilloConBateria,
            ActivationAction.SpinGravityRing,
            "Hacer girar el anillo",
            true,
            string.Empty),

        new Celda(
            "anillo de gravedad girando",
            AnilloGirando,
            ActivationAction.SpinGravityRing,
            "Detener el anillo",
            true,
            string.Empty),

        new Celda(
            "globo inflado en el aire",
            GloboInflado,
            ActivationAction.DeflateBalloon,
            "Desinflar globo",
            true,
            string.Empty),

        new Celda(
            "globo plegado con aire y gas",
            GloboPlegadoConAire,
            ActivationAction.InflateBalloon,
            "Inflar globo",
            true,
            string.Empty),

        new Celda(
            "globo plegado en el vacío",
            GloboPlegadoEnVacio,
            ActivationAction.InflateBalloon,
            "Inflar globo",
            false,
            SinAire),

        new Celda(
            "globo plegado y sin reserva de gas",
            GloboPlegadoSinGas,
            ActivationAction.InflateBalloon,
            "Inflar globo",
            false,
            SinGas),

        new Celda(
            "módulo de base apoyado y sin anclar",
            BaseSinAnclar,
            ActivationAction.AnchorBase,
            "Anclar base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado sin flota a la vista",
            BaseAncladaSinFlota,
            ActivationAction.ReleaseBase,
            "Soltar base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado con la flota sin visitantes",
            BaseAncladaSinVisitante,
            ActivationAction.ReleaseBase,
            "Soltar base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado con una visitante sana al alcance",
            BaseConVisitanteSana,
            ActivationAction.RefuelFromBase,
            "Reabastecer desde base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado con una visitante dañada al alcance",
            BaseConVisitanteDanada,
            ActivationAction.RepairFromBase,
            "Reparar desde base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado con una visitante fuera de alcance",
            BaseConVisitanteLejos,
            ActivationAction.ReleaseBase,
            "Soltar base",
            true,
            string.Empty),

        new Celda(
            "módulo de base anclado con una visitante en otro cuerpo",
            BaseConVisitanteEnOtroCuerpo,
            ActivationAction.ReleaseBase,
            "Soltar base",
            true,
            string.Empty),

        new Celda(
            "módulo de base roto",
            BaseRota,
            null,
            string.Empty,
            false,
            SinAccion),

        new Celda(
            "módulo de base desprendido",
            BaseDesprendida,
            null,
            string.Empty,
            false,
            SinAccion),

        new Celda(
            "módulo de mando",
            ModuloDeMando,
            null,
            string.Empty,
            false,
            SinAccion),

        new Celda(
            "tanque de combustible",
            Tanque,
            null,
            string.Empty,
            false,
            SinAccion),
    };

    /// <summary>
    /// Primera mitad de la matriz: para cada estado, la nave ofrece exactamente
    /// la acción de su fila (o ninguna) y ningún estado ofrece una combinación de
    /// más. La acción y el nombre se afirman literalmente.
    /// </summary>
    [Fact]
    public void MatrizEstadoAccion_CadaEstadoOfreceSoloLaAccionDeSuFila()
    {
        foreach (Celda celda in Matriz())
        {
            Escenario escenario = celda.Construir();
            IReadOnlyList<ActivationZone> zonas = Zonas(escenario);

            // Una pieza tiene una sola zona a la vez: el toque resuelve con la
            // primera y una segunda zona sería inalcanzable.
            Assert.True(
                zonas.Count(z => ReferenceEquals(z.Part, escenario.Pieza)) <= 1,
                $"la pieza ofrece más de una zona en el estado «{celda.Estado}»");

            ActivationAction[] esperadas = celda.Accion is null
                ? Array.Empty<ActivationAction>()
                : new[] { celda.Accion.Value };

            Assert.Equal(esperadas, zonas.Select(z => z.Action).ToArray());

            if (celda.Accion is null)
            {
                Assert.DoesNotContain(zonas, z => ReferenceEquals(z.Part, escenario.Pieza));
                continue;
            }

            ActivationZone zona = zonas.Single(z => ReferenceEquals(z.Part, escenario.Pieza));

            Assert.Equal(celda.Accion, zona.Action);
            Assert.Equal(celda.Nombre, zona.Name);
        }
    }

    /// <summary>
    /// Segunda mitad de la matriz: ejecutar la zona de cada fila devuelve el
    /// resultado que la tabla declara, con el motivo exacto, y el rechazo deja la
    /// foto de los observables intacta (P-18).
    /// </summary>
    [Fact]
    public void MatrizEstadoAccion_DevuelveElResultadoDeSuFilaYElRechazoNoMutaNada()
    {
        foreach (Celda celda in Matriz())
        {
            Escenario escenario = celda.Construir();
            Foto antes = FotoDe(escenario);

            bool activada;
            string motivo;

            if (escenario.Flota is null)
            {
                activada = ActivationZones.TryActivate(
                    escenario.Nave, escenario.Pieza, escenario.Simulador, out motivo);
            }
            else
            {
                activada = ActivationZones.TryActivate(
                    escenario.Nave, escenario.Pieza, escenario.Simulador, escenario.Flota, out motivo);
            }

            string esperado = Resolver(celda.Motivo, escenario);

            Assert.Equal(celda.Activa, activada);
            Assert.Equal(esperado, motivo);

            if (!celda.Activa)
            {
                Assert.Equal(antes, FotoDe(escenario));
            }
        }
    }

    /// <summary>
    /// La matriz después del toque: cada acción aceptada deja al estado en la
    /// zona de la fila siguiente. Es la parte de la tabla que dice qué pierde la
    /// zona al usarse y cuál toma su lugar, incluida la convivencia declarada del
    /// módulo de base (reparar deja paso a reabastecer y reabastecer nunca deja
    /// paso a soltar).
    /// </summary>
    [Fact]
    public void DespuesDeCadaAccion_LaZonaQueQuedaEsLaDeLaTabla()
    {
        var siguientes = new (string Estado, Func<Escenario> Construir, ActivationAction? Accion, string Nombre)[]
        {
            ("paracaídas cerrado", ParacaidasCerrado, null, string.Empty),
            ("motor apagado", MotorApagado, null, string.Empty),
            ("carenado unido", Carenado, null, string.Empty),
            ("anillo detenido", AnilloConBateria, ActivationAction.SpinGravityRing, "Detener el anillo"),
            ("globo plegado", GloboPlegadoConAire, ActivationAction.DeflateBalloon, "Desinflar globo"),
            ("globo inflado", GloboInflado, ActivationAction.InflateBalloon, "Inflar globo"),
            ("base sin anclar", BaseSinAnclar, ActivationAction.ReleaseBase, "Soltar base"),
            ("base anclada sin visitante", BaseAncladaSinVisitante, ActivationAction.AnchorBase, "Anclar base"),
            ("base con visitante sana", BaseConVisitanteSana, ActivationAction.RefuelFromBase, "Reabastecer desde base"),
            ("base con visitante dañada", BaseConVisitanteDanada, ActivationAction.RefuelFromBase, "Reabastecer desde base"),
        };

        foreach (var fila in siguientes)
        {
            Escenario escenario = fila.Construir();

            bool activada = escenario.Flota is null
                ? ActivationZones.TryActivate(escenario.Nave, escenario.Pieza, escenario.Simulador, out _)
                : ActivationZones.TryActivate(
                    escenario.Nave, escenario.Pieza, escenario.Simulador, escenario.Flota, out _);

            Assert.True(activada, $"la acción del estado «{fila.Estado}» tenía que ejecutarse");

            ActivationZone? siguiente = Zonas(escenario)
                .FirstOrDefault(z => ReferenceEquals(z.Part, escenario.Pieza));

            if (fila.Accion is null)
            {
                Assert.Null(siguiente);
                continue;
            }

            Assert.NotNull(siguiente);
            Assert.Equal(fila.Accion, siguiente!.Action);
            Assert.Equal(fila.Nombre, siguiente.Name);
        }
    }

    // ---------------------------------------------------------------------
    // Armado de los estados. Las naves son las mínimas que producen el estado
    // que la fila nombra; nada de lo que se afirma sale de acá.
    // ---------------------------------------------------------------------

    /// <summary>Sistema de un cuerpo seco: sin agua ni atmósfera.</summary>
    private static SolarSystem Seco()
    {
        var system = new SolarSystem { Name = "Seco" };
        system.Add("Tierra", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>Sistema de un cuerpo con atmósfera densa en la superficie.</summary>
    private static SolarSystem ConAire()
    {
        var system = new SolarSystem { Name = "Aire" };
        CelestialBody body = system.Add("Aire", Radius, Gravity);
        body.Atmosphere = new AtmosphereModel
        {
            Height = 30_000.0,
            SurfaceDensity = 0.005,
            Curve = 10.0,
        };
        system.Seal();
        return system;
    }

    /// <summary>Vuelo quieto o descendiendo a la altura de prueba.</summary>
    private static FlightSimulator EnVuelo(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double verticalSpeed)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);

        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + Height, 0), new Vec2d(0, verticalSpeed)));
    }

    /// <summary>Vuelo apoyado sobre el suelo seco, en el ángulo pedido.</summary>
    private static FlightSimulator Apoyada(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double angle)
    {
        Vec2d position = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle));
        var simulator = new FlightSimulator(
            system, vessel, body, new OrbitalState(0, position, Vec2d.Zero));

        simulator.RestoreState(0, position, Vec2d.Zero, angle, FlightMode.Landed, 0);
        return simulator;
    }

    private static CelestialBody Aire(SolarSystem system) => system.Require("Aire");

    private static CelestialBody Tierra(SolarSystem system) => system.Require("Tierra");

    private static Escenario ParacaidasCerrado() => ConParacaidas(deployed: false);

    private static Escenario ParacaidasDesplegado() => ConParacaidas(deployed: true);

    private static Escenario ConParacaidas(bool deployed)
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Paracaídas");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance parachute = vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 2);
        parachute.ParachuteDeployed = deployed;

        return new Escenario(
            vessel,
            parachute,
            EnVuelo(system, Aire(system), vessel, -60.0),
            null,
            null,
            null);
    }

    private static Escenario MotorApagado() => ConMotor(encendido: false);

    private static Escenario MotorEncendido() => ConMotor(encendido: true);

    private static Escenario ConMotor(bool encendido)
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Motor");
        PartInstance engine = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);

        // El mando va al costado y no encima: cualquier pieza que no sea tanque,
        // motor o separador tapa al motor que tiene debajo.
        vessel.AddPart(PartCatalog.Require("probe_core"), 2, 0);
        engine.EngineOn = encendido;

        return new Escenario(
            vessel,
            engine,
            EnVuelo(system, Aire(system), vessel, 0.0),
            null,
            null,
            null);
    }

    private static Escenario MotorTapado()
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Tapado");
        PartInstance engine = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        PartInstance lid = vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 2);

        return new Escenario(
            vessel,
            engine,
            EnVuelo(system, Aire(system), vessel, 0.0),
            null,
            lid,
            null);
    }

    private static Escenario Carenado()
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Carenado");
        PartInstance fairing = vessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);

        return new Escenario(
            vessel,
            fairing,
            EnVuelo(system, Aire(system), vessel, 0.0),
            null,
            null,
            null);
    }

    private static Escenario AnilloSinBateria() => ConAnillo(withBattery: false, spinning: false);

    private static Escenario AnilloConBateria() => ConAnillo(withBattery: true, spinning: false);

    private static Escenario AnilloGirando() => ConAnillo(withBattery: true, spinning: true);

    private static Escenario ConAnillo(bool withBattery, bool spinning)
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Anillo");
        PartInstance ring = vessel.AddPart(PartCatalog.Require("gravity_ring_4x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 4, 0);

        if (withBattery)
        {
            vessel.AddPart(PartCatalog.Require("battery_1x1"), 5, 0);
        }

        FlightSimulator simulator = EnVuelo(system, Aire(system), vessel, 0.0);

        if (spinning)
        {
            ArtificialGravity.Toggle(
                simulator, 9.8, ActivationZones.GravityRingRadius(ring.Definition));
        }

        var fleet = new VesselFleet(system);
        fleet.Adopt(simulator);

        return new Escenario(vessel, ring, simulator, fleet, null, null);
    }

    private static Escenario GloboInflado() => ConGlobo(plegado: false, air: true, gas: true);

    private static Escenario GloboPlegadoConAire() => ConGlobo(plegado: true, air: true, gas: true);

    private static Escenario GloboPlegadoEnVacio() => ConGlobo(plegado: true, air: false, gas: true);

    private static Escenario GloboPlegadoSinGas() => ConGlobo(plegado: true, air: true, gas: false);

    private static Escenario ConGlobo(bool plegado, bool air, bool gas)
    {
        SolarSystem system = air ? ConAire() : Seco();
        CelestialBody body = air ? Aire(system) : Tierra(system);

        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance balloon = vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 1);

        FlightSimulator simulator = EnVuelo(system, body, vessel, 0.0);

        // La reserva se gasta sustentando, así que primero se consume y después
        // se pliega: consumir deja el globo plegado y sin gas, que es el estado
        // «agotado» que la tabla distingue del «plegado con reserva».
        if (!gas)
        {
            BalloonRules.Consume(
                vessel, simulator.AirDensity, Gravity, BalloonRules.InflationSeconds);
        }

        if (plegado && BalloonRules.IsInflated(balloon))
        {
            Assert.True(BalloonRules.TryDeflate(balloon, out string reason), reason);
        }

        return new Escenario(vessel, balloon, simulator, null, null, null);
    }

    private static (Vessel Vessel, PartInstance Module) BaseVessel()
    {
        var vessel = new Vessel("Base");
        PartInstance module = vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 2, 0);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 3, 0);
        return (vessel, module);
    }

    /// <summary>Visitante mínima: un mando y un tanque vacío que la base llena.</summary>
    private static Vessel ClientVessel(double integrity)
    {
        var vessel = new Vessel("Visitante");
        PartInstance probe = vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance tank = vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
        tank.SetAmount(ResourceId.Fuel, 0.0);

        if (integrity < 1.0)
        {
            probe.Integrity = integrity;
        }

        return vessel;
    }

    private static Escenario BaseSinAnclar()
    {
        SolarSystem system = Seco();
        (Vessel vessel, PartInstance module) = BaseVessel();

        return new Escenario(
            vessel,
            module,
            Apoyada(system, Tierra(system), vessel, 0.0),
            null,
            null,
            null);
    }

    private static Escenario BaseAncladaSinFlota()
    {
        SolarSystem system = Seco();
        (Vessel vessel, PartInstance module) = BaseVessel();
        vessel.IsAnchored = true;

        return new Escenario(
            vessel,
            module,
            Apoyada(system, Tierra(system), vessel, 0.0),
            null,
            null,
            null);
    }

    private static Escenario BaseAncladaSinVisitante()
    {
        SolarSystem system = Seco();
        (Vessel vessel, PartInstance module) = BaseVessel();
        vessel.IsAnchored = true;

        var simulator = Apoyada(system, Tierra(system), vessel, 0.0);
        var fleet = new VesselFleet(system);
        fleet.Adopt(simulator);

        return new Escenario(vessel, module, simulator, fleet, null, null);
    }

    private static Escenario BaseConVisitanteSana() => BaseConVisitante(3.0, 1.0);

    private static Escenario BaseConVisitanteDanada() => BaseConVisitante(3.0, 0.9);

    private static Escenario BaseConVisitanteLejos() => BaseConVisitante(6.0, 1.0);

    private static Escenario BaseConVisitante(double separation, double integrity)
    {
        SolarSystem system = Seco();
        CelestialBody body = Tierra(system);
        (Vessel vessel, PartInstance module) = BaseVessel();
        vessel.IsAnchored = true;

        FlightSimulator baseSimulator = Apoyada(system, body, vessel, 0.0);

        // Las dos naves apoyadas al mismo radio: la separación es puramente
        // horizontal y la cuerda coincide con la distancia sobre el suelo.
        FlightSimulator client = Apoyada(
            system, body, ClientVessel(integrity), separation / Radius);

        var fleet = new VesselFleet(system);
        fleet.Adopt(baseSimulator);
        fleet.Adopt(client);

        return new Escenario(vessel, module, baseSimulator, fleet, null, client);
    }

    private static Escenario BaseConVisitanteEnOtroCuerpo()
    {
        var system = new SolarSystem { Name = "Dos cuerpos" };
        CelestialBody earth = system.Add("Tierra", Radius, Gravity);
        CelestialBody moon = system.Add("Luna", Radius * 0.3, Gravity);
        moon.Parent = earth;
        system.Seal();

        (Vessel vessel, PartInstance module) = BaseVessel();
        vessel.IsAnchored = true;

        FlightSimulator baseSimulator = Apoyada(system, earth, vessel, 0.0);
        FlightSimulator client = Apoyada(system, moon, ClientVessel(1.0), 0.0);

        var fleet = new VesselFleet(system);
        fleet.Adopt(baseSimulator);
        fleet.Adopt(client);

        return new Escenario(vessel, module, baseSimulator, fleet, null, client);
    }

    private static Escenario BaseRota()
    {
        Escenario escenario = BaseSinAnclar();
        escenario.Pieza.Integrity = 0.0;
        return escenario;
    }

    private static Escenario BaseDesprendida()
    {
        Escenario escenario = BaseSinAnclar();
        escenario.Pieza.Attached = false;
        return escenario;
    }

    private static Escenario ModuloDeMando()
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Mando");
        PartInstance capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        return new Escenario(
            vessel,
            capsule,
            EnVuelo(system, Aire(system), vessel, 0.0),
            null,
            null,
            null);
    }

    private static Escenario Tanque()
    {
        SolarSystem system = ConAire();
        var vessel = new Vessel("Tanque");
        PartInstance tank = vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);

        return new Escenario(
            vessel,
            tank,
            EnVuelo(system, Aire(system), vessel, 0.0),
            null,
            null,
            null);
    }

    // ---------------------------------------------------------------------
    // Utilidades de la prueba
    // ---------------------------------------------------------------------

    /// <summary>Zonas que ofrece la nave del escenario, por el camino que le corresponde.</summary>
    private static IReadOnlyList<ActivationZone> Zonas(Escenario escenario)
        => escenario.Flota is null
            ? ActivationZones.Zones(escenario.Nave)
            : ActivationZones.Zones(escenario.Nave, escenario.Simulador, escenario.Flota);

    /// <summary>
    /// Foto de los observables que un rechazo no puede tocar. La cantidad de
    /// zonas entra en la foto: un rechazo tampoco puede agregar ni quitar la zona.
    /// </summary>
    private static Foto FotoDe(Escenario escenario)
        => new(
            escenario.Pieza.Attached,
            escenario.Pieza.Integrity,
            escenario.Pieza.EngineOn,
            escenario.Pieza.ParachuteDeployed,
            escenario.Pieza.BalloonVented,
            escenario.Pieza.GasRemaining,
            escenario.Pieza.Power,
            escenario.Nave.IsAnchored,
            escenario.Nave.TotalMass,
            Combustible(escenario.Nave),
            escenario.Visitante is null ? -1.0 : Combustible(escenario.Visitante.Vessel),
            Zonas(escenario).Count);

    /// <summary>Combustible de todas las piezas unidas de una nave, en toneladas.</summary>
    private static double Combustible(Vessel vessel)
        => vessel.Parts.Where(part => part.Attached).Sum(part => part.Amount(ResourceId.Fuel));

    /// <summary>
    /// Resuelve los datos de la fila en el motivo esperado. La frase es literal
    /// y lo único que se sustituye es el nombre visible de la pieza, que es un
    /// dato del catálogo y no la decisión que se afirma.
    /// </summary>
    private static string Resolver(string motivo, Escenario escenario)
    {
        if (motivo.Length == 0)
        {
            return string.Empty;
        }

        string part = $"{escenario.Pieza.Definition.DisplayName}#{escenario.Pieza.Id}";
        string lid = escenario.Tapa is null
            ? string.Empty
            : $"{escenario.Tapa.Definition.DisplayName}#{escenario.Tapa.Id}";

        return motivo.Replace("{parte}", part).Replace("{tapa}", lid);
    }

    /// <summary>Observables comparables antes y después de una acción.</summary>
    private sealed record Foto(
        bool Unida,
        double Integridad,
        bool Motor,
        bool Paracaidas,
        bool GloboPurgado,
        double Gas,
        double Energia,
        bool Anclada,
        double Masa,
        double CombustibleNave,
        double CombustibleVisitante,
        int Zonas);
}
