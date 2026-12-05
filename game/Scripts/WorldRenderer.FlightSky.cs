using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Game;

// Sólo cielo de la cámara de vuelo. No modifica la luz de naves, suelo/agua ni simulación.
public partial class WorldRenderer
{
    private const int SkyColumns = 6;
    private const int SkyRows = 6;
    private static readonly bool FlightSkyOff = OS.GetEnvironment("ORS_DIAG_FLIGHT_SKY_OFF") == "1";

    private static readonly int[] FlightSkyIndices = BuildFlightSkyIndices();
    private readonly Vector2[] _flightSkyVertices = new Vector2[(SkyColumns + 1) * (SkyRows + 1)];
    private readonly Color[] _flightSkyGrid = new Color[(SkyColumns + 1) * (SkyRows + 1)];
    private Vector2 _flightSkySize;
    internal bool FlightSkyUsePreviousForTest { get; set; }
    internal int FlightSkyDrawsForTest { get; private set; }

    internal readonly record struct FlightSkyState(float Thickness, float Day, float Dusk, float SunSide, float Phase);

    internal static FlightSkyState ResolveFlightSky(CelestialBody body, Vec2d position, double altitude, double time)
    {
        if (body.Atmosphere is not { SurfaceDensity: > 0, Height: > 0 } air || position.Magnitude < 1
            || !double.IsFinite(time) || !double.IsFinite(altitude))
            return default;

        altitude = Math.Max(0, altitude);
        float fraction = (float)(altitude / air.Height);
        if (fraction >= 1)
            return default;

        CelestialBody star = body;
        while (star.Parent is { } parent) star = parent;
        var sun = star.SolarSystemPosition(time) - body.SolarSystemPosition(time);
        double length = sun.Magnitude;
        if (!(length > 0) || !double.IsFinite(length))
            return default;

        var localSun = (sun / length).Rotate(-position.AngleRadians);
        // El sensor es la vertical local, no la orientación de la nave ni de la cámara.
        float elevation = (float)localSun.X;
        float day = Mathf.SmoothStep(-.055f, .29f, elevation);
        float dusk = 1 - Mathf.SmoothStep(.025f, .37f, Mathf.Abs(elevation + .025f));
        dusk *= 1 - day * .55f;
        float trueDensity = (float)Math.Clamp(body.AtmosphericDensity(altitude) / air.SurfaceDensity, 0, 1);
        // Cola óptica suave y continua en el borde, sin cambiar el límite de la atmósfera.
        float column = (1 - Mathf.SmoothStep(.18f, 1f, fraction)) * (.44f + .56f * Mathf.Sqrt(trueDensity));
        float phase = (float)(Math.IEEERemainder(time, 1800) / 1800 * Math.Tau);
        return new(column, day, dusk, (float)localSun.Y, phase);
    }

    internal static Color FlightSkyAt(FlightSkyState sky, float u, float v)
    {
        float horizon = Mathf.SmoothStep(.12f, .94f, v);
        Color dark = new(.024f, .039f, .088f);
        Color blue = new(.145f + .095f * horizon, .265f + .115f * horizon, .425f + .105f * horizon);
        Color result = dark.Lerp(blue, sky.Day);
        // El resplandor atmosférico nace cerca del horizonte del lado del Sol,
        // sin círculo de lente ni elementos que invadan el centro de la nave.
        float sunX = .5f + .33f * sky.SunSide;
        float spread = 1 - Mathf.SmoothStep(0, .66f, Mathf.Abs(u - sunX));
        float band = horizon * horizon;
        Color warm = new(.41f, .19f, .105f);
        result = result.Lerp(warm, sky.Dusk * band * (.21f + .72f * spread));
        float glow = sky.Dusk * band * spread * spread;
        result.R += .055f * glow;
        result.G += .021f * glow;
        // La bruma usa el reloj del juego: no hay animación de pared, aleatoria ni vacía.
        float haze = Mathf.Sin(7.7f * u + 2.4f * v + sky.Phase) * .5f + .5f;
        float soft = sky.Thickness * band * (.006f + .014f * haze) * (.25f + .75f * Mathf.Max(sky.Day, sky.Dusk));
        result.R += soft;
        result.G += soft * 1.15f;
        result.B += soft * 1.3f;
        // Con el Sol alto, la dispersión de la capa baja oculta el campo estelar.
        // En altura vuelve a transparentar gradualmente, hasta el vacío original.
        float baseAlpha = sky.Thickness * (.24f + .76f * Mathf.Max(sky.Day, sky.Dusk * .85f));
        result.A = 1 - (1 - baseAlpha) * (1 - sky.Day * Mathf.SmoothStep(.70f, .94f, sky.Thickness));
        return result;
    }

    private void DrawFlightSky(CelestialBody body, Vec2d position, Vector2 size)
    {
        double altitude = Math.Max(Sim.AltitudeAboveSeaLevel, 0);
        if (FlightSkyOff || FlightSkyUsePreviousForTest)
        {
            double surface = body.Atmosphere?.SurfaceDensity ?? 0;
            double density = body.AtmosphericDensity(altitude);
            if (density > 0 && surface > 0)
                DrawRect(new Rect2(Vector2.Zero, size), new Color(.20f, .45f, .90f, (float)Math.Clamp(density / surface * .35, 0, .35)));
            return;
        }

        var sky = ResolveFlightSky(body, position, altitude, Sim.Time);
        if (sky.Thickness <= 0 || size.X <= 0 || size.Y <= 0)
            return;

        int stride = SkyColumns + 1;
        bool resized = _flightSkySize != size;
        for (int y = 0; y <= SkyRows; y++)
        for (int x = 0; x <= SkyColumns; x++)
        {
            float u = (float)x / SkyColumns, v = (float)y / SkyRows;
            int index = y * stride + x;
            if (resized)
                _flightSkyVertices[index] = new(size.X * u, size.Y * v);
            _flightSkyGrid[index] = FlightSkyAt(sky, u, v);
        }

        _flightSkySize = size;
        // Si hay nubes, componer el gradiente y ambos estratos antes de pintar
        // para no repetir el mezclado de grandes áreas a 1080p.
        if (TryPaintComposedSky(body, position, altitude, size, sky))
        {
            FlightSkyDrawsForTest++;
            return;
        }
        // Una orden y una malla indexada reutilizada para los demás casos.
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), FlightSkyIndices, _flightSkyVertices, _flightSkyGrid);
        FlightSkyDrawsForTest++;
        PaintFlightClouds(body, position, altitude, size, sky);
    }

    private static int[] BuildFlightSkyIndices()
    {
        int[] indices = new int[SkyColumns * SkyRows * 6];
        int stride = SkyColumns + 1, n = 0;
        for (int y = 0; y < SkyRows; y++)
        for (int x = 0; x < SkyColumns; x++)
        {
            int p = y * stride + x, q = p + stride;
            indices[n++] = p; indices[n++] = p + 1; indices[n++] = q + 1;
            indices[n++] = p; indices[n++] = q + 1; indices[n++] = q;
        }
        return indices;
    }
}
