using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>Modo de simulacion de la nave.</summary>
public enum FlightMode
{
    /// <summary>Integracion de fuerzas paso a paso.</summary>
    Physics,

    /// <summary>Propagacion analitica sobre rieles (tiempo acelerado).</summary>
    OnRails,

    /// <summary>Apoyada sobre el terreno.</summary>
    Landed,

    /// <summary>
    /// Amerizada: en contacto con el agua. La nave flota o se hunde segun su
    /// densidad; no esta congelada sobre la superficie.
    /// </summary>
    Splashed,

    /// <summary>Destruida por impacto o sobrecalentamiento.</summary>
    Destroyed,
}

/// <summary>
/// Motivo por el que el vuelo destruyo la nave.
///
/// El modo <see cref="FlightMode.Destroyed"/> dice que la nave se perdio, no
/// por que. La bitacora necesita la causa para no escribir "choque" cuando lo
/// que hubo fue un reingreso que la quemo: son dos sucesos distintos.
/// </summary>
public enum DestructionCause
{
    /// <summary>Golpe contra el terreno o el agua.</summary>
    Impact,

    /// <summary>Sobrecarga termica: se quemo el mando o la ultima pieza unida.</summary>
    Overheat,
}


/// <summary>Resultado de un paso de simulacion.</summary>
public readonly struct StepResult{
    public readonly bool SphereOfInfluenceChanged;
    public readonly bool Landed;
    public readonly bool Crashed;
    public readonly bool Overheated;
    public readonly double ImpactSpeed;

    public StepResult(bool soiChanged, bool landed, bool crashed, double impactSpeed, bool overheated = false, bool splashed = false)
    {
        SphereOfInfluenceChanged = soiChanged;
        Landed = landed;
        Crashed = crashed;
        ImpactSpeed = impactSpeed;
        Overheated = overheated;
        Splashed = splashed;
    }

    /// <summary>Indica que la nave quedo flotando sobre el agua en este paso.</summary>
    public bool Splashed { get; }
}

/// <summary>
/// Simulador de vuelo: une nave, cuerpo celeste, cuerpo rigido y reglas de
/// tiempo. Es la pieza que un juego usa tanto para el modo fisica como para el
/// modo rieles y para detectar aterrizajes y choques.
/// </summary>
public sealed class FlightSimulator
{
    private readonly SolarSystem _system;
    private readonly Vessel _vessel;
    private readonly RigidBody2D _rigidBody;
    private readonly List<Debris> _debris = new();
    private readonly AtmosphericPassTracker _atmosphericPass = new();

    public AtmosphericPassReport? ActiveAtmosphericPass => _atmosphericPass.Active;
    public AtmosphericPassReport? LastAtmosphericPass => _atmosphericPass.Last;

    /// <summary>Paso maximo de integracion en modo fisica, en segundos simulados.</summary>
    public const double MaxPhysicsStep = 0.05;

    /// <summary>
    /// Cantidad maxima de escombros vivos. Es un tope duro, no una meta: al
    /// superarlo se descarta el escombro mas viejo, porque una lluvia de piezas
    /// no puede hacer crecer la lista sin freno.
    /// </summary>
    public const int MaxDebris = 32;

    /// <summary>
    /// Factor de ajuste del dano por impacto: la integridad perdida es
    /// <c>(v / tolerancia)^2 * este factor</c>. Subirlo rompe la nave con menos
    /// golpes; bajarlo la hace aguantar mas. Es la perilla de balance, no una
    /// ley fisica.
    ///
    /// Tiene que quedar por debajo de 1 para que la tolerancia signifique algo:
    /// con este factor, un golpe a la velocidad de tolerancia deja la pieza con
    /// vida, y el desprendimiento recien ocurre cerca de 1.2 veces la tolerancia.
    /// Con un factor mayor, la pieza se romperia por debajo de su propia
    /// tolerancia y el numero del catalogo mentiria.
    /// </summary>
    public const double ImpactDamageFactor = 0.7;

    /// <summary>
    /// Multiplo de la velocidad de choque que destruye la nave entera. Por
    /// debajo de ese umbral el golpe solo arranca las piezas que tocaron el
    /// suelo; por encima, no queda nada que volar.
    /// </summary>
    public const double CatastrophicImpactFactor = 4.0;

    /// <summary>
    /// Multiplicador de fuerza con el que el vuelo separa un carenado.
    ///
    /// La pieza del catalogo no declara uno propio, asi que arranca en el valor
    /// base de la referencia (1,0). Es una perilla de balance: subirla separa los
    /// fragmentos mas rapido. <see cref="FairingSeparationSpeed"/> publica la
    /// velocidad efectiva, de modo que la presentacion no copie el valor.
    /// </summary>
    public double FairingForceMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Velocidad de separacion efectiva de un carenado, en m/s: la que el vuelo
    /// aplica a cada escombro al desprenderlo.
    ///
    /// Es la fuente unica de ese numero. <see cref="SeparateFairing"/> usa este
    /// mismo valor y la presentacion lo lee en vez de recalcular
    /// <see cref="FairingSplit.SeparationSpeed"/> con una copia de la perilla:
    /// si la perilla cambia, el HUD cambia con ella.
    /// </summary>
    public double FairingSeparationSpeed => FairingSplit.SeparationSpeed(FairingForceMultiplier);

    public FlightSimulator(SolarSystem system, Vessel vessel, CelestialBody body, OrbitalState state)
    {
        _system = system;
        _vessel = vessel;
        CurrentBody = body;

        vessel.RecalculateMassProperties();
        _rigidBody = new RigidBody2D(state.Position, state.Velocity, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
            // La actitud la fija quien crea el simulador: el constructor no sabe
            // cual es la direccion "arriba" en el punto de lanzamiento.
            Angle = 0.0,
        };

        Time = state.Time;
        Warp = new TimeWarpController();
        Mode = FlightMode.Physics;
        RailsOrbit = ConicOrbit.TryCreate(state, body.Mass);
    }

    public Vessel Vessel => _vessel;

    public RigidBody2D RigidBody => _rigidBody;

    /// <summary>
    /// Escombros desprendidos que siguen existiendo como cuerpos libres. La
    /// lista es de solo lectura: la nave no puede tocar el mundo desde afuera.
    /// </summary>
    public IReadOnlyList<Debris> Debris => _debris;

    public CelestialBody CurrentBody { get; private set; }

    public SolarSystem World => _system;

    public TimeWarpController Warp { get; }

    /// <summary>Tiempo de mision, en segundos.</summary>
    public double Time { get; private set; }

    /// <summary>Potencia de motor pedida por el piloto, de 0 a 1.</summary>
    public double Throttle { get; set; }

    /// <summary>Eje de giro pedido por el piloto, de -1 a 1.</summary>
    public double TurnAxis { get; set; }

    /// <summary>
    /// Eje de traslado pedido por el piloto, en el marco local de la nave: +Y
    /// es el morro, asi que el eje gira con la nave y el mismo pedido empuja
    /// distinto segun como este apuntada. Cero significa valvulas cerradas.
    ///
    /// Es un eje aparte del giro: pedirlo empuja sin girar la nave. El consumo
    /// es el mismo que el del giro —propelente de la etapa activa y bateria— y
    /// lo resuelve <see cref="Vessel.ApplyReactionTranslation"/>, que decide
    /// ademas si la nave tiene con que empujar. Se aplica solo en vuelo fisico,
    /// igual que el giro: sobre rieles no hay fuerzas.
    ///
    /// La escena escribe aca las flechas verticales; los pilotos automaticos no
    /// lo usan, asi que quien toma el mando tiene que dejarlo en cero.
    /// </summary>
    public Vec2d TranslationAxis { get; set; }

    /// <summary>
    /// Eje de tracción pedido por el piloto, de -1 a 1. El signo elige el
    /// sentido y el valor absoluto la intensidad; cero significa que las ruedas
    /// no empujan y la nave frena por resistencia a la rodadura.
    ///
    /// Es un eje aparte de <see cref="Throttle"/> y de <see cref="TurnAxis"/>:
    /// las ruedas no son motores y no comparten el acelerador. Arranca en cero,
    /// así que una nave con ruedas apoyada se comporta como antes de que
    /// existieran si nadie pide tracción: en una cuesta suave el freno de la
    /// rueda la sostiene, y sólo una ladera cuya componente de gravedad le gane
    /// al freno la baja sin pedido.
    /// </summary>
    public double Drive { get; set; }
    /// <summary>Autoridad de control de reaccion (aletas, RCS), en 1/s^2.</summary>
    public double ReactionAuthority { get; set; } = 2.5;

    public FlightMode Mode { get; private set; }

    /// <summary>Orbita actual sobre rieles. Nula si la nave no tiene orbita valida.</summary>
    public ConicOrbit? RailsOrbit { get; private set; }

    /// <summary>
    /// Velocidad del ultimo impacto registrado, relativa a la superficie del
    /// cuerpo: la rotacion del suelo no cuenta como golpe.
    /// </summary>
    public double LastImpactSpeed { get; private set; }

    /// <summary>Velocidad y tolerancias del último contacto, antes del daño.</summary>
    public FlightContactReport? LastContact { get; private set; }

    // Piloto privado del banco de pruebas: no se equipa desde el catálogo ni se guarda.
    internal GroundImpactBag? ImpactBagForAudit { get; set; }

    private double? _oceanContactTime;
    private double _oceanContactLongitude;
    private OceanImmersionSample? _oceanImmersion;
    private double _oceanImpactPeakVolume;
    private double _oceanImpactPeakVolumeRate;
    private CelestialBody? _oceanContactBody;

    /// <summary>Instante de la entrada real en el océano de esta sesión; cargar no recrea un golpe.</summary>
    public double? OceanContactTime => Mode == FlightMode.Splashed && _oceanContactBody == CurrentBody
        ? _oceanContactTime : null;

    /// <summary>Longitud local del impacto, en radianes y solidaria a la rotación de Tierra.</summary>
    public double? OceanContactLongitude => OceanContactTime.HasValue ? _oceanContactLongitude : null;

    /// <summary>Picos de entrada en los primeros 250 ms, independientes de la frecuencia de dibujo.</summary>
    public double OceanImpactPeakVolume => OceanContactTime.HasValue ? _oceanImpactPeakVolume : 0;
    public double OceanImpactPeakVolumeRate => OceanContactTime.HasValue ? _oceanImpactPeakVolumeRate : 0;

    /// <summary>Muestra del último subpaso de agua, sin alterar las fuerzas ni el guardado.</summary>
    public OceanImmersionSample? OceanImmersion => Mode == FlightMode.Splashed && _oceanContactBody == CurrentBody
        ? _oceanImmersion : null;

    /// <summary>
    /// Motivo de la ultima destruccion, o nulo si la nave nunca se destruyo.
    ///
    /// Lo escribe el paso que la destruyo y lo limpia <see cref="RestoreState"/>
    /// y <see cref="SetOrbit"/>, que devuelven una nave viva. La bitacora lo lee
    /// para distinguir un choque de una perdida por calor: el modo
    /// <see cref="FlightMode.Destroyed"/> no distingue las dos causas.
    /// </summary>
    public DestructionCause? LastDestruction { get; private set; }

