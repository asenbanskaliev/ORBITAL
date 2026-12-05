using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo se instala en la exportación de esta rama de auditoría.
public partial class CockpitScreenAudit : Node
{
    private string? _out;
    private Vector2I _expected;
    private bool _english;
    private readonly List<string> _manifest = new();
    internal static void Install(Menu menu)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--visual-screen-audit")) return;
        var root = menu.GetTree().Root;
        if (root.GetNodeOrNull<CockpitScreenAudit>("OrsVisualAudit") is not null) return;
        var audit = new CockpitScreenAudit { Name = "OrsVisualAudit" };
        audit.Prepare(root);
        root.CallDeferred(Node.MethodName.AddChild, audit);
    }

    private void Prepare(Window root)
    {
        _out = System.Environment.GetEnvironmentVariable("ORS_SCREEN_OUT");
        _english = System.Environment.GetEnvironmentVariable("ORS_SCREEN_ENGLISH") == "1";
        _expected = _english ? new(1920, 1080) : new(1280, 720);
        string? profile = System.Environment.GetEnvironmentVariable("ORS_SCREEN_PROFILE");
        if (string.IsNullOrWhiteSpace(_out) || string.IsNullOrWhiteSpace(profile)
            || Directory.EnumerateFileSystemEntries(profile).Any())
            throw new InvalidOperationException("La auditoría exige directorio de salida y perfil aislado vacío.");
        GameFlow.UseUserDataDir(profile);
        GameSettingsStore.Save(new GameSettings
        {
            UiLanguage = _english ? Language.English : Language.Spanish,
            Resolution = new VideoResolution(_expected.X, _expected.Y),
        }, Path.Combine(profile, "ajustes.json"));
        root.ContentScaleSize = _expected;
    }

    public override void _Ready()
    {
        if (_out is not null) CallDeferred(nameof(Run));
    }

    private async void Run()
    {
        try
        {
            GetTree().Root.GrabFocus();
            await Screen<Menu>();
            Need(GetViewport().GetVisibleRect().Size == new Vector2(_expected.X, _expected.Y)
                && Localization.Current == (_english ? Language.English : Language.Spanish),
                "ventana o idioma inicial incorrectos");
            Need(Controls<Label>(Current).Any(l => l.Text == Localization.Get("ship.service.purpose")),
                "falta explicar por qué la nave de servicio no despega");
            Need(Controls<Button>(Current).Any(b => b.Text == Localization.Get("ship.service")),
                "faltan ejemplos de fábrica en el menú");
            await Capture("01-menu-practica", "Menú real y naves de ejemplo disponibles; perfil nuevo.");
            await Click("menu.continue");
            Need(Controls<Label>(Current).Any(l => l.Text == Localization.Get("menu.noSave")),
                "Continuar sin partida no mostró el aviso esperado");
            await Capture("02-sin-partida", "Aviso real tras pulsar Continuar sin guardado.");
            await Click("menu.settings");
            Need(Controls<Label>(Current).Any(l => l.Text == Localization.Get("settings.title")),
                "no se abrió ajustes");
            await Capture("03-ajustes", "Ajustes reales: pantalla, idioma, audio y controles.");
            await Click("settings.back");
            Need(!Controls<Label>(Current).Any(l => l.Text == Localization.Get("settings.title")), "Volver no cerró ajustes");
            await Click("menu.career");
            var hub = await Screen<Hub>();
            Need(string.IsNullOrEmpty(hub.Notice), "El perfil limpio no debe iniciar en reparación");
            await Capture("04-centro-carrera", "Centro de carrera sin progreso ni ficheros previos.");
            await Click("hub.action.back");
            await Screen<Menu>();
            await Click("ship.service");
            var flight = await Screen<Main>();
            Need(flight.AuditMode is FlightMode.Landed or FlightMode.Physics && !flight.AuditMap
                && Math.Abs(flight.AuditGroundHeight) <= 8,
                $"el ejemplo no partió junto a la superficie: {flight.AuditMode}, {flight.AuditGroundHeight:0.00} m");
            await Capture("05-practica-servicio", $"Nave de servicio elegida con ratón; a {flight.AuditGroundHeight:0.0} m de la superficie. No es el vehículo de despegue.");
            await KeyPress(KeyMap.KeyFor(KeyAction.Pause));
            await Click("pause.menu");
            await Screen<Menu>();
            await Click("menu.quick");
            flight = await Screen<Main>();
            for (int i = 0; i < 180 && flight.AuditMode == FlightMode.Physics; i++)
                await Frames(1);
            double pad = flight.AuditAltitude;
            Need(flight.AuditMode == FlightMode.Landed && !flight.AuditMap
                && Math.Abs(flight.AuditGroundHeight) <= 8, "Partida rápida no se apoyó en la plataforma");
            string padText = _english ? "On launch pad" : "En plataforma";
            Need(CabinaShows(padText), "La cabina no identifica la plataforma inicial");
            await CheckSpeed(flight, surface: true, "plataforma", still: true);
            await Capture("06-cabina-en-base", "Nave de lanzamiento de Partida rápida apoyada en plataforma.");
            KeyEvent(Key.W, true);
            await Frames(90);
            Need(flight.AuditMode == FlightMode.Landed, "Acelerar antes de lanzar no debe soltar la plataforma");
            await KeyPress(KeyMap.KeyFor(KeyAction.Launch));
            for (int i = 0; i < 420 && flight.AuditAltitude < pad + 12; i++)
                await Frames(1);
            KeyEvent(Key.W, false);
            Need(flight.AuditAltitude >= pad + 12 && flight.AuditMode == FlightMode.Physics && !flight.AuditMap,
                $"no se observó ascenso físico: modo={flight.AuditMode}, altura={flight.AuditGroundHeight:0.0}, cambio={flight.AuditAltitude - pad:0.0}");
            Need(!CabinaShows(padText), "La cabina conserva «En plataforma» después de despegar");
            await Capture("07-despegue", $"Ascenso real tras la acción de lanzamiento; ascenso {flight.AuditAltitude - pad:0.0} m.");
            await KeyPress(KeyMap.KeyFor(KeyAction.Pause));
            Need(flight.AuditPaused, "no se abrió la pausa");
            await Capture("08-pausa", "Pausa real desde ascenso; controles de juego detrás.");
            await Click("pause.resume");
            Need(!flight.AuditPaused, "no se reanudó desde la pausa");
            await KeyPress(Enum.Parse<Key>(KeyBindings.Fixed.OrbitJump));
            Need(flight.AuditAltitude > 90_000 && !flight.AuditMap, "no se preparó la cabina orbital");
            await CheckSpeed(flight, surface: false, "órbita");
            await Capture("09-cabina-orbital", "Órbita por atajo de escenario F6, no por una misión completada.");
            var readings = Controls<PanelContainer>(Current).Single(p => p.Name == "FlightReadings");
            var meaningful = Controls<Label>(Current).Single(p => p.Name == "FlightPropulsion");
            var clock = Controls<Label>(Current).Single(p => p.Name == "FlightClock");
            var priority = Controls<Label>(Current).Single(p => p.Name == "FlightPriority");
            Need(readings.Size.X <= 375 && readings.Size.Y <= 115
                && !readings.GetGlobalRect().HasPoint(GetViewport().GetVisibleRect().Size / 2)
                && meaningful.Text.Contains(_english ? "Nose" : "Morro", StringComparison.Ordinal)
                && meaningful.Text.Contains(_english ? "Stage" : "Etapa", StringComparison.Ordinal)
                && meaningful.Text.Contains(_english ? "fuel" : "comb.", StringComparison.Ordinal)
                && clock.Text == (_english ? "Real time" : "Tiempo real") && priority.Text.Length > 0,
                "la cabina esencial no cabe o pierde etapa/morro");
            await Press(Controls<Button>(Current).Single(p => p.Name == "FlightData"));
            var data = Controls<Label>(Current).Single(p => p.Name == "FlightReadoutText");
            var scroll = Controls<ScrollContainer>(Current).Single(p => p.Name == "FlightReadoutScroll");
            Need(data.Text.Contains("Vertical", StringComparison.Ordinal)
                && data.Text.Contains("(orbital)", StringComparison.Ordinal)
                && !data.Text.Contains("Tutorial", StringComparison.Ordinal)
                && !data.Text.StartsWith(_english ? "Height " : "Altura ", StringComparison.Ordinal)
                && data.GetCombinedMinimumSize().Y <= scroll.Size.Y + 1,
                "Vuelo no reúne sus datos sin repetir la cabina ni exigir desplazamiento");
            await Capture("11-cabina-datos-vuelo", "Datos → Vuelo por ratón: componentes de velocidad, órbita y aproximación cuando procede.");
            await Press(Controls<Button>(Current).Single(p => p.Name == "FlightGroupVessel"));
            Need(data.Text.StartsWith(_english ? "Mass " : "Masa ", StringComparison.Ordinal)
                && !data.Text.Contains("Tutorial", StringComparison.Ordinal), "Nave no muestra masa y sistemas");
            await Capture("13-cabina-datos-nave", "Datos → Nave por ratón: masa, rendimiento, tripulación y sistemas.");
            await Press(Controls<Button>(Current).Single(p => p.Name == "FlightGroupMission"));
            Need(data.Text.Length > 0 && !data.Text.Contains("Tutorial", StringComparison.Ordinal)
                && !data.Text.Contains("Vertical ", StringComparison.Ordinal),
                "Misión repite la guía o los datos de Vuelo");
            await Capture("14-cabina-datos-mision", "Datos → Misión por ratón: objetivo, historial y plan de transferencia si hay.");
            await Press(Controls<Button>(Current).Single(p => p.Name == "FlightKeys"));
            Need(data.Text.Contains("W/S", StringComparison.Ordinal), "Atajos no conserva el atajo de acelerador");
            await Capture("12-cabina-atajos", "Atajos abiertos por ratón; misma nave y orientación.");
            await KeyPress(Enum.Parse<Key>(KeyBindings.Fixed.Map));
            Need(flight.AuditMap && !readings.IsVisibleInTree(), "la cabina se superpone con el mapa");
            await KeyPress(Enum.Parse<Key>(KeyBindings.Fixed.Map));
            Need(!flight.AuditMap && readings.IsVisibleInTree() && !data.IsVisibleInTree()
                && ReferenceEquals(flight, Current), "volver del mapa no recuperó la cabina plegada de la misma nave");
            Need(!File.Exists(GameFlow.SavePath), "la muestra de vuelo escribió una partida no solicitada");
            File.WriteAllText(GameFlow.SavePath, "{");
            await KeyPress(KeyMap.KeyFor(KeyAction.Load));
            Need(flight.AuditMessage.Contains("No se pudo cargar", StringComparison.Ordinal),
                $"la carga corrupta no mostró su aviso de recuperación: {flight.AuditMessage}");
            await Capture("10-carga-danada", "Guardado JSON roto sólo en el perfil QA: error nativo al intentar cargar durante la sesión, sin sustituir el vuelo.");
            foreach ((bool water, bool terrestrialSoil) in new[] { (false, true), (false, false), (true, false) })
            {
                flight.AuditWriteContactFixture(water, terrestrialSoil);
                await KeyPress(KeyMap.KeyFor(KeyAction.Load));
                for (int i = 0; i < 300 && flight.AuditMode == FlightMode.Physics; i++)
                    await Frames(1);
                var contact = water ? FlightMode.Splashed : FlightMode.Landed;
                string status = Localization.Get(water ? "hud.telemetry.mode.splashed" : "hud.telemetry.mode.landed");
                Need(ReferenceEquals(Current, flight) && !flight.AuditMap && flight.AuditMode == contact
                    && flight.AuditBody == (water || terrestrialSoil ? "Earth" : "Moon") && flight.AuditImpact > 0
                    && CabinaShows(status) && !CabinaShows(padText),
                    $"La cabina no distingue el contacto {status}: modo={flight.AuditMode} cuerpo={flight.AuditBody} impacto={flight.AuditImpact:0.00}");
                string surfaceCase = water ? "agua" : terrestrialSoil ? "suelo-terrestre" : "suelo-lunar";
                await CheckSpeed(flight, surface: true, surfaceCase, still: !water);
                await Press(Controls<Button>(Current).Single(p => p.Name == "FlightData"));
                string impactText = _english ? "Recorded impact: " : "Impacto registrado: ";
                var impactCulture = CultureInfo.GetCultureInfo(_english ? "en-US" : "es-ES");
                Need(data.Text.Contains(impactText + flight.AuditImpact.ToString("0.0", impactCulture) + " m/s",
                    StringComparison.Ordinal), "Los datos no distinguen el impacto histórico en " + surfaceCase);
                await Press(Controls<Button>(Current).Single(p => p.Name == "FlightData"));
                if (!terrestrialSoil)
                    await Capture(water ? "16-cabina-agua" : "15-cabina-suelo",
                        $"Descenso corto de prueba desde un archivo aislado. Contacto físico {status}, impacto {flight.AuditImpact:0.00} m/s; mapa cerrado.");
            }

            bool CabinaShows(string value) => Controls<Label>(Current).Any(label => label.Name == "FlightPriority"
                && label.IsVisibleInTree() && label.Text.Contains(value, StringComparison.Ordinal));

            GD.Print("SPEEDFRAME OK plataforma=True orbita=True sueloTierra=True sueloLuna=True agua=True estrecha=True impactoSeparado=True");
            GD.Print($"VISUALSCREENS OK {_expected.X}x{_expected.Y} lang={(_english ? "en" : "es")} captures={_manifest.Count} clean=True mouse=True ascent=True orbitFixture=True recovery=True cabin=True dataGroups=True contactStates=True");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"VISUALSCREENS FAIL {ex.Message}");
            GetTree().Quit(1);
        }
    }

    private Node Current => GetTree().CurrentScene ?? throw new InvalidOperationException("No hay escena actual.");
    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private async Task<T> Screen<T>() where T : Node
    {
        for (int i = 0; i < 90; i++)
        {
            if (GetTree().CurrentScene is T scene)
            {
                await Frames(4);
                return scene;
            }
            await Frames(1);
        }
        throw new InvalidOperationException($"No se abrió la escena {typeof(T).Name}.");
    }

    private static IEnumerable<T> Controls<T>(Node root) where T : Control
    {
        if (root is T item && item.IsVisibleInTree()) yield return item;
        foreach (Node child in root.GetChildren())
            foreach (T control in Controls<T>(child))
                yield return control;
    }

    private async Task Frames(int n = 4)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Click(string key)
    {
        string label = Localization.Get(key);
        var button = Controls<Button>(Current).SingleOrDefault(b => b.Text == label && !b.Disabled);
        Need(button is not null, $"No hay un botón único y habilitado para {key}: {label}.");
        await Press(button!);
    }

    private async Task Press(Button button)
    {
        var point = button.GetGlobalRect().GetCenter();
        Need(GetViewport().GetVisibleRect().HasPoint(point), $"Botón fuera de ventana: {button.Name}");
        Vector2 native = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = native, GlobalPosition = native });
        Input.FlushBufferedEvents();
        await Frames(2);
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = native, GlobalPosition = native });
            Input.FlushBufferedEvents();
            await Frames(2);
        }
    }

    private static void KeyEvent(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private async Task KeyPress(Key key)
    {
        KeyEvent(key, true);
        await Frames();
        KeyEvent(key, false);
        await Frames();
    }

    private async Task CheckSpeed(Main flight, bool surface, string state, bool still = false)
    {
        await Frames(3);
        Check();
        var root = GetTree().Root;
        var reduced = new Vector2I(960, 540);
        root.ContentScaleSize = reduced;
        root.Size = reduced;
        await Frames(12);
        Need(GetViewport().GetVisibleRect().Size == (Vector2)reduced, "no se redujo la cabina a 960×540");
        Check();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using (var reducedCapture = root.GetTexture().GetImage())
        {
            string folder = Path.Combine(_out!, "marco-960");
            Directory.CreateDirectory(folder);
            Need(reducedCapture.GetSize() == reduced
                && reducedCapture.SavePng(Path.Combine(folder, $"{state}.png")) == Error.Ok,
                "No se guardó la captura física a 960×540: " + state);
        }
        root.ContentScaleSize = _expected;
        root.Size = _expected;
        await Frames(12);
        Check();

        void Check()
        {
            var label = Controls<Label>(Current).Single(p => p.Name == "FlightKinematics");
            var panel = Controls<PanelContainer>(Current).Single(p => p.Name == "FlightReadings");
            string frame = state == "agua" ? (_english ? "Speed in water " : "Vel. en agua ")
                : surface ? (_english ? "Surface speed " : "Vel. superficie ")
                : (_english ? "Orbital speed " : "Vel. orbital ");
            int start = label.Text.IndexOf(frame, StringComparison.Ordinal);
            var expected = surface ? flight.AuditMapMotion : flight.AuditOrbitalSpeed;
            Need(start >= 0 && label.Text.EndsWith(" m/s", StringComparison.Ordinal),
                $"{state}: marco no explícito: {label.Text}");
            string reading = label.Text[(start + frame.Length)..^4];
            var culture = CultureInfo.GetCultureInfo(_english ? "en-US" : "es-ES");
            Need(double.TryParse(reading, NumberStyles.Number, culture, out double visible)
                && Math.Abs(visible - expected) <= 1.5,
                $"{state}: marcador {visible:0.000} m/s; esperado {expected:0.000} m/s");
            if (still)
                Need(visible <= 1 && (flight.AuditBody != "Earth" || flight.AuditGroundRotationSpeed > 25),
                    "El reposo en tierra no es coherente con el verdadero movimiento del mapa.");
            if (state == "agua")
                Need(flight.AuditGroundRotationSpeed > 25 && flight.AuditImpact > 0,
                    "El caso de agua no discrimina referencia, movimiento actual e impacto histórico.");
            Need(GetViewport().GetVisibleRect().Encloses(panel.GetGlobalRect())
                && panel.GetGlobalRect().Encloses(label.GetGlobalRect()), "Velocidad recortada: " + state);
            GD.Print($"SPEEDFRAME {state} {GetViewport().GetVisibleRect().Size} visible={visible:0.000} " +
                $"marco={frame.Trim()} velMapa={flight.AuditMapMotion:0.000} " +
                $"rotacionSuelo={flight.AuditGroundRotationSpeed:0.000} impacto={flight.AuditImpact:0.000}");
        }
    }

    private async Task Capture(string key, string observation)
    {
        await Frames(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetTree().Root.GetTexture().GetImage();
        string file = key + ".png";
        Need(image is not null && image.GetSize() == _expected && image.SavePng(Path.Combine(_out!, file)) == Error.Ok,
            $"No se pudo guardar la captura nativa de {key}");
        if (Current is Main flight)
        {
            var (rows, width, height, opacity) = flight.AuditTelemetry;
            observation += $" Telemetría: {rows} líneas; franja {width:0}×{height:0}; opacidad {opacity:P0}.";
        }
        _manifest.Add($"{file}\t{_expected.X}x{_expected.Y}\t{Current.SceneFilePath}\t{observation}");
        File.WriteAllLines(Path.Combine(_out!, Path.ChangeExtension("casos", "tsv")), new[] { "archivo\tresolución\tescena\tcondición" }.Concat(_manifest));
    }
}
