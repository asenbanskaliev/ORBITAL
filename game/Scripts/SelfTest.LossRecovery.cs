using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static bool LossRecoveryReturningToEditor { get; private set; }

    private async Task CheckLossRecoveryAfterImpact(SceneTree tree, string profile)
    {
        LossRecovery panel = _lossRecovery ?? throw new InvalidOperationException("No se creó la recuperación.");
        FlightSimulator firstCrash = _sim;
        await C22Wait(tree, 2);
        AssertLossPanel(panel, canRestart: true, canLoad: false);
        C22RequireFlight(panel.LoadReason == Localization.Get("loss.load.absent"), "Falta el motivo de carga deshabilitada.");
        string[] initial = C22ProfileSnapshot(profile);
        ClickLossButton(panel.LoadButton);
        C22RequireFlight(ReferenceEquals(_sim, firstCrash), "El botón deshabilitado cargó un vuelo.");
        ClickLossButton(panel.RestartButton);
        C22RequireFlight(!ReferenceEquals(_sim, firstCrash) && _sim.Mode == FlightMode.Landed
            && !_sim.Vessel.Parts.Any(p => p.EngineOn) && !panel.IsShowing
            && initial.SequenceEqual(C22ProfileSnapshot(profile)), "F4 real no recuperó o modificó archivos.");
        GD.Print("LOSSRECOVERYTST FIRST OK crash=True restart=True noSaveDisabled=True noWrites=True");

        FlightSimulator secondFlight = _sim;
        await C22Hold(this, tree, Key.W, 80);
        C22TapFlightKey(Key.Enter);
        Key? steer = null;
        try
        {
            for (int frames = 0; frames < 2400 && secondFlight.Mode == FlightMode.Physics
                && secondFlight.Altitude < 1_000.0; frames++)
            {
                C22SteerForAscent(secondFlight, ref steer);
                await C22Wait(tree, 1);
            }
        }
        finally
        {
            if (steer is Key held)
                C22Press(held, false);
        }
        C22RequireFlight(secondFlight.Mode == FlightMode.Physics && secondFlight.Altitude >= 1_000.0,
            "No se alcanzó el punto de guardado para el rescate.");
        await C22Hold(this, tree, Key.S, 80);
        C22TapFlightKey(Key.F5);
        string save = GameFlow.SavePath;
        C22RequireFlight(File.Exists(save) && !File.Exists(save + PlayerFile.BackupSuffix),
            "F5 no dejó la única partida de la prueba.");
        byte[] intact = File.ReadAllBytes(save);
        await WaitForLossImpact(tree, secondFlight);
        AssertLossPanel(panel, canRestart: true, canLoad: true);
        ClickLossButton(panel.LoadButton);
        FlightSimulator reloaded = _sim;
        C22RequireFlight(!ReferenceEquals(secondFlight, reloaded) && reloaded.Mode == FlightMode.Physics
            && !panel.IsShowing && File.ReadAllBytes(save).SequenceEqual(intact),
            "La carga visible no reanudó el vuelo guardado o cambió el archivo.");
        await WaitForLossImpact(tree, reloaded);
        AssertLossPanel(panel, canRestart: false, canLoad: true);
        C22RequireFlight(panel.RestartReason == Localization.Get("loss.restart.noLaunch"),
            "Falta el motivo de F4 deshabilitado tras cargar.");
        ClickLossButton(panel.RestartButton);
        C22TapFlightKey(Key.F4);
        C22RequireFlight(ReferenceEquals(reloaded, _sim) && _sim.Mode == FlightMode.Destroyed,
            "F4 ofreció una foto ficticia al volver a perder el vuelo cargado.");
        GD.Print("LOSSRECOVERYTST LOAD OK savedFlight=True missingLaunchDisabled=True");

        // Control negativo aislado: un fichero existente todavía puede ser ilegible.
        File.WriteAllText(save, "{ partida incompleta");
        ClickLossButton(panel.LoadButton);
        C22RequireFlight(ReferenceEquals(reloaded, _sim) && panel.IsShowing
            && panel.Feedback.StartsWith("No se pudo cargar:", StringComparison.Ordinal)
            && File.ReadAllText(save) == "{ partida incompleta", "La carga fallida no explicó el motivo o cambió el fichero.");
        File.WriteAllBytes(save, intact);
        GD.Print("LOSSRECOVERYTST BAD SAVE OK explained=True noWrites=True");

        string[] beforeEditor = C22ProfileSnapshot(profile);
        LossRecoveryReturningToEditor = true;
        ClickLossButton(panel.EditorButton);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(tree.CurrentScene is Editor && beforeEditor.SequenceEqual(C22ProfileSnapshot(profile)),
            "Volver al editor no abrió la escena o alteró los datos.");
        GD.Print("LOSSRECOVERYTST EDITOR OK noWrites=True");
    }

    private static void AssertLossPanel(LossRecovery panel, bool canRestart, bool canLoad)
    {
        Rect2 viewport = panel.GetViewport().GetVisibleRect();
        C22RequireFlight(panel.IsShowing && panel.RestartButton.IsVisibleInTree()
            && panel.LoadButton.IsVisibleInTree() && panel.EditorButton.IsVisibleInTree()
            && viewport.Encloses(panel.RestartButton.GetGlobalRect()) && viewport.Encloses(panel.LoadButton.GetGlobalRect())
            && viewport.Encloses(panel.EditorButton.GetGlobalRect()) && !panel.EditorButton.Disabled
            && panel.RestartButton.Disabled != canRestart && panel.LoadButton.Disabled != canLoad,
            $"Opciones de recuperación incorrectas: restart={canRestart} load={canLoad}");
    }

    private static async Task WaitForLossImpact(SceneTree tree, FlightSimulator flight)
    {
        for (int frames = 0; frames < 14_000 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Destroyed && flight.LastDestruction == DestructionCause.Impact,
            $"El simulador no registró un impacto destructivo: {flight.Mode}");
        await C22Wait(tree, 2);
    }

    private static void ClickLossButton(Button button)
    {
        Vector2 position = button.GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = position, GlobalPosition = position, ButtonIndex = MouseButton.Left, Pressed = pressed,
            });
        }
        Input.FlushBufferedEvents();
    }
}
