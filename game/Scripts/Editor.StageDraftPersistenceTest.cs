using System.Linq;
using System.IO;
using System.Text.Json.Nodes;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private const string PersistStageDraftTestFlag = "--editor-persist-stage-draft-test";

    internal static string RequirePersistStageDraftProfile()
    {
        string? profile = System.Environment.GetEnvironmentVariable("ORS_EDITOR_PERSIST_PROFILE");
        CheckCornerTest(!string.IsNullOrEmpty(profile) && profile == System.Environment.GetEnvironmentVariable("APPDATA")
            && Path.GetFileName(profile).StartsWith("ors-ci-editor-persist-", System.StringComparison.Ordinal)
            && Directory.Exists(profile), "perfil de persistencia no aislado");
        return profile!;
    }

    internal async void RunPersistStageDraftTest()
    {
        try
        {
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_PERSIST_EVIDENCE");
            string scratch = RequirePersistStageDraftProfile();
            bool capture = !string.IsNullOrEmpty(evidence);
            bool checkPractice = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CHECK_PRACTICE") == "1";
            bool checkFreeFlight = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CHECK_FREE_FLIGHT") == "1";
            bool checkIgnition = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CHECK_IGNITION") == "1";
            var tree = GetTree();
            var design = new Vessel("Propuesta verificable");
            design.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            design.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 3);
            design.AddPart(PartCatalog.Require("capsule_small"), 0, 4);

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
                    foreach (int version in new[] { 1, 2 })
                    {
                        _designPath = Path.Combine(scratch!, $"stage-{size.Y}-{language}-v{version}.json");
                        var stored = VesselDesignStore.Capture(design);
                        stored.Version = version;
                        File.WriteAllText(_designPath, VesselDesignStore.ToJson(stored));
                        byte[] old = File.ReadAllBytes(_designPath);
                        Press(Key.F9);
                        await Wait();
                        CheckCornerTest(_vessel.Name == design.Name && _vessel.Stages.Count == 2 &&
                            File.ReadAllBytes(_designPath).SequenceEqual(old), "F9 tocó el formato anterior");
                        var toggle = FindChild("StageDraftToggle", true, false) as Button;
                        var later = FindChild("StageDraftLater", true, false) as Button;
                        var keep = FindChild("StageDraftKeep", true, false) as Button;
                        var automatic = FindChild("StageDraftAutomatic", true, false) as Button;
                        var info = FindChild("StageDraftInfo", true, false) as Label;
                        CheckCornerTest(toggle is not null && later is not null && info is not null, "falta el ensayo existente");
                        await OpenStageTools();
                        Click(toggle!.GetGlobalRect().GetCenter());
                        await Wait();
                        Click(ToScreen(0.5, 0.5));
                        await Wait();
                        Click(later!.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(keep is not null && keep.IsVisibleInTree() && !keep.Disabled &&
                            automatic is not null, "no existe guardado voluntario de propuesta");
                        var step = FindChild("StageDraftStep", true, false) as Button;
                        var result = FindChild("StageDraftStepResult", true, false) as Label;
                        CheckCornerTest(step is not null && result is not null, "falta un control de transición del ensayo");
                        string engine = _vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri").Definition.DisplayName;
                        string prefix = es ? "Ensayo: " : "Draft: ";
                        Click(step!.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(result!.IsVisibleInTree() && !result.Text.Contains(engine)
                            && result.Text.StartsWith(es ? "Paso 1:" : "Step 1:"), "la propuesta todavía acciona el motor en el paso original");
                        Click(step.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(result.Text.Contains(engine) && result.Text.StartsWith(es ? "Paso 2:" : "Step 2:")
                            && _stageDraftCuedParts.Contains(_stageDraftSelection!.Id)
                            && _vessel.Parts.All(p => p.Attached) && _vessel.ActiveStageIndex == 0
                            && File.ReadAllBytes(_designPath).SequenceEqual(old), "el segundo paso no accionó el motor virtual o tocó la nave/plano");
                        CheckCornerTest(info!.Text.Contains(prefix + "2"), "propuesta no seleccionada");
                        if (capture && version == 1)
                        {
                            CheckCornerTest(viewport.Encloses(keep!.GetGlobalRect()) && viewport.Encloses(info.GetGlobalRect())
                                && viewport.Encloses(result.GetGlobalRect()),
                                "modal de guardar fuera del viewport");
                            var im = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(im is not null && im.GetSize() == size, "captura incompleta");
                            CheckCornerTest(im!.SavePng(Path.Combine(evidence!, $"{size.Y}p-persist-{(es ? "es" : "en")}.png")) == Error.Ok,
                                "no pudo guardar captura");
                        }
                        Click(keep!.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(!info.IsVisibleInTree() && File.ReadAllBytes(_designPath + ".bak").SequenceEqual(old),
                            "guardar no conservó la generación previa");
                        var v3 = Read();
                        var ids = v3["Parts"]!.AsArray().Select(p => p!["BlueprintPartId"]!.GetValue<int>()).ToArray();
                        int engineId = v3["Parts"]!.AsArray().Single(p => p!["DefinitionId"]!.GetValue<string>() == "engine_kolibri")!["BlueprintPartId"]!.GetValue<int>();
                        CheckCornerTest(v3["Version"]!.GetValue<int>() == 3 && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Length
                            && v3["StageDraft"]!.AsArray().Single()!["PartId"]!.GetValue<int>() == engineId
                            && v3["StageDraft"]!.AsArray().Single()!["TargetStage"]!.GetValue<int>() == 1,
                            "faltan identidades durables o el destino correcto");
                        InvalidCopies(v3, _designPath);

                        Press(Key.F9);
                        await Wait();
                        CheckCornerTest(_vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri").StageIndex == 0 &&
                            _vessel.ActiveStageIndex == 0, "leer v3 aplicó etapas en vuelo");
                        if (checkFreeFlight)
                            await CheckFreeFlight(true, capture && version == 1, $"{size.Y}p-{language}");
                        await OpenStageTools();
                        Click(toggle.GetGlobalRect().GetCenter());
                        await Wait();
                        Click(ToScreen(0.5, 0.5));
                        await Wait();
                        CheckCornerTest(info.Text.Contains(prefix + "2"), "reabrir no recuperó la propuesta guardada");
                        if (checkPractice)
                            await CheckFlightPractice(true, capture && version == 1, $"{size.Y}p-{language}");
                        if (checkIgnition)
                            await CheckEnginePractice(true, capture && version == 1, $"{size.Y}p-{language}");
                        Click(step.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(result!.IsVisibleInTree() && !result.Text.Contains(engine)
                            && !_stageDraftCuedParts.Contains(_stageDraftSelection!.Id), "la propuesta recargada perdió el paso virtual");
                        Click(toggle.GetGlobalRect().GetCenter());
                        await Wait();
                        Press(Key.F5);
                        await Wait();
                        CheckCornerTest(Read()["Parts"]!.AsArray().Select(p => p!["BlueprintPartId"]!.GetValue<int>()).SequenceEqual(ids),
                            "F5 perdió las identidades de la propuesta");
                        // Removing and replacing an unrelated tank changes its ordinal
                        // and runtime ID. The identities of surviving parts cannot drift.
                        var orig = StableIds(Read());
                        if (_stageShelfOpen)
                        {
                            Click(_buildStages.GetGlobalRect().GetCenter());
                            await Wait();
                        }
                        if (_symmetry) Press(Key.X);
                        RightClick(ToScreen(0.5, 1.5));
                        await Wait();
                        Click(ToScreen(0.5, 1.5));
                        await Wait();
                        Press(Key.F5);
                        await Wait();
                        var edited = StableIds(Read());
                        CheckCornerTest(edited["engine_kolibri"] == orig["engine_kolibri"] &&
                            edited["decoupler_2x1"] == orig["decoupler_2x1"] &&
                            edited["capsule_small"] == orig["capsule_small"] &&
                            edited["tank_1x2"] > orig.Values.Max(), "ID de una pieza sobreviviente cambió o se recicló un ID anterior");

                        // A now-orphaned proposal refuses normal save before rotating.
                        byte[] liveBefore = File.ReadAllBytes(_designPath);
                        byte[] backupBefore = File.ReadAllBytes(_designPath + ".bak");
                        RightClick(ToScreen(0.5, 0.5));
                        await Wait();
                        Press(Key.F5);
                        await Wait();
                        CheckCornerTest(File.ReadAllBytes(_designPath).SequenceEqual(liveBefore) &&
                            File.ReadAllBytes(_designPath + ".bak").SequenceEqual(backupBefore), "un guardado inválido tocó el vivo o su respaldo");
                        Press(Key.F9);
                        await Wait();

                        await OpenStageTools();
                        Click(automatic!.GetGlobalRect().GetCenter());
                        await Wait();
                        var back = Read();
                        CheckCornerTest(back["Version"]!.GetValue<int>() == 2 && back["StageDraft"] is null &&
                            back["Parts"]!.AsArray().All(p => p!["BlueprintPartId"] is null), "volver a automático no retiró la propuesta");
                        Press(Key.F9);
                        await Wait();
                        if (checkFreeFlight)
                        {
                            await CheckFreeFlight(false, false, "");
                            GD.Print($"EDITORFREEFLIGHT OK {size.X}x{size.Y} {language} v{version}");
                        }
                        await OpenStageTools();
                        Click(toggle.GetGlobalRect().GetCenter());
                        await Wait();
                        Click(ToScreen(0.5, 0.5));
                        await Wait();
                        CheckCornerTest(info.Text.Contains(prefix + "1"), "automático arrastró una propuesta antigua");
                        Click(step.GetGlobalRect().GetCenter());
                        await Wait();
                        CheckCornerTest(result.IsVisibleInTree() && result.Text.Contains(engine)
                            && _stageDraftCuedParts.Contains(_stageDraftSelection!.Id)
                            && result.Text.StartsWith(es ? "Paso 1:" : "Step 1:"), "volver a automático no restauró la acción original");
                        if (checkPractice)
                        {
                            await CheckFlightPractice(false, false, "");
                            GD.Print($"EDITORPRACTICELAMPS OK {size.X}x{size.Y} {language} v{version}");
                        }
                        if (checkIgnition)
                        {
                            await CheckEnginePractice(false, false, "");
                            GD.Print($"EDITORPRACTICEIGNITION OK {size.X}x{size.Y} {language} v{version}");
                        }
                        Press(Key.Escape);
                        await Wait();
                        CheckCornerTest(!result.IsVisibleInTree() && _vessel.Parts.All(p => p.Attached) &&
                            _vessel.ActiveStageIndex == 0, "cancelar dejó la acción visible o alteró la nave");
                        GD.Print($"EDITORPERSISTTST OK {size.X}x{size.Y} {language} v{version} v3 ids fallback automatic effective-virtual-transition flight-unmodified");
                    }
                }
            }
            tree.Quit();
            async System.Threading.Tasks.Task CheckFlightPractice(bool assigned, bool image, string suffix)
            {
                var open = FindChild("StageDraftFlyPractice", true, false) as Button;
                CheckCornerTest(open is not null && open.IsVisibleInTree(), "falta el acceso a la práctica de vuelo");
                byte[] before = File.ReadAllBytes(_designPath);
                var source = _vessel;
                int engineId = source.Parts.Single(p => p.Definition.Id == "engine_kolibri").Id;
                Click(open!.GetGlobalRect().GetCenter());
                await Wait();
                var practice = FindChild("PracticeVirtualStageFlight", true, false) as PracticeVirtualStageFlight;
                CheckCornerTest(practice is not null && practice.Flight.Time > 0 &&
                    !System.Object.ReferenceEquals(practice.Flight.Vessel, source) &&
                    practice.Lamps.Count == 0, "la práctica no es una simulación aislada con los testigos apagados");
                var mode = practice!.FindChild("PracticeVirtualStageMode", true, false) as Label;
                CheckCornerTest(mode is not null && mode.Text.Contains(assigned ? "manual" : "auto"),
                    "la práctica no identifica el orden activo");
                var advance = practice.FindChild("PracticeVirtualStageNext", true, false) as Button;
                var close = practice.FindChild("PracticeVirtualStageExit", true, false) as Button;
                CheckCornerTest(advance is not null && close is not null, "faltan controles de práctica");
                Click(advance!.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(practice.Lamps.Contains(engineId) == !assigned,
                    "el primer paso no respetó el modo asignado/automático");
                Click(advance.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(practice.Lamps.Contains(engineId) && practice.Flight.Vessel.ActiveStageIndex == 0 &&
                    practice.Flight.Debris.Count == 0 && practice.Flight.Vessel.Parts.All(p => p.Attached)
                    && source.Parts.All(p => p.Attached) && source.ActiveStageIndex == 0
                    && File.ReadAllBytes(_designPath).SequenceEqual(before),
                    "el testigo no se encendió o modificó geometría/etapa/plano");
                if (image)
                {
                    CheckCornerTest(practice.DrawnLampCount == practice.Lamps.Count, "no se dibujó el testigo de la pieza");
                    var screen = tree.Root.GetTexture().GetImage();
                    CheckCornerTest(screen is not null &&
                        screen.SavePng(Path.Combine(evidence!, $"flight-lamps-{suffix}.png")) == Error.Ok,
                        "no pudo capturar la práctica de vuelo");
                }
                Click(advance.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(practice.Lamps.Count == 0 && practice.DrawnLampCount == 0,
                    "reiniciar dejó testigos encendidos");
                if (assigned) Press(Key.Escape);
                else Click(close!.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(FindChild("PracticeVirtualStageFlight", true, false) is null && StageDraftActive &&
                    System.Object.ReferenceEquals(_vessel, source), "salir cambió la sesión del editor o dejó la práctica viva");
            }
            async System.Threading.Tasks.Task CheckEnginePractice(bool assigned, bool image, string suffix)
            {
                var open = (Button)FindChild("StageDraftFlyPractice", true, false)!;
                byte[] before = File.ReadAllBytes(_designPath);
                var source = _vessel;
                var sourceEngine = source.Parts.Single(p => p.Definition.Id == "engine_kolibri");
                Click(open.GetGlobalRect().GetCenter());
                await Wait();
                var practice = (PracticeVirtualStageFlight)FindChild("PracticeVirtualStageFlight", true, false)!;
                var enable = practice.FindChild("PracticeIgnitionOptIn", true, false) as CheckButton;
                CheckCornerTest(enable is not null && enable.IsVisibleInTree() && !enable.ButtonPressed,
                    "falta un control opt-in de encendido real");
                var advance = (Button)practice.FindChild("PracticeVirtualStageNext", true, false)!;
                var close = (Button)practice.FindChild("PracticeVirtualStageExit", true, false)!;
                var engine = practice.Flight.Vessel.Parts.Single(p => p.Id == sourceEngine.Id);
                double fuelAtStart = practice.Flight.Vessel.Parts.Sum(p => p.Fuel);
                Click(enable!.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(enable.ButtonPressed && !engine.EngineOn, "activar la opción encendió el motor sin avanzar");
                Click(advance.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(enable.Disabled && engine.EngineOn == !assigned,
                    "el estado real del motor en paso 1 no respeta la asignación");
                Click(advance.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(engine.EngineOn && !sourceEngine.EngineOn && practice.Flight.Throttle == 0 &&
                    practice.Flight.Vessel.Parts.Sum(p => p.Fuel) == fuelAtStart &&
                    practice.Flight.Vessel.ActiveStageIndex == 0 && practice.Flight.Debris.Count == 0 &&
                    practice.Flight.Vessel.Parts.All(p => p.Attached) && File.ReadAllBytes(_designPath).SequenceEqual(before),
                    "el motor no encendió realmente o el ensayo modificó combustible/geometría/plano");
                if (image)
                {
                    var screen = tree.Root.GetTexture().GetImage();
                    CheckCornerTest(screen is not null &&
                        screen.SavePng(Path.Combine(evidence!, $"flight-ignition-{suffix}.png")) == Error.Ok,
                        "no pudo capturar el encendido");
                }
                var simulation = practice.Flight;
                Click(advance.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(!System.Object.ReferenceEquals(simulation, practice.Flight) &&
                    !practice.Flight.Vessel.Parts.Single(p => p.Id == sourceEngine.Id).EngineOn &&
                    !enable.Disabled,
                    "reiniciar no restauró una copia con el motor apagado");
                if (assigned) Press(Key.Escape);
                else Click(close.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(FindChild("PracticeVirtualStageFlight", true, false) is null && StageDraftActive &&
                    System.Object.ReferenceEquals(_vessel, source) && !sourceEngine.EngineOn,
                    "salir cambió la nave del editor");
            }
            async System.Threading.Tasks.Task CheckFreeFlight(bool manual, bool image, string suffix)
            {
                await OpenStageTools();
                var open = FindChild("StageDraftFreeFlight", true, false) as Button;
                CheckCornerTest(open is not null && open.IsVisibleInTree() && !StageDraftActive,
                    "falta el acceso directo a vuelo libre");
                var liveFiles = new[] { _designPath, _designPath + ".bak", GameFlow.SavePath,
                    GameFlow.CareerPath, GameFlow.ChallengePath };
                var original = liveFiles.Select(Digest).ToArray();
                var source = _vessel;
                var sourceEngine = source.Parts.Single(p => p.Definition.Id == "engine_kolibri");
                double sourceFuel = source.Parts.Sum(p => p.Fuel);
                Click(open!.GetGlobalRect().GetCenter());
                await Wait();
                var flight = FindChild("PracticeVirtualStageFlight", true, false) as PracticeVirtualStageFlight;
                CheckCornerTest(flight is not null && flight.Flight.Throttle == 0 &&
                    !System.Object.ReferenceEquals(flight.Flight.Vessel, source), "el vuelo no aisló la nave y el acelerador");
                var engine = flight!.Flight.Vessel.Parts.Single(p => p.Id == sourceEngine.Id);
                var actions = (Button)flight.FindChild("PracticeVirtualStageNext", true, false)!;
                var throttle = flight.FindChild("FreeFlightThrottle", true, false) as HSlider;
                var close = (Button)flight.FindChild("PracticeVirtualStageExit", true, false)!;
                CheckCornerTest(throttle is not null && !engine.EngineOn, "no hay acelerador real o el motor encendió de oficio");
                Click(actions.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(engine.EngineOn == !manual && flight.Flight.Throttle == 0,
                    "el primer comando no respeta el orden cargado");
                Click(actions.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(engine.EngineOn && flight.Flight.Vessel.ActiveStageIndex == 0 &&
                    flight.Flight.Debris.Count == 0 && flight.Flight.Vessel.Parts.All(p => p.Attached),
                    "el comando no ejecutó la acción o alteró la separación");
                double beforeFuel = flight.Flight.Vessel.Parts.Sum(p => p.Fuel);
                var bar = throttle!.GetGlobalRect();
                Click(bar.Position + bar.Size * new Vector2(0.65f, 0.5f));
                await Wait();
                CheckCornerTest(flight.Flight.Throttle > 0 && flight.Flight.Vessel.Parts.Sum(p => p.Fuel) < beforeFuel &&
                    source.Parts.Sum(p => p.Fuel) == sourceFuel && !sourceEngine.EngineOn,
                    "el acelerador no hizo uso real de la simulación o tocó la nave fuente");
                if (image)
                {
                    var screen = tree.Root.GetTexture().GetImage();
                    CheckCornerTest(screen is not null &&
                        screen.SavePng(Path.Combine(evidence!, $"flight-free-{suffix}.png")) == Error.Ok,
                        "no pudo capturar el vuelo libre");
                }
                Press(Key.F5);
                await Wait();
                if (manual) Press(Key.Escape);
                else Click(close.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(!StageDraftActive && FindChild("PracticeVirtualStageFlight", true, false) is null &&
                    System.Object.ReferenceEquals(_vessel, source) && original.SequenceEqual(liveFiles.Select(Digest)),
                    "el vuelo libre alteró el editor, el plano, la partida o la carrera");
                static string Digest(string path) => File.Exists(path)
                    ? System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))) : "-";
            }
            JsonObject Read() => JsonNode.Parse(File.ReadAllText(_designPath))!.AsObject();
            static System.Collections.Generic.Dictionary<string,int> StableIds(JsonObject doc) =>
                doc["Parts"]!.AsArray().ToDictionary(p => p!["DefinitionId"]!.GetValue<string>(), p => p!["BlueprintPartId"]!.GetValue<int>());
            async System.Threading.Tasks.Task OpenStageTools()
            {
                if (_stageShelfOpen) return;
                Click(_buildStages.GetGlobalRect().GetCenter());
                await Wait();
                CheckCornerTest(_stageShelfOpen && _stageDraftPanel.IsVisibleInTree(), "no se abrió la propuesta desde Etapas");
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
            GD.Print($"EDITORPERSISTTST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }

    private static void InvalidCopies(JsonObject good, string live)
    {
        for (int defect = 0; defect < 5; defect++)
        {
            var json = good.DeepClone().AsObject();
            var parts = json["Parts"]!.AsArray();
            var assignments = json["StageDraft"]!.AsArray();
            switch (defect)
            {
                case 0: parts[1]!["BlueprintPartId"] = parts[0]!["BlueprintPartId"]!.DeepClone(); break;
                case 1: assignments.Add(assignments[0]!.DeepClone()); break;
                case 2: assignments[0]!["PartId"] = int.MaxValue; break;
                case 3: assignments[0]!["TargetStage"] = int.MaxValue; break;
                case 4: assignments[0]!.AsObject().Remove("TargetStage"); break;
            }
            string broken = live + $".invalid-{defect}";
            File.WriteAllText(broken, json.ToJsonString());
            byte[] fingerprint = File.ReadAllBytes(broken);
            bool rejected = false;
            try { _ = VesselDesignStore.LoadFile(broken); }
            catch (DesignException) { rejected = true; }
            CheckCornerTest(rejected && File.ReadAllBytes(broken).SequenceEqual(fingerprint),
                $"se aceptó o reescribió un plano v3 inválido: {defect}");
        }
    }
}
