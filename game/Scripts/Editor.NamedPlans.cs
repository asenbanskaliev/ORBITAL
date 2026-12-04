using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Editor
{
    private ColorRect _namedPlansOverlay = null!;
    private Panel _namedPlansPanel = null!;
    private Label _namedPlansNotice = null!;
    private LineEdit _namedPlanName = null!;
    private ItemList _namedPlanItems = null!;
    private Button _namedPlanSave = null!, _namedPlanOpen = null!, _namedPlanClose = null!;
    private Control _namedPlanPreview = null!;
    private IReadOnlyList<NamedVesselDesign> _namedPlanEntries = Array.Empty<NamedVesselDesign>();
    private Guid? _namedPlanPending;
    private string? _namedPlansDirectoryOverride;

    private string NamedPlansDirectory => _namedPlansDirectoryOverride
        ?? Path.Combine(Path.GetDirectoryName(_designPath)!, "mis-planos");

    private void BuildNamedPlans()
    {
        _namedPlansOverlay = new ColorRect
        {
            Name = "NamedPlansOverlay",
            Color = new Color(.03f, .06f, .10f, .81f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            Visible = false,
            ZIndex = 100
        };
        AddChild(_namedPlansOverlay);
        _namedPlansOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _namedPlansPanel = new Panel { Name = "NamedPlansPanel", ClipContents = true };
        _namedPlansPanel.AddThemeStyleboxOverride("panel", _editorDetails.GetThemeStylebox("panel"));
        _namedPlansOverlay.AddChild(_namedPlansPanel);
        var stack = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _namedPlansPanel.AddChild(stack);
        stack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        stack.OffsetLeft = stack.OffsetTop = 13;
        stack.OffsetRight = stack.OffsetBottom = -13;
        stack.AddThemeConstantOverride("separation", 7);
        var title = UtilityLabel(stack, "PlansTitle");
        title.Text = DeckText("Mis planos", "My blueprints");
        title.AddThemeFontSizeOverride("font_size", 19);
        var hint = UtilityLabel(stack, "PlansHint");
        hint.Text = DeckText("Guardas el diseño, no la partida.", "Save a design, not the current flight.");

        var body = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        stack.AddChild(body);
        _namedPlanItems = new ItemList
        {
            Name = "PlansList",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 100),
            AllowReselect = true
        };
        _namedPlanItems.AccessibilityName = DeckText("Planos guardados", "Saved blueprints");
        _namedPlanItems.ItemSelected += _ => SelectNamedPlan();
        body.AddChild(_namedPlanItems);
        _namedPlanPreview = new Panel
        {
            Name = "PlansPreview",
            CustomMinimumSize = new Vector2(100, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipContents = true
        };
        _namedPlanPreview.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(.07f, .13f, .19f) });
        body.AddChild(_namedPlanPreview);
        _namedPlanPreview.Resized += DrawNamedPlanPreview;

        _namedPlansNotice = UtilityLabel(stack, "PlansNotice");
        _namedPlansNotice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _namedPlansNotice.CustomMinimumSize = new Vector2(0, 19);
        var saveRow = new HBoxContainer();
        stack.AddChild(saveRow);
        _namedPlanName = new LineEdit
        {
            Name = "PlansName",
            PlaceholderText = DeckText("Nombre del plano", "Blueprint name"),
            TooltipText = DeckText("Entre 1 y 48 caracteres, sin saltos de línea.", "1 to 48 characters, without line breaks."),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _namedPlanName.AccessibilityName = _namedPlanName.PlaceholderText;
        _namedPlanName.TextChanged += _ => UpdateNamedPlanButtons();
        saveRow.AddChild(_namedPlanName);
        _namedPlanSave = UtilityAction(saveRow, "PlansSave", SaveNamedPlan);
        _namedPlanSave.Text = DeckText("Guardar como…", "Save as…");

        var actionRow = new HBoxContainer();
        stack.AddChild(actionRow);
        _namedPlanOpen = UtilityAction(actionRow, "PlansOpen", OpenNamedPlan);
        _namedPlanClose = UtilityAction(actionRow, "PlansClose", CancelNamedPlan);
        GetViewport().SizeChanged += LayoutNamedPlans;
        LayoutNamedPlans();
    }

    private void LayoutNamedPlans()
    {
        Vector2 view = GetViewportRect().Size;
        _namedPlansPanel.Size = new Vector2(Mathf.Min(view.X - 30, 530), Mathf.Min(view.Y - 30, 390));
        _namedPlansPanel.Position = (view - _namedPlansPanel.Size) * .5f;
        DrawNamedPlanPreview();
    }

    private void ShowNamedPlans()
    {
        CloseEditorUtility();
        _editorDetails.Hide();
        _editorReview.Hide();
        _namedPlanPending = null;
        _namedPlanName.Text = string.Empty;
        _namedPlansOverlay.Show();
        RefreshNamedPlans();
        _namedPlanName.GrabFocus();
    }

    private void RefreshNamedPlans(Guid? prefer = null)
    {
        _namedPlanItems.Clear();
        _namedPlanEntries = Array.Empty<NamedVesselDesign>();
        try
        {
            var result = NamedVesselDesignStore.List(NamedPlansDirectory);
            _namedPlanEntries = result.Entries;
            var repeated = _namedPlanEntries.GroupBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            foreach (var plan in _namedPlanEntries)
            {
                string extra = repeated[plan.Name] > 1 ? $" [{plan.Id.ToString("N")[..6]}]" : "";
                _namedPlanItems.AddItem($"{plan.Name}{extra}  ·  {plan.PartCount} {DeckText("piezas", "parts")}");
            }
            if (_namedPlanEntries.Count > 0)
            {
                int index = prefer.HasValue
                    ? _namedPlanEntries.ToList().FindIndex(v => v.Id == prefer.Value) : 0;
                _namedPlanItems.Select(Math.Max(0, index));
            }
            _namedPlansNotice.Text = result.UnreadableCount > 0
                ? DeckText("Hay planos no legibles o recuperados desde su respaldo.", "Some blueprints are unreadable or recovered from backup.")
                : _namedPlanEntries.Count == 0
                    ? DeckText("Aún no tienes planos guardados con nombre.", "No named blueprints yet.") : string.Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _namedPlansNotice.Text = DeckText("No se pudo leer la biblioteca.", "The library could not be read.");
        }
        DrawNamedPlanPreview();
        UpdateNamedPlanButtons();
    }

    private NamedVesselDesign? SelectedNamedPlan()
    {
        int[] selected = _namedPlanItems.GetSelectedItems();
        return selected.Length == 1 && selected[0] < _namedPlanEntries.Count
            ? _namedPlanEntries[selected[0]] : null;
    }

    private void SelectNamedPlan()
    {
        if (_namedPlanPending is not null)
        {
            _namedPlanPending = null;
            _namedPlansNotice.Text = string.Empty;
        }
        DrawNamedPlanPreview();
        UpdateNamedPlanButtons();
    }

    private void UpdateNamedPlanButtons()
    {
        bool confirming = _namedPlanPending is not null;
        _namedPlanSave.Disabled = confirming || _vessel.Parts.Count == 0
            || !NamedVesselDesignStore.IsValidName(_namedPlanName.Text);
        _namedPlanOpen.Disabled = SelectedNamedPlan() is null;
        _namedPlanOpen.Text = confirming ? DeckText("Descartar y abrir", "Discard and open") : DeckText("Abrir copia", "Open copy");
        _namedPlanClose.Text = confirming ? DeckText("Cancelar", "Cancel") : DeckText("Cerrar", "Close");
    }

    private void SaveNamedPlan()
    {
        if (_namedPlanSave.Disabled)
            return;
        try
        {
            var plan = NamedVesselDesignStore.SaveCopy(NamedPlansDirectory, _namedPlanName.Text, _vessel);
            _namedPlanName.Text = string.Empty;
            RefreshNamedPlans(plan.Id);
            if (_namedPlansNotice.Text.Length == 0)
                _namedPlansNotice.Text = DeckText("Copia guardada. El borrador sigue igual.", "Copy saved. The draft is unchanged.");
        }
        catch (Exception error) when (error is ArgumentException or DesignException or IOException or UnauthorizedAccessException)
        {
            _namedPlansNotice.Text = DeckText("No se pudo guardar la copia.", "The copy could not be saved.");
        }
    }

    private void OpenNamedPlan()
    {
        if (SelectedNamedPlan() is not NamedVesselDesign plan)
            return;
        if (_vessel.Parts.Count > 0 && _namedPlanPending != plan.Id)
        {
            _namedPlanPending = plan.Id;
            _namedPlansNotice.Text = DeckText("Se reemplazará la edición actual, no el borrador guardado.",
                                             "This replaces the current edit, not the saved draft.");
            UpdateNamedPlanButtons();
            return;
        }
        try
        {
            _vessel = NamedVesselDesignStore.OpenCopy(NamedPlansDirectory, plan.Id);
            _namedPlanPending = null;
            _buildTutorial = BuildTutorial.Create();
            _namedPlansOverlay.Hide();
            _notice = DeckText("Copia abierta para editar.", "Copy opened for editing.");
            UpdateStatus(allowTutorialRecord: false);
            QueueRedraw();
        }
        catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
        {
            _namedPlanPending = null;
            _namedPlansNotice.Text = DeckText("No se pudo abrir este plano.", "This blueprint could not be opened.");
            UpdateNamedPlanButtons();
        }
    }

    private void CancelNamedPlan()
    {
        if (_namedPlanPending is not null)
        {
            _namedPlanPending = null;
            _namedPlansNotice.Text = string.Empty;
            UpdateNamedPlanButtons();
            return;
        }
        _namedPlansOverlay.Hide();
        _editorMenu.GrabFocus();
    }

    private void DrawNamedPlanPreview()
    {
        foreach (Node old in _namedPlanPreview.GetChildren())
        {
            _namedPlanPreview.RemoveChild(old);
            old.QueueFree();
        }
        if (!_namedPlansOverlay.Visible || SelectedNamedPlan() is not NamedVesselDesign plan)
            return;
        try
        {
            var vessel = NamedVesselDesignStore.OpenCopy(NamedPlansDirectory, plan.Id);
            var boxes = vessel.Parts.Select(GridRect.Of).ToArray();
            if (boxes.Length == 0)
                return;
            double left = boxes.Min(b => b.MinX), right = boxes.Max(b => b.MaxX);
            double low = boxes.Min(b => b.MinY), high = boxes.Max(b => b.MaxY);
            Vector2 space = _namedPlanPreview.Size;
            if (space.X <= 16 || space.Y <= 16 || right <= left || high <= low)
                return;
            double scale = Math.Min((space.X - 16) / (right - left), (space.Y - 16) / (high - low));
            double x0 = (space.X - (right - left) * scale) / 2;
            double y0 = (space.Y - (high - low) * scale) / 2;
            foreach (GridRect b in boxes.Take(160))
            {
                _namedPlanPreview.AddChild(new ColorRect
                {
                    Color = new Color(.47f, .75f, .81f),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Position = new Vector2((float)(x0 + (b.MinX - left) * scale),
                                           (float)(y0 + (high - b.MaxY) * scale)),
                    Size = new Vector2((float)Math.Max(0, (b.MaxX - b.MinX) * scale - 1),
                                       (float)Math.Max(0, (b.MaxY - b.MinY) * scale - 1))
                });
            }
        }
        catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
        {
            // Si el archivo cambió externamente, la acción Abrir explica el error.
        }
    }
}
