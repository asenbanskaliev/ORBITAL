using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Text;
using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Editor
{
    internal async Task C22LaunchSavedN9Design(SceneTree tree, string mode)
    {
        C22Assert(_vessel.Validate().IsValid
            && _vessel.Parts.Any(p => p.Definition.Id == "engine_hawk")
            && _vessel.Parts.Any(p => p.Definition.Id == "parachute_2x1"),
            "El editor no reabrió el diseño real guardado al preparar la órbita");
        if (mode is "nominal" or "fragile")
        {
            int before = _vessel.Parts.Count;
            double fundsBefore = _career.Funds;
            var offer = UpgradeTree.Find("upgrade_rcs") ?? throw new InvalidOperationException("No existe la mejora RCS");
            C22Key(Key.F7);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            string text = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(offer), offer.Cost);
            Button buy = _shop.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(x => x.IsVisibleInTree() && x.Text == text);
            C22Assert(_shop.IsOpen && _vessel.Parts.Count == 4, "No se abrió la tienda sobre el mismo cohete de referencia");
            Click(buy.GetGlobalRect().GetCenter());
            C22Assert(_career.Funds == fundsBefore - offer.Cost && CareerRules.IsUnlocked(_career, "rcs_thruster"),
                "La compra real no liberó RCS con su coste");
            C22Key(Key.F7);
            C22Assert(!_shop.IsOpen, "F7 no cerró la tienda");
            if (mode == "fragile")
            {
                if (_symmetry) C22Key(Key.X);
                await C22PlaceByInput(tree, "rcs_thruster", -2, 4, before + 1);
                await C22PlaceByInput(tree, "rcs_thruster", 1, 4, before + 2);
            }
            C22Assert(_vessel.Validate().IsValid && _vessel.Parts.Count == before + (mode == "fragile" ? 2 : 0),
                "La variante de contacto no quedó válida en el mismo editor");
            GD.Print($"C22N9TST BUILD OK case={mode} RCS={(mode == "fragile" ? 2 : 0)} funds={_career.Funds:F0}");
        }
        C22Key(Key.Enter);
    }
}

public partial class Main
{
    internal async Task C22CheckHardContact(SceneTree tree, string mode)
    {
        const string id = "challenge_return";
        const string landingStep = "step_landing";
        const string softStep = "step_soft_touch";
        bool unprotected = mode == "unprotected";
        bool softControl = mode == "soft";
        bool matched = mode is "nominal" or "fragile";
        bool fragile = mode == "fragile";
        double chosenPitch = 0.32;
        double descentTarget = matched ? -12.5 : softControl ? -3.2 : -8.5;
        FlightSimulator flight = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("Falta la carrera real");
        double initialFunds = income.Career.Funds;
        int initialMissions = income.Career.CompletedMissions;
        // Ni F5 ni F9 en este proceso: los retos anteriores vienen del perfil
        // realmente guardado, pero la nave fue lanzada nueva por el editor.
        C22RequireFlight(flight.Time < 2 && flight.Altitude < 1_000
            && _challengeProgress.IsCompleted(C22ChallengeId) && _challengeProgress.IsCompleted("challenge_orbit")
            && _challenge.Id == id && _challenge.CompletedStepCount == 0,
            "El vuelo nuevo no cargó legítimamente Regreso pendiente");
        for (int i = 0; i < 180 && flight.Mode == FlightMode.Physics; i++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && !flight.LandingPaid,
            $"La nave no partió de terreno seco real: {C22RepeatState(flight)}");
        if (matched)
            C22RequireFlight(flight.Vessel.Parts.Count(x => x.Attached && x.Definition.Id == "rcs_thruster") == (fragile ? 2 : 0)
                && C22Near(flight.CrashSpeed, fragile ? 2.5 : 5.5) && initialFunds == 385,
                $"El vuelo no conserva variante del editor: {mode}, tolerancia={flight.CrashSpeed:F3}, fondos={initialFunds:F0}");
        Challenge active = _challenge;
        ChallengeStep soft = active.Steps.Single(x => x.Id == softStep);
        await C22Hold(this, tree, Key.W, 50);
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Throttle >= 0.63,
            "Enter/W no iniciaron un despegue manual");
        Key? steering = null;
        Key? flare = null;
        double? anchor = null;
        double arc = 0;
        double peak = 0;
        async Task Observe(double targetTilt)
        {
            double vertical = flight.RigidBody.Position.AngleRadians - Math.PI / 2;
            double error = MathUtil.NormalizeAngle(flight.RigidBody.Angle - vertical - targetTilt)
                + 0.4 * flight.RigidBody.AngularVelocity;
            Key? next = error < -0.025 ? Key.A : error > 0.025 ? Key.D : null;
            if (next != steering)
            {
                if (steering is Key released) C22Press(released, false);
                if (next is Key pushed) C22Press(pushed, true);
                steering = next;
            }
            await C22Wait(tree, 1);
            C22RequireFlight(_sim == flight, "El recorrido cambió de nave activa");
            peak = Math.Max(peak, flight.Altitude);
            if (anchor is null && active.CompletedStepCount >= 1)
            {
                anchor = flight.RigidBody.Position.AngleRadians;
                GD.Print(FormattableString.Invariant($"C22N9TST TAKEOFF height={flight.Altitude:F3}"));
            }
            if (anchor is double point)
                arc = Math.Max(arc, Math.Abs(MathUtil.NormalizeAngle(flight.RigidBody.Position.AngleRadians - point))
                    * flight.CurrentBody.Radius);
        }

