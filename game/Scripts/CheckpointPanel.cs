using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>Editor de puntos de vuelo. El panel nunca lee ni escribe archivos.</summary>
public partial class CheckpointPanel : CanvasLayer
{
    internal event Action<string>? CaptureRequested;
    internal event Action<string>? RestoreConfirmed;
    internal event Action? Closed;

    private Control _root = null!;
    private LineEdit _name = null!;
    private ItemList _items = null!;
    private Label _status = null!;
    private Label _confirmText = null!;
    private Button _save = null!;
    private Button _restore = null!;
    private HBoxContainer _actions = null!;
    private Button _cancel = null!;
    private string? _armed;

    internal bool IsOpen => _root.Visible;
    internal static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    public override void _Ready()
    {
        Layer = 20;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.78f) };
        _root.AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer();
        _root.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(448, 0) };
        center.AddChild(panel);
        var column = new VBoxContainer();
        panel.AddChild(column);
        column.AddThemeConstantOverride("separation", 8);
        var title = new Label { Text = Text("Puntos de vuelo", "Flight checkpoints") };
        title.AddThemeFontSizeOverride("font_size", 23);
        column.AddChild(title);
        var scope = new Label
        {
            Name = "CheckpointScope",
            Text = Text("Puntos de esta partida. El vuelo libre no guarda puntos.",
                "Checkpoints for this game. Free flight does not save checkpoints."),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(420, 32),
        };
        column.AddChild(scope);
        _name = new LineEdit
        {
            Name = "CheckpointName", MaxLength = 48,
            PlaceholderText = Text("Nombre del punto de vuelo", "Checkpoint name"),
        };
        column.AddChild(_name);
        _save = ButtonFor("CheckpointSave", Text("Crear punto", "Create checkpoint"), () =>
        {
            if (IsOpen && _armed is null && !_save.Disabled)
            {
                CaptureRequested?.Invoke(_name.Text);
            }
        });
        column.AddChild(_save);
        _items = new ItemList
        {
            Name = "CheckpointList", CustomMinimumSize = new Vector2(0, 154),
        };
        column.AddChild(_items);
        _restore = ButtonFor("CheckpointRequestRestore", Text("Restaurar selección…", "Restore selected…"), ArmRestore);
        column.AddChild(_restore);
        _confirmText = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 46),
        };
        column.AddChild(_confirmText);
        _actions = new HBoxContainer();
        column.AddChild(_actions);
        _cancel = ButtonFor("CheckpointCancel", Text("Cancelar", "Cancel"), ResetConfirmation);
        _actions.AddChild(_cancel);
        _actions.AddChild(ButtonFor("CheckpointConfirm", Text("Sí, restaurar", "Yes, restore"), ConfirmRestore));
        _status = new Label
        {
            Name = "CheckpointStatus", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 48),
        };
        column.AddChild(_status);
        column.AddChild(ButtonFor("CheckpointBack", Text("Volver a pausa", "Back to pause"), () =>
        {
            if (IsOpen)
            {
                Close();
                Closed?.Invoke();
            }
        }));

        _name.TextChanged += _ => RefreshButtons();
        _items.ItemSelected += _ => RefreshButtons();
        ResetConfirmation();
    }

    internal void Open()
    {
        _status.Text = "";
        _name.Text = "";
        _items.Clear();
        _root.Show();
        ResetConfirmation();
        _name.GrabFocus();
    }

    internal void Close()
    {
        ResetConfirmation();
        _root.Hide();
    }

    internal void Report(string message) => _status.Text = message;

    internal void ListNames(IReadOnlyList<string> names)
    {
        _items.Clear();
        foreach (string name in names)
        {
            _items.AddItem(name);
        }
        RefreshButtons();
    }

    private void ArmRestore()
    {
        int[] selected = _items.GetSelectedItems();
        if (!IsOpen || _armed is not null || selected.Length != 1)
        {
            return;
        }

        string name = _items.GetItemText(selected[0]);
        _armed = name;
        _confirmText.Text = Text(
            $"¿Restaurar «{name}»? Se sustituirá el vuelo actual. No cambia la partida guardada ni los créditos.",
            $"Restore “{name}”? This replaces the current flight, not your regular save or credits.");
        _confirmText.Show();
        _actions.Show();
        RefreshButtons();
        // Enter acepta el botón enfocado; por defecto debe cancelar, no cargar.
        _cancel.GrabFocus();
    }

    private void ConfirmRestore()
    {
        if (!IsOpen || _armed is not string name)
        {
            return;
        }

        ResetConfirmation();
        RestoreConfirmed?.Invoke(name);
    }

    private void ResetConfirmation()
    {
        _armed = null;
        _confirmText.Hide();
        _actions.Hide();
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        _save.Disabled = _armed is not null || string.IsNullOrWhiteSpace(_name.Text);
        _restore.Disabled = _armed is not null || _items.GetSelectedItems().Length != 1;
    }

    private static Button ButtonFor(string name, string text, Action onPressed)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 31) };
        button.Pressed += onPressed;
        return button;
    }
}
