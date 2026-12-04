using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    internal async void RunStageScopeTest()
    {
        SceneTree tree = GetTree();
        try
        {
            string? profile = System.Environment.GetEnvironmentVariable("ORS_STAGE_SCOPE_PROFILE");
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_STAGE_SCOPE_EVIDENCE");
            bool es = System.Environment.GetEnvironmentVariable("ORS_STAGE_SCOPE_HEIGHT") == "720";
            var size = es ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            CheckCornerTest(profile is not null && evidence is not null &&
                profile == System.Environment.GetEnvironmentVariable("APPDATA") &&
                profile == System.Environment.GetEnvironmentVariable("LOCALAPPDATA") &&
                Path.GetFileName(profile).StartsWith("ors-ci-editor-stage-scope-", StringComparison.Ordinal) &&
                Directory.Exists(profile) && !File.Exists(Path.Combine(profile, "diseno.json")) &&
                !File.Exists(Path.Combine(profile, "carrera.json")) && !File.Exists(Path.Combine(profile, "partida.json")),
                "Perfil de comparación no aislado.");
            GameFlow.UseUserDataDir(profile!);
            _careerPath = GameFlow.CareerPath;
            _designPath = GameFlow.DesignPath;
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 100_000);
            CheckCornerTest(UpgradeRules.Buy(_career, UpgradeTree.UpgradeForPart("decoupler_2x1")!), "No se habilitó el separador de prueba.");
            _shop.Initialize(_career);
            _career.SaveFile(_careerPath);
            File.WriteAllText(GameFlow.SavePath, "unchanged primary fixture");
            File.WriteAllText(GameFlow.SavePath + ".bak", "unchanged backup fixture");
            string[] protectedPaths = [_careerPath, GameFlow.SavePath, GameFlow.SavePath + ".bak"];
            byte[][] protectedBytes = protectedPaths.Select(File.ReadAllBytes).ToArray();
            var fixture = new Vessel("Comparación de etapas");
            fixture.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            fixture.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            fixture.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 3);
            fixture.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            var legacy = VesselDesignStore.Capture(fixture);
            legacy.Version = 1;
            File.WriteAllText(_designPath, VesselDesignStore.ToJson(legacy));
            byte[] before = File.ReadAllBytes(_designPath);

            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
            GameFlow.ApplyLanguage(GameFlow.Settings);
            Press(Key.F9);
            await Wait();
            CheckCornerTest(GetViewportRect().Size == new Vector2(size.X, size.Y) &&
                _savedStageDraft is null && _stageLaunchModes.IsVisibleInTree() &&
                _stageLaunchModes.Text.Contains(Localization.Get("editor.stageDraft.freeAutomaticScope")) &&
                File.ReadAllBytes(_designPath).SequenceEqual(before) && !File.Exists(_designPath + ".bak"), "El plano v1 no quedó en el modo automático original.");
            await FreeFlight(savedOrder: false);
            CheckCornerTest(File.ReadAllBytes(_designPath).SequenceEqual(before) && !File.Exists(_designPath + ".bak"), "El vuelo libre automático tocó el plano v1.");

            Click(_stageDraftToggle.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(StageDraftActive && _stageDraftInfo.Text.Contains(es ? "separadores solo como señal" : "separator signals only"),
                "El modo de ensayo no distingue las señales.");
            foreach (var (x, y) in new[] { (0.5, 0.5), (0.5, 3.5) })
            {
                Click(ToScreen(x, y));
                await Wait();
                CheckCornerTest(!_stageDraftLater.Disabled, "La pieza de prueba no admite mover la acción al siguiente paso.");
                Click(_stageDraftLater.GetGlobalRect().GetCenter());
                await Wait();
            }
            Click(_stageDraftKeep.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(!StageDraftActive && _savedStageDraft is not null &&
                File.ReadAllBytes(_designPath + ".bak").SequenceEqual(before), "Guardar no respetó el plano anterior.");
            byte[] proposal = File.ReadAllBytes(_designPath);
            var plan = JsonNode.Parse(proposal)!;
            CheckCornerTest(plan["Version"]!.GetValue<int>() == 3 && plan["StageDraft"]!.AsArray().Count == 2 &&
                plan["StageDraft"]!.AsArray().All(item => item!["TargetStage"]!.GetValue<int>() == 1), "No se persistieron los dos pasos explícitos.");

            Press(Key.F9);
            await Wait();
            CheckCornerTest(_savedStageDraft is not null &&
               Part(_vessel, "engine_kolibri").StageIndex == 0 && Part(_vessel, "decoupler_2x1").StageIndex == 0,
               "F9 no recuperó la propuesta o cambió la agrupación estructural.");
            var modeRect = _stageLaunchModes.GetGlobalRect();
            var freeRect = _stageDraftFreeFlight.GetGlobalRect();
            CheckCornerTest(_stageLaunchModes.Text.Contains(es ? "Lanzamiento normal: secuencia automática." : "Normal launch: automatic sequence.") &&
                _stageLaunchModes.Text.Contains(es ? "no cambia la carrera" : "no career changes") &&
                _stageDraftFreeFlight.Text == (es ? "Probar orden en vuelo libre" : "Try order in free flight") &&
                GetViewportRect().Encloses(modeRect) && GetViewportRect().Encloses(freeRect) &&
                !modeRect.Intersects(freeRect) && !modeRect.Intersects(_constructionUndoButton.GetGlobalRect()) &&
                !freeRect.Intersects(_constructionUndoButton.GetGlobalRect()),
                $"La elección no se lee o tapa un control: etiqueta={modeRect}, botón={freeRect}.");
            await Capture("modes");
            await FreeFlight(savedOrder: true);
            CheckCornerTest(File.ReadAllBytes(_designPath).SequenceEqual(proposal) && File.ReadAllBytes(_designPath + ".bak").SequenceEqual(before) &&
                Protected(), "El vuelo libre con marcas escribió el plano o archivos del jugador.");

            Press(Key.Enter);
            await Wait();
            CheckCornerTest(tree.CurrentScene is Main, "Enter no abrió el vuelo normal.");
            var renderer = tree.CurrentScene!.GetChildren().OfType<WorldRenderer>().Single();
            var normal = renderer.Sim.Vessel;
            CheckCornerTest(normal.ActiveStageIndex == 0 && !Part(normal, "engine_kolibri").EngineOn &&
                normal.Parts.All(p => p.Attached), "El vuelo normal arrancó fuera de la agrupación automática.");
            Press(Key.Enter);
            await Wait();
            CheckCornerTest(Part(normal, "engine_kolibri").EngineOn && normal.ActiveStageIndex == 0,
                "Lanzar normal esperó el paso manual en vez del encendido automático.");
            await Capture("normal-auto");
            Press(Key.Space);
            await Wait();
            CheckCornerTest(normal.ActiveStageIndex == 1 && !Part(normal, "engine_kolibri").Attached &&
                Part(normal, "capsule_small").Attached && Protected(), "Espacio no respetó la separación física normal o escribió datos del jugador.");
            GD.Print($"STAGESCOPE OK {size.X}x{size.Y} {(es ? "es" : "en")} legacy_v1_unchanged=1 saved_v3=1 free_saved_engine=1 separator_no_detach_in_free=1 stock_launch_auto=1 stock_space_unchanged=1 player_files_unchanged=1");
            tree.Quit();

            static PartInstance Part(Vessel vessel, string id) => vessel.Parts.Single(p => p.Definition.Id == id);
            bool Protected() => protectedPaths.Select(File.ReadAllBytes).Zip(protectedBytes, (a, b) => a.SequenceEqual(b)).All(x => x);
            async System.Threading.Tasks.Task FreeFlight(bool savedOrder)
            {
                Click(_stageDraftFreeFlight.GetGlobalRect().GetCenter());
                await Wait();
                var flight = _stageDraftFlight;
                CheckCornerTest(flight is not null, "El botón no abrió el vuelo libre existente.");
                var go = (Button)flight!.FindChild("PracticeVirtualStageNext", true, false)!;
                var close = (Button)flight.FindChild("PracticeVirtualStageExit", true, false)!;
                var mode = (Label)flight.FindChild("PracticeVirtualStageMode", true, false)!;
                var practice = flight.Flight.Vessel;
                CheckCornerTest(flight.Flight.Throttle == 0 && mode.Text.Contains(savedOrder
                    ? (es ? "propuesta manual" : "manual proposal") : (es ? "automát" : "automatic"), StringComparison.OrdinalIgnoreCase),
                    $"Modo de vuelo libre equivocado: {mode.Text}.");
                Click(go.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(Part(practice, "engine_kolibri").EngineOn != savedOrder &&
                    Part(practice, "decoupler_2x1").Attached && practice.ActiveStageIndex == 0 &&
                    flight.Flight.Throttle == 0 && Protected(), "El primer paso no respetó el orden o separó.");
                if (savedOrder)
                {
                    Click(go.GetGlobalRect().GetCenter());
                    await Wait();
                    CheckCornerTest(Part(practice, "engine_kolibri").EngineOn &&
                        Part(practice, "decoupler_2x1").Attached && !flight.Lamps.Contains(Part(practice, "decoupler_2x1").Id) &&
                        practice.ActiveStageIndex == 0 && Protected(), "El segundo paso no encendió el motor marcado sin separar.");
                    await Capture("free-saved");
                }
                Click(close.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_stageDraftFlight is null && _vessel.Parts.All(p => p.Attached) && !_vessel.Parts.Any(p => p.EngineOn),
                    "La práctica contaminó el editor normal.");
            }

            async System.Threading.Tasks.Task Capture(string state)
            {
                var image = tree.Root.GetTexture().GetImage();
                CheckCornerTest(image.GetSize() == size &&
                    image.SavePng(Path.Combine(evidence!, $"{size.Y}-{state}.png")) == Error.Ok, "Captura no válida.");
            }

            static void Press(Key key)
            {
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
                Input.FlushBufferedEvents();
            }

            async System.Threading.Tasks.Task Wait()
            {
                for (int frame = 0; frame < 10; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (Exception error)
        {
            GD.Print($"STAGESCOPE FAIL {error}");
            tree.Quit(1);
        }
    }
}
