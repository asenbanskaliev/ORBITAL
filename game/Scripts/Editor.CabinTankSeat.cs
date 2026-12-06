using System;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

// Sólo completa la pequeña cara de apoyo que el SVG de Editor deja en su
// margen transparente inferior. No modifica la cápsula de vuelo, las
// ventanas, el catálogo ni la forma de selección.
public partial class Editor
{
    private bool _editorCabinSeatOffForAudit;
    private readonly Vector2[] _cabinTankSeatPoints = new Vector2[8];
    private readonly Color[] _cabinTankSeatTints = new Color[8];
    private static readonly int[] CabinTankSeatIndices = { 0, 1, 2, 1, 2, 3, 2, 3, 4, 3, 4, 5, 4, 5, 6, 5, 6, 7 };

    private bool TryCabinTankSeat(PartInstance cabin, out Vector2 interval)
    {
        interval = default;
        if (cabin.Definition.Id != "capsule_small" || !cabin.Attached || cabin.CustomColor is not null
            || _geometryPreview.IsDisconnected(cabin.Id)) return false;
        int direction = cabin.Rotation & 3;
        GridRect shell = GridRect.Of(cabin);
        bool vertical = (direction & 1) == 0;
        double low = vertical ? shell.MinX : shell.MinY;
        double high = vertical ? shell.MaxX : shell.MaxY;
        if (!(high > low)) return false;

        foreach (var neighbor in _vessel.Parts)
        {
            if (!neighbor.Attached || neighbor.Definition.Category != PartCategory.FuelTank
                || _geometryPreview.IsDisconnected(neighbor.Id))
                continue;
            var mount = GridRect.Of(neighbor);
            bool adjoining = direction switch
            {
                0 => mount.MaxY == shell.MinY,
                1 => mount.MinX == shell.MaxX,
                2 => mount.MinY == shell.MaxY,
                _ => mount.MaxX == shell.MinX,
            };
            if (!adjoining) continue;
            double near = vertical ? mount.MinX : mount.MinY;
            double far = vertical ? mount.MaxX : mount.MaxY;
            float a = (float)((near - low) / (high - low)), b = (float)((far - low) / (high - low));
            if (direction >= 2) (a, b) = (1 - b, 1 - a);
            // Centro de apoyo del SVG: la cara nueva sólo puede quedar dentro
            // del ancho que realmente comparten ambas piezas.
            a = Mathf.Max(.303f, a + .005f);
            b = Mathf.Min(.697f, b - .005f);
            if (b - a < .15f || a > .5f || b < .5f) continue;
            if (b - a > interval.Y - interval.X) interval = new(a, b);
        }
        return interval.Y > interval.X;
    }

    private void DrawCabinTankSeat(PartInstance cabin, Rect2 target)
    {
        if (!TryCabinTankSeat(cabin, out var span)) return;
        // Empalma con el propio apoyo inferior del SVG (y=116–122 sobre
        // 128), sin cubrir ni un píxel por encima del apoyo ni sobresalir.
        float side = AssemblyLightForGrid(cabin.Rotation).X;
        PutRow(0, .930f, .013f, new Color(.38f, .440f, .451f));
        PutRow(2, .950f, .005f, new Color(.46f, .510f, .505f));
        PutRow(4, .976f, .003f, new Color(.36f, .415f, .418f));
        PutRow(6, .999f, .017f, new Color(.29f, .340f, .353f));
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), CabinTankSeatIndices, _cabinTankSeatPoints, _cabinTankSeatTints);

        void PutRow(int index, float y, float inset, Color tint)
        {
            _cabinTankSeatPoints[index] = target.Position + target.Size * new Vector2(span.X + inset, y);
            _cabinTankSeatPoints[index + 1] = target.Position + target.Size * new Vector2(span.Y - inset, y);
            _cabinTankSeatTints[index] = tint.Darkened(.105f + side * .14f);
            _cabinTankSeatTints[index + 1] = tint.Darkened(.105f - side * .14f);
        }
    }
}
