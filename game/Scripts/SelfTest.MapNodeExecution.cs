using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMapNodeExecutionAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        try
        {
            await C22Wait(tree, 3);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió el vuelo normal.");
            await main.ProbeMapNodeExecution(tree);
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.Print($"MAPAEJECUCION ERROR: {ex}");
            tree.Quit(1);
        }
    }

    private async Task ProbeMapNodeExecution(SceneTree tree)
    {
        string? output = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_OUT");
        C22RequireFlight(!string.IsNullOrEmpty(output) && Directory.Exists(output), "Falta la carpeta de evidencias.");
        string bodyCode = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_BODY") == "Moon" ? "Moon" : "Earth";
        bool en = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_EN") == "1";
        bool small = System.Environment.GetEnvironmentVariable("ORS_MAP_NODE_SMALL") == "1";
        var size = small ? new Vector2I(960, 540) : en ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        Localization.SetLanguage(en ? Language.English : Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        var open = ButtonNamed("FlightOpenMap");
        var close = ButtonNamed("MapClose");
        var options = ButtonNamed("MapOptions");
        var startExecution = ButtonNamed("MapExecuteStart");
        var confirm = ButtonNamed("MapExecuteConfirm");
        var cancel = ButtonNamed("MapExecuteCancel");
        var cancelBurn = ButtonNamed("MapBurnCancel");

        // Independientes, sembrados cerca del próximo punto alto para probar
        // interacción y quema real sin teletransporte durante cada ejecución.
        FlightSimulator valid = await StartOrbit(DemoRocket.Build());
        await EnterMap();
        await PrepareNode(withImpulse: false);
        C22RequireFlight(startExecution.Disabled && Reason(ManeuverGuard.Empty),
            "Un plan vacío no se bloqueó con motivo.");
        await Click(startExecution, disabledAllowed: true);
        await ManeuverKey();
        C22RequireFlight(NoEngineOrPilot(valid) && _hud.MeasureMessage().Text == ManeuverPreflightMessage(ManeuverGuard.Empty),
            "Un clic o X armó los motores con un nodo vacío.");
        await Capture("00-plan-vacio");

        await Click(ButtonNamed("MapNodeEdit"));
        await Click(ButtonNamed("MapNodeTangentialUp"));
        await Click(ButtonNamed("MapNodeEdit"));
        await Click(startExecution);
        C22RequireFlight(confirm.IsVisibleInTree() && NoEngineOrPilot(valid),
            "Abrir confirmación armó la nave.");
        await Capture("01-confirmacion");
        await Click(cancel);
        C22RequireFlight(!confirm.IsVisibleInTree() && NoEngineOrPilot(valid), "Cancelar confirmación encendió la nave.");

        await Click(startExecution);
        await Click(ButtonNamed("MapNodeClose"));
        var entry = ButtonNamed("MapNodeHit").IsVisibleInTree() ? ButtonNamed("MapNodeHit") : ButtonNamed("MapNodeAccess");
        await Click(entry);
        C22RequireFlight(!confirm.IsVisibleInTree() && NoEngineOrPilot(valid), "Volver a la ficha conservó una confirmación obsoleta.");
        await Click(startExecution);
        await Click(confirm);
        C22RequireFlight(_burnPilot is not null && valid.Vessel.Parts.Any(p => p.Attached && p.IsEngine && p.EngineOn)
            && cancelBurn.IsVisibleInTree(), "El clic explícito no puso al piloto al mando.");
        await Click(cancelBurn);
        C22RequireFlight(_burnPilot is null && _node is null && valid.Throttle == 0,
            "Cancelar maniobra no devolvió el mando con acelerador a cero.");
        await Click(close);

        var obstruction = new Vessel("Banco con motor cubierto");
        obstruction.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
        obstruction.AddPart(PartCatalog.Require("strut_1x1"), 0, 1);
        obstruction.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        obstruction.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        FlightSimulator covered = await StartOrbit(obstruction);
        C22RequireFlight(CoverageRules.IsCovered(obstruction, obstruction.Parts.First(p => p.IsEngine)),
            "No se preparó un motor realmente tapado.");
        await EnterMap();
        await PrepareNode(withImpulse: true);
        C22RequireFlight(startExecution.Disabled && Reason(ManeuverGuard.Covered), "No explicó el motor tapado.");
        await Click(startExecution, disabledAllowed: true);
        await ManeuverKey();
        C22RequireFlight(NoEngineOrPilot(covered) && _hud.MeasureMessage().Text == ManeuverPreflightMessage(ManeuverGuard.Covered),
            "El motor tapado cambió tras pulsar clic o X.");
        await Capture("02-motor-tapado");
        await Click(close);

        FlightSimulator manual = await StartOrbit(DemoRocket.Build());
        await Click(_stageShelfToggle);
        await Click(_stageManualChoice);
        C22RequireFlight(ManualStageCommandsActive, "No se activó por ratón el modo de etapas manuales.");
        await EnterMap();
        await PrepareNode(withImpulse: true);
        C22RequireFlight(startExecution.Disabled && startExecution.TooltipText == StageAssistanceBlock(),
            "No se explica el bloqueo por etapas manuales.");
        await Click(startExecution, disabledAllowed: true);
        await ManeuverKey();
        C22RequireFlight(NoEngineOrPilot(manual) && ManualStageCommandsActive && manual.Vessel.ActiveStageIndex == 0,
            "El atajo o clic saltó la separación manual.");
        await Capture("03-etapa-manual");
        await Click(close);

        FlightSimulator live = await StartOrbit(DemoRocket.Build());
        await EnterMap();
        await PrepareNode(withImpulse: true);
        double initialFuel = live.Vessel.FuelMass;
        var ship = live.Vessel;
        await Click(startExecution);
        await Click(confirm);
        var pilot = _burnPilot ?? throw new InvalidOperationException("No se inició el piloto real por clic.");
        for (int i = 0; i < 2500 && !pilot.IsFinished && live.Mode != FlightMode.Destroyed; i++)
            await C22Wait(tree, 1);
        C22RequireFlight(ReferenceEquals(_sim, live) && ReferenceEquals(live.Vessel, ship)
            && pilot.Phase == BurnPhase.Done && pilot.ExecutedDeltaV >= 48
            && live.Vessel.FuelMass < initialFuel && live.Throttle == 0,
            $"La maniobra real no terminó: {pilot.Phase}, Δv={pilot.ExecutedDeltaV:0.0} m/s.");
        await Capture("04-quema-completada");
        GD.Print($"MAPAEJECUCION OK body={bodyCode} size={size.X}x{size.Y} invalidoSeguro=True tapadoSeguro=True "
            + "manualSeguro=True confirmarNoEnciende=True cancela=True raton=True atajoProtegido=True quemaReal=True escenarioSembrado=True");

        bool Reason(ManeuverGuard why) => startExecution.TooltipText == ManeuverPreflightMessage(why);

        bool NoEngineOrPilot(FlightSimulator flight) => ReferenceEquals(_sim, flight) && !Piloting
            && flight.Vessel.Parts.All(p => !p.IsEngine || !p.EngineOn);

        Button ButtonNamed(string name) => FindChild(name, true, false) as Button
            ?? throw new InvalidOperationException($"Falta el mando {name}.");

        async Task<FlightSimulator> StartOrbit(Vessel vessel)
        {
            var body = _system.Require(bodyCode);
            var start = ConicOrbit.Circular(body.Radius + 110_000, body.Mass, phase: 2.92).StateAt(0);
            var flight = new FlightSimulator(_system, vessel, body, start);
            _fleet!.Clear();
            _fleet.Adopt(flight);
            ActivateFlight(flight);
            Warp.Reset();
            await C22Wait(tree, 7);
            C22RequireFlight(ReferenceEquals(_sim, flight) && _node is null && NoEngineOrPilot(flight)
                && flight.CurrentOrbit is { IsClosed: true }, "No se preparó la órbita real sin motores.");
            return flight;
        }

        async Task EnterMap()
        {
            await Click(open);
            await Click(options);
            C22RequireFlight(_renderer.MapMode && _node is null && !Piloting, "Abrir mapa alteró el plan o puso un piloto.");
        }

        async Task PrepareNode(bool withImpulse)
        {
            await Click(ButtonNamed("MapNodeCreate"));
            if (withImpulse) await Click(ButtonNamed("MapNodeTangentialUp"));
            await Click(ButtonNamed("MapNodeEdit"));
            if (!startExecution.IsVisibleInTree() || confirm.IsVisibleInTree() || Piloting)
            {
                var layout = FindChild("MapManeuverPreview", true, false) as Control;
                var edit = ButtonNamed("MapNodeEdit");
                var execution = FindChild("MapExecuteControls", true, false) as Control;
                GD.Print($"MAPAEJECUCION DEBUG plan={_node is not null} warp={Warp.Index} pilot={Piloting}"
                    + $" card={layout?.Visible}/{layout?.GetGlobalRect()} edit={edit.Text}/{edit.IsVisibleInTree()}"
                    + $" start={startExecution.Visible}/{startExecution.IsVisibleInTree()}/{startExecution.Disabled}"
                    + $" confirm={confirm.Visible}/{confirm.IsVisibleInTree()} footer={execution?.Visible}/{execution?.GetGlobalRect()}"
                    + $" notice={startExecution.TooltipText} mode={_sim.Mode}");
                await Capture("diagnostico-salida-editor");
                throw new InvalidOperationException("Al terminar la edición no se encontró Ejecutar separado.");
            }
        }

        async Task ManeuverKey()
        {
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventKey { Pressed = pressed, Keycode = KeyMap.KeyFor(KeyAction.Manoeuvre) });
            Input.FlushBufferedEvents();
            await C22Wait(tree, 6);
        }

        async Task Click(Button button, bool disabledAllowed = false)
        {
            Rect2 bounds = button.GetGlobalRect();
            C22RequireFlight(button.IsVisibleInTree() && (disabledAllowed || !button.Disabled)
                && GetViewport().GetVisibleRect().Encloses(bounds), $"No se puede pulsar {button.Name}: {bounds}.");
            ClickCanvas(bounds.GetCenter(), alt: false);
            await C22Wait(tree, 6);
        }

        async Task Capture(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var png = GetViewport().GetTexture().GetImage();
            C22RequireFlight(png.GetSize() == size && tree.Root.Size == size
                && png.SavePng(Path.Combine(output!, name + ".png")) == Error.Ok,
                $"Falta una captura nativa de {size.X}×{size.Y}.");
        }
    }
}
