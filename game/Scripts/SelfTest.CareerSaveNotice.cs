using System;
using System.IO;
using System.Security.Cryptography;
using Godot;
using Ors.Core.Career;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartCareerSaveNoticeSelfTest()
    {
        const string tag = "CAREERSAVEHUD";
        if (!OperatingSystem.IsWindows())
        {
            GD.Print($"{tag} NO_MEDIDO: se requiere el bloqueo real de compartición de Windows.");
            SelfTest.Quit(2);
            return;
        }

        string root = Path.Combine(Path.GetTempPath(), $"ors-career-hud-{Guid.NewGuid():N}");
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Main scene)
            {
                GD.Print($"{tag} FALLIDO: falta Main.");
                SelfTest.Quit(1);
                return;
            }

            Directory.CreateDirectory(root);
            bool protectedFile = RunCareerSaveNoticeAttempt(scene, Path.Combine(root, "blocked"), locked: true);
            bool writableFile = RunCareerSaveNoticeAttempt(scene, Path.Combine(root, "writable"), locked: false);
            bool ok = protectedFile && writableFile;
            GD.Print($"{tag} {(ok ? "OK" : "FALLIDO")}");
            SelfTest.Quit(ok ? 0 : 1);
        }
        catch (Exception error)
        {
            // Evitar imprimir rutas o datos del perfil en los artefactos.
            GD.Print($"{tag} FALLIDO {error.GetType().Name}");
            SelfTest.Quit(1);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static bool RunCareerSaveNoticeAttempt(Main scene, string dir, bool locked)
    {
        const string tag = "CAREERSAVEHUD";
        const double initialFunds = 1_234;
        const int initialMissions = 2;
        const string warning = "No se pudo guardar la carrera. El premio solo queda en esta sesión.";
        Directory.CreateDirectory(dir);
        GameFlow.UseUserDataDir(dir);
        var previousSim = scene._sim;
        var previousIncome = scene._income;
        bool previousLanded = scene._wasLanded;
        bool previousDestroyed = scene._wasDestroyed;
        var previousLanguage = Localization.Current;
        try
        {
            Localization.SetLanguage(Language.English);
            string careerPath = GameFlow.CareerPath;
            string backupPath = careerPath + PlayerFile.BackupSuffix;
            var older = new CareerState { Funds = initialFunds - 100, CompletedMissions = initialMissions - 1 };
            older.SaveFile(careerPath);
            var career = new CareerState { Funds = initialFunds, CompletedMissions = initialMissions };
            career.SaveFile(careerPath);
            string liveBefore = CareerSaveNoticeDigest(careerPath);
            string backupBefore = CareerSaveNoticeDigest(backupPath);

            scene._income = new FlightIncome(career);
            var flight = C22LanderProbe(scene._system, scene._system.Require("Moon"), 1_100.0);
            scene._income.Observe(flight);
            C22BrakeToContact(flight, 0.02);
            bool landed = flight.Mode == FlightMode.Landed;
            scene._sim = flight;

            // Con FileShare.Read, el lector legítimo sigue viendo el fichero vivo,
            // pero el File.Replace real de PlayerFile falla (sin FileShare.Delete).
            using (var blocked = locked ? new FileStream(careerPath, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read) : null)
            {
                scene.AnnounceFlightEvents();
                var (notice, bounds) = scene._hud.MeasureMessage();
                double award = career.Funds - initialFunds;
                bool memory = C22Near(award, C22Reward) && career.CompletedMissions == initialMissions + 1;
                Rect2 visible = scene._hud.GetViewport().GetVisibleRect();
                bool fits = bounds.Size.X > 0 && bounds.Size.Y > 0 && visible.Encloses(bounds);
                bool warnVisible = notice == warning;
                string normal = Hud.LandedPaidNotice(award, career.Funds);
                bool normalVisible = notice == normal;
                var durable = CareerState.FromJson(File.ReadAllText(careerPath));
                bool oldLive = CareerSaveNoticeDigest(careerPath) == liveBefore;
                bool oldBackup = CareerSaveNoticeDigest(backupPath) == backupBefore;
                bool durableOld = C22Near(durable.Funds, initialFunds) && durable.CompletedMissions == initialMissions;
                bool durableNew = C22Near(durable.Funds, initialFunds + C22Reward)
                    && durable.CompletedMissions == initialMissions + 1;
                string liveAfter = CareerSaveNoticeDigest(careerPath);
                string backupAfter = CareerSaveNoticeDigest(backupPath);

                // Reobservar el mismo contacto no paga otra vez ni cambia el aviso.
                scene.AnnounceFlightEvents();
                bool noRepeat = C22Near(career.Funds, initialFunds + C22Reward)
                    && career.CompletedMissions == initialMissions + 1
                    && scene._hud.MessageText == notice && CareerSaveNoticeDigest(careerPath) == liveAfter
                    && CareerSaveNoticeDigest(backupPath) == backupAfter;
                bool temporaryClean = !File.Exists(careerPath + PlayerFile.TempSuffix);
                bool ok = landed && memory && fits && noRepeat && temporaryClean && (locked
                    ? warnVisible && !normalVisible && oldLive && oldBackup && durableOld
                    : normalVisible && !warnVisible && !oldLive && backupAfter == liveBefore && durableNew);
                GD.Print($"{tag} {(locked ? "locked" : "writable")} landed={landed} memory={memory} " +
                         $"award={award:0} memoryFunds={career.Funds:0} diskFunds={durable.Funds:0} " +
                         $"warning={warnVisible} normal={normalVisible} fits={fits} " +
                         $"box={bounds.Position.X:0},{bounds.Position.Y:0},{bounds.Size.X:0}x{bounds.Size.Y:0} " +
                         $"oldLive={oldLive} oldBackup={oldBackup} durableOld={durableOld} durableNew={durableNew} " +
                         $"noRepeat={noRepeat} tempClean={temporaryClean} ok={ok}");
                return ok;
            }
        }
        finally
        {
            scene._sim = previousSim;
            scene._income = previousIncome;
            scene._wasLanded = previousLanded;
            scene._wasDestroyed = previousDestroyed;
            Localization.SetLanguage(previousLanguage);
            GameFlow.ResetUserDataDir();
        }
    }

    private static string CareerSaveNoticeDigest(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}
