using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Core.Persistence;

/// <summary>
/// Reversión de vuelo al lanzamiento.
///
/// La referencia guarda una foto del mundo al lanzar
/// (<c>SavingCache.revertToLaunch</c>) y ofrece dos puntos de retorno en el menú
/// de fallo: 30 s y 3 min. Acá se conserva una sola foto y los cortes se usan
/// como ventanas de habilitación: el punto de 30 s se habilita cuando el vuelo
/// superó los 30 s y el de 3 min cuando superó los 3 min. Ninguno de los dos
/// vence; volver al lanzamiento sigue disponible sin importar cuánto haya
/// durado la misión.
///
/// En la referencia los cortes no se miden con un reloj sino con la pila de
/// autoguardados (2 y 12 ciclos hacia atrás) y el botón de 3 min habilita un
/// punto más lejano, no bloquea el lanzamiento. Se eligió la lectura temporal
/// porque este núcleo no guarda historia continua: una sola foto alcanza para
/// volver al lanzamiento y el tiempo simulado decide cuándo el pedido tiene
/// sentido.
///
/// La pila no acumula estados: cada <see cref="BeginFlight"/> reemplaza la foto
/// anterior. Guardar una foto por ciclo crecería sin límite y no agregaría nada
/// mientras el único destino implementado sea el lanzamiento.
/// </summary>
public sealed class RevertStack
{
    /// <summary>
    /// Primer punto de retorno: 30 s de vuelo simulado desde el lanzamiento.
    /// Es uno de los dos cortes que ofrece el menú de fallo de la referencia.
    /// </summary>
    public static readonly TimeSpan ShortRevert = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Punto de retorno más lejano: 3 min de vuelo simulado desde el lanzamiento.
    /// Es el corte más profundo de la referencia y el límite de esta pila.
    /// </summary>
    public static readonly TimeSpan LongRevert = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Tolerancia en segundos al comparar el tiempo transcurrido con un corte.
    /// La integración suma pasos binarios, así que exigir igualdad exacta haría
    /// que el corte se habilite un paso después de lo que corresponde.
    /// </summary>
    private const double Epsilon = 1e-6;

    private string? _launchJson;
    private double _launchTime;
    private FlightSimulator? _flight;

    /// <summary>
    /// Hay una foto del lanzamiento disponible. No depende del tiempo
    /// transcurrido: volver al lanzamiento nunca se deshabilita.
    /// </summary>
    public bool CanRevertToLaunch => _launchJson is not null;

    /// <summary>
    /// Tiempo simulado transcurrido desde el lanzamiento, en segundos. Es cero
    /// mientras no se haya registrado un vuelo.
    /// </summary>
    public double ElapsedSeconds =>
        _flight is null ? 0.0 : System.Math.Max(0.0, _flight.Time - _launchTime);

    /// <summary>
    /// Toma la foto del vuelo y lo registra como vuelo activo. La foto se
    /// serializa con el formato de partida que ya usa el juego, así que el
    /// retorno restaura exactamente lo mismo que guardar y cargar.
    /// </summary>
    /// <param name="simulator">Vuelo en el instante del lanzamiento.</param>
    public void BeginFlight(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        _launchJson = SaveGameService.ToJson(SaveGameService.Capture(simulator));
        _launchTime = simulator.Time;
        _flight = simulator;
    }

    /// <summary>
    /// Indica si el punto de retorno pedido está habilitado.
    ///
    /// Sólo existen los dos cortes documentados (30 s y 3 min). Un punto se
    /// habilita cuando el vuelo ya superó ese tiempo simulado; pedir un valor
    /// fuera de esos dos cortes, o un corte que el vuelo todavía no alcanzó,
    /// devuelve <c>false</c>. El retorno al lanzamiento no pasa por acá.
    /// </summary>
    public bool CanRevertTo(TimeSpan point)
    {
        if (_launchJson is null || _flight is null)
        {
            return false;
        }

        if (point != ShortRevert && point != LongRevert)
        {
            return false;
        }

        return ElapsedSeconds + Epsilon >= point.TotalSeconds;
    }

    /// <summary>
    /// Restaura el vuelo al instante del lanzamiento. La foto se conserva, así
    /// que se puede revertir otra vez después de volver a volar.
    /// </summary>
    /// <param name="system">Sistema solar donde reconstruir el vuelo.</param>
    public FlightSimulator RevertToLaunch(SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(system);

        if (_launchJson is null)
        {
            throw new InvalidOperationException("No hay un lanzamiento guardado para revertir.");
        }

        FlightSimulator restored = SaveGameService.Load(_launchJson, system);

        // Desde acá el vuelo activo es el restaurado: el tiempo transcurrido se
        // mide contra la foto nueva, no contra el vuelo que se abandonó.
        _flight = restored;
        return restored;
    }

    /// <summary>
    /// Restaura el vuelo cuando el corte pedido ya está habilitado. Como la
    /// pila guarda una sola foto, todo corte habilitado devuelve el instante del
    /// lanzamiento; el <see cref="TimeSpan"/> sólo selecciona la ventana, igual
    /// que los botones de 30 s y 3 min de la referencia.
    /// </summary>
    /// <exception cref="InvalidOperationException">El corte no está habilitado.</exception>
    public FlightSimulator RevertTo(TimeSpan point, SolarSystem system)
    {
        if (!CanRevertTo(point))
        {
            throw new InvalidOperationException(
                $"No se puede revertir a {point.TotalSeconds:0} s: el vuelo no alcanzó ese corte " +
                $"o el punto no es uno de los documentados ({ShortRevert.TotalSeconds:0} s y {LongRevert.TotalSeconds:0} s).");
        }

        return RevertToLaunch(system);
    }
}
