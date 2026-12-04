using System;
using System.Collections.Generic;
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
            var tree = (SceneTree)Engine.GetMainLoop();
            if (System.Environment.GetEnvironmentVariable("ORS_CI_ATLAS_RUN_STATE") is string atlasState)
            {
                Editor.C22ValidateProfile(fresh: atlasState == "fresh");
                await MapUiFrames(tree, 4);
                var atlasScene = tree.CurrentScene as Main ?? throw new InvalidOperationException("falta escena Atlas");
                await atlasScene.VerifyAtlasTurnHint(atlasState);
                tree.Quit(0);
                return;
            }
            Editor.C22ValidateProfile(fresh: true);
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
            string? controlTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_CONTROL_TRIAL");
            bool compareControls = controlTrial is "traditional" or "atlas";
            NeedMapUi(controlTrial is null || compareControls, "rama desconocida de comparación lunar");
            var viewports = compareControls ? new[] { new Vector2I(1280, 720) }
                : new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) };
            foreach (var size in viewports)
            {
                tree.Root.ContentScaleSize = size;
                if (rendered)
                    tree.Root.Size = size;
                await MapUiFrames(tree, 5);
                NeedMapUi(scene.GetViewport().GetVisibleRect().Size == new Vector2(size.X, size.Y),
                    $"no se aplicó el viewport de {size.X}×{size.Y}: {scene.GetViewport().GetVisibleRect().Size}");
                string prefix = size.Y == 720 ? "720p" : "1080p";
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
                if (System.Environment.GetEnvironmentVariable("ORS_CI_MAP_ENCOUNTER_EXPLANATION") == "1")
                {
                    await VerifyPractice(prefix, quiet);
                    GD.Print($"MAPENCOUNTEREXPLAINTST OK {prefix} selectedNegative=ES+EN encounter=ES+EN noFalseMarker=True unavailable=True");
                    continue;
                }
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
                bool atlasDeparture = continuous && (controlTrial == "atlas"
                    || (!compareControls && System.Environment.GetEnvironmentVariable("ORS_CI_ATLAS_PROTECTED_DEPARTURE") == "1"));
                string atlasThrust = es ? "EMPUJE " : "THRUST ";
                var atlas = scene._atlasFlightDial;
                double startFuel = 0;
                string historyFile = System.IO.Path.Combine(GameFlow.UserDataDir, FlightCheckpointStore.HistoryFileName);
                FlightSimulator? startFlight = null;
                string missing = es ? "Sin cruce" : "No crossing";
                string escape = es ? "PRONÓSTICO · Escape a Tierra" : "FORECAST · Escape to Earth";
                string thrust = es ? "Empuje:" : "Thrust:";
                var panel = browser.ManualControls;
                Vector2? heldAt = null;
                bool freshPredictionTrial = controlTrial == "atlas"
                    && System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_FRESH_PREDICTION") == "1";
                bool verifyPostBurnRefresh = freshPredictionTrial
                    && System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_VERIFY_PREDICTION_FIX") == "1";
                string? drainTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_DRAIN_TRIAL");
                NeedMapUi(drainTrial is null || (atlasDeparture && drainTrial is "natural" or "reversed"),
                    "el banco de drenaje exige el mando Atlas y un orden conocido");
                bool shortReturnTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_SHORT_RETURN") == "1";
                NeedMapUi(!shortReturnTrial || drainTrial == "natural",
                    "el ensayo corto exige el punto protegido original, no el control invertido");
                bool lunarPlanningTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_VISIBLE_PLANNING") == "1";
                bool verifyFineResolution = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_FINE_RESOLUTION") == "1";
                NeedMapUi(!verifyFineResolution || lunarPlanningTrial,
                    "la resolución se comprueba dentro del recorrido visible");
                NeedMapUi(!lunarPlanningTrial || shortReturnTrial,
                    "la comparación de vista previa se ejecuta con el punto protegido original y el mismo pulso de control");
                bool completeTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_CONTINUOUS_RETURN") == "1";
                NeedMapUi(!completeTrial || (atlasDeparture && verifyFineResolution),
                    "el ensayo continuo exige la vista previa fina y el punto protegido de Atlas");
                bool surfaceTrial = System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_SURFACE_RETURN") == "1";
                NeedMapUi(!surfaceTrial || completeTrial, "la prueba desde superficie exige la puerta hasta agua");
                bool traditionalTrial = controlTrial == "traditional";
                if (traditionalTrial)
                {
                    // En el banco A/B se muestra el panel alternativo existente
                    // a la misma resolución, sin modificar la presentación normal.
                    atlas.SetProcess(false);
                    atlas.Hide();
                    scene._flightClock.SetProcess(false);
                    scene._flightClock.Hide();
                    scene.SetAtlasPresentation(false);
                }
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
                    startFuel = startFlight.Vessel.FuelMass;
                    TraceAtlas("checkpoint");
                    if (surfaceTrial)
                        await LiftFromLunarSurface(startFlight);
                    await Near(true);
                    if (!surfaceTrial)
                        scene.UpdatePrediction();
                    await DrawFrames();
                    NeedMapUi(card.IsVisibleInTree() && card.Forecast.Text.Contains(missing, StringComparison.Ordinal)
                        && card.Proposal.Text.Contains(es ? "Abre la vista previa de regreso." : "Open the return preview.", StringComparison.Ordinal)
                        && !scene._hud.MeasureTelemetry().Text.Contains(es ? "Práctica: " : "Practice: ", StringComparison.Ordinal),
                        $"Sin siguiente paso visible: {card.Forecast.Text}");
                    NeedMapUi(tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                        $"la explicación queda fuera: {card.GetGlobalRect()} vs {tree.Root.GetVisibleRect()}");
                    await Capture(prefix + "-lunar-next-no-crossing");
                    if (lunarPlanningTrial)
                        await CompareVisibleLunarPlanning();
                    if (completeTrial)
                        return;

                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    NeedMapUi(card.Clock.Text.Contains("×1", StringComparison.Ordinal), "Tiempo real no se reflejó en el reloj visible");
                    await Near(false);
                    if (atlasDeparture || compareControls)
                    {
                        scene.SetProcess(true);
                        await DrawFrames();
                        NeedMapUi(atlas.IsVisibleInTree() == atlasDeparture
                            && panel.IsVisibleInTree() != atlasDeparture,
                            "los mandos visibles no corresponden a la rama del ensayo");
                        await Capture(prefix + "-atlas-protected-before");
                    }
                    else
                    {
                        NeedMapUi(panel.IsVisibleInTree(), "no aparecieron mandos de giro y empuje");
                        scene.SetProcess(true);
                    }
                    TraceAtlas("before-thrust");
                    await HoldForReading(PracticeManualCommand.More, 100);
                    TraceAtlas("full-thrust");
                    await Capture(prefix + "-lunar-next-thrust-up");
                    if (drainTrial is not null)
                    {
                        await VerifyProtectedFuelDrain(drainTrial);
                        return;
                    }
                    await Near(true);

                    // Sólo la etiqueta visible puede cerrar esta espera: no se
                    // consultan conicas, fuerzas ni transiciones internas.
                    string firstEscape = string.Empty;
                    for (int frames = 0; frames < 1680 && !ReadyToCut(); frames += 30)
                    {
                        if ((atlasDeparture || compareControls) && firstEscape.Length == 0 && ShowsEscape())
                        {
                            firstEscape = card.Forecast.Text.Replace('\n', '|');
                            TraceAtlas($"first-forecast {firstEscape}");
                        }
                        if (compareControls && frames % 120 == 0)
                            TraceAtlas($"burn-frame={frames}");
                        await MapUiFrames(tree, 30);
                    }
                    string atStop = card.Forecast.Text.Replace('\n', '|');
                    bool observed = ReadyToCut();
                    double preCutCacheEpoch = scene._predictionTime;
                    if (freshPredictionTrial)
                        ObservePrediction("before-cut");
                    TraceAtlas($"before-cut ready={observed} forecast={atStop}");
                    await Near(false);
                    await HoldForReading(PracticeManualCommand.Less, 0);
                    if (freshPredictionTrial)
                        ObservePrediction("cut-in-flight");
                    await Capture(prefix + "-lunar-next-thrust-zero");
                    await Near(true);
                    if (freshPredictionTrial)
                    {
                        await VerifyPredictionWindow(preCutCacheEpoch);
                        return;
                    }
                    await Capture(prefix + "-lunar-next-result");
                    TraceAtlas($"after-cut ready={ReadyToCut()} forecast={card.Forecast.Text.Replace('\n', '|')}");
                    NeedMapUi(observed && ReadyToCut(),
                        $"no se confirmó el pronóstico de salida antes y después de cortar empuje: {atStop} / {card.Forecast.Text}");
                    if (continuous)
                        NeedMapUi(card.Proposal.Text.Contains(es ? "Escudo y paracaídas unidos" : "Shield and chutes attached",
                            StringComparison.Ordinal), "el mapa no confirmó protección disponible antes de avanzar");
                    GD.Print($"LUNARNEXTTST OK {prefix} mouseOnly=True thrustUp100=True thrustDown0=True uiOnlyAfterFixture=True escapeObserved={observed} visible={atStop}");
                    if (continuous || System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_RETURN_UI") == "1")
                        await FollowVisibleReturn();
                    if (compareControls)
                        TraceAtlas("result=arrived");
                }
                catch (InvalidOperationException failure) when (compareControls)
                {
                    TraceAtlas("result=failed reason=" + failure.Message.Replace('\n', '|'));
                    throw;
                }
                finally
                {
                    if (heldAt is Vector2 held)
                    {
                        MapUiMouse(held, false);
                        Input.FlushBufferedEvents();
                    }
                    scene.SetProcess(false);
                    if (traditionalTrial)
                    {
                        atlas.SetProcess(true);
                        scene._flightClock.SetProcess(true);
                    }
                    if (continuous && File.Exists(historyFile))
                        File.Delete(historyFile);
                    scene.ApplyLoadedFlight(new LoadedSave(new System.Collections.Generic.List<FlightSimulator> { restored },
                        scene._system, scene._world, null, 0, GameFlow.Tutorials));
                    LunarPracticeGuide.SetEnabled(false);
                    Localization.SetLanguage(oldLanguage);
                    await Near(false);
                }

                // El primer cruce cerca del límite del predictor no basta.
                // La prueba Atlas sólo acelera con el horizonte ya comprobado
                // en el trayecto anterior, leído de la tarjeta y no del motor físico.
                bool ReadyToCut()
                {
                    if (!ShowsEscape())
                        return false;
                    if (!atlasDeparture || compareControls)
                        return true;
                    string value = card.Forecast.Text.Split('\n').Skip(1).FirstOrDefault() ?? string.Empty;
                    var match = System.Text.RegularExpressions.Regex.Match(value, @"^(?:En|In) (?:(\d+) h )?(\d+) min ");
                    if (!match.Success || !int.TryParse(match.Groups[2].Value, out int minutes))
                        return false;
                    int hours = int.TryParse(match.Groups[1].Value, out int n) ? n : 0;
                    return hours <= 3 || (hours == 4 && minutes == 0);
                }

                void TraceAtlas(string detail)
                {
                    if ((!atlasDeparture && !compareControls) || screenDir is null)
                        return;
                    var flight = scene._sim;
                    var body = flight.RigidBody;
                    string state = FormattableString.Invariant(
                        $"t={flight.Time:R} body={flight.CurrentBody.CodeName} same={ReferenceEquals(startFlight, flight)} mode={flight.Mode} command={scene._throttle:R} throttle={flight.Throttle:R} turn={flight.TurnAxis:R} fuel={flight.Vessel.FuelMass:R} headingRad={body.Angle:R} spinRadSec={body.AngularVelocity:R} clockSel={scene.Warp.Speed:R} clockApplied={flight.Warp.Speed:R}");
                    string forecast = card.Forecast.Text.Replace('\n', '|');
                    File.AppendAllText(Path.Combine(screenDir, "atlas-protected-flight.txt"),
                        $"{prefix} arm={controlTrial ?? "atlas"} {detail} {state} forecastVisible={card.Forecast.IsVisibleInTree()} forecastText={forecast}{System.Environment.NewLine}");
                }

                int VisiblePreviewPrograde()
                {
                    string tag = es ? "Nodo en " : "Node in ";
                    foreach (var label in scene._hud.FindChildren("*", "Label", true, false).OfType<Label>())
                    {
                        if (!label.IsVisibleInTree())
                            continue;
                        foreach (string line in label.Text.Split('\n'))
                        {
                            if (!line.StartsWith(tag, StringComparison.Ordinal))
                                continue;
                            var value = System.Text.RegularExpressions.Regex.Match(line, @"prograde ([+-]?\d+)");
                            if (value.Success && int.TryParse(value.Groups[1].Value, out int seen))
                                return seen;
                        }
                    }
                    throw new InvalidOperationException("la telemetría visible no mostraba la cifra del nodo");
                }

                async Task CompareVisibleLunarPlanning()
                {
                    var flight = startFlight ?? throw new InvalidOperationException("sin punto protegido inicial");
                    var position = flight.RigidBody.Position;
                    var velocity = flight.RigidBody.Velocity;
                    double time = flight.Time, fuel = flight.Vessel.FuelMass;
                    string before = card.Forecast.Text;
                    string marker = es ? "Periapsis en Tierra: " : "Earth periapsis: ";
                    string inside = es ? "dentro de la atmósfera" : "within the atmosphere";
                    string preview = es ? "Sólo vista previa." : "Preview only.";
                    string nextEarth = es ? "Sigue hacia Tierra" : "Continues to Earth";
                    var samples = new List<(int click, double km, bool band)>();
                    var fineSamples = new List<(int click, double km, bool band)>();

                    await Click(card.PreviewBegin);
                    for (int click = 0; click <= 14; click++)
                    {
                        ReadScreen("coarse", click, samples);
                        if (click < 14)
                            await Click(card.PreviewMore);
                    }
                    var coarse = samples.OrderBy(sample => Score(sample.km, sample.band)).FirstOrDefault();
                    NeedMapUi(samples.Count >= 2 && samples.Select(sample => sample.km).Distinct().Count() >= 2,
                        "el recorrido grueso no expuso dos alturas diferentes de llegada");
                    var bracket = samples.Zip(samples.Skip(1))
                        .FirstOrDefault(pair => pair.Second.click == pair.First.click + 1
                            && ((pair.First.km > 0 && pair.Second.km < 0)
                                || (pair.First.km < 0 && pair.Second.km > 0)));
                    bool bracketed = bracket.Second.click == bracket.First.click + 1;
                    int start = bracketed ? bracket.First.click : coarse.click;
                    int fineSteps = bracketed ? (verifyFineResolution ? 50 : 25)
                        : surfaceTrial ? 128 : (verifyFineResolution ? 48 : 24);
                    for (int undo = 14; undo > start; undo--)
                        await Click(card.PreviewLess);
                    await Capture(prefix + "-lunar-selected-coarse-visible");
                    await Click(card.PreviewFine);
                    NeedMapUi(card.PreviewFine.ButtonPressed, "no se activó ajuste fino desde el mapa");
                    if (verifyFineResolution)
                    {
                        int initial = VisiblePreviewPrograde();
                        await Click(card.PreviewMore);
                        int raised = VisiblePreviewPrograde();
                        await Click(card.PreviewLess);
                        NeedMapUi(raised == initial + 1 && VisiblePreviewPrograde() == initial,
                            "la telemetría no confirmó un paso lunar visible de +1 y −1 m/s");
                        TraceAtlas($"LUNARPLAN RESOLUTION moonStep=1 shownBefore={initial} shownAfter={raised} restored={initial}");
                    }

                    // Si dos lecturas gruesas visibles consecutivas cruzan la
                    // superficie, recorrer todo ese intervalo con los pasos disponibles.
                    // Sin intervalo, medir ±24 en torno a la mejor lectura visible.
                    if (!bracketed)
                    {
                        for (int step = 0; step < fineSteps / 2; step++)
                            await Click(card.PreviewLess);
                    }
                    for (int click = 0; click <= fineSteps; click++)
                    {
                        ReadScreen("fine", click, fineSamples);
                        if (click < fineSteps)
                            await Click(card.PreviewMore);
                    }
                    NeedMapUi(fineSamples.Count >= 2 && fineSamples.Select(sample => sample.km).Distinct().Count() >= 2,
                        "el recorrido fino no expuso dos alturas diferentes de llegada");
                    var fine = fineSamples.OrderBy(sample => Score(sample.km, sample.band)).First();
                    for (int undo = fineSteps; undo > fine.click; undo--)
                        await Click(card.PreviewLess);
                    bool eligible = fine.band;
                    if (surfaceTrial && !eligible)
                        eligible = await FindTimedCorridor();
                    string best = card.Forecast.Text.Replace('\n', '|');
                    bool timeEdit = card.PreviewNearby.IsVisibleInTree();
                    bool clockAvailable = card.AdvanceTime.IsVisibleInTree() && !card.AdvanceTime.Disabled;
                    await Capture(prefix + "-lunar-selected-fine-visible");
                    if (completeTrial)
                    {
                        NeedMapUi(eligible && card.PreviewFly.IsVisibleInTree() && !card.PreviewConfirm.IsVisibleInTree(),
                            "el corredor elegido no ofrece una preparación explícita");
                        await Click(card.PreviewFly);
                        NeedMapUi(card.PreviewConfirm.IsVisibleInTree(), "falta un botón independiente de confirmación");
                        await Click(card.PreviewFly);
                        NeedMapUi(!card.PreviewConfirm.IsVisibleInTree(), "cancelar no ocultó la confirmación");
                        await Click(card.PreviewFly);
                        await Capture(prefix + "-lunar-confirm-visible");
                        await MapUiClick(tree, card.PreviewConfirm.GetGlobalRect().GetCenter());
                        NeedMapUi(ReferenceEquals(flight, scene._sim) && scene._burnPilot is not null,
                            "confirmar con ratón no inició la maniobra en la nave observada");
                        scene.SetProcess(true);
                        await FlyVisibleManoeuvre(flight, fuel);
                        return;
                    }
                    await Click(card.PreviewClear);
                    NeedMapUi(renderer.Node is null && card.PreviewBegin.IsVisibleInTree() && card.Forecast.Text == before,
                        "limpiar no devolvió el pronóstico actual sin aplicar la propuesta");
                    string result = FormattableString.Invariant(
                        $"LUNARPLAN END same=True unchanged=True clockAvailable={clockAvailable} hasTimeEdit={timeEdit} coarseSamples={samples.Count} fineSamples={fineSamples.Count} bestCoarseKm={coarse.km:R} bestFineKm={fine.km:R} visibleInBand={samples.Any(v => v.band) || fineSamples.Any(v => v.band)}");
                    string detail = FormattableString.Invariant(
                        $" fineWindow={(bracketed ? "visible-bracket" : "around-best")} startCoarse={start} lastFineStep={fineSteps} chosenFineStep={fine.click} selected={best}");
                    GD.Print(result + detail);
                    TraceAtlas(result + detail);

                    async Task<bool> FindTimedCorridor()
                    {
                        // La segunda pasada usa sólo botones y lecturas del mapa:
                        // cambia el momento, intenta varios niveles de ajuste
                        // y afina a partir de las alturas observadas.
                        for (int moment = 1; moment <= 16; moment++)
                        {
                            await Click(card.PreviewLater);
                            if (ForecastNearCenter())
                                return true;

                            if (card.PreviewFine.ButtonPressed)
                                await Click(card.PreviewFine);
                            for (int shift = 0; shift < 20 && VisiblePreviewPrograde() > 200; shift++)
                                await Click(card.PreviewLess);
                            for (int shift = 0; shift < 20 && VisiblePreviewPrograde() < 150; shift++)
                                await Click(card.PreviewMore);

                            var phaseSamples = new List<(int click, double km, bool band)>();
                            const int span = 10;
                            for (int step = 0; step <= span; step++)
                            {
                                ReadScreen($"moment-{moment}-coarse", step, phaseSamples);
                                if (ForecastNearCenter())
                                    return true;
                                if (step < span)
                                    await Click(card.PreviewMore);
                            }
                            if (phaseSamples.Count == 0)
                                continue;
                            var phaseBest = phaseSamples.OrderBy(sample => Score(sample.km, sample.band)).First();
                            var bracket = phaseSamples.Zip(phaseSamples.Skip(1))
                                .FirstOrDefault(pair => pair.Second.click == pair.First.click + 1
                                    && Math.Sign(pair.First.km) != Math.Sign(pair.Second.km));
                            bool hasBracket = bracket.Second.click == bracket.First.click + 1;
                            if (!hasBracket && Math.Abs(phaseBest.km) > 900)
                                continue;
                            int index = hasBracket ? bracket.First.click : phaseBest.click;
                            for (int step = span; step > index; step--)
                                await Click(card.PreviewLess);
                            await Click(card.PreviewFine);
                            if (!hasBracket)
                            {
                                for (int step = 0; step < 20; step++)
                                    await Click(card.PreviewLess);
                            }

                            var narrow = new List<(int click, double km, bool band)>();
                            int narrowSpan = hasBracket ? 50 : 80;
                            for (int step = 0; step <= narrowSpan; step++)
                            {
                                ReadScreen($"moment-{moment}-fine", step, narrow);
                                if (ForecastNearCenter())
                                    return true;
                                if (step < narrowSpan)
                                    await Click(card.PreviewMore);
                            }
                        }
                        return false;

                        bool ForecastNearCenter()
                        {
                            if (!card.PreviewFly.IsVisibleInTree())
                                return false;
                            var value = new List<(int click, double km, bool band)>();
                            ReadScreen("center-check", 0, value);
                            return value.Count == 1 && value[0].band && value[0].km is >= 9 and <= 21;
                        }
                    }

                    double Score(double km, bool band)
                        => band ? (surfaceTrial ? Math.Abs(km - 15) - 100 : 0) : Math.Abs(km) + 1e-6;

                    void ReadScreen(string phase, int click, List<(int click, double km, bool band)> destination)
                    {
                        string shown = card.Forecast.Text;
                        string proposal = card.Proposal.Text;
                        NeedMapUi(shown.StartsWith(preview, StringComparison.Ordinal), "la propuesta dejó de distinguirse del vuelo");
                        string number = System.Text.RegularExpressions.Regex.Match(shown,
                            System.Text.RegularExpressions.Regex.Escape(marker) + @"(-?\d+(?:[.,]\d+)?) km").Groups[1].Value;
                        if (proposal.Contains(nextEarth, StringComparison.Ordinal)
                            && double.TryParse(number.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out double km))
                        {
                            bool band = shown.Contains(inside, StringComparison.Ordinal);
                            destination.Add((click, km, band));
                        }
                        TraceAtlas(FormattableString.Invariant(
                            $"LUNARPLAN SAMPLE phase={phase} click={click} proposal={proposal.Replace('\n', '|')} shown={shown.Replace('\n', '|')} timeEdit={card.PreviewNearby.IsVisibleInTree()}"));
                    }

                    async Task Click(Button button)
                    {
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled
                            && tree.Root.GetVisibleRect().Encloses(card.GetGlobalRect()),
                            $"no se alcanza el mando de mapa {button.Name}: rect={button.GetGlobalRect()}"
                            + $" card={card.GetGlobalRect()} viewport={tree.Root.GetVisibleRect()} visible={button.IsVisibleInTree()} disabled={button.Disabled}");
                        await MapUiClick(tree, button.GetGlobalRect().GetCenter());
                        await DrawFrames();
                        bool sameTimeline = surfaceTrial ? flight.Time >= time && flight.Time < time + 180
                            : flight.Time == time && flight.RigidBody.Position == position && flight.RigidBody.Velocity == velocity;
                        NeedMapUi(ReferenceEquals(scene._sim, flight) && flight.CurrentBody.CodeName == "Moon"
                            && sameTimeline && flight.Vessel.FuelMass == fuel && flight.Throttle == 0 && scene._burnPilot is null && scene._transferPilot is null,
                            "un gesto de vista previa actuó sobre el punto protegido");
                    }
                }

                async Task LiftFromLunarSurface(FlightSimulator flight)
                {
                    var launch = browser.PracticeAscentButton;
                    string liftoff = es ? "Despegar a órbita (asistido)" : "Lift off to orbit (assisted)";
                    string landed = Localization.Get("hud.telemetry.mode.landed");
                    string destroyed = Localization.Get("hud.telemetry.mode.destroyed");
                    string Telemetry() => scene._hud.MeasureTelemetry().Text;
                    NeedMapUi(launch.IsVisibleInTree() && !launch.Disabled && launch.Text == liftoff
                        && Telemetry().Contains(landed, StringComparison.OrdinalIgnoreCase)
                        && flight.Mode == FlightMode.Landed && flight.CurrentBody.CodeName == "Moon",
                        "no aparece el despegue desde una nave protegida apoyada en Luna");
                    var vessel = flight.Vessel;
                    var retained = vessel.Parts.Where(p => p.Attached).ToArray();
                    double initial = flight.Time;
                    if (System.Environment.GetEnvironmentVariable("ORS_CI_HELP_TOGGLE") == "1")
                        await VerifyHelpToggle();
                    await Capture(prefix + "-lunar-surface-before");
                    scene.SetProcess(true);
                    await MapUiClick(tree, launch.GetGlobalRect().GetCenter());
                    NeedMapUi(ReferenceEquals(flight, scene._sim) && ReferenceEquals(vessel, flight.Vessel)
                        && flight.Mode == FlightMode.Physics && launch.Text.Contains(es ? "Cancelar" : "Cancel", StringComparison.Ordinal),
                        "el clic de despegue no inició vuelo real en la nave apoyada");
                    TraceAtlas("CONTINUOUS SURFACE_LIFTOFF same=True uiClick=True");
                    if (System.Environment.GetEnvironmentVariable("ORS_CI_HELP_TOGGLE") == "1")
                    {
                        NeedMapUi(Telemetry().Contains(es ? "Ascenso asistido en curso." : "Assisted ascent in progress.", StringComparison.Ordinal)
                            && !Telemetry().Contains(es ? "Frena antes del contacto lunar." : "Brake before lunar contact.", StringComparison.Ordinal),
                            "el HUD sí mostró un aviso de alunizaje después de despegar");
                        GD.Print($"LUNARGUIDETST LIFTOFF {prefix} stale=False assistedHint=True");
                    }
                    await Capture(prefix + "-lunar-surface-liftoff");
                    await Near(true);
                    string fast = es ? "Ritmo elegido: ×5" : "Selected rate: ×5";
                    for (int click = 0; click < 4 && !card.Clock.Text.Split('\n')[0].Equals(fast, StringComparison.Ordinal); click++)
                        await MapUiClick(tree, card.AdvanceTime.GetGlobalRect().GetCenter());
                    NeedMapUi(card.Clock.Text.Split('\n')[0].Equals(fast, StringComparison.Ordinal),
                        $"el reloj no eligió velocidad física para el ascenso: {card.Clock.Text}");
                    const string orbitNotice = "Ascenso completado:";
                    for (int frames = 0; frames < 4800 && !scene._hud.MessageText.StartsWith(orbitNotice, StringComparison.Ordinal); frames++)
                    {
                        string abort = es ? "Ascenso lunar abortado:" : "Lunar ascent aborted:";
                        NeedMapUi(!scene._hud.MessageText.StartsWith(abort, StringComparison.Ordinal), scene._hud.MessageText);
                        if (frames % 120 == 0)
                        {
                            NeedMapUi(!Telemetry().Contains(destroyed, StringComparison.OrdinalIgnoreCase),
                                "no sobrevivió el despegue: " + Telemetry().Replace('\n', '|'));
                            TraceAtlas($"CONTINUOUS ASCENT progressFrame={frames} visible={Telemetry().Split('\n')[0]}");
                        }
                        await MapUiFrames(tree, 1);
                    }
                    NeedMapUi(scene._hud.MessageText.StartsWith(orbitNotice, StringComparison.Ordinal),
                        "no se observó el fin del ascenso: " + Telemetry().Replace('\n', '|'));
                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    NeedMapUi(ReferenceEquals(flight, scene._sim) && ReferenceEquals(vessel, flight.Vessel)
                        && scene._guidance is null && flight.CurrentOrbit is { IsClosed: true } orbit
                        && orbit.Periapsis - moon.Radius > 0 && flight.Time > initial && flight.Throttle == 0
                        && flight.Vessel.FuelMass > 0 && flight.Vessel.FuelMass < startFuel && retained.All(p => p.Attached),
                        "el rótulo no correspondió a una órbita lunar intacta del despegue original");
                    TraceAtlas(FormattableString.Invariant(
                        $"CONTINUOUS SURFACE_ORBIT same=True noReload=True periAboveM={flight.CurrentOrbit!.Periapsis - moon.Radius:F1}"));
                    await Capture(prefix + "-lunar-surface-orbit");

                    async Task VerifyHelpToggle()
                    {
                        var toggle = browser.GuideButton;
                        var chute = browser.Parachutes;
                        string on = es ? "Guía: sí" : "Guide: on";
                        string off = es ? "Guía: no" : "Guide: off";
                        string mark = es ? "Práctica: " : "Practice: ";
                        string profile = GameFlow.UserDataDir;
                        string preference = Path.Combine(profile, "guia-vuelo.txt");
                        double fuel = flight.Vessel.FuelMass;
                        NeedMapUi(toggle.IsVisibleInTree() && toggle.Text == on && Telemetry().Contains(mark, StringComparison.Ordinal)
                            && chute.IsVisibleInTree() && chute.DeployButton.Disabled && chute.Status.Text.Length > 0,
                            "faltan ayuda inicial, mando o mensaje natural de bloqueo");
                        string blocked = chute.Status.Text;
                        await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                        NeedMapUi(toggle.Text == off && !Telemetry().Contains(mark, StringComparison.Ordinal)
                            && chute.IsVisibleInTree() && chute.DeployButton.Disabled && chute.Status.Text == blocked
                            && File.ReadAllText(preference).Trim() == "off",
                            "la ayuda apagada dejó texto, quitó un aviso o no persistió");
                        await Capture(prefix + "-lunar-guide-off-flight");

                        // Obliga a releer la configuración, como sucede al
                        // reabrir el juego. No se toca ningún archivo de vuelo.
                        try
                        {
                            GameFlow.UseUserDataDir(profile + "-legacy");
                            NeedMapUi(LunarPracticeGuide.HelpVisible, "un perfil previo sin preferencia no conserva la ayuda");
                        }
                        finally
                        {
                            GameFlow.UseUserDataDir(profile);
                        }
                        NeedMapUi(!LunarPracticeGuide.HelpVisible, "no se recuperó la preferencia del disco");
                        await Near(true);
                        NeedMapUi(toggle.IsVisibleInTree() && toggle.Text == off
                            && !Telemetry().Contains(mark, StringComparison.Ordinal) && card.Forecast.IsVisibleInTree(),
                            "el paso al mapa perdió la preferencia o quitó el pronóstico");
                        await Capture(prefix + "-lunar-guide-off-map");
                        await MapUiClick(tree, toggle.GetGlobalRect().GetCenter());
                        NeedMapUi(toggle.Text == on && File.ReadAllText(preference).Trim() == "on"
                            && !Telemetry().Contains(mark, StringComparison.Ordinal), "rehabilitar en mapa duplicó el consejo de vuelo");
                        await Near(false);
                        NeedMapUi(toggle.Text == on && Telemetry().Contains(mark, StringComparison.Ordinal)
                            && ReferenceEquals(flight, scene._sim) && ReferenceEquals(vessel, flight.Vessel)
                            && flight.Time == initial && flight.Vessel.FuelMass == fuel
                            && chute.Status.Text == blocked,
                            "mutar la ayuda alteró nave, reloj, combustible, seguridad o continuidad");
                        await Capture(prefix + "-lunar-guide-on-flight");
                        GD.Print($"LUNARGUIDETST TOGGLE {prefix} persistent=True mapFlight=True unchanged=True safetyReason=True");
                    }
                }

                async Task FlyVisibleManoeuvre(FlightSimulator flight, double initialFuel)
                {
                    const string complete = "Maniobra completada:";
                    const string abort = "Maniobra abortada:";
                    await WaitVisible(() => scene._hud.MessageText.StartsWith(complete, StringComparison.Ordinal)
                        || scene._hud.MessageText.StartsWith(abort, StringComparison.Ordinal), 3000, "resultado visible de maniobra");
                    NeedMapUi(scene._hud.MessageText.StartsWith(complete, StringComparison.Ordinal)
                        && ReferenceEquals(flight, scene._sim) && flight.Vessel.FuelMass < initialFuel
                        && scene._burnPilot is null && flight.Throttle == 0,
                        "la maniobra no se aplicó y cortó en la nave original");
                    TraceAtlas("CONTINUOUS BURN same=True fuelSpent=True cut=True");
                    await Capture(prefix + "-lunar-assisted-burn-result");
                    await FollowVisibleReturn();
                }

                async Task ObserveRealEntryAndWater(FlightSimulator flight)
                {
                    var approach = browser.EarthApproach;
                    var canopy = browser.Parachutes;
                    var stages = browser.StageControls;
                    PracticeManualCommand? heldTurn = null;
                    string inside = es ? "dentro de la atmósfera" : "within the atmosphere";
                    NeedMapUi(approach.Approach.Text.Contains(inside, StringComparison.Ordinal),
                        $"la maniobra real no dejó el periapsis en banda: {approach.Approach.Text}");
                    TraceAtlas("CONTINUOUS EARTH_BAND same=True shield=True visible=" + approach.Approach.Text.Replace('\n', '|'));
                    // Cruzar a Tierra aún deja varios megámetros de costa.
                    // Subimos el ritmo por controles visibles y bajamos con
                    // margen antes de separar, sin alterar el estado de vuelo.
                    await Near(true);
                    if (ReadVisibleAltitude() > 1_000_000)
                    {
                        await SelectRate("×2500", 10);
                        await WaitVisible(() => ReadVisibleAltitude() <= 1_000_000, 3600, "aproximación visible a 1 Mm");
                        await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    }
                    if (ReadVisibleAltitude() > 115_000)
                    {
                        await SelectRate("×100", 8);
                        await WaitVisible(() => ReadVisibleAltitude() <= 115_000, 3600, "aproximación visible a 115 km");
                    }
                    await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                    TraceAtlas(FormattableString.Invariant($"CONTINUOUS COAST heightHudM={ReadVisibleAltitude():R}"));
                    await Near(false);
                    await WaitVisible(() => stages.IsVisibleInTree() && !stages.SeparateButton.Disabled,
                        120, "separación visible de la etapa de retorno");
                    await MapUiClick(tree, stages.SeparateButton.GetGlobalRect().GetCenter());
                    NeedMapUi(ReferenceEquals(flight, scene._sim)
                        && flight.Vessel.Parts.Any(p => p.Attached && p.Definition.Id == "heat_shield_2x1"),
                        "se perdió la nave protegida al separar la etapa");
                    TraceAtlas("CONTINUOUS CAPSULE same=True shield=True visible=" + approach.Approach.Text.Replace('\n', '|'));
                    await Capture(prefix + "-lunar-return-capsule");
                    await WaitWithShield(() => ReadShieldCue() is { } cue && Math.Abs(cue.Error) <= 2 && Math.Abs(cue.Spin) <= 3,
                        1500, "orientación estable del escudo desde el mando visible");
                    await ChangeTurn(null);
                    TraceAtlas("CONTINUOUS SHIELD_ALIGN " + approach.ShieldHeading.Text);
                    await Capture(prefix + "-lunar-return-shield-aligned");
                    await Near(true);
                    await SelectRate("×5", 4);
                    await Near(false);
                    string air = es ? "EN ATMÓSFERA" : "IN ATMOSPHERE";
                    string thermal = Localization.Get("hud.telemetry.thermal").Split('{')[0].Trim();
                    await WaitWithShield(() => approach.IsVisibleInTree() && approach.Heading.Text.Contains(air, StringComparison.Ordinal)
                        && thermal.Length > 0 && scene._hud.MeasureTelemetry().Text.Contains(thermal, StringComparison.Ordinal),
                        8500, "atmósfera con lectura térmica");
                    NeedMapUi(ReferenceEquals(flight, scene._sim) && flight.AirDensity > 0, "no hubo entrada real en la nave");
                    TraceAtlas("CONTINUOUS ATMOSPHERE same=True airPositive=True");
                    await Capture(prefix + "-lunar-return-atmosphere");
                    bool ChutesReady() => canopy.IsVisibleInTree() && !canopy.DeployButton.Disabled;
                    bool LeftAtmosphere() => surfaceTrial && ReadVisibleAltitude() > 80_000 && ReadVisibleVertical() > 1;
                    int passes = 1;
                    for (; passes <= 6; passes++)
                    {
                        await WaitWithShield(() => ChutesReady() || LeftAtmosphere(),
                            5200, $"paracaídas disponibles o salida visible del paso {passes}");
                        if (ChutesReady())
                            break;
                        await ChangeTurn(null);
                        TraceAtlas(FormattableString.Invariant(
                            $"CONTINUOUS SKIP pass={passes} heightHudM={ReadVisibleAltitude():R} verticalHud={ReadVisibleVertical():R}"));
                        await Capture(prefix + $"-lunar-return-atmosphere-exit-{passes}");
                        await Near(true);
                        await SelectRate("×100", 8);
                        await WaitVisible(() => ReadVisibleVertical() < -1 && ReadVisibleAltitude() <= 115_000,
                            6500, $"descenso visible cercano tras el paso {passes}");
                        await MapUiClick(tree, card.RealTime.GetGlobalRect().GetCenter());
                        await Near(false);
                        await WaitWithShield(() => ReadShieldCue() is { } cue && Math.Abs(cue.Error) <= 2 && Math.Abs(cue.Spin) <= 3,
                            1500, $"orientación del escudo tras el paso {passes}");
                        await ChangeTurn(null);
                        await Near(true);
                        await SelectRate("×5", 4);
                        await Near(false);
                        await WaitWithShield(() => approach.IsVisibleInTree() && approach.Heading.Text.Contains(air, StringComparison.Ordinal),
                            8500, $"inicio visible de la siguiente pasada tras {passes}");
                        NeedMapUi(ReferenceEquals(flight, scene._sim) && flight.AirDensity > 0,
                            "la pasada siguiente no ocurrió con aire positivo en la nave original");
                        TraceAtlas($"CONTINUOUS NEXT_ATMOSPHERE pass={passes + 1} same=True airPositive=True");
                    }
                    NeedMapUi(ChutesReady(), "faltan paracaídas disponibles después de las pasadas acotadas");
                    await ChangeTurn(null);
                    await MapUiClick(tree, canopy.DeployButton.GetGlobalRect().GetCenter());
                    NeedMapUi(flight.Vessel.Parts.Count(p => p.Attached && p.Definition.HasParachute && p.ParachuteDeployed) == 3,
                        "el clic no abrió los tres paracaídas unidos");
                    await Capture(prefix + "-lunar-return-chutes");
                    string water = Localization.Get("hud.telemetry.mode.splashed");
                    string dry = Localization.Get("hud.telemetry.mode.landed");
                    string mode = es ? "Modo " : "Mode ";
                    bool oldRender = RenderingServer.RenderLoopEnabled;
                    bool dryObserved = false;
                    try
                    {
                        // La última fase no requiere pulsar ningún mando.
                        // Reducir el coste gráfico del banco no pausa el juego
                        // ni altera reloj, estado, despliegue o contacto.
                        if (surfaceTrial)
                            RenderingServer.RenderLoopEnabled = false;
                        for (int frames = 0; frames < 10000; frames += 6)
                        {
                            string telemetry = scene._hud.MeasureTelemetry().Text;
                            if (telemetry.Contains(mode + water, StringComparison.OrdinalIgnoreCase))
                                break;
                            if (telemetry.Contains(mode + dry, StringComparison.OrdinalIgnoreCase))
                            {
                                dryObserved = true;
                                break;
                            }
                            if (frames % 600 == 0)
                                TraceAtlas($"CONTINUOUS DESCENT frame={frames} visible={telemetry.Split('\n')[0]}");
                            await MapUiFrames(tree, 6);
                        }
                    }
                    finally
                    {
                        RenderingServer.RenderLoopEnabled = oldRender;
                    }
                    await DrawFrames();
                    if (dryObserved)
                        await Capture(prefix + "-lunar-return-dry-contact");
                    NeedMapUi(!dryObserved, "contacto en tierra seca; no es un amerizaje");
                    NeedMapUi(scene._hud.FindChildren("*", "Label", true, false).OfType<Label>().Any(label =>
                        label.IsVisibleInTree() && label.Text.Contains(mode + water, StringComparison.OrdinalIgnoreCase)),
                        "no se vio amerizaje al restablecer el render nativo");
                    TraceAtlas($"CONTINUOUS LANDING passes={passes}");
                    NeedMapUi(ReferenceEquals(flight, scene._sim) && flight.Mode == FlightMode.Splashed
                        && flight.LastImpactSpeed > 0 && flight.CurrentBody.CodeName == "Earth"
                        && flight.Vessel.Parts.Any(p => p.Attached && p.Definition.Id == "heat_shield_2x1"),
                        "el hito visible no coincidió con contacto real de la nave original");
                    await Capture(prefix + "-lunar-return-water");
                    GD.Print(FormattableString.Invariant(
                        $"LUNARCONTINUOUSWATER OK {prefix} same=True mouseAfterLunarCheckpoint=True air=True splashed=True impact={flight.LastImpactSpeed:F3} initialSurface={surfaceTrial}"));

                    async Task WaitWithShield(Func<bool> ready, int limit, string stage)
                    {
                        for (int frames = 0; frames < limit && !ready(); frames++)
                        {
                            string telemetry = scene._hud.MeasureTelemetry().Text;
                            NeedMapUi(!telemetry.Contains(Localization.Get("hud.telemetry.mode.destroyed"), StringComparison.OrdinalIgnoreCase),
                                "la nave no sobrevivió al vuelo: " + telemetry.Replace('\n', '|'));
                            var cue = ReadShieldCue();
                            if (cue is { } reading)
                            {
                                // Seguir las dos cifras visibles, sin consultar
                                // posición, velocidad, ángulo o giro internos.
                                double demand = reading.Error - 0.45 * reading.Spin;
                                await ChangeTurn(demand > 0.7 ? PracticeManualCommand.Left
                                    : demand < -0.7 ? PracticeManualCommand.Right : null);
                            }
                            else
                                await ChangeTurn(null);
                            await MapUiFrames(tree, 1);
                        }
                        NeedMapUi(ready(), $"No se vio {stage}: {approach.Heading.Text} / {approach.ShieldHeading.Text}"
                            + $" / {canopy.Status.Text} / {scene._hud.MeasureTelemetry().Text.Replace('\n', '|')}");
                    }

                    (double Error, double Spin)? ReadShieldCue()
                    {
                        if (!approach.ShieldHeading.IsVisibleInTree())
                            return null;
                        NeedMapUi(tree.Root.GetVisibleRect().Encloses(approach.ShieldHeading.GetGlobalRect()),
                            $"la orientación sale de la ventana: {approach.ShieldHeading.GetGlobalRect()}");
                        var numbers = System.Text.RegularExpressions.Regex.Matches(approach.ShieldHeading.Text, @"([+-]?\d+(?:[.,]\d+)?)°");
                        NeedMapUi(numbers.Count == 2, "la orientación no muestra error y velocidad de giro");
                        double Parse(int i) => double.Parse(numbers[i].Groups[1].Value.Replace(',', '.'),
                            System.Globalization.CultureInfo.InvariantCulture);
                        return (Parse(0), Parse(1));
                    }

                    async Task ChangeTurn(PracticeManualCommand? next)
                    {
                        if (next == heldTurn)
                            return;
                        if (heldAt is Vector2 old)
                        {
                            MapUiMouse(old, false);
                            heldAt = null;
                            Input.FlushBufferedEvents();
                            await MapUiFrames(tree, 1);
                        }
                        heldTurn = next;
                        if (next is not { } direction)
                            return;
                        Button button = panel.ButtonFor(direction);
                        NeedMapUi(button.IsVisibleInTree() && !button.Disabled, "el mando de giro no está disponible en la aproximación");
                        Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                        Input.FlushBufferedEvents();
                        await MapUiFrames(tree, 1);
                        MapUiMouse(point, true);
                        heldAt = point;
                        Input.FlushBufferedEvents();
                    }

                    async Task SelectRate(string rate, int limit)
                    {
                        string wanted = (es ? "Ritmo elegido: " : "Selected rate: ") + rate;
                        bool Selected() => card.Clock.Text.Split('\n')[0]
                            .Equals(wanted + (rate != "×5" ? (es ? " (rieles)" : " (rails)") : ""), StringComparison.Ordinal);
                        for (int click = 0; click < limit && !Selected(); click++)
                        {
                            NeedMapUi(card.AdvanceTime.IsVisibleInTree() && !card.AdvanceTime.Disabled, "el reloj no ofrece este escalón");
                            await MapUiClick(tree, card.AdvanceTime.GetGlobalRect().GetCenter());
                        }
                        NeedMapUi(Selected(), $"el reloj no eligió {wanted}: {card.Clock.Text}");
                    }

                    double ReadVisibleVertical()
                    {
                        string text = scene._hud.MeasureTelemetry().Text;
                        var match = System.Text.RegularExpressions.Regex.Match(text, @"\bvertical\s+([-+]?\d+(?:[.,]\d+)?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                        NeedMapUi(match.Success, "no se pudo leer la velocidad vertical visible");
                        return double.Parse(match.Groups[1].Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                    }

                    double ReadVisibleAltitude()
                    {
                        string labelText = Localization.Get("hud.telemetry.altitude").Split('{')[0];
                        var label = scene._hud.FindChildren("*", "Label", true, false).OfType<Label>().SingleOrDefault(
                            candidate => candidate.IsVisibleInTree() && candidate.Text.StartsWith(labelText, StringComparison.Ordinal));
                        var match = System.Text.RegularExpressions.Regex.Match(label?.Text.Split('\n')[0] ?? "",
                            @"(-?\d+(?:[.,]\d+)?) (m|km|Mm)$");
                        NeedMapUi(match.Success, $"no se pudo leer una altura visible: {label?.Text.Split('\n')[0]}");
                        double value = double.Parse(match.Groups[1].Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                        return value * (match.Groups[2].Value == "Mm" ? 1_000_000 : match.Groups[2].Value == "km" ? 1_000 : 1);
                    }
                }

                async Task WaitVisible(Func<bool> ready, int limit, string stage)
                {
                    for (int frames = 0; frames < limit && !ready(); frames += 2)
                        await MapUiFrames(tree, 2);
                    NeedMapUi(ready(), $"No se vio {stage}: {browser.EarthApproach.Heading.Text} / {browser.Parachutes.Status.Text}"
                        + $" / {scene._hud.MeasureTelemetry().Text.Replace('\n', '|')}");
                }

                async Task VerifyProtectedFuelDrain(string order)
                {
                    var flight = startFlight ?? throw new InvalidOperationException("sin nave inicial");
                    var left = flight.Vessel.Parts.Single(p => p.Attached && p.Definition.Id == "tank_1x2" && p.GridX == -1);
                    var right = flight.Vessel.Parts.Single(p => p.Attached && p.Definition.Id == "tank_1x2" && p.GridX == 0);
                    var first = order == "natural" ? left : right;
                    var second = ReferenceEquals(first, left) ? right : left;

                    // Mismo encendido a 100% y ocho segundos sin tocar el giro.
                    // Sólo el orden de inserción de los dos tanques se fija en
                    // el punto inicial. No se toca la nave durante la prueba.
                    Sample("full", expectedThrottle: 1);
                    for (int step = 1; step <= 4; step++)
                    {
                        await MapUiFrames(tree, 120);
                        Sample($"burn-{step}", expectedThrottle: 1);
                    }
                    NeedMapUi(first.Fuel < 4.4 && second.Fuel == 4.5,
                        "no se observó el vaciado lateral fijado por el orden inicial");
                    double moment = flight.RigidBody.AngularVelocity;
                    int sign = order == "natural" ? -1 : 1;
                    NeedMapUi(sign * moment > 0.1 && sign * flight.Vessel.CenterOfMass.X < 0,
                        "no se observó la inversión del giro y del centro de masa con el primer tanque");
                    await HoldForReading(PracticeManualCommand.Less, 0);
                    Sample("cut", expectedThrottle: 0);
                    await Capture(prefix + "-drain-cut");
                    double beforeOpen = flight.Time;
                    await Near(true);
                    var (cached, fresh) = ObservePrediction("drain-fresh-map");
                    NeedMapUi(scene._predictionTime >= beforeOpen && cached == fresh
                        && card.Forecast.IsVisibleInTree() && ShowsEscape() == fresh,
                        "el mapa de control no publicó la traza fresca tras cortar");
                    await Capture(prefix + "-drain-fresh-map");
                    string result = FormattableString.Invariant(
                        $"DRAINTRIAL END order={order} heldTurn=0 body={flight.CurrentBody.CodeName} same=True firstX={first.GridX:R} firstFuel={first.Fuel:R} secondFuel={second.Fuel:R} comX={flight.Vessel.CenterOfMass.X:R} spinAtThrust={moment:R} spinAfterCut={flight.RigidBody.AngularVelocity:R} freshEarth={fresh}");
                    TraceAtlas(result);
                    GD.Print(result);
                    if (shortReturnTrial)
                    {
                        NeedMapUi(ShowsEscape() && card.Proposal.Text.Contains(es ? "Escudo y paracaídas unidos" : "Shield and chutes attached",
                            StringComparison.Ordinal), "el pulso corto no dejó un cruce en el mapa actual del vuelo protegido");
                        // El avance reproduce el itinerario de la interfaz. El
                        // predictor fresco anterior es un cotejo independiente.
                        await FollowVisibleReturn();
                    }

                    void Sample(string phase, double expectedThrottle)
                    {
                        NeedMapUi(ReferenceEquals(scene._sim, flight) && flight.CurrentBody.CodeName == "Moon"
                            && flight.Mode == FlightMode.Physics && flight.TurnAxis == 0 && scene._turn == 0
                            && flight.Throttle == expectedThrottle && scene._throttle == expectedThrottle
                            && flight.Warp.Speed == 1 && scene.Warp.Speed == 1
                            && scene._burnPilot is null && scene._transferPilot is null,
                            "cambiaron el mando, la nave, el cuerpo o el reloj durante la comparación");
                        TraceAtlas(FormattableString.Invariant(
                            $"DRAINTRIAL SAMPLE phase={phase} order={order} left={left.Fuel:R} right={right.Fuel:R} comX={flight.Vessel.CenterOfMass.X:R} inertialX={flight.RigidBody.LocalCenterOfMass.X:R}"));
                    }
                }

                async Task VerifyPredictionWindow(double preCutCacheEpoch)
                {
                    double begin = scene._sim.Time;
                    double lastCacheEpoch = scene._predictionTime;
                    int updates = 0;
                    int cachedOnly = 0;
                    int freshOnly = 0;
                    bool firstFresh = lastCacheEpoch > preCutCacheEpoch && begin - lastCacheEpoch <= 0.25;
                    if (verifyPostBurnRefresh)
                        NeedMapUi(firstFresh, "al reabrir el mapa quedó la traza anterior al corte");
                    for (int sample = 0; sample <= 12; sample++)
                    {
                        var flight = scene._sim;
                        NeedMapUi(ReferenceEquals(flight, startFlight) && flight.CurrentBody.CodeName == "Moon"
                            && flight.Mode == FlightMode.Physics && flight.Throttle == 0 && scene._throttle == 0
                            && flight.TurnAxis == 0 && flight.Warp.Speed == 1 && scene.Warp.Speed == 1
                            && scene._burnPilot is null && scene._transferPilot is null
                            && card.IsVisibleInTree(), "la ventana de observación no mantuvo el vuelo lunar manual a ×1");
                        var (cached, fresh) = ObservePrediction($"window-{sample:00}");
                        if (cached && !fresh) cachedOnly++;
                        if (!cached && fresh) freshOnly++;
                        if (verifyPostBurnRefresh)
                            NeedMapUi(!cached && !fresh && card.Forecast.Text.Contains(missing, StringComparison.Ordinal),
                                "el mapa publicó un cruce que no existe en la lectura fresca del banco");
                        if (scene._predictionTime > lastCacheEpoch)
                        {
                            double interval = scene._predictionTime - lastCacheEpoch;
                            if (verifyPostBurnRefresh)
                                NeedMapUi(interval >= 2.0 && interval < 2.26,
                                    $"la renovación forzada se repitió en vuelo estable: {interval:R}");
                            updates++;
                            lastCacheEpoch = scene._predictionTime;
                        }
                        if (sample < 12)
                            await MapUiFrames(tree, 15);
                    }
                    double elapsed = scene._sim.Time - begin;
                    NeedMapUi(elapsed >= 2.9 && elapsed <= 3.2 && updates >= 1,
                        $"No se observó una ventana suficiente ni se renovó la traza: tiempo {elapsed:R}, cambios {updates}");
                    await Capture(prefix + "-prediction-window-end");
                    string result = FormattableString.Invariant(
                        $"PREDICTIONWINDOW END samples=13 span={elapsed:R} updates={updates} cachedOnly={cachedOnly} freshOnly={freshOnly} sameShip=True clock=1");
                    TraceAtlas(result);
                    GD.Print(result);
                    if (verifyPostBurnRefresh)
                    {
                        NeedMapUi(updates == 1, $"la ventana estable esperaba una renovación normal, no {updates}");
                        const string fix = "PREDICTIONPOSTBURN OK freshOnOpen=True noFalseCross=True steadyRefreshes=1 sameShip=True";
                        TraceAtlas(fix);
                        GD.Print(fix);
                    }
                }

                (bool Cached, bool Fresh) ObservePrediction(string phase)
                {
                    // Diagnóstico de solo lectura; este cálculo nunca se entrega al
                    // mapa ni se consulta para decidir empuje, giro o reloj.
                    var flight = scene._sim;
                    var state = new OrbitalState(flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity);
                    double cacheEpoch = scene._predictionTime;
                    var cached = scene._prediction;
                    var renderedPath = renderer.Prediction;
                    var fresh = TrajectoryPredictor.Predict(flight.World, flight.CurrentBody, state);
                    double? cachedEta = EarthTransition(cached);
                    double? freshEta = EarthTransition(fresh);
                    NeedMapUi(ReferenceEquals(flight, scene._sim) && state.Time == flight.Time
                        && state.Position == flight.RigidBody.Position && state.Velocity == flight.RigidBody.Velocity
                        && ReferenceEquals(cached, scene._prediction) && cacheEpoch == scene._predictionTime
                        && ReferenceEquals(renderedPath, renderer.Prediction), "el diagnóstico modificó vuelo o predictor visible");
                    TraceAtlas(FormattableString.Invariant(
                        $"PREDICTIONWINDOW SAMPLE phase={phase} cacheEpoch={cacheEpoch:R} age={state.Time-cacheEpoch:R} cachedEarth={cachedEta.HasValue} freshEarth={freshEta.HasValue} cachedEta={cachedEta.GetValueOrDefault(-1):R} freshEta={freshEta.GetValueOrDefault(-1):R} visibleEarth={card.IsVisibleInTree() && ShowsEscape()} cacheIsRendered={ReferenceEquals(cached, renderedPath)} pX={state.Position.X:R} pY={state.Position.Y:R} vX={state.Velocity.X:R} vY={state.Velocity.Y:R}"));
                    return (cachedEta.HasValue, freshEta.HasValue);

                    double? EarthTransition(System.Collections.Generic.IReadOnlyList<PredictedSegment>? path)
                    {
                        if (path is null)
                            return null;
                        for (int i = 1; i < path.Count; i++)
                        {
                            var before = path[i - 1];
                            var next = path[i];
                            double eta = next.StartTime - state.Time;
                            if (before.Body.CodeName == "Moon" && next.Body.CodeName == "Earth"
                                && ReferenceEquals(before.NextBody, next.Body) && double.IsFinite(before.EndTime)
                                && Math.Abs(before.EndTime - next.StartTime) <= 0.1
                                && double.IsFinite(eta) && eta > 0 && eta <= 1e7)
                                return eta;
                        }
                        return null;
                    }
                }

                async Task HoldForReading(PracticeManualCommand action, int percent)
                {
                    bool useAtlas = atlasDeparture && ReferenceEquals(startFlight, scene._sim)
                        && scene._sim.CurrentBody.CodeName == "Moon";
                    Button button = useAtlas
                        ? (action == PracticeManualCommand.More ? atlas.ThrustMore : atlas.ThrustLess)
                        : panel.ButtonFor(action);
                    NeedMapUi(button.IsVisibleInTree() && !button.Disabled
                        && tree.Root.GetVisibleRect().Encloses((useAtlas ? (Control)atlas : panel).GetGlobalRect()),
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
                        if (useAtlas)
                            return atlas.GetChildren().OfType<Label>().Any(label => label.IsVisibleInTree()
                                && label.Text == $"{atlasThrust}{percent}%");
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
                    string good = surfaceTrial
                        ? (es ? "Superficie lunar - escudo y paracaidas" : "Lunar surface - shield and chutes")
                        : (es ? "Practica lunar - escudo y paracaidas" : "Lunar practice - shield and chutes");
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
                            // Conserva posiciones, orden de motores, masas y
                            // componentes. Sólo invierte el orden de los tanques.
                            int tankX = drainTrial == "reversed" ? -1 - x : x;
                            vessel.AddPart(PartCatalog.Require("tank_1x2"), tankX, 10);
                        }
                        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 12);
                        var fleet = new VesselFleet(scene._system);
                        var flight = fleet.Add(vessel, moon, ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, 0.3).Origin);
                        flight.RigidBody.Angle = 0.3;
                        if (surfaceTrial)
                        {
                            const double phase = -0.5;
                            var surface = Vec2d.FromAngle(phase, scene._system.SurfaceRadiusAt(moon, phase));
                            flight.RestoreState(0, surface, Vec2d.Zero, phase - Math.PI / 2, FlightMode.Landed, 0);
                        }
                        flight.Vessel.SetEngines(!surfaceTrial);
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
                    TraceAtlas($"advance-start clock={card.Clock.Text.Replace('\n', '|')} forecast={card.Forecast.Text.Replace('\n', '|')}");
                    for (int click = 0; click < 13 && !ReadsEarth()
                        && !card.Clock.Text.Contains(selected, StringComparison.Ordinal) && !card.AdvanceTime.Disabled; click++)
                    {
                        await MapUiClick(tree, card.AdvanceTime.GetGlobalRect().GetCenter());
                        TraceAtlas($"advance-click={click + 1} clock={card.Clock.Text.Replace('\n', '|')} forecast={card.Forecast.Text.Replace('\n', '|')}");
                    }
                    bool warped = card.Clock.Text.Contains(applied, StringComparison.Ordinal);
                    for (int frames = 0; frames < 1200 && !ReadsEarth(); frames++)
                    {
                        if (frames % 120 == 0)
                            TraceAtlas($"advance-frame={frames} heading={ReadMapHeading().Replace('\n', '|')} forecast={card.Forecast.Text.Replace('\n', '|')}");
                        await MapUiFrames(tree, 1);
                    }
                    TraceAtlas($"advance-end earth={ReadsEarth()} heading={ReadMapHeading().Replace('\n', '|')} forecast={card.Forecast.Text.Replace('\n', '|')}");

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
                        if (atlasDeparture)
                        {
                            NeedMapUi(scene._sim.Vessel.FuelMass < startFuel && scene._sim.Throttle == 0
                                && scene._burnPilot is null && scene._transferPilot is null,
                                "no se distinguieron el empuje aplicado, el corte manual y la continuidad del vuelo");
                            bool observedAir = scene._sim.AirDensity > 0;
                            GD.Print($"ATLASPROTECTEDTST ARRIVAL {prefix} checkpoint=True sameCraft=True mouseOnlyDeparture=True spentFuel=True cut=True protected=True outsideAtmosphere={outside} observedAir={observedAir}");
                        }
                        GD.Print($"LUNARCONTINUOUSTST OK {prefix} initialChoice=True sameFlight=True protected=True outsideAtmosphere={outside} visible={path} next={approach.Flow.Text}");
                        if (completeTrial)
                        {
                            await ObserveRealEntryAndWater(scene._sim);
                            return;
                        }
                        if (verifyFineResolution)
                        {
                            await Near(true);
                            await MapUiClick(tree, card.PreviewBegin.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            if (card.PreviewNearby.IsVisibleInTree())
                            {
                                await MapUiClick(tree, card.PreviewNearby.GetGlobalRect().GetCenter());
                                await DrawFrames();
                            }
                            NeedMapUi(card.PreviewFine.IsVisibleInTree(), "no se pudo abrir Fino terrestre");
                            await MapUiClick(tree, card.PreviewFine.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            int initial = VisiblePreviewPrograde();
                            await MapUiClick(tree, card.PreviewLess.GetGlobalRect().GetCenter());
                            await DrawFrames();
                            int lowered = VisiblePreviewPrograde();
                            NeedMapUi(lowered == initial - 2 && ReferenceEquals(startFlight, scene._sim)
                                && scene._sim.Throttle == 0 && scene._burnPilot is null,
                                "el paso fino terrestre dejó de ser de dos m/s sin aplicar");
                            TraceAtlas($"LUNARPLAN RESOLUTION earthStep=2 shownBefore={initial} shownAfter={lowered}");
                            await MapUiClick(tree, card.PreviewClear.GetGlobalRect().GetCenter());
                            await DrawFrames();
                        }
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
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(scene._target == moon && scene._plan is not null
                        && card.Proposal.Text.StartsWith("PROPUESTA · Luna", StringComparison.Ordinal)
                        && card.Forecast.Text == "No se prevé un encuentro con Luna en el tramo mostrado.\nLíneas cruzadas ≠ encuentro."
                        && marks.LastDrawn.Count == 0,
                        $"propuesta confundida con encuentro: {card.Proposal.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-practice-proposal-es");
                    Localization.SetLanguage(Language.English);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(scene._target == moon && scene._plan is not null
                        && card.Proposal.Text.StartsWith("PROPOSAL · Moon", StringComparison.Ordinal)
                        && card.Forecast.Text == "No encounter with Moon is predicted on the shown segment.\nCrossed lines ≠ encounter."
                        && marks.LastDrawn.Count == 0,
                        $"propuesta real confundida con traza: {card.Proposal.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-practice-proposal-en");

                    var encounter = await ShowFixture(MapTrajectoryMarks.Kind.Encounter);
                    NeedMapUi(card.Forecast.Text.Contains("Encounter with Moon") && card.Proposal.Text.Contains("NO PROPOSAL"),
                        $"pronóstico lunar dependió de una propuesta: {card.Proposal.Text} / {card.Forecast.Text}");
                    await Capture(prefix + "-practice-encounter-en");
                    Localization.SetLanguage(Language.Spanish);
                    await DrawFrames();
                    CheckPanel();
                    NeedMapUi(card.Forecast.Text.Contains("Encuentro con Luna")
                        && !card.Forecast.Text.Contains("No se prevé", StringComparison.Ordinal),
                        $"el encuentro previsto perdió su confirmación: {card.Forecast.Text}");
                    await Capture(prefix + "-practice-encounter-es");
                    Localization.SetLanguage(Language.English);
                    await DrawFrames();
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
                        $"tarjeta fuera de margen o sobre HUD: {rect} en {screen}; {card.Proposal.Text} / {card.Forecast.Text}");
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
                if (handoff == "switch")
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
