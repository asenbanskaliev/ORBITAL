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
    internal async void RunReflectionVisualTest()
    {
        SceneTree tree = GetTree();
        try
        {
            string? profile = System.Environment.GetEnvironmentVariable("ORS_REFLECTION_PROFILE");
            string? output = System.Environment.GetEnvironmentVariable("ORS_REFLECTION_EVIDENCE");
            bool es = System.Environment.GetEnvironmentVariable("ORS_REFLECTION_HEIGHT") == "720";
            var size = es ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            CheckCornerTest(profile is not null && output is not null &&
                profile == System.Environment.GetEnvironmentVariable("APPDATA") &&
                profile == System.Environment.GetEnvironmentVariable("LOCALAPPDATA") &&
                Path.GetFileName(profile).StartsWith("ors-ci-editor-reflection-", StringComparison.Ordinal) &&
                Directory.Exists(profile) && !File.Exists(Path.Combine(profile, "diseno.json")) &&
                !File.Exists(Path.Combine(profile, "carrera.json")) && !File.Exists(Path.Combine(profile, "partida.json")),
                "Perfil de marcas no aislado.");
            string? hangarMode = System.Environment.GetEnvironmentVariable("ORS_HANGAR_VARIANT");
            CheckCornerTest(hangarMode is null or "original" or "hangar", "Modo de auditoría de hangar desconocido.");
            _suppressHangarBackdropForTest = hangarMode == "original";
            GameFlow.UseUserDataDir(profile!);
            _careerPath = GameFlow.CareerPath;
            _designPath = GameFlow.DesignPath;
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 100_000);
            CheckCornerTest(UpgradeRules.Buy(_career, UpgradeTree.UpgradeForPart("strut_1x4")!), "No se habilitó el refuerzo.");
            _shop.Initialize(_career);
            _career.SaveFile(_careerPath);
            byte[] career = File.ReadAllBytes(_careerPath);
            var fixture = new Vessel("Insignia Atlas");
            fixture.AddPart(PartCatalog.Require("capsule_small"), -2, 1);
            fixture.AddPart(PartCatalog.Require("strut_1x4"), 0, 1);
            VesselDesignStore.Save(fixture, _designPath);
            byte[] oldBlueprint = File.ReadAllBytes(_designPath);
            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
            GameFlow.ApplyLanguage(GameFlow.Settings);
            Press(Key.F9);
            await Wait();
            CheckCornerTest(GetViewportRect().Size == new Vector2(size.X, size.Y), "Tamaño de ventana inesperado.");
            Vector2 strutPointer = ToScreen(.5, 1.5);
            Click(_mountedSelectButton.GetGlobalRect().GetCenter());
            Click(ToScreen(-1.5, 1.5));
            await Wait();
            CheckCornerTest(!_reflectHorizontal.Visible && !_reflectVertical.Visible, "El control apareció para la cápsula excluida.");
            Click(strutPointer);
            await Wait();
            CheckCornerTest(_reflectHorizontal.Visible && _reflectVertical.Visible &&
                _reflectHorizontal.Text == (es ? "Reflejar horiz." : "Flip horizontal") &&
                _reflectVertical.Text == (es ? "Reflejar vert." : "Flip vertical") &&
                GetViewportRect().Encloses(_reflectVertical.GetGlobalRect()) &&
                !_reflectHorizontal.GetGlobalRect().Intersects(_reflectVertical.GetGlobalRect()) &&
                !_reflectHorizontal.GetGlobalRect().Intersects(_mountedRotateButton.GetGlobalRect()) &&
                !_reflectHorizontal.GetGlobalRect().Intersects(_mountedReadout.GetGlobalRect()) &&
                !_reflectVertical.GetGlobalRect().Intersects(_workshopOpen.GetGlobalRect()), "Controles reflejo no claros o solapados.");
            VerifyEditor(VisualReflection.None, 0, "original", true);
            if (hangarMode is not null)
                await AuditAppliedHangar(tree, size, output!, hangarMode == "hangar");
            GridRect bounds = GridRect.Of(Strut(_vessel));
            double inertia = _vessel.Inertia;
            Click(_reflectHorizontal.GetGlobalRect().GetCenter());
            await Wait();
            VerifyEditor(VisualReflection.Horizontal, 0, "horizontal", true);
            CheckCornerTest(_reflectHorizontal.ButtonPressed && !_reflectVertical.ButtonPressed, "Estado horizontal incorrecto.");

            Click(_reflectHorizontal.GetGlobalRect().GetCenter());
            await Wait();
            VerifyEditor(VisualReflection.None, 0, "restored", false);
            Click(_reflectVertical.GetGlobalRect().GetCenter());
            await Wait();
            VerifyEditor(VisualReflection.Vertical, 0, "vertical", true);

            Click(_reflectHorizontal.GetGlobalRect().GetCenter());
            await Wait();
            VerifyEditor(VisualReflection.Horizontal | VisualReflection.Vertical, 0, "both", true);
            Click(_constructionUndoButton.GetGlobalRect().GetCenter());
            await Wait();
            Click(strutPointer);
            await Wait();
            VerifyEditor(VisualReflection.Vertical, 0, "undo", false);
            Press(Key.X);
            Press(Key.R);
            await Wait();
            CheckCornerTest(_rotation == 1 && !_symmetry && GridRect.Of(Strut(_vessel)) == bounds && _vessel.Inertia == inertia &&
                _vessel.Parts.Count == 2 && oldBlueprint.SequenceEqual(File.ReadAllBytes(_designPath)), "Rotación de paleta, simetría o guardado alterados.");
            VerifyEditor(VisualReflection.Vertical, 0, "separate", false);

            Click(_mountedRotateButton.GetGlobalRect().GetCenter());
            await Wait();
            VerifyEditor(VisualReflection.Vertical, 1, "local-before-rotation", true);
            Press(Key.F5);
            Press(Key.Delete);
            Press(Key.F9);
            await Wait();
            Click(strutPointer);
            await Wait();
            VerifyEditor(VisualReflection.Vertical, 1, "reopened", true);
            CheckCornerTest(JsonNode.Parse(File.ReadAllText(_designPath))!["Version"]!.GetValue<int>() == 4, "La marca no optó al plano v4.");

            bool clearDeckQa = System.Environment.GetEnvironmentVariable("ORS_EDITOR_CLEAR_DECK_QA") == "1";
            if (clearDeckQa)
                Click(_buildLaunch.GetGlobalRect().GetCenter());
            else
                Press(Key.Enter);
            await Wait();
            CheckCornerTest(tree.CurrentScene is Main, "No abrió el vuelo normal.");
            if (clearDeckQa) GD.Print("ATLASDECK LAUNCH OK mouse=1");
            var renderer = tree.CurrentScene!.GetChildren().OfType<WorldRenderer>().Single();
            await Wait();
            var initialSim = renderer.Sim;
            VerifyFlight(renderer, "flight");
            Press(Key.F5);
            await Wait();
            CheckCornerTest(File.Exists(GameFlow.SavePath), "F5 no guardó el vuelo.");
            byte[] saved = File.ReadAllBytes(GameFlow.SavePath);
            var flightDocument = JsonNode.Parse(saved)!;
            var savedParts = flightDocument["Vessel"]?["Parts"]?.AsArray();
            CheckCornerTest(flightDocument["Version"]?.GetValue<int>() == 7 && savedParts is not null &&
                savedParts.Any(p => p?["DefinitionId"]?.GetValue<string>() == "strut_1x4" &&
                    p["VisualReflection"]?.GetValue<int>() == 2 && p["Rotation"]?.GetValue<int>() == 1),
                "La partida individual guardada por F5 no tiene la marca v7 esperada.");
            Press(Key.F9);
            await Wait();
            CheckCornerTest(!ReferenceEquals(initialSim, renderer.Sim) &&
                saved.SequenceEqual(File.ReadAllBytes(GameFlow.SavePath)) && career.SequenceEqual(File.ReadAllBytes(_careerPath)),
                "F9 no reconstruyó el vuelo o cambió el archivo/la carrera.");
            VerifyFlight(renderer, "flight-reloaded");
            GD.Print($"REFLECTION OK {size.X}x{size.Y} {(es ? "es" : "en")} mouse_h=1 mouse_v=1 distinct_from_rotation=1 symmetry=1 undo=1 blueprint_v4=1 flight=1 flight_reload_v7=1");
            tree.Quit();

            static PartInstance Strut(Vessel model) => model.Parts.Single(p => p.Definition.Id == "strut_1x4");

            void VerifyEditor(VisualReflection axes, int rotation, string state, bool capture)
            {
                var part = Strut(_vessel);
                CheckCornerTest(part.Reflection == axes && part.Rotation == rotation, $"Estado editor erróneo: {state}.");
                var b = GridRect.Of(part);
                Vector2[] rect = [ToScreen(b.MinX, b.MinY), ToScreen(b.MaxX, b.MinY), ToScreen(b.MaxX, b.MaxY), ToScreen(b.MinX, b.MaxY)];
                VerifyPixels(rect, axes, rotation, state, capture);
            }

            void VerifyFlight(WorldRenderer renderer, string state)
            {
                var part = Strut(renderer.Sim.Vessel);
                CheckCornerTest(part.Reflection == VisualReflection.Vertical && part.Rotation == 1, $"Estado de vuelo erróneo: {state}.");
                var rect = renderer.PartMarks.Single(m => m.PartId == part.Id).Corners;
                VerifyPixels(rect, part.Reflection, part.Rotation, state, true);
            }

            void VerifyPixels(Vector2[] rect, VisualReflection axes, int rotation, string state, bool capture)
            {
                var image = tree.Root.GetTexture().GetImage();
                CheckCornerTest(image.GetSize() == size, "Captura inválida.");
                // Independent raster expectations: exact motif landmark positions, not an invocation of PartEmblem.
                (float X, float Y, Color Color)[] points =
                    [(0.23f, .27f, new Color(.17f, .91f, .98f)), (.62f, .35f, new Color(1f, .72f, .17f)),
                     (.36f, .68f, new Color(.99f, .96f, .87f))];
                foreach (var (sourceX, sourceY, color) in points)
                {
                    float x = ((axes & VisualReflection.Horizontal) != 0) ? 1f - sourceX : sourceX;
                    float y = ((axes & VisualReflection.Vertical) != 0) ? 1f - sourceY : sourceY;
                    float u = rotation == 1 ? 1f - y : x;
                    float v = rotation == 1 ? x : y;
                    var screen = rect[0].Lerp(rect[1], u) + (rect[3] - rect[0]) * v;
                    int px = (int)System.Math.Round(screen.X), py = (int)System.Math.Round(screen.Y);
                    bool seen = false;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int qx = px + dx, qy = py + dy;
                        if (qx < 0 || qy < 0 || qx >= size.X || qy >= size.Y) continue;
                        Color sample = image.GetPixel(qx, qy);
                        if (System.Math.Abs(sample.R - color.R) < .12 && System.Math.Abs(sample.G - color.G) < .12 &&
                            System.Math.Abs(sample.B - color.B) < .12)
                            seen = true;
                    }
                    CheckCornerTest(seen, $"Marca de color no coincide en {state} ({px},{py}), ejes={axes}, giro={rotation}.");
                }
                if (capture)
                    CheckCornerTest(image.SavePng(Path.Combine(output!, $"{size.Y}-{state}.png")) == Error.Ok, "Captura no guardada.");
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
            GD.Print($"REFLECTION FAIL {error}");
            tree.Quit(1);
        }
    }
}
