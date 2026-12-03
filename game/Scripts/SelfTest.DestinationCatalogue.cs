using System;
using System.IO;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartDestinationCatalogueSelfTest()
    {
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            var tree = (SceneTree)Engine.GetMainLoop();
            await MapUiFrames(tree, 4);
            var scene = tree.CurrentScene as Main ?? throw new InvalidOperationException("falta Main");
            scene.SetProcess(false);
            var ui = scene._mapBrowser;
            var receiver = new MapUiPointerWitness();
            scene.AddChild(receiver);
            string output = System.Environment.GetEnvironmentVariable("ORS_CI_CATALOGUE_SCREEN_DIR")
                ?? throw new InvalidOperationException("falta destino temporal de evidencia");
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                bool spanish = size.Y == 720;
                string prefix = spanish ? "720p" : "1080p";
                Localization.SetLanguage(spanish ? Language.Spanish : Language.English);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                var earth = scene._system.Require("Earth");
                var moon = scene._system.Require("Moon");
                var mars = scene._system.Require("Mars");
                var asteroid = scene._system.Require("Near_Earth_Asteroid");
                var sun = scene._system.Root;
                Install(earth, earth.Radius + 100_000);
                await MapUiFrames(tree, 8);
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                NeedMapUi(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y)
                    && ui.Surface.Visible && !ui.CatalogOpen && !ui.HasBodyRow(mars) && ui.HasBodyRow(asteroid),
                    "el catálogo no es voluntario o alteró la lista local");
                await MapUiClick(tree, ui.BodyButton(asteroid).GetGlobalRect().GetCenter());
                NeedMapUi(ReferenceEquals(ui.Inspected, asteroid) && !ui.SetButton.Disabled, "el asteroide cercano dejó de ser elegible");
                await MapUiClick(tree, ui.BodyButton(moon).GetGlobalRect().GetCenter());
                await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
                NeedMapUi(scene._target == moon && scene._plan is not null, "falta un destino local y una propuesta real de control");
                var oldPlan = scene._plan;
                var oldFlight = scene._sim;
                var oldMode = scene._renderer.MapMode;
                var oldSystem = scene._renderer.SystemView;
                var oldZoom = scene._renderer.Zoom;
                var oldTime = scene._sim.Time;
                var oldWarp = scene.Warp.Index;
                int events = receiver.Unhandled;

                await MapUiClick(tree, ui.CatalogButton.GetGlobalRect().GetCenter());
                NeedMapUi(ui.CatalogOpen && ui.HasBodyRow(mars), "Marte no figura en el catálogo abierto por clic");
                var row = ui.BodyButton(mars);
                for (int attempt = 0; attempt < 16 && !ui.ContentScroll.GetGlobalRect().HasPoint(row.GetGlobalRect().GetCenter()); attempt++)
                {
                    Vector2 point = tree.Root.GetFinalTransform() * ui.ContentScroll.GetGlobalRect().GetCenter();
                    foreach (bool pressed in new[] { true, false })
                        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown,
                            Position = point, GlobalPosition = point, Pressed = pressed, Factor = 1 });
                    Input.FlushBufferedEvents();
                    await MapUiFrames(tree, 3);
                }
                NeedMapUi(ui.ContentScroll.GetGlobalRect().HasPoint(row.GetGlobalRect().GetCenter()), $"la rueda no hizo accesible Marte: posición={ui.ContentScroll.ScrollVertical}, lista={ui.ContentScroll.GetGlobalRect()}, fila={row.GetGlobalRect()}");
                await MapUiClick(tree, row.GetGlobalRect().GetCenter());
                NeedMapUi(ReferenceEquals(ui.Inspected, mars) && ui.SetButton.Disabled && ui.ClearButton.Disabled
                    && ui.InspectedText.Contains(spanish ? "Marte" : "Mars", StringComparison.Ordinal)
                    && ui.ReasonText.Contains(spanish ? "No planifica viajes" : "Does not plan trips", StringComparison.Ordinal),
                    $"consulta no se distinguió de un destino: {ui.InspectedText} / {ui.ReasonText}");
                await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
                await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
                NeedMapUi(ReferenceEquals(scene._target, moon) && ReferenceEquals(scene._plan, oldPlan)
                    && ReferenceEquals(scene._sim, oldFlight) && scene._sim.Time == oldTime && scene.Warp.Index == oldWarp
                    && scene._renderer.MapMode == oldMode && scene._renderer.SystemView == oldSystem
                    && scene._renderer.Zoom == oldZoom && receiver.Unhandled == events,
                    "la consulta cambió navegación, propuesta, vista o recibió clic a través");

                await Capture(prefix + "-earth-catalogue");
                await MapUiClick(tree, ui.CatalogButton.GetGlobalRect().GetCenter());
                NeedMapUi(!ui.CatalogOpen && !ui.HasBodyRow(mars) && scene._target == moon, "cerrar catálogo alteró el objetivo local");
                await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
                Install(sun, earth.Orbit!.SemiMajorAxis);
                await MapUiFrames(tree, 8);
                NeedMapUi(!ui.CatalogOpen && ui.HasBodyRow(mars) && scene._sim.CurrentBody == sun, "la lista local no se ajustó al banco solar");
                row = ui.BodyButton(mars);
                ui.ContentScroll.EnsureControlVisible(row); // encuadre del banco solar; la rueda real se prueba arriba.
                await MapUiFrames(tree, 4);
                await MapUiClick(tree, row.GetGlobalRect().GetCenter());
                NeedMapUi(ui.Inspected == mars && !ui.SetButton.Disabled && scene._target is null,
                    "Marte no resulta elegible en el banco solar independiente");
                await Capture(prefix + "-sun-local");
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                GD.Print($"CATALOGUETST OK {prefix} optIn=True realScroll=True readOnly=True preserved=True solarEligible=True noTravel=True");
            }
            GD.Print("CATALOGUETST CAPTURES OK count=4");
            SelfTest.Quit(0);

            void Install(CelestialBody body, double radius)
            {
                var sim = new FlightSimulator(scene._system, scene._sim.Vessel.Clone("Banco de consulta"), body,
                    ConicOrbit.Circular(radius, body.Mass, 0, 0.3).Origin);
                scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { sim },
                    scene._system, scene._world, null, 0, GameFlow.Tutorials));
            }

            async System.Threading.Tasks.Task Capture(string name)
            {
                await MapUiFrames(tree, 4);
                var image = tree.Root.GetTexture().GetImage();
                var rect = ui.Surface.GetGlobalRect().Grow(3);
                NeedMapUi(image is not null && !image.IsEmpty() && image.GetSize() == tree.Root.Size
                    && tree.Root.GetVisibleRect().Encloses(rect), "panel no visible en la captura nativa");
                string full = Path.Combine(output, name + ".png");
                var crop = image!.GetRegion(new Rect2I((int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y));
                NeedMapUi(image.SavePng(full) == Error.Ok && crop.SavePng(Path.Combine(output, name + "-crop.png")) == Error.Ok,
                    "no se pudo guardar la evidencia");
            }
        }
        catch (Exception error)
        {
            GD.Print($"CATALOGUETST FAIL {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }
}
