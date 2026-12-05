using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

// Entrada exclusiva del banco de capturas nativas, con perfil desechable.
public partial class MenuScreenAudit : Node
{
    private string? _out;
    private Vector2I _size;
    private bool _before;
    private Language _language;
    private string _settingsPath = null!;

    internal static void Install(Menu menu)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--menu-screen-audit")) return;
        Window root = menu.GetTree().Root;
        if (root.GetNodeOrNull<MenuScreenAudit>("OrsMenuAudit") is not null) return;
        var audit = new MenuScreenAudit { Name = "OrsMenuAudit" };
        audit.Prepare(root);
        root.CallDeferred(Node.MethodName.AddChild, audit);
    }

    private void Prepare(Window root)
    {
        _out = System.Environment.GetEnvironmentVariable("ORS_SCREEN_OUT");
        string profile = System.Environment.GetEnvironmentVariable("ORS_SCREEN_PROFILE") ?? "";
        if (string.IsNullOrEmpty(_out) || string.IsNullOrEmpty(profile) || Directory.EnumerateFileSystemEntries(profile).Any())
            throw new InvalidOperationException("El banco requiere un perfil aislado y un directorio de capturas.");
        _before = System.Environment.GetEnvironmentVariable("ORS_MENU_BEFORE") == "1";
        string variant = System.Environment.GetEnvironmentVariable("ORS_MENU_CASE") ?? "720-es";
        _language = variant == "1080-en" ? Language.English : Language.Spanish;
        _size = variant switch { "1080-en" => new(1920,1080), "960-es" => new(960,540), _ => new(1280,720) };
        GameFlow.UseUserDataDir(profile);
        _settingsPath = Path.Combine(profile, "ajustes.json");
        GameSettingsStore.Save(new GameSettings
        {
            UiLanguage = _language,
            Resolution = variant == "1080-en" ? new(1920,1080) : new(1280,720),
        }, _settingsPath);
        root.ContentScaleSize = _size;
    }

    public override void _Ready() => Callable.From(Run).CallDeferred();

    private async void Run()
    {
        try
        {
            Window root = GetTree().Root;
            root.GrabFocus();
            root.Size = _size;
            await Frames(12);
            Need(GetTree().CurrentScene is Menu && Localization.Current == _language, "Escena o idioma incorrectos.");
            Need(GetViewport().GetVisibleRect().Size == new Vector2(_size.X, _size.Y), "El viewport no tiene el tamaño esperado.");
            var menu = GetTree().CurrentScene;
            var settings = FindButton(menu, "menu.settings");
            if (!_before)
            {
                var build = FindButton(menu, "menu.build");
                Need(GetViewport().GuiGetFocusOwner() == build, "El foco primero no llega a la acción principal sin partida.");
                Need(FindButton(menu, "menu.continue").IsInsideTree() && build.Icon is not null, "Falta una acción o el icono del constructor.");
                VerifyMenuContrast(build);
                VerifyMenuContrast(settings);
            }
            await Capture("inicio");
            if (!_before) await VerifyPortada(menu);
            string original = File.ReadAllText(_settingsPath);
            await Click(settings);
            var panel = menu.GetChildren().OfType<SettingsPanel>().Single();
            var column = panel.GetChild(1) as VBoxContainer ?? throw new InvalidOperationException("No existe la columna principal.");
            var back = FindButton(panel, "settings.back");
            Need(GetViewport().GetVisibleRect().Encloses(column.GetGlobalRect())
                && GetViewport().GetVisibleRect().Encloses(back.GetGlobalRect()), "Ajustes o Volver no caben.");
            if (!_before)
            {
                var backing = panel.FindChild("SettingsBackdrop", true, false) as ColorRect;
                var saving = panel.FindChild("SettingsSavingExplanation", true, false) as Label;
                var status = panel.FindChild("SettingsStatus", true, false) as Label;
                Need(backing is not null && Mathf.IsEqualApprox(backing.Color.A, 1)
                    && saving?.Text == Localization.Get("settings.changesSavedImmediately")
                    && status?.Text == string.Empty, "Ajustes transparenta el menú o repite el aviso inicial.");
                var language = panel.FindChild("Language", true, false) as OptionButton ?? throw new InvalidOperationException("Falta Idioma.");
                Need(GetViewport().GuiGetFocusOwner() == language, "Foco inicial de Ajustes incorrecto.");
                var help = panel.FindChild("SettingsOptionExplanation", true, false) as Label ?? throw new InvalidOperationException("Falta ayuda contextual.");
                Need(help.Text == Localization.Get("settings.help.language"), "Ayuda por foco no corresponde a Idioma.");
                var resolution = panel.FindChild("Resolution", true, false) as OptionButton ?? throw new InvalidOperationException("Falta Resolución.");
                await Move(resolution);
                Need(help.Text == Localization.Get("settings.help.resolution"), "Ayuda por ratón no corresponde a Resolución.");
                Need(language.GetThemeStylebox("focus") is StyleBoxFlat { BorderWidthLeft: >= 2 }, "No hay contorno de foco visible.");
            }
            await Capture("ajustes");
            if (!_before) await VerifyBackdrop(panel);
            await VerifyControls(panel);

            Need(File.ReadAllText(_settingsPath) == original, "Consultar Ajustes modificó sus datos.");
            await Click(back);
            Need(!GodotObject.IsInstanceValid(panel), "Volver no cerró Ajustes después de las interacciones.");
            Need(File.ReadAllText(_settingsPath) == original, "Volver alteró los ajustes restaurados.");
            if (!_before) Need(GetViewport().GuiGetFocusOwner() == settings, "No devuelve el foco al cerrar Ajustes.");
            Need(!File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath), "El menú escribió archivos de juego.");
            if (!_before)
            {
                var browse = FindButton(menu, "menu.examples");
                await Click(browse);
                await Click(FindButton(menu, ExampleShips.NameKey(ExampleShips.All[0].Id)));
                Need(GetTree().CurrentScene is Main, "Elegir una nave explícitamente no inició el vuelo.");
            }
            GD.Print($"MENUNATIVO OK {_size.X}x{_size.Y} idioma={_language} antes={_before} capturas={(_before ? 5 : 10)}");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"MENUNATIVO FALLO: {ex}");
            GetTree().Quit(1);
        }
    }

    // Inspección de los estilos que usa el control real, no una paleta
    // duplicada. El estado deshabilitado no es una acción disponible.
    private static void VerifyMenuContrast(Button button)
    {
        Need(!string.IsNullOrWhiteSpace(button.Text) || !string.IsNullOrWhiteSpace(button.AccessibilityName),
            "Una acción no tiene nombre visible ni accesible.");
        foreach (var (style, ink) in new[] { ("normal", "font_color"), ("hover", "font_hover_color"),
            ("pressed", "font_pressed_color"), ("hover_pressed", "font_hover_pressed_color") })
        {
            Need(button.GetThemeStylebox(style) is StyleBoxFlat, "Falta superficie verificable de " + style);
            var plate = (StyleBoxFlat)button.GetThemeStylebox(style);
            var foreground = button.GetThemeColor(ink);
            // Contraste conservador con fondo negro y blanco cuando hay alfa.
            foreach (var backdrop in new[] { Colors.Black, Colors.White })
            {
                var background = backdrop.Lerp(plate.BgColor, plate.BgColor.A);
                var actual = background.Lerp(foreground, foreground.A);
                double l1 = RelativeLuminance(actual), l2 = RelativeLuminance(background);
                Need((Math.Max(l1, l2) + .05) / (Math.Min(l1, l2) + .05) >= 4.5,
                    $"Contraste insuficiente: {button.Text}, {style}");
            }
        }
        Need(button.GetThemeStylebox("focus") is StyleBoxFlat { BorderWidthLeft: >= 2 },
            "El control no tiene foco visible.");
        Need(button.GetGlobalRect().Size.Y >= MenuTheme.TargetHeight, "Acción demasiado pequeña.");
        GD.Print("UXCONTRASTE OK " + button.Text);

        static double RelativeLuminance(Color color)
        {
            static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }
    }

    private async Task VerifyPortada(Node menu)
    {
        var choices = menu.FindChild("MenuExampleChoices", true, false) as Control
            ?? throw new InvalidOperationException("Falta el desplegable de naves.");
        var browse = FindButton(menu, "menu.examples");
        var motion = FindButton(menu, "menu.motion.resume");
        Need(!choices.Visible && browse.Icon is not null && !browse.ButtonPressed, "El desplegable debe iniciar cerrado.");
        await Click(browse);
        Need(choices.IsVisibleInTree() && GetTree().CurrentScene == menu, "Abrir el catálogo no puede lanzar una nave.");
        await Capture("ejemplos");
        await PressPortada(Key.Escape);
        Need(!choices.Visible && GetViewport().GuiGetFocusOwner() == browse, "Escape no cierra o no devuelve foco al mando.");
        await PressPortada(Key.Enter);
        Need(choices.Visible, "Enter no despliega los ejemplos.");
        await PressPortada(Key.Tab);
        Need(GetViewport().GuiGetFocusOwner() == FindButton(menu, ExampleShips.NameKey(ExampleShips.All[0].Id)),
            "Tab no alcanza el primer ejemplo.");
        await PressPortada(Key.Escape);
        Need(!choices.Visible, "Escape no cierra con el foco dentro del catálogo.");
        await Click(motion);
        string layout = MapLayout(menu);
        byte[] movingA = await Capture("movimiento-a");
        await Frames(102);
        byte[] movingB = await Capture("movimiento-b");
        Need(!movingA.SequenceEqual(movingB) && layout == MapLayout(menu), "No cambia el fondo o se desplazó un control.");
        await Click(motion);
        byte[] stillA = await Capture("estatico-a");
        await Frames(102);
        byte[] stillB = await Capture("estatico-b");
        Need(stillA.SequenceEqual(stillB), "La portada sigue moviéndose después de pausar.");
        GD.Print("PORTADA movimiento=True pausa=True interfazFija=True catalogo=True raton=True teclado=True");
    }

    private static string MapLayout(Node menu) => string.Join("|", menu.FindChildren("*", "Control", true, false)
        .OfType<Control>().Where(c => c.IsVisibleInTree() && c is Label or Button)
        .Select(c => $"{c.Name}:{c.GetGlobalRect()}"));

    private async Task PressPortada(Key key)
    {
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
            await Frames(3);
        }
    }

    private async Task VerifyBackdrop(SettingsPanel panel)
    {
        var backing = Require<ColorRect>(panel, "SettingsBackdrop");
        Need(backing.Material is ShaderMaterial { Shader.ResourcePath: "res://Shaders/settings-orbital-quiet.gdshader" }
            && Mathf.IsEqualApprox(backing.Color.A, 1), "No hay una ilustración propia y opaca en Ajustes.");
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var a = GetTree().Root.GetTexture().GetImage();
        await Frames(22);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var b = GetTree().Root.GetTexture().GetImage();
        Need(a.GetData().SequenceEqual(b.GetData()), "La ilustración de Ajustes se mueve.");
        float min = 1, max = 0;
        for (int y = 87; y <= 97; y++)
        for (int x = 81; x <= 98; x++)
        {
            Color pixel = a.GetPixel(x * _size.X / 100, y * _size.Y / 100);
            float luma = .2126f * pixel.R + .7152f * pixel.G + .0722f * pixel.B;
            min = Mathf.Min(min, luma);
            max = Mathf.Max(max, luma);
        }
        Need(max - min >= .036f && max < .34f, $"El limbo no se distingue o domina la zona libre ({min:F3}–{max:F3}).");
        GD.Print($"AJUSTESORBITA estático=True opaco=True limbo={min:F3}..{max:F3}");
    }

    private async Task VerifyControls(SettingsPanel panel)
    {
        var option = Require<OptionButton>(panel, "Resolution");
        PopupMenu popup = option.GetPopup();
        int initial = option.Selected;
        var originalResolution = GameFlow.Settings.Resolution;

        await Click(option);
        Need(popup.Visible && popup.IsItemChecked(initial) && popup.ItemCount == VideoModes.Supported.Count,
            "El desplegable no abre por ratón o no muestra todas las opciones y su selección.");
        var nativeWindow = new Rect2I(Vector2I.Zero, _size);
        Need(nativeWindow.Encloses(new Rect2I(popup.Position, popup.Size)), "El desplegable de resolución se recorta.");
        await Capture("resolucion-abierta");
        await Press(Key.Escape);
        Need(!popup.Visible && option.Selected == initial, "Escape cambió la resolución.");

        option.GrabFocus();
        await Press(Key.Enter);
        Need(popup.Visible, "Enter no abrió la resolución.");
        int proposed = initial + 1 < popup.ItemCount ? initial + 1 : initial - 1;
        await MovePopupFocus(popup, proposed);
        await Press(Key.Enter);
        Need(!popup.Visible && option.Selected == proposed && GameFlow.Settings.Resolution == VideoModes.Supported[proposed],
            "Teclado no aplicó la resolución elegida.");

        option.GrabFocus();
        await Press(Key.Enter);
        await MovePopupFocus(popup, initial);
        await Press(Key.Enter);
        Need(!popup.Visible && option.Selected == initial && GameFlow.Settings.Resolution == originalResolution,
            "No se pudo restaurar por teclado la resolución original.");
        GetTree().Root.Size = _size;
        await Frames(8);

        var slider = Require<HSlider>(panel, "SettingsVolume");
        double originalVolume = slider.Value;
        Vector2 start = slider.GetGlobalRect().Position + new Vector2((float)(slider.Ratio * slider.Size.X), slider.Size.Y / 2);
        Vector2 end = slider.GetGlobalRect().Position + new Vector2(slider.Size.X * .47f, slider.Size.Y / 2);
        await MotionAt(start, 0);
        await MouseAt(start, MouseButton.Left, true);
        await MotionAt(end, MouseButtonMask.Left);
        await MouseAt(end, MouseButton.Left, false);
        Need(slider.Value < originalVolume - 12 && Math.Abs(GameFlow.Settings.MasterVolume * 100 - slider.Value) < 1e-5,
            "El arrastre del asa no cambió y guardó Volumen.");
        await Capture("deslizador");
        slider.GrabFocus();
        for (int i = 0; i < 100 && slider.Value < originalVolume; i++) await Press(Key.Right);
        Need(slider.Value == originalVolume, "No se pudo restaurar Volumen con teclas.");

        var scroll = Require<ScrollContainer>(panel, "SettingsKeysScroll");
        var bar = scroll.GetVScrollBar();
        double startScroll = bar.Value;
        await MotionAt(scroll.GetGlobalRect().GetCenter(), 0);
        await MouseAt(scroll.GetGlobalRect().GetCenter(), MouseButton.WheelDown, true);
        // Entrada sintética: entrega también el flanco de soltar como hace la
        // ventana, o la GUI puede retener la captura del ratón en el scroll.
        await MouseAt(scroll.GetGlobalRect().GetCenter(), MouseButton.WheelDown, false);
        Need(bar.Value > startScroll, "La rueda no desplaza la lista de teclas.");
        bar.GrabFocus();
        double afterWheel = bar.Value;
        await Press(Key.Down);
        Need(bar.Value > afterWheel, "El asidero no admite teclado.");
        await Capture("teclas-desplazadas");
        GD.Print("AJUSTESCONTROLES desplegable=True seleccion=True restaurado=True arrastre=True rueda=True teclas=True");
    }

    private async Task MovePopupFocus(PopupMenu popup, int to)
    {
        for (int i = 0; i <= popup.ItemCount && popup.GetFocusedItem() != to; i++)
            await Press(popup.GetFocusedItem() > to ? Key.Up : Key.Down);
        Need(popup.GetFocusedItem() == to, "El teclado no alcanzó la opción de resolución.");
    }

    private static T Require<T>(Node root, string name) where T : Control =>
        root.FindChild(name, true, false) as T ?? throw new InvalidOperationException($"Falta {name}.");

    private async Task Press(Key key)
    {
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
            await Frames(2);
        }
    }

    private async Task MouseAt(Vector2 point, MouseButton button, bool pressed)
    {
        Vector2 p = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, Position = p, GlobalPosition = p });
        Input.FlushBufferedEvents();
        await Frames(3);
    }

    private async Task MotionAt(Vector2 point, MouseButtonMask mask)
    {
        Vector2 p = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, ButtonMask = mask });
        Input.FlushBufferedEvents();
        await Frames(3);
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static Button FindButton(Node root, string key) =>
        root.FindChildren("*", "Button", true, false).OfType<Button>().Single(button => button.Text == Localization.Get(key) && button.IsVisibleInTree());

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private Vector2 Point(Control target) => GetViewport().GetFinalTransform() * target.GetGlobalRect().GetCenter();

    private async Task Move(Control target)
    {
        Vector2 p = Point(target);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p });
        Input.FlushBufferedEvents();
        await Frames(3);
    }

    private async Task Click(Control target)
    {
        await Move(target);
        foreach (bool pressed in new[] { true, false })
        {
            Vector2 p = Point(target);
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = p, GlobalPosition = p });
            Input.FlushBufferedEvents();
            await Frames(4);
        }
    }

    private async Task<byte[]> Capture(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetTree().Root.GetTexture().GetImage();
        Need(image is not null && image.GetSize() == _size && image.SavePng(Path.Combine(_out!, name + ".png")) == Error.Ok,
            $"No se pudo capturar {name} a {_size}.");
        return image!.GetData();
    }
}
