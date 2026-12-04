using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    internal async void RunMountedRotationTest()
    {
        SceneTree tree = GetTree();
        try
        {
            var profile = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_PROFILE");
            var output = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_EVIDENCE");
            bool es = System.Environment.GetEnvironmentVariable("ORS_MOUNTED_ROTATION_HEIGHT") == "720";
            var size = es ? new Vector2I(1280, 720) : new Vector2I(1920, 1080);
            CheckCornerTest(profile is not null && output is not null &&
                profile == System.Environment.GetEnvironmentVariable("APPDATA") &&
                profile == System.Environment.GetEnvironmentVariable("LOCALAPPDATA") &&
                Path.GetFileName(profile).StartsWith("ors-ci-editor-rotation-", StringComparison.Ordinal) &&
                Directory.Exists(profile) && !File.Exists(Path.Combine(profile, "diseno.json")) && !File.Exists(Path.Combine(profile, "carrera.json")) && !File.Exists(Path.Combine(profile, "partida.json")),
                "El perfil de la prueba no está aislado o vacío.");
            GameFlow.UseUserDataDir(profile!);
            _designPath = GameFlow.DesignPath;
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 100_000.0);
            CheckCornerTest(UpgradeRules.Buy(_career, UpgradeTree.UpgradeForPart("strut_1x4")!),
                "No se pudo habilitar la pieza de prueba mediante el árbol.");
            _shop.Initialize(_career);
            _career.SaveFile(GameFlow.CareerPath);
            var careerBefore = File.ReadAllBytes(GameFlow.CareerPath);
            var fixture = new Vessel("Plan verificación visual");
            fixture.AddPart(PartCatalog.Require("capsule_small"), -2, 1);
            int id = fixture.AddPart(PartCatalog.Require("strut_1x4"), 0, 1).Id;
            fixture.AddPart(PartCatalog.Require("tank_1x2"), 2, 1);
            VesselDesignStore.Save(fixture, _designPath);
            var original = File.ReadAllBytes(_designPath);

            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            GameFlow.Settings.UiLanguage = es ? Language.Spanish : Language.English;
            GameFlow.ApplyLanguage(GameFlow.Settings);
            Press(Key.F9);
            await Wait();
            var viewport = GetViewportRect();
            CheckCornerTest(viewport.Size == new Vector2(size.X, size.Y), $"Lienza incorrecta: {viewport.Size}");
            var select = _mountedSelectButton;
            var rotate = _mountedRotateButton;
            var undo = _constructionUndoButton;
            var screen = ToScreen(0.5, 1.5);

            Click(select.GetGlobalRect().GetCenter());
            Click(screen);
            await Wait();
            CheckCornerTest(_mounted?.Id == id && _vessel.Parts.Count == 3 && !rotate.Disabled &&
                rotate.Text == (es ? "Girar pieza colocada" : "Rotate mounted part") &&
                viewport.Encloses(rotate.GetGlobalRect()) && viewport.Encloses(_mountedReadout.GetGlobalRect()) &&
                !_catalogScroll.GetGlobalRect().Intersects(select.GetGlobalRect()) &&
                !rotate.GetGlobalRect().Intersects(_mountedReadout.GetGlobalRect()) &&
                !rotate.GetGlobalRect().Intersects(_workshopOpen.GetGlobalRect()) &&
                !_mountedReadout.GetGlobalRect().Intersects(_workshopOpen.GetGlobalRect()), "El selector no está listo o tapa un control.");
            Press(Key.R);
            CheckCornerTest(_rotation == 1 && _mounted!.Rotation == 0, "R no quedó separado del giro montado.");
            Click(rotate.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_mounted!.Rotation == 0 && undo.Disabled &&
                _notice == Localization.Get("editor.mounted.overlap") &&
                File.ReadAllBytes(_designPath).SequenceEqual(original),
                $"Solape: giro={_mounted!.Rotation} deshacerDeshabilitado={undo.Disabled} aviso={_notice} planoIgual={File.ReadAllBytes(_designPath).SequenceEqual(original)} tallerAbierto={_workshopModal.Visible}");
            await Capture("blocked");

            Click(ToScreen(-1.5, 1.5));
            await Wait();
            CheckCornerTest(rotate.Disabled &&
                _mountedReadout.Text == Localization.Get("editor.mounted.unsupported"), "El giro se ofrece para un módulo fuera del corte.");
            Click(select.GetGlobalRect().GetCenter());
            MouseRight(ToScreen(2.5, 1.5)); // Remove the obstructing piece via existing editing gesture.
            await Wait();
            Click(select.GetGlobalRect().GetCenter());
            Click(screen);
            CheckCornerTest(_symmetry && _vessel.Parts.Count == 2, "Cambió la colocación simétrica o no salió el obstáculo.");
            Click(rotate.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_mounted!.Rotation == 1 && _vessel.Parts.Count == 2 &&
                _mountedReadout.Text.EndsWith("90°", StringComparison.Ordinal) &&
                File.ReadAllBytes(_designPath).SequenceEqual(original), "El giro no es solo local o no conserva la orientación.");
            await Capture("rotated");
            Click(undo.GetGlobalRect().GetCenter());
            await Wait();
            CheckCornerTest(_vessel.Parts.Single(p => p.Id == id).Rotation == 0 && undo.Disabled && _vessel.Parts.Count == 2,
                "Deshacer no recuperó el giro sin restaurar el obstáculo.");
            Click(screen);
            Click(rotate.GetGlobalRect().GetCenter());
            Press(Key.F5);
            Press(Key.Delete);
            Press(Key.F9);
            await Wait();
            var reopened = _vessel.Parts.Single(p => p.Definition.Id == "strut_1x4");
            CheckCornerTest(reopened.Rotation == 1 && GridRect.Of(reopened) == new GridRect(0, 1, 4, 2) &&
                _vessel.Validate().IsValid && File.ReadAllBytes(_designPath).Length != 0, "F9 no recuperó el ancho/alto esperado.");
            Click(ToScreen(2.5, 1.5));
            await Wait();
            CheckCornerTest(_mounted == reopened && _mountedReadout.Text.EndsWith("90°", StringComparison.Ordinal),
                "El editor no puede reseleccionar la pieza reabierta por el nuevo contorno.");
            await Capture("reopened");

            Press(Key.Enter);
            await Wait();
            CheckCornerTest(tree.CurrentScene is Main, "Enter no abrió el vuelo normal.");
            var renderer = tree.CurrentScene.GetChildren().OfType<WorldRenderer>().Single();
            // A new camera zoom isn't needed: use the exact normal frame's drawn quad.
            await Wait();
            var flown = renderer.Sim.Vessel.Parts.Single(p => p.Definition.Id == "strut_1x4");
            var corners = renderer.PartMarks.Single(m => m.PartId == flown.Id).Corners;
            float ratio = corners[0].DistanceTo(corners[1]) / corners[0].DistanceTo(corners[3]);
            CheckCornerTest(flown.Rotation == 1 && System.Math.Abs(ratio - 4f) < 0.03f &&
                File.ReadAllBytes(GameFlow.CareerPath).SequenceEqual(careerBefore) && !File.Exists(GameFlow.SavePath),
                $"El render de vuelo no conserva la huella o cambió la carrera: {ratio}");
            await Capture("flight");
            GD.Print($"MOUNTEDROTATION OK {size.X}x{size.Y} {(es ? "es" : "en")} mouse=1 overlap=1 undo=1 reopen=1 flight_width_ratio={ratio:F2} career_unchanged=1");
            tree.Quit();

            async System.Threading.Tasks.Task Capture(string name)
            {
                Image image = tree.Root.GetTexture().GetImage();
                CheckCornerTest(image.GetSize() == size &&
                    image.SavePng(Path.Combine(output!, $"{size.Y}-{name}.png")) == Error.Ok, "No se pudo guardar captura.");
            }
            static void Press(Key key)
            {
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
                Input.FlushBufferedEvents();
            }
            async System.Threading.Tasks.Task Wait()
            {
                for (int frame = 0; frame < 8; frame++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            void MouseRight(Vector2 canvas)
            {
                MoveMouse(canvas);
                Vector2 pos = GetViewport().GetFinalTransform() * canvas;
                foreach (bool down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Right, Pressed = down,
                    });
                Input.FlushBufferedEvents();
            }
        }
        catch (Exception error)
        {
            GD.Print($"MOUNTEDROTATION FAIL {error}");
            tree.Quit(1);
        }
    }
}
