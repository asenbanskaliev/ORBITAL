using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

// Escenario opt-in: recorre las rutas normales de edición y el estante
// de Mis planos, con un perfil y archivos de prueba ajenos a partidas reales.
public partial class Editor
{
    private async Task RunTankEditorRoundtrip()
    {
        bool english = OS.GetEnvironment("ORS_EDITOR_EDIT_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        var previousDirectory = _namedPlansDirectoryOverride;
        string previousPath = _designPath;
        string scratch = Path.Combine(Path.GetTempPath(), "ors-edicion-tanques-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            _career = CareerRules.NewCareer();
            CareerRules.Award(_career, 10_000_000);
            foreach (var part in PartCatalog.All) CareerRules.Buy(_career, part.Id);
            _shop.Initialize(_career);
            await Frames();
            Need(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size, "resolución inesperada");
            foreach (string id in new[] { "tank_1x2", "tank_2x4", "tank_2x8", "tank_4x8" })
            {
                var definition = PartCatalog.Require(id);
                string name = (english ? "Tank " : "Tanque ") + $"{definition.Width:0}×{definition.Height:0}";
                string storedName = "Órbita · " + name;
                string folder = Path.Combine(scratch, id);
                Directory.CreateDirectory(folder);
                _namedPlansDirectoryOverride = folder;
                _designPath = Path.Combine(folder, "borrador-control.json");
                _vessel = new Vessel("Banco");
                _vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 5);
                _designHistory.Clear();
                _placementMode = DesignPlacementMode.Grid;
                _rotation = 0;
                _symmetry = false;
                _savedDesignJson = VesselDesignStore.ToJson(_vessel);
                VesselDesignStore.Save(_vessel, _designPath);
                byte[] originalDraft = File.ReadAllBytes(_designPath);
                double funds = _career.Funds;
                UpdateStatus(allowTutorialRecord: false);
                var tile = _editorPartLabels.Single(x => x.Value.Id == id).Key;
                _paletteScroll.EnsureControlVisible(tile);
                await Frames();
                Need(tile.IsVisibleInTree() && !tile.Disabled && tile.Text.Contains(name, StringComparison.Ordinal),
                    $"{id}: no se ve el nombre esperado del catálogo ({name})");
                Click(tile.GetGlobalRect().GetCenter());
                await Frames();
                Need(_selected.Id == id, $"{id}: clic de catálogo no seleccionó el depósito");
                await KeyInput(Key.R);
                Need(_rotation == 1, $"{id}: no giró la previsualización");
                double leftRotated = -Math.Ceiling(definition.Height / 2);
                Click(ToScreen(leftRotated + .3, .3));
                await Frames();
                var rotated = _vessel.Parts.Single(p => p.Definition.Id == id);
                var rect = GridRect.Of(rotated);
                Need(rotated.Rotation == 1 && rect.MinX == leftRotated && rect.MinY == 0
                    && rect.MaxX - rect.MinX == definition.Height && rect.MaxY - rect.MinY == definition.Width,
                    $"{id}: huella girada no coincide con el plano");
                for (int i = 0; i < 3; i++) await KeyInput(Key.R);
                await KeyInput(Key.X);
                Need(_rotation == 0 && _symmetry, $"{id}: no se activó espejo con el teclado");
                Click(ToScreen(1.3, 5.3));
                await Frames();
                var mirrors = _vessel.Parts.Where(p => p.Definition.Id == id && p.Rotation == 0)
                    .OrderBy(p => p.GridX).ToArray();
                Need(mirrors.Length == 2 && mirrors[0].GridX == -1 - definition.Width && mirrors[1].GridX == 1
                    && mirrors.All(p => p.GridY == 5 && GridRect.Of(p).MaxX - GridRect.Of(p).MinX == definition.Width),
                    $"{id}: espejo no conserva ambos lados y sus huellas");

                var expected = TankMarks(id);
                string prepared = VesselDesignStore.ToJson(_vessel);
                await OpenShelf();
                await Frames();
                _namedPlanName.Text = "   ";
                UpdateNamedPlanButtons();
                Need(_namedPlanSave.Disabled, $"{id}: nombre vacío habilitó guardar");
                Click(_namedPlanSave.GetGlobalRect().GetCenter());
                await Frames();
                Need(_namedPlanEntries.Count == 0 && VesselDesignStore.ToJson(_vessel) == prepared
                    && File.ReadAllBytes(_designPath).SequenceEqual(originalDraft), $"{id}: el intento inválido escribió");
                _namedPlanName.Text = storedName;
                UpdateNamedPlanButtons();
                Click(_namedPlanSave.GetGlobalRect().GetCenter());
                await Frames();
                Need(_namedPlanEntries.Count == 1 && _namedPlanEntries[0].Name == storedName,
                    $"{id}: la copia no conserva el nombre");
                var record = _namedPlanEntries[0];
                string file = Path.Combine(folder, $"{record.Id:N}.json");
                byte[] saved = File.ReadAllBytes(file);
                Click(_namedPlanClose.GetGlobalRect().GetCenter());
                await Frames();
                var other = new Vessel("Borrador distinto");
                other.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
                _vessel = other;
                UpdateStatus(allowTutorialRecord: false);
                await OpenShelf();
                Rect2 item = _namedPlanItems.GetItemRect(0);
                Click(_namedPlanItems.GlobalPosition + item.GetCenter());
                await Frames();
                Need(_namedPlanEntries[0].Id == record.Id && _namedPlanItems.GetSelectedItems().SequenceEqual(new[] { 0 }),
                    $"{id}: la copia no reapareció al reabrir el estante");
                Click(_namedPlanOpen.GetGlobalRect().GetCenter());
                await Frames();
                Need(_namedPlanPending == record.Id && ReferenceEquals(other, _vessel), $"{id}: abrió sin confirmar un borrador activo");
                Click(_namedPlanClose.GetGlobalRect().GetCenter());
                await Frames();
                Need(_namedPlanPending is null && ReferenceEquals(other, _vessel)
                    && File.ReadAllBytes(file).SequenceEqual(saved), $"{id}: cancelar alteró el plano");
                Click(_namedPlanOpen.GetGlobalRect().GetCenter());
                await Frames();
                Click(_namedPlanOpen.GetGlobalRect().GetCenter());
                await Frames();
                Need(!_namedPlansOverlay.Visible && !ReferenceEquals(other, _vessel) && TankMarks(id).SequenceEqual(expected)
                    && _vessel.Parts.Count == 4 && VesselDesignStore.ToJson(_vessel) == File.ReadAllText(file)
                    && File.ReadAllBytes(file).SequenceEqual(saved) && File.ReadAllBytes(_designPath).SequenceEqual(originalDraft)
                    && _career.Funds == funds && tile.Text.Contains(name, StringComparison.Ordinal),
                    $"{id}: reabrir alteró nombre/huella, el archivo o la economía");
                await Capture(id + "-reabierto");
                GD.Print($"TANQUEEDICION OK id={id} size={size.X}x{size.Y} nombre=True giro=True espejo=True guarda=True reabre=True vacioRechazado=True cancelar=True huella=True");
            }
        }
        finally
        {
            _namedPlansDirectoryOverride = previousDirectory;
            _designPath = previousPath;
            Directory.Delete(scratch, true);
        }

        (int Rotation, GridRect Rect)[] TankMarks(string id)
            => _vessel.Parts.Where(p => p.Definition.Id == id)
                .OrderBy(p => p.Rotation).ThenBy(p => p.GridX).Select(p => (p.Rotation, GridRect.Of(p))).ToArray();

        async Task OpenShelf()
        {
            Click(_editorMenu.GetGlobalRect().GetCenter());
            await Frames();
            Click(_utilityPlans.GetGlobalRect().GetCenter());
            await Frames();
            Need(_namedPlansOverlay.Visible, "no se abrió Mis planos con ratón");
        }

        async Task KeyInput(Key key)
        {
            foreach (bool down in new[] { true, false })
                Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
            Input.FlushBufferedEvents();
            await Frames();
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
