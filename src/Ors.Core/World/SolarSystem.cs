using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;

namespace Ors.Core.World;

/// <summary>
/// Contenedor del sistema solar: cuerpos, jerarquia y resolucion de esferas de
/// influencia. Es el punto de entrada para saber que cuerpo gobierna una
/// posicion dada.
/// </summary>
public sealed class SolarSystem
{
    private readonly List<CelestialBody> _bodies = new();
    private readonly Dictionary<string, CelestialBody> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<CelestialBody, TerrainGenerator> _terrain = new();
    private readonly TerrainChunkCache _terrainChunks = new();

    /// <summary>Ancho angular por defecto de un tramo de terreno, en radianes.</summary>
    private const double TerrainChunkSpan = 0.05;

    /// <summary>Paso angular por defecto de las muestras de un tramo, en radianes.</summary>
    private const double TerrainChunkStep = 0.0005;

    /// <summary>Nombre del sistema, se guarda en las partidas.</summary>
    public string Name { get; set; } = "Default";

    /// <summary>
    /// Escalas con las que se construyeron los cuerpos. Se aplican en
    /// <see cref="Add"/> y valen 1.0 en el sistema sin preset.
    /// </summary>
    public SystemScaling Scaling { get; init; } = SystemScaling.Unscaled;

    /// <summary>
    /// Ajustes con los que se creo este mundo: dificultad y semilla del terreno.
    ///
    /// Viaja con el sistema y no se deduce despues: la semilla cambia el relieve
    /// que pisa la nave y, en el sistema de fabrica, la dificultad ya esta
    /// aplicada al radio de cada cuerpo, asi que ninguno de los dos se puede
    /// reconstruir mirando el sistema terminado.
    ///
    /// Un sistema que viene de un archivo propio no escala sus cuerpos —la
    /// escala la declaran sus radios— pero conserva la dificultad como el
    /// balance de la partida: es el nivel que compone el calor y el paracaidas y
    /// el que la partida guardada tiene que devolver al continuar (item 481).
    /// Ese registro lo declara en <see cref="WorldSettings.DifficultyScalesBodies"/>
    /// (falso contra verdadero en un mundo de fabrica), para que quien lea la
    /// dificultad de aca sepa si significa "preset" o "balance" sin adivinarlo
    /// por la escala: un mundo de fabrica en Normal tambien tiene la escala
    /// neutra (item 493).
    /// Ver <see cref="SolarSystemLoader.FromFile(SolarSystemFile, WorldSettings)"/>.
    /// </summary>
    public WorldSettings Settings { get; init; } = WorldSettings.Default;

    /// <summary>Cuerpo raiz (la estrella).</summary>
    public CelestialBody Root { get; private set; } = null!;

    /// <summary>Todos los cuerpos, incluida la raiz.</summary>
    public IReadOnlyList<CelestialBody> Bodies => _bodies;

    /// <summary>
    /// Agrega un cuerpo al sistema. Debe llamarse antes de <see cref="Seal"/>.
    ///
    /// El radio y la gravedad pasan por <see cref="Scaling"/>: un cuerpo puede
    /// declarar su propia escala de radio o de gravedad, y en ese caso esa escala
    /// reemplaza a la global. Ver <see cref="SystemScaling.ApplyRadius"/> y
    /// <see cref="SystemScaling.ApplyGravity"/>.
    /// </summary>
    public CelestialBody Add(string codeName, double radius, double surfaceGravity)
    {
        var body = new CelestialBody(
            codeName,
            Scaling.ApplyRadius(codeName, radius),
            Scaling.ApplyGravity(codeName, surfaceGravity));
        _bodies.Add(body);
        _byName[codeName] = body;
        return body;
    }

    public CelestialBody? Find(string codeName)
        => _byName.TryGetValue(codeName, out var body) ? body : null;

    public CelestialBody Require(string codeName)
        => Find(codeName) ?? throw new KeyNotFoundException($"Cuerpo desconocido: {codeName}");

    /// <summary>
    /// Cierra la construccion: ordena la jerarquia, calcula esferas de influencia
    /// y valida que exista una unica raiz sin padre.
    /// </summary>
    public void Seal()
    {
        var roots = _bodies.Where(b => b.Parent is null).ToList();
        if (roots.Count != 1)
        {
            throw new InvalidOperationException(
                $"El sistema solar debe tener exactamente un cuerpo raiz; hay {roots.Count}.");
        }

        Root = roots[0];
        Root.SphereOfInfluence = double.PositiveInfinity;

        // Se calculan las SOI de hijos a padres; el orden no importa porque la
        // formula solo depende de la masa del padre, no de su SOI.
        foreach (var body in _bodies)
        {
            if (body.Parent is null || body.Orbit is null)
            {
                continue;
            }

            body.SphereOfInfluence = KeplerSolver.SphereOfInfluence(
                body.Orbit.SemiMajorAxis,
                body.Mass,
                body.Parent.Mass,
                body.SphereOfInfluenceMultiplier);
        }
    }

