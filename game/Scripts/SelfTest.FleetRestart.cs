using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Tutorials;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

internal static class FleetRestartProbe
{
    internal const string First = "ORS primera";
    internal const string Second = "ORS segunda activa";
    internal static bool BackupCase =>
        System.Environment.GetEnvironmentVariable("ORS_CI_RESTART_BACKUP_CASE") == "1";
    internal static bool AbsentCase =>
        System.Environment.GetEnvironmentVariable("ORS_CI_RESTART_LIVE_ABSENT") == "1";

    internal static bool CheckProfile(SceneTree tree, bool write)
    {
        try
        {
            const string prefix = "ors-ci-restart-fleet-";
            string? configured = System.Environment.GetEnvironmentVariable("ORS_CI_RESTART_FLEET_PROFILE");
            Check(OperatingSystem.IsWindows() && Path.IsPathFullyQualified(configured ?? ""), "Falta perfil temporal Windows.");
            string profile = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configured!));
            string temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
            string name = Path.GetFileName(profile);
            Check(name.StartsWith(prefix, StringComparison.Ordinal)
                && Guid.TryParseExact(name[prefix.Length..], "N", out _)
                && string.Equals(Path.GetDirectoryName(profile), temp, StringComparison.OrdinalIgnoreCase)
                && string.Equals(System.Environment.GetEnvironmentVariable("APPDATA"), profile, StringComparison.OrdinalIgnoreCase)
                && Directory.Exists(profile), "El perfil no es temporal y explícito.");
            string path = Path.GetFullPath(GameFlow.SavePath);
            string relative = Path.GetRelativePath(profile, path);
            Check(!Path.IsPathRooted(relative) && relative != ".."
                && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Ruta de partida no aislada.");
            for (string? directory = Path.GetDirectoryName(path); directory is not null; directory = Path.GetDirectoryName(directory))
            {
                Check(!Directory.Exists(directory) || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0,
                    "Perfil o carpeta de datos redirigidos.");
                if (string.Equals(directory, profile, StringComparison.OrdinalIgnoreCase))
                    break;
            }

            bool live = File.Exists(path);
            bool backup = File.Exists(path + PlayerFile.BackupSuffix);
            Check(write ? !live && !backup : AbsentCase ? !live && backup : live,
                "El perfil no tiene el estado esperado para la fase.");
            return true;
        }
        catch (Exception error)
        {
            Fail(tree, error);
            return false;
        }
    }

    internal static void Check(bool success, string detail)
    {
        if (!success)
            throw new InvalidOperationException(detail);
    }

    internal static void Fail(SceneTree tree, Exception error)
    {
        GD.PrintErr("FLEETRESTART FAILED: " + error.Message);
        tree.Quit(1);
    }
}

public partial class Main
{
    internal const string FleetRestartWriteFlag = "--fleet-restart-write";

