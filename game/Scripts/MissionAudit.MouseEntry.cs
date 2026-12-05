using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Settings;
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
        bool expectAccess = System.Environment.GetEnvironmentVariable("ORS_MISSION_MOUSE_EXPECT_ACCESS") == "1";
        bool english = System.Environment.GetEnvironmentVariable("ORS_MISSION_MOUSE_ENGLISH") == "1";
        bool small = System.Environment.GetEnvironmentVariable("ORS_MISSION_MOUSE_SMALL") == "1";
        var size = small ? new Vector2I(960, 540) : english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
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
        C22RequireFlight(_stageLiftoff.IsVisibleInTree() && !_stageLiftoff.Disabled && _stageLiftoff.Text == (english ? "Lift off" : "Despegar"),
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

        if (expectAccess)
        {
            await VerifyAccess();
            if (System.Environment.GetEnvironmentVariable("ORS_MISSION_MOUSE_EXPECT_ASCENT") == "1")
                await VerifyAscent();
            return;
        }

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

        async Task VerifyAccess()
        {
            var open = FindChild("FlightOpenMap", true, false) as Button
                ?? throw new InvalidOperationException("No existe un botón de mapa en la cabina.");
            var close = FindChild("MapClose", true, false) as Button
                ?? throw new InvalidOperationException("No existe el cierre del mapa.");
            var flightReadings = _hud.FindChild("FlightReadings", true, false) as Control
                ?? throw new InvalidOperationException("No se encontró el panel de cabina.");
            Button Nearby(string name) => _hud.FindChild(name, true, false) as Button
                ?? throw new InvalidOperationException($"Falta el mando vecino {name}.");
            C22RequireFlight(open.Text == (english ? "Map" : "Mapa")
                && flightReadings.GetGlobalRect().Encloses(open.GetGlobalRect())
                && !open.GetGlobalRect().Intersects(Nearby("FlightData").GetGlobalRect())
                && !open.GetGlobalRect().Intersects(Nearby("FlightKeys").GetGlobalRect()),
                "El mando de mapa se recorta o tapa Datos/Atajos.");

            // Comprobación estructural de pausa, separada del trayecto contado
            // por clics; no arranca ningún vuelo ni modifica el plan.
            PauseGame();
            await C22Wait(tree, 3);
            C22RequireFlight(!open.IsVisibleInTree(), "El mando de mapa aparece en pausa.");
            ResumeGame();
            await C22Wait(tree, 6);
            C22RequireFlight(open.IsVisibleInTree() && !close.IsVisibleInTree(), "La cabina no recuperó su acceso.");
            await Capture("acceso-en-cabina", output!);
            await ClickWithReadOnlyGuard(open, expectMap: true);
            C22RequireFlight(!open.IsVisibleInTree() && close.IsVisibleInTree()
                && FindChild("MapPilotFold", true, false) is Button pilot && pilot.IsVisibleInTree(),
                "Se abrió el mapa pero no quedó accesible el pilotaje o el cierre.");
            await Capture("mapa-desde-cabina", output!);

            // Elegir destino es otra acción explícita. Volver de la vista no
            // debe borrarlo, ni lanzarlo como maniobra.
            await ClickVisible(Nearby("MapOptions"));
            await ClickVisible(Nearby("MapNextTarget"));
            C22RequireFlight(_target?.CodeName == "Moon" && !Piloting,
                "No pudo fijarse la Luna por clics para comprobar que la vista no la modifica.");
            await ClickWithReadOnlyGuard(close, expectMap: false);
            C22RequireFlight(open.IsVisibleInTree() && !close.IsVisibleInTree()
                && _target?.CodeName == "Moon" && !File.Exists(GameFlow.SavePath),
                "El cierre no devolvió la cabina de la misma nave y el mismo destino.");
            await Capture("cabina-recuperada", output!);
            GD.Print($"MISIONRATON ACCESO OK size={size.X}x{size.Y} mismaNave=True destinoIntacto=True "
                + "pausaOculto=True pilotajeVisible=True soloRaton=True recarga=False viajeCompleto=False");
        }

        async Task VerifyAscent()
        {
            var assist = _hud.FindChild("FlightAscentAssist", true, false) as Button
                ?? throw new InvalidOperationException("No se encontró el mando de ascenso.");
            var pane = _hud.FindChild("FlightReadings", true, false) as Control
                ?? throw new InvalidOperationException("No se encontró la cabina del ascenso.");
            var mapButton = _hud.FindChild("FlightOpenMap", true, false) as Button
                ?? throw new InvalidOperationException("No se encontró el acceso al mapa.");
            string ready = english ? "Ascent assist" : "Ascenso asistido";
            string cancel = english ? "Cancel ascent" : "Cancelar ascenso";
            var target = _target;
            C22RequireFlight(_guidance is null && _hud.Guidance is null && assist.IsVisibleInTree()
                && !assist.Disabled && assist.Text == ready && pane.GetGlobalRect().Encloses(assist.GetGlobalRect())
                && !assist.GetGlobalRect().Intersects(mapButton.GetGlobalRect()),
                "La asistencia ya arrancó o se mostró fuera de la cabina.");
            await Capture("ascenso-opcional", output!);

            await ClickVisible(_stageShelfToggle);
            await ClickVisible(_stageManualChoice);
            C22RequireFlight(ManualStageCommandsActive && assist.Disabled && assist.IsVisibleInTree()
                && assist.TooltipText == StageAssistanceBlock(),
                "El botón no explicó el bloqueo por etapa manual.");
            await ClickVisible(assist, allowDisabled: true);
            await UseAscentKey();
            C22RequireFlight(_guidance is null && _hud.Guidance is null && ManualStageCommandsActive
                && vessel.ActiveStageIndex == 0 && !_stageAwaitingIgnition,
                "El ratón o P saltaron la etapa manual.");
            await Capture("ascenso-etapas-manuales", output!);
            await ClickVisible(_stageManualChoice);
            await ClickVisible(_stageShelfToggle);
            C22RequireFlight(!assist.Disabled && _guidance is null, "Quitar el bloqueo encendió el piloto por defecto.");

            await ClickVisible(assist);
            var active = _guidance;
            C22RequireFlight(active is not null && ReferenceEquals(active, _hud.Guidance) && assist.Text == cancel
                && _sim == flight && _vessel == vessel && ReferenceEquals(_target, target) && !File.Exists(GameFlow.SavePath),
                "El clic no activó la asistencia del propio vuelo.");
            await Capture("ascenso-al-mando", output!);

            // Pausa sólo como prueba de presentación, no como entrada del
            // recorrido. El piloto no se cancela ni reinicia por este panel.
            PauseGame();
            await C22Wait(tree, 3);
            C22RequireFlight(!assist.IsVisibleInTree() && ReferenceEquals(_guidance, active),
                "El mando sigue visible en pausa o perdió el piloto.");
            ResumeGame();
            await C22Wait(tree, 6);
            C22RequireFlight(assist.IsVisibleInTree() && assist.Text == cancel && ReferenceEquals(_guidance, active),
                "Volver de pausa duplicó el piloto.");
            await ClickVisible(assist);
            C22RequireFlight(_guidance is null && _hud.Guidance is null && _throttle == 0
                && flight.Throttle == 0 && assist.Text == ready,
                "Cancelar con ratón no devolvió el mando con acelerador a cero.");
            await UseAscentKey();
            C22RequireFlight(_guidance is not null && assist.Text == cancel,
                "P dejó de compartir la puerta de ascenso.");
            await UseAscentKey();
            C22RequireFlight(_guidance is null && _hud.Guidance is null && flight.Throttle == 0
                && vessel.ActiveStageIndex == 0 && ReferenceEquals(_sim, flight) && ReferenceEquals(_target, target),
                "P no devolvió el mando a la misma nave.");
            GD.Print($"MISIONRATON ASCENSO OK size={size.X}x{size.Y} opcional=True raton=True teclado=True "
                + "manualBloqueado=True pausaOculto=True mismaNave=True objetivoOrbitalNoProbado=True");

            async Task UseAscentKey()
            {
                var key = FixedKey(KeyBindings.Fixed.Ascent);
                foreach (bool pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventKey { Pressed = pressed, Keycode = key });
                Input.FlushBufferedEvents();
                await C22Wait(tree, 6);
            }
        }

        async Task ClickWithReadOnlyGuard(Button button, bool expectMap)
        {
            double time = flight.Time, fuel = vessel.FuelMass, throttle = _throttle;
            var position = flight.RigidBody.Position;
            var velocity = flight.RigidBody.Velocity;
            var body = flight.CurrentBody;
            var engineStates = pieces.Select(p => p.EngineOn).ToArray();
            var target = _target;
            int warp = Warp.Index;
            await ClickVisible(button, () =>
                C22RequireFlight(_renderer.MapMode == expectMap && !_renderer.SystemView
                    && ReferenceEquals(tree.CurrentScene, this) && ReferenceEquals(_sim, flight)
                    && ReferenceEquals(_vessel, vessel) && ReferenceEquals(body, flight.CurrentBody)
                    && ReferenceEquals(_target, target) && !Piloting && Warp.Index == warp
                    && _throttle == throttle && flight.Time == time && vessel.FuelMass == fuel
                    && flight.RigidBody.Position == position && flight.RigidBody.Velocity == velocity
                    && engineStates.SequenceEqual(pieces.Select(p => p.EngineOn)),
                    "Pulsar el cambio de vista alteró vuelo, reloj, destino o motor."));
        }

        async Task ClickVisible(Button button, Action? checkBeforeFrame = null, bool allowDisabled = false)
        {
            Rect2 bounds = button.GetGlobalRect();
            C22RequireFlight(button.IsVisibleInTree() && (allowDisabled || !button.Disabled)
                && GetViewport().GetVisibleRect().Encloses(bounds),
                $"Mando no accionable: {button.Name}");
            Vector2 point = GetViewport().GetFinalTransform() * bounds.GetCenter();
            Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point });
            Input.FlushBufferedEvents();
            checkBeforeFrame?.Invoke();
            await C22Wait(tree, 6);
        }

        async Task Capture(string name, string folder)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            C22RequireFlight(png.GetSize() == size && tree.Root.Size == size
                && png.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok,
                $"Falta una captura nativa de {size.X}×{size.Y}.");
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
