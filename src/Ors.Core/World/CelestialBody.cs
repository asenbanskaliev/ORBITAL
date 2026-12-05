using Ors.Core.Numerics;
using Ors.Core.Orbital;

namespace Ors.Core.World;

/// <summary>
/// Modelo de atmosfera de un cuerpo celeste.
/// La densidad decae de forma exponencial y llega exactamente a cero en el
/// borde superior, para que no haya discontinuidad al salir de la atmosfera.
/// </summary>
public sealed class AtmosphereModel
{
    /// <summary>Altura total de la atmosfera fisica sobre la superficie, en metros.</summary>
    public double Height { get; init; }

    /// <summary>Densidad en la superficie.</summary>
    public double SurfaceDensity { get; init; }

    /// <summary>
    /// Factor de caida. Cuanto mas alto, mas rapido se vacia la atmosfera.
    /// Con curve = 10 la densidad cae a ~1/22000 en el borde superior.
    /// </summary>
    public double Curve { get; init; }

    /// <summary>
    /// Multiplicador de resistencia de paracaidas que vale un cuerpo que no
    /// declara el suyo. Es tambien el valor que toma un archivo de sistema que
    /// no trae el campo, igual que un guardado viejo sin anclaje.
    /// </summary>
    public const double DefaultParachuteMultiplier = 1.0;

    /// <summary>Multiplicador de resistencia de paracaidas.</summary>
    public double ParachuteMultiplier { get; init; } = DefaultParachuteMultiplier;

    /// <summary>
    /// Fraccion de la atmosfera considerada "alta".
    ///
    /// Dato de catalogo sin efecto en el nucleo: el cargador lo lleva del archivo
    /// de sistema al modelo y ninguna regla de vuelo lo lee. No cambia la
    /// densidad, ni el corte de atmosfera, ni el calentamiento (TODO 241,
    /// "Conocido" en CHANGELOG.md). Se conserva porque forma parte de la referencia
    /// de la referencia y lo necesitara la capa de presentacion. Cablearlo al vuelo
    /// contradice la altura declarada en <see cref="Height"/>: la Tierra cortaria
    /// su atmosfera a 9 990 m en vez de 30 000 m.
    /// </summary>
    public double UpperAtmosphere { get; init; } = 0.333;

    /// <summary>
    /// Intensidad del frente de choque del reingreso.
    ///
    /// Dato de catalogo sin efecto en el nucleo: el cargador lo lleva del archivo
    /// de sistema al modelo y ninguna regla de vuelo lo lee. No escala el calor
    /// ni el dano (TODO 241, "Conocido" en CHANGELOG.md). En la referencia de la referencia
    /// no documenta su significado fisico, solo el numero, asi que no hay con que
    /// calibrar un efecto; se conserva para la capa de presentacion.
    /// </summary>
    public double ShockwaveIntensity { get; init; } = 1.0;

    /// <summary>Velocidad minima (relativa) a la que empieza el calentamiento.</summary>
    public double MinHeatingVelocityMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Densidad a una altura dada. Devuelve 0 fuera de la atmosfera o en el borde.
    /// Formula: rho(h) = (exp(-curve * h / H) - exp(-curve)) * rho_0
    /// </summary>
    public double DensityAtHeight(double height)
    {
        if (height < 0 || height > Height || Height <= 0)
        {
            return 0.0;
        }

        double ratio = height / Height;
        return (System.Math.Exp(-Curve * ratio) - System.Math.Exp(-Curve)) * SurfaceDensity;
    }
}

/// <summary>
/// Cuerpo celeste del sistema: planeta, luna o estrella.
/// El parametro gravitacional se guarda como <see cref="Mass"/>, que en este
/// simulador es mu = g_superficie * radio^2 (unidades del juego, no SI real).
/// </summary>
public sealed class CelestialBody
{
    public CelestialBody(string codeName, double radius, double surfaceGravity)
    {
        CodeName = codeName;
        Radius = radius;
        SurfaceGravity = surfaceGravity;
        Mass = surfaceGravity * radius * radius;
    }

