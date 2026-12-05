using System;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

// Sólo acaba el color de los paneles planos de la nave activa en vuelo terrestre.
// No mueve vértices exteriores, ni sustituye perfiles, pintura, marcas o piezas.
public partial class WorldRenderer
{
    internal bool FlightHullUnlitForTest { get; set; }
    internal readonly record struct FlightHullLight(Vector2 Sun, float Day, float Weight);
    private static readonly int[] FlightHullPanelIndices = { 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4 };
    private readonly Vector2[] _flightHullPoints = new Vector2[6];
    private readonly Color[] _flightHullColors = new Color[6];

    internal static FlightHullLight ResolveFlightHullLight(FlightSimulator flight, double referenceAngle)
    {
        if (flight.CurrentBody.CodeName != "Earth" || !(flight.CurrentBody.AtmosphereHeight > 0))
            return default;
        double altitude = flight.AltitudeAboveSeaLevel;
        if (!double.IsFinite(altitude)) return default;
        float fraction = (float)(Math.Max(0, altitude) / flight.CurrentBody.AtmosphereHeight);
        float weight = 1 - Mathf.SmoothStep(.45f, .90f, fraction);
        if (weight <= 0) return default;
        var sun = LaunchSiteSun(flight, referenceAngle);
        if (sun.Magnitude <= .5) return default;
        float day = Mathf.SmoothStep(-.055f, .32f, (float)sun.X);
        // Igual que ToScreen: tangente a la derecha y vertical local hacia arriba.
        return new(new Vector2((float)sun.Y, (float)-sun.X), day, weight);
    }

    internal readonly record struct FlightHullPalette(Color First, Color Ridge, Color Last, float Position);
    internal static FlightHullPalette? ResolveFlightHullPalette(PartInstance part, Color painted, Vector2 axis,
        float shortSide, FlightHullLight light)
    {
        if (light.Weight <= 0 || shortSide < 6 || part.Definition.Category == PartCategory.Command
            || part.Definition.Id is "heat_shield_2x1" or "parachute_2x1")
            return null;

        // Un tanque redondo marca más forma que una unión o una boquilla oscura.
        float material = part.Definition.Category switch
        {
            PartCategory.FuelTank => 1,
            PartCategory.Aerodynamic => .85f,
            PartCategory.Structural => .70f,
            PartCategory.Engine or PartCategory.Rcs => .44f,
            _ => .57f
        };
        float side = Mathf.Clamp(axis.Dot(light.Sun), -1, 1) * light.Day;
        float strength = material * light.Weight;
        float ambient = -.064f * (1 - light.Day);
        float edges = -.047f * light.Day;
        float lateral = .115f * side;
        return new(HullColor(painted, 1 + strength * (ambient + edges - lateral)),
            HullColor(painted, 1 + strength * (ambient + .067f * light.Day)),
            HullColor(painted, 1 + strength * (ambient + edges + lateral)), .5f + .18f * side);
    }

    private bool DrawFlightHullPanel(PartInstance part, Vector2[] corners, Color painted, FlightHullLight light)
    {
        if (light.Weight <= 0 || ResolveFlightHullPalette(part, painted,
            (corners[1] - corners[0]).Normalized(), ShortSideOf(corners), light) is not { } shades)
            return false;
        _flightHullPoints[0] = corners[0];
        _flightHullPoints[1] = corners[0].Lerp(corners[1], shades.Position);
        _flightHullPoints[2] = corners[1];
        _flightHullPoints[3] = corners[3];
        _flightHullPoints[4] = corners[3].Lerp(corners[2], shades.Position);
        _flightHullPoints[5] = corners[2];
        _flightHullColors[0] = _flightHullColors[3] = shades.First;
        _flightHullColors[1] = _flightHullColors[4] = shades.Ridge;
        _flightHullColors[2] = _flightHullColors[5] = shades.Last;
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), FlightHullPanelIndices,
            _flightHullPoints, _flightHullColors);
        return true;
    }

    private static Color HullColor(Color chosen, float factor)
    {
        // Factor común RGB (sin teñir), incluso pinturas al máximo de un canal.
        float peak = Mathf.Max(chosen.R, Mathf.Max(chosen.G, chosen.B));
        if (peak > 0) factor = Mathf.Min(factor, 1 / peak);
        return new(chosen.R * factor, chosen.G * factor, chosen.B * factor, chosen.A);
    }
}
