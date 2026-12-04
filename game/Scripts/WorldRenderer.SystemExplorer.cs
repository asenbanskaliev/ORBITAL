using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool SystemExplorerEnabled { get; set; }
    internal CelestialBody? SystemFocus { get; set; }
    internal CelestialBody? SystemGuideSelection { get; set; }
    internal string? LastDrawnSystemFocus { get; private set; }
    internal IReadOnlySet<string> LastDrawnSystemOrbits => _lastDrawnSystemOrbits;
    private readonly HashSet<string> _lastDrawnSystemOrbits = new();
    internal string? LastDrawnSystemGuideSelection { get; private set; }
    internal int LastSuppressedSystemGuideCount { get; private set; }

    internal readonly record struct SystemMarker(CelestialBody Body, Vector2 Point, Rect2 Label, bool Crowded);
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
        => SystemExplorerEnabled ? new Vector2(size.X * .5f, (size.Y - 32) * .5f) : size * .5f;

    private SystemMapFrame GetSystemFrame(Vector2 size)
        => new(Sim.World, Sim.Time, size.X, SystemExplorerEnabled ? Math.Max(1f, size.Y - 205) : size.Y,
            focus: SystemExplorerEnabled ? SystemFocusBody() : Sim.CurrentBody);

    internal IReadOnlyList<SystemMarker> GetSystemMarkers(Vector2 size)
    {
        var frame = GetSystemFrame(size);
        var center = SystemCenter(size);
        var bodies = Sim.World.BodiesByDepth().Where(b => b == frame.Focus || b.Parent == frame.Focus).ToArray();
        const float width = 90, height = 28, gap = 6;
        const float top = 72, edge = 12;
        float bottom = Math.Max(top, size.Y - 116 - height);
        float right = Math.Max(edge, size.X - edge - width);
        var result = new List<SystemMarker>(bodies.Length);
        var centers = bodies.Select(b => Project(frame.PositionOf(b), center, frame.Scale)).ToArray();
        for (int i = 0; i < bodies.Length; i++)
        {
            Vector2 point = centers[i];
            Vector2 prefer = point + new Vector2(point.X < center.X ? -width - 20 : 20, -height * .5f);
            // Las etiquetas se desplazan, nunca los cuerpos ni sus órbitas.
            // La cuadrícula sólo entrega posiciones de cartel sin colisiones.
            Rect2? pick = null;
            float best = float.PositiveInfinity;
            void Consider(Vector2 pos)
            {
                pos = new Vector2(Mathf.Clamp(pos.X, edge, right), Mathf.Clamp(pos.Y, top, bottom));
                Rect2 label = new(pos, new Vector2(width, height));
                if (result.Any(v => v.Label.Grow(gap).Intersects(label))
                    || centers.Any(p => label.Grow(9).HasPoint(p))) return;
                float cost = pos.DistanceSquaredTo(prefer);
                if (cost < best) { best = cost; pick = label; }
            }
            Consider(prefer);
            if (pick is null)
                for (float y = top; y <= bottom; y += height + gap)
                    for (float x = edge; x <= right; x += width + gap)
                        Consider(new Vector2(x, y));
            // Las posiciones reales próximas no tienen espacio para líneas simultáneas.
            // Conserva sus botones; al seleccionar uno aparece su enlace inequívoco.
            bool crowded = centers.Where((_, j) => i != j)
                .Any(other => other.DistanceSquaredTo(point) < 20f * 20f);
            if (pick is { } rect) result.Add(new(bodies[i], point, rect, crowded));
        }
        return result;
    }

    private void PaintSystemGuides(IReadOnlyList<SystemMarker> markers)
    {
        LastDrawnSystemGuideSelection = null;
        LastSuppressedSystemGuideCount = 0;
        var color = new Color(.40f, .57f, .70f, .76f);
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
            Vector2 closest = new(Mathf.Clamp(marker.Point.X, marker.Label.Position.X, marker.Label.End.X),
                Mathf.Clamp(marker.Point.Y, marker.Label.Position.Y, marker.Label.End.Y));
            DrawLine(marker.Point, closest, guideColor, selected ? 1.5f : 1f, true);
            DrawCircle(marker.Point, selected ? 3f : 2.5f, guideColor);
        }
    }
}
