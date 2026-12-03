using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMapMarkerSelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await MapUiFrames(tree, 4);
            if (tree.CurrentScene is not Main scene)
                throw new InvalidOperationException("falta la escena Main");

            var ui = scene._mapBrowser;
            var sim = scene._sim;
            var renderer = scene._renderer;
            var world = sim.CurrentBody;
            var moon = sim.World.Require("Moon");
            int warp = scene.Warp.Index;
            int stage = sim.Vessel.ActiveStageIndex;
            NeedMapUi(scene._target is null, "el perfil no empieza sin destino");

            await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
            NeedMapUi(renderer.MapMode && !renderer.SystemView, "el botón no abre el mapa orbital");
            Vector2 earthPoint = await WaitBodyMarker(tree, renderer, world);
            await MapUiClick(tree, earthPoint);
            NeedMapUi(ReferenceEquals(ui.Inspected, world) && ui.BodyButton(world).ButtonPressed
                && ui.SetButton.Disabled, "el cuerpo orbital no quedó inspeccionado en la lista");
            NeedMapUi(scene._target is null, "el clic de mapa cambió el destino");

            await MapUiClick(tree, ui.SystemButton.GetGlobalRect().GetCenter());
            NeedMapUi(renderer.SystemView && !renderer.MapMode && ui.Surface.Visible, "no abrió la vista existente del sistema");

            Vector2 moonPoint = await WaitBodyMarker(tree, renderer, moon);
            NeedMapUi(!ui.ContainsControlsAt(moonPoint), "la Luna no está libre en la disposición normal");
            Vector2 moonInput = tree.Root.GetFinalTransform() * moonPoint;
            MapUiMouse(moonInput, true);
            Input.FlushBufferedEvents();
            NeedMapUi(ReferenceEquals(ui.Inspected, world), "inspeccionó al pulsar antes de soltar");
            Vector2 far = moonInput + new Vector2(26, 0);
            foreach (Vector2 at in new[] { far, moonInput })
            {
                Input.ParseInputEvent(new InputEventMouseMotion
                {
                    Position = at, GlobalPosition = at, ButtonMask = MouseButtonMask.Left,
                    Relative = at == far ? far - moonInput : moonInput - far,
                });
                // Dos tramos observables; dentro de un único buffer Godot
                // combina los movimientos contrarios en una sola posición.
                Input.FlushBufferedEvents();
                await MapUiFrames(tree, 1);
            }
            MapUiMouse(moonInput, false);
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 3);
            NeedMapUi(ReferenceEquals(ui.Inspected, world), "un arrastre de ida y vuelta se tomó como clic");

            // Poner el margen inerte del panel, no otro botón, delante de la
            // marca Luna. La sonda sigue enviando entradas normales de Godot.
            var toolbar = (Control)ui.ToggleButton.GetParent();
            Vector2 toolbarStart = toolbar.Position;
            moonPoint = await WaitBodyMarker(tree, renderer, moon);
            toolbar.Position += moonPoint - ui.Surface.GetGlobalRect().Position - new Vector2(4, 4);
            await MapUiFrames(tree, 3);
            moonPoint = await WaitBodyMarker(tree, renderer, moon);
            NeedMapUi(ui.ContainsControlsAt(moonPoint), "el control no cubrió realmente la marca");
            await MapUiClick(tree, moonPoint);
            NeedMapUi(ReferenceEquals(ui.Inspected, world), "el clic atravesó el panel");
            toolbar.Position = toolbarStart;
            await MapUiFrames(tree, 3);

            moonPoint = await WaitBodyMarker(tree, renderer, moon);
            Vector2 wheel = tree.Root.GetFinalTransform() * moonPoint;
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    Position = wheel, GlobalPosition = wheel,
                    ButtonIndex = MouseButton.WheelDown, Pressed = pressed,
                });
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 3);
            NeedMapUi(ReferenceEquals(ui.Inspected, world) && scene._target is null,
                "la rueda libre se interpretó como inspección");

            moonPoint = await WaitBodyMarker(tree, renderer, moon);
            await MapUiClick(tree, moonPoint);
            NeedMapUi(ReferenceEquals(ui.Inspected, moon) && ui.BodyButton(moon).ButtonPressed
                && !ui.BodyButton(world).ButtonPressed && renderer.SystemView && scene._target is null,
                "la marca no quedó inspeccionada en su fila sin elegir destino");
            NeedMapUi(ReferenceEquals(scene._sim, sim) && ReferenceEquals(sim.CurrentBody, world),
                "inspeccionar la Luna cambió cuerpo o nave al mando");
            await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
            NeedMapUi(ReferenceEquals(scene._target, moon) && renderer.MapMode && !renderer.SystemView,
                "la acción explícita no aplicó el destino de transferencia");
            NeedMapUi(ReferenceEquals(scene._sim, sim) && ReferenceEquals(sim.CurrentBody, world)
                && sim.Vessel.ActiveStageIndex == stage && scene.Warp.Index == warp && scene._transferPilot is null,
                "la interacción inició un cambio de vuelo");
            GD.Print("MAPMARKER OK orbital=true system=true press_noop=true same_row=true explicit_target=true wheel=true drag=true overlay=true");
            SelfTest.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"MAPMARKER FAIL {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    private static async Task<Vector2> WaitBodyMarker(SceneTree tree, WorldRenderer renderer, CelestialBody body)
    {
        for (int attempt = 0; attempt < 12; attempt++)
        {
            renderer.QueueRedraw();
            await MapUiFrames(tree, 2);
            var marker = renderer.LastBodyMarkers.FirstOrDefault(x => ReferenceEquals(x.Body, body));
            if (marker.Radius <= 0f)
                continue;
            Vector2 point = renderer.GetGlobalTransformWithCanvas() * marker.Center;
            if (ReferenceEquals(renderer.HitBodyMarker(point), body))
                return point;
        }
        throw new InvalidOperationException($"el disco de {body.DisplayName} no es visible ni recibe clic");
    }
}
