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
public partial class MenuScreenAudit : Node
{
    private string? _out;
    private Vector2I _expected;
    private bool _english;
    private readonly List<string> _manifest = new();
    internal static void Install(Menu menu)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--visual-screen-audit")) return;
        var root = menu.GetTree().Root;
        if (root.GetNodeOrNull<MenuScreenAudit>("OrsVisualAudit") is not null) return;
        var audit = new MenuScreenAudit { Name = "OrsVisualAudit" };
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
            var resume = Controls<Button>(Current).Single(b => b.Name == "MenuContinue");
            var career = Controls<Button>(Current).Single(b => b.Text == Localization.Get("menu.career"));
            var openSettings = Controls<Button>(Current).Single(b => b.Name == "MenuOpenSettings");
            var credits = Controls<LinkButton>(Current).Single(b => b.Name == "MapAssetCredits");
            Need(!Controls<Label>(Current).Any(l => l.Name == "MenuContinueNotice"), "el aviso no arrancó oculto");
            await Capture("01-menu-practica", "Menú público; perfil sin partida.");
            await Click("menu.continue");
            var notice = Controls<Label>(Current).Single(l => l.Name == "MenuContinueNotice");
            Need(notice.Text == Localization.Get("menu.noSave")
                && notice.GetGlobalRect().Position.Y > resume.GetGlobalRect().End.Y
                && notice.GetGlobalRect().End.Y < career.GetGlobalRect().Position.Y,
                "el aviso no quedó debajo de Continuar y antes de Carrera");
            await Capture("02-sin-partida", "Aviso asociado a Continuar y sin tapar otra opción.");
            string settingsPath = Path.Combine(GameFlow.UserDataDir, "ajustes.json");
            string before = File.ReadAllText(settingsPath);
            await Click("menu.settings");
            var panel = Current.GetChildren().OfType<SettingsPanel>().Single();
            var applied = Controls<Label>(panel).Single(l => l.Name == "VideoApplied");
            string expectedMode = _english ? "Windowed" : "Ventana";
            Need(applied.Text.Contains($": {expectedMode} {_expected.X}x{_expected.Y}", StringComparison.Ordinal),
                $"modo de ventana en idioma o tamaño incorrecto: {applied.Text}");
            var card = Controls<VBoxContainer>(Current).Single(c => c.Name == "SettingsCard");
            var shield = Controls<ColorRect>(Current).Single(c => c.Name == "SettingsShield");
            var frame = Controls<Panel>(Current).Single(c => c.Name == "SettingsFrame");
            var mute = Controls<CheckButton>(Current).Single(c => c.Name == "SettingsMute");
            var language = Controls<OptionButton>(Current).Single(c => c.Name == "Language");
            var back = Controls<Button>(Current).Single(c => c.Name == "SettingsBack");
            await Capture("03-ajustes", "Marco abierto; incluye geometría del banco en el log.");
            Need(before == File.ReadAllText(settingsPath), "abrir Ajustes escribió el perfil");
            Need(shield.Color.A == 1 && shield.GetGlobalRect().Encloses(GetViewport().GetVisibleRect()),
                $"el escudo no cubre entero: alfa={shield.Color.A}, rect={shield.GetGlobalRect()}, viewport={GetViewport().GetVisibleRect()}");
            Need(GetViewport().GetVisibleRect().Encloses(frame.GetGlobalRect())
                && frame.GetGlobalRect().Encloses(card.GetGlobalRect()),
                $"marco={frame.GetGlobalRect()}, columna={card.GetGlobalRect()}, viewport={GetViewport().GetVisibleRect()}");
            await Frames();
            Need(GetViewport().GuiGetFocusOwner() == language, "el primer foco no entró al selector de idioma");
            await KeyPress(Key.Tab, shift: true);
            Need(GetViewport().GuiGetFocusOwner() == back, "Mayús+Tab desde el inicio escapó o no llegó a Volver");
            await KeyPress(Key.Tab, shift: false);
            Need(GetViewport().GuiGetFocusOwner() == language, "Tab desde Volver no regresó al primer control");
            var underlying = Controls<Button>(Current).Single(c => c.Text == Localization.Get("ship.service"));
            var hiddenRect = underlying.GetGlobalRect();
            var shieldPoint = new Vector2(hiddenRect.End.X - 12, hiddenRect.GetCenter().Y);
            Need(!frame.GetGlobalRect().HasPoint(shieldPoint), "el punto de control debe quedar fuera de la placa");
            await ClickPoint(shieldPoint);
            Need(ReferenceEquals(Current.GetChildren().OfType<SettingsPanel>().Single(), panel)
                && before == File.ReadAllText(settingsPath) && GameFlow.PendingVessel is null,
                "el clic exterior atravesó Ajustes o cambió ajustes");
            await ClickPoint(credits.GetGlobalRect().GetCenter());
            Need(Current.GetNodeOrNull<AcceptDialog>("MapAssetCreditsDialog")?.Visible != true
                && ReferenceEquals(Current.GetChildren().OfType<SettingsPanel>().Single(), panel),
                "el enlace Créditos abrió otro diálogo por debajo de Ajustes");
            // La captura ya se tomó sin foco cualificado antes de tocar nada.
            bool previousMute = GameFlow.Settings.Muted;
            await ClickPoint(mute.GetGlobalRect().GetCenter());
            Need(GameFlow.Settings.Muted != previousMute && AudioServer.IsBusMute(0) == !previousMute
                && GameSettingsStore.Load(settingsPath).Muted == !previousMute,
                "silencio no aplicó al instante o no se guardó");
            await Click("settings.back");
            Need(!Controls<Label>(Current).Any(l => l.Text == Localization.Get("settings.title"))
                && GetViewport().GuiGetFocusOwner() == openSettings,
                "Volver no cerró o no restituyó el foco al botón de Ajustes");
            var reduced = new Vector2I(960, 540);
            GetTree().Root.ContentScaleSize = reduced;
            GetTree().Root.Size = reduced;
            await Frames(12);
            Need(GetViewport().GetVisibleRect().Size == new Vector2(960, 540)
                && GetViewport().GetVisibleRect().Encloses(career.GetGlobalRect()), "menú fuera de la ventana reducida");
            Rect2 creditBounds = credits.GetGlobalRect();
            var actionColumns = Controls<VBoxContainer>(Current)
                .Where(c => c.Name == "MenuMainActions" || c.Name == "MenuExampleActions").ToArray();
            Need(GetViewport().GetVisibleRect().Encloses(creditBounds)
                && actionColumns.Length == 2
                && actionColumns.All(column => !creditBounds.Intersects(column.GetGlobalRect())),
                "Créditos se oculta o solapa una columna en 960×540");
            await Click("menu.settings");
            var narrowCard = Controls<Panel>(Current).Single(c => c.Name == "SettingsFrame").GetGlobalRect();
            var narrowBack = Controls<Button>(Current).Single(c => c.Name == "SettingsBack");
            Need(GetViewport().GetVisibleRect().Encloses(narrowCard)
                && narrowCard.Encloses(narrowBack.GetGlobalRect()), "Volver queda fuera en 960x540");
            await Capture("04-ajustes-960x540", "Ventana reducida: marco y botón Volver visibles.", reduced);
            await Click("settings.back");
            Need(GetViewport().GuiGetFocusOwner() == openSettings, "no reanudó el foco en ventana reducida");
            GD.Print($"MENUMODAL OK {_expected.X}x{_expected.Y} lang={(_english ? "en" : "es")} captures=4 inline=True opaque=True clickShield=True focusCycle=True muteSave=True back=True narrow=True creditsIndependent=True modalCreditsShield=True");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"MENUMODAL FAIL {ex.Message}");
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
        await ClickPoint(button!.GetGlobalRect().GetCenter());
    }

    private async Task ClickPoint(Vector2 point)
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

    private async Task KeyPress(Key key, bool shift)
    {
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey
                { Keycode = key, PhysicalKeycode = key, Pressed = pressed, ShiftPressed = shift });
            Input.FlushBufferedEvents();
            await Frames();
        }
    }

    private async Task Capture(string key, string observation, Vector2I? actual = null)
    {
        await Frames(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetTree().Root.GetTexture().GetImage();
        string file = key + ".png";
        Need(image is not null && image.GetSize() == (actual ?? _expected) && image.SavePng(Path.Combine(_out!, file)) == Error.Ok,
            $"No se pudo guardar la captura nativa de {key}");
        Vector2I seen = actual ?? _expected;
        _manifest.Add($"{file}\t{seen.X}x{seen.Y}\t{Current.SceneFilePath}\t{observation}");
        File.WriteAllLines(Path.Combine(_out!, Path.ChangeExtension("casos", "tsv")), new[] { "archivo\tresolución\tescena\tcondición" }.Concat(_manifest));
    }
}
