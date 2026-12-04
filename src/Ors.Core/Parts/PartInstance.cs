using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Una pieza colocada en la nave: referencia a su definicion, posicion en la
/// rejilla y estado propio (cantidades por recurso, motor encendido,
/// vectorizacion).
/// </summary>
public sealed class PartInstance
{
    private readonly double[] _amounts;

    public PartInstance(int id, PartDefinition definition, double gridX, double gridY, int rotation = 0)
    {
        Id = id;
        Definition = definition;
        GridX = gridX;
        GridY = gridY;
        Rotation = ((rotation % 4) + 4) % 4;

        // La pieza arranca llena: cada recurso empieza con la capacidad que
        // declara su definicion.
        _amounts = new double[Resources.Count];
        for (int i = 0; i < _amounts.Length; i++)
        {
            _amounts[i] = definition.ResourceCapacity((ResourceId)i);
        }

        Power = definition.PowerStorage;

        // La reserva de gas también arranca llena: es estado de la pieza, no del
        // vuelo, y sólo los globos la leen.
        GasRemaining = BalloonRules.InflationSeconds;
    }

    /// <summary>Identificador unico dentro de la nave.</summary>
    public int Id { get; }

    public PartDefinition Definition { get; }

    /// <summary>Esquina inferior izquierda en unidades de rejilla.</summary>
    public double GridX { get; set; }

    public double GridY { get; set; }

    /// <summary>Rotacion en cuartos de vuelta (0, 1, 2, 3).</summary>
    public int Rotation { get; set; }

    /// <summary>Cosmetic state only. Geometry and simulation must not use these flags.</summary>
    public VisualReflection Reflection { get; internal set; }

    public bool SupportsVisualReflection => SupportsVisualReflectionOf(Definition.Id);

    internal static bool SupportsVisualReflectionOf(string partId) => partId == "strut_1x4";

    /// <summary>Toggles exactly one local axis without changing the part's footprint or rotation.</summary>
    public bool TryToggleVisualReflection(VisualReflection axis)
    {
        if (!SupportsVisualReflection || axis is not (VisualReflection.Horizontal or VisualReflection.Vertical))
            return false;
        Reflection ^= axis;
        return true;
    }

    /// <summary>
    /// Color propio de la pieza, elegido por el jugador. Nulo significa que la
    /// pieza no tiene color propio y manda el color del catalogo.
    ///
    /// Vive en la instancia y no en la definicion: dos tanques del mismo tipo
    /// pueden llevar colores distintos. El valor por defecto es el del catalogo,
    /// asi que una pieza recien construida y una partida escrita antes de que el
    /// color existiera se pintan igual que siempre; el campo solo viaja al
    /// archivo cuando el jugador eligio un color.
    /// </summary>
    public PartColor? CustomColor { get; set; }

    /// <summary>Energía almacenada en la pieza, en unidades. Solo la usan las baterías.</summary>
    public double Power { get; set; }

    /// <summary>
    /// Gas que le queda al globo, en segundos de sustentación. Sólo los globos lo
    /// leen (ver <see cref="BalloonRules"/>); el resto de las piezas lo ignoran.
    ///
    /// Vive acá y no en una tabla lateral porque es estado de la pieza: así una
    /// copia conserva lo que le quedaba, y el guardado lo puede volcar al archivo
    /// con el mismo formato que el resto del estado por pieza.
    /// </summary>
    public double GasRemaining { get; set; }

    /// <summary>
    /// Indica si la bolsa del globo fue purgada a pedido del jugador. Sólo los
    /// globos lo leen (ver <see cref="BalloonRules"/>); el resto de las piezas
    /// lo ignoran.
    ///
    /// Es un estado distinto de la reserva, y por eso vive aparte: desinflar
    /// purga la bolsa pero conserva el gas, así que el globo puede volver a
    /// inflarse mientras le quede reserva. Arranca en <c>false</c>: un globo
    /// recién construido nace inflado, igual que antes de que existiera la
    /// acción, y las partidas guardadas sin este dato se abren infladas.
    /// </summary>
    public bool BalloonVented { get; set; }

