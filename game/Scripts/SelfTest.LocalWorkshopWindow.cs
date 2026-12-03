using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Menu
{
    private async void RunWorkshopMenuProbe()
    {
        SceneTree tree = GetTree();
        try
        {
            string? mode = System.Environment.GetEnvironmentVariable("ORS_WORKSHOP_PHASE");
            C22RequireReopen(mode is "create" or "reopen", "fase inválida");
            bool create = mode == "create";
            Editor.C22ValidateProfile(fresh: create);
            int height = System.Environment.GetEnvironmentVariable("ORS_WORKSHOP_HEIGHT") == "1080" ? 1080 : 720;
            tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
            tree.Root.Size = tree.Root.ContentScaleSize;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.build");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el editor");
            GD.Print($"WORKSHOPTEST menu={mode} pid={System.Environment.ProcessId} height={height}");
            await ((Editor)tree.CurrentScene!).RunWorkshopProbe(create, height);
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.Print($"WORKSHOPTEST FAILED {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Editor
{
    internal async Task RunWorkshopProbe(bool create, int height)
    {
        const string partId = "local_ci_panel";
        const string library = "{\"Version\":1,\"Parts\":[{\"Id\":\"local_ci_panel\",\"DisplayName\":\"Panel original\",\"Category\":\"Structural\",\"Width\":1,\"Height\":1,\"DryMass\":0.41}]}";
        string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
        string evidence = System.Environment.GetEnvironmentVariable("ORS_WORKSHOP_EVIDENCE")!;
        string stockPath = Path.Combine(profile, "plano-control.json");
        var tree = GetTree();
        _designPath = stockPath;
        if (create)
        {
            CheckCornerTest(!File.Exists(WorkshopPath) && !File.Exists(stockPath) &&
                !File.Exists(GameFlow.CareerPath) && !File.Exists(GameFlow.SavePath), "perfil no vacío");
            // Declared stock fixture only; the player's normal F9 and canvas
            // control handle the actual load and placement of the local part.
            var stock = new Vessel("Plano normal de control");
            stock.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
            stock.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
            stock.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
            VesselDesignStore.Save(stock, stockPath);
        }
        Press(Key.F9);
        await Wait();
        byte[] stockBefore = File.ReadAllBytes(stockPath);
        Vessel stockVessel = _vessel;
        CheckCornerTest(_vessel.Name == "Plano normal de control" && _vessel.Validate().IsValid &&
            PartCatalog.Default.Find(partId) is null && GetViewportRect().Size.Y == height,
            "plano stock/catálogo no aislado");
        ClickNamed("WorkshopOpen");
        await Wait();
        if (create)
        {
            _workshopInput.Text = library.Replace("\"Width\":1", "\"Path\":\"ignored-example.png\",\"Width\":1");
            ClickNamed("WorkshopImport");
            await Wait();
            if (_workshopMessage.Text.Length == 0)
                Capture("diagnostico-modal");
            CheckCornerTest(!WorkshopActive && _workshopModal.Visible && !File.Exists(WorkshopPath) &&
                _workshopMessage.Text.Contains("No se aceptó"),
                $"el rechazo no fue visible: active={WorkshopActive} modal={_workshopModal.Visible} " +
                $"message='{_workshopMessage.Text}' hover={GetViewport().GuiGetHoveredControl()?.Name}");
            var dialog = (Control)FindChild("WorkshopDialog", true, false)!;
            Rect2 viewport = GetViewportRect();
            CheckCornerTest(_workshopBackdrop.GetGlobalRect() == viewport && viewport.Encloses(dialog.GetGlobalRect()) &&
                dialog.GetGlobalRect().GetCenter().DistanceTo(viewport.GetCenter()) < 2,
                "el modal no cubre el editor o no está centrado");
            Capture("rechazo");
            _workshopInput.Text = library;
            ClickNamed("WorkshopImport");
            await Wait();
            CheckCornerTest(WorkshopActive && !_workshopModal.Visible && _selected.Id == partId,
                "la biblioteca pasiva válida no se abrió");
            if (_symmetry) Press(Key.X);
            await Wait();
            Click(ToScreen(1.5, 1.5));
            await Wait();
            CheckCornerTest(_vessel.Validate().IsValid && _vessel.Parts.Single(p => p.Definition.Id == partId).Definition.DryMass == 0.41,
                "el clic del editor no colocó la pieza propia válida");
            Press(Key.F5);
            await Wait();
            CheckCornerTest(File.Exists(WorkshopPath), "F5 no guardó el taller");
            string complete = File.ReadAllText(WorkshopPath);
            var damaged = JsonNode.Parse(complete)!.AsObject();
            damaged["Library"] = library.Replace(partId, "local_other");
            File.WriteAllText(WorkshopPath, damaged.ToJsonString());
            var active = _vessel;
            Press(Key.F9);
            await Wait();
            CheckCornerTest(ReferenceEquals(active, _vessel) && _notice.Contains("no se sustituyó") &&
                File.ReadAllText(WorkshopPath) == damaged.ToJsonString(), "un plano sin su pieza se aceptó o corrigió a escondidas");
            File.WriteAllText(WorkshopPath, complete); // restore only the disposable test fixture
        }
        else
        {
            ClickNamed("WorkshopReopen");
            await Wait();
            var own = _vessel.Parts.Single(p => p.Definition.Id == partId);
            CheckCornerTest(WorkshopActive && own.Definition.DryMass == 0.41 &&
                own.GridX == 1 && own.GridY == 1 && !_workshopModal.Visible,
                "el proceso nuevo no reconstruyó la definición, posición o masa");
            Capture("reabierto");
        }
        Press(Key.Enter);
        await Wait();
        CheckCornerTest(tree.CurrentScene == this && WorkshopActive && !File.Exists(GameFlow.SavePath),
            "Enter abrió una ruta de carrera con una pieza local");
        ClickNamed("StageDraftFreeFlight");
        await Wait();
        var flight = FindChild("PracticeVirtualStageFlight", true, false) as PracticeVirtualStageFlight;
        CheckCornerTest(flight is not null && flight.Flight.Time > 0 &&
            flight.Flight.Vessel.Parts.Single(p => p.Definition.Id == partId).Definition.DryMass == 0.41,
            "el vuelo de juego aislado no recibió la pieza");
        if (create) Capture("vuelo-local");
        Press(Key.Escape);
        await Wait();
        ClickNamed("WorkshopExit");
        await Wait();
        CheckCornerTest(!WorkshopActive && ReferenceEquals(_vessel, stockVessel) &&
            _vessel.Parts.All(p => p.Definition.Id != partId) && stockBefore.SequenceEqual(File.ReadAllBytes(stockPath)) &&
            !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath) && PartCatalog.Default.Find(partId) is null,
            "el taller filtró cambios al plano, carrera, catálogo o partida normal");
        GD.Print($"WORKSHOPTEST {(create ? "created=True invalid_rejected=True missing_rejected=True" : "reopened=True original_restored=True")} flight=True stock_unchanged=True height={height}");

        void ClickNamed(string name)
        {
            var button = FindChild(name, true, false) as Button;
            CheckCornerTest(button is not null && button.IsVisibleInTree() && !button.Disabled, "control no encontrado: " + name);
            if (name == "WorkshopImport")
                GD.Print($"WORKSHOPTEST dialog_input button={button!.GetGlobalRect()} root={_workshopModal.GetGlobalRect()} center={_workshopCenter.GetGlobalRect()} viewport={GetViewportRect()} final={GetViewport().GetFinalTransform()}");
            Click(button!.GetGlobalRect().GetCenter());
        }

        static void Press(Key key)
        {
            foreach (bool down in new[] { true, false })
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
            Input.FlushBufferedEvents();
        }

        async Task Wait()
        {
            for (int i = 0; i < 5; i++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        void Capture(string name)
        {
            var frame = tree.Root.GetTexture().GetImage();
            CheckCornerTest(frame is not null && frame.SavePng(Path.Combine(evidence, $"{height}p-{name}.png")) == Error.Ok,
                "no se pudo guardar captura del taller");
        }
    }
}