    /// <summary>
    /// Motivo por el que la rueda no tracciono en el ultimo paso, o nulo si
    /// empujo, si no habia pedido o si el paso no consulto las ruedas (sobre
    /// rieles o con la nave destruida).
    ///
    /// <see cref="Vessel.ApplyTraction"/> decide y explica el rechazo del paso
    /// de rodadura; el simulador solo publica ese motivo para que la capa de
    /// presentacion pueda avisarlo sin volver a aplicar la fuerza ni repetir la
    /// regla. Un pedido de traccion en vuelo fisico, donde la rueda no se
    /// consulta, tambien se explica: la nave no esta apoyada. La condicion
    /// exige ruedas unidas, asi que una nave sin ruedas nunca se queja de un
    /// pedido que no puede hacer. Se reemplaza en cada paso, de modo que
    /// soltar el mando limpia el motivo y nunca queda uno de un paso anterior.
    /// </summary>
    public string? TractionRejection { get; private set; }

    /// <summary>
    /// Motivo por el que el empuje pedido no se aplico en el ultimo paso, o
    /// nulo si el motor empujo o si no habia pedido.
    ///
    /// Sobre rieles el paso propaga la conica y no consulta el acelerador, asi
    /// que un pedido ahi no se simula: el paso lo corta y publica el motivo, en
    /// vez de dejar el acelerador encendido y sin efecto. La capa de
    /// presentacion lo avisa como cualquier otro rechazo
    /// (<see cref="TractionRejection"/>). Se reemplaza en cada paso, de modo que
    /// soltar el mando o volver a fisica limpia el motivo.
    /// </summary>
    public string? ThrottleRejection { get; private set; }

    /// <summary>
    /// Par que las aletas aplicaron en el ultimo paso ejecutado, en kN·m, con
    /// signo: el signo dice hacia donde alabea, igual que el eje de giro que lo
    /// produjo (positivo es A, negativo es D).
    ///
    /// Describe un solo paso, no una tendencia: cada paso lo reemplaza. Las
    /// ramas que no consultan las aletas lo dejan en cero, igual que
    /// <see cref="TractionRejection"/>: sobre rieles, con la nave apoyada, en el
    /// agua o destruida no hay par de aletas que informar, y un valor viejo
    /// colgado se leeria como un alabeo que no esta ocurriendo.
    ///
    /// Es solo una lectura. La regla completa (densidad, velocidad, eje y mando)
    /// la resuelve <see cref="ControlSurfaceRules"/>, que es la misma que aplica
    /// el paso; quien lo lee no tiene que recalcular nada.
    /// </summary>
    public double ControlTorque { get; private set; }

    /// <summary>Pieza que se destruyo por sobrecalentamiento, si ocurrio.</summary>
    public PartInstance? OverheatedPart { get; private set; }

    /// <summary>Temperatura de la pieza mas caliente, en grados sobre el ambiente.</summary>
    public double PeakTemperature => _vessel.PeakTemperature;

    /// <summary>Masa gastada por los motores, en t/s simulado, durante el último subpaso de vuelo.</summary>
    public double MotorFuelRate => Mode == FlightMode.Physics ? _motorFuelRate : 0.0;

    private double _motorFuelRate;

    /// <summary>Delta-v vectorial de motores realmente integrado desde el último reinicio.</summary>
    public Vec2d IntegratedEngineDeltaV { get; private set; }
    /// <summary>Identifica restauraciones aunque el reloj conserve el mismo valor.</summary>
    public long EngineMeasurementGeneration { get; private set; }

    private void ResetEngineMeasurement()
    {
        IntegratedEngineDeltaV = Vec2d.Zero;
        EngineMeasurementGeneration++;
    }

    /// <summary>
    /// Multiplicador de calor de reingreso. 1 es la dificultad normal; los
    /// ajustes lo suben o lo bajan sin tocar el modelo.
    ///
    /// Lo escribe la capa de juego con
    /// <see cref="Settings.GameSettings.HeatMultiplierFor"/> sobre la dificultad
    /// de la partida, que ya combina el ajuste del jugador con el termico del
    /// preset. El simulador no conoce presets ni preferencias: solo aplica el
    /// numero.
    /// </summary>
    public double HeatMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Multiplicador del area efectiva de los paracaidas. 1 es la dificultad
    /// normal; los ajustes lo suben o lo bajan sin tocar el modelo.
    ///
    /// Lo escribe la capa de juego con
    /// <see cref="Settings.GameSettings.ParachuteMultiplierFor"/>, que combina el
    /// ajuste del jugador con el del preset de dificultad. El vuelo
    /// lo multiplica por el factor de la atmosfera del cuerpo actual: las dos
    /// perillas son ejes distintos y ninguna reemplaza a la otra. El simulador
    /// no conoce presets ni preferencias: solo aplica los numeros.
    ///
    /// Esta es la perilla, no el factor aplicado: lo que el vuelo usa en cada
    /// paso de arrastre es <see cref="EffectiveParachuteMultiplier"/>.
    /// </summary>
    public double ParachuteMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Factor efectivo de los paracaidas: el de la atmosfera del cuerpo actual
    /// por el de la dificultad que escribe la capa de juego.
    ///
    /// Es la fuente unica de ese producto. <see cref="AdvancePhysics"/> lo pasa
    /// al modelo de arrastre, y el HUD y las pruebas lo leen en vez de rearmarlo
    /// con una copia de los dos factores: con tres copias, un cambio de formula
    /// en el vuelo dejaba las tres de acuerdo en el valor viejo y ninguna escena
    /// podia delatarlo.
    /// </summary>
    public double EffectiveParachuteMultiplier
        => (CurrentBody.Atmosphere?.ParachuteMultiplier ?? 1.0) * ParachuteMultiplier;

    /// <summary>
    /// Multiplicador de la tolerancia de choque de las patas de aterrizaje. 1 es
    /// la tolerancia nominal del catálogo; el aterrizaje de precisión de carrera
    /// lo sube (ver <c>PrecisionLandingRules.ToleranceMultiplier</c>) para que la
    /// pata absorba más impacto. Sólo se aplica a las piezas que reconoce
    /// <see cref="LandingRules.IsLandingGear"/>: el resto de la nave conserva su
    /// tolerancia.
    /// </summary>
    public double LandingToleranceMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Indica que la carrera ya acreditó el aterrizaje de este vuelo.
    ///
    /// Vive en el vuelo y no en la economía porque viaja con la partida: una
    /// partida guardada antes de aterrizar vuelve a dejar la nave en el aire con
    /// el saldo que ya pagó ese aterrizaje, y sin esta marca el observador de la
    /// carrera vuelve a cobrarlo (item 712). Un aterrizaje normal la enciende al
    /// pagar, el despegue siguiente la apaga porque arma la misión siguiente, y
    /// una partida escrita antes del campo la lee apagada.
    /// </summary>
    public bool LandingPaid { get; set; }

    /// <summary>Altura sobre la superficie del cuerpo actual, contando el agua.</summary>
    public double Altitude
    {
        get
        {
            // Sobre el mar la superficie es el agua y no el fondo: si se midiera
            // contra el terreno, una nave flotando mostraria altura negativa.
            double angle = MathUtil.PositiveAngle(_rigidBody.Position.AngleRadians);
            return _rigidBody.Position.Magnitude - _system.SurfaceRadiusAt(CurrentBody, angle);
        }
    }

    /// <summary>Altura sobre el nivel del mar (radio del cuerpo).</summary>
    public double AltitudeAboveSeaLevel => _rigidBody.Position.Magnitude - CurrentBody.Radius;

    /// <summary>Velocidad relativa al cuerpo actual.</summary>
    public double Speed => _rigidBody.Velocity.Magnitude;

    /// <summary>Velocidad vertical (positiva al ascender).</summary>
    public double VerticalSpeed => Vec2d.Dot(_rigidBody.Velocity, _rigidBody.Position.Normalized);

    /// <summary>Velocidad horizontal.</summary>
    public double HorizontalSpeed
    {
        get
        {
            Vec2d up = _rigidBody.Position.Normalized;
            Vec2d right = up.Perpendicular;
            return Vec2d.Dot(_rigidBody.Velocity, right);
        }
    }

    /// <summary>Densidad del aire en la posicion actual.</summary>
    public double AirDensity => CurrentBody.AtmosphericDensity(AltitudeAboveSeaLevel);

    /// <summary>Orbita instantanea calculada a partir del estado actual.</summary>
    public ConicOrbit? CurrentOrbit
        => ConicOrbit.TryCreate(new OrbitalState(Time, _rigidBody.Position, _rigidBody.Velocity), CurrentBody.Mass);

    /// <summary>
    /// Indica si la nave esta en una orbita cerrada que no vuelve a entrar en la
    /// atmosfera: la unica situacion en la que <see cref="SandboxOptions.NoGravity"/>
    /// no anula la gravedad, igual que <c>Physics.FixedUpdate</c> de la referencia.
    ///
    /// La regla es la misma que ya usan la telemetria y el paso de desafio
    /// «orbita alcanzada»: una caida radial no define conica, una trayectoria de
    /// escape no es una orbita y una orbita que roza el aire termina en el suelo
    /// en la primera vuelta.
    /// </summary>
    public bool InOrbit
    {
        get
        {
            ConicOrbit? orbit = CurrentOrbit;

            if (orbit is null || !orbit.IsClosed)
            {
                return false;
            }

            double floor = CurrentBody.Radius + (CurrentBody.Atmosphere?.Height ?? 0.0);

            return orbit.Periapsis > floor;
        }
    }

    /// <summary>
    /// Casillas de sandbox de la partida. Las guarda la nave y el simulador las
    /// reenvia, de modo que el vuelo y su nave no puedan quedar con valores
    /// distintos: el corte de combustible vive en la nave y los demas en el
    /// paso.
    /// </summary>
    public SandboxOptions Sandbox
    {
        get => _vessel.Sandbox;
        set => _vessel.Sandbox = value;
    }

    /// <summary>
    /// Gravedad del cuerpo en el punto indicado, con la casilla
    /// <see cref="SandboxOptions.NoGravity"/> ya aplicada.
    ///
    /// Es el unico lector de gravedad del paso: la nave en vuelo fisico, la que
    /// flota o se hunde y los escombros entran por aca, asi que la condicion no
    /// se repite en cada llamador y no puede quedar uno sin cubrir.
    /// </summary>
    private Vec2d GravityAt(Vec2d position)
    {
        // Sandbox: con la gravedad apagada el vector vale cero salvo en orbita,
        // que es la excepcion de la referencia. La condicion vive aca y no en cada
        // llamador porque este es el unico lector de gravedad del paso: la nave
        // en vuelo, la que flota en el agua y los escombros entran por aca.
        if (Sandbox.NoGravity && !InOrbit)
        {
            return Vec2d.Zero;
        }

        return CurrentBody.GravityAt(position);
    }