    /// <summary>Identificador interno, estable en guardados.</summary>
    public string CodeName { get; }

    /// <summary>Nombre visible.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Radio de la superficie, en metros.</summary>
    public double Radius { get; }

    /// <summary>Gravedad en la superficie, en m/s^2.</summary>
    public double SurfaceGravity { get; }

    /// <summary>Parametro gravitacional mu = g * r^2.</summary>
    public double Mass { get; }

    /// <summary>Radio de la esfera de influencia. Infinito para la raiz del sistema.</summary>
    public double SphereOfInfluence { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// Multiplicador que vale un cuerpo que no declara el suyo. Es tambien el
    /// valor que toma un archivo de sistema que no trae el campo, igual que un
    /// guardado viejo.
    /// </summary>
    public const double DefaultSphereOfInfluenceMultiplier = 1.0;

    /// <summary>
    /// Multiplicador aplicado a la formula de Laplace para agrandar la SOI.
    /// El juego original usa valores entre 1.0 y 8.0 por cuerpo. En la raiz no
    /// cambia ninguna esfera de influencia (la raiz vale infinito y no orbita a
    /// nadie), pero se guarda igual porque es parte del sistema.
    /// </summary>
    public double SphereOfInfluenceMultiplier { get; set; } = DefaultSphereOfInfluenceMultiplier;

    public AtmosphereModel? Atmosphere { get; set; }

    public CelestialBody? Parent { get; set; }

    /// <summary>Orbita alrededor del padre. Nula para el cuerpo raiz.</summary>
    public ConicOrbit? Orbit { get; set; }

    /// <summary>Altura maxima del terreno. Se usa para el radio de seguridad del timewarp.</summary>
    public double MaxTerrainHeight { get; set; }

    /// <summary>
    /// Altura del nivel del mar sobre el radio base, en metros.
    /// Nulo si el cuerpo no tiene agua.
    /// </summary>
    public double? SeaLevel { get; set; }

    /// <summary>Indica si el cuerpo tiene agua en la superficie.</summary>
    /// <remarks>Se queda: derivado del catalogo; el renderer y el HUD deben consultarlo en vez de leer <see cref="SeaLevel"/> directo.</remarks>
    public bool HasWater => SeaLevel is not null;

    /// <summary>
    /// Cuantas veces mas impacto tolera el agua que el terreno firme en un cuerpo
    /// que no declara el suyo. Es tambien el valor que toma un archivo de sistema
    /// que no trae el campo, igual que un guardado viejo.
    /// </summary>
    public const double DefaultWaterImpactMultiplier = 3.0;

    /// <summary>
    /// Cuantas veces mas impacto tolera el agua que el terreno firme.
    /// Amerizar es mas benigno que estrellarse contra una montana.
    /// </summary>
    public double WaterImpactMultiplier { get; set; } = DefaultWaterImpactMultiplier;

    /// <summary>
    /// Periodo de rotacion propio en segundos. Cero si no rota; un periodo
    /// negativo gira en sentido retrogrado.
    /// </summary>
    public double RotationPeriod { get; set; }

    /// <summary>
    /// Angulo de rotacion inicial de un cuerpo que no declara el suyo. Es tambien
    /// el valor que toma un archivo de sistema que no trae el campo.
    /// </summary>
    public const double DefaultInitialRotation = 0.0;

    /// <summary>Angulo de rotacion inicial de la superficie, en radianes.</summary>
    public double InitialRotation { get; set; } = DefaultInitialRotation;

    /// <summary>Color base para el mapa orbital.</summary>
    public (float R, float G, float B) MapColor { get; set; } = (0.5f, 0.5f, 0.5f);

    public bool HasAtmosphere => Atmosphere is not null;

    /// <summary>Altura del borde superior de la atmosfera. -infinito si no tiene.</summary>
    public double AtmosphereHeight => Atmosphere?.Height ?? double.NegativeInfinity;

    /// <summary>Radio por debajo del cual se puede acelerar el tiempo sin fisica.</summary>
    public double TimewarpRadiusAscend => Radius + RoundTimewarpHeight(TimewarpHeight);

    /// <summary>
    /// Radio por debajo del cual hay que volver a fisica real al descender.
    /// Toma el mayor entre altura de timewarp, terreno, mar y atmosfera.
    /// </summary>
    public double TimewarpRadiusDescend => Radius + System.Math.Max(
        System.Math.Max(MaxTerrainHeight, SeaLevel ?? double.NegativeInfinity),
        System.Math.Max(TimewarpHeight, AtmosphereHeight));

    /// <summary>Altura de referencia para el corte de timewarp.</summary>
    public double TimewarpHeight { get; set; } = 25000.0;

    /// <summary>Gravedad a una distancia del centro. g = mu / r^2</summary>
    /// <remarks>Se queda: dato de catalogo; el HUD de vuelo debe mostrar la gravedad local con esta consulta.</remarks>
    public double GravityAtRadius(double radius)
    {
        double sqr = radius * radius;
        if (sqr < 1e-12)
        {
            return 0.0;
        }

        return Mass / sqr;
    }

    /// <summary>
    /// Vector de gravedad en una posicion relativa al centro del cuerpo.
    /// Apunta siempre hacia el centro.
    /// </summary>
    public Vec2d GravityAt(Vec2d position)
    {
        double sqr = position.SqrMagnitude;
        if (sqr < 1e-12)
        {
            return Vec2d.Zero;
        }

        return position.Normalized * (-Mass / sqr);
    }

    /// <summary>Velocidad orbital circular a una distancia del centro.</summary>
    /// <remarks>Se queda: consulta de catalogo que hoy solo usan las pruebas; el HUD orbital debe preferirla antes que <c>KeplerSolver.CircularVelocity</c>.</remarks>
    public double CircularVelocityAt(double radius) => KeplerSolver.CircularVelocity(Mass, radius);

    /// <summary>Densidad atmosferica a una altura sobre la superficie.</summary>
    public double AtmosphericDensity(double height) => Atmosphere?.DensityAtHeight(height) ?? 0.0;

    /// <summary>Indica si una posicion relativa al centro esta dentro de la atmosfera.</summary>
    public bool IsInsideAtmosphere(Vec2d position)
        => Atmosphere is not null && position.Magnitude < Radius + Atmosphere.Height;

    /// <summary>Indica si una posicion relativa al centro esta fuera de la esfera de influencia.</summary>
    public bool IsOutsideSphereOfInfluence(Vec2d position)
        => position.Magnitude > SphereOfInfluence;

    /// <summary>
    /// Margen con el que se da por entrado en la esfera de un cuerpo hijo.
    /// </summary>
    /// <remarks>
    /// Lo usan la simulacion (<c>FlightSimulator</c>) y la prediccion
    /// (<c>TrajectoryPredictor</c>). Tiene que ser el mismo numero en los dos o la
    /// linea dibujada cambia de cuerpo antes o despues que la nave: por eso vive
    /// aca y no repetido en cada uno.
    /// </remarks>
    public const double SphereOfInfluenceEntryMargin = 0.999;

    /// <summary>Posicion del cuerpo en coordenadas del sistema solar en un instante dado.</summary>
    public Vec2d SolarSystemPosition(double time)
    {
        if (Parent is null)
        {
            return Vec2d.Zero;
        }

        return Parent.SolarSystemPosition(time) + (Orbit?.PositionAt(time) ?? Vec2d.Zero);
    }

    /// <summary>Velocidad del cuerpo en coordenadas del sistema solar en un instante dado.</summary>
    public Vec2d SolarSystemVelocity(double time)
    {
        if (Parent is null)
        {
            return Vec2d.Zero;
        }

        return Parent.SolarSystemVelocity(time) + (Orbit?.VelocityAt(time) ?? Vec2d.Zero);
    }

    /// <summary>Posición relativa sin restar dos posiciones absolutas casi iguales.</summary>
    public Vec2d PositionRelativeTo(CelestialBody focus, double time)
        => RelativeState(focus, time, velocity: false);

    /// <summary>Velocidad relativa con el mismo origen e instante que la posición.</summary>
    public Vec2d VelocityRelativeTo(CelestialBody focus, double time)
        => RelativeState(focus, time, velocity: true);

    private Vec2d RelativeState(CelestialBody focus, double time, bool velocity)
    {
        ArgumentNullException.ThrowIfNull(focus);
        if (ReferenceEquals(this, focus)) return Vec2d.Zero;

        // Se cancela el camino compartido antes de hacer aritmética. Así, una
        // luna cercana a un planeta distante conserva sus metros y m/s.
        // No se crean listas ni se consultan órbitas de los ancestros comunes.
        CelestialBody a = this, b = focus;
        int da = Depth(a), db = Depth(b);
        Vec2d difference = Vec2d.Zero;
        while (da > db)
        {
            difference += Edge(a);
            a = a.Parent!;
            da--;
        }
        while (db > da)
        {
            difference -= Edge(b);
            b = b.Parent!;
            db--;
        }
        while (!ReferenceEquals(a, b) && a.Parent is not null && b.Parent is not null)
        {
            difference += Edge(a) - Edge(b);
            a = a.Parent;
            b = b.Parent;
        }
        // Dos raíces distintas se consideran en el origen, como ocurre con
        // SolarSystemPosition/Velocity. Un sistema sellado tiene una sola raíz.
        return difference;

        Vec2d Edge(CelestialBody body) => body.Orbit is { } orbit
            ? velocity ? orbit.VelocityAt(time) : orbit.PositionAt(time)
            : Vec2d.Zero;
        static int Depth(CelestialBody body)
        {
            int depth = 0;
            while (body.Parent is { } parent) { depth++; body = parent; }
            return depth;
        }
    }

    /// <summary>
    /// Angulo de rotacion de la superficie en un instante dado, en [0, 2*pi).
    ///
    /// Solo el periodo exactamente cero deja la superficie fija en el angulo
    /// inicial. Un periodo negativo es rotacion retrograda: el signo lleva el
    /// sentido y el angulo avanza hacia el lado contrario. Es la misma
    /// convencion que la co-rotacion que mueve el aire y mide el impacto, que
    /// gira al reves cuando el periodo es negativo
    /// (FlightSimulator.CoRotationVelocityAt). Con "&lt;= 0"
    /// Venus, Urano y Pluton -los retrogrados de la referencia por defecto- quedaban
    /// congelados en su angulo inicial.
    /// </summary>
    public double RotationAt(double time)
    {
        if (RotationPeriod == 0)
        {
            return InitialRotation;
        }

        return MathUtil.PositiveAngle(InitialRotation + time / RotationPeriod * System.Math.Tau);
    }

    /// <summary>
    /// Redondea la altura de timewarp a una potencia de diez "comoda" para que
    /// el corte no ocurra a una altura arbitraria.
    /// </summary>
    private static double RoundTimewarpHeight(double height)
    {
        if (height <= 0)
        {
            return 0;
        }

        double step = System.Math.Pow(10.0, System.Math.Floor(System.Math.Log10(height / 2.0))) / 2.0;
        return step <= 0 ? height : System.Math.Round(height / step, System.MidpointRounding.AwayFromZero) * step;
    }

    public override string ToString() => $"{CodeName} (R={Radius:0} m, g={SurfaceGravity:0.##} m/s²)";
}
