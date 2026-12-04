using System;
using System.IO;
using System.Diagnostics;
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
            bool portraitEnabled = System.Environment.GetEnvironmentVariable("ORS_DISABLE_ORBITAL_PORTRAIT") != "1";
            bool motionEnabled = System.Environment.GetEnvironmentVariable("ORS_DISABLE_ORBITAL_PORTRAIT_MOTION") != "1" && portraitEnabled;
            NeedMapUi((ui.OrbitalMotionButton is not null) == motionEnabled, "la animación no debe aparecer sin permiso");
            NeedMapUi((ui.OrbitalPortraitButton is not null) == portraitEnabled, "la opción no está desactivada de fábrica");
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
                bool oldHud = scene._hud.AtlasLegacyVisible;
                bool oldHints = scene._hud.MapKeyboardHintsVisible;
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                if (System.Environment.GetEnvironmentVariable("ORS_CI_MAP_COMPACT") == "1")
                {
                    scene._renderer.TraceMapStrokes = true;
                    scene._renderer.QueueRedraw();
                    await MapUiFrames(tree, 4);
                    NeedMapUi(scene._renderer.LastMapStrokes.Contains(MapStrokeKind.Orbit), "el A/B no dibujó la órbita real");
                    var viewport = tree.Root.GetVisibleRect().Size;
                    var disc = scene._renderer.MapDiscFor(viewport);
                    var ship = scene._renderer.MapPointFor(viewport, scene._sim.RigidBody.Position);
                    GD.Print(FormattableString.Invariant($"MAPCOMPACT FRAME {prefix} {disc.Center.X:F4},{disc.Center.Y:F4},{disc.Scale:F10},{ship.X:F4},{ship.Y:F4}"));
                    if (ui.UsesCompactMap)
                        await VerifyCompactMap(prefix, spanish, oldHud, oldHints);
                    else
                    {
                        NeedMapUi(ui.Surface.Visible && !ui.CompactMenuButton.IsVisibleInTree()
                            && !scene._hud.CompactMapHud, "el diagnóstico no recuperó mapa y HUD heredados");
                        await Capture(prefix + "-legacy-map");
                        GD.Print($"MAPCOMPACT LEGACY OK {prefix}");
                    }
                }
                else if (ui.UsesCompactMap)
                    await MapUiClick(tree, ui.CompactMenuButton.GetGlobalRect().GetCenter());
                NeedMapUi(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y)
                    && ui.Surface.Visible && !ui.CatalogOpen && !ui.HasBodyRow(mars) && ui.HasBodyRow(asteroid),
                    "el catálogo no es voluntario o alteró la lista local");
                if (ui.UsesCompactMap)
                    NeedMapUi(!ui.SetButton.IsVisibleInTree() && !ui.ClearButton.IsVisibleInTree(),
                        "el mapa compacto muestra acciones sin destino ni selección");
                await MapUiClick(tree, ui.BodyButton(asteroid).GetGlobalRect().GetCenter());
                NeedMapUi(ReferenceEquals(ui.Inspected, asteroid) && !ui.SetButton.Disabled && ui.SetButton.IsVisibleInTree(),
                    "el asteroide cercano dejó de ser elegible o no muestra Fijar destino");
                await MapUiClick(tree, ui.BodyButton(moon).GetGlobalRect().GetCenter());
                await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
                NeedMapUi(scene._target == moon && scene._plan is not null, "falta un destino local y una propuesta real de control");
                if (ui.UsesCompactMap)
                    NeedMapUi(!ui.SetButton.IsVisibleInTree() && ui.ClearButton.IsVisibleInTree(),
                        "el destino fijado no sustituyó Fijar por Quitar");
                if (System.Environment.GetEnvironmentVariable("ORS_CI_MAP_FOCUS") == "1")
                {
                    await MapUiClick(tree, ui.BodyButton(asteroid).GetGlobalRect().GetCenter());
                    await VerifyMapCenter(prefix, spanish, earth, moon);
                }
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
                if (ui.UsesCompactMap)
                    NeedMapUi(!ui.SetButton.IsVisibleInTree() && !ui.ClearButton.IsVisibleInTree(),
                        "la consulta de catálogo muestra acciones no disponibles");
                else
                {
                    await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
                    await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
                }
                NeedMapUi(ReferenceEquals(scene._target, moon) && ReferenceEquals(scene._plan, oldPlan)
                    && ReferenceEquals(scene._sim, oldFlight) && scene._sim.Time == oldTime && scene.Warp.Index == oldWarp
                    && scene._renderer.MapMode == oldMode && scene._renderer.SystemView == oldSystem
                    && scene._renderer.Zoom == oldZoom && receiver.Unhandled == events,
                    "la consulta cambió navegación, propuesta, vista o recibió clic a través");

                await Capture(prefix + "-earth-catalogue");
                if (portraitEnabled)
                    await VerifyOrbitalPortrait(prefix, spanish, earth, moon, mars);
                else
                    NeedMapUi(ui.OrbitalPortraitCount == 0 && ui.OrbitalPortraitRequested == 0,
                        "el catálogo normal creó recursos 3D");
                await MapUiClick(tree, ui.CatalogButton.GetGlobalRect().GetCenter());
                NeedMapUi(!ui.CatalogOpen && !ui.HasBodyRow(mars) && scene._target == moon, "cerrar catálogo alteró el objetivo local");
                await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
                if (ui.UsesCompactMap)
                    NeedMapUi(scene._target is null && !ui.ClearButton.IsVisibleInTree(),
                        "Quitar destino siguió visible después de quitarlo");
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
            GD.Print($"CATALOGUETST CAPTURES OK count={(motionEnabled ? 16 : portraitEnabled ? 8 : 4)} diagnosticOff={(!portraitEnabled)}");
            SelfTest.Quit(0);

            async System.Threading.Tasks.Task VerifyCompactMap(string prefix, bool spanish, bool oldHud, bool oldHints)
            {
                var hud = scene._hud;
                var viewport = tree.Root.GetVisibleRect();
                var menu = ui.CompactMenuButton;
                var realTime = ui.CompactTimeButton;
                NeedMapUi(!ui.Surface.Visible && !ui.CatalogButton.IsVisibleInTree()
                    && !ui.RouteLegend.IsVisibleInTree() && !ui.SetButton.IsVisibleInTree()
                    && hud.CompactMapHud && !hud.AtlasLegacyVisible && !hud.MapKeyboardHintsVisible,
                    "el mapa no abre despejado");
                NeedMapUi(ui.CompactReadouts.IsVisibleInTree() && viewport.Encloses(ui.CompactReadouts.GetGlobalRect())
                    && ui.CompactAltitude.Contains("km", StringComparison.Ordinal)
                    && (ui.CompactFuel.Contains(" t", StringComparison.Ordinal) || ui.CompactFuel.Contains(" kg", StringComparison.Ordinal)),
                    "faltan unidades de altura o combustible");
                NeedMapUi(viewport.Encloses(menu.GetGlobalRect()) && viewport.Encloses(realTime.GetGlobalRect())
                    && !menu.GetGlobalRect().Intersects(realTime.GetGlobalRect())
                    && !menu.GetGlobalRect().Intersects(ui.ToggleButton.GetGlobalRect())
                    && !ui.CompactReadouts.GetGlobalRect().HasPoint(viewport.GetCenter())
                    && ui.ToggleButton.Text.Contains(spanish ? "Cerrar mapa" : "Close map", StringComparison.OrdinalIgnoreCase),
                    "salida, menú o tiempo real recortados o superpuestos");
                var sim = scene._sim;
                var time = sim.Time;
                scene.Warp.Increase();
                NeedMapUi(scene.Warp.Speed != 1, "la prueba no avanzó un escalón de tiempo");
                await MapUiClick(tree, realTime.GetGlobalRect().GetCenter());
                NeedMapUi(scene.Warp.Speed == 1 && sim.Time == time && ReferenceEquals(sim, scene._sim),
                    "Tiempo real no restableció ×1 sin saltar el reloj");
                const string notice = "MAPCOMPACT aviso de control";
                hud.ShowMessage(notice);
                await MapUiFrames(tree, 2);
                var (noticeText, bounds) = hud.MeasureMessage();
                NeedMapUi(noticeText == notice && viewport.Encloses(bounds)
                    && !bounds.Intersects(ui.CompactReadouts.GetGlobalRect()), "aviso eliminado o tapado por lecturas");
                hud.ShowMessage(string.Empty);
                scene._renderer.QueueRedraw();
                await MapUiFrames(tree, 4);
                NeedMapUi(scene._renderer.LastMapStrokes.Contains(MapStrokeKind.Orbit), "la muestra plegada no dibujó la órbita");
                var image = tree.Root.GetTexture().GetImage();
                NeedMapUi(image is not null && !image.IsEmpty() && image.GetSize() == tree.Root.Size
                    && image.SavePng(Path.Combine(output, prefix + "-compact-folded.png")) == Error.Ok, "sin captura plegada");
                await MapUiClick(tree, menu.GetGlobalRect().GetCenter());
                NeedMapUi(ui.Surface.IsVisibleInTree() && ui.CatalogButton.IsVisibleInTree()
                    && ui.RouteLegend.IsVisibleInTree() && menu.ButtonPressed, "no abrió detalles mediante el ratón");
                await Capture(prefix + "-compact-expanded");
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                NeedMapUi(!ui.Surface.IsVisibleInTree() && !hud.CompactMapHud
                    && hud.AtlasLegacyVisible == oldHud && hud.MapKeyboardHintsVisible == oldHints,
                    "regresar al vuelo no recuperó el HUD anterior");
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                NeedMapUi(!ui.Surface.IsVisibleInTree(), "los detalles reaparecieron sin pedirlos");
                await MapUiClick(tree, menu.GetGlobalRect().GetCenter());
                GD.Print($"MAPCOMPACT OK {prefix} folded=True indicators=True realTime=True warning=True restored=True");
            }

            async System.Threading.Tasks.Task VerifyMapCenter(string prefix, bool spanish, CelestialBody earth, CelestialBody moon)
            {
                scene.UpdatePrediction();
                var renderer = scene._renderer;
                renderer.QueueRedraw();
                await MapUiFrames(tree, 4);
                var sim = scene._sim;
                var position = sim.RigidBody.Position;
                var velocity = sim.RigidBody.Velocity;
                var time = sim.Time;
                var warp = scene.Warp.Index;
                var target = scene._target;
                var plan = scene._plan;
                var prediction = renderer.Prediction;
                var node = scene._node;
                var inspected = ui.Inspected;
                var zoom = renderer.Zoom;
                var size = tree.Root.GetVisibleRect().Size;
                var defaultDisc = renderer.MapDiscFor(size);
                var defaultShip = renderer.MapPointFor(size, position);
                var screenCenter = size * 0.5f;
                NeedMapUi(target == moon && plan is not null && prediction is { Count: > 0 }
                    && inspected != moon && defaultShip.DistanceTo(screenCenter) > 20,
                    "falta un control con destino, consulta y predicción distintos del encuadre");
                await Change(OrbitalMapCenter.Ship, spanish ? "Nave" : "Ship");
                NeedMapUi(renderer.MapPointFor(size, position).DistanceTo(screenCenter) < 0.1f
                    && System.Linq.Enumerable.Any(renderer.MapMarkers,
                        m => m.Active && m.Position.DistanceTo(screenCenter) < 0.1f)
                    && renderer.MapDiscFor(size).Scale == defaultDisc.Scale, "la nave activa no quedó centrada en el dibujo");
                await Capture(prefix + "-center-ship");

                await Change(OrbitalMapCenter.Moon, spanish ? "Luna" : "Moon");
                var moonOffset = moon.SolarSystemPosition(sim.Time) - earth.SolarSystemPosition(sim.Time);
                NeedMapUi(renderer.MapPointFor(size, moonOffset).DistanceTo(screenCenter) < 0.1f
                    && renderer.HitBodyMarker(screenCenter) == moon
                    && renderer.MapDiscFor(size).Scale <= defaultDisc.Scale,
                    "la Luna no quedó centrada con marca seleccionable");
                await Capture(prefix + "-center-moon");

                await Change(OrbitalMapCenter.Earth, spanish ? "Tierra" : "Earth");
                NeedMapUi(renderer.MapDiscFor(size) == defaultDisc
                    && renderer.HitBodyMarker(screenCenter) == earth, "la Tierra no recuperó su encuadre");
                await Capture(prefix + "-center-earth");

                await Change(OrbitalMapCenter.Normal, spanish ? "Normal" : "Default");
                NeedMapUi(renderer.MapDiscFor(size) == defaultDisc
                    && renderer.MapPointFor(size, position) == defaultShip, "el botón Normal no restituyó la proyección exacta");
                GD.Print($"MAPCENTERTST OK {prefix} orbit=True ship=True earth=True moon=True restored=True preserved=True");

                async System.Threading.Tasks.Task Change(OrbitalMapCenter center, string label)
                {
                    var b = ui.MapCenterButton(center);
                    var rect = b.GetGlobalRect();
                    NeedMapUi(b.IsVisibleInTree() && !b.Disabled && b.Text == label
                        && tree.Root.GetVisibleRect().Encloses(rect), $"control invisible o mal localizado: {center}");
                    await MapUiClick(tree, rect.GetCenter());
                    NeedMapUi(b.ButtonPressed && renderer.MapCenter == center && renderer.MapMode && !renderer.SystemView
                        && ReferenceEquals(scene._sim, sim) && scene._sim.CurrentBody == earth
                        && sim.Time == time && sim.RigidBody.Position.Equals(position) && sim.RigidBody.Velocity.Equals(velocity)
                        && renderer.Zoom == zoom && scene.Warp.Index == warp && scene._target == target
                        && ReferenceEquals(scene._plan, plan) && ReferenceEquals(renderer.Prediction, prediction)
                        && ReferenceEquals(scene._node, node) && ui.Inspected == inspected,
                        $"centrar cambió navegación, tiempo o consulta: {center}");
                }
            }

            async System.Threading.Tasks.Task VerifyOrbitalPortrait(string prefix, bool spanish, CelestialBody earth, CelestialBody moon, CelestialBody mars)
            {
                var toggle = ui.OrbitalPortraitButton ?? throw new InvalidOperationException("sin control experimental");
                var card = ui.OrbitalPortraitCard ?? throw new InvalidOperationException("sin tarjeta experimental");
                var image = ui.OrbitalPortraitImage ?? throw new InvalidOperationException("sin lienzo experimental");
                int wanted = ui.OrbitalPortraitRequested;
                int entries = ui.OrbitalPortraitCount;
                var flight = scene._sim;
                var target = scene._target;
                var plan = scene._plan;
                double time = flight.Time;
                double zoom = scene._renderer.Zoom;
                int warp = scene.Warp.Index;
                int before = receiver.Unhandled;

                NeedMapUi(!toggle.IsVisibleInTree() && !card.IsVisibleInTree() && ui.OrbitalPortraitAllIdle,
                    "Marte no debe abrir o renderizar el experimento");
                await Pick(earth);
                NeedMapUi(toggle.IsVisibleInTree() && !card.IsVisibleInTree() && ui.OrbitalPortraitRequested == wanted,
                    "inspeccionar no debe renderizar ni abrir el retrato sin clic explícito");
                ui.OrbitalPortraitForceUnavailableForTest = true;
                await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                await MapUiFrames(tree, 4);
                NeedMapUi(card.IsVisibleInTree() && !image.IsVisibleInTree()
                    && ui.OrbitalPortraitStatus?.Contains(spanish ? "no disponible" : "unavailable", StringComparison.Ordinal) == true
                    && ui.Inspected == earth && ui.OrbitalPortraitRequested == wanted && ui.OrbitalPortraitCount == entries,
                    "el respaldo 2D no conservó la ficha o intentó renderizar");
                await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                ui.OrbitalPortraitForceUnavailableForTest = false;
                await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                await MapUiFrames(tree, 12);
                NeedMapUi(card.IsVisibleInTree() && image.IsVisibleInTree() && ui.OrbitalPortraitAllIdle
                    && ui.OrbitalPortraitCount == (entries == 0 ? 1 : entries), "la Tierra no queda visible en caché");
                int earthBlue = BlueSurface();
                await Capture(prefix + "-portrait-earth");
                if (motionEnabled) await VerifyMotion("earth");
                int earthRequests = ui.OrbitalPortraitRequested;
                await MapUiFrames(tree, 24);
                NeedMapUi(earthRequests == ui.OrbitalPortraitRequested && ui.OrbitalPortraitAllIdle,
                    "el lienzo volvió a renderizar con una selección estable");
                await Pick(moon);
                await MapUiFrames(tree, 12);
                NeedMapUi(card.IsVisibleInTree() && image.IsVisibleInTree() && ui.OrbitalPortraitAllIdle
                    && ui.OrbitalPortraitCount == 2, "la Luna no queda visible en caché");
                int moonBlue = BlueSurface();
                NeedMapUi(earthBlue > 10 && moonBlue < earthBlue * 0.2 && tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                    "los retratos no se distinguen o el catálogo no cabe en pantalla");
                await Capture(prefix + "-portrait-moon");
                if (motionEnabled) await VerifyMotion("moon");

                int populated = ui.OrbitalPortraitRequested;
                NeedMapUi(populated == 2 && ui.OrbitalPortraitCompleted == 2, "la caché excedió dos renderizados");
                await Pick(mars);
                int hiddenMotion = ui.OrbitalMotionUpdates;
                await MapUiFrames(tree, 12);
                NeedMapUi(!ui.OrbitalMotionPlaying && ui.OrbitalMotionUpdates == hiddenMotion, "animación activa fuera de vista");
                NeedMapUi(!card.IsVisibleInTree() && !toggle.IsVisibleInTree() && ui.OrbitalPortraitAllIdle
                    && ui.OrbitalPortraitRequested == populated, "un cuerpo no compatible renderizó estando oculto");
                await Pick(earth);
                NeedMapUi(image.IsVisibleInTree() && ui.OrbitalPortraitRequested == populated, "Tierra no reutilizó la textura");
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                await MapUiFrames(tree, 30);
                NeedMapUi(!ui.Surface.Visible && !card.IsVisibleInTree() && ui.OrbitalPortraitAllIdle
                    && ui.OrbitalPortraitRequested == populated, "se renderizó mientras se volaba con el mapa cerrado");
                await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
                if (ui.UsesCompactMap)
                    await MapUiClick(tree, ui.CompactMenuButton.GetGlobalRect().GetCenter());
                await MapUiClick(tree, ui.CatalogButton.GetGlobalRect().GetCenter());
                await Pick(moon);
                NeedMapUi(!card.IsVisibleInTree(), "la vista reapareció sin una nueva elección al reabrir el mapa");
                await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                await MapUiFrames(tree, 12);
                NeedMapUi(image.IsVisibleInTree() && ui.OrbitalPortraitRequested == populated,
                    "Luna no reutilizó la textura al reabrir");
                await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                NeedMapUi(!card.IsVisibleInTree() && ReferenceEquals(scene._sim, flight) && ReferenceEquals(scene._target, target)
                    && ReferenceEquals(scene._plan, plan) && flight.Time == time && scene.Warp.Index == warp && scene._renderer.Zoom == zoom
                    && receiver.Unhandled == before, "consultar retrato cambió vuelo o propagó clic");
                GD.Print($"CATALOGPORTRAIT OK {prefix} requests={populated} completed={ui.OrbitalPortraitCompleted} cached=True hiddenIdle=True fallback=True preserved=True earthBlue={earthBlue} moonBlue={moonBlue}");

                async System.Threading.Tasks.Task VerifyMotion(string body)
                {
                    var animate = ui.OrbitalMotionButton ?? throw new InvalidOperationException("sin animación voluntaria");
                    NeedMapUi(animate.IsVisibleInTree() && !ui.OrbitalMotionPlaying, "autoinicio o control no visible");
                    var viewport = tree.Root.GetVisibleRect();
                    NeedMapUi(viewport.Encloses(animate.GetGlobalRect()) && viewport.Encloses(image.GetGlobalRect())
                        && viewport.Encloses(toggle.GetGlobalRect()), "control o retrato cortado a este tamaño");
                    int preClick = ui.OrbitalMotionUpdates;
                    await MapUiFrames(tree, 8);
                    NeedMapUi(ui.OrbitalMotionUpdates == preClick, "la vista estática generó actualizaciones de animación");
                    int requested = ui.OrbitalPortraitRequested;
                    double[] off = await SampleFrames();
                    int start = ui.OrbitalMotionUpdates;
                    await MapUiClick(tree, animate.GetGlobalRect().GetCenter());
                    NeedMapUi(ui.OrbitalMotionPlaying, "el clic para animar no funcionó");
                    await MapUiFrames(tree, 16);
                    await Capture(prefix + "-motion-" + body + "-a");
                    using var a = Pixels();
                    double[] on = await SampleFrames();
                    await Capture(prefix + "-motion-" + body + "-b");
                    using var b = Pixels();
                    int changed = 0;
                    for (int y = 0; y < a.GetHeight(); y += 2)
                    for (int x = 0; x < a.GetWidth(); x += 2)
                    {
                        Color ca = a.GetPixel(x, y), cb = b.GetPixel(x, y);
                        if (Math.Abs(ca.R-cb.R)+Math.Abs(ca.G-cb.G)+Math.Abs(ca.B-cb.B) > 0.075f) changed++;
                    }
                    int ticks = ui.OrbitalMotionUpdates - start;
                    double duration = ui.OrbitalMotionSeconds;
                    NeedMapUi(changed > 8, "fotogramas visualmente idénticos: " + body + "/" + changed);
                    NeedMapUi(ticks > 2 && ticks <= Math.Ceiling(duration * MapBrowser.OrbitalMotionUpdatesPerSecond) + 1
                        && ui.OrbitalPortraitAllIdle && ui.OrbitalPortraitRequested == requested, "se excedió el presupuesto de actualización");
                    await MapUiClick(tree, animate.GetGlobalRect().GetCenter());
                    int paused = ui.OrbitalMotionUpdates;
                    await MapUiFrames(tree, 12);
                    NeedMapUi(!ui.OrbitalMotionPlaying && ui.OrbitalMotionUpdates == paused, "botón de pausa no detuvo las actualizaciones");
                    await MapUiClick(tree, animate.GetGlobalRect().GetCenter());
                    bool oldPaused = tree.Paused;
                    int globalPause = ui.OrbitalMotionUpdates;
                    try { tree.Paused = true; await MapUiFrames(tree, 12); }
                    finally { tree.Paused = oldPaused; }
                    NeedMapUi(ui.OrbitalMotionUpdates == globalPause, "se anima durante la pausa global");
                    GD.Print(FormattableString.Invariant($"CATALOGMOTION OK {prefix} body={body} changed={changed} ticks={ticks} seconds={duration:F3} medianOffMs={off[20]:F2} medianOnMs={on[20]:F2} p95OffMs={off[37]:F2} p95OnMs={on[37]:F2} noRecache=True pause=True"));
                }

                async System.Threading.Tasks.Task<double[]> SampleFrames()
                {
                    var samples = new double[40];
                    for (int i = 0; i < samples.Length; i++)
                    {
                        long t = Stopwatch.GetTimestamp();
                        await MapUiFrames(tree, 1);
                        samples[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    }
                    Array.Sort(samples);
                    return samples;
                }

                Image Pixels()
                {
                    var rect = image.GetGlobalRect();
                    using var frame = tree.Root.GetTexture().GetImage();
                    return frame.GetRegion(new Rect2I((int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y));
                }

                async System.Threading.Tasks.Task Pick(CelestialBody body)
                {
                    var row = ui.BodyButton(body);
                    ui.ContentScroll.EnsureControlVisible(row);
                    await MapUiFrames(tree, 6);
                    NeedMapUi(ui.ContentScroll.GetGlobalRect().HasPoint(row.GetGlobalRect().GetCenter()), "fila de retrato fuera del scroll");
                    await MapUiClick(tree, row.GetGlobalRect().GetCenter());
                    await MapUiFrames(tree, 4);
                    NeedMapUi(ReferenceEquals(ui.Inspected, body), "no se inspeccionó el cuerpo por clic");
                }

                int BlueSurface()
                {
                    var photo = image.Texture?.GetImage();
                    if (photo is null || photo.IsEmpty()) throw new InvalidOperationException("retrato sin píxeles");
                    NeedMapUi(photo.GetSize() == new Vector2I(160, 160), "se excedió el presupuesto del retrato");
                    int visible = 0, blue = 0;
                    for (int y = 0; y < 160; y += 4)
                    for (int x = 0; x < 160; x += 4)
                    {
                        Color c = photo.GetPixel(x, y);
                        if (c.A <= 0.90f) continue;
                        visible++;
                        if (c.B > c.R * 1.33f && c.B > 0.16f) blue++;
                    }
                    NeedMapUi(visible > 200 && visible < 1100, "la esfera no es visible o el fondo no es transparente");
                    return blue;
                }
            }

            void Install(CelestialBody body, double radius)
            {
                var sim = new FlightSimulator(scene._system, scene._sim.Vessel.Clone("Banco de consulta"), body,
                    ConicOrbit.Circular(radius, body.Mass, 0, 0.3).Origin);
                scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { sim },
                    scene._system, scene._world, null, 0, GameFlow.Tutorials));
            }

            async System.Threading.Tasks.Task Capture(string name)
            {
                scene._renderer.QueueRedraw();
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
