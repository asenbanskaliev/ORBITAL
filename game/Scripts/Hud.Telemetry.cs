using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Hud : CanvasLayer
{
    /// <summary>
    /// Texto completo de la telemetria del estado actual. Esta separado de
    /// <see cref="_Process"/> solo para que el autotest pueda medir la misma
    /// etiqueta que ve el jugador: el desborde depende de la fuente y del
    /// tamano de la ventana, no del fotograma.
    /// </summary>
    private string TelemetryText()
    {
        // Los modos son vocabulario del nucleo (FlightMode), asi que se traducen
        // en la tabla y no aca: el HUD solo elige la clave del valor que el
        // vuelo publica.
        string mode = Sim.Mode switch
        {
            FlightMode.Physics => Localized("hud.telemetry.mode.flight"),
            FlightMode.OnRails => Localized("hud.telemetry.mode.rails"),
            FlightMode.Landed => Localized("hud.telemetry.mode.landed"),
            FlightMode.Splashed => Localized("hud.telemetry.mode.splashed"),
            FlightMode.Destroyed => Localized("hud.telemetry.mode.destroyed"),
            _ => Localized("hud.telemetry.mode.unknown"),
        };

        string orbit = OrbitLine(Sim.CurrentOrbit, Sim.CurrentBody.Radius);

        string guidance = AutopilotMark(Guidance);
        string anchor = AnchorMark(Vessel);
        string damage = DamageMark(Vessel);
        string descent = DescentText();
        string docking = DockingText();

        // La causa de la destruccion importa: quemarse no es impactar a 0 m/s.
        string destroyed = Sim.Mode != FlightMode.Destroyed
            ? string.Empty
            : Sim.OverheatedPart is not null
                ? "\n" + TelemetryLine(
                    "hud.telemetry.overheat",
                    Sim.OverheatedPart.Definition.DisplayName)
                : "\n" + TelemetryLine("hud.telemetry.impact", Sim.LastImpactSpeed);
        // Un contacto restaurado no es un impacto nuevo. La referencia nominal
        // no es un límite garantizado de supervivencia y se mide antes del daño.
        if (Sim.LastContact is FlightContactReport contact && contact.Outcome == Sim.Mode
            && contact.BodyCode == Sim.CurrentBody.CodeName
            && (Sim.Mode is FlightMode.Landed or FlightMode.Splashed
                || Sim.LastDestruction == DestructionCause.Impact))
            destroyed = "\n" + TelemetryLine(contact.IsWater
                ? "hud.telemetry.contact.water" : "hud.telemetry.contact.ground",
                contact.ImpactSpeed, contact.NominalTolerance)
                + (contact.DamageDisabled ? Localized("hud.telemetry.contact.noDamage") : "");

        // Mantén un solo renglón adicional: una banda alta recorta las
        // explicaciones de los demás sistemas cerca del centro de la nave.
        double peak = Sim.PeakTemperature;
        bool hasMotor = Sim.MotorFuelRate > 0.0
            || Vessel.Parts.Any(p => p.Attached && p.Definition.Category == PartCategory.Engine);
        string instruments = (hasMotor, peak > 1.0) switch
        {
            (true, _) => TelemetryLine("hud.telemetry.motorFuelRate", Sim.MotorFuelRate * 1000.0)
                + " · " + TelemetryLine("hud.telemetry.thermal", peak),
            (false, true) => TelemetryLine("hud.telemetry.thermal", peak),
            _ => string.Empty,
        };
        if (peak > 1.0)
        {
            double tolerance = Vessel.Parts
                .Where(p => p.Attached)
                .Select(p => p.Definition.HeatTolerance)
                .DefaultIfEmpty(400)
                .Min();
            if (peak > tolerance * 0.7)
                instruments += Localized("hud.telemetry.thermal.alarm");
        }
        // La pasada queda registrada desde el primer contacto con aire.
        // La lectura visible se reserva para ascenso guiado o flujo relevante,
        // para no empujar fuera de la banda los sistemas de vuelo lento.
        if (Sim.ActiveAtmosphericPass is AtmosphericPassReport pass
            && FlightEnvelope.DynamicPressureKPa(Sim) is double pressure
            && (Guidance is not null || pressure >= 10
                || CoRotation.AirRelativeVelocity(Sim.CurrentBody, Sim.RigidBody.Position,
                    Sim.RigidBody.Velocity).Magnitude >= ThermalModel.MinHeatVelocity))
        {
            if (instruments.Length != 0) instruments += "\n";
            instruments += TelemetryLine("hud.telemetry.atmosphere", pressure,
                pass.PeakDragAcceleration / MathUtil.G0);
        }
        if (instruments.Length != 0)
            instruments += "\n";

        // Piezas con mecanica propia: carga electrica, booster solido, globo,
        // ruedas, aletas, paracaidas, torre de escape, carenado, sonda, RCS y
        // anillo de gravedad. Cada linea aparece solo si la nave lleva esa
        // pieza.
        string systems = PartSystemsText();

        // Maniobra planificada.
        string node = string.Empty;
        if (Node is not null)
        {
            node = NodeLine(
                Node.TimeUntil(Sim.Time),
                Node.ProgradeDeltaV,
                Node.RadialDeltaV,
                Node.TotalDeltaV,
                Node.BurnDuration(Vessel.EffectiveIsp, Vessel.MassFlow, Vessel.TotalMass));
        }

        // Transferencia planificada hacia el destino elegido.
        string transfer = string.Empty;
        if (Transfer is not null && Target is not null)
        {
            transfer = TransferLine(
                Target.DisplayName,
                Transfer.TotalDeltaV,
                Transfer.DepartureDeltaV,
                Transfer.ArrivalDeltaV,
                Transfer.TransferTime / 3600.0,
                WindowText(Transfer.HasWindow, Transfer.WaitTime(Sim.Time) / 3600.0));
        }
        else if (Target is not null)
        {
            // La causa la decide el planificador: el HUD solo la publica. Antes
            // esta linea afirmaba "hace falta estar en orbita" aunque el plan se
            // hubiera anulado por otra cosa (ya estar en la orbita del destino,
            // por ejemplo). Se pide el motivo sin buscar ventana, porque aca ya
            // se sabe que no hay plan; con los mismos datos que usa el vuelo.
            TransferBlock? reason = TransferPlanner.NoPlanReason(
                Sim.CurrentOrbit,
                Target.Orbit,
                Sim.CurrentBody.Mass,
                Sim.Time);

            // Sin motivo no se inventa una causa: el plan existe o el vuelo lo
            // anulo por fuera del planificador, y en ese caso solo se dice que
            // no hay plan.
            transfer = NoPlanLine(Target.DisplayName, reason);
        }

        // Piloto de maniobra en curso.
        string burnInfo = string.Empty;
        if (Burn is not null)
        {
            // La fase la traduce la pieza que la conoce (`BurnPhaseText`); aca
            // solo se arma el renglon con las cifras.
            burnInfo = "\n" + TelemetryLine(
                "hud.telemetry.pilot",
                BurnPhaseText(Burn.Phase),
                Burn.ExecutedDeltaV,
                Burn.ExecutedDeltaV + Burn.RemainingDeltaV,
                Burn.AlignmentError * MathUtil.Rad2Deg);
        }

        // Transferencia automatica en curso.
        if (TransferPilot is not null)
        {
            burnInfo += "\n" + TelemetryLine(
                "hud.telemetry.transferPilot",
                TransferPilot.Target.DisplayName,
                TransferPhaseText(TransferPilot.Phase));
        }

        // Resumen de la mision a partir del historial, no del instante actual.
        string record = string.Empty;
        if (Telemetry is not null && Telemetry.Samples.Count > 1)
        {
            record = MissionLine(
                Telemetry.PeakAltitude,
                Telemetry.PeakSpeed,
                Telemetry.PeakTemperature,
                Telemetry.InitialFuel,
                Telemetry.FinalFuel);
        }

        // Trucos de la partida. Se leen del simulador y no de una lista que arme
        // la escena, y la linea desaparece cuando no hay ninguno encendido,
        // igual que el panel de trucos de la referencia. Sin esto el jugador vuela
        // con combustible infinito y no sabe por que.
        string sandbox = Sim.Sandbox.Any
            ? "\n" + TelemetryLine("sandbox.line", SandboxFlags.ActiveNames(Sim.Sandbox))
            : string.Empty;

        return
            $"{AltitudeLine(Sim.Altitude)}\n" +
            TelemetryLine("hud.telemetry.speed", Sim.Speed, Sim.VerticalSpeed, Sim.HorizontalSpeed) + "\n" +
            descent +
            $"{orbit}\n" +
            TelemetryLine("hud.telemetry.fuel", Vessel.FuelMass, Vessel.TotalMass, Vessel.DeltaV) + "\n" +
            instruments +
            // El empuje va en toneladas-fuerza (tf) y no en toneladas (t), que en
            // el resto de la linea y del HUD es masa. Los dos numeros hablan del
            // mismo empuje: el maximo de la etapa activa, que es el que usa la
            // relacion empuje-peso. Antes el empuje era el del acelerador actual
            // y la sigla TWR el maximo, y la linea daba dos respuestas distintas
            // a la misma pregunta sin decirlo.
            TelemetryLine(
                "hud.telemetry.stage",
                Vessel.ActiveStageIndex + 1,
                Vessel.Stages.Count,
                Vessel.ActiveThrust,
                Vessel.ThrustToWeight(Sim.CurrentBody.SurfaceGravity)) + "\n" +
            // La escala trae su propio texto: el ToString del control de tiempo
            // agrega "(fisica)" o "(rieles)", que repite la palabra de modo,
            // usa otro vocabulario y lleva acento. El HUD la arma con el
            // multiplicador y deja que el modo lo diga la primera palabra.
            TelemetryLine("hud.telemetry.mode", mode, Sim.Warp.Speed) + guidance + anchor + damage +
            systems +
            docking +
            node +
            transfer +
            record +
            burnInfo +
            CrewText +
            ChallengeText +
            CareerText +
            sandbox +
            TutorialText +
            destroyed;
    }

    /// <summary>
    /// Línea de fondos de la carrera. Es la cifra que el jugador ve en vuelo y
    /// la que sube cuando acredita un premio; el texto va sin acentos como el
    /// resto del HUD. Sin carrera cargada no hay línea.
    /// </summary>
    public static string FundsLine(double? funds)
        => funds is null ? string.Empty : "\n" + TelemetryLine("hud.telemetry.funds", funds.Value);

    /// <summary>
    /// Estado de las piezas que tienen mecanica propia fuera de un motor
    /// liquido: carga electrica, booster solido, globo, ruedas, aletas,
    /// paracaidas, torre de escape, carenado, sonda, RCS y anillo de gravedad.
    /// Devuelve lasa formateadas, cada una precedida de su salto de
    /// linea, y vacio cuando la nave no lleva ninguna de esas piezas.
    ///
    /// No calcula fisica: lee del nucleo lo que las reglas ya resuelven
    /// (<see cref="BoosterRules"/>, <see cref="BalloonRules"/>,
    /// <see cref="TractionRules"/>, <see cref="ControlSurfaceRules"/>,
    /// <see cref="ParachuteRules"/>, <see cref="AbortRules"/>,
    /// <see cref="FairingSplit"/>, <see cref="ArtificialGravity"/>,
    /// <see cref="CrewMember"/>) y solo lo formatea con las unidades del
    /// proyecto. El par de las aletas llega del paso ya ejecutado
    /// (<see cref="FlightSimulator.ControlTorque"/>): el HUD no lo recalcula con
    /// la densidad, porque entonces estaria contando un alabeo que quizas no
    /// ocurrio. La fase y el area del paracaidas salen de la misma regla que
    /// aplica el vuelo, por el mismo motivo.
    /// </summary>
    private string PartSystemsText()
    {
        string text = string.Empty;
        var attached = Vessel.Parts.Where(part => part.Attached).ToList();

        // Booster solido: la ignicion es unica e irreversible, asi que el HUD
        // la nombra y muestra lo que le queda de combustion. La carga se quema
        // a ritmo constante, de modo que la fraccion de duracion que falta es
        // la fraccion de carga que queda.
        bool hasBooster = false;
        bool ignited = false;
        bool burning = false;
        double burnLeft = 0.0;
        double burnTotal = 0.0;

        foreach (PartInstance part in attached)
        {
            if (!part.Definition.SolidFuel)
            {
                continue;
            }

            hasBooster = true;
            ignited |= BoosterRules.Ignited(part);
            burning |= BoosterRules.IsBurning(part);
            burnTotal += part.Definition.BurnSeconds;
            burnLeft += part.Definition.BurnSeconds - BoosterRules.Burned(part);
        }

        if (hasBooster)
        {
            double left = System.Math.Max(0.0, burnLeft);
            string state = burning
                ? Localized("hud.telemetry.booster.burning")
                : ignited
                    ? Localized("hud.telemetry.booster.spent")
                    : Localized("hud.telemetry.booster.cold");
            string percent = burnTotal > 0 ? $" ({left / burnTotal:P0})" : string.Empty;

            text += "\n" + TelemetryLine("hud.telemetry.booster", left, burnTotal, percent, state);
        }

        // Globo: la reserva que queda es tiempo de sustentacion, no masa, y
        // solo sustenta con la bolsa inflada y aire suficiente.
        //
        // El estado nombra la causa real, que el nucleo ya distingue: reserva
        // agotada (RemainingGas), aire insuficiente (MinDensity) o bolsa
        // purgada. Antes se decidia solo con "sustenta" y "le queda gas", asi
        // que un globo purgado con Alt + clic en plena atmosfera informaba
        // "hace falta atmosfera": la causa equivocada, y encima la unica que el
        // jugador acababa de descartar al tocar el globo.
        //
        // Con aire suficiente y gas, si no sustenta es porque ninguna bolsa
        // esta inflada: IsInflated exige reserva y que no se la haya purgado,
        // asi que la unica causa posible es la purga.
        bool hasBalloon = false;
        bool sustains = false;
        double gas = 0.0;

        foreach (PartInstance part in attached)
        {
            if (!BalloonRules.IsBalloon(part.Definition))
            {
                continue;
            }

            hasBalloon = true;
            gas += BalloonRules.RemainingGas(part);
            sustains |= BalloonRules.Sustains(part, Sim.AirDensity);
        }

        if (hasBalloon)
        {
            bool hasAir = Sim.AirDensity > BalloonRules.MinDensity
                          && MathUtil.IsFinite(Sim.AirDensity);

            string state = sustains
                ? Localized("hud.telemetry.balloon.lifting")
                : !(gas > 0.0)
                    ? Localized("hud.telemetry.balloon.deflated")
                    : !hasAir
                        ? Localized("hud.telemetry.balloon.noAir")
                        : Localized("hud.telemetry.balloon.purged");

            // El globo no guarda "gas": lo que le queda es tiempo de
            // sustentacion, y ese es el nombre que el jugador necesita para
            // saber cuanto puede quedarse en el aire.
            text += "\n" + TelemetryLine("hud.telemetry.balloon", gas, state);
        }

        // Energia: la carga va en su propia linea para que una nave con bateria
        // y sin ruedas tambien la publique. Antes vivia dentro del bloque de
        // ruedas, asi que solo la mostraba la nave que podia rodar, aunque el
        // RCS y el anillo tambien gastan la misma bateria.
        //
        // La bateria es energia almacenada, no un caudal: "96/120" sin unidad
        // se leia como un gasto por segundo. La unidad es la del nucleo y la del
        // manual ("unidades"), la misma que usa la mochila del EVA.
        if (Vessel.PowerCapacity > 0.0)
        {
            text += "\n" + TelemetryLine("hud.telemetry.power", Vessel.PowerStored, Vessel.PowerCapacity) +
                    "   " + TelemetryLine("hud.telemetry.generation", Vessel.PowerGeneration);
        }

        var solarPanel = Sim.SolarPanel;
        if (solarPanel.State != SolarPanelState.Absent)
        {
            string solarKey = solarPanel.State switch
            {
                SolarPanelState.Lit => "hud.telemetry.solar.lit",
                SolarPanelState.Shadow => "hud.telemetry.solar.shadow",
                SolarPanelState.Disconnected => "hud.telemetry.solar.disconnected",
                SolarPanelState.NoBattery => "hud.telemetry.solar.noBattery",
                SolarPanelState.Full => "hud.telemetry.solar.full",
                _ => "hud.telemetry.solar.idle",
            };
            text += "\n" + TelemetryLine(solarKey, solarPanel.Rate);
        }

        // Ruedas: la bateria es lo que las mueve y el estado dice si estan
        // empujando. Los rechazos son los mismos que aplica
        // Vessel.ApplyTraction, en el mismo orden de importancia.
        //
        // La traccion disponible no es un empuje fijo: es la friccion de la
        // rueda contra el suelo, o sea el coeficiente por la carga que lleva
        // encima. La carga sale de repartir el peso de la nave entre las ruedas
        // unidas con la gravedad local del cuerpo, que es lo que ya hace el
        // paso de rodadura del simulador. El HUD no reimplementa esa cuenta ni
        // lee la gravedad por su cuenta: la pide a la misma puerta que usa el
        // paso (FlightSimulator.ContactGravityMagnitudeAt) y alimenta
        // TractionRules.WheelLoad y TractionRules.WheelThrust con los mismos
        // datos que Vessel.ApplyTraction, para no publicar la traccion de
        // referencia de la rueda suelta (0,5 tf) como si fuera la de la nave.
        int wheels = attached.Count(part => TractionRules.IsWheel(part.Definition));
        bool onGround = Sim.Mode == FlightMode.Landed;
        double traction = 0.0;

        if (wheels > 0)
        {
            double gravity = Sim.ContactGravityMagnitudeAt(Sim.RigidBody.Position);
            double wheelLoad = TractionRules.WheelLoad(Vessel.TotalMass, gravity, wheels);

            foreach (PartInstance part in attached)
            {
                if (!TractionRules.IsWheel(part.Definition))
                {
                    continue;
                }

                traction += TractionRules.WheelThrust(part.Definition, onGround, wheelLoad);
            }
        }

        if (wheels > 0)
        {
            string state = !onGround
                ? Localized("hud.telemetry.wheels.noContact")
                : !Vessel.HasControl
                    ? Localized("hud.telemetry.state.noControl")
                    : !(Vessel.PowerStored > 0)
                        ? Localized("hud.telemetry.state.noPower")
                        : traction > 0 && System.Math.Abs(Sim.Drive) > 0
                            ? Localized("hud.telemetry.wheels.driving")
                            : Localized("hud.telemetry.wheels.stopped");

            // La traccion va en toneladas-fuerza (tf), la misma unidad que el
            // empuje de la etapa, para que el jugador no la confunda con una
            // masa en toneladas.
            text += "\n" + TelemetryLine("hud.telemetry.wheels", traction, state);
        }

        // Aletas: el par que aplican con aire y hacia donde alabean. El numero
        // va en valor absoluto porque el signo se cuenta como estado: el jugador
        // ve A a la izquierda y D a la derecha, y el par conserva ese signo
        // (positivo es A). Sin densidad no hay par posible aunque haya eje, asi
        // que ese estado manda sobre los otros dos; con aire y el eje en cero la
        // aleta esta neutra y no gira nada.
        bool hasFin = false;

        foreach (PartInstance part in attached)
        {
            if (!ControlSurfaceRules.IsControlSurface(part.Definition))
            {
                continue;
            }

            hasFin = true;
            break;
        }

        if (hasFin)
        {
            double controlTorque = Sim.ControlTorque;
            string state = !(Sim.AirDensity > ControlSurfaceRules.MinDensity)
                ? Localized("hud.telemetry.fins.noAir")
                : !(System.Math.Abs(controlTorque) > 0.0)
                    ? Localized("hud.telemetry.fins.neutral")
                    : controlTorque > 0
                        ? Localized("hud.telemetry.fins.left")
                        : Localized("hud.telemetry.fins.right");

            text += "\n" + TelemetryLine(
                "hud.telemetry.fins", System.Math.Abs(controlTorque), state);
        }

        // Paracaidas: la pieza no tenia ninguna lectura en vuelo. El despliegue
        // se anunciaba una vez y el aviso se borraba a los cinco segundos; lo
        // unico que quedaba era la velocidad terminal de la linea de descenso,
        // que ademas desaparece sin aire. La linea publica el estado que el
        // nucleo guarda en la pieza y, desplegada, el area que aporta la fase
        // en curso. No rehace la cuenta: la fase, el area efectiva y la ventana
        // de despliegue salen de ParachuteRules, la misma regla que aplica el
        // vuelo.
        int parachutes = 0;
        int parachutesOpen = 0;
        double parachuteArea = 0.0;

        foreach (PartInstance part in attached)
        {
            if (!part.Definition.HasParachute)
            {
                continue;
            }

            parachutes++;
            parachuteArea += part.Definition.ParachuteArea;

            if (part.ParachuteDeployed)
            {
                parachutesOpen++;
            }
        }

        if (parachutes > 0)
        {
            if (parachutesOpen == 0)
            {
                // Plegado: lo que el jugador necesita saber para decidir cuando
                // abrirlo es el area que va a sumar y la ventana de velocidad
                // en la que el nucleo acepta el despliegue.
                text += "\n" + TelemetryLine(
                    "hud.telemetry.parachute.folded",
                    parachutes,
                    CountWord(
                        parachutes,
                        "hud.telemetry.parachute.packed.one",
                        "hud.telemetry.parachute.packed.many"),
                    parachuteArea,
                    ParachuteRules.MinDeploySpeed,
                    ParachuteRules.MaxDeploySpeed);
            }
            else
            {
                ParachutePhase phase = ParachuteRules.PhaseOf(Sim);
                double effective = ParachuteRules.EffectiveDeployedArea(Sim);

                // Con varias piezas el estado es por pieza: una abierta y otra
                // plegada no es lo mismo que todas abiertas, y el area efectiva
                // solo cuenta las abiertas.
                string unpacked = CountWord(
                    parachutesOpen,
                    "hud.telemetry.parachute.unpacked.one",
                    "hud.telemetry.parachute.unpacked.many");
                string opening = phase == ParachutePhase.Full
                    ? Localized("hud.telemetry.parachute.full")
                    : Localized("hud.telemetry.parachute.partial");

                text += parachutesOpen == parachutes
                    ? "\n" + TelemetryLine(
                        "hud.telemetry.parachute.deployed",
                        parachutesOpen,
                        unpacked,
                        effective,
                        opening)
                    : "\n" + TelemetryLine(
                        "hud.telemetry.parachute.mixed",
                        parachutesOpen,
                        unpacked,
                        parachutes - parachutesOpen,
                        CountWord(
                            parachutes - parachutesOpen,
                            "hud.telemetry.parachute.packed.one",
                            "hud.telemetry.parachute.packed.many"),
                        effective,
                        opening);
            }
        }

        // Torre de escape: el jugador solo se enteraba de la torre al pulsar el
        // aborto, y despues no habia ninguna senal de si seguia armada o de si
        // ya se habia gastado. La linea publica el estado que el nucleo ya
        // deduce: la torre unida y CanAbort en verdadero es "armada"; la torre
        // unida pero con el aborto rechazado lleva el motivo del nucleo; y la
        // pieza que sigue en la nave pero ya no esta unida es el unico rastro
        // del uso unico, porque AbortRules no guarda un contador (el aborto se
        // lleva la torre y deja Attached en falso). El nucleo no distingue el
        // aborto de una torre perdida por calor o por separar su etapa: las dos
        // dejan el mismo estado, asi que el texto las nombra juntas en vez de
        // inventar una diferencia que el codigo no tiene.
        //
        // El mismo recorrido cuenta los carenados. Las dos lineas se publican
        // por separado pero las dos cuentas piden la lista completa de piezas,
        // asi que se pagan en una pasada: una nave de 30 piezas se recorria dos
        // veces por fotograma para responder lo mismo.
        int towers = 0;
        int towersAttached = 0;
        int fairings = 0;
        int fairingsAttached = 0;

        foreach (PartInstance part in Vessel.Parts)
        {
            if (AbortRules.IsEscapeSystem(part.Definition))
            {
                towers++;

                if (part.Attached)
                {
                    towersAttached++;
                }
            }

            if (part.Definition.IsFairing)
            {
                fairings++;

                if (part.Attached)
                {
                    fairingsAttached++;
                }
            }
        }

        if (towers > 0)
        {
            if (towersAttached > 0)
            {
                bool armed = AbortRules.CanAbort(Vessel, out AbortRejection rejection);
                string state = armed
                    ? Localized("hud.telemetry.tower.armed")
                    : Localized("hud.telemetry.tower.blocked");

                text += "\n" + TelemetryLine(
                    "hud.telemetry.tower",
                    towersAttached,
                    CountWord(towersAttached, "hud.telemetry.tower.one", "hud.telemetry.tower.many"),
                    state);

                // El motivo es un dato del nucleo (AbortRejection) y la frase la
                // pone la tabla: el HUD solo elige la clave, igual que con las
                // fases. Copiar la condicion aca volveria a decidir algo que la
                // regla ya decidio.
                if (!armed)
                {
                    text += $"   {TowerReasonText(rejection)}";
                }
            }
            else
            {
                text += "\n" + TelemetryLine(
                    "hud.telemetry.tower",
                    towers,
                    CountWord(towers, "hud.telemetry.tower.one", "hud.telemetry.tower.many"),
                    Localized("hud.telemetry.tower.used"));
            }
        }

        // Carenado: la separacion solo se veia en el aviso del momento y
        // despues quedaba la masa como unico rastro. La linea aparece mientras
        // la pieza exista en la nave y dice si sigue puesta o ya se separo; en
        // los dos casos publica la velocidad a la que sale. Esa velocidad la
        // calcula y aplica el vuelo al crear los escombros, y el HUD la lee de
        // la misma fuente: no rehace la regla ni copia la perilla.
        //
        // Que pieza es un carenado lo decide PartDefinition.IsFairing, el unico
        // reconocimiento del nucleo: aca no se repiten el prefijo ni la
        // categoria. La linea cuenta tambien la pieza ya desprendida, que ya no
        // ofrece zona de activacion: por eso las dos cuentas salen del
        // recorrido de la torre, que mira Vessel.Parts entera, y no del
        // `attached` de mas abajo, que dejaria la pieza separada afuera y con
        // ella la linea de "se separo".
        if (fairings > 0)
        {
            double separation = Sim.FairingSeparationSpeed;

            if (fairingsAttached > 0)
            {
                string verb = fairingsAttached == 1
                    ? Localized("hud.telemetry.fairing.separates.one")
                    : Localized("hud.telemetry.fairing.separates.many");

                text += "\n" + TelemetryLine(
                    "hud.telemetry.fairing.attached",
                    fairingsAttached,
                    CountWord(
                        fairingsAttached,
                        "hud.telemetry.fairing.fitted.one",
                        "hud.telemetry.fairing.fitted.many"),
                    verb,
                    separation);
            }
            else
            {
                text += "\n" + TelemetryLine("hud.telemetry.fairing.separated", separation);
            }
        }

        // Sonda: el nucleo sin tripulacion que mantiene el mando y carga las
        // baterias. La linea publica su masa y la generacion que aporta, dos
        // datos que el jugador antes no tenia: solo se enteraba al perder el
        // mando. La generacion se lee de la definicion; el HUD no la recalcula.
        bool hasProbe = false;
        double probeMass = 0.0;
        double probeGeneration = 0.0;

        foreach (PartInstance part in attached)
        {
            if (!IsProbeCore(part.Definition))
            {
                continue;
            }

            hasProbe = true;
            probeMass += part.Definition.DryMass;
            probeGeneration += part.Definition.PowerGeneration;
        }

        if (hasProbe)
        {
            text += "\n" + TelemetryLine("hud.telemetry.probe", probeMass) +
                    "   " + TelemetryLine("hud.telemetry.probe.generation", probeGeneration);
        }

        // RCS: cuantos propulsores lleva, el empuje declarado de cada uno, la
        // autoridad que el simulador aplica al giro y el combustible de la
        // etapa en vuelo, que es la que drena. Antes el jugador solo lo notaba
        // por el movimiento. La autoridad y el combustible de la etapa son
        // valores que el nucleo ya resuelve; el HUD no los rehace.
        int thrusters = 0;
        double thrusterThrust = 0.0;

        foreach (PartInstance part in attached)
        {
            if (part.Definition.Category != PartCategory.Rcs)
            {
                continue;
            }

            thrusters++;
            thrusterThrust += part.Definition.Thrust;
        }

        if (thrusters > 0)
        {
            string noun = CountWord(
                thrusters,
                "hud.telemetry.rcs.thruster.one",
                "hud.telemetry.rcs.thruster.many");
            double stageFuel = Vessel.ActiveStageIndex < Vessel.Stages.Count
                ? Vessel.Stages[Vessel.ActiveStageIndex].FuelMass
                : Vessel.FuelMass;
            string state = !Vessel.HasControl
                ? Localized("hud.telemetry.state.noControl")
                : !Vessel.HasFuelInActiveStage
                    ? Localized("hud.telemetry.state.noFuel")
                    : !(Vessel.PowerStored > 0)
                        ? Localized("hud.telemetry.state.noPower")
                        : Localized("hud.telemetry.state.ready");

            text += "\n" + TelemetryLine(
                "hud.telemetry.rcs",
                thrusters,
                noun,
                thrusterThrust,
                Sim.ReactionAuthority,
                stageFuel,
                state);
        }

        // Anillo: el giro en curso y la gravedad que genera en su borde. La
        // velocidad angular la publica ArtificialGravity y la aceleracion sale
        // de su propia funcion, evaluada en el borde interior del anillo; el HUD
        // no rehace la cuenta. El radio lo publica el nucleo
        // (ActivationZones.GravityRingRadius), la misma fuente que usa el giro
        // de la zona: con la cuenta copiada aca, otra variante de anillo
        // mostraria una gravedad que el nucleo no usa. La zona es la que
        // reconoce la pieza, asi que no se repite aca el prefijo del id.
        ActivationZone? ringZone = ActivationZones.Zones(Vessel)
            .FirstOrDefault(zone => zone.Action == ActivationAction.SpinGravityRing);

        if (ringZone is not null)
        {
            double radius = ActivationZones.GravityRingRadius(ringZone.Part.Definition);
            double omega = ArtificialGravity.AngularVelocity(Sim);
            double gravity = ArtificialGravity
                .AccelerationAt(omega, Vec2d.Zero, new Vec2d(radius, 0.0), radius)
                .Magnitude;
            string state = omega > 0.0
                ? Localized("hud.telemetry.ring.spinning")
                : Localized("hud.telemetry.ring.stopped");

            text += "\n" + TelemetryLine("hud.telemetry.ring", omega, gravity, state);
        }

        // EVA: la mochila del tripulante que esta afuera y hacia donde mira.
        // El oxigeno lo informa el resumen de tripulacion; no se repite aca.
        CrewMember? outside = CrewRoster.Of(Vessel).Outside;
        if (outside is not null)
        {
            text += EvaLine(
                outside.Name,
                outside.Propellant,
                outside.MaxPropellant,
                outside.Angle * MathUtil.Rad2Deg);
        }

        return text;
    }

    /// <summary>
    /// Indica si la definicion es un nucleo de sonda: una pieza de mando sin
    /// tripulacion que genera energia. La capsula tambien es de mando y genera,
    /// pero lleva tripulacion, asi que no entra en esta linea.
    /// </summary>
    private static bool IsProbeCore(PartDefinition definition)
        => definition.Category == PartCategory.Command
           && definition.CrewCapacity == 0
           && definition.PowerGeneration > 0.0;

    /// <summary>
    /// Clave de la tabla para el motivo con el que <see cref="AbortRules.CanAbort"/>
    /// rechaza el aborto. La clave la da el nucleo en
    /// <see cref="AbortRules.ReasonKey"/>: es la misma que usa el aviso de vuelo,
    /// asi que la frase vive una sola vez, en la tabla. El HUD solo la pide
    /// prestada, igual que con las fases. Asi la tercera celda de la torre se lee
    /// en el idioma activo.
    /// </summary>
    private static string TowerReasonKey(AbortRejection rejection) => AbortRules.ReasonKey(rejection);

    /// <summary>Motivo del rechazo del aborto en el idioma activo.</summary>
    private static string TowerReasonText(AbortRejection rejection)
        => Localized(TowerReasonKey(rejection));

    /// <summary>
    /// Renglon de la telemetria en el idioma activo. La frase entera vive en la
    /// tabla con sus huecos (`{0:0.00} t`), igual que las cifras del selector de
    /// dificultad: el orden de las palabras lo decide la traduccion y las
    /// unidades no se mueven de la tabla. Las cifras se formatean con la cultura
    /// del jugador, que es la que ya usaba la interpolacion del HUD.
    /// </summary>
    private static string TelemetryLine(string key, params object?[] values)
        => string.Format(Localized(key), values);

    /// <summary>
    /// Palabra de una cuenta: la del singular o la del plural. Elige la clave y
    /// no agrega una "s" al final, porque el ingles flexiona distinto que el
    /// espanol ("1 packed", "2 packed") y la palabra completa vive en la tabla.
    /// </summary>
    private static string CountWord(int count, string singularKey, string pluralKey)
        => Localized(count == 1 ? singularKey : pluralKey);
}
