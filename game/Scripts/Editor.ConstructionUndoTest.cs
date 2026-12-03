using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string UndoConstructionTestFlag = "--editor-undo-test";

    private async void RunUndoConstructionTest()
    {
        try
        {
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_UNDO_EVIDENCE");
            string? scratch = System.Environment.GetEnvironmentVariable("ORS_EDITOR_UNDO_PROFILE");
            CheckCornerTest(!string.IsNullOrEmpty(scratch) && scratch == System.Environment.GetEnvironmentVariable("APPDATA")
                && System.IO.Path.GetFileName(scratch).StartsWith("ors-ci-editor-undo-", System.StringComparison.Ordinal)
                && System.IO.Directory.Exists(scratch), "perfil de deshacer no aislado");
            bool capture = !string.IsNullOrEmpty(evidence);
            _designPath = System.IO.Path.Combine(scratch!, "legacy-design.json");
            var design = new Vessel("Plano anterior");
            design.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            design.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 3).CustomColor = PartColorPalette.Next(null);
            design.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            var prior = VesselDesignStore.Capture(design);
            prior.Version = VesselDesignStore.FirstSupportedVersion;
            System.IO.File.WriteAllText(_designPath, VesselDesignStore.ToJson(prior));
            byte[] oldBytes = System.IO.File.ReadAllBytes(_designPath);
            var tree = GetTree();
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                tree.Root.ContentScaleSize = size;
                if (capture) tree.Root.Size = size;
                await Wait();
                var viewport = GetViewportRect();
                CheckCornerTest(viewport.Size == new Vector2(size.X, size.Y), $"viewport inesperado: {viewport.Size}");

                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    bool es = language == Language.Spanish;
                    Localization.SetLanguage(language);
                    Press(Key.F9);
                    await Wait();
                    CheckCornerTest(_vessel.Name == design.Name && _vessel.Validate().IsValid && _vessel.Stages.Count == 2,
                        "F9 no cargó el plano v1");
                    var stageButton = FindChild("StagePreviewNext", true, false) as Button;
                    var stageInfo = FindChild("StagePreviewInfo", true, false) as Label;
                    var undo = FindChild("ConstructionUndo", true, false) as Button;
                    CheckCornerTest(stageButton is not null && stageInfo is not null, "falta la vista de etapas existente");
                    if (!stageInfo!.IsVisibleInTree())
                    {
                        Click(stageButton!.GetGlobalRect().GetCenter());
                        await Wait();
                    }
                    string stageLabel = stageInfo.Text;
                    CheckCornerTest(stageLabel.Contains(es ? "Etapa 1/2" : "Stage 1/2"), "vista original de etapas desviada");
                    string baseline = State();
                    bool initiallyDisabled = undo is not null && undo.Disabled;

                    RightClick(ToScreen(0.5, 3.5)); // Identical path to an accidental user deletion.
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Count == 3 && !_vessel.Validate().IsValid && !stageInfo.IsVisibleInTree(),
                        "el clic secundario no borró el separador real");
                    RightClick(ToScreen(5.5, 4.5)); // No-op must not replace the only history entry.
                    await Wait();
                    CheckCornerTest(initiallyDisabled && undo is not null && !undo.Disabled && undo.IsVisibleInTree() &&
                        viewport.Encloses(undo.GetGlobalRect()), "no existe Deshacer de construcción utilizable con ratón tras el borrado");
                    await Capture("removed");
                    Click(undo!.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(State() == baseline && undo.Disabled && stageInfo.IsVisibleInTree() && stageInfo.Text == stageLabel,
                        "deshacer no restauró pieza, color, identidad, grupo o vista de etapas");
                    await Capture("restored");

                    // A mirrored placement is a single edit; Undo removes both new pieces.
                    CheckCornerTest(_symmetry, "simetría esperada, sin cambios durante la restauración");
                    Click(ToScreen(3.5, 0.5));
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Count == 6 && !undo.Disabled, "colocación simétrica no acreditada");
                    Click(undo.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(State() == baseline && undo.Disabled, "deshacer no quitó ambas piezas espejadas");

                    Press(Key.Delete);
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Count == 0 && !undo.Disabled, "vaciar no quedó como una sola acción");
                    Click(undo.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(State() == baseline && undo.Disabled, "deshacer no recuperó el plano vaciado");

                    Click(stageButton!.GetGlobalRect().GetCenter()); // Close/normalize preview before next language pass.
                    Click(stageButton.GetGlobalRect().GetCenter());
                    RightClick(ToScreen(0.5, 3.5));
                    Press(Key.F9);
                    await Wait();
                    CheckCornerTest(State() == baseline && undo.Disabled && System.IO.File.ReadAllBytes(_designPath).SequenceEqual(oldBytes),
                        "F9 dejó historial obsoleto o la edición tocó el plano v1 en disco");
                    GD.Print($"EDITORUNDOTST OK {size.X}x{size.Y} {language} right=1 mirrored=2 clear=1 legacy=v1");

                    async System.Threading.Tasks.Task Capture(string state)
                    {
                        if (!capture) return;
                        var image = tree.Root.GetTexture().GetImage();
                        CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                        string name = $"{size.Y}p-{state}-{(es ? "es" : "en")}.png";
                        CheckCornerTest(image!.SavePng(System.IO.Path.Combine(evidence!, name)) == Error.Ok, "no se pudo guardar PNG");
                    }
                }
            }
            tree.Quit();
            string State() => VesselDesignStore.ToJson(_vessel) + ":" + _vessel.ActiveStageIndex + ":" +
                string.Join(",", _vessel.Parts.Select(p => $"{p.Id}/{p.StageIndex}/{p.EngineOn}/{p.Attached}/{p.Fuel}"));
            static void Press(Key key)
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
            }
            void RightClick(Vector2 canvas)
            {
                MoveMouse(canvas);
                Vector2 pos = GetViewport().GetFinalTransform() * canvas;
                foreach (bool pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Right, Pressed = pressed,
                    });
                Input.FlushBufferedEvents();
            }
            async System.Threading.Tasks.Task Wait()
            {
                for (int i = 0; i < 5; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORUNDOTST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }
}
