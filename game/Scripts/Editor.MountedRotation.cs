using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;
using Ors.Core.Numerics;

namespace Ors.Game;

public partial class Editor
{
    private bool _selectMounted;
    private PartInstance? _mounted;
    private Button _mountedSelectButton = null!;
    private Button _mountedRotateButton = null!;
    private Label _mountedReadout = null!;
    private Button _reflectHorizontal = null!, _reflectVertical = null!;

    private static bool SupportsMountedRotation(PartInstance part)
        => part.Definition.Id is "strut_1x4" or "landing_leg";

    private bool MountedSelectionAvailable
        => !WorkshopActive && !StageDraftActive && !_shop.IsOpen && !_workshopModal.Visible;

    private void BuildMountedRotation()
    {
        _mountedSelectButton = DraftButton("SelectMountedPart", () =>
        {
            if (!MountedSelectionAvailable) return;
            _selectMounted = !_selectMounted;
            _mounted = null;
            RefreshMountedRotation();
            QueueRedraw();
        });
        _mountedRotateButton = DraftButton("RotateMountedPart", RotateMountedPart);
        _reflectHorizontal = DraftButton("ReflectMountedHorizontal", () => ReflectMounted(VisualReflection.Horizontal));
        _reflectVertical = DraftButton("ReflectMountedVertical", () => ReflectMounted(VisualReflection.Vertical));
        _reflectHorizontal.ToggleMode = _reflectVertical.ToggleMode = true;
        _mountedReadout = new Label
        {
            Name = "MountedOrientation",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipText = true,
        };
        _mountedReadout.AddThemeFontSizeOverride("font_size", 13);
        AddChild(_mountedSelectButton);
        AddChild(_mountedRotateButton);
        AddChild(_mountedReadout);
        AddChild(_reflectHorizontal);
        AddChild(_reflectVertical);
    }

    private void LayoutMountedRotation(Vector2 viewport)
    {
        LayoutAtlasCatalog(viewport);
        _mountedSelectButton.Position = new Vector2(12, viewport.Y - 163);
        _mountedRotateButton.Position = new Vector2(12, viewport.Y - 131);
        _mountedReadout.Position = new Vector2(12, viewport.Y - 66);
        _mountedSelectButton.Size = _mountedRotateButton.Size = new Vector2(240, 30);
        _mountedReadout.Size = new Vector2(240, 20);
        _reflectHorizontal.Position = new Vector2(12, viewport.Y - 99);
        _reflectVertical.Position = new Vector2(134, viewport.Y - 99);
        _reflectHorizontal.Size = _reflectVertical.Size = new Vector2(118, 30);
    }

    private void RefreshMountedRotation()
    {
        bool available = MountedSelectionAvailable;
        if (!available) _selectMounted = false;
        if (!_selectMounted || (_mounted is { } selected && !_vessel.Parts.Contains(selected)))
            _mounted = null;

        _mountedSelectButton.Visible = available;
        _mountedRotateButton.Visible = available && _selectMounted;
        _mountedReadout.Visible = available && _selectMounted;
        _mountedSelectButton.Text = Localization.Get(_selectMounted ? "editor.mounted.done" : "editor.mounted.select");
        _mountedRotateButton.Text = Localization.Get("editor.mounted.turn");
        _mountedRotateButton.Disabled = _mounted is not { } candidate || !SupportsMountedRotation(candidate);
        _reflectHorizontal.Visible = _reflectVertical.Visible =
            available && _selectMounted && _mounted is { SupportsVisualReflection: true };
        _reflectHorizontal.Text = Localization.Get("editor.reflect.h");
        _reflectVertical.Text = Localization.Get("editor.reflect.v");
        _reflectHorizontal.TooltipText = Localization.Get("editor.reflect.hintH");
        _reflectVertical.TooltipText = Localization.Get("editor.reflect.hintV");
        var axes = _mounted?.Reflection ?? VisualReflection.None;
        _reflectHorizontal.SetPressedNoSignal((axes & VisualReflection.Horizontal) != 0);
        _reflectVertical.SetPressedNoSignal((axes & VisualReflection.Vertical) != 0);
        _mountedReadout.Text = _mounted switch
        {
            null => Localization.Get("editor.mounted.hint"),
            { } part when !SupportsMountedRotation(part) => Localization.Get("editor.mounted.unsupported"),
            { } part => string.Format(Localization.Get("editor.mounted.angle"), part.Definition.DisplayName, 90 * part.Rotation),
        };
    }

    private bool SelectMountedAt(Vec2d grid)
    {
        if (!_selectMounted || !MountedSelectionAvailable)
            return false;

        _mounted = PartAt(grid);
        RefreshMountedRotation();
        QueueRedraw();
        return true; // Inspection never places another piece.
    }

    private void RotateMountedPart()
    {
        if (!MountedSelectionAvailable || !_selectMounted || _mounted is not { Attached: true } part ||
            !_vessel.Parts.Contains(part) || !SupportsMountedRotation(part))
            return;

        int next = (part.Rotation + 1) % 4;
        var proposed = new PartInstance(part.Id, part.Definition, part.GridX, part.GridY, next);
        GridRect footprint = GridRect.Of(proposed);
        if (footprint.MinX < -GridHalfWidth || footprint.MaxX > GridHalfWidth ||
            footprint.MinY < GridBottom || footprint.MaxY > GridTop)
        {
            _notice = Localization.Get("editor.mounted.bounds");
            UpdateStatus();
            return;
        }

        if (_vessel.Parts.Any(other => other.Attached && other != part && footprint.Overlaps(GridRect.Of(other))))
        {
            _notice = Localization.Get("editor.mounted.overlap");
            UpdateStatus();
            return;
        }

        RememberConstructionEdit();
        part.Rotation = next;
        _vessel.RecalculateStages();
        _vessel.RecalculateMassProperties();
        _notice = string.Empty;
        UpdateStatus();
        QueueRedraw();
    }

    private void ReflectMounted(VisualReflection axis)
    {
        if (!MountedSelectionAvailable || !_selectMounted || _mounted is not { Attached: true, SupportsVisualReflection: true } part ||
            !_vessel.Parts.Contains(part))
            return;
        RememberConstructionEdit();
        _ = part.TryToggleVisualReflection(axis);
        _notice = Localization.Get("editor.reflect.cosmetic");
        UpdateStatus();
        QueueRedraw();
    }

    private void DrawMountedOrientation(Vector2[] corners, PartInstance part)
    {
        bool selected = _selectMounted && ReferenceEquals(_mounted, part);
        PartEmblem.Draw(this, corners, part, previewUnmarked: selected);
        if (!selected)
            return;

        var highlight = new Color(0.86f, 0.94f, 1f);
        DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] }, highlight, 2f, true);
        int angle = part.Rotation;
        Vector2 corner = corners[angle];
        Vector2 a = corner.Lerp(corners[(angle + 1) % 4], 0.32f);
        Vector2 b = corner.Lerp(corners[(angle + 3) % 4], 0.32f);
        DrawPolyline(new[] { a, corner, b }, new Color(0.09f, 0.15f, 0.22f), 6f, true);
        DrawPolyline(new[] { a, corner, b }, highlight, 3f, true);
    }
}
