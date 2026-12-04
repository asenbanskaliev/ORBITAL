using System.Globalization;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private Panel _mountedContext = null!;
    private Label _mountedContextHeader = null!, _mountedContextName = null!,
        _mountedContextMetrics = null!, _mountedContextCrew = null!;
    private int? _drawnMountedOutline;
    private static readonly CultureInfo MountedSpanish = CultureInfo.GetCultureInfo("es-ES");
    private static readonly Color ContextInk = new("#f0f7fe");
    private static readonly Color ContextMuted = new("#b4c6d6");

    private void BuildMountedContext()
    {
        _mountedContext = new Panel
        {
            Name = "MountedPartContext",
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            Visible = false,
        };
        _mountedContext.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#0e1926"),
            BorderColor = new Color("#637d93"),
            BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9,
            CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9,
        });
        _mountedContextHeader = MountedLine("MountedContextHeader", 8, 12, ContextMuted);
        _mountedContextName = MountedLine("MountedContextName", 24, 17, ContextInk);
        _mountedContextMetrics = MountedLine("MountedContextMetrics", 47, 13, ContextInk);
        _mountedContextCrew = MountedLine("MountedContextCrew", 66, 13, ContextMuted);
        AddChild(_mountedContext);
    }

    private Label MountedLine(string name, float y, int size, Color ink)
    {
        var line = new Label
        {
            Name = name,
            Position = new Vector2(12, y),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        line.AddThemeFontSizeOverride("font_size", size);
        line.AddThemeColorOverride("font_color", ink);
        _mountedContext.AddChild(line);
        return line;
    }

    private void RefreshMountedContextText()
    {
        if (_mounted is not { Attached: true } part)
            return;
        CultureInfo numbers = Localization.Current == Language.Spanish ? MountedSpanish : CultureInfo.InvariantCulture;
        GridRect footprint = GridRect.Of(part);
        _mountedContextHeader.Text = Localization.Get("editor.mounted.contextTitle");
        _mountedContextName.Text = AtlasName(part.Definition);
        _mountedContextMetrics.Text = string.Format(numbers, Localization.Get("editor.mounted.contextData"),
            part.CurrentMass, part.Rotation * 90, footprint.MaxX - footprint.MinX, footprint.MaxY - footprint.MinY);
        _mountedContextCrew.Visible = part.Definition.CrewCapacity > 0;
        _mountedContextCrew.Text = _mountedContextCrew.Visible
            ? string.Format(numbers, Localization.Get("editor.mounted.contextCrew"), part.Definition.CrewCapacity)
            : string.Empty;
        _mountedContext.TooltipText = string.IsNullOrEmpty(_mountedContextCrew.Text)
            ? $"{_mountedContextName.Text}\n{_mountedContextMetrics.Text}"
            : $"{_mountedContextName.Text}\n{_mountedContextMetrics.Text}\n{_mountedContextCrew.Text}";
    }

    private void LayoutMountedContext()
    {
        // El lateral pertenece a la ficha cuando cabe. Si no cabe toda, los
        // mandos conservan su ubicación izquierda y la ficha queda informativa.
        if (_mountedContext is null || _stageDraftPanel is null || _stagePreviewPanel is null)
            return;
        bool active = _selectMounted && MountedSelectionAvailable && !AtlasFilterPopupVisible
            && !_stageShelfOpen && _buildPopoverMode == BuildPopover.Closed;
        PartInstance? selected = active ? _mounted : null;
        bool turn = selected is not null && SupportsMountedRotation(selected);
        bool flip = selected is { SupportsVisualReflection: true };
        bool crew = selected is { Definition.CrewCapacity: > 0 };
        float topOfButtons = crew ? 88 : 68;
        float fallbackHeight = crew ? 96 : 72;
        Rect2? all = null, summary = null;
        if (selected is not null)
        {
            float height = flip ? topOfButtons + 75 : turn ? topOfButtons + 40 : fallbackHeight;
            all = FindEditorContextRect(height, turn || flip ? 242 : 204);
            summary = all ?? FindEditorContextRect(fallbackHeight, 204);
        }

        _mountedContext.Visible = summary is not null;
        _mountedReadout.Visible = active && summary is null;
        _mountedRotateButton.Visible = turn;
        _reflectHorizontal.Visible = _reflectVertical.Visible = flip;
        if (summary is Rect2 card)
        {
            _mountedContext.Position = card.Position;
            _mountedContext.Size = card.Size;
            float lineWidth = card.Size.X - 24;
            _mountedContextHeader.Size = new Vector2(lineWidth, 16);
            _mountedContextName.Size = new Vector2(lineWidth, 22);
            _mountedContextMetrics.Size = new Vector2(lineWidth, 19);
            _mountedContextCrew.Size = new Vector2(lineWidth, 19);
        }
        if (all is Rect2 full && (turn || flip))
        {
            Vector2 root = full.Position + new Vector2(12, topOfButtons);
            float width = full.Size.X - 24;
            SetMountedTarget(_mountedRotateButton, root, width);
            if (flip)
            {
                float half = (width - 8) * .5f;
                Vector2 flipsAt = root + new Vector2(0, turn ? 34 : 0);
                SetMountedTarget(_reflectHorizontal, flipsAt, half);
                SetMountedTarget(_reflectVertical, flipsAt + new Vector2(half + 8, 0), half);
            }
        }
        else
        {
            float bottom = GetViewportRect().Size.Y;
            SetMountedTarget(_mountedRotateButton, new Vector2(12, bottom - 131), 240);
            SetMountedTarget(_reflectHorizontal, new Vector2(12, bottom - 99), 118);
            SetMountedTarget(_reflectVertical, new Vector2(134, bottom - 99), 118);
        }
    }

    private static void SetMountedTarget(Control control, Vector2 position, float width)
    {
        control.Position = position;
        control.Size = new Vector2(width, 30);
    }

    private bool LeaveMountedSelection()
    {
        if (!_selectMounted) return false;
        _selectMounted = false;
        _mounted = null;
        return true;
    }

    private void DrawMountedFocus(Vector2[] corners, PartInstance part)
    {
        Color white = new("#f6fbff");
        Color dark = new("#101824");
        Vector2[] outline = [corners[0], corners[1], corners[2], corners[3], corners[0]];
        DrawPolyline(outline, dark, 5f, true);
        DrawPolyline(outline, white, 2.5f, true);
        int angle = part.Rotation;
        Vector2 corner = corners[angle];
        Vector2 a = corner.Lerp(corners[(angle + 1) % 4], .3f);
        Vector2 b = corner.Lerp(corners[(angle + 3) % 4], .3f);
        DrawPolyline([a, corner, b], dark, 7f, true);
        DrawPolyline([a, corner, b], white, 4f, true);
        _drawnMountedOutline = part.Id;
    }
}