    /// <summary>
    /// Gravedad que pesa sobre el contacto con el suelo, en el punto indicado.
    ///
    /// Es la única puerta de ese número: la usan el paso de rodadura, para la
    /// carga de cada rueda y la cuesta, y el HUD, que publica la tracción y la
    /// velocidad límite del paracaídas. Antes el HUD tenía sus propias lecturas
    /// (<c>Hud.Telemetry.cs:347</c> y <c>Hud.Marks.cs:254</c>) y las tres podían
    /// separarse en silencio: corregir una dejaba a la otra publicando un número
    /// que el simulador ya no aplicaba (revisión C13, hallazgo A2).
    ///
    /// No aplica <see cref="SandboxOptions.NoGravity"/>: con la casilla encendida
    /// la rodadura sigue pesando y el HUD publica lo mismo que se aplica. Ese
    /// comportamiento es el de la fila R18 (tarea T-C13-02) y se decide acá una
    /// sola vez; el día que el contacto deje de pesar, cambia esta línea y el HUD
    /// la sigue sin tocar nada más.
    /// </summary>
    public double ContactGravityMagnitudeAt(Vec2d position)
        => CurrentBody.GravityAt(position).Magnitude;

    /// <summary>
    /// Avanza la simulacion el tiempo real indicado, aplicando la aceleracion
    /// temporal activa.
    /// </summary>
    public StepResult Advance(double realDeltaSeconds)
    {
        if (Mode is FlightMode.Destroyed)
        {
            // La nave destruida no vuelve a consultar las aletas: el par del
            // ultimo vuelo no puede quedar como lectura del paso.
            ControlTorque = 0.0;
            return new StepResult(false, false, false, 0);
        }

        if (!double.IsFinite(realDeltaSeconds) || realDeltaSeconds <= 0)
        {
            return new StepResult(false, false, false, 0);
        }

        // Una salida EVA exige tiempo real, incluso en una nave sin flota.
        if (CrewRoster.Find(_vessel)?.Outside is not null) StopFleetRails();

        // Bajo oleaje no se abandona un amerizaje por pedir rieles:
        // sería volver a medir impacto al cruzar el nivel medio.
        if (Mode == FlightMode.Splashed && OceanSurface.HasWaves(CurrentBody) && !Warp.IsPhysicsMode)
        {
            Warp.Reset();
            RailsOrbit = null;
            return AdvancePhysics(realDeltaSeconds);
        }

        double simulated = realDeltaSeconds * Warp.Speed;

        // Guarda de seguridad: en rieles no se calculan fuerzas, asi que
        // acelerar dentro de la atmosfera permitiria atravesar un reingreso
        // entero sin arrastre. Se vuelve a fisica y a tiempo real.
        if (!Warp.IsPhysicsMode && CurrentBody.IsInsideAtmosphere(_rigidBody.Position))
        {
            Warp.Reset();
            RailsOrbit = null;
            Mode = FlightMode.Physics;
            return AdvancePhysics(realDeltaSeconds);
        }

        // Regla de altura: bajo el radio de timewarp del cuerpo no se acelera
        // sobre rieles. Sin esta guarda, un cuerpo sin atmosfera permite que el
        // warp llegue hasta el terreno; el controlador ya declara el corte por
        // altura, y aca se lo consulta por el sentido actual del vuelo.
        if (!Warp.IsPhysicsMode
            && !Warp.CanWarpAtAltitude(CurrentBody, AltitudeAboveSeaLevel, VerticalSpeed >= 0.0))
        {
            Warp.Reset();
            RailsOrbit = null;
            Mode = FlightMode.Physics;
            return AdvancePhysics(realDeltaSeconds);
        }

        if (Warp.IsPhysicsMode)
        {
            if (Mode == FlightMode.OnRails)
            {
                // Volver a fisica: la orbita de rieles queda obsoleta.
                Mode = FlightMode.Physics;
                RailsOrbit = null;
            }

            return AdvancePhysics(simulated);
        }

        // Al entrar en rieles se congela la orbita del estado actual, no una
        // vieja: si se quemo despues de la ultima propagacion, la anterior ya
        // no describe el vuelo.
        if (Mode != FlightMode.OnRails || RailsOrbit is null)
        {
            RailsOrbit = CurrentOrbit;
            Mode = FlightMode.OnRails;

            if (RailsOrbit is null)
            {
                Warp.Reset();
                Mode = FlightMode.Physics;
                return new StepResult(false, false, false, 0);
            }
        }

        return AdvanceOnRails(simulated);
    }

    /// <summary>
    /// Integra fisica durante el tiempo simulado indicado, partiendo el paso en
    /// subpasos para que la precision no dependa de la velocidad de tiempo.
    /// </summary>
    public StepResult AdvancePhysics(double simulatedSeconds)
    {
        bool soiChanged = false;
        bool landed = false;
        bool crashed = false;
        bool overheated = false;
        bool splashed = false;
        double impact = 0;

        if (!double.IsFinite(simulatedSeconds)) return new StepResult(false, false, false, 0);
        CrewMember? outside = CrewRoster.Find(_vessel)?.Outside;
        double remaining = simulatedSeconds;
        while (remaining > 1e-9)
        {
            double dt = System.Math.Min(remaining, MaxPhysicsStep);
            remaining -= dt;

            // El traje integra el mismo subpaso y marco que la nave, también
            // cuando la nave no recibe el mando del jugador.
            if (outside is { State: CrewState.OnEva } && Mode is not (FlightMode.Destroyed or FlightMode.OnRails))
                EvaRules.Advance(outside, this, dt);

            // El par de aletas es de un solo paso. Se borra al empezar y
            // StepOnce lo vuelve a fijar si consulto las aletas; las ramas que
            // no las consultan (agua, rodadura, nave fuera de fisica) dejan el
            // cero del paso.
            ControlTorque = 0.0;
            _motorFuelRate = 0.0;

            // Cada paso reemplaza el motivo de la traccion. El paso de rodadura
            // lo sobrescribe con la decision de Vessel.ApplyTraction; un pedido
            // en vuelo fisico, donde la rueda no se consulta, se explica en el
            // acto en lugar de quedar en silencio. Al soltar el mando el paso
            // siguiente lo limpia.
            TractionRejection = TractionNotSupportedReason();

            // El paso de fisica si consulta el motor, asi que el motivo de un
            // empuje cortado en el ultimo salto de rieles quedo viejo: se limpia
            // al empezar cada paso, igual que la traccion. Al volver a fisica el
            // acelerador se aplica desde el primer subpaso.
            ThrottleRejection = null;

            // Los escombros son objetos del mundo y no de la nave: avanzan un
            // paso con la misma gravedad y el mismo dt, y siguen cayendo aunque
            // la nave ya este apoyada o destruida. Un escombro recien
            // desprendido arranca en el instante del impacto, asi que su primer
            // paso es el siguiente.
            IntegrateDebris(dt);

            // Sin nave en fisica solo queda integrar escombros, salvo que este
            // en el agua: ahi la nave sigue viva y el mar le aplica empuje.
            if (Mode == FlightMode.Splashed)
            {
                splashed |= StepSplashed(dt).Splashed;
                continue;
            }

            // Apoyada sobre el terreno: sólo la rodadura puede moverla. Una
            // nave sin ruedas sigue congelada como siempre.
            if (Mode == FlightMode.Landed)
            {
                splashed |= StepRolling(dt).Splashed;
                continue;
            }

            if (Mode != FlightMode.Physics)
            {
                continue;
            }

            CelestialBody beforeBody = CurrentBody;
            _atmosphericPass.Begin(this, true);
            var result = StepOnce(dt);
            _atmosphericPass.EndStep(this, beforeBody);
            soiChanged |= result.SphereOfInfluenceChanged;
            landed |= result.Landed;
            splashed |= result.Splashed;

            if (result.Crashed)
            {
                crashed = true;
                impact = result.ImpactSpeed;
            }

            // El camino termico conserva su corte de siempre: el paso en el que
            // una pieza se quema cierra la tanda.
            if (result.Overheated)
            {
                overheated = true;
                break;
            }
        }

        // La nave que se destruyo en este tramo tampoco alabea: el paso que la
        // rompio no puede dejar su par como lectura de vuelo.
        if (Mode is FlightMode.Destroyed)
        {
            ControlTorque = 0.0;
        }

        return new StepResult(soiChanged, landed, crashed, impact, overheated, splashed);
    }

