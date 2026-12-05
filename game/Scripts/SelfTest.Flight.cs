using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.World;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public static partial class SelfTest
{
    private static int RunFlightTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        Vessel vessel = DemoRocket.Build();

        double angle = DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 0.5), Vec2d.Zero));

        sim.Launch();
        vessel.SetEngines(true);

        var guidance = new AscentGuidance();
        const double step = 0.02;

        for (int i = 0; i < 60_000 && !guidance.OrbitReached; i++)
        {
            guidance.Update(sim);
            sim.Advance(step);
        }

        var orbit = sim.CurrentOrbit;
        bool ok = guidance.OrbitReached && orbit is not null
                  && orbit.Periapsis > sim.CurrentBody.Radius + 35_000.0;

        GD.Print($"AUTOTEST nave={vessel.Name} piezas={vessel.Parts.Count} " +
                 $"masa={vessel.TotalMass:0.00} deltaV={vessel.DeltaV:0}");
        GD.Print($"AUTOTEST fase={guidance.Phase} etapa={vessel.ActiveStageIndex} " +
                 $"altura={sim.AltitudeAboveSeaLevel:0} velocidad={sim.Speed:0}");

        if (orbit is not null)
        {
            GD.Print($"AUTOTEST apoapsis={orbit.Apoapsis - sim.CurrentBody.Radius:0} " +
                     $"periapsis={orbit.Periapsis - sim.CurrentBody.Radius:0} " +
                     $"periodo={orbit.Period:0}");
        }

        GD.Print(ok ? "AUTOTEST OK" : "AUTOTEST FALLIDO");
        return ok ? 0 : 1;
    }

    /// <summary>
    /// Planifica una maniobra sobre una orbita circular y comprueba que la
    /// orbita resultante suba el apoapsis. Verifica el camino que usa el mapa.
    /// </summary>
    private static int RunNodeTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var vessel = DemoRocket.Build();

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);
        vessel.SetEngines(true);

        ConicOrbit orbit = sim.CurrentOrbit!;
        double nodeTime = orbit.NextTimeAtTrueAnomaly(sim.Time, System.Math.PI);
        var node = new ManoeuvreNode(orbit, nodeTime, 400, 0);

        bool ok = node.ResultingOrbit is not null
                  && node.ResultingOrbit.Apoapsis > orbit.Apoapsis;

        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);

        GD.Print($"NODETEST dv={node.TotalDeltaV:0} " +
                 $"apoapsis_antes={orbit.Apoapsis - earth.Radius:0} " +
                 $"apoapsis_despues={node.ResultingOrbit?.Apoapsis - earth.Radius:0} " +
                 $"quema={burn:0.0}s en {node.TimeUntil(sim.Time):0}s");
        GD.Print(ok ? "NODETEST OK" : "NODETEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Planifica una transferencia Tierra-Luna por el mismo camino que usa el
    /// mapa: destinos que orbitan el cuerpo actual y Hohmann contra ellos.
    /// </summary>
    private static int RunTransferTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");
        Vessel vessel = DemoRocket.Build();

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);

        var candidates = system.Bodies.Where(b => b.Parent == earth).ToList();
        TransferPlan? plan = TransferPlanner.TryHohmann(
            sim.CurrentOrbit!,
            moon.Orbit!,
            earth.Mass,
            sim.Time);

        bool ok = plan is not null
                  && plan.HasWindow
                  && plan.DepartureDeltaV > 0
                  && candidates.Contains(moon);

        GD.Print($"TRANSFERTEST destinos={candidates.Count} " +
                 $"dv={plan?.TotalDeltaV:0} salida={plan?.DepartureDeltaV:0} " +
                 $"viaje_h={plan?.TransferTime / 3600.0:0.0} " +
                 $"espera_h={plan?.WaitTime(sim.Time) / 3600.0:0.0}");
        GD.Print(ok ? "TRANSFERTEST OK" : "TRANSFERTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Planifica un nodo y lo ejecuta con el piloto automatico, comprobando que
    /// la orbita real termine donde decia el plan. Es el circuito completo del
    /// mapa: planificar, ejecutar y verificar.
    /// </summary>
    private static int RunBurnTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        Vessel vessel = DemoRocket.Build();
        vessel.SetEngines(true);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);

        ConicOrbit orbit = sim.CurrentOrbit!;
        double nodeTime = orbit.NextTimeAtTrueAnomaly(sim.Time, System.Math.PI);
        var node = new ManoeuvreNode(orbit, nodeTime, 150, 0);

        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);
        var pilot = new BurnAutopilot(node, burn);

        const double step = 0.02;
        for (int i = 0; i < 120_000 && !pilot.IsFinished; i++)
        {
            pilot.Update(sim);
            sim.Advance(step);
        }

        ConicOrbit? actual = sim.CurrentOrbit;
        double plannedApoapsis = node.ResultingOrbit?.Apoapsis ?? 0;
        double realApoapsis = actual?.Apoapsis ?? 0;
        double error = plannedApoapsis > 0 ? System.Math.Abs(realApoapsis - plannedApoapsis) / plannedApoapsis : 1;

        bool ok = pilot.Phase == BurnPhase.Done && error < 0.02;

        GD.Print($"BURNTEST fase={pilot.Phase} aplicado={pilot.ExecutedDeltaV:0}/{node.TotalDeltaV:0} m/s " +
                 $"apoapsis_plan={plannedApoapsis - earth.Radius:0} apoapsis_real={realApoapsis - earth.Radius:0} " +
                 $"error={error:P2}");
        GD.Print(ok ? "BURNTEST OK" : "BURNTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Aborto de lanzamiento por el camino real de la escena: una nave con la
    /// torre de escape montada sobre la capsula y la etapa del motor abajo,
    /// despegada por el simulador y abortada con
    /// <see cref="FlightSimulator.Abort"/>.
    ///
    /// Comprueba lo que la suite del nucleo no ve desde la escena: que la nave
    /// que arma el juego con la misma API de piezas que el editor se pueda
    /// abortar, que cada pieza desprendida quede como escombro con cuerpo
    /// propio, que los motores queden apagados, que lo que sobrevuela sea la
    /// capsula, que el escape le de la velocidad de separacion del catalogo en
    /// el eje del morro y que el segundo intento se rechace con motivo sin
    /// tocar nada.
    /// </summary>
    private static int RunAbortTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        // Monetapa con torre de escape: Hawk abajo, tanque 2x4, capsula de 2x2
        // y la torre de 1x2 apoyada en su cara superior.
        var vessel = new Vessel("Aborto");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 8);

        double angle = DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 0.5), Vec2d.Zero));

        // El mismo par de llamadas que la tecla Enter de la escena: despegar y
        // encender los motores. El aborto tiene que apagarlos.
        sim.Launch();
        vessel.SetEngines(true);

        PartInstance capsule = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        int attachedBefore = vessel.Parts.Count(p => p.Attached);
        bool towerBefore = AbortRules.HasEscapeSystem(vessel);
        double thrustBefore = vessel.ActiveThrust;

        // La velocidad antes del aborto: lo que gane la capsula es el impulso
        // del escape medido en el cuerpo rigido, no el numero que informa la
        // regla.
        Vec2d velocityBeforeAbort = sim.RigidBody.Velocity;
        AbortResult abort = sim.Abort();
        Vec2d gained = sim.RigidBody.Velocity - velocityBeforeAbort;

        // Un solo cuerpo propio por pieza suelta: la torre, el tanque y el
        // motor. Lo unico que queda unido es la capsula.
        bool accepted = abort.Aborted && abort.Rejection is null;
        bool debrisOk = sim.Debris.Count == abort.Detached.Count
                        && sim.Debris.Count == attachedBefore - 1
                        && sim.Debris.All(d => !d.Part.Attached && d.Body.Mass > 0);
        bool enginesOff = vessel.ActiveThrust <= 1e-9
                          && vessel.Parts.Where(p => p.Definition.IsEngine).All(p => !p.EngineOn);
        bool capsuleOnly = capsule.Attached
                           && vessel.Parts.Count(p => p.Attached) == 1
                           && System.Math.Abs(sim.RigidBody.Mass - capsule.Definition.DryMass) < 1e-9;

        // El impulso del escape, con el numero escrito a mano: la torre del
        // catalogo declara 1,5 t secas y la referencia guarda un tercio de eso
        // como grano, 0,5 t, que a 40 m/s de velocidad de escape efectiva son
        // 20 t*m/s; sobre la capsula de 4 t son 5 m/s. La cifra es fija y no
        // una expresion que lea AbortRules.EscapeImpulse ni abort.EscapeDeltaV:
        // esos son la constante que la regla implementa, y derivarla de ellos
        // moveria los dos lados de la igualdad. Se mide en el cuerpo rigido y
        // se exige en el eje del morro, que es donde el vuelo la aplica.
        const double expectedEscapeDeltaV = 5.0;
        double alongNose = MathUtil.NormalizeAngle(
            gained.AngleRadians - (sim.RigidBody.Angle + System.Math.PI / 2.0));
        bool escapeOk = System.Math.Abs(gained.Magnitude - expectedEscapeDeltaV) < 1e-6
                        && System.Math.Abs(alongNose) < 1e-6;

        int debrisAfterFirst = sim.Debris.Count;
        double massAfterFirst = sim.RigidBody.Mass;

        // El uso unico se deduce de la estructura: la torre sigue en la lista
        // pero ya no esta unida, asi que el segundo intento no puede separar.
        AbortResult second = sim.Abort();

        bool rejected = !second.Aborted
                        && second.Detached.Count == 0
                        && !string.IsNullOrWhiteSpace(second.Rejection)
                        && sim.Debris.Count == debrisAfterFirst
                        && System.Math.Abs(sim.RigidBody.Mass - massAfterFirst) < 1e-9;

        bool ok = towerBefore && thrustBefore > 0
                  && accepted && debrisOk && enginesOff && capsuleOnly && escapeOk && rejected;

        GD.Print($"ABORTTEST torre={towerBefore} piezas_unidas={attachedBefore}->{vessel.Parts.Count(p => p.Attached)} " +
                 $"sueltas={abort.Detached.Count} escombros={sim.Debris.Count} " +
                 $"masa={sim.RigidBody.Mass:0.00}/{massAfterFirst:0.00} " +
                 $"empuje={thrustBefore:0.0}->{vessel.ActiveThrust:0.0} " +
                 $"escape={gained.Magnitude:0.00}/{expectedEscapeDeltaV:0.00} m/s");
        GD.Print($"ABORTTEST segundo_aborto={second.Aborted} sueltas={second.Detached.Count} " +
                 $"motivo=\"{second.Rejection}\"");
        GD.Print(ok ? "ABORTTEST OK" : "ABORTTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Actividad extravehicular por el camino real de la escena: la nave se
    /// apoya en la Luna con el simulador, el tripulante sale con
    /// <see cref="EvaRules.Exit"/> y se mueve con las mismas llamadas que hacen
    /// las teclas W y A en <see cref="Main"/>.
    ///
    /// Comprueba lo que la suite del nucleo no ve desde el juego: que el
    /// tripulante que arma la escena pueda salir de una nave apoyada, que el
    /// empuje de la mochila lo despegue, que el giro lo oriente, que ambos
    /// gasten la mochila al ritmo declarado contra un consumo escrito a mano,
    /// que la cuerda de la escotilla corte el reingreso pasado su limite y que
    /// con la mochila vacia el empuje se rechace con motivo en vez de moverlo
    /// en silencio.
    ///
    /// La salida es en la Luna y no en la Tierra porque
    /// <see cref="EvaRules.ThrustAcceleration"/> no vence la gravedad terrestre:
    /// en la Tierra el tripulante quedaria apoyado y no habria traslacion ni
    /// giro que medir, porque el suelo detiene la actitud. En la Luna el empuje
    /// supera a la gravedad y la mochila puede hacer lo que la regla promete.
    /// </summary>
    private static int RunEvaTest()
    {
        const double frame = 0.02;
        const int liftSteps = 120;   // 2,4 s de empuje, como tener W apretada
        const int turnSteps = 100;   // 2 s de giro, como tener A apretada

        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        var vessel = new Vessel("Eva");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        // La Luna no tiene mar, asi que el angulo cero es suelo firme. Ademas
        // deja el "arriba" del tripulante en el eje X del mundo, que es hacia
        // donde mira al salir (Angle = 0), asi que W empuja radialmente hacia
        // afuera y no contra el suelo.
        const double angle = 0.0;
        double terrain = system.TerrainHeightAt(moon, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(0, Vec2d.FromAngle(angle, moon.Radius + terrain + 0.5), Vec2d.Zero));

        // Se la deja caer: el descenso y el contacto son del simulador, no de la
        // prueba. Sin aterrizar no se abre la escotilla.
        for (int i = 0; i < 400 && sim.Mode != FlightMode.Landed; i++)
        {
            sim.AdvancePhysics(frame);
        }

        bool landed = sim.Mode == FlightMode.Landed;

        // La tripulacion se crea igual que en la escena: una plaza por capacidad.
        CrewRoster roster = CrewRoster.Of(vessel);
        int capacity = vessel.Parts.Where(part => part.Attached)
            .Sum(part => part.Definition.CrewCapacity);

        for (int i = 0; i < capacity; i++)
        {
            roster.Add(new CrewMember($"Tripulante {i + 1}"));
        }

        CrewMember? member = roster.Members.FirstOrDefault();

        if (member is null)
        {
            GD.Print("EVATEST FALLIDO: la nave no tiene tripulacion");
            return 1;
        }

        bool exited = EvaRules.Exit(sim, member) && member.State == CrewState.OnEva;

        Vec2d start = member.Position;
        double startAngle = member.Angle;
        double startPropellant = member.Propellant;

        // W: empuje en el eje en que mira, exactamente como DriveEva.
        for (int i = 0; i < liftSteps; i++)
        {
            Vec2d direction = Vec2d.FromAngle(member.Angle);
            EvaRules.Thrust(member, direction, frame, out _);
            EvaRules.Advance(member, sim, frame);
        }

        // A: giro, tambien como DriveEva, con el mismo avance entre medio.
        for (int i = 0; i < turnSteps; i++)
        {
            EvaRules.Torque(member, 1.0, frame, out _);
            EvaRules.Advance(member, sim, frame);
        }

        double displacement = (member.Position - start).Magnitude;
        double turned = MathUtil.NormalizeAngle(member.Angle - startAngle);
        double burned = startPropellant - member.Propellant;

        // El consumo esperado, escrito a mano: 120 pasos de empuje a 5 unidades
        // por segundo y 100 pasos de giro a 3, con pasos de 0,02 s, son
        // (5 x 120 + 3 x 100) x 0,02 = 18 unidades. No se deriva de
        // EvaRules.PropellantBurnRate ni de TorquePropellantBurnRate: son las
        // constantes que la regla implementa, y con ellas en los dos lados de la
        // igualdad cambiar el ritmo mueve el consumo y el esperado juntos.
        const double expectedBurn = 18.0;

        // La cuerda de la escotilla: CanReturn acepta a 3 m o menos. A 1,76 m
        // la escotilla lo acepta; pasado el limite el reingreso se corta con
        // motivo y Return no lo mueve ni lo devuelve adentro.
        bool hatchOk = EvaRules.TryGetHatchPosition(sim, out Vec2d hatch);
        double distanceNear = hatchOk ? (member.Position - hatch).Magnitude : double.NaN;
        bool nearOk = hatchOk
                      && EvaRules.CanReturn(sim, member, out string nearReason)
                      && nearReason.Length == 0;

        // Se aleja de la escotilla por la misma puerta que el jugador, el empuje
        // de la mochila, en la direccion radial: 2 m/s² vencen la gravedad
        // lunar de 1,42 m/s², asi que con unos segundos de empuje pasa el
        // limite de 3 m con margen. El tope de pasos es un seguro, no la
        // condicion: si no llegara, la asercion de la distancia falla.
        const int awaySteps = 400;
        const double awayLimit = 4.0;
        int away = 0;
        while (away < awaySteps)
        {
            if (!EvaRules.TryGetHatchPosition(sim, out Vec2d fromHatch)
                || (member.Position - fromHatch).Magnitude > awayLimit)
            {
                break;
            }

            Vec2d outward = member.Position.Normalized;

            if (outward == Vec2d.Zero)
            {
                break;
            }

            EvaRules.Thrust(member, outward, frame, out _);
            EvaRules.Advance(member, sim, frame);
            away++;
        }

        double distanceFar = hatchOk ? (member.Position - hatch).Magnitude : double.NaN;
        Vec2d positionFar = member.Position;
        bool acceptsFar = EvaRules.CanReturn(sim, member, out string farReason);

        // El rechazo no toca al tripulante: sigue afuera y en el mismo lugar.
        bool returnRejected = !acceptsFar
                              && !string.IsNullOrWhiteSpace(farReason)
                              && !EvaRules.Return(sim, member)
                              && member.State == CrewState.OnEva
                              && (member.Position - positionFar).Magnitude < 1e-12;

        bool ropeOk = nearOk && distanceFar > 3.5 && returnRejected;

        // Se agota la mochila empujando, no vaciandola a mano: asi se agota por
        // la misma puerta que usa el jugador.
        int drainSteps = 0;
        while (member.HasPropellant && drainSteps < 10_000)
        {
            EvaRules.Thrust(member, Vec2d.FromAngle(member.Angle), frame, out _);
            EvaRules.Advance(member, sim, frame);
            drainSteps++;
        }

        Vec2d velocityAtEmpty = member.Velocity;
        double afterEmpty = EvaRules.Thrust(
            member,
            Vec2d.FromAngle(member.Angle),
            frame,
            out string reason);

        // "agotado" informa el resultado del empuje posterior, igual que
        // segundo_aborto informa el del segundo aborto: con la mochila vacia
        // tiene que ser falso y el motivo explicar por que.
        bool pushedWhenEmpty = afterEmpty > 0.0;
        bool empty = !member.HasPropellant && member.Propellant <= 0.0;
        bool rejected = empty
                        && !pushedWhenEmpty
                        && !string.IsNullOrWhiteSpace(reason)
                        && (member.Velocity - velocityAtEmpty).Magnitude < 1e-12
                        && member.Propellant <= 0.0;

        bool moved = displacement > 0.5;
        bool turnedOk = System.Math.Abs(turned) > 0.5;
        bool burnedOk = System.Math.Abs(burned - expectedBurn) < 1e-6;

        bool ok = landed && exited && moved && turnedOk && burnedOk && ropeOk && rejected;

        GD.Print($"EVATEST cuerpo={sim.CurrentBody.CodeName} salida={exited} " +
                 $"propelente={startPropellant:0.0}->{member.Propellant:0.0} " +
                 $"giro={turned:0.000} desplazamiento={displacement:0.000} " +
                 $"consumo={burned:0.00}/{expectedBurn:0.00}");
        GD.Print($"EVATEST cuerda cerca={distanceNear:0.000} m lejos={distanceFar:0.000} m " +
                 $"vuelve_cerca={nearOk} vuelve_lejos={acceptsFar} motivo=\"{farReason}\"");
        GD.Print($"EVATEST agotado={pushedWhenEmpty} motivo=\"{reason}\"");
        GD.Print(ok ? "EVATEST OK" : "EVATEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Nave del autotest mixto: un solo diseño que lleva las nueve mecánicas
    /// nuevas, armado con la misma API de piezas que usa el editor.
    ///
    /// - Pila central de dos celdas de ancho: motor Hawk, tanque 2×4, separador,
    ///   cápsula y torre de escape encima.
    /// - Booster sólido debajo del motor, casi sobre el eje: su centro queda a
    ///   pocos centímetros del centro de masa (el pod ligero lo corre un poco),
    ///   así el empuje despega la nave en vez de hacerla girar.
    /// - Pod a la izquierda: rueda y tubería colgadas del motor, batería del
    ///   tanque, aleta del tanque y globo del separador.
    ///
    /// La batería no es una de las mecánicas, pero la rueda de este núcleo es
    /// eléctrica (<see cref="TractionRules"/>) y sin batería con carga no
    /// tracciona: dejarla afuera convertiría la prueba de la rueda en la prueba
    /// de la falta de energía.
    /// </summary>
    private static Vessel BuildMixedVessel()
    {
        var vessel = new Vessel("Mixta");

        // Pila central, de abajo hacia arriba.
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);         // 2×2
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);           // 2×4
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);      // separador
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);      // 2×2
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 9); // torre 1×2

        // Booster debajo del motor, centrado en la pila.
        vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 0.5, -2);

        // Pod izquierdo, colgado de la pila central.
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), -1, 1);       // toca el motor
        vessel.AddPart(PartCatalog.Require("fuel_pipe_1x1"), -1, 0);   // motor y rueda
        vessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 2);     // tanque y rueda
        vessel.AddPart(PartCatalog.Require("fin_small"), -1, 4);       // tanque
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), -2, 6);     // separador y aleta

        return vessel;
    }

    /// <summary>
    /// Una sola nave que ejercita las mecánicas nuevas del juego real, en el
    /// orden en que se usarían en un vuelo: el booster enciende y no se apaga,
    /// la rueda rueda con contacto, el globo sustenta con aire, la aleta genera
    /// par, la tubería está montada sin romper el drenaje, el combustible pasa de
    /// la etapa activa a la de arriba con O, el aborto desprende y empuja, y lo
    /// que queda de la nave sigue volando.
    ///
    /// Cada mecánica tiene su prueba aislada en la suite del núcleo. Esta
    /// comprueba lo que ninguna de ellas ve: que convivan en un mismo diseño
    /// armado por la escena y que el simulador las integre en el mismo vuelo sin
    /// que la nave se desarme por su cuenta.
    ///
    /// El aborto va al final a propósito: separa la cápsula, así que después de
    /// él la nave es la cápsula y lo que se comprueba es que siga volando. Antes
    /// del aborto se verifica que la nave entera haya llegado intacta hasta ahí.
    /// </summary>
    private static int RunMixedTest()
    {
        const double step = 0.02;

        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        Vessel vessel = BuildMixedVessel();

        // Un punto seco y la nave apoyada justo en el radio de la superficie: el
        // primer paso resuelve el contacto por el mismo camino que un descenso,
        // sin dañar ninguna pieza. La nave lleva la velocidad del suelo, que es
        // la misma con la que el modelo mueve el aire: quieta respecto del
        // terreno, no quieta respecto del cuerpo que gira (item 562).
        double angle = DryAngle(system, earth);
        double surface = earth.Radius + system.TerrainHeightAt(earth, angle);
        Vec2d parked = Vec2d.FromAngle(angle, surface);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, parked, GroundVelocity(earth, parked)));

        // La actitud del lanzamiento real: el morro mira radialmente hacia
        // afuera. Sin esto el empuje, que va en el eje local +Y, sale de costado.
        sim.RigidBody.Angle = angle - System.Math.PI / 2.0;

        sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        bool landed = sim.Mode == FlightMode.Landed;
        bool structureOk = vessel.Validate().IsValid;
        int attachedStart = vessel.Parts.Count(p => p.Attached);

        PartInstance engine = vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");
        PartInstance booster = vessel.Parts.Single(p => p.Definition.Id == "booster_solid_1x2");
        PartInstance wheel = vessel.Parts.Single(p => p.Definition.Id == "wheel_1x1");
        PartInstance balloon = vessel.Parts.Single(p => p.Definition.Id == "balloon_2x2");
        PartInstance fin = vessel.Parts.Single(p => p.Definition.Id == "fin_small");
        PartInstance pipe = vessel.Parts.Single(p => p.Definition.Id == "fuel_pipe_1x1");

        GD.Print($"MIXEDTEST nave={vessel.Name} piezas={vessel.Parts.Count} unidas={attachedStart} " +
                 $"masa={vessel.TotalMass:0.00} valida={structureOk} apoyada={landed}");

        // 1. Booster: enciende una sola vez y el pedido de apagado no lo apaga.
        vessel.SetEngines(true);
        bool ignited = BoosterRules.Ignited(booster) && BoosterRules.IsBurning(booster);
        double boosterThrust = BoosterRules.Thrust(booster);
        bool boosterInStage = booster.StageIndex == vessel.ActiveStageIndex;
        bool liquidOn = engine.EngineOn;
        double boosterFuelStart = booster.Fuel;

        vessel.SetEngines(false);
        bool keepsBurning = BoosterRules.IsBurning(booster) && BoosterRules.Thrust(booster) > 0.0;
        bool liquidObeyed = !engine.EngineOn;

        bool boosterOk = ignited && boosterThrust > 0.0 && boosterInStage
                         && keepsBurning && liquidObeyed && liquidOn;

        GD.Print($"MIXEDTEST 1 booster encendido={ignited} empuje={boosterThrust:0.0} " +
                 $"etapa={booster.StageIndex}/{vessel.ActiveStageIndex} " +
                 $"sigue_quemando={keepsBurning} liquido_obedecio={liquidObeyed} ok={boosterOk}");

        // 2. Rueda: rueda con contacto y no tracciona sin él. Se rueda en el
        // suelo antes de despegar, que es la única forma de tener contacto.
        sim.Drive = 1.0;
        for (int i = 0; i < 150; i++)
        {
            sim.AdvancePhysics(step);
        }

        double rolled = System.Math.Abs(sim.HorizontalSpeed);
        sim.Drive = 0.0;

        // La sonda directa no deja fuerza acumulada para el paso siguiente.
        TractionResult noContact = vessel.ApplyTraction(sim.RigidBody, 1.0, onGround: false, step);
        TractionResult contact = vessel.ApplyTraction(sim.RigidBody, 1.0, onGround: true, step);
        sim.RigidBody.ClearForces();

        bool wheelIsPart = TractionRules.IsWheel(wheel.Definition) && wheel.Attached;
        bool wheelOk = wheelIsPart
                       && rolled > 0.1
                       && noContact.Thrust == 0.0 && noContact.PowerConsumed == 0.0
                       && !string.IsNullOrWhiteSpace(noContact.Rejection)
                       && contact.Thrust > 0.0 && contact.PowerConsumed > 0.0
                       && contact.Rejection is null;

        GD.Print($"MIXEDTEST 2 rueda rodado={rolled:0.000} m/s traccion_contacto={contact.Thrust:0.00} tf " +
                 $"sin_contacto={noContact.Thrust:0.00} motivo=\"{noContact.Rejection}\" ok={wheelOk}");

        // 3. El vuelo: el booster empuja de verdad y sigue empujando aunque el
        // piloto pida apagarlo. El líquido queda en cero: lo que sube es el
        // booster, no el acelerador.
        double altitudeStart = sim.AltitudeAboveSeaLevel;
        sim.Launch();

        for (int i = 0; i < 200 && sim.Mode == FlightMode.Physics; i++)
        {
            sim.Throttle = 0.0;
            sim.AdvancePhysics(step);
        }

        double climbed = sim.AltitudeAboveSeaLevel - altitudeStart;
        double speedBeforeCut = sim.VerticalSpeed;
        bool climbs = sim.Mode == FlightMode.Physics && climbed > 10.0 && speedBeforeCut > 2.0;
        bool burnsFuel = boosterFuelStart - booster.Fuel > 0.5;

        // Pedido de apagado en el aire, con el booster todavía ardiendo: el
        // observable es el cambio de velocidad del tramo sin la gravedad. Si el
        // booster se hubiera apagado, ese cambio sería cero.
        vessel.SetEngines(false);
        Vec2d velocityAtCut = sim.RigidBody.Velocity;
        Vec2d gravityAtCut = earth.GravityAt(sim.RigidBody.Position);
        for (int i = 0; i < 25; i++)
        {
            sim.AdvancePhysics(step);
        }

        Vec2d sustained = sim.RigidBody.Velocity - velocityAtCut - gravityAtCut * 0.5;
        bool pushesAfterCut = BoosterRules.IsBurning(booster) && sustained.Magnitude > 1.0;
        boosterOk = boosterOk && climbs && burnsFuel && pushesAfterCut;

        GD.Print($"MIXEDTEST 1b booster subida={climbed:0.0} m velocidad={speedBeforeCut:0.0} m/s " +
                 $"carga={boosterFuelStart:0.00}->{booster.Fuel:0.00} t " +
                 $"empuje_tras_apagar={sustained.Magnitude:0.0} m/s empuja={pushesAfterCut}");

        // 4. Globo: sustenta con la densidad del aire del simulador y gasta gas
        // mientras lo hace. En el vacío no empuja y no gasta.
        Vec2d up = sim.RigidBody.Position.Normalized;
        double density = sim.AirDensity;
        double gravity = earth.GravityAt(sim.RigidBody.Position).Magnitude;
        Vec2d lift = BalloonRules.Force(vessel, up, density, gravity);

        bool sustains = BalloonRules.Sustains(balloon, density) && lift.Magnitude > 0.0;
        bool emptyInVacuum = BalloonRules.Force(vessel, up, 0.0, gravity) == Vec2d.Zero
                             && BalloonRules.Lift(balloon, 0.0, gravity) == 0.0
                             && BalloonRules.Consume(vessel, 0.0, gravity, step) == 0.0;

        double gasStart = BalloonRules.RemainingGas(balloon);
        for (int i = 0; i < 50; i++)
        {
            sim.AdvancePhysics(step);
        }

        double gasSpent = gasStart - BalloonRules.RemainingGas(balloon);
        bool balloonOk = balloon.Attached && sustains && emptyInVacuum && gasSpent > 0.5;

        GD.Print($"MIXEDTEST 3 globo densidad={density:0.0000} sustentacion={lift.Magnitude:0.0} kN " +
                 $"gas={gasStart:0.0}->{BalloonRules.RemainingGas(balloon):0.0} s vacio={emptyInVacuum} ok={balloonOk}");

        // 5. Aleta: genera par con densidad y ninguno en el vacío.
        density = sim.AirDensity;
        double airspeed = sim.Speed;
        double finTorque = ControlSurfaceRules.Torque(vessel, density, airspeed, 1.0);

        bool finHasAir = fin.Attached
                         && finTorque > 0.0
                         && ControlSurfaceRules.Torque(vessel, density, airspeed, 0.0) == 0.0;
        bool finInVacuum = ControlSurfaceRules.Torque(vessel, 0.0, airspeed, 1.0) == 0.0;

        // El par contra el vuelo: dos pasos idénticos salvo el eje de giro. La
        // diferencia de velocidad angular entre los dos es lo que aportó la
        // aleta, sin el par del booster descentrado ni el del arrastre.
        // Se nombra el tipo completo: Godot también tiene un RigidBody2D.
        Ors.Core.Physics.RigidBody2D body = sim.RigidBody;
        Vec2d savedPosition = body.Position;
        Vec2d savedVelocity = body.Velocity;
        double savedAngle = body.Angle;
        double savedSpin = body.AngularVelocity;
        double inertia = body.Inertia;

        sim.TurnAxis = 0.0;
        sim.AdvancePhysics(step);
        double spinWithout = body.AngularVelocity - savedSpin;

        body.Position = savedPosition;
        body.Velocity = savedVelocity;
        body.Angle = savedAngle;
        body.AngularVelocity = savedSpin;

        sim.TurnAxis = 1.0;
        sim.AdvancePhysics(step);
        double spinWith = body.AngularVelocity - savedSpin;
        sim.TurnAxis = 0.0;

        double finSpin = spinWith - spinWithout;
        // La sonda es el par, no la velocidad angular sola: desde el item 383 la
        // pieza de mando tambien gira, y ese par entra en los dos pasos pero
        // solo cuando el eje no es cero, asi que no se cancela en la resta.
        double partSpin = ControlTorqueRules.Torque(vessel, inertia, 1.0) / inertia * step;
        double expectedSpin = partSpin + finTorque / inertia * step;
        bool finTurns = finSpin > 0.0
                        && expectedSpin > 0.0
                        && System.Math.Abs(finSpin - expectedSpin) <= expectedSpin * 0.05;

        bool finOk = finHasAir && finInVacuum && finTurns;

        GD.Print($"MIXEDTEST 4 aleta par={finTorque:0.000} kNm giro={finSpin:0.000000} " +
                 $"esperado={expectedSpin:0.000000} vacio={finInVacuum} ok={finOk}");

        // 6. Tubería: está montada, no agrega tanques fuera de alcance y el
        // drenaje del motor líquido sigue funcionando igual.
        bool pipeMounted = pipe.Attached && FuelPipeRules.IsPipe(pipe.Definition);
        bool noExtraTanks = FuelPipeRules.ReachableThroughPipes(vessel, engine).Count == 0;

        double tankFuelStart = tank.Fuel;
        double fuelMassStart = vessel.FuelMass;
        bool reachableFuel = vessel.HasReachableFuel;

        vessel.SetEngines(true);
        sim.Throttle = 1.0;
        for (int i = 0; i < 50; i++)
        {
            sim.AdvancePhysics(step);
        }

        sim.Throttle = 0.0;
        vessel.SetEngines(false);

        double drained = tankFuelStart - tank.Fuel;
        bool pipeOk = pipeMounted && noExtraTanks && reachableFuel
                      && drained > 0.1 && vessel.FuelMass < fuelMassStart;

        GD.Print($"MIXEDTEST 5 tuberia montada={pipeMounted} tanques_extra={noExtraTanks} " +
                 $"tanque={tankFuelStart:0.00}->{tank.Fuel:0.00} t ok={pipeOk}");

        // 5b. Trasvase entre los tanques de la misma nave: la tecla O pasa a la
        // etapa de arriba lo que quedo en la activa, que es la que se pierde al
        // separar. Se miden las cuatro cosas que el jugador ve: cuanto paso, que
        // el tanque de abajo entrego el hueco exacto del de arriba, que la masa
        // total no cambio y que el centro de masa subio con el combustible. La
        // segunda pulsacion se rechaza con el tanque de arriba lleno y no toca
        // ninguna cantidad.
        var pumpVessel = new Vessel("Trasvase");
        pumpVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        pumpVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        pumpVessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        PartInstance upperTank = pumpVessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 7);
        pumpVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 9);

        PartInstance lowerTank = pumpVessel.Parts.Single(p => p.Definition.Id == "tank_2x4");
        upperTank.SetAmount(ResourceId.Fuel, 0.0);
        pumpVessel.RecalculateMassProperties();

        double pumpLowerStart = lowerTank.Fuel;
        double pumpUpperStart = upperTank.Fuel;
        double pumpMassStart = pumpVessel.TotalMass;
        double pumpCenterStart = pumpVessel.CenterOfMass.Y;
        double pumpExpected = System.Math.Min(pumpLowerStart, upperTank.Definition.FuelCapacity);

        TransferResult pump = Main.PumpActiveStageUp(pumpVessel);
        TransferResult pumpAgain = Main.PumpActiveStageUp(pumpVessel);

        bool pumpMoves = pump.Rejection is null
                         && System.Math.Abs(pump.Moved - pumpExpected) < 1e-9
                         && System.Math.Abs(lowerTank.Fuel - (pumpLowerStart - pumpExpected)) < 1e-9
                         && System.Math.Abs(upperTank.Fuel - (pumpUpperStart + pumpExpected)) < 1e-9;
        bool pumpMassKept = System.Math.Abs(pumpVessel.TotalMass - pumpMassStart) < 1e-9
                            && pumpVessel.CenterOfMass.Y > pumpCenterStart;
        bool pumpRefusesFull = pumpAgain.Moved == 0.0
                               && pumpAgain.Rejection == "El destino ya está lleno."
                               && System.Math.Abs(lowerTank.Fuel - (pumpLowerStart - pumpExpected)) < 1e-9
                               && System.Math.Abs(upperTank.Fuel - (pumpUpperStart + pumpExpected)) < 1e-9;

        bool pumpOk = pumpMoves && pumpMassKept && pumpRefusesFull;

        GD.Print($"MIXEDTEST 5b trasvase etapa={pumpVessel.ActiveStageIndex} " +
                 $"movido={pump.Moved:0.00}/{pumpExpected:0.00} t " +
                 $"abajo={pumpLowerStart:0.00}->{lowerTank.Fuel:0.00} t " +
                 $"arriba={pumpUpperStart:0.00}->{upperTank.Fuel:0.00} t " +
                 $"masa={pumpMassStart:0.00}->{pumpVessel.TotalMass:0.00} t " +
                 $"centro={pumpCenterStart:0.000}->{pumpVessel.CenterOfMass.Y:0.000} m " +
                 $"segunda=\"{pumpAgain.Rejection}\" ok={pumpOk}");

        // 5c. El limite del trasvase en la nave de la partida rapida, con el
        // numero: los tanques nacen llenos (PartInstance arma cada recurso a su
        // capacidad), asi que en la Demo el O no tiene hueco a donde pasar nada
        // ni en el lanzamiento ni a mitad del ascenso, y despues de separar ya
        // no queda etapa arriba. Se miden esos tres momentos y se cuenta en
        // cuantos hace algo; despues se comprueba que con hueco arriba si
        // trasvasa, que es lo que documenta el MANUAL. No es un defecto que se
        // arregle eligiendo la otra direccion: bajar el combustible a la etapa
        // activa lo deja en la etapa que se descarta y, como esa bajada abre
        // hueco arriba, la pulsacion siguiente lo devuelve: la tecla quedaria
        // invertible y el trasvase no conservaria nada.
        Vessel demoLimit = DemoRocket.Build();

        PartInstance demoUpper = demoLimit.Parts
            .First(p => p.Definition.Id == "tank_2x4" && p.StageIndex > demoLimit.ActiveStageIndex);
        double demoActiveStart = demoLimit.Parts
            .Where(p => p.StageIndex == demoLimit.ActiveStageIndex)
            .Sum(p => p.Amount(ResourceId.Fuel));
        bool demoStartsFull = System.Math.Abs(
            demoUpper.Amount(ResourceId.Fuel) - demoUpper.Definition.FuelCapacity) < 1e-9;

        TransferResult demoTapLaunch = Main.PumpActiveStageUp(demoLimit);

        // A mitad de la quema de la etapa activa: abajo queda la mitad y arriba
        // sigue lleno, que es el estado real de la nave cuando el jugador prueba
        // la tecla pensando en conservar lo que le queda.
        foreach (PartInstance baked in demoLimit.Parts
                     .Where(p => p.StageIndex == demoLimit.ActiveStageIndex
                                 && p.Definition.ResourceCapacity(ResourceId.Fuel) > 0))
        {
            baked.SetAmount(ResourceId.Fuel, baked.Definition.ResourceCapacity(ResourceId.Fuel) / 2.0);
        }

        demoLimit.RecalculateMassProperties();

        double demoActiveHalf = demoLimit.Parts
            .Where(p => p.StageIndex == demoLimit.ActiveStageIndex)
            .Sum(p => p.Amount(ResourceId.Fuel));
        double demoUpperHalfStart = demoUpper.Amount(ResourceId.Fuel);

        TransferResult demoTapBurned = Main.PumpActiveStageUp(demoLimit);

        double demoActiveAfter = demoLimit.Parts
            .Where(p => p.StageIndex == demoLimit.ActiveStageIndex)
            .Sum(p => p.Amount(ResourceId.Fuel));
        bool demoBurnedKept = System.Math.Abs(demoUpper.Amount(ResourceId.Fuel) - demoUpperHalfStart) < 1e-9
                              && System.Math.Abs(demoActiveAfter - demoActiveHalf) < 1e-9;

        // Tercer momento: separada la primera etapa, la de arriba es la activa y
        // no queda ninguna por encima.
        Vessel demoSingle = DemoRocket.Build();
        StageSeparation demoSeparation = demoSingle.SeparateStage();
        TransferResult demoTapSingle = Main.PumpActiveStageUp(demoSingle);

        int demoMoves = (demoTapLaunch.Moved > 0 ? 1 : 0)
                        + (demoTapBurned.Moved > 0 ? 1 : 0)
                        + (demoTapSingle.Moved > 0 ? 1 : 0);

        // Con hueco arriba la tecla trabaja: la etapa de arriba a la mitad deja
        // entrar lo que se le pide, y es el caso que el MANUAL describe.
        Vessel demoRoom = DemoRocket.Build();
        PartInstance demoRoomUpper = demoRoom.Parts
            .First(p => p.Definition.Id == "tank_2x4" && p.StageIndex > demoRoom.ActiveStageIndex);
        demoRoomUpper.SetAmount(ResourceId.Fuel, demoRoomUpper.Definition.FuelCapacity / 2.0);
        demoRoom.RecalculateMassProperties();

        double demoRoomFree = demoRoomUpper.Definition.FuelCapacity - demoRoomUpper.Amount(ResourceId.Fuel);
        double demoRoomSource = demoRoom.Parts
            .Where(p => p.StageIndex == demoRoom.ActiveStageIndex)
            .Max(p => p.Amount(ResourceId.Fuel));
        TransferResult demoRoomTap = Main.PumpActiveStageUp(demoRoom);

        double demoRoomExpected = System.Math.Min(demoRoomSource, demoRoomFree);
        bool demoRoomMoves = demoRoomTap.Rejection is null
                             && demoRoomExpected > 0.0
                             && System.Math.Abs(demoRoomTap.Moved - demoRoomExpected) < 1e-9
                             && System.Math.Abs(demoRoomUpper.Amount(ResourceId.Fuel)
                                 - (demoRoomUpper.Definition.FuelCapacity / 2.0 + demoRoomExpected)) < 1e-9;

        bool pumpLimitOk = demoStartsFull
                           && demoMoves == 0
                           && demoTapLaunch.Moved == 0.0
                           && demoTapLaunch.Rejection == "El destino ya está lleno."
                           && demoTapBurned.Moved == 0.0
                           && demoTapBurned.Rejection == "El destino ya está lleno."
                           && demoBurnedKept
                           && demoSeparation.Separated
                           && demoTapSingle.Moved == 0.0
                           && demoTapSingle.Rejection == "no hay un tanque arriba de la etapa activa"
                           && demoRoomMoves;

        GD.Print($"MIXEDTEST 5c trasvase_demo arriba={demoUpper.Definition.FuelCapacity:0.00} t " +
                 $"nace_lleno={demoStartsFull} activa={demoActiveStart:0.00} t " +
                 $"lanzamiento=0,00 \"{demoTapLaunch.Rejection}\" " +
                 $"quemada=\"{demoTapBurned.Rejection}\" activa={demoActiveHalf:0.00}->{demoActiveAfter:0.00} t " +
                 $"separada=\"{demoTapSingle.Rejection}\" hace_algo={demoMoves}/3 " +
                 $"con_hueco={demoRoomTap.Moved:0.00}/{demoRoomExpected:0.00} t ok={pumpLimitOk}");

        // 7. Aborto: desprende la etapa, deja la cápsula y aplica el impulso de
        // la torre en el eje del morro.
        int attachedBeforeAbort = vessel.Parts.Count(p => p.Attached);
        int debrisBeforeAbort = sim.Debris.Count;
        bool intact = attachedBeforeAbort == attachedStart && debrisBeforeAbort == 0;

        Vec2d velocityBeforeAbort = sim.RigidBody.Velocity;
        AbortResult abort = sim.Abort();
        Vec2d gained = sim.RigidBody.Velocity - velocityBeforeAbort;
        double alongNose = MathUtil.NormalizeAngle(
            gained.AngleRadians - (sim.RigidBody.Angle + System.Math.PI / 2.0));

        bool aborted = abort.Aborted && abort.Rejection is null;
        bool detachedOk = abort.Detached.Count == attachedBeforeAbort - 1
                          && sim.Debris.Count == debrisBeforeAbort + abort.Detached.Count
                          && abort.Detached.All(p => !p.Attached)
                          && abort.Detached.All(p => p.Definition.Id != "capsule_small");
        bool escapeOk = abort.EscapeDeltaV > 0.0
                        && System.Math.Abs(gained.Magnitude - abort.EscapeDeltaV) < 1e-6
                        && System.Math.Abs(alongNose) < 1e-6;
        bool abortOk = intact && aborted && detachedOk && escapeOk;

        GD.Print($"MIXEDTEST 6 aborto intacta={intact} unidas={attachedBeforeAbort}->{vessel.Parts.Count(p => p.Attached)} " +
                 $"sueltas={abort.Detached.Count} escombros={sim.Debris.Count} " +
                 $"impulso={gained.Magnitude:0.00}/{abort.EscapeDeltaV:0.00} m/s ok={abortOk}");

        // 8. Lo que queda sigue volando: no explota, no se calienta de más y no
        // pierde más piezas que las que se llevó el aborto.
        int debrisAfterAbort = sim.Debris.Count;
        double altitudeAfterAbort = sim.AltitudeAboveSeaLevel;
        for (int i = 0; i < 75 && sim.Mode == FlightMode.Physics; i++)
        {
            sim.AdvancePhysics(step);
        }

        bool flying = sim.Mode == FlightMode.Physics
                      && sim.OverheatedPart is null
                      && vessel.Parts.Count(p => p.Attached) == 1
                      && vessel.Parts.Any(p => p.Attached && p.Definition.Category == PartCategory.Command)
                      && sim.Debris.Count == debrisAfterAbort
                      && sim.AltitudeAboveSeaLevel > 10.0
                      && sim.Speed > 1.0;

        GD.Print($"MIXEDTEST 7 vuelo modo={sim.Mode} altura={altitudeAfterAbort:0}->{sim.AltitudeAboveSeaLevel:0} m " +
                 $"velocidad={sim.Speed:0.0} m/s escombros={sim.Debris.Count} ok={flying}");

        // 9. RCS traslacional: la flecha vertical del jugador deja el eje en +Y
        // local y el paso del simulador empuja en el morro. Se cobra propelente y
        // bateria, y la nave se desplaza sin girar. La nave va a 200 km con el
        // morro en +Y del mundo, que ahi es tangente: la gravedad no entra en la
        // medicion del eje empujado.
        var rcsVessel = new Vessel("RCS");
        rcsVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        rcsVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        rcsVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        rcsVessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);
        rcsVessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);

        var rcsSim = new FlightSimulator(
            system,
            rcsVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));

        int rcsSteps = 25;
        double rcsMass = rcsVessel.TotalMass;
        double rcsFuelStart = rcsVessel.FuelMass;
        double rcsPowerStart = rcsVessel.PowerStored;
        Vec2d rcsStartPosition = rcsSim.RigidBody.Position;

        rcsSim.TranslationAxis = Vec2d.Up;

        for (int i = 0; i < rcsSteps; i++)
        {
            rcsSim.AdvancePhysics(step);
        }

        double rcsSeconds = rcsSteps * step;
        double rcsGain = rcsSim.RigidBody.Velocity.Y;
        double rcsMoved = rcsSim.RigidBody.Position.Y - rcsStartPosition.Y;
        double rcsFuelBurned = rcsFuelStart - rcsVessel.FuelMass;
        double rcsPowerBurned = rcsPowerStart - rcsVessel.PowerStored;

        // Soltar la flecha cierra las valvulas: el paso siguiente no cobra
        // propelente y la bateria deja de bajar.
        rcsSim.TranslationAxis = Vec2d.Zero;
        double fuelHeld = rcsVessel.FuelMass;
        double powerHeld = rcsVessel.PowerStored;
        rcsSim.AdvancePhysics(step);
        bool rcsReleased = System.Math.Abs(rcsVessel.FuelMass - fuelHeld) < 1e-12
                           && rcsVessel.PowerStored >= powerHeld - 1e-12;

        // Un propulsor de 1,5 t de empuje durante medio segundo. La velocidad se
        // compara con la formula exacta; el desplazamiento, con la continua al
        // 5 %, porque la suma del paso discreto cae uno o dos por ciento arriba.
        double rcsExpectedGain = 1.5 * MathUtil.G0 * rcsSeconds / rcsMass;
        double rcsExpectedMoved = 0.5 * 1.5 * MathUtil.G0 / rcsMass * rcsSeconds * rcsSeconds;

        bool rcsThrusts = rcsGain > 0.0
                          && System.Math.Abs(rcsGain - rcsExpectedGain) <= rcsExpectedGain * 0.02
                          && rcsMoved > rcsExpectedMoved * 0.95
                          && rcsMoved < rcsExpectedMoved * 1.05;
        bool rcsDrains = rcsFuelBurned > 0.0 && rcsPowerBurned > 0.0;
        bool rcsSteady = System.Math.Abs(rcsSim.RigidBody.AngularVelocity) < 1e-12;
        bool rcsOk = rcsThrusts && rcsDrains && rcsSteady && rcsReleased;

        GD.Print($"MIXEDTEST 8 rcs empuje={rcsGain:0.000}/{rcsExpectedGain:0.000} m/s " +
                 $"desplazamiento={rcsMoved:0.000}/{rcsExpectedMoved:0.000} m " +
                 $"combustible={rcsFuelBurned:0.0000} t bateria={rcsPowerBurned:0.00} " +
                 $"giro={rcsSim.RigidBody.AngularVelocity:0.000000} suelta={rcsReleased} ok={rcsOk}");

        // 10. RCS lateral: la misma via del jugador (Shift + flecha derecha)
        // arma el eje +X local y el paso del simulador empuja de costado. La
        // nave va a 200 km con el morro girado 90 grados, asi el costado derecho
        // apunta al +Y del mundo, que ahi es tangente: la gravedad no entra en
        // la medicion. El pedido cobra propelente y bateria y no gira la nave;
        // sin propulsor, el mismo pedido no mueve nada.
        Vec2d lateralAxis = Main.ManualTranslation(forward: false, backward: false, left: false, right: true);
        bool lateralMaps = lateralAxis == Vec2d.Right;

        // PRESERVE: sin Shift la rueda sigue leyendo las mismas dos flechas, y
        // con Shift no recibe pedido: esa pulsacion es del RCS lateral.
        bool driveKept = Main.ManualDrive(shiftHeld: false, left: true, right: false) == -1.0
                         && Main.ManualDrive(shiftHeld: false, left: false, right: true) == 1.0
                         && Main.ManualDrive(shiftHeld: false, left: false, right: false) == 0.0
                         && Main.ManualDrive(shiftHeld: true, left: true, right: true) == 0.0;

        const int lateralSteps = 25;
        const double lateralAngle = System.Math.PI / 2.0;
        FlightSimulator lateralSim = RcsProbe(system, earth, "RCS lateral", withThrusters: true);
        FlightSimulator lateralIdle = RcsProbe(system, earth, "RCS lateral quieta", withThrusters: true);
        FlightSimulator bareSim = RcsProbe(system, earth, "RCS sin propulsores", withThrusters: false);
        FlightSimulator bareIdle = RcsProbe(system, earth, "RCS sin propulsores quieta", withThrusters: false);

        foreach (FlightSimulator probe in new[] { lateralSim, lateralIdle, bareSim, bareIdle })
        {
            probe.RigidBody.Angle = lateralAngle;
        }

        double lateralMass = lateralSim.Vessel.TotalMass;
        double lateralFuelStart = lateralSim.Vessel.FuelMass;
        double lateralPowerStart = lateralSim.Vessel.PowerStored;
        double bareFuelStart = bareSim.Vessel.FuelMass;
        Vec2d lateralStart = lateralSim.RigidBody.Position;
        Vec2d lateralIdleStart = lateralIdle.RigidBody.Position;

        // Las dos naves que piden el eje lo reciben por el punto unico de la
        // escena, que es el mismo que escribe las flechas del jugador.
        double lateralThrottle = 0.0;
        double lateralTurn = 0.0;
        double lateralDrive = 0.0;
        Vec2d lateralCommand = lateralAxis;
        Main.ApplyManualAxes(
            lateralSim, handsAway: false, ref lateralThrottle, ref lateralTurn, ref lateralDrive, ref lateralCommand);
        Vec2d bareCommand = lateralAxis;
        Main.ApplyManualAxes(
            bareSim, handsAway: false, ref lateralThrottle, ref lateralTurn, ref lateralDrive, ref bareCommand);

        for (int i = 0; i < lateralSteps; i++)
        {
            lateralSim.AdvancePhysics(step);
            lateralIdle.AdvancePhysics(step);
            bareSim.AdvancePhysics(step);
            bareIdle.AdvancePhysics(step);
        }

        double lateralSeconds = lateralSteps * step;
        Vec2d lateralPush = lateralSim.RigidBody.Velocity - lateralIdle.RigidBody.Velocity;
        double lateralMoved = (lateralSim.RigidBody.Position - lateralStart).Y
                              - (lateralIdle.RigidBody.Position - lateralIdleStart).Y;
        double lateralFuelBurned = lateralFuelStart - lateralSim.Vessel.FuelMass;
        double lateralPowerBurned = lateralPowerStart - lateralSim.Vessel.PowerStored;

        // El mismo propulsor de 1,5 t durante medio segundo, con el gasto.
        double lateralExpectedGain = 1.5 * MathUtil.G0 * lateralSeconds / lateralMass;
        double lateralExpectedMoved = 0.5 * 1.5 * MathUtil.G0 / lateralMass * lateralSeconds * lateralSeconds;

        bool lateralThrusts = System.Math.Abs(lateralPush.X) < 1e-6
                              && lateralPush.Y > 0.0
                              && System.Math.Abs(lateralPush.Y - lateralExpectedGain) <= lateralExpectedGain * 0.02
                              && lateralMoved > lateralExpectedMoved * 0.95
                              && lateralMoved < lateralExpectedMoved * 1.05;
        bool lateralDrains = lateralFuelBurned > 0.0 && lateralPowerBurned > 0.0;
        bool lateralSteady = System.Math.Abs(lateralSim.RigidBody.AngularVelocity) < 1e-12;

        Vec2d barePush = bareSim.RigidBody.Velocity - bareIdle.RigidBody.Velocity;
        double bareFuelBurned = bareFuelStart - bareSim.Vessel.FuelMass;

        // El pedido llego a la nave y aun asi no la movio: lo que falta es el
        // propulsor, no la tecla.
        bool lateralNeedsThrusters = bareSim.TranslationAxis.Magnitude > 0.0
                                     && barePush.Magnitude < 1e-9
                                     && bareFuelBurned < 1e-12;

        // La sonda de teclas usa el mismo singleton que _Process. El motor
        // acumula los eventos hasta el flush, asi que sin el las teclas
        // inyectadas no aparecen y la comprobacion no probaria nada: lo que se
        // mide es que Shift y la flecha se lean a la vez, que es la condicion
        // que arma la combinacion en vuelo.
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, Pressed = true, ShiftPressed = true });
        Input.FlushBufferedEvents();
        bool shiftHeld = Input.IsKeyPressed(Key.Shift) && Input.IsKeyPressed(Key.Right);

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, Pressed = false });
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, Pressed = false });
        Input.FlushBufferedEvents();
        bool shiftReleased = !Input.IsKeyPressed(Key.Shift) && !Input.IsKeyPressed(Key.Right);

        bool keyCombination = shiftHeld && shiftReleased;

        bool lateralOk = lateralMaps && driveKept && lateralThrusts && lateralDrains
                         && lateralSteady && lateralNeedsThrusters && keyCombination;

        GD.Print($"MIXEDTEST 9 rcs lateral eje={lateralAxis.X:0}/{lateralAxis.Y:0} mapa={lateralMaps} " +
                 $"teclas={keyCombination} rueda={driveKept} " +
                 $"empuje={lateralPush.X:0.000000},{lateralPush.Y:0.000}/{lateralExpectedGain:0.000} m/s " +
                 $"desplazamiento={lateralMoved:0.000}/{lateralExpectedMoved:0.000} m " +
                 $"combustible={lateralFuelBurned:0.0000} t bateria={lateralPowerBurned:0.00} " +
                 $"giro={lateralSim.RigidBody.AngularVelocity:0.000000} " +
                 $"sin_propulsores={barePush.Magnitude:0.000000} m/s ok={lateralOk}");

        // 11. La escala de tiempo tiene una tecla por sentido. Se aprietan las
        // mismas teclas que despacha _UnhandledInput: dos subidas dejan la
        // escala en x3, que es el tercer escalon de fisica; una bajada tiene que
        // dejarla en x2 y no en x1, que es lo que hace R; y en el piso, bajar no
        // mueve nada. Antes de esta unidad Decrease existia en el nucleo y no
        // tenia llamador, asi que la bajada se quedaba en x3.
        var warpProbe = new TimeWarpController();
        bool warpUpHandled = Main.ApplyTimeWarpKey(warpProbe, Key.T);
        Main.ApplyTimeWarpKey(warpProbe, Key.T);
        int warpTopIndex = warpProbe.Index;
        double warpTopSpeed = warpProbe.Speed;
        bool warpDownHandled = Main.ApplyTimeWarpKey(warpProbe, Key.Comma);
        int warpDownIndex = warpProbe.Index;
        double warpDownSpeed = warpProbe.Speed;
        Main.ApplyTimeWarpKey(warpProbe, Key.R);
        int warpRealIndex = warpProbe.Index;
        Main.ApplyTimeWarpKey(warpProbe, Key.Comma);
        int warpFloorIndex = warpProbe.Index;
        bool warpOtherKey = !Main.ApplyTimeWarpKey(warpProbe, Key.Z);

        bool warpOk = warpUpHandled && warpDownHandled
                      && warpTopIndex == 2 && System.Math.Abs(warpTopSpeed - 3.0) < 1e-9
                      && warpDownIndex == 1 && System.Math.Abs(warpDownSpeed - 2.0) < 1e-9
                      && warpRealIndex == 0 && warpFloorIndex == 0
                      && warpOtherKey;

        GD.Print($"MIXEDTEST 10 tiempo sube={warpTopIndex}/{warpTopSpeed:0} " +
                 $"baja={warpDownIndex}/{warpDownSpeed:0} real={warpRealIndex} " +
                 $"piso={warpFloorIndex} otra_tecla={warpOtherKey} ok={warpOk}");

        // 12. Teclas del flujo principal. Las cinco mas usadas por el jugador
        // (Esc, Tab, X, G y H) se aprietan por la misma tabla que despacha
        // _UnhandledInput, asi que ninguna puede quedar sin llamador ni cambiar
        // de efecto sin que esta prueba lo note. Cada tabla se mide por lo que
        // devuelve y por el aviso que deja, que es lo que el jugador ve.
        // Esc: abre y cierra la pausa, y ninguna otra tecla la toca.
        bool pauseHandled = Main.ApplyPauseKey(Key.Escape, paused: false, out bool pausedNow);
        bool resumeHandled = Main.ApplyPauseKey(Key.Escape, paused: true, out bool resumedNow);
        bool pauseOtherKey = !Main.ApplyPauseKey(Key.F2, paused: false, out bool pauseUntouched);

        bool pauseOk = pauseHandled && pausedNow
                       && resumeHandled && !resumedNow
                       && pauseOtherKey && !pauseUntouched;

        // Tab: recorre los hijos del cuerpo actual en el orden del sistema solar
        // (Tierra: Luna y despues el asteroide cercano) y vuelve a "sin
        // destino". Un cuerpo sin hijos lo dice con su nombre.
        CelestialBody moon = system.Require("Moon");
        var targetVessel = DemoRocket.Build();
        var targetSim = new FlightSimulator(
            system,
            targetVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        targetSim.SetOrbit(100_000);

        var earthTargets = system.Bodies.Where(body => body.Parent == earth).ToList();

        bool targetHandled = Main.ApplyTargetKey(
            Key.Tab, targetSim, null, out CelestialBody? firstTarget, out string firstTargetMessage);
        bool targetNext = Main.ApplyTargetKey(
            Key.Tab, targetSim, firstTarget, out CelestialBody? secondTarget, out string secondTargetMessage);
        bool targetWrap = Main.ApplyTargetKey(
            Key.Tab, targetSim, secondTarget, out CelestialBody? wrappedTarget, out string wrapMessage);
        bool targetOtherKey = !Main.ApplyTargetKey(
            Key.X, targetSim, firstTarget, out CelestialBody? keptTarget, out _);

        var moonTargetVessel = DemoRocket.Build();
        var moonTargetSim = new FlightSimulator(
            system,
            moonTargetVessel,
            moon,
            new OrbitalState(0, new Vec2d(moon.Radius + 100_000.0, 0), Vec2d.Zero));
        moonTargetSim.SetOrbit(100_000);

        bool childlessHandled = Main.ApplyTargetKey(
            Key.Tab, moonTargetSim, null, out CelestialBody? childlessTarget, out string childlessMessage);

        bool targetOk = targetHandled && ReferenceEquals(firstTarget, earthTargets[0])
                        && firstTargetMessage.Length == 0
                        && targetNext && ReferenceEquals(secondTarget, earthTargets[1])
                        && secondTargetMessage.Length == 0
                        && targetWrap && wrappedTarget is null
                        && wrapMessage == "Sin destino seleccionado."
                        && targetOtherKey && ReferenceEquals(keptTarget, firstTarget)
                        && childlessHandled && childlessTarget is null
                        && childlessMessage == "Luna no tiene destinos en orbita.";

        // X: enciende el motor y entrega el piloto de la quema; sin nodo o sin
        // motor avisa y no entrega nada.
        var nodeVessel = DemoRocket.Build();
        var nodeSim = new FlightSimulator(
            system,
            nodeVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        nodeSim.SetOrbit(100_000);

        ConicOrbit nodeOrbit = nodeSim.CurrentOrbit!;
        double nodeTime = nodeOrbit.NextTimeAtTrueAnomaly(nodeSim.Time, System.Math.PI);
        var keyNode = new ManoeuvreNode(nodeOrbit, nodeTime, 400, 0);

        nodeVessel.SetEngines(false);

        bool nodeHandled = Main.ApplyManoeuvreKey(
            Key.X, nodeSim, nodeVessel, keyNode, out BurnAutopilot? nodePilot, out string nodeMessage);
        bool nodeEngines = nodeVessel.Parts.Any(part => part.Attached && part.EngineOn);
        bool noNodeHandled = Main.ApplyManoeuvreKey(
            Key.X, nodeSim, nodeVessel, null, out BurnAutopilot? noNodePilot, out string noNodeMessage);
        bool nodeOtherKey = !Main.ApplyManoeuvreKey(
            Key.B, nodeSim, nodeVessel, keyNode, out BurnAutopilot? otherNodePilot, out _);

        var dryVessel = new Vessel("Nodo sin motor");
        dryVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        dryVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
        var drySim = new FlightSimulator(
            system,
            dryVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        drySim.SetOrbit(100_000);

        ConicOrbit dryOrbit = drySim.CurrentOrbit!;
        double dryTime = dryOrbit.NextTimeAtTrueAnomaly(drySim.Time, System.Math.PI);
        var dryNode = new ManoeuvreNode(dryOrbit, dryTime, 400, 0);

        bool dryHandled = Main.ApplyManoeuvreKey(
            Key.X, drySim, dryVessel, dryNode, out BurnAutopilot? dryPilot, out string dryMessage);

        bool nodeOk = nodeHandled && nodePilot is not null
                      && nodeMessage.StartsWith("Ejecutando 400 m/s") && nodeEngines
                      && noNodeHandled && noNodePilot is null
                      && noNodeMessage == "No hay ningun nodo planificado (N para crear uno)."
                      && nodeOtherKey && otherNodePilot is null
                      && dryHandled && dryPilot is null
                      && dryMessage == "Sin motor en la etapa activa no hay quema posible.";

        // G: arranca la transferencia con destino y plan, y rechaza con motivo
        // cuando falta el destino o la orbita.
        TransferPlan? moonPlan = TransferPlanner.TryHohmann(
            targetSim.CurrentOrbit!, moon.Orbit!, earth.Mass, targetSim.Time);

        var groundVessel = DemoRocket.Build();
        double groundAngle = DryAngle(system, earth);
        Vec2d groundPosition = Vec2d.FromAngle(
            groundAngle, earth.Radius + system.TerrainHeightAt(earth, groundAngle));
        var groundSim = new FlightSimulator(
            system,
            groundVessel,
            earth,
            new OrbitalState(0, groundPosition, GroundVelocity(earth, groundPosition)));
        groundSim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        bool noTargetHandled = Main.ApplyTransferKey(
            Key.G, targetSim, targetVessel, null, null, out TransferAutopilot? noTargetPilot, out string noTargetMessage);
        bool groundHandled = Main.ApplyTransferKey(
            Key.G, groundSim, groundVessel, moon, moonPlan, out TransferAutopilot? groundPilot, out string groundMessage);
        bool transferHandled = Main.ApplyTransferKey(
            Key.G, targetSim, targetVessel, moon, moonPlan, out TransferAutopilot? transferPilot, out string transferMessage);
        bool transferOtherKey = !Main.ApplyTransferKey(
            Key.X, targetSim, targetVessel, moon, moonPlan, out TransferAutopilot? otherTransferPilot, out _);

        bool transferOk = noTargetHandled && noTargetPilot is null
                          && noTargetMessage == "Elegi un destino con Tab y estate en orbita para transferir."
                          && groundSim.Mode == FlightMode.Landed
                          && groundHandled && groundPilot is null
                          && groundMessage == "Hace falta estar en orbita para transferir."
                          && transferHandled && transferPilot is not null
                          && transferMessage == "Transferencia a Luna iniciada."
                          && transferOtherKey && otherTransferPilot is null;

        // H: saca al tripulante y lo vuelve a meter, con el mismo aviso que ve
        // el jugador. Sin tripulacion lo dice y no saca a nadie.
        var evaKeyVessel = new Vessel("Eva tecla");
        evaKeyVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        const double evaKeyAngle = 0.0;
        var evaKeySim = new FlightSimulator(
            system,
            evaKeyVessel,
            moon,
            new OrbitalState(
                0,
                Vec2d.FromAngle(evaKeyAngle, moon.Radius + system.TerrainHeightAt(moon, evaKeyAngle) + 0.5),
                Vec2d.Zero));

        for (int i = 0; i < 400 && evaKeySim.Mode != FlightMode.Landed; i++)
        {
            evaKeySim.AdvancePhysics(step);
        }

        CrewRoster evaKeyRoster = CrewRoster.Of(evaKeyVessel);
        evaKeyRoster.Add(new CrewMember("Tripulante 1"));

        bool evaHandled = Main.ApplyEvaKey(
            Key.H, evaKeySim, evaKeyVessel, out bool evaExited, out string evaExitMessage);
        bool evaOutside = evaKeyRoster.Outside is not null;
        bool evaBackHandled = Main.ApplyEvaKey(
            Key.H, evaKeySim, evaKeyVessel, out bool evaBackExited, out string evaBackMessage);
        bool evaInside = evaKeyRoster.Outside is null;
        bool evaOtherKey = !Main.ApplyEvaKey(Key.G, evaKeySim, evaKeyVessel, out _, out _);
        // Mismo mando tras reabrir el vuelo: salir en H, guardar la EVA
        // y comprobar que el viaje de vuelta sólo se produce en su escotilla.
        bool evaSecondExit = Main.ApplyEvaKey(Key.H, evaKeySim, evaKeyVessel,
            out bool evaSecondExited, out _);
        var evaSavedMember = evaKeyRoster.Outside;
        if (evaSavedMember is not null)
        {
            evaSavedMember.ConsumeOxygen(7);
            evaSavedMember.ConsumePropellant(5);
        }
        var reopenedEva = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(evaKeySim)), system);
        var reopenedRoster = CrewRoster.Of(reopenedEva.Vessel);
        var reopenedMember = reopenedRoster.Outside;
        bool evaReopened = evaSecondExit && evaSecondExited && reopenedMember is not null
            && reopenedMember.OxygenSeconds == evaSavedMember?.OxygenSeconds
            && reopenedMember.Propellant == evaSavedMember?.Propellant;
        var emptyCrewVessel = new Vessel("Sin tripulacion");
        emptyCrewVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var emptyCrewSim = new FlightSimulator(
            system,
            emptyCrewVessel,
            moon,
            new OrbitalState(
                0,
                Vec2d.FromAngle(evaKeyAngle, moon.Radius + system.TerrainHeightAt(moon, evaKeyAngle)),
                Vec2d.Zero));

        bool emptyEvaHandled = Main.ApplyEvaKey(
            Key.H, emptyCrewSim, emptyCrewVessel, out bool emptyEvaExited, out string emptyEvaMessage);

        var reopenedFleet = new VesselFleet(system);
        reopenedFleet.Adopt(reopenedEva);
        reopenedFleet.Adopt(emptyCrewSim);
        var focusedNeighbor = Main.CycleFleetToNext(reopenedFleet, reopenedEva);
        bool evaNeighborHandled = Main.ApplyEvaKey(Key.H, focusedNeighbor, focusedNeighbor.Vessel,
            out bool evaNeighborExited, out _);
        var focusedOwner = Main.CycleFleetToNext(reopenedFleet, focusedNeighbor);
        bool evaFocusIsolated = focusedNeighbor == emptyCrewSim && focusedOwner == reopenedEva
            && evaNeighborHandled && !evaNeighborExited && reopenedRoster.Outside == reopenedMember;
        bool evaReopenedHandled = Main.ApplyEvaKey(Key.H, focusedOwner, focusedOwner.Vessel,
            out bool evaReopenedExited, out string evaReopenedMessage);
        bool evaReopenedBack = evaReopenedHandled && !evaReopenedExited
            && reopenedRoster.Outside is null && reopenedMember?.State == CrewState.Inside
            && evaReopenedMessage == "Tripulante 1 volvio a bordo.";

        bool evaOk = evaHandled && evaExited && evaOutside
                     && evaExitMessage == "Tripulante 1 salio de la nave."
                     && evaBackHandled && !evaBackExited && evaInside
                     && evaBackMessage == "Tripulante 1 volvio a bordo."
                     && evaOtherKey
                     && evaReopened && evaFocusIsolated && evaReopenedBack
                     && emptyEvaHandled && !emptyEvaExited
                     && emptyEvaMessage == "No queda tripulacion a bordo.";

        bool keysOk = pauseOk && targetOk && nodeOk && transferOk && evaOk;

        GD.Print($"MIXEDTEST EVA GUARDADA reapertura={evaReopened} foco={evaFocusIsolated} regreso={evaReopenedBack}");
        GD.Print($"MIXEDTEST 11 teclas pausa={pauseOk} destino={targetOk} " +
                 $"ejecutar={nodeOk} transferir={transferOk} eva={evaOk} ok={keysOk}");
        GD.Print($"MIXEDTEST 11a destino={firstTarget?.CodeName}->{secondTarget?.CodeName}->" +
                 $"{wrappedTarget?.CodeName ?? "ninguno"} aviso=\"{wrapMessage}\" sin_hijos=\"{childlessMessage}\"");
        GD.Print($"MIXEDTEST 11b ejecutar aviso=\"{nodeMessage}\" motor={nodeEngines} " +
                 $"sin_nodo=\"{noNodeMessage}\" sin_motor=\"{dryMessage}\"");
        GD.Print($"MIXEDTEST 11c transferir aviso=\"{transferMessage}\" " +
                 $"sin_destino=\"{noTargetMessage}\" en_suelo=\"{groundMessage}\"");
        GD.Print($"MIXEDTEST 11d eva sale=\"{evaExitMessage}\" vuelve=\"{evaBackMessage}\" " +
                 $"sin_tripulacion=\"{emptyEvaMessage}\"");

        // 12. Teclas de vuelo que quedaban en el switch: Espacio, Enter,
        // Retroceso, O y C. Cada una se aprieta por su tabla, la misma que
        // despacha _UnhandledInput, y se mide el camino feliz y su rechazo, con
        // el aviso literal que ve el jugador.

        // Espacio: separa la etapa activa. Cuando ya no queda etapa, la
        // pulsacion se sigue despachando y no toca ni las piezas unidas ni los
        // escombros. No tiene aviso propio: la escena solo toca el sonido.
        var sepKeyVessel = DemoRocket.Build();
        double sepKeyAngle = DryAngle(system, earth);
        var sepKeySim = new FlightSimulator(
            system,
            sepKeyVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(sepKeyAngle, earth.Radius + system.TerrainHeightAt(earth, sepKeyAngle)),
                Vec2d.Zero));
        sepKeySim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        int sepKeyAttachedStart = sepKeyVessel.Parts.Count(p => p.Attached);
        int sepKeyDebrisStart = sepKeySim.Debris.Count;
        int sepKeyStageStart = sepKeyVessel.ActiveStageIndex;

        bool separateHandled = Main.ApplySeparateKey(Key.Space, sepKeySim, out StageSeparation sepFirst);
        bool separateOtherKey = !Main.ApplySeparateKey(Key.X, sepKeySim, out StageSeparation sepUntouched)
                                && !sepUntouched.Separated
                                && sepUntouched.Parts.Count == 0;

        bool separateHappy = separateHandled && sepFirst.Separated
                             && sepKeyVessel.ActiveStageIndex == sepKeyStageStart + 1
                             && sepKeyVessel.Parts.Count(p => p.Attached)
                             == sepKeyAttachedStart - sepFirst.Parts.Count
                             && sepKeySim.Debris.Count == sepKeyDebrisStart + sepFirst.Parts.Count;

        // Se agota la nave con la misma tecla. La pulsacion que ya no tiene
        // etapa deja intactos el conteo de piezas unidas y el de escombros.
        int sepKeyAttachedBefore = sepKeyVessel.Parts.Count(p => p.Attached);
        int sepKeyDebrisBefore = sepKeySim.Debris.Count;
        StageSeparation sepPrevious = sepFirst;
        int sepGuard = 0;

        while (sepPrevious.Separated && sepGuard < 8)
        {
            sepGuard++;
            sepKeyAttachedBefore = sepKeyVessel.Parts.Count(p => p.Attached);
            sepKeyDebrisBefore = sepKeySim.Debris.Count;
            Main.ApplySeparateKey(Key.Space, sepKeySim, out sepPrevious);
        }

        bool separateRejects = !sepPrevious.Separated
                               && sepPrevious.Parts.Count == 0
                               && sepKeyVessel.Parts.Count(p => p.Attached) == sepKeyAttachedBefore
                               && sepKeySim.Debris.Count == sepKeyDebrisBefore;

        bool separateKeyOk = separateHappy && separateOtherKey && separateRejects;

        // Enter: despega, enciende la etapa activa y toma la foto del
        // lanzamiento. En vuelo no cambia el modo ni pisa la foto: al revertir,
        // la nave vuelve apoyada y con las mismas piezas.
        var launchKeyVessel = DemoRocket.Build();
        double launchKeyAngle = DryAngle(system, earth);
        Vec2d launchKeyPosition = Vec2d.FromAngle(
            launchKeyAngle, earth.Radius + system.TerrainHeightAt(earth, launchKeyAngle));
        var launchKeySim = new FlightSimulator(
            system,
            launchKeyVessel,
            earth,
            new OrbitalState(0, launchKeyPosition, GroundVelocity(earth, launchKeyPosition)));
        launchKeySim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);

        double launchKeyAltitude = launchKeySim.AltitudeAboveSeaLevel;
        bool launchKeyLanded = launchKeySim.Mode == FlightMode.Landed;
        var launchKeyRevert = new RevertStack();

        bool launchOtherKey = !Main.ApplyLaunchKey(Key.Space, launchKeySim, launchKeyVessel, launchKeyRevert)
                              && launchKeySim.Mode == FlightMode.Landed
                              && !launchKeyRevert.CanRevertToLaunch;

        bool launchHandled = Main.ApplyLaunchKey(Key.Enter, launchKeySim, launchKeyVessel, launchKeyRevert);
        bool launchEngines = launchKeyVessel.Parts.Any(part => part.Attached && part.EngineOn);
        bool launchFlying = launchKeySim.Mode == FlightMode.Physics;
        bool launchPhoto = launchKeyRevert.CanRevertToLaunch;

        for (int i = 0; i < 25; i++)
        {
            launchKeySim.AdvancePhysics(step);
        }

        bool launchAgainHandled = Main.ApplyLaunchKey(Key.Enter, launchKeySim, launchKeyVessel, launchKeyRevert);
        bool launchStaysFlying = launchKeySim.Mode == FlightMode.Physics;
        FlightSimulator launchRestored = launchKeyRevert.RevertToLaunch(system);

        bool launchHappy = launchKeyLanded && launchHandled && launchFlying && launchEngines && launchPhoto;
        bool launchRejects = launchAgainHandled && launchStaysFlying
                             && launchRestored.Mode == FlightMode.Landed
                             && System.Math.Abs(launchRestored.AltitudeAboveSeaLevel - launchKeyAltitude) < 1.0
                             && launchRestored.Vessel.Parts.Count == launchKeyVessel.Parts.Count;

        bool launchKeyOk = launchHappy && launchOtherKey && launchRejects;

        // Retroceso: desprende la capsula con la torre y aplica el impulso. La
        // segunda pulsacion ya no tiene sistema de escape y lo dice con el
        // motivo del nucleo, sin tocar las piezas ni los escombros.
        var abortKeyVessel = new Vessel("Aborto tecla");
        abortKeyVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        abortKeyVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        abortKeyVessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        abortKeyVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);
        abortKeyVessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 9);

        var abortKeySim = new FlightSimulator(
            system,
            abortKeyVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));

        int abortKeyDebrisStart = abortKeySim.Debris.Count;
        bool abortHandled = Main.ApplyAbortKey(
            Key.Backspace, abortKeySim, out AbortResult abortKey, out string abortKeyMessage);

        int abortKeyAttachedAfter = abortKeyVessel.Parts.Count(p => p.Attached);
        int abortKeyDebrisAfter = abortKeySim.Debris.Count;

        bool abortHappy = abortHandled && abortKey.Aborted && abortKey.Detached.Count > 0
                          && abortKeyDebrisAfter == abortKeyDebrisStart + abortKey.Detached.Count
                          && abortKeyMessage
                          == $"Aborto: la capsula se separo del cohete ({abortKey.Detached.Count} pieza(s) sueltas).";

        bool abortOtherKey = !Main.ApplyAbortKey(Key.Space, abortKeySim, out _, out _);

        bool abortAgainHandled = Main.ApplyAbortKey(
            Key.Backspace, abortKeySim, out AbortResult abortKeyAgain, out string abortKeyAgainMessage);

        // El prefijo y el motivo son los de la tabla, por las mismas claves que
        // usa el aviso de vuelo: sin torre unida, el aborto ya se uso. Se atan
        // las claves y no el texto, asi una redaccion nueva no deja la guarda
        // vigilando una cadena vieja (item 457).
        bool abortRejects = abortAgainHandled && !abortKeyAgain.Aborted
                            && abortKeyAgain.Detached.Count == 0
                            && abortKeyAgainMessage
                            == string.Format(
                                Localization.Get("hud.telemetry.tower.rejected"),
                                Localization.Get("hud.telemetry.tower.reason.escapeLost"))
                            && abortKeyVessel.Parts.Count(p => p.Attached) == abortKeyAttachedAfter
                            && abortKeySim.Debris.Count == abortKeyDebrisAfter;

        bool abortKeyOk = abortHappy && abortOtherKey && abortRejects;

        // O: trasvasa de la etapa activa a la de arriba. Con el tanque de arriba
        // lleno rechaza y no mueve nada; el aviso es el mismo texto de la tabla.
        var pumpKeyVessel = new Vessel("Trasvase tecla");
        pumpKeyVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        pumpKeyVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        pumpKeyVessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        PartInstance pumpKeyUpper = pumpKeyVessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 7);
        pumpKeyVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 9);
        pumpKeyUpper.SetAmount(ResourceId.Fuel, 0.0);
        pumpKeyVessel.RecalculateMassProperties();

        PartInstance pumpKeyLower = pumpKeyVessel.Parts.Single(p => p.Definition.Id == "tank_2x4");
        double pumpKeyExpected = System.Math.Min(
            pumpKeyLower.Amount(ResourceId.Fuel),
            pumpKeyUpper.Definition.FuelCapacity);

        bool pumpOtherKey = !Main.ApplyPumpKey(Key.Space, pumpKeyVessel, out TransferResult pumpUntouched, out _)
                            && pumpUntouched.Moved == 0.0
                            && pumpKeyUpper.Amount(ResourceId.Fuel) == 0.0;

        bool pumpHandled = Main.ApplyPumpKey(
            Key.O, pumpKeyVessel, out TransferResult pumpKey, out string pumpKeyMessage);

        bool pumpHappy = pumpHandled && pumpKey.Moved > 0.0
                         && System.Math.Abs(pumpKey.Moved - pumpKeyExpected) < 1e-9
                         && pumpKeyMessage == $"Trasvasados {pumpKey.Moved:0.00} t a la etapa de arriba."
                         && System.Math.Abs(pumpKeyUpper.Amount(ResourceId.Fuel) - pumpKeyExpected) < 1e-9;

        double pumpKeyLowerAfter = pumpKeyLower.Amount(ResourceId.Fuel);
        double pumpKeyUpperAfter = pumpKeyUpper.Amount(ResourceId.Fuel);

        bool pumpAgainHandled = Main.ApplyPumpKey(
            Key.O, pumpKeyVessel, out TransferResult pumpKeyAgain, out string pumpKeyAgainMessage);

        bool pumpRejects = pumpAgainHandled && pumpKeyAgain.Moved == 0.0
                           && pumpKeyAgainMessage == "No se pudo trasvasar: El destino ya está lleno."
                           && System.Math.Abs(pumpKeyLower.Amount(ResourceId.Fuel) - pumpKeyLowerAfter) < 1e-12
                           && System.Math.Abs(pumpKeyUpper.Amount(ResourceId.Fuel) - pumpKeyUpperAfter) < 1e-12;

        bool pumpKeyOk = pumpHappy && pumpOtherKey && pumpRejects;

        // C: rota la nave activa entre las de la flota, en orden de alta. Con
        // una sola nave, o sin flota, lo dice y no cambia cual esta activa.
        var fleetKey = new VesselFleet(system);
        FlightSimulator fleetKeyFirst = fleetKey.Add(
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 0), Vec2d.Zero));

        var fleetKeySecondVessel = new Vessel("Modulo tecla");
        fleetKeySecondVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        FlightSimulator fleetKeySecond = fleetKey.Add(
            fleetKeySecondVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 400.0), Vec2d.Zero));

        bool fleetOtherKey = !Main.ApplyFleetKey(
                                 Key.O, fleetKey, fleetKeyFirst, out FlightSimulator? fleetKept, out _)
                             && fleetKept is null
                             && ReferenceEquals(fleetKey.Active, fleetKeyFirst);

        bool fleetHandled = Main.ApplyFleetKey(
            Key.C, fleetKey, fleetKeyFirst, out FlightSimulator? fleetNext, out string fleetMessage);

        var fleetLone = new VesselFleet(system);
        FlightSimulator fleetLoneSim = fleetLone.Add(
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 0), Vec2d.Zero));

        bool fleetLoneHandled = Main.ApplyFleetKey(
            Key.C, fleetLone, fleetLoneSim, out FlightSimulator? fleetLoneNext, out string fleetLoneMessage);

        bool fleetNullHandled = Main.ApplyFleetKey(
            Key.C, null, fleetLoneSim, out FlightSimulator? fleetNullNext, out string fleetNullMessage);

        bool fleetHappy = fleetHandled && ReferenceEquals(fleetNext, fleetKeySecond)
                          && ReferenceEquals(fleetKey.Active, fleetKeySecond)
                          && fleetMessage == $"Nave activa: {fleetKeySecondVessel.Name}";

        bool fleetRejects = fleetLoneHandled && fleetLoneNext is null
                            && fleetLoneMessage == "No hay otras naves en vuelo (Y suelta un modulo de prueba)."
                            && ReferenceEquals(fleetLone.Active, fleetLoneSim)
                            && fleetNullHandled && fleetNullNext is null
                            && fleetNullMessage == fleetLoneMessage;

        bool fleetKeyOk = fleetHappy && fleetOtherKey && fleetRejects;

        bool flightKeysOk = separateKeyOk && launchKeyOk && abortKeyOk && pumpKeyOk && fleetKeyOk;

        GD.Print($"MIXEDTEST 12 teclas_vuelo separar={separateKeyOk} lanzar={launchKeyOk} " +
                 $"abortar={abortKeyOk} trasvasar={pumpKeyOk} flota={fleetKeyOk} ok={flightKeysOk}");
        GD.Print($"MIXEDTEST 12a separar etapa={sepKeyStageStart}->{sepKeyVessel.ActiveStageIndex} " +
                 $"sueltas={sepFirst.Parts.Count} escombros={sepKeySim.Debris.Count} " +
                 $"sin_etapa={!sepPrevious.Separated} otra_tecla={separateOtherKey} ok={separateKeyOk}");
        GD.Print($"MIXEDTEST 12b lanzar apoyada={launchKeyLanded} modo={launchKeySim.Mode} " +
                 $"motor={launchEngines} foto={launchPhoto} " +
                 $"vuelve_apoyada={launchRestored.Mode == FlightMode.Landed} " +
                 $"altura={launchRestored.AltitudeAboveSeaLevel:0.000}/{launchKeyAltitude:0.000} m ok={launchKeyOk}");
        GD.Print($"MIXEDTEST 12c abortar aviso=\"{abortKeyMessage}\" sueltas={abortKey.Detached.Count} " +
                 $"impulso={abortKey.EscapeDeltaV:0.00} m/s escombros={abortKeySim.Debris.Count} " +
                 $"rechazo=\"{abortKeyAgainMessage}\" ok={abortKeyOk}");
        GD.Print($"MIXEDTEST 12d trasvasar aviso=\"{pumpKeyMessage}\" " +
                 $"abajo={pumpKeyLowerAfter:0.00}->{pumpKeyLower.Amount(ResourceId.Fuel):0.00} t " +
                 $"arriba={pumpKeyUpperAfter:0.00} t rechazo=\"{pumpKeyAgainMessage}\" ok={pumpKeyOk}");
        GD.Print($"MIXEDTEST 12e flota aviso=\"{fleetMessage}\" activa=\"{fleetNext?.Vessel.Name}\" " +
                 $"sin_flota=\"{fleetLoneMessage}\" sin_naves=\"{fleetNullMessage}\" ok={fleetKeyOk}");

        // 13. Sonda y trasvase acoplado: Y suelta el modulo de prueba y la flota
        // pasa de una a dos naves; U trasvasa solo con una nave acoplada y, sin
        // ella, avisa el motivo literal de la tabla. Se aprietan las mismas
        // teclas que despacha _UnhandledInput, contra las mismas tablas.
        var probeFleet = new VesselFleet(system);
        FlightSimulator probeHost = probeFleet.Add(
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 0), Vec2d.Zero));

        Vec2d probeHostPosition = probeHost.RigidBody.Position;
        double probeHostAngle = probeHost.RigidBody.Angle;

        bool probeOtherKey = !Main.ApplyProbeKey(
                                 Key.U, probeFleet, probeHost, out FlightSimulator? probeUntouched, out _)
                             && probeUntouched is null
                             && probeFleet.Vessels.Count == 1;

        bool probeHandled = Main.ApplyProbeKey(
            Key.Y, probeFleet, probeHost, out FlightSimulator? probeDropped, out string probeMessage);

        double probeDistance = probeDropped is null
            ? double.PositiveInfinity
            : (probeDropped.RigidBody.Position - probeHostPosition).Magnitude;

        bool probeHappy = probeHandled && probeDropped is not null
                          && probeFleet.Vessels.Count == 2
                          && ReferenceEquals(probeFleet.Vessels[1], probeDropped)
                          && probeDropped.Vessel.Name == "Modulo"
                          && ReferenceEquals(probeDropped.CurrentBody, probeHost.CurrentBody)
                          && System.Math.Abs(probeDistance - 25.0) < 1e-9
                          && System.Math.Abs(
                              probeDropped.RigidBody.Angle - (probeHostAngle + System.Math.PI)) < 1e-9
                          && probeMessage == "Modulo soltado a 25 m. Acercate despacio y atraca.";

        // U sin una segunda nave: la tabla avisa y no toca nada.
        var loneFleet = new VesselFleet(system);
        FlightSimulator loneSim = loneFleet.Add(
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 0), Vec2d.Zero));

        bool dockOtherKey = !Main.ApplyDockedTransferKey(
                                Key.Y, loneFleet, loneSim, out TransferResult transferUntouched, out _)
                            && transferUntouched.Moved == 0.0;

        bool loneHandled = Main.ApplyDockedTransferKey(
            Key.U, loneFleet, loneSim, out TransferResult loneResult, out string loneMessage);

        bool loneOk = dockOtherKey && loneHandled && loneResult.Moved == 0.0
                      && loneMessage == "No hay otra nave cerca para trasvasar."
                      && loneFleet.Vessels.Count == 1;

        // U con otra nave en la flota pero sin atraque: el nucleo rechaza y lo
        // dice con su motivo, y ninguna de las dos naves entrega combustible.
        double probeModuleFuel = probeDropped?.Vessel.FuelMass ?? 0.0;
        double probeHostFuel = probeHost.Vessel.FuelMass;

        bool undockedHandled = Main.ApplyDockedTransferKey(
            Key.U, probeFleet, probeHost, out TransferResult undockedResult, out string undockedMessage);

        bool undockedOk = undockedHandled && undockedResult.Moved == 0.0
                          && probeDropped is not null
                          && System.Math.Abs(probeDropped.Vessel.FuelMass - probeModuleFuel) < 1e-12
                          && System.Math.Abs(probeHost.Vessel.FuelMass - probeHostFuel) < 1e-12
                          && undockedMessage.StartsWith(
                              "No se pudo trasvasar: las naves no estan acopladas: ", System.StringComparison.Ordinal);

        // U con las dos naves acopladas: pasa el combustible de la visitante a la
        // activa y lo dice con la cantidad. El par se arma con los puertos a un
        // metro, ejes enfrentados y sin velocidad relativa, que es lo que exige
        // DockingRules para darlo por atracado.
        var dockFleet = new VesselFleet(system);

        var dockHostVessel = new Vessel("Anfitriona");
        dockHostVessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance dockHostTank = dockHostVessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
        dockHostVessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 3);
        dockHostTank.SetAmount(ResourceId.Fuel, 2.0);
        dockHostVessel.RecalculateMassProperties();

        FlightSimulator dockHost = dockFleet.Add(
            dockHostVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 150_000.0, 0), Vec2d.Zero));

        var dockGuestVessel = new Vessel("Visitante");
        dockGuestVessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance dockGuestTank = dockGuestVessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
        dockGuestVessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 3);

        Vec2d dockGuestPortOffset = dockGuestVessel.Parts
                                        .First(p => p.Definition.Category == PartCategory.Docking).LocalCenter
                                    - dockGuestVessel.CenterOfMass;
        const double dockGuestAngle = System.Math.PI;
        Vec2d dockHostPort = DockingRules.Ports(dockHostVessel, dockHost.RigidBody)[0];

        FlightSimulator dockGuest = dockFleet.Add(
            dockGuestVessel,
            earth,
            new OrbitalState(
                0,
                dockHostPort + Vec2d.Right - dockGuestPortOffset.Rotate(dockGuestAngle),
                Vec2d.Zero));
        dockGuest.RigidBody.Angle = dockGuestAngle;

        bool dockPair = DockingRules.CanDock(
            dockHostVessel, dockHost.RigidBody, dockGuestVessel, dockGuest.RigidBody, out string dockReason);

        double dockHostStart = dockHostTank.Amount(ResourceId.Fuel);
        double dockGuestStart = dockGuestTank.Amount(ResourceId.Fuel);

        bool dockHandled = Main.ApplyDockedTransferKey(
            Key.U, dockFleet, dockHost, out TransferResult dockResult, out string dockMessage);

        bool dockOk = dockPair && dockHandled
                      && System.Math.Abs(dockResult.Moved - 0.5) < 1e-9
                      && dockMessage == $"Trasvasados {dockResult.Moved:0.00} t de combustible."
                      && System.Math.Abs(dockHostTank.Amount(ResourceId.Fuel) - (dockHostStart + 0.5)) < 1e-9
                      && System.Math.Abs(dockGuestTank.Amount(ResourceId.Fuel) - (dockGuestStart - 0.5)) < 1e-9;

        bool probeKeysOk = probeOtherKey && probeHappy && loneOk && undockedOk && dockOk;

        GD.Print($"MIXEDTEST 15 sonda suelta={probeDropped is not null} flota={probeFleet.Vessels.Count} " +
                 $"distancia={probeDistance:0.00} m aviso=\"{probeMessage}\" " +
                 $"otra_tecla={probeOtherKey} ok={probeHappy}");
        GD.Print($"MIXEDTEST 15a trasvase sola=\"{loneMessage}\" sin_atraque=\"{undockedMessage}\" " +
                 $"acoplada=\"{dockMessage}\" razon=\"{dockReason}\" par={dockPair} " +
                 $"movido={dockResult.Moved:0.00}/0,50 t ok={loneOk && undockedOk && dockOk}");

        // 13. Las seis teclas del nodo de maniobra. Se aprietan por la misma
        // tabla que despacha _UnhandledInput: N crea el nodo en el proximo
        // apoapsis con la orbita congelada, J y L mueven el eje prograde, I y K
        // el radial y B lo borra. --node-test prueba la regla del nodo en el
        // nucleo, no que la tecla llegue hasta ella, asi que sin esta seccion el
        // jugador podia perder el mando del nodo sin que ninguna escena lo
        // notara.
        Main.NodePlan emptyPlan = Main.NodePlan.Empty;

        bool createHandled = Main.ApplyNodeKey(
            Key.N, nodeSim, emptyPlan, out Main.NodePlan createdPlan, out bool createCancelled, out string createMessage);
        ManoeuvreNode? createdNode = createdPlan.ToNode();

        // CurrentOrbit arma una orbita nueva en cada lectura, asi que el plan se
        // compara por su estado en el instante del encendido y no por
        // referencia: la orbita congelada del nodo tiene que ser la del vuelo.
        double orbitDrift = createdPlan.Orbit is null || nodeSim.CurrentOrbit is null
            ? double.PositiveInfinity
            : (createdPlan.Orbit.StateAt(createdPlan.Time).Position
               - nodeSim.CurrentOrbit.StateAt(createdPlan.Time).Position).Magnitude;

        bool nodeCreate = createHandled && !createCancelled && createMessage.Length == 0
                          && createdPlan.Orbit is not null
                          && orbitDrift < 1e-6
                          && createdPlan.Time > nodeSim.Time
                          && System.Math.Abs(createdPlan.Prograde) < 1e-9
                          && System.Math.Abs(createdPlan.Radial) < 1e-9
                          && createdNode is not null
                          && System.Math.Abs(createdNode.TotalDeltaV) < 1e-9;

        // Cada tecla mueve su eje y deja el otro quieto.
        bool progradeHandled = Main.ApplyNodeKey(
            Key.J, nodeSim, createdPlan, out Main.NodePlan progradePlan, out _, out string progradeMessage);
        bool retrogradeHandled = Main.ApplyNodeKey(
            Key.L, nodeSim, progradePlan, out Main.NodePlan retrogradePlan, out _, out _);
        bool radialHandled = Main.ApplyNodeKey(
            Key.I, nodeSim, createdPlan, out Main.NodePlan radialPlan, out _, out string radialMessage);
        bool radialBackHandled = Main.ApplyNodeKey(
            Key.K, nodeSim, radialPlan, out Main.NodePlan radialBackPlan, out _, out _);

        bool nodeAxes = progradeHandled && progradeMessage.Length == 0
                        && System.Math.Abs(progradePlan.Prograde - 50.0) < 1e-9
                        && System.Math.Abs(progradePlan.Radial) < 1e-9
                        && ReferenceEquals(progradePlan.Orbit, createdPlan.Orbit)
                        && retrogradeHandled
                        && System.Math.Abs(retrogradePlan.Prograde) < 1e-9
                        && radialHandled && radialMessage.Length == 0
                        && System.Math.Abs(radialPlan.Radial - 25.0) < 1e-9
                        && System.Math.Abs(radialPlan.Prograde) < 1e-9
                        && radialBackHandled
                        && System.Math.Abs(radialBackPlan.Radial) < 1e-9;

        // Mover sin nodo lo crea: es el comportamiento que tenia la escena y el
        // que deja usar J sin pulsar N antes.
        bool autoHandled = Main.ApplyNodeKey(
            Key.J, nodeSim, emptyPlan, out Main.NodePlan autoPlan, out _, out _);
        bool nodeAutoCreate = autoHandled && autoPlan.Orbit is not null
                              && System.Math.Abs(autoPlan.Prograde - 50.0) < 1e-9;

        // B lo borra y pide cortar la quema en curso; el plan queda vacio.
        bool clearHandled = Main.ApplyNodeKey(
            Key.B, nodeSim, progradePlan, out Main.NodePlan clearedPlan, out bool clearCancelled, out string clearMessage);
        bool nodeClear = clearHandled && clearCancelled
                         && clearedPlan.Orbit is null
                         && clearMessage == "Nodo eliminado.";

        // En el suelo no hay orbita que planificar: crear y mover se rechazan
        // con el mismo texto y sin tocar el plan.
        bool groundCreateHandled = Main.ApplyNodeKey(
            Key.N, groundSim, emptyPlan, out Main.NodePlan groundCreatePlan, out _, out string groundCreateMessage);
        bool groundMoveHandled = Main.ApplyNodeKey(
            Key.J, groundSim, emptyPlan, out Main.NodePlan groundMovePlan, out _, out string groundMoveMessage);

        bool nodeGroundReject = groundCreateHandled && groundCreatePlan.Orbit is null
                                && groundCreateMessage == "Para planificar hace falta estar en una orbita."
                                && groundMoveHandled && groundMovePlan.Orbit is null
                                && groundMoveMessage == "Para planificar hace falta estar en una orbita.";

        // Una tecla ajena no la consume esta tabla: X tiene que seguir llegando
        // a la tabla de ejecucion del nodo.
        bool nodeForeignKey = !Main.ApplyNodeKey(
            Key.X, nodeSim, createdPlan, out Main.NodePlan otherPlan, out _, out _);

        bool nodeKeysOk = nodeCreate && nodeAxes && nodeAutoCreate && nodeClear
                          && nodeGroundReject && nodeForeignKey;

        GD.Print($"MIXEDTEST 13 nodo crea={nodeCreate} ejes={nodeAxes} " +
                 $"sin_pulsar_n={nodeAutoCreate} borrar={nodeClear} " +
                 $"suelo={nodeGroundReject} otra_tecla={nodeForeignKey} ok={nodeKeysOk}");
        GD.Print($"MIXEDTEST 13a nodo prograde={progradePlan.Prograde:0}/{retrogradePlan.Prograde:0} " +
                 $"radial={radialPlan.Radial:0}/{radialBackPlan.Radial:0} " +
                 $"deriva_orbita={orbitDrift:0.000000} m " +
                 $"avi_crear=\"{createMessage}\" aviso=\"{clearMessage}\" " +
                 $"suelo=\"{groundMoveMessage}\"");

        // 13b. La tecla del paracaidas. F era el ultimo caso del switch de
        // _UnhandledInput y ninguna escena la apretaba, aunque es la tecla que
        // salva la nave en el descenso final. Se aprieta por la misma tabla que
        // despacha la escena, en el aire de la Tierra y con la velocidad
        // relativa al aire dentro de los limites del nucleo, y se mide el aviso
        // literal del rechazo cuando ya no queda paracaidas cerrado.
        var parachuteKeyVessel = new Vessel("Paracaidas tecla");
        parachuteKeyVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        parachuteKeyVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        parachuteKeyVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        PartInstance parachuteKeyPart = parachuteKeyVessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);

        var parachuteKeySim = new FlightSimulator(
            system,
            parachuteKeyVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 5_000.0, 0), new Vec2d(0, -60)));

        // Una tecla ajena no la consume la tabla y no deja el paracaidas abierto.
        bool parachuteOtherKey = !Main.ApplyParachuteKey(
                                     Key.X, parachuteKeyVessel, parachuteKeySim, out string parachuteUntouched)
                                 && parachuteUntouched.Length == 0
                                 && !parachuteKeyPart.ParachuteDeployed
                                 && parachuteKeyVessel.DeployedParachuteArea == 0.0;

        bool parachuteHandled = Main.ApplyParachuteKey(
            Key.F, parachuteKeyVessel, parachuteKeySim, out string parachuteMessage);

        bool parachuteHappy = parachuteHandled
                              && parachuteKeyPart.ParachuteDeployed
                              && parachuteKeyVessel.DeployedParachuteArea > 0.0
                              && parachuteMessage == "Paracaidas desplegados.";

        double parachuteAreaAfter = parachuteKeyVessel.DeployedParachuteArea;

        // La segunda pulsacion no tiene paracaidas cerrado que abrir: lo dice
        // con el motivo del nucleo y no cambia el area ya desplegada.
        bool parachuteAgainHandled = Main.ApplyParachuteKey(
            Key.F, parachuteKeyVessel, parachuteKeySim, out string parachuteAgainMessage);

        bool parachuteRejects = parachuteAgainHandled
                                && parachuteAgainMessage
                                == "No se puede desplegar: no hay ningún paracaídas unido sin desplegar"
                                && System.Math.Abs(parachuteKeyVessel.DeployedParachuteArea - parachuteAreaAfter) < 1e-12;

        bool parachuteKeyOk = parachuteHappy && parachuteOtherKey && parachuteRejects;

        GD.Print($"MIXEDTEST 13b paracaidas despliega={parachuteHappy} " +
                 $"aviso=\"{parachuteMessage}\" area={parachuteAreaAfter:0.00} m2 " +
                 $"otra_tecla={parachuteOtherKey} rechazo=\"{parachuteAgainMessage}\" ok={parachuteKeyOk}");

        // 14. Las teclas que cambian la vista: + y - mueven la escala y E sale
        // al editor. Se aprietan por la tabla que despacha _UnhandledInput, asi
        // que ninguna de las tres puede quedar sin llamador sin que esta seccion
        // lo note. La escala se mide por su numero y no por "cambio": dos + dejan
        // 1,25^2 sobre el valor inicial y dos - tienen que devolver exactamente
        // ese valor inicial.
        bool zoomInHandled = Main.ApplyZoomKey(Key.Equal, 1.0, out double zoomFirst);
        bool zoomInAgainHandled = Main.ApplyZoomKey(Key.Equal, zoomFirst, out double zoomSecond);
        bool zoomOutHandled = Main.ApplyZoomKey(Key.Minus, zoomSecond, out double zoomBack);
        bool zoomOutAgainHandled = Main.ApplyZoomKey(Key.Minus, zoomBack, out double zoomHome);
        bool zoomOtherKey = !Main.ApplyZoomKey(Key.Z, 1.0, out double zoomUntouched)
                            && zoomUntouched == 1.0;

        // Los topes son los mismos del switch: no se pasa de 64 ni se baja de
        // 0,02, y la tecla se sigue despachando en el tope.
        bool zoomTopHandled = Main.ApplyZoomKey(Key.Equal, 64.0, out double zoomAtTop);
        bool zoomFloorHandled = Main.ApplyZoomKey(Key.Minus, 0.02, out double zoomAtFloor);

        bool zoomOk = zoomInHandled && zoomInAgainHandled && zoomOutHandled && zoomOutAgainHandled
                      && System.Math.Abs(zoomSecond - 1.5625) < 1e-9
                      && System.Math.Abs(zoomHome - 1.0) < 1e-9
                      && zoomOtherKey
                      && zoomTopHandled && zoomAtTop == 64.0
                      && zoomFloorHandled && zoomAtFloor == 0.02;

        // E: la tabla la reconoce y devuelve la escena del editor. No cambia de
        // escena por si misma, que es lo que permite medirla en headless; la
        // escena navega solo con la ruta que la tabla entrega. Una tecla ajena
        // no la consume y no devuelve ninguna ruta.
        bool editorHandled = Main.ApplyEditorKey(Key.E, out string editorScene);
        bool editorOtherKey = !Main.ApplyEditorKey(Key.Equal, out string editorUntouched)
                              && editorUntouched.Length == 0;

        bool editorOk = editorHandled && editorScene == "res://Scenes/Editor.tscn" && editorOtherKey;

        bool viewKeysOk = zoomOk && editorOk;

        GD.Print($"MIXEDTEST 14 vista zoom={zoomOk} editor={editorOk} ok={viewKeysOk}");
        GD.Print($"MIXEDTEST 14a zoom dos_mas={zoomSecond:0.0000} dos_menos={zoomHome:0.0000} " +
                 $"tope={zoomAtTop:0.00} piso={zoomAtFloor:0.000} " +
                 $"otra_tecla={zoomOtherKey} ok={zoomOk}");
        GD.Print($"MIXEDTEST 14b editor escena=\"{editorScene}\" otra_tecla={editorOtherKey} ok={editorOk}");

        // 16. Shift+G: lleva el vuelo al instante de la ventana del plan activo.
        // El planificador ya calculaba la hora y el HUD ya publicaba la espera,
        // pero el piloto manual subia escalones a ojo. Se mide con el plan real
        // de Tierra a Luna, no con una copia de la cuenta: el tiempo adelantado
        // tiene que ser el que el plan anuncia, y sin plan la pulsacion no puede
        // mover el reloj ni dejar el warp donde no estaba.
        var windowVessel = new Vessel("Ventana");
        windowVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var windowSim = new FlightSimulator(
            system,
            windowVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        windowSim.SetOrbit(100_000);

        TransferPlan? windowPlan = TransferPlanner.TryHohmann(
            windowSim.CurrentOrbit!, moon.Orbit!, earth.Mass, windowSim.Time);

        double windowNow = windowSim.Time;
        double windowWait = windowPlan?.WaitTime(windowNow) ?? -1.0;
        int windowWarpBefore = windowSim.Warp.Index;

        var windowFleet = new VesselFleet(system);
        windowFleet.Adopt(windowSim);
        var lowVessel = new Vessel("Ventana bloqueada");
        lowVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var lowFlight = windowFleet.Add(lowVessel, earth,
            new OrbitalState(windowNow, new Vec2d(earth.Radius + 1000, 0), Vec2d.Zero));
        bool lowHandled = Main.ApplyWindowKey(Key.G, true, windowSim, windowPlan,
            out double lowJumped, out string lowMessage, windowFleet);
        bool windowBlocked = lowHandled && lowJumped == 0 && windowSim.Time == windowNow
            && lowFlight.Time == windowNow && lowMessage.StartsWith("Salto no disponible:");
        windowFleet.Remove(lowFlight);

        var companion = new Vessel("Compañera");
        companion.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var companionOrbit = ConicOrbit.Circular(earth.Radius + 100_000, earth.Mass, windowNow, 1);
        var companionFlight = windowFleet.Add(companion, earth, companionOrbit.Origin);
        bool windowHandled = Main.ApplyWindowKey(
            Key.G, shiftHeld: true, windowSim, windowPlan, out double windowJumped, out string windowMessage, windowFleet);

        double windowArrived = windowSim.Time;
        int windowWarpAfter = windowSim.Warp.Index;

        // Sin plan no se salta: el reloj queda donde estaba y el aviso lo dice.
        double windowBeforeEmpty = windowSim.Time;
        bool windowEmptyHandled = Main.ApplyWindowKey(
            Key.G, shiftHeld: true, windowSim, null, out double windowEmptyJumped, out string windowEmptyMessage);
        double windowEmptyArrived = windowSim.Time;

        // G sin Shift no es esta tabla: la tecla sigue siendo la de transferir.
        // Y una tecla ajena con Shift tampoco la consume.
        bool windowPlainKey = !Main.ApplyWindowKey(
            Key.G, shiftHeld: false, windowSim, windowPlan, out _, out _);
        bool windowOtherKey = !Main.ApplyWindowKey(
            Key.X, shiftHeld: true, windowSim, windowPlan, out _, out _);

        bool windowArrives = windowPlan is not null
                             && windowHandled
                             && System.Math.Abs(windowArrived - windowPlan.NextWindowTime) < 1.0
                             && System.Math.Abs(windowJumped - windowWait) < 1.0
                             && windowWarpAfter == windowWarpBefore
                             && windowMessage.StartsWith("Salto a la ventana: ", System.StringComparison.Ordinal);

        bool windowIdle = windowEmptyHandled && windowEmptyJumped == 0.0
                          && windowEmptyArrived == windowBeforeEmpty
                          && windowEmptyMessage == "No hay plan de transferencia.";

        bool windowKeyOk = windowArrives && windowIdle && windowPlainKey && windowOtherKey
            && windowBlocked && windowFleet.IsSynchronized
            && System.Math.Abs(companionFlight.Time - windowArrived) < 1e-6;
        GD.Print($"MIXEDTEST 16b flota sincronizada={windowFleet.IsSynchronized} bloqueo={windowBlocked} ok={windowKeyOk}");

        GD.Print($"MIXEDTEST 16 ventana salto={windowHandled} plan={windowPlan is not null} " +
                 $"espera={windowWait:0} s saltado={windowJumped:0} s " +
                 $"llego={windowArrived - windowNow:0} s warp={windowWarpBefore}->{windowWarpAfter} " +
                 $"aviso=\"{windowMessage}\" ok={windowArrives}");
        GD.Print($"MIXEDTEST 16a ventana sin_plan aviso=\"{windowEmptyMessage}\" " +
                 $"saltado={windowEmptyJumped:0} s reloj={windowEmptyArrived - windowBeforeEmpty:0} s " +
                 $"G_sin_shift={windowPlainKey} otra_tecla={windowOtherKey} ok={windowIdle && windowPlainKey && windowOtherKey}");

        // 17. Remapeo de teclas: la tecla nueva hace lo mismo que la de fabrica y
        // la de fabrica deja de hacerlo. Se prueba sobre la tabla del tiempo, que
        // tiene tres acciones y es la que el jugador mas usa. El mapa se guarda y
        // se vuelve a cargar desde un archivo temporal, que es el mismo camino
        // que usa el juego al arrancar. Al final se restaura la tabla de fabrica.
        KeyMap.ResetAll();

        var remapProbe = new TimeWarpController();
        bool remapFactoryBefore = Main.ApplyTimeWarpKey(remapProbe, Key.T);
        int remapBeforeIndex = remapProbe.Index;

        bool remapBound = KeyMap.TryBind(KeyAction.TimeWarpUp, Key.Z, out KeyRefusal remapBoundRefusal);
        bool remapFactoryDead = !Main.ApplyTimeWarpKey(remapProbe, Key.T);
        bool remapNewWorks = Main.ApplyTimeWarpKey(remapProbe, Key.Z);
        int remapAfterIndex = remapProbe.Index;

        // Una tecla ocupada se rechaza y no mueve el mapa. El motivo se exige:
        // el autotest entra por la misma puerta que el jugador, asi que un
        // rechazo que no diga por que deja al jugador sin la frase y a esta
        // linea sin medir lo que el jugador ve.
        bool remapConflict = !KeyMap.TryBind(
                                 KeyAction.TimeWarpUp, Key.Comma, out KeyRefusal remapConflictRefusal)
                             && remapConflictRefusal == KeyRefusal.Taken;
        bool remapConflictKept = KeyMap.ActionFor(Key.Comma) == KeyAction.TimeWarpDown;

        // Una tecla reservada (la P del piloto, las flechas del vuelo, W/S/A/D)
        // tampoco se puede atar: la lista vive en KeyBindings.Reserved, en el
        // nucleo, y el mapa queda intacto aunque la tecla este libre en la tabla.
        // El motivo tiene que ser el propio de la reserva y no el del conflicto:
        // la tecla no la usa otra accion, la usa el juego.
        bool remapReserved = !KeyMap.TryBind(
                                 KeyAction.Transfer, Key.P, out KeyRefusal remapReservedRefusal)
                             && remapReservedRefusal == KeyRefusal.Reserved;
        bool remapReservedKept = KeyMap.KeyFor(KeyAction.Transfer) == Key.G
                                 && KeyMap.ActionFor(Key.P) is null;

        string remapPath = System.IO.Path.Combine(
            OS.GetTempDir(), $"ors-teclas-{System.Guid.NewGuid():N}.json");
        KeyMap.Save(remapPath);
        KeyMap.ResetAll();
        KeyMap.Load(remapPath);

        var remapReloaded = new TimeWarpController();
        bool remapPersisted = Main.ApplyTimeWarpKey(remapReloaded, Key.Z);
        System.IO.File.Delete(remapPath);

        KeyMap.ResetAll();
        var remapRestoredProbe = new TimeWarpController();
        bool remapRestored = Main.ApplyTimeWarpKey(remapRestoredProbe, Key.T);

        bool remapOk = remapFactoryBefore && remapBound
                       && remapBoundRefusal == KeyRefusal.None
                       && remapFactoryDead && remapNewWorks && remapAfterIndex > remapBeforeIndex
                       && remapConflict && remapConflictKept
                       && remapReserved && remapReservedKept
                       && remapPersisted && remapRestored;

        GD.Print($"MIXEDTEST 17 remapeo fabrica={remapFactoryBefore} ata={remapBound} " +
                 $"motivo={remapBoundRefusal} fabrica_muda={remapFactoryDead} " +
                 $"nueva_hace={remapNewWorks} " +
                 $"escala={remapBeforeIndex}->{remapAfterIndex} conflicto={remapConflict} " +
                 $"motivo_conflicto={remapConflictRefusal} " +
                 $"conflicto_intacto={remapConflictKept} reservada={remapReserved} " +
                 $"motivo_reservada={remapReservedRefusal} reservada_intacto={remapReservedKept} " +
                 $"guardado={remapPersisted} restaurado={remapRestored} ok={remapOk}");

        // 18. Cardan conmutable: la tecla Q apaga y enciende la vectorizacion de
        // los motores con cardan, el estado viaja con la partida y la fisica lo
        // respeta. La prueba recorre el camino completo: tecla, regla del nucleo,
        // guardado y efecto medido en el giro de la nave.
        //
        // El efecto se mide con dos vuelos iguales en orbita, uno con el cardan
        // encendido y otro apagado por la tecla. El par de mando de la pieza
        // (capsula) esta en los dos y se cancela al comparar: la diferencia de
        // velocidad angular es la del cardan. Sin atmosfera ni aletas no hay otra
        // fuente de par.
        var gimbalOnVessel = DemoRocket.Build();
        gimbalOnVessel.SetEngines(true);
        var gimbalOnSim = new FlightSimulator(
            system,
            gimbalOnVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));
        gimbalOnSim.SetOrbit(200_000);

        var gimbalOffVessel = DemoRocket.Build();
        gimbalOffVessel.SetEngines(true);
        bool gimbalKeyHandled = Main.ApplyGimbalKey(
            Key.Q, gimbalOffVessel, out bool gimbalOn, out int gimbalMotors, out string gimbalMessage);

        // Una tecla ajena no la consume y no toca el estado.
        bool gimbalOtherKey = !Main.ApplyGimbalKey(
            Key.Z, gimbalOffVessel, out _, out _, out _);

        var gimbalOffSim = new FlightSimulator(
            system,
            gimbalOffVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));
        gimbalOffSim.SetOrbit(200_000);

        PartInstance gimbalOnEngine = gimbalOnVessel.Parts.First(part => part.Definition.HasGimbal);
        PartInstance gimbalOffEngine = gimbalOffVessel.Parts.First(part => part.Definition.HasGimbal);

        const int gimbalSteps = 20;
        const double gimbalStep = 0.02;

        foreach (FlightSimulator probe in new[] { gimbalOnSim, gimbalOffSim })
        {
            probe.Throttle = 1.0;
            probe.TurnAxis = 1.0;

            for (int i = 0; i < gimbalSteps; i++)
            {
                probe.AdvancePhysics(gimbalStep);
            }
        }

        double spinWithGimbal = System.Math.Abs(gimbalOnSim.RigidBody.AngularVelocity);
        double spinWithoutGimbal = System.Math.Abs(gimbalOffSim.RigidBody.AngularVelocity);

        // La nave sin cardan: la tecla se consume, no cambia nada y lo dice.
        var noGimbal = new Vessel("Sin cardan");
        noGimbal.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        bool noGimbalHandled = Main.ApplyGimbalKey(
            Key.Q, noGimbal, out _, out int noGimbalMotors, out string noGimbalMessage);

        // Persistencia: el estado apagado viaja con la partida y vuelve apagado.
        string gimbalPath = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-cardan-{System.Guid.NewGuid():N}.json");

        bool gimbalSaved = false;
        int gimbalReloadedMotors = 0;
        bool gimbalReloadedOff = false;
        double gimbalReloadedSpin = 0.0;

        try
        {
            SaveGameService.Save(gimbalOffSim, gimbalPath);
            string json = System.IO.File.ReadAllText(gimbalPath);
            FlightSimulator reloaded = SaveGameService.Load(json, system);

            gimbalReloadedMotors = reloaded.Vessel.Parts.Count(
                part => part.Attached && part.Definition.HasGimbal && !part.GimbalOn);
            gimbalReloadedOff = reloaded.Vessel.Parts
                .Where(part => part.Attached && part.Definition.HasGimbal)
                .All(part => !part.GimbalOn);

            reloaded.Throttle = 1.0;
            reloaded.TurnAxis = 1.0;

            for (int i = 0; i < gimbalSteps; i++)
            {
                reloaded.AdvancePhysics(gimbalStep);
            }

            gimbalReloadedSpin = System.Math.Abs(reloaded.RigidBody.AngularVelocity);
            gimbalSaved = gimbalReloadedMotors > 0
                          && gimbalReloadedOff
                          && System.Math.Abs(gimbalReloadedSpin - spinWithoutGimbal) <= spinWithoutGimbal * 0.05;
        }
        finally
        {
            if (System.IO.File.Exists(gimbalPath))
            {
                System.IO.File.Delete(gimbalPath);
            }
        }

        // El observable es la diferencia, no un sentido: con el eje de giro
        // pedido el giro medido de la nave es mayor con el cardan encendido que
        // apagado (0,517735 contra 0,360000 rad/s en la corrida del 30/11/2026),
        // porque el desvio suma par en el sentido del mando en vez de restarlo
        // (unidad 452). La pieza vectoriza solo cuando esta encendido.
        bool gimbalKeyOk = gimbalKeyHandled && !gimbalOn && gimbalMotors == 2
                           && gimbalMessage == string.Format(
                               Localization.Get("hud.telemetry.gimbal.off"), gimbalMotors)
                           && gimbalOtherKey
                           && gimbalOnVessel.Parts.Any(part => part.GimbalAngle > 0.0)
                           && gimbalOffVessel.Parts.All(part => part.GimbalAngle == 0.0)
                           && System.Math.Abs(spinWithGimbal - spinWithoutGimbal) > 0.1;
        bool gimbalEmptyOk = noGimbalHandled
                             && noGimbalMotors == 0
                             && noGimbalMessage == Localization.Get("hud.telemetry.gimbal.none");

        bool gimbalOk = gimbalKeyOk && gimbalEmptyOk && gimbalSaved;

        GD.Print($"MIXEDTEST 18 cardan tecla={gimbalKeyHandled} apagado={!gimbalOn} " +
                 $"motores={gimbalMotors} aviso=\"{gimbalMessage}\" otra_tecla={gimbalOtherKey} " +
                 $"giro={spinWithGimbal:0.000000}/{spinWithoutGimbal:0.000000} rad/s " +
                 $"angulo={gimbalOnEngine.GimbalAngle:0.0000}/{gimbalOffEngine.GimbalAngle:0.0000} " +
                 $"guardado={gimbalSaved} releidos_apagados={gimbalReloadedMotors} ok={gimbalOk}");
        GD.Print($"MIXEDTEST 18a cardan sin_motor={noGimbalHandled}/{noGimbalMotors} " +
                 $"aviso=\"{noGimbalMessage}\" releido_giro={gimbalReloadedSpin:0.000000} ok={gimbalEmptyOk}");

        bool ok = structureOk && landed && boosterOk && wheelOk && balloonOk && finOk && pipeOk
                  && pumpOk && pumpLimitOk && abortOk && flying && rcsOk && lateralOk && warpOk
                  && keysOk && flightKeysOk && probeKeysOk && nodeKeysOk && parachuteKeyOk && viewKeysOk
                  && windowKeyOk && remapOk && gimbalOk;

        GD.Print(ok ? "MIXEDTEST OK" : "MIXEDTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Nave de la prueba de RCS a 200 km sobre el ecuador: motor, tanque,
    /// capsula y bateria. Con <paramref name="withThrusters"/> agrega el
    /// propulsor; sin el, el mismo pedido de traslado tiene que quedarse sin
    /// respuesta.
    /// </summary>
    private static FlightSimulator RcsProbe(
        SolarSystem system,
        CelestialBody earth,
        string name,
        bool withThrusters)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);

        if (withThrusters)
        {
            vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);
        }

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Velocidad del suelo por la rotación del cuerpo en el punto: la
    /// co-rotación. Es la misma cuenta con la que el modelo mueve el aire y la
    /// que el choque descuenta al medir un impacto (item 562). Una nave colocada
    /// sobre un cuerpo que gira tiene que llevarla; sin ella, el contacto se mide
    /// a 46 m/s sobre la Tierra.
    ///
    /// La cuenta vive en el núcleo (<see cref="CoRotation.VelocityAt"/>, item
    /// 568): este archivo era una de las tres copias.
    /// </summary>
    private static Vec2d GroundVelocity(CelestialBody body, Vec2d position)
        => CoRotation.VelocityAt(body, position);
}
