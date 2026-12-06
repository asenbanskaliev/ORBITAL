using System.Diagnostics;

namespace Ors.Core.Persistence;

// Esta sonda sólo se copia a los dos árboles efímeros de la auditoría.
public static class AutosaveProbeEvents
{
    public static Action<string, long, int>? Observer;
    public static void Mark(string phase)
        => Observer?.Invoke(phase, Stopwatch.GetTimestamp(), Environment.CurrentManagedThreadId);
}
