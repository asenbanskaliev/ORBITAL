using System;
using System.IO;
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
public partial class VisualScreenAudit : Node
{
    private string? _out;
    private Vector2I _expected;
    private bool _english;
    private readonly List<string> _manifest = new();
    internal static void Install(Menu menu)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--visual-screen-audit")) return;
        var root = menu.GetTree().Root;
        if (root.GetNodeOrNull<VisualScreenAudit>("OrsVisualAudit") is not null) return;
        var audit = new VisualScreenAudit { Name = "OrsVisualAudit" };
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
            await Capture("06-cabina-en-base", "Nave de lanzamiento de Partida rápida apoyada en superficie.");
            KeyEvent(Key.W, true);
            await Frames(90);
            Need(flight.AuditMode == FlightMode.Landed, "Acelerar antes de lanzar no debe soltar la plataforma");
            await KeyPress(KeyMap.KeyFor(KeyAction.Launch));
            for (int i = 0; i < 420 && flight.AuditAltitude < pad + 12; i++)
                await Frames(1);
            KeyEvent(Key.W, false);
            Need(flight.AuditAltitude >= pad + 12 && flight.AuditMode == FlightMode.Physics && !flight.AuditMap,
                $"no se observó ascenso físico: modo={flight.AuditMode}, altura={flight.AuditGroundHeight:0.0}, cambio={flight.AuditAltitude - pad:0.0}");
            await Capture("07-despegue", $"Ascenso real tras la acción de lanzamiento; ascenso {flight.AuditAltitude - pad:0.0} m.");
            await KeyPress(KeyMap.KeyFor(KeyAction.Pause));
            Need(flight.AuditPaused, "no se abrió la pausa");
            var pauseStatus = Controls<Label>(Current).Single(p => p.Name == "PauseStatus");
            Need(flight.AuditAltitude - flight.AuditGroundHeight > 100 && flight.AuditGroundHeight is >= 12 and < 30,
                "el escenario no prueba un despegue bajo desde una base elevada");
            Need(pauseStatus.Text == flight.AuditExpectedSurfacePause
                && pauseStatus.Text.StartsWith(flight.AuditExpectedAltitudeText, StringComparison.Ordinal),
                $"Pausa debe usar la misma altura sobre superficie que la cabina: {pauseStatus.Text}");
            await Capture("08-pausa", "Pausa real desde ascenso sobre base elevada; misma referencia de superficie que la cabina.");
            var frame = Controls<Panel>(Current).Single(p => p.Name == "PauseFrame");
            var resume = Controls<Button>(Current).Single(p => p.Name == "PauseResume");
            var files = Controls<HBoxContainer>(Current).Single(p => p.Name == "PauseFiles");
            var departures = Controls<HBoxContainer>(Current).Single(p => p.Name == "PauseDepartures");
            var divider = Controls<HSeparator>(Current).Single(p => p.Name == "PauseDepartureDivider");
            Need(GetViewport().GuiGetFocusOwner() == resume && resume.GetGlobalRect().End.Y < files.GetGlobalRect().Position.Y
                && files.GetGlobalRect().End.Y < divider.GetGlobalRect().Position.Y
                && divider.GetGlobalRect().End.Y < departures.GetGlobalRect().Position.Y,
                "Continuar no tiene prioridad o las salidas no están separadas de los archivos");
            await PressPoint(new Vector2(26, frame.GetGlobalRect().GetCenter().Y));
            Need(flight.AuditPaused, "el clic exterior atravesó la pausa");
            Need(!File.Exists(GameFlow.SavePath), "la muestra de vuelo escribió una partida no solicitada");
            await Click(string.Format(Localization.Get("pause.load"), KeyMap.Label(KeyAction.Load)), literal: true);
            var fileResult = Controls<Label>(Current).Single(p => p.Name == "PauseFileResult");
            Need(fileResult.Text.Contains(_english ? "No saved game yet." : "Todavía no hay una partida guardada.", StringComparison.Ordinal)
                && fileResult.Text.Contains(KeyMap.Label(KeyAction.Save), StringComparison.Ordinal)
                && fileResult.GetGlobalRect().Position.Y > files.GetGlobalRect().End.Y,
                "el aviso real no quedó junto a Cargar");
            await Capture("11-pausa-sin-archivo", "Cargar sin guardado: aviso de la acción, dentro de la pausa.");
            await Click(string.Format(Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save)), literal: true);
            Need(File.Exists(GameFlow.SavePath)
                && fileResult.Text == (_english ? "Game saved." : "Partida guardada.")
                && flight.AuditPaused, "Guardar no escribió la partida real o no confirmó en la pausa");
            // El HUD heredado incluye la ruta local al guardar. Se valida
            // el resultado, pero no se toma una captura de ese fotograma.
            await Click(string.Format(Localization.Get("pause.load"), KeyMap.Label(KeyAction.Load)), literal: true);
            Need(fileResult.Text == (_english ? "Game loaded." : "Partida cargada.")
                && flight.AuditPaused, "Cargar no mantuvo el comportamiento y la confirmación de pausa");
            await Click("pause.resume");
            Need(!flight.AuditPaused, "no se reanudó desde la pausa");
            await KeyPress(Enum.Parse<Key>(KeyBindings.Fixed.OrbitJump));
            Need(flight.AuditAltitude > 90_000 && !flight.AuditMap, "no se preparó la cabina orbital");
            await Capture("09-cabina-orbital", "Órbita por atajo de escenario F6, no por una misión completada.");
            File.WriteAllText(GameFlow.SavePath, "{");
            await KeyPress(KeyMap.KeyFor(KeyAction.Load));
            Need(flight.AuditMessage.Contains("No se pudo cargar", StringComparison.Ordinal),
                $"la carga corrupta no mostró su aviso de recuperación: {flight.AuditMessage}");
            await Capture("10-carga-danada", "Guardado JSON roto sólo en el perfil QA: error nativo al intentar cargar durante la sesión, sin sustituir el vuelo.");
            var narrow = new Vector2I(960, 540);
            GetTree().Root.ContentScaleSize = narrow;
            GetTree().Root.Size = narrow;
            await Frames(12);
            await KeyPress(KeyMap.KeyFor(KeyAction.Pause));
            Need(flight.AuditPaused
                && GetViewport().GetVisibleRect().Size == new Vector2(960, 540)
                && GetViewport().GetVisibleRect().Encloses(frame.GetGlobalRect())
                && frame.GetGlobalRect().Encloses(departures.GetGlobalRect()), "pausa recortada en 960×540");
            await Capture("13-pausa-960x540", "Pausa reducida real: Continuar, archivos y salidas dentro del marco.", narrow);
            await Click("pause.resume");
            Need(!flight.AuditPaused, "Continuar no reanudó en la ventana reducida");
            GD.Print($"PAUSEVISUAL OK {_expected.X}x{_expected.Y} lang={(_english ? "en" : "es")} captures={_manifest.Count} clean=True mouse=True ascent=True orbitFixture=True recovery=True pauseActions=True saveLoad=True narrow=True sameSurfaceHeight=True");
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

    private async Task Click(string key, bool literal = false)
    {
        string label = literal ? key : Localization.Get(key);
        var button = Controls<Button>(Current).SingleOrDefault(b => b.Text == label && !b.Disabled);
        Need(button is not null, $"No hay un botón único y habilitado para {key}: {label}.");
        await PressPoint(button!.GetGlobalRect().GetCenter());
    }

    private async Task PressPoint(Vector2 point)
    {
        Need(GetViewport().GetVisibleRect().HasPoint(point), $"Punto de clic fuera de ventana: {point}");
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

    private async Task Capture(string key, string observation, Vector2I? actual = null)
    {
        await Frames(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetTree().Root.GetTexture().GetImage();
        string file = key + ".png";
        Need(image is not null && image.GetSize() == (actual ?? _expected) && image.SavePng(Path.Combine(_out!, file)) == Error.Ok,
            $"No se pudo guardar la captura nativa de {key}");
        if (Current is Main flight)
        {
            var (rows, width, height, opacity) = flight.AuditTelemetry;
            observation += $" Telemetría: {rows} líneas; franja {width:0}×{height:0}; opacidad {opacity:P0}.";
        }
        Vector2I seen = actual ?? _expected;
        _manifest.Add($"{file}\t{seen.X}x{seen.Y}\t{Current.SceneFilePath}\t{observation}");
        File.WriteAllLines(Path.Combine(_out!, Path.ChangeExtension("casos", "tsv")), new[] { "archivo\tresolución\tescena\tcondición" }.Concat(_manifest));
    }
}