    /// <summary>Profundidad del cuerpo en la jerarquia. La raiz es 0.</summary>
    public static int Depth(CelestialBody body)
    {
        int depth = 0;
        var current = body.Parent;
        while (current is not null)
        {
            depth++;
            current = current.Parent;
        }

        return depth;
    }

    /// <summary>
    /// Devuelve el cuerpo cuya esfera de influencia contiene la posicion dada,
    /// en coordenadas del sistema solar. Si ninguno la contiene, devuelve la raiz.
    /// </summary>
    public CelestialBody GetBodyAt(Vec2d solarSystemPosition, double time)
        => GetBodyAt(Root, solarSystemPosition, time);

    /// <summary>
    /// Resuelve la esfera desde el marco que contiene el estado de vuelo.
    /// No suma y resta las posiciones absolutas de ancestros compartidos.
    /// </summary>
    public CelestialBody GetBodyAt(CelestialBody reference, Vec2d position, double time)
    {
        ArgumentNullException.ThrowIfNull(reference);
        CelestialBody best = Root;

        foreach (var body in _bodies)
        {
            if (body.Parent is null || !MathUtil.IsFinite(body.SphereOfInfluence))
            {
                continue;
            }

            Vec2d offset = reference.PositionRelativeTo(body, time) + position;
            if (offset.Magnitude < body.SphereOfInfluence)
            {
                // Gana el cuerpo mas profundo de la jerarquia (la luna sobre el planeta).
                if (Depth(body) > Depth(best))
                {
                    best = body;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Todos los cuerpos ordenados por profundidad, la raiz primero.
    ///
    /// La profundidad manda; entre hermanos manda el orden de declaracion, no el
    /// alfabetico. No hay desempate explicito porque <c>OrderBy</c> es estable y
    /// conserva el orden de insercion entre los iguales. Esto es lo que dibuja el
    /// mapa del sistema, y desempatar por nombre cambiaba que disco queda encima
    /// donde dos hermanos se solapan: en la vista heliocentrica Tierra, Venus y
    /// Mercurio se tapan entre si, y el orden alfabetico ponia a Venus ultimo.
    /// </summary>
    public IEnumerable<CelestialBody> BodiesByDepth() => _bodies.OrderBy(Depth);

    /// <summary>
    /// Generador de terreno del cuerpo, creado a demanda y cacheado.
    /// La altura maxima escala con el radio (0,6 %) y lleva un piso de 20 m que
    /// suple las amplitudes por cuerpo de la referencia (RELIEVE-PISO-332). La
    /// semilla sale de <see cref="Settings"/>: es la del mundo, no la del cuerpo.
    /// </summary>
    public TerrainGenerator GetTerrain(CelestialBody body)
    {
        if (_terrain.TryGetValue(body, out var terrain))
        {
            return terrain;
        }

        double maxHeight = System.Math.Max(20.0, body.Radius * 0.006);
        terrain = new TerrainGenerator(body.CodeName, maxHeight, seed: Settings.TerrainSeed);
        _terrain[body] = terrain;
        return terrain;
    }

    /// <summary>Altura del terreno de un cuerpo en un angulo dado.</summary>
    public double TerrainHeightAt(CelestialBody body, double angleRadians)
        => GetTerrain(body).HeightAtAngle(angleRadians);

    /// <summary>
    /// Radio de la superficie donde se apoya la nave, contando el agua.
    /// El mar tapa el terreno: si el fondo queda por debajo del nivel del mar,
    /// la superficie es el mar y no el fondo.
    /// </summary>
    public double SurfaceRadiusAt(CelestialBody body, double angleRadians)
        => body.Radius + System.Math.Max(
            TerrainHeightAt(body, angleRadians),
            body.SeaLevel ?? double.NegativeInfinity);

    /// <summary>Indica si en un angulo dado la superficie es agua y no terreno.</summary>
    public bool IsWaterAt(CelestialBody body, double angleRadians)
        => body.SeaLevel is double level && TerrainHeightAt(body, angleRadians) < level;

    /// <summary>
    /// Cantidad de tramos de terreno vivos en el cache de este sistema.
    /// Sirve para comprobar que el terreno no se materializa lejos de la nave.
    /// </summary>
    public int TerrainChunkCount => _terrainChunks.Count;

    /// <summary>
    /// Tramo de terreno que contiene el angulo, generado a demanda y cacheado.
    ///
    /// El cuerpo se divide en celdas de <see cref="TerrainChunkSpan"/> radianes;
    /// solo se genera la celda pedida, no las demas. El cache tiene capacidad
    /// fija (ver <see cref="TerrainChunkCache"/>), asi que el terreno no crece
    /// sin limite. Si el angulo cae justo en un borde, la celda elegida es la de
    /// arriba, pero ambos tramos contiguos comparten la muestra del borde.
    ///
    /// Este metodo no cambia <see cref="SurfaceRadiusAt"/>: la fisica y el
    /// llamador actual siguen usando la altura analitica del generador.
    /// </summary>
    public TerrainChunk GetTerrainChunk(CelestialBody body, double angleRadians)
    {
        long steps = TerrainChunks.StepsPerChunk(TerrainChunkSpan, TerrainChunkStep);
        long tileIndex = TerrainChunks.TileIndex(angleRadians, TerrainChunkSpan, TerrainChunkStep);
        long startSample = tileIndex * steps;
        var key = new TerrainChunkKey(body, startSample, startSample + steps, TerrainChunkStep);

        return _terrainChunks.GetOrAdd(
            key,
            () => TerrainChunks.ForTile(GetTerrain(body), tileIndex, TerrainChunkSpan, TerrainChunkStep));
    }

    /// <summary>
    /// Tramo que cubre todo el arco <c>[angle - span/2, angle + span/2]</c> con
    /// el paso indicado, generado a demanda y cacheado.
    ///
    /// Es la variante que usa el dibujo: el ancho y el paso salen del arco
    /// visible, no de una celda fija. La clave del cache incluye el paso, de
    /// modo que el mismo angulo pedido con dos resoluciones distintas produce
    /// dos tramos distintos y no se mezclan.
    /// </summary>
    public TerrainChunk GetTerrainChunk(
        CelestialBody body,
        double angleRadians,
        double spanRadians,
        double stepRadians)
    {
        if (!(spanRadians > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(spanRadians), "El arco debe ser positivo.");
        }

        if (!(stepRadians > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(stepRadians), "El paso debe ser positivo.");
        }

        long first = (long)System.Math.Floor((angleRadians - spanRadians * 0.5) / stepRadians);
        long last = (long)System.Math.Ceiling((angleRadians + spanRadians * 0.5) / stepRadians);
        if (last <= first)
        {
            last = first + 1;
        }

        var key = new TerrainChunkKey(body, first, last, stepRadians);

        return _terrainChunks.GetOrAdd(
            key,
            () => TerrainChunks.For(GetTerrain(body), angleRadians, spanRadians, stepRadians));
    }

    /// <summary>Ruta desde la raiz hasta el cuerpo indicado.</summary>
    /// <remarks>Se queda; el mapa del sistema debe usarla para dibujar la jerarquia.</remarks>
    public static IReadOnlyList<CelestialBody> PathToRoot(CelestialBody body)
    {
        var path = new List<CelestialBody>();
        var current = body;
        while (current is not null)
        {
            path.Add(current);
            current = current.Parent;
        }

        path.Reverse();
        return path;
    }

    /// <summary>
    /// Busca el cuerpo ancestro (o el mismo) que contiene la posicion, subiendo
    /// por la jerarquia.
    ///
    /// Lo usa <see cref="Persistence.SaveGameService.Load"/>: una partida vieja
    /// puede declarar un cuerpo cuya esfera de influencia ya no contiene la nave,
    /// y ese caso solo se corrige subiendo por la jerarquia. Si la posicion esta
    /// dentro del cuerpo de partida, devuelve ese mismo cuerpo.
    /// </summary>
    public CelestialBody? FindContainingAncestor(CelestialBody start, Vec2d solarSystemPosition, double time)
    {
        var current = start;
        while (current is not null)
        {
            Vec2d center = current.SolarSystemPosition(time);
            if ((solarSystemPosition - center).Magnitude <= current.SphereOfInfluence)
            {
                return current;
            }

            current = current.Parent;
        }

        return null;
    }
}

/// <summary>
/// Factores con los que un preset de dificultad escala un sistema solar.
///
/// Los tres valen 1.0 en el sistema sin escalar y, en ese caso, ningún valor
/// pasa por una multiplicación: el sistema queda exactamente como está descrito.
///
/// La gravedad de superficie no aparece como escala global a propósito: es la
/// magnitud que se conserva entre dificultades. <see cref="CelestialBody.Mass"/>
/// se deriva de ella y del radio, así que escala sola con el cuadrado de la
/// escala de longitud, y la velocidad orbital en la superficie
/// (<c>sqrt(g * r)</c>) crece con la raíz de esa escala. Con la escala de
/// distancia creciendo igual que el radio, la jerarquía de lunas y la esfera de
/// influencia (que sale de la distancia y de las masas) se mantienen
/// proporcionales al cuerpo.
///
/// <see cref="BodyOverrides"/> agrega las escalas que algunos cuerpos declaran
/// por su cuenta. Ahí sí hay una escala de gravedad por cuerpo: su valor
/// reemplaza al 1.0 global y el parámetro gravitacional se recalcula con la
/// gravedad resultante.
/// </summary>
public readonly record struct SystemScaling(double Length, double AtmosphereHeight, double AtmosphereCurve)
{
    /// <summary>
    /// Escalas propias de algunos cuerpos. Nulo en el sistema sin preset, donde
    /// cada cuerpo usa las escalas globales de arriba.
    /// </summary>
    public BodyScaleOverrides? BodyOverrides { get; init; }

    /// <summary>Escala neutra: no toca ningún valor.</summary>
    public static SystemScaling Unscaled => new(1.0, 1.0, 1.0);

    /// <summary>Indica si las tres escalas globales son neutras.</summary>
    public bool IsIdentity
        => Length == 1.0 && AtmosphereHeight == 1.0 && AtmosphereCurve == 1.0;

    /// <summary>Escala un radio o una distancia orbital.</summary>
    public double ApplyLength(double value) => Length == 1.0 ? value : value * Length;

    /// <summary>
    /// Escala el radio de un cuerpo. Si el cuerpo declara su propia escala, esa
    /// reemplaza a <see cref="Length"/>; si no, se usa la global.
    ///
    /// La distancia orbital NO pasa por acá: la referencia escala la distancia con
    /// su propia tabla (<c>smaDifficultyScale</c>), que en los cuerpos con
    /// override de radio no cambia. Por eso un cuerpo que no crece mantiene su
    /// órbita en la escala global y la jerarquía de lunas se conserva.
    /// </summary>
    public double ApplyRadius(string codeName, double radius)
    {
        BodyScaleOverrides? overrides = BodyOverrides;
        double scale = overrides is not null && overrides.TryGetRadiusScale(codeName, out double own)
            ? own
            : Length;

        return scale == 1.0 ? radius : radius * scale;
    }

    /// <summary>
    /// Escala la gravedad de superficie de un cuerpo. La escala global es 1.0: la
    /// gravedad se conserva entre dificultades, igual que
    /// <c>Difficulty.GravityScale</c> de la referencia, que devuelve 1.0 cuando el
    /// cuerpo no declara nada. Solo cambia si el cuerpo declara su propio factor.
    /// </summary>
    public double ApplyGravity(string codeName, double surfaceGravity)
    {
        BodyScaleOverrides? overrides = BodyOverrides;
        double scale = overrides is not null && overrides.TryGetGravityScale(codeName, out double own)
            ? own
            : 1.0;

        return scale == 1.0 ? surfaceGravity : surfaceGravity * scale;
    }

    /// <summary>Escala la altura de una atmosfera.</summary>
    public double ApplyAtmosphereHeight(double value)
        => AtmosphereHeight == 1.0 ? value : value * AtmosphereHeight;

    /// <summary>Escala la curva de caida de una atmosfera.</summary>
    public double ApplyAtmosphereCurve(double value)
        => AtmosphereCurve == 1.0 ? value : value * AtmosphereCurve;

    /// <summary>
    /// Devuelve la atmosfera escalada. Con la escala neutra devuelve la misma
    /// instancia: el sistema sin preset no gana copias ni cambios.
    /// </summary>
    public AtmosphereModel Apply(AtmosphereModel atmosphere)
        => IsIdentity
            ? atmosphere
            : new AtmosphereModel
            {
                Height = ApplyAtmosphereHeight(atmosphere.Height),
                SurfaceDensity = atmosphere.SurfaceDensity,
                Curve = ApplyAtmosphereCurve(atmosphere.Curve),
                ParachuteMultiplier = atmosphere.ParachuteMultiplier,
                UpperAtmosphere = atmosphere.UpperAtmosphere,
                ShockwaveIntensity = atmosphere.ShockwaveIntensity,
                MinHeatingVelocityMultiplier = atmosphere.MinHeatingVelocityMultiplier,
            };
}
