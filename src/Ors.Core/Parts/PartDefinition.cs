using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Categoria de pieza. El editor arma una sola paleta con un encabezado por
/// categoria, no una solapa por categoria.
/// </summary>
public enum PartCategory
{
    Command,
    FuelTank,
    Engine,
    Structural,
    Aerodynamic,
    Utility,
    Separator,
    Docking,
    Rcs,
}

/// <summary>
/// Definicion inmutable de un tipo de pieza.
///
/// Unidades del juego: masa en toneladas, empuje en toneladas-fuerza, ISP en
/// segundos, dimensiones en unidades de rejilla (1 unidad = 1 metro).
/// La relacion entre ellas es la dla obra de referencia:
///   fuerza[kN] = empuje[t] * 9.8
///   delta-v     = ISP * 9.8 * ln(masa_inicial / masa_final)
///   TWR         = empuje / masa
/// </summary>
public sealed record PartDefinition
{
    /// <summary>
    /// Prefijo de id con el que se reconoce un carenado. La pieza del catálogo es
    /// <c>fairing_2x2</c> y la definición no lleva una bandera propia, igual que
    /// el globo se reconoce por prefijo.
    /// </summary>
    private const string FairingIdPrefix = "fairing";

    public required string Id { get; init; }

    private readonly string _displayName = string.Empty;

    /// <summary>Rótulo de la pieza en el idioma activo; el ID sigue siendo la identidad.</summary>
    public required string DisplayName
    {
        get => PartDisplayNames.InCurrentLanguage(Id, _displayName);
        init => _displayName = value;
    }

    /// <summary>Nombre de catálogo estable al exportar una biblioteca de piezas.</summary>
    internal string StableDisplayName => _displayName;

    public PartCategory Category { get; init; } = PartCategory.Structural;

    /// <summary>Ancho en unidades de rejilla.</summary>
    public double Width { get; init; } = 1.0;

    /// <summary>Alto en unidades de rejilla.</summary>
    public double Height { get; init; } = 1.0;

    /// <summary>Masa en seco, sin combustible.</summary>
    public double DryMass { get; init; }

    /// <summary>Capacidad de almacenamiento del recurso combustible, en toneladas.</summary>
    private readonly double _fuelCapacity;

    /// <summary>
    /// Capacidad de combustible, en toneladas. Es la vista derivada de la
    /// capacidad del recurso <see cref="ResourceId.Fuel"/>.
    /// </summary>
    public double FuelCapacity
    {
        get => ResourceCapacity(ResourceId.Fuel);
        init => _fuelCapacity = value;
    }

    /// <summary>
    /// Capacidad de almacenamiento de un recurso, en toneladas. Cero si la pieza
    /// no almacena ese recurso.
    /// </summary>
    public double ResourceCapacity(ResourceId resource) => resource switch
    {
        ResourceId.Fuel => _fuelCapacity,
        _ => 0.0,
    };

    /// <summary>Empuje a maxima potencia, en toneladas-fuerza. Cero si no es motor.</summary>
    public double Thrust { get; init; }

    /// <summary>Impulso especifico en segundos.</summary>
    public double Isp { get; init; }

    /// <summary>
    /// Indica si la pieza es un booster de combustible solido.
    ///
    /// Un booster no responde al acelerador: entrega su empuje completo desde
    /// que enciende hasta que se le acaba la carga, y la ignicion es unica.
    /// El valor por defecto deja intacto el catalogo anterior: toda pieza que no
    /// lo declare es de combustible liquido y se comporta como siempre.
    /// </summary>
    public bool SolidFuel { get; init; }

    /// <summary>
    /// Duracion de la combustion de un booster solido, en segundos. Cero en las
    /// piezas que no son booster.
    ///
    /// Es la duracion declarada la que manda: <see cref="BoosterRules"/> consume
    /// la carga a ritmo constante para que se agote exactamente en estos
    /// segundos, sin importar el empuje que se aplique en el paso.
    /// </summary>
    public double BurnSeconds { get; init; }

    /// <summary>Indica si el motor puede vectorizar el empuje.</summary>
    public bool HasGimbal { get; init; }

    /// <summary>Angulo maximo de vectorizacion, en radianes.</summary>
    public double GimbalRange { get; init; } = 4.0 * Math.PI / 180.0;

    /// <summary>Tolerancia termica en grados sobre la ambiente.</summary>
    public double HeatTolerance { get; init; } = 400.0;

    /// <summary>Indica si la pieza puede separarse como etapa.</summary>
    public bool IsDecoupler { get; init; }

    /// <summary>Fuerza de separacion al accionar el separador, en m/s de impulso.</summary>
    public double SeparationImpulse { get; init; } = 2.0;

    /// <summary>Resistencia estructural: impacto maximo tolerado en m/s.</summary>
    public double CrashTolerance { get; init; } = 12.0;

    /// <summary>Energia que almacena la pieza, en unidades. Cero si no almacena.</summary>
    public double PowerStorage { get; init; }

    /// <summary>
    /// Electricidad que genera la pieza, en unidades por segundo. Cero si no
    /// genera; hoy generan la capsula y el nucleo de sonda.
    /// </summary>
    public double PowerGeneration { get; init; }

    /// <summary>Consumo electrico base, en unidades por segundo.</summary>
    public double PowerConsumption { get; init; }

    /// <summary>Indica si la pieza contiene tripulacion.</summary>
    public int CrewCapacity { get; init; }

    /// <summary>Area de paracaidas desplegado, en m^2. Cero si no tiene.</summary>
    public double ParachuteArea { get; init; }

    public bool IsEngine => Thrust > 0;
    public bool IsTank => FuelCapacity > 0;
    public bool HasParachute => ParachuteArea > 0;

    /// <summary>
    /// Indica si la pieza es un carenado: categoría aerodinámica y prefijo de id,
    /// la misma forma con la que <see cref="BalloonRules.IsBalloon"/> reconoce el
    /// globo.
    ///
    /// Es el único reconocimiento del núcleo y lo leen las dos rutas que antes
    /// tenían su propia copia: la zona que ofrece separarlo
    /// (<see cref="ActivationZones"/>) y la línea de telemetría del HUD. Las dos
    /// condiciones son necesarias: la categoría sola no alcanza porque el cono y
    /// las aletas también son aerodinámicos y no se separan, y el prefijo solo
    /// tampoco, porque <see cref="FairingSplit"/> únicamente separa una pieza
    /// aerodinámica: sin la categoría la zona prometería una acción que la regla
    /// rechaza.
    /// </summary>
    public bool IsFairing => Category == PartCategory.Aerodynamic
                             && Id.StartsWith(FairingIdPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>Masa total cargada al maximo.</summary>
    public double WetMass => DryMass + FuelCapacity;

    /// <summary>Consumo masico a maxima potencia, en t/s.</summary>
    public double MaxMassFlow => IsEngine && Isp > 0 ? Thrust / Isp : 0.0;

    /// <summary>
    /// Delta-v que aporta el combustible propio de esta pieza cuando también es
    /// motor. Es cero para una pieza sin empuje: el combustible de un tanque
    /// sólo rinde a través de un motor, que no es esta pieza.
    /// </summary>
    public double DeltaVCapacity => FuelCapacity <= 0 || !IsEngine
        ? 0.0
        : Isp * MathUtil.G0 * System.Math.Log(WetMass / DryMass);

    /// <summary>Volumen en unidades cubicas de rejilla.</summary>
    public double Volume => Width * Height;

    public override string ToString() => $"{Id} ({DisplayName})";
}
