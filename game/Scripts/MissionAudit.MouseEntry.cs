using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMissionMouseEntryAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        try
        {
            await C22Wait(tree, 3);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió el vuelo normal.");
            await main.ProbeMissionMouseEntry(tree);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.Print($"MISIONRATON ERROR: {ex}");
            tree.Quit(1);
        }
    }

    private async Task ProbeMissionMouseEntry(SceneTree tree)
    {
        string? output = System.Environment.GetEnvironmentVariable("ORS_MISSION_MOUSE_OUT");
        C22RequireFlight(!string.IsNullOrEmpty(output) && Directory.Exists(output), "Falta la carpeta de evidencia.");
        var size = new Vector2I(1280, 720);
        Localization.SetLanguage(Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        var flight = _sim;
        var vessel = _vessel;
        var pieces = vessel.Parts.ToArray();
        for (int i = 0; i < 180 && flight.Mode != FlightMode.Landed; i++)
            await C22Wait(tree, 1);
        await C22Wait(tree, 5);
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.CurrentBody.CodeName == "Earth"
            && vessel.ActiveStageIndex == 0 && pieces.Length == 20
            && pieces.Count(p => p.IsEngine && p.EngineOn) == 0 && !flight.Sandbox.Any
            && !File.Exists(GameFlow.SavePath), "Plataforma terrestre o plano inicial inválidos.");

        await ClickVisible(_stageShelfToggle);
        C22RequireFlight(_stageLiftoff.IsVisibleInTree() && !_stageLiftoff.Disabled && _stageLiftoff.Text == "Despegar",
            "El control visible de despegue no se abrió con el ratón.");
        await Capture("plataforma", output!);
        double initialHeight = flight.AltitudeAboveSeaLevel;
        await ClickVisible(_stageLiftoff);
        for (int i = 0; i < 300 && flight.AltitudeAboveSeaLevel < initialHeight + 18; i++)
            await C22Wait(tree, 1);
        C22RequireFlight(ReferenceEquals(tree.CurrentScene, this) && ReferenceEquals(_sim, flight)
            && ReferenceEquals(_vessel, vessel) && pieces.SequenceEqual(_vessel.Parts)
            && flight.Mode == FlightMode.Physics && flight.AltitudeAboveSeaLevel >= initialHeight + 18
            && pieces.Count(p => p.Attached && p.IsEngine && p.EngineOn && p.StageIndex == 0) == 6
            && !_paused && !_renderer.MapMode && !_renderer.SystemView && !Piloting,
            "No despegó con ratón el plano original sin sustituir el vehículo.");
        await ClickVisible(_stageShelfToggle);
        await Capture("cabina-en-ascenso", output!);

        // Una lista visible no demuestra descubribilidad humana. Sirve para
        // reproducir el primer hueco de acceso, cotejado también con el
        // despacho real: la tecla fija es la única entrada desde cabina.
        var view = GetViewport().GetVisibleRect();
        var visible = Buttons(this)
            .Where(b => b.IsVisibleInTree() && !b.Disabled && view.Encloses(b.GetGlobalRect()))
            .ToArray();
        GD.Print("MISIONRATON MANDOS " + string.Join(" | ", visible.Select(b => $"{b.Name} '{b.Text}'")));
        C22RequireFlight(visible.Contains(_stageShelfToggle)
            && FindChild("MapClose", true, false) is Button close && !close.IsVisibleInTree()
            && FindChild("MapSwitchView", true, false) is Button switchView && !switchView.IsVisibleInTree()
            && FindChild("MapPilotFold", true, false) is Button pilot && !pilot.IsVisibleInTree()
            && !visible.Any(b => b.Name.ToString().Contains("Map", StringComparison.OrdinalIgnoreCase)
                || b.Text.Contains("Mapa", StringComparison.OrdinalIgnoreCase)),
            "Apareció un mando de entrada al mapa o el inventario no coincide. Revisar la evidencia.");
        C22RequireFlight(!File.Exists(GameFlow.SavePath) && flight.CurrentBody.CodeName == "Earth" && flight.Time > 0,
            "La consulta alteró la partida original.");
        GD.Print(FormattableString.Invariant(
            $"MISIONRATON BLOQUEO mapa_desde_cabina=True altura={flight.AltitudeAboveSeaLevel:F3} mismaNave=True entradas=3 soloRaton=True recarga=False viajeCompleto=False"));

        async Task ClickVisible(Button button)
        {
            Rect2 bounds = button.GetGlobalRect();
            C22RequireFlight(button.IsVisibleInTree() && !button.Disabled && GetViewport().GetVisibleRect().Encloses(bounds),
                $"Mando no accionable: {button.Name}");
            Vector2 point = GetViewport().GetFinalTransform() * bounds.GetCenter();
            Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point });
            Input.FlushBufferedEvents();
            await C22Wait(tree, 6);
        }

        async Task Capture(string name, string folder)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            C22RequireFlight(png.GetSize() == size && tree.Root.Size == size
                && png.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok,
                "Falta una captura nativa de 1280×720.");
        }

        static IEnumerable<Button> Buttons(Node node)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is Button button) yield return button;
                foreach (Button buttonBelow in Buttons(child)) yield return buttonBelow;
            }
        }
    }
}
