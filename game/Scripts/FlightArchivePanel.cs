using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>Biblioteca de vuelos. Nunca reemplaza el guardado rápido ni la carrera.</summary>
public partial class FlightArchivePanel : AcceptDialog
{
    private Func<string, FlightArchiveSummary>? _save;
    private Action<Guid> _load = null!;
    private Func<WorldSettings, SolarSystem> _worldFactory = null!;
    private IReadOnlyList<FlightArchiveSummary> _entries = Array.Empty<FlightArchiveSummary>();
    private ItemList _items = null!;
    private LineEdit _name = null!;
    private Button _saveButton = null!, _loadButton = null!, _exportButton = null!;
    private Label _notice = null!;
    private Guid? _confirm;
    private static string L(string es, string en) => Localization.Current == Language.English ? en : es;

    public static FlightArchivePanel ShowFor(Node parent, Action<Guid> load,
        Func<WorldSettings, SolarSystem> worldFactory, Func<string, FlightArchiveSummary>? save = null)
    {
        var dialog = new FlightArchivePanel
        {
            _save = save, _load = load, _worldFactory = worldFactory,
            Title = L("Partidas guardadas", "Saved flights"), Exclusive = true, Transient = true,
        };
        parent.AddChild(dialog);
        dialog.PopupCentered(new Vector2I(600, 440));
        return dialog;
    }

