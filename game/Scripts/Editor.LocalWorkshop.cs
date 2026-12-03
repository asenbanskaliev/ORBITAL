using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Editor
{
    private Vessel? _workshopStockVessel;
    private BlueprintStageDraft? _workshopStockProposal;
    private PartDefinition? _workshopStockSelection;
    private ConstructionSnapshot? _workshopStockUndo;
    private Tutorial? _workshopStockTutorial;
    private (int Rotation, bool Symmetry, int Preview) _workshopStockTools;
    private PartLibrary? _workshopLibrary;
    private string? _workshopLibraryJson;
    private Control _workshopModal = null!;
    private ColorRect _workshopBackdrop = null!;
    private CenterContainer _workshopCenter = null!;
    private Button _workshopOpen = null!;
    private Button _workshopSelect = null!;
    private Button _workshopExit = null!;
    private TextEdit _workshopInput = null!;
    private Label _workshopMessage = null!;
    private bool WorkshopActive => _workshopStockVessel is not null;
    private static string WorkshopPath => Path.Combine(GameFlow.UserDataDir, "taller-local.json");
    private static string WorkshopText(string es, string en) => Localization.Current == Language.English ? en : es;

    private void BuildLocalWorkshop()
    {
        _workshopOpen = DraftButton("WorkshopOpen", () =>
        {
            if (_shop.IsOpen || StageDraftActive)
                return;
            _workshopMessage.Text = string.Empty;
            _workshopModal.Show();
            LayoutWorkshopOverlay();
            _workshopInput.GrabFocus();
        });
        _workshopSelect = DraftButton("WorkshopSelect", () =>
        {
            if (_workshopLibrary is not null)
                SelectPart(_workshopLibrary.All[0]);
        });
        _workshopExit = DraftButton("WorkshopExit", LeaveLocalWorkshop);
        AddChild(_workshopOpen);
        AddChild(_workshopSelect);
        AddChild(_workshopExit);

        var layer = new CanvasLayer { Layer = 18 };
        AddChild(layer);
        _workshopModal = new Control { Name = "WorkshopModal", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        layer.AddChild(_workshopModal);
        _workshopBackdrop = new ColorRect
        {
            Color = new Color(0.03f, 0.04f, 0.07f, 0.94f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _workshopModal.AddChild(_workshopBackdrop);
        _workshopCenter = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        _workshopModal.AddChild(_workshopCenter);
        var panel = new PanelContainer { Name = "WorkshopDialog", CustomMinimumSize = new Vector2(560, 0) };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.09f, 0.12f, 0.19f),
            BorderColor = new Color(0.35f, 0.48f, 0.65f),
            BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10,
        });
        _workshopCenter.AddChild(panel);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(540, 0) };
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);
        column.AddChild(new Label { Text = WorkshopText("Taller local · una pieza estructural", "Local workshop · one structural part") });
        column.AddChild(new Label
        {
            Text = WorkshopText("Pega un JSON con Version, Parts y una pieza Structural con ID local_. Solo vuelo libre; sin carrera.",
                "Paste JSON with Version, Parts and one Structural part with a local_ ID. Free flight only; no career."),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        _workshopInput = new TextEdit
        {
            Name = "WorkshopJson",
            CustomMinimumSize = new Vector2(0, 170),
            PlaceholderText = "{\"Version\":1,\"Parts\":[{\"Id\":\"local_mi_pieza\",\"DisplayName\":\"Mi pieza\",\"Category\":\"Structural\",\"Width\":1,\"Height\":1,\"DryMass\":0.2}]}",
        };
        column.AddChild(_workshopInput);
        _workshopMessage = new Label
        {
            Name = "WorkshopMessage",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 42),
        };
        column.AddChild(_workshopMessage);
        var buttons = new HBoxContainer();
        column.AddChild(buttons);
        var accept = DraftButton("WorkshopImport", ImportLocalWorkshop);
        accept.Text = WorkshopText("Validar y abrir", "Validate and open");
        buttons.AddChild(accept);
        var openSaved = DraftButton("WorkshopReopen", () => LoadWorkshop(enter: true));
        openSaved.Text = WorkshopText("Abrir taller guardado", "Open saved workshop");
        buttons.AddChild(openSaved);
        var cancel = DraftButton("WorkshopCancel", () => _workshopModal.Hide());
        cancel.Text = WorkshopText("Cancelar", "Cancel");
        buttons.AddChild(cancel);
        LayoutWorkshopOverlay();
        GetViewport().SizeChanged += LayoutWorkshopOverlay;
    }

    private void LayoutWorkshopOverlay()
    {
        if (_workshopModal is null)
            return;
        // The editor is a Node2D, not a Control parent with a layout rect.
        // Set the modal viewport rect explicitly so its blocker covers the canvas.
        Vector2 size = GetViewportRect().Size;
        _workshopModal.Size = size;
        _workshopBackdrop.Size = size;
        _workshopCenter.Size = size;
    }

    private void RefreshLocalWorkshop()
    {
        if (_workshopOpen is null)
            return;
        var bottom = GetViewportRect().Size.Y - 44;
        _workshopOpen.Position = new Vector2(12, bottom);
        _workshopSelect.Position = new Vector2(12, bottom);
        _workshopExit.Position = new Vector2(124, bottom);
        _workshopOpen.Text = WorkshopText("Taller local (JSON)", "Local workshop (JSON)");
        _workshopSelect.Text = WorkshopText("Pieza propia", "Custom part");
        _workshopExit.Text = WorkshopText("Salir del taller", "Leave workshop");
        _workshopOpen.Visible = !WorkshopActive && !StageDraftActive && !_shop.IsOpen;
        _workshopSelect.Visible = WorkshopActive;
        _workshopExit.Visible = WorkshopActive;
    }

    private bool HandleWorkshopModal(InputEvent input)
    {
        if (_workshopModal is not { Visible: true })
            return false;
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
            _workshopModal.Hide();
        GetViewport().SetInputAsHandled();
        return true;
    }

    private void ImportLocalWorkshop()
    {
        try
        {
            var json = _workshopInput.Text;
            var library = ParseWorkshopLibrary(json);
            EnterLocalWorkshop(library, json, _vessel.Clone());
        }
        catch (Exception error) when (error is JsonException or PartLibraryException)
        {
            ReportWorkshopError(error);
        }
    }

    private void EnterLocalWorkshop(PartLibrary library, string json, Vessel model)
    {
        _workshopStockVessel = _vessel;
        _workshopStockProposal = _savedStageDraft;
        _workshopStockSelection = _selected;
        _workshopStockUndo = _constructionUndo;
        _workshopStockTutorial = _buildTutorial;
        _workshopStockTools = (_rotation, _symmetry, _previewStageIndex);
        _previewStageIndex = -1;
        _workshopLibrary = library;
        _workshopLibraryJson = json;
        _vessel = model;
        _savedStageDraft = null;
        _constructionUndo = null;
        _selected = library.All[0];
        _rotation = 0;
        _workshopModal.Hide();
        _notice = WorkshopText("Biblioteca local válida. F5 guarda solo este taller.",
            "Local library validated. F5 saves only this workshop.");
        UpdateStatus();
        QueueRedraw();
    }

    private void LeaveLocalWorkshop()
    {
        if (_workshopStockVessel is not { } stock || _stageDraftFlight is not null)
            return;
        _vessel = stock;
        _savedStageDraft = _workshopStockProposal;
        _selected = _workshopStockSelection!;
        _buildTutorial = _workshopStockTutorial!;
        (_rotation, _symmetry, _previewStageIndex) = _workshopStockTools;
        _workshopStockVessel = null;
        _workshopStockProposal = null;
        _workshopStockSelection = null;
        _workshopLibrary = null;
        _workshopLibraryJson = null;
        _constructionUndo = _workshopStockUndo;
        _workshopStockUndo = null;
        _workshopStockTutorial = null;
        _notice = WorkshopText("Taller cerrado. Se conserva el plano normal.", "Workshop closed. The regular blueprint is intact.");
        UpdateStatus();
        QueueRedraw();
    }

    private sealed class WorkshopSlot
    {
        public WorkshopSlot() { }
        public int Version { get; set; }
        public string? Library { get; set; }
        public VesselDesign? Design { get; set; }
    }

    private bool SaveWorkshop()
    {
        try
        {
            var json = _workshopLibraryJson ?? throw new PartLibraryException("Falta la biblioteca local.");
            var design = VesselDesignStore.Capture(_vessel);
            // Validate together before rotating the only workshop generation.
            _ = VesselDesignStore.FromEditorJson(VesselDesignStore.ToJson(design), ParseWorkshopLibrary(json));
            string slot = JsonSerializer.Serialize(new WorkshopSlot { Version = 1, Library = json, Design = design });
            if (System.Text.Encoding.UTF8.GetByteCount(slot) > 256 * 1024)
                throw new PartLibraryException(WorkshopText("Reduce el plano del taller a menos de 256 KiB.",
                    "Reduce the workshop blueprint below 256 KiB."));
            PlayerFile.Write(WorkshopPath, slot);
            _notice = WorkshopText("Taller guardado. No se modificó el plano normal.", "Workshop saved. Regular blueprint unchanged.");
            UpdateStatus();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DesignException or PartLibraryException or JsonException)
        {
            ReportWorkshopError(error);
            return false;
        }
    }

    private void LoadWorkshop(bool enter)
    {
        try
        {
            // Do not silently substitute a previous generation when a component
            // of the current workshop is missing or invalid.
            var slot = JsonSerializer.Deserialize<WorkshopSlot>(ReadWorkshopSlot(WorkshopPath));
            if (slot?.Version != 1 || slot.Library is not { } json || slot.Design is not { } design ||
                design.Version > VesselDesignStore.CurrentVersion)
                throw new PartLibraryException(WorkshopText("Falta biblioteca o plano local válido.", "A valid local library or blueprint is missing."));
            var library = ParseWorkshopLibrary(json);
            var model = VesselDesignStore.FromEditorJson(VesselDesignStore.ToJson(design), library).Model;
            if (enter)
                EnterLocalWorkshop(library, json, model);
            else
            {
                _workshopLibrary = library;
                _workshopLibraryJson = json;
                _vessel = model;
                _selected = library.All[0];
                _rotation = 0;
                _constructionUndo = null;
                _notice = WorkshopText("Taller reabierto con su biblioteca.", "Workshop reopened with its library.");
                UpdateStatus();
                QueueRedraw();
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DesignException or PartLibraryException or JsonException)
        {
            ReportWorkshopError(error);
        }
    }

    private static string ReadWorkshopSlot(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length > 256 * 1024)
            throw new PartLibraryException(WorkshopText("Falta el taller guardado o supera 256 KiB.",
                "Saved workshop is missing or larger than 256 KiB."));
        return File.ReadAllText(file.FullName);
    }

    private void ReportWorkshopError(Exception error)
    {
        string prefix = WorkshopText("No se aceptó el taller: ", "Workshop rejected: ");
        string message = error is JsonException
            ? WorkshopText("JSON inválido. Revisa llaves, comas y campos.", "Invalid JSON. Check braces, commas and fields.")
            : error.Message;
        _notice = prefix + message;
        _workshopMessage.Text = _notice;
        UpdateStatus();
    }

    private static PartLibrary ParseWorkshopLibrary(string json)
    {
        if (json.Length > 4096)
            throw new PartLibraryException(WorkshopText("Usa un JSON de hasta 4096 caracteres.", "Use JSON up to 4096 characters."));
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!Allowed(root, "Version", "Name", "Parts") ||
            !root.TryGetProperty("Version", out var version) || version.ValueKind != JsonValueKind.Number ||
            !version.TryGetInt32(out int v) || v != 1 ||
            !root.TryGetProperty("Parts", out var entries) || entries.ValueKind != JsonValueKind.Array ||
            entries.GetArrayLength() != 1)
            throw new PartLibraryException(WorkshopText("Declara Version 1 y exactamente una pieza en Parts.",
                "Provide Version 1 and exactly one part in Parts."));

        var entry = entries[0];
        if (!Allowed(entry, "Id", "DisplayName", "Category", "Width", "Height", "DryMass"))
            throw new PartLibraryException(WorkshopText("Solo se admiten campos estructurales. Quita rutas, propiedades desconocidas o duplicadas.",
                "Only structural fields are allowed. Remove paths, unknown or duplicate fields."));
        if (!entry.TryGetProperty("Id", out var id) || id.ValueKind != JsonValueKind.String ||
            !entry.TryGetProperty("DisplayName", out var title) || title.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(title.GetString()) ||
            !entry.TryGetProperty("Category", out var category) || category.ValueKind != JsonValueKind.String ||
            category.GetString() != "Structural")
            throw new PartLibraryException(WorkshopText("Faltan Id, DisplayName o Category: Structural.",
                "Provide Id, DisplayName and Category: Structural."));
        var lib = PartLibraryLoader.FromJson(json);
        var piece = lib.All[0];
        if (!piece.Id.StartsWith("local_", StringComparison.Ordinal) || piece.Id.Length is < 7 or > 36 ||
            piece.Id.Any(c => !(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_')) ||
            PartCatalog.Default.Find(piece.Id) is not null || piece.Category != PartCategory.Structural ||
            piece.DisplayName.Length is < 1 or > 32 || piece.DisplayName.Any(char.IsControl) ||
            !Cell(entry, "Width") || !Cell(entry, "Height") ||
            !entry.TryGetProperty("DryMass", out var mass) || mass.ValueKind != JsonValueKind.Number ||
            !mass.TryGetDouble(out double dry) || !double.IsFinite(dry) || dry <= 0 || dry > 10)
            throw new PartLibraryException(WorkshopText("Usa un ID local_ en minúsculas, nombre de hasta 32 letras, Structural, tamaño entero 1–4 y masa > 0 y ≤ 10.",
                "Use a lowercase local_ ID, a name up to 32 characters, Structural, integer size 1–4 and mass > 0 and ≤ 10."));
        return lib;

        static bool Cell(JsonElement entry, string key) => entry.TryGetProperty(key, out var item) &&
            item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int size) && size is >= 1 and <= 4;
        static bool Allowed(JsonElement el, params string[] fields)
        {
            if (el.ValueKind != JsonValueKind.Object)
                return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return el.EnumerateObject().All(p => fields.Contains(p.Name, StringComparer.Ordinal) && seen.Add(p.Name));
        }
    }
}