    /// <summary>
    /// Combustible restante, en toneladas. Reenvía a la cantidad del recurso
    /// <see cref="ResourceId.Fuel"/>, así que no existe una segunda copia del dato.
    /// </summary>
    public double Fuel
    {
        get => Amount(ResourceId.Fuel);
        set => SetAmount(ResourceId.Fuel, value);
    }

    /// <summary>Cantidad almacenada de un recurso, en toneladas.</summary>
    public double Amount(ResourceId resource) => _amounts[(int)resource];

    /// <summary>Asigna la cantidad almacenada de un recurso, en toneladas.</summary>
    public void SetAmount(ResourceId resource, double amount) => _amounts[(int)resource] = amount;

    /// <summary>Motor encendido por el piloto.</summary>
    public bool EngineOn { get; set; }

    /// <summary>Vectorizacion habilitada.</summary>
    public bool GimbalOn { get; set; } = true;

    /// <summary>Angulo actual de vectorizacion, en radianes.</summary>
    public double GimbalAngle { get; set; }

    /// <summary>Paracaidas desplegado.</summary>
    public bool ParachuteDeployed { get; set; }

    /// <summary>Indice de etapa al que pertenece.</summary>
    public int StageIndex { get; set; }

    /// <summary>Indica si la pieza sigue unida a la nave.</summary>
    public bool Attached { get; set; } = true;

    /// <summary>
    /// Integridad de la pieza, de 0 a 1. Arranca entera y baja con los golpes;
    /// al llegar a cero la pieza se desprende. No hay logica aca: cada impacto
    /// descuenta lo suyo y decide quien aplica el dano.
    /// </summary>
    public double Integrity { get; set; } = 1.0;

    /// <summary>
    /// Temperatura actual de la pieza, en grados sobre el ambiente.
    /// Sube durante el reingreso y se disipa al salir de la atmósfera.
    /// </summary>
    public double Temperature { get; set; }

    /// <summary>Centro de la pieza en coordenadas locales de la nave, en metros.</summary>
    public Vec2d LocalCenter
    {
        get
        {
            double w = Definition.Width;
            double h = Definition.Height;
            // Con rotacion impar el ancho y el alto se intercambian.
            if (Rotation % 2 == 1)
            {
                (w, h) = (h, w);
            }

            return new Vec2d(GridX + w / 2.0, GridY + h / 2.0);
        }
    }

    public double CurrentMass
    {
        get
        {
            double mass = Definition.DryMass;
            for (int i = 0; i < _amounts.Length; i++)
            {
                mass += _amounts[i] * Resources.UnitMass((ResourceId)i);
            }

            return mass;
        }
    }

    public bool IsEngine => Definition.IsEngine;

    /// <summary>
    /// Empuje efectivo segun el estado del motor y la potencia pedida.
    /// No se consulta el combustible de la pieza: los motores liquidos no
    /// llevan combustible propio, lo toman de los tanques alcanzables de la
    /// nave. Es la nave quien decide si hay combustible disponible. Un booster
    /// solido no pasa por aca: quema su propia carga con
    /// <see cref="BoosterRules"/>.
    /// </summary>
    public double EffectiveThrust(double throttle)
        => Definition.IsEngine && EngineOn ? Definition.Thrust * MathUtil.Clamp01(throttle) : 0.0;

    public PartInstance Clone()
    {
        var clone = new PartInstance(Id, Definition, GridX, GridY, Rotation)
        {
            EngineOn = EngineOn,
            GimbalOn = GimbalOn,
            GimbalAngle = GimbalAngle,
            ParachuteDeployed = ParachuteDeployed,
            StageIndex = StageIndex,
            Attached = Attached,
            Temperature = Temperature,
            Power = Power,
            Integrity = Integrity,
            GasRemaining = GasRemaining,
            BalloonVented = BalloonVented,
            CustomColor = CustomColor,
            Reflection = Reflection,
        };

        // Se copia el mapa completo, no sólo el combustible.
        Array.Copy(_amounts, clone._amounts, _amounts.Length);
        return clone;
    }

    public override string ToString() => $"{Definition.Id}#{Id}@({GridX},{GridY})";
}