    private async void WriteFleetRestartProbe()
    {
        SceneTree tree = GetTree();
        try
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (F4SafetyProbeEnabled)
                await F4VerifyGenuineLaunch(tree);
            VesselFleet fleet = _fleet ?? throw new InvalidOperationException("No se creó la flota.");
            FleetRestartProbe.Check(fleet.Vessels.Count == 1 && ReferenceEquals(_sim, fleet.Vessels[0]),
                "El juego nuevo no tiene una única nave activa.");
            FlightSimulator first = _sim;
            first.Vessel.Name = FleetRestartProbe.First;
            first.SetOrbit(120000);
            Vessel fixture = SampleVessel.TwoStage();
            fixture.Name = FleetRestartProbe.Second;
            var second = new FlightSimulator(_system, fixture, first.CurrentBody,
                new OrbitalState(first.Time, first.RigidBody.Position, first.RigidBody.Velocity));
            second.SetOrbit(120000, 1e-6);
            fleet.Adopt(second);

            TapFleetRestartKey(Key.C);
            FleetRestartProbe.Check(ReferenceEquals(_sim, second) && ReferenceEquals(fleet.Vessels[0], first),
                "C no dejó la segunda nave bajo control en el orden original.");
            TapFleetRestartKey(Key.F5);
            FleetRestartProbe.Check(File.Exists(GameFlow.SavePath), "F5 no escribió la partida.");
            string json = File.ReadAllText(GameFlow.SavePath);
            FleetSaveFile save = FleetSaveService.FromJson(json);
            FleetRestartProbe.Check(save.Vessels.Count == 2 && save.ActiveVesselIndex == 1, "F5 no escribió la segunda selección.");
            if (FleetRestartProbe.BackupCase)
                WriteInconsistentLiveFixture(save);
            GD.Print($"FLEETRESTART WRITE OK pid={System.Environment.ProcessId} first=0 active=1");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            FleetRestartProbe.Fail(tree, error);
        }
    }

    private static void WriteInconsistentLiveFixture(FleetSaveFile saved)
    {
        saved.World = new WorldSave { Difficulty = nameof(Difficulty.Hard), TerrainSeed = 4242 };
        saved.Tutorials = new TutorialSave { CompletedTutorials = new() { FlightTutorial.TutorialId } };
        File.WriteAllText(GameFlow.SavePath + PlayerFile.BackupSuffix, FleetSaveService.ToJson(saved));

        saved.ActiveVesselIndex = 2;
        saved.World = new WorldSave { Difficulty = nameof(Difficulty.Easy), TerrainSeed = 77 };
        saved.Tutorials = new TutorialSave { CompletedTutorials = new() { BuildTutorial.TutorialId } };
        File.WriteAllText(GameFlow.SavePath, FleetSaveService.ToJson(saved));
        GD.Print("FLEETRESTART FIXTURE Invalid live selector Easy/77/Build; valid backup Hard/4242/Flight");
    }

    private static void TapFleetRestartKey(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
        Input.FlushBufferedEvents();
    }

    internal void CheckFleetRestartAfterContinue()
    {
        CheckFleetRestartSelection();
        if (F4SafetyProbeEnabled)
            F4VerifyRestoredFleet();
        if (!FleetRestartProbe.BackupCase)
            return;

        bool continued = CheckFleetBackupMetadata("Continue", _startupNoticeOnHud);
        FlightSimulator beforeF9 = _sim;
        TapFleetRestartKey(Key.F9);
        FleetRestartProbe.Check(!ReferenceEquals(beforeF9, _sim), "F9 no cargó una nueva instancia de vuelo.");
        CheckFleetRestartSelection();
        bool f9 = CheckFleetBackupMetadata("F9", _hud.MessageText);
        FleetRestartProbe.Check(continued && f9, "El mundo, tutorial o aviso no procede del respaldo elegido.");
    }

    private bool CheckFleetBackupMetadata(string action, string? notice)
    {
        bool build = GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId);
        bool flight = GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId);
        string backupNotice = BackupNoticeFor(true, GameFlow.SavePath) ?? "";
        bool announced = backupNotice.Length > 0 && (notice?.Contains(backupNotice, StringComparison.Ordinal) ?? false);
        bool ok = _world.Difficulty == Difficulty.Hard && _world.TerrainSeed == 4242
            && _system.Settings == _world && !build && flight && announced;
        GD.Print($"FLEETRESTART BACKUP {action} world={_world.Difficulty}/{_world.TerrainSeed} build={build} flight={flight} notice={announced} ok={ok}");
        if (!ok)
            GD.Print($"FLEETRESTART BACKUP {action} hud={notice}");
        return ok;
    }

    private void CheckFleetRestartSelection()
    {
        VesselFleet fleet = _fleet ?? throw new InvalidOperationException("No se restauró la flota.");
        FleetRestartProbe.Check(fleet.Vessels.Count == 2 && fleet.Vessels[0].Vessel.Name == FleetRestartProbe.First
            && fleet.Vessels[1].Vessel.Name == FleetRestartProbe.Second
            && ReferenceEquals(fleet.Vessels[1], _sim) && ReferenceEquals(_hud.Sim, _sim)
            && ReferenceEquals(_renderer.Sim, _sim), "Continuar no restauró la segunda nave con la primera aún en índice 0.");
    }
}

public partial class Menu
{
    private const string FleetRestartReadFlag = "--fleet-restart-continue";

    private async void ClickFleetRestartMenu(bool write)
    {
        SceneTree tree = GetTree();
        try
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            string key = write ? "menu.quick" : "menu.continue";
            Button button = (Button)_texts.Single(item => item.Key == key).Control;
            Rect2 rect = button.GetGlobalRect();
            FleetRestartProbe.Check(rect.HasArea() && button.IsVisibleInTree() && !button.Disabled, $"El botón {key} no está visible.");
            Vector2 point = GetViewport().GetFinalTransform() * rect.GetCenter();
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = pressed,
                });
            Input.FlushBufferedEvents();
            GD.Print($"FLEETRESTART MENU CLICK {key}");

            if (!write && FleetRestartProbe.AbsentCase)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                FleetRestartProbe.Check(ReferenceEquals(tree.CurrentScene, this) && _statusKey == "menu.noSave"
                    && !GameFlow.StartFromSave && !File.Exists(GameFlow.SavePath),
                    "Continuar no debe abrir o recrear una partida cuyo vivo no existe.");
                GD.Print($"FLEETRESTART ABSENT OK pid={System.Environment.ProcessId} no_live=1");
                tree.Quit(0);
                return;
            }

            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            FleetRestartProbe.Check(tree.CurrentScene is Main, $"El clic de {key} no abrió la escena Main.");
            if (write)
                return;
            ((Main)tree.CurrentScene!).CheckFleetRestartAfterContinue();
            GD.Print($"FLEETRESTART CONTINUE OK pid={System.Environment.ProcessId} first=0 active=1");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            FleetRestartProbe.Fail(tree, error);
        }
    }
}
