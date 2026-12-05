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

            // El botón real del menú queda detrás del fondo modal. En estado
            // normal abriría el menú, así que este clic detecta fugas de GUI.
            Vector2 menuPoint = _editorMenu.GetGlobalRect().GetCenter();
            CheckNamedPlans(!_namedPlansPanel.GetGlobalRect().HasPoint(menuPoint),
                "el test del clic exterior no alcanza el menú de fondo");
            Click(menuPoint);
            CheckNamedPlans(_namedPlansOverlay.Visible && !_editorUtility.Visible
                && ReferenceEquals(_vessel, first) && File.ReadAllText(_designPath) == original,
                $"el clic del fondo atravesó la biblioteca: modal={_namedPlansOverlay.Visible}; "
                + $"menú={_editorUtility.Visible}; misma nave={ReferenceEquals(_vessel, first)}; "
                + $"borrador igual={File.ReadAllText(_designPath) == original}");

            await CaptureNamedPlansState("vacio");
            const string firstName = "Órbita de Ícaro: expedición a Próxima Centauri";
            _namedPlanName.Text = firstName;
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanEntries.Count == 1, "la primera copia no se guardó");

            var savedFirst = _namedPlanEntries[0];
            CheckNamedPlans(savedFirst.Name == firstName && _namedPlanItems.GetItemTooltip(0).StartsWith(firstName, StringComparison.Ordinal),
                "el nombre largo con tildes no se conserva íntegro");
            if (!UsePriorNamedPlans)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                CheckNamedPlans(_namedPlanSheetTitle!.Text == firstName && _namedPlanSheetTitle.TooltipText == firstName
                    && _namedPlanSheetTitle.GetGlobalRect().End.X < _namedPlanPartsTag!.GetGlobalRect().Position.X,
                    "el nombre largo invade la etiqueta o pierde acceso al texto íntegro");
            }
            await CaptureNamedPlansState("nombre-largo");
            string copyFile = Path.Combine(folder, $"{savedFirst.Id:N}.json");
            string copyBytes = File.ReadAllText(copyFile);
            var tall = new Vessel("Demostración alta");
            int y = 0;
            foreach (string part in new[] { "engine_hawk", "tank_2x4", "decoupler_2x1", "engine_hawk", "tank_2x4", "capsule_small" })
            {
                var definition = PartCatalog.Require(part);
                tall.AddPart(definition, 0, y);
                y += (int)definition.Height;
            }
            _vessel = tall;
            _namedPlanName.Text = "Águila lunar";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_planPreviewPieces.Length == 6, "la vista alta no tiene todas sus piezas");
            await CaptureNamedPlansState("alto");

            var second = new Vessel("Edición actual");
            second.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
            second.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
            second.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
            second.AddPart(PartCatalog.Require("booster_solid_1x2"), -2, 1);
            second.AddPart(PartCatalog.Require("booster_solid_1x2"), 2, 1);
            second.AddPart(PartCatalog.Require("strut_1x1"), -1, 3);
            second.AddPart(PartCatalog.Require("strut_1x1"), 1, 3);
            _vessel = second;
            _namedPlanName.Text = "Águila lunar";
            UpdateNamedPlanButtons();
            Click(_namedPlanSave.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlanEntries.Count == 3, "la copia homónima reemplazó el original");
            CheckNamedPlans(System.Linq.Enumerable.Count(_namedPlanEntries, plan => plan.Name == "Águila lunar") == 2,
                "el estante no conservó el nombre Unicode");
            CheckNamedPlans(_planPreviewPieces.Length == 7, "la silueta ancha no tiene todas sus piezas");
            CheckNamedPlans(GetViewportRect().Encloses(_namedPlansPanel.GetGlobalRect())
                && _namedPlansPanel.GetGlobalRect().Encloses(_namedPlanClose.GetGlobalRect()),
                "el panel se sale de la vista");

            var rows = new[] { _namedPlanItems.GetItemText(0), _namedPlanItems.GetItemText(1), _namedPlanItems.GetItemText(2) };
            string copyLabel = DeckText("Copia", "Copy");
            string singular = $"1 {DeckText("pieza", "part")}";
            string plural = $"6 {DeckText("piezas", "parts")}";
            var details = new[] { _namedPlanItems.GetItemTooltip(0), _namedPlanItems.GetItemTooltip(1), _namedPlanItems.GetItemTooltip(2) };
            CheckNamedPlans(Array.Exists(rows, row => row.Contains($"{copyLabel} 1/2"))
                && Array.Exists(rows, row => row.Contains($"{copyLabel} 2/2"))
                && Array.Exists(details, row => row.EndsWith(singular, StringComparison.Ordinal))
                && Array.Exists(details, row => row.EndsWith(plural, StringComparison.Ordinal))
                && Array.TrueForAll(rows, row => !row.Contains('[')), "rótulos de las copias ilegibles");
            CheckNamedPlans(!_namedPlanOpen.Disabled && _namedPlanOpen.Text == DeckText("Abrir copia", "Open copy"),
                "la acción de apertura no es clara");
            {
                CheckNamedPlans(_namedPlanPartsTag is { Visible: true } && _namedPlanPartsTag.Text
                    == $"7 {DeckText("piezas", "parts")}", "no se lee el número de piezas del plano seleccionado");
                CheckNamedPlans(_namedPlanClose.Position.X < _namedPlanOpen.Position.X
                    && _namedPlanOpen.Size.Y >= 38, "la acción primaria no destaca");
                CheckNamedPlans(_namedPlanPreview.GetGlobalRect().Encloses(_namedPlanPartsTag!.GetGlobalRect()),
                    "se recorta la etiqueta de piezas");
            }
            if (!UsePriorNamedPlans)
            {
                CheckNamedPlans(_namedPlanSheetTitle is { Visible: true } && _namedPlanSheetTitle.Text == "Águila lunar",
                    "la ficha no identifica el plano seleccionado");
                CheckNamedPlans(_namedPlanPreview.GetGlobalRect().Encloses(_namedPlanSheetTitle!.GetGlobalRect())
                    && _namedPlanPreview.Size.X > _namedPlanItems.Size.X
                    && _namedPlanPreview.GetGlobalRect().End.X <= _namedPlanItems.GetGlobalRect().Position.X, $"la mesa no prioriza el plano: ficha={_namedPlanPreview.GetGlobalRect()}; lista={_namedPlanItems.GetGlobalRect()}; texto={_namedPlanSheetTitle.GetGlobalRect()}");
            }
            Rect2 panel = _namedPlansPanel.GetGlobalRect();
            foreach (Control control in new Control[] { _namedPlanItems, _namedPlanPreview, _namedPlansNotice,
                _namedPlanName, _namedPlanSave, _namedPlanOpen, _namedPlanClose })
            {
                Rect2 rect = control.GetGlobalRect();
                CheckNamedPlans(rect.HasArea() && panel.Encloses(rect), $"recorte: {control.Name} {rect}");
            }

            await CaptureNamedPlansState("");

            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(!_namedPlansOverlay.Visible, "no se cerró la biblioteca");
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            CheckNamedPlans(_namedPlanEntries.Count == 3, "las copias no persisten al reabrir");
            int firstIndex = Array.FindIndex(System.Linq.Enumerable.ToArray(_namedPlanEntries), plan => plan.Id == savedFirst.Id);
            Rect2 item = _namedPlanItems.GetItemRect(firstIndex);
            Click(_namedPlanItems.GlobalPosition + item.GetCenter());
            CheckNamedPlans(_namedPlanItems.GetSelectedItems()[0] == firstIndex, "selección con ratón incorrecta");
            Guid id = _namedPlanEntries[firstIndex].Id;
            CheckNamedPlans(ReferenceEquals(second, _vessel) && File.ReadAllText(_designPath) == original
                && File.ReadAllText(copyFile) == copyBytes && _career.Funds == funds,
                "seleccionar o previsualizar escribió sobre la sesión activa");
            Click(_namedPlanOpen.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlanPending == id && ReferenceEquals(second, _vessel)
                && _namedPlanOpen.Text == DeckText("Descartar y abrir", "Discard and open")
                && _namedPlansNotice.Text.Length > 0, "no apareció el aviso o se reemplazó sin confirmar");
            await CaptureNamedPlansState("confirmar");
            Click(_namedPlanClose.GetGlobalRect().GetCenter());
            CheckNamedPlans(_namedPlansOverlay.Visible && _namedPlanPending is null && ReferenceEquals(second, _vessel),
                "cancelar cambió la edición");
            await CaptureNamedPlansState("cancelado");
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
            GD.Print($"MIS PLANOS OK: vista={GetViewportRect().Size}; {_namedPlanSave.Text}; tres planos, homónimos, Unicode, modal aislado y borrador intacto");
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

    private async System.Threading.Tasks.Task CaptureNamedPlansState(string state)
    {
        string capture = OS.GetEnvironment("ORS_CAPTURA_PLANOS");
        if (state.Length > 0 && capture.Length > 0)
            capture = Path.ChangeExtension(capture, null) + "-" + state + ".png";
        Rect2 panel = _namedPlansPanel.GetGlobalRect();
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

    }

    private static void CheckNamedPlans(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
