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
    private Button _namedPlanSave = null!, _namedPlanSaveGroup = null!, _namedPlanCopyGroup = null!, _namedPlanOpen = null!, _namedPlanClose = null!;
    private Button _namedPlanImport = null!, _namedPlanExport = null!;
    private Panel _namedPlanPreview = null!;
    private readonly Dictionary<Guid, PlanPreviewPiece[]> _planPreviewCache = new();
    private PlanPreviewPiece[] _planPreviewPieces = Array.Empty<PlanPreviewPiece>();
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
            CustomMinimumSize = new Vector2(174, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipContents = true
        };
        _namedPlanPreview.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(.07f, .13f, .19f) });
        body.AddChild(_namedPlanPreview);
        _namedPlanPreview.Resized += _namedPlanPreview.QueueRedraw;
        _namedPlanPreview.Draw += DrawNamedPlanPreview;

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
        _namedPlanSaveGroup = UtilityAction(saveRow, "PlansSaveGroup", SaveNamedGroup);
        _namedPlanSaveGroup.Text = DeckText("Guardar grupo", "Save group");
        _namedPlanSaveGroup.TooltipText = DeckText("Solo las piezas seleccionadas con Ctrl + clic.", "Only the parts selected with Ctrl + click.");

        var actionRow = new HBoxContainer();
        stack.AddChild(actionRow);
        _namedPlanOpen = UtilityAction(actionRow, "PlansOpen", OpenNamedPlan);
        _namedPlanCopyGroup = UtilityAction(actionRow, "PlansCopyGroup", CopyNamedGroup);
        _namedPlanCopyGroup.Text = DeckText("Copiar bloque", "Copy block");
        _namedPlanCopyGroup.TooltipText = DeckText("Prepara el plano para pegarlo con Ctrl+V sin sustituir el borrador.", "Prepare the blueprint for Ctrl+V without replacing the draft.");
        var transferRow = new HBoxContainer();
        stack.AddChild(transferRow);
        _namedPlanImport = UtilityAction(transferRow, "PlansImport", () => ChoosePlanFile(false));
        _namedPlanImport.Text = DeckText("Importar", "Import");
        _namedPlanExport = UtilityAction(transferRow, "PlansExport", () => ChoosePlanFile(true));
        _namedPlanExport.Text = DeckText("Exportar", "Export");
        _namedPlanClose = UtilityAction(actionRow, "PlansClose", CancelNamedPlan);
        GetViewport().SizeChanged += LayoutNamedPlans;
        LayoutNamedPlans();
    }

    private void LayoutNamedPlans()
    {
        Vector2 view = GetViewportRect().Size;
        _namedPlansOverlay.Size = view;
        _namedPlansPanel.Size = new Vector2(Mathf.Min(view.X - 30, 530), Mathf.Min(view.Y - 30, 390));
        _namedPlansPanel.Position = (view - _namedPlansPanel.Size) * .5f;
        _namedPlanPreview.QueueRedraw();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse pointer && pointer.Position.IsFinite())
            _placementCursor = pointer.Position;
        if (_namedPlansOverlay is not { Visible: true })
            return;

        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            CancelNamedPlan();
            GetViewport().SetInputAsHandled();
            return;
        }

        // _UnhandledInput llega después de la GUI: no puede evitar que un
        // botón del editor procese una pulsación bajo el fondo del modal.
        if (@event is InputEventMouseButton { Pressed: true } mouse)
        {
            Vector2 point = _namedPlansPanel.GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
            if (!new Rect2(Vector2.Zero, _namedPlansPanel.Size).HasPoint(point))
                GetViewport().SetInputAsHandled();
        }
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
        _planPreviewCache.Clear();
        _namedPlanEntries = Array.Empty<NamedVesselDesign>();
        try
        {
            var result = NamedVesselDesignStore.List(NamedPlansDirectory);
            _namedPlanEntries = result.Entries;
            var repeated = _namedPlanEntries.GroupBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var copies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var plan in _namedPlanEntries)
            {
                int count = copies.GetValueOrDefault(plan.Name) + 1;
                copies[plan.Name] = count;
                string extra = repeated[plan.Name] > 1
                    ? $" · {DeckText("Copia", "Copy")} {count}/{repeated[plan.Name]}" : "";
                string parts = plan.PartCount == 1 ? DeckText("pieza", "part") : DeckText("piezas", "parts");
                int item = _namedPlanItems.AddItem($"{plan.Name}{extra}  ·  {plan.PartCount} {parts}");
                _namedPlanItems.SetItemTooltip(item, $"{plan.Name}{extra}\n{plan.PartCount} {parts}");
            }
            if (_namedPlanEntries.Count > 0)
            {
                int index = prefer.HasValue
                    ? _namedPlanEntries.ToList().FindIndex(v => v.Id == prefer.Value) : 0;
                _namedPlanItems.Select(Math.Max(0, index));
            }
            _namedPlansNotice.Text = result.UnreadableCount > 0
                ? DeckText("Hay planos que no se han podido leer.", "Some blueprints could not be read.")
                : _namedPlanEntries.Count == 0
                    ? DeckText("Aún no tienes planos guardados con nombre.", "No named blueprints yet.") : string.Empty;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _namedPlansNotice.Text = DeckText("No se pudo leer la biblioteca.", "The library could not be read.");
        }
        LoadNamedPlanPreview();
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
        LoadNamedPlanPreview();
        UpdateNamedPlanButtons();
    }

    private void UpdateNamedPlanButtons()
    {
        bool confirming = _namedPlanPending is not null;
        _namedPlanSave.Disabled = confirming || _vessel.Parts.Count == 0
            || !NamedVesselDesignStore.IsValidName(_namedPlanName.Text);
        RefreshGroupSelection();
        _namedPlanSaveGroup.Disabled = confirming || _groupSelection.Count == 0 || _groupSelection.Count > DesignClipboard.MaxParts
            || !NamedVesselDesignStore.IsValidName(_namedPlanName.Text);
        _namedPlanCopyGroup.Disabled = confirming || SelectedNamedPlan() is not { PartCount: > 0 and <= DesignClipboard.MaxParts };
        _namedPlanOpen.Disabled = SelectedNamedPlan() is null;
        _namedPlanImport.Disabled = confirming;
        _namedPlanExport.Disabled = confirming || SelectedNamedPlan() is null;
        _namedPlanOpen.Text = confirming ? DeckText("Descartar y abrir", "Discard and open") : DeckText("Abrir copia", "Open copy");
        _namedPlanClose.Text = confirming ? DeckText("Cancelar", "Cancel") : DeckText("Cerrar", "Close");
    }

    private void ChoosePlanFile(bool export)
    {
        Guid? id = SelectedNamedPlan()?.Id;
        if (export && id is null) return;
        var dialog = new FileDialog
        {
            Access = FileDialog.AccessEnum.Filesystem,
            FileMode = export ? FileDialog.FileModeEnum.SaveFile : FileDialog.FileModeEnum.OpenFile,
            Title = export ? DeckText("Exportar a un archivo nuevo", "Export to a new file")
                : DeckText("Importar plano", "Import blueprint"),
            Exclusive = true, Transient = true,
        };
        dialog.AddFilter("*.json", "JSON");
        dialog.FileSelected += path =>
        {
            try
            {
                if (export)
                {
                    NamedVesselDesignStore.Export(NamedPlansDirectory, id!.Value, path);
                    _namedPlansNotice.Text = DeckText("Plano exportado.", "Blueprint exported.");
                }
                else
                {
                    var copy = NamedVesselDesignStore.Import(NamedPlansDirectory, path);
                    RefreshNamedPlans(copy.Id);
                    _namedPlansNotice.Text = DeckText("Plano importado; borrador intacto.", "Blueprint imported; draft unchanged.");
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or DesignException or ArgumentException)
            {
                _namedPlansNotice.Text = DeckText("No se pudo transferir el plano.", "Could not transfer blueprint.");
            }
            finally { dialog.QueueFree(); }
        };
        dialog.Canceled += dialog.QueueFree;
        dialog.CloseRequested += dialog.QueueFree;
        AddChild(dialog);
        dialog.PopupCenteredRatio(.8f);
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

    private void SaveNamedGroup()
    {
        if (_namedPlanSaveGroup.Disabled) return;
        try
        {
            var plan = NamedVesselDesignStore.SaveGroup(NamedPlansDirectory, _namedPlanName.Text, _vessel, _groupSelection);
            _namedPlanName.Text = string.Empty;
            RefreshNamedPlans(plan.Id);
            if (_namedPlansNotice.Text.Length == 0)
                _namedPlansNotice.Text = DeckText("Bloque guardado.", "Block saved.");
        }
        catch (Exception error) when (error is ArgumentException or DesignException or IOException or UnauthorizedAccessException)
        {
            _namedPlansNotice.Text = DeckText("No se pudo guardar el grupo.", "The group could not be saved.");
        }
    }

    private void CopyNamedGroup()
    {
        if (_namedPlanCopyGroup.Disabled || SelectedNamedPlan() is not NamedVesselDesign plan) return;
        try
        {
            _groupClipboard = NamedVesselDesignStore.OpenGroup(NamedPlansDirectory, plan.Id);
            _namedPlanName.ReleaseFocus();
            _namedPlanCopyGroup.ReleaseFocus();
            _namedPlansOverlay.Hide();
            _notice = DeckText("Bloque copiado. Ctrl+V para colocarlo.", "Block copied. Ctrl+V to place it.");
            UpdateStatus(allowTutorialRecord: false);
            QueueRedraw();
        }
        catch (Exception error) when (error is ArgumentException or DesignException or IOException or UnauthorizedAccessException)
        {
            _namedPlansNotice.Text = DeckText("No se pudo copiar el bloque.", "The block could not be copied.");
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
            Vessel loaded = NamedVesselDesignStore.OpenCopy(NamedPlansDirectory, plan.Id);
            RecordEditorEdit();
            _vessel = loaded;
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

    private void LoadNamedPlanPreview()
    {
        _planPreviewPieces = Array.Empty<PlanPreviewPiece>();
        if (SelectedNamedPlan() is NamedVesselDesign plan)
        {
            if (!_planPreviewCache.TryGetValue(plan.Id, out PlanPreviewPiece[]? preview))
            {
                try
                {
                    var copy = NamedVesselDesignStore.OpenPreview(NamedPlansDirectory, plan.Id);
                    var widths = AdaptationRules.AdaptablePieces(copy).ToDictionary(
                        part => part.Id, part => AdaptationRules.AdaptedWidth(copy, part));
                    preview = copy.Parts.Take(160).Select(part =>
                    {
                        GridRect box = GridRect.Of(part);
                        if (widths.TryGetValue(part.Id, out double width))
                        {
                            double center = (box.MinX + box.MaxX) * .5;
                            box = new GridRect(center - width * .5, box.MinY, center + width * .5, box.MaxY);
                        }
                        return new PlanPreviewPiece(box, part.Definition.Category, part.Rotation, PartColors.Of(part));
                    }).ToArray();
                }
                catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
                {
                    preview = Array.Empty<PlanPreviewPiece>();
                }
                _planPreviewCache[plan.Id] = preview;
            }
            _planPreviewPieces = preview;
        }
        _namedPlanPreview.QueueRedraw();
    }

    private readonly record struct PlanPreviewPiece(GridRect Box, PartCategory Category, int Rotation, Color Color);

    private void DrawNamedPlanPreview()
    {
        var canvas = _namedPlanPreview;
        Vector2 space = canvas.Size;
        var gridInk = new Color(.26f, .42f, .50f, .24f);
        var outline = new Color(.03f, .06f, .09f, .96f);
        for (float x = space.X / 2 % 16; x < space.X; x += 16)
            canvas.DrawLine(new Vector2(x, 0), new Vector2(x, space.Y), gridInk);
        for (float y = space.Y / 2 % 16; y < space.Y; y += 16)
            canvas.DrawLine(new Vector2(0, y), new Vector2(space.X, y), gridInk);
        canvas.DrawLine(new Vector2(space.X / 2, 0), new Vector2(space.X / 2, space.Y), gridInk.Lightened(.2f));
        if (_planPreviewPieces.Length == 0 || space.X < 36 || space.Y < 36)
            return;
        double left = _planPreviewPieces.Min(p => p.Box.MinX), right = _planPreviewPieces.Max(p => p.Box.MaxX);
        double low = _planPreviewPieces.Min(p => p.Box.MinY), high = _planPreviewPieces.Max(p => p.Box.MaxY);
        if (right <= left || high <= low)
            return;
        double scale = Math.Min(30, Math.Min((space.X - 30) / (right - left), (space.Y - 30) / (high - low)));
        double x0 = (space.X - (right - left) * scale) * .5;
        double y0 = (space.Y - (high - low) * scale) * .5;
        foreach (var part in _planPreviewPieces)
        {
            GridRect b = part.Box;
            Vector2 origin = new((float)(x0 + (b.MinX - left) * scale), (float)(y0 + (high - b.MaxY) * scale));
            Vector2 size = new((float)((b.MaxX - b.MinX) * scale), (float)((b.MaxY - b.MinY) * scale));
            if (size.X < 1 || size.Y < 1)
                continue;
            Vector2 Point(Vector2 point)
            {
                for (int turn = 0; turn < part.Rotation; turn++)
                    point = new Vector2(point.Y, 1 - point.X);
                return origin + point * size;
            }
            Vector2[] polygon = ShapeOfPlanPiece(part.Category).Select(Point).ToArray();
            Color color = part.Category == PartCategory.Engine ? part.Color.Lightened(.26f) : part.Color;
            canvas.DrawColoredPolygon(polygon, color);
            canvas.DrawPolyline(polygon.Append(polygon[0]).ToArray(), outline, 1.15f, true);
            if (size.X < 8 || size.Y < 8)
                continue;
            Color highlight = color.Lightened(.30f);
            switch (part.Category)
            {
                case PartCategory.Command:
                    canvas.DrawLine(Point(new Vector2(.31f, .53f)), Point(new Vector2(.69f, .53f)),
                        new Color(.10f, .31f, .42f), Math.Clamp(size.X * .095f, 1.2f, 3f), true);
                    break;
                case PartCategory.FuelTank:
                    canvas.DrawLine(Point(new Vector2(.21f, .16f)), Point(new Vector2(.21f, .84f)), highlight, 2, true);
                    canvas.DrawLine(Point(new Vector2(.09f, .78f)), Point(new Vector2(.91f, .78f)), color.Darkened(.23f), 1.4f, true);
                    break;
                case PartCategory.Engine:
                    canvas.DrawLine(Point(new Vector2(.18f, .84f)), Point(new Vector2(.82f, .84f)), outline, 1.6f, true);
                    break;
            }
        }
    }

    private static Vector2[] ShapeOfPlanPiece(PartCategory category) => category switch
    {
        PartCategory.Command => [new(.40f, 0), new(.60f, 0), new(.93f, .70f), new(.93f, .96f), new(.07f, .96f), new(.07f, .70f)],
        PartCategory.Engine => [new(.17f, .03f), new(.83f, .03f), new(.70f, .36f), new(.94f, .89f), new(.94f, .98f), new(.06f, .98f), new(.06f, .89f), new(.30f, .36f)],
        PartCategory.Aerodynamic => [new(.25f, .03f), new(.75f, .03f), new(.96f, .36f), new(.96f, .96f), new(.04f, .96f), new(.04f, .36f)],
        PartCategory.Separator or PartCategory.Docking => [new(.12f, .12f), new(.88f, .12f), new(.97f, .37f), new(.97f, .63f), new(.88f, .88f), new(.12f, .88f), new(.03f, .63f), new(.03f, .37f)],
        _ => [new(.12f, .02f), new(.88f, .02f), new(.98f, .12f), new(.98f, .88f), new(.88f, .98f), new(.12f, .98f), new(.02f, .88f), new(.02f, .12f)]
    };
}
