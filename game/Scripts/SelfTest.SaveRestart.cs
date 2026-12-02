using System.IO;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    // Dos invocaciones del ejecutable; el proceso lector no comparte memoria con el escritor.
    // Solo se permite una carpeta temporal explícita y nunca se pisa una partida existente.
    private static int RunSaveRestartTest(bool write, bool read)
    {
        const string prefix = "ors-ci-save-restart-";
        const string vesselName = "ORS persistencia tras reinicio";
        const int seed = 4242;
        const double savedTime = 31.25;
        const double altitude = 120000;
        const double tangentialVelocity = 1900;

        try
        {
            string? configured = System.Environment.GetEnvironmentVariable("ORS_CI_SAVE_RESTART_ROOT");
            if (write == read || !System.OperatingSystem.IsWindows()
                || string.IsNullOrWhiteSpace(configured) || !Path.IsPathFullyQualified(configured))
                throw new System.InvalidOperationException("Fase o perfil aislado no indicado.");

            string profile = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configured));
            string temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
            string name = Path.GetFileName(profile);
            if (!name.StartsWith(prefix, System.StringComparison.Ordinal)
                || !System.Guid.TryParseExact(name[prefix.Length..], "N", out _)
                || !string.Equals(Path.GetDirectoryName(profile), temp, System.StringComparison.OrdinalIgnoreCase)
                || !string.Equals(System.Environment.GetEnvironmentVariable("APPDATA"), profile, System.StringComparison.OrdinalIgnoreCase)
                || !Directory.Exists(profile)
                || (File.GetAttributes(profile) & FileAttributes.ReparsePoint) != 0)
                throw new System.InvalidOperationException("El perfil no es una carpeta temporal aislada.");

            string savePath = Path.GetFullPath(GameFlow.SavePath);
            string relative = Path.GetRelativePath(profile, savePath);
            if (Path.IsPathRooted(relative) || relative == ".."
                || relative.StartsWith(".." + Path.DirectorySeparatorChar, System.StringComparison.Ordinal))
                throw new System.InvalidOperationException("La partida de Godot no está en el perfil aislado.");

            WorldSettings settings = write
                ? new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = seed }
                : Main.WorldForStart(savePath, wantsSave: true, WorldSettings.Default);
            var system = DefaultSolarSystem.Create(settings);
            var earth = system.Require("Earth");
            var position = new Vec2d(earth.Radius + altitude, 0);
            var velocity = new Vec2d(0, tangentialVelocity);

            if (write)
            {
                if (File.Exists(savePath) || File.Exists(savePath + PlayerFile.BackupSuffix))
                    throw new System.InvalidOperationException("El perfil nuevo ya contiene una partida.");
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                var vessel = new Vessel(vesselName);
                vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
                vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
                vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
                var simulation = new FlightSimulator(system, vessel, earth, new OrbitalState(savedTime, position, velocity));
                var tutorials = new TutorialProgress();
                tutorials.Complete(FlightTutorial.TutorialId);
                SaveGameService.Save(simulation, savePath, tutorials);
                if (!File.Exists(savePath) || new FileInfo(savePath).Length == 0)
                    throw new System.InvalidOperationException("No se escribió la partida.");
                GD.Print("SAVERESTART WRITE OK");
            }
            else
            {
                if (!File.Exists(savePath) || File.Exists(savePath + PlayerFile.BackupSuffix))
                    throw new System.InvalidOperationException("Falta la partida original o apareció un respaldo inesperado.");
                var loaded = SaveGameService.LoadFile(savePath, system);
                var tutorials = GameFlow.TutorialsForStart(savePath, fromSave: true);
                if (settings.Difficulty != Difficulty.Hard || settings.TerrainSeed != seed
                    || loaded.Vessel.Name != vesselName || loaded.Vessel.Parts.Count != 3
                    || loaded.CurrentBody.CodeName != "Earth"
                    || !double.IsFinite(loaded.Time) || System.Math.Abs(loaded.Time - savedTime) >= 1e-8
                    || !((loaded.RigidBody.Position - position).Magnitude < 1e-6)
                    || !((loaded.RigidBody.Velocity - velocity).Magnitude < 1e-6)
                    || !tutorials.IsCompleted(FlightTutorial.TutorialId))
                    throw new System.InvalidOperationException("El estado recargado difiere del guardado.");
                GD.Print("SAVERESTART READ OK");
            }
            return 0;
        }
        catch (System.Exception exception)
        {
            GD.PushError($"SAVERESTART FAILED: {exception.Message}");
            return 1;
        }
    }
}
