using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const int MarsMotionSlot = 2;
    private const int MarsMotionTextureSize = 384;
    private const double MaxMarsMotionWarp = 2_500.0;
    private readonly bool _marsMotionEnabled =
        System.Environment.GetEnvironmentVariable("ORS_DIAG_MAP_PLANET_MOTION_OFF") != "1";
    private readonly bool _rockyMotionEnabled =
        System.Environment.GetEnvironmentVariable("ORS_DIAG_MAP_ROCKY_MOTION") == "1";
    private int _rockyMotionOwner = -1;
    private static readonly MapPlanetPaint EarthLivePaint = new(
        "res://Shaders/map_planet_observatory.gdshader",
        "res://Assets/PlanetMaps/earth-surface.jpg", "res://Assets/PlanetMaps/earth-detail.jpg",
        new Color(.035f, .081f, .123f));

    private int RockySlot => Sim?.CurrentBody.CodeName switch
    {
        "Mars" when _marsMotionEnabled => MarsMotionSlot,
        "Mercury" when _rockyMotionEnabled => 3,
        "Earth" when _rockyMotionEnabled => 0,
        _ => -1,
    };

    private bool UseRockyMotion(int slot) => slot >= 0 && slot == RockySlot;
    private MarsMotionFrame? _marsLastFrame;
    private double? _marsLastSeenTime;
    private ulong _marsLastSeenWall;
    private ulong _marsLastSubmission;
    private bool _marsMotionSubmitted;
    private int _marsStableMarks;
    private double _marsMotionLastCpu;
    internal bool MapPlanetMotionPaused { get; set; }
    internal int MapMarsMotionCompleted { get; private set; }
    internal double MapMarsMotionLastCpuMs => _marsMotionLastCpu;
    internal ulong MapMarsMotionMinGapMs { get; private set; } = ulong.MaxValue;
    internal Vector3? MapMarsMotionSun => _marsLastFrame?.Sun;
    internal float? MapMarsMotionLongitude => _marsLastFrame?.Longitude;

    internal bool MapMarsMotionMeasure { get; set; }
    internal readonly record struct MarsMotionCost(double Submit, double FrameWait, double Readback, double Mask, double Upload);
    internal System.Collections.Generic.List<MarsMotionCost> MapMarsMotionCosts { get; } = new();
    private void RecordMarsMotionCost(double submit, double wait, double read, double mask, double upload)
        => MapMarsMotionCosts.Add(new MarsMotionCost(submit, wait, read, mask, upload));

    private readonly record struct MarsMotionFrame(Vector3 Sun, float Longitude);
    private ulong MarsMotionIntervalMs => _marsMotionLastCpu > 20.0 ? 1000UL : 500UL;

    private bool CanAnimateRocky(int slot)
    {
        if (!UseRockyMotion(slot) || (_rockyMotionOwner == slot && _marsGpuUnavailable)
            || !MayBakeMapPlanet() || MapPlanetMotionPaused || !MapMode || SystemView
            || Sim.Warp.Speed > MaxMarsMotionWarp)
            return false;
        Vector2 size = GetViewportRect().Size;
        MapDisc disc = MapDiscFor(size);
        return float.IsFinite(disc.Radius) && disc.Radius >= MapPlanetVolumeMinRadius
            && new Rect2(Vector2.Zero, size).Intersects(new Rect2(disc.Center - Vector2.One * disc.Radius,
                Vector2.One * (disc.Radius * 2f)));
    }

    private MarsMotionFrame? ReadRockyMotion(int slot, CelestialBody body, Vector2 size)
    {
        if (!ReferenceEquals(body, Sim.CurrentBody) || !CanAnimateRocky(slot))
            return null;
        if (_rockyMotionOwner != slot)
        {
            // Si aún se presenta un buffer del cuerpo anterior, deja terminar
            // ese ticket antes de liberar sus recursos. Nunca se muestra en el nuevo.
            if (_rockyMotionOwner >= 0 && _mapPlanetPending[_rockyMotionOwner])
                return null;
            ResetRockyMotion(slot);
        }
        double now = Sim.Time;
        // Resulta de la proyección real, que permuta X/Y en el mapa cercano;
        // invertir sólo Y de pantalla para el shader. Z=0 es el propio plano
        // orbital del simulador, no una fase 3D de una fecha astronómica.
        CelestialBody sun = body;
        while (sun.Parent is { } parent)
            sun = parent;
        var relative = sun.SolarSystemPosition(now) - body.SolarSystemPosition(now);
        MapDisc disc = MapDiscFor(size);
        Vector2 projected = MapPoint(disc, relative) - disc.Center;
        double length = Math.Sqrt((double)projected.X * projected.X + (double)projected.Y * projected.Y);
        if (!double.IsFinite(length) || length <= 1e-7)
            return null;
        Vector3 direction = new((float)(projected.X / length), (float)(-projected.Y / length), 0);
        float longitude = (float)Math.IEEERemainder(body.RotationAt(now) - body.InitialRotation, Math.Tau);
        if (!float.IsFinite(longitude))
            return null;

        ulong wall = Time.GetTicksMsec();
        bool observedRecently = _marsLastSeenTime.HasValue && wall - _marsLastSeenWall <= 1500;
        double elapsed = now - (_marsLastSeenTime ?? now);
        _marsLastSeenTime = now;
        _marsLastSeenWall = wall;
        var sample = new MarsMotionFrame(direction, longitude);
        // Un salto (carga, warp o una vuelta entera) no pasa como un giro
        // suave por estar envuelto. Primero se confirma la nueva fase estable.
        double rawSpin = body.RotationPeriod == 0 ? 0 : Math.Abs(elapsed / body.RotationPeriod) * Math.Tau;
        if (!observedRecently || elapsed < 0 || rawSpin > .25)
        {
            _marsStableMarks = 0;
            if (_marsLastFrame.HasValue)
                return null;
        }
        else if (_marsStableMarks < 3)
        {
            _marsStableMarks++;
        }

        if (_marsMotionSubmitted && wall - _marsLastSubmission < MarsMotionIntervalMs)
            return null;
        if (_marsLastFrame is { } previous)
        {
            if (_marsStableMarks < 3)
                return null;
            double spin = Math.Abs(Math.IEEERemainder(longitude - previous.Longitude, Math.Tau));
            if (spin < .004 && direction.DistanceSquaredTo(previous.Sun) < .004f * .004f)
                return null;
        }
        return sample;
    }

    private void ResetRockyMotion(int slot)
    {
        for (int i = 0; i < _marsGpuBuffers.Length; ++i)
        {
            if (_marsGpuBuffers[i] is { } buffer && GodotObject.IsInstanceValid(buffer.View))
                buffer.View.QueueFree();
            _marsGpuBuffers[i] = null;
        }
        _marsGpuFront = -1;
        _rockyMotionOwner = slot;
        _marsGpuUnavailable = false;
        MapRockyMeasuredReliefBound = false;
        _marsLastFrame = null;
        _marsLastSeenTime = null;
        _marsStableMarks = 0;
        _marsMotionSubmitted = false;
        _marsMotionLastCpu = 0;
    }

    private void MarkMarsMotionRequest()
    {
        ulong now = Time.GetTicksMsec();
        if (_marsMotionSubmitted)
            MapMarsMotionMinGapMs = Math.Min(MapMarsMotionMinGapMs, now - _marsLastSubmission);
        _marsMotionSubmitted = true;
        _marsLastSubmission = now;
    }

    private void CommitMarsMotion(MarsMotionFrame sample, double cpuMs)
    {
        _marsLastFrame = sample;
        _marsMotionLastCpu = cpuMs;
        MapMarsMotionCompleted++;
    }
}
