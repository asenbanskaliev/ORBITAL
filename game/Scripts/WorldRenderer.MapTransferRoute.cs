using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal sealed record MapDepartureRoute(CelestialBody Body, OrbitalState Start, ConicOrbit Orbit, double Duration, double? VisibleThrough = null)
    {
        public bool IsVisibleAt(double time) => time <= (VisibleThrough ?? Start.Time);
        public Vec2d PositionAtFraction(double portion) => portion == 0 ? Start.Position
            : Orbit.PositionAt(Start.Time + Duration * portion);
    }

    internal MapDepartureRoute? MapWindowRoute { get; set; }
    private readonly Vector2[] _mapDepartureTrace = new Vector2[161];

    private void DrawMapTransferRoute(Vector2 center, double scale, CelestialBody body)
    {
        if (MapWindowRoute is not { } route || route.Body != body || !route.IsVisibleAt(Sim.Time))
            return;
        for (int i = 0; i < _mapDepartureTrace.Length; i++)
        {
            var point = route.PositionAtFraction(i / (double)(_mapDepartureTrace.Length - 1));
            _mapDepartureTrace[i] = ToScreen(point, Vec2d.Zero, center, scale, 0);
            if (!_mapDepartureTrace[i].IsFinite()) return;
        }
        DrawPolyline(_mapDepartureTrace, MapTransferTraceInk, 1.5f, antialiased: true);
    }
}