    /// <summary>Un unico paso de integracion.</summary>
    private StepResult StepOnce(double dt)
    {
        Vec2d gravity = GravityAt(_rigidBody.Position);

        // La densidad se calcula una vez: la necesitan la aleta, el arrastre y
        // el globo. Es la misma altura sobre el mar que usa el arrastre.
        double density = CurrentBody.AtmosphericDensity(AltitudeAboveSeaLevel);

        // Fuerzas del piloto.
        Vec2d previousForce = _rigidBody.AccumulatedForce;
        _vessel.ApplyThrust(_rigidBody, Throttle, TurnAxis);
        Vec2d engineForce = _rigidBody.AccumulatedForce - previousForce;
        _vessel.UpdatePower(dt);

        // La rampa del anillo de gravedad avanza con el tiempo simulado, no con
        // el toque que la enciende: el mismo dt que mueve la nave mueve el giro,
        // y con el tiempo acelerado avanza la misma fraccion de rampa.
        ArtificialGravity.Advance(this, dt);

        _vessel.ApplyReactionControl(_rigidBody, TurnAxis, ReactionAuthority, dt);

        // Par de la propia pieza de mando: la capsula, la sonda o un motor
        // liquido giran la nave sin RCS, sin aire y con el motor apagado. Se
        // suma al RCS y a la aleta; no reemplaza ninguna de las dos fuentes.
        double partTorque = ControlTorqueRules.Torque(_vessel, _rigidBody.Inertia, TurnAxis);
        if (partTorque != 0)
        {
            _rigidBody.AddTorque(partTorque);
        }

        // Traslado del RCS: empuja en el eje local que pide el piloto sin girar
        // la nave. Va con el empuje nominal de las toberas —la cifra que publica
        // la pieza y repite el HUD— porque ReactionAuthority es una aceleracion
        // angular (1/s^2): usarla aca haria empujar varias veces lo declarado.
        _vessel.ApplyReactionTranslation(_rigidBody, TranslationAxis, 1.0, dt);

        // Superficies de control: la aleta responde al mismo eje de giro que el
        // RCS, pero sólo con aire. En el vacío la densidad es cero y el par
        // también, así que la nave no gira por llevar la pieza.
        double controlTorque = ControlSurfaceRules.Torque(
            _vessel,
            density,
            _rigidBody.Velocity.Magnitude,
            TurnAxis);

        // Se publica antes de aplicarlo: es la lectura del paso, no un calculo
        // para quien la lea despues.
        ControlTorque = controlTorque;

        if (controlTorque != 0 && MathUtil.IsFinite(controlTorque))
        {
            _rigidBody.AddTorque(controlTorque);
        }

        // Se observa el arrastre sólo después del paso integrado; una rotura
        // térmica puede interrumpir este subpaso antes de mover el cuerpo.
        DragResult sampledDrag = DragResult.None;
        Vec2d sampledAir = Vec2d.Zero;
        bool dragApplied = false;
        // Atmosfera: arrastre y calentamiento.
        if (density > 0 && _rigidBody.Velocity.Magnitude > 0.1)
        {
            Vec2d airVelocity = CoRotation.AirRelativeVelocity(
                CurrentBody, _rigidBody.Position, _rigidBody.Velocity);

            // El eje del aire se lleva al marco local: la cara que golpea el aire
            // es la que apunta en el sentido del avance. Se calcula antes del
            // arrastre porque el area frontal depende de desde donde llega el
            // flujo (item 401), no solo del tamano de la nave.
            Vec2d flowAxisLocal = airVelocity.SqrMagnitude > 1e-12
                ? airVelocity.Normalized.Rotate(-_rigidBody.Angle)
                : Vec2d.Up;

            var drag = DragModel.Compute(
                airVelocity,
                density,
                _vessel.FrontalArea(flowAxisLocal),
                ParachuteRules.EffectiveDeployedArea(this),
                EffectiveParachuteMultiplier);

            // Sandbox: sin arrastre atmosferico la fuerza no se aplica, pero el
            // bloque sigue su camino porque el calentamiento de abajo es
            // independiente, igual que en la referencia. Es el unico corte del
            // efecto: el calor, la aleta y los paracaidas conservan su fisica.
            sampledDrag = drag;
            sampledAir = airVelocity;
            dragApplied = !Sandbox.NoAtmosphericDrag && drag.Force.Magnitude > 0 && MathUtil.IsFinite(drag.Force);
            if (dragApplied)
            {
                // El arrastre se aplica en el centro de masa: modelar el centro de
                // presion desplazado agrega inestabilidad realista pero hace que el
                // cohete sea casi imposible de volar sin control fino.
                _rigidBody.AddForce(drag.Force);
            }

            // El eje del aire se lleva al marco local: la cara que golpea el aire
            // es la que apunta en el sentido del avance.
            // La longitud de contorno expuesta es la que mueve la tasa de
            // absorción (ThermalModel.cs, fila 11); el equilibrio no depende de
            // la superficie, igual que en la referencia.
            double exposedLength = ThermalModel.ExposedLength(_vessel, flowAxisLocal);

            double equilibrium = ThermalModel.Equilibrium(
                airVelocity,
                _rigidBody.Position,
                density,
                CurrentBody.Atmosphere?.MinHeatingVelocityMultiplier ?? 1.0) * HeatMultiplier;

            // Se llama siempre, aunque el equilibrio sea cero: es lo que permite
            // que las piezas se enfrien mientras siguen dentro de la atmosfera.
            _vessel.ApplyHeating(equilibrium, flowAxisLocal, exposedLength, dt);
            _atmosphericPass.ObserveThermal(PeakTemperature);
        }

        // Fuera de la atmosfera la disipacion es la misma de la referencia: 10 + 1 %
        // por segundo, en todos los cuadros, con aire o sin el (fila 13 del
        // informe). Solo se aplica cuando la densidad es cero, para no contar
        // dos veces el termino que ya suma Approach dentro del aire.
        if (density <= 0)
        {
            foreach (var part in _vessel.Parts)
            {
                if (part.Attached)
                {
                    part.Temperature = ThermalModel.CoolInVacuum(part.Temperature, dt);
                }
            }
        }

        // Globos: sustentacion atmosferica. El globo empuja hacia arriba con el
        // peso del aire que desaloja (Arquimedes) y la gravedad del paso sigue
        // tirando de su masa, asi que el neto es empuje menos peso sin contar
        // dos veces. Sin densidad la regla devuelve cero y el globo no hace
        // nada: es lo observable de la referencia, que no infla en el vacio.
        Vec2d balloonLift = BalloonRules.Force(
            _vessel,
            _rigidBody.Position.Normalized,
            density,
            gravity.Magnitude);

        if (balloonLift.Magnitude > 0 && MathUtil.IsFinite(balloonLift))
        {
            _rigidBody.AddForce(balloonLift);
        }

        // El gas se gasta mientras el globo sustenta, un segundo de reserva por
        // segundo de vuelo. Va antes de integrar para que el paso consuma el
        // gas con el que efectivamente empujo.
        BalloonRules.Consume(_vessel, density, gravity.Magnitude, dt);

        // Sobrecarga termica: la pieza que se pasa de tolerancia se desprende
        // junto con lo que quede desconectado. La nave solo se pierde si el
        // mando se quema o si no queda nada unido.
        //
        // Sandbox: con «sin dano por calor» la consulta no se hace y ninguna
        // pieza se desprende por temperatura. El calentamiento y la disipacion
        // de arriba siguen igual: la referencia no enfria la pieza, solo evita la
        // rotura. Es el unico corte del efecto.
        var overheated = Sandbox.NoHeatDamage ? null : _vessel.OverheatedPart();
        if (overheated is not null)
        {
            _atmosphericPass.ObserveDrag(sampledDrag, sampledAir, _rigidBody.Mass, 0, false);
            OverheatedPart = overheated;
            _vessel.BurnOff(overheated);
            SyncRigidBodyMass();

            bool alive = _vessel.Parts.Any(p => p.Attached && p.Definition.Category == PartCategory.Command);

            if (!alive)
            {
                Mode = FlightMode.Destroyed;
                LastDestruction = DestructionCause.Overheat;
                return new StepResult(false, false, false, 0, overheated: true);
            }

            return new StepResult(false, false, false, 0);
        }

        _rigidBody.Step(dt, gravity);
        if (_rigidBody.Mass > 0 && MathUtil.IsFinite(engineForce))
        {
            Vec2d next = IntegratedEngineDeltaV + engineForce * (dt / _rigidBody.Mass);
            if (MathUtil.IsFinite(next)) IntegratedEngineDeltaV = next;
        }
        _atmosphericPass.ObserveDrag(sampledDrag, sampledAir, _rigidBody.Mass, dt, dragApplied);
        Time += dt;

        // Consumo de combustible despues de integrar: el empuje de este paso ya
        // se aplico con la masa anterior, que es el orden fisicamente correcto.
        // El truco devuelve el caudal solicitado para que el motor no se apague.
        // Si está activo, medimos sólo lo que realmente salió de la reserva
        // (la carga sólida sí se sigue quemando).
        double beforeInfinite = _vessel.Sandbox.InfiniteFuel ? _vessel.FuelMass : 0;
        double burned = _vessel.ConsumeFuel(Throttle, dt);
        if (_vessel.Sandbox.InfiniteFuel)
            burned = System.Math.Max(0, beforeInfinite - _vessel.FuelMass);
        _motorFuelRate = burned / dt;
        SyncRigidBodyMass();

        // Transicion de esfera de influencia, por salida o por entrada.
        if (ResolveBodyChange())
        {
            return new StepResult(true, false, false, 0);
        }

        // Contacto con el terreno o con el agua.
        double angle = MathUtil.PositiveAngle(_rigidBody.Position.AngleRadians);
        double surfaceRadius = _system.SurfaceRadiusAt(CurrentBody, angle);
        bool isWater = _system.IsWaterAt(CurrentBody, angle);
        double radius = _rigidBody.Position.Magnitude;

        if (radius <= surfaceRadius)
        {
            // El golpe se mide contra la superficie, no contra el marco del
            // cuerpo: el suelo de un cuerpo que gira llega con la velocidad de
            // su rotacion y esa velocidad no es un impacto. Una sola regla, la
            // misma co-rotacion con la que el modelo ya mueve el aire, decide
            // el umbral y el daño de cada pieza (item 562). Medido con la
            // velocidad del cuerpo rigido, un descenso de 10 m/s sobre la
            // Tierra se juzgaba a 47 m/s y destruia la nave.
            Vec2d relativeVelocity = SurfaceRelativeVelocity(_rigidBody.WorldCenterOfMass);
            double impactSpeed = relativeVelocity.Magnitude;
            LastImpactSpeed = impactSpeed;
            double tolerance = isWater ? CrashSpeed * CurrentBody.WaterImpactMultiplier : CrashSpeed;
            var contact = new FlightContactReport(CurrentBody.CodeName, Time, isWater,
                impactSpeed, tolerance, tolerance * CatastrophicImpactFactor,
                Sandbox.UnbreakableParts, FlightMode.Physics);

            // Sandbox: con las piezas irrompibles el contacto no rompe nada. Un
            // solo corte cubre las tres formas de perderse la nave -integridad,
            // golpe catastrofico y mando arrancado-, que son la misma regla del
            // original: «No Collision Damage». La velocidad de contacto se
            // publica igual, porque el toque ocurrio.
            if (!Sandbox.UnbreakableParts)
            {
                // El agua tolera mas que el terreno firme: hundirse no es romperse.

                // El umbral se mide antes del dano: es la velocidad con la que la
                // nave llego, no la que le queda despues de perder piezas.
                bool catastrophic = impactSpeed > tolerance * CatastrophicImpactFactor;

                // Un golpe brutal destruye la nave entera; un golpe moderado arranca
                // lo que estaba en el camino y deja volar el resto.
                Vec2d cushionNormal = Vec2d.Zero;
                if (!isWater && ImpactBagForAudit is { } bag)
                {
                    Vec2d normal = _rigidBody.Position.Normalized;
                    Vec2d nose = Vec2d.FromAngle(_rigidBody.Angle + Math.PI / 2);
                    if (bag.TryConsume(false, normal, nose, relativeVelocity)) cushionNormal = normal;
                }
                ApplyImpactDamage(isWater, cushionNormal);

                if (catastrophic)
                {
                    Mode = FlightMode.Destroyed;
                    LastDestruction = DestructionCause.Impact;
                    LastContact = contact with { Outcome = Mode };
                    return new StepResult(false, false, true, impactSpeed);
                }

                // Sin modulo de mando unido ya no hay nave que pilotar.
                if (!_vessel.Parts.Any(p => p.Attached && p.Definition.Category == PartCategory.Command))
                {
                    Mode = FlightMode.Destroyed;
                    LastDestruction = DestructionCause.Impact;
                    LastContact = contact with { Outcome = Mode };
                    return new StepResult(false, false, true, impactSpeed);
                }
            }

            if (isWater)
            {
                // Amerizaje: la nave entra al agua con la velocidad que trae.
                // El mar no la congela; a partir de aca el empuje de
                // Arquimedes y el peso deciden si flota o se hunde.
                Mode = FlightMode.Splashed;
                LastContact = contact with { Outcome = Mode };
                _oceanContactBody = CurrentBody;
                _oceanContactTime = OceanSurface.HasWaves(CurrentBody) ? Time : null;
                _oceanContactLongitude = MathUtil.NormalizeAngle(angle - CurrentBody.RotationAt(Time));
                _oceanImmersion = null;
                _oceanImpactPeakVolume = _oceanImpactPeakVolumeRate = 0;
                Warp.Reset();
                return new StepResult(false, false, false, impactSpeed, splashed: true);
            }

            // Aterrizaje: se apoya en la superficie y se anula la velocidad.
            _rigidBody.Position = _rigidBody.Position.Normalized * surfaceRadius;
            _rigidBody.Velocity = Vec2d.Zero;
            _rigidBody.AngularVelocity = 0;
            Mode = FlightMode.Landed;
            LastContact = contact with { Outcome = Mode };
            Warp.Reset();
            return new StepResult(false, true, false, impactSpeed);
        }

        return new StepResult(false, false, false, 0);
    }

