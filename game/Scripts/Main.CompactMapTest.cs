using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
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
            var tree = GetTree();
            string stem = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_CAPTURE_NAME") ?? "mapa";
            string? output = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_CAPTURE_DIR");
            bool english = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_ENGLISH") == "1";
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            bool readability = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_READABILITY") == "1";
            bool maneuverPreview = readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_NODE_PREVIEW") == "1";
            bool warpSteps = readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_WARP_STEPS") == "1";
            bool lunar = readability && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_BODY") == "Moon";
            if (lunar)
            {
                var moon = _system.Require("Moon");
                var start = new OrbitalState(0, new Vec2d(moon.Radius + 1, 0), Vec2d.Zero);
                var lunarFlight = new FlightSimulator(_system, _sim.Vessel, moon, start);
                _fleet!.Clear();
                _fleet.Adopt(lunarFlight);
                ActivateFlight(lunarFlight);
            }
            var original = _sim;
            var expectedSize = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            if (readability)
            {
                // El gestor de ventanas del runner ajusta la geometría inicial.
                // La prueba exige el tamaño real luego de abrir la escena.
                tree.Root.ContentScaleSize = expectedSize;
                tree.Root.Size = expectedSize;
            }

            tree.Root.GrabFocus();
            await Frames();
            await Press(FixedKey(KeyBindings.Fixed.OrbitJump));
            Need(_sim.CurrentOrbit is { IsClosed: true }, "el banco no preparó una órbita visible");
            if (readability)
            {
                // Caso de la elipse; no sustituye la nave ni cambia el resultado
                // de los mandos. La altura de cada marca sale del estado real.
                _sim.RigidBody.Velocity *= 1.0125;
                Need(_sim.CurrentBody.HasAtmosphere != lunar, "cuerpo atmosférico incorrecto");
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
            Need(close.Text == (english ? "Close map" : "Cerrar mapa")
                && realTime.Text == (english ? "Real time" : "Tiempo real")
                && Find<Label>("MapAltitude").Text.Length > 0
                && Find<Label>("MapFuel").Text.EndsWith(" t", StringComparison.Ordinal),
                "faltan localización o lecturas");
            Need(viewport.Encloses(readout.GetGlobalRect()) && !readout.GetGlobalRect().Intersects(close.GetGlobalRect()),
                "la telemetría y los mandos se superponen");
            _hud.ShowMessage("Control de aviso visible");
            await Frames();
            var message = _hud.MeasureMessage();
            Need(message.Text == "Control de aviso visible"
                && message.Bounds.Position.Y >= readout.GetGlobalRect().End.Y,
                "el aviso no quedó debajo de las lecturas");
            _hud.ShowMessage(string.Empty);
            await Frames();
            if (!string.IsNullOrWhiteSpace(output))
            {
                Need(disc.Radius >= WorldRenderer.MapPlanetVolumeMinRadius,
                    "la vista para la captura quedó demasiado lejos para mostrar volumen");
                for (int i = 0; i < 30 && _renderer.MapPlanetVolumeCompleted == 0; i++)
                    await Frames();
                Need(_renderer.MapPlanetVolumeCompleted > 0 && !_renderer.MapPlanetVolumePending,
                    "el mapa compacto no llegó a mostrar el volumen antes de la captura");
            }
            await Capture("plegado");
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

            byte[] SampleSky()
            {
                using var capture = GetViewport().GetTexture().GetImage();
                var rect = new Rect2I(32, expectedSize.Y * 3 / 4, 64, 64);
                using var patch = capture.GetRegion(rect);
                return patch.GetData();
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
                var point = GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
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
                bool alternate = access.IsVisibleInTree();
                Need(nodeHit.IsVisibleInTree() != alternate, "el nodo perdió el acceso o presenta dos mandos equivalentes");
                var actionable = alternate ? access : nodeHit;
                var nodePoint = _renderer.MapPointFor(viewport.Size, _node!.NodeState.Position);
                var actionRect = actionable.GetGlobalRect();
                Need(viewport.Encloses(actionRect) && actionRect.GetCenter().DistanceTo(nodePoint) < (alternate ? 115 : 3)
                    && (MapPilotReservedSpace is not { } pilotSpace || !actionRect.Intersects(pilotSpace)),
                    $"el acceso a la maniobra tapa Pilotar o no corresponde a su nodo: {actionRect} / {nodePoint}");
                await Click(actionable);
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
                var pilotFold = Find<Button>("MapPilotFold");
                var pilotMotor = Find<Button>("MapPilotMotor");
                await Click(pilotFold);
                _manualStageIgnition = true;
                _stageAwaitingIgnition = true;
                await Frames();
                var engineBeforeBlockedClicks = _vessel.Parts.Select(p => p.EngineOn).ToArray();
                string ignite = english ? "Ignite next stage" : "Encender siguiente";
                Need(MapPilotReservedSpace is { } pilotRect && !card.GetGlobalRect().Intersects(pilotRect)
                    && assist.Disabled && !jump.Disabled && pilotMotor.Disabled
                    && status.Text.Contains(ignite) && pilotMotor.TooltipText.Contains(ignite),
                    "el mapa tapa un control o no distingue avanzar de la ignición de etapa pendiente");
                double beforeBlockedClicks = _sim.Time;
                await Click(pilotMotor);
                await Click(assist);
                await Press(KeyMap.KeyFor(KeyAction.Transfer));
                Need(_stageAwaitingIgnition && !Piloting && _sim.Time - beforeBlockedClicks < 1
                    && engineBeforeBlockedClicks.SequenceEqual(_vessel.Parts.Select(p => p.EngineOn)),
                    "motor del mapa, asistencia o G evitaron el encendido explícito tras separar");
                _stageAwaitingIgnition = false;
                _manualStageIgnition = false;
                await Click(pilotFold);
                Need(!assist.Disabled && !jump.Disabled && !Piloting, "no se recuperó la ficha al salir del modo manual");
                _hud.ShowMessage(string.Empty);
                await Frames();
                GD.Print("MAINMAPSTAGEJOIN OK pending=True motorBlocked=True assistBlocked=True keyboardBlocked=True timeOnlyAvailable=True reservations=True");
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
