using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string StagePreviewTestFlag = "--editor-stage-preview-test";

    private async void RunStagePreviewTest()
    {
        try
        {
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_STAGE_EVIDENCE");
            string? scratch = System.Environment.GetEnvironmentVariable("ORS_EDITOR_STAGE_PROFILE");
            CheckCornerTest(!string.IsNullOrEmpty(scratch) && scratch == System.Environment.GetEnvironmentVariable("APPDATA")
                && System.IO.Path.GetFileName(scratch).StartsWith("ors-ci-editor-stage-", System.StringComparison.Ordinal)
                && System.IO.Directory.Exists(scratch), "perfil de etapas no aislado");
            bool capture = !string.IsNullOrEmpty(evidence);
            _designPath = System.IO.Path.Combine(scratch!, "fixture-design.json");

            var design = new Vessel("Tres etapas");
            design.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            design.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 3);
            design.AddPart(PartCatalog.Require("engine_kolibri"), 0, 4);
            design.AddPart(PartCatalog.Require("tank_1x2"), 0, 5);
            design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 7);
            design.AddPart(PartCatalog.Require("capsule_small"), 0, 8);
            CheckCornerTest(design.Validate().IsValid && design.Stages.Count == 3 &&
                design.Stages.Select(s => s.Parts.Count).SequenceEqual(new[] { 3, 3, 1 }), "fixture de etapas incorrecto");
            VesselDesignStore.Save(design, _designPath);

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
                    CheckCornerTest(_vessel.Name == design.Name && _vessel.Stages.Count == 3, "F9 no cargó el plano real");
                    CheckCornerTest(!_stagePreviewPanel.IsVisibleInTree(), "la vista quedó abierta sin pedirla");
                    Click(_buildStages.GetGlobalRect().GetCenter());
                    await Wait();
                    var button = FindChild("StagePreviewNext", true, false) as Button;
                    var info = FindChild("StagePreviewInfo", true, false) as Label;
                    CheckCornerTest(button is not null && button.IsVisibleInTree() && info is not null && !info.Visible,
                        "falta un control real de previsualización cerrado inicialmente");
                    string baseline = State();
                    for (int i = 0; i < _vessel.Stages.Count; i++)
                    {
                        Click(button!.GetGlobalRect().GetCenter());
                        await Wait();
                        var members = _vessel.Stages[i].Parts.Where(p => p.Attached).ToList();
                        string heading = (es ? "Etapa " : "Stage ") + $"{i + 1}/3";
                        CheckCornerTest(info!.IsVisibleInTree() && info.Text.Contains(heading) &&
                            members.All(p => info.Text.Contains(p.Definition.DisplayName)), "orden o piezas equivocadas: " + info.Text);
                        CheckCornerTest(viewport.Encloses(button.GetGlobalRect()) && viewport.Encloses(info.GetGlobalRect()),
                            "previsualización sale del viewport");
                        CheckCornerTest(State() == baseline, "la lectura mutó la nave, índices o propulsión");
                        if (capture)
                        {
                            var image = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                            foreach (var stage in _vessel.Stages)
                            foreach (var part in stage.Parts)
                            {
                                GridRect rect = GridRect.Of(part);
                                Vector2 p = ToScreen(rect.MaxX, (rect.MinY + rect.MaxY) * 0.5);
                                Color rgb = image!.GetPixel((int)p.X, (int)p.Y);
                                bool cyan = rgb.R > 0.24f && rgb.R < 0.41f && rgb.G > 0.78f && rgb.B > 0.94f;
                                CheckCornerTest(cyan == (stage.Index == i), $"contorno de {part.Definition.Id}: etapa={stage.Index + 1} prevista={i + 1} rgb={rgb}");
                            }
                            string name = $"{size.Y}p-stage-{i + 1}-{(es ? "es" : "en")}.png";
                            CheckCornerTest(image!.SavePng(System.IO.Path.Combine(evidence!, name)) == Error.Ok, "no se pudo guardar PNG");
                        }
                        GD.Print($"EDITORSTAGETST OK {size.X}x{size.Y} {language} stage={i + 1} members={members.Count}");
                    }
                    Click(button!.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(!info!.IsVisibleInTree() && State() == baseline, "cerrar vista mutó la nave");
                    Click(button.GetGlobalRect().GetCenter());
                    await Wait();
                    Press(Key.Delete);
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Count == 0 && !button.IsVisibleInTree() && !info.IsVisibleInTree(),
                        "se muestra una etapa fantasma en un plano vacío");
                    GD.Print($"EDITORSTAGETST CLEAR OK {size.X}x{size.Y} {language}");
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
            async System.Threading.Tasks.Task Wait()
            {
                for (int i = 0; i < 5; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORSTAGETST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }
}
