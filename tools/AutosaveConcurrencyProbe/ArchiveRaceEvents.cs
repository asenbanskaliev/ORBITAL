namespace Ors.Core.Persistence;

// El export diagnóstico sólo añade marcas; no cambia el protocolo del archivo.
public static class ArchiveRaceEvents
{
    public static Action<string>? Observer;
    public static void Mark(string phase) => Observer?.Invoke(phase);
}
