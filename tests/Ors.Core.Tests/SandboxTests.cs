using System.Linq;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Casillas de sandbox de una partida (item 536).
///
/// Cada casilla se mide con su efecto y no con su bandera: el combustible que no
/// baja mientras el motor empuja, la velocidad vertical que no cambia en el aire
/// pero si en orbita, la desaceleracion por arrastre que desaparece sin apagar el
/// calentamiento, la integridad que aguanta un golpe que destruye la nave y la
/// pieza que se sobrecalienta sin desprenderse.
///
/// Cada prueba corre el mismo vuelo dos veces, con la casilla y sin ella, en
/// cuerpos armados para la medicion: una esfera sin aire para la gravedad y el
/// impacto, y una con atmosfera para el arrastre. Las cifras que separan los dos
/// casos salen del propio vuelo -la velocidad de choque que publica el
/// simulador, la tolerancia termica del catalogo- y no de constantes copiadas.
/// </summary>
public class SandboxTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo unico sin agua ni atmosfera: el contacto es siempre terreno.</summary>
    private static SolarSystem VacuumWorld()
    {
        var system = new SolarSystem { Name = "Vacio" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>Cuerpo unico con atmosfera densa en la superficie, para el arrastre.</summary>
    private static SolarSystem AirWorld()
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

    /// <summary>Vuelo quieto a una altura dada sobre la superficie del cuerpo.</summary>
    private static FlightSimulator InFlight(SolarSystem system, double height, Vec2d velocity)
    {
        CelestialBody body = system.Require(system.Bodies[0].CodeName);
        double surface = system.SurfaceRadiusAt(body, 0.0);

        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), velocity));
    }

    /// <summary>Parte de la nave que se sobrecalienta en la prueba de calor.</summary>
    private static PartInstance Tank(FlightSimulator sim)
        => sim.Vessel.Parts.First(p => p.Definition.Id == "tank_2x4");

    /// <summary>
    /// El motor empuja dos segundos con el tanque lleno y con la casilla
    /// encendida: el combustible no baja y el motor sigue encendido, igual que
    /// <c>Flow.FlowNegative</c> en la referencia. Sin la casilla, el mismo vuelo
    /// gasta: la guarda no puede estar tapando el consumo de siempre.
    /// </summary>
    [Fact]
    public void ConCombustibleInfinito_ElTanqueNoBajaYElMotorSigueEncendido()
    {
        FlightSimulator infinite = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        infinite.Sandbox = new SandboxOptions(InfiniteFuel: true);
        infinite.Throttle = 1.0;

        double before = infinite.Vessel.FuelMass;

        for (int i = 0; i < 100; i++)
        {
            infinite.AdvancePhysics(0.02);
        }

        Assert.Equal(before, infinite.Vessel.FuelMass, 9);
        Assert.True(before > 0.0, $"la nave de prueba arranca sin combustible: {before:R} t");
        Assert.Contains(infinite.Vessel.Parts, p => p.IsEngine && p.EngineOn);

        // El otro lado: el mismo vuelo sin la casilla gasta combustible y el
        // tanque baja. Una guarda que devolviera cero consumido tambien apagaria
        // el motor, y eso se afirma aqui.
        FlightSimulator normal = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        normal.Throttle = 1.0;

        double normalBefore = normal.Vessel.FuelMass;

        for (int i = 0; i < 100; i++)
        {
            normal.AdvancePhysics(0.02);
        }

        Assert.True(
            normalBefore - normal.Vessel.FuelMass > 0.1,
            $"sin la casilla el tanque no bajo: {normalBefore:R} -> {normal.Vessel.FuelMass:R} t");
    }

    /// <summary>
    /// La otra mitad del combustible infinito: el motor enciende con el tanque
    /// vacio, que es lo que hace la referencia cuando el caudal sigue abierto. Se
    /// mide el empuje y no la bandera: la nave acelera hacia arriba con el
    /// tanque en cero y el tanque sigue en cero. Sin la casilla el mismo vuelo
    /// no se mueve.
    /// </summary>
    [Fact]
    public void ConCombustibleInfinito_ElMotorEmpujaConElTanqueVacio()
    {
        FlightSimulator empty = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        empty.Vessel.SetEngines(true);

        // El morro mira al cenit: el empuje es +Y en el marco local, asi que sin
        // girar la nave sale tangencial y la velocidad radial solo mediria la
        // caida.
        empty.RigidBody.Angle = -System.Math.PI / 2.0;

        foreach (PartInstance part in empty.Vessel.Parts)
        {
            part.SetAmount(ResourceId.Fuel, 0.0);
        }

        empty.Vessel.RecalculateMassProperties();

        Assert.Equal(0.0, empty.Vessel.FuelMass, 9);
        Assert.False(empty.Vessel.HasReachableFuel);

        empty.Sandbox = new SandboxOptions(InfiniteFuel: true);
        empty.Throttle = 1.0;

        for (int i = 0; i < 50; i++)
        {
            empty.AdvancePhysics(0.02);
        }

        Assert.True(empty.Vessel.HasReachableFuel);
        Assert.True(
            empty.VerticalSpeed > 1.0,
            $"el motor no empujo con el tanque vacio: {empty.VerticalSpeed:R} m/s");
        Assert.Equal(0.0, empty.Vessel.FuelMass, 9);

        // Sin la casilla, el mismo tanque vacio no da empuje.
        FlightSimulator dry = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        dry.Vessel.SetEngines(true);
        dry.RigidBody.Angle = -System.Math.PI / 2.0;

        foreach (PartInstance part in dry.Vessel.Parts)
        {
            part.SetAmount(ResourceId.Fuel, 0.0);
        }

        dry.Vessel.RecalculateMassProperties();
        dry.Throttle = 1.0;

        for (int i = 0; i < 50; i++)
        {
            dry.AdvancePhysics(0.02);
        }

        Assert.True(
            dry.VerticalSpeed < -1.0,
            $"sin la casilla el tanque vacio empujo igual: {dry.VerticalSpeed:R} m/s");
    }

    /// <summary>
    /// En el aire, a un kilometro del suelo y sin velocidad, cinco segundos de
    /// vuelo no cambian la velocidad con la casilla encendida; sin ella la nave
    /// cae con la gravedad del cuerpo.
    /// </summary>
    [Fact]
    public void SinGravedad_EnElAireLaNaveNoCae()
    {
        FlightSimulator floating = InFlight(VacuumWorld(), 1_000.0, Vec2d.Zero);
        floating.Sandbox = new SandboxOptions(NoGravity: true);
        floating.AdvancePhysics(5.0);

        Assert.Equal(0.0, floating.RigidBody.Velocity.Magnitude, 9);
        Assert.Equal(1_000.0, floating.Altitude, 6);

        FlightSimulator falling = InFlight(VacuumWorld(), 1_000.0, Vec2d.Zero);
        falling.AdvancePhysics(5.0);

        Assert.True(
            falling.RigidBody.Velocity.Magnitude > 40.0,
            $"sin la casilla la nave no cayo: {falling.RigidBody.Velocity.Magnitude:R} m/s");
    }

    /// <summary>
    /// La excepcion de la referencia: en orbita la casilla no anula la gravedad.
    ///
    /// El mismo vuelo en orbita circular se integra dos veces, con la casilla y
    /// sin ella. Si la casilla anulara la gravedad, la nave con la casilla
    /// seguiria en linea recta mientras la otra curva, y a los diez minutos las
    /// dos posiciones estarian a cientos de metros. Con la excepcion, las dos
    /// corridas son la misma. La prueba afirma antes que el vuelo esta en orbita
    /// y despues que la nave se movio, para que la igualdad no venga de un vuelo
    /// detenido.
    /// </summary>
    [Fact]
    public void SinGravedad_EnOrbitaLaGravedadSigueActuando()
    {
        var system = VacuumWorld();
        CelestialBody body = system.Require("Suelo");
        double radius = body.Radius + 50_000.0;
        double speed = body.Radius * System.Math.Sqrt(Gravity / radius);
        Vec2d start = new(radius, 0);

        FlightSimulator sandboxed = new(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, start, new Vec2d(0, speed)));
        sandboxed.Sandbox = new SandboxOptions(NoGravity: true);

        FlightSimulator control = new(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, start, new Vec2d(0, speed)));

        Assert.True(sandboxed.InOrbit, "la prueba necesita una orbita cerrada fuera de la atmosfera");

        sandboxed.AdvancePhysics(600.0);
        control.AdvancePhysics(600.0);

        // La nave recorrio la orbita: la igualdad de abajo no mide un vuelo
        // detenido.
        Assert.True(
            (sandboxed.RigidBody.Position - start).Magnitude > 100_000.0,
            $"la nave no se movio: {(sandboxed.RigidBody.Position - start).Magnitude:R} m");

        double difference = (sandboxed.RigidBody.Position - control.RigidBody.Position).Magnitude;

        Assert.True(
            difference < 1e-6,
            $"la casilla cambio la orbita: {difference:R} m de diferencia a los 600 s");
        Assert.True(sandboxed.InOrbit, "la nave dejo la orbita durante la medicion");

        // El borde de la excepcion, en las dos direcciones. Una trayectoria de
        // escape no define conica cerrada, asi que la casilla si cancela su
        // gravedad; y una orbita cerrada que roza la atmosfera tampoco cuenta,
        // porque el piso de la orbita estable es el techo del aire.
        FlightSimulator escape = new(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, start, new Vec2d(0, speed * 1.5)));
        escape.Sandbox = new SandboxOptions(NoGravity: true);

        Assert.False(escape.InOrbit, "una trayectoria de escape conto como orbita");

        SolarSystem airSystem = AirWorld();
        CelestialBody air = airSystem.Require("Aire");
        double airRadius = airSystem.SurfaceRadiusAt(air, 0.0) + 5_000.0;
        double airSpeed = air.Radius * System.Math.Sqrt(Gravity / airRadius);
        FlightSimulator low = new(
            airSystem,
            TestVessels.SingleStage(),
            air,
            new OrbitalState(0, new Vec2d(airRadius, 0), new Vec2d(0, airSpeed)));

        Assert.False(low.InOrbit, "una orbita que roza la atmosfera conto como orbita");
    }

    /// <summary>
    /// Descenso dentro de la atmosfera: con la casilla la nave conserva la
    /// velocidad que traia y sin ella el aire la frena. En las dos corridas la
    /// pieza se calienta, porque la referencia evalua la temperatura aparte de la
    /// fuerza de arrastre.
    /// </summary>
    [Fact]
    public void SinArrastre_LaNaveConservaLaVelocidadYElCalorSigue()
    {
        var falling = new Vec2d(0, -800.0);

        FlightSimulator slippery = InFlight(AirWorld(), 5_000.0, falling);
        slippery.Sandbox = new SandboxOptions(NoAtmosphericDrag: true);

        FlightSimulator braked = InFlight(AirWorld(), 5_000.0, falling);

        for (int i = 0; i < 50; i++)
        {
            slippery.AdvancePhysics(0.02);
            braked.AdvancePhysics(0.02);
        }

        Assert.True(
            slippery.RigidBody.Velocity.Magnitude > braked.RigidBody.Velocity.Magnitude + 10.0,
            $"con la casilla {slippery.RigidBody.Velocity.Magnitude:R} m/s, sin ella " +
            $"{braked.RigidBody.Velocity.Magnitude:R} m/s");

        // El calor no depende de la casilla: la temperatura sube en las dos.
        Assert.True(slippery.PeakTemperature > 0.0, "con la casilla no se calento nada");
        Assert.True(braked.PeakTemperature > 0.0, "sin la casilla no se calento nada");
    }

    /// <summary>
    /// Impacto a la velocidad que destruye la nave sin la casilla: con la
    /// casilla la nave queda apoyada, ninguna pieza pierde integridad y no hay
    /// escombros. Es el «No Collision Damage» de la referencia.
    /// </summary>
    [Fact]
    public void ConPiezasIrrompibles_ElImpactoNoRompeNiDesprende()
    {
        FlightSimulator protectedFlight = InFlight(VacuumWorld(), 400.0, Vec2d.Zero);
        protectedFlight.Sandbox = new SandboxOptions(UnbreakableParts: true);
        protectedFlight.RigidBody.Angle = -System.Math.PI / 2.0;
        protectedFlight.AdvancePhysics(20.0);

        Assert.Equal(FlightMode.Landed, protectedFlight.Mode);
        Assert.DoesNotContain(protectedFlight.Vessel.Parts, p => !p.Attached);
        Assert.All(protectedFlight.Vessel.Parts, p => Assert.Equal(1.0, p.Integrity, 9));
        Assert.Empty(protectedFlight.Debris);

        // El mismo golpe sin la casilla destruye la nave: el cuerpo no absorbe
        // 90 m/s y el factor catastrofico del vuelo la da por perdida.
        FlightSimulator doomed = InFlight(VacuumWorld(), 400.0, Vec2d.Zero);
        doomed.RigidBody.Angle = -System.Math.PI / 2.0;
        doomed.AdvancePhysics(20.0);

        Assert.True(
            protectedFlight.LastImpactSpeed > doomed.CrashSpeed * FlightSimulator.CatastrophicImpactFactor,
            $"el golpe de prueba ({protectedFlight.LastImpactSpeed:R} m/s) no supera el umbral " +
            $"catastrofico ({doomed.CrashSpeed * FlightSimulator.CatastrophicImpactFactor:R} m/s)");
        Assert.Equal(FlightMode.Destroyed, doomed.Mode);
    }

    /// <summary>
    /// La pieza que supera su tolerancia con la casilla encendida sigue unida y
    /// con la temperatura alta: la referencia no enfria nada, solo evita la
    /// rotura. Sin la casilla la misma pieza se desprende y pasa a escombro.
    /// </summary>
    [Fact]
    public void SinDanoPorCalor_LaPiezaSigueUnidaConLaTemperaturaAlta()
    {
        FlightSimulator cool = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        cool.Sandbox = new SandboxOptions(NoHeatDamage: true);

        PartInstance kept = Tank(cool);
        double tolerance = kept.Definition.HeatTolerance;
        kept.Temperature = tolerance * 1.05;

        cool.AdvancePhysics(0.02);

        Assert.True(kept.Attached);
        Assert.True(
            kept.Temperature > tolerance * Vessel.HeatDetachmentMargin,
            $"la temperatura se perdio: {kept.Temperature:R} contra {tolerance * 1.05:R}");
        Assert.Empty(cool.Debris);

        FlightSimulator burning = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        PartInstance lost = Tank(burning);
        lost.Temperature = lost.Definition.HeatTolerance * 1.05;

        burning.AdvancePhysics(0.02);

        Assert.False(lost.Attached);
        Assert.NotNull(burning.OverheatedPart);
        Assert.True(burning.Vessel.BurnedOffCount > 0, "el vuelo no registro la perdida por calor");
    }

    /// <summary>
    /// El boton de relleno de la referencia: recorre los tanques unidos y los deja
    /// en la capacidad de su definicion. Un tanque ya lleno no cuenta.
    /// </summary>
    [Fact]
    public void ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion()
    {
        FlightSimulator sim = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);
        PartInstance tank = Tank(sim);
        double capacity = tank.Definition.ResourceCapacity(ResourceId.Fuel);

        Assert.True(capacity > 0.0, "el tanque de prueba no almacena combustible");

        tank.SetAmount(ResourceId.Fuel, capacity / 2.0);
        sim.Vessel.RecalculateMassProperties();
        double half = sim.Vessel.FuelMass;
        Vec2d centerBefore = sim.Vessel.CenterOfMass;

        int filled = SandboxOptions.Refill(sim.Vessel);

        Assert.Equal(1, filled);
        Assert.Equal(capacity, tank.Amount(ResourceId.Fuel), 9);
        Assert.True(sim.Vessel.FuelMass > half, "la masa cargada no subio con el relleno");

        // El relleno deja el estado derivado al dia: cambio la masa cargada y
        // con ella el centro de masa del paso siguiente. Sin recalcular, el
        // combustible sube y el vuelo sigue girando sobre el centro viejo.
        Assert.True(
            (sim.Vessel.CenterOfMass - centerBefore).Magnitude > 0.0,
            $"el relleno no recalculo el centro de masa: se movio " +
            $"{(sim.Vessel.CenterOfMass - centerBefore).Magnitude:R} m");

        // Ya llenos, el boton no vuelve a contar tanques.
        Assert.Equal(0, SandboxOptions.Refill(sim.Vessel));

        // Una pieza desprendida ya no es un tanque de la nave: el relleno no la
        // cuenta ni la llena.
        tank.Attached = false;
        tank.SetAmount(ResourceId.Fuel, 0.0);

        Assert.Equal(0, SandboxOptions.Refill(sim.Vessel));
        Assert.Equal(0.0, tank.Amount(ResourceId.Fuel), 9);
    }

    /// <summary>
    /// El estado es de la partida: guardar con dos casillas encendidas y releer
    /// devuelve esas dos y ninguna mas, tanto en los ajustes del mundo como en
    /// el vuelo cargado.
    /// </summary>
    [Fact]
    public void LasCasillas_ViajanConLaPartidaYVuelvenAlCargar()
    {
        var chosen = new SandboxOptions(InfiniteFuel: true, NoHeatDamage: true);
        SolarSystem system = VacuumWorld();
        FlightSimulator sim = InFlight(system, 5_000.0, Vec2d.Zero);
        sim.Sandbox = chosen;

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        Assert.Contains("\"Sandbox\"", json, System.StringComparison.Ordinal);

        WorldSettings world = SaveGameService.ReadWorld(json);
        Assert.Equal(chosen, world.Sandbox);

        FlightSimulator loaded = SaveGameService.Load(json, system);
        Assert.Equal(chosen, loaded.Sandbox);

        // Sin ninguna casilla encendida el bloque no viaja: el archivo de una
        // partida normal es el de siempre y no crece por tener el lugar
        // declarado. `Any` es la guarda que lo decide.
        FlightSimulator plain = InFlight(system, 5_000.0, Vec2d.Zero);
        string plainJson = SaveGameService.ToJson(SaveGameService.Capture(plain));

        Assert.DoesNotContain("\"Sandbox\"", plainJson, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Una partida v4 -la que escribe la compilacion anterior- no trae el bloque
    /// de casillas y tiene que seguir abriendo, con las cinco apagadas.
    ///
    /// El archivo se arma con el escritor del juego y despues se lo degrada a lo
    /// que la v4 podia escribir: sin bloque y con la version anterior. El piso
    /// del rango no se movio, asi que el lector sigue aceptando desde la 1.
    /// </summary>
    [Fact]
    public void UnaPartidaVersion4_SigueAbriendoConLasCasillasApagadas()
    {
        SolarSystem system = VacuumWorld();
        FlightSimulator sim = InFlight(system, 5_000.0, Vec2d.Zero);
        sim.Sandbox = new SandboxOptions(NoGravity: true);

        SaveGame save = SaveGameService.Capture(sim);
        save.World!.Sandbox = null;
        save.Version = 4;
        string json = SaveGameService.ToJson(save);

        Assert.DoesNotContain("\"Sandbox\"", json, System.StringComparison.Ordinal);
        Assert.Equal(8, SaveGameService.CurrentVersion);
        Assert.Equal(1, SaveGameService.FirstSupportedVersion);

        WorldSettings world = SaveGameService.ReadWorld(json);
        Assert.Equal(SandboxOptions.None, world.Sandbox);
        Assert.False(world.Sandbox.Any);

        FlightSimulator loaded = SaveGameService.Load(json, system);
        Assert.Equal(SandboxOptions.None, loaded.Sandbox);
        Assert.Equal(sim.Vessel.Parts.Count, loaded.Vessel.Parts.Count);
    }

    /// <summary>
    /// La flota es un unico dueno del valor, igual que la dificultad (item 458):
    /// asignarlo alcanza a las naves que ya vuelan, las que se incorporan
    /// despues lo heredan y pasar el mando no lo pierde.
    /// </summary>
    [Fact]
    public void LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan()
    {
        SolarSystem system = VacuumWorld();
        CelestialBody body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);

        var fleet = new VesselFleet(system);
        FlightSimulator first = fleet.Add(
            TestVessels.SingleStage(), body, new OrbitalState(0, new Vec2d(surface + 1_000.0, 0), Vec2d.Zero));
        FlightSimulator second = fleet.Add(
            TestVessels.SingleStage(), body, new OrbitalState(0, new Vec2d(surface + 2_000.0, 0), Vec2d.Zero));

        var chosen = new SandboxOptions(NoGravity: true, UnbreakableParts: true);
        fleet.Sandbox = chosen;

        Assert.Equal(chosen, first.Sandbox);
        Assert.Equal(chosen, second.Sandbox);

        FlightSimulator third = fleet.Add(
            TestVessels.SingleStage(), body, new OrbitalState(0, new Vec2d(surface + 3_000.0, 0), Vec2d.Zero));

        Assert.Equal(chosen, third.Sandbox);

        // La nave que se incorpora ya construida -la que carga una partida-
        // hereda las casillas por la misma via que la recien creada.
        FlightSimulator adopted = new(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + 4_000.0, 0), Vec2d.Zero));
        fleet.Adopt(adopted);

        Assert.Equal(chosen, adopted.Sandbox);

        // La copia de una nave -lo que hace el editor al duplicar- conserva las
        // reglas con las que vuela: la casilla es estado escrito sobre la nave.
        Assert.Equal(chosen, adopted.Vessel.Clone().Sandbox);

        // El relevo con C cambia la nave activa, no el estado de la partida.
        fleet.SetActive(2);
        Assert.Equal(chosen, fleet.Active!.Sandbox);
        Assert.Equal(chosen, fleet.Sandbox);
    }

    /// <summary>
    /// Una nave sin vuelo detras -la del editor, la de una prueba- no tiene
    /// casillas encendidas, y el mundo por defecto tampoco: ninguna partida
    /// vieja cambia de comportamiento porque el dato exista.
    /// </summary>
    [Fact]
    public void SinCasillas_ElVueloEsElDeSiempre()
    {
        Assert.Equal(SandboxOptions.None, WorldSettings.Default.Sandbox);
        Assert.False(SandboxOptions.None.Any);

        // `Any` es la puerta del bloque en el archivo y del indicador del HUD:
        // una casilla que no cuente aca se guarda como partida sin trucos y no
        // se muestra. Se afirma termino por termino.
        Assert.True(new SandboxOptions(InfiniteFuel: true).Any);
        Assert.True(new SandboxOptions(NoGravity: true).Any);
        Assert.True(new SandboxOptions(NoAtmosphericDrag: true).Any);
        Assert.True(new SandboxOptions(UnbreakableParts: true).Any);
        Assert.True(new SandboxOptions(NoHeatDamage: true).Any);

        FlightSimulator sim = InFlight(VacuumWorld(), 5_000.0, Vec2d.Zero);

        Assert.Equal(SandboxOptions.None, sim.Sandbox);
        Assert.Equal(SandboxOptions.None, sim.Vessel.Sandbox);
    }

    /// <summary>
    /// El indicador del HUD se alimenta del vuelo y no de una lista paralela:
    /// la linea de trucos lee <c>Sim.Sandbox</c> a traves de la misma tabla de
    /// casillas que arma la pantalla. Con dos listas, agregar una casilla al
    /// panel dejaba el indicador sin nombrarla, y una escena que encendiera la
    /// casilla en otro lado no se veria.
    ///
    /// El HUD vive en `game/`, que este proyecto no referencia, asi que se mide
    /// su fuente, igual que ya hacen las pruebas de textos del menu.
    /// </summary>
    [Fact]
    public void ElIndicadorDelHud_LeeLasCasillasDelVuelo()
    {
        string fuente = File.ReadAllText(
            RutaDelRepositorio("game", "Scripts", "Hud.Telemetry.cs"));

        Assert.Contains("Sim.Sandbox.Any", fuente, System.StringComparison.Ordinal);
        Assert.Contains("SandboxFlags.ActiveNames(Sim.Sandbox)", fuente, System.StringComparison.Ordinal);
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());
            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {AppContext.BaseDirectory}");
    }
}
