using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Hud
{
    private Button _mapBlueprintsButton = null!, _mapBlueprintsClose = null!;
    private ColorRect _mapBlueprintsOverlay = null!;
    private Panel _mapBlueprintsPanel = null!, _mapBlueprintsPreview = null!;
    private ItemList _mapBlueprintsList = null!;
    private Label _mapBlueprintsTitle = null!, _mapBlueprintsHint = null!, _mapBlueprintsNotice = null!;
    private IReadOnlyList<NamedVesselDesign> _mapBlueprints = Array.Empty<NamedVesselDesign>();
    private PlanPreview.Piece[] _mapBlueprintsDrawing = Array.Empty<PlanPreview.Piece>();
    private static string BlueprintDirectory => Path.Combine(GameFlow.UserDataDir, "mis-planos");
    private static bool BlueprintSpanish => Localization.Current != Language.English;

    private void BuildMapNamedPlans(Container options)
    {
        _mapBlueprintsButton = MapButton(options, "MapBlueprints", ShowMapNamedPlans);
        RefreshMapNamedPlansText(BlueprintSpanish);
        _mapBlueprintsOverlay = new ColorRect
        {
            Name = "MapBlueprintsOverlay", Color = Colors.Transparent,
            MouseFilter = Control.MouseFilterEnum.Stop, Visible = false, ZIndex = 105
        };
        AddChild(_mapBlueprintsOverlay);
        _mapBlueprintsOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _mapBlueprintsPanel = new Panel { Name = "MapBlueprintsPanel", ClipContents = true };
        _mapBlueprintsPanel.AddThemeStyleboxOverride("panel", MapSurface(new Color(.07f, .113f, .17f, .99f)));
        _mapBlueprintsOverlay.AddChild(_mapBlueprintsPanel);
        var stack = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _mapBlueprintsPanel.AddChild(stack);
        stack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        stack.OffsetLeft = stack.OffsetTop = 13;
        stack.OffsetRight = stack.OffsetBottom = -13;
        stack.AddThemeConstantOverride("separation", 7);
        _mapBlueprintsTitle = new Label { Name = "MapBlueprintsTitle" };
        _mapBlueprintsTitle.AddThemeFontSizeOverride("font_size", 19);
        stack.AddChild(_mapBlueprintsTitle);
        _mapBlueprintsHint = new Label { Name = "MapBlueprintsHint", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        stack.AddChild(_mapBlueprintsHint);
        var body = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        stack.AddChild(body);
        _mapBlueprintsList = new ItemList
        {
            Name = "MapBlueprintsList", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AllowReselect = true
        };
        body.AddChild(_mapBlueprintsList);
        _mapBlueprintsList.ItemSelected += index => SelectMapBlueprint((int)index);
        _mapBlueprintsPreview = new Panel
        {
            Name = "MapBlueprintsPreview", CustomMinimumSize = new Vector2(158, 0), ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _mapBlueprintsPreview.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(.07f, .13f, .19f) });
        body.AddChild(_mapBlueprintsPreview);
        _mapBlueprintsPreview.Resized += _mapBlueprintsPreview.QueueRedraw;
        _mapBlueprintsPreview.Draw += () => PlanPreview.Draw(_mapBlueprintsPreview, _mapBlueprintsDrawing);
        _mapBlueprintsNotice = new Label { Name = "MapBlueprintsNotice", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        stack.AddChild(_mapBlueprintsNotice);
        var actions = new HBoxContainer();
        stack.AddChild(actions);
        _mapBlueprintsClose = MapButton(actions, "MapBlueprintsClose", () =>
        {
            HideMapNamedPlans();
            _compactMapOptions.GrabFocus();
        });
        GetViewport().SizeChanged += LayoutMapNamedPlans;
        LayoutMapNamedPlans();
    }

    private void RefreshMapNamedPlansText(bool es)
    {
        _mapBlueprintsButton.Text = es ? "Mis planos" : "My blueprints";
        _mapBlueprintsButton.TooltipText = es ? "Consultar los diseños guardados" : "View saved designs";
    }

    private void LayoutMapNamedPlans()
    {
        Vector2 view = GetViewport().GetVisibleRect().Size;
        // El bloqueo de entrada es transparente. La franja superior del mapa
        // conserva legibles sus lecturas y avisos críticos mientras se consulta.
        const float safeTop = 118;
        _mapBlueprintsPanel.Size = new Vector2(Mathf.Max(1, Mathf.Min(view.X - 24, 530)),
            Mathf.Max(1, Mathf.Min(view.Y - safeTop - 12, 340)));
        _mapBlueprintsPanel.Position = new Vector2((view.X - _mapBlueprintsPanel.Size.X) * .5f,
            Mathf.Max(safeTop, (view.Y - _mapBlueprintsPanel.Size.Y) * .5f));
        _mapBlueprintsPreview.QueueRedraw();
    }

    private void ShowMapNamedPlans()
    {
        if (!_mapHudActive) return;
        bool es = BlueprintSpanish;
        _mapMenuOpen = _mapDetailsOpen = false;
        _compactMapMenu.Hide();
        _mapBlueprintsTitle.Text = _mapBlueprintsButton.Text;
        _mapBlueprintsHint.Text = es ? "Solo consulta. Tu nave sigue en vuelo." : "View only. Your vessel stays in flight.";
        _mapBlueprintsClose.Text = es ? "Volver al mapa" : "Back to map";
        _mapBlueprintsList.AccessibilityName = es ? "Planos guardados" : "Saved blueprints";
        _mapBlueprintsNotice.Text = string.Empty;
        _mapBlueprintsList.Clear();
        _mapBlueprints = Array.Empty<NamedVesselDesign>();
        _mapBlueprintsDrawing = Array.Empty<PlanPreview.Piece>();
        try
        {
            // Nunca usar Abrir copia: puede restaurar una copia de seguridad.
            var result = NamedVesselDesignStore.List(BlueprintDirectory);
            _mapBlueprints = result.Entries;
            var repeated = _mapBlueprints.GroupBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var copies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var plan in _mapBlueprints)
            {
                int count = copies.GetValueOrDefault(plan.Name) + 1;
                copies[plan.Name] = count;
                string extra = repeated[plan.Name] > 1 ? $" · {(es ? "Copia" : "Copy")} {count}/{repeated[plan.Name]}" : "";
                string parts = plan.PartCount == 1 ? (es ? "pieza" : "part") : (es ? "piezas" : "parts");
                int item = _mapBlueprintsList.AddItem($"{plan.Name}{extra}  ·  {plan.PartCount} {parts}");
                _mapBlueprintsList.SetItemTooltip(item, $"{plan.Name}{extra}\n{plan.PartCount} {parts}");
            }
            if (_mapBlueprints.Count > 0)
            {
                _mapBlueprintsList.Select(0);
                SelectMapBlueprint(0);
            }
            if (result.UnreadableCount > 0)
                _mapBlueprintsNotice.Text = es ? "Algunos planos no se pueden leer." : "Some blueprints could not be read.";
            else if (_mapBlueprints.Count == 0)
                _mapBlueprintsNotice.Text = es ? "Aún no tienes planos. Guárdalos desde el editor." : "No blueprints yet. Save designs from the editor.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _mapBlueprintsNotice.Text = es ? "No se pudo consultar la biblioteca." : "The library could not be read.";
        }
        // El índice de dibujo no cambia el orden del ratón entre controles hermanos.
        // La consulta debe recibir el clic antes que los botones de los cuerpos.
        MoveChild(_mapBlueprintsOverlay, -1);
        _mapBlueprintsOverlay.Show();
        _mapBlueprintsPreview.QueueRedraw();
        if (_mapBlueprints.Count == 0)
            _mapBlueprintsClose.GrabFocus();
        else
            _mapBlueprintsList.GrabFocus();
    }

    private void SelectMapBlueprint(int index)
    {
        if (index < 0 || index >= _mapBlueprints.Count)
            return;
        try
        {
            _mapBlueprintsDrawing = PlanPreview.Load(NamedVesselDesignStore.OpenPreview(BlueprintDirectory, _mapBlueprints[index].Id));
            _mapBlueprintsPreview.TooltipText = "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DesignException)
        {
            _mapBlueprintsDrawing = Array.Empty<PlanPreview.Piece>();
            _mapBlueprintsPreview.TooltipText = BlueprintSpanish ? "Miniatura no disponible." : "Preview unavailable.";
        }
        _mapBlueprintsPreview.QueueRedraw();
    }

    private void HideMapNamedPlans()
    {
        if (_mapBlueprintsOverlay is { Visible: true })
            _mapBlueprintsOverlay.Hide();
    }

    internal bool MapNamedPlansVisible => _mapBlueprintsOverlay is { Visible: true };

    internal bool ConsumeMapNamedPlanInput(InputEvent input)
    {
        if (_mapBlueprintsOverlay is not { Visible: true }) return false;
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            HideMapNamedPlans();
            _compactMapOptions.GrabFocus();
        }
        GetViewport().SetInputAsHandled();
        return true;
    }
}
