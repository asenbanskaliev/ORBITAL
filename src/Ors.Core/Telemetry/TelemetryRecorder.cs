using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Core.Telemetry;

/// <summary>Una muestra de telemetria de vuelo.</summary>
public readonly record struct TelemetrySample(
    double Time,
    double Altitude,
    double Speed,
    double VerticalSpeed,
    double Fuel,
    double Throttle,
    double PeakTemperature,
    double Apoapsis,
    double Periapsis);

/// <summary>Renglon de la bitacora, con las cifras ya llevadas a la precision de pantalla.</summary>
public readonly record struct TelemetryLogRow(
    int TimeSeconds,
    double AltitudeMeters,
    int SpeedMetersPerSecond,
    double FuelTonnes);

/// <summary>
/// Historial de vuelo en memoria.
///
/// Guarda una muestra por segundo en vez de por fotograma: el resumen de la
/// mision (altura, velocidad y combustible maximos) no necesita sesenta puntos
/// por segundo, que ademas llenarian la memoria. El buffer es circular, asi que
/// una mision larga no crece sin limite.
///
/// Guarda tambien los eventos de vuelo (aterrizaje, choque, orbita, reingreso y
/// acople): son pocos, ocurren una vez por transicion y son la unica forma de
/// que la bitacora diga algo mas que cifras. La deteccion vive aca, en el
/// nucleo, y es una sola: <see cref="Track"/> es el unico observador de estado
/// y <see cref="TryRecord"/> lo llama antes de decidir si toca muestra.
/// </summary>
public sealed class TelemetryRecorder
{
    private readonly List<TelemetrySample> _samples;
    private readonly List<FlightEvent> _events;
    private readonly double _interval;
    private readonly int _capacity;
    private double _lastRecorded = double.NegativeInfinity;

    /// <summary>
    /// Ultimo modo observado. Nulo mientras no se haya sembrado el estado: la
    /// primera observacion no es una transicion y no deja linea.
    /// </summary>
    private FlightMode? _mode;

    /// <summary>Indica si la ultima observacion estaba dentro de la atmosfera.</summary>
    private bool _insideAtmosphere;

    /// <summary>Indica si la ultima observacion tenia una orbita estable.</summary>
    private bool _inOrbit;

