using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Transferencia de recurso entre dos naves.
///
/// La cuenta vive en una sola primitiva, <see cref="Move"/>: elige el tanque de
/// origen con mas recurso abajo y el de destino con mas hueco abajo, calcula
/// cuanto entra antes de mutar nada y recalcula la masa de las dos naves. Una
/// segunda via de transferencia (una base que reabastece a una nave, por
/// ejemplo) usa <see cref="Move"/> con su propia guarda y no reescribe la
/// cuenta, porque la copia que se olvide del recalculo de masa deja una nave
/// volando con la masa vieja.
///
/// <see cref="TryTransfer"/> es la guarda de atraque mas la primitiva. No usa
/// <c>Vessel.TransferBetweenTanks</c>: esa exige las dos piezas unidas a la
/// misma nave, y aca hay dos naves y dos masas que recalcular.
/// </summary>
public static class DockedTransfer
{
    /// <summary>
    /// Transfiere un recurso entre dos naves acopladas.
    /// La guarda de atraque se valida antes de tocar nada; el movimiento es
    /// <see cref="Move"/>. Devuelve la cantidad movida y, si no se movio nada,
    /// el motivo en lenguaje del jugador.
    /// </summary>
    public static TransferResult TryTransfer(
        FlightSimulator source,
        FlightSimulator target,
        ResourceId resource,
        double amount)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        // Estas dos guardas se repiten en Move a proposito: aca tienen que
        // responder antes que la de atraque, y ese orden es parte del contrato
        // de TryTransfer. Llevar la validacion adentro de Move cambiaria el
        // motivo que recibe el jugador.
        if (ReferenceEquals(source, target))
        {
            return new TransferResult(0, "una nave no se transfiere a si misma");
        }

        if (!(amount > 0))
        {
            return new TransferResult(0, "la cantidad tiene que ser positiva");
        }

        if (!DockingRules.CanDock(source.Vessel, source.RigidBody, target.Vessel, target.RigidBody, out string reason))
        {
            return new TransferResult(0, $"las naves no estan acopladas: {reason}");
        }

        return Move(source.Vessel, target.Vessel, resource, amount);
    }

    /// <summary>
    /// Mueve un recurso de una nave a otra sin exigir atraque.
    ///
    /// Contrato:
    /// - Mueve <paramref name="amount"/> como maximo, recortado por lo que tenga
    ///   el tanque de origen y por el hueco del tanque de destino. Nunca deja un
    ///   tanque por encima de su capacidad ni por debajo de cero.
    /// - Elige un solo tanque de cada lado: el de menor <c>GridY</c> con algo que
    ///   dar en el origen, y el de menor <c>GridY</c> con hueco en el destino.
    /// - Calcula antes de mutar: si no hay nada que mover, las dos naves quedan
    ///   intactas.
    /// - Recalcula la masa, el centro de masa y la inercia de las dos naves. Eso
    ///   es parte del contrato, no un detalle del llamador: quien use esta
    ///   primitiva no tiene que acordarse.
    /// - No valida atraque, distancia, cuerpo ni servicio. Esa guarda es del
    ///   llamador (atraque en <see cref="TryTransfer"/>, cercania en una base).
    /// - No toca otra cosa de las naves: ni etapas, ni motores, ni temperatura.
    /// </summary>
    public static TransferResult Move(
        Vessel source,
        Vessel target,
        ResourceId resource,
        double amount)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (ReferenceEquals(source, target))
        {
            return new TransferResult(0, "una nave no se transfiere a si misma");
        }

        if (!(amount > 0))
        {
            return new TransferResult(0, "la cantidad tiene que ser positiva");
        }

        PartInstance? origin = source.Parts
            .Where(p => p.Attached && p.Amount(resource) > 0)
            .OrderBy(p => p.GridY)
            .FirstOrDefault();

        if (origin is null)
        {
            return new TransferResult(0, "la nave de origen no tiene ese recurso");
        }

        PartInstance? destination = target.Parts
            .Where(p => p.Attached
                        && p.Definition.ResourceCapacity(resource) > p.Amount(resource))
            .OrderBy(p => p.GridY)
            .FirstOrDefault();

        double free = destination is null
            ? 0.0
            : destination.Definition.ResourceCapacity(resource) - destination.Amount(resource);
        double moved = destination is null
            ? 0.0
            : System.Math.Min(amount, System.Math.Min(origin.Amount(resource), free));

        // Un solo rechazo para «no hay espacio en el destino»: sin recipiente con
        // hueco, `destination` es null y `moved` queda en cero. Antes esta misma
        // regla estaba escrita en tres lugares (el filtro de arriba, un `return`
        // por `destination is null` y otro por `moved > 0`) y cada copia tapaba
        // la mutacion de las otras, asi que una prueba de un solo punto no podia
        // matarla. El motivo es uno solo porque con origen con recurso y cantidad
        // positiva la unica forma de que `moved` no sea positivo es que el
        // destino no tenga hueco.
        if (destination is null || !(moved > 0))
        {
            return new TransferResult(0, "la nave de destino no tiene espacio para ese recurso");
        }

        origin.SetAmount(resource, origin.Amount(resource) - moved);
        destination.SetAmount(resource, destination.Amount(resource) + moved);

        source.RecalculateMassProperties();
        target.RecalculateMassProperties();

        return new TransferResult(moved, null);
    }
}
