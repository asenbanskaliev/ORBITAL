namespace Ors.Core.World;

/// <summary>
/// Tramo de terreno: un arco de la superficie con las alturas muestreadas de
/// <see cref="TerrainGenerator"/> sobre una grilla angular de paso fijo.
///
/// Las muestras siempre caen en multiplos enteros de <see cref="StepAngle"/>
/// (indices globales de la grilla, no del tramo). Esa propiedad es la que
/// garantiza que dos tramos contiguos compartan exactamente el angulo del borde:
/// el ultimo indice de un tramo es el primero del siguiente, y la altura
/// muestreada coincide bit a bit porque sale del mismo generador y el mismo
/// angulo.
///
/// Entre muestras, <see cref="HeightAt"/> interpola linealmente. El error de
/// interpolacion esta acotado por
/// <c>(StepAngle^2 / 8) * max|h''|</c>, donde <c>h</c> es la funcion de altura
/// del generador. Con las octavas fijas del generador (frecuencias 3, 11 y 47;
/// amplitudes 1, 0.28 y 0.09) se cumple
/// <c>max|h''| &lt;= 1059 * MaxHeight</c> por radián cuadrado, asi que
/// <c>error &lt;= 132.3 * MaxHeight * StepAngle^2</c>. Con el paso por defecto
/// de <see cref="SolarSystem"/> (0.0005 rad) el error es a lo sumo
/// <c>3.31e-5 * MaxHeight</c>: unos 1.3 m en la Tierra y del orden de
/// centesimas de metro en cuerpos chicos. En las muestras el error es cero:
/// <see cref="HeightAt"/> devuelve el valor exacto del generador.
/// </summary>
public sealed class TerrainChunk
{
    private readonly double[] _heights;

    internal TerrainChunk(double startAngle, double endAngle, double stepAngle, double[] heights)
    {
        StartAngle = startAngle;
        EndAngle = endAngle;
        StepAngle = stepAngle;
        _heights = heights;
    }

    /// <summary>Angulo inicial del arco, en radianes. Es una muestra de la grilla.</summary>
    public double StartAngle { get; }

    /// <summary>Angulo final del arco, en radianes. Es una muestra de la grilla.</summary>
    public double EndAngle { get; }

    /// <summary>Separacion angular entre muestras, en radianes.</summary>
    public double StepAngle { get; }

    /// <summary>Ancho angular del tramo: <c>EndAngle - StartAngle</c>.</summary>
    public double Width => EndAngle - StartAngle;

    /// <summary>Cantidad de muestras, extremos incluidos.</summary>
    public int SampleCount => _heights.Length;

    /// <summary>Alturas muestreadas, de <see cref="StartAngle"/> hacia adelante.</summary>
    public IReadOnlyList<double> Heights => _heights;

    /// <summary>
    /// Indica si el angulo cae dentro del arco cerrado. Los bordes pertenecen
    /// al tramo, asi que dos tramos contiguos comparten su borde.
    /// </summary>
    public bool Contains(double angleRadians)
        => angleRadians >= StartAngle && angleRadians <= EndAngle;

    /// <summary>
    /// Altura del terreno en un angulo, en metros sobre el radio.
    ///
    /// En un angulo muestreado devuelve exactamente el valor de
    /// <see cref="TerrainGenerator.HeightAtAngle"/> con el que se construyo el
    /// tramo. Fuera de las muestras interpola linealmente entre las dos mas
    /// cercanas, sin salto en el borde. Fuera del arco se devuelve el extremo
    /// mas cercano en lugar de extrapolar.
    /// </summary>
    public double HeightAt(double angleRadians)
    {
        double position = (angleRadians - StartAngle) / StepAngle;
        int last = _heights.Length - 1;

        if (position <= 0)
        {
            return _heights[0];
        }

        if (position >= last)
        {
            return _heights[last];
        }

        int index = (int)position;
        double fraction = position - index;

        // Pegado a una muestra se devuelve su valor exacto: evita el ruido de
        // redondeo de un interpolado con fraccion casi cero o casi uno y
        // mantiene la igualdad estricta con el generador.
        if (fraction < 1e-9)
        {
            return _heights[index];
        }

        if (fraction > 1.0 - 1e-9)
        {
            return _heights[index + 1];
        }

        return _heights[index] + (_heights[index + 1] - _heights[index]) * fraction;
    }
}

