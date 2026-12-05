using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class WorldRenderer
{
    private Texture2D? _fixedSolarPanelArt;

    private bool DrawFixedSolarPanel(PartInstance part, Vector2[] corners, Color tint)
    {
        if (part.Definition.Id != FixedSolarPanel.Id || ShortSideOf(corners) < 3)
            return false;

        _fixedSolarPanelArt ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/solar-panel-fixed.svg");
        if (_fixedSolarPanelArt is null)
            return false;

        (Vector2 center, Vector2 size, float angle) = RecoveryFlightFrame(part.Rotation, corners);
        DrawSetTransform(center, angle);
        DrawTextureRect(_fixedSolarPanelArt, new Rect2(-size * .5f, size), false, tint);
        DrawSetTransform(Vector2.Zero);
        return true;
    }
}
