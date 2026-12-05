using System;
using System.Globalization;
using Godot;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Hud
{
    internal readonly record struct MapNodeEditorChoice(bool CanCreate, bool CanEdit);
    private Func<MapNodeEditorChoice>? _readMapNodeEditor;
    private Func<KeyAction, bool>? _useMapNodeAction;
    private Func<(double Tangential, double Radial)>? _readMapNodeIntent;
    private Button _mapNodeCreate = null!, _mapNodeEdit = null!, _mapNodeRemove = null!;
    private VBoxContainer _mapNodeEditor = null!;
    private Label _mapNodeTangent = null!, _mapNodeRadial = null!, _mapNodeHeading = null!;
    private readonly Button[] _mapNodeSteps = new Button[4];
    private bool _mapNodeEditing;

    internal void ConnectMapNodeControls(Func<MapNodeEditorChoice> read, Func<KeyAction, bool> use,
        Func<(double Tangential, double Radial)> intent)
        => (_readMapNodeEditor, _useMapNodeAction, _readMapNodeIntent) = (read, use, intent);

    private void BuildMapNodeCreate(Container parent)
    {
        _mapNodeCreate = MapButton(parent, "MapNodeCreate", () =>
        {
            if (_useMapNodeAction?.Invoke(KeyAction.NodeCreate) != true) return;
            _mapMenuOpen = false;
            _mapDetailsOpen = false;
            _pickedMapNode = Node;
            _mapNodeExpanded = false;
            _mapNodeEditing = true;
        });
        _mapNodeCreate.Visible = false;
    }

    private void RefreshMapNodeCreate(MapHudView view, bool es)
    {
        _mapNodeCreate.Visible = view == MapHudView.Orbital && _readMapNodeEditor?.Invoke().CanCreate == true;
        _mapNodeCreate.Text = es ? "Crear nodo" : "Create node";
        _mapNodeCreate.TooltipText = es
            ? "Coloca un plan vacío en el próximo punto más alto. No ejecuta nada."
            : "Place an empty plan at the next highest point. Does not execute it.";
    }

    private void InstallMapNodeEditor(Container header, VBoxContainer parent)
    {
        _mapNodeEdit = MapButton(header, "MapNodeEdit", () =>
        {
            if (_readMapNodeEditor?.Invoke().CanEdit != true) return;
            _mapNodeEditing = !_mapNodeEditing;
            if (_mapNodeEditing) _mapNodeExpanded = false;
        });
        _mapNodeEdit.Visible = false;
        _mapNodeEditor = new VBoxContainer { Name = "MapNodeEditor", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _mapNodeEditor.AddThemeConstantOverride("separation", 3);
        parent.AddChild(_mapNodeEditor);
        _mapNodeTangent = BuildAxis("Tangential", 0, KeyAction.NodeProgradeDown, KeyAction.NodeProgradeUp);
        _mapNodeRadial = BuildAxis("Radial", 2, KeyAction.NodeRadialDown, KeyAction.NodeRadialUp);
        _mapNodeHeading = MapLabel("MapNodeHeading");
        _mapNodeHeading.AddThemeFontSizeOverride("font_size", 12);
        _mapNodeEditor.AddChild(_mapNodeHeading);
        _mapNodeRemove = MapButton(_mapNodeEditor, "MapNodeRemove", () =>
        {
            if (_useMapNodeAction?.Invoke(KeyAction.NodeClear) == true)
                _mapNodeEditing = false;
        });

        Label BuildAxis(string name, int index, KeyAction lower, KeyAction raise)
        {
            var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _mapNodeEditor.AddChild(row);
            _mapNodeSteps[index] = MapStepButton(row, $"MapNode{name}Down", "−", () => _useMapNodeAction?.Invoke(lower));
            Label value = MapLabel($"MapNode{name}Value");
            value.AddThemeFontSizeOverride("font_size", 13);
            value.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(value);
            _mapNodeSteps[index + 1] = MapStepButton(row, $"MapNode{name}Up", "+", () => _useMapNodeAction?.Invoke(raise));
            return value;
        }
    }

    private void RefreshMapNodeEditor(bool es, CultureInfo culture)
    {
        bool canEdit = _readMapNodeEditor?.Invoke().CanEdit == true;
        _mapNodeEdit.Visible = canEdit;
        _mapNodeEdit.Text = _mapNodeEditing ? (es ? "Listo" : "Done") : (es ? "Editar" : "Edit");
        _mapNodeEditor.Visible = canEdit && _mapNodeEditing;
        if (!_mapNodeEditor.Visible) return;

        var intent = _readMapNodeIntent?.Invoke() ?? default;
        string Signed(double value) => value.ToString("+0.#;−0.#;0", culture);
        _mapNodeTangent.Text = (es ? "Avance" : "Along track") + $" {Signed(intent.Tangential)} m/s";
        _mapNodeRadial.Text = (es ? "Radial" : "Radial") + $" {Signed(intent.Radial)} m/s";
        _mapNodeSteps[0].TooltipText = es ? "−50 m/s contra el avance" : "−50 m/s along track";
        _mapNodeSteps[1].TooltipText = es ? "+50 m/s en el sentido del avance" : "+50 m/s along track";
        _mapNodeSteps[2].TooltipText = es ? "−25 m/s hacia el cuerpo" : "−25 m/s toward the body";
        _mapNodeSteps[3].TooltipText = es ? "+25 m/s hacia fuera del cuerpo" : "+25 m/s away from the body";
        foreach (Button control in _mapNodeSteps)
            control.AccessibilityName = control.TooltipText;
        var node = Node!;
        string heading = node.TotalDeltaV > .001
            ? (((node.BurnDirection.AngleRadians * 180 / Math.PI) % 360 + 360) % 360).ToString("0.#", culture) + "°"
            : "—";
        _mapNodeHeading.Text = es ? $"Morro previsto {heading} · Solo planificación" : $"Planned nose {heading} · Plan only";
        _mapNodeHeading.TooltipText = es ? "Dirección del empuje con la escala del morro de Pilotar." : "Thrust direction on the same heading scale as Pilot.";
        _mapNodeRemove.Text = es ? "Quitar nodo" : "Remove node";
    }
}
