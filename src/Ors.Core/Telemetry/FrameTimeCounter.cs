using System.Globalization;

namespace Ors.Core.Telemetry;

/// <summary>
/// Resumen de una ventana de cuadros, tal como lo publica el instrumento de FPS.
///
/// <see cref="MeanFps"/> es cuadros / ventana, no el promedio de 1/dt: promediar
/// tasas le da el mismo peso a un cuadro corto que a uno largo y devuelve una
/// tasa que la ventana no tuvo. <see cref="MinFps"/> es el peor cuadro de la
/// ventana y <see cref="PercentileFps"/> la cola en <see cref="Percentile"/>.
///
/// Cuando <see cref="Measured"/> es falso no hay numero: las tres tasas quedan en
/// cero y <see cref="Why"/> dice por que la ventana no alcanza. Un FPS sin
/// ventana declarada no es una medicion, y esta estructura no lo inventa.
/// </summary>
public readonly record struct FrameStats(
    int Frames,
    double WindowSeconds,
    double MeanFps,
    double MinFps,
    double Percentile,
    double PercentileFps,
    bool Measured,
    string Why);

/// <summary>
/// Acumula el tiempo entre cuadros de una ventana real y lo resume.
///
/// Es la mitad de calculo del instrumento del item 728: la escena le entrega el
/// intervalo de cada cuadro medido con el reloj de pared y despues pregunta el
/// resumen. No sabe nada de Godot, de vsync ni del escenario, asi que la cuenta
/// se puede probar con intervalos conocidos en <c>tests/Ors.Core.Tests</c>.
///
/// Descartar el calentamiento es parte del contrato y no una opcion del que
/// llama: los primeros cuadros pagan la importacion del catalogo, la compilacion
/// de shaders y el primer dibujo, y contarlos como rendimiento siempre da un
/// minimo falso. <see cref="Report"/> tampoco publica medias ventanas: sin
/// cuadros, con uno solo, o con una ventana mas corta que la declarada, devuelve
/// <see cref="FrameStats.Measured"/> falso con el motivo.
/// </summary>
public sealed class FrameTimeCounter
{
    /// <summary>
    /// Cuadros minimos para que una ventana describa una distribucion. Con uno
    /// solo, media, peor cuadro y percentil son el mismo numero disfrazado de
    /// tres, y publicarlo como medicion seria inventar la dispersion.
    /// </summary>
    public const int MinimumFrames = 2;

    private readonly List<double> _intervals = new();
    private readonly double _warmupSeconds;
    private double _elapsedSeconds;
    private double _windowSeconds;

    /// <param name="warmupSeconds">
    /// Tiempo declarado que se descarta al principio. Cero mide todo; el
    /// instrumento de escena declara unos segundos.
    /// </param>
    public FrameTimeCounter(double warmupSeconds)
    {
        if (!double.IsFinite(warmupSeconds) || warmupSeconds < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(warmupSeconds), "el calentamiento tiene que ser un tiempo finito y no negativo");
        }

        _warmupSeconds = warmupSeconds;
    }

    /// <summary>Cuadros que entran en la ventana, ya sin el calentamiento.</summary>
    public int Frames => _intervals.Count;

    /// <summary>Duracion de la ventana medida, ya sin el calentamiento.</summary>
    public double WindowSeconds => _windowSeconds;

    /// <summary>Tiempo acumulado de todos los intervalos, calentamiento incluido.</summary>
    public double ElapsedSeconds => _elapsedSeconds;

    /// <summary>Tiempo descartado al principio, el que declaro el que llama.</summary>
    public double WarmupSeconds => _warmupSeconds;

    /// <summary>
    /// Agrega el intervalo de un cuadro, en segundos. Mientras el total no pase
    /// el calentamiento declarado el intervalo se descarta; el que cruza el
    /// limite tambien, para que la ventana empiece en un cuadro entero.
    /// </summary>
    public void Add(double intervalSeconds)
    {
        if (!double.IsFinite(intervalSeconds) || intervalSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intervalSeconds), "el intervalo de un cuadro tiene que ser un tiempo finito y positivo");
        }

        _elapsedSeconds += intervalSeconds;

        if (_elapsedSeconds <= _warmupSeconds)
        {
            return;
        }

        _intervals.Add(intervalSeconds);
        _windowSeconds += intervalSeconds;
    }

    /// <summary>
    /// Resume la ventana. <paramref name="percentile"/> es la cola que se
    /// publica, en porcentaje (99 es el p99) y <paramref name="minimumWindowSeconds"/>
    /// el piso declarado para que la ventana cuente como medicion.
    /// </summary>
    public FrameStats Report(double percentile = 99.0, double minimumWindowSeconds = 1.0)
    {
        if (!double.IsFinite(percentile) || percentile <= 0.0 || percentile > 100.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentile), "el percentil se pide en porcentaje, mayor que cero y hasta cien");
        }

        if (!double.IsFinite(minimumWindowSeconds) || minimumWindowSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumWindowSeconds), "la ventana minima tiene que ser un tiempo finito y positivo");
        }

        if (_intervals.Count == 0)
        {
            return NotMeasured(percentile, "sin cuadros despues del calentamiento");
        }

        if (_intervals.Count < MinimumFrames)
        {
            return NotMeasured(percentile, "un solo cuadro no es una distribucion");
        }

        if (_windowSeconds < minimumWindowSeconds)
        {
            return NotMeasured(
                percentile,
                $"ventana de {Seconds(_windowSeconds)} s por debajo del minimo declarado de " +
                $"{Seconds(minimumWindowSeconds)} s");
        }

        double[] sorted = _intervals.ToArray();
        Array.Sort(sorted);

        // Rango mas cercano sobre los tiempos de cuadro: el percentil p de los
        // tiempos es el techo de la tasa, porque el cuadro mas lento es el que
        // define el piso de FPS de esa cola. La multiplicacion va antes que la
        // division para que un percentil entero no se corra un cuadro por el
        // redondeo binario de p/100 (0,99 * 100 da 99,00000000000001).
        int rank = (int)System.Math.Ceiling(percentile * sorted.Length / 100.0);
        rank = System.Math.Clamp(rank, 1, sorted.Length);
        double worst = sorted[sorted.Length - 1];
        double tail = sorted[rank - 1];

        return new FrameStats(
            _intervals.Count,
            _windowSeconds,
            _intervals.Count / _windowSeconds,
            1.0 / worst,
            percentile,
            1.0 / tail,
            true,
            string.Empty);
    }

    /// <summary>
    /// Resumen sin numero: conserva cuadros y ventana medidos, porque son el
    /// dato que explica el motivo, y deja las tasas en cero.
    /// </summary>
    private FrameStats NotMeasured(double percentile, string why)
        => new(_intervals.Count, _windowSeconds, 0.0, 0.0, percentile, 0.0, false, why);

    /// <summary>Segundos con tres decimales y punto decimal, para que la linea no dependa del idioma.</summary>
    private static string Seconds(double value)
        => value.ToString("0.000", CultureInfo.InvariantCulture);
}
