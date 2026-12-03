using System.Collections.Generic;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal readonly record struct BodyMarker(CelestialBody Body, Vector2 Center, float Radius);

    private enum BodyMarkerView { None, Orbital, System }
    private readonly List<BodyMarker> _bodyMarkers = new();
    private BodyMarkerView _bodyMarkerView;
    private Vector2 _bodyMarkerSize;
    private CelestialBody? _bodyMarkerCentral;
    private double _bodyMarkerZoom;

    internal IReadOnlyList<BodyMarker> LastBodyMarkers => _bodyMarkers;

    private BodyMarkerView CurrentBodyMarkerView
        => SystemView ? BodyMarkerView.System : MapMode ? BodyMarkerView.Orbital : BodyMarkerView.None;

    private void BeginBodyMarkerFrame(Vector2 size)
    {
        _bodyMarkers.Clear();
        _bodyMarkerView = CurrentBodyMarkerView;
        _bodyMarkerSize = size;
        _bodyMarkerCentral = Sim?.CurrentBody;
        _bodyMarkerZoom = Zoom;
    }

    private void RecordBodyMarker(CelestialBody body, Vector2 point, float radius)
    {
        if (!point.IsFinite() || !float.IsFinite(radius) || radius <= 0f)
            return;

        var diameter = new Vector2(radius, radius);
        var bounds = new Rect2(point - diameter, diameter * 2f);
        if (new Rect2(Vector2.Zero, _bodyMarkerSize).Intersects(bounds))
            _bodyMarkers.Add(new BodyMarker(body, point, radius));
    }

    internal CelestialBody? HitBodyMarker(Vector2 inputPoint)
    {
        if (_bodyMarkerView is BodyMarkerView.None || _bodyMarkerView != CurrentBodyMarkerView
            || !ReferenceEquals(_bodyMarkerCentral, Sim?.CurrentBody)
            || _bodyMarkerSize != GetViewportRect().Size || _bodyMarkerZoom != Zoom)
            return null;

        Vector2 point = GetGlobalTransformWithCanvas().AffineInverse() * inputPoint;
        if (!new Rect2(Vector2.Zero, _bodyMarkerSize).HasPoint(point))
            return null;

        // El disco real tiene prioridad sobre la tolerancia; en un solape
        // prevalece el último disco dibujado, el que el jugador tiene delante.
        for (int i = _bodyMarkers.Count - 1; i >= 0; i--)
        {
            BodyMarker marker = _bodyMarkers[i];
            if (point.DistanceSquaredTo(marker.Center) <= marker.Radius * marker.Radius)
                return marker.Body;
        }

        // Una etiqueta desplazada no es otro blanco de clic. Que su texto pase
        // cerca del disco no debe decidir el destino del puntero.
        if (_bodyMarkerView is BodyMarkerView.Orbital && MapLabelContains(point))
            return null;

        // Para discos pequeños, admite hasta ocho píxeles desde el borde.
        // Si hay varios, el borde más cercano es el que decide.
        CelestialBody? nearest = null;
        float best = 8.0f;
        for (int i = _bodyMarkers.Count - 1; i >= 0; i--)
        {
            BodyMarker marker = _bodyMarkers[i];
            float gap = point.DistanceTo(marker.Center) - marker.Radius;
            if (gap < best)
            {
                best = gap;
                nearest = marker.Body;
            }
        }
        return nearest;
    }

    private bool MapLabelContains(Vector2 point)
    {
        foreach (MapLabel label in _mapLabels)
        {
            if (label.Rect.HasPoint(point))
                return true;
        }
        return false;
    }
}
