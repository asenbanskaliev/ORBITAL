using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using RigidBody2D = Ors.Core.Physics.RigidBody2D;

namespace Ors.Game;

public partial class Main
{
    internal const string C22ChallengeFlightMode = "ORS_CI_C22_CHALLENGE_MODE";
    internal const string C22ChallengeId = "challenge_10km";
    internal const string C22ChallengeStepId = "step_5km";

    internal async Task C22CheckPlayerFlightControls(SceneTree tree)
    {
        FlightSimulator launched = _sim;
        // Main inicia en Physics medio metro sobre el suelo. Esperar el primer
        // contacto real, sin forzar modo ni tocar los recursos de la nave.
        for (int frames = 0; frames < 180 && launched.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        PartInstance engine = launched.Vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri");
        PartInstance tank = launched.Vessel.Parts.Single(p => p.Definition.Id == "tank_1x2");
        C22RequireFlight(launched.Mode == FlightMode.Landed && !engine.EngineOn && !_paused && !Piloting
            && launched.Time > 0 && tank.Fuel > 0,
            $"La nave no quedo en suelo bajo control manual: modo={launched.Mode}, motor={engine.EngineOn}, pausa={_paused}, piloto={Piloting}, t={launched.Time}");

        if (C22ShortHopEnabled)
            await C22CheckNoInitialPadReward(tree, launched);

        // La foto de Main es Physics a t=0. Este contacto natural da un estado
        // Landed posterior y permite detectar si Enter omitiera la nueva foto.
        double landedFuel = tank.Fuel;
        double launchTime = launched.Time;
        var launchPosition = launched.RigidBody.Position;
        GD.Print(FormattableString.Invariant($"C22FLIGHTTST PAD mode={launched.Mode} time={launchTime:F6}"));
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(_sim == launched && launched.Mode == FlightMode.Physics && engine.EngineOn
            && _revert.CanRevertToLaunch, "Enter no activo el motor y no puso la nave en fisica");
        GD.Print("C22FLIGHTTST LAUNCH OK");

        double start = _throttle;
        C22Sample up = await C22Hold(this, tree, Key.W, 12);
        await C22Wait(tree, 2);
        C22RequireFlight(!Input.IsKeyPressed(Key.W) && up.Throttle > start && up.Throttle < 1
            && C22Near(up.SimThrottle, up.Throttle) && C22Near(_throttle, up.Throttle)
            && C22Near(_sim.Throttle, _throttle),
            "W no subio el acelerador o siguio cambiandolo al soltarlo");
        C22Sample down = await C22Hold(this, tree, Key.S, 4);
        await C22Wait(tree, 2);
        C22RequireFlight(!Input.IsKeyPressed(Key.S) && down.Throttle > 0 && down.Throttle < up.Throttle
            && C22Near(down.SimThrottle, down.Throttle) && C22Near(_throttle, down.Throttle)
            && C22Near(_sim.Throttle, _throttle),
            "S no bajo el acelerador o siguio cambiandolo al soltarlo");

        C22Sample left = await C22Hold(this, tree, Key.A, 3);
        await C22Wait(tree, 2);
        C22RequireFlight(C22Near(left.Turn, 1) && C22Near(left.SimTurn, 1)
            && !Input.IsKeyPressed(Key.A) && C22Near(_turn, 0) && C22Near(_sim.TurnAxis, 0),
            "El mando A no llego al simulador o quedo pegado");
        C22Sample right = await C22Hold(this, tree, Key.D, 3);
        await C22Wait(tree, 2);
        C22RequireFlight(C22Near(right.Turn, -1) && C22Near(right.SimTurn, -1)
            && !Input.IsKeyPressed(Key.D) && C22Near(_turn, 0) && C22Near(_sim.TurnAxis, 0),
            "El mando D no llego al simulador o quedo pegado");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST AXES throttle={start:F3}->{up.Throttle:F3}->{down.Throttle:F3} sim={up.SimThrottle:F3}/{down.SimThrottle:F3} turn={left.SimTurn:F0}/{right.SimTurn:F0} released=0"));
        GD.Print("C22FLIGHTTST CONTROLS OK");

        C22TapFlightKey(Key.F4);
        C22RequireFlight(_sim != launched && _sim.Mode == FlightMode.Landed
            && C22Near(_sim.Time, launchTime) && (_sim.RigidBody.Position - launchPosition).SqrMagnitude < 1e-8
            && !_sim.Vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri").EngineOn
            && C22Near(_sim.Vessel.Parts.Single(p => p.Definition.Id == "tank_1x2").Fuel, landedFuel),
            "F4 no restauro la foto nueva de Enter, la posicion o el combustible al contacto");
        GD.Print("C22FLIGHTTST REVERT OK");
        await C22CheckAltitudeAndDescent(tree);
    }

    private async Task C22CheckAltitudeAndDescent(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("No se cargo la carrera");
        PartInstance chute = flight.Vessel.Parts.Single(p => p.Definition.Id == "parachute_2x1");
        double initialFunds = income.Career.Funds;
        int initialMissions = income.Career.CompletedMissions;
        string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
        string[] initialFiles = C22ProfileSnapshot(profile);
        C22RequireFlight(flight.Mode == FlightMode.Landed && chute.Attached && !chute.ParachuteDeployed,
            "Se necesita el mismo vuelo revertido y su paracaidas cerrado");
        await C22Wait(tree, 2);
        C22RequireFlight(!income.HasArmedLanding, "Aterrizar desde el inicio no debe armar la mision");
        C22TapFlightKey(Key.F);
        C22RequireFlight(!chute.ParachuteDeployed, "F abrio el paracaidas en el suelo");
        GD.Print("C22FLIGHTTST PAD CHUTE REFUSED");

        // Enter con acelerador cero vuelve al suelo antes de que W pueda
        // generar sustentacion. Preparar el mando en el suelo antes de encender.
        await C22Hold(this, tree, Key.W, 80);
        C22RequireFlight(flight.Mode == FlightMode.Landed && C22Near(flight.Throttle, 1)
            && !flight.Vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri").EngineOn,
            "W no preparo el acelerador sin encender el motor en la plataforma");
        if (C22ShortHopEnabled)
        {
            await C22CheckShortHopAndPause(tree, flight, income, profile, initialFiles);
            return;
        }

        string padState = C22LiftState(flight);
        C22TapFlightKey(Key.Enter);
        string ignitionState = C22LiftState(flight);
        GD.Print($"C22FLIGHTTST PAD STATE {padState}");
        GD.Print($"C22FLIGHTTST IGNITION {ignitionState}");
        C22RequireFlight(flight.Mode == FlightMode.Physics, $"Enter no inicio el segundo despegue: {ignitionState}");
        C22Press(Key.W, true);
        double peakAltitude = flight.Altitude;
        Key? steeringKey = null;
        try
        {
            for (int frames = 0; frames < 2400 && flight.Mode == FlightMode.Physics && flight.Altitude < 1_000.0; frames++)
            {
                C22RequireFlight(!income.HasArmedLanding,
                    FormattableString.Invariant($"Carrera armada antes de 1000 m: alt={flight.Altitude:F3}"));
                C22SteerForAscent(flight, ref steeringKey);
                await C22Wait(tree, 1);
                peakAltitude = System.Math.Max(peakAltitude, flight.Altitude);
                if (frames is 0 or 4 or 19)
                    GD.Print($"C22FLIGHTTST ASCENT SAMPLE frame={frames + 1} {C22LiftState(flight)}");
            }
        }
        finally
        {
            if (steeringKey is Key held)
                C22Press(held, false);
            C22Press(Key.W, false);
        }

        double crossedAt = flight.Altitude;
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics
            && crossedAt >= 1_000.0 && flight.VerticalSpeed > 0 && income.HasArmedLanding,
            FormattableString.Invariant(
                $"Despegue de 1000 m no verificado: maxima={peakAltitude:F3} impacto={flight.LastImpactSpeed:F3} armado={income.HasArmedLanding}; {C22LiftState(flight)}"));
        C22RequireFlight(C22Near(income.Career.Funds, initialFunds) && income.Career.CompletedMissions == initialMissions
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            "Superar 1000 m cambio el saldo, las misiones o los archivos del perfil");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST THRESHOLD altitude={crossedAt:F3} funds={initialFunds:F0} missions={initialMissions} files={initialFiles.Length}"));
        GD.Print("C22FLIGHTTST ALTITUDE OK");

        string? challengeMode = System.Environment.GetEnvironmentVariable(C22ChallengeFlightMode);
        if (challengeMode is "save" or "omit")
            await C22CheckChallengeInMemory(tree, flight, profile, initialFiles);

        await C22Hold(this, tree, Key.S, 80);
        C22RequireFlight(C22Near(_throttle, 0) && C22Near(flight.Throttle, 0), "S no corto el acelerador del ascenso");
        if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_CRASH_CASE") == "active")
        {
            await C22CheckCrashOutcome(tree, flight, income, profile, initialFiles, completedBefore: false);
            return;
        }

        for (int frames = 0; frames < 4800 && flight.Mode == FlightMode.Physics
            && !(flight.Altitude <= 2_000 && flight.VerticalSpeed <= -10
                && ParachuteRules.CanDeploy(flight).CanDeploy); frames++)
            await C22Wait(tree, 1);

        double deploymentAltitude = flight.Altitude;
        double deploymentSpeed = flight.VerticalSpeed;
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && deploymentAltitude > 0
            && deploymentAltitude <= 2_000 && deploymentSpeed <= -10 && !chute.ParachuteDeployed,
            FormattableString.Invariant(
                $"No hubo descenso apto para F: alt={deploymentAltitude:F3} v={deploymentSpeed:F3} modo={flight.Mode}"));
        C22TapFlightKey(Key.F);
        C22RequireFlight(chute.Attached && chute.ParachuteDeployed && flight.Vessel.DeployedParachuteArea > 0,
            "La tecla F no abrio el paracaidas durante el descenso");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST DEPLOY altitude={deploymentAltitude:F3} verticalSpeed={deploymentSpeed:F3} area={flight.Vessel.DeployedParachuteArea:F1}"));
        GD.Print("C22FLIGHTTST PARACHUTE OK");