    public override void _Ready()
    {
        GetOkButton().Text = L("Cerrar", "Close");
        Confirmed += QueueFree;
        Canceled += QueueFree;
        CloseRequested += QueueFree;
        var stack = new VBoxContainer { CustomMinimumSize = new Vector2(560, 370) };
        stack.AddThemeConstantOverride("separation", 8);
        AddChild(stack);
        stack.AddChild(new Label
        {
            Text = L("Copias del vuelo. La carrera y los desafíos globales no retroceden.",
                "Flight snapshots. Global career and challenges do not rewind."),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        _items = new ItemList
        {
            Name = "FlightArchiveList", SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 170),
        };
        _items.ItemSelected += _ => { _confirm = null; RefreshActions(); };
        stack.AddChild(_items);

        if (_save is not null)
        {
            var row = new HBoxContainer();
            stack.AddChild(row);
            _name = new LineEdit
            {
                Name = "FlightArchiveName",
                PlaceholderText = L("Nombre de la partida", "Flight name"),
                MaxLength = 48, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            _name.TextChanged += _ => RefreshActions();
            row.AddChild(_name);
            _saveButton = AddButton(row, L("Guardar copia", "Save copy"), SaveCopy);
            _saveButton.Name = "FlightArchiveSave";
        }

        var actions = new HBoxContainer();
        stack.AddChild(actions);
        _loadButton = AddButton(actions, L("Abrir", "Open"), LoadCopy);
        _loadButton.Name = "FlightArchiveOpen";
        _exportButton = AddButton(actions, L("Exportar", "Export"), () => ChooseFile(export: true));
        _exportButton.Name = "FlightArchiveExport";
        AddButton(actions, L("Importar", "Import"), () => ChooseFile(export: false)).Name = "FlightArchiveImport";

        var autoRow = new HBoxContainer();
        stack.AddChild(autoRow);
        autoRow.AddChild(new Label { Text = L("Autoguardado independiente", "Separate autosave") });
        var interval = new OptionButton { Name = "AutoSaveInterval" };
        int[] seconds = { 0, 60, 180, 300 };
        foreach (string label in new[] { L("Desactivado", "Off"), L("Cada 1 min", "Every 1 min"),
            L("Cada 3 min", "Every 3 min"), L("Cada 5 min", "Every 5 min") })
            interval.AddItem(label);
        interval.Select(Math.Max(0, Array.IndexOf(seconds, GameFlow.Settings.AutoSaveIntervalSeconds)));
        interval.ItemSelected += index =>
        {
            if (index < 0 || index >= seconds.Length) return;
            int previous = GameFlow.Settings.AutoSaveIntervalSeconds;
            var settings = GameFlow.Settings.Clamped();
            settings.AutoSaveIntervalSeconds = seconds[(int)index];
            try
            {
                GameFlow.SaveSettings(settings);
                _notice.Text = L("Preferencia guardada.", "Preference saved.");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                GameFlow.Settings.AutoSaveIntervalSeconds = previous;
                interval.Select(Math.Max(0, Array.IndexOf(seconds, previous)));
                _notice.Text = L("No se pudo guardar la preferencia.", "Could not save preference.");
            }
        };
        autoRow.AddChild(interval);
        _notice = new Label
        {
            Name = "FlightArchiveNotice",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 38),
        };
        stack.AddChild(_notice);
        Refresh();
    }

    private static Button AddButton(Container row, string label, Action action)
    {
        var button = new Button { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += action;
        row.AddChild(button);
        return button;
    }

    private FlightArchiveSummary? Selected()
    {
        int[] selected = _items.GetSelectedItems();
        return selected.Length == 1 && selected[0] < _entries.Count ? _entries[selected[0]] : null;
    }

    private void Refresh(Guid? prefer = null)
    {
        _items.Clear();
        _entries = Array.Empty<FlightArchiveSummary>();
        _confirm = null;
        try
        {
            var list = FlightArchiveStore.List(GameFlow.ArchiveDirectory);
            _entries = list.Entries;
            int chosen = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var item = _entries[i];
                string name = item.Automatic ? L("Autoguardado", "Autosave") : item.Name;
                string date = item.SavedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                string time = item.MissionSeconds.ToString("0", CultureInfo.InvariantCulture);
                _items.AddItem($"{name} · {date} · {item.VesselCount} {L("naves", "vessels")} · {item.Body} · {time} s");
                if (item.Id == prefer) chosen = i;
            }
            if (_entries.Count != 0) _items.Select(chosen);
            _notice.Text = list.UnreadableCount > 0
                ? L($"Ranuras ilegibles: {list.UnreadableCount}.", $"Unreadable slots: {list.UnreadableCount}.")
                : _entries.Count == 0 ? L("Todavía no hay copias.", "No snapshots yet.") : "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _notice.Text = L("No se pudo leer la biblioteca.", "Could not read the library.");
        }
        RefreshActions();
    }

    private void RefreshActions()
    {
        var selected = Selected();
        _loadButton.Disabled = selected is null;
        _exportButton.Disabled = selected is null || _confirm is not null;
        _loadButton.Text = _confirm is null ? L("Abrir", "Open") : L("Confirmar carga", "Confirm load");
        if (_save is not null)
            _saveButton.Disabled = _confirm is not null || !FlightArchiveStore.IsValidName(_name.Text);
    }

    private void SaveCopy()
    {
        if (_save is null || _saveButton.Disabled) return;
        try
        {
            var result = _save(_name.Text);
            _name.Text = "";
            Refresh(result.Id);
            _notice.Text = L("Copia guardada. El guardado rápido sigue intacto.", "Copy saved. Quick save is unchanged.");
        }
        catch (Exception error) when (IsExpected(error))
        {
            _notice.Text = L("No se pudo guardar la copia.", "Could not save the copy.") + " " + error.Message;
        }
    }

    private void LoadCopy()
    {
        if (Selected() is not FlightArchiveSummary item) return;
        if (_save is not null && _confirm != item.Id)
        {
            _confirm = item.Id;
            _notice.Text = L("Se reemplazará el vuelo actual. Confirma la carga.", "Current flight will be replaced. Confirm loading.");
            RefreshActions();
            return;
        }
        try { _load(item.Id); QueueFree(); }
        catch (FlightArchiveBusyException) { ShowArchiveBusy(); }
        catch (Exception error) when (IsExpected(error))
        {
            _confirm = null;
            RefreshActions();
            _notice.Text = L("No se pudo abrir la copia.", "Could not open the copy.") + " " + error.Message;
        }
    }

    private void ChooseFile(bool export)
    {
        Guid? id = Selected()?.Id;
        if (export && id is null) return;
        var dialog = new FileDialog
        {
            Access = FileDialog.AccessEnum.Filesystem,
            FileMode = export ? FileDialog.FileModeEnum.SaveFile : FileDialog.FileModeEnum.OpenFile,
            Title = export ? L("Exportar a un archivo nuevo", "Export to a new file") : L("Importar copia", "Import snapshot"),
            Exclusive = true, Transient = true,
        };
        dialog.AddFilter("*.json", "JSON");
        dialog.FileSelected += path =>
        {
            try
            {
                if (export)
                {
                    FlightArchiveStore.Export(GameFlow.ArchiveDirectory, id!.Value, path);
                    _notice.Text = L("Copia exportada.", "Snapshot exported.");
                }
                else
                {
                    var item = FlightArchiveStore.Import(GameFlow.ArchiveDirectory, path, _worldFactory);
                    Refresh(item.Id);
                    _notice.Text = L("Copia importada. No se ha cargado.", "Snapshot imported. Not loaded.");
                }
            }
            catch (FlightArchiveBusyException) { ShowArchiveBusy(); }
            catch (Exception error) when (IsExpected(error))
            {
                _notice.Text = L("Operación rechazada.", "Operation rejected.") + " " + error.Message;
            }
            finally { dialog.QueueFree(); }
        };
        dialog.Canceled += dialog.QueueFree;
        dialog.CloseRequested += dialog.QueueFree;
        AddChild(dialog);
        dialog.PopupCenteredRatio(.8f);
    }

    private void ShowArchiveBusy()
        => _notice.Text = L("La ranura se está guardando. Vuelve a intentarlo en un momento.",
            "The snapshot is being saved. Try again in a moment.");

    private static bool IsExpected(Exception error)
        => error is IOException or UnauthorizedAccessException or ArgumentException or SaveGameException or FleetSaveException;
}