    public TelemetryRecorder(int capacity = 600, double intervalSeconds = 1.0)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        if (intervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(intervalSeconds));
        }

        _capacity = capacity;
        _interval = intervalSeconds;
        _samples = new List<TelemetrySample>(capacity);
        _events = new List<FlightEvent>();
    }

    /// <summary>Muestras registradas, de la mas vieja a la mas nueva.</summary>
    public IReadOnlyList<TelemetrySample> Samples => _samples;

    /// <summary>Ultima muestra, si hay alguna.</summary>
    public TelemetrySample? Latest => _samples.Count == 0 ? null : _samples[^1];

    /// <summary>Indica si el historial esta lleno y descarta lo viejo.</summary>
    /// <remarks>El panel de bitacora lo usa para avisar que se descarta lo viejo.</remarks>
    public bool IsFull => _samples.Count >= _capacity;

    /// <summary>Eventos registrados, del mas viejo al mas nuevo.</summary>
    public IReadOnlyList<FlightEvent> Events => _events;

    /// <summary>
    /// Observa el estado del vuelo y anota la transicion si hubo una: contacto
    /// con el suelo o el agua, destruccion por impacto, orbita estable
    /// alcanzada y entrada en la atmosfera.
    ///
    /// Es el UNICO detector de eventos. <see cref="TryRecord"/> lo llama en cada
    /// fotograma antes del corte del intervalo, asi que un suceso que dure menos
    /// que el segundo de muestreo igual queda anotado. La primera observacion
    /// solo siembra el estado: no convierte el estado inicial en una transicion.
    ///
    /// La regla es una linea por transicion: mientras el estado no cambie,
    /// seguir observando no agrega nada. Volver a entrar en un estado despues de
    /// salir de el es una transicion nueva y se anota.
    /// </summary>
    public void Track(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        FlightMode mode = simulator.Mode;
        bool insideAtmosphere = simulator.CurrentBody.IsInsideAtmosphere(simulator.RigidBody.Position);
        bool inOrbit = HasStableOrbit(simulator);

        if (_mode is FlightMode previous)
        {
            if (mode != previous)
            {
                if (mode is FlightMode.Landed or FlightMode.Splashed)
                {
                    AddEvent(new FlightEvent(simulator.Time, FlightEventKind.Landed, string.Empty));
                }
                else if (mode is FlightMode.Destroyed && simulator.LastDestruction is DestructionCause.Impact)
                {
                    AddEvent(new FlightEvent(simulator.Time, FlightEventKind.Crashed, string.Empty));
                }
            }

            // El reingreso es un cruce, no un modo: la nave que entra a la
            // atmosfera desde afuera. Bajar dentro de ella o ascender desde el
            // suelo no es un reingreso, y por eso la condicion pide venir de
            // afuera.
            if (insideAtmosphere && !_insideAtmosphere)
            {
                AddEvent(new FlightEvent(simulator.Time, FlightEventKind.Reentry, string.Empty));
            }

            if (inOrbit && !_inOrbit)
            {
                AddEvent(new FlightEvent(simulator.Time, FlightEventKind.Orbit, string.Empty));
            }
        }

        _mode = mode;
        _insideAtmosphere = insideAtmosphere;
        _inOrbit = inOrbit;
    }

    /// <summary>
    /// Anota un acople consumado. Lo llama quien fusiono las naves: el atraque
    /// es una accion del vuelo y no un estado que se pueda observar desde el
    /// simulador de una sola nave.
    /// </summary>
    public void RecordDock(FlightSimulator simulator, string otherVesselName)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        AddEvent(new FlightEvent(
            simulator.Time,
            FlightEventKind.Docked,
            otherVesselName ?? string.Empty));
    }

    /// <summary>
    /// Indica si el vuelo esta en una orbita estable: cerrada y con la periapsis
    /// por encima del borde de la atmosfera. Sin atmosfera, por encima de la
    /// superficie. Una caida radial no define conica y no cuenta.
    /// </summary>
    private static bool HasStableOrbit(FlightSimulator simulator)
    {
        ConicOrbit? orbit = simulator.CurrentOrbit;

        if (orbit is null || !orbit.IsClosed)
        {
            return false;
        }

        double floor = simulator.CurrentBody.Radius
                       + (simulator.CurrentBody.Atmosphere?.Height ?? 0.0);

        return orbit.Periapsis > floor;
    }

    private void AddEvent(FlightEvent flightEvent) => _events.Add(flightEvent);

    /// <summary>
    /// Registra una muestra si paso el intervalo desde la ultima.
    /// Devuelve true si efectivamente guardo algo.
    ///
    /// Llama a <see cref="Track"/> siempre, antes del corte por intervalo: los
    /// eventos no dependen del muestreo y un choque entre dos muestras no puede
    /// perderse.
    /// </summary>
    public bool TryRecord(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        Track(simulator);

        if (simulator.Time - _lastRecorded < _interval && _samples.Count > 0)
        {
            return false;
        }

        var orbit = simulator.CurrentOrbit;

        _samples.Add(new TelemetrySample(
            simulator.Time,
            simulator.AltitudeAboveSeaLevel,
            simulator.Speed,
            simulator.VerticalSpeed,
            simulator.Vessel.FuelMass,
            simulator.Throttle,
            simulator.PeakTemperature,
            orbit is null ? double.NaN : orbit.Apoapsis - simulator.CurrentBody.Radius,
            orbit is null ? double.NaN : orbit.Periapsis - simulator.CurrentBody.Radius));

        _lastRecorded = simulator.Time;

        if (_samples.Count > _capacity)
        {
            _samples.RemoveAt(0);
        }

        return true;
    }

    public void Clear()
    {
        _samples.Clear();
        _events.Clear();
        _lastRecorded = double.NegativeInfinity;

        // Sin estado sembrado la proxima observacion no es una transicion.
        _mode = null;
        _insideAtmosphere = false;
        _inOrbit = false;
    }

    /// <summary>Altitud maxima registrada, en metros.</summary>
    public double PeakAltitude => _samples.Count == 0 ? 0 : _samples.Max(s => s.Altitude);

    /// <summary>Velocidad maxima registrada, en m/s.</summary>
    public double PeakSpeed => _samples.Count == 0 ? 0 : _samples.Max(s => s.Speed);

    /// <summary>Temperatura maxima registrada, en grados sobre el ambiente.</summary>
    public double PeakTemperature => _samples.Count == 0 ? 0 : _samples.Max(s => s.PeakTemperature);

    /// <summary>Combustible al inicio del historial, en toneladas.</summary>
    public double InitialFuel => _samples.Count == 0 ? 0 : _samples[0].Fuel;

    /// <summary>Combustible al final del historial, en toneladas.</summary>
    public double FinalFuel => _samples.Count == 0 ? 0 : _samples[^1].Fuel;

    /// <summary>Bitacora: las ultimas muestras, ya formateadas como datos.</summary>
    /// <remarks>
    /// Devuelve como mucho <paramref name="maxRows"/> renglones, del mas viejo
    /// al mas nuevo, que es el orden en que los imprime el panel. Cada renglon
    /// trae las cifras que se muestran con la precision de pantalla -segundos
    /// enteros, metros, m/s enteros y toneladas con dos decimales-, asi que
    /// quien lo pinta solo concatena unidades y no vuelve a decidir redondeos.
    /// El texto no se arma aca: el HUD se ocupa de que vaya sin acentos.
    /// </remarks>
    public IReadOnlyList<TelemetryLogRow> Log(int maxRows)
    {
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        }

        int count = System.Math.Min(maxRows, _samples.Count);

        if (count == 0)
        {
            return System.Array.Empty<TelemetryLogRow>();
        }

        var rows = new TelemetryLogRow[count];
        int first = _samples.Count - count;

        for (int i = 0; i < count; i++)
        {
            TelemetrySample sample = _samples[first + i];

            rows[i] = new TelemetryLogRow(
                (int)System.Math.Round(sample.Time),
                System.Math.Round(sample.Altitude),
                (int)System.Math.Round(sample.Speed),
                System.Math.Round(sample.Fuel, 2));
        }

        return rows;
    }

    /// <summary>
    /// Bitacora: los ultimos eventos, ya como datos, del mas viejo al mas nuevo.
    /// </summary>
    /// <remarks>
    /// Aplica el mismo tope que <see cref="Log"/> para que el panel no crezca
    /// sin control. La frase de cada tipo y la hora se formatean en el HUD con
    /// la tabla: aca solo se devuelve el suceso.
    /// </remarks>
    public IReadOnlyList<FlightEvent> LogEvents(int maxRows)
    {
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        }

        int count = System.Math.Min(maxRows, _events.Count);

        if (count == 0)
        {
            return System.Array.Empty<FlightEvent>();
        }

        var events = new FlightEvent[count];
        int first = _events.Count - count;

        for (int i = 0; i < count; i++)
        {
            events[i] = _events[first + i];
        }

        return events;
    }
}
