using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el impulso de escape del LES: al abortar, la cápsula gana velocidad
/// alejándose de lo que quedó atrás, y la etapa abandonada se queda con la que
/// tenía.
///
/// En la obra de referencia el empuje lo pone el <c>modulo de motor de refuerzo</c> que la
/// pieza del LES trae además del <c>modulo de escape de lanzamiento</c>
/// (<c>modulo de motor de refuerzo.cs</c>: cada paso de física suma
/// <c>thrustVector * 9.8</c> mientras le quede carga, con el acelerador fijo en
/// 1 desde <c>Ignite</c>la duración sale de la carga y el
/// ISP, línea 65). El impulso no se corta al separarse: en la referencia la torre
/// queda montada sobre la cápsula y sigue empujando hasta agotar el grano. Acá
/// la torre se va con los escombros (diferencia declarada en
/// <see cref="AbortRules"/>), así que el mismo impulso total se entrega de una
/// vez al separar.
///
/// Unidades: masa en toneladas, velocidad en m/s, impulso en t·m/s.
/// </summary>
public class AbortImpulseTests
{
    /// <summary>
    /// Cápsula de masa declarada por la prueba: la misma geometría y tripulación
    /// que la del catálogo, para cambiar sólo la masa que el impulso tiene que
    /// arrastrar.
    /// </summary>
    private static PartDefinition Capsule(double dryMass) => new()
    {
        Id = "capsule_impulse_test",
        DisplayName = "Cápsula de prueba",
        Category = PartCategory.Command,
        Width = 2, Height = 2,
        DryMass = dryMass,
        CrewCapacity = 1,
    };