/// <summary>
/// Construccion y cache de <see cref="TerrainChunk"/>.
///
/// Todos los tramos se apoyan en la misma grilla angular: las muestras son
/// <c>indice * stepRadians</c> con <c>indice</c> entero. Por eso dos tramos que
/// se tocan comparten el angulo del borde, y la altura que devuelve cada uno
/// alli es identica.
/// </summary>
public static class TerrainChunks
{
    /// <summary>
    /// Construye el tramo mas chico, alineado a la grilla, que cubre el arco
    /// pedido (<paramref name="centerAngleRadians"/> mas o menos
    /// <paramref name="spanRadians"/> / 2). Puede sobresalir a lo sumo un paso
    /// por lado.
    /// </summary>
    public static TerrainChunk For(
        TerrainGenerator terrain,
        double centerAngleRadians,
        double spanRadians,
        double stepRadians)
    {
        ValidateStep(stepRadians);
        if (!(spanRadians > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(spanRadians), "El arco debe ser positivo.");
        }

        long first = (long)System.Math.Floor((centerAngleRadians - spanRadians * 0.5) / stepRadians);
        long last = (long)System.Math.Ceiling((centerAngleRadians + spanRadians * 0.5) / stepRadians);
        if (last <= first)
        {
            last = first + 1;
        }

        return Build(terrain, first, last - first, stepRadians);
    }

    /// <summary>
    /// Construye el tramo de una celda de la grilla de tramos: cubre
    /// <c>[tileIndex * ancho, (tileIndex + 1) * ancho]</c>, con el ancho dado
    /// por <see cref="StepsPerChunk"/> pasos. Es lo que usa el sistema solar
    /// para cachear tramos por indice.
    /// </summary>
    public static TerrainChunk ForTile(
        TerrainGenerator terrain,
        long tileIndex,
        double spanRadians,
        double stepRadians)
    {
        ValidateStep(stepRadians);
        long steps = StepsPerChunk(spanRadians, stepRadians);
        return Build(terrain, tileIndex * steps, steps, stepRadians);
    }

    /// <summary>
    /// Cantidad de pasos por tramo para un ancho pedido: redondea hacia arriba
    /// para que el tramo nunca quede mas angosto que el arco solicitado.
    /// </summary>
    public static long StepsPerChunk(double spanRadians, double stepRadians)
    {
        ValidateStep(stepRadians);
        if (!(spanRadians > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(spanRadians), "El arco debe ser positivo.");
        }

        long steps = (long)System.Math.Ceiling(spanRadians / stepRadians - 1e-9);
        return steps < 1 ? 1 : steps;
    }

    /// <summary>
    /// Indice de la celda que contiene un angulo con el ancho de tramo dado.
    /// </summary>
    public static long TileIndex(double angleRadians, double spanRadians, double stepRadians)
    {
        long steps = StepsPerChunk(spanRadians, stepRadians);
        return (long)System.Math.Floor(angleRadians / (steps * stepRadians));
    }

    private static TerrainChunk Build(TerrainGenerator terrain, long startIndex, long steps, double stepRadians)
    {
        if (terrain is null)
        {
            throw new ArgumentNullException(nameof(terrain));
        }

        if (steps < 1 || steps > int.MaxValue - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(steps), "Cantidad de pasos fuera de rango.");
        }

