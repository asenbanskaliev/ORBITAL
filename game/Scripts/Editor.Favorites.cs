using System;
using System.IO;
using Godot;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Editor
{
    private CatalogFavorites _favorites = new();
    private Button _favoriteSelected = null!, _favoriteFilter = null!;
    private bool _onlyFavorites, _favoritesWritable = true;
    private string? _favoritesPathOverride;
    private string FavoritesPath => _favoritesPathOverride
        ?? Path.Combine(Path.GetDirectoryName(_designPath)!, "catalogo-favoritos.json");

    private void LoadFavorites()
    {
        try
        {
            _favorites = CatalogFavorites.Load(FavoritesPath, out bool recovered);
            _favoritesWritable = true;
            if (recovered)
                _notice = DeckText("Favoritos recuperados del respaldo.", "Favorites recovered from backup.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        {
            _favorites = new();
            _favoritesWritable = false;
            _notice = DeckText("No se pudieron leer los favoritos; archivo conservado.",
                "Could not read favorites; file preserved.");
        }
    }

    private void BuildFavorites(VBoxContainer column)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(190, 26) };
        row.AddThemeConstantOverride("separation", 3);
        column.AddChild(row);
        _favoriteSelected = DeckButton(row, "EditorFavoriteSelected", "☆", ToggleFavoriteSelected);
        _favoriteSelected.CustomMinimumSize = new Vector2(32, 26);
        _favoriteFilter = DeckButton(row, "EditorFavoriteFilter", "", () =>
        {
            _onlyFavorites = !_onlyFavorites;
            _paletteScroll.ScrollVertical = 0;
            RefreshEditorSearch();
        });
        _favoriteFilter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _favoriteFilter.CustomMinimumSize = new Vector2(90, 26);
    }

    private void ToggleFavoriteSelected()
    {
        if (!_favoritesWritable || _shop.IsOpen || _namedPlansOverlay.Visible || _editorExit.Visible) return;
        string previous = _favorites.ToJson();
        _favorites.Toggle(_selected.Id);
        try { _favorites.Save(FavoritesPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _favorites = CatalogFavorites.FromJson(previous);
            _notice = DeckText("No se pudieron guardar los favoritos.", "Could not save favorites.");
            UpdateStatus(allowTutorialRecord: false);
            return;
        }
        RefreshEditorSearch();
    }

    private void RefreshFavorites()
    {
        if (_favoriteSelected is null) return;
        bool marked = _favorites.Contains(_selected.Id);
        _favoriteSelected.Text = marked ? "★" : "☆";
        _favoriteSelected.Disabled = !_favoritesWritable;
        _favoriteSelected.TooltipText = _favoriteSelected.AccessibilityName = !_favoritesWritable
            ? DeckText("Archivo de favoritos no disponible", "Favorites file unavailable")
            : marked ? DeckText("Quitar pieza elegida de favoritos", "Remove selected part from favorites")
            : DeckText("Añadir pieza elegida a favoritos", "Add selected part to favorites");
        _favoriteFilter.Text = _onlyFavorites
            ? DeckText("Todos", "All")
            : DeckText($"Favoritos ({_favorites.Count})", $"Favorites ({_favorites.Count})");
        _favoriteFilter.TooltipText = _favoriteFilter.AccessibilityName = _onlyFavorites
            ? DeckText("Mostrar todas las piezas", "Show all parts")
            : DeckText("Mostrar solo favoritos", "Show favorites only");
    }
}
