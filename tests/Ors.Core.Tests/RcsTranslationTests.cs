using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el RCS traslacional: los propulsores empujan la nave, no solo la
/// giran.
///
/// En la obra de referencia el modulo RCS expone dos ejes de entrada,
/// DirectionalAxis y TurnAxis: uno desplaza la nave y el otro la rota. Aca el
/// traslado aplica la fuerza en el centro de masa, asi que desplaza sin girar,
/// y gasta el mismo propelente que el giro.
/// </summary>
public class RcsTranslationTests
{
    private static RigidBody2D Body(Vessel vessel)
        => new(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

    private static Vessel WithThrusters()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);
        return vessel;
    }

    /// <summary>
    /// Nave en vuelo fisico a 200 km sobre la Tierra, que es donde el RCS
    /// traslacional se usa de verdad: fuera del suelo y del aire.
    /// </summary>
    private static FlightSimulator Flight(Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));
    }

    [Fact]
    public void SinPropulsores_NoHayEmpuje()
    {
        var vessel = TestVessels.SingleStage();
        var body = Body(vessel);

        Assert.False(vessel.HasReactionControl);

        double consumed = vessel.ApplyReactionTranslation(body, Vec2d.Right, 1.0, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
    }

    [Fact]
    public void ConPropulsores_AceleraEnElEjePedido()
    {
        var vessel = WithThrusters();
        var body = Body(vessel);

        Assert.True(vessel.HasReactionControl);

        // Un solo propulsor de 1,5 t de empuje; el eje local +X es el pedido.
        double expected = 1.5 * MathUtil.G0 * 1.0 / body.Mass * 0.05;

        double fuelBefore = vessel.FuelMass;
        double consumed = vessel.ApplyReactionTranslation(body, Vec2d.Right, 1.0, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.True(consumed > 0, "el RCS traslacional tiene que gastar combustible");
        Assert.Equal(fuelBefore - consumed, vessel.FuelMass, 9);

        // La fuerza va en el centro de masa: acelera el eje pedido y no gira.
        Assert.Equal(expected, body.Velocity.X, 6);
        Assert.Equal(0.0, body.Velocity.Y, 6);
        Assert.Equal(0.0, body.AngularVelocity, 9);

        // La autoridad escala el empuje.
        var weak = WithThrusters();
        var weakBody = Body(weak);
        weak.ApplyReactionTranslation(weakBody, Vec2d.Right, 0.5, 0.05);
        weakBody.Step(0.05, Vec2d.Zero);

        Assert.Equal(expected * 0.5, weakBody.Velocity.X, 6);

        // La nave girada pide el mismo eje local: la fuerza tiene que salir girada.
        var turned = WithThrusters();
        var turnedBody = Body(turned);
        turnedBody.Angle = System.Math.PI / 2.0;
        turned.ApplyReactionTranslation(turnedBody, Vec2d.Right, 1.0, 0.05);
        turnedBody.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, turnedBody.Velocity.X, 6);
        Assert.Equal(expected, turnedBody.Velocity.Y, 6);
        Assert.Equal(0.0, turnedBody.AngularVelocity, 9);
    }

    [Fact]
    public void SinMando_NoHayEmpuje()
    {
        // La nave sin mando no traslada aunque conserve propelente y bateria: el
        // giro ya lo exige y el traslado abre las mismas valvulas, asi que la
        // nave a la deriva se queda quieta.
        var vessel = WithThrusters();
        vessel.HasControl = false;
        var body = Body(vessel);

        double fuelBefore = vessel.FuelMass;
        double powerBefore = vessel.PowerStored;

        double consumed = vessel.ApplyReactionTranslation(body, Vec2d.Right, 1.0, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(fuelBefore, vessel.FuelMass, 9);
        Assert.Equal(powerBefore, vessel.PowerStored, 9);
    }

    [Fact]
    public void SinEnergia_ElRcsNoTraslada()
    {
        // El traslado abre las mismas válvulas que el giro, así que la guarda
        // de batería tiene que morder también por este camino: sin carga no hay
        // empuje ni propelente gastado.
        var vessel = WithThrusters();
        vessel.DrainPower(vessel.PowerStored);
        var body = Body(vessel);

        double fuelBefore = vessel.FuelMass;

        double consumed = vessel.ApplyReactionTranslation(body, Vec2d.Right, 1.0, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
        Assert.Equal(fuelBefore, vessel.FuelMass, 9);
        Assert.Equal(0.0, vessel.PowerStored, 9);
    }

    [Fact]
    public void SinCombustible_NoHayEmpuje()
    {
        var vessel = WithThrusters();

        foreach (var part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        var body = Body(vessel);

        double consumed = vessel.ApplyReactionTranslation(body, Vec2d.Right, 1.0, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
    }

    [Fact]
    public void ElConsumo_EsProporcionalAlTiempo()
    {
        var shortBurn = WithThrusters();
        var shortBody = Body(shortBurn);
        double shortConsumed = shortBurn.ApplyReactionTranslation(shortBody, Vec2d.Right, 1.0, 0.05);

        var longBurn = WithThrusters();
        var longBody = Body(longBurn);
        double longConsumed = longBurn.ApplyReactionTranslation(longBody, Vec2d.Right, 1.0, 0.10);

        Assert.True(shortConsumed > 0, "el RCS traslacional tiene que gastar combustible");
        Assert.Equal(2.0 * shortConsumed, longConsumed, 9);

        // Misma regla de consumo que el giro: el traslado no inventa un
        // drenaje propio.
        var turning = WithThrusters();
        var turningBody = Body(turning);
        double turningConsumed = turning.ApplyReactionControl(turningBody, 1.0, 2.5, 0.05);

        Assert.Equal(turningConsumed, shortConsumed, 9);
    }

    [Fact]
    public void ElSimulador_TrasladaYGastaConElEjeDelPiloto()
    {
        const double step = 0.02;

        // Dos naves iguales en el mismo sitio: una pide traslado y la otra no.
        // La diferencia de velocidad entre las dos aisla el empuje del RCS, que
        // es lo que el jugador nota al mantener la flecha.
        var burning = WithThrusters();
        var burningSim = Flight(burning);
        var idle = WithThrusters();
        var idleSim = Flight(idle);

        double mass = burning.TotalMass;
        double fuelBefore = burning.FuelMass;
        double powerBefore = burning.PowerStored;
        double idleFuelBefore = idle.FuelMass;
        double idlePowerBefore = idle.PowerStored;

        burningSim.TranslationAxis = Vec2d.Up;
        burningSim.AdvancePhysics(step);
        idleSim.AdvancePhysics(step);

        Vec2d push = burningSim.RigidBody.Velocity - idleSim.RigidBody.Velocity;

        // Un propulsor de 1,5 t de empuje sobre el eje local del morro: el
        // empuje es el declarado por la pieza y no gira la nave.
        double expected = 1.5 * MathUtil.G0 * step / mass;

        Assert.Equal(0.0, push.X, 6);
        Assert.Equal(expected, push.Y, 6);
        Assert.Equal(0.0, burningSim.RigidBody.AngularVelocity, 9);

        // El paso que traslada cobra propelente de la etapa y bateria; el que no
        // pidio nada no cobra. La bateria de la nave se recarga sola con lo que
        // genera, asi que la comparacion del que no pide es "no baja".
        Assert.True(burning.FuelMass < fuelBefore, "la traslacion tiene que gastar combustible");
        Assert.True(burning.PowerStored < powerBefore, "la traslacion tiene que gastar bateria");
        Assert.Equal(idleFuelBefore, idle.FuelMass, 9);
        Assert.Equal(idlePowerBefore, idle.PowerStored, 9);

        // Soltar el eje cierra las valvulas: el paso siguiente no gasta
        // propelente y la bateria deja de bajar.
        double fuelAfter = burning.FuelMass;
        double powerAfter = burning.PowerStored;
        burningSim.TranslationAxis = Vec2d.Zero;
        burningSim.AdvancePhysics(step);

        Assert.Equal(fuelAfter, burning.FuelMass, 9);
        Assert.True(powerAfter <= burning.PowerStored, "sin pedido la bateria no puede bajar");
    }

    [Fact]
    public void ElSimulador_GiraElEjeConLaNave()
    {
        const double step = 0.02;

        var turned = WithThrusters();
        var turnedSim = Flight(turned);
        var idle = WithThrusters();
        var idleSim = Flight(idle);

        // Morro al oeste: el eje local del morro tiene que salir en el mundo -X.
        double angle = System.Math.PI / 2.0;
        turnedSim.RigidBody.Angle = angle;
        idleSim.RigidBody.Angle = angle;

        double mass = turned.TotalMass;

        turnedSim.TranslationAxis = Vec2d.Up;
        turnedSim.AdvancePhysics(step);
        idleSim.AdvancePhysics(step);

        Vec2d push = turnedSim.RigidBody.Velocity - idleSim.RigidBody.Velocity;
        double expected = 1.5 * MathUtil.G0 * step / mass;

        Assert.Equal(-expected, push.X, 6);
        Assert.Equal(0.0, push.Y, 6);
    }
}
