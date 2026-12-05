using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool UseWaveWater { get; set; } = true;
    internal (double Lift, double Tilt) LastVisualWaterPose { get; private set; }

    private const int WaterEdgeSteps = 144;
    private readonly Vector2[] _nearWaterOutline = new Vector2[WaterEdgeSteps + 3];
    private readonly Color[] _nearWaterColors = new Color[WaterEdgeSteps + 3];
    private readonly Vector2[] _nearWaterUv = new Vector2[WaterEdgeSteps + 3];
    private readonly Vector2[] _nearWaterEdge = new Vector2[WaterEdgeSteps + 1];

    private bool UseLocalWaves(FlightSimulator sim, double scale)
        => DetailedWaterEnabled && UseWaveWater && scale >= 2 && sim.CurrentBody.HasAtmosphere
        && WaterRadius(sim.CurrentBody) is double seaRadius
        // AltitudeAboveSeaLevel del dominio referencia radio nominal, no la
        // cota oceánica procedimental. Este efecto debe seguir el agua visible.
        && sim.RigidBody.Position.Magnitude - seaRadius < 120;

    internal static double WaterWaveLift(CelestialBody body, double radius, double angle, double time)
    {
        // Campo puramente gráfico, continuo en la costura, en longitud local.
        // No trabaja con altura de superficie, contacto, velocidad ni fuerzas.
        double longitude = angle - body.RotationAt(time);
        double k = Math.Round(radius * .235);
        double j = Math.Round(radius * .391);
        double m = Math.Round(radius * .108);
        return .160 * Math.Sin(longitude * k - time * 1.83)
            + .048 * Math.Sin(longitude * j + time * 2.67 + 1.7)
            + .064 * Math.Sin(longitude * m - time * 1.14 + 2.2);
    }

    private (double Lift, double Tilt) ResolveVisualWaterPose(FlightSimulator sim, double scale)
    {
        if (!UseLocalWaves(sim, scale) || sim.Mode != FlightMode.Splashed
            || WaterRadius(sim.CurrentBody) is not double radius
            || !sim.World.IsWaterAt(sim.CurrentBody, sim.RigidBody.Position.AngleRadians))
            return default;
        double angle = sim.RigidBody.Position.AngleRadians;
        double half = .65;
        foreach (var piece in sim.Vessel.Parts)
        {
            if (!piece.Attached) continue;
            bool turned = piece.Rotation % 2 == 1;
            double width = turned ? piece.Definition.Height : piece.Definition.Width;
            half = Math.Max(half, Math.Min(2.4, width * .5));
        }
        double probe = half / radius;
        double a = WaterWaveLift(sim.CurrentBody, radius, angle - probe, sim.Time);
        double b = WaterWaveLift(sim.CurrentBody, radius, angle + probe, sim.Time);
        // Las dos muestras son la misma ola del borde, no un oscilador de la
        // nave. Cambian sólo las esquinas pintadas, incluidas las marcas de clic.
        return ((a + b) * .5, -Math.Atan2(b - a, 2 * half));
    }

    private bool PaintNearWater(CelestialBody body, Vec2d reference, Vector2 center,
        double scale, double radius, WaterIllumination light)
    {
        if (!UseLocalWaves(Sim, scale)) return false;
        float screenWidth = center.X * 2;
        float screenHeight = center.Y * 2;
        double radial = reference.AngleRadians;
        float phase = Mathf.Sin((float)(Sim.Time % 64) * .68f) * .012f;
        Color teal = new Color(.105f, .251f, .299f).Lerp(new Color(.237f, .445f, .501f), light.Day);
        Color deep = new Color(.035f, .095f, .139f).Lerp(new Color(.102f, .298f, .361f), light.Day);
        float solarX = screenWidth * (.5f + light.Side * .35f);
        Color glint = new Color(.695f, .844f, .859f).Lerp(new Color(.94f, .735f, .482f), light.Dusk);
        Vector2 At(float x) => NearWaterPoint(body, reference, center, scale, radius, radial, x);
        for (int i = 0; i <= WaterEdgeSteps; i++)
        {
            float x = Mathf.Lerp(-18, screenWidth + 18, (float)i / WaterEdgeSteps);
            _nearWaterOutline[i] = _nearWaterEdge[i] = At(x);
            _nearWaterUv[i] = new Vector2(.53f + .43f * i / WaterEdgeSteps + phase, .008f);
            float spec = Mathf.Exp(-Mathf.Pow((x - solarX) / (screenWidth * .19f), 2));
            _nearWaterColors[i] = teal.Lerp(glint, spec * (.115f * light.Day + .28f * light.Dusk));
        }

        // Fuera de cámara cerramos por debajo, sin cambiar el contorno físico.
        if (_nearWaterOutline[WaterEdgeSteps / 2].Y > screenHeight + 20) return true;
        float bottom = Mathf.Max(screenHeight + 30, _nearWaterOutline[WaterEdgeSteps / 2].Y + 120);
        _nearWaterOutline[^2] = new Vector2(screenWidth + 20, bottom);
        _nearWaterOutline[^1] = new Vector2(-20, bottom);
        _nearWaterColors[^2] = deep;
        _nearWaterColors[^1] = deep;
        _nearWaterUv[^2] = new Vector2(_nearWaterUv[WaterEdgeSteps].X, .96f);
        _nearWaterUv[^1] = new Vector2(_nearWaterUv[0].X, .96f);
        if (UseOceanCrestOptics)
        {
            PaintOceanCrestOptics(center, bottom, light, radial);
            return true;
        }

        DrawPolygon(_nearWaterOutline, _nearWaterColors, _nearWaterUv, _waterTexture);
        DrawPolyline(_nearWaterEdge, WithAlpha(teal.Lerp(glint, .36f), .45f), 1.15f, true);
        WaterDrawCalls += 2;

        // Facetas interrumpidas. Más finas y agrupadas al fondo; cerca no
        // forman bandas paralelas. El brillo cálido sólo entra en su rumbo.
        float unit = screenHeight / 720;
        for (int i = 0; i < 28; i++)
        {
            float seed = WaterFacetSeed(i + 17);
            float d = (i / 28f + WaterFacetSeed(i + 97) / 28f);
            float perspective = .13f + d * d * .87f;
            float swing = Mathf.Sin((float)(Sim.Time % 64) * (1.1f + seed) + i * 2.33f);
            float x = screenWidth * WaterFacetSeed(i + 55) + swing * 20 * unit * perspective;
            float y = At(x).Y + 2.5f * unit + d * d * screenHeight * .51f;
            if (y < -8 || y > screenHeight + 2 || x < -8 || x > screenWidth + 20) continue;
            float distanceLight = Mathf.Exp(-Mathf.Pow((x - solarX) / (screenWidth * (.10f + .15f * d)), 2));
            float alpha = (.24f + seed * .29f + .13f * distanceLight * light.Dusk) * (.66f + light.Day * .34f);
            float len = (13 + 82 * seed) * perspective * unit;
            var a = new Vector2(x, y);
            var b = a + new Vector2(len * .50f, -(1.7f + 2.8f * swing) * perspective * unit);
            var c = a + new Vector2(len, (1.8f - 3.2f * seed) * perspective * unit);
            var belly = b + new Vector2(-len * .12f, (2.2f + 6.2f * seed) * perspective * unit);
            Color tint = new Color(.43f, .69f, .73f).Lerp(glint, (.21f + light.Dusk * .67f) * distanceLight);
            DrawPrimitive(new[] { a, b, c, belly }, new[] { WithAlpha(tint, .045f), WithAlpha(tint, alpha),
                WithAlpha(tint, .02f), WithAlpha(deep, .42f) }, Array.Empty<Vector2>());
            WaterDrawCalls++;
        }
        return true;
    }

    private Vector2 NearWaterPoint(CelestialBody body, Vec2d reference, Vector2 center,
        double scale, double radius, double radial, float x)
    {
        double angle = radial + (x - center.X) / (radius * scale);
        return ToScreen(Vec2d.FromAngle(angle, radius + WaterWaveLift(body, radius, angle, Sim.Time)),
            reference, center, scale, radial);
    }

    private void PaintWetHullLine(CelestialBody body, Vec2d reference, Vector2 center, double scale)
    {
        if (!UseLocalWaves(Sim, scale) || Sim.Mode != FlightMode.Splashed
            || WaterRadius(body) is not double radius
            || !Sim.World.IsWaterAt(body, Sim.RigidBody.Position.AngleRadians))
            return;

        double radial = reference.AngleRadians;
        float left = float.PositiveInfinity, right = float.NegativeInfinity;
        foreach (var mark in _partMarks)
        {
            bool dry = false, wet = false;
            foreach (Vector2 corner in mark.Corners)
            {
                float surface = NearWaterPoint(body, reference, center, scale, radius, radial, corner.X).Y;
                dry |= corner.Y < surface;
                wet |= corner.Y >= surface;
            }
            if (!dry || !wet) continue;
            foreach (Vector2 corner in mark.Corners)
            {
                left = Mathf.Min(left, corner.X);
                right = Mathf.Max(right, corner.X);
            }
        }

        if (right <= left) return;
        float unit = center.Y / 360;
        left -= 2f * unit;
        right += 2f * unit;
        // Sólo el borde húmedo pasa delante de la silueta. No eleva la nave
        // ni prolonga la espuma del impacto, que conserva su lugar propio.
        var points = new Vector2[9];
        for (int i = 0; i < points.Length; i++)
        {
            float t = i / 8f;
            float x = Mathf.Lerp(left, right, t);
            points[i] = NearWaterPoint(body, reference, center, scale, radius, radial, x)
                + new Vector2(0, .35f + .62f * Mathf.Sin(Mathf.Pi * t));
        }
        var light = IlluminateWater(body, radial);
        var rim = new Color(.44f, .73f, .76f).Lerp(new Color(.89f, .71f, .46f), light.Dusk);
        DrawPolyline(points, WithAlpha(rim, .28f + .27f * light.Day), Mathf.Max(1f, 1.25f * unit), true);
        WaterDrawCalls++;
    }

    private static float WaterFacetSeed(int i)
    {
        uint value = unchecked((uint)(i + 17) * 0x9E3779B9u);
        value ^= value >> 16;
        value = unchecked(value * 0x85EBCA6Bu);
        return (value & 0xFFFFFF) / 16777215f;
    }
}