        C22RequireFlight(!File.Exists(GameFlow.CareerPath)
            && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath),
            "La carrera, la partida o los desafios se escribieron antes del contacto");
        string? airborneSlot = System.Environment.GetEnvironmentVariable(C22ReplayMode) == "1"
            ? C22SaveForLandingReplay(flight)
            : null;
        for (int frames = 0; frames < 8400 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);

        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST CONTACT mode={flight.Mode} altitude={flight.Altitude:F3} verticalSpeed={flight.VerticalSpeed:F3} impact={flight.LastImpactSpeed:F3}"));
        C22RequireFlight(_sim == flight && (flight.Mode is FlightMode.Landed or FlightMode.Splashed),
            "El descenso del diseno inicial no termino en contacto sin destruir la nave");
        GD.Print("C22FLIGHTTST CONTACT OK");
        await C22CheckLandingRewardAndSave(tree, flight, income, initialFunds, initialMissions, challengeMode, airborneSlot);
    }

    private async Task C22CheckChallengeInMemory(
        SceneTree tree, FlightSimulator flight, string profile, string[] initialFiles)
    {
        C22RequireFlight(_challenge.Id == C22ChallengeId && _challenge.CompletedStepCount == 0,
            "El desafio inicial no empezo sin pasos");
        Key? steeringKey = null;
        try
        {
            C22Press(Key.W, true);
            for (int frames = 0; frames < 4800 && flight.Mode == FlightMode.Physics
                && !_challenge.CompletedStepIds.Contains(C22ChallengeStepId); frames++)
            {
                C22RequireFlight(flight.Altitude < 5_000.0 || _challenge.CompletedStepCount == 1,
                    "La altura real supero 5 km sin avanzar el desafio");
                C22SteerForAscent(flight, ref steeringKey);
                await C22Wait(tree, 1);
            }
        }
        finally
        {
            if (steeringKey is Key held)
                C22Press(held, false);
            C22Press(Key.W, false);
        }

        // El hito del desafio mide la altura sobre la superficie.
        C22RequireFlight(flight.Altitude >= 5_000.0
            && C22ChallengeStepInMemory(expected: true)
            && !File.Exists(GameFlow.ChallengePath) && !File.Exists(GameFlow.SavePath)
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            $"No se avanzo solo en memoria: altMar={flight.AltitudeAboveSeaLevel:F3} altSuelo={flight.Altitude:F3} pasos={_challenge.CompletedStepCount}; {C22LiftState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"C22CHALLENGETST MEMORY OK altitude={flight.Altitude:F3} steps={_challenge.CompletedStepCount} challengeFile=False slot=False"));
    }

    internal bool C22ChallengeStepInMemory(bool expected)
        => _challenge.Id == C22ChallengeId
            && _challenge.CompletedStepCount == (expected ? 1 : 0)
            && _challenge.CompletedStepIds.Contains(C22ChallengeStepId) == expected
            && _challengeProgress.CompletedSteps(C22ChallengeId) == (expected ? 1 : 0);

    internal bool C22CareerRestored()
        => _income is not null && _income.Career.CompletedMissions == 1
            && C22Near(_income.Career.Funds, 1398);

    private void C22ProbeF5SecondFileFailure(string paidCareerJson, int expectedMissions)
    {
        Editor.C22ValidateProfile(fresh: false);
        string challengePath = GameFlow.ChallengePath;
        string backupPath = challengePath + PlayerFile.BackupSuffix;
        C22RequireFlight(!File.Exists(challengePath) && !Directory.Exists(challengePath)
            && !File.Exists(backupPath) && !Directory.Exists(backupPath) && !File.Exists(GameFlow.SavePath)
            && C22ChallengeStepInMemory(expected: true), "C21 740 exige un perfil nuevo y el paso real pendiente de F5");

        // Fixture de generación anterior; no modifica el avance que consiguió la partida.
        File.WriteAllText(challengePath, new ChallengeProgress().ToJson());
        string priorHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(challengePath)));
        // El handle permite lecturas pero niega escritura y reemplazo en Windows.
        using (File.Open(challengePath, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read))
        {
            C22TapFlightKey(Key.F5);
            C22RequireFlight(_hud.MessageText.StartsWith("La partida se guardo, pero no el progreso de desafios:",
                StringComparison.Ordinal), $"F5 no anuncio fallo del segundo archivo: {_hud.MessageText}");
        }
        C22RequireFlight(File.Exists(GameFlow.SavePath) && File.Exists(challengePath)
            && !File.Exists(backupPath), "C21 740 produjo rutas de persistencia inesperadas");
        var savedFleet = FleetSaveService.LoadFile(GameFlow.SavePath, _system, out bool backup, out int? missions);
        var persisted = ChallengeProgress.LoadFile(challengePath, out bool challengeBackup);
        string afterHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(challengePath)));
        C22RequireFlight(!backup && savedFleet.Count == 1 && savedFleet[0].Mode == FlightMode.Landed
            && savedFleet[0].LandingPaid && missions == expectedMissions
            && !challengeBackup && persisted.CompletedSteps(C22ChallengeId) == 0
            && C22ChallengeStepInMemory(expected: true) && priorHash == afterHash
            && paidCareerJson == File.ReadAllText(GameFlow.CareerPath),
            "C21 740 no conservo el desafio anterior, la carrera o la nueva partida legible");
        GD.Print($"C21740TST F5 PARTIAL OK missions={missions} oldChallengeSha256={priorHash} durableChallengeSteps=0 memoryChallengeSteps=1");
    }

    private async Task C22CheckLandingRewardAndSave(
        SceneTree tree, FlightSimulator flight, FlightIncome income, double initialFunds, int initialMissions,
        string? challengeMode, string? airborneSlot)
    {
        // P5/C3: el pago se persiste al tocar tierra sin necesitar F5.
        // N12 conserva por separado la foto previa al primer cobro.
        const double expectedReward = 198;
        double expectedFunds = initialFunds + expectedReward;
        int expectedMissions = initialMissions + 1;
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.LandingPaid
            && !income.HasArmedLanding && C22Near(income.Career.Funds, expectedFunds)
            && income.Career.CompletedMissions == expectedMissions,
            $"El contacto no acredito una mision terrestre: modo={flight.Mode}, saldo={income.Career.Funds}, misiones={income.Career.CompletedMissions}, cobrado={flight.LandingPaid}");
        C22RequireFlight(File.Exists(GameFlow.CareerPath)
            && (airborneSlot is null
                ? !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath)
                : File.ReadAllText(GameFlow.SavePath) == airborneSlot && File.Exists(GameFlow.ChallengePath)),
            "El cobro no guardo solo carrera.json o modifico la foto en vuelo");
        string paidCareerJson = File.ReadAllText(GameFlow.CareerPath);
        CareerState paidCareer = CareerState.FromJson(paidCareerJson);
        C22RequireFlight(C22Near(paidCareer.Funds, expectedFunds)
            && paidCareer.CompletedMissions == expectedMissions,
            "El disco no conserva el saldo y la mision ya acreditados");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST REWARD reward={expectedReward:F0} funds={paidCareer.Funds:F0} missions={paidCareer.CompletedMissions} slot={airborneSlot is not null} challengeFile={airborneSlot is not null}"));
        GD.Print("C22FLIGHTTST REWARD OK");

        // P6: observar la etiqueta real; los frames son el reloj fijo del runner.
        string paidNotice = Hud.LandedPaidNotice(expectedReward, expectedFunds);
        C22RequireFlight(_hud.MessageText == paidNotice, $"Aviso de cobro incorrecto: {_hud.MessageText}");
        await C22Wait(tree, 288); // 4,8 s a 60 Hz
        C22RequireFlight(_hud.MessageText == paidNotice, "El aviso de cobro desaparecio antes de 4,8 s");
        await C22Wait(tree, 24); // 5,2 s acumulados
        C22RequireFlight(_hud.MessageText.Length == 0, $"El aviso no se borro tras 5,2 s: {_hud.MessageText}");
        C22RequireFlight(C22Near(income.Career.Funds, expectedFunds)
            && income.Career.CompletedMissions == expectedMissions
            && paidCareerJson == File.ReadAllText(GameFlow.CareerPath),
            "Permanecer en el suelo repitio el cobro o cambio carrera.json");
        GD.Print("C22FLIGHTTST REWARD HUD OK");

        if (airborneSlot is not null)
        {
            C22TapFlightKey(Key.F9);
            C22RequireFlight(_sim != flight, "F9 no cargo una instancia nueva del vuelo");
            await C22CheckNoSecondLandingReward(tree, "f9", airborneSlot, paidCareerJson);
            return;
        }

        if (challengeMode == "omit")
        {
            C22RequireFlight(C22ChallengeStepInMemory(expected: true)
                && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath),
                "El desafio no seguia vivo solo en memoria al cerrar sin F5");
            GD.Print("C22CHALLENGETST OMIT CLOSE OK");
            return;
        }

        if (System.Environment.GetEnvironmentVariable("ORS_CI_C21_F5_SECOND_FILE") == "1")
            C22ProbeF5SecondFileFailure(paidCareerJson, expectedMissions);

        // P7/C5: seguir la entrada F5, leer ambos primarios y comprobar sus datos.
        string expectedProgress = _challengeProgress.ToJson();
        C22TapFlightKey(Key.F5);
        const string savePrefix = "Partida guardada en ";
        string saveNotice = _hud.MessageText;
        string expectedNotice = savePrefix + GameFlow.SavePath;
        // La ruta temporal de CI excede el ancho del HUD. El prefijo visible
        // debe corresponder a la ruta real aunque la etiqueta añada "...".
        bool pathShown = saveNotice == expectedNotice
            || (saveNotice.StartsWith(savePrefix, StringComparison.Ordinal)
                && saveNotice.Length > savePrefix.Length + 3
                && saveNotice.EndsWith("...", StringComparison.Ordinal)
                && expectedNotice.StartsWith(saveNotice[..^3], StringComparison.Ordinal));
        C22RequireFlight(File.Exists(GameFlow.SavePath) && File.Exists(GameFlow.ChallengePath)
            && pathShown,
            $"F5 no guardo partida/desafios o no anuncio la ruta: {_hud.MessageText}");
        var savedFleet = FleetSaveService.LoadFile(
            GameFlow.SavePath, _system, out bool slotBackup, out int? missionsAtSave);
        C22RequireFlight(!slotBackup && savedFleet.Count == 1
            && savedFleet[0].Mode == FlightMode.Landed && savedFleet[0].LandingPaid
            && (savedFleet[0].RigidBody.Position - flight.RigidBody.Position).SqrMagnitude < 1e-8
            && missionsAtSave == expectedMissions,
            "La partida primaria no guarda el contacto, el cobro y la foto de misiones");
        ChallengeProgress savedProgress = ChallengeProgress.FromJson(File.ReadAllText(GameFlow.ChallengePath));
        C22RequireFlight(savedProgress.ToJson() == expectedProgress
            && paidCareerJson == File.ReadAllText(GameFlow.CareerPath),
            "F5 no guardo el progreso de desafios o altero la carrera");
        // F9 del jugador recupera una instancia nueva del contacto ya cobrado.
        // No pretende repetir N12: ese caso exige un guardado anterior al cobro.
        C22TapFlightKey(Key.F9);
        await C22Wait(tree, 2);
        C22RequireFlight(_sim != flight && _sim.Mode == FlightMode.Landed && _sim.LandingPaid
            && (_sim.RigidBody.Position - flight.RigidBody.Position).SqrMagnitude < 1e-8
            && C22Near(income.Career.Funds, expectedFunds)
            && income.Career.CompletedMissions == expectedMissions
            && paidCareerJson == File.ReadAllText(GameFlow.CareerPath),
            "F9 no restauro el aterrizaje cobrado o altero la recompensa");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST SAVED RELOADED missionsAtSave={missionsAtSave} funds={income.Career.Funds:F0} landedPaid={_sim.LandingPaid}"));
        GD.Print("C22FLIGHTTST SAVE OK");
        if (challengeMode == "save")
        {
            C22RequireFlight(savedProgress.CompletedSteps(C22ChallengeId) == 1,
                "F5 no persistio el paso real de 5 km");
            GD.Print("C22CHALLENGETST SAVE CLOSE OK");
        }
    }

    // Las piezas tienen el borde izquierdo alineado, no sus centros. El motor
    // queda lateral al centro de masa y un ascenso con solo W vuelca la nave.
    // Corregir el rumbo como un jugador: leer la inclinacion y pulsar A/D,
    // sin escribir el angulo, el acelerador directo ni la trayectoria.
    private static void C22SteerForAscent(FlightSimulator flight, ref Key? held)
    {
        RigidBody2D body = flight.RigidBody;
        double vertical = body.Position.AngleRadians - System.Math.PI / 2.0;
        double tilt = MathUtil.NormalizeAngle(body.Angle - vertical);
        double predictedTilt = tilt + 0.4 * body.AngularVelocity;
        Key? next = predictedTilt < -0.02 ? Key.A : predictedTilt > 0.02 ? Key.D : null;
        if (held == next)
            return;

        if (held is Key previous)
            C22Press(previous, false);
        if (next is Key correction)
            C22Press(correction, true);
        held = next;
    }

    // La sonda usa el mismo calculo de empuje sobre una copia para no tocar
    // el gimbal ni el cuerpo del vuelo real, que solo responde a las teclas.
    private string C22LiftState(FlightSimulator flight)
    {
        Vessel vessel = flight.Vessel;
        PartInstance engine = vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri");
        RigidBody2D body = flight.RigidBody;
        Vec2d up = body.Position.Normalized;
        var probe = new RigidBody2D(body.Position, body.Velocity, body.Mass, body.Inertia)
        {
            Angle = body.Angle,
            LocalCenterOfMass = body.LocalCenterOfMass,
        };
        Vessel copy = vessel.Clone();
        copy.HasControl = vessel.HasControl;
        copy.ApplyThrust(probe, flight.Throttle, flight.TurnAxis);
        double radialThrust = Vec2d.Dot(probe.AccumulatedForce, up);
        double normalAlignment = Vec2d.Dot(Vec2d.FromAngle(body.Angle + System.Math.PI / 2.0), up);
        double surfaceAngle = MathUtil.PositiveAngle(body.Position.AngleRadians);
        double surfaceRadius = _system.SurfaceRadiusAt(flight.CurrentBody, surfaceAngle);
        bool water = _system.IsWaterAt(flight.CurrentBody, surfaceAngle);
        double gravity = flight.ContactGravityMagnitudeAt(body.Position);
        return FormattableString.Invariant(
            $"modo={flight.Mode} t={flight.Time:F3} alt={flight.Altitude:F3} vr={flight.VerticalSpeed:F3} planeta={flight.CurrentBody.CodeName} superficie={surfaceRadius:F3} agua={water} angulo={surfaceAngle:F6} alineacion={normalAlignment:F6} motor={engine.EngineOn} unido={engine.Attached} etapa={engine.StageIndex}/{vessel.ActiveStageIndex} piloto={Piloting} control={vessel.HasControl} acelerador={_throttle:F3}/{flight.Throttle:F3} giro={flight.TurnAxis:F3} combustible={vessel.FuelMass:F3}/{vessel.HasReachableFuel} masa={vessel.TotalMass:F3}/{body.Mass:F3} descentreMotor={engine.LocalCenter.X - body.LocalCenterOfMass.X:F3} empujeRadialKN={radialThrust:F3} pesoLocalKN={body.Mass * gravity:F3} parMotorKNm={probe.AccumulatedTorque:F3}");
    }

    internal static string[] C22ProfileSnapshot(string profile) =>
        Directory.EnumerateFiles(profile, "*", SearchOption.AllDirectories)
            .Where(path => Path.GetFileName(path).Contains(".json", StringComparison.OrdinalIgnoreCase))
            .Select(path => Path.GetRelativePath(profile, path) + ":" +
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))))
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();


    private static void C22TapFlightKey(Key key)
    {
        GD.Print($"C22FLIGHTTST INPUT {key}");
        C22Press(key, true);
        C22Press(key, false);
    }

    private static void C22RequireFlight(bool condition, string detail)
    {
        if (!condition)
            throw new InvalidOperationException(detail);
    }
}
