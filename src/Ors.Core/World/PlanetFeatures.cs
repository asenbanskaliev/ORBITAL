using Ors.Core.Numerics;

namespace Ors.Core.World;

/// <summary>
/// Anillo planetario: una banda plana alrededor del ecuador del cuerpo.
///
/// La referencia lo representa con <c>RingsModule</c> y lee los radios, la
/// opacidad y el color de sus assets. Esos assets no viajan en los datos de
/// planetas que el juego publica en disco, asi que los valores concretos son
/// una eleccion propia de este proyecto: se conservan las proporciones tipicas
/// (el borde interior apenas por fuera de la superficie, el exterior a dos o
/// tres radios) sin pretender copiar el aspecto exacto de la referencia.
///
/// Radios en metros desde el centro del planeta, medidos sobre el mismo radio
/// base que <see cref="CelestialBody.Radius"/>.
/// </summary>
public sealed class PlanetRing
{
    public PlanetRing(
        double innerRadius,
        double outerRadius,
        double planetRadius,
        double opacity,
        (float R, float G, float B) color)
    {
        if (!MathUtil.IsFinite(planetRadius) || planetRadius <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(planetRadius), planetRadius,
                "El radio del planeta tiene que ser positivo.");
        }

        if (!MathUtil.IsFinite(innerRadius) || innerRadius <= planetRadius)
        {
            throw new ArgumentOutOfRangeException(nameof(innerRadius), innerRadius,
                "El borde interior del anillo tiene que quedar fuera de la superficie del planeta.");
        }

        if (!MathUtil.IsFinite(outerRadius) || outerRadius <= innerRadius)
        {
            throw new ArgumentOutOfRangeException(nameof(outerRadius), outerRadius,
                "El borde exterior del anillo tiene que ser mayor que el interior.");
        }

        if (!MathUtil.IsFinite(opacity) || opacity < 0.0 || opacity > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(opacity), opacity,
                "La opacidad del anillo tiene que estar entre 0 y 1.");
        }

        InnerRadius = innerRadius;
        OuterRadius = outerRadius;
        PlanetRadius = planetRadius;
        Opacity = opacity;
        Color = color;
    }

    /// <summary>Borde interior del anillo, en metros desde el centro.</summary>
    public double InnerRadius { get; }

    /// <summary>Borde exterior del anillo, en metros desde el centro.</summary>
    public double OuterRadius { get; }

    /// <summary>Radio del planeta con el que se valido el anillo, en metros.</summary>
    public double PlanetRadius { get; }

    /// <summary>Opacidad de la banda, de 0 (invisible) a 1 (solida).</summary>
    public double Opacity { get; }

    /// <summary>Color de la banda en RGB lineal, de 0 a 1.</summary>
    public (float R, float G, float B) Color { get; }
}

/// <summary>
/// Capa de nubes frontal: un disco de nubes dibujado delante de la superficie
/// del planeta, a una altura fija.
///
/// La referencia la representa con <c>FrontCloudsModule</c> y toma altura,
/// opacidad y cobertura de sus assets, que no distribuye en los datos de
/// planetas. Los valores de la fabrica son una eleccion propia: nubes bajas,
/// semitransparentes y de cobertura parcial, como una capa dispersa.
///
/// La altura es la distancia sobre el radio base del planeta, en metros.
/// </summary>
public sealed class CloudLayer
{
    public CloudLayer(double height, double opacity, double coverage)
    {
        if (!MathUtil.IsFinite(height) || height <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height,
                "La altura de la capa de nubes tiene que ser positiva.");
        }

        if (!MathUtil.IsFinite(opacity) || opacity < 0.0 || opacity > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(opacity), opacity,
                "La opacidad de la capa de nubes tiene que estar entre 0 y 1.");
        }

        if (!MathUtil.IsFinite(coverage) || coverage < 0.0 || coverage > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(coverage), coverage,
                "La cobertura de la capa de nubes tiene que estar entre 0 y 1.");
        }

        Height = height;
        Opacity = opacity;
        Coverage = coverage;
    }

    /// <summary>Altura de la capa sobre la superficie, en metros.</summary>
    public double Height { get; }

    /// <summary>Opacidad de las nubes, de 0 (invisibles) a 1 (tapado total).</summary>
    public double Opacity { get; }

    /// <summary>Fraccion del disco cubierta por nubes, de 0 a 1.</summary>
    public double Coverage { get; }
}

