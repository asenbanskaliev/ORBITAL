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
                    CheckCornerTest(!_stageDraftPanel.IsVisibleInTree(), "Etapas no inicia plegado.");
                    Press(Key.F3);
                    await Wait();
                    Click(_sequenceRehearse.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(_sequenceNext.IsVisibleInTree() && _sequenceStep == -1 &&
                        _sequencePicture.Length == 3 && _sequenceStatus.Text.StartsWith(es ? "Inicio" : "Start"),
                        "falta el inicio real del ensayo");
                    string baseline = State();
                    for (int i = 0; i < _vessel.Stages.Count; i++)
                    {
                        Click(_sequenceNext.GetGlobalRect().GetCenter());
                        await Wait();
                        var members = _vessel.Stages[i].Parts.Where(p => p.Attached).ToList();
                        var dropped = _vessel.Stages.Take(i).SelectMany(stage => stage.Parts).Where(p => p.Attached).Select(p => p.Id);
                        string heading = es ? (i == 0 ? "Encender etapa 1" : $"Separar {i}") :
                            (i == 0 ? "Start stage 1" : $"Separate {i}");
                        CheckCornerTest(_sequenceStep == i && _sequenceTargets[i].Text.Contains(heading) &&
                            _sequencePicture[i].Parts.ToHashSet().SetEquals(members.Select(p => p.Id)) &&
                            _sequencePicture[i].Released.ToHashSet().SetEquals(dropped), "orden o piezas equivocadas: " + _sequenceStatus.Text);
                        CheckCornerTest(viewport.Encloses(_sequenceNext.GetGlobalRect()) &&
                            viewport.Encloses(_sequenceStatus.GetGlobalRect()), "previsualización sale del viewport");
                        CheckCornerTest(State() == baseline, "la lectura mutó la nave, índices o propulsión");
                        if (capture)
                        {
                            using var image = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                            foreach (var group in _vessel.Stages)
                            foreach (var part in group.Parts)
                            {
                                GridRect rect = GridRect.Of(part);
                                Vector2 p = ToScreen(rect.MaxX, (rect.MinY + rect.MaxY) * 0.5);
                                Color rgb = image!.GetPixel((int)p.X, (int)p.Y);
                                bool mint = rgb.R > 0.43f && rgb.R < 0.55f && rgb.G > 0.85f && rgb.B > 0.75f && rgb.B < 0.86f;
                                CheckCornerTest(mint == (group.Index == i), $"contorno de {part.Definition.Id}: etapa={group.Index + 1} prevista={i + 1} rgb={rgb}");
                            }
                            string name = $"{size.Y}p-stage-{i + 1}-{(es ? "es" : "en")}.png";
                            CheckCornerTest(image!.SavePng(System.IO.Path.Combine(evidence!, name)) == Error.Ok, "no se pudo guardar PNG");
                        }
                        GD.Print($"EDITORSTAGETST OK {size.X}x{size.Y} {language} stage={i + 1} members={members.Count}");
                    }
                    CheckCornerTest(_sequenceNext.Disabled &&
                        _sequenceStatus.Text.Contains(es ? "no tiene motor" : "no engine"), "la última etapa no explicó la falta de motor");
                    Click(_sequenceReset.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(_sequenceStep == -1 && State() == baseline, "reiniciar vista mutó la nave");
                    Press(Key.Escape);
                    await Wait();
                    Press(Key.Delete);
                    await Wait();
                    Press(Key.F3);
                    await Wait();
                    Click(_sequenceRehearse.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(_vessel.Parts.Count == 0 && _sequenceTargets.Count == 0 && _sequenceNext.Disabled &&
                        _sequenceStatus.IsVisibleInTree(), "se muestra una etapa fantasma en un plano vacío");
                    Press(Key.Escape);
                    await Wait();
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