    /// <summary>
    /// Un paso de simulacion con la nave en el agua.
    ///
    /// Amerizar no congela la nave: la gravedad sigue tirando y el agua empuja
    /// hacia arriba con el empuje de Arquimedes, proporcional al volumen
    /// sumergido. La nave se hunde mientras su peso supera al empuje y vuelve a
    /// subir cuando el empuje lo supera; el arrastre del agua le saca energia
    /// para que no rebote como una pelota.
    ///
    /// Una nave mas densa que el agua no encuentra ese equilibrio y baja hasta
    /// el fondo marino. Una menos densa sube hasta la superficie y se apoya en
    /// el nivel del mar: el agua es un tope, no un trampolin. El modo sigue
    /// siendo <see cref="FlightMode.Splashed"/> mientras haya agua debajo y
    /// vuelve a <see cref="FlightMode.Physics"/> si la nave sale de ella.
    /// </summary>
    private StepResult StepSplashed(double dt)
    {
        double angle = MathUtil.PositiveAngle(_rigidBody.Position.AngleRadians);
        double surfaceRadius = _system.SurfaceRadiusAt(CurrentBody, angle);

        // Si el angulo dejo de ser mar (la nave derivo hacia la costa) el
        // contacto lo resuelve el camino de siempre.
        if (!_system.IsWaterAt(CurrentBody, angle))
        {
            Mode = FlightMode.Physics;
            return new StepResult(false, false, false, 0);
        }

        if (OceanSurface.HasWaves(CurrentBody))
            return StepWaveWater(dt, surfaceRadius);

        Vec2d up = _rigidBody.Position.Normalized;
        bool floats = Buoyancy.CanFloat(_vessel, Buoyancy.SeaWaterDensity);

        // Una nave que flota descansa en el nivel del mar. La superficie es un
        // apoyo, asi que no se la puede atravesar hacia arriba.
        if (floats && _rigidBody.Position.Magnitude >= surfaceRadius)
        {
            RestOnWater(up, surfaceRadius);
            Time += dt;
            return new StepResult(false, false, false, 0, splashed: true);
        }

        Vec2d gravity = GravityAt(_rigidBody.Position);

        Vec2d buoyancy = Buoyancy.Force(
            _vessel,
            _rigidBody.Position,
            up,
            surfaceRadius,
            Buoyancy.SeaWaterDensity,
            gravity.Magnitude,
            _rigidBody.Angle);

        if (buoyancy.Magnitude > 0 && MathUtil.IsFinite(buoyancy))
        {
            _rigidBody.AddForce(buoyancy);
        }

        _rigidBody.Step(dt, gravity);
        Time += dt;

        // El agua frena: es lo que convierte la entrada al mar en un
        // asentamiento en vez de un rebote sin fin.
        double damping = System.Math.Max(0.0, 1.0 - Buoyancy.DragDamping * dt);
        _rigidBody.Velocity *= damping;
        _rigidBody.AngularVelocity *= damping;

        if (_rigidBody.Position.Magnitude >= surfaceRadius)
        {
            if (floats)
            {
                // Volvio a la superficie: el agua lo sostiene ahi.
                RestOnWater(_rigidBody.Position.Normalized, surfaceRadius);
            }
            else
            {
                // Un cuerpo mas denso que el agua no puede quedar por encima
                // del mar: si algo lo empujo fuera, vuelve a la fisica.
                Mode = FlightMode.Physics;
            }

            return new StepResult(false, false, false, 0, splashed: true);
        }

        // Fondo del mar: la nave apoya en el terreno sumergido y deja de bajar.
        double floorRadius = CurrentBody.Radius + _system.TerrainHeightAt(CurrentBody, angle);
        if (_rigidBody.Position.Magnitude <= floorRadius)
        {
            _rigidBody.Position = _rigidBody.Position.Normalized * floorRadius;
            CancelRadialVelocity(_rigidBody.Position.Normalized);
            _rigidBody.AngularVelocity = 0;
        }

        return new StepResult(false, false, false, 0, splashed: true);
    }

    private StepResult StepWaveWater(double dt, double seaRadius)
    {
        if (_oceanContactBody != CurrentBody)
        {
            _oceanContactBody = CurrentBody;
            _oceanContactTime = null;
            _oceanImmersion = null;
        }
        Vec2d gravity = GravityAt(_rigidBody.Position);
        var water = OceanHydrodynamics.Apply(_system, CurrentBody, _vessel, _rigidBody,
            seaRadius, gravity.Magnitude, Time);
        double rate = _oceanImmersion is { } last && Time > last.Time
            ? (water.SubmergedVolume - last.SubmergedVolume) / (Time - last.Time)
            : _oceanContactTime == Time ? water.SubmergedVolume / dt : 0;
        _oceanImmersion = new(Time, water.SubmergedVolume, rate);
        if (_oceanContactTime is double contact && Time >= contact && Time - contact <= .25)
        {
            if (double.IsFinite(water.SubmergedVolume))
                _oceanImpactPeakVolume = Math.Max(_oceanImpactPeakVolume, water.SubmergedVolume);
            if (double.IsFinite(rate))
                _oceanImpactPeakVolumeRate = Math.Max(_oceanImpactPeakVolumeRate, rate);
        }

        var bags = RecoveryFloatBags.Apply(this, seaRadius, gravity.Magnitude);
        _rigidBody.Step(dt, gravity);
        Time += dt;
        double radius = _rigidBody.Position.Magnitude;
        double angle = _rigidBody.Position.AngleRadians;
        double floorRadius = CurrentBody.Radius + _system.TerrainHeightAt(CurrentBody, angle);
        // El límite del fondo ya existía. No fijar artificialmente el casco
        // a la cota del mar ni borrar su rotación sobre las olas.
        if (radius <= floorRadius)
        {
            Vec2d up = _rigidBody.Position.Normalized;
            _rigidBody.Position = up * floorRadius;
            CancelRadialVelocity(up);
            _rigidBody.AngularVelocity = 0;
        }
        else if (water.SubmergedVolume == 0 && bags.Volume == 0
            && radius > seaRadius + OceanSurface.MaxHeight + Math.Max(water.HullReach, bags.Reach) + .15)
        {
            // Una cresta y su valle no son dos impactos: sólo sale de modo
            // agua cuando el casco completo queda por encima del oleaje.
            Mode = FlightMode.Physics;
            _oceanContactTime = null;
            _oceanImmersion = null;
        }
        // El resultado de entrada se emitió en StepOnce, no en cada ola.
        return new StepResult(false, false, false, 0);
    }

    /// <summary>Apoya la nave sobre el nivel del agua y le quita el movimiento vertical.</summary>
    private void RestOnWater(Vec2d up, double surfaceRadius)
    {
        _rigidBody.Position = up * surfaceRadius;
        CancelRadialVelocity(up);
        _rigidBody.AngularVelocity = 0;
    }

    /// <summary>Anula la componente de la velocidad en la direccion radial.</summary>
    private void CancelRadialVelocity(Vec2d up)
    {
        _rigidBody.Velocity -= up * Vec2d.Dot(_rigidBody.Velocity, up);
    }

    /// <summary>
    /// Indica si la nave apoyada puede rodar en vez de quedar congelada: tiene
    /// al menos una rueda unida. Sin ruedas el apoyo es el de siempre.
    /// </summary>
    private bool CanRoll
        => _vessel.Parts.Any(p => p.Attached && TractionRules.IsWheel(p.Definition));

    /// <summary>
    /// Motivo que se publica cuando el piloto pide traccion en un paso que no
    /// consulta la rueda: en vuelo fisico la nave no esta apoyada en el suelo y
    /// el pedido no puede quedar en silencio.
    ///
    /// La condicion exige ruedas unidas, igual que <see cref="CanRoll"/>: en un
    /// cohete comun las flechas piden giro, no traccion, y avisar de algo que el
    /// jugador nunca intento seria ruido. Sobre rieles y con la nave destruida
    /// el motivo sigue limpio: ahi no hay vuelo que corregir y la rueda tampoco
    /// podria usarse.
    /// </summary>
    private string? TractionNotSupportedReason()
    {
        if (!(System.Math.Abs(Drive) > 0) || !CanRoll)
        {
            return null;
        }

        return Mode is FlightMode.Physics or FlightMode.Splashed
            ? "la nave tiene que estar apoyada para rodar"
            : null;
    }

