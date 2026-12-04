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
            string? fixtureBody = System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_BODY");
            bool lunar = readability && fixtureBody == "Moon";
            bool marsVisual = readability && fixtureBody == "Mars"
                && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_MARS_VISUAL") == "1";
            bool outerGalileanVisual = readability && (fixtureBody is "Ganymede" or "Callisto")
                && System.Environment.GetEnvironmentVariable("ORS_MAIN_MAP_OUTER_GALILEAN_VISUAL") == "1";
            if (lunar || marsVisual || outerGalileanVisual)
            {
                // Perfil visual aislado, no una partida ni un traslado a Marte.
                var body = _system.Require(fixtureBody!);
                var start = outerGalileanVisual
                    ? ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin
                    : new OrbitalState(0, new Vec2d(body.Radius + 1, 0), Vec2d.Zero);
                var fixtureFlight = new FlightSimulator(_system, _sim.Vessel, body, start);
                _fleet!.Clear();
                _fleet.Adopt(fixtureFlight);
                ActivateFlight(fixtureFlight);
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

            await Frames();
            if (outerGalileanVisual)
                _renderer.Zoom = .08;
            else
                await Press(FixedKey(KeyBindings.Fixed.OrbitJump));
            Need(_sim.CurrentOrbit is { IsClosed: true }, "el banco no preparó una órbita visible");
            if (readability)
            {
                // Caso de la elipse; no sustituye la nave ni cambia el resultado
                // de los mandos. La altura de cada marca sale del estado real.
                _sim.RigidBody.Velocity *= 1.0125;
                Need(_sim.CurrentBody.HasAtmosphere == !(lunar || outerGalileanVisual), "cuerpo atmosférico incorrecto");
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
            string altitudeText = Find<Label>("MapAltitude").Text;
            string fuelText = Find<Label>("MapFuel").Text;
            bool fuelMassUnit = fuelText.EndsWith(" t", StringComparison.Ordinal)
                || ((marsVisual || outerGalileanVisual) && fuelText.EndsWith(" kg", StringComparison.Ordinal));
            Need(close.Text == (english ? "Close map" : "Cerrar mapa")
                && realTime.Text == (english ? "Real time" : "Tiempo real")
                && altitudeText.Length > 0 && fuelMassUnit,
                $"faltan localización o lecturas: cerrar={close.Text}, reloj={realTime.Text}, altura={altitudeText}, combustible={fuelText}");
            Need(viewport.Encloses(readout.GetGlobalRect()) && !readout.GetGlobalRect().Intersects(close.GetGlobalRect()),
                "la telemetría y los mandos se superponen");
            if (outerGalileanVisual)
            {
                Need(!string.IsNullOrWhiteSpace(output), "falta destino para las capturas del satélite galileano");
                SetProcess(false);
                SetPhysicsProcess(false);
                _hud.ShowMessage(string.Empty);
                await Frames();
                await VerifyOuterGalileanVisual();
                await Click(close);
                Need(!_renderer.MapMode && !_renderer.SystemView && ReferenceEquals(original, _sim),
                    "Cerrar mapa no restauró la nave de prueba en vuelo");
                GD.Print($"MAINMAPOUTERGALILEAN OK body={fixtureBody} geometry=True outside=0 fallback=True cache=1 farIdle=True pointer=True mouse=True");
                tree.Quit(0);
                return;
            }

            if (marsVisual)
            {
                Need(!string.IsNullOrWhiteSpace(output), "falta destino de las capturas visuales de Marte");
                SetProcess(false);
                SetPhysicsProcess(false);
                // No mostrar como logro del jugador el aviso del salto de QA.
                _hud.ShowMessage(string.Empty);
                await Frames();
                Need(string.IsNullOrEmpty(_hud.MeasureMessage().Text), "quedó un aviso del perfil de prueba");
                await VerifyMarsVisual();
                await Click(close);
                Need(!_renderer.MapMode && !_renderer.SystemView, "Cerrar mapa no volvió al vuelo");
                GD.Print($"MAINMAPMARSVISUAL OK {stem} exactGeometry=True outside=0 fallback=True cache=1 mouse=True");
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
                Need(Find<Button>("MapWarp25").Disabled && Find<Button>("MapWarp100").Disabled
                    && Find<Label>("MapWarpReason").IsVisibleInTree(), "el menú ofrece rieles cerca del suelo");
                var disabled = Find<Button>("MapWarp100");
                await Click(disabled);
                Need(Warp.Index == 0 && _sim.Warp.Index == 0, "un botón deshabilitado aceleró el reloj");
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
                    + "bounds=True warp=1,5,25,100 nearSurfaceBlocked=True atmosphere=" + (lunar ? "False" : "True"));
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

            async Task Frames()
            {
                for (int i = 0; i < 4; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            async Task Press(Key key)
            {
                foreach (bool pressed in new[] { true, false })
                {
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = pressed });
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

            async Task VerifyOuterGalileanVisual()
            {
                Need(disc.Radius < WorldRenderer.MapPlanetVolumeMinRadius
                    && _renderer.MapPlanetVolumeRequested == 0, "la vista lejana precargó una textura");
                var far = await MarsCapture("lejano");
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var farFlat = await MarsCapture(null);
                Need(far.AsSpan().SequenceEqual(farFlat) && _renderer.MapPlanetVolumeRequested == 0,
                    "el símbolo lejano cambió o generó una textura");

                _renderer.Zoom = 1;
                var closeDisc = _renderer.MapDiscFor(viewport.Size);
                var point = GetViewport().GetFinalTransform() * (closeDisc.Center + Vector2.Right * closeDisc.Radius * .82f);
                Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
                byte[] before = await MarsCapture("anterior");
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
                byte[] after = await MarsCapture("nuevo");
                Need(closeDisc.Equals(_renderer.MapDiscFor(viewport.Size))
                    && labels.SequenceEqual(_renderer.MapLabels) && markers.SequenceEqual(_renderer.MapMarkers)
                    && reference.Equals((_sim.CurrentBody, _sim.Time, _sim.RigidBody.Position,
                        _sim.RigidBody.Velocity, _renderer.Zoom, _renderer.Target, _renderer.Prediction)),
                    "el retrato cambió proyección, nave o selección bajo el mismo puntero");

                int inside = 0, outside = 0, bright = 0, blue = 0;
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
                    if (after[i + 2] > after[i] + 24) blue++;
                }
                Need(outside == 0 && inside > 3500 && blue == 0
                    && bright > 100 && bright < inside * .92,
                    $"A/B {fixtureBody}: interior={inside} exterior={outside} claros={bright} azul={blue}");
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var fallback = await MarsCapture(null);
                _renderer.MapPlanetVolumeForceUnavailableForTest = false;
                Need(before.AsSpan().SequenceEqual(fallback) && _renderer.MapPlanetVolumeCompleted == 1
                    && _renderer.MapPlanetVolumeRequested == 1 && !_renderer.MapPlanetVolumePending,
                    "no se recuperó la vista plana o no se reutilizó el retrato");
                GD.Print($"MAINMAPOUTERGALILEAN PIXELS body={fixtureBody} inside={inside} outside={outside} bright={bright} blue={blue}");
            }

            async Task VerifyMarsVisual()
            {
                // Las tres lecturas pertenecen al mismo estado y al HUD que se
                // abre desde el mando normal del mapa.
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var before = await MarsCapture("marte-anterior");
                var same = (_sim.CurrentBody, _sim.Time, _sim.RigidBody.Position,
                    _sim.RigidBody.Velocity, _renderer.Zoom, _renderer.Target, _renderer.Prediction);
                var snapshot = _renderer.MapDiscFor(viewport.Size);
                var labels = _renderer.MapLabels.ToArray();
                var markers = _renderer.MapMarkers.ToArray();
                Need(snapshot.Radius > WorldRenderer.MapPlanetVolumeMinRadius
                    && markers.Any(marker => marker.Active) && labels.Length > 0, "geometría de prueba incorrecta");

                _renderer.MapPlanetVolumeForceUnavailableForTest = false;
                for (int i = 0; i < 40 && _renderer.MapPlanetVolumeCompleted == 0; i++)
                {
                    _renderer.QueueRedraw();
                    await Frames();
                }
                var after = await MarsCapture("marte-nuevo");
                Need(_renderer.MapPlanetVolumeCompleted == 1 && _renderer.MapPlanetVolumeRequested == 1
                    && !_renderer.MapPlanetVolumePending, "Marte no se horneó exactamente una vez");
                Need(snapshot == _renderer.MapDiscFor(viewport.Size) && labels.SequenceEqual(_renderer.MapLabels)
                    && markers.SequenceEqual(_renderer.MapMarkers)
                    && same.Equals((_sim.CurrentBody, _sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity,
                        _renderer.Zoom, _renderer.Target, _renderer.Prediction)), "el acabado cambió la órbita o el estado");

                int width = expectedSize.X, height = expectedSize.Y;
                float radiusSquared = (snapshot.Radius + .71f) * (snapshot.Radius + .71f);
                int inside = 0, outside = 0, orbit = 0, warm = 0;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = (y * width + x) * 4;
                    bool differs = !before.AsSpan(i, 4).SequenceEqual(after.AsSpan(i, 4));
                    if ((new Vector2(x + .5f, y + .5f) - snapshot.Center).LengthSquared() > radiusSquared)
                    {
                        if (differs) outside++;
                        if (before[i] > 45 && before[i] < 155 && before[i + 1] > 155 && before[i + 2] > 211)
                            orbit++;
                    }
                    else if (differs)
                    {
                        inside++;
                        if (after[i] > after[i + 1] + 8 && after[i] > after[i + 2] + 18) warm++;
                    }
                }
                Need(outside == 0 && inside > 3500 && warm > 1000 && orbit > 80,
                    $"A/B Marte: diferencia interior={inside} exterior={outside} terracota={warm} órbita={orbit}");
                _renderer.MapPlanetVolumeForceUnavailableForTest = true;
                var fallback = await MarsCapture(null);
                _renderer.MapPlanetVolumeForceUnavailableForTest = false;
                Need(before.AsSpan().SequenceEqual(fallback), "no se recuperó el disco plano exacto");
                GD.Print($"MAINMAPMARSVISUAL PIXELS {stem} inside={inside} outside={outside} bright={bright} orbit={orbit}");
            }

            async Task<byte[]> MarsCapture(string? name)
            {
                _renderer.QueueRedraw();
                await Frames();
                using Image image = tree.Root.GetTexture().GetImage();
                Need(!image.IsEmpty() && image.GetSize() == expectedSize, $"captura marciana tiene tamaño {image.GetSize()}");
                image.Convert(Image.Format.Rgba8);
                if (name is not null)
                    Need(image.SavePng(Path.Combine(output!, stem + "-" + name + ".png")) == Error.Ok,
                        "no se pudo guardar la captura marciana");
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

                // Con límite de altura de cada cuerpo, las cuatro opciones
                // se prueban mientras la nave está por encima de esa cota.
                foreach (int rate in new[] { 5, 25, 100, 1 })
                {
                    var button = Find<Button>("MapWarp" + rate);
                    Need(!button.Disabled, $"×{rate} no es seleccionable en órbita: {button.TooltipText}");
                    double beforeTime = _sim.Time;
                    double previousRate = _sim.Warp.Speed;
                    await Click(button);
                    Need(_sim.Warp.Speed == rate && button.ButtonPressed && ReferenceEquals(_sim, original)
                        && _sim.Time >= beforeTime && _sim.Time - beforeTime < previousRate + rate + 1,
                        $"×{rate} no refleja el estado o saltó a otro instante: real={_sim.Warp.Speed}");
                }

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
                var plain = Find<Label>("MapApsidesExplanation");
                Need(clock.Text == "×1" && decrease.Disabled && !increase.Disabled
                    && decrease.GetGlobalRect().End.X <= clock.GetGlobalRect().Position.X
                    && clock.GetGlobalRect().End.X <= increase.GetGlobalRect().Position.X,
                    "los mandos no flanquean el factor visible");
                Need(plain.IsVisibleInTree() && plain.Text.Contains(english ? "Highest point (Ap):" : "Punto más alto (Ap):")
                    && plain.Text.Contains(english ? "Lowest point (Pe):" : "Punto más bajo (Pe):")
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
                GD.Print($"MAINMAPNODE OK body={_sim.CurrentBody.CodeName} actual=True preview=True independentFuture={future} noBurn=True closedResult={resulting.IsClosed}");
            }

            async Task Capture(string suffix, bool verifyTraces = false)
            {
                if (string.IsNullOrEmpty(output)) return;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Directory.CreateDirectory(output);
                var path = Path.Combine(output, $"{stem}-{suffix}.png");
                var image = GetViewport().GetTexture().GetImage();
                Need(image is not null && !image.IsEmpty()
                    && (!readability || image.GetSize() == expectedSize) && image.SavePng(path) == Error.Ok,
                    $"No se pudo guardar la captura nativa {suffix}: {image?.GetSize()}, esperado={expectedSize}");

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
