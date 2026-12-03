using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Editor
{
    private const string FuelPreviewTestFlag = "--editor-fuel-preview-test";

    private async void RunFuelPreviewTest()
    {
        try
        {
            string? evidence = System.Environment.GetEnvironmentVariable("ORS_EDITOR_FUEL_EVIDENCE");
            string? scratch = System.Environment.GetEnvironmentVariable("ORS_EDITOR_FUEL_PROFILE");
            CheckCornerTest(!string.IsNullOrEmpty(scratch) && scratch == System.Environment.GetEnvironmentVariable("APPDATA")
                && System.IO.Path.GetFileName(scratch).StartsWith("ors-ci-editor-fuel-", System.StringComparison.Ordinal)
                && System.IO.Directory.Exists(scratch), "perfil de combustible no aislado");
            bool capture = !string.IsNullOrEmpty(evidence);
            _designPath = System.IO.Path.Combine(scratch!, "fixture-design.json");
            var tree = GetTree();
            const string liquid = "engine_kolibri";
            const string solid = "booster_solid_1x2";
            // Fixture-only allowance; palette clicks remain real and do not spend funds.
            _career.UnlockedParts.Add(solid);
            // Empty is a real flight save, not a feature of a blueprint.
            Vessel spent = Stock(true, false);
            spent.Parts.Single(p => p.Definition.Id == "tank_1x2").Fuel = 0;
            Vessel blueprint = VesselDesignStore.Restore(VesselDesignStore.Capture(spent));
            CheckCornerTest(blueprint.HasReachableFuel, "el plano dejó de representar el tanque lleno");
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var sim = new FlightSimulator(system, spent, earth,
                new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 7_000)));
            var restored = SaveGameService.Load(SaveGameService.ToJson(SaveGameService.Capture(sim)), system).Vessel;
            CheckCornerTest(!restored.HasReachableFuel && restored.Parts.Single(p => p.Definition.Id == "tank_1x2").Fuel == 0,
                "la partida de vuelo no conservó la fuente vacía");
            GD.Print("EDITORFUELTST SERIALIZATION OK blueprint=full flight=empty");

            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                tree.Root.ContentScaleSize = size;
                if (capture) tree.Root.Size = size;
                await Wait();
                CheckCornerTest(GetViewportRect().Size == new Vector2(size.X, size.Y), $"viewport inesperado: {GetViewportRect().Size}");
                foreach (var language in new[] { Language.Spanish, Language.English })
                {
                    bool es = language == Language.Spanish;
                    Localization.SetLanguage(language);
                    foreach (var (fixture, wet, isolated, chosen, expected) in new[]
                    {
                        ("no-source", false, false, liquid, es ? "sin fuente líquida compatible" : "no compatible liquid source"),
                        ("restored", true, false, liquid, es ? "entre etapas unidas" : "across attached stages"),
                        ("isolated", true, true, liquid, es ? "no se puede evaluar" : "cannot assess"),
                        ("solid", false, false, solid, es ? "usa su carga propia" : "uses its own propellant"),
                        ("other", false, false, "tank_1x2", "")
                    })
                    {
                        Vessel design = Stock(wet, isolated);
                        if (!isolated)
                        {
                            VesselDesignStore.Save(design, _designPath);
                            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F9, Pressed = true });
                            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F9, Pressed = false });
                        }
                        else
                        {
                            _vessel = design;
                            UpdateStatus();
                            QueueRedraw();
                        }
                        await Wait();
                        var button = _paletteButtons.Single(b => b.Text == PartCatalog.Require(chosen).DisplayName);
                        _paletteScroll.EnsureControlVisible(button);
                        await Wait();
                        Click(button.GetGlobalRect().GetCenter());
                        await Wait();

                        CheckCornerTest(_selected.Id == chosen && _vessel.Validate().IsValid == !isolated,
                            $"selección real o estructura inesperada: {fixture} {_selected.Id}");
                        if (wet && !isolated)
                            CheckCornerTest(_vessel.HasReachableFuel &&
                                _vessel.Parts.Single(p => p.Definition.Id == "tank_1x2").StageIndex !=
                                _vessel.Parts.Single(p => p.Definition.Id == liquid).StageIndex,
                                "el separador no delimitó dos etapas abastecidas");
                        string prefix = es ? "Alimentación del motor:" : "Engine fuel:";
                        if (expected.Length > 0)
                            CheckCornerTest(_status.Text.Contains(prefix) && _status.Text.Contains(expected),
                                $"texto alimentación: {fixture} {language} falta {expected}");
                        else
                            CheckCornerTest(!_status.Text.Contains(prefix), "apareció la ficha de motor al seleccionar un tanque");

                        if (capture)
                        {
                            var image = tree.Root.GetTexture().GetImage();
                            CheckCornerTest(image is not null && image.GetSize() == size, $"imagen incompleta {size}");
                            string name = $"{size.Y}p-{fixture}-{(es ? "es" : "en")}.png";
                            CheckCornerTest(image!.SavePng(System.IO.Path.Combine(evidence!, name)) == Error.Ok, "no se pudo guardar PNG");
                        }
                        GD.Print($"EDITORFUELTST OK {size.X}x{size.Y} {fixture} {language} selection={chosen}");
                    }
                }
            }
            tree.Quit();
            async System.Threading.Tasks.Task Wait()
            {
                for (int i = 0; i < 4; i++)
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            Vessel Stock(bool wet, bool isolated)
            {
                var design = new Vessel(wet ? "Tanque y separador" : "Solo booster y motor");
                if (wet)
                {
                    design.AddPart(PartCatalog.Require("capsule_small"), 0, 5);
                    design.AddPart(PartCatalog.Require("tank_1x2"), isolated ? 4 : 0, 3);
                    design.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 2);
                    design.AddPart(PartCatalog.Require(liquid), 0, 1);
                }
                else
                {
                    design.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
                    design.AddPart(PartCatalog.Require(liquid), 0, 2);
                    design.AddPart(PartCatalog.Require(solid), 1, 1);
                }
                return design;
            }
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORFUELTST FAIL {error.Message}");
            GetTree().Quit(1);
        }
    }
}
