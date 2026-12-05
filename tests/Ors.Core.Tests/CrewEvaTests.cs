using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la tripulación y la actividad extravehicular: sólo se sale con la
/// nave apoyada o casi quieta, se vuelve desde la escotilla, y sin oxígeno el
/// tripulante se pierde sin posibilidad de volver.
/// </summary>
public class CrewEvaTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo único sin agua: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Deja la nave apoyada en el suelo. La actitud se alinea con la vertical
    /// radial, igual que en las pruebas de integridad: la nave cae sobre su base.
    /// </summary>
    private static FlightSimulator LandedShip(Vessel vessel)
        => LandedShip(vessel, out _);

    /// <summary>
    /// Igual, devolviendo el sistema para poder cargar la partida guardada en el
    /// mismo mundo en que se jugó.
    /// </summary>
    private static FlightSimulator LandedShip(Vessel vessel, out SolarSystem system)
    {
        system = FlatWorld();
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);

        var simulator = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + 0.5, 0), Vec2d.Zero));

        simulator.RigidBody.Angle = -System.Math.PI / 2;
        simulator.AdvancePhysics(5.0);

        Assert.Equal(FlightMode.Landed, simulator.Mode);
        return simulator;
    }

    /// <summary>Nave apoyada con un tripulante enrolado y todavía adentro.</summary>
    private static (FlightSimulator Simulator, Vessel Vessel, CrewMember Member) LandedWithCrew(
        double oxygenSeconds = CrewMember.DefaultOxygenSeconds)
    {
        var vessel = TestVessels.SingleStage();
        var simulator = LandedShip(vessel);
        var member = new CrewMember("Ana", oxygenSeconds);
        CrewRoster.Of(vessel).Add(member);
        return (simulator, vessel, member);
    }

    /// <summary>Posición de la escotilla en el mundo, con el chequeo incorporado.</summary>
    private static Vec2d Hatch(FlightSimulator simulator)
    {
        Assert.True(EvaRules.TryGetHatchPosition(simulator, out Vec2d hatch),
            "la nave de prueba tiene que tener una escotilla con tripulación");
        return hatch;
    }

    [Fact]
    public void EvaEnOrbita_HeredaVelocidadYExigeRegresoRelativoSeguro()
    {
        var world = FlatWorld();
        var body = world.Require("Suelo");
        var vessel = TestVessels.SingleStage();
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0,
            new Vec2d(body.Radius + 100_000, 0), Vec2d.Zero));
        sim.SetOrbit(100_000);
        var member = new CrewMember("Ana");
        CrewRoster.Of(vessel).Add(member);
        Assert.True(sim.InOrbit);
        Assert.True(sim.Speed > 100);
        Assert.True(EvaRules.Exit(sim, member));
        var hatch = Hatch(sim);
        var velocity = sim.RigidBody.VelocityAtPoint(hatch);
        Assert.True(member.Velocity.IsApproximately(velocity, 1e-8));
        member.MoveOnEva(hatch, velocity + new Vec2d(5, 0));
        Assert.False(EvaRules.CanReturn(sim, member, out string fast));
        Assert.Contains("relativa", fast);
        member.MoveOnEva(hatch, velocity);
        Assert.True(EvaRules.Return(sim, member));
    }

    [Fact]
    public void EvaReabiertaSoloVuelveALaNaveDeSuPlantelAunqueOtraEsteJuntoALaEscotilla()
    {
        var (owner, _, member) = LandedWithCrew(oxygenSeconds: 240);
        Assert.True(EvaRules.Exit(owner, member));
        member.ConsumeOxygen(12);
        member.ConsumePropellant(4);
        var recovered = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(owner)), owner.World);
        var away = Assert.IsType<CrewMember>(CrewRoster.Of(recovered.Vessel).Outside);
        var (neighbor, _, namesake) = LandedWithCrew(oxygenSeconds: 240);
        Assert.NotSame(away, namesake);

        Vec2d hatch = Hatch(neighbor);
        Assert.True((away.Position - hatch).Magnitude <= EvaRules.MaxReturnDistance);
        var before = (away.State, away.Position, away.Velocity, away.OxygenSeconds, away.Propellant);

        Assert.False(EvaRules.CanReturn(neighbor, away, out string reason));
        Assert.Contains("otra nave", reason);
        Assert.False(EvaRules.Return(neighbor, away));
        Assert.Equal(before, (away.State, away.Position, away.Velocity, away.OxygenSeconds, away.Propellant));
        Assert.Same(away, CrewRoster.Of(recovered.Vessel).Outside);
        Assert.Same(namesake, Assert.Single(CrewRoster.Of(neighbor.Vessel).Members));

        Assert.True(EvaRules.Return(recovered, away));
        Assert.Equal(CrewState.Inside, away.State);
        Assert.Null(CrewRoster.Of(recovered.Vessel).Outside);
        Assert.Null(CrewRoster.Of(neighbor.Vessel).Outside);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(13)]
    public void EvaDeNaveInactiva_ImpideAcelerarYConsumeOxigenoEnTiempoComun(int index)
    {
        var world = FlatWorld();
        var body = world.Require("Suelo");
        var fleet = new VesselFleet(world);
        FlightSimulator Build(double altitude)
        {
            var sim = fleet.Add(TestVessels.SingleStage(), body,
                new OrbitalState(0, new Vec2d(body.Radius + altitude, 0), Vec2d.Zero));
            sim.SetOrbit(altitude);
            return sim;
        }
        var active = Build(100_000);
        var other = Build(200_000);
        var member = new CrewMember("Ana", 10);
        CrewRoster.Of(other.Vessel).Add(member);
        Assert.True(EvaRules.Exit(other, member));
        fleet.Warp.SetIndex(index);
        fleet.Advance(.5);
        Assert.Equal(0, fleet.Warp.Index);
        Assert.Equal(VesselFleet.WarpStopReason.Eva, fleet.LastWarpStop);
        Assert.Same(active, fleet.Active);
        Assert.Equal(.5, active.Time, 6);
        Assert.Equal(active.Time, other.Time, 6);
        Assert.Equal(9.5, member.OxygenSeconds, 6);
        Assert.Equal(FlightMode.Physics, other.Mode);
    }

    [Fact]
    public void EvaIndividual_NoSaltaEnRielesNiDuplicaElConsumo()
    {
        var (sim, _, member) = LandedWithCrew(10);
        Assert.True(EvaRules.Exit(sim, member));
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        sim.Advance(.5);
        Assert.Equal(0, sim.Warp.Index);
        Assert.Equal(9.5, member.OxygenSeconds, 6);
        Assert.Equal(FlightMode.Landed, sim.Mode);
    }

    [Fact]
    public void SinTripulacion_NoSePuedeSalir()
    {
        // Una sonda: la pieza de mando no lleva tripulación.
        var vessel = new Vessel("Sonda");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);

        var simulator = LandedShip(vessel);
        var member = new CrewMember("Ana");
        CrewRoster.Of(vessel).Add(member);

        Assert.False(EvaRules.CanExit(simulator, out string reason));
        Assert.Contains("tripulación", reason);
        Assert.False(EvaRules.TryGetHatchPosition(simulator, out _));

        Assert.False(EvaRules.Exit(simulator, member));
        Assert.Equal(CrewState.Inside, member.State);
        Assert.True(member.Position == Vec2d.Zero, "adentro no hay posición propia");
    }

    [Fact]
    public void ConLaNaveEnVueloRapido_NoSePuedeSalir()
    {
        var vessel = TestVessels.SingleStage();
        var member = new CrewMember("Ana");
        CrewRoster.Of(vessel).Add(member);

        var system = FlatWorld();
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);

        var simulator = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + 500.0, 0), new Vec2d(100.0, 0)));

        Assert.Equal(FlightMode.Physics, simulator.Mode);

        Assert.False(EvaRules.CanExit(simulator, out string reason));
        Assert.Contains("m/s", reason);
        Assert.False(EvaRules.Exit(simulator, member));
        Assert.Equal(CrewState.Inside, member.State);
        Assert.Null(CrewRoster.Of(vessel).Outside);
    }

    [Fact]
    public void ConLaNaveApoyada_ElTripulanteSaleYQuedaFuera()
    {
        var (simulator, vessel, member) = LandedWithCrew();
        Vec2d hatch = Hatch(simulator);

        Assert.True(EvaRules.CanExit(simulator, out string reason), reason);
        Assert.True(EvaRules.Exit(simulator, member));

        Assert.Equal(CrewState.OnEva, member.State);
        Assert.True(member.Position.IsApproximately(hatch, 1e-6),
            $"sale en la escotilla: posición {member.Position}, escotilla {hatch}");
        // Apoyada en el suelo la escotilla no se mueve: la velocidad heredada es cero.
        Assert.Equal(0.0, member.Velocity.Magnitude, 9);
        Assert.Same(member, CrewRoster.Of(vessel).Outside);

        // Con alguien afuera la escotilla no se abre otra vez.
        var second = new CrewMember("Bruno");
        CrewRoster.Of(vessel).Add(second);

        Assert.False(EvaRules.CanExit(simulator, out string occupied));
        Assert.Contains("afuera", occupied);
        Assert.False(EvaRules.Exit(simulator, second));
        Assert.Equal(CrewState.Inside, second.State);
    }

    [Fact]
    public void LejosDeLaEscotilla_NoSePuedeVolver()
    {
        var (simulator, _, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));

        // Diez metros: muy por encima del alcance de la escotilla.
        member.MoveOnEva(Hatch(simulator) + new Vec2d(10.0, 0.0), Vec2d.Zero);

        Assert.False(EvaRules.CanReturn(simulator, member, out string reason));
        Assert.Contains("escotilla", reason);
        Assert.False(EvaRules.Return(simulator, member));
        Assert.Equal(CrewState.OnEva, member.State);
    }

    [Fact]
    public void CercaDeLaEscotilla_ElTripulanteVuelveAdentro()
    {
        var (simulator, vessel, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));

        Vec2d hatch = Hatch(simulator);

        // El alcance es de 3 m: por debajo se puede, por encima no. Se prueban
        // 2.9 y 3.1 y no el valor exacto porque la resta de dos posiciones del
        // mundo pierde los últimos bits y el límite quedaría indefinido.
        member.MoveOnEva(hatch + new Vec2d(2.9, 0.0), Vec2d.Zero);
        Assert.True(EvaRules.CanReturn(simulator, member, out string close), close);

        member.MoveOnEva(hatch + new Vec2d(3.1, 0.0), Vec2d.Zero);
        Assert.False(EvaRules.CanReturn(simulator, member, out string far), "3.1 m supera el alcance");

        member.MoveOnEva(hatch + new Vec2d(2.0, 0.0), Vec2d.Zero);
        Assert.True(EvaRules.Return(simulator, member));

        Assert.Equal(CrewState.Inside, member.State);
        Assert.True(member.Position == Vec2d.Zero, "adentro deja de tener posición propia");
        Assert.Null(CrewRoster.Of(vessel).Outside);
        // De vuelta adentro, la escotilla se puede volver a usar.
        Assert.True(EvaRules.CanExit(simulator, out string again), again);
    }

    [Fact]
    public void SinOxigeno_ElTripulanteSePierdeYNoVuelve()
    {
        var (simulator, vessel, member) = LandedWithCrew(oxygenSeconds: 2.0);
        Vec2d hatch = Hatch(simulator);
        Assert.True(EvaRules.Exit(simulator, member));
        Assert.Equal(2.0, member.OxygenSeconds, 9);

        EvaRules.Advance(member, simulator, 1.0);
        Assert.Equal(CrewState.OnEva, member.State);
        Assert.Equal(1.0, member.OxygenSeconds, 9);

        // De vuelta junto a la escotilla: lo único que puede dejarlo afuera es
        // el oxígeno, no la distancia.
        member.MoveOnEva(hatch, Vec2d.Zero);
        EvaRules.Advance(member, simulator, 2.0);

        Assert.Equal(0.0, member.OxygenSeconds);
        Assert.Equal(CrewState.Lost, member.State);
        Assert.False(member.HasOwnPosition, "perdido ya no tiene posición propia");

        Assert.False(EvaRules.CanReturn(simulator, member, out string reason));
        Assert.Contains("perdido", reason);
        Assert.False(EvaRules.Return(simulator, member));
        Assert.Equal(CrewState.Lost, member.State);

        // Un tripulante perdido no vuelve a salir ni a consumir oxígeno.
        Assert.False(EvaRules.Exit(simulator, member));
        Assert.Equal(CrewState.Lost, member.State);
        Assert.Equal(0.0, member.ConsumeOxygen(5.0));
        Assert.Null(CrewRoster.Of(vessel).Outside);
    }

    [Fact]
    public void ElTripulante_NoAtraviesaElSuelo()
    {
        var vessel = TestVessels.SingleStage();
        var simulator = LandedShip(vessel);
        var member = new CrewMember("Tripulante");
        CrewRoster.Of(vessel).Add(member);

        Assert.True(EvaRules.Exit(simulator, member));

        // Cae desde la escotilla durante veinte segundos: tiene que quedar sobre
        // la superficie, no dentro del cuerpo.
        for (int step = 0; step < 2_000; step++)
        {
            EvaRules.Advance(member, simulator, 0.01);
        }

        double angle = MathUtil.PositiveAngle(member.Position.AngleRadians);
        double surface = simulator.World.SurfaceRadiusAt(simulator.CurrentBody, angle);

        Assert.True(
            member.Position.Magnitude >= surface - 1e-6,
            $"quedó a {member.Position.Magnitude:0.000} con superficie en {surface:0.000}");
    }

    [Fact]
    public void ApoyadoEnElSuelo_SeQuedaQuieto()
    {
        var vessel = TestVessels.SingleStage();
        var simulator = LandedShip(vessel);
        var member = new CrewMember("Tripulante");
        CrewRoster.Of(vessel).Add(member);

        Assert.True(EvaRules.Exit(simulator, member));

        double angle = MathUtil.PositiveAngle(member.Position.AngleRadians);
        double surface = simulator.World.SurfaceRadiusAt(simulator.CurrentBody, angle);
        member.MoveOnEva(Vec2d.FromAngle(angle, surface), Vec2d.Zero);

        EvaRules.Advance(member, simulator, 0.05);

        Assert.Equal(Vec2d.Zero.X, member.Velocity.X, 9);
        Assert.Equal(Vec2d.Zero.Y, member.Velocity.Y, 9);
        Assert.Equal(surface, member.Position.Magnitude, 6);
    }

    /// <summary>
    /// La tripulación viaja con la partida: el roster vive en una tabla por nave
    /// que el guardado no veía, así que un tripulante en EVA volvía adentro. Al
    /// cargar tiene que seguir afuera, en su punto y con el oxígeno que le
    /// quedaba, no con la reserva llena.
    /// </summary>
    [Fact]
    public void ElTripulanteAfuera_SobreviveAlGuardadoConSuOxigeno()
    {
        var vessel = TestVessels.SingleStage();
        FlightSimulator simulator = LandedShip(vessel, out SolarSystem system);
        var member = new CrewMember("Ana");
        CrewRoster.Of(vessel).Add(member);

        Assert.True(EvaRules.Exit(simulator, member));

        // Tres cosas gastadas o movidas: si el bloque no viajara, las tres
        // volverían a los valores de fábrica.
        member.ConsumeOxygen(120.0);
        member.ConsumePropellant(30.0);
        member.SetAttitude(0.5, 0.2);

        double oxygen = member.OxygenSeconds;
        double propellant = member.Propellant;
        Vec2d position = member.Position;

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        // El archivo declara la versión del formato que esta compilación escribe
        // y el bloque viaja con los tripulantes.
        Assert.Contains($"\"Version\": {SaveGameService.CurrentVersion}", json, System.StringComparison.Ordinal);
        Assert.Contains("\"Crew\"", json, System.StringComparison.Ordinal);
        Assert.Contains("OnEva", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, system);
        CrewRoster roster = CrewRoster.Of(loaded.Vessel);
        CrewMember outside = Assert.Single(roster.Members);

        Assert.Equal("Ana", outside.Name);
        Assert.Equal(CrewState.OnEva, outside.State);
        Assert.Same(outside, roster.Outside);
        Assert.Equal(oxygen, outside.OxygenSeconds, 9);
        Assert.Equal(propellant, outside.Propellant, 9);
        Assert.True(
            outside.Position.IsApproximately(position, 1e-6),
            $"el tripulante cargado está en {outside.Position} y se guardó en {position}");
        Assert.Equal(0.5, outside.Angle, 9);
        Assert.Equal(0.2, outside.AngularVelocity, 9);
    }

    /// <summary>
    /// Así se escribía una partida versión 2 antes de que la tripulación viajara
    /// al archivo: sin el bloque. Al abrirla el roster queda vacío, que es el
    /// estado de fábrica de la tabla y lo que la capa de juego vuelve a enrolar.
    /// </summary>
    [Fact]
    public void UnaPartidaSinTripulacion_CargaConElRosterVacio()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Suelo",
              "PositionX": 100000.5,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Landed",
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "engine_hawk" },
                  { "DefinitionId": "tank_2x4", "GridY": 2 },
                  { "DefinitionId": "capsule_small", "GridY": 6 }
                ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, FlatWorld());
        CrewRoster roster = CrewRoster.Of(loaded.Vessel);

        Assert.True(roster.IsEmpty);
        Assert.Null(roster.Outside);

        // Una nave sin tripulación enrolada tampoco escribe el bloque: el
        // archivo queda igual que antes de esta unidad.
        var quiet = TestVessels.SingleStage();

        Assert.DoesNotContain(
            "\"Crew\"",
            SaveGameService.ToJson(SaveGameService.Capture(LandedShip(quiet))),
            System.StringComparison.Ordinal);
    }
}
