namespace Ors.Core.Persistence;

/// <summary>Un vencimiento por intervalo real, sin ráfagas después de una pausa.</summary>
public sealed class AutoSaveClock
{
    private double _elapsed;
    private int _interval;

    public void Reset() => _elapsed = 0;

    public bool Advance(double realSeconds, int intervalSeconds)
    {
        if (intervalSeconds is not (60 or 180 or 300))
        {
            _interval = 0;
            Reset();
            return false;
        }
        if (_interval != intervalSeconds)
        {
            _interval = intervalSeconds;
            Reset();
        }
        if (!double.IsFinite(realSeconds) || realSeconds <= 0) return false;
        _elapsed += realSeconds;
        if (_elapsed < _interval) return false;
        Reset();
        return true;
    }
}
