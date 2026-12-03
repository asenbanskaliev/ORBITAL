using System;
using System.IO;
using Godot;
using Ors.Core.Career;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartCareerMissionRuleSelfTest()
    {
        string profile = Path.Combine(Path.GetTempPath(), $"ors-mission-rule-{Guid.NewGuid():N}");
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Main scene)
            {
                throw new InvalidOperationException("falta Main");
            }

            Directory.CreateDirectory(profile);
            GameFlow.UseUserDataDir(profile);
            RunCareerMissionRule(scene);
            GD.Print("CAREERMISSION OK");
            SelfTest.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"CAREERMISSION FALLIDO {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
        finally
        {
            GameFlow.ResetUserDataDir();
            if (Directory.Exists(profile))
            {
                Directory.Delete(profile, recursive: true);
            }
        }
    }

    private static void RunCareerMissionRule(Main scene)
    {
        const double frame = 0.02;
        var sim = C22LanderProbe(scene._system, scene._system.Require("Moon"), 2.0);
        C22BrakeToContact(sim, frame);
        MissionRuleAssert(sim.Mode == FlightMode.Landed, "precondicion: contacto inicial semilla");

        var career = CareerRules.NewCareer();
        double start = career.Funds;
        double prize = CareerRules.MissionReward;
        MissionRuleAssert(prize > 0.0, "precondicion: premio positivo");
        string file = GameFlow.CareerPath;
        career.SaveFile(file);
        var originalState = File.ReadAllText(file);
        scene._income = new FlightIncome(career);
        scene._sim = sim;
        scene.AnnounceFlightEvents();

        // Un salto físicamente distinto pero demasiado bajo no arma el premio.
        double hopAltitude = CareerMissionClimb(scene, sim, 50.0, 7.0);
        double hopPeak = CareerMissionLand(scene, sim);
        MissionRuleAssert(Math.Max(hopAltitude, hopPeak) < FlightIncome.TakeoffAltitude, "salto superó el límite");
        MissionRuleAssert(career.CompletedMissions == 0 && C22Near(career.Funds, start)
            && File.ReadAllText(file) == originalState, "un salto bajo cobró una misión");
        GD.Print($"CAREERMISSION short_hop peak={Math.Max(hopAltitude,hopPeak):0} missions={career.CompletedMissions} funds={career.Funds:0} ok=True");

        // Despegue real, guardado moderno en el aire y primer contacto seguro.
        double firstTakeoff = CareerMissionClimb(scene, sim, 1_020.0, 22.0);
        bool appliedSave = ApplySaveKey(Key.F5, sim, null, scene._system, GameFlow.SystemPath, GameFlow.SavePath,
            out _, out bool saved, out _, null, career.CompletedMissions);
        MissionRuleAssert(appliedSave && saved, "guardar antes del primer aterrizaje");
        CareerMissionLand(scene, sim);
        CareerMissionCheckBalance(career, file, start + prize, 1);
        scene.AnnounceFlightEvents();
        CareerMissionCheckBalance(career, file, start + prize, 1);
        GD.Print($"CAREERMISSION first ascent={firstTakeoff:0} missions=1 disk={start + prize:0} repeat=0 ok=True");

        // Sigue siendo el mismo simulador y nave, sin reemplazar la observación
        // ni tocar la marca del premio. Sólo el nuevo ascenso vuelve a armarla.
        double secondTakeoff = CareerMissionClimb(scene, sim, 1_020.0, 22.0);
        CareerMissionLand(scene, sim);
        CareerMissionCheckBalance(career, file, start + 2.0 * prize, 2);
        scene.AnnounceFlightEvents();
        CareerMissionCheckBalance(career, file, start + 2.0 * prize, 2);
        GD.Print($"CAREERMISSION second same_vessel=True ascent={secondTakeoff:0} missions=2 disk={start + 2.0 * prize:0} repeat=0 ok=True");

        // Reabre la economía desde disco y repite el aterrizaje del guardado
        // moderno (tabla F9 y misma marca aplicada por Continuar/F9).
        var persisted = CareerState.FromJson(File.ReadAllText(file));
        string beforeReplay = File.ReadAllText(file);
        bool appliedLoad = ApplySaveKey(Key.F9, sim, null, scene._system, GameFlow.SystemPath, GameFlow.SavePath,
            out LoadedSave? loaded, out bool recovered, out _);
        if (!appliedLoad || !recovered || loaded is not { Vessels.Count: 1, CareerMissions: 0 })
        {
            throw new InvalidOperationException("F9 no reabrió la partida moderna previa al cobro");
        }
        var replay = loaded.Vessels[0];
        scene._income = new FlightIncome(persisted);
        scene._income.MarkLandingPaidIfCareerAdvanced(replay, loaded.CareerMissions);
        MissionRuleAssert(replay.LandingPaid, "la partida moderna no marcó el aterrizaje ya pagado");
        scene._sim = replay;
        CareerMissionLand(scene, replay);
        CareerMissionCheckBalance(persisted, file, start + 2.0 * prize, 2);
        MissionRuleAssert(File.ReadAllText(file) == beforeReplay, "el replay reescribió la carrera");
        GD.Print($"CAREERMISSION replay modern=True repeat=0 missions=2 disk={persisted.Funds:0} ok=True");

        Language previous = Localization.Current;
        try
        {
            Localization.SetLanguage(Language.Spanish);
            MissionRuleAssert(string.Format(Localization.Get("hub.header.missions"), 2) == "Misiones cobradas: 2", "etiqueta ES");
            Localization.SetLanguage(Language.English);
            MissionRuleAssert(string.Format(Localization.Get("hub.header.missions"), 2) == "Paid missions: 2", "etiqueta EN");
        }
        finally
        {
            Localization.SetLanguage(previous);
        }
    }

    private static double CareerMissionClimb(Main scene, FlightSimulator sim, double target, double speed)
    {
        MissionRuleAssert(sim.Mode == FlightMode.Landed, "despegue sin contacto seguro previo");
        sim.Vessel.SetEngines(true);
        for (int i = 0; i < 15_000 && sim.Altitude < target; i++)
        {
            double thrust = sim.Vessel.ActiveThrust * 9_806.65;
            double hover = thrust > 0.0 ? sim.Vessel.TotalMass * 1_000.0 * sim.CurrentBody.SurfaceGravity / thrust : 1.0;
            sim.RigidBody.Angle = sim.RigidBody.Position.AngleRadians - Math.PI / 2.0;
            sim.Throttle = Math.Clamp(hover + (speed - sim.VerticalSpeed) * 0.10, 0.0, 1.0);
            sim.AdvancePhysics(0.02);
            scene.AnnounceFlightEvents();
            if (sim.Mode == FlightMode.Destroyed)
            {
                break;
            }
        }

        MissionRuleAssert(sim.Mode == FlightMode.Physics && sim.Altitude >= target, $"altura no alcanzada ({target:0})");
        return sim.Altitude;
    }

    private static double CareerMissionLand(Main scene, FlightSimulator sim)
    {
        double peak = sim.Altitude;
        for (int i = 0; i < 60_000 && sim.Mode == FlightMode.Physics; i++)
        {
            C22HoverStep(sim, 0.02);
            peak = Math.Max(peak, sim.Altitude);
            scene.AnnounceFlightEvents();
        }

        MissionRuleAssert(sim.Mode == FlightMode.Landed, $"no hubo contacto seguro ({sim.Mode})");
        return peak;
    }

    private static void CareerMissionCheckBalance(CareerState career, string file, double funds, int missions)
    {
        var disk = CareerState.FromJson(File.ReadAllText(file));
        MissionRuleAssert(C22Near(career.Funds, funds) && career.CompletedMissions == missions
            && C22Near(disk.Funds, funds) && disk.CompletedMissions == missions, "saldo o misiones inesperados");
    }

    private static void MissionRuleAssert(bool condition, string detail)
    {
        if (!condition)
        {
            throw new InvalidOperationException(detail);
        }
    }
}
