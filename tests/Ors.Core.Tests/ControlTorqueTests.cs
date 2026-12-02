using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el par de control que aporta la pieza de mando.
///
/// En la obra de referencia el par no sale de un propulsor sino de la pieza:
/// <c>Rocket.GetTorque</c> recorre los <c>modulo de par</c> de la nave, suma el
/// <c>torque</c> de los habilitados y <c>Rocket.ApplyTorque</c> lo aplica como
/// cambio directo de velocidad angular. No consulta el motor encendido, ni el
/// combustible, ni la batería. Por eso una nave sin RCS se orienta.
///
/// Las tres fuentes que existían antes —RCS, cardán y aletas— exigen algo que
/// esta nave de prueba no tiene: no lleva propulsores RCS, el motor está
/// apagado (sin empuje no hay cardán) y vuela en el vacío, donde la aleta no
/// tiene aire que morder.
/// </summary>
public class ControlTorqueTests
{
    private static FlightSimulator InVacuum(Vessel vessel)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), new Vec2d(0, 1200)));
    }

    /// <summary>
    /// Nave sin RCS, con el motor apagado y en el vacío: una cápsula, un tanque,
    /// un Kolibri apagado y una aleta que no tiene aire.
    /// </summary>
    private static Vessel WithoutThrusters()
    {
        var vessel = new Vessel("Sin propulsores");
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
        vessel.AddPart(PartCatalog.Require("fin_small"), 1, 2);
        vessel.SetEngines(false);
        return vessel;
    }

    [Fact]
    public void SinRcsNiCardanNiAletas_ElPedidoDeGiroCambiaLaVelocidadAngular()
    {
        var vessel = WithoutThrusters();

        // La nave no tiene ninguna de las fuentes anteriores: si el giro sale de
        // la pieza, el eje tiene que moverla igual.
        Assert.False(vessel.HasReactionControl);

        var positive = InVacuum(vessel);
        positive.TurnAxis = 1.0;

        positive.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(
            positive.RigidBody.AngularVelocity > 0.0,
            $"la nave sin propulsores tiene que girar con el motor apagado: {positive.RigidBody.AngularVelocity}");

        var negative = InVacuum(WithoutThrusters());
        negative.TurnAxis = -1.0;

        negative.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(
            negative.RigidBody.AngularVelocity < 0.0,
            $"el eje negativo gira en el sentido contrario: {negative.RigidBody.AngularVelocity}");
        Assert.Equal(-positive.RigidBody.AngularVelocity, negative.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void ElParDeLaPieza_NoDependeDelMotorNiDelCombustible()
    {
        var vessel = WithoutThrusters();

        // Sin una gota de combustible la nave gira igual: el par es de la pieza
        // y no de un propulsor que quema algo.
        foreach (PartInstance part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        double fuelBefore = vessel.FuelMass;

        var sim = InVacuum(vessel);
        sim.TurnAxis = 1.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(sim.RigidBody.AngularVelocity > 0.0, "sin combustible la pieza tiene que girar la nave");
        Assert.Equal(fuelBefore, vessel.FuelMass, 9);
    }

    [Fact]
    public void SinPiezaDeMando_ElEjeNoGiraLaNave()
    {
        // Un tanque suelto no es una pieza de mando: el par lo declara la pieza,
        // no el eje del piloto.
        var vessel = new Vessel("Sin mando");
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);

        var sim = InVacuum(vessel);
        sim.TurnAxis = 1.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0, sim.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void ConElEjeEnCero_ElParDeLaPiezaEsCero()
    {
        var sim = InVacuum(WithoutThrusters());
        sim.TurnAxis = 0.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0, sim.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void SinControl_LaPiezaNoGira()
    {
        // La nave sin tripulación ni sonda no responde a los controles, igual
        // que el empuje y el RCS: el par de la pieza no es la excepción.
        var vessel = WithoutThrusters();
        vessel.HasControl = false;

        var sim = InVacuum(vessel);
        sim.TurnAxis = 1.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0, sim.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void SoloLasPiezasEquivalentesDelCatalogoDeclaranPar()
    {
        // Las que montan `modulo de par` en la obra de referencia, según la
        // columna «Módulos» de
        // mando del catálogo y los cinco motores líquidos.
        string[] withTorque =
        {
            "capsule_small",
            "probe_core",
            "engine_kolibri",
            "engine_hawk",
            "engine_valiant",
            "engine_frontier",
            "engine_titan",
        };

        foreach (string id in withTorque)
        {
            Assert.True(
                ControlTorqueRules.HasControlTorque(PartCatalog.Require(id)),
                $"la pieza {id} tiene que declarar par de control");
        }

        // Las que no lo montan: el propulsor RCS (su par viene del RCS), el
        // booster sólido (tobera fija), la aleta (par aerodinámico) y el resto
        // del catálogo.
        string[] withoutTorque =
        {
            "rcs_thruster",
            "booster_solid_1x2",
            "fin_small",
            "tank_1x2",
            "strut_1x1",
            "parachute_2x1",
            "battery_1x1",
        };

        foreach (string id in withoutTorque)
        {
            Assert.False(
                ControlTorqueRules.HasControlTorque(PartCatalog.Require(id)),
                $"la pieza {id} no puede declarar par de control");
        }
    }

    [Fact]
    public void LaAutoridad_SeSumaPorPiezaUnida()
    {
        // Los números están escritos acá y no se leen de la regla: cambiar una
        // constante rompe la igualdad.
        var vessel = new Vessel("Solo mando");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        Assert.Equal(0.6, ControlTorqueRules.Authority(vessel), 12);

        // Dos piezas de mando suman: el par es por pieza, no un valor de nave.
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        Assert.Equal(1.2, ControlTorqueRules.Authority(vessel), 12);

        // Un motor líquido suma su parte; el sólido no.
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 4);
        Assert.Equal(1.35, ControlTorqueRules.Authority(vessel), 12);

        vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 1, 4);
        Assert.Equal(1.35, ControlTorqueRules.Authority(vessel), 12);

        // Una pieza desprendida deja de aportar.
        vessel.Parts[0].Attached = false;
        Assert.Equal(0.75, ControlTorqueRules.Authority(vessel), 12);
    }

    [Fact]
    public void ElParDelPaso_EsLaAutoridadPorElTiempo()
    {
        // Cuenta hecha a mano. La nave de prueba suma 0,6 rad/s² de la cápsula
        // y 0,15 del Kolibri: 0,75 rad/s². Un paso de 0,05 s desde el reposo
        // deja 0,75 · 0,05 = 0,0375 rad/s.
        var sim = InVacuum(WithoutThrusters());
        sim.TurnAxis = 1.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0375, sim.RigidBody.AngularVelocity, 9);

        // El eje se recorta a -1..1: pedir el fondo y diez veces el fondo deja
        // el mismo giro. Sin el recorte, el pedido de un controlador con exceso
        // se convierte en diez veces el par declarado.
        var saturated = InVacuum(WithoutThrusters());
        saturated.TurnAxis = 10.0;

        saturated.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0375, saturated.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void ElParDeLaPieza_SeSumaAlDelRcs()
    {
        const double step = 0.02;

        // Dos naves iguales, misma pieza de mando y mismo pedido: la única
        // diferencia son los propulsores RCS. El RCS sigue aportando su par
        // encima del de la pieza, que no lo reemplaza.
        var plain = InVacuum(WithoutThrusters());
        plain.TurnAxis = 1.0;
        plain.AdvancePhysics(step);

        var withRcs = WithoutThrusters();
        withRcs.AddPart(PartCatalog.Require("battery_1x1"), 1, 7);
        withRcs.AddPart(PartCatalog.Require("rcs_thruster"), 2, 7);

        Assert.True(withRcs.HasReactionControl);

        var propelled = InVacuum(withRcs);
        propelled.TurnAxis = 1.0;
        propelled.AdvancePhysics(step);

        Assert.True(
            propelled.RigidBody.AngularVelocity > plain.RigidBody.AngularVelocity,
            $"el RCS suma su par: {propelled.RigidBody.AngularVelocity} contra {plain.RigidBody.AngularVelocity}");
    }

    [Fact]
    public void ElParDeLaPieza_SeSumaAlDeLaAleta()
    {
        const double altitude = 10_000.0;
        const double speed = 120.0;

        // Misma nave en la misma atmósfera, con y sin aleta: la aleta sigue
        // aportando su par encima del de la pieza de mando.
        static FlightSimulator InAir(Vessel vessel)
        {
            SolarSystem system = DefaultSolarSystem.Create();
            CelestialBody earth = system.Require("Earth");
            var state = new OrbitalState(
                0,
                Vec2d.FromAngle(0.0, earth.Radius + altitude),
                Vec2d.Up * speed);

            return new FlightSimulator(system, vessel, earth, state);
        }

        var withFin = WithoutThrusters();
        var air = InAir(withFin);
        air.TurnAxis = 1.0;
        air.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        var withoutFin = WithoutThrusters();
        withoutFin.Parts.First(p => p.Definition.Id == "fin_small").Attached = false;
        var noFin = InAir(withoutFin);
        noFin.TurnAxis = 1.0;
        noFin.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0, noFin.ControlTorque, 9);
        Assert.True(air.ControlTorque > 0.0, "la aleta tiene que publicar su par");
        Assert.True(
            air.RigidBody.AngularVelocity > noFin.RigidBody.AngularVelocity,
            $"la aleta suma su par: {air.RigidBody.AngularVelocity} contra {noFin.RigidBody.AngularVelocity}");
    }
}
