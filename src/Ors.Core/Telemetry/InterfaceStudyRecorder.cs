namespace Ors.Core.Telemetry;

// No registrar entradas de teclado, texto libre, nombres de usuario o naves.
// La observación de interfaz es independiente del tiempo y la física del vuelo.
public enum InterfaceAction
{
    FlightOpened, OrbitalMapOpened, SystemMapOpened, PauseOpened,
    Resumed, SandboxOpened, LogOpened, LogClosed
}

public readonly record struct InterfaceSample(InterfaceAction Action, double ElapsedSeconds);

public sealed class InterfaceStudyRecorder
{
    private readonly Queue<InterfaceSample> _events;
    private readonly int _capacity;
    private double _last = double.NegativeInfinity;

    public InterfaceStudyRecorder(int capacity = 512)
    {
        if (capacity is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
        _events = new Queue<InterfaceSample>(capacity);
    }

    public bool Record(InterfaceAction action, double elapsedSeconds)
    {
        if (!Enum.IsDefined(action) || !double.IsFinite(elapsedSeconds)
            || elapsedSeconds < 0 || elapsedSeconds < _last) return false;
        if (_events.Count == _capacity) _events.Dequeue();
        _events.Enqueue(new(action, elapsedSeconds));
        _last = elapsedSeconds;
        return true;
    }

    public InterfaceSample[] Snapshot() => _events.ToArray();
}