        int stepsInt = (int)steps;
        var heights = new double[stepsInt + 1];
        for (int i = 0; i <= stepsInt; i++)
        {
            heights[i] = terrain.HeightAtAngle((startIndex + i) * stepRadians);
        }

        return new TerrainChunk(
            startIndex * stepRadians,
            (startIndex + steps) * stepRadians,
            stepRadians,
            heights);
    }

    private static void ValidateStep(double stepRadians)
    {
        if (!(stepRadians > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(stepRadians), "El paso debe ser positivo.");
        }
    }
}

/// <summary>
/// Clave de un tramo cacheado.
///
/// Incluye el paso angular a proposito: el mismo cuerpo y el mismo tramo de
/// angulos se pueden pedir con pasos distintos (el dibujo usa uno derivado del
/// ancho visible), y dos tramos con pasos distintos no son intercambiables. Sin
/// el paso en la clave se pisarian entre si.
///
/// La identidad es el par de indices globales de la grilla mas el paso, que
/// determina sin ambiguedad el inicio, el fin y la resolucion del tramo.
/// </summary>
public readonly record struct TerrainChunkKey(CelestialBody Body, long StartSample, long EndSample, double StepAngle);

/// <summary>
/// Cache de tramos con capacidad fija y desalojo LRU por uso reciente.
///
/// Motivo de la politica: el terreno se consulta fotograma a fotograma cerca de
/// la nave, asi que los tramos del lugar donde esta la nave se tocan siempre y
/// los que quedaron atras dejan de tocarse. Un LRU por recencia equivale en la
/// practica a un LRU por distancia al cuerpo en vuelo, pero no necesita estimar
/// esa distancia ni recorrer el cache para desalojar. La capacidad fija pone un
/// techo duro a la memoria y evita que recorrer un planeta entero haga crecer el
/// cache sin limite: con 64 tramos, aun en el peor caso de unos 440 muestras por
/// tramo, son del orden de 200 KB por sistema solar.
/// </summary>
public sealed class TerrainChunkCache
{
    /// <summary>Capacidad por defecto: suficiente para varias vueltas de tramos alrededor de la nave.</summary>
    public const int DefaultCapacity = 64;

    private readonly int _capacity;
    private readonly Dictionary<TerrainChunkKey, LinkedListNode<Entry>> _nodes = new();
    private readonly LinkedList<Entry> _lru = new();

    public TerrainChunkCache(int capacity = DefaultCapacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "La capacidad debe ser positiva.");
        }

        _capacity = capacity;
    }

    /// <summary>Maxima cantidad de tramos vivos.</summary>
    public int Capacity => _capacity;

    /// <summary>Cantidad de tramos vivos ahora mismo.</summary>
    public int Count => _nodes.Count;

    /// <summary>
    /// Devuelve el tramo de la clave, creandolo con <paramref name="factory"/>
    /// si no estaba. Un acierto lo marca como el mas reciente; un tramo nuevo
    /// desaloja al menos reciente si se supera la capacidad.
    /// </summary>
    public TerrainChunk GetOrAdd(TerrainChunkKey key, Func<TerrainChunk> factory)
    {
        if (factory is null)
        {
            throw new ArgumentNullException(nameof(factory));
        }

        if (_nodes.TryGetValue(key, out LinkedListNode<Entry>? node))
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
            return node.Value.Chunk;
        }

        TerrainChunk chunk = factory();
        LinkedListNode<Entry> added = _lru.AddFirst(new Entry(key, chunk));
        _nodes[key] = added;

        while (_nodes.Count > _capacity)
        {
            LinkedListNode<Entry> oldest = _lru.Last!;
            _lru.RemoveLast();
            _nodes.Remove(oldest.Value.Key);
        }

        return chunk;
    }

    /// <summary>Vacia el cache.</summary>
    public void Clear()
    {
        _nodes.Clear();
        _lru.Clear();
    }

    private readonly record struct Entry(TerrainChunkKey Key, TerrainChunk Chunk);
}
