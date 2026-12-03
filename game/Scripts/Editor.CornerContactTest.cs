using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string CornerContactTestFlag = "--editor-corner-test";

    private async void RunCornerContactTest()
    {
        try
        {
            string? directory = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CORNER_EVIDENCE");
            string? scratch = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CORNER_PROFILE");
            CheckCornerTest(!string.IsNullOrEmpty(scratch) && scratch == System.Environment.GetEnvironmentVariable("APPDATA")
                && System.IO.Path.GetFileName(scratch).StartsWith("ors-ci-editor-corner-", System.StringComparison.Ordinal)
                && System.IO.Directory.Exists(scratch), "perfil de prueba no aislado");
            bool capture = !string.IsNullOrEmpty(directory);
            _designPath = System.IO.Path.Combine(scratch!, "fixture-design.json");
            var tree = GetTree();
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                tree.Root.ContentScaleSize = size;
                if (capture) tree.Root.Size = size;
                await Wait();
                CheckCornerTest(GetViewportRect().Size == new Vector2(size.X, size.Y), $"viewport inesperado: {GetViewportRect().Size}");
                foreach (var (fixture, x, valid, warning) in new[]
                {
                    ("corner", 2, true, true),
                    ("face", 1, true, false),
                    ("isolated", 4, false, false)
                })
                {
                    var design = new Vessel(fixture);
                    design.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
                    design.AddPart(PartCatalog.Require("tank_1x2"), x, 1);
                    design.AddPart(PartCatalog.Require("engine_kolibri"), x, 0);
                    // Setup through the same reader as a player's F9, not a bypass of the scene/UI path.
                    // Invalid fixture remains placeable in blueprints and is installed via editor model.
                    if (valid)
                        VesselDesignStore.Save(design, _designPath);
                    else
                    {
                        _vessel = design;
                        UpdateStatus();
                        QueueRedraw();
                    }

                    foreach (var language in new[] { Language.Spanish, Language.English })
                    {
                        Localization.SetLanguage(language);
                        if (valid)
                        {
                            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F9, Pressed = true });
                            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F9, Pressed = false });
                        }
                        else
                            UpdateStatus();
                        await Wait();
                        var report = _vessel.Validate();
                        CheckCornerTest(_vessel.Name == fixture && report.IsValid == valid && _vessel.IsFlyable == valid,
                            $"fixture inesperado: {fixture} valid={report.IsValid} flyable={_vessel.IsFlyable}");
                        string message = language == Language.Spanish ? "Unión solo por esquina" : "Corner-only joint";
                        bool shown = _status.Text.Contains(message, System.StringComparison.Ordinal);
                        CheckCornerTest(shown == warning, $"texto de esquina: fixture={fixture} idioma={language} esperado={warning} mostrado={shown}");
                        if (!valid)
                            CheckCornerTest(report.DisconnectedPartIds.Count == 2, "cambió el control de piezas aisladas");
                        if (capture)
                        {
                            var image = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                            var pixelAt = ToScreen(2, 3);
                            var pixel = image!.GetPixel((int)pixelAt.X, (int)pixelAt.Y);
                            bool amber = pixel.R > 0.86f && pixel.G > 0.53f && pixel.G < 0.82f && pixel.B < 0.33f;
                            CheckCornerTest(amber == warning, $"marca de esquina: {fixture} {language} {size} pixel={pixel}");
                            string name = $"{size.Y}p-{fixture}-{(language == Language.Spanish ? "es" : "en")}.png";
                            CheckCornerTest(image.SavePng(System.IO.Path.Combine(directory!, name)) == Error.Ok, "no se pudo guardar PNG");
                        }
                        GD.Print($"EDITORCORNERTST OK {size.X}x{size.Y} {fixture} {language} valid={valid} warning={shown}");
                    }
                }
            }
            tree.Quit();
            async System.Threading.Tasks.Task Wait()
            {
                for (int i = 0; i < 5; i++)
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORCORNERTST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }

    private static void CheckCornerTest(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException(message);
    }
}
