using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    // Banco de la escena real: entrada de Godot, mandos visibles y una misma nave.
    private async void RunMainCompactMapTest()
    {
        try
        {
            if (System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_RUN") is not null)
            {
                await TestNavigableSystem();
                return;
            }

            var tree = GetTree();
            string stem = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_CAPTURE_NAME") ?? "mapa";
            string? output = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_CAPTURE_DIR");
            bool english = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_ENGLISH") == "1";
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            bool readability = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_READABILITY") == "1";
            bool maneuverPreview = readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_NODE_PREVIEW") == "1";
            bool warpSteps = readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_WARP_STEPS") == "1";
            string? fixtureBody = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_BODY");
            bool lunar = readability && fixtureBody == "Moon";
            bool satelliteVisual = readability
                && fixtureBody is "Io" or "Europa" or "Ganymede" or "Callisto" or "Enceladus" or "Dione"
                && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_SATELLITE_VISUAL") == "1";
            bool exterior = readability && fixtureBody == "Jupiter";
            if (lunar || exterior)
            {
                var moon = _system.Require(exterior ? "Jupiter" : "Moon");
                var start = exterior ? ConicOrbit.Circular(moon.Radius * 1.65, moon.Mass, 0, .3).Origin
                    : new OrbitalState(0, new Vec2d(moon.Radius + 1, 0), Vec2d.Zero);
                var lunarFlight = new FlightSimulator(_system, _sim.Vessel, moon, start);
                _fleet!.Clear();
                _fleet.Adopt(lunarFlight);
                ActivateFlight(lunarFlight);
            }
            if (satelliteVisual)
            {
                // Perfil visual cercano; no representa un viaje desde la Tierra.
                var body = _system.Require(fixtureBody!);
                var orbit = ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3);
                var fixture = new FlightSimulator(_system, _sim.Vessel, body, orbit.Origin);
                _fleet!.Clear();
                _fleet.Adopt(fixture);
                ActivateFlight(fixture);
            }
            var original = _sim;
            bool namedPlans = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_NAMED_PLANS") == "1";
            bool compactPlans = namedPlans && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_PLANS_SMALL") == "1";
            var expectedSize = compactPlans ? new Vector2I(960, 540)
                : english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            if (readability)
            {
                // El gestor de ventanas del runner ajusta la geometría inicial.
                // La prueba exige el tamaño real luego de abrir la escena.
                tree.Root.ContentScaleSize = expectedSize;
                tree.Root.Size = expectedSize;
            }

            await Frames();
            if (satelliteVisual)
                _renderer.Zoom = .08;
            else if (!exterior)
                await Press(FixedKey(KeyBindings.Fixed.OrbitJump));
            Need(_sim.CurrentOrbit is { IsClosed: true }, "el banco no preparó una órbita visible");
            if (readability)
            {
                // Caso de la elipse; no sustituye la nave ni cambia el resultado
                // de los mandos. La altura de cada marca sale del estado real.
                _sim.RigidBody.Velocity *= 1.0125;
                Need(_sim.CurrentBody.HasAtmosphere == !(lunar || satelliteVisual), "cuerpo atmosférico incorrecto");
            }
            await Press(FixedKey(KeyBindings.Fixed.Map));
            Need(_renderer.MapMode && !_renderer.SystemView, "la tecla de mapa dejó de funcionar");

            var menu = Find<PanelContainer>("MapMenu");
            var readout = Find<PanelContainer>("MapReadout");
            var close = Find<Button>("MapClose");
            var realTime = Find<Button>("MapRealTime");
            var options = Find<Button>("MapOptions");
            var switchView = Find<Button>("MapSwitchView");
            var more = Find<Button>("MapMore");
            var nextTarget = Find<Button>("MapNextTarget");
            var clearTarget = Find<Button>("MapClearTarget");

            var viewport = GetViewport().GetVisibleRect();
            if (readability)
                Need(viewport.Size == new Vector2(expectedSize.X, expectedSize.Y),
                    $"viewport inesperado: {viewport.Size}, esperado={expectedSize}");
            var disc = _renderer.MapDiscFor(viewport.Size);
            Need(!menu.IsVisibleInTree() && readout.IsVisibleInTree()
                && close.IsVisibleInTree() && realTime.IsVisibleInTree(), "no abre plegado o faltan los mandos principales");
            string fuel = Find<Label>("MapFuel").Text;
            Need(close.Text == (english ? "Close map" : "Cerrar mapa")
                && realTime.Text == (english ? "Real time" : "Tiempo real")
                && Find<Label>("MapAltitude").Text.Length > 0
                && (fuel.EndsWith(" t", StringComparison.Ordinal)
                    || (satelliteVisual && fuel.EndsWith(" kg", StringComparison.Ordinal))),
                "faltan localización o lecturas");
            Need(viewport.Encloses(readout.GetGlobalRect()) && !readout.GetGlobalRect().Intersects(close.GetGlobalRect()),
                "la telemetría y los mandos se superponen");
            if (satelliteVisual)
            {
                Need(!string.IsNullOrWhiteSpace(output), "falta destino para las capturas del satélite");
                SetProcess(false);
                SetPhysicsProcess(false);
                _hud.ShowMessage(string.Empty);
                await Frames();
                await VerifySatelliteVisual();
                await Click(close);
                Need(!_renderer.MapMode && !_renderer.SystemView && ReferenceEquals(original, _sim),
                    "Cerrar mapa no restauró la nave de prueba en vuelo");
                GD.Print($"MAINMAPSATELLITE OK body={fixtureBody} geometry=True outside=0 fallback=True cache=1 farIdle=True pointer=True mouse=True");
                tree.Quit(0);
                return;
            }

            _hud.ShowMessage("Control de aviso visible");
            await Frames();
            var message = _hud.MeasureMessage();
            Need(message.Text == "Control de aviso visible"
                && message.Bounds.Position.Y >= readout.GetGlobalRect().End.Y,
                "el aviso no quedó debajo de las lecturas");
            _hud.ShowMessage(string.Empty);
            await Frames();
            if (!exterior && !string.IsNullOrWhiteSpace(output))
            {
                Need(disc.Radius >= WorldRenderer.MapPlanetVolumeMinRadius,
                    "la vista para la captura quedó demasiado lejos para mostrar volumen");
                for (int i = 0; i < 30 && _renderer.MapPlanetVolumeCompleted == 0; i++)
                    await Frames();
                Need(_renderer.MapPlanetVolumeCompleted > 0 && !_renderer.MapPlanetVolumePending,
                    "el mapa compacto no llegó a mostrar el volumen antes de la captura");
            }
            await Capture("plegado");
            bool depthProbe = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_DEPTH_PROBE") == "1";
            if (depthProbe)
                ProbeMapBackdrop();
            if (System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_DEPTH_PERF") == "1")
            {
                await MeasureBackdrop();
                tree.Quit(0);
                return;
            }
            if (exterior && depthProbe)
            {
                Need(_renderer.MapMarkers.Any(marker => marker.Active && marker.Color == WorldRenderer.MapFocusColor)
                    && WorldRenderer.MapApsides(_sim.CurrentOrbit, _sim.CurrentBody.Radius) is not null,
                    "el mapa exterior no muestra nave activa u órbita válida");
                await VerifyBackdropZoom();
                GD.Print("MAINMAPDEPTHOUTER OK body=Jupiter orbit=True marker=True zoom=True");
                tree.Quit(0);
                return;
            }
            var discBeforeMenu = _renderer.MapDiscFor(viewport.Size);
            var activeBody = _sim.CurrentBody;
            var zoomBeforeMenu = _renderer.Zoom;

            await Click(options);
            Need(menu.IsVisibleInTree() && !clearTarget.IsVisibleInTree()
                && viewport.Encloses(menu.GetGlobalRect())
                && !menu.GetGlobalRect().HasPoint(viewport.GetCenter()),
                "el menú no cabe o muestra Quitar sin destino");
            // La simulación sigue avanzando entre clics: la apoapsis
            // osculante puede cambiar sin que se haya tocado el encuadre.
            var discAfterMenu = _renderer.MapDiscFor(viewport.Size);
            Need(ReferenceEquals(activeBody, _sim.CurrentBody) && _renderer.Zoom == zoomBeforeMenu
                 && discBeforeMenu.Center.DistanceTo(discAfterMenu.Center) <= 0.25f
                 && System.Math.Abs(discBeforeMenu.Radius - discAfterMenu.Radius) <= 0.25f,
                $"el menú alteró la proyección: {discBeforeMenu} → {discAfterMenu}");
            if (namedPlans)
            {
                // Esta ejecución prueba la biblioteca también a 960×540. El
                // banco separado de transferencia acredita el encuentro en
                // Tierra a 720p y 1080p, con sus propios perfiles y capturas.
                await VerifyNamedPlanConsultation();
                if (menu.IsVisibleInTree())
                    await Click(options);
                await Click(close);
                Need(!_renderer.MapMode && !_renderer.SystemView && ReferenceEquals(original, _sim),
                    "cerrar el mapa tras consultar planos no devolvió la misma nave al vuelo");
                GD.Print($"MIS PLANOS MAPA CIERRE OK size={expectedSize.X}x{expectedSize.Y} sameFlight=True");
                tree.Quit(0);
                return;
            }
            if (maneuverPreview)
                await VerifyManeuverPreview();
            if (!lunar)
            {
                await Click(nextTarget);
                Need(_target is not null && clearTarget.IsVisibleInTree(), "no se eligió el destino mediante el mando");
            }
            else
                Need(!nextTarget.IsVisibleInTree(), "el menú lunar presenta un destino inexistente");

            if (readability)
                await VerifyOrbitalReadability();
            if (warpSteps)
                await VerifyWarpStepButtons();

            await Capture("menu");
            if (!lunar && readability)
                await VerifyTransferWindow();
            if (!lunar)
                await Click(clearTarget);
            Need(_target is null && !clearTarget.IsVisibleInTree(), "no se quitó el destino o el mando quedó visible");

            await Click(more);
            Need(more.ButtonPressed, "no se muestran los datos a demanda");
            await Click(options);
            Need(!menu.IsVisibleInTree() && !more.ButtonPressed, "cerrar el menú no plegó los datos");
            Warp.Increase();
            await Frames();
            double flightTime = _sim.Time;
            Need(Warp.Index > 0, "falló la preparación del control de reloj");
            await Click(realTime);
            Need(Warp.Index == 0 && _sim.Time >= flightTime && ReferenceEquals(_sim, original),
                "Tiempo real no volvió a ×1 o alteró la nave/tiempo de la misión");

            await Click(options);
            await Click(switchView);
            Need(_renderer.SystemView && !_renderer.MapMode, "la vista del sistema no es exclusiva");
            if (depthProbe) await Capture("sistema");
            await Click(switchView);
            Need(!_renderer.SystemView && _renderer.MapMode, "no se recuperó el mapa orbital");
            await Click(close);
            Need(!close.IsVisibleInTree() && !_renderer.SystemView && !_renderer.MapMode
                && ReferenceEquals(_sim, original), "Cerrar mapa no restauró el vuelo");
            await Capture("vuelo");
            if (readability)
            {
                // Volvemos cerca del suelo con la tecla que usa el jugador.
                await Press(FixedKey(KeyBindings.Fixed.SurfaceJump));
                await Press(FixedKey(KeyBindings.Fixed.Map));
                await Click(options);
                Need(_hud.FindChild("MapWarpRates", true, false) is null,
                    "Opciones conserva accesos duplicados de velocidad");
                Need(Warp.Index == 0 && _sim.Warp.Index == 0, "la nave no empezó a tiempo real");
                if (!lunar)
                {
                    await Click(nextTarget);
                    await Click(Find<Button>("MapWindowAccess"));
                    Need(Find<Button>("MapWindowJump").Disabled && !Find<Button>("MapWindowMarker").IsVisibleInTree()
                        && Find<Label>("MapWindowResult").Text.Contains(english ? "orbit" : "órbita"),
                        "un destino sin plan mostró una salida falsa o no explicó cómo planificar");
                    await Capture("ventana-sin-plan");
                    await Click(Find<Button>("MapWindowClose"));
                    await Click(options);
                    await Click(clearTarget);
                }
                if (warpSteps)
                {
                    var moreWarp = Find<Button>("MapWarpIncrease");
                    for (int step = 0; step < Warp.MaxPhysicsIndex; step++)
                    {
                        Need(!moreWarp.Disabled, "no se alcanzan todos los escalones físicos cerca del suelo");
                        await Click(moreWarp);
                    }
                    int physicalIndex = _sim.Warp.Index;
                    Need(physicalIndex == Warp.MaxPhysicsIndex && moreWarp.Disabled
                        && moreWarp.TooltipText.Contains(lunar
                            ? (english ? "altitude" : "altura")
                            : (english ? "atmosphere" : "atmósfera"), StringComparison.OrdinalIgnoreCase),
                        $"el botón no explicó el bloqueo: {moreWarp.TooltipText}");
                    await Click(moreWarp);
                    Need(_sim.Warp.Index == physicalIndex, "el botón bloqueado saltó a rieles");
                    await Capture("tiempo-bloqueado");
                    await Click(realTime);
                    Need(_sim.Warp.Index == 0, "Tiempo real no regresó desde el último escalón físico");
                    GD.Print($"MAINMAPWARPSTEPS OK body={_sim.CurrentBody.CodeName} click=True shortcuts=True "
                        + "effective=True nearSurfaceBlocked=True plainApsides=True warmMarker=True heading=True");
                }
                if (!lunar)
                    Need(_sim.CurrentBody.IsInsideAtmosphere(_sim.RigidBody.Position), "el caso de Tierra no cruzó el guardia atmosférico");
                Need(_renderer.BuildMapLabels(viewport.Size).All(label => !label.Text.StartsWith("Ap ")
                    && !label.Text.StartsWith("Pe ")), "una nave sin órbita estable tiene Ap/Pe falsos");
                await Capture("superficie");
                GD.Print($"MAINMAPREADABLE OK body={_sim.CurrentBody.CodeName} active=True apsides=True "
                    + "bounds=True warpStepButtons=True nearSurfaceBlocked=True atmosphere=" + (lunar ? "False" : "True"));
            }

            if (readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_BACKDROP_ZOOM") == "1")
                await VerifyBackdropZoom();

            async Task VerifyBackdropZoom()
            {
                double oldZoom = _renderer.Zoom;
                float oldRadius = _renderer.MapDiscFor(viewport.Size).Radius;
                var cached = _renderer.MapBackdropTextureForTest;
                Need(cached is not null, "el fondo estelar no generó textura");
                byte[] originalSky = SampleSky();
                await Press(KeyMap.KeyFor(KeyAction.ZoomOut));
                Need(_renderer.Zoom < oldZoom && _renderer.MapDiscFor(viewport.Size).Radius < oldRadius,
                    "el zoom del jugador no cambió la proyección");
                Need(ReferenceEquals(cached, _renderer.MapBackdropTextureForTest)
                    && originalSky.AsSpan().SequenceEqual(SampleSky()),
                    "el zoom movió el cielo o recreó la textura");
                await Capture("zoom");
                await Press(KeyMap.KeyFor(KeyAction.ZoomIn));
                Need(_renderer.Zoom == oldZoom && ReferenceEquals(cached, _renderer.MapBackdropTextureForTest),
                    "el zoom no se restauró o cambió la textura");
                GD.Print($"MAINMAPBACKDROPZOOM OK body={_sim.CurrentBody.CodeName} key=True cache=True skyPixels=4096");
            }

            GD.Print($"MAINCOMPACTMAP OK {viewport.Size.X:0}x{viewport.Size.Y:0} lang={(english ? "en" : "es")} "
                + "folded=True alert=True clock=True target=True system=True flightRestored=True");
            tree.Quit(0);

            T Find<T>(string name) where T : Control => _hud.FindChild(name, true, false) as T
                ?? throw new InvalidOperationException($"Control no encontrado: {name}");

            static void Need(bool condition, string error)
            {
                if (!condition) throw new InvalidOperationException(error);
            }

            void ProbeMapBackdrop()
            {
                Need(_renderer.MapBackdropBuilds == 1, "el cielo no usa una sola textura");
                var tex = _renderer.MapBackdropTextureForTest ?? throw new InvalidOperationException("sin cielo");
                using var sky = tex.GetImage();
                sky.Convert(Image.Format.Rgb8);
                var rgb = sky.GetData();
                byte[] gutter = new byte[rgb.Length];
                int idx = 0;
                long centerBlue = 0;
                int corePixels = 0;
                for (int y = 0; y < sky.GetHeight(); y++)
                for (int x = 0; x < sky.GetWidth(); x++)
                {
                    float u = (x + .5f) / sky.GetWidth();
                    float v = (y + .5f) / sky.GetHeight();
                    int p = (y * sky.GetWidth() + x) * 3;
                    if (u < .129f || u > .771f || v < .239f || v > .791f)
                    {
                        gutter[idx++] = rgb[p];
                        gutter[idx++] = rgb[p + 1];
                        gutter[idx++] = rgb[p + 2];
                    }
                    if (u > .42f && u < .54f && v > .43f && v < .55f)
                    {
                        centerBlue += rgb[p + 2];
                        corePixels++;
                    }
                }
                using var frame = GetViewport().GetTexture().GetImage();
                Rect2 r = close.GetGlobalRect();
                var crop = new Rect2I((int)r.Position.X + 2, (int)r.Position.Y + 2, (int)r.Size.X - 4, (int)r.Size.Y - 4);
                using var button = frame.GetRegion(crop);
                string edge = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(gutter.AsSpan(0, idx)));
                string hud = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(button.GetData()));
                string all = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(rgb));
                GD.Print(FormattableString.Invariant($"MAINMAPDEPTH METRIC body={_sim.CurrentBody.CodeName} edge={edge} hud={hud} all={all} protected={idx / 3} blue={centerBlue / (double)corePixels:F2} buildMs={_renderer.MapBackdropBuildMs:F2} builds={_renderer.MapBackdropBuilds}"));
            }

            async Task MeasureBackdrop()
            {
                var oldVsync = DisplayServer.WindowGetVsyncMode();
                bool oldPause = tree.Paused;
                int oldLimit = Engine.MaxFps;
                const int samples = 240;
                try
                {
                    DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
                    Need(DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled,
                        "el modo de ventana no permite medir sin sincronización vertical");
                    Engine.MaxFps = 0;
                    tree.Paused = true;
                    // Los seis tramos se ejecutan sin recargar texturas/órbitas.
                    // Lectura en espejo: plano, doble, reemplazo, reemplazo, doble, plano.
                    var sequence = new[] { WorldRenderer.MapSkyMeasureMode.Flat,
                        WorldRenderer.MapSkyMeasureMode.Overlay, WorldRenderer.MapSkyMeasureMode.Replace,
                        WorldRenderer.MapSkyMeasureMode.Replace, WorldRenderer.MapSkyMeasureMode.Overlay,
                        WorldRenderer.MapSkyMeasureMode.Flat };
                    var times = new Dictionary<WorldRenderer.MapSkyMeasureMode, List<double>>();
                    for (int pair = 0; pair < sequence.Length; pair++)
                    {
                        var mode = sequence[pair];
                        _renderer.MapSkyBenchmark = mode;
                        for (int i = 0; i < 32; i++) await Redraw();
                        if (!times.TryGetValue(mode, out var runs))
                            times[mode] = runs = new List<double>(2 * samples);
                        var segment = new double[samples];
                        ulong previous = Godot.Time.GetTicksUsec();
                        for (int i = 0; i < samples; i++)
                        {
                            await Redraw();
                            ulong now = Godot.Time.GetTicksUsec();
                            double ms = (now - previous) / 1000d;
                            previous = now;
                            runs.Add(ms);
                            segment[i] = ms;
                        }
                        if (pair < 3) await Capture("cadencia-" + mode.ToString().ToLowerInvariant());
                        GD.Print(FormattableString.Invariant($"MAINMAPDEPTH FRAME pair={pair + 1} mode={mode} frames={samples} p50={P(segment, .50):F2} p99={P(segment, .99):F2} slow={segment.Count(x => x > 33.3)}"));
                    }
                    var flat = times[WorldRenderer.MapSkyMeasureMode.Flat].ToArray();
                    var overlay = times[WorldRenderer.MapSkyMeasureMode.Overlay].ToArray();
                    var replace = times[WorldRenderer.MapSkyMeasureMode.Replace].ToArray();
                    double a = P(flat, .99), b = P(overlay, .99), c = P(replace, .99);
                    int slowFlat = flat.Count(x => x > 33.3), slowReplace = replace.Count(x => x > 33.3);
                    bool accepted = c <= 33.3 && c <= a + 4.0 && slowReplace <= slowFlat + 10;
                    GD.Print(FormattableString.Invariant($"MAINMAPDEPTH PERF samples=480 flatP99={a:F2} overlayP99={b:F2} replaceP99={c:F2} flatSlow={slowFlat} replaceSlow={slowReplace} withinBudget={accepted}"));
                    Need(_renderer.MapBackdropBuilds == 1, "el banco no reutilizó la textura");
                }
                finally
                {
                    _renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Production;
                    tree.Paused = oldPause;
                    Engine.MaxFps = oldLimit;
                    DisplayServer.WindowSetVsyncMode(oldVsync);
                }

                async Task Redraw()
                {
                    _renderer.QueueRedraw();
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                static double P(double[] values, double percentile)
                {
                    Array.Sort(values);
                    return values[Math.Clamp((int)Math.Ceiling(values.Length * percentile) - 1, 0, values.Length - 1)];
                }
            }

            byte[] SampleSky()
            {
                using var capture = GetViewport().GetTexture().GetImage();
                var rect = new Rect2I(32, expectedSize.Y * 3 / 4, 64, 64);
                using var patch = capture.GetRegion(rect);
                return patch.GetData();
            }

            async Task VerifyNamedPlanConsultation()
            {
                string directory = Path.Combine(GameFlow.UserDataDir, "mis-planos");
                // La prueba exige un perfil de CI aislado; nunca escribe sobre una biblioteca existente.
                Need(!Directory.Exists(directory), "el perfil de consulta debe estar aislado");
                var panel = Find<ColorRect>("MapBlueprintsOverlay");
                var button = Find<Button>("MapBlueprints");
                var back = Find<Button>("MapBlueprintsClose");
                var list = Find<ItemList>("MapBlueprintsList");
                await Click(button);
                Need(panel.IsVisibleInTree() && list.ItemCount == 0 && !Directory.Exists(directory),
                    "consultar el vacío creó una biblioteca o no abrió");
                await Click(back);
                var plano = new Vessel("Águila lunar");
                plano.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
                NamedVesselDesignStore.SaveCopy(directory, "Águila lunar", plano);
                plano.AddPart(PartCatalog.Require("tank_2x4"), 0, -4);
                NamedVesselDesignStore.SaveCopy(directory, "Sonda de relevo", plano);
                Guid corrupt = Guid.NewGuid();
                string bad = Path.Combine(directory, $"{corrupt:N}.json");
                File.WriteAllText(bad, "{roto");
                File.WriteAllText(bad + ".bak", VesselDesignStore.ToJson(plano));
                var before = Directory.GetFiles(directory).ToDictionary(path => path, File.ReadAllText);
                string? gameSave = File.Exists(GameFlow.SavePath) ? File.ReadAllText(GameFlow.SavePath) : null;
                string? draft = File.Exists(GameFlow.DesignPath) ? File.ReadAllText(GameFlow.DesignPath) : null;
                var clock = Warp.Index;
                double throttle = _throttle;
                var body = _sim.CurrentBody;
                var ship = _vessel;
                var target = _target;
                double priorTime = _sim.Time;
                await Click(options);
                await Click(button);
                Need(panel.IsVisibleInTree() && list.ItemCount == 2 && !menu.IsVisibleInTree()
                    && list.GetItemText(0).Contains(english ? "2 parts" : "2 piezas", StringComparison.Ordinal),
                    "el mapa no leyó solo los planos válidos");
                await ClickPoint(list.GlobalPosition + list.GetItemRect(1).GetCenter());
                Need(list.GetSelectedItems() is [1], "el ratón no seleccionó el plano");
                await Press(Key.Up);
                Need(list.GetSelectedItems() is [0], "el teclado no seleccionó el plano");
                await Click(close); // El overlay transparente intercepta el clic de la barra superior.
                Need(panel.IsVisibleInTree(), "el clic atravesó la consulta y cerró el mapa");
                var panelBounds = Find<Panel>("MapBlueprintsPanel").GetGlobalRect();
                Need(viewport.Encloses(panelBounds)
                    && !panelBounds.Intersects(Find<Label>("MapAlert").GetGlobalRect()),
                    "el panel se sale de la vista o se superpone a un aviso crítico");
                await Press(Key.W);
                await Press(FixedKey(KeyBindings.Fixed.Map));
                Need(_renderer.MapMode && !_renderer.SystemView && _throttle == throttle && Warp.Index == clock
                    && ReferenceEquals(ship, _vessel) && ReferenceEquals(body, _sim.CurrentBody)
                    && ReferenceEquals(_sim, original) && _target == target && _sim.Time > priorTime,
                    "la consulta cambió los mandos, la nave, el destino, o detuvo el vuelo");
                await Capture("mis-planos");
                await Press(Key.Escape);
                Need(!panel.IsVisibleInTree() && _renderer.MapMode && !_paused,
                    "Escape salió del mapa o pausó el vuelo en vez de cerrar la consulta");
                Need(Directory.GetFiles(directory).Length == before.Count
                    && before.All(entry => File.ReadAllText(entry.Key) == entry.Value)
                    && (File.Exists(GameFlow.SavePath) ? File.ReadAllText(GameFlow.SavePath) : null) == gameSave
                    && (File.Exists(GameFlow.DesignPath) ? File.ReadAllText(GameFlow.DesignPath) : null) == draft,
                    "la consulta escribió o recuperó archivos");
                await Click(options);
                GD.Print("MIS PLANOS MAPA OK: solo consulta, mandos aislados y archivos intactos");
            }

            async Task Frames()
            {
                for (int i = 0; i < 4; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            async Task Press(Key key, bool shifted = false)
            {
                foreach (bool pressed in new[] { true, false })
                {
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = pressed, ShiftPressed = shifted });
                    Input.FlushBufferedEvents();
                    await Frames();
                }
            }

            async Task Click(Control button)
            {
                Need(button.IsVisibleInTree() && viewport.Encloses(button.GetGlobalRect()),
                    $"Mando fuera de la vista: {button.Name} {button.GetGlobalRect()}");
                await ClickPoint(button.GetGlobalRect().GetCenter());
            }

            async Task ClickPoint(Vector2 location)
            {
                var point = GetViewport().GetFinalTransform() * location;
                foreach (bool pressed in new[] { true, false })
                {
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point,
                    });
                    Input.FlushBufferedEvents();
                    await Frames();
                }
            }

            async Task VerifySatelliteVisual()
            {
                Need(disc.Radius < WorldRenderer.MapPlanetVolumeMinRadius
                    && _renderer.MapPlanetVolumeRequested == 0, "la vista lejana precargó una textura");
                var far = await SatelliteCapture("lejano");
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var farFlat = await SatelliteCapture(null);
                Need(far.AsSpan().SequenceEqual(farFlat) && _renderer.MapPlanetVolumeRequested == 0,
                    "el símbolo lejano cambió o generó una textura");

                _renderer.Zoom = 1;
                var closeDisc = _renderer.MapDiscFor(viewport.Size);
                var point = GetViewport().GetFinalTransform() * (closeDisc.Center + Vector2.Right * closeDisc.Radius * .82f);
                Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
                byte[] before = await SatelliteCapture("anterior");
                var reference = (_sim.CurrentBody, _sim.Time, _sim.RigidBody.Position,
                    _sim.RigidBody.Velocity, _renderer.Zoom, _renderer.Target, _renderer.Prediction);
                var labels = _renderer.MapLabels.ToArray();
                var markers = _renderer.MapMarkers.ToArray();
                Need(closeDisc.Radius > WorldRenderer.MapPlanetVolumeMinRadius
                    && labels.Length > 0 && markers.Any(marker => marker.Active),
                    "faltan la órbita o las marcas del banco cercano");
                _renderer.MapPlanetVolumeForceUnavailableForTest = false;
                for (int i = 0; i < 40 && _renderer.MapPlanetVolumeCompleted == 0; i++)
                {
                    _renderer.QueueRedraw();
                    await Frames();
                }
                byte[] after = await SatelliteCapture("nuevo");
                Need(closeDisc.Equals(_renderer.MapDiscFor(viewport.Size))
                    && labels.SequenceEqual(_renderer.MapLabels) && markers.SequenceEqual(_renderer.MapMarkers)
                    && reference.Equals((_sim.CurrentBody, _sim.Time, _sim.RigidBody.Position,
                        _sim.RigidBody.Velocity, _renderer.Zoom, _renderer.Target, _renderer.Prediction)),
                    "el retrato cambió proyección, nave o selección bajo el mismo puntero");

                int inside = 0, outside = 0, bright = 0, warm = 0, blue = 0;
                float r = closeDisc.Radius + .71f;
                for (int y = 0; y < expectedSize.Y; y++)
                for (int x = 0; x < expectedSize.X; x++)
                {
                    int i = (y * expectedSize.X + x) * 4;
                    if (before.AsSpan(i, 4).SequenceEqual(after.AsSpan(i, 4))) continue;
                    if ((new Vector2(x + .5f, y + .5f) - closeDisc.Center).LengthSquared() > r * r)
                    {
                        outside++;
                        continue;
                    }
                    inside++;
                    if (after[i] > 135 && after[i + 1] > 125) bright++;
                    if (after[i] > 115 && after[i] > after[i + 2] + 30) warm++;
                    if (after[i + 2] > after[i] + 24) blue++;
                }
                bool palette = fixtureBody switch
                {
                    "Io" => warm > 1000 && blue == 0,
                    "Europa" => warm < inside * .72 && blue == 0,
                    "Ganymede" or "Callisto" => bright > 100 && bright < inside * .92 && blue == 0,
                    "Enceladus" or "Dione" => bright > 100 && bright < inside * .92,
                    _ => false,
                };
                Need(outside == 0 && inside > 3500 && palette,
                    $"A/B {fixtureBody}: interior={inside} exterior={outside} claros={bright} cálidos={warm} azul={blue}");
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var fallback = await SatelliteCapture(null);
                _renderer.MapPlanetVolumeForceUnavailableForTest = false;
                Need(before.AsSpan().SequenceEqual(fallback) && _renderer.MapPlanetVolumeCompleted == 1
                    && _renderer.MapPlanetVolumeRequested == 1 && !_renderer.MapPlanetVolumePending,
                    "no se recuperó la vista plana o no se reutilizó el retrato");
                _renderer.Hide();
                _renderer.QueueRedraw();
                await Frames();
                Need(_renderer.MapPlanetVolumeCompleted == 1 && _renderer.MapPlanetVolumeRequested == 1
                    && !_renderer.MapPlanetVolumePending, "el mapa oculto volvió a cargar el retrato");
                _renderer.Show();
                await Frames();
                GD.Print($"MAINMAPSATELLITE PIXELS body={fixtureBody} inside={inside} outside={outside} bright={bright} blue={blue}");
            }

            async Task<byte[]> SatelliteCapture(string? name)
            {
                _renderer.QueueRedraw();
                await Frames();
                using Image image = tree.Root.GetTexture().GetImage();
                Need(!image.IsEmpty() && image.GetSize() == expectedSize, $"captura del satélite tiene tamaño {image.GetSize()}");
                image.Convert(Image.Format.Rgba8);
                if (name is not null)
                    Need(image.SavePng(Path.Combine(output!, stem + "-" + name + ".png")) == Error.Ok,
                        "no se pudo guardar la captura del satélite");
                return image.GetData();
            }

            async Task VerifyOrbitalReadability()
            {
                Need(_renderer.MapMarkers.Any(marker => marker.Active && marker.Color == WorldRenderer.MapFocusColor
                    && marker.Radius == WorldRenderer.FocusMarkerRadius), "la marca activa no se diferenció");
                var apsides = Find<Button>("MapApsides");
                Need(!_renderer.ShowOrbitalApsides, "las ápsides no arrancan plegadas");
                await Click(apsides);
                Need(WorldRenderer.MapApsides(_sim.CurrentOrbit, _sim.CurrentBody.Radius) is not null,
                    "la elipse conocida no produjo ápsides");
                var labels = _renderer.BuildMapLabels(viewport.Size).ToArray();
                var reservations = new List<Rect2>();
                _hud.CopyMapLabelReservations(reservations);
                Need(labels.Count(label => label.Text.StartsWith("Ap ") || label.Text.StartsWith("Pe ")) == 2,
                    "faltan las dos alturas reales");
                if (warpSteps)
                    Need(labels.Any(label => label.Text.StartsWith("Ap ") && label.Ink == WorldRenderer.ApoapsisInk)
                        && labels.Any(label => label.Text.StartsWith("Pe ") && label.Ink == WorldRenderer.PeriapsisInk)
                        && WorldRenderer.ApoapsisInk.B > WorldRenderer.ApoapsisInk.G
                        && WorldRenderer.PeriapsisInk.G > WorldRenderer.PeriapsisInk.B,
                        "Ap y Pe no tienen nombres y colores diferenciados");
                Need(labels.Any(label => label.Text.StartsWith(english ? "Your ship" : "Tu nave")), "falta etiqueta localizada");
                Need(labels.All(label => viewport.Encloses(label.Rect)
                    && reservations.All(rect => !rect.Intersects(label.Rect))),
                    $"etiquetas fuera o sobre mandos: viewport={viewport}, "
                    + $"etiquetas={string.Join("; ", labels.Select(x => $"{x.Text} {x.Rect}"))}, "
                    + $"reservas={string.Join("; ", reservations)}");
                for (int i = 0; i < labels.Length; i++)
                    for (int j = i + 1; j < labels.Length; j++)
                        Need(!labels[i].Rect.Intersects(labels[j].Rect), "se solapan las etiquetas orbitales");
                var before = _sim.RigidBody.Velocity;
                try
                {
                    _sim.RigidBody.Velocity = before * 1.5;
                    Need(_sim.CurrentOrbit is { IsClosed: false }
                        && _renderer.BuildMapLabels(viewport.Size).All(label => !label.Text.StartsWith("Ap ")
                            && !label.Text.StartsWith("Pe ")),
                        "una trayectoria abierta presentó ápsides falsas");
                }
                finally
                {
                    _sim.RigidBody.Velocity = before;
                }

                Need(_hud.FindChild("MapWarpRates", true, false) is null,
                    "Opciones conserva una fila de acceso directo al tiempo");
                await Click(options);
                Need(_renderer.ShowOrbitalApsides && !menu.IsVisibleInTree(), "las marcas opcionales no se sostienen al plegar");
                await Capture("apsides");
                await Click(options);
            }

            async Task VerifyWarpStepButtons()
            {
                var decrease = Find<Button>("MapWarpDecrease");
                var increase = Find<Button>("MapWarpIncrease");
                var clock = Find<Label>("MapClock");
                var plain = Find<Button>("MapApsides");
                Need(clock.Text == "×1" && decrease.Disabled && !increase.Disabled
                    && decrease.GetGlobalRect().End.X <= clock.GetGlobalRect().Position.X
                    && clock.GetGlobalRect().End.X <= increase.GetGlobalRect().Position.X,
                    "los mandos no flanquean el factor visible");
                Need(plain.IsVisibleInTree() && plain.TooltipText.Contains(english ? "Highest point (Ap):" : "Punto más alto (Ap):")
                    && plain.TooltipText.Contains(english ? "Lowest point (Pe):" : "Punto más bajo (Pe):")
                    && viewport.Encloses(plain.GetGlobalRect()),
                    "faltan nombres claros en el detalle o quedaron fuera de pantalla");

                int startIndex = _sim.Warp.Index;
                await Click(increase);
                Need(_sim.Warp.Index == startIndex + 1 && clock.Text == "×2", "el ratón no pasó a ×2");
                await Press(KeyMap.KeyFor(KeyAction.TimeWarpUp));
                Need(_sim.Warp.Index == startIndex + 2 && clock.Text == "×3", "cambió el atajo de subir un escalón");
                await Click(decrease);
                Need(_sim.Warp.Index == startIndex + 1 && clock.Text == "×2", "el ratón no bajó un escalón");
                await Press(KeyMap.KeyFor(KeyAction.TimeWarpDown));
                Need(_sim.Warp.Index == startIndex && clock.Text == "×1", "cambió el atajo de bajar un escalón");

                await Click(increase);
                await Click(increase);
                await Click(increase);
                Need(_sim.Warp.Index == Warp.MaxPhysicsIndex && _sim.Warp.IsPhysicsMode
                    && clock.Text == "×5", "no se alcanzó el ×5 físico");
                await Click(increase);
                Need(_sim.Warp.Index == Warp.MaxPhysicsIndex + 1 && !_sim.Warp.IsPhysicsMode
                    && clock.Text == "×5", "se confundió el ×5 físico con el ×5 en rieles");
                await Click(decrease);
                Need(_sim.Warp.IsPhysicsMode && clock.Text == "×5", "no se recuperó ×5 físico");
                await Click(decrease);
                Need(clock.Text == "×3" && _sim.Warp.Speed == 3, "la lectura no refleja ×3 efectiva");
                Need(_renderer.MapMarkers.Any(marker => marker.Active && marker.Color == WorldRenderer.MapFocusColor
                    && marker.Color.R > .95f && marker.Color.G is > .5f and < .72f && marker.Color.B < .4f),
                    "la flecha de navegación de la nave no utiliza el naranja");
                Vec2d position = _sim.RigidBody.Position;
                Vec2d motion = _sim.RigidBody.Velocity.Normalized * System.Math.Max(position.Magnitude * .09, 2);
                Vector2 difference = _renderer.MapPointFor(viewport.Size, position + motion)
                    - _renderer.MapPointFor(viewport.Size, position);
                Need(_renderer.FocusedMapVelocityDirection is { } arrow
                    && arrow.Dot(difference.Normalized()) > .995f
                    && WorldRenderer.MapNavigationHeading(Vector2.Zero) is null
                    && WorldRenderer.MapNavigationHeading(new Vector2(float.NaN, 1)) is null,
                    "la flecha no sigue el rumbo proyectado o se indica uno falso sin vector");
                await Capture("tiempo-activo");
                await Press(KeyMap.KeyFor(KeyAction.TimeWarpReset));
                Need(clock.Text == "×1" && _sim.Warp.Index == 0, "cambió el atajo de tiempo real");
                await Click(increase);
                double instant = _sim.Time;
                await Click(realTime);
                Need(clock.Text == "×1" && _sim.Warp.Index == 0 && ReferenceEquals(_sim, original)
                    && _sim.Time >= instant && _sim.Time - instant < 1,
                    "Tiempo real no devolvió ×1 a la misma nave sin salto");
            }

            async Task VerifyManeuverPreview()
            {
                var card = Find<PanelContainer>("MapManeuverPreview");
                Need(!card.IsVisibleInTree() && _node is null, "apareció una maniobra no seleccionada");
                double fuelBefore = _sim.Vessel.FuelMass;
                // La misma tecla del jugador crea y ajusta un nodo real.
                await Press(KeyMap.KeyFor(KeyAction.NodeProgradeUp));
                await Press(KeyMap.KeyFor(KeyAction.NodeProgradeUp));
                Need(_node?.ResultingOrbit is not null && _node.TotalDeltaV > 90
                    && ReferenceEquals(_node, _renderer.Node) && ReferenceEquals(_sim, original)
                    && _burnPilot is null && _sim.Vessel.FuelMass == fuelBefore,
                    "el nodo no se preparó por la ruta real o la vista previa consumió combustible");
                Need(!card.IsVisibleInTree(), "la ficha se abrió sin seleccionar su nodo");
                var nodeHit = Find<Button>("MapNodeHit");
                var access = Find<Button>("MapNodeAccess");
                var pilotFold = Find<Button>("MapPilotFold");
                var turnLeft = Find<Button>("MapPilotLeft");
                (Button Button, bool Alternate) ActionForNode(string layout)
                {
                    bool useAlternate = access.IsVisibleInTree();
                    Need(nodeHit.IsVisibleInTree() != useAlternate,
                        $"el nodo perdió el acceso o presenta dos mandos equivalentes ({layout})");
                    var action = useAlternate ? access : nodeHit;
                    var point = _renderer.MapPointFor(viewport.Size, _node!.NodeState.Position);
                    var rect = action.GetGlobalRect();
                    Need(MapPilotReservedSpace is { } pilotSpace
                        && pilotSpace.Encloses(pilotFold.GetGlobalRect())
                        && viewport.Encloses(rect) && rect.GetCenter().DistanceTo(point) < (useAlternate ? 115 : 3)
                        && !rect.Intersects(pilotSpace),
                        $"el acceso a la maniobra tapa Pilotar o no corresponde a su nodo ({layout}): "
                        + $"{rect} / {point}; tira={MapPilotReservedSpace}");
                    return (action, useAlternate);
                }

                Need(!turnLeft.IsVisibleInTree(), "Pilotar no parte plegado");
                ActionForNode("plegado");
                await Click(pilotFold);
                Need(turnLeft.IsVisibleInTree(), "el acceso al nodo impidió abrir Pilotar");
                var expanded = ActionForNode("desplegado");
                await Click(expanded.Button);
                Need(card.IsVisibleInTree() && MapPilotReservedSpace is { } expandedSpace
                    && !card.GetGlobalRect().Intersects(expandedSpace), "la ficha tapa los mandos de Pilotar");
                await Click(Find<Button>("MapNodeClose"));
                await Click(pilotFold);
                Need(!turnLeft.IsVisibleInTree(), "la ficha impidió volver a plegar Pilotar");
                var folded = ActionForNode("plegado de nuevo");
                bool alternate = expanded.Alternate || folded.Alternate;
                await Click(folded.Button);
                Need(card.IsVisibleInTree() && !Find<Label>("MapPlannedTraceLegend").IsVisibleInTree(),
                    "la ficha no parte con el resumen plegado");
                await Click(Find<Button>("MapNodeDetail"));
                bool future = _renderer.Prediction is { Count: > 1 };
                var resulting = _node?.ResultingOrbit ?? throw new InvalidOperationException("sin resultado orbital");
                string result = Find<Label>("MapManeuverResult").Text;
                bool trueResult = WorldRenderer.MapApsides(resulting, _sim.CurrentBody.Radius) is not null
                    ? result.Contains("Pe ") && result.Contains("Ap ")
                    : resulting.IsClosed
                        ? result.Contains(english ? "closed orbit" : "órbita cerrada")
                        : result.Contains(english ? "open trajectory" : "trayectoria abierta");
                Need(card.IsVisibleInTree() && viewport.Encloses(card.GetGlobalRect())
                    && !card.GetGlobalRect().Intersects(close.GetGlobalRect())
                    && !card.GetGlobalRect().HasPoint(viewport.GetCenter())
                    && Find<Label>("MapManeuverData").Text.Contains("100 m/s")
                    && trueResult
                    && Find<Label>("MapCurrentTraceLegend").IsVisibleInTree()
                    && Find<Label>("MapPlannedTraceLegend").IsVisibleInTree()
                    && Find<Label>("MapFutureTraceLegend").IsVisibleInTree() == future,
                    "ficha fuera de la vista, datos incorrectos o leyenda de una capa inexistente");
                _hud.ShowMessage(string.Empty);
                if (warpSteps)
                {
                    await Click(Find<Button>("MapApsides"));
                    bool available = WorldRenderer.MapApsides(resulting, _sim.CurrentBody.Radius) is not null;
                    Need(_renderer.BuildMapLabels(viewport.Size)
                        .Any(label => (label.Text.StartsWith("Pe prev.") || label.Text.StartsWith("Pe est."))
                            && label.Ink == WorldRenderer.MapManeuverTraceInk) == available,
                        "Pe previsto ausente o añadido sin datos");
                }
                await Frames();
                await Capture("maniobra", verifyTraces: true);
                if (warpSteps) await Click(Find<Button>("MapApsides"));
                await Press(KeyMap.KeyFor(KeyAction.NodeClear));
                Need(_node is null && !card.IsVisibleInTree() && _burnPilot is null,
                    "borrar el nodo dejó una ficha obsoleta o arrancó el piloto");
                _hud.ShowMessage(string.Empty);
                GD.Print($"MAINMAPNODE OK body={_sim.CurrentBody.CodeName} actual=True preview=True independentFuture={future} noBurn=True closedResult={resulting.IsClosed} nearbyAccess={alternate}");
            }

            async Task VerifyTransferWindow()
            {
                var marker = Find<Button>("MapWindowMarker");
                var card = Find<PanelContainer>("MapWindowCard");
                var jump = Find<Button>("MapWindowJump");
                var assist = Find<Button>("MapWindowAssist");
                var exit = Find<Button>("MapWindowClose");
                var status = Find<Label>("MapWindowResult");
                _hud.ShowMessage(string.Empty);
                await Click(options);
                _sim.SetOrbit(100_000);
                Warp.Reset();
                var start = _sim.RigidBody.Position;
                var velocity = _sim.RigidBody.Velocity;
                bool found = false;
                for (int step = 0; step < 72; step++)
                {
                    double angle = step * (Math.PI / 36);
                    _sim.RigidBody.Position = start.Rotate(angle);
                    _sim.RigidBody.Velocity = velocity.Rotate(angle);
                    _plan = null;
                    UpdateTransferPlan();
                    await Frames();
                    var candidate = ReadMapTransferWindow(viewport.Size, true);
                    if (marker.IsVisibleInTree() && candidate is { CanJump: true, Wait: > 45, Encounter: not null })
                    {
                        found = true;
                        break;
                    }
                }
                Need(found, "no se encontró caso lunar de ventana visible y encuentro previsto real");
                await Capture("ventana-marca");
                _manualStageIgnition = true;
                _stageAwaitingIgnition = true;
                try
                {
                    var assisted = ReadMapTransferWindow(viewport.Size, false);
                    Need(assisted is { CanJump: true, CanAssist: false }
                        && assisted.Value.Reason == StageAssistanceBlock(),
                        "el modo de etapas mezcló avance sin empuje con transferencia asistida");
                    StartMapAssistedTransfer();
                    Need(_transferPilot is null && _stageAwaitingIgnition,
                        "la transferencia asistida se saltó la confirmación de etapa");
                    _hud.ShowMessage(string.Empty);
                    GD.Print("ETAPAS TRANSFERENCIA OK avanzar=True asistenciaBloqueada=True");
                }
                finally
                {
                    _manualStageIgnition = _stageAwaitingIgnition = false;
                }
                var reference = ReadMapTransferWindow(viewport.Size, true)!.Value;
                var route = _renderer.MapWindowRoute ?? throw new InvalidOperationException("sin tramo real desde la ventana");
                var departurePoint = _renderer.MapPointFor(viewport.Size, route.PositionAtFraction(0));
                Need(reference.Marker.HasValue && marker.GetGlobalRect().GetCenter().DistanceTo(reference.Marker.Value) < 3
                    && departurePoint.DistanceTo(reference.Marker.Value) < 0.1
                    && departurePoint.DistanceTo(reference.Ship) > 40,
                    "el tramo no sale del marcador calculado o se confundió con la posición actual");
                await Click(marker);
                Need(card.IsVisibleInTree() && !menu.IsVisibleInTree() && !jump.Disabled && !assist.Disabled
                    && !card.GetGlobalRect().HasPoint(reference.Ship)
                    && status.Text.Contains(english ? "Encounter predicted" : "Encuentro previsto")
                    && Find<Label>("MapWindowData").Text.Contains("Δv"),
                    "no apareció la ficha contextual, tapó la nave o no usó la previsión");
                await Capture("ventana-ficha", verifyWindowTrace: true);
                var fuel = _sim.Vessel.FuelMass;
                var engines = _sim.Vessel.Parts.Select(p => p.EngineOn).ToArray();
                double beforeClose = _sim.Time;
                await Click(exit);
                Need(!card.IsVisibleInTree() && !Piloting && _sim.Time - beforeClose < 1,
                    "cerrar la ventana debía dejar intactos el plan y el tiempo");
                await Click(marker);
                await Click(Find<Button>("MapWarpIncrease"));
                double intendedTime = _plan!.NextWindowTime;
                await Click(jump);
                Need(_mapWindowArrived && _sim.Time >= intendedTime && _sim.Time - intendedTime < 1
                    && Warp.Index == 0 && _sim.Warp.Index == 0 && !Piloting && _sim.Throttle == 0
                    && fuel == _sim.Vessel.FuelMass && engines.SequenceEqual(_sim.Vessel.Parts.Select(p => p.EngineOn)),
                    "el ratón no adelantó hasta la ventana, no volvió a tiempo real o hubo un encendido");
                Need(Find<Label>("MapWindowData").Text.Contains(english ? "At the window" : "En la ventana")
                    && !Find<Label>("MapWindowData").Text.Contains(english ? "Next departure" : "Próxima salida")
                    && jump.Disabled && !assist.Disabled,
                    "la ficha confundió la salida recién alcanzada con la siguiente o dejó avanzar otra vez");
                await Capture("ventana-llegada");
                double atWindow = _sim.Time;
                await Press(KeyMap.KeyFor(KeyAction.Transfer), shifted: true);
                Need(_sim.Time >= atWindow && _sim.Time - atWindow < 1 && !Piloting,
                    "Mayús+G volvió a adelantar a otra ventana al confirmar la llegada");
                await Click(exit);

                // Órbita osculante con Pe bajo. La ventana geométrica sigue
                // siendo válida, pero los rieles se cortan antes por la trayectoria.
                _mapWindowArrived = false;
                bool conflict = false;
                for (int step = 0; step < 72; step++)
                {
                    _sim.SetOrbit(100_000, (step + 15) * (Math.PI / 36));
                    _sim.RigidBody.Velocity *= 0.91;
                    _plan = null;
                    UpdateTransferPlan();
                    await Frames();
                    var candidate = ReadMapTransferWindow(viewport.Size, true);
                    if (marker.IsVisibleInTree() && candidate is { CanJump: true, Wait: > 420, Encounter: null }
                        && candidate.Value.Wait < 540)
                    {
                        conflict = true;
                        break;
                    }
                }
                Need(conflict, "no se preparó una trayectoria con corte natural antes de la ventana");
                await Click(marker);
                Need(status.Text.Contains(english ? "No encounter confirmed" : "Sin encuentro confirmado")
                    && _renderer.MapWindowRoute is null && assist.Disabled && !jump.Disabled,
                    "el caso sin encuentro dibuja un tramo engañoso, ofrece piloto o no avisa");
                await Capture("ventana-sin-encuentro");
                double beforeCut = _sim.Time;
                double planCut = _plan!.NextWindowTime;
                await Click(jump);
                Need(!_mapWindowArrived && _sim.Time > beforeCut + 1 && _sim.Time < planCut - 1
                    && status.Text.Contains(english ? "Advance interrupted" : "Avance interrumpido")
                    && status.Text.Contains(english ? "atmosphere" : "atmósfera") && jump.Disabled
                    && _sim.Throttle == 0 && _sim.Warp.Index == 0 && !Piloting
                    && fuel == _sim.Vessel.FuelMass && engines.SequenceEqual(_sim.Vessel.Parts.Select(p => p.EngineOn)),
                    "el avance cortado se etiquetó como llegada, no informó tiempo efectivo o alteró la propulsión");
                await Capture("ventana-avance-interrumpido");
                await Click(exit);
                await Click(options);
                GD.Print($"MAINMAPWINDOW OK body={_sim.CurrentBody.CodeName} marker=True realEncounter=True noBurn=True timeReal=True canceled=True interrupted=True noFalseEncounter=True origin=True atmosphericRetryBlocked=True atWindowCardPinned=True");
            }

            async Task Capture(string suffix, bool verifyTraces = false, bool verifyWindowTrace = false)
            {
                if (string.IsNullOrEmpty(output)) return;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Directory.CreateDirectory(output);
                var path = Path.Combine(output, $"{stem}-{suffix}.png");
                var image = GetViewport().GetTexture().GetImage();
                Need(image is not null && !image.IsEmpty()
                    && (!readability || image.GetSize() == expectedSize) && image.SavePng(path) == Error.Ok,
                    $"No se pudo guardar la captura nativa {suffix}: {image?.GetSize()}, esperado={expectedSize}");

                if (verifyWindowTrace && image is not null && _renderer.MapWindowRoute is { } transferRoute)
                {
                    if (image.GetFormat() != Image.Format.Rgba8) image.Convert(Image.Format.Rgba8);
                    var pathPoint = _renderer.MapPointFor(viewport.Size, transferRoute.PositionAtFraction(1.0 / 160));
                    int hits = 0;
                    for (int y = Math.Max(0, (int)pathPoint.Y - 12); y < Math.Min(image.GetHeight(), (int)pathPoint.Y + 13); y++)
                    for (int x = Math.Max(0, (int)pathPoint.X - 12); x < Math.Min(image.GetWidth(), (int)pathPoint.X + 13); x++)
                    {
                        var pixel = image.GetPixel(x, y);
                        if (pixel.R > 0.75f && pixel.G > 0.66f && pixel.G < pixel.R && pixel.B < 0.43f)
                            hits++;
                    }
                    Need(hits > 0, "la propuesta amarilla no comienza en el tramo salido de la marca");
                    GD.Print($"MAINMAPWINDOW PIXELS originYellow={hits}");
                }

                if (verifyTraces && image is not null)
                {
                    if (image.GetFormat() != Image.Format.Rgba8) image.Convert(Image.Format.Rgba8);
                    byte[] pixels = image.GetData();
                    var disk = _renderer.MapDiscFor(viewport.Size);
                    var reservations = new List<Rect2>();
                    _hud.CopyMapLabelReservations(reservations);
                    int orbit = 0, predicted = 0;
                    for (int y = 0; y < expectedSize.Y; y++)
                    for (int x = 0; x < expectedSize.X; x++)
                    {
                        int offset = (y * expectedSize.X + x) * 4;
                        byte r = pixels[offset], g = pixels[offset + 1], b = pixels[offset + 2];
                        bool cyan = r < 160 && g > 170 && b > 225;
                        bool warmPath = r > 205 && g is > 100 and < 185 && b is > 40 and < 125;
                        if (!cyan && !warmPath) continue;
                        var point = new Vector2(x, y);
                        if (point.DistanceSquaredTo(disk.Center) < disk.Radius * disk.Radius
                            || reservations.Any(rect => rect.HasPoint(point)))
                            continue;
                        if (cyan) orbit++;
                        if (warmPath) predicted++;
                    }
                    Need(orbit > 350 && predicted > 250,
                        $"las trazas no se distinguen fuera del planeta y del menú: actual={orbit} resultado={predicted}");
                    GD.Print($"MAINMAPNODE PIXELS actual={orbit} result={predicted}");
                }
            }
        }
        catch (Exception error)
        {
            GD.PushError($"MAINCOMPACTMAP FAIL {error}");
            GetTree().Quit(1);
        }
    }
}
