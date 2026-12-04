using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Ors.Core.Text;
using Ors.Core.Settings;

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
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_FINE_DEPARTURE") == "1")
                {
                    if (size.Y == 720)
                        await VerifyLunarMapPreview(prefix, "departure");
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_FINE_TURN") == "1")
                {
                    await VerifyLunarMapPreview(prefix, "fine");
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_SLOW_TURN") == "1")
                {
                    await VerifyLunarMapPreview(prefix, "neutral");
                    await VerifyLunarMapPreview(prefix, "residual");
                    await VerifyLunarMapPreview(prefix, "pointer");
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_ALIGNMENT_STATE") == "1")
                {
                    await VerifyLunarMapPreview(prefix, "alignment");
                    await VerifyLunarMapPreview(prefix, "expiry");
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_FLIGHT_REFERENCE") == "1")
                {
                    await VerifyLunarMapPreview(prefix, "expiry");
                    await VerifyLunarMapPreview(prefix, "switch");
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_MAP_PREVIEW") == "1")
                {
                    await VerifyLunarMapPreview(prefix);
                    continue;
                }
                if (System.Environment.GetEnvironmentVariable("ORS_CI_CONTINUOUS_PROTECTED") == "1")
                {
                    await VerifyLunarNextStep(prefix);
                    if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_PREVIEW") == "1")
                        await VerifyPreviewFixture(prefix);
                    continue;
                }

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
                await VerifyLiftoff(prefix);
                await VerifyManual(prefix, quiet);
                await VerifyParachutes(prefix);
                await VerifyMouseClock(prefix, quiet);
                await VerifyStageControls(prefix, quiet);
                await VerifyEarthApproach(prefix);
                await VerifyMapPatterns(prefix, quiet);
                if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_NEXT_STEP") == "1")
                    await VerifyLunarNextStep(prefix);
                GD.Print($"TRAJECTORYMARKTST RESOLUTION OK width={size.X} height={size.Y} shapes=True contrast=True zoom=True noWarp=True occlusion=True glyphWithoutLabel=True zoomRecovery=True noStale=True");
            }
            GD.Print($"TRAJECTORYMARKTST OK captureCount={captureCount} renderer={DisplayServer.GetName()}");
            SelfTest.Quit(0);

            async Task VerifyLunarNextStep(string prefix)
            {
                var oldLanguage = Localization.Current;
                var restored = scene._sim;
                var browser = scene._mapBrowser;
                var card = browser.PracticeCard;
                bool es = prefix == "720p";
                bool continuous = System.Environment.GetEnvironmentVariable("ORS_CI_CONTINUOUS_PROTECTED") == "1";
                string historyFile = System.IO.Path.Combine(GameFlow.UserDataDir, FlightCheckpointStore.HistoryFileName);
                FlightSimulator? startFlight = null;
                string missing = es ? "Sin cruce" : "No crossing";
                string escape = es ? "PRONÓSTICO · Escape a Tierra" : "FORECAST · Escape to Earth";
                string thrust = es ? "Empuje:" : "Thrust:";
                var panel = browser.ManualControls;
                Vector2? heldAt = null;
                try
                {
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(es ? Language.Spanish : Language.English);
                    if (continuous)
                        await ChooseProtectedStart();
                    else
                    {
                        Install(moon, ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, 0.3).Origin);
                        // Preparación declarada: órbita lunar y motor listo.
                        scene._sim.RigidBody.Angle = 0.3;
                        scene._sim.Vessel.SetEngines(true);
                    }
                    startFlight = scene._sim;
                    await Near(true);
                    scene.UpdatePrediction();
                    await DrawFrames();
                    NeedMapUi(card.IsVisibleInTree() && card.Forecast.Text.Contains(missing, StringComparison.Ordinal)
                        && card.Proposal.Text.Contains(es ? "×1 → ajusta en vuelo → mapa." : "×1 → adjust in flight → map.", StringComparison.Ordinal)
                        && card.Forecast.Text.Contains(es ? "Espera «Escape a Tierra»" : "Wait for “Escape to Earth”", StringComparison.Ordinal),
                        $"Sin siguiente paso visible: {card.Forecast.Text}");
                    NeedMapUi(tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                        $"la explicación queda fuera: {card.GetGlobalRect()} vs {tree.Root.GetVisibleRect()}");
                    await Capture(prefix + "-lunar-next-no-crossing");

                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    NeedMapUi(card.Clock.Text.Contains("×1", StringComparison.Ordinal), "Tiempo real no se reflejó en el reloj visible");
                    await Near(false);
                    NeedMapUi(browser.ManualControls.IsVisibleInTree(), "no aparecieron mandos de giro y empuje");
                    scene.SetProcess(true);
                    await HoldForReading(PracticeManualCommand.More, 100);
                    await Capture(prefix + "-lunar-next-thrust-up");
                    await Near(true);

                    // Sólo la etiqueta visible puede cerrar esta espera: no se
                    // consultan conicas, fuerzas ni transiciones internas.
                    for (int frames = 0; frames < 1680 && !ShowsEscape(); frames += 30)
                        await MapUiFrames(tree, 30);
                    string atStop = card.Forecast.Text.Replace('\n', '|');
                    bool observed = ShowsEscape();
                    await Near(false);
                    await HoldForReading(PracticeManualCommand.Less, 0);
                    await Capture(prefix + "-lunar-next-thrust-zero");
                    await Near(true);
                    await Capture(prefix + "-lunar-next-result");
                    NeedMapUi(observed && ShowsEscape(),
                        $"no se confirmó la salida en el pronóstico antes y después de cortar empuje: {atStop} / {card.Forecast.Text}");
                    if (continuous)
                        NeedMapUi(card.Proposal.Text.Contains(es ? "Escudo y paracaídas unidos" : "Shield and chutes attached",
                            StringComparison.Ordinal), "el mapa no confirmó protección disponible antes de avanzar");
                    GD.Print($"LUNARNEXTTST OK {prefix} mouseOnly=True thrustUp100=True thrustDown0=True uiOnlyAfterFixture=True escapeObserved={observed} visible={atStop}");
                    if (continuous || System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_RETURN_UI") == "1")
                        await FollowVisibleReturn();
                }
                finally
                {
                    if (heldAt is Vector2 held)
                    {
                        MapUiMouse(held, false);
                        Input.FlushBufferedEvents();
                    }
                    scene.SetProcess(false);
                    if (continuous && File.Exists(historyFile))
                        File.Delete(historyFile);
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { restored },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    LunarPracticeGuide.SetEnabled(false);
                    Localization.SetLanguage(oldLanguage);
                    await Near(false);
                }

                async Task HoldForReading(PracticeManualCommand action, int percent)
                {
                    Button button = panel.ButtonFor(action);
                    NeedMapUi(button.IsVisibleInTree() && !button.Disabled
                        && tree.Root.GetVisibleRect().Encloses(panel.GetGlobalRect()),
                        "el control o la lectura de empuje no están al alcance");
                    Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    Input.FlushBufferedEvents();
                    await MapUiFrames(tree, 2);
                    MapUiMouse(point, true);
                    heldAt = point;
                    Input.FlushBufferedEvents();
                    string expected = $"{thrust} {percent}%";
                    for (int frames = 0; frames < 110 && !ReadoutReached(); frames++)
                        await MapUiFrames(tree, 1);
                    NeedMapUi(ReadoutReached(), $"el ratón no llegó a {expected}: {panel.ThrustReadout}");
                    MapUiMouse(point, false);
                    heldAt = null;
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(ReadoutReached(), "soltar cambió el nivel que el panel mostraba");

                    bool ReadoutReached()
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(panel.ThrustReadout,
                            System.Text.RegularExpressions.Regex.Escape(thrust) + @" (\d+)%");
                        return match.Success && int.TryParse(match.Groups[1].Value, out int seen)
                            && (action == PracticeManualCommand.More ? seen >= percent : seen <= percent);
                    }
                }

                async Task ChooseProtectedStart()
                {
                    if (File.Exists(historyFile))
                        File.Delete(historyFile);
                    string good = es ? "Practica lunar - escudo y paracaidas" : "Lunar practice - shield and chutes";
                    string bare = es ? "Practica lunar - sin escudo" : "Lunar practice - no shield";
                    var store = new FlightCheckpointStore(GameFlow.UserDataDir);
                    Seed(good, true);
                    Seed(bare, false);
                    await Near(false);
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    await ClickPause("Puntos de vuelo", "Flight checkpoints");
                    var checkpoints = scene._checkpointPanel ?? throw new InvalidOperationException("sin puntos de vuelo");
                    var menu = checkpoints.FindChildren("CheckpointList", "ItemList", true, false).OfType<ItemList>().Single();
                    int choice = Enumerable.Range(0, menu.ItemCount).Single(index => menu.GetItemText(index) == good);
                    NeedMapUi(menu.IsVisibleInTree() && Enumerable.Range(0, menu.ItemCount).Any(index => menu.GetItemText(index) == bare),
                        "no hay elección visible entre los perfiles lunares");
                    await Capture(prefix + "-lunar-next-continuous-choice");
                    await MapUiClick(tree, menu.GetGlobalRect().Position + menu.GetItemRect(choice).GetCenter());
                    await ClickCheckpoint("CheckpointRequestRestore");
                    await ClickCheckpoint("CheckpointConfirm");
                    string status = checkpoints.FindChildren("CheckpointStatus", "Label", true, false).OfType<Label>().Single().Text;
                    NeedMapUi(status.Contains(es ? "Punto restaurado" : "Checkpoint restored", StringComparison.Ordinal), status);
                    await ClickCheckpoint("CheckpointBack");
                    await ClickPause("Continuar", "Resume");

                    void Seed(string name, bool shield)
                    {
                        var vessel = MakePracticeCapsule(shield);
                        // Componentes existentes del módulo civil del juego,
                        // sólo para preparar un perfil de prueba reproducible.
                        foreach (int x in new[] { -1, 0 })
                        {
                            vessel.AddPart(PartCatalog.Require("engine_kolibri"), x, 9);
                            vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 10);
                        }
                        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 12);
                        var fleet = new VesselFleet(scene._system);
                        var flight = fleet.Add(vessel, moon, ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, 0.3).Origin);
                        flight.RigidBody.Angle = 0.3;
                        flight.Vessel.SetEngines(true);
                        store.Capture(name, fleet, GameFlow.Tutorials,
                            (scene._income ?? throw new InvalidOperationException("sin carrera")).Career.CompletedMissions, flight);
                    }

                    async Task ClickPause(string spanish, string english)
                    {
                        Button button = scene._pause.FindChildren("*", "Button", true, false).OfType<Button>()
                            .Single(button => button.IsVisibleInTree() && (button.Text == spanish || button.Text == english));
                        await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    }

                    async Task ClickCheckpoint(string name)
                    {
                        Button button = checkpoints.FindChildren(name, "Button", true, false).OfType<Button>().Single();
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, $"no disponible: {name}");
                        await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    }
                }

                async Task FollowVisibleReturn()
                {
                    string selected = es ? "Ritmo elegido: ×2500" : "Selected rate: ×2500";
                    string applied = es ? "Ritmo aplicado: ×2500" : "Applied rate: ×2500";
                    // Escalón moderado dado el tiempo mostrado; no sube al
                    // máximo. Termina la espera al cambiar el cuerpo visible.
                    for (int click = 0; click < 13 && !ReadsEarth()
                        && !card.Clock.Text.Contains(selected, StringComparison.Ordinal) && !card.AdvanceTime.Disabled; click++)
                        await MapUiClick(tree, card.AdvanceTime.GetGlobalRect().GetCenter());

                    bool warped = card.Clock.Text.Contains(applied, StringComparison.Ordinal);
                    for (int frames = 0; frames < 1200 && !ReadsEarth(); frames++)
                        await MapUiFrames(tree, 1);

                    string heading = ReadMapHeading().Replace('\n', '|');
                    bool earthSeen = ReadsEarth();
                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    string restored = es ? "Ritmo aplicado: ×1" : "Applied rate: ×1";
                    NeedMapUi(warped && earthSeen && card.Clock.Text.EndsWith(restored, StringComparison.Ordinal),
                        $"No se pudo llegar y volver a tiempo real desde las lecturas: {heading} / {card.Clock.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-lunar-next-earth-map");
                    await Near(false);
                    var approach = browser.EarthApproach;
                    NeedMapUi(approach.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(approach.GetGlobalRect()),
                        "Llegó Tierra, pero no se pudo leer la tarjeta de aproximación.");
                    string area = approach.Heading.Text;
                    string path = approach.Approach.Text.Replace('\n', '|');
                    string shield = approach.Shield.Text;
                    NeedMapUi(!string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(shield),
                        "La tarjeta de aproximación no expuso periapsis o escudo.");
                    await Capture(prefix + "-lunar-next-earth-approach");
                    // Observación interna posterior, nunca criterio de mando.
                    NeedMapUi(scene._sim.CurrentBody.CodeName == "Earth", "La cabecera no coincidió con el cambio efectivo de cuerpo.");
                    GD.Print($"LUNARRETURNUI OK {prefix} mouseOnly=True actualEarth=True timeRestored=True visible={area} / {path} / {shield}");
                    if (continuous)
                    {
                        NeedMapUi(ReferenceEquals(startFlight, scene._sim)
                            && shield.Contains(es ? "Escudo unido" : "Shield attached", StringComparison.Ordinal),
                            "La nave restaurada al inicio no hizo la aproximación protegida continua.");
                        bool outside = path.Contains(es ? "fuera de la atmósfera" : "outside the atmosphere",
                            StringComparison.Ordinal);
                        if (outside)
                            NeedMapUi(approach.Flow.Text.Contains("×1", StringComparison.Ordinal),
                                "no se explica el siguiente paso de esta aproximación");
                        GD.Print($"LUNARCONTINUOUSTST OK {prefix} initialChoice=True sameFlight=True protected=True outsideAtmosphere={outside} visible={path} next={approach.Flow.Text}");
                        if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_PREVIEW") == "1")
                        {
                            await Near(true);
                            var live = scene._sim;
                            await MapUiClick(tree, card.PreviewBegin.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            string late = es ? "después de este paso" : "after this pass";
                            NeedMapUi(card.Forecast.Text.Contains(late, StringComparison.Ordinal)
                                && card.Proposal.Text.Contains(es ? "ACTUAL" : "CURRENT", StringComparison.Ordinal)
                                && card.Proposal.Text.Contains(es ? "PROPUESTA" : "PROPOSED", StringComparison.Ordinal),
                                "no distingue la propuesta posterior: " + card.Forecast.Text);
                            NeedMapUi(tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                                "la comparación no cabe en el mapa de práctica");
                            await Capture(prefix + "-lunar-next-preview-late");
                            NeedMapUi(card.PreviewNearby.IsVisibleInTree() && !card.PreviewLess.IsVisibleInTree(),
                                "la vista tardía no ofreció una elección próxima distinta");
                            await MapUiClick(tree, card.PreviewNearby.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            string neutral = card.Forecast.Text;
                            NeedMapUi(!card.PreviewNearby.IsVisibleInTree() && card.PreviewLess.IsVisibleInTree()
                                && neutral.Contains(es ? "sin cambio visible" : "no visible difference", StringComparison.Ordinal),
                                "no comparó este paso tras elegir la vista próxima: " + neutral);
                            await MapUiClick(tree, card.PreviewLess.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            string hypothetical = card.Forecast.Text;
                            NeedMapUi(hypothetical != neutral
                                && hypothetical.Contains(es ? "Vista previa" : "Preview", StringComparison.Ordinal),
                                "el ajuste no produjo una comparación próxima: " + hypothetical);
                            C22TapFlightKey(KeyMap.KeyFor(KeyAction.Manoeuvre));
                            await DrawFrames();
                            NeedMapUi(scene._hud.MessageText.Contains(es ? "sólo una vista previa" : "preview only", StringComparison.Ordinal)
                                && scene._burnPilot is null && ReferenceEquals(live, scene._sim) && live.Throttle == 0,
                                "la tecla ejecutó una vista previa o no explicó el bloqueo");
                            await Capture(prefix + "-lunar-next-preview-near");
                            GD.Print($"PRACTICENODETST NEAR {prefix} sameFlight=True noBurn=True compared=True keyBlocked=True visible={hypothetical}");
                            if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_HANDOFF") == "1")
                            {
                                string outsideProposal = es ? "PROPUESTA · fuera de la atmósfera" : "PROPOSED · outside the atmosphere";
                                string insideProposal = es ? "PROPUESTA · dentro de la atmósfera" : "PROPOSED · within the atmosphere";
                                string belowProposal = es ? "PROPUESTA · bajo el nivel" : "PROPOSED · below reference";
                                string closer = es ? "más cerca" : "closer";
                                int clicks = 0;
                                // Prueba discreta del control que ve el jugador:
                                // sólo abre lo que muestra el panel, no calcula un nodo.
                                while (clicks < 18 && card.Proposal.Text.Contains(outsideProposal, StringComparison.Ordinal)
                                    && card.Forecast.Text.Contains(closer, StringComparison.Ordinal))
                                {
                                    await MapUiClick(tree, card.PreviewLess.GetGlobalRect().GetCenter());
                                    await DrawFrames();
                                    clicks++;
                                    GD.Print($"PRACTICEHANDOFFTST CLICK {prefix} {clicks} {card.Proposal.Text.Replace('\n', '|')} / {card.Forecast.Text}");
                                }

                                string preview = card.Proposal.Text.Replace('\n', '|');
                                bool found = preview.Contains(insideProposal, StringComparison.Ordinal);
                                bool below = preview.Contains(belowProposal, StringComparison.Ordinal);
                                NeedMapUi(found || below || clicks > 0, "no se probó ninguna transición de la propuesta");
                                await Capture(prefix + "-lunar-next-preview-handoff");
                                await Near(false);
                                bool panelVisible = browser.EarthApproach.IsVisibleInTree();
                                NeedMapUi(panelVisible && ReferenceEquals(live, scene._sim) && live.Throttle == 0
                                    && scene._burnPilot is null, "la vista previa cambió la nave o dejó el mando activo");
                                await Capture(prefix + "-lunar-next-preview-flight");
                                GD.Print($"PRACTICEHANDOFFTST OK {prefix} sameFlight=True noBurn=True clicks={clicks} proposalInBand={found} below={below} proposal={preview} actual={browser.EarthApproach.Approach.Text.Replace('\n', '|')}");
                                await Near(true);
                                if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_FINE_PREVIEW") == "1")
                                {
                                    NeedMapUi(below && card.Forecast.Text.Contains(es ? "pasa por debajo" : "passes below reference", StringComparison.Ordinal),
                                        "la propuesta baja no tiene aviso propio");
                                    await MapUiClick(tree, card.PreviewMore.GetGlobalRect().GetCenter());
                                    await DrawFrames();
                                    NeedMapUi(card.Proposal.Text.Contains(outsideProposal, StringComparison.Ordinal),
                                        "deshacer un clic grueso no devolvió el punto fuera");
                                    await MapUiClick(tree, card.PreviewFine.GetGlobalRect().GetCenter());
                                    await DrawFrames();
                                    NeedMapUi(card.PreviewFine.ButtonPressed && tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                                        "modo fino no seleccionable o tapa el panel");
                                    int fine = 0;
                                    while (fine < 36 && card.Proposal.Text.Contains(outsideProposal, StringComparison.Ordinal)
                                        && card.Forecast.Text.Contains(closer, StringComparison.Ordinal))
                                    {
                                        await MapUiClick(tree, card.PreviewLess.GetGlobalRect().GetCenter());
                                        await DrawFrames();
                                        fine++;
                                    }
                                    string inside = card.Proposal.Text.Replace('\n', '|');
                                    NeedMapUi(inside.Contains(insideProposal, StringComparison.Ordinal)
                                        && scene._burnPilot is null && ReferenceEquals(live, scene._sim) && live.Throttle == 0,
                                        $"no se obtuvo propuesta dentro sin ejecutar: {inside} / {card.Forecast.Text}");
                                    await Capture(prefix + "-lunar-next-preview-fine");
                                    await MapUiClick(tree, card.PreviewFine.GetGlobalRect().GetCenter());
                                    await DrawFrames();
                                    NeedMapUi(!card.PreviewFine.ButtonPressed && card.Proposal.Text.Replace('\n', '|') == inside,
                                        "quitar el modo fino alteró la propuesta");
                                    GD.Print($"PRACTICEFINEPREVIEW OK {prefix} sameFlight=True noBurn=True warningBelow=True fineInBand=True toggleSafe=True clicks={fine} visible={inside}");
                                    if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_BEARING") == "1")
                                        await TryWithBearing();
                                    
                                    async Task TryWithBearing()
                                    {
                                        await Near(false);
                                        var earthPanel = browser.EarthApproach;
                                        var bearing = earthPanel.Bearing;
                                        NeedMapUi(bearing.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(bearing.GetGlobalRect()),
                                            "no se llevó la referencia de la propuesta a vuelo visible");
                                        if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_ALIGNMENT") == "1")
                                        {
                                            await DiagnoseVisibleAlignment();
                                            await Near(true);
                                            return;
                                        }

                                        await Capture(prefix + "-lunar-next-preview-bearing");
                                        string start = earthPanel.Approach.Text.Replace('\n', '|');
                                        bool realPulse = false;
                                        int turns = 0, pulses = 0;
                                        bool aligned = false;
                                        string reason = "turnLimit";
                                        for (; turns < 45 && bearing.IsVisibleInTree(); turns++)
                                        {
                                            var (nose, target) = ReadBearingFromPixels();
                                            bool steady = panel.TurnReadout.Contains(es ? "nave estable" : "steady", StringComparison.Ordinal);
                                            aligned = nose.Dot(target) >= 0.975f;
                                            if (aligned && steady)
                                            {
                                                reason = "aligned";
                                                break;
                                            }

                                            bool residual = panel.TurnReadout.Contains(es ? "giro residual" : "still turning", StringComparison.Ordinal);
                                            bool braking = aligned && residual;
                                            bool right = braking
                                                ? panel.TurnReadout.EndsWith("→", StringComparison.Ordinal)
                                                : nose.Cross(target) < 0;
                                            await PressTurn(right, braking ? 3 : nose.Dot(target) > 0.9f ? 3 : 10);
                                        }
                                        if (!bearing.IsVisibleInTree())
                                            reason = "proposalExpired";

                                        if (reason == "aligned")
                                        {
                                            for (; pulses < 3 && bearing.IsVisibleInTree();)
                                            {
                                                var (nose, target) = ReadBearingFromPixels();
                                                if (nose.Dot(target) < 0.975f)
                                                {
                                                    reason = "alignmentLost";
                                                    break;
                                                }

                                                // Un pulso de prueba mediante los mismos botones.
                                                double beforePulse = live.Vessel.FuelMass; // sólo cotejo posterior
                                                await HoldForReading(PracticeManualCommand.More, 45);
                                                await HoldForReading(PracticeManualCommand.Less, 0);
                                                realPulse |= live.Vessel.FuelMass < beforePulse;
                                                pulses++;
                                                if (earthPanel.Approach.Text.Contains(es ? "Periapsis dentro" : "Periapsis within", StringComparison.Ordinal))
                                                {
                                                    reason = "actualBand";
                                                    break;
                                                }
                                                if (!earthPanel.Flow.Text.Contains(es ? "más cerca" : "closer", StringComparison.Ordinal))
                                                {
                                                    reason = "noCloser";
                                                    break;
                                                }
                                                reason = "closerOutside";
                                            }
                                        }

                                        NeedMapUi((pulses == 0 || realPulse) && ReferenceEquals(live, scene._sim)
                                            && live.Throttle == 0 && scene._burnPilot is null,
                                            "no hubo empuje físico manual, cambió la nave o quedó un piloto activo");
                                        if (reason == "actualBand")
                                        {
                                            double peri = (live.CurrentOrbit?.Periapsis ?? double.NaN) - live.CurrentBody.Radius;
                                            NeedMapUi(peri > 0 && peri < live.CurrentBody.AtmosphereHeight,
                                                "la trayectoria efectiva no coincide con la banda indicada");
                                        }
                                        await Capture(prefix + "-lunar-next-preview-bearing-result");
                                        GD.Print($"PRACTICEBEARINGTST OK {prefix} sameFlight=True mouseOnly=True reference=True aligned={aligned} realPulse={realPulse} turns={turns} pulses={pulses} stop={reason} before={start} after={earthPanel.Approach.Text.Replace('\n', '|')}");
                                        await Near(true);

                                        async Task DiagnoseVisibleAlignment()
                                        {
                                            string active = es ? "Mando de giro activo." : "Turn input held.";
                                            string steady = es ? "nave estable" : "steady";
                                            string residual = es ? "giro residual" : "still turning";
                                            var origin = ReadBearingFromPixels();
                                            float first = Gap(origin);
                                            bool right = origin.Nose.Cross(origin.Target) < 0;
                                            await Capture(prefix + "-alignment-before");
                                            await BeginHeld(right);
                                            await MapUiFrames(tree, 3);
                                            NeedMapUi(panel.TurnReadout == active, "la pulsación no activó el mando de giro");
                                            var sample = ReadBearingFromPixels();
                                            float best = Gap(sample);
                                            int heldFrames = 3;
                                            for (; heldFrames < 147 && best > 11; heldFrames += 3)
                                            {
                                                await MapUiFrames(tree, 3);
                                                sample = ReadBearingFromPixels();
                                                best = Math.Min(best, Gap(sample));
                                            }
                                            float atRelease = Gap(sample);
                                            await ReleaseHeld();
                                            var released = ReadBearingFromPixels();
                                            await Capture(prefix + "-alignment-released");
                                            await MapUiFrames(tree, 12);
                                            var drifted = ReadBearingFromPixels();
                                            float coast = Math.Abs(SignedMove(released.Nose, drifted.Nose));
                                            string coastLabel = panel.TurnReadout;
                                            await Capture(prefix + "-alignment-residual");

                                            bool tryHeldBrake = System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_HELD_BRAKE") == "1";
                                            int holds = 0, brakeFrames = 0;
                                            string duringBrake = string.Empty;
                                            if (tryHeldBrake)
                                            {
                                                for (; holds < 3 && !panel.TurnReadout.Contains(steady, StringComparison.Ordinal); holds++)
                                                {
                                                    string readout = panel.TurnReadout;
                                                    if (!readout.Contains(residual, StringComparison.Ordinal))
                                                        break;
                                                    bool brakeRight = readout.EndsWith("→", StringComparison.Ordinal);
                                                    NeedMapUi(brakeRight || readout.EndsWith("←", StringComparison.Ordinal), "no había botón visible para la frenada");
                                                    await BeginHeld(brakeRight);
                                                    await MapUiFrames(tree, 2);
                                                    string almost = es ? "giro casi quieto" : "turn nearly stopped";
                                                    for (int frames = 0; frames < 110; frames++)
                                                    {
                                                        duringBrake = panel.ActiveMotionReadout;
                                                        if (duringBrake == almost)
                                                            break;
                                                        await MapUiFrames(tree, 1);
                                                        brakeFrames++;
                                                    }
                                                    await ReleaseHeld();
                                                }
                                            }

                                            int taps = 0;
                                            while (!tryHeldBrake && taps < 56 && !panel.TurnReadout.Contains(steady, StringComparison.Ordinal))
                                            {
                                                string label = panel.TurnReadout;
                                                if (!label.Contains(residual, StringComparison.Ordinal))
                                                    break;
                                                bool brakeRight = label.EndsWith("→", StringComparison.Ordinal);
                                                NeedMapUi(brakeRight || label.EndsWith("←", StringComparison.Ordinal), "no había botón visible para el giro residual");
                                                await BeginHeld(brakeRight);
                                                await MapUiFrames(tree, 1);
                                                await ReleaseHeld();
                                                taps++;
                                            }

                                            var end = ReadBearingFromPixels();
                                            float last = Gap(end);
                                            bool settled = panel.TurnReadout.Contains(steady, StringComparison.Ordinal);
                                            NeedMapUi(Math.Abs(SignedMove(origin.Nose, sample.Nose)) > 8
                                                && Math.Abs(SignedMove(origin.Target, end.Target)) < 4
                                                && ReferenceEquals(live, scene._sim) && live.Throttle == 0 && scene._burnPilot is null,
                                                "el movimiento visible no reflejó el mando real o cambió la propuesta/estado");
                                            await Capture(prefix + "-alignment-final");
                                            GD.Print($"ALIGNDIAGTST OK {prefix} sameFlight=True noBurn=True fixedProposal=True start={first:F1} best={best:F1} released={atRelease:F1} coast={coast:F1} final={last:F1} stable={settled} taps={taps} held={heldFrames} residual={coastLabel}");
                                            if (tryHeldBrake)
                                            {
                                                NeedMapUi(holds > 0 && duringBrake.Length > 0, "la UI no mostró el giro durante el mando");
                                                if (settled)
                                                {
                                                    await MapUiFrames(tree, 18);
                                                    NeedMapUi(panel.TurnReadout.Contains(steady, StringComparison.Ordinal)
                                                        && end.Nose.Dot(ReadBearingFromPixels().Nose) >= 0.997f,
                                                        "la flecha no quedó estable al finalizar la frenada");
                                                }
                                                GD.Print($"HELDBRAKETST OK {prefix} sameFlight=True noBurn=True heldStatus=True stable={settled} aligned={last < 11} holds={holds} brakeFrames={brakeFrames} final={last:F1} heldText={duringBrake}");
                                                if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_BRAKE_REACQUIRE") == "1")
                                                {
                                                    // Banco solamente: no usa orientación interna ni aplica empuje.
                                                    // Cada corrección parte de dos flechas dibujadas y termina en reposo.
                                                    int corrections = 0;
                                                    for (; corrections < 6 && settled && last >= 11; corrections++)
                                                    {
                                                        var beforeCorrection = ReadBearingFromPixels();
                                                        float priorGap = Gap(beforeCorrection);
                                                        bool correctRight = beforeCorrection.Nose.Cross(beforeCorrection.Target) < 0;
                                                        await BeginHeld(correctRight);
                                                        int frames = Math.Clamp((int)(10 * Math.Sqrt(priorGap)), 20, 92);
                                                        await MapUiFrames(tree, frames);
                                                        await ReleaseHeld();

                                                        for (int attempts = 0; attempts < 3; attempts++)
                                                        {
                                                            string readout = panel.TurnReadout;
                                                            if (readout.Contains(steady, StringComparison.Ordinal))
                                                                break;
                                                            NeedMapUi(readout.Contains(residual, StringComparison.Ordinal), "el mando suelto no muestra giro residual");
                                                            bool brakeRight = readout.EndsWith("→", StringComparison.Ordinal);
                                                            NeedMapUi(brakeRight || readout.EndsWith("←", StringComparison.Ordinal), "no hay indicación visible de frenada");
                                                            await BeginHeld(brakeRight);
                                                            await MapUiFrames(tree, 2);
                                                            string almost = es ? "giro casi quieto" : "turn nearly stopped";
                                                            for (int tick = 0; tick < 110 && panel.ActiveMotionReadout != almost; tick++)
                                                                await MapUiFrames(tree, 1);
                                                            await ReleaseHeld();
                                                        }

                                                        await MapUiFrames(tree, 18);
                                                        var afterCorrection = ReadBearingFromPixels();
                                                        last = Gap(afterCorrection);
                                                        settled = panel.TurnReadout.Contains(steady, StringComparison.Ordinal);
                                                        NeedMapUi(Math.Abs(SignedMove(origin.Target, afterCorrection.Target)) < 4
                                                            && ReferenceEquals(live, scene._sim) && live.Throttle == 0 && scene._burnPilot is null,
                                                            "la propuesta cambió o el banco alteró el vuelo");
                                                        GD.Print($"REACQUIRETST {prefix} correction={corrections + 1} stable={settled} before={priorGap:F1} after={last:F1}");
                                                    }

                                                    var stopped = ReadBearingFromPixels();
                                                    await MapUiFrames(tree, 18);
                                                    var confirmed = ReadBearingFromPixels();
                                                    bool stableAlignment = settled && last < 11 && Gap(confirmed) < 11
                                                        && panel.TurnReadout.Contains(steady, StringComparison.Ordinal)
                                                        && stopped.Nose.Dot(confirmed.Nose) >= 0.997f
                                                        && Math.Abs(SignedMove(origin.Target, confirmed.Target)) < 4
                                                        && ReferenceEquals(live, scene._sim) && live.Throttle == 0 && scene._burnPilot is null;
                                                    await Capture(prefix + "-alignment-reacquire");
                                                    GD.Print($"REACQUIRETST RESULT {prefix} alignedAndStable={stableAlignment} sameFlight=True noBurn=True corrections={corrections} final={Gap(confirmed):F1}");
                                                    if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_REENTRY_PROBE") == "1")
                                                    {
                                                        string probeInsideAtmosphere = es ? "Periapsis dentro de la atmósfera." : "Periapsis within the atmosphere.";
                                                        string probeInsideHeading = es ? "TIERRA · EN ATMÓSFERA" : "EARTH · IN ATMOSPHERE";
                                                        string probeCloser = es ? "más cerca de la banda" : "closer to the band";
                                                        string probeStop = "alignment";
                                                        bool probeWitnessedAir = false;
                                                        int probePulses = 0;
                                                        double probeFuelAtStart = live.Vessel.FuelMass; // cotejo, no manda nada
                                                        string probeInitialPath = earthPanel.Approach.Text.Replace('\n', '|');
                                                        string gapLabel = es ? "Brecha cerrada: " : "Gap closed: ";
                                                        string notApplied = es ? "propuesta no aplicada" : "preview not applied";
                                                        bool useCue = System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_PROGRESS_CUE") == "1";
                                                        int bestVisible = 0;
                                                        if (useCue)
                                                        {
                                                            await MapUiFrames(tree, 3);
                                                            RequireCueLayout("initial");
                                                            NeedMapUi(CuePercent() == 0 && earthPanel.PreviewProgress.Text.Contains(notApplied, StringComparison.Ordinal),
                                                                "la comparación inicial no muestra 0% y propuesta no aplicada: " + earthPanel.PreviewProgress.Text);
                                                        }
                                                        if (stableAlignment)
                                                        {
                                                            for (; probePulses < 3;)
                                                            {
                                                                if (!bearing.IsVisibleInTree() || Gap(ReadBearingFromPixels()) >= 11
                                                                    || !panel.TurnReadout.Contains(steady, StringComparison.Ordinal))
                                                                {
                                                                    probeStop = "visible-alignment-lost";
                                                                    break;
                                                                }

                                                                await HoldForReading(PracticeManualCommand.More, 30);
                                                                await HoldForReading(PracticeManualCommand.Less, 0);
                                                                probePulses++;
                                                                string probeObserved = earthPanel.Approach.Text.Replace('\n', '|');
                                                                GD.Print($"REENTRYPROBETST STEP {prefix} pulse={probePulses} path={probeObserved} feedback={earthPanel.Flow.Text}");
                                                                if (useCue)
                                                                {
                                                                    int visible = CuePercent();
                                                                    if (visible >= 0)
                                                                    {
                                                                        RequireCueLayout("adjusted");
                                                                        if (visible <= bestVisible)
                                                                        {
                                                                            probeStop = "cue-no-visible-progress";
                                                                            break;
                                                                        }
                                                                        bestVisible = visible;
                                                                    }
                                                                }
                                                                if (earthPanel.Approach.Text.Contains(probeInsideAtmosphere, StringComparison.Ordinal)
                                                                    || earthPanel.Heading.Text == probeInsideHeading)
                                                                {
                                                                    probeStop = "in-band-no-entry-in-window";
                                                                    for (int probeFrames = 0; probeFrames < 600 && earthPanel.Heading.Text != probeInsideHeading; probeFrames += 15)
                                                                        await MapUiFrames(tree, 15);
                                                                    probeWitnessedAir = earthPanel.Heading.Text == probeInsideHeading;
                                                                    if (probeWitnessedAir)
                                                                        probeStop = "visible-entry";
                                                                    break;
                                                                }
                                                                if (!earthPanel.Flow.Text.Contains(probeCloser, StringComparison.Ordinal))
                                                                {
                                                                    probeStop = "visible-adjustment-not-closer";
                                                                    break;
                                                                }
                                                                probeStop = "closer-but-outside";
                                                            }
                                                        }
                                                        bool probePhysicalPulse = live.Vessel.FuelMass < probeFuelAtStart;
                                                        NeedMapUi((probePulses == 0 || probePhysicalPulse) && ReferenceEquals(live, scene._sim)
                                                            && live.Throttle == 0 && scene._burnPilot is null && scene._transferPilot is null,
                                                            "la prueba no aplicó un pulso real, reubicó la nave o dejó un piloto");
                                                        if (probeWitnessedAir)
                                                            NeedMapUi(live.CurrentBody.CodeName == "Earth" && live.AirDensity > 0,
                                                                "la atmósfera indicada no coincide con la simulación del juego");
                                                        await Capture(prefix + (useCue ? "-alignment-progress-cue" : "-reentry-probe"));
                                                        GD.Print($"REENTRYPROBETST RESULT {prefix} sameFlight=True physicalPulse={probePhysicalPulse} visibleEntry={probeWitnessedAir} pulses={probePulses} stop={probeStop} initial={probeInitialPath} final={earthPanel.Approach.Text.Replace('\n', '|')} / {earthPanel.Flow.Text}");
                                                        if (useCue)
                                                        {
                                                            NeedMapUi(bestVisible >= 1 && probePhysicalPulse,
                                                                "la comparación no mostró un avance verificable mediante el mando visible");
                                                            GD.Print($"PROGRESSCUETST RESULT {prefix} sameFlight=True progress=True percent={bestVisible} visibleEntry={probeWitnessedAir} cue={earthPanel.PreviewProgress.Text}");
                                                        }

                                                        void RequireCueLayout(string stage)
                                                        {
                                                            Rect2 viewport = tree.Root.GetVisibleRect();
                                                            Rect2 card = earthPanel.GetGlobalRect();
                                                            Label label = earthPanel.PreviewProgress;
                                                            Rect2 labelRect = label.GetGlobalRect();
                                                            bool visible = label.IsVisibleInTree();
                                                            bool cardFits = viewport.Encloses(card);
                                                            bool labelFits = viewport.Encloses(labelRect) && card.Encloses(labelRect);
                                                            GD.Print($"PROGRESSCUETST LAYOUT {prefix} {stage} visible={visible} cardFits={cardFits} labelFits={labelFits} viewport={viewport} card={card} label={labelRect}");
                                                            NeedMapUi(visible, "la línea de comparación no está visible");
                                                            NeedMapUi(cardFits, "la tarjeta de aproximación queda fuera del cuadro");
                                                            NeedMapUi(labelFits, "la línea de comparación queda fuera de su tarjeta o del cuadro");
                                                        }

                                                        int CuePercent()
                                                        {
                                                            string seen = earthPanel.PreviewProgress.Text;
                                                            if (!earthPanel.PreviewProgress.IsVisibleInTree() || !seen.StartsWith(gapLabel, StringComparison.Ordinal))
                                                                return -1;
                                                            int mark = seen.IndexOf('%', gapLabel.Length);
                                                            return mark > gapLabel.Length
                                                                && int.TryParse(seen.Substring(gapLabel.Length, mark - gapLabel.Length), out int n) ? n : -1;
                                                        }
                                                    }
                                                }
                                            }

                                            async Task BeginHeld(bool pressRight)
                                            {
                                                Button pressed = panel.ButtonFor(pressRight ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                                                Vector2 at = tree.Root.GetFinalTransform() * pressed.GetGlobalRect().GetCenter();
                                                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                                                Input.FlushBufferedEvents();
                                                await MapUiFrames(tree, 1);
                                                MapUiMouse(at, true);
                                                heldAt = at;
                                                Input.FlushBufferedEvents();
                                            }

                                            async Task ReleaseHeld()
                                            {
                                                if (heldAt is Vector2 at)
                                                {
                                                    MapUiMouse(at, false);
                                                    heldAt = null;
                                                    Input.FlushBufferedEvents();
                                                }
                                                await MapUiFrames(tree, 2);
                                            }

                                            static float SignedMove(Vector2 from, Vector2 to) => Mathf.RadToDeg(from.AngleTo(to));
                                            static float Gap((Vector2 Nose, Vector2 Target) pair) => Math.Abs(SignedMove(pair.Nose, pair.Target));
                                        }

                                        async Task PressTurn(bool right, int frames)
                                        {
                                            Button button = panel.ButtonFor(right ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                                            Vector2 at = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                                            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                                            Input.FlushBufferedEvents();
                                            await MapUiFrames(tree, 1);
                                            MapUiMouse(at, true);
                                            heldAt = at;
                                            Input.FlushBufferedEvents();
                                            await MapUiFrames(tree, frames);
                                            MapUiMouse(at, false);
                                            heldAt = null;
                                            Input.FlushBufferedEvents();
                                            await MapUiFrames(tree, 3);
                                        }

                                        (Vector2 Nose, Vector2 Target) ReadBearingFromPixels()
                                        {
                                            Image image = tree.Root.GetTexture().GetImage();
                                            Rect2 rect = bearing.GetGlobalRect();
                                            return (Direction(0.25f, 239, 246, 219), Direction(0.75f, 174, 221, 239));

                                            Vector2 Direction(float column, int r, int g, int b)
                                            {
                                                Vector2 center = rect.Position + new Vector2(rect.Size.X * column, rect.Size.Y / 2);
                                                Vector2 total = Vector2.Zero;
                                                int count = 0;
                                                for (int y = (int)center.Y - 19; y <= (int)center.Y + 19; y++)
                                                for (int x = (int)center.X - 19; x <= (int)center.X + 19; x++)
                                                {
                                                    Color pixel = image.GetPixel(x, y);
                                                    if (Math.Abs(pixel.R * 255 - r) <= 2 && Math.Abs(pixel.G * 255 - g) <= 2
                                                        && Math.Abs(pixel.B * 255 - b) <= 2)
                                                    {
                                                        count++;
                                                        total += new Vector2(x, y) - center;
                                                    }
                                                }

                                                NeedMapUi(count >= 8 && total.LengthSquared() > 25,
                                                    "no se distinguen los dos trazos de orientación en pantalla");
                                                return total.Normalized();
                                            }
                                        }
                                    }
                                }
                            }
                            await MapUiClick(tree, card.PreviewClear.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            NeedMapUi(card.PreviewBegin.IsVisibleInTree() && renderer.Node is null,
                                "Borrar no devolvió el mapa sin propuesta");
                            await Capture(prefix + "-lunar-next-preview-clear");
                            GD.Print($"PRACTICENODETST LATE {prefix} sameFlight=True noBurn=True late=True clear=True");
                        }
                        if (System.Environment.GetEnvironmentVariable("ORS_CI_APPROACH_ADJUSTMENT") == "1")
                        {
                            NeedMapUi(outside, "el banco no recibió una aproximación fuera de banda para comparar");
                            await HoldForReading(PracticeManualCommand.More, 100);
                            string during = approach.Flow.Text;
                            NeedMapUi(during.Contains(es ? "Ajuste en curso" : "Adjustment in progress", StringComparison.Ordinal), during);
                            await HoldForReading(PracticeManualCommand.Less, 0);
                            string result = approach.Flow.Text;
                            string after = approach.Approach.Text.Replace('\n', '|');
                            NeedMapUi(ReferenceEquals(startFlight, scene._sim)
                                && (result.Contains(es ? "más cerca" : "closer", StringComparison.Ordinal)
                                    || result.Contains(es ? "más lejos" : "farther", StringComparison.Ordinal))
                                && after != path, $"sin cambio visible del ajuste: {path} → {after} / {result}");
                            await Capture(prefix + "-lunar-next-adjustment");
                            await Near(true);
                            await Near(false);
                            NeedMapUi(approach.Flow.Text == result, "cerrar/reabrir el mapa perdió la última comparación");
                            GD.Print($"LUNARADJUSTTST OK {prefix} mouseOnly=True sameFlight=True before={path} after={after} feedback={result}");
                            if (System.Environment.GetEnvironmentVariable("ORS_CI_MANUAL_TRIM_BAND") == "1")
                            {
                                // Guion de ensayo a mano: pulsa en la orientación
                                // actual con tres intensidades prefijadas según la
                                // banda que muestra la tarjeta, y para si se aleja.
                                // Nunca lee el estado para elegir un giro, fuerza o rumbo.
                                string closer = es ? "más cerca" : "closer";
                                string inside = es ? "dentro de la atmósfera" : "within the atmosphere";
                                int pulses = 0;
                                bool inBand = false;
                                string stop = "limit";
                                for (; pulses < 18; pulses++)
                                {
                                    var numbers = VisibleBand(approach.Approach.Text);
                                    if (numbers is not { } pair)
                                    {
                                        stop = "unavailable";
                                        break;
                                    }
                                    if (pair.Peri > 0 && pair.Peri < pair.Band)
                                    {
                                        inBand = approach.Approach.Text.Contains(inside, StringComparison.Ordinal);
                                        stop = inBand ? "inside" : "noLabel";
                                        break;
                                    }
                                    if (pair.Peri <= 0 || !approach.Flow.Text.Contains(closer, StringComparison.Ordinal))
                                    {
                                        stop = "belowOrNotCloser";
                                        break;
                                    }
                                    int press = pair.Peri > 10 * pair.Band ? 100 : pair.Peri > 3 * pair.Band ? 40 : 15;
                                    await HoldForReading(PracticeManualCommand.More, press);
                                    await HoldForReading(PracticeManualCommand.Less, 0);
                                    GD.Print($"LUNARBANDTST STEP {prefix} {pulses + 1} {approach.Approach.Text.Replace('\n', '|')} / {approach.Flow.Text}");
                                }

                                NeedMapUi(ReferenceEquals(startFlight, scene._sim), "cambió la nave durante el ajuste");
                                await Capture(prefix + "-lunar-next-band");
                                string stage = approach.Approach.Text.Replace('\n', '|');
                                GD.Print($"LUNARBANDTST OK {prefix} mouseOnly=True sameFlight=True inBand={inBand} pulses={pulses} stop={stop} visible={stage}");
                                if (System.Environment.GetEnvironmentVariable("ORS_CI_POINT_HEADING") == "1")
                                    await VerifyPointHeading();

                                (double Peri, double Band)? VisibleBand(string text)
                                {
                                    var match = System.Text.RegularExpressions.Regex.Match(text,
                                        @"Periapsis (-?\d+(?:[.,]\d+)?) km / atm\. (\d+(?:[.,]\d+)?) km");
                                    var culture = System.Globalization.CultureInfo.InvariantCulture;
                                    return match.Success
                                        && double.TryParse(match.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, culture, out double peri)
                                        && double.TryParse(match.Groups[2].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, culture, out double band)
                                        && band > 0 ? (peri, band) : null;
                                }
                            }                            
                            async Task VerifyPointHeading()
                            {
                                NeedMapUi(!renderer.MapMode && browser.ManualControls.IsVisibleInTree()
                                    && panel.ThrustReadout.Contains($"{thrust} 0%", StringComparison.Ordinal),
                                    "el banco no está en vuelo manual sin empuje");
                                Vector2 before = ReadArrow();
                                await Capture(prefix + "-heading-before");
                                Button turn = panel.ButtonFor(PracticeManualCommand.Left);
                                Vector2 cursor = tree.Root.GetFinalTransform() * turn.GetGlobalRect().GetCenter();
                                Input.ParseInputEvent(new InputEventMouseMotion { Position = cursor, GlobalPosition = cursor });
                                Input.FlushBufferedEvents();
                                await MapUiFrames(tree, 2);
                                MapUiMouse(cursor, true);
                                heldAt = cursor;
                                Input.FlushBufferedEvents();
                                // Mantiene el botón de giro un tramo fijo. La
                                // flecha se observa en el framebuffer, no en sus
                                // datos de simulación, y nunca guía otra acción.
                                await MapUiFrames(tree, 30);
                                Vector2 during = ReadArrow();
                                MapUiMouse(cursor, false);
                                heldAt = null;
                                Input.FlushBufferedEvents();
                                NeedMapUi(during.Dot(before) < 0.98f && panel.ThrustReadout.Contains($"{thrust} 0%", StringComparison.Ordinal),
                                    $"el giro no movió la flecha visible o cambió el empuje: {before} → {during}");
                                await Capture(prefix + "-heading-turn");
                                double previousZoom = renderer.Zoom;
                                C22TapFlightKey(Key.Minus);
                                await DrawFrames();
                                Vector2 zoomed = ReadArrow();
                                NeedMapUi(renderer.Zoom < previousZoom && zoomed.LengthSquared() > 0.9f
                                    && ReferenceEquals(startFlight, scene._sim), "el zoom perdió la orientación o cambió la nave");
                                await Capture(prefix + "-heading-zoom");
                                GD.Print($"POINTHEADINGTST OK {prefix} mouseTurn=True sameFlight=True zoom=True pixelDirection=True thrustZero=True");
                                if (System.Environment.GetEnvironmentVariable("ORS_CI_HEADING_TRIAL") == "1")
                                    await TryWithArrow();
                                if (System.Environment.GetEnvironmentVariable("ORS_CI_TURN_READOUT") == "1")
                                    await VerifyTurnReadout();

                                async Task TryWithArrow()
                                {
                                    var approach = browser.EarthApproach;
                                    string closer = es ? "más cerca" : "closer";
                                    string farther = es ? "más lejos" : "farther";
                                    string inside = es ? "dentro de la atmósfera" : "within the atmosphere";
                                    bool stable = false;
                                    bool reached = false;
                                    int trials = 0;
                                    string reason = "trialLimit";
                                    string start = approach.Approach.Text.Replace('\n', '|');
                                    await Capture(prefix + "-heading-trial-before");
                                    for (int attempt = 0; attempt < 4; attempt++)
                                    {
                                        // Cada prueba usa un gesto distinto, no
                                        // un rumbo calculado. Los datos sólo se
                                        // leen del dibujo y los rótulos.
                                        var action = attempt % 2 == 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left;
                                        Button button = panel.ButtonFor(action);
                                        Vector2 where = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                                        Input.ParseInputEvent(new InputEventMouseMotion { Position = where, GlobalPosition = where });
                                        Input.FlushBufferedEvents();
                                        await MapUiFrames(tree, 2);
                                        MapUiMouse(where, true);
                                        heldAt = where;
                                        Input.FlushBufferedEvents();
                                        await MapUiFrames(tree, attempt < 2 ? 18 : 32);
                                        MapUiMouse(where, false);
                                        heldAt = null;
                                        Input.FlushBufferedEvents();
                                        await MapUiFrames(tree, 2);
                                        Vector2 released = ReadArrow();
                                        await MapUiFrames(tree, 18);
                                        Vector2 later = ReadArrow();
                                        float alignment = released.Dot(later);
                                        GD.Print($"HEADINGTRIALTST TURN {prefix} attempt={attempt + 1} sameArrow={alignment:F4}");
                                        if (alignment < 0.997f)
                                        {
                                            reason = "arrowKeepsTurning";
                                            continue;
                                        }

                                        stable = true;
                                        if (!approach.IsVisibleInTree())
                                        {
                                            reason = "approachUnavailable";
                                            break;
                                        }

                                        // Un pulso de prueba, sin cambiar el
                                        // vuelo fuera de sus botones. Sólo se
                                        // continúa si la lectura del juego da
                                        // información nueva y útil.
                                        await HoldForReading(PracticeManualCommand.More, 45);
                                        await HoldForReading(PracticeManualCommand.Less, 0);
                                        trials++;
                                        string current = approach.Approach.Text.Replace('\n', '|');
                                        string change = approach.Flow.Text;
                                        GD.Print($"HEADINGTRIALTST PULSE {prefix} trial={trials} visible={current} / {change}");
                                        reached = current.Contains(inside, StringComparison.Ordinal);
                                        if (reached)
                                        {
                                            reason = "band";
                                            break;
                                        }
                                        if (change.Contains(closer, StringComparison.Ordinal))
                                        {
                                            reason = "closerNotInBand";
                                            break;
                                        }
                                        reason = change.Contains(farther, StringComparison.Ordinal)
                                            ? "fartherAfterTrial" : "noVisibleChange";
                                    }

                                    NeedMapUi(ReferenceEquals(startFlight, scene._sim)
                                        && panel.ThrustReadout.Contains($"{thrust} 0%", StringComparison.Ordinal),
                                        "la prueba no mantuvo la nave o dejó empuje tras salir");
                                    string end = approach.Approach.Text.Replace('\n', '|');
                                    await Capture(prefix + "-heading-trial-after");
                                    GD.Print($"HEADINGTRIALTST OK {prefix} mouseOnly=True sameFlight=True stable={stable} trials={trials} inBand={reached} stop={reason} before={start} after={end}");
                                }

                                async Task VerifyTurnReadout()
                                {
                                    var indicator = browser.EarthApproach;
                                    string active = es ? "Mando de giro activo." : "Turn input held.";
                                    string residual = es ? "giro residual" : "still turning";
                                    string steady = es ? "Mando suelto · nave estable." : "Input released · steady.";
                                    string initial = indicator.Approach.Text.Replace('\n', '|');
                                    await Press(PracticeManualCommand.Left, 24);
                                    NeedMapUi(panel.TurnReadout == active, $"no mostró el mando activo: {panel.TurnReadout}");
                                    await Capture(prefix + "-heading-readout-active");
                                    await Release();
                                    if (!panel.TurnReadout.Contains(residual, StringComparison.Ordinal))
                                    {
                                        await Press(PracticeManualCommand.Left, 24);
                                        await Release();
                                    }
                                    NeedMapUi(panel.TurnReadout.Contains(residual, StringComparison.Ordinal),
                                        $"soltar no se distinguió de estabilizar: {panel.TurnReadout}");
                                    await Capture(prefix + "-heading-readout-released");

                                    int taps = 0;
                                    for (; taps < 56 && panel.TurnReadout != steady; taps++)
                                    {
                                        // Cada gesto aplica sólo un toque al
                                        // botón que indica el rótulo visible.
                                        // No se lee velocidad, ángulo ni ejes.
                                        if (!panel.TurnReadout.Contains(residual, StringComparison.Ordinal))
                                            break;
                                        bool right = panel.TurnReadout.EndsWith("→", StringComparison.Ordinal);
                                        NeedMapUi(right || panel.TurnReadout.EndsWith("←", StringComparison.Ordinal),
                                            "el giro residual no tiene una indicación de botón");
                                        await Press(right ? PracticeManualCommand.Right : PracticeManualCommand.Left, 1);
                                        await Release();
                                    }

                                    bool settled = panel.TurnReadout == steady;
                                    bool acted = false;
                                    if (settled)
                                    {
                                        Vector2 before = ReadArrow();
                                        await MapUiFrames(tree, 18);
                                        NeedMapUi(panel.TurnReadout == steady && before.Dot(ReadArrow()) >= 0.997f,
                                            "la etiqueta estable contradice la flecha");
                                        // Un pulso de prueba sin tocar el rumbo.
                                        await HoldForReading(PracticeManualCommand.More, 45);
                                        await HoldForReading(PracticeManualCommand.Less, 0);
                                        acted = indicator.Flow.Text.Contains(es ? "Ajuste:" : "Adjustment:", StringComparison.Ordinal);
                                        NeedMapUi(acted, "no hubo comparación visible al actuar desde estado estable");
                                    }

                                    NeedMapUi(ReferenceEquals(startFlight, scene._sim)
                                        && panel.ThrustReadout.Contains($"{thrust} 0%", StringComparison.Ordinal),
                                        "cambió la nave o quedó empuje tras la prueba");
                                    await Capture(prefix + "-heading-readout-result");
                                    GD.Print($"TURNREADOUTTST OK {prefix} active=True releasedResidual=True stable={settled} sameFlight=True acted={acted} taps={taps} before={initial} after={indicator.Approach.Text.Replace('\n', '|')} feedback={indicator.Flow.Text}");

                                    async Task Press(PracticeManualCommand direction, int frames)
                                    {
                                        Button button = panel.ButtonFor(direction);
                                        Vector2 at = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                                        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                                        Input.FlushBufferedEvents();
                                        await MapUiFrames(tree, 1);
                                        MapUiMouse(at, true);
                                        heldAt = at;
                                        Input.FlushBufferedEvents();
                                        await MapUiFrames(tree, frames);
                                    }

                                    async Task Release()
                                    {
                                        if (heldAt is Vector2 at)
                                        {
                                            MapUiMouse(at, false);
                                            heldAt = null;
                                            Input.FlushBufferedEvents();
                                        }
                                        await MapUiFrames(tree, 3);
                                    }
                                }

                                Vector2 ReadArrow()
                                {
                                    var frame = tree.Root.GetTexture().GetImage();
                                    NeedMapUi(frame is not null && !frame.IsEmpty() && renderer.PartMarks.Count == 0
                                        && renderer.VesselDots.Count > 0, "la nave no se estaba dibujando como punto");
                                    var center = tree.Root.GetVisibleRect().GetCenter();
                                    int radius = prefix == "720p" ? 27 : 40;
                                    int colored = 0, dark = 0;
                                    Vector2 total = Vector2.Zero;
                                    for (int y = (int)center.Y - radius; y <= (int)center.Y + radius; y++)
                                    for (int x = (int)center.X - radius; x <= (int)center.X + radius; x++)
                                    {
                                        Vector2 offset = new Vector2(x, y) - center;
                                        if (offset.LengthSquared() < 36 || offset.LengthSquared() > radius * radius)
                                            continue;
                                        Color pixel = frame!.GetPixel(x, y);
                                        if (Near(pixel, 239, 246, 219))
                                        {
                                            total += offset;
                                            colored++;
                                        }
                                        if (Near(pixel, 11, 24, 33))
                                            dark++;
                                    }
                                    NeedMapUi(colored >= 6 && dark >= 4 && total.LengthSquared() > 40,
                                        $"no se distingue flecha clara y su contorno: {colored}/{dark}");
                                    return total.Normalized();
                                }

                                static bool Near(Color c, int r, int g, int b) =>
                                    Math.Abs(c.R * 255 - r) <= 2 && Math.Abs(c.G * 255 - g) <= 2 && Math.Abs(c.B * 255 - b) <= 2;
                            }
                        }
                    }

                    string ReadMapHeading()
                    {
                        string start = es ? "Cuerpo actual:" : "Current body:";
                        return browser.Surface.FindChildren("*", "Label", true, false).OfType<Label>()
                            .Where(label => label.IsVisibleInTree())
                            .Select(label => label.Text)
                            .FirstOrDefault(text => text.Contains(start, StringComparison.Ordinal))
                            ?? string.Empty;
                    }

                    bool ReadsEarth()
                    {
                        string body = ReadMapHeading();
                        return body.Contains("Tierra", StringComparison.Ordinal)
                            || body.Contains("Earth", StringComparison.Ordinal);
                    }
                }

                bool ShowsEscape() => card.Forecast.Text.StartsWith(escape, StringComparison.Ordinal);
            }

            async Task VerifyPreviewFixture(string prefix)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var card = browser.PracticeCard;
                var original = scene._sim;
                bool es = prefix == "720p";
                try
                {
                    // Encuadre distinto: órbita terrestre de ensayo antes del
                    // apoapsis. No continúa el vuelo lunar de la otra prueba.
                    var orbit = ConicOrbit.Circular(earth.Radius + 110_000, earth.Mass, 0, 0.3).Origin;
                    Install(earth, orbit.WithVelocity(orbit.Velocity + orbit.Position.Normalized * 20));
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(es ? Language.Spanish : Language.English);
                    await Near(true);
                    renderer.TraceMapStrokes = true;
                    scene.UpdatePrediction();
                    await DrawFrames();
                    var body = scene._sim;
                    var position = body.RigidBody.Position;
                    var velocity = body.RigidBody.Velocity;
                    double clock = body.Time;
                    await MapUiClick(tree, card.PreviewBegin.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    string baseline = card.Forecast.Text;
                    NeedMapUi(baseline.Contains(es ? "sin cambio visible" : "no visible difference", StringComparison.Ordinal),
                        "el nodo neutro no dejó una comparación anterior al paso: " + baseline);
                    await Capture(prefix + "-lunar-next-preview-before");
                    await MapUiClick(tree, card.PreviewLess.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    string candidate = card.Forecast.Text;
                    NeedMapUi(candidate != baseline && candidate.Contains(es ? "más cerca" : "closer", StringComparison.Ordinal)
                        && renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal)
                        && renderer.LastMapStrokes.Contains(MapStrokeKind.Orbit),
                        $"no distinguió trazo o mejora de la propuesta sin ejecutar: {candidate} / {string.Join(",", renderer.LastMapStrokes)}");
                    NeedMapUi(body.RigidBody.Position == position && body.RigidBody.Velocity == velocity
                        && body.Time == clock && body.Throttle == 0 && scene._burnPilot is null,
                        "la previsualización ejecutó o alteró la nave de prueba");
                    await Capture(prefix + "-lunar-next-preview-proposed");
                    await MapUiClick(tree, card.PreviewClear.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    NeedMapUi(renderer.Node is null && !renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal),
                        "el trazo persistió después de borrar");
                    GD.Print($"PRACTICENODETST DEMO {prefix} current=True proposed=True noBurn=True clear=True visible={candidate}");
                }
                finally
                {
                    renderer.TraceMapStrokes = false;
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { original },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                    await Near(false);
                }
            }

            async Task VerifyMapPatterns(string prefix, OrbitalState quiet)
            {
                var oldLanguage = Localization.Current;
                var restored = scene._sim;
                var browser = scene._mapBrowser;
                try
                {
                    renderer.TraceMapStrokes = true;
                    Localization.SetLanguage(prefix == "720p" ? Language.Spanish : Language.English);
                    var clip = new Rect2(0, 0, 60, 30);
                    var split = MapRouteStroke.Pairs(new[] { new Vector2(0, 12), new Vector2(8, 12), new Vector2(41, 12) },
                        clip, MapStrokeKind.Forecast);
                    NeedMapUi(split.Length == 8 && split[1].X == 8 && split[2].X == 8 && split[3].X == 11
                        && split[4].X == 18 && split[5].X == 29,
                        "la fase de los trazos volvió a empezar al pasar un vértice");
                    var bounded = MapRouteStroke.Pairs(new[] { new Vector2(-1_000_000, 12), new Vector2(1_000_000, 12) },
                        clip, MapStrokeKind.Proposal);
                    NeedMapUi(bounded.Length is > 0 and < 20 && bounded.All(point => point.X is >= 0 and <= 60),
                        "el recorte dejó crecer la geometría con el zoom");

                    Install(earth, quiet);
                    renderer.Zoom = 1.0; // encuadre fijo antes de medir zoom por entrada real
                    await Near(true);
                    scene.UpdatePrediction();
                    await DrawFrames();
                    NeedMapUi(renderer.LastMapStrokes.SetEquals(new[] { MapStrokeKind.Orbit }),
                        "una órbita tranquila dibujó una propuesta o pronóstico inexistente");
                    await MapUiClick(tree, browser.BodyButton(moon).GetGlobalRect().GetCenter());
                    await MapUiClick(tree, browser.SetButton.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    NeedMapUi(scene._target == moon && renderer.Transfer is not null
                        && renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal)
                        && !renderer.LastMapStrokes.Contains(MapStrokeKind.Forecast),
                        "el plan real se confundió con pronóstico o no se dibujó");
                    await Capture(prefix + "-patterns-proposal");
                    await MapUiClick(tree, browser.ClearButton.GetGlobalRect().GetCenter());
                    await DrawFrames();
                    NeedMapUi(!renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal), "suprimir destino conservó la propuesta");

                    await ShowFixture(MapTrajectoryMarks.Kind.Encounter, requireFar: true);
                    NeedMapUi(renderer.LastMapStrokes.Contains(MapStrokeKind.Forecast)
                        && !renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal),
                        "el pronóstico real añadió una propuesta o no se dibujó");
                    double zoom = renderer.Zoom;
                    C22TapFlightKey(Key.Minus);
                    C22TapFlightKey(Key.Minus);
                    await DrawFrames();
                    NeedMapUi(renderer.Zoom < zoom * 0.65 && renderer.LastMapStrokes.Contains(MapStrokeKind.Forecast)
                        && !renderer.LastMapStrokes.Contains(MapStrokeKind.Proposal),
                        "cambiar zoom ocultó la traza visible o inventó plan");
                    await Capture(prefix + "-patterns-forecast");
                    await Near(false);
                    NeedMapUi(!browser.RouteLegend.IsVisibleInTree() && renderer.LastMapStrokes.Count == 0,
                        "la clave o las trazas persistieron fuera del mapa");
                    GD.Print($"MAPSTROKETST OK {prefix} continuity=True clip=True noInventedPlan=True actualProposal=True zoom=True");
                }
                finally
                {
                    renderer.TraceMapStrokes = false;
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { restored },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    Localization.SetLanguage(oldLanguage);
                }
            }

            async Task VerifyEarthApproach(string prefix)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var panel = browser.EarthApproach;
                var previous = scene._sim;
                bool english = prefix == "1080p";
                var witness = new MapUiPointerWitness();
                scene.AddChild(witness);
                try
                {
                    var r1 = earth.Radius + earth.AtmosphereHeight * 0.4;
                    var r2 = earth.Radius + earth.AtmosphereHeight * 2.5;
                    var orbit = ConicOrbit.FromElements((r1 + r2) * 0.5, (r2 - r1) / (r2 + r1), 0, -2.7, earth.Mass, 17);
                    var flight = PutApproach(earth, orbit.Origin, 0);
                    await Near(false);
                    NeedMapUi(!panel.IsVisibleInTree(), "lectura de aproximación visible sin práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(english ? Language.English : Language.Spanish);
                    await DrawFrames();
                    CheckPanel();
                    double periapsis = flight.CurrentOrbit!.Periapsis - earth.Radius;
                    string number = C22PeriapsisExpectation(periapsis, earth.AtmosphereHeight);
                    NeedMapUi(flight.AltitudeAboveSeaLevel > earth.AtmosphereHeight && flight.VerticalSpeed < 0
                        && panel.Heading.Text.Contains(english ? "CURRENT APPROACH" : "APROXIMACIÓN ACTUAL")
                        && panel.Approach.Text.Contains(number) && panel.Approach.Text.Contains(english ? "within the atmosphere" : "dentro de la atmósfera")
                        && panel.Flow.Text.Contains(english ? "unavailable" : "sin lectura")
                        && panel.Shield.Text.Contains(english ? "exposure unavailable" : "exposición sin dato"),
                        $"aproximación no coincide con los datos actuales: {panel.Approach.Text}");
                    await Capture(prefix + "-approach-orbit");

                    await Near(true);
                    NeedMapUi(!panel.IsVisibleInTree() && scene._hud.MeasureTelemetry().Text.Contains(number),
                        "mapa y vista de vuelo no coincidieron para el mismo periapsis");
                    await Near(false);
                    var bodyPosition = flight.RigidBody.Position;
                    var bodyVelocity = flight.RigidBody.Velocity;
                    double angle = flight.RigidBody.Angle;
                    double time = flight.Time;
                    int multiplier = scene.Warp.Index;
                    int input = witness.Unhandled;
                    bool stage = flight.Vessel.Parts.All(part => part.Attached);
                    await MapUiClick(tree, panel.GetGlobalRect().GetCenter());
                    NeedMapUi(ReferenceEquals(scene._sim, flight) && flight.RigidBody.Position.Equals(bodyPosition)
                        && flight.RigidBody.Velocity.Equals(bodyVelocity) && flight.RigidBody.Angle == angle
                        && flight.Time == time && scene.Warp.Index == multiplier && flight.Vessel.Parts.All(part => part.Attached) == stage
                        && scene._target is null && witness.Unhandled == input,
                        "leer la aproximación mutó el vuelo o propagó un clic");

                    // Mismo banco de cápsula y aire que prueba el mando F,
                    // congelado aquí para auditar sólo el indicador visible.
                    var position = new Vec2d(earth.Radius + 500, 0);
                    var air = CoRotation.VelocityAt(earth, position) - new Vec2d(70, 0);
                    var inAir = PutApproach(earth, new OrbitalState(17, position, air), -Math.PI / 2);
                    await DrawFrames();
                    CheckPanel();
                    var tail = ReadShield(inAir);
                    NeedMapUi(panel.Heading.Text.Contains(english ? "IN ATMOSPHERE" : "EN ATMÓSFERA")
                        && panel.Flow.Text.Contains(english ? "tail" : "popa") && tail >= 90,
                        $"falta la lectura del escudo al aire: {panel.Flow.Text} / {panel.Shield.Text}");
                    await Capture(prefix + "-approach-shield");

                    inAir.RigidBody.Angle = Math.PI / 2;
                    await MapUiFrames(tree, 24);
                    var nose = ReadShield(inAir);
                    NeedMapUi(panel.Flow.Text.Contains(english ? "nose" : "proa") && nose < tail,
                        $"la lectura conservó un escudo anterior al girar: antes={tail} después={nose}");

                    var noData = PutApproach(earth, new OrbitalState(17, position, new Vec2d(-70, 0)), 0, shield: false);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(noData.CurrentOrbit is null && panel.Approach.Text.Contains(english ? "unavailable" : "sin dato")
                        && panel.Shield.Text.Contains(english ? "No shield attached" : "No hay escudo unido"),
                        $"datos no disponibles ocultos por lecturas antiguas: {panel.Approach.Text} / {panel.Shield.Text}");
                    await Capture(prefix + "-approach-unavailable");

                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    NeedMapUi(scene._paused && !panel.IsVisibleInTree(), "se mostró aproximación bajo pausa");
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    PutApproach(moon, new OrbitalState(17, new Vec2d(moon.Radius + 500, 0), new Vec2d(-70, 0)), 0);
                    await DrawFrames();
                    NeedMapUi(!panel.IsVisibleInTree(), "el cuerpo nuevo conservó la aproximación terrestre");
                    PutApproach(earth, new OrbitalState(17, position, new Vec2d(70, 0)), 0);
                    await DrawFrames();
                    NeedMapUi(!panel.IsVisibleInTree(), "se mostró aproximación mientras la nave subía");
                    GD.Print($"EARTHAPPROACHTST OK {prefix} actual=True sameMap=True bands=True airflow=True shieldReadOnly=True unknown=True context=True");
                }
                finally
                {
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { previous },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                    witness.QueueFree();
                }

                void CheckPanel()
                {
                    var bounds = panel.GetGlobalRect();
                    NeedMapUi(panel.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(bounds)
                        && new[] { panel.Heading, panel.Approach, panel.Flow, panel.Shield }.All(label => bounds.Encloses(label.GetGlobalRect()))
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !bounds.Intersects(hud))
                        && (!browser.ManualControls.IsVisibleInTree() || !bounds.Intersects(browser.ManualControls.GetGlobalRect()))
                        && (!browser.Parachutes.IsVisibleInTree() || !bounds.Intersects(browser.Parachutes.GetGlobalRect())),
                        $"aproximación fuera de margen o sobre controles: {bounds}");
                }

                int ReadShield(FlightSimulator flight)
                {
                    var r = flight.RigidBody;
                    var local = CoRotation.AirRelativeVelocity(flight.CurrentBody, r.Position, r.Velocity).Normalized.Rotate(-r.Angle);
                    int i = Enumerable.Range(0, flight.Vessel.Parts.Count)
                        .Single(index => flight.Vessel.Parts[index].Definition.Id == "heat_shield_2x1");
                    var result = (int)Math.Round(ThermalModel.ExposureFractions(flight.Vessel, local)[i] * 100);
                    NeedMapUi(panel.Shield.Text.Contains(english ? $"{result}%" : $"{result} %"),
                        $"la etiqueta no coincide con la exposición de la pieza: {panel.Shield.Text}");
                    return result;
                }

                FlightSimulator PutApproach(CelestialBody body, OrbitalState state, double orientation, bool shield = true)
                {
                    var vessel = MakePracticeCapsule(shield);
                    var flight = new FlightSimulator(scene._system, vessel, body, state);
                    flight.RigidBody.Angle = orientation;
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { flight },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    return flight;
                }
            }

            Vessel MakePracticeCapsule(bool shield = true)
            {
                var vessel = new Vessel("Cápsula de práctica");
                if (shield)
                    vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, 13);
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 14);
                vessel.AddPart(PartCatalog.Require("parachute_2x1"), -1, 16);
                vessel.AddPart(PartCatalog.Require("parachute_2x1"), -1, 17, 1);
                vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 17, 1);
                return vessel;
            }

            async Task VerifyStageControls(string prefix, OrbitalState quiet)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var panel = browser.StageControls;
                var button = panel.SeparateButton;
                var witness = new MapUiPointerWitness();
                scene.AddChild(witness);
                var previous = scene._sim;
                bool english = prefix == "1080p";
                try
                {
                    Localization.SetLanguage(english ? Language.English : Language.Spanish);
                    var flight = NewStages();
                    await Near(false);
                    NeedMapUi(!panel.IsVisibleInTree(), "separación visible sin activar práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    await DrawFrames();
                    CheckPanel(1);
                    await Capture(prefix + "-stage-one");

                    var stagedEngine = flight.Vessel.Parts.First(part => part.IsEngine);
                    var overlay = scene.ScreenForTestPart(stagedEngine);
                    var parent = (Control)panel.GetParent();
                    var oldPosition = parent.Position;
                    parent.Position += overlay - button.GetGlobalRect().GetCenter();
                    await DrawFrames();
                    NeedMapUi(button.GetGlobalRect().HasPoint(overlay) && ReferenceEquals(scene.PickPartAtClick(overlay), stagedEngine),
                        "el banco no superpuso el botón sobre una pieza activable");
                    var focus = tree.Root.GuiGetFocusOwner();
                    int events = witness.Unhandled;
                    await Move(overlay);
                    NeedMapUi(flight.Vessel.ActiveStageIndex == 0 && !stagedEngine.EngineOn, "hover separó o activó una pieza");
                    await Press(overlay, pressed: true);
                    NeedMapUi(flight.Vessel.ActiveStageIndex == 0 && !stagedEngine.EngineOn, "una pulsación separó antes de soltar");
                    await Move(overlay + new Vector2(18, 0));
                    await Move(overlay);
                    await Press(overlay, pressed: false);
                    NeedMapUi(flight.Vessel.ActiveStageIndex == 0 && !stagedEngine.EngineOn && witness.Unhandled == events,
                        "arrastrar y volver al botón causó separación o clic de pieza");

                    await Move(overlay);
                    await Press(overlay, pressed: true);
                    await Press(overlay, pressed: false);
                    parent.Position = oldPosition;
                    NeedMapUi(ReferenceEquals(scene._sim, flight) && flight.Vessel.ActiveStageIndex == 1
                        && flight.Vessel.Stages[0].Jettisoned && flight.Debris.Count == 3
                        && !stagedEngine.Attached && witness.Unhandled == events && tree.Root.GuiGetFocusOwner() == focus,
                        "el clic real no descartó exactamente la primera etapa o escapó al juego");
                    await DrawFrames();
                    CheckPanel(2);
                    await Capture(prefix + "-stage-two");

                    var point = button.GetGlobalRect().GetCenter();
                    await Move(point);
                    await Press(point, true, doubleClick: true);
                    await Press(point, false);
                    NeedMapUi(flight.Vessel.ActiveStageIndex == 1 && flight.Debris.Count == 3,
                        "el segundo gesto de doble clic descartó otra etapa");

                    await Move(point);
                    await Press(point, true);
                    var changed = NewStages();
                    await DrawFrames();
                    await Press(point, false);
                    NeedMapUi(changed.Vessel.ActiveStageIndex == 0 && changed.Debris.Count == 0,
                        "al cambiar de nave, el vuelo nuevo recibió una separación pendiente");

                    await Move(button.GetGlobalRect().GetCenter());
                    await Press(button.GetGlobalRect().GetCenter(), true);
                    C22TapFlightKey(Key.M);
                    await DrawFrames();
                    NeedMapUi(renderer.MapMode && !panel.IsVisibleInTree() && changed.Vessel.ActiveStageIndex == 0,
                        "la apertura de mapa mantuvo ofrecida la separación");
                    C22TapFlightKey(Key.M);
                    await DrawFrames();
                    await Press(button.GetGlobalRect().GetCenter(), false);
                    NeedMapUi(changed.Vessel.ActiveStageIndex == 0, "abrir y cerrar mapa reactivó la pulsación vieja");
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    NeedMapUi(scene._paused && !panel.IsVisibleInTree(), "pausa mostró una separación");
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    changed.RestoreState(17, new Vec2d(earth.Radius, 0), Vec2d.Zero, 0, FlightMode.Landed, 0);
                    await DrawFrames();
                    NeedMapUi(!panel.IsVisibleInTree() && changed.Vessel.ActiveStageIndex == 0,
                        "el botón ofreció separación con una nave apoyada");

                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { flight },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    await DrawFrames();
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    NeedMapUi(flight.Vessel.ActiveStageIndex == 2 && flight.Debris.Count == 6
                        && flight.Vessel.Parts.Count(part => part.Attached && part.Definition.Id == "capsule_small") == 1
                        && !panel.IsVisibleInTree(), "la segunda separación no conservó la cápsula final sin un tercer botón");
                    var byKey = NewStages();
                    C22TapFlightKey(Key.Space);
                    C22TapFlightKey(Key.Space);
                    await DrawFrames();
                    NeedMapUi(byKey.Vessel.ActiveStageIndex == 2 && byKey.Debris.Count == 6 && !panel.IsVisibleInTree(),
                        "Space dejó de utilizar la misma separación histórica");
                    GD.Print($"LUNARSTAGETST OK {prefix} builderStages=3 activeLabel=True releaseOnly=True dragCancel=True doubleIgnored=True staleCancel=True mapPauseGround=True noPass=True capsule=True nativeSpace=True");
                }
                finally
                {
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { previous },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                    witness.QueueFree();
                }

                void CheckPanel(int stage)
                {
                    var bounds = panel.GetGlobalRect();
                    NeedMapUi(panel.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(bounds)
                        && bounds.Encloses(button.GetGlobalRect())
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !bounds.Intersects(hud))
                        && button.Text == (english ? $"Separate stage {stage}" : $"Separar etapa {stage}")
                        && panel.Status.Text.Contains(english ? "May start its engines" : "Puede encender motores"),
                        $"separación sin etiqueta clara o fuera de margen: {bounds} / {button.Text}");
                }

                FlightSimulator NewStages()
                {
                    var vessel = new Vessel("Banco de tres etapas");
                    vessel.AddPart(PartCatalog.Require("engine_kolibri"), -1, 0);
                    vessel.AddPart(PartCatalog.Require("tank_1x2"), -1, 1);
                    vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 3);
                    vessel.AddPart(PartCatalog.Require("engine_kolibri"), -1, 4);
                    vessel.AddPart(PartCatalog.Require("tank_1x2"), -1, 5);
                    vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 7);
                    vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, 8);
                    vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 9);
                    vessel.AddPart(PartCatalog.Require("parachute_2x1"), -1, 11);
                    vessel.RecalculateStages(); // misma agrupación de piezas que el editor
                    NeedMapUi(vessel.Stages.Count == 3 && vessel.Stages.All(stage => stage.Parts.Count == 3),
                        "el constructor de piezas no generó tres etapas");
                    var flight = new FlightSimulator(scene._system, vessel, earth, quiet);
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { flight },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    return flight;
                }

                async Task Move(Vector2 local)
                {
                    Vector2 point = tree.Root.GetFinalTransform() * local;
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point,
                        ButtonMask = Input.IsMouseButtonPressed(MouseButton.Left) ? MouseButtonMask.Left : 0 });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                }

                async Task Press(Vector2 local, bool pressed, bool doubleClick = false)
                {
                    Vector2 point = tree.Root.GetFinalTransform() * local;
                    Input.ParseInputEvent(new InputEventMouseButton { Position = point, GlobalPosition = point,
                        ButtonIndex = MouseButton.Left, Pressed = pressed, DoubleClick = doubleClick,
                        ButtonMask = pressed ? MouseButtonMask.Left : 0 });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                }
            }

            async Task VerifyMouseClock(string prefix, OrbitalState quiet)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var card = browser.PracticeCard;
                var button = card.AdvanceTime;
                var witness = new MapUiPointerWitness();
                scene.AddChild(witness);
                try
                {
                    Install(earth, quiet);
                    await Near(true);
                    NeedMapUi(!card.IsVisibleInTree(), "se ofreció avance de tiempo sin práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    bool english = prefix == "1080p";
                    Localization.SetLanguage(english ? Language.English : Language.Spanish);
                    scene.Warp.Reset();
                    await DrawFrames();
                    CheckPanel();

                    C22TapFlightKey(Key.T);
                    int keyboardIndex = scene.Warp.Index;
                    NeedMapUi(keyboardIndex == 1, "T dejó de subir exactamente un escalón");
                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    NeedMapUi(scene.Warp.Index == 0, "Tiempo real no restableció el escalón solicitado");

                    await MapUiClick(tree, browser.BodyButton(moon).GetGlobalRect().GetCenter());
                    var selected = scene._target;
                    var inspected = browser.Inspected;
                    var focus = tree.Root.GuiGetFocusOwner();
                    var pilot = scene._transferPilot;
                    bool paused = scene._paused, map = renderer.MapMode, system = renderer.SystemView;
                    double clockBefore = scene._sim.Time, zoom = renderer.Zoom;
                    int events = witness.Unhandled;
                    var point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index == 0, "el hover cambió la escala");
                    MapUiMouse(point, true);
                    Input.FlushBufferedEvents();
                    await MapUiFrames(tree, 24);
                    NeedMapUi(scene.Warp.Index == 0, "mantener pulsado cambió o repitió el escalón");
                    MapUiMouse(point, false);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index == keyboardIndex && scene._target == selected && browser.Inspected == inspected
                        && tree.Root.GuiGetFocusOwner() == focus && scene._transferPilot == pilot && scene._paused == paused
                        && renderer.MapMode == map && renderer.SystemView == system && scene._sim.Time == clockBefore
                        && renderer.Zoom == zoom && witness.Unhandled == events,
                        "el clic no equivalió a T, modificó otra cosa o escapó al vuelo");

                    scene._fleet!.Advance(0.001);
                    await DrawFrames();
                    string requested = english ? "Selected rate:" : "Ritmo elegido:";
                    string applied = english ? "Applied rate:" : "Ritmo aplicado:";
                    NeedMapUi(card.Clock.Text.Contains(requested + " ×2") && card.Clock.Text.Contains(applied + " ×2"),
                        "la tarjeta no mostró el ritmo realmente aplicado");
                    await Capture(prefix + "-clock-applied");

                    scene.Warp.SetIndex(scene.Warp.MaxIndex);
                    await DrawFrames();
                    events = witness.Unhandled;
                    NeedMapUi(button.Disabled && card.Clock.Text.Contains(english ? "limit" : "límite"),
                        "el máximo vigente no deshabilitó el avance");
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    NeedMapUi(scene.Warp.Index == scene.Warp.MaxIndex && witness.Unhandled == events,
                        "clic deshabilitado propagó entrada o sobrepasó el límite");

                    // Banco de la limitación: probar el avance real del juego
                    // dentro de una atmósfera, no fabricar un estado de rechazo.
                    var insidePosition = new Vec2d(earth.Radius + 2_000, 0);
                    var inside = new OrbitalState(17, insidePosition,
                        CoRotation.VelocityAt(earth, insidePosition) - new Vec2d(70, 0));
                    Install(earth, inside);
                    scene.Warp.SetIndex(Math.Max(scene.Warp.MaxPhysicsIndex, scene._sim.Warp.MaxPhysicsIndex));
                    await DrawFrames();
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    NeedMapUi(!scene.Warp.IsPhysicsMode && scene._sim.AirDensity > 0,
                        "el banco no solicitó un escalón real de rieles dentro de la atmósfera");
                    scene._fleet!.Advance(0.001);
                    await DrawFrames();
                    NeedMapUi(!scene.Warp.IsPhysicsMode && scene._sim.Warp.Index == 0 && scene._sim.Mode == FlightMode.Physics
                        && card.Clock.Text.Contains(english ? "(rails)" : "(rieles)")
                        && card.Clock.Text.Contains(applied + " ×1"),
                        $"protección o ritmo efectivo: pedido={scene.Warp.Index}/{scene.Warp.MaxPhysicsIndex} aplicado={scene._sim.Warp.Index}/{scene._sim.Warp.MaxPhysicsIndex} modo={scene._sim.Mode} aire={scene._sim.AirDensity} etiqueta={card.Clock.Text}");
                    await Capture(prefix + "-clock-limited");
                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    scene._fleet!.Advance(0.001);
                    await DrawFrames();
                    NeedMapUi(scene.Warp.Index == 0 && scene._sim.Warp.Index == 0
                        && card.Clock.Text.Contains(requested + " ×1") && !button.Disabled,
                        "Tiempo real no restauró ambas lecturas ni rehabilitó el mando");
                    await Near(false);
                    NeedMapUi(!card.IsVisibleInTree(), "se quedó ofrecido el avance fuera del mapa");
                    GD.Print($"LUNARCLOCKTST OK {prefix} nativeT=True oneRelease=True noPass=True accepted=True capped=True blockedRails=True separateRates=True realTime=True");
                }
                finally
                {
                    witness.QueueFree();
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                    scene.Warp.Reset();
                }

                void CheckPanel()
                {
                    var bounds = card.GetGlobalRect();
                    NeedMapUi(card.IsVisibleInTree() && !button.Disabled && tree.Root.GetVisibleRect().Encloses(bounds)
                        && bounds.Encloses(button.GetGlobalRect()) && bounds.Encloses(card.RealTime.GetGlobalRect())
                        && !button.GetGlobalRect().Intersects(card.RealTime.GetGlobalRect())
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !bounds.Intersects(hud)),
                        $"mandos de tiempo fuera de margen o superpuestos: {bounds}");
                }
            }

            async Task VerifyParachutes(string prefix)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var panel = browser.Parachutes;
                var button = panel.DeployButton;
                var previous = scene._sim;
                var witness = new MapUiPointerWitness();
                scene.AddChild(witness);
                try
                {
                    var vacuum = InstallShielded(moon, 70);
                    await Near(false);
                    NeedMapUi(!panel.IsVisibleInTree(), "paracaídas apareció sin activar la práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(prefix == "720p" ? Language.Spanish : Language.English);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(button.Disabled && panel.Status.Text.Contains(prefix == "720p" ? "sin atmósfera" : "no atmosphere")
                        && !ParachuteRules.CanDeploy(vacuum).CanDeploy, "falta un rechazo real y visible sin atmósfera");
                    await Capture(prefix + "-chutes-airless");
                    int before = witness.Unhandled;
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    NeedMapUi(Packed(vacuum) && witness.Unhandled == before,
                        "el botón deshabilitado dejó pasar entrada o mutó la nave");
                    C22TapFlightKey(Key.F);
                    await DrawFrames();
                    NeedMapUi(Packed(vacuum) && scene._hud.MessageText.Contains("no tiene atmósfera"),
                        "F cambió su rechazo nativo sin atmósfera");

                    var fast = InstallShielded(earth, 310);
                    await DrawFrames();
                    NeedMapUi(button.Disabled
                        && panel.Status.Text.Contains(prefix == "720p" ? "demasiada velocidad" : "too fast")
                        && !ParachuteRules.CanDeploy(fast).CanDeploy, "se ofreció despliegue bajo un rechazo existente");
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    NeedMapUi(Packed(fast), "se desplegó al hacer clic en un estado inválido");

                    var landing = InstallShielded(earth, 70);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(!button.Disabled && ParachuteRules.CanDeploy(landing).CanDeploy && Packed(landing),
                        "el banco no obtuvo una cápsula con escudo y tres campanas aptas");
                    await Capture(prefix + "-chutes-ready");

                    var chute = landing.Vessel.Parts.First(part => part.Definition.HasParachute);
                    var overlap = scene.ScreenForTestPart(chute);
                    var parent = (Control)panel.GetParent();
                    var oldPosition = parent.Position;
                    parent.Position += overlap - button.GetGlobalRect().GetCenter();
                    await DrawFrames();
                    NeedMapUi(button.GetGlobalRect().HasPoint(overlap) && ReferenceEquals(scene.PickPartAtClick(overlap), chute),
                        "el banco no superpuso el botón sobre una pieza activable");
                    var focus = tree.Root.GuiGetFocusOwner();
                    Vector2 point = tree.Root.GetFinalTransform() * overlap;
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(Packed(landing), "al pasar el puntero se desplegó una campana");
                    before = witness.Unhandled;
                    MapUiMouse(point, true);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(Packed(landing), "una pulsación sin soltar desplegó una campana");
                    MapUiMouse(point, false);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    parent.Position = oldPosition;
                    NeedMapUi(ReferenceEquals(scene._sim, landing) && Open(landing) && button.Disabled
                        && witness.Unhandled == before && tree.Root.GuiGetFocusOwner() == focus
                        && landing.Vessel.Parts.Any(part => part.Attached && part.Definition.Id == "heat_shield_2x1")
                        && scene._hud.MessageText == "Paracaidas desplegados.",
                        "el clic superpuesto no desplegó las tres campanas limpiamente por la misma vía");

                    var byKey = InstallShielded(earth, 70);
                    await DrawFrames();
                    C22TapFlightKey(Key.F);
                    await DrawFrames();
                    NeedMapUi(Open(byKey) && button.Disabled && byKey.Vessel.DeployedParachuteArea == landing.Vessel.DeployedParachuteArea,
                        "F dejó de desplegar la misma cápsula");
                    await Near(true);
                    NeedMapUi(!panel.IsVisibleInTree(), "el despliegue siguió ofrecido en mapa");
                    await Near(false);
                    GD.Print($"LUNARCHUTETST OK {prefix} optIn=True airless=True tooFast=True hoverAndDownSafe=True threeChutes=True shield=True overlapNoPass=True nativeF=True");
                }
                finally
                {
                    witness.QueueFree();
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { previous },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                }

                void CheckPanel()
                {
                    var rect = panel.GetGlobalRect();
                    NeedMapUi(panel.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(rect)
                        && rect.Encloses(button.GetGlobalRect())
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !rect.Intersects(hud)),
                        $"panel de paracaídas fuera de margen o sobre HUD: {rect}");
                }

                FlightSimulator InstallShielded(CelestialBody body, double gameSpeed)
                {
                    // Banco de interfaz: las cinco piezas normales que retiene la
                    // práctica, en un estado de vuelo fijo. No acredita otro viaje.
                    var vessel = MakePracticeCapsule();
                    var pos = new Vec2d(body.Radius + 500, 0);
                    var vel = CoRotation.VelocityAt(body, pos) - new Vec2d(gameSpeed, 0);
                    var flight = new FlightSimulator(scene._system, vessel, body, new OrbitalState(17, pos, vel));
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { flight },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    return flight;
                }

                static bool Packed(FlightSimulator flight) => flight.Vessel.Parts.Count(part =>
                    part.Attached && part.Definition.HasParachute && !part.ParachuteDeployed) == 3;
                static bool Open(FlightSimulator flight) => flight.Vessel.Parts.Count(part =>
                    part.Attached && part.Definition.HasParachute && part.ParachuteDeployed) == 3;
            }

            async Task VerifyManual(string prefix, OrbitalState quiet)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var panel = browser.ManualControls;
                var catcher = new MapUiPointerWitness();
                scene.AddChild(catcher);
                try
                {
                    Install(earth, quiet);
                    await Near(false);
                    NeedMapUi(!panel.IsVisibleInTree(), "los mandos aparecieron sin la práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(prefix == "720p" ? Language.Spanish : Language.English);
                    await DrawFrames();
                    var bounds = panel.GetGlobalRect();
                    NeedMapUi(panel.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(bounds)
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !bounds.Intersects(hud)),
                        $"mandos manuales fuera de margen o sobre HUD: {bounds}, visible={panel.IsVisibleInTree()}, pantalla={tree.Root.GetVisibleRect()}");
                    await Capture(prefix + "-manual");

                    await Compare(PracticeManualCommand.Left, Key.A, 1, 0.4);
                    await Compare(PracticeManualCommand.Right, Key.D, -1, 0.4);
                    await Compare(PracticeManualCommand.More, Key.W, 0, 0.6);
                    await Compare(PracticeManualCommand.Less, Key.S, 0, 0.2);

                    await Hold(PracticeManualCommand.Left);
                    NeedMapUi(Tick().Turn == 1, "el mando de giro no se sostuvo");
                    Vector2 away = tree.Root.GetVisibleRect().GetCenter();
                    await Move(away);
                    NeedMapUi(Tick().Turn == 0, "al salir quedó un giro activo");
                    await Move(panel.ButtonFor(PracticeManualCommand.Left).GetGlobalRect().GetCenter());
                    NeedMapUi(Tick().Turn == 0, "volver dentro rearmó el giro sin otro clic");
                    await Release(away);

                    await Hold(PracticeManualCommand.More);
                    var level = Tick().Thrust;
                    C22TapFlightKey(Key.M); // Sin soltar el botón del mando.
                    await DrawFrames();
                    NeedMapUi(renderer.MapMode, "M no abrió el mapa durante el mando");
                    NeedMapUi(!panel.IsVisibleInTree() && Tick().Thrust == level, "el mapa no canceló el aumento de empuje");
                    C22TapFlightKey(Key.M);
                    await DrawFrames();
                    NeedMapUi(!renderer.MapMode && Tick().Thrust == level, "cerrar mapa rearmó el empuje");
                    await Release(away);

                    await Hold(PracticeManualCommand.Right);
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    NeedMapUi(scene._paused && !panel.IsVisibleInTree() && Tick().Turn == 0, "pausa no anuló el giro");
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    NeedMapUi(!scene._paused && Tick().Turn == 0, "reanudar restauró la orden vieja");
                    await Release(away);

                    await Hold(PracticeManualCommand.Less);
                    level = Tick().Thrust;
                    panel.Notification((int)NotificationApplicationFocusOut);
                    await DrawFrames();
                    NeedMapUi(Tick().Thrust == level, "al perder foco se retuvo la orden de reducir empuje");
                    await Release(panel.ButtonFor(PracticeManualCommand.Less).GetGlobalRect().GetCenter());

                    // La tecla física funciona con la práctica apagada.
                    LunarPracticeGuide.SetEnabled(false);
                    await DrawFrames();
                    C22Press(Key.D, true);
                    Input.FlushBufferedEvents();
                    NeedMapUi(Tick().Turn == -1, "el giro normal requiere ahora la práctica");
                    C22Press(Key.D, false);
                    Input.FlushBufferedEvents();
                    NeedMapUi(Tick().Turn == 0 && !panel.IsVisibleInTree(), "la tecla dejó un giro latente");
                    GD.Print($"LUNARMANUALTST OK {prefix} keyParity=True actualAxes=True release=True outside=True noRearm=True map=True pause=True focusNotification=True noPass=True");
                }
                finally
                {
                    foreach (var key in new[] { Key.W, Key.S, Key.A, Key.D }) C22Press(key, false);
                    Input.FlushBufferedEvents();
                    panel.Cancel();
                    catcher.QueueFree();
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                }

                (double Turn, double Thrust) Tick()
                {
                    scene.PollManualTurnAndThrust(0.25);
                    ApplyManualAxes(scene._sim, false, ref scene._throttle, ref scene._turn, ref scene._drive, ref scene._translate);
                    return (scene._sim.TurnAxis, scene._sim.Throttle);
                }

                async Task Compare(PracticeManualCommand action, Key key, double turn, double thrust)
                {
                    scene._throttle = 0.4;
                    C22Press(key, true);
                    Input.FlushBufferedEvents();
                    var keyboard = Tick();
                    C22Press(key, false);
                    Input.FlushBufferedEvents();
                    scene._throttle = 0.4;
                    int unhandled = catcher.Unhandled;
                    await Hold(action);
                    var pointer = Tick();
                    NeedMapUi(pointer == keyboard && pointer.Turn == turn && Math.Abs(pointer.Thrust - thrust) < 1e-8,
                        $"desigualdad {action}: ratón={pointer} teclado={keyboard}");
                    await Release(panel.ButtonFor(action).GetGlobalRect().GetCenter());
                    var stop = Tick();
                    NeedMapUi(stop.Turn == 0 && stop.Thrust == pointer.Thrust && catcher.Unhandled == unhandled,
                        $"al soltar {action}: ejes={stop}, eventos filtrados={catcher.Unhandled - unhandled}");
                }

                async Task Hold(PracticeManualCommand action)
                {
                    Vector2 point = panel.ButtonFor(action).GetGlobalRect().GetCenter();
                    await Move(point);
                    NeedMapUi(panel.ReadHeld() is null, "pasar sobre un mando lo activó");
                    MapUiMouse(tree.Root.GetFinalTransform() * point, true);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(panel.ReadHeld() == action, $"la pulsación no llegó a {action}");
                }

                async Task Release(Vector2 point)
                {
                    MapUiMouse(tree.Root.GetFinalTransform() * point, false);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(panel.ReadHeld() is null, "soltar dejó un mando activo");
                }

                async Task Move(Vector2 point)
                {
                    Vector2 transformed = tree.Root.GetFinalTransform() * point;
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = transformed, GlobalPosition = transformed,
                        ButtonMask = Input.IsMouseButtonPressed(MouseButton.Left) ? MouseButtonMask.Left : 0 });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                }
            }

            async Task VerifyLiftoff(string prefix)
            {
                var oldLanguage = Localization.Current;
                var browser = scene._mapBrowser;
                var button = browser.LiftoffButton;
                var catcher = new MapUiPointerWitness();
                scene.AddChild(catcher);
                try
                {
                    Install(moon, new OrbitalState(17, new Vec2d(moon.Radius, 0), Vec2d.Zero));
                    var flight = scene._sim;
                    // Este banco de interfaz empieza con una partida de prueba
                    // apoyada. No acredita vuelo ni alunizaje nuevos.
                    flight.RestoreState(17, new Vec2d(moon.Radius, 0), Vec2d.Zero, -Math.PI / 2, FlightMode.Landed, 0);
                    flight.Vessel.SetEngines(false);
                    NeedMapUi(flight.Vessel.Parts.Any(part => part.IsEngine && part.Attached),
                        "el banco no recibió una nave con motor");
                    await Near(false);
                    NeedMapUi(!button.IsVisibleInTree(), "el despegue apareció sin activar la práctica");
                    LunarPracticeGuide.SetEnabled(true);
                    Localization.SetLanguage(Language.Spanish);
                    await DrawFrames();
                    NeedMapUi(button.IsVisibleInTree() && !button.Disabled && button.Text == "Despegar de la Luna",
                        "falta mando lunar de despegue");
                    var rect = button.GetGlobalRect();
                    NeedMapUi(tree.Root.GetVisibleRect().Encloses(rect)
                        && !rect.Intersects(browser.ToggleButton.GetGlobalRect())
                        && scene._hud.MapTrajectoryHudBounds().All(hud => !rect.Intersects(hud)),
                        $"botón lunar fuera de margen o sobre HUD: {rect}");
                    await Near(true);
                    NeedMapUi(!button.IsVisibleInTree() && flight.Mode == FlightMode.Landed,
                        "el mapa permite un despegue inadvertido");
                    await Near(false);
                    C22TapFlightKey(Key.Escape);
                    await DrawFrames();
                    NeedMapUi(scene._paused && !button.IsVisibleInTree() && flight.Mode == FlightMode.Landed,
                        "el botón siguió disponible al pausar");
                    C22TapFlightKey(Key.Escape);
                    Localization.SetLanguage(Language.English);
                    await DrawFrames();
                    NeedMapUi(!scene._paused && button.IsVisibleInTree() && button.Text == "Lift off from the Moon",
                        "el despegue no reapareció o no se tradujo");
                    await Capture(prefix + "-liftoff");

                    var focus = tree.Root.GuiGetFocusOwner();
                    var prev = catcher.Unhandled;
                    var point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(flight.Mode == FlightMode.Landed && flight.Vessel.Parts.All(part => !part.EngineOn),
                        "pasar sobre despegue cambió la nave");
                    MapUiMouse(point, true);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(flight.Mode == FlightMode.Landed && flight.Vessel.Parts.All(part => !part.EngineOn),
                        "despegó antes de soltar el botón");
                    MapUiMouse(point, false);
                    Input.FlushBufferedEvents();
                    await DrawFrames();
                    NeedMapUi(ReferenceEquals(scene._sim, flight) && flight.CurrentBody == moon
                        && flight.Mode == FlightMode.Physics && flight.Vessel.Parts.Any(part => part.EngineOn)
                        && scene._launchRevertWasGenuine && ReferenceEquals(scene._launchRevertOwner, flight)
                        && !button.IsVisibleInTree() && catcher.Unhandled == prev
                        && tree.Root.GuiGetFocusOwner() == focus && !scene._paused && !renderer.MapMode && !renderer.SystemView,
                        $"despegue por clic incompleto: modo={flight.Mode}, pasa={catcher.Unhandled - prev}, pausa={scene._paused}");
                    C22TapFlightKey(Key.F4);
                    await DrawFrames();
                    NeedMapUi(!ReferenceEquals(scene._sim, flight) && scene._sim.Mode == FlightMode.Landed
                        && scene._sim.CurrentBody == moon && scene._sim.Time == 17
                        && scene._sim.Vessel.Parts.All(part => !part.EngineOn)
                        && button.IsVisibleInTree(), "F4 no recuperó el estado lunar previo al clic");
                    var restored = scene._sim;
                    C22TapFlightKey(Key.Enter);
                    await DrawFrames();
                    NeedMapUi(restored.Mode == FlightMode.Physics && restored.Vessel.Parts.Any(part => part.EngineOn)
                        && !button.IsVisibleInTree(), "la tecla Enter dejó de lanzar por la misma vía");
                    GD.Print($"LUNARLIFTOFFTST OK {prefix} optIn=True clearLayout=True pauseAndMap=True clickNoPass=True captured=True f4=True enter=True");
                }
                finally
                {
                    catcher.QueueFree();
                    Localization.SetLanguage(oldLanguage);
                    LunarPracticeGuide.SetEnabled(false);
                }
            }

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

            async Task VerifyLunarMapPreview(string prefix, string? handoff = null)
            {
                bool es = prefix == "720p";
                LunarPracticeGuide.SetEnabled(true);
                Localization.SetLanguage(es ? Language.Spanish : Language.English);
                await Near(false);
                // Declare the QA orbits before the measured inputs.
                var parking = ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, 0.3).Origin;
                FlightSimulator? second = null;
                if (handoff is "switch" or "fine")
                {
                    var first = new FlightSimulator(scene._system, scene._sim.Vessel.Clone("A"), moon, parking);
                    second = new FlightSimulator(scene._system, scene._sim.Vessel.Clone("B"), moon,
                        ConicOrbit.Circular(moon.Radius + 60_000, moon.Mass, 0, 0.9).Origin);
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { first, second },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                }
                else
                    Install(moon, parking);
                var flight = scene._sim;
                if (handoff == "departure")
                    flight.Vessel.SetEngines(true); // Declared armed game ship, before the measured preview.
                if (handoff == "residual")
                    flight.RigidBody.AngularVelocity = 0.04; // Declared low residual in a fixed no-input interface fixture.
                var browser = scene._mapBrowser;
                var card = browser.PracticeCard;
                var body = flight.CurrentBody;
                var position = flight.RigidBody.Position;
                var velocity = flight.RigidBody.Velocity;
                double time = flight.Time;
                double fuel = flight.Vessel.FuelMass;
                double throttle = flight.Throttle;
                int rate = scene.Warp.Index;
                int appliedRate = flight.Warp.Index;
                var target = scene._target;
                string initialForecast;
                string prefixLine = es ? "PROPUESTA · " : "PROPOSED · ";
                string noCross = es ? "sin cruce previsto" : "no crossing predicted";
                string earthNext = es ? "Sigue hacia Tierra" : "Continues to Earth";
                string previewOnly = es ? "Sólo vista previa." : "Preview only.";
                await Near(true);
                scene.UpdatePrediction();
                await DrawFrames();
                initialForecast = card.Forecast.Text;
                NeedMapUi(card.PreviewBegin.IsVisibleInTree()
                    && card.PreviewBegin.Text == (es ? "Vista previa de regreso" : "Preview return")
                    && renderer.Node is null, "el mapa lunar no ofrece una vista previa opcional");
                await Click(card.PreviewBegin);
                string unchangedActual = ReadActual();
                NeedMapUi(ReadProposed() == noCross && card.Forecast.Text.StartsWith(previewOnly, StringComparison.Ordinal),
                    $"una propuesta vacía no debe pronosticar un cruce: {card.Proposal.Text} / {card.Forecast.Text}");
                RequireUnchanged();
                if (handoff is null)
                    await Capture(prefix + "-lunar-map-preview-no-crossing");
                else
                {
                    await Near(false);
                    NeedMapUi(!browser.LunarDeparture.IsVisibleInTree(), "se mostró una referencia sin salida prevista");
                    RequireUnchanged();
                    await Near(true);
                }

                int edits = 0;
                for (; edits < 14 && ReadProposed() != earthNext; edits++)
                {
                    await Click(card.PreviewMore);
                    NeedMapUi(ReadActual() == unchangedActual, "la propuesta cambió la traza actual de la nave");
                    RequireUnchanged();
                }
                NeedMapUi(edits > 0 && ReadProposed() == earthNext
                    && card.Forecast.Text.StartsWith(previewOnly, StringComparison.Ordinal),
                    $"los cambios visibles no produjeron un próximo cuerpo real de la predicción: {edits} / {card.Proposal.Text}");
                if (handoff == "departure")
                {
                    await VerifyStockDeparture();
                    return;
                }
                var node = renderer.Node;
                NeedMapUi(node?.ResultingOrbit is not null && viewportFits(), "el resultado del nodo no cabe en el mapa");
                C22TapFlightKey(KeyMap.KeyFor(KeyAction.Manoeuvre));
                await DrawFrames();
                NeedMapUi(scene._hud.MessageText.Contains(es ? "sólo una vista previa" : "preview only", StringComparison.Ordinal)
                    && ReferenceEquals(node, renderer.Node), "la opción de práctica no bloqueó ejecutar el nodo");
                RequireUnchanged();
                if (handoff is not null)
                {
                    await VerifyFlightHandoff(handoff);
                    return;
                }
                await Capture(prefix + "-lunar-map-preview-earth");

                await Click(card.PreviewClear);
                NeedMapUi(renderer.Node is null && card.PreviewBegin.IsVisibleInTree()
                    && card.Forecast.Text == initialForecast, "borrar no devolvió el pronóstico actual");
                RequireUnchanged();

                C22TapFlightKey(KeyMap.KeyFor(KeyAction.NodeCreate));
                await DrawFrames();
                var ordinary = renderer.Node;
                NeedMapUi(ordinary is not null && card.PreviewBegin.Disabled, "la previsualización ignora que ya existe un nodo normal");
                await MapUiClick(tree, card.PreviewBegin.GetGlobalRect().GetCenter());
                await DrawFrames();
                NeedMapUi(ReferenceEquals(ordinary, renderer.Node), "un clic en la vista previa reemplazó el nodo existente");
                C22TapFlightKey(KeyMap.KeyFor(KeyAction.NodeClear));
                await DrawFrames();
                RequireUnchanged();
                GD.Print($"LUNARMAPPREVIEW OK {prefix} earthPrediction=True unchanged=True blocked=True clear=True edits={edits}");

                async Task VerifyStockDeparture()
                {
                    var reference = browser.LunarDeparture;
                    var manual = browser.ManualControls;
                    var secondsText = new System.Text.RegularExpressions.Regex(
                        es ? @"Nodo en (-?\d+) s" : @"Node in (-?\d+) s");
                    var thrustText = new System.Text.RegularExpressions.Regex(
                        es ? @"Empuje: (\d+)%" : @"Thrust: (\d+)%");
                    string stopped = es ? "giro detenido" : "turn stopped";
                    string slow = es ? "giro lento" : "slow turn";
                    string fineOff = es ? "Giro fino: no" : "Fine turn: off";
                    string fineOn = es ? "Giro fino: sí" : "Fine turn: on";
                    var fineButton = manual.FineTurnButton;
                    string alignedLabel = es ? "Morro alineado con la propuesta." : "Nose aligned with the preview.";
                    string lostLabel = es ? "Se perdió la alineación del morro." : "Nose alignment lost.";
                    string escape = es ? "PRONÓSTICO · Escape a Tierra" : "FORECAST · Escape to Earth";
                    string earthBody = es ? "Cuerpo actual: Tierra" : "Current body: Earth";
                    string stop = "show-reference";
                    Vector2? heldAt = null;
                    await Near(false);
                    NeedMapUi(reference.Bearing.IsVisibleInTree(), "falta referencia entre el mapa y los mandos");
                    RequireUnchanged();
                    await Capture(prefix + "-stock-departure-reference");
                    scene.SetProcess(true);
                    try
                    {
                        stop = "read-timer";
                        NeedMapUi(Countdown() is int, "el contador del nodo no se puede leer como jugador");

                        stop = "fine-from-first-visible-misalignment";
                        if (!Aligned())
                        {
                            NeedMapUi(fineButton.Text == fineOff && fineButton.IsVisibleInTree(),
                                "el giro fino opcional no estaba al alcance para la primera corrección");
                            await Click(fineButton);
                            NeedMapUi(fineButton.Text == fineOn, "el jugador no pudo elegir giro fino");
                            await AlignFromRendered(fine: true);
                        }
                        GD.Print($"LUNARSTOCKDEPARTURE ALIGNED-BEFORE-WAIT {prefix} countdown={Countdown()} turn={manual.TurnReadout}");

                        stop = "wait-on-visible-clock";
                        if (Countdown() > 45)
                        {
                            await Near(true);
                            string middleRate = es ? "Ritmo aplicado: ×25" : "Applied rate: ×25";
                            for (int click = 0; click < 7 && Countdown() > 45
                                && !card.Clock.Text.Contains(middleRate, StringComparison.Ordinal)
                                && !card.AdvanceTime.Disabled; click++)
                                await Click(card.AdvanceTime);
                            NeedMapUi(Countdown() is int && (Countdown() <= 45 || card.Clock.Text.Contains(middleRate, StringComparison.Ordinal)),
                                $"el reloj no aplicó el ritmo de espera o el contador dejó de verse: {card.Clock.Text} / {Countdown()}");
                            for (int frames = 0; frames < 2400 && Countdown() > 45; frames += 3)
                                await MapUiFrames(tree, 3);
                            GD.Print($"LUNARSTOCKDEPARTURE WAIT {prefix} countdown={Countdown()} rate={card.Clock.Text.Replace('\n', '|')}");
                            NeedMapUi(Countdown() is > 1 and <= 45,
                                $"el contador no alcanzó un momento legible y vigente en el plazo: {Countdown()}");
                            await Click(card.RealTime);
                            string normalRate = es ? "Ritmo aplicado: ×1" : "Applied rate: ×1";
                            NeedMapUi(card.Clock.Text.EndsWith(normalRate, StringComparison.Ordinal),
                                "no se recuperó el tiempo real antes de los mandos manuales");
                            await Near(false);
                        }
                        NeedMapUi(Countdown() is >= 0 and <= 45 && reference.Bearing.IsVisibleInTree(),
                            "no volvió la referencia vigente a tiempo real");

                        await Capture(prefix + "-stock-departure-aligned");

                        stop = "monitor-visible-alignment-at-real-time";
                        int? startCountdown = Countdown();
                        var timer = System.Diagnostics.Stopwatch.StartNew();
                        int waitFrames = 0;
                        int correctionsAfterWait = 0;
                        // Near the displayed event, the only reason to move either turn
                        // input again is the label saying the alignment was lost.
                        while (waitFrames < 3600 && Countdown() > 1)
                        {
                            if (Countdown() <= 20 && reference.Alignment.Text == lostLabel)
                            {
                                NeedMapUi(correctionsAfterWait < 3, "la alineación no se sostuvo tras tres avisos visibles");
                                correctionsAfterWait++;
                                GD.Print($"LUNARSTOCKDEPARTURE LOST {prefix} countdown={Countdown()} correction={correctionsAfterWait} cue={reference.Alignment.Text}");
                                stop = "recover-visible-alignment";
                                if (fineButton.Text == fineOff)
                                {
                                    NeedMapUi(fineButton.IsVisibleInTree() && !fineButton.Disabled,
                                        "el giro fino no está disponible en la maniobra manual");
                                    await MapUiClick(tree, fineButton.GetGlobalRect().GetCenter());
                                    await DrawFrames();
                                    NeedMapUi(fineButton.Text == fineOn && manual.ReadHeld() is null,
                                        "activar giro fino no dejó libre el mando");
                                }
                                await AlignFromRendered(fine: true);
                                stop = "monitor-visible-alignment-at-real-time";
                            }
                            await MapUiFrames(tree, 6);
                            waitFrames += 6;
                        }
                        GD.Print($"LUNARSTOCKDEPARTURE REALTIME {prefix} from={startCountdown} to={Countdown()} frames={waitFrames} wallS={timer.Elapsed.TotalSeconds:F2} recovered={correctionsAfterWait} cue={reference.Alignment.Text}");
                        NeedMapUi(Countdown() is >= 0 and <= 1 && Aligned(),
                            "no coincidieron la referencia vigente, la estabilidad y el contador visible");

                        stop = "get-actual-escape";
                        GD.Print($"LUNARSTOCKDEPARTURE ACTION {prefix} countdown={Countdown()} alignment={reference.Alignment.Text} giro={manual.TurnReadout} fino={fineButton.Text}");
                        await SetThrust(PracticeManualCommand.More, 100);
                        await Near(true);
                        // Exit the proposal editor: monitor the ordinary forecast, not the hypothetical result.
                        await Click(card.PreviewClear);
                        for (int frames = 0; frames < 1800 && !ShowsActualEscape(); frames += 15)
                            await MapUiFrames(tree, 15);
                        bool actualEscape = ShowsActualEscape();
                        await Near(false);
                        await SetThrust(PracticeManualCommand.Less, 0);
                        await Near(true);
                        NeedMapUi(actualEscape && ShowsActualEscape(),
                            $"no apareció Escape a Tierra en la traza real: {card.Forecast.Text}");
                        await Capture(prefix + "-stock-departure-escape");

                        stop = "observe-body-transition";
                        string transferRate = es ? "Ritmo aplicado: ×2500" : "Applied rate: ×2500";
                        for (int click = 0; click < 13 && !ReadsEarth()
                            && !card.Clock.Text.Contains(transferRate, StringComparison.Ordinal) && !card.AdvanceTime.Disabled; click++)
                            await Click(card.AdvanceTime);
                        for (int frames = 0; frames < 1200 && !ReadsEarth(); frames += 15)
                            await MapUiFrames(tree, 15);
                        bool shownEarth = ReadsEarth();
                        await Click(card.RealTime);
                        await Capture(prefix + "-stock-departure-body");
                        NeedMapUi(shownEarth && ReferenceEquals(flight, scene._sim)
                            && flight.CurrentBody.CodeName == "Earth" && flight.Time > time
                            && flight.Vessel.FuelMass < fuel && flight.Throttle == 0
                            && scene.Warp.Index == rate && flight.Warp.Index == appliedRate
                            && scene._burnPilot is null && scene._transferPilot is null,
                            "faltó transición física de la misma nave o se perdieron los mandos normales");
                        GD.Print($"LUNARSTOCKDEPARTURE OK {prefix} actualEscape=True actualEarth=True sameFlight=True usedFuel=True noPilot=True");
                    }
                    catch
                    {
                        GD.Print($"LUNARSTOCKDEPARTURE STOP {prefix} step={stop} countdown={Countdown()?.ToString() ?? "missing"} turn={manual.TurnReadout} alignment={reference.Alignment.Text} clock={card.Clock.Text.Replace('\n', '|')} forecast={card.Forecast.Text.Replace('\n', '|')} next={ReadProposed()} fuelChanged={flight.Vessel.FuelMass < fuel}");
                        await Capture(prefix + "-stock-departure-stop");
                        throw;
                    }
                    finally
                    {
                        await Release();
                        scene.SetProcess(false);
                    }

                    bool ShowsActualEscape() => card.Forecast.Text.StartsWith(escape, StringComparison.Ordinal);
                    bool ReadsEarth() => browser.Surface.FindChildren("*", "Label", true, false).OfType<Label>()
                        .Any(label => label.IsVisibleInTree() && label.Text.Contains(earthBody, StringComparison.Ordinal));

                    int? Countdown()
                    {
                        foreach (var label in scene._hud.FindChildren("*", "Label", true, false).OfType<Label>())
                        {
                            if (!label.IsVisibleInTree()) continue;
                            var value = secondsText.Match(label.Text);
                            if (value.Success && int.TryParse(value.Groups[1].Value, out int seen))
                                return seen;
                        }
                        return null;
                    }

                    async Task AlignFromRendered(bool fine)
                    {
                        for (int attempt = 0; attempt < 6 && !Aligned(); attempt++)
                        {
                            NeedMapUi(Countdown() > 1 && reference.Bearing.IsVisibleInTree(),
                                "la propuesta venció antes de poder igualar las flechas");
                            await BrakeVisible();
                            var (nose, proposed) = ReadArrows();
                            float gap = Gap(nose, proposed);
                            if (gap >= 11 || reference.Alignment.Text != alignedLabel)
                            {
                                await Hold(nose.Cross(proposed) < 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                                int frames = fine ? Math.Clamp((int)(18 * Math.Sqrt(gap)), 16, 125)
                                    : Math.Clamp((int)(10 * Math.Sqrt(gap)), 20, 92);
                                await MapUiFrames(tree, frames);
                                await Release();
                                await BrakeVisible();
                            }
                            await MapUiFrames(tree, 18);
                        }
                        NeedMapUi(Aligned(), "los mandos no dejaron el morro alineado y liberado para continuar");
                    }

                    int? DriftDirection(string readout)
                    {
                        if (readout.EndsWith("→", StringComparison.Ordinal) || readout.Contains("↻", StringComparison.Ordinal))
                            return 1;
                        if (readout.EndsWith("←", StringComparison.Ordinal) || readout.Contains("↺", StringComparison.Ordinal))
                            return -1;
                        return null;
                    }

                    async Task BrakeVisible()
                    {
                        if (DriftDirection(manual.TurnReadout) is not int sign)
                            return;
                        await Hold(sign > 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                        for (int tick = 0; tick < 240 && DriftDirection(manual.ActiveMotionReadout) == sign; tick++)
                            await MapUiFrames(tree, 1);
                        await Release();
                    }

                    bool Aligned()
                    {
                        if (!reference.Bearing.IsVisibleInTree() || reference.Alignment.Text != alignedLabel
                            || !(manual.TurnReadout.Contains(stopped, StringComparison.Ordinal)
                                || manual.TurnReadout.Contains(slow, StringComparison.Ordinal)))
                            return false;
                        var (nose, goal) = ReadArrows();
                        return Gap(nose, goal) < 11;
                    }

                    float Gap(Vector2 nose, Vector2 goal)
                        => Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(nose.Dot(goal), -1f, 1f)));

                    (Vector2, Vector2) ReadArrows()
                    {
                        Image image = tree.Root.GetTexture().GetImage();
                        Rect2 rect = reference.Bearing.GetGlobalRect();
                        return (Read(0.25f, 239, 246, 219), Read(0.75f, 174, 221, 239));
                        Vector2 Read(float column, int r, int g, int b)
                        {
                            Vector2 center = rect.Position + new Vector2(rect.Size.X * column, rect.Size.Y / 2);
                            Vector2 total = Vector2.Zero;
                            int count = 0;
                            for (int row = (int)center.Y - 19; row <= (int)center.Y + 19; row++)
                            for (int col = (int)center.X - 19; col <= (int)center.X + 19; col++)
                            {
                                Color pixel = image.GetPixel(col, row);
                                if (Math.Abs(pixel.R * 255 - r) <= 2 && Math.Abs(pixel.G * 255 - g) <= 2
                                    && Math.Abs(pixel.B * 255 - b) <= 2)
                                {
                                    total += new Vector2(col, row) - center;
                                    count++;
                                }
                            }
                            NeedMapUi(count >= 8 && total.LengthSquared() > 25, "no se distinguen ambas flechas en vuelo");
                            return total.Normalized();
                        }
                    }

                    async Task SetThrust(PracticeManualCommand command, int target)
                    {
                        await Hold(command);
                        for (int frame = 0; frame < 110 && !AtLevel(); frame++)
                            await MapUiFrames(tree, 1);
                        await Release();
                        NeedMapUi(AtLevel(), $"no se alcanzó el empuje visible pedido: {manual.ThrustReadout}");
                        bool AtLevel()
                        {
                            var value = thrustText.Match(manual.ThrustReadout);
                            return value.Success && int.TryParse(value.Groups[1].Value, out int seen)
                                && (command == PracticeManualCommand.More ? seen >= target : seen <= target);
                        }
                    }

                    async Task Hold(PracticeManualCommand command)
                    {
                        Button button = manual.ButtonFor(command);
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, "el mando manual no está visible");
                        Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                        MapUiMouse(point, true);
                        heldAt = point;
                        Input.FlushBufferedEvents();
                    }

                    async Task Release()
                    {
                        if (heldAt is not Vector2 point)
                            return;
                        MapUiMouse(point, false);
                        heldAt = null;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 3);
                    }
                }

                async Task VerifyFlightHandoff(string scenario)
                {
                    var reference = browser.LunarDeparture;
                    await Near(false);
                    NeedMapUi(reference.IsVisibleInTree() && reference.Bearing.IsVisibleInTree()
                        && reference.Heading.Text == (es ? "REGRESO · PROPUESTA SIN APLICAR" : "RETURN · PREVIEW NOT APPLIED")
                        && tree.Root.GetVisibleRect().Encloses(reference.GetGlobalRect()),
                        "la referencia lunar activa no cabe o no se ve desde los mandos");
                    RequireUnchanged();
                    await Capture(prefix + "-lunar-flight-reference-" + scenario);
                    RequireArrows();
                    if (scenario == "switch")
                    {
                        C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
                        await DrawFrames();
                        NeedMapUi(second is not null && ReferenceEquals(scene._sim, second)
                            && !reference.IsVisibleInTree(), "la referencia pasó a la otra nave");
                        C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
                        await DrawFrames();
                        RequireUnchanged();
                        NeedMapUi(!reference.IsVisibleInTree(), "volvió una referencia de un nodo ya descartado");
                    }
                    else if (scenario == "fine")
                    {
                        await VerifyFineTurn(reference);
                        return;
                    }
                    else if (scenario is "neutral" or "residual" or "pointer")
                    {
                        await VerifySlowTurn(reference, scenario);
                        return;
                    }
                    else if (scenario == "alignment")
                    {
                        await VerifyLiveAlignment(reference);
                        return;
                    }
                    else
                    {
                        await Near(true);
                        scene.SetProcess(true);
                        try
                        {
                            string expired = es ? "nodo vencido" : "node expired";
                            for (int click = 0; click < 8 && ReadProposed() != expired && !card.AdvanceTime.Disabled; click++)
                                await Click(card.AdvanceTime);
                            for (int frames = 0; frames < 900 && ReadProposed() != expired; frames += 15)
                                await MapUiFrames(tree, 15);
                            NeedMapUi(ReadProposed() == expired && flight.Time > time,
                                $"el reloj normal no alcanzó el vencimiento del nodo: {card.Proposal.Text} / {card.Clock.Text}");
                            await Click(card.RealTime);
                            await Near(false);
                            NeedMapUi(ReferenceEquals(scene._sim, flight) && ReferenceEquals(body, flight.CurrentBody)
                                && reference.IsVisibleInTree() && !reference.Bearing.IsVisibleInTree()
                                && reference.Alignment.Text == (es ? "Propuesta vencida. Revisa el mapa." : "Preview expired. Check the map.")
                                && tree.Root.GetVisibleRect().Encloses(reference.GetGlobalRect())
                                && flight.Vessel.FuelMass == fuel && flight.Throttle == throttle
                                && scene._burnPilot is null && scene._transferPilot is null
                                && scene.Warp.Index == rate && flight.Warp.Index == appliedRate,
                                "la propuesta vencida no se distinguió o cambió el modo de vuelo");
                            if (System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_ALIGNMENT_STATE") == "1")
                            {
                                await Capture(prefix + "-lunar-alignment-expired");
                                GD.Print($"LUNARALIGNMENT OK {prefix} expiry=True noThrust=True");
                            }
                        }
                        finally
                        {
                            scene.SetProcess(false);
                        }
                    }
                    GD.Print($"LUNARFLIGHTREFERENCE OK {prefix} {scenario} visible=True arrows=True previewNoEffects=True disappearance=True");

                    void RequireArrows()
                    {
                        var image = tree.Root.GetTexture().GetImage();
                        var rect = reference.Bearing.GetGlobalRect();
                        NeedMapUi(CountInk(0.25f, 239, 246, 219) >= 8 && CountInk(0.75f, 174, 221, 239) >= 8,
                            "faltan flechas de morro sólido y de propuesta discontinua en la imagen");
                        int CountInk(float fraction, int red, int green, int blue)
                        {
                            Vector2 pivot = rect.Position + new Vector2(rect.Size.X * fraction, rect.Size.Y / 2);
                            int count = 0;
                            for (int row = (int)pivot.Y - 19; row <= (int)pivot.Y + 19; row++)
                            for (int col = (int)pivot.X - 19; col <= (int)pivot.X + 19; col++)
                            {
                                Color pixel = image.GetPixel(col, row);
                                if (Math.Abs(pixel.R * 255 - red) <= 2 && Math.Abs(pixel.G * 255 - green) <= 2
                                    && Math.Abs(pixel.B * 255 - blue) <= 2)
                                    count++;
                            }
                            return count;
                        }
                    }
                }

                async Task VerifyFineTurn(PracticeLunarDeparturePanel reference)
                {
                    var manual = browser.ManualControls;
                    var toggle = manual.FineTurnButton;
                    string off = es ? "Giro fino: no" : "Fine turn: off";
                    string on = es ? "Giro fino: sí" : "Fine turn: on";
                    string aligned = es ? "Morro alineado con la propuesta." : "Nose aligned with the preview.";
                    string held = es ? "Mando de giro activo." : "Turn input held.";
                    Vector2? pressedAt = null;
                    NeedMapUi(toggle.IsVisibleInTree() && toggle.Text == off
                        && tree.Root.GetVisibleRect().Encloses(manual.GetGlobalRect()),
                        "el modo normal no era el inicial o no cabía el control");
                    scene.SetProcess(true);
                    try
                    {
                        var (initial, targetArrow) = Arrows();
                        await Hold(initial.Cross(targetArrow) < 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                        NeedMapUi(Math.Abs(flight.TurnAxis) == 1 && manual.TurnReadout == held,
                            "el mando normal no conservó exactamente su entrada");
                        await MapUiFrames(tree, 44);
                        await Release();
                        NeedMapUi(flight.TurnAxis == 0, "soltar dejó el mando normal pulsado");

                        await Toggle();
                        NeedMapUi(toggle.Text == on && flight.TurnAxis == 0 && manual.ReadHeld() is null, "activar Fino movió el mando");
                        await Capture(prefix + "-lunar-fine-turn-armed");
                        var fineDirection = DriftDirection(manual.TurnReadout) ?? 1;
                        await Hold(fineDirection > 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                        double fineAxis = Math.Abs(flight.TurnAxis);
                        NeedMapUi(fineAxis > 0 && fineAxis < 1 && manual.TurnReadout == held,
                            "el modo Fino no limitó la misma entrada mantenida");
                        await Release();
                        NeedMapUi(flight.TurnAxis == 0, "soltar dejó el mando fino pulsado");

                        bool sustained = false;
                        int corrections = 0;
                        for (; corrections < 10 && !sustained; corrections++)
                        {
                            await BrakeVisible();
                            var (nose, goal) = Arrows();
                            if (reference.Alignment.Text != aligned || Gap(nose, goal) >= 11)
                            {
                                await Hold(nose.Cross(goal) < 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                                await MapUiFrames(tree, Math.Clamp((int)(18 * Math.Sqrt(Gap(nose, goal))), 16, 125));
                                await Release();
                                await BrakeVisible();
                            }
                            if (reference.Alignment.Text != aligned)
                                continue;
                            sustained = true;
                            // Keep the original alignment threshold throughout two game seconds after release.
                            for (int frames = 0; frames < 120; frames++)
                            {
                                await MapUiFrames(tree, 1);
                                if (reference.Alignment.Text != aligned || !reference.Bearing.IsVisibleInTree())
                                {
                                    sustained = false;
                                    break;
                                }
                                if (frames % 12 == 0)
                                {
                                    var (a, z) = Arrows();
                                    if (Gap(a, z) >= 11) { sustained = false; break; }
                                }
                            }
                        }
                        GD.Print($"LUNARFINETURN ALIGN {prefix} sustained={sustained} corrections={corrections} fineAxis={fineAxis:F2} text={manual.TurnReadout}");
                        NeedMapUi(sustained && flight.TurnAxis == 0 && flight.Throttle == throttle
                            && flight.Vessel.FuelMass == fuel && flight.Warp.Index == appliedRate
                            && scene.Warp.Index == rate && ReferenceEquals(flight, scene._sim)
                            && scene._burnPilot is null && scene._transferPilot is null,
                            "no se sostuvo la alineación visible dentro del margen anterior sin empuje");
                        await Capture(prefix + "-lunar-fine-turn-sustained");

                        await Hold(PracticeManualCommand.Right);
                        manual.Notification((int)Node.NotificationApplicationFocusOut);
                        await MapUiFrames(tree, 2);
                        NeedMapUi(flight.TurnAxis == 0 && manual.ReadHeld() is null && toggle.Text == off,
                            "el foco dejó giro fino pulsado");
                        await Release();
                        await Toggle();
                        await Near(true);
                        await Near(false);
                        NeedMapUi(manual.ReadHeld() is null && flight.TurnAxis == 0
                            && toggle.IsVisibleInTree() && toggle.Text == off,
                            "abrir y cerrar el mapa no canceló el modo fino");
                        await Toggle();
                        await Hold(PracticeManualCommand.Right);
                        C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
                        await DrawFrames();
                        NeedMapUi(second is not null && ReferenceEquals(scene._sim, second)
                            && second.TurnAxis == 0 && flight.TurnAxis == 0
                            && !toggle.IsVisibleInTree() && manual.ReadHeld() is null,
                            "el giro fino o la pulsación cruzaron a otra nave");
                        await Release();
                        GD.Print($"LUNARFINETURN OK {prefix} normal=True toggleOnly=True sustained=True release=True map=True focus=True switched=True noThrust=True");
                    }
                    finally
                    {
                        await Release();
                        scene.SetProcess(false);
                    }

                    async Task Toggle()
                    {
                        NeedMapUi(toggle.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(toggle.GetGlobalRect()),
                            "el botón de giro fino no está al alcance");
                        await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                        await DrawFrames();
                    }

                    float Gap(Vector2 a, Vector2 z) => Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(a.Dot(z), -1f, 1f)));

                    int? DriftDirection(string readout)
                    {
                        if (readout.EndsWith("→", StringComparison.Ordinal) || readout.Contains("↻", StringComparison.Ordinal)) return 1;
                        if (readout.EndsWith("←", StringComparison.Ordinal) || readout.Contains("↺", StringComparison.Ordinal)) return -1;
                        return null;
                    }

                    async Task BrakeVisible()
                    {
                        if (DriftDirection(manual.TurnReadout) is not int sign) return;
                        await Hold(sign > 0 ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                        for (int tick = 0; tick < 240 && DriftDirection(manual.ActiveMotionReadout) == sign; tick++)
                            await MapUiFrames(tree, 1);
                        await Release();
                    }

                    (Vector2, Vector2) Arrows()
                    {
                        Image image = tree.Root.GetTexture().GetImage();
                        Rect2 rect = reference.Bearing.GetGlobalRect();
                        return (Read(0.25f, 239, 246, 219), Read(0.75f, 174, 221, 239));
                        Vector2 Read(float x, int red, int green, int blue)
                        {
                            Vector2 center = rect.Position + new Vector2(rect.Size.X * x, rect.Size.Y / 2);
                            Vector2 total = Vector2.Zero;
                            for (int i = (int)center.Y - 19; i <= (int)center.Y + 19; i++)
                            for (int j = (int)center.X - 19; j <= (int)center.X + 19; j++)
                            {
                                Color pixel = image.GetPixel(j, i);
                                if (Math.Abs(pixel.R * 255 - red) <= 2 && Math.Abs(pixel.G * 255 - green) <= 2
                                    && Math.Abs(pixel.B * 255 - blue) <= 2)
                                    total += new Vector2(j, i) - center;
                            }
                            NeedMapUi(total.LengthSquared() > 25, "no se distinguieron las flechas en el cuadro");
                            return total.Normalized();
                        }
                    }

                    async Task Hold(PracticeManualCommand command)
                    {
                        Button button = manual.ButtonFor(command);
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, "mando de giro no visible");
                        Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                        MapUiMouse(point, true);
                        pressedAt = point;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                    }

                    async Task Release()
                    {
                        if (pressedAt is not Vector2 at) return;
                        MapUiMouse(at, false);
                        pressedAt = null;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 3);
                    }
                }

                async Task VerifySlowTurn(PracticeLunarDeparturePanel reference, string scenario)
                {
                    var manual = browser.ManualControls;
                    string stopped = es ? "giro detenido" : "turn stopped";
                    string slow = es ? "giro lento" : "slow turn";
                    string held = es ? "Mando de giro activo." : "Turn input held.";
                    bool IsShown(string word) => manual.ThrustReadout.Contains(word, StringComparison.Ordinal)
                        && manual.IsVisibleInTree() && tree.Root.GetVisibleRect().Encloses(manual.GetGlobalRect())
                        && reference.Alignment.IsVisibleInTree() && reference.Bearing.IsVisibleInTree()
                        && tree.Root.GetVisibleRect().Encloses(reference.GetGlobalRect());

                    string capture = prefix + "-lunar-slow-turn-" + scenario;
                    if (scenario is "neutral" or "residual")
                    {
                        string expected = scenario == "neutral" ? stopped : slow + " ↻";
                        NeedMapUi(IsShown(expected) && !manual.ThrustReadout.Contains(scenario == "neutral" ? slow : stopped, StringComparison.Ordinal),
                            $"el indicador visible no distinguió {scenario}: {manual.ThrustReadout.Replace('\n', '|')}");
                        await Capture(capture + "-diagnostic");
                        RequireUnchanged();
                        GD.Print($"LUNARSLOWTURN OK {prefix} {scenario} shown=True unchanged=True noThrust=True");
                        return;
                    }

                    NeedMapUi(IsShown(stopped), "el control normal no partió con el giro detenido indicado");
                    Vector2? pressedAt = null;
                    scene.SetProcess(true);
                    try
                    {
                        await Hold(PracticeManualCommand.Right);
                        await MapUiFrames(tree, 40);
                        NeedMapUi(manual.TurnReadout == held, "la pulsación no conservó la acción de giro");
                        await Release();
                        string released = manual.TurnReadout;
                        NeedMapUi(!released.Contains(held, StringComparison.Ordinal) && !IsShown(stopped),
                            $"el indicador no leyó el giro al soltar: {released}");
                        bool counterRight = released.EndsWith("→", StringComparison.Ordinal)
                            || released.Contains("↻", StringComparison.Ordinal);
                        NeedMapUi(counterRight || released.EndsWith("←", StringComparison.Ordinal)
                            || released.Contains("↺", StringComparison.Ordinal),
                            "el giro tras soltar no mostró su sentido");
                        await Hold(counterRight ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                        for (int frames = 0; frames < 125 && !IsShown(slow) && !IsShown(stopped); frames++)
                            await MapUiFrames(tree, 1);
                        await Release();
                        bool settled = IsShown(stopped);
                        bool sawSlow = IsShown(slow);
                        await Capture(capture + "-diagnostic");
                        NeedMapUi(ReferenceEquals(flight, scene._sim) && flight.CurrentBody == body
                            && flight.Throttle == throttle && flight.Vessel.FuelMass == fuel
                            && scene.Warp.Index == rate && flight.Warp.Index == appliedRate
                            && scene._burnPilot is null && scene._transferPilot is null,
                            "la prueba de giro cambió combustible, ritmo o modo de vuelo");
                        GD.Print($"LUNARSLOWTURN OK {prefix} pointer heldReleased=True noThrust=True slowObserved={sawSlow} exactStopObserved={settled} display={manual.ThrustReadout.Replace('\n', '|')}");
                    }
                    finally
                    {
                        await Release();
                        scene.SetProcess(false);
                    }

                    async Task Hold(PracticeManualCommand command)
                    {
                        Button button = manual.ButtonFor(command);
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, "el mando de ratón no estaba disponible");
                        Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                        MapUiMouse(point, true);
                        pressedAt = point;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                    }

                    async Task Release()
                    {
                        if (pressedAt is not Vector2 at) return;
                        MapUiMouse(at, false);
                        pressedAt = null;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 3);
                    }
                }

                async Task VerifyLiveAlignment(PracticeLunarDeparturePanel reference)
                {
                    var manual = browser.ManualControls;
                    string steady = es ? "nave estable" : "steady";
                    string almost = es ? "giro casi quieto" : "turn nearly stopped";
                    string aligned = es ? "Morro alineado con la propuesta." : "Nose aligned with the preview.";
                    string lost = es ? "Se perdió la alineación del morro." : "Nose alignment lost.";
                    Vector2? heldAt = null;
                    scene.SetProcess(true);
                    try
                    {
                        for (int attempt = 0; attempt < 6
                            && !(reference.Alignment.Text == aligned && IsSteady()); attempt++)
                        {
                            var (nose, goal) = Arrows();
                            bool right = nose.Cross(goal) < 0;
                            await Hold(right ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                            float gap = Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(nose.Dot(goal), -1f, 1f)));
                            int frames = Math.Clamp((int)(10 * Math.Sqrt(gap)), 20, 92);
                            await MapUiFrames(tree, frames);
                            await Release();
                            await Brake();
                            await MapUiFrames(tree, 18);
                        }
                        NeedMapUi(IsSteady() && reference.Alignment.Text == aligned && Fits(),
                            $"no se confirmó alineación visible con giro estable: {reference.Alignment.Text} / {manual.TurnReadout}");
                        await Capture(prefix + "-lunar-alignment-aligned");

                        await Hold(PracticeManualCommand.Left);
                        for (int ticks = 0; ticks < 150 && reference.Alignment.Text != lost; ticks++)
                            await MapUiFrames(tree, 1);
                        await Release();
                        await Brake();
                        await MapUiFrames(tree, 18);
                        NeedMapUi(IsSteady() && reference.Alignment.Text == lost && Fits()
                            && ReferenceEquals(flight, scene._sim) && flight.CurrentBody == body
                            && flight.Vessel.FuelMass == fuel && flight.Throttle == throttle
                            && flight.Warp.Index == appliedRate && scene.Warp.Index == rate
                            && scene._burnPilot is null && scene._transferPilot is null,
                            $"la interfaz no separó morro y giro, o tocó el vuelo: {reference.Alignment.Text} / {manual.TurnReadout}");
                        await Capture(prefix + "-lunar-alignment-lost");
                        GD.Print($"LUNARALIGNMENT OK {prefix} aligned=True lostWhileSteady=True noThrust=True");
                    }
                    finally
                    {
                        await Release();
                        scene.SetProcess(false);
                    }

                    bool IsSteady() => manual.TurnReadout.Contains(steady, StringComparison.Ordinal);
                    bool Fits() => reference.Alignment.IsVisibleInTree()
                        && tree.Root.GetVisibleRect().Encloses(reference.GetGlobalRect())
                        && reference.GetGlobalRect().Encloses(reference.Alignment.GetGlobalRect());

                    async Task Brake()
                    {
                        for (int brake = 0; brake < 3 && !IsSteady(); brake++)
                        {
                            string text = manual.TurnReadout;
                            NeedMapUi(text.EndsWith("→", StringComparison.Ordinal) || text.EndsWith("←", StringComparison.Ordinal),
                                "no hay indicación visible del giro residual");
                            await Hold(text.EndsWith("→", StringComparison.Ordinal)
                                ? PracticeManualCommand.Right : PracticeManualCommand.Left);
                            for (int i = 0; i < 110 && manual.ActiveMotionReadout != almost; i++)
                                await MapUiFrames(tree, 1);
                            await Release();
                        }
                    }

                    (Vector2, Vector2) Arrows()
                    {
                        NeedMapUi(reference.Bearing.IsVisibleInTree(), "la referencia dejó de verse");
                        Image image = tree.Root.GetTexture().GetImage();
                        Rect2 r = reference.Bearing.GetGlobalRect();
                        return (Read(0.25f, 239, 246, 219), Read(0.75f, 174, 221, 239));
                        Vector2 Read(float x, int red, int green, int blue)
                        {
                            Vector2 center = r.Position + new Vector2(r.Size.X * x, r.Size.Y / 2);
                            Vector2 total = Vector2.Zero;
                            for (int i = (int)center.Y - 19; i <= (int)center.Y + 19; i++)
                            for (int j = (int)center.X - 19; j <= (int)center.X + 19; j++)
                            {
                                Color pixel = image.GetPixel(j, i);
                                if (Math.Abs(pixel.R * 255 - red) <= 2 && Math.Abs(pixel.G * 255 - green) <= 2
                                    && Math.Abs(pixel.B * 255 - blue) <= 2)
                                    total += new Vector2(j, i) - center;
                            }
                            NeedMapUi(total.LengthSquared() > 25, "no se distinguieron las flechas en el cuadro");
                            return total.Normalized();
                        }
                    }

                    async Task Hold(PracticeManualCommand command)
                    {
                        Button button = manual.ButtonFor(command);
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, "mando de giro no visible");
                        Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 2);
                        MapUiMouse(point, true);
                        heldAt = point;
                        Input.FlushBufferedEvents();
                    }

                    async Task Release()
                    {
                        if (heldAt is not Vector2 at) return;
                        MapUiMouse(at, false);
                        heldAt = null;
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 3);
                    }
                }

                string ReadActual() => card.Proposal.Text.Split('\n')[0];
                string ReadProposed() => card.Proposal.Text.Split('\n')
                    .SingleOrDefault(line => line.StartsWith(prefixLine, StringComparison.Ordinal))?[prefixLine.Length..] ?? "";
                bool viewportFits() => tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect())
                    && card.GetGlobalRect().Encloses(card.Proposal.GetGlobalRect());
                void RequireUnchanged() => NeedMapUi(ReferenceEquals(flight, scene._sim)
                    && ReferenceEquals(body, flight.CurrentBody) && scene._target == target
                    && flight.RigidBody.Position == position && flight.RigidBody.Velocity == velocity
                    && flight.Time == time && flight.Vessel.FuelMass == fuel && flight.Throttle == throttle
                    && scene.Warp.Index == rate && flight.Warp.Index == appliedRate
                    && scene._burnPilot is null && scene._transferPilot is null,
                    "la vista previa alteró nave, trayectoria, combustible, reloj, objetivo o piloto");
                async Task Click(Button button)
                {
                    NeedMapUi(button.IsVisibleInTree() && !button.Disabled && viewportFits(), "no se puede pulsar la vista previa dentro del mapa");
                    await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                    await DrawFrames();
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
                if (System.Environment.GetEnvironmentVariable("ORS_CI_PRACTICE_ALIGNMENT") == "1"
                    && !name.Contains("-alignment-", StringComparison.Ordinal))
                    return;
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
                if (name.Contains("-patterns-", StringComparison.Ordinal))
                {
                    var r = scene._mapBrowser.RouteLegend.GetGlobalRect();
                    NeedMapUi(r.Size.X >= 240 && r.Size.Y >= 40, "la clave de trazos no cabe");
                    int y = (int)r.Position.Y + 23;
                    int x = (int)r.Position.X;
                    int step = (int)(r.Size.X / 3);
                    bool InkAt(int key, int offset)
                    {
                        Color pixel = image.GetPixel(x + key * step + offset, y);
                        return pixel.R * 0.21 + pixel.G * 0.72 + pixel.B * 0.07 > 0.49;
                    }
                    NeedMapUi(InkAt(0, 4) && InkAt(0, 14) && InkAt(0, 22)
                        && InkAt(1, 4) && !InkAt(1, 14) && InkAt(1, 22)
                        && InkAt(2, 4) && !InkAt(2, 14) && InkAt(2, 18) && !InkAt(2, 22),
                        "las tres muestras no se distinguen en la luminancia renderizada");
                    var bounds = r.Grow(3);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de patrones");
                }
                if (name.Contains("-approach-", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.EarthApproach.GetGlobalRect().Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de aproximación");
                }
                if (name.Contains("-stage-", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.StageControls.GetGlobalRect().Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de separación");
                }
                if (name.Contains("-clock-", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.PracticeCard.GetGlobalRect().Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de tiempo");
                }
                if (name.Contains("-chutes-", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.Parachutes.GetGlobalRect().Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de paracaídas");
                }
                if (name.EndsWith("-manual", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.ToggleButton.GetGlobalRect()
                        .Merge(scene._mapBrowser.ManualControls.GetGlobalRect()).Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de mando manual");
                }
                if (name.EndsWith("-liftoff", StringComparison.Ordinal))
                {
                    var bounds = scene._mapBrowser.ToggleButton.GetGlobalRect().Merge(scene._mapBrowser.LiftoffButton.GetGlobalRect()).Grow(4);
                    var crop = image.GetRegion(new Rect2I((int)bounds.Position.X, (int)bounds.Position.Y, (int)bounds.Size.X, (int)bounds.Size.Y));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-panel-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de despegue");
                }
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
                if (name.Contains("-heading-", StringComparison.Ordinal))
                {
                    Vector2I c = image.GetSize() / 2;
                    var crop = image.GetRegion(new Rect2I(c.X - 46, c.Y - 46, 92, 92));
                    NeedMapUi(crop.SavePng(Path.Combine(screenDir!, name + "-arrow-preview.png")) == Error.Ok,
                        "no se pudo guardar el recorte de orientación");
                }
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
