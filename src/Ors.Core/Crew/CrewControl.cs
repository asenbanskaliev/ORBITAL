using Ors.Core.Parts;

namespace Ors.Core.Crew;

/// <summary>
/// Regla de control tripulado de una nave.
///
/// En la obra de referencia un módulo de mando sin tripulación no responde a
/// los controles, mientras que un núcleo de sonda vuela solo. La diferencia es
/// la capacidad de tripulación de la pieza de mando: si no lleva tripulación
/// (sonda) no hace falta nadie a bordo; si la lleva (cápsula), hace falta al
/// menos un tripulante adentro.
///
/// La consulta es pura: no modifica la nave ni el roster. El núcleo no guarda
/// el resultado, porque el vuelo tiene <see cref="Vessel.HasControl"/> y lo
/// actualiza cada fotograma desde la capa de juego.
/// </summary>
public static class CrewControl
{
    /// <summary>
    /// Indica si la nave acepta órdenes del jugador.
    ///
    /// Hay control si alguna pieza de mando unida no exige tripulación (sonda) o
    /// si exige tripulación y hay al menos un tripulante adentro.
    /// </summary>
    public static bool HasControl(Vessel vessel, CrewRoster roster)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(roster);

        foreach (var part in vessel.Parts)
        {
            if (!part.Attached || part.Definition.Category != PartCategory.Command)
            {
                continue;
            }

            // Una sonda no espera tripulación: con ella a bordo ya hay control.
            if (part.Definition.CrewCapacity <= 0)
            {
                return true;
            }
        }

        // Todas las piezas de mando exigen tripulación: hace falta alguien
        // adentro. Un tripulante afuera o perdido no pilota.
        return HasCrewedCommand(vessel) && roster.CountInside > 0;
    }

    /// <summary>
    /// Motivo en lenguaje del jugador por el que la nave no responde, o nulo si
    /// tiene control.
    /// </summary>
    public static string? WhyNoControl(Vessel vessel, CrewRoster roster)
    {
        // La validación de argumentos y la regla viven en HasControl.
        if (HasControl(vessel, roster))
        {
            return null;
        }

        return HasCrewedCommand(vessel)
            ? "La nave no tiene tripulante adentro: la cápsula vacía no responde a los controles."
            : "La nave no tiene módulo de mando: no responde a los controles.";
    }

    /// <summary>Indica si queda alguna pieza de mando unida que exija tripulación.</summary>
    private static bool HasCrewedCommand(Vessel vessel)
        => vessel.Parts.Any(p => p.Attached
                                 && p.Definition.Category == PartCategory.Command
                                 && p.Definition.CrewCapacity > 0);
}