    /// <summary>
    /// Un paso de rodadura con la nave apoyada en el terreno.
    ///
    /// Es la excepción a la regla de siempre: una nave en
    /// <see cref="FlightMode.Landed"/> está congelada, con la velocidad en cero.
    /// Una nave con ruedas no puede quedarse así, porque la pieza quedaría de
    /// adorno, de modo que en ese caso el apoyo pasa a ser una restricción al
    /// suelo: la rueda empuja, el cuerpo se mueve sobre la superficie y se lo
    /// vuelve a apoyar en el relieve. No hay un modo de vuelo nuevo: el modo
    /// sigue siendo <see cref="FlightMode.Landed"/> y la nave nunca deja de
    /// tocar el suelo.
    ///
    /// Sólo se mueve lo que la rueda justifica:
    ///
    /// - Sin ruedas no se ejecuta nada. <see cref="CanRoll"/> es falso y el
    ///   apoyo conserva el comportamiento anterior, incluido el tiempo
    ///   detenido.
    /// - Sin mando o sin batería, <see cref="Vessel.ApplyTraction"/> rechaza el
    ///   pedido y la rueda no empuja.
    /// - La gravedad no se integra como en vuelo, porque el suelo sostiene el
    ///   peso, pero sí entra por donde se puede notar: su componente tangencial.
    ///   En una cuesta la vertical no es perpendicular al terreno y la parte que
    ///   la superficie no absorbe tira pendiente abajo
    ///   (<see cref="TractionRules.SlopeAcceleration"/>). Subir cuesta arriba
    ///   cuesta más que el llano y bajarla rinde más.
    /// - Sin pedido de tracción el freno de la rueda es el tope: sostiene
    ///   cualquier pendiente cuya componente de gravedad no le gane
    ///   (<see cref="TractionRules.RollingBrake"/>). En una ladera más empinada la
    ///   nave se desliza cuesta abajo aunque nadie pida nada; las lomas del
    ///   sistema por defecto no llegan a tanto, así que un vehículo aparcado no
    ///   se va solo.
    /// - La rueda no gira el vehículo.
    ///
    /// El resultado no marca <see cref="StepResult.Landed"/>: el aterrizaje es
    /// el paso en el que se llega al suelo, no cada paso de rodadura.
    /// </summary>
    private StepResult StepRolling(double dt)
    {
        if (!CanRoll)
        {
            // Sin ruedas la nave queda apoyada y quieta. Si venía rodando y
            // perdió las ruedas, no se deja una velocidad fantasma en un cuerpo
            // que ya no se integra: la nave apoyada nunca tiene velocidad.
            if (_rigidBody.Velocity.SqrMagnitude > 0)
            {
                _rigidBody.Velocity = Vec2d.Zero;
                _rigidBody.AngularVelocity = 0;
            }

            return new StepResult(false, false, false, 0);
        }

        // El suelo sostiene el peso: la única fuerza del paso es la de la rueda.
        // La generación se cobra antes del gasto, igual que en el paso de vuelo:
        // una nave que rueda con la cápsula o el núcleo de sonda no se queda sin
        // batería a mitad de camino. La gravedad local se calcula una vez: entra
        // en la carga que lleva cada rueda y en la cuesta del paso.
        double gravityMagnitude = ContactGravityMagnitudeAt(_rigidBody.Position);
        _vessel.UpdatePower(dt);
        TractionResult traction = _vessel.ApplyTraction(
            _rigidBody, Drive, onGround: true, dt, gravityMagnitude);
        TractionRejection = traction.Rejection;
        _rigidBody.Step(dt, Vec2d.Zero);
        Time += dt;

        // La nave sigue el relieve: se la apoya en la superficie de su nuevo
        // angulo. Apoyarla es lo que permite rodar sin despegar.
        double angle = MathUtil.PositiveAngle(_rigidBody.Position.AngleRadians);
        double surfaceRadius = _system.SurfaceRadiusAt(CurrentBody, angle);
        Vec2d up = _rigidBody.Position.Normalized;
        _rigidBody.Position = up * surfaceRadius;

        // La velocidad del apoyo es sólo tangencial: la radial la absorbe el
        // suelo. El tope es el del giro máximo de la rueda.
        double speed = Vec2d.Dot(_rigidBody.Velocity, up.Perpendicular);

        // La cuesta suma su parte: la gravedad tira pendiente abajo con la
        // componente que el suelo no sostiene. Sin este término la rueda subía
        // una pared vertical igual que un llano.
        double gravityAlong = TractionRules.SlopeAcceleration(
            _system.GetTerrain(CurrentBody).SlopeAtAngle(angle, surfaceRadius),
            gravityMagnitude);

        speed += gravityAlong * dt;

        // La rueda que no empuja frena: sin eso la nave seguiría de largo para
        // siempre y no habría forma de estacionar. Ese freno es además el tope de
        // la rueda quieta: cuando le gana a la gravedad tangencial la nave queda
        // clavada, y cuando no, se desliza cuesta abajo.
        if (!(traction.Thrust > 0))
        {
            double brake = TractionRules.RollingBrake * dt;
            speed = System.Math.Abs(speed) <= brake
                ? 0.0
                : speed - System.Math.Sign(speed) * brake;
        }

        speed = System.Math.Clamp(speed, -TractionRules.MaxRollingSpeed, TractionRules.MaxRollingSpeed);
        _rigidBody.Velocity = up.Perpendicular * speed;
        _rigidBody.AngularVelocity = 0;

        // Rodar hasta la costa es entrar al agua: el mar ya tiene su paso.
        if (_system.IsWaterAt(CurrentBody, angle))
        {
            Mode = FlightMode.Splashed;
            _oceanContactBody = null;
            _oceanContactTime = null;
            _oceanImmersion = null;
            Warp.Reset();
            return new StepResult(false, false, false, 0, splashed: true);
        }

        return new StepResult(false, false, false, 0);
    }

    /// <summary>
    /// Dano por impacto pieza por pieza contra el terreno o el agua.
    ///
    /// Una pieza cuenta como golpeada cuando su centro quedo por debajo de la
    /// superficie en su propio angulo. La velocidad que importa es la del punto,
    /// con la rotacion incluida, no la del centro de masa: una pieza del extremo
    /// de una nave que gira llega mas rapido que la nave entera.
    ///
    /// La integridad pierde el cuadrado del exceso normalizado, asi que dos
    /// golpes suaves rompen lo que uno fuerte romperia. La pieza que llega a
    /// cero se desprende y el recorte de siempre deja unida solo la parte que
    /// sigue conectada al modulo de mando.
    /// </summary>
    /// <param name="isWater">
    /// El agua perdona mas que el terreno firme, igual que para la nave entera:
    /// la tolerancia de la pieza se multiplica por el factor del cuerpo.
    /// </param>
    private void ApplyImpactDamage(bool isWater, Vec2d cushionNormal)
    {
        bool detached = false;

        // La lista se congela antes de tocar nada: desprender una pieza cambia
        // el centro de masa y desconecta a otras, y el dano de este golpe se
        // evalua con la geometria con la que la nave llego.
        foreach (PartInstance part in _vessel.Parts.Where(p => p.Attached).ToList())
        {
            Vec2d worldPoint = _rigidBody.LocalPointToWorld(part.LocalCenter - _rigidBody.LocalCenterOfMass);
            double partAngle = MathUtil.PositiveAngle(worldPoint.AngleRadians);

            // La pieza que sigue por encima de la superficie no toco nada.
            if (worldPoint.Magnitude > _system.SurfaceRadiusAt(CurrentBody, partAngle))
            {
                continue;
            }

            // Mismo marco que el umbral: la velocidad de la pieza relativa a la
            // superficie que recibe el golpe, no la del cuerpo rigido.
            Vec2d relative = SurfaceRelativeVelocity(worldPoint);
            double speed = cushionNormal == Vec2d.Zero
                ? relative.Magnitude : GroundImpactBag.CushionedVelocity(relative, cushionNormal).Magnitude;

            // La pata de aterrizaje puede tener la tolerancia escalada por la
            // mejora de aterrizaje de precisión; el resto de las piezas
            // conserva la del catálogo.
            double tolerance = LandingRules.EffectiveCrashTolerance(
                part.Definition, LandingToleranceMultiplier);

            if (isWater)
            {
                tolerance *= CurrentBody.WaterImpactMultiplier;
            }

            double ratio = tolerance > 0 ? speed / tolerance : 0.0;

            part.Integrity = System.Math.Max(0.0, part.Integrity - ratio * ratio * ImpactDamageFactor);

            if (part.Integrity <= 0.0 && part.Attached)
            {
                // Las piezas que suelta el desprendimiento (la propia y las que
                // quedaron desconectadas) pasan a ser escombros con cuerpo
                // propio, no desaparecen.
                IReadOnlyList<PartInstance> lost = _vessel.TryDetach(part, DetachCause.Impact);
                for (int i = 0; i < lost.Count; i++)
                {
                    AddDebris(lost[i]);
                }

                detached = true;
            }
        }

        if (detached)
        {
            SyncRigidBodyMass();
        }
    }

    /// <summary>
    /// Convierte en escombro una pieza que acaba de desprenderse.
    ///
    /// La posicion es el centro de la pieza en el mundo y la velocidad es la del
    /// punto, con el termino angular incluido, no la del centro de masa: una
    /// pieza del extremo de una nave que gira sale disparada mas rapido que la
    /// nave entera. El cuerpo hereda el angulo y la velocidad angular de la nave,
    /// y su centro de masa local queda en cero porque su origen ya es el centro
    /// de la pieza.
    /// </summary>
    private void AddDebris(PartInstance part) => AddDebris(part, Vec2d.Zero);

    /// <summary>
    /// Igual que <see cref="AddDebris(PartInstance)"/>, pero sumando a la
    /// velocidad del punto la velocidad de separacion indicada, en coordenadas
    /// del mundo: un fragmento que sale despedido arranca con ese empuje.
    /// </summary>
    private void AddDebris(PartInstance part, Vec2d separationVelocity)
    {
        // El centro de masa del cuerpo rigido todavia es el del instante del
        // golpe: SyncRigidBodyMass se llama recien al cerrar el impacto.
        Vec2d worldCenter = _rigidBody.LocalPointToWorld(part.LocalCenter - _rigidBody.LocalCenterOfMass);
        Vec2d pointVelocity = _rigidBody.VelocityAtPoint(worldCenter) + separationVelocity;

        var body = new RigidBody2D(
            worldCenter,
            pointVelocity,
            System.Math.Max(part.CurrentMass, 1e-6),
            PartInertia(part))
        {
            Angle = _rigidBody.Angle,
            AngularVelocity = _rigidBody.AngularVelocity,
            LocalCenterOfMass = Vec2d.Zero,
        };

        // El tope es duro: se descarta el mas viejo para que la lista no crezca
        // sin freno.
        if (_debris.Count >= MaxDebris)
        {
            _debris.RemoveAt(0);
        }

        _debris.Add(new Debris(part, body));
    }

    /// <summary>
    /// Momento de inercia propio de una pieza alrededor de su centro: el de una
    /// placa rectangular, igual al termino propio que suma la nave.
    /// </summary>
    private static double PartInertia(PartInstance part)
    {
        double w = part.Definition.Width;
        double h = part.Definition.Height;

        // Con rotacion impar el ancho y el alto se intercambian.
        if (part.Rotation % 2 == 1)
        {
            (w, h) = (h, w);
        }

        double inertia = part.CurrentMass * (w * w + h * h) / 12.0;
        return System.Math.Max(inertia, 1e-6);
    }

    /// <summary>
    /// Avanza cada escombro un paso bajo la gravedad del cuerpo actual. No hay
    /// arrastre, calor ni combustible: escombros y nave comparten solo el dt.
    /// </summary>
    private void IntegrateDebris(double deltaTime)
    {
        for (int i = 0; i < _debris.Count; i++)
        {
            Debris debris = _debris[i];
            debris.Body.Step(deltaTime, GravityAt(debris.Body.Position));
        }
    }

    /// <summary>
    /// Velocidad con la que la rotacion del cuerpo arrastra a su superficie y a
    /// su atmosfera en el punto indicado: la co-rotacion. El aire se mueve con
    /// el suelo, asi que el mismo vector sirve para el arrastre relativo y para
    /// medir un impacto. Es cero en un cuerpo sin rotacion.
    ///
    /// La cuenta vive en <see cref="CoRotation"/>: estos dos pasos y la regla
    /// del paracaidas son lectores de la misma formula (item 568).
    /// </summary>
    private Vec2d CoRotationVelocityAt(Vec2d position)
        => CoRotation.VelocityAt(CurrentBody, position);

    /// <summary>
    /// Velocidad de un punto del cuerpo relativa a la superficie del cuerpo
    /// actual: la del cuerpo rigido menos la co-rotacion del suelo. El suelo de
    /// un cuerpo que gira ya viene con su velocidad de rotacion, asi que el
    /// choque contra el terreno se mide en este marco.
    /// </summary>
    private Vec2d SurfaceRelativeVelocity(Vec2d worldPoint)
        => _rigidBody.VelocityAtPoint(worldPoint) - CoRotationVelocityAt(worldPoint);

    /// <summary>
    /// Velocidad de impacto a partir de la cual la nave se destruye. Se toma la
    /// tolerancia de la pieza mas fragil para que un tren de aterrizaje sirva
    /// de algo.
    /// </summary>
    public double CrashSpeed
    {
        get
        {
            var attached = _vessel.Parts.Where(p => p.Attached).ToList();
            return attached.Count == 0
                ? 8.0
                : attached.Min(p => LandingRules.EffectiveCrashTolerance(
                    p.Definition, LandingToleranceMultiplier));
        }
    }

