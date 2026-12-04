using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal OrbitalMapCenter MapCenter { get; private set; }

    internal void SetMapCenter(OrbitalMapCenter center)
    {
        if (MapCenter == center)
            return;
        MapCenter = center;
        QueueRedraw();
    }

    internal static bool CanCenterMap(FlightSimulator sim, OrbitalMapCenter center)
        => center is OrbitalMapCenter.Normal or OrbitalMapCenter.Ship
            || LocalMapCenterBody(sim, center) is not null;

    // Al navegar desde otro sistema no se anuncia un viaje. Sólo se centran
    // Tierra/Luna cuando son el cuerpo actual o su vecino jerárquico directo.
    private static CelestialBody? LocalMapCenterBody(FlightSimulator sim, OrbitalMapCenter center)
    {
        string code = center switch
        {
            OrbitalMapCenter.Earth => "Earth",
            OrbitalMapCenter.Moon => "Moon",
            _ => string.Empty,
        };
        if (code.Length == 0)
            return null;

        var current = sim.CurrentBody;
        if (current.CodeName == code)
            return current;
        if (current.Parent is { } parent && parent.CodeName == code && current.CodeName == "Moon")
            return parent;
        if (current.CodeName != "Earth")
            return null;
        foreach (var body in sim.World.Bodies)
        {
            if (ReferenceEquals(body.Parent, current) && body.CodeName == code)
                return body;
        }
        return null;
    }

    // Usa el vínculo orbital local en doble precisión y no resta dos
    // posiciones astronómicas casi iguales para reencontrar a la nave.
    private Vec2d NeighborMapCenterOffset(CelestialBody focus)
    {
        var current = Sim.CurrentBody;
        if (ReferenceEquals(focus, current))
            return Vec2d.Zero;
        if (ReferenceEquals(focus.Parent, current) && focus.Orbit is { } childOrbit)
            return childOrbit.PositionAt(Sim.Time);
        if (ReferenceEquals(current.Parent, focus) && current.Orbit is { } parentOrbit)
            return parentOrbit.PositionAt(Sim.Time) * -1;
        return Vec2d.Zero;
    }

    private (Vector2 Center, double Scale) FrameMapCenter(Vector2 size, double normalScale)
    {
        Vec2d offset = MapCenter == OrbitalMapCenter.Ship ? Sim.RigidBody.Position : Vec2d.Zero;
        double scale = normalScale;
        if (LocalMapCenterBody(Sim, MapCenter) is { } focus && !ReferenceEquals(focus, Sim.CurrentBody))
        {
            offset = NeighborMapCenterOffset(focus);
            double distance = offset.Magnitude;
            if (distance > 0 && double.IsFinite(distance))
                scale = System.Math.Min(normalScale, size.Y * 0.39 / distance * Zoom);
        }
        // El parámetro Center sigue siendo el origen del cuerpo actual.
        // Todas las marcas, trayectorias y selecciones heredan el mismo marco.
        return (ToScreen(Vec2d.Zero, offset, size * 0.5f, scale, 0), scale);
    }

    private void DrawMapCenterNeighbor(MapDisc disc)
    {
        var focus = LocalMapCenterBody(Sim, MapCenter);
        if (focus is null || ReferenceEquals(focus, Sim.CurrentBody))
            return;
        Vector2 point = MapPoint(disc, NeighborMapCenterOffset(focus));
        float radius = Mathf.Max(4.5f, (float)(focus.Radius * disc.Scale));
        if (!ReferenceEquals(focus, Target))
        {
            DrawCircle(point, radius, Color(focus.MapColor));
            RecordBodyMarker(focus, point, radius);
        }
        DrawArc(point, radius + 3, 0, Mathf.Tau, 32, new Color(0.73f, 0.96f, 1), 1.5f, true);
    }
}
