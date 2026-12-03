using Ors.Core.Numerics;

namespace Ors.Core.Telemetry;

/// <summary>Test-only, allocation-free witness of sampled warp state in the FPS window.</summary>
public struct FpsWarpWindowEvidence
{
    private readonly bool _started;
    private double _lastSimTime;

    public int Samples { get; private set; }
    public int ValidSamples { get; private set; }
    public double WindowSeconds { get; private set; }
    public double SimulatedSeconds { get; private set; }

    public FpsWarpWindowEvidence(bool started, double simTime)
    {
        _started = started;
        _lastSimTime = simTime;
    }

    public void Observe(double interval, double simTime, bool expectedState)
    {
        double advance = simTime - _lastSimTime;
        _lastSimTime = simTime;
        Samples++;
        if (double.IsFinite(interval) && interval > 0.0 &&
            double.IsFinite(advance) && advance > 0.0 && expectedState)
        {
            ValidSamples++;
            WindowSeconds += interval;
            SimulatedSeconds += advance;
        }
    }

    public readonly bool Sustained(int frames, double seconds, bool finalOrbit)
        => _started && finalOrbit && frames >= 2 && Samples == frames && ValidSamples == frames &&
           double.IsFinite(seconds) && seconds > 0.0 && seconds == WindowSeconds &&
           double.IsFinite(SimulatedSeconds) && SimulatedSeconds > 0.0;

    // Equivalent to a closed conic with periapsis above the sphere of radius floor:
    // negative Kepler energy binds the conic; at floor the effective potential
    // must exceed the current energy. The current position must be outside too.
    // Avoid allocating an orbit on each frame; rely on the game's InOrbit
    // predicate at setup and again at the end of the measured window.
    public static bool ClosedOrbitAbove(Vec2d position, Vec2d velocity, double mu, double floor)
    {
        double radius = position.Magnitude;
        double speedSquared = velocity.SqrMagnitude;
        double h = Vec2d.Cross(position, velocity);
        if (!double.IsFinite(radius) || !double.IsFinite(speedSquared) || !double.IsFinite(h) ||
            !double.IsFinite(mu) || !double.IsFinite(floor) ||
            mu <= 0.0 || floor <= 0.0 || radius <= floor)
        {
            return false;
        }

        double twiceEnergy = speedSquared - 2.0 * mu / radius;
        double angularSquared = h * h;
        double barrier = floor * floor * (twiceEnergy + 2.0 * mu / floor);
        return double.IsFinite(angularSquared) && double.IsFinite(barrier) &&
               twiceEnergy < 0.0 && barrier >= 0.0 && angularSquared > barrier;
    }
}
