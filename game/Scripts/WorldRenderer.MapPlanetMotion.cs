using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const int MarsMotionSlot = 2;
    private const int MarsMotionTextureSize = 384;
    // Factores independientes del banco de Júpiter, activos sólo en 1080p.
    private readonly string? _jupiterMotionTrial = System.Environment.GetEnvironmentVariable("ORS_DIAG_JUPITER_MOTION_TRIAL");
    private readonly string? _venusMotionTrial = System.Environment.GetEnvironmentVariable("ORS_DIAG_VENUS_MOTION_TRIAL");
    private bool VenusTrial(string code) => _representativeMotion && code == "Venus" && _venusMotionTrial is "direct" or "cadence";
    private bool DirectTrial(string code) => (VenusTrial(code) && _venusMotionTrial == "direct")
        || (Jupiter1080Trial(code) && _jupiterMotionTrial == "direct");
    private bool Jupiter1080Trial(string code) =>
        _representativeMotion && code == "Jupiter" && GetViewportRect().Size.Y >= 1000;
    private int MotionTextureSize(string code) =>
        Jupiter1080Trial(code) && (_jupiterMotionTrial is "size" or "combined") ? 256 : MarsMotionTextureSize;
    private ulong MotionMinGap(string code) =>
        VenusTrial(code) || (Jupiter1080Trial(code) && (_jupiterMotionTrial is "cadence" or "combined" or "direct")) ? 1000UL : MarsMotionIntervalMs;
    internal (int Size, ulong GapMs) PlanetMotionTrialSettings(string code) => (DirectTrial(code) ? 0 : MotionTextureSize(code), MotionMinGap(code));
    private const double MaxMarsMotionWarp = 2_500.0;
    private readonly bool _marsMotionEnabled =
        System.Environment.GetEnvironmentVariable("ORS_DIAG_MAP_PLANET_MOTION_OFF") != "1";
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

    // Sólo opt-in del banco local. Marte conserva el alcance del piloto.
    private readonly bool _representativeMotion =
        System.Environment.GetEnvironmentVariable("ORS_DIAG_PLANET_MOTION_REPRESENTATIVE") == "1";

    private readonly record struct MarsMotionFrame(string Code, int Slot, Vector3 Sun, float Longitude);

    private bool MotionPilot(string code) => code == "Mars"
        || (_representativeMotion && code is ("Venus" or "Jupiter"));

    private string? _motionFocusCode;

    private void ObserveMotionFocus(string code)
    {
        if (_motionFocusCode == code)
            return;
        _motionFocusCode = code;
        _marsLastFrame = null;
        _marsLastSeenTime = null;
        _marsStableMarks = 0;
    }
    private ulong MarsMotionIntervalMs => _marsMotionLastCpu > 20.0 ? 1000UL : 500UL;

    private bool CanAnimateMars(string code)
    {
        if (!_marsMotionEnabled || _motionGpuUnavailable.Contains(code) || !MayBakeMapPlanet() || MapPlanetMotionPaused
            || !MotionPilot(code) || !MapMode || SystemView || Sim?.CurrentBody.CodeName != code
            || Sim.Warp.Speed > MaxMarsMotionWarp)
            return false;
        Vector2 size = GetViewportRect().Size;
        MapDisc disc = MapDiscFor(size);
        return float.IsFinite(disc.Radius) && disc.Radius >= MapPlanetVolumeMinRadius
            && new Rect2(Vector2.Zero, size).Intersects(new Rect2(disc.Center - Vector2.One * disc.Radius,
                Vector2.One * (disc.Radius * 2f)));
    }

    private MarsMotionFrame? ReadMarsMotion(CelestialBody body, Vector2 size, int slot, float phaseOffset)
    {
        string code = body.CodeName;
        if (!ReferenceEquals(body, Sim.CurrentBody) || !CanAnimateMars(code))
            return null;
        ObserveMotionFocus(code);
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
        float longitude = (float)Math.IEEERemainder(body.RotationAt(now) - body.InitialRotation + phaseOffset, Math.Tau);
        if (!float.IsFinite(longitude))
            return null;

        ulong wall = Time.GetTicksMsec();
        bool observedRecently = _marsLastSeenTime.HasValue && wall - _marsLastSeenWall <= 1500;
        double elapsed = now - (_marsLastSeenTime ?? now);
        _marsLastSeenTime = now;
        _marsLastSeenWall = wall;
        var sample = new MarsMotionFrame(code, slot, direction, longitude);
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

        if (_marsMotionSubmitted && wall - _marsLastSubmission < MotionMinGap(code))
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
