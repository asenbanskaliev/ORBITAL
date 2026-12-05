using System.Collections.Generic;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

// Sólo geometría de lectura: usa exactamente los puntos emitidos por el mapa
// del juego. No modifica la cámara, la proyección ni la física.
public partial class WorldRenderer
{
    internal System.Func<bool>? ObjectiveGeometryWanted { get; set; }
    private readonly List<Rect2> _objectivePathBounds = new();
    private (Vector2 Size, double Zoom, CelestialBody? Body) _objectiveGeometry;

    private void BeginObjectiveSlotFrame(Vector2 size)
    {
        _objectiveGeometry = ObjectiveGeometryWanted?.Invoke() == true ? (size, Zoom, Sim.CurrentBody) : default;
        _objectivePathBounds.Clear();
    }

    private void RecordObjectivePath(Vector2[] points)
    {
        if (_objectiveGeometry.Body is null) return;
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 a = points[i - 1], b = points[i];
            if (a.IsFinite() && b.IsFinite())
                _objectivePathBounds.Add(new Rect2(a.Min(b), (a - b).Abs()).Grow(4));
        }
    }

    internal bool MapObjectiveSlotClear(Rect2 slot, Vector2 size)
    {
        if (!MapMode || SystemView || _objectiveGeometry != (size, (double)Zoom, Sim.CurrentBody))
            return false; // no se presupone que el hueco sigue libre al cambiar el zoom
        var check = slot.Grow(3);
        foreach (var edge in _objectivePathBounds)
            if (edge.Intersects(check)) return false;
        foreach (var label in MapLabels)
            if (label.Rect.Grow(5).Intersects(check)) return false;

        var disc = MapDiscFor(size);
        var ship = MapPoint(disc, Sim.RigidBody.Position);
        if (Marker(ship, 32)) return false;
        foreach (var marker in MapMarkers)
            if (Marker(marker.Position, marker.Radius + 10)) return false;

        // El cuerpo central y los aros no pasan por DrawOrbit.
        float atmosphere = (float)((Sim.CurrentBody.Radius + Sim.CurrentBody.AtmosphereHeight) * disc.Scale);
        if (Distance(disc.Center) <= atmosphere + 4) return false;
        if (Target is { } target)
        {
            var relative = target.SolarSystemPosition(Sim.Time) - Sim.CurrentBody.SolarSystemPosition(Sim.Time);
            float radius = (float)((target.Orbit?.SemiMajorAxis ?? relative.Magnitude) * disc.Scale);
            if (Marker(MapPoint(disc, relative), 16) || CircleTouches(disc.Center, radius)) return false;
        }
        if (Node is { } node && Marker(MapPoint(disc, node.NodeState.Position), 25)) return false;
        return true;

        bool Marker(Vector2 point, float radius) => point.IsFinite() && Distance(point) <= radius;
        float Distance(Vector2 point)
            => point.DistanceTo(point.Clamp(check.Position, check.End));
        bool CircleTouches(Vector2 center, float radius)
        {
            float farSq = Mathf.Max((center - check.Position).LengthSquared(), (center - check.End).LengthSquared());
            farSq = Mathf.Max(farSq, (center - new Vector2(check.Position.X, check.End.Y)).LengthSquared());
            farSq = Mathf.Max(farSq, (center - new Vector2(check.End.X, check.Position.Y)).LengthSquared());
            return Distance(center) <= radius + 4 && Mathf.Sqrt(farSq) >= radius - 4;
        }
    }
}
