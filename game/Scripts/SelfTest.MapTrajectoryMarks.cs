using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMapTrajectoryMarksSelfTest()
    {
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            var tree = (SceneTree)Engine.GetMainLoop();
            await MapUiFrames(tree, 4);
            var scene = tree.CurrentScene as Main ?? throw new InvalidOperationException("falta Main");
            // Banco de interfaz: fija el estado de vuelo para comparar dibujo,
            // clic y dos viewports; UpdatePrediction sigue usando el predictor
            // y el estado reales de la escena. El juego normal no se congela.
            scene.SetProcess(false);
            var renderer = scene._renderer;
            var marks = scene._mapTrajectoryMarks;
            marks.TraceLayout = true;
            var earth = scene._system.Require("Earth");
            var moon = scene._system.Require("Moon");
            string? screenDir = System.Environment.GetEnvironmentVariable("ORS_CI_TRAJECTORY_SCREEN_DIR");
            bool rendered = !string.IsNullOrEmpty(screenDir);
            int captureCount = 0;
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                tree.Root.ContentScaleSize = size;
                if (rendered)
                    tree.Root.Size = size;
                await MapUiFrames(tree, 5);
                NeedMapUi(scene.GetViewport().GetVisibleRect().Size == new Vector2(size.X, size.Y),
                    $"no se aplicó el viewport de {size.X}×{size.Y}: {scene.GetViewport().GetVisibleRect().Size}");
                string prefix = size.Y == 720 ? "720p" : "1080p";

                await Near(false);
                // Vuelo cerrado bajo y sin encuentro: cero anotaciones.
                var quiet = ConicOrbit.Circular(earth.Radius + 90_000, earth.Mass, 0, 0.3).Origin;
                Install(earth, quiet);
                await MapUiClick(tree, scene._mapBrowser.ToggleButton.GetGlobalRect().GetCenter());
                scene.UpdatePrediction();
                await DrawFrames();
                NeedMapUi(renderer.MapMode && marks.LastDrawn.Count == 0, "una órbita cerrada sin transición produjo marcas");
                await Capture(prefix + "-no-forecast");

                var escape = await ShowFixture(MapTrajectoryMarks.Kind.Escape);
                await Capture(prefix + "-escape");
                int priorWarp = scene.Warp.Index;
                int priorStage = scene._sim.Vessel.ActiveStageIndex;
                var priorBody = scene._mapBrowser.Inspected;
                var priorTarget = scene._target;
                var priorPilot = scene._transferPilot;
                var priorFocus = tree.Root.GuiGetFocusOwner();
                double priorTime = scene._sim.Time;
                Vector2 clickLabel = escape.Label.GetCenter();
                await MapUiClick(tree, marks.GetGlobalTransformWithCanvas() * clickLabel);
                NeedMapUi(scene._hud.MessageText.Contains("Escape", StringComparison.Ordinal)
                    && scene._hud.MessageText.Contains(moon.DisplayName, StringComparison.Ordinal)
                    && scene._hud.MessageText.Contains(earth.DisplayName, StringComparison.Ordinal)
                    && (scene._hud.MessageText.Contains("reloj de vuelo", StringComparison.Ordinal)
                        || scene._hud.MessageText.Contains("flight time", StringComparison.Ordinal)),
                    "el clic de la etiqueta no publicó detalle de cuerpos y reloj");
                NeedMapUi(scene._target == priorTarget && scene._mapBrowser.Inspected == priorBody
                    && scene._transferPilot == priorPilot && scene._sim.Vessel.ActiveStageIndex == priorStage
                    && scene.Warp.Index == priorWarp && tree.Root.GuiGetFocusOwner() == priorFocus
                    && scene._sim.Time >= priorTime && scene._sim.Time - priorTime < 1,
                    "inspección cambió foco, cuerpo, destino, piloto o reloj");

                var encounter = await ShowFixture(MapTrajectoryMarks.Kind.Encounter, requireFar: true);
                await Capture(prefix + "-encounter");
                double zoomBefore = renderer.Zoom;
                C22TapFlightKey(Key.Minus);
                C22TapFlightKey(Key.Minus);
                await DrawFrames();
                NeedMapUi(renderer.Zoom < zoomBefore * 0.65 && marks.LastDrawn.Any(mark => mark.Type == MapTrajectoryMarks.Kind.Encounter),
                    $"el zoom alejado perdió la marca: antes={zoomBefore:F5} después={renderer.Zoom:F5}; {marks.LayoutStatus}");
                var far = Verify(MapTrajectoryMarks.Kind.Encounter);
                await Capture(prefix + "-wide");
                await VerifyZoomOcclusion(far);

                // Caso negativo: un panel real se pone ante el ancla, no otro
                // objetivo, y tanto dibujo como hit deben ceder.
                var ui = scene._mapBrowser;
                var originalOccupied = marks.Occupied;
                Vector2 anchor = far.Anchor;
                var squeeze = new[]
                {
                    new Rect2(anchor + new Vector2(-900, -900), new Vector2(885, 1800)),
                    new Rect2(anchor + new Vector2(15, -900), new Vector2(885, 1800)),
                    new Rect2(anchor + new Vector2(-15, -900), new Vector2(30, 885)),
                    new Rect2(anchor + new Vector2(-15, 15), new Vector2(30, 885)),
                };
                try
                {
                    marks.Occupied = () => originalOccupied().Concat(squeeze);
                    await DrawFrames();
                    NeedMapUi(marks.LastDrawn.Any(mark => mark.Type == far.Type && !mark.Label.HasArea())
                        && marks.Hit(anchor) is not null,
                        "la falta de sitio para texto ocultó el glifo libre o bloqueó su detalle");
                }
                finally
                {
                    marks.Occupied = originalOccupied;
                }
                await DrawFrames();
                far = Verify(MapTrajectoryMarks.Kind.Encounter);
                var parents = (Control)ui.ToggleButton.GetParent();
                Vector2 previous = parents.Position;
                parents.Position += far.Anchor - ui.Surface.GetGlobalRect().Position - new Vector2(6, 6);
                await DrawFrames();
                NeedMapUi(ui.ContainsControlsAt(far.Anchor) && marks.LastDrawn.All(mark => mark.Type != far.Type)
                    && marks.Hit(far.Anchor) is null, "el marcador cubrió el panel o siguió capturando clics");
                await Capture(prefix + "-crowded");
                parents.Position = previous;
                await DrawFrames();
                var visible = Verify(MapTrajectoryMarks.Kind.Encounter);
                Vector2 edgePoint = visible.Anchor;
                var oldFlight = scene._sim;
                // Cambiar la nave y su marco invalida el registro anterior, incluso
                // antes de que Godot vuelva a dibujar.
                var moonOrbit = ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, 0.3).Origin;
                Install(moon, moonOrbit);
                NeedMapUi(scene._sim != oldFlight && marks.Hit(edgePoint) is null, "la marca sobrevivió a otro cuerpo");
                scene.UpdatePrediction();
                await DrawFrames();
                NeedMapUi(marks.LastDrawn.Count == 0, "la predicción vieja reapareció en el cuerpo nuevo");
                await Near(false);
                NeedMapUi(marks.LastDrawn.Count == 0 && marks.Hit(edgePoint) is null, "quedó clicable con el mapa cerrado");
                await VerifyPractice(prefix, quiet);
                GD.Print($"TRAJECTORYMARKTST RESOLUTION OK width={size.X} height={size.Y} shapes=True contrast=True zoom=True noWarp=True occlusion=True glyphWithoutLabel=True zoomRecovery=True noStale=True");
            }
            GD.Print($"TRAJECTORYMARKTST OK captureCount={captureCount} renderer={DisplayServer.GetName()}");
            SelfTest.Quit(0);

            async Task VerifyPractice(string prefix, OrbitalState quiet)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var card = browser.PracticeCard;
                var catcher = new MapUiPointerWitness();
                scene.AddChild(catcher);
                try
                {
                    Install(earth, quiet);
                    await Near(true);
                    NeedMapUi(!card.IsVisibleInTree(), "ayuda mostrada sin activar la práctica");
                    if (scene._target is not null)
                        await MapUiClick(tree, browser.ClearButton.GetGlobalRect().GetCenter());
                    NeedMapUi(scene._target is null, "el banco no limpió el destino anterior");
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(Language.Spanish);
                    scene.UpdatePrediction();
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(card.Proposal.Text.Contains("SIN PROPUESTA")
                        && card.Forecast.Text.Contains("Sin cruce") && card.RealTime.Text == "Tiempo real  ×1",
                        $"sin ruta se anunció otra cosa: {card.Proposal.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-practice-empty-es");

                    await MapUiClick(tree, browser.BodyButton(moon).GetGlobalRect().GetCenter());
                    NeedMapUi(scene._target is null && card.Proposal.Text.Contains("SIN PROPUESTA"),
                        "inspeccionar la Luna marcó destino o anunció ruta");
                    await MapUiClick(tree, browser.SetButton.GetGlobalRect().GetCenter());
                    Localization.SetLanguage(Language.English);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(scene._target == moon && scene._plan is not null
                        && card.Proposal.Text.StartsWith("PROPOSAL · Moon", StringComparison.Ordinal)
                        && card.Forecast.Text.Contains("No crossing"),
                        $"propuesta real confundida con traza: {card.Proposal.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-practice-proposal-en");

                    var encounter = await ShowFixture(MapTrajectoryMarks.Kind.Encounter);
                    NeedMapUi(card.Forecast.Text.Contains("Encounter with Moon") && card.Proposal.Text.Contains("NO PROPOSAL"),
                        $"pronóstico lunar dependió de una propuesta: {card.Proposal.Text} / {card.Forecast.Text}");
                    NeedMapUi(!card.GetGlobalRect().Intersects(encounter.Glyph)
                        && !card.GetGlobalRect().Intersects(encounter.Label), "la tarjeta tapó una marca visible");

                    var escape = await ShowFixture(MapTrajectoryMarks.Kind.Escape);
                    CheckPanel();
                    NeedMapUi(card.Proposal.Text.Contains("NO EARTH PROPOSAL")
                        && card.Forecast.Text.Contains("Escape to Earth"), "mala distinción durante salida lunar");
                    await Capture(prefix + "-practice-return-en");

                    scene.Warp.SetIndex(1);
                    NeedMapUi(scene.Warp.Index != 0, "banco sin aceleración real");
                    scene._hud.ShowMessage("LUNARMAP_NO_MAP_CLICK");
                    var beforeTarget = scene._target;
                    var beforePlan = scene._plan;
                    var beforeFocus = tree.Root.GuiGetFocusOwner();
                    var beforeSim = scene._sim;
                    var beforeInspected = browser.Inspected;
                    var beforeMessage = scene._hud.MessageText;
                    var beforePilot = scene._transferPilot;
                    bool beforePaused = scene._paused, beforeMap = renderer.MapMode, beforeSystem = renderer.SystemView;
                    double beforeTime = scene._sim.Time, beforeZoom = renderer.Zoom;
                    var priorUnhandled = catcher.Unhandled;
                    Vector2 point = tree.Root.GetFinalTransform() * card.RealTime.GetGlobalRect().GetCenter();
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index != 0, "pasar sobre Tiempo real redujo el reloj");
                    MapUiMouse(point, true);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index != 0, "la pulsación sin soltar redujo el reloj");
                    MapUiMouse(point, false);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index == 0 && scene._target == beforeTarget && scene._plan == beforePlan
                        && scene._sim == beforeSim && scene._sim.Time == beforeTime && scene._paused == beforePaused
                        && renderer.MapMode == beforeMap && renderer.SystemView == beforeSystem && renderer.Zoom == beforeZoom
                        && browser.Inspected == beforeInspected && scene._transferPilot == beforePilot
                        && scene._hud.MessageText == beforeMessage && tree.Root.GuiGetFocusOwner() == beforeFocus
                        && catcher.Unhandled == priorUnhandled,
                        $"Tiempo real o propagación: warp={scene.Warp.Index} target={scene._target == beforeTarget}"
                        + $" plan={scene._plan == beforePlan} sim={scene._sim == beforeSim} time={scene._sim.Time == beforeTime}"
                        + $" pause={scene._paused == beforePaused} map={renderer.MapMode == beforeMap}"
                        + $" system={renderer.SystemView == beforeSystem} zoom={renderer.Zoom == beforeZoom}"
                        + $" inspected={browser.Inspected == beforeInspected} pilot={scene._transferPilot == beforePilot}"
                        + $" message={scene._hud.MessageText == beforeMessage} focus={tree.Root.GuiGetFocusOwner() == beforeFocus}"
                        + $" unhandled={catcher.Unhandled - priorUnhandled}");
                    NeedMapUi(marks.Hit(escape.Glyph.GetCenter()) is not null, "el botón invalidó una marca vecina");

                    await MapUiClick(tree, browser.SystemButton.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    NeedMapUi(renderer.SystemView && card.Forecast.Text.Contains("Open orbital view"),
                        "la vista global retuvo un pronóstico orbital");
                    await MapUiClick(tree, browser.SystemButton.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    if (scene._target is not null)
                        await MapUiClick(tree, browser.ClearButton.GetGlobalRect().GetCenter());
                    await Near(false);
                    NeedMapUi(!card.IsVisibleInTree(), "el panel continuó visible al cerrar el mapa");
                    GD.Print($"LUNARMAPCARDTST OK {prefix} optIn=True noPlan=True proposal=True encounter=True return=True realTime=True noPass=True layouts=ES+EN");
                }
                finally
                {
                    catcher.QueueFree();
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                }

                void CheckPanel()
                {
                    var screen = tree.Root.GetVisibleRect();
                    var rect = card.GetGlobalRect();
                    NeedMapUi(card.IsVisibleInTree() && screen.Encloses(rect)
                        && new[] { (Control)card.Proposal, card.Forecast, card.RealTime }
                            .All(child => rect.Encloses(child.GetGlobalRect()) && child.GetGlobalRect().HasArea())
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !rect.Intersects(hud)),
                        $"tarjeta fuera de margen o sobre HUD: {rect} en {screen}");
                }
            }

            async Task Near(bool open)
            {
                if (renderer.MapMode != open)
                    await MapUiClick(tree, scene._mapBrowser.ToggleButton.GetGlobalRect().GetCenter());
                NeedMapUi(renderer.MapMode == open && !renderer.SystemView, "el botón de mapa no conservó la vista");
                await DrawFrames();
            }
            async Task DrawFrames()
            {
                renderer.QueueRedraw();
                marks.QueueRedraw();
                await MapUiFrames(tree, 4);
            }
            void Install(CelestialBody body, OrbitalState state)
            {
                var sim = new FlightSimulator(scene._system, scene._sim.Vessel.Clone("Sonda de escena"), body, state);
                scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { sim },
                    scene._system, scene._world, null, 0, GameFlow.Tutorials));
            }
            async Task<MapTrajectoryMarks.Mark> ShowFixture(MapTrajectoryMarks.Kind kind, bool requireFar = false)
            {
                var from = kind == MapTrajectoryMarks.Kind.Escape ? moon : earth;
                var to = kind == MapTrajectoryMarks.Kind.Escape ? earth : moon;
                var size = scene.GetViewport().GetVisibleRect().Size;
                renderer.Zoom = 1.0; // sólo encuadre del banco antes del zoom real de teclado
                int found = 0;
                for (int i = 0; i < (requireFar ? 144 : 72); i++)
                {
                    double time = (moon.Orbit?.Period ?? 100_000) * (i % 36) / 36;
                    Vec2d moonRelative = moon.SolarSystemPosition(time) - earth.SolarSystemPosition(time);
                    Vec2d moonVelocity = moon.SolarSystemVelocity(time) - earth.SolarSystemVelocity(time);
                    Vec2d direction = kind == MapTrajectoryMarks.Kind.Escape
                        ? Vec2d.FromAngle((i % 36 - 8) * Math.PI / 18)
                        : moonRelative.Normalized;
                    OrbitalState state;
                    if (kind == MapTrajectoryMarks.Kind.Escape)
                    {
                        state = new OrbitalState(time, direction * ((i < 36 ? 0.78 : 0.60) * moon.SphereOfInfluence),
                            direction * 125 + direction.Perpendicular * 22);
                    }
                    else
                    {
                        // La aproximación de pruebas del predictor entra desde
                        // el marco de Tierra con velocidad relativa hacia Luna.
                        // Muestrea la misma cónica antes del cruce para verificar
                        // que el glifo no se confunde con el icono de la nave.
                        Vec2d axis = i % 72 < 36 ? new Vec2d(1, 0) : direction;
                        var near = new OrbitalState(time, moonRelative + axis * (1.05 * moon.SphereOfInfluence),
                            moonVelocity - axis * 2_000);
                        var inbound = ConicOrbit.TryCreate(near, earth.Mass);
                        if (inbound is null) continue;
                        state = inbound.StateAt(time - (850 + 650 * (i / 36)));
                    }
                    var path = TrajectoryPredictor.Predict(scene._system, from, state);
                    if (path.Count < 2 || path[0].NextBody != to || path[1].Body != to)
                        continue;
                    found++;
                    Install(from, state);
                    await Near(true);
                    scene.UpdatePrediction();
                    renderer.Zoom = 1.0;
                    var point = to.SolarSystemPosition(path[1].StartTime) + path[1].Orbit.PositionAt(path[1].StartTime)
                        - from.SolarSystemPosition(state.Time);
                    Vector2 flat = renderer.MapPointFor(size, point) - renderer.MapDiscFor(size).Center;
                    if (!(flat.X > 0) || Math.Abs(flat.Y / flat.X) > 0.88)
                        continue;
                    // Encadre explícito del banco, igual proyección y escala
                    // del mapa. La reducción posterior sí se hace por teclas.
                    renderer.Zoom = Math.Clamp(size.X * 0.18 / flat.X, 0.04, 2.0);
                    await DrawFrames();
                    var actual = marks.LastDrawn.FirstOrDefault(mark => mark.Type == kind && mark.Label.HasArea());
                    // El zoom posterior mueve el ancla hacia el centro. Este
                    // encuadre deja margen al HUD para las dos escalas.
                    if (!actual.Label.HasArea() || actual.Anchor.X < size.X * 0.52f || actual.Anchor.Y < size.Y * 0.27f
                        || actual.Anchor.Y > size.Y * 0.80f)
                    {
                        if (found <= 3 || found % 6 == 0)
                            GD.Print($"TRAJECTORYMARKTST SAMPLE kind={kind} i={i} direct={path.Count} {marks.LayoutStatus}");
                        continue;
                    }
                    if (requireFar)
                    {
                        double zoom = renderer.Zoom;
                        renderer.Zoom = zoom / 1.25 / 1.25;
                        await DrawFrames();
                        bool roomAtBothZooms = marks.LastDrawn.Any(mark => mark.Type == kind && mark.Label.HasArea());
                        if (!roomAtBothZooms && (found <= 3 || found % 6 == 0))
                            GD.Print($"TRAJECTORYMARKTST SAMPLE kind={kind} i={i} far={marks.LayoutStatus}");
                        renderer.Zoom = zoom;
                        await DrawFrames();
                        if (!roomAtBothZooms || zoom / 1.25 / 1.25 <= 0.02) continue;
                    }
                    return Verify(kind);
                }
                throw new InvalidOperationException($"el predictor real no proyectó una {kind} rotulada en {size}; rutas={found}; {marks.LayoutStatus}");
            }
            MapTrajectoryMarks.Mark Verify(MapTrajectoryMarks.Kind kind)
            {
                var mark = marks.LastDrawn.Single(item => item.Type == kind && item.Label.HasArea());
                var path = renderer.Prediction!;
                var after = path.Single(segment => segment.Body == mark.To && Math.Abs(segment.StartTime - mark.Time) < 0.1);
                var from = scene._sim.CurrentBody;
                var worldPoint = after.Body.SolarSystemPosition(after.StartTime) + after.Orbit.PositionAt(after.StartTime)
                    - from.SolarSystemPosition(scene._sim.Time);
                Vector2 projected = renderer.MapPointFor(renderer.GetViewportRect().Size, worldPoint);
                NeedMapUi(projected.DistanceTo(mark.Anchor) < 0.30f && marks.Hit(mark.Label.GetCenter()) is not null,
                    "ancla o zona de clic no coincide con la traza");
                var viewport = renderer.GetViewportRect();
                NeedMapUi(viewport.Encloses(mark.Label.Grow(3)) && viewport.Encloses(mark.Glyph.Grow(3))
                    && !scene.MapTrajectoryUiBounds().Any(rect => rect.Intersects(mark.Label) || rect.Intersects(mark.Glyph))
                    && !renderer.MapLabels.Any(label => label.Rect.Intersects(mark.Label) || label.Rect.Intersects(mark.Glyph)),
                    "texto cortado o superpuesto al HUD o a otro nombre");
                NeedMapUi(MapTrajectoryMarks.Geometry(kind, mark.Anchor).Length == (kind == MapTrajectoryMarks.Kind.Escape ? 4 : 5)
                    && Contrast(MapTrajectoryMarks.Ink, MapTrajectoryMarks.Card) >= 7
                    && Contrast(mark.Accent, MapTrajectoryMarks.Card) >= 4.5,
                    "las formas sólo cambiaron de color o no tienen contraste");
                NeedMapUi(mark.Text.Contains(mark.From.DisplayName, StringComparison.Ordinal)
                    && mark.Text.Contains(mark.To.DisplayName, StringComparison.Ordinal)
                    && mark.Time > scene._sim.Time, "la etiqueta no conserva cuerpos y tiempo futuro");
                return mark;
            }
            async Task VerifyZoomOcclusion(MapTrajectoryMarks.Mark mark)
            {
                double before = renderer.Zoom;
                int steps = 0;
                bool withShip = false;
                string conflict = "";
                try
                {
                    while (steps < 18 && renderer.Zoom / 1.25 > 0.02)
                    {
                        C22TapFlightKey(Key.Minus);
                        steps++;
                        await DrawFrames();
                        if (marks.LastDrawn.Any(candidate => candidate.Type == mark.Type))
                            continue;

                        var arrival = renderer.Prediction!.Single(segment =>
                            segment.Body == mark.To && Math.Abs(segment.StartTime - mark.Time) < 0.1);
                        var origin = scene._sim.CurrentBody.SolarSystemPosition(scene._sim.Time);
                        var relative = arrival.Body.SolarSystemPosition(arrival.StartTime)
                            + arrival.Orbit.PositionAt(arrival.StartTime) - origin;
                        Vector2 point = renderer.MapPointFor(renderer.GetViewportRect().Size, relative);
                        var protectedBox = new Rect2(point - new Vector2(14, 14), new Vector2(28, 28));
                        bool ship = renderer.MapMarkers.Any(item => Hits(protectedBox, item.Position, item.Radius + 3));
                        bool body = renderer.LastBodyMarkers.Any(item => Hits(protectedBox, item.Center, item.Radius + 8));
                        bool hud = scene.MapTrajectoryUiBounds().Any(rect => protectedBox.Intersects(rect));
                        bool label = renderer.MapLabels.Any(item => protectedBox.Intersects(item.Rect));
                        bool screen = !renderer.GetViewportRect().Grow(-8).Encloses(
                            new Rect2(point - new Vector2(9, 9), new Vector2(18, 18)));
                        NeedMapUi(ship || body || hud || label || screen, "el zoom suprimió una marca sin conflicto geométrico real");
                        NeedMapUi(marks.Hit(point) is null, "la marca suprimida conservó una zona de clic");
                        withShip |= ship;
                        conflict = $"ship={ship} body={body} hud={hud} label={label} screen={screen}";
                        // Si el primer conflicto fue otro elemento, sigue
                        // hasta demostrar el píxel compartido con la nave.
                        if (withShip) break;
                    }
                    NeedMapUi(withShip, "el banco no hizo coincidir realmente el ancla con el icono de la nave");
                }
                finally
                {
                    for (int i = 0; i < steps; i++) C22TapFlightKey(Key.Equal);
                    await DrawFrames();
                }
                NeedMapUi(Math.Abs(renderer.Zoom - before) < 1e-8, "el zoom de ida y vuelta no regresó al encuadre");
                Verify(MapTrajectoryMarks.Kind.Encounter);
                GD.Print($"TRAJECTORYMARKTST ZOOM OCCLUSION OK steps={steps} {conflict} recovered=True");

                static bool Hits(Rect2 box, Vector2 center, float radius)
                {
                    Vector2 nearest = new(Mathf.Clamp(center.X, box.Position.X, box.End.X),
                        Mathf.Clamp(center.Y, box.Position.Y, box.End.Y));
                    return nearest.DistanceSquaredTo(center) <= radius * radius;
                }
            }

            async Task Capture(string name)
            {
                if (!rendered) return;
                await DrawFrames();
                var image = tree.Root.GetTexture().GetImage();
                if (image is null || image.IsEmpty())
                    throw new InvalidOperationException("el ejecutable no produjo una imagen GPU");
                Vector2I full = image.GetSize();
                NeedMapUi(full == tree.Root.ContentScaleSize,
                    $"captura {name} no mide {tree.Root.ContentScaleSize}: {full}");
                // El centro y una esquina pueden ser el mismo cielo en un
                // encuadre alejado. Comprueba variación por todo el framebuffer.
                var colors = new System.Collections.Generic.HashSet<int>();
                for (int y = 12; y < full.Y; y += 17)
                for (int x = 12; x < full.X; x += 17)
                {
                    Color pixel = image.GetPixel(x, y);
                    colors.Add(((int)(pixel.R * 31) << 10) | ((int)(pixel.G * 31) << 5) | (int)(pixel.B * 31));
                }
                NeedMapUi(colors.Count >= 6, $"imagen sin capas visibles: {colors.Count} colores muestreados");
                Directory.CreateDirectory(screenDir!);
                NeedMapUi(image.SavePng(Path.Combine(screenDir!, name + ".png")) == Error.Ok, "no se pudo guardar captura");
                if (name.Contains("-practice-", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.Surface.GetGlobalRect().Grow(4);
                    var panel = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(panel.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de la tarjeta");
                }
                var visibleMark = marks.LastDrawn.FirstOrDefault(mark => mark.Label.HasArea());
                if (visibleMark.Label.HasArea())
                {
                    var union = visibleMark.Label.Merge(visibleMark.Glyph).Grow(12);
                    int left = Math.Clamp((int)Math.Floor(union.Position.X), 0, full.X - 1);
                    int top = Math.Clamp((int)Math.Floor(union.Position.Y), 0, full.Y - 1);
                    int right = Math.Clamp((int)Math.Ceiling(union.End.X), left + 1, full.X);
                    int bottom = Math.Clamp((int)Math.Ceiling(union.End.Y), top + 1, full.Y);
                    var crop = image.GetRegion(new Rect2I(left, top, right - left, bottom - top));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-crop-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte real");
                }
                image.Resize(480, 270, Image.Interpolation.Lanczos);
                NeedMapUi(image.SavePng(Path.Combine(screenDir!, name + "-preview.png")) == Error.Ok, "no se pudo guardar miniatura");
                captureCount++;
            }
        }
        catch (Exception error)
        {
            GD.Print($"TRAJECTORYMARKTST FAIL {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    private static double Contrast(Color a, Color b)
    {
        static double Channel(float value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        static double Luminance(Color color) => 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        double one = Luminance(a), two = Luminance(b);
        return (Math.Max(one, two) + 0.05) / (Math.Min(one, two) + 0.05);
    }
}
