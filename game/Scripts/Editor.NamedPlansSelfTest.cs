using System;
using System.IO;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Editor
{
    private async void RunNamedPlansSelfTest()
    {
        string folder = Path.Combine(Path.GetTempPath(), "ors-mis-planos-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            _namedPlansDirectoryOverride = folder;
            _designPath = Path.Combine(folder, "diseno.json");
            var first = new Vessel("Borrador");
            first.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            VesselDesignStore.Save(first, _designPath);
            string original = File.ReadAllText(_designPath);
            double funds = _career.Funds;
            _vessel = first;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlansOverlay.Visible, "no se abrió Mis planos con ratón");
            CheckNamedPlans(_namedPlanSave.Disabled, "el nombre vacío permite guardar");

            _namedPlanName.Text = "Águila lunar";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanEntries.Count == 1, "la primera copia no se guardó");

            var second = new Vessel("Edición actual");
            second.AddPart(PartCatalog.Require("capsule_small"), 0, 2);
            second.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
            _vessel = second;
            _namedPlanName.Text = "Águila lunar";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlanEntries.Count == 2, "la copia homónima reemplazó el original");
            CheckNamedPlans(_namedPlanEntries[0].Name == "Águila lunar" && _namedPlanEntries[1].Name == "Águila lunar",
                "el estante no conservó el nombre Unicode");
            CheckNamedPlans(_namedPlanPreview.GetChildCount() != 0, "la silueta no está visible");
            CheckNamedPlans(GetViewportRect().Encloses(_namedPlansPanel.GetGlobalRect())
                && _namedPlansPanel.GetGlobalRect().Encloses(_namedPlanClose.GetGlobalRect()),
                "el panel se sale de la vista");

            string capture = OS.GetEnvironment("ORS_CAPTURA_PLANOS");
            if (capture.Length > 0)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                CheckNamedPlans(GetViewport().GetTexture().GetImage().SavePng(capture) == Error.Ok, "no se pudo guardar la captura");
            }

            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(!_namedPlansOverlay.Visible, "no se cerró la biblioteca");
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlanEntries.Count == 2, "las copias no persisten al reabrir");
            int firstIndex = _namedPlanEntries[0].PartCount == 1 ? 0 : 1;
            _namedPlanItems.Select(firstIndex);
            SelectNamedPlan();
            Guid id = _namedPlanEntries[firstIndex].Id;
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanPending == id && ReferenceEquals(second, _vessel), "se reemplazó sin confirmar");
            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlansOverlay.Visible && _namedPlanPending is null && ReferenceEquals(second, _vessel),
                "cancelar cambió la edición");
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            CheckNamedPlans(!_namedPlansOverlay.Visible && _vessel.Parts.Count == 1, "no se abrió la copia elegida");
            _vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
            CheckNamedPlans(NamedVesselDesignStore.OpenCopy(folder, id).Parts.Count == 1, "editar la copia cambió el original");
            CheckNamedPlans(File.ReadAllText(_designPath) == original && _career.Funds == funds,
                "se alteró el borrador o el presupuesto");
            GD.Print($"MIS PLANOS OK: vista={GetViewportRect().Size}; {_namedPlanSave.Text}; dos copias, Unicode y borrador intacto");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError($"MIS PLANOS FALLO: {error}");
            GetTree().Quit(1);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    private static void CheckNamedPlans(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
