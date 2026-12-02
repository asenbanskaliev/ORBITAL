using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la superficie de control: la aleta genera par solo con aire y el
/// ángulo lo manda el mismo eje de giro que el RCS.
///
/// En la obra de referencia la mecánica vive en
/// <c>modulo de superficie de control</c>: el par es
/// <c>coefficient * densidad * v²</c> y la deflexión sigue a <c>TurnAxis</c>.
/// Sin densidad el producto es cero, así que la aleta no hace nada en el vacío.
/// </summary>
public class ControlSurfaceTests
{
    private const double TestAltitude = 10_000.0;
    private const double AtmosphereSpeed = 120.0;

    private static SolarSystem Default => DefaultSolarSystem.Create();

    /// <summary>
    /// Nave de prueba con una aleta montada al costado del tanque. La pieza es
    /// la del catálogo, para que la prueba cubra el id real y no una definición
    /// inventada.
    /// </summary>
    private static Vessel WithFin()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("fin_small"), 2, 3);
        return vessel;
    }

    private static RigidBody2D Body(Vessel vessel)
        => new(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

    /// <summary>
    /// Nave en vuelo horizontal a 10 km sobre la Tierra, dentro de la atmósfera
    /// y con velocidad suficiente para que la aleta tenga aire que morder.
    /// </summary>
    private static FlightSimulator InAtmosphere(Vessel vessel)
    {
        var system = Default;
        var earth = system.Require("Earth");
        var state = new OrbitalState(
            0,
            Vec2d.FromAngle(0.0, earth.Radius + TestAltitude),
            Vec2d.Up * AtmosphereSpeed);

        return new FlightSimulator(system, vessel, earth, state);
    }

    [Fact]
    public void SinDensidad_LaAletaNoGeneraPar()
    {
        var vessel = WithFin();
        const double speed = 200.0;

        // La misma aleta y el mismo pedido de giro: con densidad hay par, sin
        // densidad no. El cero es la densidad, no la falta de aletas.
        Assert.Equal(0.0, ControlSurfaceRules.Torque(vessel, 0.0, speed, 1.0), 9);
        Assert.True(
            ControlSurfaceRules.Torque(vessel, 0.0002, speed, 1.0) > 0.0,
            "con densidad la misma aleta tiene que generar par");

        // En el vacío el paso real no aporta par de aleta. La velocidad angular
        // ya no sirve como sonda: la nave gira por el par de su propia pieza de
        // mando (ControlTorqueTests). Lo que se mide acá es la aleta.
        var system = Default;
        var earth = system.Require("Earth");
        var vacuum = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(
                0,
                new Vec2d(earth.Radius + 200_000.0, 0),
                new Vec2d(0, speed)));
        vacuum.TurnAxis = 1.0;

        vacuum.AdvancePhysics(0.05);

        Assert.Equal(0.0, vacuum.ControlTorque, 9);
    }

    [Fact]
    public void ConDensidad_LaAletaGiraEnElSentidoPedido()
    {
        var positive = InAtmosphere(WithFin());
        positive.TurnAxis = 1.0;

        positive.AdvancePhysics(0.05);

        Assert.True(
            positive.RigidBody.AngularVelocity > 0.0,
            "con densidad y eje positivo la aleta tiene que girar la nave en ese sentido");

        var negative = InAtmosphere(WithFin());
        negative.TurnAxis = -1.0;

        negative.AdvancePhysics(0.05);

        Assert.True(
            negative.RigidBody.AngularVelocity < 0.0,
            "el eje negativo tiene que girar en el sentido contrario");
    }

    [Fact]
    public void ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar()
    {
        // Circuito completo y sin ninguna cifra de aire escrita a mano: la nave
        // lleva la aleta, el cuerpo es la Tierra con su atmósfera y el único
        // pedido es el eje de giro. La densidad la resuelve el simulador a
        // partir de la altura del vuelo. Si la atmósfera devolviera cero, este
        // paso tendría que fallar: la prueba no aporta el aire por su cuenta.
        var air = InAtmosphere(WithFin());
        air.TurnAxis = 1.0;

        air.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(
            air.AirDensity > 0.0,
            "a 10 km sobre la Tierra el cuerpo tiene que aportar densidad");
        Assert.True(
            air.ControlTorque > 0.0,
            "con la densidad del simulador la aleta tiene que publicar par");

        // El par es un dato del paso: una llamada al simulador gira la nave lo
        // que dictan el par y el paso documentado, 0,05 s. El paso va escrito
        // como literal a proposito: pedirlo con FlightSimulator.MaxPhysicsStep
        // deja la constante fuera de la prueba (el diente corto del item 339) y
        // mutar el tope a 0,5 s dejaba este caso verde (item 587).
        var reference = InAtmosphere(WithFin());
        reference.TurnAxis = 1.0;
        reference.AdvancePhysics(0.05);

        Assert.Equal(reference.RigidBody.AngularVelocity, air.RigidBody.AngularVelocity, 12);
    }

    [Fact]
    public void ConElEjeEnCero_NoHayPar()
    {
        var vessel = WithFin();

        Assert.Equal(0.0, ControlSurfaceRules.Torque(vessel, 0.0002, 200.0, 0.0), 9);

        // Con aire y velocidad, pero sin pedido de giro, la nave no rota: la
        // aleta no tiene ángulo de ataque que generar.
        var sim = InAtmosphere(WithFin());
        sim.TurnAxis = 0.0;

        sim.AdvancePhysics(0.05);

        Assert.Equal(0.0, sim.RigidBody.AngularVelocity, 9);
    }

    [Fact]
    public void ElParDeAletasPublicado_TieneElSignoDelEje()
    {
        // Un solo paso de 0,05 s desde el estado inicial: es exactamente el paso
        // que consulta la aleta, así que el par publicado tiene que ser el que la
        // regla calcula con la densidad y la velocidad de ese instante.
        var positive = InAtmosphere(WithFin());
        double density = positive.AirDensity;
        double speed = positive.Speed;
        positive.TurnAxis = 1.0;

        positive.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        double expected = ControlSurfaceRules.Torque(positive.Vessel, density, speed, 1.0);

        Assert.True(expected > 0.0, "con densidad y velocidad la aleta tiene que aportar par");
        Assert.Equal(expected, positive.ControlTorque, 9);
        Assert.True(positive.ControlTorque > 0.0, "el eje positivo tiene que publicar par positivo");

        var negative = InAtmosphere(WithFin());
        negative.TurnAxis = -1.0;

        negative.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(negative.ControlTorque < 0.0, "el eje negativo tiene que publicar par negativo");
        Assert.Equal(-positive.ControlTorque, negative.ControlTorque, 9);
    }

    [Fact]
    public void ElParDeAletas_TieneLaMagnitudCalculadaAMano()
    {
        // Cuenta hecha a mano con la aleta del catálogo (1 m de ancho por 2 m
        // de alto) y números simples elegidos para que el resultado se lea:
        //   coeficiente = 0,5 · C_L · ancho · alto · brazo
        //               = 0,5 · 0,5 · (1 · 2) · 2 = 1,0 kN·m por unidad de
        //                 presión dinámica (t/m³ · m²/s²)
        //   densidad    = 0,001 t/m³
        //   velocidad   = 100 m/s, entonces v² = 10 000 m²/s²
        //   eje         = 1,0
        //   par = 1,0 · 0,001 · 10 000 · 1,0 = 10,0 kN·m
        // El número está escrito aquí y no se recalcula con la función que se
        // audita: invertir el signo o tocar el factor de densidad rompe la
        // igualdad.
        var fin = PartCatalog.Require("fin_small");

        Assert.Equal(10.0, ControlSurfaceRules.Torque(fin, 0.001, 100.0, 1.0), 9);
        Assert.Equal(-10.0, ControlSurfaceRules.Torque(fin, 0.001, 100.0, -1.0), 9);
    }

    [Fact]
    public void EnElVacio_ElParPublicadoEsCero()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = WithFin();

        // Misma aleta y mismo pedido de giro que en la atmósfera, pero fuera de
        // ella: el cero es la densidad, no la falta de aleta ni de eje.
        var vacuum = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(
                0,
                new Vec2d(earth.Radius + 200_000.0, 0),
                new Vec2d(0, AtmosphereSpeed)));
        vacuum.TurnAxis = 1.0;

        vacuum.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal(0.0, vacuum.AirDensity, 12);
        Assert.Equal(0.0, vacuum.ControlTorque, 9);
    }

    [Fact]
    public void EnRieles_ElParPublicadoEsCero()
    {
        var sim = InAtmosphere(WithFin());
        sim.TurnAxis = 1.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.True(sim.ControlTorque > 0.0, "el paso en la atmósfera tiene que dejar un par publicado");

        // Un salto de tiempo no alabea: sobre rieles no se consultan las aletas,
        // así que el valor del último paso de física no puede quedar como
        // lectura del paso actual.
        sim.SetOrbit(300_000);
        sim.Warp.SetIndex(6);
        sim.TurnAxis = 1.0;
        sim.Advance(0.05);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.Equal(0.0, sim.ControlTorque, 9);
    }

    [Fact]
    public void LaAletaNoAlteraElEmpuje()
    {
        var plain = TestVessels.SingleStage();
        var withFin = WithFin();

        var plainBody = Body(plain);
        var finBody = Body(withFin);

        plain.ApplyThrust(plainBody, 1.0);
        withFin.ApplyThrust(finBody, 1.0);

        // El empuje es la suma de fuerzas de los motores: la aleta no aporta
        // fuerza ni la recorta, solo un par cuando hay aire y eje.
        Assert.True(plainBody.AccumulatedForce.Magnitude > 0.0);
        Assert.Equal(plainBody.AccumulatedForce.X, finBody.AccumulatedForce.X, 9);
        Assert.Equal(plainBody.AccumulatedForce.Y, finBody.AccumulatedForce.Y, 9);

        // El empuje declarado por la nave tampoco cambia por llevar la aleta.
        Assert.Equal(plain.CurrentThrust(1.0), withFin.CurrentThrust(1.0), 9);
    }
}
