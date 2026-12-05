using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartFlightArchiveAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        string profile = Path.Combine(Path.GetTempPath(), "ors-archive-qa-" + Guid.NewGuid().ToString("N"));
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Se exige una ventana real.");
            string output = System.Environment.GetEnvironmentVariable("ORS_ARCHIVE_QA_OUT")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool english = System.Environment.GetEnvironmentVariable("ORS_ARCHIVE_QA_EN") == "1";
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            Directory.CreateDirectory(profile);
            GameFlow.UseUserDataDir(profile);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Node parent = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
            var world = DefaultSolarSystem.Create();
            var earth = world.Require("Earth");
            var vessel = new Vessel("Archivo QA");
            vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            var sim = new FlightSimulator(world, vessel, earth,
                new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
            sim.SetOrbit(100_000);
            SaveSlotService.Save(sim, null, GameFlow.SavePath);
            byte[] quick = File.ReadAllBytes(GameFlow.SavePath);
            Guid? loaded = null;
            var panel = FlightArchivePanel.ShowFor(parent, id =>
            {
                var prepared = Main.PrepareArchive(id);
                Need(prepared.Loaded.Vessels[0].Vessel.Name == "Archivo QA", "El selector no cargó el vuelo elegido.");
                loaded = id;
            }, settings => DefaultSolarSystem.Create(settings),
                name => FlightArchiveStore.SaveManual(GameFlow.ArchiveDirectory, name, sim, null));
            T Find<T>(string name) where T : Node => panel.FindChild(name, true, false) as T
                ?? throw new InvalidOperationException("Falta control: " + name);
            var list = Find<ItemList>("FlightArchiveList");
            var name = Find<LineEdit>("FlightArchiveName");
            var save = Find<Button>("FlightArchiveSave");
            var open = Find<Button>("FlightArchiveOpen");
            var export = Find<Button>("FlightArchiveExport");
            var import = Find<Button>("FlightArchiveImport");
            Need(list.ItemCount == 0 && open.Disabled && export.Disabled && save.Disabled, "Estado vacío incorrecto.");
            await Capture("vacio");
            name.Text = "Práctica lunar";
            name.EmitSignal(LineEdit.SignalName.TextChanged, name.Text);
            Need(!save.Disabled, "Guardar no se habilita con nombre válido.");
            save.EmitSignal(BaseButton.SignalName.Pressed);
            Need(list.ItemCount == 1 && !open.Disabled && !export.Disabled, "No apareció la copia.");
            var id = FlightArchiveStore.List(GameFlow.ArchiveDirectory).Entries.Single().Id;
            await Capture("guardado");
            string external = Path.Combine(profile, "exportado.json");
            export.EmitSignal(BaseButton.SignalName.Pressed);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var picker = panel.GetChildren().OfType<FileDialog>().Single();
            picker.EmitSignal(FileDialog.SignalName.FileSelected, external);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Need(File.Exists(external), "El diálogo no exportó.");
            import.EmitSignal(BaseButton.SignalName.Pressed);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            picker = panel.GetChildren().OfType<FileDialog>().Single();
            picker.EmitSignal(FileDialog.SignalName.FileSelected, external);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Need(list.ItemCount == 2, "El diálogo no importó otra ranura.");
            open.EmitSignal(BaseButton.SignalName.Pressed);
            Need(loaded is null && export.Disabled, "Se cargó sin confirmación.");
            await Capture("confirmacion");
            open.EmitSignal(BaseButton.SignalName.Pressed);
            Need(loaded.HasValue && loaded != id, "No se abrió la copia importada.");
            Need(quick.SequenceEqual(File.ReadAllBytes(GameFlow.SavePath)), "Se modificó el guardado rápido.");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            GD.Print($"RANURASVENTANA OK idioma={(english ? "en" : "es")} resolucion={tree.Root.Size.X}x{tree.Root.Size.Y} guardado=True exportacion=True importacion=True confirmacion=True");
            tree.Quit();
            async Task Capture(string step)
            {
                for (int i = 0; i < 4; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                Rect2 bounds = new(Vector2.Zero, panel.Size);
                var controls = panel.FindChildren("*", "Control", true, false).OfType<Control>()
                    .Where(control => control.IsVisibleInTree() && control is BaseButton or LineEdit or ItemList).ToArray();
                Need(controls.Length >= 7 && controls.All(control => bounds.Grow(1).Encloses(control.GetGlobalRect())),
                    "Controles recortados: " + step);
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image image = tree.Root.GetTexture().GetImage();
                Need(!image.IsEmpty() && image.SavePng(Path.Combine(output, step + ".png")) == Error.Ok,
                    "No se pudo capturar la ventana.");
            }
        }
        catch (Exception error) { GD.PushError(error.ToString()); tree.Quit(1); }
        finally { GameFlow.ResetUserDataDir(); if (Directory.Exists(profile)) Directory.Delete(profile, true); }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
