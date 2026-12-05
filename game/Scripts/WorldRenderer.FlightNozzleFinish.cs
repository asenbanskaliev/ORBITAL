using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Alternancia exclusivamente para comparar el acabado en la misma exportación.
    internal bool ShowFlightNozzleFinish { get; set; } = true;
    internal bool MeasureFlightNozzleFinish { get; set; }
    internal int FlightNozzleMeasurementSerial { get; private set; }
    internal double FlightNozzleVesselMicroseconds { get; private set; }
    private readonly Vector2[] _flightNozzleQuad = new Vector2[4];

    private void DrawFlightNozzleFinish(PartInstance part, Vector2[] corners, Color paint,
        FlightSimulator sim, bool hasReachableFuel, RecoverySunLight sun)
    {
        Vector2 start = corners[0];
        Vector2 across = corners[1] - start, up = corners[3] - start;
        Vector2 tangent = across.Normalized(), inward = up.Normalized();
        float shoulder = part.Definition.SolidFuel ? .29f : .32f;
        float power = part.Definition.Thrust > 0
            ? Mathf.Clamp((float)(VisiblePower(sim, part, hasReachableFuel) / part.Definition.Thrust), 0, 1)
            : 0;
        var edge = new Color(.52f, .53f, .53f).Lerp(paint, .38f);
        var rim = new Color(.39f, .40f, .41f).Lerp(paint, .36f);
        var inner = new Color(.135f, .145f, .16f).Lerp(paint, .13f);
        var floor = new Color(.062f, .067f, .075f).Lerp(paint, .07f);
        var warmed = new Color(.76f, .35f, .17f);
        if (sim.AirDensity <= 0) warmed = new Color(.68f, .60f, .52f);

        // Toda la luz de la llama queda dentro de la campana. No se toca
        // el penacho, el terreno, la pieza adyacente ni el mando de empuje.
        Color Lit(Color surface, Vector2 normal, float proximity) =>
            (surface * SolarTint(sun, normal)).Lerp(warmed, proximity * power * .46f);

        Quad(.27f, .015f, .73f, .015f, 1 - shoulder, .27f, shoulder, .27f,
            Lit(edge, inward, .03f));
        Quad(.24f, .012f, .43f, .012f, .45f, .215f, shoulder, .215f,
            Lit(rim, (-tangent - inward * .32f).Normalized(), .32f));
        Quad(.57f, .012f, .76f, .012f, 1 - shoulder, .215f, .55f, .215f,
            Lit(rim, (tangent - inward * .32f).Normalized(), .32f));
        Quad(.32f, .012f, .68f, .012f, .59f, .145f, .41f, .145f,
            Lit(inner, -inward, 1f));
        Quad(.377f, .012f, .623f, .012f, .55f, .082f, .45f, .082f,
            Lit(floor, -inward, .66f));
        Quad(.28f, .138f, .72f, .138f, .70f, .162f, .30f, .162f,
            Lit(edge, -inward, .11f));

        void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color color)
        {
            _flightNozzleQuad[0] = start + across * x0 + up * y0;
            _flightNozzleQuad[1] = start + across * x1 + up * y1;
            _flightNozzleQuad[2] = start + across * x2 + up * y2;
            _flightNozzleQuad[3] = start + across * x3 + up * y3;
            DrawColoredPolygon(_flightNozzleQuad, color);
        }
    }
}
