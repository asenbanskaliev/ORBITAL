using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private DesignStageEstimate? _firstStageBalance;
    private bool _massMarkDrawn, _thrustMarkDrawn;

    private void DrawStageBalance()
    {
        _massMarkDrawn = _thrustMarkDrawn = false;
        if (_editorDetails is not { Visible: true } || !_editorShowsStages
            || _shop.IsOpen || _namedPlansOverlay.Visible || _firstStageBalance is not { } stage)
            return;
        var font = ThemeDB.FallbackFont;
        var screen = GetViewportRect().Grow(-18);
        Color massInk = new("#f0e2a8"), thrustInk = new("#93d7e8"), shadow = new("#132128");
        Vector2 mass = ToScreen(stage.CenterOfMassAtIgnition.X, stage.CenterOfMassAtIgnition.Y);
        if (mass.IsFinite() && screen.HasPoint(mass))
        {
            DrawCircle(mass, 9, shadow);
            DrawArc(mass, 7, 0, Mathf.Tau, 24, massInk, 2, true);
            DrawLine(mass + Vector2.Left * 5, mass + Vector2.Right * 5, massInk, 1.5f, true);
            DrawLine(mass + Vector2.Up * 5, mass + Vector2.Down * 5, massInk, 1.5f, true);
            Tag(mass + new Vector2(12, -9), DeckText("Masa E1", "Mass S1"), massInk);
            _massMarkDrawn = true;
        }
        if (stage.ThrustCenterAtIgnition is { } center)
        {
            Vector2 thrust = ToScreen(center.X, center.Y);
            if (thrust.IsFinite() && screen.HasPoint(thrust))
            {
                Vector2 end = thrust + Vector2.Up * 26;
                DrawLine(thrust, end, shadow, 5, true);
                DrawLine(thrust, end, thrustInk, 2, true);
                DrawColoredPolygon(new[] { end, end + new Vector2(-5, 8), end + new Vector2(5, 8) }, thrustInk);
                DrawColoredPolygon(new[] { thrust + Vector2.Up * 6, thrust + Vector2.Right * 6,
                    thrust + Vector2.Down * 6, thrust + Vector2.Left * 6 }, shadow);
                DrawPolyline(new[] { thrust + Vector2.Up * 5, thrust + Vector2.Right * 5,
                    thrust + Vector2.Down * 5, thrust + Vector2.Left * 5, thrust + Vector2.Up * 5 }, thrustInk, 1.8f, true);
                Tag(thrust + new Vector2(12, 4), DeckText("Empuje E1", "Thrust S1"), thrustInk);
                _thrustMarkDrawn = true;
            }
        }

        void Tag(Vector2 p, string label, Color ink)
        {
            float width = font.GetStringSize(label, fontSize: 12).X + 8;
            p.X = Mathf.Clamp(p.X, screen.Position.X, screen.End.X - width);
            p.Y = Mathf.Clamp(p.Y, screen.Position.Y, screen.End.Y - 19);
            DrawRect(new Rect2(p, new Vector2(width, 19)), shadow);
            DrawString(font, p + new Vector2(4, 14), label, fontSize: 12, modulate: ink);
        }
    }
}
