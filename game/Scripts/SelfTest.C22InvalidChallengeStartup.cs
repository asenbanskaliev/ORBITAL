using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Ors.Core.Challenges;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22InvalidChallengeStartup()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            string? mode = System.Environment.GetEnvironmentVariable("ORS_CI_C22_INVALID_CHALLENGE_CASE");
            C22RequireReopen(mode is "version" or "skipped" or "valid", "Caso de arranque desconocido");
            string challengePath = GameFlow.ChallengePath;
            string backupPath = challengePath + PlayerFile.BackupSuffix;
            C22RequireReopen(!File.Exists(challengePath) && !File.Exists(backupPath)
                && !File.Exists(GameFlow.CareerPath) && !File.Exists(GameFlow.SavePath),
                "El caso N11 necesita un perfil nuevo sin archivos");
            Directory.CreateDirectory(Path.GetDirectoryName(challengePath)!);

            // El primer registro es válido en los tres casos. El segundo cambia
            // solo en skipped; detecta un lector que aplicara la primera fila
            // antes de la validacion de todo el documento. No se siembra vuelo.
            var fixture = new ChallengeProgress
            {
                Version = ChallengeProgress.CurrentVersion + (mode == "version" ? 1 : 0),
                Challenges = new()
                {
                    new ChallengeProgress.Entry
                    {
                        ChallengeId = Main.C22ChallengeId,
                        CompletedSteps = new() { Main.C22ChallengeStepId },
                    },
                    new ChallengeProgress.Entry
                    {
                        ChallengeId = "challenge_orbit",
                        CompletedSteps = new() { mode == "skipped" ? "step_orbit" : "step_40km" },
                    },
                },
            };
            // ToJson normaliza Version al formato actual: para probar la version
            // no soportada se escribe el documento preparado sin normalizar.
            string fixtureJson = JsonSerializer.Serialize(fixture);
            File.WriteAllText(challengePath, fixtureJson);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.quick");

            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C22RequireReopen(tree.CurrentScene is Main, "Inicio rapido no abrio el vuelo");
            var flight = (Main)tree.CurrentScene!;
            flight.C22TraceChallengeStartup(mode!, "scene");
            // Medio segundo de fotogramas reales: un aviso escondido por el
            // tutorial al entrar no cuenta aunque estuviera presente en _Ready.
            for (int frames = 0; frames < 30; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            flight.C22TraceChallengeStartup(mode!, "settled");
            flight.C22VerifyChallengeStartup(mode!);
            C22RequireReopen(File.ReadAllText(challengePath) == fixtureJson && !File.Exists(backupPath)
                && !File.Exists(GameFlow.CareerPath) && !File.Exists(GameFlow.SavePath),
                "El arranque debia leer sin sobrescribir el perfil");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED invalid challenge: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    internal void C22TraceChallengeStartup(string mode, string stage)
    {
        string path = GameFlow.ChallengePath;
        string primary = File.Exists(path) ? File.ReadAllText(path) : "[missing]";
        ChallengeProgress read = LoadChallengeProgress(path, out string? readerNote);
        GD.Print($"C22INVALIDTST TRACE mode={mode} stage={stage} primary={primary} readSteps={read.CompletedSteps(C22ChallengeId)} loader=[{readerNote}] initial=[{_startupNoticeOnHud}] visible=[{_hud.MessageText}]");
    }

    internal void C22VerifyChallengeStartup(string mode)
    {
        bool valid = mode == "valid";
        int expectedSteps = valid ? 1 : 0;
        C22RequireFlight(C22ChallengeStepInMemory(expected: valid)
            && _challengeProgress.CompletedSteps("challenge_orbit") == expectedSteps
            && (valid || _challengeProgress.Challenges.All(entry =>
                entry.CompletedSteps is { Count: 0 } && !entry.Completed && !entry.Failed)),
            "El arranque no aplico todo el archivo valido o conservo progreso parcial de uno invalido");

        string notice = _hud.MessageText;
        const string prefix = "No se pudo leer el progreso de desafios (";
        string cause = mode == "version"
            ? "Versión de progreso de desafíos"
            : "El progreso del desafío 'challenge_orbit'";
        // El HUD puede recortar el final de una linea larga. La parte visible
        // distingue la causa y comprueba la etiqueta real que ve el jugador.
        C22RequireFlight(valid ? notice == Hud.StepDoneNotice(_flightTutorial.Steps[0].Title)
            : notice.StartsWith(prefix + cause, StringComparison.Ordinal),
            $"Aviso HUD incorrecto en el arranque {mode}: {notice}");
        GD.Print($"C22INVALIDTST START OK mode={mode} firstSteps={expectedSteps} orbitSteps={expectedSteps} hud={notice}");
    }
}