        try
        {
            for (int i = 0; i < 5400 && flight.Mode == FlightMode.Physics
                && flight.Altitude < 1_800; i++)
                await Observe(flight.Altitude > 220 ? chosenPitch : 0);
            C22RequireFlight(flight.Altitude >= 1_800 && flight.Mode == FlightMode.Physics
                && active.CompletedStepCount >= 1,
                $"No llegó a la altura de corte: arc={arc:F2} {C22RepeatState(flight)}");
            C22Press(Key.S, true);
            for (int i = 0; i < 80 && flight.Mode == FlightMode.Physics; i++)
                await Observe(0);
            C22Press(Key.S, false);
            C22RequireFlight(C22Near(flight.Throttle, 0), "S no cortó el empuje");
            bool deployed = false;
            bool priorMeasured = false;
            bool lastApproachDry = false;
            double contactTolerance = double.NaN;
            for (int i = 0; i < 12000 && flight.Mode == FlightMode.Physics; i++)
            {
                if (!priorMeasured && active.NextStep?.Id == landingStep)
                {
                    priorMeasured = true;
                    GD.Print(FormattableString.Invariant(
                        $"C22N9TST PRIOR OK arc={arc:F3} height={flight.Altitude:F3} softPending=True"));
                }
                if (!unprotected && !deployed && priorMeasured && flight.VerticalSpeed < -10
                    && flight.Altitude <= 320 && ParachuteRules.CanDeploy(flight).CanDeploy)
                {
                    C22TapFlightKey(Key.F);
                    deployed = flight.Vessel.DeployedParachuteArea > 0;
                    C22RequireFlight(deployed, "F no desplegó el paracaídas del jugador");
                }
                if (!unprotected && deployed && flight.Altitude <= 105)
                {
                    // Frenada manual W/S: el paracaídas solo dio 25 m/s, con
                    // pérdida de la nave. Solo cambia el ritmo de descenso entre
                    // el caso duro y su control, no el umbral del simulador.
                    var body = flight.RigidBody;
                    double gravity = flight.ContactGravityMagnitudeAt(body.Position);
                    double correction = Math.Clamp(1.25 * (descentTarget - flight.VerticalSpeed), -8, 14);
                    double force = flight.Vessel.ActiveThrust * MathUtil.G0;
                    C22RequireFlight(force > 0 && flight.Vessel.HasReachableFuel, "La frenada no dispone del motor del vuelo");
                    double target = Math.Clamp(Math.Max(0, gravity + correction) * body.Mass / force, 0, 0.45);
                    Key? nextFlare = flight.Throttle < target - 0.010 ? Key.W
                        : flight.Throttle > target + 0.010 ? Key.S : null;
                    if (nextFlare != flare)
                    {
                        if (flare is Key previous) C22Press(previous, false);
                        if (nextFlare is Key next) C22Press(next, true);
                        flare = nextFlare;
                    }
                    if (i % 60 == 0)
                        GD.Print(FormattableString.Invariant(
                            $"C22N9TST FLARE altitude={flight.Altitude:F3} vertical={flight.VerticalSpeed:F3} targetThrottle={target:F3} throttle={flight.Throttle:F3}"));
                }
                contactTolerance = flight.CrashSpeed;
                lastApproachDry = !_system.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians);
                if (i % 600 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"C22N9TST APPROACH arc={arc:F3} current={active.NextStep?.Id} dry={lastApproachDry} {C22RepeatState(flight)}"));
                await Observe(0);
            }
            await C22Wait(tree, 2);
            bool dry = !_system.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians);
            C22RequireFlight(priorMeasured && arc >= 2_000 && peak >= 1_000 && flight.CurrentBody.CodeName == "Earth"
                && lastApproachDry && dry && flight.LastImpactSpeed > 0
                && (softControl ? flight.LastImpactSpeed <= 5.0 && soft.IsMet(flight)
                    : flight.LastImpactSpeed > 5.0 && !soft.IsMet(flight) && !_challengeProgress.IsCompleted(id))
                && _challengeProgress.IsCompleted(C22ChallengeId) && _challengeProgress.IsCompleted("challenge_orbit"),
                $"No hay contacto terrestre probado con los pasos previos: dry={dry} arc={arc:F3} peak={peak:F3} steps={string.Join(',', active.CompletedStepIds)}; {C22RepeatState(flight)}");
            if (matched)
            {
                double cutoff = contactTolerance * FlightSimulator.CatastrophicImpactFactor;
                double impact = flight.LastImpactSpeed;
                C22RequireFlight(deployed && C22Near(contactTolerance, fragile ? 2.5 : 5.5)
                    && impact > 10.0 && impact < 22.0 && (fragile ? impact > cutoff : impact < cutoff),
                    $"El impacto {impact:F3} no separa los umbrales comparables; mínimo={contactTolerance:F3} corte={cutoff:F3}");
                GD.Print(FormattableString.Invariant(
                    $"C22N9TST TOLERANCE OK case={mode} min={contactTolerance:F3} catastrophic={cutoff:F3} impact={impact:F3}"));
            }
            if (unprotected || fragile)
                C22RequireFlight(flight.Mode == FlightMode.Destroyed && flight.LastDestruction == DestructionCause.Impact
                    && active.State == ChallengeState.Failed && _challengeProgress.IsFailed(id)
                    && !flight.LandingPaid && income.Career.Funds == initialFunds
                    && income.Career.CompletedMissions == initialMissions,
                    $"El caso de destrucción no terminó por impacto sin premio: {C22RepeatState(flight)}");
            else if (softControl)
                C22RequireFlight(deployed && flight.Mode == FlightMode.Landed
                    && active.State == ChallengeState.Completed && active.NextStep is null
                    && active.CompletedStepIds.SequenceEqual(new[] { "step_takeoff", "step_downrange", landingStep, softStep })
                    && _challengeProgress.IsCompleted(id) && _challengeProgress.CompletedSteps(id) == 4
                    && flight.LandingPaid && income.Career.Funds == initialFunds + 198
                    && income.Career.CompletedMissions == initialMissions + 1,
                    $"El control no completó Regreso o concedió un premio distinto de la misión ordinaria: {C22RepeatState(flight)}");
            else
                C22RequireFlight(deployed && flight.Mode == FlightMode.Landed
                    && active.State == ChallengeState.InProgress && active.NextStep?.Id == softStep
                    && active.CompletedStepIds.SequenceEqual(new[] { "step_takeoff", "step_downrange", landingStep })
                    && _challengeProgress.CompletedSteps(id) == 3
                    && income.Career.CompletedMissions - initialMissions is 0 or 1,
                    $"El golpe con F no quedó seco con paso suave pendiente: {C22RepeatState(flight)}");
            GD.Print(FormattableString.Invariant(
                $"C22N9TST OUTCOME OK case={mode} body=Earth dry=True arc={arc:F3} peak={peak:F3} impact={flight.LastImpactSpeed:F3} mode={flight.Mode} state={active.State} soft={soft.IsMet(flight)} steps={active.CompletedStepCount} funds={initialFunds:F0}->{income.Career.Funds:F0} missions={initialMissions}->{income.Career.CompletedMissions}"));
        }
        finally
        {
            if (steering is Key held) C22Press(held, false);
            if (flare is Key throttle) C22Press(throttle, false);
            C22Press(Key.S, false);
        }
    }
}
