using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private Panel _editorUtility = null!;
    private VBoxContainer _utilityItems = null!, _utilityHelp = null!;
    private Label _utilityTitle = null!, _helpTitle = null!, _helpMouse = null!, _helpBuild = null!, _helpFiles = null!, _helpGroup = null!;
    private Button _utilityDetails = null!, _utilityShortcuts = null!, _utilityUpgrades = null!, _utilityPlans = null!, _utilityBack = null!;
    private readonly Dictionary<PartCategory, Label> _editorCategoryLabels = new();
    private int _visibleStageRows = 2;

    private void BuildEditorUtility()
    {
        _editorUtility = new Panel
        {
            Name = "EditorUtilityMenu",
            Visible = false,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _editorUtility.AddThemeStyleboxOverride("panel", _editorDetails.GetThemeStylebox("panel"));
        AddChild(_editorUtility);
        _utilityItems = UtilityStack();
        _utilityTitle = UtilityLabel(_utilityItems, "MenuTitle");
        _utilityDetails = UtilityAction(_utilityItems, "MenuDesign", () => ToggleEditorDetails(false));
        _utilityShortcuts = UtilityAction(_utilityItems, "MenuShortcuts", () => SetEditorUtilityHelp(true));
        _utilityUpgrades = UtilityAction(_utilityItems, "MenuUpgrades", () =>
        {
            CloseEditorUtility();
            if (!_shop.IsOpen)
                _shop.Toggle();
            UpdateStatus();
            QueueRedraw();
        });
        _utilityPlans = UtilityAction(_utilityItems, "MenuNamedPlans", ShowNamedPlans);
        _utilityHelp = UtilityStack();
        _utilityHelp.Visible = false;
        _helpTitle = UtilityLabel(_utilityHelp, "HelpTitle");
        _helpMouse = UtilityLabel(_utilityHelp, "HelpMouse");
        _helpBuild = UtilityLabel(_utilityHelp, "HelpBuild");
        _helpFiles = UtilityLabel(_utilityHelp, "HelpFiles");
        _helpGroup = UtilityLabel(_utilityHelp, "HelpGroup");
        _utilityBack = UtilityAction(_utilityHelp, "MenuBack", () => SetEditorUtilityHelp(false));
        RefreshEditorUtilityText();
    }

    private VBoxContainer UtilityStack()
    {
        var stack = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _editorUtility.AddChild(stack);
        stack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        stack.OffsetLeft = stack.OffsetTop = 7;
        stack.OffsetRight = stack.OffsetBottom = -7;
        stack.AddThemeConstantOverride("separation", 3);
        return stack;
    }

    private static Label UtilityLabel(VBoxContainer parent, string name)
    {
        var label = DeckReadout();
        label.Name = name;
        label.AddThemeFontSizeOverride("font_size", 13);
        parent.AddChild(label);
        return label;
    }

    private static Button UtilityAction(BoxContainer parent, string name, System.Action action)
    {
        var button = new Button
        {
            Name = name,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = new Vector2(0, 27),
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    private void ToggleEditorUtility()
    {
        if (_shop.IsOpen)
            return;
        bool open = !_editorUtility.Visible;
        _editorDetails.Hide();
        _editorReview.Hide();
        _editorUtility.Visible = open;
        SetEditorUtilityHelp(false);
    }

    private void SetEditorUtilityHelp(bool help)
    {
        _utilityItems.Visible = !help;
        _utilityHelp.Visible = help;
        LayoutEditorUtility();
    }

    private void CloseEditorUtility() => _editorUtility.Hide();

    private void LayoutEditorUtility()
    {
        if (_editorUtility is null)
            return;
        float screenWidth = GetViewportRect().Size.X;
        float gridRight = Origin.X + (float)(GridHalfWidth * PixelsPerUnit);
        float width = Mathf.Clamp(screenWidth - gridRight - 20, 138, 248);
        _editorUtility.Position = new Vector2(screenWidth - width - 12, _editorDeck.Position.Y + _editorDeck.Size.Y + 8);
        _editorUtility.Size = new Vector2(width, _utilityHelp.Visible ? 235 : 152);
    }

    private void LayoutEditorPalette()
    {
        float height = Mathf.Max(96, GetViewportRect().Size.Y - 80);
        _paletteScroll.CustomMinimumSize = _paletteScroll.Size = new Vector2(240, height);
    }

    private void RefreshEditorUtilityText()
    {
        _editorStages.AccessibilityName = _editorStages.TooltipText = DeckText("Ver etapas", "View stages");
        _editorMenu.AccessibilityName = _editorMenu.TooltipText = DeckText("Menú del editor", "Editor menu");
        _utilityTitle.Text = DeckText("Editor", "Editor");
        _utilityDetails.Text = DeckText("Datos del diseño", "Design details");
        _utilityShortcuts.Text = _helpTitle.Text = DeckText("Atajos", "Controls");
        _utilityUpgrades.Text = DeckText("Mejoras", "Upgrades");
        _utilityPlans.Text = DeckText("Mis planos", "My blueprints");
        _helpMouse.Text = DeckText("Clic izquierdo: colocar; derecho: quitar.", "Left click: place; right click: remove.");
        _helpBuild.Text = DeckText("R: girar. X: simetría. F7: mejoras.", "R: rotate. X: symmetry. F7: upgrades.");
        _helpFiles.Text = DeckText("F5: guardar. F9: abrir. Ctrl+Z/Y: deshacer/rehacer.", "F5: save. F9: open. Ctrl+Z/Y: undo/redo.");
        _helpGroup.Text = DeckText("Ctrl + clic: seleccionar. Ctrl+C/V: copiar/pegar grupo.", "Ctrl + click: select. Ctrl+C/V: copy/paste group.");
        _utilityBack.Text = DeckText("Volver", "Back");
    }

    private string EditorCategory(PartCategory category) => category switch
    {
        PartCategory.Command => DeckText("Mando", "Command"),
        PartCategory.FuelTank => DeckText("Combustible", "Fuel tanks"),
        PartCategory.Engine => DeckText("Motores", "Engines"),
        PartCategory.Structural => DeckText("Estructura", "Structure"),
        PartCategory.Aerodynamic => DeckText("Aerodinámica", "Aerodynamics"),
        PartCategory.Utility => DeckText("Utilidades", "Utility"),
        PartCategory.Separator => DeckText("Separadores", "Separators"),
        PartCategory.Docking => DeckText("Acoplamiento", "Docking"),
        PartCategory.Rcs => DeckText("Control RCS", "RCS controls"),
        _ => category.ToString(),
    };

    private bool EditorMenuFits()
        => _editorUtility.Visible && !_editorDetails.Visible && !_editorReview.Visible
           && GetViewportRect().Encloses(_editorUtility.GetGlobalRect())
           && _editorUtility.Position.X > Origin.X + (float)(GridHalfWidth * PixelsPerUnit);

    private bool EditorPaletteFits()
        => GetViewportRect().Encloses(_paletteScroll.GetGlobalRect())
           && _editorCategoryLabels.All(pair => pair.Value.Text == EditorCategory(pair.Key))
           && _editorPartLabels.All(pair => pair.Key.Text == EditorPalettePartName(pair.Value));
}