    /// <summary>
    /// Primer instante del salto en el que la nave entra en la atmosfera, toca
    /// el terreno, cruza el radio de timewarp del cuerpo o cruza una esfera de
    /// influencia.
    ///
    /// Sin esto, un salto de tiempo acelerado solo se comprueba al final: una
    /// orbita con el periapsis bajo la superficie puede terminar el salto arriba
    /// y la nave atraviesa el planeta sin arrastre, sin calor y sin choque. Lo
    /// mismo vale para la esfera de influencia: a warp maximo un salto entra y
    /// sale de la esfera de una luna y la nave pasaba de largo sin que su
    /// gravedad hiciera nada (item 663).
    /// </summary>
    private double FindBlockingTime(ConicOrbit orbit, double from, double to)
    {
        if (to <= from)
        {
            return double.NaN;
        }

        // La rejilla no garantiza detectar una pasada rasante que dure
        // menos de un intervalo. Acota el salto por el primer cruce radial
        // entrante; la rejilla conserva los cortes por SOI y relieve anteriores.
        double radial = RailsRadialBoundary.FirstDescendingCrossing(
            orbit, CurrentBody.TimewarpRadiusDescend, from, to);
        double exit = RailsRadialBoundary.FirstAscendingCrossing(
            orbit, CurrentBody.SphereOfInfluence / SphereOfInfluenceSampleMargin, from, to);
        double boundary = Math.Min(radial, exit);
        double horizon = double.IsFinite(boundary) ? boundary : to;

        // Un encuentro estrecho con una luna puede durar menos de una muestra
        // incluso con órbitas seguras respecto al planeta. Se acota por la
        // velocidad relativa máxima antes de recorrer la rejilla.
        foreach (CelestialBody child in _system.Bodies)
        {
            if (child.Parent != CurrentBody || child.Orbit is not { } targetOrbit) continue;
            double entry = RailsEncounterBoundary.FirstEntryOrSafeLimit(
                orbit, targetOrbit, child.SphereOfInfluence * SphereOfInfluenceSampleMargin, from, horizon);
            if (!double.IsFinite(entry)) continue;
            // Si el estado inicial ya exige un corte, no saltar el intervalo.
            if (entry <= from) entry = Math.BitIncrement(from);
            if (entry > horizon) continue;
            boundary = Math.Min(boundary, entry);
            horizon = boundary;
        }
        const int samples = 64;
        double step = (horizon - from) / samples;
        double previous = from;

        for (int i = 1; i <= samples; i++)
        {
            double time = i == samples ? horizon : from + step * i;

            if (IsBlockedAt(orbit, time))
            {
                return BisectBlocking(orbit, previous, time);
            }

            previous = time;
        }

        return double.IsFinite(boundary) ? boundary : double.NaN;
    }

    private bool IsBlockedAt(ConicOrbit orbit, double time)
    {
        Vec2d position = orbit.PositionAt(time);
        double radius = position.Magnitude;

        double angle = MathUtil.PositiveAngle(position.AngleRadians);

        // La superficie incluye el agua: un salto que termina sobre el mar tiene
        // que cortarse igual que uno que termina sobre el terreno, o la nave
        // atraviesa el oceano en rieles y reaparece debajo.
        double surface = _system.SurfaceRadiusAt(CurrentBody, angle);

        if (radius <= surface)
        {
            return true;
        }

        if (CurrentBody.Atmosphere is not null && radius <= CurrentBody.Radius + CurrentBody.AtmosphereHeight)
        {
            return true;
        }

        // Regla de altura: el salto se corta al cruzar el radio de timewarp del
        // cuerpo en el sentido del vuelo. Es la misma regla que decide si se
        // puede acelerar, consultada en cada muestra de la trayectoria.
        bool ascending = Vec2d.Dot(orbit.VelocityAt(time), position.Normalized) >= 0.0;

        if (!Warp.CanWarpAtAltitude(CurrentBody, radius - CurrentBody.Radius, ascending))
        {
            return true;
        }

        // Esfera de influencia: el salto no puede terminar con el cuerpo central
        // equivocado. Es el cuarto corte de la rejilla, no una consulta al
        // extremo (item 663).
        return IsSphereOfInfluenceCrossedAt(position, time);
    }

    /// <summary>
    /// Margen con el que la rejilla del salto da por cruzada una esfera de
    /// influencia. Es mas ancho que
    /// <see cref="CelestialBody.SphereOfInfluenceEntryMargin"/> a proposito: el
    /// corte cae en el borde de este margen y el cambio de cuerpo tiene que
    /// encontrar la nave ya adentro -o ya afuera- del margen mas angosto, sin
    /// depender de que el bisectado caiga del lado correcto por una fraccion de
    /// milimetro.
    /// </summary>
    private const double SphereOfInfluenceSampleMargin = 0.99;

    /// <summary>
    /// Indica si en ese instante la nave esta saliendo de la esfera del cuerpo
    /// actual o entrando en la de un hijo. Es la misma decision de
    /// <see cref="ResolveBodyChange"/>, muestreada sobre la trayectoria del
    /// salto.
    /// </summary>
    private bool IsSphereOfInfluenceCrossedAt(Vec2d position, double time)
    {
        if (position.Magnitude > CurrentBody.SphereOfInfluence / SphereOfInfluenceSampleMargin)
        {
            return true;
        }

        foreach (CelestialBody child in _system.Bodies)
        {
            if (child.Parent != CurrentBody)
            {
                continue;
            }

            if ((CurrentBody.PositionRelativeTo(child, time) + position).Magnitude
                < child.SphereOfInfluence * SphereOfInfluenceSampleMargin)
            {
                return true;
            }
        }

        return false;
    }

    private double BisectBlocking(ConicOrbit orbit, double low, double high)
    {
        for (int i = 0; i < 40; i++)
        {
            double middle = (low + high) * 0.5;

            if (IsBlockedAt(orbit, middle))
            {
                high = middle;
            }
            else
            {
                low = middle;
            }
        }

        return (low + high) * 0.5;
    }

    // La flota consulta los cortes antes de mover ninguna nave. La consulta
    // utiliza la misma cónica que empleará el avance, sin cambiar el estado.
    internal double PreviewRailsBlockingTime(double target)
    {
        var orbit = Mode == FlightMode.OnRails ? RailsOrbit ?? CurrentOrbit : CurrentOrbit;
        return orbit is null ? Time : FindBlockingTime(orbit, Time, target);
    }

    // El reloj común fija el instante exacto y reutiliza el corte ya calculado.
    internal void AdvanceFleetRailsTo(double target, double blocking)
    {
        if (target <= Time) return;
        if (Mode != FlightMode.OnRails || RailsOrbit is null)
        {
            RailsOrbit = CurrentOrbit;
            Mode = FlightMode.OnRails;
        }

        AdvanceOnRails(target - Time, target, blocking);
    }

    internal void StopFleetRails()
    {
        Warp.Reset();
        if (Mode == FlightMode.OnRails)
        {
            Mode = FlightMode.Physics;
            RailsOrbit = null;
        }
    }

    /// <summary>Propaga la nave sobre rieles con la ecuacion de Kepler.</summary>
    private StepResult AdvanceOnRails(double simulatedSeconds, double? plannedTarget = null, double? plannedBlocking = null)
    {
        // Los escombros no se propagan analiticamente: en rieles quedan
        // congelados donde estaban. Es una limitacion deliberada, no un olvido:
        // cada escombro es un cuerpo libre con su propia orbita y propagar los
        // 32 en cada salto costaria mas que la nave, ademas de que el salto es
        // para el piloto, no para los restos. Vuelven a caer al volver a fisica.
        //
        // En rieles no se consultan las ruedas: el motivo de la traccion queda
        // limpio para no arrastrar un rechazo del ultimo paso de fisica. Lo
        // mismo vale para el par de las aletas: un salto de tiempo no alabea.
        TractionRejection = null;
        ControlTorque = 0.0;

        // Tampoco se consulta el motor: el salto propaga la conica y no aplica
        // empuje, asi que un pedido de acelerador ahi no se simula. Se corta y
        // se publica el motivo, en vez de dejar el pedido puesto: un acelerador
        // encendido que no acelera ni gasta propelente es la ilusion que el
        // jugador no puede detectar (item 714).
        ThrottleRejection = Throttle != 0.0 ? "el motor no empuja sobre rieles" : null;
        Throttle = 0.0;

        // Al entrar en rieles se congela la orbita actual.
        RailsOrbit ??= CurrentOrbit;
        if (RailsOrbit is null)
        {
            // Sin orbita valida no se puede propagar: se cae a fisica.
            Warp.Reset();
            return new StepResult(false, false, false, 0);
        }

        double target = plannedTarget ?? (Time + simulatedSeconds);

        // Antes de saltar: si la trayectoria cruza la atmosfera o el terreno
        // durante el salto, se propaga solo hasta ahi y se vuelve a fisica. Si
        // no, la nave pasaria a traves del planeta sin que nada la frene.
        double blocking = plannedBlocking ?? FindBlockingTime(RailsOrbit, Time, target);
        if (!double.IsNaN(blocking) && blocking > Time)
        {
            var blocked = RailsOrbit.StateAt(blocking);

            _rigidBody.Position = blocked.Position;
            _rigidBody.Velocity = blocked.Velocity;
            Time = blocking;

            // Un corte por esfera de influencia no vuelve a fisica: cambia el
            // cuerpo central y el salto sigue en rieles, igual que el paso de
            // fisica (StepOnce). Los otros tres cortes -terreno, atmosfera y
            // altura de timewarp- si vuelven, que es donde se resuelven el
            // impacto y el arrastre.
            if (ResolveBodyChange())
            {
                return new StepResult(true, false, false, 0);
            }

            Warp.Reset();
            Mode = FlightMode.Physics;
            RailsOrbit = null;
            _atmosphericPass.Begin(this, false);

            return new StepResult(false, false, false, 0);
        }

        var state = RailsOrbit.StateAt(target);

        _rigidBody.Position = state.Position;
        _rigidBody.Velocity = state.Velocity;
        Time = target;

        // Transicion de esfera de influencia durante el salto.
        if (ResolveBodyChange())
        {
            return new StepResult(true, false, false, 0);
        }

        // Contacto con tierra o agua al final del salto: misma superficie que la rejilla.
        double angle = MathUtil.PositiveAngle(_rigidBody.Position.AngleRadians);
        double surfaceRadius = _system.SurfaceRadiusAt(CurrentBody, angle);
        if (_rigidBody.Position.Magnitude <= surfaceRadius)
        {
            // Se vuelve a fisica para resolver el impacto con precision.
            Warp.Reset();
            Mode = FlightMode.Physics;
            RailsOrbit = null;
            return new StepResult(false, false, false, 0);
        }

        return new StepResult(false, false, false, 0);
    }

