using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool SystemExplorerEnabled { get; set; }
    internal bool SystemInnerPlanets { get; set; }
    internal bool SystemReferenceChart { get; set; }
    internal bool HasSystemReferenceChart => Sim.World.Settings.DifficultyScalesBodies
        && Sim.World.Root.CodeName == "Sun"
        && SolarChartEphemeris.TryPosition("Sun", Sim.Time, out _);
    internal bool SystemReferenceChartActive => SystemExplorerEnabled && SystemReferenceChart && HasSystemReferenceChart;

    // La oblicua pertenece a la carta de referencia, no al mapa de vuelo.
    // Una proyección ortográfica conserva el centro y la elipse; no inclina,
    // recoloca ni interpola los vectores heliocéntricos almacenados.
    internal const float SystemChartInclinationY = .82f;
    internal bool SystemChartInclinationEnabled { get; set; } = true;
    internal bool SystemChartCameraActive => SystemView && SystemReferenceChartActive && SystemChartInclinationEnabled;
    internal float SystemChartCameraZoom { get; private set; } = 1;
    internal Vector2 SystemChartCameraPan { get; private set; }
    internal bool IsSystemChartReframed => SystemChartCameraActive
        && (SystemChartCameraZoom != 1 || SystemChartCameraPan != Vector2.Zero);
    private float SystemChartYScale => SystemChartCameraActive ? SystemChartInclinationY : 1f;

    internal void ResetSystemChartCamera()
    {
        SystemChartCameraZoom = 1;
        SystemChartCameraPan = Vector2.Zero;
    }

    private Vector2 ClampSystemChartPan(Vector2 pan, Vector2 size)
        => pan.Clamp(-size * .20f, size * .20f);

    internal void MoveSystemChartCamera(Vector2 delta, Vector2 size)
    {
        if (!SystemChartCameraActive || !delta.IsFinite()) return;
        SystemChartCameraPan = ClampSystemChartPan(SystemChartCameraPan + delta, size);
        QueueRedraw();
    }

    internal void ZoomSystemChartCamera(bool inward, Vector2 pointer, Vector2 size)
    {
        if (!SystemChartCameraActive || !pointer.IsFinite()) return;
        float old = SystemChartCameraZoom;
        float next = SteppedChartZoom(old, inward);
        if (old == next) return;
        // La coordenada que queda bajo el puntero corresponde al mismo punto
        // mientras no intervengan los límites del borde de la carta.
        Vector2 fromCenter = pointer - SystemCenter(size) - SystemChartCameraPan;
        SystemChartCameraPan = ClampSystemChartPan(SystemChartCameraPan + fromCenter * (1f - next / old), size);
        SystemChartCameraZoom = next;
        QueueRedraw();
    }

    private static float SteppedChartZoom(float current, bool inward)
        => Mathf.Clamp(inward ? current * 1.12f : current / 1.12f, .8f, 1.60f);

    // Conversión de una UA a las distancias comprimidas del mundo de fábrica.
    private double ChartAu => Sim.World.Scaling.ApplyLength(7_480_000_000.0);
    private Vec2d SystemChartAbsolute(CelestialBody body)
    {
        if (!SystemReferenceChartActive) return body.SolarSystemPosition(Sim.Time);
        if (SolarChartEphemeris.TryPosition(body.CodeName, Sim.Time, out var au)) return au * ChartAu;
        return body.Parent is { } parent && body.Orbit is { } orbit
            ? SystemChartAbsolute(parent) + orbit.PositionAt(Sim.Time)
            : body.SolarSystemPosition(Sim.Time);
    }

    private Vec2d SystemChartPosition(CelestialBody body, SystemMapFrame frame)
        => SystemReferenceChartActive ? SystemChartAbsolute(body) - SystemChartAbsolute(frame.Focus) : frame.PositionOf(body);

    private Vec2d SystemChartOrbitPoint(CelestialBody body, double fraction)
        => SystemReferenceChartActive && body.Parent == Sim.World.Root
            && SolarChartEphemeris.TryOrbitPoint(body.CodeName, Sim.Time, fraction * Math.Tau, out var au)
            ? au * ChartAu
            : body.Orbit!.PositionAt(Sim.Time + body.Orbit.Period * fraction);

    internal double SystemChartLightAngle(CelestialBody body)
    {
        var light = SystemChartAbsolute(Sim.World.Root) - SystemChartAbsolute(body);
        return Math.Atan2(-light.Y * SystemChartYScale, light.X);
    }

    internal double SystemChartSpinAngle(CelestialBody body)
        // Marca de giro esquemática; no es una longitud cartográfica observada.
        => -body.RotationAt(Sim.Time);

    internal string SystemChartDateLabel
        => new DateTime(2026, 1, 1).AddSeconds(Sim.Time).ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

    internal bool HasSystemInnerPlanets => Sim.World.Bodies.Any(b => b.Parent == Sim.World.Root
        && b.Orbit is { IsClosed: true, Period: > 0 } && IsInnerPlanet(b));

    private static bool IsInnerPlanet(CelestialBody body)
        => body.CodeName is "Mercury" or "Venus" or "Earth" or "Mars";

    internal bool IsInnerSystemFocus(CelestialBody focus)
        => SystemExplorerEnabled && SystemInnerPlanets && focus == Sim.World.Root;

    private bool IsChildInSystemChart(CelestialBody body, CelestialBody focus)
        => body.Parent == focus && (!IsInnerSystemFocus(focus) || IsInnerPlanet(body));

    internal bool IsBodyInSystemChart(CelestialBody body)
    {
        var focus = SystemFocusBody();
        return body == focus || IsChildInSystemChart(body, focus);
    }
    internal CelestialBody? SystemFocus { get; set; }
    internal CelestialBody? SystemGuideSelection { get; set; }
    internal string? LastDrawnSystemFocus { get; private set; }
    internal IReadOnlySet<string> LastDrawnSystemOrbits => _lastDrawnSystemOrbits;
    private readonly HashSet<string> _lastDrawnSystemOrbits = new();
    private readonly Dictionary<string, Vector2> _lastSystemOrbitStart = new();
    internal IReadOnlyDictionary<string, Vector2> LastSystemOrbitStart => _lastSystemOrbitStart;
    internal string? LastDrawnSystemGuideSelection { get; private set; }
    internal int LastSuppressedSystemGuideCount { get; private set; }

    internal readonly record struct SystemMarker(CelestialBody Body, Vector2 Point, Rect2 Label, bool Crowded, float Radius);
    internal CelestialBody SystemFocusBody()
        => SystemFocus is { } focus && Sim.World.Bodies.Contains(focus) ? focus : Sim.World.Root;

    internal static string LocalizedBodyName(CelestialBody body)
    {
        bool es = Localization.Current != Language.English;
        return body.CodeName switch
        {
            "Sun" => es ? "Sol" : "Sun",
            "Mercury" => es ? "Mercurio" : "Mercury",
            "Earth" => es ? "Tierra" : "Earth",
            "Moon" => es ? "Luna" : "Moon",
            "Mars" => es ? "Marte" : "Mars",
            "Jupiter" => es ? "Júpiter" : "Jupiter",
            "Saturn" => es ? "Saturno" : "Saturn",
            "Uranus" => es ? "Urano" : "Uranus",
            "Neptune" => es ? "Neptuno" : "Neptune",
            "Titan" => es ? "Titán" : "Titan",
            "Enceladus" or "Tethys" or "Rhea" or "Iapetus" => es ? body.DisplayName : body.CodeName,
            _ => body.DisplayName,
        };
    }

    private Vector2 SystemCenter(Vector2 size)
    {
        var fitted = SystemExplorerEnabled ? new Vector2(size.X * .5f, (size.Y - 32) * .5f) : size * .5f;
        return SystemChartCameraActive ? fitted + ClampSystemChartPan(SystemChartCameraPan, size) : fitted;
    }

    private SystemMapFrame GetSystemFrame(Vector2 size)
        => new(Sim.World, Sim.Time, size.X, SystemExplorerEnabled ? Math.Max(1f, size.Y - 205) : size.Y,
            focus: SystemExplorerEnabled ? SystemFocusBody() : Sim.CurrentBody);

    // La carta amplía el vecindario del foco cuando el sistema tiene
    // muchos radios distintos. Mapa orbital y núcleo no usan esta proyección.
    internal bool UsesSystemOverviewScale(Vector2 size) => GetSystemOverviewScale(GetSystemFrame(size), size) is not null;

    private (double Edge, double Knee, float Radius)? GetSystemOverviewScale(SystemMapFrame frame, Vector2 size)
    {
        if (!SystemExplorerEnabled) return null;
        double edge = 0, nearest = double.PositiveInfinity;
        int count = 0;
        foreach (var child in Sim.World.Bodies)
        {
            if (!IsChildInSystemChart(child, frame.Focus) || child.Orbit is not { IsClosed: true, Period: > 0 } orbit
                || !double.IsFinite(orbit.Apoapsis) || orbit.Periapsis <= 0) continue;
            edge = Math.Max(edge, orbit.Apoapsis);
            nearest = Math.Min(nearest, orbit.Periapsis);
            count++;
        }
        if (!(edge > 0) || !double.IsFinite(nearest)
            || (frame.Focus != Sim.World.Root && (count < 6 || edge < 8 * nearest))) return null;
        return (edge, nearest * .55, Math.Max(1f, Math.Min(size.X - 112, size.Y - 220) * .5f));
    }

    private static double SystemRadiusOnChart(double radius, (double Edge, double Knee, float Radius) scale)
        => scale.Radius * Math.Log(1 + radius / scale.Knee) / Math.Log(1 + scale.Edge / scale.Knee);

    private Vector2 ProjectSystem(Vec2d relative, Vector2 center, SystemMapFrame frame,
        (double Edge, double Knee, float Radius)? overview)
    {
        double pixelScale = frame.Scale;
        if (overview is { } scale)
        {
            double radius = relative.Magnitude;
            if (!(radius > 0) || !double.IsFinite(radius)) return center;
            pixelScale = SystemRadiusOnChart(radius, scale) / radius;
        }
        if (!SystemChartCameraActive) return Project(relative, center, pixelScale);
        pixelScale *= SystemChartCameraZoom;
        return new Vector2(center.X + (float)(relative.X * pixelScale),
            center.Y - (float)(relative.Y * pixelScale * SystemChartInclinationY));
    }

    private float SystemDiscRadius(CelestialBody body, SystemMapFrame frame, Vector2 size,
        (double Edge, double Knee, float Radius)? overview)
    {
        if (body != frame.Focus)
            return Mathf.Clamp(2.2f + 1.35f * Mathf.Log(1f + (float)(body.Radius / 3500d)),
                2.3f, frame.Focus == Sim.World.Root ? 7f : 4.5f);
        if (!Sim.World.Bodies.Any(b => b.Parent == body))
            return Mathf.Clamp(size.Y * .105f, 35, 83);
        if (overview is { } scale && body != Sim.World.Root)
            return Mathf.Clamp((float)SystemRadiusOnChart(body.Radius, scale), 8, 39);
        return SystemMapFrame.PixelRadius(body);
    }

    private ImageTexture? _systemDiscShade, _systemSunShade;

    private void PaintSystemDisc(CelestialBody body, Vector2 point, float radius, bool focus)
    {
        bool solar = body == Sim.World.Root;
        var shade = solar ? _systemSunShade ??= BuildSystemShade(true) : _systemDiscShade ??= BuildSystemShade(false);
        float orientation = solar ? 0f : (float)SystemChartLightAngle(body);
        var color = solar ? new Color(1f, .84f, .55f) : Color(body.MapColor);
        if (focus && !solar) color = color.Lightened(.11f);
        DrawSetTransform(point, orientation, Vector2.One);
        DrawTextureRect(shade, new Rect2(-Vector2.One * radius, Vector2.One * (radius * 2f)), false, color);
        DrawSetTransform(Vector2.Zero);
        if (!solar && focus && radius >= 12f && body.RotationPeriod != 0)
        {
            // La marca sigue el giro, mientras el terminador sigue al Sol.
            float spin = (float)SystemChartSpinAngle(body);
            Vector2 meridian = new(Mathf.Cos(spin), Mathf.Sin(spin));
            DrawLine(point + meridian * (radius * .63f), point + meridian * (radius * .84f),
                new Color(.86f, .91f, .99f, .67f), 1.15f, true);
        }
    }

    private static ImageTexture BuildSystemShade(bool solar)
    {
        const int dimension = 64;
        var rgba = new byte[dimension * dimension * 4];
        for (int y = 0; y < dimension; y++)
        for (int x = 0; x < dimension; x++)
        {
            float u = (x + .5f) * 2f / dimension - 1f, v = (y + .5f) * 2f / dimension - 1f;
            float radius = Mathf.Sqrt(u * u + v * v);
            if (radius > 1f) continue;
            float z = Mathf.Sqrt(Mathf.Max(0, 1f - radius * radius));
            float light = solar ? .55f + .44f * z
                : .36f + .64f * Mathf.Clamp(u * .81f + z * .61f, 0, 1);
            // Variación de albedo de símbolo, no cartografía ni detalles inventados.
            int i = (y * dimension + x) * 4;
            rgba[i] = (byte)(255 * light);
            rgba[i + 1] = (byte)((solar ? 248 : 255) * light);
            rgba[i + 2] = (byte)((solar ? 223 : 255) * light);
            rgba[i + 3] = (byte)(255 * Mathf.Clamp((1f - radius) * dimension * .68f, 0, 1));
        }
        using var image = Image.CreateFromData(dimension, dimension, false, Image.Format.Rgba8, rgba);
        return ImageTexture.CreateFromImage(image);
    }

    private static Vector2 ClosestSystemLabel(Rect2 label, Vector2 point)
        => new(Mathf.Clamp(point.X, label.Position.X, label.End.X), Mathf.Clamp(point.Y, label.Position.Y, label.End.Y));

    internal IReadOnlyList<SystemMarker> GetSystemMarkers(Vector2 size)
    {
        var frame = GetSystemFrame(size);
        var center = SystemCenter(size);
        var bodies = Sim.World.BodiesByDepth().Where(b => b == frame.Focus || IsChildInSystemChart(b, frame.Focus)).ToArray();
        const float width = 90, height = 28, gap = 7;
        const float top = 72, edge = 12;
        float bottom = Math.Max(top, size.Y - 130 - height);
        float right = Math.Max(edge, size.X - edge - width);
        var result = new List<SystemMarker>(bodies.Length);
        var overview = GetSystemOverviewScale(frame, size);
        var centers = bodies.Select(b => ProjectSystem(SystemChartPosition(b, frame), center, frame, overview)).ToArray();
        var radii = bodies.Select(b => SystemDiscRadius(b, frame, size, overview)).ToArray();
        for (int i = 0; i < bodies.Length; i++)
        {
            Vector2 point = centers[i];
            // Al salir del encuadre, un punto no deja un botón flotante en un
            // borde sin cuerpo. Volver a centrar recupera todos los rótulos.
            if (SystemChartCameraActive && (SystemChartCameraZoom != 1 || SystemChartCameraPan != Vector2.Zero)
                && !new Rect2(Vector2.Zero, size).Grow(radii[i]).HasPoint(point)) continue;
            float lead = radii[i] + (bodies[i] == frame.Focus ? 12 : 8);
            Vector2 prefer = point + new Vector2(point.X < center.X ? -width - lead : lead, -height * .5f);
            // Las etiquetas se desplazan, nunca los cuerpos ni sus órbitas.
            // La cuadrícula sólo entrega posiciones de cartel sin colisiones.
            Rect2? pick = null;
            float best = float.PositiveInfinity;
            void Consider(Vector2 pos)
            {
                pos = new Vector2(Mathf.Clamp(pos.X, edge, right), Mathf.Clamp(pos.Y, top, bottom));
                Rect2 label = new(pos, new Vector2(width, height));
                if (result.Any(v => v.Label.Grow(gap).Intersects(label))
                    || centers.Where((p, j) => label.Grow(radii[j] + 6f).HasPoint(p)).Any()) return;
                Vector2 end = ClosestSystemLabel(label, point);
                float cost = pos.DistanceSquaredTo(prefer);
                for (int j = 0; j < centers.Length; j++)
                {
                    if (j == i) continue;
                    Vector2 nearest = Geometry2D.GetClosestPointToSegment(centers[j], point, end);
                    if (nearest.DistanceSquaredTo(centers[j]) < (radii[j] + 3f) * (radii[j] + 3f))
                        cost += 2600f;
                }
                if (cost < best) { best = cost; pick = label; }
            }
            Consider(prefer);
            if (pick is null || best >= 2600f)
            {
                Consider(point + new Vector2(point.X < center.X ? lead : -width - lead, -height * .5f));
            }
            if (pick is null || best >= 2600f)
                for (float y = top; y <= bottom; y += height + gap)
                    for (float x = edge; x <= right; x += width + gap)
                        Consider(new Vector2(x, y));
            // Las posiciones reales próximas no tienen espacio para líneas simultáneas.
            // Conserva sus botones; al seleccionar uno aparece su enlace inequívoco.
            bool crowded = centers.Where((_, j) => i != j)
                .Any(other => other.DistanceSquaredTo(point) < 12f * 12f);
            if (pick is { } rect) result.Add(new(bodies[i], point, rect, crowded, radii[i]));
        }
        return result;
    }

    private void PaintSystemGuides(IReadOnlyList<SystemMarker> markers)
    {
        LastDrawnSystemGuideSelection = null;
        LastSuppressedSystemGuideCount = 0;
        var color = new Color(.41f, .57f, .71f, .51f);
        foreach (var marker in markers)
        {
            bool selected = ReferenceEquals(marker.Body, SystemGuideSelection);
            if (marker.Crowded && !selected)
            {
                LastSuppressedSystemGuideCount++;
                continue;
            }
            if (selected) LastDrawnSystemGuideSelection = marker.Body.CodeName;
            var guideColor = selected ? new Color(.57f, .82f, 1f) : color;
            Vector2 closest = ClosestSystemLabel(marker.Label, marker.Point);
            float clearance = marker.Radius + (marker.Body.CodeName == "Saturn" ? 6f : 2f);
            Vector2 path = closest - marker.Point;
            if (path.LengthSquared() > clearance * clearance)
                DrawLine(marker.Point + path.Normalized() * clearance, closest, guideColor, selected ? 1.4f : 1f, true);
            if (selected)
                DrawArc(marker.Point, clearance + 1f, 0, Mathf.Tau, 24, guideColor, 1f, true);
        }
    }
}