    /// <summary>
    /// Monetapa con la torre de escape sobre la cápsula: Hawk abajo, tanque 2×4,
    /// cápsula de 2×2 y la torre de 1×2 apoyada en su cara superior. Es la misma
    /// nave que usa <see cref="AbortTests"/>, con la masa de la cápsula como
    /// parámetro.
    /// </summary>
    private static Vessel WithEscapeTower(double capsuleMass)
    {
        var vessel = new Vessel("Monetapa");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(Capsule(capsuleMass), 0, 6);
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 8);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Simulador en vuelo libre sobre la Tierra, sin paso de física: lo único
    /// que cambia la velocidad es el aborto.
    /// </summary>
    private static FlightSimulator InOrbit(Vessel vessel)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), Vec2d.Zero));
    }

    [Fact]
    public void ElAbortoAplicaImpulsoHaciaAfuera()
    {
        Vessel vessel = WithEscapeTower(1.0);
        FlightSimulator sim = InOrbit(vessel);

        // La nave apunta al +X del mundo: si el impulso saliera del eje del
        // mundo en vez del eje de la nave, este caso lo delataría.
        sim.RigidBody.Angle = System.Math.PI / 2.0;

        Vec2d before = sim.RigidBody.Velocity;
        AbortResult abort = sim.Abort();

        Assert.True(abort.Aborted);
        Assert.Null(abort.Rejection);

        // El impulso de la torre del catálogo, escrito a mano: masa seca por la
        // fracción de grano por la velocidad de escape efectiva,
        // 1,5 t × (1/3) × 40 m/s = 20 t·m/s. Repartido sobre la cápsula de 1 t
        // que queda volando son 20 / 1 = 20 m/s de separación.
        Assert.Equal(20.0, abort.EscapeDeltaV, 6);

        Vec2d gained = sim.RigidBody.Velocity - before;
        Assert.Equal(abort.EscapeDeltaV, gained.Magnitude, 6);

        // Hacia afuera es el morro de la nave: lo que quedó atrás está debajo.
        Vec2d outward = Vec2d.FromAngle(sim.RigidBody.Angle + System.Math.PI / 2.0);
        Assert.Equal(1.0, Vec2d.Dot(gained.Normalized, outward), 6);

        // Y la etapa no recibe nada: conserva la velocidad que tenía, así que la
        // distancia entre las dos crece a la velocidad de escape.
        Assert.All(sim.Debris, debris => Assert.True(debris.Body.Velocity.Magnitude < 1e-9));
    }

    [Fact]
    public void ElImpulsoEscalaConLaMasaDeLaCapsula()
    {
        FlightSimulator light = InOrbit(WithEscapeTower(1.0));
        FlightSimulator heavy = InOrbit(WithEscapeTower(4.0));

        AbortResult lightAbort = light.Abort();
        AbortResult heavyAbort = heavy.Abort();

        Assert.True(lightAbort.Aborted);
        Assert.True(heavyAbort.Aborted);

        // Más masa, menos velocidad: es el mismo impulso repartido.
        Assert.True(
            lightAbort.EscapeDeltaV > heavyAbort.EscapeDeltaV,
            $"la cápsula pesada no fue más lenta: {lightAbort.EscapeDeltaV} vs {heavyAbort.EscapeDeltaV}");

        // El impulso no depende del pasajero, sólo la masa que lo recibe: la
        // torre del catálogo da 1,5 t × (1/3) × 40 m/s = 20 t·m/s, y el delta-v
        // sale de dividir. Con la cápsula de 1 t, 20 / 1 = 20 m/s; con la de
        // 4 t, 20 / 4 = 5 m/s. Los dos números van escritos, no comparados
        // entre sí: con un impulso constante los literales dejan de dar.
        Assert.Equal(20.0, lightAbort.EscapeDeltaV, 6);
        Assert.Equal(5.0, heavyAbort.EscapeDeltaV, 6);

        // La velocidad del cuerpo acompaña a lo que informa el resultado.
        Assert.Equal(lightAbort.EscapeDeltaV, light.RigidBody.Velocity.Magnitude, 6);
        Assert.Equal(heavyAbort.EscapeDeltaV, heavy.RigidBody.Velocity.Magnitude, 6);
    }

    [Fact]
    public void SinTorreDeEscape_NoHayImpulso()
    {
        Vessel vessel = TestVessels.SingleStage();
        FlightSimulator sim = InOrbit(vessel);

        Vec2d before = sim.RigidBody.Velocity;

        Assert.False(AbortRules.HasEscapeSystem(vessel));

        AbortResult abort = sim.Abort();

        // Sin torre no hay aborto, y sin aborto no hay impulso: la nave queda
        // exactamente donde estaba.
        Assert.False(abort.Aborted);
        Assert.False(string.IsNullOrWhiteSpace(abort.Rejection));
        Assert.Equal(0.0, abort.EscapeDeltaV, 9);
        Assert.Equal(0.0, (sim.RigidBody.Velocity - before).Magnitude, 9);
        Assert.Empty(sim.Debris);
    }

    [Fact]
    public void ElImpulsoNoAlteraElEmpujeDeLosMotores()
    {
        Vessel vessel = WithEscapeTower(1.0);
        Assert.True(vessel.ActiveThrust > 0, "la nave de prueba tiene que arrancar con el motor encendido");

        FlightSimulator sim = InOrbit(vessel);
        Vec2d before = sim.RigidBody.Velocity;

        AbortResult abort = sim.Abort();
        Assert.True(abort.Aborted);

        // El aborto sigue apagando la etapa: el impulso de escape no enciende ni
        // suma empuje de motor.
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);
        Assert.Equal(0.0, vessel.CurrentThrust(0.0), 9);
        Assert.All(vessel.Parts.Where(p => p.Definition.IsEngine), engine => Assert.False(engine.EngineOn));

        // La velocidad que gana la cápsula es la del escape y nada más: el
        // empuje de los motores no aporta, ni siquiera con el acelerador a fondo.
        Vec2d gained = sim.RigidBody.Velocity - before;
        Assert.Equal(abort.EscapeDeltaV, gained.Magnitude, 9);

        // Y no depende del estado de los motores: la misma nave con el motor
        // apagado recibe el mismo impulso.
        Vessel idle = WithEscapeTower(1.0);
        idle.SetEngines(false);
        Assert.Equal(0.0, idle.ActiveThrust, 9);

        Assert.Equal(abort.EscapeDeltaV, InOrbit(idle).Abort().EscapeDeltaV, 9);
    }
}
