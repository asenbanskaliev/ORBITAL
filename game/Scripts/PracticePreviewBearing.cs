using System;
using Godot;

namespace Ors.Game;

// Sólo dibuja dos orientaciones en el mismo marco de vista. No recibe ni
// escribe mandos de juego; la propuesta usa trazos, no sólo otro color.
internal partial class PracticePreviewBearing : Control
{
    private Vector2 _nose;
    private Vector2 _proposal;
    private static readonly Color ForeInk = new("#eff6db");
    private static readonly Color PlanInk = new("#aeddef");
    private static readonly Color Soft = new("#36536a");

    // Same drawing vectors; this is a visual comparison, not a flight command.
    internal bool ArrowsAligned => AlignedDot(_nose.Dot(_proposal));
    internal static bool AlignedDot(float dot) => dot > MathF.Cos(11 * MathF.PI / 180);

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(192, 46);
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    internal void SetDirections(double nose, double proposal)
    {
        _nose = Project(nose);
        _proposal = Project(proposal);
        QueueRedraw();

        static Vector2 Project(double angle) => new((float)Math.Sin(angle), -(float)Math.Cos(angle));
    }

    public override void _Draw()
    {
        Arrow(new Vector2(Size.X * 0.25f, Size.Y * 0.5f), _nose, ForeInk, false);
        Arrow(new Vector2(Size.X * 0.75f, Size.Y * 0.5f), _proposal, PlanInk, true);
    }

    private void Arrow(Vector2 center, Vector2 direction, Color color, bool dashed)
    {
        DrawCircle(center, 20, Soft, filled: false, width: 1, antialiased: true);
        Vector2 side = new(-direction.Y, direction.X);
        Vector2 tip = center + direction * 16;
        Vector2 wing = center + direction * 9;
        if (dashed)
        {
            DrawLine(center + direction * 3, center + direction * 7, color, 3, true);
            DrawLine(center + direction * 10, center + direction * 13, color, 3, true);
        }
        else
            DrawLine(center + direction * 3, tip, color, 3, true);

        DrawPolyline([wing - side * 4, tip, wing + side * 4], color, 2.5f, true);
    }
}
