using Godot;

namespace Ors.Game;

// Clave de lectura del mapa orbital. No declara que haya una propuesta.
internal partial class MapStrokeLegend : Control
{
    internal static readonly Color Ink = new(0.90f, 0.94f, 1f);
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, 40);
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        DrawString(font, new Vector2(0, 12), LunarPracticeGuide.Text("Clave de líneas", "Line key"),
            HorizontalAlignment.Left, -1, 13, Ink);
        DrawKey(0, MapStrokeKind.Orbit, LunarPracticeGuide.Text("Órbita", "Orbit"));
        DrawKey(Size.X / 3, MapStrokeKind.Forecast, LunarPracticeGuide.Text("Pronóstico", "Forecast"));
        DrawKey(Size.X * 2 / 3, MapStrokeKind.Proposal, LunarPracticeGuide.Text("Propuesta", "Proposal"));

        void DrawKey(float x, MapStrokeKind kind, string text)
        {
            var a = new Vector2(x, 23);
            var b = new Vector2(x + 43, 23);
            // Mismo color neutro: permite leer qué traza es sin depender del color.
            if (kind == MapStrokeKind.Orbit)
                DrawLine(a, b, Ink, 2, true);
            else
                DrawMultiline(MapRouteStroke.Pairs(new[] { a, b }, new Rect2(Vector2.Zero, Size), kind), Ink, 2, true);
            DrawString(font, new Vector2(x, 38), text, HorizontalAlignment.Left, -1, 13, Ink);
        }
    }
}
