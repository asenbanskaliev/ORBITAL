namespace Ors.Core.Parts;

/// <summary>
/// Resultado de conmutar la vectorizacion de los motores de una nave: como queda
/// el interruptor y cuantos motores lo aceptaron.
///
/// <see cref="Parts"/> en cero significa que la nave no tiene ningun motor con
/// cardan unido, que es el unico caso en que la pulsacion no cambia nada. No
/// lleva texto: el aviso lo redacta la capa de presentacion.
/// </summary>
/// <param name="On">Estado en el que quedaron los motores, si habia alguno.</param>
/// <param name="Parts">Cantidad de motores con cardan unidos a los que se les cambio el estado.</param>
public readonly record struct GimbalToggle(bool On, int Parts);

/// <summary>
/// Interruptor de la vectorizacion (cardan) de los motores.
///
/// El estado ya existia y ya viajaba en el guardado: <see cref="PartInstance.GimbalOn"/>
/// lo lee la fisica (<see cref="Vessel.ApplyThrust"/>) para inclinar el empuje y
/// el archivo lo escribe y lo relee. Lo que faltaba era la regla que lo conmuta
/// desde los controles del jugador, y vive aca para que la tecla, la prueba del
/// nucleo y la de escena compartan un solo criterio.
///
/// La conmutacion es de nave y no de pieza: una tecla para todos los motores con
/// cardan unidos. Es la lectura de la referencia, donde el cardan es un interruptor
/// del vehiculo y no una propiedad por tobera, y evita que un cohete con un motor
/// apagado quede con dos estados distintos que el HUD no puede explicar. El
/// sentido de la conmutacion sale del estado actual: si todos estan encendidos,
/// el toque los apaga; si alguno esta apagado, el toque los enciende a todos.
/// Asi el primer toque siempre apaga (el valor de fabrica es encendido) y una
/// partida con el estado mezclado, escrita a mano, converge al estado pedido en
/// un solo toque.
/// </summary>
public static class GimbalRules
{
    /// <summary>
    /// Motores con cardan que ofrece la nave ahora: unidos y con
    /// <see cref="PartDefinition.HasGimbal"/>. Es la lista que el interruptor
    /// conmuta y la que cuenta el aviso.
    ///
    /// Es privada a proposito: el unico consumidor es <see cref="Toggle"/>, y
    /// quien necesite la cuenta la recibe en <see cref="GimbalToggle.Parts"/>.
    /// Publicarla dejaria el criterio de "motor con cardan" en dos duenos y una
    /// lista de piezas —que se pueden escribir— al alcance de la presentacion.
    /// Devolver solo el conteo tampoco sirve: conmutar exige las piezas, y el
    /// sustituto volveria a recorrer la nave con el mismo filtro.
    /// </summary>
    private static IReadOnlyList<PartInstance> Motors(Vessel vessel)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);

        var motors = new List<PartInstance>();

        foreach (PartInstance part in vessel.Parts)
        {
            if (part.Attached && part.Definition.HasGimbal)
            {
                motors.Add(part);
            }
        }

        return motors;
    }

    /// <summary>
    /// Conmuta el interruptor de todos los motores con cardan unidos. Sin ninguno
    /// no toca nada y devuelve <see cref="GimbalToggle.Parts"/> en cero.
    /// </summary>
    public static GimbalToggle Toggle(Vessel vessel)
    {
        IReadOnlyList<PartInstance> motors = Motors(vessel);

        if (motors.Count == 0)
        {
            return new GimbalToggle(false, 0);
        }

        bool turnOn = false;

        foreach (PartInstance part in motors)
        {
            if (!part.GimbalOn)
            {
                turnOn = true;
                break;
            }
        }

        foreach (PartInstance part in motors)
        {
            part.GimbalOn = turnOn;
        }

        return new GimbalToggle(turnOn, motors.Count);
    }
}
