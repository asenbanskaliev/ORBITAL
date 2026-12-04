using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string StageDraftTestFlag = "--editor-stage-draft-test";

    private async void RunStageDraftTest()
    {
        try
        {
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_DRAFT_EVIDENCE");
            string? scratch = System.Environment.GetEnvironmentVariable("ORS_EDITOR_DRAFT_PROFILE");
            CheckCornerTest(!string.IsNullOrEmpty(scratch) && scratch == System.Environment.GetEnvironmentVariable("APPDATA")
                && System.IO.Path.GetFileName(scratch).StartsWith("ors-ci-editor-draft-", System.StringComparison.Ordinal)
                && System.IO.Directory.Exists(scratch), "perfil de ensayo no aislado");
            bool capture = !string.IsNullOrEmpty(evidence);
            var tree = GetTree();

            var design = new Vessel("Borrador de dos etapas");
            design.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            design.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 3);
            design.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            CheckCornerTest(design.Validate().IsValid && design.Stages.Count == 2, "fixture de etapas incorrecto");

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
                    foreach (int version in new[] { VesselDesignStore.FirstSupportedVersion, VesselDesignStore.CurrentVersion })
                    {
                        _designPath = System.IO.Path.Combine(scratch!, $"stage-draft-v{version}.json");
                        var stored = VesselDesignStore.Capture(design);
                        stored.Version = version;
                        System.IO.File.WriteAllText(_designPath, VesselDesignStore.ToJson(stored));
                        byte[] bytes = System.IO.File.ReadAllBytes(_designPath);
                        Press(Key.F9);
                        await Wait();
                        CheckCornerTest(_vessel.Name == design.Name && _vessel.Stages.Count == 2 && _vessel.Validate().IsValid,
                            "F9 no cargó el plano de dos etapas");
                        string baseline = State();
                        var toggle = FindChild("StageDraftToggle", true, false) as Button;
                        var later = FindChild("StageDraftLater", true, false) as Button;
                        var undo = FindChild("StageDraftUndo", true, false) as Button;
                        var info = FindChild("StageDraftInfo", true, false) as Label;
                        CheckCornerTest(toggle is not null && later is not null && undo is not null && info is not null,
                            "falta un control de ensayo manual en el editor real");
                        await OpenStageTools();
                        Click(toggle!.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(info!.IsVisibleInTree() && info.Text.Contains(es ? "El vuelo normal sigue en automático" : "Normal flight stays automatic"),
                            "el ensayo no se distingue del orden aplicado");
                        CheckCornerTest(_status.Text.Contains(es ? "Sal del ensayo para lanzar" : "Exit rehearsal to launch") &&
                            _status.Text.Contains(es ? "Esc cancela" : "Esc cancels"), "la ayuda ofrece un lanzamiento bloqueado");
                        Click(ToScreen(0.5, 0.5)); // Select the real lower engine in the canvas.
                        await Wait();
                        string draftPrefix = es ? "Ensayo: " : "Draft: ";
                        CheckCornerTest(!later!.Disabled && info.Text.Contains(draftPrefix + "1"), "no seleccionó motor de primera etapa");
                        Click(later.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(info.Text.Contains(draftPrefix + "2") && !undo!.Disabled && State() == baseline,
                            "mover no cambió sólo el ensayo");
                        Press(Key.Enter);
                        await Wait();
                        CheckCornerTest(IsInsideTree() && State() == baseline &&
                            System.IO.File.ReadAllBytes(_designPath).SequenceEqual(bytes),
                            "Enter aplicó el ensayo, lanzó o guardó el plano");

                        if (capture && version == VesselDesignStore.FirstSupportedVersion)
                        {
                            CheckCornerTest(viewport.Encloses(info.GetGlobalRect()) && viewport.Encloses(later.GetGlobalRect()),
                                "panel de ensayo sale del viewport");
                            var image = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                            Vector2 p = ToScreen(1, 0.5);
                            Color rgb = image!.GetPixel((int)p.X, (int)p.Y);
                            CheckCornerTest(rgb.R > 0.72f && rgb.G < 0.66f && rgb.B > 0.92f, $"pieza elegida no marcada: {rgb}");
                            string name = $"{size.Y}p-draft-{(es ? "es" : "en")}.png";
                            CheckCornerTest(image.SavePng(System.IO.Path.Combine(evidence!, name)) == Error.Ok, "no se pudo guardar PNG");
                        }

                        Click(undo!.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(undo.Disabled && info.Text.Contains(draftPrefix + "1"), "no deshizo la asignación del ensayo");
                        Click(later.GetGlobalRect().GetCenter());
                        await Wait();
                        Press(Key.Escape);
                        await Wait();
                        CheckCornerTest(!info.IsVisibleInTree() && State() == baseline, "Escape no canceló la sesión sin cambios");

                        await OpenStageTools();
                        Click(toggle.GetGlobalRect().GetCenter());
                        await Wait();
                        Click(ToScreen(0.5, 0.5));
                        await Wait();
                        CheckCornerTest(info.Text.Contains(draftPrefix + "1"), "reabrir arrastró una asignación cancelada");
                        Click(toggle.GetGlobalRect().GetCenter());
                        await Wait();
                        var original = FindChild("StagePreviewNext", true, false) as Button;
                        var originalInfo = FindChild("StagePreviewInfo", true, false) as Label;
                        CheckCornerTest(original is not null && original.IsVisibleInTree() && !info.IsVisibleInTree(),
                            "el botón de cancelar no devolvió la vista oficial");
                        if (!originalInfo!.IsVisibleInTree())
                        {
                            Click(original!.GetGlobalRect().GetCenter());
                            await Wait();
                        }
                        CheckCornerTest(originalInfo!.Text.Contains(es ? "Etapa 1/2" : "Stage 1/2") &&
                            originalInfo.Text.Contains(PartCatalog.Require("engine_kolibri").DisplayName),
                            "la vista oficial ya no muestra el motor original");

                        Press(Key.Escape);
                        await Wait();
                        Press(Key.F9);
                        await Wait();
                        CheckCornerTest(State() == baseline && System.IO.File.ReadAllBytes(_designPath).SequenceEqual(bytes),
                            "F9 o el ensayo alteró el plano anterior");
                        GD.Print($"EDITORSTAGEDRAFTTST OK {size.X}x{size.Y} {language} v{version} move undo escape cancel legacy");
                    }
                }
            }
            tree.Quit();
            async System.Threading.Tasks.Task OpenStageTools()
            {
                if (_stageShelfOpen) return;
                Click(_buildStages.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_stageShelfOpen && _stageDraftPanel.IsVisibleInTree(), "no se abrió Ensayar desde Etapas");
            }
            string State() => VesselDesignStore.ToJson(_vessel) + ":" + _vessel.ActiveStageIndex + ":" +
                string.Join(",", _vessel.Parts.Select(p => $"{p.Id}/{p.StageIndex}/{p.EngineOn}/{p.Attached}/{p.Fuel}"));
            static void Press(Key key)
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = true });
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = false });
            }
            async System.Threading.Tasks.Task Wait()
            {
                for (int i = 0; i < 5; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORSTAGEDRAFTTST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }
}
