using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Physics;

public enum SupportSide { Left, Right }

public readonly record struct SupportStroke(GridRect Closed, Vec2d Displacement)
{
    public GridRect Open => new(Closed.MinX + Displacement.X, Closed.MinY + Displacement.Y,
        Closed.MaxX + Displacement.X, Closed.MaxY + Displacement.Y);
}

public sealed class PlatformOpening
{
    internal PlatformOpening() { }
}

public readonly record struct SupportReceipt(PlatformOpening Opening, SupportSide Side, GridRect Observed);
public readonly record struct SupportPositions(GridRect Left, GridRect Right);

/// <summary>
/// Junta dos apoyos de desplazamiento lateral del juego mientras el casco está
/// fijo. No aplica fuerzas y no decide si una pieza soporta una carga real.
/// El llamador bloquea controles y comunica cambios de geometría/pose.
/// </summary>
public sealed class PlatformSupportAssembly
{
    private const double PoseTolerance = 1e-7;
    private const double ContactProbe = 1e-5;
    private const int Both = 3;
    private readonly SupportStroke _left;
    private readonly SupportStroke _right;
    private readonly bool _layoutClear;
    private PlatformSupportState _state = PlatformSupportState.Captured;
    private int _confirmed;

    public PlatformSupportAssembly(LaunchPadFootprint footprint, SupportStroke left, SupportStroke right)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        _left = left;
        _right = right;
        LeftClear = IsClear(footprint, left, -1);
        RightClear = IsClear(footprint, right, 1);
        // Los apoyos rectos salen en direcciones opuestas. Si están
        // ordenados al empezar, su separación nunca disminuye.
        _layoutClear = LeftClear && RightClear && left.Closed.MaxX <= right.Closed.MinX;
    }

    public bool LeftClear { get; }
    public bool RightClear { get; }
    public PlatformOpening? Opening { get; private set; }
    public bool CanSave => PlatformSupportSequence.CanSave(_state);
    public bool CanAccelerateTime => PlatformSupportSequence.CanAccelerateTime(_state);

    public PlatformSupportResult Advance(PlatformSupportCommand command, bool ready, SupportReceipt? receipt = null,
        bool layoutStillValid = true, bool saveInProgress = false, bool realTime = true,
        SupportPositions? currentPositions = null)
    {
        if (_state == PlatformSupportState.Opening && receipt is { } signal
            && Opening is not null && ReferenceEquals(signal.Opening, Opening))
        {
            if (signal.Side == SupportSide.Left && SamePose(signal.Observed, _left.Open)) _confirmed |= 1;
            if (signal.Side == SupportSide.Right && SamePose(signal.Observed, _right.Open)) _confirmed |= 2;
        }

        // Dos acuses correctos pueden describir instantes distintos. Para la
        // suelta se necesita además una sola foto de las dos poses actuales.
        bool bothOpenNow = _confirmed == Both && currentPositions is { } poses
            && SamePose(poses.Left, _left.Open) && SamePose(poses.Right, _right.Open);
        var result = PlatformSupportSequence.Advance(_state,
            new(command, ready, _layoutClear && layoutStillValid, bothOpenNow, saveInProgress, realTime));
        _state = result.State;
        if (result.Event == PlatformSupportEvent.OpeningStarted)
        {
            Opening = new();
            _confirmed = 0;
        }
        else if (result.Event is PlatformSupportEvent.Aborted or PlatformSupportEvent.Released)
        {
            Opening = null;
            _confirmed = 0;
        }

        return result;
    }

    private static bool IsClear(LaunchPadFootprint footprint, SupportStroke arm, int direction)
    {
        if (footprint.Bounds is null || !ValidBox(arm.Closed) || !ValidBox(arm.Open)
            || !(direction * arm.Displacement.X > PoseTolerance) || arm.Displacement.Y != 0)
            return false;

        // Un apoyo alejado no sostiene nada. El desplazamiento mínimo hacia
        // dentro sólo se usa para comprobar proximidad lateral, no para moverlo.
        var box = arm.Closed;
        double probe = -direction * ContactProbe;
        return footprint.Overlaps(new GridRect(box.MinX + probe, box.MinY, box.MaxX + probe, box.MaxY))
            && !footprint.SweepOverlaps(box, arm.Displacement);
    }

    private static bool ValidBox(GridRect box)
        => double.IsFinite(box.MinX) && double.IsFinite(box.MinY)
        && double.IsFinite(box.MaxX) && double.IsFinite(box.MaxY)
        && box.MaxX - box.MinX > PoseTolerance && box.MaxY - box.MinY > PoseTolerance;

    private static bool SamePose(GridRect actual, GridRect expected)
        => ValidBox(actual) && Math.Abs(actual.MinX - expected.MinX) <= PoseTolerance
        && Math.Abs(actual.MinY - expected.MinY) <= PoseTolerance
        && Math.Abs(actual.MaxX - expected.MaxX) <= PoseTolerance
        && Math.Abs(actual.MaxY - expected.MaxY) <= PoseTolerance;
}
