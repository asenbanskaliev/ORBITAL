namespace Ors.Core.World;

/// <summary>Fases abstractas del soporte de la plataforma del juego.</summary>
public enum PlatformSupportState { Captured, IgnitionRequested, Opening, Released }

/// <summary>Orden nueva de ese paso; no representa un botón sostenido.</summary>
public enum PlatformSupportCommand { None, RequestIgnition, Cut }

/// <summary>Bordes de transición, no órdenes repetidas en cada fotograma.</summary>
public enum PlatformSupportEvent { None, IgnitionRequested, OpeningStarted, Aborted, Released }

/// <summary>
/// Lectura coherente del mismo paso del juego. El llamador aporta la condición
/// de salida, la comprobación del recorrido y el fin de la apertura actual.
/// Tras OpeningStarted o Aborted debe descartar cualquier fin de una apertura anterior.
/// No se estima empuje, movimiento, colisiones ni el tiempo de apertura aquí.
/// </summary>
public readonly record struct PlatformSupportInput(
    PlatformSupportCommand Command,
    bool Ready,
    bool SweepClear,
    bool OpeningComplete,
    bool SaveInProgress,
    bool RealTime);

public readonly record struct PlatformSupportResult(PlatformSupportState State, PlatformSupportEvent Event);

/// <summary>Regla pura para el soporte ficticio; no modifica naves ni partidas.</summary>
public static class PlatformSupportSequence
{
    /// <summary>No se serializa una transición en curso.</summary>
    public static bool CanSave(PlatformSupportState state)
        => state is PlatformSupportState.Captured or PlatformSupportState.Released;

    /// <summary>El tiempo de vuelo no puede saltarse una transición del soporte.</summary>
    public static bool CanAccelerateTime(PlatformSupportState state)
        => state is PlatformSupportState.Released;

    /// <summary>Avanza como máximo una fase, con prioridad de los bloqueos sobre la liberación.</summary>
    public static PlatformSupportResult Advance(PlatformSupportState state, PlatformSupportInput input)
    {
        if (state == PlatformSupportState.Released)
            return new(state, PlatformSupportEvent.None);

        bool blocked = input.SaveInProgress || !input.RealTime || !input.SweepClear;
        if (state == PlatformSupportState.Captured)
            return !blocked && input.Command == PlatformSupportCommand.RequestIgnition
                ? new(PlatformSupportState.IgnitionRequested, PlatformSupportEvent.IgnitionRequested)
                : new(state, PlatformSupportEvent.None);

        if (state is not (PlatformSupportState.IgnitionRequested or PlatformSupportState.Opening))
            return new(PlatformSupportState.Captured, PlatformSupportEvent.Aborted);

        if (blocked || input.Command is not (PlatformSupportCommand.None or PlatformSupportCommand.RequestIgnition))
            return new(PlatformSupportState.Captured, PlatformSupportEvent.Aborted);

        if (state == PlatformSupportState.IgnitionRequested)
            return input.Ready
                ? new(PlatformSupportState.Opening, PlatformSupportEvent.OpeningStarted)
                : new(state, PlatformSupportEvent.None);

        if (!input.Ready)
            return new(PlatformSupportState.Captured, PlatformSupportEvent.Aborted);

        return input.OpeningComplete
            ? new(PlatformSupportState.Released, PlatformSupportEvent.Released)
            : new(state, PlatformSupportEvent.None);
    }
}
