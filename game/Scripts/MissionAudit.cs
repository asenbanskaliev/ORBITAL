using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public static partial class SelfTest
{
    private static Vessel? _missionAuditDesign;

    private static bool TryPrepareMissionAudit()
    {
        if (_missionAuditDesign is not null)
            return true;
        try
        {
            string? path = System.Environment.GetEnvironmentVariable("ORS_MISSION_PROFILE");
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)
                || !Path.GetFileName(path).StartsWith("ors-mision-", StringComparison.Ordinal)
                || Path.GetRelativePath(Path.GetTempPath(), path).StartsWith("..", StringComparison.Ordinal)
                || !Directory.Exists(path) || Directory.EnumerateFileSystemEntries(path).Any())
                throw new InvalidOperationException("El banco requiere un perfil temporal vacío y separado.");
            GameFlow.UseUserDataDir(path);

            // Mismo plano de 20 piezas que el banco histórico. Se entrega al
            // punto de entrada de una partida nueva, antes del primer despegue.
            // No acredita compra, montaje manual ni progresión de Carrera.
            var design = new Vessel("Banco Tierra · Luna · Tierra");
            void Add(string id, int x, int y, int rotation = 0)
                => design.AddPart(PartCatalog.Require(id), x, y, rotation);
            foreach (int x in new[] { -6, -4, -2, 0, 2, 4 })
                Add("engine_frontier", x, -3);
            foreach (int x in new[] { -6, -2, 2 })
                Add("tank_4x8", x, 0);
            Add("decoupler_2x1", -1, 8);
            foreach (int x in new[] { -1, 0 })
                Add("engine_kolibri", x, 9);
            foreach (int x in new[] { -1, 0 })
                Add("tank_1x2", x, 10);
            Add("decoupler_2x1", -1, 12);
            Add("heat_shield_2x1", -1, 13);
            Add("capsule_small", -1, 14);
            Add("parachute_2x1", -1, 16);
            foreach (int x in new[] { -1, 0 })
                Add("parachute_2x1", x, 17, 1);

            if (!design.Validate().IsValid || design.Parts.Count != 20
                || !design.Stages.Select(stage => stage.Parts.Count).SequenceEqual(new[] { 10, 5, 5 }))
                throw new InvalidOperationException("La versión actual no acepta el plano de misión de 20 piezas.");
            _missionAuditDesign = design;
            GameFlow.PendingVessel = design;
            GameFlow.StartFromSave = false;
            GD.Print(HasFlag("--mision-lunar-raton-auditoria")
                ? "MISSIONAUDIT PREPARADO origen=plataforma terrestre blueprint=20 etapas=10/5/5 entrada=raton-auditoria telemetria=lectura"
                  : HasFlag("--mision-lunar-completa-raton-test")
                    ? "MISSIONAUDIT PREPARADO origen=plataforma terrestre blueprint=20 etapas=10/5/5 entrada=raton telemetria=lectura"
                    : "MISSIONAUDIT PREPARADO origen=plataforma terrestre blueprint=20 etapas=10/5/5 entrada=teclado telemetria=lectura noEsRaton=True");
            return true;
        }
        catch (Exception ex)
        {
            GD.Print($"MISSIONAUDIT FALLO preparación: {ex}");
            (Engine.GetMainLoop() as SceneTree)?.Quit(1);
            return false;
        }
    }

    internal static Vessel MissionAuditDesign
        => _missionAuditDesign ?? throw new InvalidOperationException("Falta el plano original del banco.");
}

public partial class Main
{
    internal static async void StartMissionAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        try
        {
            await C22Wait(tree, 3);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió la escena real de vuelo.");
            await main.RunMissionAudit(tree);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.Print($"MISSIONAUDIT FALLO en vuelo: {ex}");
            tree.Quit(1);
        }
    }

    private async Task RunMissionAudit(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        Vessel original = flight.Vessel;
        Vessel design = SelfTest.MissionAuditDesign;
        static string Signature(PartInstance p) =>
            $"{p.Definition.Id}:{p.GridX}:{p.GridY}:{p.Rotation}";
        C22RequireFlight(original.Parts.Select(Signature).SequenceEqual(design.Parts.Select(Signature))
            && !File.Exists(GameFlow.SavePath) && _hud.Sim == flight,
            "La nave de plataforma no coincide con el plano o ya había una partida.");
        PartInstance[] originals = original.Parts.ToArray();
        PartInstance capsule = originals.Single(p => p.Definition.Id == "capsule_small");
        double initialTime = flight.Time;
        int sceneId = System.Environment.ProcessId;
        await C22FlyStagedMoonCheckpoint(tree);
        var survivors = original.Parts.Where(p => p.Attached).ToArray();
        C22RequireFlight(ReferenceEquals(tree.CurrentScene, this) && ReferenceEquals(_sim, flight)
            && ReferenceEquals(flight.Vessel, original) && _hud.Sim == flight
            && flight.CurrentBody.CodeName == "Earth" && flight.Time > initialTime && flight.Mode == FlightMode.Splashed
            && flight.LastImpactSpeed is > 0 and <= 5.2 && capsule.Attached && survivors.Length == 5
            && survivors.All(p => p.Integrity > 0 && originals.Any(o => ReferenceEquals(o, p))),
            "No se recuperó la misma cápsula y sus cinco piezas originales en un solo vuelo.");
        if (_missionMouse is not null)
            _missionMouse.AssertRoute();
        string input = _missionMouse is null ? "teclado" : "raton";
        GD.Print(FormattableString.Invariant(
            $"MISSIONAUDIT OK PID={sceneId} mismaEscena=True mismoSim=True mismoCohete=True piezasOriginales=5 recarga=False entrada={input} telemetria=lectura contacto=agua impacto={flight.LastImpactSpeed:F3}"));
    }

    private void C22SteerForAscent(FlightSimulator flight, ref Key? held)
    {
        var body = flight.RigidBody;
        double vertical = body.Position.AngleRadians - System.Math.PI / 2.0;
        double tilt = MathUtil.NormalizeAngle(body.Angle - vertical);
        double predictedTilt = tilt + 0.4 * body.AngularVelocity;
        Key? next = predictedTilt < -0.02 ? Key.A : predictedTilt > 0.02 ? Key.D : null;
        if (held == next)
            return;

        if (held is Key previous)
            C22MissionPress(previous, false);
        if (next is Key correction)
            C22MissionPress(correction, true);
        held = next;
    }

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

    private static string C22RepeatState(FlightSimulator flight) => FormattableString.Invariant(
        $"mode={flight.Mode} height={flight.Altitude:F3} speed={flight.VerticalSpeed:F3} impact={flight.LastImpactSpeed:F3} fuel={flight.Vessel.FuelMass:F3} area={flight.Vessel.DeployedParachuteArea:F1} parts={flight.Vessel.Parts.Count(part => part.Attached)}");
}
