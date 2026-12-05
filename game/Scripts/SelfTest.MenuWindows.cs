using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartMenuWindowAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            string mode = System.Environment.GetEnvironmentVariable("ORS_QA_WINDOW_MODE") ?? "960es";
            string folder = System.Environment.GetEnvironmentVariable("ORS_QA_WINDOW_OUT")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            var size = mode switch
            {
                "720es" => new Vector2I(1280, 720),
                "960es" => new Vector2I(960, 540),
                "1080en" => new Vector2I(1920, 1080),
                _ => throw new InvalidOperationException("Encuadre propio desconocido."),
            };
            Localization.SetLanguage(mode.EndsWith("en", StringComparison.Ordinal) ? Language.English : Language.Spanish);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var view = new Vector2(size.X, size.Y);
            bool baseline = System.Environment.GetEnvironmentVariable("ORS_QA_WINDOW_BASELINE") == "1";
            Node parent = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);

            var difficulty = new DifficultySelector { Layer = 100 };
            parent.AddChild(difficulty);
            var difficultyColumn = difficulty.GetChildren().OfType<VBoxContainer>().Single();
            if (!baseline && !ColumnFits(OccupiedRect(difficultyColumn), view))
                throw new InvalidOperationException($"Dificultad se sale de la ventana antes de la primera composición: {OccupiedRect(difficultyColumn)}");
            await Capture("dificultad", difficultyColumn, baseline ? 6 : 7, baseline);
            if (baseline)
            {
                GD.Print($"VENTANASBASE OK {mode} visibleRecorte=True");
                tree.Quit();
                return;
            }

            var detailButton = difficulty.FindChild("DifficultyDetails", true, false) as Button
                ?? throw new InvalidOperationException("No hay detalles opcionales.");
            var detail = difficulty.FindChild("DifficultyDetailsText", true, false) as Label
                ?? throw new InvalidOperationException("Falta el texto de detalles.");
            if (detail.Visible) throw new InvalidOperationException("Los multiplicadores aparecen sin pedirlos.");
            detailButton.ButtonPressed = true;
            if (!detail.Visible || string.IsNullOrEmpty(detail.Text))
                throw new InvalidOperationException("Detalles no revela el nivel seleccionado.");
            await Capture("dificultad-detalles", difficultyColumn, 7);
            detailButton.ButtonPressed = false;
            if (detail.Visible) throw new InvalidOperationException("No oculta detalles.");
            var statusCount = difficultyColumn.FindChildren("*", "Label", true, false).Cast<Label>()
                .Count(l => l.Text == Localization.Get("difficulty.status"));
            if (statusCount != 1) throw new InvalidOperationException("El aviso de construcción se repite.");
            var back = difficultyColumn.FindChildren("*", "Button", true, false).Cast<Button>()
                .Single(x => x.Text == Localization.Get("settings.back"));
            back.EmitSignal(BaseButton.SignalName.Pressed);
            if (difficulty.Visible) throw new InvalidOperationException("Volver no cierra Dificultad.");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var escape = new DifficultySelector { Layer = 100 };
            parent.AddChild(escape);
            escape._UnhandledInput(new InputEventKey { Pressed = true, Keycode = Key.Escape });
            if (escape.Visible) throw new InvalidOperationException("Esc no cierra Dificultad.");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var pause = new PauseMenu { Layer = 100 };
            parent.AddChild(pause);
            pause.Open();
            await Capture("pausa", pause.PanelColumn, 6);
            pause.Close();
            parent.RemoveChild(pause);
            pause.QueueFree();

            var sandbox = new SandboxPanel { Layer = 100 };
            parent.AddChild(sandbox);
            sandbox.Open(new SandboxOptions(InfiniteFuel: true));
            await Capture("sandbox", sandbox.PanelColumn, 7);
            sandbox.Close();
            parent.RemoveChild(sandbox);
            sandbox.QueueFree();

            GD.Print($"VENTANASMENU OK {mode} raster={size.X}x{size.Y} dificultad=True pausa=True sandbox=True");
            tree.Quit();
            async Task Capture(string name, Control column, int controls, bool expectCropped = false)
            {
                for (int i = 0; i < 4; i++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                Rect2 area = OccupiedRect(column);
                bool fits = ColumnFits(area, view);
                if (fits == expectCropped)
                    throw new InvalidOperationException($"El encuadre esperado no coincide ({name}): {area}");
                var buttons = column.FindChildren("*", "BaseButton", true, false).Cast<Control>().Where(b => b.IsVisibleInTree()).ToArray();
                var rects = buttons.Select(b => b.GetGlobalRect()).ToArray();
                if (rects.Length != controls || rects.Any(r => !area.Grow(1).Encloses(r))
                    || rects.SelectMany((r, i) => rects.Skip(i + 1).Select(a => a.Intersects(r))).Any(x => x))
                    throw new InvalidOperationException($"Controles de {name} invisibles, recortados o superpuestos: {rects.Length}");
                if (DisplayServer.GetName() != "headless")
                {
                    await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    using Image image = tree.Root.GetTexture().GetImage();
                    if (image.GetSize() != size || image.SavePng(Path.Combine(folder, mode + "-" + name + ".png")) != Error.Ok)
                        throw new InvalidOperationException($"No se pudo guardar el PNG nativo de {name}.");
                }
                GD.Print($"VENTANA {name} medida={area.Size.X:0}x{area.Size.Y:0} margen={SmallestMargin(area, view)} controles={rects.Length}");
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            tree.Quit(1);
        }
    }
}
