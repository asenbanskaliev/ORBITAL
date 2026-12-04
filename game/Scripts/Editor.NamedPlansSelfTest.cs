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
            first.AddPart(PartCatalog.Require("capsule_small"), 3, -1, 1);
            VesselDesignStore.Save(first, _designPath);
            string original = File.ReadAllText(_designPath);
            double funds = _career.Funds;
            _vessel = first;
            string[] requestedSize = OS.GetEnvironment("ORS_PLANOS_RESOLUCION").Split('x');
            if (requestedSize.Length == 2 && int.TryParse(requestedSize[0], out int width)
                && int.TryParse(requestedSize[1], out int height))
            {
                var fixture = new Vector2I(width, height);
                GetWindow().ContentScaleSize = fixture;
                GetWindow().Size = fixture;
            }
            for (int frame = 0; frame < 10; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlansOverlay.Visible, "no se abrió Mis planos con ratón");
            CheckNamedPlans(_namedPlanSave.Disabled && _namedPlanOpen.Disabled && _namedPlanItems.ItemCount == 0
                && _namedPlansNotice.Text.Length > 0, "estado vacío o nombre inválido incorrecto");

            _namedPlanName.Text = "Águila lunar";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanEntries.Count == 1, "la primera copia no se guardó");

            var savedFirst = _namedPlanEntries[0];
            string copyFile = Path.Combine(folder, $"{savedFirst.Id:N}.json");
            string copyBytes = File.ReadAllText(copyFile);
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

            CheckNamedPlans(_namedPlanItems.GetItemText(0) != _namedPlanItems.GetItemText(1),
                "los homónimos se ven idénticos en el selector");
            CheckNamedPlans(!_namedPlanOpen.Disabled && _namedPlanOpen.Text == DeckText("Abrir copia", "Open copy"),
                "la acción de apertura no es clara");
            Rect2 panel = _namedPlansPanel.GetGlobalRect();
            foreach (Control control in new Control[] { _namedPlanItems, _namedPlanPreview, _namedPlansNotice,
                _namedPlanName, _namedPlanSave, _namedPlanOpen, _namedPlanClose })
            {
                Rect2 rect = control.GetGlobalRect();
                CheckNamedPlans(rect.HasArea() && panel.Encloses(rect), $"recorte: {control.Name} {rect}");
            }

            string capture = OS.GetEnvironment("ORS_CAPTURA_PLANOS");
            if (capture.Length > 0)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var captureImage = GetViewport().GetTexture().GetImage();
                var window = GetWindow().Size;
                string requested = OS.GetEnvironment("ORS_PLANOS_RESOLUCION");
                string physical = $"{window.X}x{window.Y}";
                string png = $"{captureImage.GetWidth()}x{captureImage.GetHeight()}";
                GD.Print($"MIS PLANOS ENCUADRE: ventana={physical}; PNG={png}; lógico={GetViewportRect().Size}; panel={panel}");
                CheckNamedPlans(physical == requested && png == requested && GetViewportRect().Size == new Vector2(window.X, window.Y), "la ventana o el PNG no coinciden con la resolución pedida");
                CheckNamedPlans(captureImage.SavePng(capture) == Error.Ok, "no se pudo guardar la captura");
            }

            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(!_namedPlansOverlay.Visible, "no se cerró la biblioteca");
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlanEntries.Count == 2, "las copias no persisten al reabrir");
            int firstIndex = _namedPlanEntries[0].PartCount == 1 ? 0 : 1;
            Rect2 item = _namedPlanItems.GetItemRect(firstIndex);
            Click(_namedPlanItems.GlobalPosition + item.GetCenter());
            CheckNamedPlans(_namedPlanItems.GetSelectedItems()[0] == firstIndex, "selección con ratón incorrecta");
            Guid id = _namedPlanEntries[firstIndex].Id;
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanPending == id && ReferenceEquals(second, _vessel)
                && _namedPlanOpen.Text == DeckText("Descartar y abrir", "Discard and open")
                && _namedPlansNotice.Text.Length > 0, "no apareció el aviso o se reemplazó sin confirmar");
            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlansOverlay.Visible && _namedPlanPending is null && ReferenceEquals(second, _vessel),
                "cancelar cambió la edición");
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            CheckNamedPlans(!_namedPlansOverlay.Visible && _vessel.Parts.Count == 1
                && VesselDesignStore.ToJson(_vessel) == copyBytes, "la copia abierta no coincide con los datos guardados");
            _vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
            CheckNamedPlans(NamedVesselDesignStore.OpenCopy(folder, id).Parts.Count == 1
                && File.ReadAllText(copyFile) == copyBytes, "editar la copia cambió el original");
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