/// <summary>
/// Anillos y capas de nubes por cuerpo, indexados por
/// <see cref="CelestialBody.CodeName"/>.
///
/// El renderizador los consulta por nombre con <see cref="HasRing"/> y
/// <see cref="HasClouds"/>, igual que la referencia consulta sus modulos. Un
/// cuerpo sin datos simplemente no aparece en el mapa: no hay que declarar
/// explicitamente "sin anillos".
///
/// Los nombres se comparan sin distinguir mayusculas, igual que
/// <see cref="SolarSystem.Find"/>.
/// </summary>
public sealed class PlanetFeatures
{
    private readonly Dictionary<string, PlanetRing> _rings = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CloudLayer> _clouds = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Fraccion de la atmosfera del cuerpo a la que flota la capa de nubes
    /// frontal.
    ///
    /// En la referencia de la referencia escala la altura de las nubes con la escala de
    /// atmosfera y no con la del radio (:
    /// <c>frontClouds.height *= num2</c>, con <c>num2 = AtmosphereScale</c>,
    /// mientras los anillos usan <c>num = RadiusScale</c> en <c>:137-143</c>).
    /// Por eso la altura no es un literal: es esta fraccion de la atmosfera del
    /// cuerpo, y el numero absoluto sale de la atmosfera ya escalada. 0.1 da los
    /// 3000 m de la Tierra en Normal, sobre sus 30 km.
    /// </summary>
    private const double CloudHeightFraction = 0.1;

    /// <summary>
    /// Construye los datos de la fabrica sobre el sistema solar por defecto, sin
    /// preset: Saturno con anillos y la Tierra con una capa de nubes.
    /// </summary>
    public static PlanetFeatures Create() => Create(DefaultSolarSystem.Create());

    /// <summary>
    /// Construye los datos a partir de un sistema concreto, que es el que el
    /// preset ya escalo.
    ///
    /// El radio de Saturno no se repite aca: se toma del sistema recibido para
    /// que un cambio en <see cref="DefaultSolarSystem"/> o en la dificultad se
    /// refleje solo. Los radios del anillo, la opacidad y el color son eleccion
    /// propia (la referencia los lee de assets que no tenemos):
    ///
    /// - Borde interior a 1.2 radios del planeta: apenas por fuera de la
    ///   superficie, como la parte interna de los anillos reales.
    /// - Borde exterior a 2.3 radios: una banda ancha, del orden de los anillos
    ///   principales de Saturno.
    /// - Opacidad 0.7 y color (0.85, 0.78, 0.62): una banda clara y
    ///   semitransparente, no un disco solido.
    ///
    /// La capa de nubes de la Tierra tambien es eleccion propia: un decimo de la
    /// atmosfera del cuerpo (<see cref="CloudHeightFraction"/>), opacidad 0.6 y
    /// cobertura 0.5, para que se vea la superficie debajo. En Normal son los
    /// 3000 m de siempre; en Realista, 10 000 m sobre una atmosfera de 100 km.
    ///
    /// Un cuerpo que el sistema no trae no aparece en la fabrica: un sistema del
    /// jugador puede no tener Saturno ni Tierra, y consultarlo no puede romper
    /// el dibujo.
    /// </summary>
    /// <exception cref="ArgumentNullException">El sistema es nulo.</exception>
    public static PlanetFeatures Create(SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(system);

        var features = new PlanetFeatures();

        CelestialBody? saturn = system.Find("Saturn");
        if (saturn is not null)
        {
            double saturnRadius = saturn.Radius;
            features.SetRing("Saturn", new PlanetRing(
                innerRadius: saturnRadius * 1.2,
                outerRadius: saturnRadius * 2.3,
                planetRadius: saturnRadius,
                opacity: 0.7,
                color: (0.85f, 0.78f, 0.62f)));
        }

        CelestialBody? earth = system.Find("Earth");
        if (earth?.Atmosphere is not null)
        {
            features.SetClouds("Earth", new CloudLayer(
                height: earth.Atmosphere.Height * CloudHeightFraction,
                opacity: 0.6,
                coverage: 0.5));
        }

        return features;
    }

    /// <summary>Asocia un anillo al cuerpo indicado, reemplazando el anterior.</summary>
    public void SetRing(string codeName, PlanetRing ring)
    {
        ArgumentNullException.ThrowIfNull(ring);
        _rings[RequireName(codeName)] = ring;
    }

    /// <summary>Asocia una capa de nubes al cuerpo indicado.</summary>
    public void SetClouds(string codeName, CloudLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        _clouds[RequireName(codeName)] = layer;
    }

    /// <summary>Anillo del cuerpo, o nulo si no tiene.</summary>
    public PlanetRing? RingFor(string codeName)
        => _rings.TryGetValue(RequireName(codeName), out var ring) ? ring : null;

    /// <summary>Capa de nubes del cuerpo, o nula si no tiene.</summary>
    public CloudLayer? CloudsFor(string codeName)
        => _clouds.TryGetValue(RequireName(codeName), out var layer) ? layer : null;

    /// <summary>Indica si el cuerpo tiene anillos.</summary>
    public bool HasRing(string codeName) => RingFor(codeName) is not null;

    /// <summary>Indica si el cuerpo tiene capa de nubes.</summary>
    public bool HasClouds(string codeName) => CloudsFor(codeName) is not null;

    private static string RequireName(string codeName)
    {
        if (string.IsNullOrWhiteSpace(codeName))
        {
            throw new ArgumentException("El nombre del cuerpo no puede estar vacio.", nameof(codeName));
        }

        return codeName;
    }
}