    /// <summary>
    /// Resuelve si la nave cambio de cuerpo central, por salida o por entrada.
    ///
    /// Hacen falta las dos direcciones: salir de la esfera del padre y entrar en
    /// la de un hijo. Detectar solo la salida hace que una nave pase de largo
    /// junto a la Luna sin que su gravedad haga nada.
    /// </summary>
    private bool ResolveBodyChange()
    {
        // Salir de la esfera actual.
        if (CurrentBody.IsOutsideSphereOfInfluence(_rigidBody.Position))
        {
            CelestialBody next = _system.GetBodyAt(CurrentBody, _rigidBody.Position, Time);
            if (next != CurrentBody)
            {
                EnterSphereOfInfluence(next);
                return true;
            }
        }

        // Entrar en la esfera de un cuerpo hijo. Con margen para no oscilar en
        // el borde: no se entra hasta estar claramente adentro.
        const double entryMargin = CelestialBody.SphereOfInfluenceEntryMargin;

        foreach (CelestialBody child in _system.Bodies)
        {
            if (child.Parent != CurrentBody)
            {
                continue;
            }

            Vec2d offset = CurrentBody.PositionRelativeTo(child, Time) + _rigidBody.Position;
            if (offset.Magnitude < child.SphereOfInfluence * entryMargin)
            {
                EnterSphereOfInfluence(child);
                return true;
            }
        }

        return false;
    }

    /// <summary>Cambia el cuerpo central recalculando la velocidad relativa.</summary>
    public void EnterSphereOfInfluence(CelestialBody next)
    {
        Vec2d relativePosition = CurrentBody.PositionRelativeTo(next, Time) + _rigidBody.Position;
        Vec2d relativeVelocity = CurrentBody.VelocityRelativeTo(next, Time) + _rigidBody.Velocity;

        // El tripulante afuera usa el mismo marco de referencia persistido.
        if (CrewRoster.Find(_vessel)?.Outside is { } member)
            member.MoveOnEva(CurrentBody.PositionRelativeTo(next, Time) + member.Position,
                CurrentBody.VelocityRelativeTo(next, Time) + member.Velocity);
        CurrentBody = next;
        _rigidBody.Position = relativePosition;
        _rigidBody.Velocity = relativeVelocity;
        RailsOrbit = ConicOrbit.TryCreate(new OrbitalState(Time, relativePosition, relativeVelocity), next.Mass);
    }

    /// <summary>Despega desde el suelo.</summary>
    public void Launch()
    {
        if (Mode != FlightMode.Landed)
        {
            return;
        }

        Mode = FlightMode.Physics;
        _vessel.SetEngines(true);

        // Apoyada, la nave se expresa relativa al suelo (por eso el aterrizaje
        // deja la velocidad en cero); en vuelo, el marco es el del cuerpo. El
        // despegue devuelve a la nave la velocidad de la superficie que la
        // sostenia: la misma co-rotacion con la que el modelo mueve el aire y
        // mide el impacto (item 562). Sin esto la nave queda quieta en el marco
        // del cuerpo y el suelo la alcanza a 46 m/s en el primer salto.
        _rigidBody.Velocity += CoRotationVelocityAt(_rigidBody.Position);

        // Se separa un centimetro del suelo para que la deteccion de contacto
        // no vuelva a engancharla en el primer paso.
        _rigidBody.Position += _rigidBody.Position.Normalized * 0.05;
    }

    /// <summary>Coloca la nave en una orbita circular alrededor del cuerpo actual.</summary>
    public void SetOrbit(double altitude, double phase = 0.0)
    {
        double radius = CurrentBody.Radius + altitude;
        var orbit = ConicOrbit.Circular(radius, CurrentBody.Mass, Time, phase);

        _rigidBody.Position = orbit.PositionAt(Time);
        _rigidBody.Velocity = orbit.VelocityAt(Time);
        RailsOrbit = orbit;
        Mode = FlightMode.Physics;
        LastDestruction = null;
        _atmosphericPass.Reset();
        ResetEngineMeasurement();
        LastContact = null;
        SyncRigidBodyMass();
    }

    /// <summary>Sincroniza masa, inercia y centro de masa del cuerpo rigido.</summary>
    private void SyncRigidBodyMass()
    {
        _rigidBody.Mass = System.Math.Max(_vessel.TotalMass, 1e-6);
        _rigidBody.Inertia = _vessel.Inertia;
        _rigidBody.LocalCenterOfMass = _vessel.CenterOfMass;
    }

    /// <summary>
    /// Restaura el estado de vuelo desde una partida guardada y recalcula la
    /// orbita sobre rieles a partir de la posicion y velocidad restauradas.
    /// </summary>
    public void RestoreState(
        double time,
        Vec2d position,
        Vec2d velocity,
        double angle,
        FlightMode mode,
        int warpIndex)
    {
        Time = time;
        _rigidBody.Position = position;
        _rigidBody.Velocity = velocity;
        _rigidBody.Angle = angle;
        _rigidBody.AngularVelocity = 0;
        Mode = mode;
        _oceanContactBody = null;
        _oceanContactTime = null;
        _oceanImmersion = null;
        Warp.SetIndex(warpIndex);
        LastDestruction = null;
        _atmosphericPass.Reset();
        ResetEngineMeasurement();
        LastContact = null;
        SyncRigidBodyMass();
        RailsOrbit = ConicOrbit.TryCreate(new OrbitalState(time, position, velocity), CurrentBody.Mass);
    }

    /// <summary>
    /// Separa la etapa activa y aplica el impulso del separador a la nave que
    /// queda. Sin esto, separar era soltar peso sin que nada empujara.
    /// </summary>
    public StageSeparation SeparateStage()
    {
        Vec2d oldLocalCenter = _rigidBody.LocalCenterOfMass;
        Vec2d forward = Vec2d.FromAngle(_rigidBody.Angle + Math.PI / 2);
        StageSeparation separation = _vessel.SeparateStage();

        if (!separation.Separated)
            return separation;

        // Antes de cambiar el centro de masa, cada pieza conserva la velocidad
        // y posición de su punto material. El impulso contrario se reparte
        // entre ambas masas; la rapidez nominal es la de la etapa descartada.
        Vec2d recoil = separation.RemainingMass > 0
            ? -forward * separation.SeparationSpeed : Vec2d.Zero;
        foreach (PartInstance part in separation.Parts)
            AddDebris(part, recoil);

        if (separation.RemainingMass > 0)
        {
            Vec2d offset = (_vessel.CenterOfMass - oldLocalCenter).Rotate(_rigidBody.Angle);
            _rigidBody.Velocity += offset.Perpendicular * _rigidBody.AngularVelocity;
            _rigidBody.Position += offset;
        }
        SyncRigidBodyMass();

        if (separation.DeltaV > 0 && separation.RemainingMass > 0)
            _rigidBody.Velocity += forward * separation.DeltaV;

        return separation;
    }

    /// <summary>
    /// Separa el carenado de la pieza indicada y convierte cada fragmento en un
    /// escombro con cuerpo propio y velocidad de separacion.
    ///
    /// Es el unico camino que crea los escombros del carenado: la zona de
    /// activacion no sabe de cuerpos libres, solo pide la separacion, y
    /// <see cref="FairingSplit"/> sigue siendo la regla pura de la nave.
    ///
    /// Los escombros se crean antes de resincronizar la masa, igual que en
    /// <see cref="SeparateStage"/> y <see cref="Abort"/>: el centro de masa del
    /// cuerpo todavia incluye esas piezas, que es la geometria correcta para
    /// ubicarlas. Cada fragmento sale desde el centro de masa hacia su propio
    /// centro, con la velocidad de separacion de <see cref="FairingSplit"/>; la
    /// nave no recibe impulso, asi que la distancia entre ambos crece a esa
    /// velocidad.
    /// </summary>
    /// <param name="fairing">Pieza del carenado que se separa.</param>
    /// <returns><c>true</c> si el carenado se separo; <c>false</c> si no era un
    /// carenado desplegable de esta nave.</returns>
    public bool SeparateFairing(PartInstance fairing)
    {
        IReadOnlyList<PartInstance> fragments = FairingSplit.Split(_vessel, fairing);

        if (fragments.Count == 0)
        {
            return false;
        }

        double separationSpeed = FairingSeparationSpeed;

        foreach (PartInstance fragment in fragments)
        {
            AddDebris(fragment, OutwardDirection(fragment) * separationSpeed);
        }

        SyncRigidBodyMass();
        return true;
    }

    /// <summary>
    /// Direccion en la que sale un fragmento desprendido: desde el centro de masa
    /// del cuerpo hacia el centro de la pieza, en coordenadas del mundo. Un
    /// fragmento montado sobre el eje no tiene direccion radial, asi que sale por
    /// el morro.
    /// </summary>
    private Vec2d OutwardDirection(PartInstance part)
    {
        Vec2d local = part.LocalCenter - _rigidBody.LocalCenterOfMass;

        if (local.SqrMagnitude <= 1e-12)
        {
            return Vec2d.FromAngle(_rigidBody.Angle + System.Math.PI / 2.0);
        }

        return local.Normalized.Rotate(_rigidBody.Angle);
    }

    /// <summary>
    /// Ejecuta el aborto de lanzamiento (<see cref="AbortRules.Abort"/>): apaga
    /// los motores de la etapa, desprende la capsula, convierte en escombros las
    /// piezas que dejaron la nave y le da a la capsula la velocidad de escape.
    ///
    /// Los escombros se crean antes de recalcular la masa, igual que en
    /// <see cref="SeparateStage"/>: el centro de masa del cuerpo todavia
    /// incluye esas piezas, que es la geometria correcta para ubicarlas. La
    /// nave que queda es la capsula, y como el simulador no cambia de dueno, el
    /// control y la camara se quedan con ella sin reasignar el objetivo.
    ///
    /// El impulso del escape se aplica despues de crear los escombros y de
    /// resincronizar la masa, y solo a la nave: la etapa abandonada conserva la
    /// velocidad que tenia, asi que la distancia entre las dos crece a la
    /// velocidad de separacion. Es el mismo camino que usa
    /// <see cref="SeparateStage"/> con el impulso del separador.
    ///
    /// No rechaza por si mismo: la decision y el motivo los pone
    /// <see cref="AbortRules.CanAbort"/>.
    /// </summary>
    /// <returns>
    /// Si aborto, las piezas desprendidas; si no, el motivo del rechazo.
    /// </returns>
    public AbortResult Abort()
    {
        AbortResult abort = AbortRules.Abort(_vessel);

        if (!abort.Aborted)
        {
            return abort;
        }

        foreach (PartInstance part in abort.Detached)
        {
            AddDebris(part);
        }

        SyncRigidBodyMass();

        // La torre empuja por el morro de la nave, que es hacia donde quedo el
        // espacio libre: la etapa abandonada esta debajo.
        if (abort.EscapeDeltaV > 0 && _rigidBody.Mass > 0)
        {
            Vec2d outward = Vec2d.FromAngle(_rigidBody.Angle + System.Math.PI / 2.0);
            _rigidBody.Velocity += outward * abort.EscapeDeltaV;
        }

        return abort;
    }

    /// <summary>Fuerza el recalculo de masa tras cambios de piezas.</summary>
    public void RefreshMass()
    {
        _vessel.RecalculateMassProperties();
        SyncRigidBodyMass();
    }
}
