using System;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Editor
{
    private readonly DesignHistory _designHistory = new();
    private LineEdit _catalogSearch = null!;
    private Label _catalogEmpty = null!;
    private Button _editorUndo = null!, _editorRedo = null!;
    private ConfirmationDialog _editorExit = null!;
    private string _savedDesignJson = string.Empty;

    private void BuildEditorSearch(VBoxContainer column)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(190, 30) };
        row.AddThemeConstantOverride("separation", 3);
        column.AddChild(row);
        _editorUndo = DeckButton(row, "EditorUndo", "↶", () => ChangeDesignHistory(false));
        _editorRedo = DeckButton(row, "EditorRedo", "↷", () => ChangeDesignHistory(true));
        foreach (var button in new[] { _editorUndo, _editorRedo })
            button.CustomMinimumSize = new Vector2(32, 30);
        _catalogSearch = new LineEdit {
            Name = "EditorCatalogSearch", CustomMinimumSize = new Vector2(122, 30),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClearButtonEnabled = true
        };
        _catalogSearch.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(_catalogSearch);
        BuildFavorites(column);
        _catalogSearch.TextChanged += _ => {
            _paletteScroll.ScrollVertical = 0;
            RefreshEditorSearch();
        };
        _catalogEmpty = new Label { Name = "EditorCatalogEmpty", Visible = false };
        _catalogEmpty.AddThemeFontSizeOverride("font_size", 12);
        column.AddChild(_catalogEmpty);
    }

    private void RefreshEditorSearch()
    {
        if (_catalogSearch is null) return;
        _catalogSearch.PlaceholderText = DeckText("Buscar pieza", "Find part");
        _catalogSearch.AccessibilityName = _catalogSearch.PlaceholderText;
        _catalogEmpty.Text = _onlyFavorites && _favorites.Count == 0
            ? DeckText("Sin favoritos", "No favorites") : DeckText("Sin resultados", "No matches");
        string query = _catalogSearch.Text;
        foreach (var pair in _editorPartLabels)
        {
            PartDefinition part = pair.Value;
            string family = _editorFamilies.FirstOrDefault(f => f.Parts.Contains(part)).Label?.Text ?? "";
            pair.Key.Visible = (!_onlyFavorites || _favorites.Contains(part.Id))
                && CatalogSearch.Matches(query, part.Id, part.DisplayName,
                EditorPartName(part), EditorPalettePartName(part), PartDisplayNames.HistoricalSearchAlias(part),
                part.Category.ToString(), EditorCategory(part.Category), family);
        }
        foreach (var pair in _editorCategoryLabels)
            pair.Value.Visible = _editorPartLabels.Any(p => p.Value.Category == pair.Key && p.Key.Visible);
        foreach (var family in _editorFamilies)
            family.Label.Visible = _editorPartLabels.Any(p => family.Parts.Contains(p.Value) && p.Key.Visible);
        _catalogEmpty.Visible = !_editorPartLabels.Any(p => p.Key.Visible);
        RefreshFavorites();
        _editorUndo.Disabled = !_designHistory.CanUndo;
        _editorRedo.Disabled = !_designHistory.CanRedo;
        _editorUndo.AccessibilityName = _editorUndo.TooltipText = DeckText("Deshacer (Ctrl+Z)", "Undo (Ctrl+Z)");
        _editorRedo.AccessibilityName = _editorRedo.TooltipText = DeckText("Rehacer (Ctrl+Y)", "Redo (Ctrl+Y)");
    }

    private void RecordEditorEdit() => _designHistory.RecordBefore(_vessel);

    private void ChangeDesignHistory(bool redo)
    {
        if (_shop.IsOpen || _namedPlansOverlay.Visible || _editorExit.Visible) return;
        Vessel? restored = redo ? _designHistory.Redo(_vessel) : _designHistory.Undo(_vessel);
        if (restored is null) return;
        _vessel = restored;
        _buildTutorial = BuildTutorial.Create();
        _notice = redo ? DeckText("Edición rehecha.", "Edit redone.") : DeckText("Edición deshecha.", "Edit undone.");
        UpdateStatus(allowTutorialRecord: false);
        QueueRedraw();
    }

    private void BuildEditorExit()
    {
        _editorExit = new ConfirmationDialog { Name = "EditorDiscardConfirmation" };
        AddChild(_editorExit);
        _editorExit.Confirmed += () => GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");
    }

    private void RequestEditorExit()
    {
        if (VesselDesignStore.ToJson(_vessel) == _savedDesignJson)
        {
            GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");
            return;
        }
        _editorExit.Title = DeckText("Cambios sin guardar", "Unsaved changes");
        _editorExit.DialogText = DeckText("El borrador actual tiene cambios. Guarda con F5 antes de salir si quieres conservarlos.",
            "The current draft has changes. Save with F5 before leaving to keep them.");
        _editorExit.OkButtonText = DeckText("Salir sin guardar", "Discard changes");
        _editorExit.CancelButtonText = DeckText("Seguir editando", "Keep editing");
        _editorExit.PopupCentered(new Vector2I(340, 140));
    }
}
