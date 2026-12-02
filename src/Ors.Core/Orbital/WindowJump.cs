using Ors.Core.Physics;

namespace Ors.Core.Orbital;

/// <summary>
/// Respuesta de la regla del salto a la ventana: el instante al que hay que
/// saltar, o el motivo por el que no se salta.
///
/// Con <see cref="CanJump"/> en falso, <see cref="Time"/> es el instante actual
/// que recibio la regla: quien no salta no mueve el tiempo. El motivo lo
/// escribe la regla y quien lo muestra solo lo publica, igual que
/// <see cref="Ors.Core.Parts.AbortResult.Rejection"/>; el planificador, en
/// cambio, devuelve un codigo (<see cref="TransferPlanner.NoPlanReason"/>) y el
/// texto lo pone quien lo muestra.
/// </summary>
public readonly record struct WindowJumpResult(double Time, string? Rejection)
{
    /// <summary>Indica si hay un instante al que saltar.</summary>
    public bool CanJump => Rejection is null;
}

/// <summary>
/// Regla del salto al instante de la ventana de salida de un plan de
/// transferencia.
///
/// El planificador ya calculaba <see cref="TransferPlan.NextWindowTime"/> y el
/// HUD ya publicaba la espera, pero el piloto manual tenia que adelantar el
/// tiempo a mano hasta la hora anunciada. Esta regla decide el instante y las
/// guardas; el vuelo que la ejecuta es de la escena, que es la unica que puede
/// mover el simulador.
///
/// Las guardas, en este orden: sin plan, plan sin ventana, ventana ya pasada y
/// ventana mas lejos que el tope que pone quien llama. Ninguna de las cuatro
/// simula el salto: cuando una se cumple, el tiempo no se mueve y el motivo
/// viaja en <see cref="WindowJumpResult.Rejection"/>.
/// </summary>
public static class WindowJump
{
    /// <summary>
    /// Escalon mas alto de la escalera de rieles: diez pasos sobre el ultimo de
    /// fisica. Es la profundidad que declara <see cref="TimeWarpController.MaxIndex"/>.
    /// </summary>
    private const int TopRailsIndex = 10;

    /// <summary>
    /// Tope de warp de un salto: lo que el escalon mas alto cubre en un paso de
    /// simulador (<see cref="FlightSimulator.MaxPhysicsStep"/> segundos reales
    /// por 5 000 000 de la escalera) son 250 000 s, unas 69 h.
    ///
    /// Es el unico tramo que el juego adelanta de una vez. Mas lejos que eso un
    /// salto ya no es un paso de la escalera: seria un teletransporte que se
    /// salta la mision entera, y por eso la tecla lo dice en vez de simularlo.
    /// </summary>
    public static readonly double MaxJumpSeconds =
        FlightSimulator.MaxPhysicsStep * TimeWarpController.RailsSpeed(TopRailsIndex);

    /// <summary>
    /// Instante al que lleva la tecla de la ventana, o el motivo por el que no
    /// lleva a ninguno.
    /// </summary>
    /// <param name="plan">Plan de transferencia activo, o null.</param>
    /// <param name="now">Instante actual del vuelo, en segundos de mision.</param>
    /// <param name="maxJumpSeconds">
    /// Tope de warp: el salto mas largo que quien llama acepta simular. La
    /// escena pasa <see cref="MaxJumpSeconds"/>.
    /// </param>
    public static WindowJumpResult TryPlan(TransferPlan? plan, double now, double maxJumpSeconds)
    {
        if (plan is null)
        {
            return new WindowJumpResult(now, "No hay plan de transferencia.");
        }

        // Un plan sin ventana no tiene instante destino: el planificador no la
        // encontro dentro de su horizonte y su hora es infinita.
        if (!plan.HasWindow)
        {
            return new WindowJumpResult(now, "El plan no tiene ventana de salida.");
        }

        double wait = plan.WaitTime(now);

        // El plan se refresca como mucho cada dos segundos, asi que su hora
        // puede haber quedado atras. Saltar hacia atras no es lo que pide la
        // tecla.
        if (wait <= 0.0)
        {
            return new WindowJumpResult(now, "La ventana de salida ya paso.");
        }

        if (wait > maxJumpSeconds)
        {
            return new WindowJumpResult(now, "La ventana queda fuera del tope de warp.");
        }

        return new WindowJumpResult(plan.NextWindowTime, null);
    }
}
