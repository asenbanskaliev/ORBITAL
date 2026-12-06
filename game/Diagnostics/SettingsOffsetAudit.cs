using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

// Entrada dedicada. Usa el mismo menú y panel que el juego, en un perfil desechable.
public partial class SettingsOffsetAudit : Node
{
    private bool Rendered => DisplayServer.GetName() != "headless";

    public override void _Ready() => Callable.From(Run).CallDeferred();

    private async void Run()
    {
        try
        {
            string profile = RequiredPath("ORS_SETTINGS_OFFSET_PROFILE");
            string output = RequiredPath("ORS_SETTINGS_OFFSET_OUTPUT");
            Directory.CreateDirectory(output);
            Need(Directory.Exists(profile) && !Directory.EnumerateFileSystemEntries(profile).Any(),
                "Se requiere un perfil desechable vacío.");
            bool english = System.Environment.GetEnvironmentVariable("ORS_SETTINGS_OFFSET_EN") == "1";
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            var language = english ? Language.English : Language.Spanish;
            Window root = GetTree().Root;
            root.ContentScaleSize = size;
            root.Size = size;
            if (Rendered) root.GrabFocus();
            GameFlow.UseUserDataDir(profile);
            GameSettingsStore.Save(new GameSettings { UiLanguage = language, Resolution = new(size.X, size.Y) },
                Path.Combine(profile, "ajustes.json"));
            var menu = GD.Load<PackedScene>("res://Scenes/Menu.tscn").Instantiate<Menu>();
            AddChild(menu);
            await Frames(8);
            Need(Localization.Current == language && GetViewport().GetVisibleRect().Size == (Vector2)size,
                "Idioma o tamaño lógico inesperado.");
            var settings = FindButton(menu, "menu.settings");

            var baseline = await Open(null, null);
            Need(baseline.EntryTweenForAudit is null && !baseline.EntryTitleForAudit.OffsetTransformEnabled,
                "El piloto estaba activo por defecto.");
            var baselineShape = Geometry(baseline);
            using var before = await Capture("antes-fotograma-4");
            await Close(baseline);

            var reduced = await Open("1", "1");
            Need(reduced.EntryTweenForAudit is null && !reduced.EntryTitleForAudit.OffsetTransformEnabled
                && Geometry(reduced) == baselineShape, "El modo reducido no es inmediato.");
            using var noMotion = await Capture("reducido-fotograma-4");
            if (Rendered) Need(before!.GetData().SequenceEqual(noMotion!.GetData()), "El modo reducido no es idéntico al original.");
            await Close(reduced);

            var pilot = await Open("1", "0");
            var title = pilot.EntryTitleForAudit;
            var tween = pilot.EntryTweenForAudit;
            GD.Print($"AJUSTESOFFSET inicio tween={tween is not null} enabled={title.OffsetTransformEnabled} offset={title.OffsetTransformPosition}");
            Need(tween is not null && title.OffsetTransformEnabled && title.OffsetTransformVisualOnly
                && title.OffsetTransformPosition.Y <= -9f, "El encabezado no empezó con desplazamiento visual.");
            tween!.CustomStep(4.0 / 60.0);
            Need(title.OffsetTransformPosition.Y is < -1f and > -9f && Geometry(pilot) == baselineShape,
                "El paso determinista cambió geometría o no avanzó.");
            using var mid = await Capture("despues-fotograma-4");
            if (Rendered)
            {
                Rect2 region = Geometry(pilot).Title;
                int changed = 0;
                for (int y = 0; y < size.Y; y++)
                for (int x = 0; x < size.X; x++)
                {
                    if (before!.GetPixel(x, y) == mid!.GetPixel(x, y)) continue;
                    Need(region.Grow(12).HasPoint(new Vector2(x, y)), "Cambio de raster fuera del encabezado.");
                    changed++;
                }
                Need(changed > 150, "El cambio del encabezado no se ve en el raster.");
                GD.Print($"AJUSTESOFFSET raster={changed}");
            }

            var resolution = pilot.FindChild("Resolution", true, false) as OptionButton ?? throw new InvalidOperationException();
            await Click(resolution, new Vector2(5, resolution.Size.Y / 2));
            Need(resolution.GetPopup().Visible && title.OffsetTransformEnabled, "El borde del selector no recibe clic durante el movimiento.");
            resolution.GetPopup().Hide();
            await Frames(2);
            var languageSelector = (OptionButton)pilot.FindChild("Language", true, false)!;
            languageSelector.GrabFocus();
            await ParkPointer();

            tween.CustomStep(.2);
            Need(!title.OffsetTransformEnabled && title.OffsetTransformPosition.IsZeroApprox() && Geometry(pilot) == baselineShape,
                "El piloto no restauró transformada y geometría al terminar.");
            using var settled = await Capture("despues-estable");
            if (Rendered) Need(before!.GetData().SequenceEqual(settled!.GetData()), "La escena estable cambió.");
            await Close(pilot);

            // Comprueba un cierre real durante la transición, sin esperar al tween.
            var interrupted = await Open("1", "0");
            Need(interrupted.EntryTitleForAudit.OffsetTransformEnabled, "La segunda apertura no inicia transición.");
            await Close(interrupted);
            GD.Print($"AJUSTESOFFSET OK {size.X}x{size.Y} render={Rendered} foco=True clicBorde=True");
            GetTree().Quit();

            async Task<SettingsPanel> Open(string? enabled, string? reduced)
            {
                System.Environment.SetEnvironmentVariable("ORS_SETTINGS_OFFSET_PILOT", enabled);
                System.Environment.SetEnvironmentVariable("ORS_SETTINGS_OFFSET_REDUCED", reduced);
                await Click(settings);
                var panel = menu.GetChildren().OfType<SettingsPanel>().Single();
                Need(GetViewport().GuiGetFocusOwner() == panel.FindChild("Language", true, false),
                    "Ajustes no conserva el foco inicial de Idioma.");
                await ParkPointer();
                return panel;
            }

            async Task Close(SettingsPanel panel)
            {
                await Click(FindButton(panel, "settings.back"));
                Need(!GodotObject.IsInstanceValid(panel) && GetViewport().GuiGetFocusOwner() == settings,
                    "Volver no cierra o no recupera el foco del menú.");
            }

            async Task<Image?> Capture(string file)
            {
                if (!Rendered) return null;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var image = GetViewport().GetTexture().GetImage();
                Need(image.GetSize() == size && image.SavePng(Path.Combine(output, file + ".png")) == Error.Ok,
                    "No se guardó una captura del tamaño nativo.");
                return image;
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"AJUSTESOFFSET FALLO: {ex}");
            GetTree().Quit(1);
        }
    }

    private static (Rect2 Title, Rect2 Language, Rect2 Resolution, Rect2 Back) Geometry(SettingsPanel panel) =>
        (panel.EntryTitleForAudit.GetGlobalRect(), ((Control)panel.FindChild("Language", true, false)!).GetGlobalRect(),
         ((Control)panel.FindChild("Resolution", true, false)!).GetGlobalRect(), FindButton(panel, "settings.back").GetGlobalRect());

    private static Button FindButton(Node root, string key) =>
        root.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == Localization.Get(key));

    private async Task ParkPointer()
    {
        Vector2 p = new(8, 8);
        GetTree().Root.PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true);
        await Frames(3);
    }

    private async Task Click(Control target, Vector2? local = null)
    {
        Vector2 p = local is Vector2 l ? target.GetGlobalRect().Position + l : target.GetGlobalRect().GetCenter();
        Window viewport = GetTree().Root;
        viewport.PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true);
        foreach (bool pressed in new[] { true, false })
        {
            viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = p, GlobalPosition = p }, true);
            await Frames(1);
        }
        await Frames(3);
    }

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static string RequiredPath(string key) =>
        System.Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException($"Falta {key}.");

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
