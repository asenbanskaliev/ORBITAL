using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la rodadura sobre la superficie: la rueda empuja la nave sólo si
/// toca el suelo y sólo mientras tenga energía.
///
/// En la obra de referencia la rueda es un <c>modulo de rueda</c> que aplica su
/// fuerza dentro de <c>OnCollisionStay2D</c>: sin un contacto con el suelo no
/// hay tracción, y la fuerza sale del módulo sin consumir recurso alguno. Acá
/// la rueda es eléctrica, como los propulsores RCS de este núcleo, así que
/// además del contacto hace falta batería con carga.
/// </summary>
public class TractionTests
{
    /// <summary>
    /// Cuerpo en el radio terrestre, sobre el eje +X: la vertical es +X y la
    /// tangente, +Y. Así la aceleración horizontal y la vertical se separan sin
    /// ambigüedad.
    /// </summary>
    private static RigidBody2D Body(Vessel vessel)
        => new(new Vec2d(6.371e6, 0.0), Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

    /// <summary>
    /// Nave de una etapa con una batería y una rueda colgada del lateral del
    /// tanque. La batería es la única fuente de energía del núcleo: la cápsula
    /// genera pero no almacena.
    /// </summary>
    private static Vessel WithWheel()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 4);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), 2, 2);
        return vessel;
    }

    /// <summary>
    /// Sistema de prueba de un solo cuerpo, sin mar. El relieve lo genera el
    /// núcleo a partir del nombre del cuerpo, así que dos sistemas con el mismo
    /// nombre tienen exactamente el mismo terreno.
    ///
    /// El relieve escala con el radio (<c>6</c> por mil, con un mínimo de 20 m),
    /// de modo que un cuerpo chico tiene cuestas de verdad: el de 100 km apenas
    /// llega a 2°, el de 300 m pasa los 22°.
    /// </summary>
    private static SolarSystem Ground(out CelestialBody body, double radius)
    {
        var system = new SolarSystem { Name = "Prueba" };
        body = system.Add("Suelo", radius, 9.8);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Pendiente del terreno en un ángulo, como la altura ganada por metro de
    /// arco: la misma medida que usa el paso de rodadura.
    /// </summary>
    private static double SlopeAt(SolarSystem system, CelestialBody body, double angle)
        => system.GetTerrain(body).SlopeAtAngle(angle, system.SurfaceRadiusAt(body, angle));

    /// <summary>
    /// Cuesta arriba más empinada del terreno de prueba que no pase del tope
    /// indicado, en el sentido en el que empuja la rueda con pedido positivo,
    /// junto con su pendiente.
    ///
    /// El relieve es procedural, así que la prueba lo busca en vez de fijar un
    /// ángulo a mano: cualquier cambio del generador sigue dando una cuesta.
    /// </summary>
    private static double SteepestAscent(SolarSystem system, CelestialBody body, double limit, out double slope)
    {
        const int samples = 4096;

        double bestAngle = 0.0;
        slope = double.NegativeInfinity;

        for (int i = 0; i < samples; i++)
        {
            double angle = System.Math.Tau * i / samples;
            double candidate = SlopeAt(system, body, angle);

            if (candidate > slope && candidate <= limit)
            {
                slope = candidate;
                bestAngle = angle;
            }
        }

        return bestAngle;
    }

    /// <summary>
    /// Simulador con la nave ya apoyada en el suelo: un cuerpo de prueba sin
    /// mar, la nave en el radio de la superficie y un paso de física que resuelve
    /// el aterrizaje. Así el estado de partida es <see cref="FlightMode.Landed"/>
    /// y no una caída en curso.
    /// </summary>
    private static FlightSimulator LandedSimulator(Vessel vessel)
    {
        SolarSystem system = Ground(out CelestialBody body, 100_000.0);
        return LandedAt(vessel, system, body, 0.0);
    }

    /// <summary>
    /// Igual que <see cref="LandedSimulator(Vessel)"/>, pero en el ángulo
    /// indicado: es lo que permite apoyar la nave justo en una cuesta.
    /// </summary>
    private static FlightSimulator LandedAt(Vessel vessel, SolarSystem system, CelestialBody body, double angle)
    {
        double surface = system.SurfaceRadiusAt(body, angle);
        var simulator = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, surface), Vec2d.Zero));

        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        return simulator;
    }

    /// <summary>
    /// Simulador con la nave en el aire: arranca mil metros sobre la superficie
    /// y con velocidad cero, así que cae y el modo es
    /// <see cref="FlightMode.Physics"/>, no el apoyo.
    /// </summary>
    private static FlightSimulator AirborneSimulator(Vessel vessel)
        => AirborneAt(vessel, Vec2d.Zero);

    /// <summary>
    /// Igual que <see cref="AirborneSimulator(Vessel)"/>, pero con una velocidad
    /// inicial propia: es lo que permite empezar el vuelo por encima del tope de
    /// rodadura sin esperar a que la nave se acelere.
    /// </summary>
    private static FlightSimulator AirborneAt(Vessel vessel, Vec2d velocity)
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Suelo", 100_000.0, 9.8);
        system.Seal();

        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + 1000.0, 0.0), velocity));
    }

    /// <summary>
    /// Carrito de prueba sin generación: un módulo de mando que no genera,
    /// tanque, batería y rueda. Los dos módulos de mando del catálogo generan
    /// (1,0 la cápsula y 0,5 la sonda) y el paso de rodadura cobra la
    /// generación antes del gasto, así que con ellos la rueda nunca se queda sin
    /// energía. Para ver el rechazo por batería vacía hace falta una nave sin
    /// generación: el módulo se declara acá, como lo haría un paquete de piezas.
    /// </summary>
    private static Vessel Cart()
    {
        var command = new PartDefinition
        {
            Id = "command_cart",
            DisplayName = "Módulo de mando sin generación",
            Category = PartCategory.Command,
            Width = 1,
            Height = 1,
            DryMass = 0.2,
        };

        var vessel = new Vessel("Carrito");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(command, 0, 4);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 2);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), 2, 0);
        return vessel;
    }

    /// <summary>
    /// Vehículo cuyo peso lo lleva entero la rueda: módulo de mando y batería sin
    /// masa (declarados acá, como lo haría un paquete de piezas) y una rueda del
    /// catálogo. Es el caso de referencia de la tracción: la carga de la rueda es
    /// su propia masa.
    /// </summary>
    private static Vessel LightCart()
    {
        var command = new PartDefinition
        {
            Id = "command_light",
            DisplayName = "Módulo de mando sin masa",
            Category = PartCategory.Command,
            Width = 1,
            Height = 1,
            DryMass = 0.0,
        };

        var battery = new PartDefinition
        {
            Id = "battery_light",
            DisplayName = "Batería sin masa",
            Category = PartCategory.Utility,
            Width = 1,
            Height = 1,
            DryMass = 0.0,
            PowerStorage = 120.0,
        };

        var vessel = new Vessel("Ligero");
        vessel.AddPart(command, 0, 0);
        vessel.AddPart(battery, 0, 1);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), 1, 0);
        return vessel;
    }

    [Fact]
    public void SinContactoConElSuelo_LaRuedaNoTracciona()
    {
        var vessel = WithWheel();
        var body = Body(vessel);
        double powerBefore = vessel.PowerStored;

        TractionResult result = vessel.ApplyTraction(body, 1.0, onGround: false, 0.05);
        body.Step(0.05, Vec2d.Zero);

        // Sin contacto no hay fuerza ni gasto: la rueda gira en el aire.
        Assert.Equal(0.0, result.Thrust, 9);
        Assert.Equal(0.0, result.PowerConsumed, 9);
        Assert.False(string.IsNullOrEmpty(result.Rejection), "la rueda tiene que informar que no toca el suelo");

        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(powerBefore, vessel.PowerStored, 9);
    }

    [Fact]
    public void ConContacto_LaRuedaAceleraLaNave()
    {
        var vessel = WithWheel();
        var body = Body(vessel);
        double powerBefore = vessel.PowerStored;

        Vec2d up = body.Position.Normalized;

        // La rueda empuja la fricción de su carga: el peso de la nave repartido
        // entre las ruedas unidas.
        double load = TractionRules.WheelLoad(vessel.TotalMass, MathUtil.G0, 1);
        double thrust = TractionRules.WheelThrust(PartCatalog.Require("wheel_1x1"), onGround: true, load);
        double expected = thrust * MathUtil.G0 / body.Mass * 0.05;

        TractionResult result = vessel.ApplyTraction(body, 1.0, onGround: true, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.True(thrust > 0, "con contacto la rueda tiene que declarar tracción");
        Assert.Equal(thrust, result.Thrust, 9);
        Assert.True(result.PowerConsumed > 0, "la rueda tiene que gastar energía mientras tracciona");
        Assert.Null(result.Rejection);

        double along = Vec2d.Dot(body.Velocity, up.Perpendicular);
        double radial = Vec2d.Dot(body.Velocity, up);

        // Empuja sobre la tangente: acelera horizontal y no levanta la nave.
        Assert.Equal(expected, along, 6);
        Assert.Equal(0.0, radial, 9);

        // En el centro de masa: empuja sin girar la nave.
        Assert.Equal(0.0, body.AngularVelocity, 9);

        // El gasto sale de la batería, que es la única fuente almacenada.
        Assert.Equal(powerBefore - result.PowerConsumed, vessel.PowerStored, 9);
    }

    [Fact]
    public void SinEnergia_LaRuedaDejaDeTraccionar()
    {
        var vessel = WithWheel();

        foreach (var battery in vessel.Parts.Where(p => p.Definition.PowerStorage > 0))
        {
            battery.Power = 0;
        }

        var body = Body(vessel);
        double fuelBefore = vessel.FuelMass;

        TractionResult result = vessel.ApplyTraction(body, 1.0, onGround: true, 0.05);
        body.Step(0.05, Vec2d.Zero);

        // Sin fuente no hay tracción, y lo informa.
        Assert.Equal(0.0, result.Thrust, 9);
        Assert.Equal(0.0, result.PowerConsumed, 9);
        Assert.False(string.IsNullOrEmpty(result.Rejection), "la rueda tiene que informar que no tiene energía");

        // La nave queda quieta y no se gasta combustible: la rueda no es un motor.
        Assert.Equal(0.0, body.Velocity.X, 9);
        Assert.Equal(0.0, body.Velocity.Y, 9);
        Assert.Equal(0.0, vessel.PowerStored, 9);
        Assert.Equal(fuelBefore, vessel.FuelMass, 9);
    }

    [Fact]
    public void LaRuedaNoAlteraElEmpujeDeLosMotores()
    {
        var withoutWheel = TestVessels.SingleStage();
        var withWheel = TestVessels.SingleStage();
        withWheel.AddPart(PartCatalog.Require("wheel_1x1"), 2, 2);

        var plainBody = Body(withoutWheel);
        var wheeledBody = Body(withWheel);

        Assert.Equal(withoutWheel.CurrentThrust(1.0), withWheel.CurrentThrust(1.0), 9);
        Assert.Equal(withoutWheel.ActiveThrust, withWheel.ActiveThrust, 9);
        Assert.Equal(withoutWheel.MassFlow, withWheel.MassFlow, 9);

        withoutWheel.ApplyThrust(plainBody, 1.0);
        withWheel.ApplyTraction(wheeledBody, 1.0, onGround: true, 0.05);
        withWheel.ApplyThrust(wheeledBody, 1.0);

        // La fuerza de los motores es la misma con rueda y sin rueda.
        Assert.Equal(plainBody.AccumulatedForce.X, wheeledBody.AccumulatedForce.X, 9);
        Assert.Equal(plainBody.AccumulatedForce.Y, wheeledBody.AccumulatedForce.Y, 9);

        // Y el drenaje de combustible tampoco cambia.
        double plainBurned = withoutWheel.ConsumeFuel(1.0, 0.05);
        double wheeledBurned = withWheel.ConsumeFuel(1.0, 0.05);

        Assert.True(plainBurned > 0, "el motor tiene que quemar combustible");
        Assert.Equal(plainBurned, wheeledBurned, 9);
    }

    [Fact]
    public void EnElSimulador_UnaNaveConRuedaEnElSuelo_Rueda()
    {
        var wheeled = LandedSimulator(WithWheel());
        var plain = LandedSimulator(TestVessels.SingleStage());

        // Las dos naves arrancan apoyadas, quietas y en el mismo escenario.
        Assert.Equal(FlightMode.Landed, wheeled.Mode);
        Assert.Equal(FlightMode.Landed, plain.Mode);

        Vec2d start = wheeled.RigidBody.Position;
        Vec2d plainStart = plain.RigidBody.Position;

        // La aceleración sale de la fricción de la rueda: su carga es el peso de
        // la nave. Un segundo alcanza para medirla sin llegar al tope de giro.
        const double seconds = 1.0;
        double gravity = wheeled.CurrentBody.GravityAt(wheeled.RigidBody.Position).Magnitude;
        double load = TractionRules.WheelLoad(wheeled.RigidBody.Mass, gravity, 1);
        double acceleration = TractionRules.WheelThrust(PartCatalog.Require("wheel_1x1"), onGround: true, load)
                              * MathUtil.G0 / wheeled.RigidBody.Mass;

        wheeled.Drive = 1.0;
        plain.Drive = 1.0;

        wheeled.AdvancePhysics(seconds);
        plain.AdvancePhysics(seconds);

        // La rueda mueve la nave de verdad: el cuerpo se desplaza sobre el suelo.
        double travelled = (wheeled.RigidBody.Position - start).Magnitude;
        Assert.True(travelled > 1.0, $"la nave con rueda tiene que rodar; recorrió {travelled} m");

        // El terreno de prueba no es exactamente llano: la pendiente del tramo
        // le resta algo menos de 0,1 m/s en el segundo, así que la comparación
        // con la fórmula de llano lleva una tolerancia explícita.
        Assert.True(System.Math.Abs(wheeled.HorizontalSpeed - acceleration * seconds) < 0.1,
            $"la rueda tiene que imprimir su aceleración: esperaba {acceleration * seconds} m/s y hay {wheeled.HorizontalSpeed} m/s");
        Assert.Equal(FlightMode.Landed, wheeled.Mode);

        // La misma nave sin rueda se queda quieta en el mismo escenario.
        Assert.Equal(0.0, plain.Speed, 9);
        Assert.Equal(0.0, (plain.RigidBody.Position - plainStart).Magnitude, 9);
    }

    [Fact]
    public void AterrizarSinRuedas_SigueQuietoComoAntes()
    {
        var plain = LandedSimulator(TestVessels.SingleStage());

        Assert.Equal(FlightMode.Landed, plain.Mode);
        Assert.Equal(0.0, plain.Speed, 9);

        Vec2d start = plain.RigidBody.Position;

        // Aunque el piloto pida tracción, sin ruedas no hay tracción posible.
        plain.Drive = 1.0;
        plain.AdvancePhysics(10.0);

        Assert.Equal(FlightMode.Landed, plain.Mode);
        Assert.Equal(0.0, plain.Speed, 9);
        Assert.Equal(0.0, (plain.RigidBody.Position - start).Magnitude, 9);
    }

    [Fact]
    public void EnElAire_PedirTraccion_PublicaElMotivo()
    {
        var simulator = AirborneSimulator(WithWheel());

        // En el aire la rueda no se consulta: sin este aviso, pulsar las
        // flechas volando no diría nada.
        Assert.Equal(FlightMode.Physics, simulator.Mode);

        simulator.Drive = 1.0;
        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Equal("la nave tiene que estar apoyada para rodar", simulator.TractionRejection);

        // El pedido no empuja nada: la rueda sólo tracciona con el suelo.
        Assert.Equal(0.0, simulator.HorizontalSpeed, 9);

        // Soltar el mando limpia el motivo en el paso siguiente.
        simulator.Drive = 0.0;
        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Null(simulator.TractionRejection);
    }

    [Fact]
    public void EnElAire_SinRuedas_NoPublicaMotivo()
    {
        var simulator = AirborneSimulator(TestVessels.SingleStage());

        Assert.Equal(FlightMode.Physics, simulator.Mode);

        // Un cohete sin ruedas usa las flechas para girar, no para rodar: no
        // hay queja de un pedido que el jugador nunca hizo.
        simulator.Drive = -1.0;
        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Null(simulator.TractionRejection);
    }

    [Fact]
    public void ApoyadaSinBateria_PublicaElMotivoYAlSoltarSeLimpia()
    {
        var vessel = Cart();
        foreach (var battery in vessel.Parts.Where(p => p.Definition.PowerStorage > 0))
        {
            battery.Power = 0.0;
        }

        var simulator = LandedSimulator(vessel);
        Assert.Equal(FlightMode.Landed, simulator.Mode);

        Vec2d start = simulator.RigidBody.Position;

        simulator.Drive = 1.0;
        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        // El motivo de la rueda sale de Vessel.ApplyTraction; el simulador lo
        // publica tal cual para que la presentación no repita la regla.
        Assert.Equal("la rueda no tiene energía: no hay batería con carga", simulator.TractionRejection);

        // Rechazado el pedido, la nave apoyada no se mueve.
        Assert.Equal(0.0, simulator.Speed, 9);
        Assert.Equal(0.0, (simulator.RigidBody.Position - start).Magnitude, 9);

        // Sin mando no hay rechazo que publicar: el paso siguiente lo limpia.
        simulator.Drive = 0.0;
        simulator.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        Assert.Null(simulator.TractionRejection);
    }

    /// <summary>
    /// La gravedad empuja por la pendiente aunque nadie pida tracción.
    ///
    /// El paso de rodadura sostiene la nave con el suelo, pero en una cuesta la
    /// vertical no es perpendicular al terreno: la componente que la superficie
    /// no absorbe tira pendiente abajo. Acá se ve el tope: el freno de la rueda
    /// tiene tracción de sobra para sostener una cuesta suave y no alcanza para
    /// una empinada, donde la nave se desliza sola.
    /// </summary>
    [Fact]
    public void EnUnaPendiente_LaGravedadEmpujaHaciaAbajo()
    {
        SolarSystem system = Ground(out CelestialBody body, 300.0);

        double gentle = SlopeAt(system, body, 0.0);
        double steepAngle = SteepestAscent(system, body, double.PositiveInfinity, out double steep);

        // El escenario es el que la prueba necesita: una cuesta que el freno
        // sostiene y otra que le gana. La frontera es la pendiente cuya
        // componente de gravedad iguala la desaceleración del freno.
        double standstillLimit = TractionRules.RollingBrake / 9.8;
        Assert.True(gentle < standstillLimit, $"la cuesta suave tiene que quedar bajo el tope; es {gentle}");
        Assert.True(steep > standstillLimit, $"la cuesta empinada tiene que superar el tope; es {steep}");

        // Cuesta empinada, sin pedido de tracción: la nave baja sola. La
        // aceleración es la de la gravedad tangencial menos lo que el freno de
        // la rueda alcanza a retener.
        var sliding = LandedAt(WithWheel(), system, body, steepAngle);
        Assert.Equal(FlightMode.Landed, sliding.Mode);
        Assert.Equal(0.0, sliding.Speed, 9);

        // La gravedad que cuenta es la del punto de apoyo, no la del catálogo:
        // en un cuerpo chico el relieve ya la baja.
        double gravity = sliding.CurrentBody.GravityAt(sliding.RigidBody.Position).Magnitude;
        double gravityAlong = -gravity * System.Math.Sin(System.Math.Atan(steep));

        // En un paso la nave todavía no se movió, así que la pendiente es la
        // misma y la ley se mide exacta: lo que la gravedad empuja pendiente
        // abajo menos lo que el freno de la rueda alcanza a retener.
        double step = FlightSimulator.MaxPhysicsStep;
        sliding.AdvancePhysics(step);

        // HorizontalSpeed signa el avance en el sentido de la tangente positiva,
        // que es cuesta arriba: deslizarse pendiente abajo es una velocidad
        // negativa.
        Assert.Equal((gravityAlong + TractionRules.RollingBrake) * step, sliding.HorizontalSpeed, 9);

        // Y sostenido en el tiempo, el deslizamiento se nota: la nave baja por la
        // ladera en vez de quedarse clavada.
        sliding.AdvancePhysics(2.0);
        Assert.True(sliding.HorizontalSpeed < -1.0,
            $"la nave tiene que deslizarse cuesta abajo; su velocidad es {sliding.HorizontalSpeed} m/s");

        // Cuesta suave con la misma nave y sin pedido: el freno la sostiene. No
        // se desliza, no tiembla y no se hunde: queda exactamente donde apoyó.
        var parked = LandedAt(WithWheel(), system, body, 0.0);
        Vec2d start = parked.RigidBody.Position;

        Assert.Equal(0.0, parked.Speed, 9);
        parked.AdvancePhysics(5.0);

        Assert.Equal(FlightMode.Landed, parked.Mode);
        Assert.Equal(0.0, parked.Speed, 9);
        Assert.Equal(0.0, (parked.RigidBody.Position - start).Magnitude, 9);
    }

    /// <summary>
    /// Con el mismo pedido de tracción, subir una cuesta deja menos velocidad
    /// que ir en llano y bajarla deja más: lo que cambia es la componente
    /// tangencial de la gravedad, que la rueda tiene que vencer para subir.
    /// </summary>
    [Fact]
    public void EnUnaPendiente_LaRuedaNecesitaMasTraccionParaSubir()
    {
        SolarSystem system = Ground(out CelestialBody body, 100_000.0);

        // Se usa la cuesta más empinada del terreno de prueba: cuanto más come
        // la gravedad, más se nota la diferencia con el llano.
        double angle = SteepestAscent(system, body, double.PositiveInfinity, out double slope);

        var uphill = LandedAt(WithWheel(), system, body, angle);
        var downhill = LandedAt(WithWheel(), system, body, angle);

        // La gravedad del punto de apoyo entra dos veces: en la carga que lleva
        // la rueda y en la cuesta que tiene que subir.
        double gravity = uphill.CurrentBody.GravityAt(uphill.RigidBody.Position).Magnitude;

        // Aceleración en llano: la fricción de la rueda sobre la masa, con la
        // carga que le toca con esta gravedad.
        double flat = TractionRules.WheelThrust(
                          PartCatalog.Require("wheel_1x1"),
                          onGround: true,
                          TractionRules.WheelLoad(uphill.RigidBody.Mass, gravity, 1))
                      * MathUtil.G0 / uphill.RigidBody.Mass;

        // Lo que la cuesta le quita al subir y le suma al bajar: la gravedad por
        // el seno del ángulo de la pendiente.
        double gravityAlong = -gravity * System.Math.Sin(System.Math.Atan(slope));

        Assert.True(-gravityAlong > 0.1, $"la cuesta tiene que notarse: la gravedad resta {-gravityAlong} m/s^2");
        Assert.True(flat > 4.0 * -gravityAlong, "el escenario tiene que dejar que la rueda suba: si no, no hay nada que medir");

        // En un paso la nave todavía no se movió: la pendiente es la misma y la
        // ley se mide exacta. La rueda empuja la fricción de su carga y la
        // gravedad le resta la cuesta, en el mismo paso.
        double step = FlightSimulator.MaxPhysicsStep;
        uphill.Drive = 1.0;
        downhill.Drive = -1.0;

        uphill.AdvancePhysics(step);
        downhill.AdvancePhysics(step);

        Assert.Equal((flat + gravityAlong) * step, uphill.HorizontalSpeed, 7);
        Assert.Equal((-flat + gravityAlong) * step, downhill.HorizontalSpeed, 7);

        // Y sostenido en el tiempo, la cuesta se nota en la velocidad: subir
        // deja menos que el llano y bajar deja más.
        const double seconds = 1.0;
        uphill.AdvancePhysics(seconds);
        downhill.AdvancePhysics(seconds);

        double flatSpeed = flat * (step + seconds);

        Assert.True(uphill.HorizontalSpeed < flatSpeed, "subir la cuesta tiene que costar más que el llano");
        Assert.True(-downhill.HorizontalSpeed > flatSpeed, "bajar la cuesta tiene que rendir más que el llano");
    }

    /// <summary>
    /// En llano la rodadura sigue siendo la de antes del cambio: la misma nave
    /// con el mismo pedido sale a la aceleración de la rueda, sin más física
    /// nueva que la componente de gravedad del terreno, que acá es chica.
    /// </summary>
    [Fact]
    public void EnLlano_LaRodaduraNoCambia()
    {
        var simulator = LandedSimulator(WithWheel());
        Assert.Equal(FlightMode.Landed, simulator.Mode);

        // El relieve del cuerpo de prueba no es exactamente plano. La pendiente
        // de partida se mide para dejar constancia de que el punto es casi
        // llano, y la comparación de abajo lleva una tolerancia explícita que
        // cubre su componente de gravedad.
        double slope = SlopeAt(simulator.World, simulator.CurrentBody, 0.0);
        Assert.True(System.Math.Abs(slope) < 0.01, $"la pendiente de partida tiene que ser casi nula; es {slope}");

        const double seconds = 1.0;
        double gravity = simulator.CurrentBody.GravityAt(simulator.RigidBody.Position).Magnitude;
        double load = TractionRules.WheelLoad(simulator.RigidBody.Mass, gravity, 1);
        double acceleration = TractionRules.WheelThrust(PartCatalog.Require("wheel_1x1"), onGround: true, load)
                              * MathUtil.G0 / simulator.RigidBody.Mass;

        simulator.Drive = 1.0;
        simulator.AdvancePhysics(seconds);

        // Sin pendiente digna de ese nombre y con la rueda empujando, la
        // velocidad es aceleración por tiempo. Una pendiente menor que 1 % no
        // llega a mover la marca ni 0,1 m/s en un segundo, y ésa es la
        // tolerancia de la regresión.
        double expected = acceleration * seconds;
        Assert.True(System.Math.Abs(simulator.HorizontalSpeed - expected) < 0.1,
            $"en llano la rodadura no tiene que cambiar: esperaba {expected} m/s y hay {simulator.HorizontalSpeed} m/s");
    }

    /// <summary>
    /// Con tracción de sobra la nave acelera hasta el tope de rodadura y ahí se
    /// queda: no lo esquiva, no lo pasa y no se detiene antes.
    ///
    /// En este cuerpo la rueda de una nave cargada imprime cerca de una
    /// gravedad, así que el tope llega en pocos segundos; se deja rodar veinte
    /// para que un tope ausente ya tuviera que haberse notado. La velocidad se
    /// mide primero acelerando por debajo del tope y después estabilizada, para
    /// que la prueba distinga "llegó al tope" de "nunca llegó".
    /// </summary>
    [Fact]
    public void LaNaveNoSuperaElTopeDeRodadura()
    {
        var simulator = LandedSimulator(WithWheel());
        Assert.Equal(FlightMode.Landed, simulator.Mode);

        simulator.Drive = 1.0;

        double cap = TractionRules.MaxRollingSpeed;

        // Un segundo de rueda: la nave todavía tiene que estar acelerando por
        // debajo del tope. Si ya estuviera en el tope, la estabilización de
        // abajo no probaría que lo alcanza.
        simulator.AdvancePhysics(1.0);
        double accelerating = simulator.HorizontalSpeed;

        Assert.True(accelerating > 1.0,
            $"la rueda tiene que mover la nave bajo el tope; a 1 s tiene {accelerating} m/s");
        Assert.True(accelerating < cap,
            $"a 1 s la nave todavía no tiene que haber llegado al tope; tiene {accelerating} m/s");

        // Y veinte segundos más: converge al tope y se queda ahí. Se mide paso
        // a paso para que no alcance con mirar el final: si el tope no
        // estuviera aplicado, algún paso intermedio ya lo habría pasado.
        double step = FlightSimulator.MaxPhysicsStep;
        double fastest = accelerating;

        for (int i = 0; i < 400; i++)
        {
            simulator.AdvancePhysics(step);
            fastest = System.Math.Max(fastest, simulator.HorizontalSpeed);
        }

        double settled = simulator.HorizontalSpeed;
        const double tolerance = 0.01;

        // Medido: la velocidad estabilizada es el tope.
        Assert.True(System.Math.Abs(settled - cap) < tolerance,
            $"la rodadura tiene que estabilizarse en el tope de {cap} m/s; estabilizó en {settled} m/s");

        // Y no lo pasó en ningún paso intermedio.
        Assert.True(fastest <= cap + tolerance,
            $"la nave no tiene que superar el tope de {cap} m/s; llegó a {fastest} m/s");

        Assert.Equal(FlightMode.Landed, simulator.Mode);
    }

    /// <summary>
    /// El tope es de rodadura, no de vuelo: en el aire la nave conserva su
    /// velocidad aunque pase de largo los 20 m/s y aunque el piloto pida
    /// tracción, que ahí la rueda no puede entregar.
    /// </summary>
    [Fact]
    public void ElTopeNoAfectaAlVuelo()
    {
        var simulator = AirborneAt(WithWheel(), new Vec2d(0.0, 30.0));
        Assert.Equal(FlightMode.Physics, simulator.Mode);

        double cap = TractionRules.MaxRollingSpeed;

        // Pide tracción en el aire: la rueda no empuja, pero el pedido tampoco
        // puede convertirse en un freno de vuelo.
        simulator.Drive = 1.0;
        simulator.AdvancePhysics(1.0);

        // Sigue en el aire, cayendo, y su velocidad tangencial es la de
        // partida: treinta, por encima del tope de rodadura.
        Assert.Equal(FlightMode.Physics, simulator.Mode);
        Assert.True(simulator.VerticalSpeed < 0.0,
            $"la nave tiene que estar cayendo; su velocidad vertical es {simulator.VerticalSpeed} m/s");

        double horizontal = System.Math.Abs(simulator.HorizontalSpeed);

        Assert.True(horizontal > cap,
            $"en el aire el tope de rodadura no frena: la nave tiene que seguir sobre {cap} m/s y va a {horizontal} m/s");

        // La velocidad se conserva: la única diferencia con los 30 m/s de
        // partida es el giro de la vertical al avanzar por la curvatura del
        // cuerpo, que vale milésimas. La tolerancia es explícita.
        Assert.True(System.Math.Abs(horizontal - 30.0) < 0.01,
            $"en el aire la velocidad no tiene que cambiar: esperaba 30 m/s y hay {horizontal} m/s");
    }

    /// <summary>
    /// La tracción es fricción, no un empuje fijo: la misma rueda arrastra más
    /// si lleva encima una nave pesada, porque la carga que reparte es mayor.
    /// </summary>
    [Fact]
    public void LaTraccionCreceConLaCarga()
    {
        var light = WithWheel();
        var heavy = WithWheel();

        // Mismo casco con un tanque más, colgado del tanque que ya tenía: la
        // única diferencia entre las dos naves es el peso.
        heavy.AddPart(PartCatalog.Require("tank_2x4"), -2, 2);

        Assert.True(heavy.TotalMass > light.TotalMass, "el escenario necesita una nave más pesada que la otra");

        double lightLoad = TractionRules.WheelLoad(light.TotalMass, MathUtil.G0, 1);
        double heavyLoad = TractionRules.WheelLoad(heavy.TotalMass, MathUtil.G0, 1);

        TractionResult lightPull = light.ApplyTraction(Body(light), 1.0, onGround: true, 0.05);
        TractionResult heavyPull = heavy.ApplyTraction(Body(heavy), 1.0, onGround: true, 0.05);

        // La carga de la rueda es el peso repartido: la nave pesada le deja más.
        Assert.True(heavyLoad > lightLoad, $"la carga tiene que crecer con el peso: {heavyLoad} tf contra {lightLoad} tf");

        // La misma rueda entrega el coeficiente por la carga que lleva.
        Assert.Equal(TractionRules.FrictionCoefficient * heavyLoad, heavyPull.Thrust, 9);

        // La carga escrita sin pasar por WheelLoad: en este arnés la gravedad es
        // la estándar (G0) y la nave lleva una sola rueda, así que el peso que
        // le toca es exactamente la masa total. Esta es la aserción que fija la
        // magnitud; la de arriba sólo acompaña a la producción y una escala
        // equivocada dentro de WheelLoad la conserva.
        Assert.Equal(heavy.TotalMass * TractionRules.FrictionCoefficient, heavyPull.Thrust, 9);

        Assert.True(heavyPull.Thrust > lightPull.Thrust,
            $"la nave pesada tiene que arrastrar más: {heavyPull.Thrust} tf contra {lightPull.Thrust} tf");

        // Y lo que creció es exactamente la masa: no hay otro número escondido.
        Assert.Equal(heavy.TotalMass / light.TotalMass, heavyPull.Thrust / lightPull.Thrust, 6);
    }

    /// <summary>
    /// La carga de una rueda es el peso repartido, con su valor absoluto. Dos
    /// ruedas sobre un cuerpo de dos gravedades estándar: con 8 t de nave el
    /// peso es 8 × 19,6 / 9,8 = 16 tf y a cada rueda le tocan 8 tf.
    ///
    /// La cuenta está escrita acá y no sale de <see cref="TractionRules.WheelLoad"/>:
    /// una división de más (por <c>wheels * 2</c>) deja la carga a la mitad y
    /// conserva la proporcionalidad, así que sólo el número fijo la delata.
    /// </summary>
    [Fact]
    public void WheelLoad_ConDosRuedas_FijaLaCargaAbsoluta()
    {
        const double mass = 8.0;
        const double gravity = 2.0 * MathUtil.G0;

        double load = TractionRules.WheelLoad(mass, gravity, wheels: 2);

        Assert.Equal(8.0, load, 9);

        // La rueda convierte esa carga en empuje con su coeficiente: el número
        // absoluto sigue siendo el mismo, sin otro factor escondido.
        double thrust = TractionRules.WheelThrust(
            PartCatalog.Require("wheel_1x1"), onGround: true, load);

        Assert.Equal(8.0, thrust, 9);
    }

    /// <summary>
    /// Un vehículo cuyo peso lo lleva entero su rueda rinde igual que antes: con
    /// coeficiente 1 la tracción es su propio peso, que es la constante fija que
    /// declaraba la regla anterior (0,5 t de rueda, 0,5 tf de empuje).
    /// </summary>
    [Fact]
    public void UnVehiculoLigero_RindeIgualQueAntes()
    {
        var vessel = LightCart();

        // El módulo de mando no pesa: la nave entera es la rueda del catálogo.
        Assert.Equal(TractionRules.WheelMass, vessel.TotalMass, 9);

        double load = TractionRules.WheelLoad(vessel.TotalMass, MathUtil.G0, 1);
        Assert.Equal(TractionRules.WheelMass, load, 9);

        TractionResult result = vessel.ApplyTraction(Body(vessel), 1.0, onGround: true, 0.05);

        // La constante anterior era 0,5 tf; con tolerancia explícita, esto es
        // el mismo número, sin tocar el catálogo ni el valor de las piezas.
        Assert.Equal(0.5, result.Thrust, 6);
        Assert.Null(result.Rejection);
    }

    /// <summary>
    /// Sin ruedas unidas no hay tracción que repartir, y el rechazo lo dice con
    /// el mismo texto de siempre: tampoco alcanza con que la pieza exista en el
    /// catálogo o esté puesta pero desprendida.
    /// </summary>
    [Fact]
    public void SinRuedasUnidas_NoHayTraccion()
    {
        var plain = TestVessels.SingleStage();

        TractionResult none = plain.ApplyTraction(Body(plain), 1.0, onGround: true, 0.05);

        Assert.Equal(0.0, none.Thrust, 9);
        Assert.Equal(0.0, none.PowerConsumed, 9);
        Assert.Equal("la nave no tiene ruedas", none.Rejection);

        // La rueda desprendida deja de contar como rueda de la nave.
        var vessel = WithWheel();
        PartInstance wheel = vessel.Parts.Single(p => TractionRules.IsWheel(p.Definition));
        vessel.TryDetach(wheel, DetachCause.Impact);

        Assert.DoesNotContain(vessel.Parts, p => p.Attached && TractionRules.IsWheel(p.Definition));

        TractionResult lost = vessel.ApplyTraction(Body(vessel), 1.0, onGround: true, 0.05);

        Assert.Equal(0.0, lost.Thrust, 9);
        Assert.Equal(0.0, lost.PowerConsumed, 9);
        Assert.Equal("la nave no tiene ruedas", lost.Rejection);
    }

    /// <summary>
    /// La pendiente que usa la física es la derivada del mismo perfil que dibuja
    /// el terreno, y acá se mide sin pasar por la función que se vigila.
    ///
    /// La pendiente está definida como la altura ganada por metro de arco, o sea
    /// <c>dH / d(arco)</c>, y el arco que abarca <c>da</c> radianes mide
    /// <c>radius * da</c>. Con <c>H</c> = <see cref="TerrainGenerator.HeightAtAngle"/>
    /// y un paso <c>h</c> propio:
    ///
    ///     pendiente(a) = (H(a + h) - H(a - h)) / (2 * h * radius)
    ///
    /// El paso de acá es <c>h = 1e-6</c> rad, cien veces más chico que el
    /// <c>1e-4</c> interno de <see cref="TerrainGenerator.SlopeAtAngle"/>, y el
    /// error de truncamiento del cociente central va como <c>h² / 6 * H'''</c>.
    /// La diferencia entre las dos cuentas sobre este perfil, medida con la
    /// aserción apretada al noveno decimal, llega a 5,3e-6 (ángulo 2,1: 0,090866
    /// contra 0,090860, un 5,8e-5 en relativo). La tolerancia de la aserción,
    /// 5e-5, deja casi diez veces de margen sobre esa diferencia y sigue muy por
    /// debajo de lo que mueve una escala: con la pendiente multiplicada por 1,5
    /// el ángulo 0,4 pasa de -0,148 a -0,222, mil cuatrocientas veces la
    /// tolerancia.
    ///
    /// Un valor exacto escrito a mano no existe sin reimplementar el generador:
    /// la altura es una suma de ruido de valor cuyo hash entero de 32 bits hay
    /// que derivar para derivarla, y esa copia sería un oráculo peor que el
    /// original. La diferencia central sobre <c>HeightAtAngle</c> es el oráculo
    /// independiente más honesto disponible, y alcanza para delatar cualquier
    /// factor positivo: escalar la pendiente por 1,5 la separa muy por encima de
    /// la tolerancia.
    /// </summary>
    [Fact]
    public void Pendiente_EsLaDerivadaDelPerfilDelTerreno()
    {
        SolarSystem system = Ground(out CelestialBody body, 300.0);
        TerrainGenerator terrain = system.GetTerrain(body);

        const double h = 1e-6;

        foreach (double angle in new[] { 0.4, 2.1, 5.3 })
        {
            // El radio del arco es el de la superficie en ese ángulo: el mismo
            // que el paso de rodadura le entrega a la pendiente.
            double radius = system.SurfaceRadiusAt(body, angle);

            double expected = (terrain.HeightAtAngle(angle + h) - terrain.HeightAtAngle(angle - h))
                              / (2.0 * h * radius);
            double actual = terrain.SlopeAtAngle(angle, radius);

            // La cuesta tiene que existir: en un tramo llano la igualdad se
            // cumpliría con cero en las dos cuentas y no probaría nada.
            Assert.True(System.Math.Abs(expected) > 0.05,
                $"el ángulo {angle} tiene que tener cuesta; la derivada medida es {expected}");

            Assert.Equal(expected, actual, 4);
        }
    }

    /// <summary>
    /// La normal del terreno es unitaria y perpendicular al perfil, no a la
    /// vertical: en una cuesta la normal se inclina con el terreno.
    ///
    /// La superficie en coordenadas locales es <c>p(a) = (R + H(a)) * radial(a)</c>.
    /// Su derivada respecto del ángulo es
    /// <c>H'(a) * radial + (R + H) * tangente</c>, y dividida por el arco por
    /// radián, <c>R + H</c>, queda en metros por metro
    /// <c>pendiente * radial + tangente</c>: ésa es la tangente del perfil, con
    /// la pendiente medida por diferencia central en esta misma prueba. La
    /// normal evaluada por el núcleo tiene que dar producto escalar cero contra
    /// ese vector y valer 1.
    ///
    /// La mutación que invierte el signo
    /// (<c>radial + tangente * pendiente</c>) deja un vector unitario y todavía
    /// apunta hacia afuera, así que sólo la delata este producto escalar: pasa
    /// de cero a <c>2 * pendiente</c>.
    /// </summary>
    [Fact]
    public void NormalDelTerreno_EsUnitariaYPerpendicularAlPerfil()
    {
        SolarSystem system = Ground(out CelestialBody body, 300.0);
        TerrainGenerator terrain = system.GetTerrain(body);

        const double h = 1e-6;

        foreach (double angle in new[] { 0.4, 2.1, 5.3 })
        {
            double radius = system.SurfaceRadiusAt(body, angle);
            double slope = (terrain.HeightAtAngle(angle + h) - terrain.HeightAtAngle(angle - h))
                           / (2.0 * h * radius);

            Vec2d radial = Vec2d.FromAngle(angle);
            Vec2d profileTangent = radial.Perpendicular + radial * slope;

            Vec2d normal = terrain.NormalAtAngle(angle, radius);

            // Sin cuesta la perpendicularidad se cumpliría por cero y el signo
            // invertido no se notaría.
            Assert.True(System.Math.Abs(slope) > 0.05,
                $"el ángulo {angle} tiene que tener cuesta; la pendiente medida es {slope}");

            Assert.Equal(1.0, normal.Magnitude, 12);

            double dot = Vec2d.Dot(normal, profileTangent);
            Assert.True(System.Math.Abs(dot) < 1e-4,
                $"en el ángulo {angle} la normal tiene que ser perpendicular al perfil; el producto escalar es {dot}");

            // Y apunta hacia afuera del cuerpo, como su nombre promete.
            Assert.True(Vec2d.Dot(normal, radial) > 0.0,
                $"en el ángulo {angle} la normal tiene que apuntar hacia afuera; su componente radial es {Vec2d.Dot(normal, radial)}");
        }
    }
}
