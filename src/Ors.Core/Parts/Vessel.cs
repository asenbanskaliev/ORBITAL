using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Core.Parts;

/// <summary>
/// Resultado de una transferencia de recurso entre dos piezas.
/// <see cref="Moved"/> es la cantidad efectivamente movida, en toneladas, y
/// <see cref="Rejection"/> explica el motivo cuando no se movió nada.
/// </summary>
public readonly record struct TransferResult(double Moved, string? Rejection);

/// <summary>
/// Resultado de un paso de tracción. <see cref="Thrust"/> es la fuerza
/// aplicada, en toneladas-fuerza; <see cref="PowerConsumed"/> la energía
/// drenada de las baterías y <see cref="Rejection"/> explica el motivo cuando
/// la rueda no traccionó (sin contacto, sin ruedas o sin energía).
/// </summary>
public readonly record struct TractionResult(double Thrust, double PowerConsumed, string? Rejection);

/// <summary>
/// Nave ensamblada: piezas, masa, centro de masa, inercia, etapas, motores y
/// combustible. Es la representacion fisica del cohete que vuela.
/// </summary>
public sealed class Vessel
{
    private readonly List<PartInstance> _parts = new();
    private readonly List<VesselStage> _stages = new();
    private int _nextPartId = 1;

    /// <summary>
    /// Cota de etapas que una nave puede declarar.
    ///
    /// El vuelo abre una etapa por cada separador y las etapas descartadas siguen
    /// contando para el indice de las que quedan, asi que el indice de etapa no
    /// se puede acotar por la cantidad de piezas: un cohete de tres etapas del
    /// que solo queda la capsula declara la etapa 2 con una sola pieza. Por eso
    /// la cota es una constante de diseno y no una cuenta.
    ///
    /// 64 etapas es un limite holgado: una nave de esa altura encadenaria 64
    /// separadores y el catalogo tiene un unico separador de pila. El limite
    /// importa porque <see cref="RebuildStagesFromParts"/> reserva una etapa por
    /// cada indice declarado: sin cota, un archivo editado a mano con
    /// <c>2147483647</c> agota la memoria del proceso antes de terminar de
    /// cargar. Los indices validos van de cero a <c>MaxStages - 1</c>.
    /// </summary>
    public const int MaxStages = 64;

    public Vessel(string name)
    {
        Name = name;
    }

    public string Name { get; set; }

    public IReadOnlyList<PartInstance> Parts => _parts;

    public IReadOnlyList<VesselStage> Stages => _stages;

    /// <summary>Etapa activa. Cero es la primera en encenderse (la de abajo).</summary>
    public int ActiveStageIndex { get; private set; }

    /// <summary>
    /// Indica si la nave responde a los controles. Es la copia que usa la física
    /// y la actualiza la capa de juego cada fotograma con
    /// <see cref="Ors.Core.Crew.CrewControl.HasControl"/>: el núcleo no depende
    /// del roster de tripulación.
    ///
    /// Arranca en verdadero para que una nave sin datos de tripulación siga
    /// volando: el control obligatorio lo aplica quien conoce a la tripulación.
    /// </summary>
    public bool HasControl { get; set; } = true;

    /// <summary>
    /// Indica si la nave es una base anclada sobre la superficie.
    ///
    /// Una base no es un objeto nuevo del mundo: es esta misma nave, apoyada en
    /// el suelo (<see cref="FlightMode.Landed"/>) y con esta bandera encendida.
    /// La enciende y la apaga <see cref="BaseRules"/>; el núcleo no la consulta
    /// en ningún paso de simulación.
    ///
    /// Vive acá por el mismo precedente que <see cref="HasControl"/>: es estado
    /// de juego escrito sobre la nave. Así <see cref="Clone"/> la copia sin una
    /// tabla lateral y el guardado la puede volcar como un campo aditivo de la
    /// nave. Arranca en falso: una nave recién construida o cargada sin el campo
    /// no es una base.
    /// </summary>
    public bool IsAnchored { get; set; }

    /// <summary>
    /// Casillas de sandbox de la partida, aplicadas a esta nave.
    ///
    /// Es el mismo valor que publica <see cref="FlightSimulator.Sandbox"/>: el
    /// simulador no guarda una segunda copia, delega en la nave. Vive aca porque
    /// el drenaje de combustible, por donde pasan los motores y el RCS, ocurre en
    /// la nave y tiene que ver el mismo estado que el resto del vuelo; si el
    /// corte estuviera en el simulador, el RCS seguiria gastando con la casilla
    /// encendida.
    ///
    /// Arranca en <see cref="SandboxOptions.None"/>: una nave sin vuelo detras
    /// -la del editor, la de una prueba- se comporta como siempre.
    /// </summary>
    public SandboxOptions Sandbox { get; set; } = SandboxOptions.None;

    /// <summary>Combustible total disponible en las piezas unidas.</summary>
    public double FuelMass => _parts.Where(p => p.Attached).Sum(p => p.Fuel);

    /// <summary>Masa seca total.</summary>
    public double DryMass => _parts.Where(p => p.Attached).Sum(p => p.Definition.DryMass);

    /// <summary>Masa total cargada.</summary>
    public double TotalMass => DryMass + FuelMass;

    /// <summary>Centro de masa en coordenadas locales de la nave.</summary>
    public Vec2d CenterOfMass { get; private set; }

    /// <summary>
    /// Tope de la inercia de la nave, en t·m²: la cota de **la magnitud
    /// compuesta**, no de cada pieza.
    ///
    /// La cota por pieza (<see cref="PartCell.ErrorOf"/>, ítem 597) acota el
    /// producto `m · d²` de **una** pieza. La inercia que se guarda es **la
    /// suma** de esos productos (<see cref="RecalculateMassProperties"/>), y dos
    /// términos que pasan la puerta por separado la desbordan juntos: dos piezas
    /// de masa seca `1e8` en celdas `±1e150` dan `1e308` cada una y la suma queda
    /// en infinito (ítem 603, P1 de la validación C18-bis).
    ///
    /// El tope nace de la representación, no de un número de juego. El vuelo
    /// divide el par acumulado por la inercia (<see cref="RigidBody2D"/>,
    /// <c>Step</c>), así que el **invertido** de la inercia tiene que seguir
    /// siendo un número normal: el mayor double normal en el divisor es
    /// `1 / 2,2250738585072014e-308 = 4,49e307`, y `1e307` es la mayor potencia
    /// de diez que queda por debajo, con su invertido `1e-307` todavía normal.
    /// La suma deja además ocho órdenes de margen bajo `1,7976931348623157e308`.
    /// Una nave real termina en el orden de `1e4` t·m² —el plano de 30 piezas de
    /// la medición del ítem 603 da `1,48e4`—, veintitrés órdenes por debajo:
    /// igual que la cota de la celda, la regla es la representación, no el
    /// realismo.
    /// </summary>
    public const double MaxInertia = 1e307;

    /// <summary>Momento de inercia respecto del centro de masa.</summary>
    public double Inertia { get; private set; }

    /// <summary>
    /// Motivo por el que la inercia calculada no se puede volar, o cadena vacía
    /// cuando queda dentro de <see cref="MaxInertia"/>.
    ///
    /// Se consulta sobre el valor que la suma acaba de producir
    /// (<see cref="RecalculateMassProperties"/>), que se deja tal cual: un
    /// desbordamiento sigue siendo infinito y no se disimula con el tope, para
    /// que la puerta de carga lo rechace y la campaña de fuzzing lo vea. Una
    /// suma finita por encima del tope cae en la segunda rama. Cada puerta
    /// convierte el motivo en su propia excepción, igual que
    /// <see cref="PartCell.ErrorOf"/> con la celda.
    /// </summary>
    public string InertiaError()
    {
        if (!double.IsFinite(Inertia))
        {
            return "queda con una inercia que no es un numero finito: la suma de los terminos " +
                   "de ejes paralelos desborda";
        }

        if (Inertia > MaxInertia)
        {
            return "queda con una inercia que la suma de los terminos de ejes paralelos lleva " +
                   "por encima del tope de la representacion";
        }

        return string.Empty;
    }

    /// <summary>
    /// Indica si la etapa activa tiene combustible propio.
    ///
    /// No es la condicion para volar: es la señal que usan los pilotos
    /// automaticos para saber que conviene separar la etapa en vuelo. La nave
    /// puede seguir empujando con combustible alcanzable de otra etapa, que es
    /// lo que decide <see cref="HasReachableFuel"/>.
    /// </summary>
    public bool HasFuelInActiveStage
        => _parts.Any(p => p.Attached && p.StageIndex == ActiveStageIndex && p.Fuel > 0);

    /// <summary>
    /// Indica si la nave puede entregar combustible a sus motores.
    ///
    /// La regla es de conectividad: una pieza solo aporta si sigue unida a la
    /// nave (<see cref="PartInstance.Attached"/>), sin importar en que etapa
    /// quedo agrupada. Una etapa descartada pierde esa marca y deja de
    /// alimentar; un tanque apilado en otra etapa sigue alimentando al motor
    /// central.
    ///
    /// Diferencia con la obra de referencia: la referencia decide la fuente con
    /// FlowModule, que busca recursos por SourceMode (Global, Surfaces o Local),
    /// comprueba que las superficies de las piezas conecten y sigue
    /// FuelPipeModule para cruzar uniones; ademas reparte el consumo en
    /// proporcion a lo que tiene cada tanque alcanzado. Aca no hay superficies:
    /// la conectividad ya esta resuelta en Attached y la etapa activa funciona
    /// como preferencia de orden. La tuberia, que si existe como pieza, hoy solo
    /// reordena el drenaje: el alcance lo fija la conectividad, asi que la pieza
    /// no agrega el tanque que la union no alcanza (<see cref="FuelPipeRules"/>;
    /// TODO.md, item 52). Es mas simple que la referencia y cubre la misma
    /// alimentacion y la separacion.
    ///
    /// El grano de un booster solido no cuenta: no se puede bombear a un motor
    /// liquido. Cada booster se alimenta de su propia carga y la quema con
    /// <see cref="BoosterRules"/>.
    ///
    /// Con la casilla de combustible infinito la respuesta es siempre que si,
    /// aunque los tanques esten vacios: es la mitad «el motor enciende con cero
    /// combustible» de la referencia, donde <c>Flow.UpdateState</c> deja el caudal
    /// abierto. La otra mitad -no descontar- vive en el drenaje, que es el unico
    /// lugar donde se resta combustible.
    /// </summary>
    public bool HasReachableFuel
        => Sandbox.InfiniteFuel
           || _parts.Any(p => p.Attached && !p.Definition.SolidFuel && p.Fuel > 0);

    /// <summary>Empuje maximo de los motores encendidos de la etapa activa.</summary>
    public double ActiveThrust => SumThrust(1.0);

    /// <summary>Empuje actual segun la potencia aplicada.</summary>
    /// <remarks>
    /// Un booster solido encendido aporta su empuje completo, sin importar el
    /// acelerador: no hay forma de pedirle menos.
    /// </remarks>
    public double CurrentThrust(double throttle) => SumThrust(throttle);

    private double SumThrust(double throttle)
    {
        bool reachableFuel = HasReachableFuel;
        double sum = 0;

        foreach (var part in _parts)
        {
            if (!part.Attached || part.StageIndex != ActiveStageIndex)
            {
                continue;
            }

            sum += ThrustOf(part, throttle, reachableFuel);
        }

        return sum;
    }

    /// <summary>
    /// Empuje de una pieza en la etapa activa, en toneladas-fuerza.
    ///
    /// El booster solido decide solo, por su propia ignicion y su propia carga,
    /// y entrega siempre el empuje declarado. El motor liquido depende del
    /// acelerador y del combustible alcanzable de la nave.
    /// </summary>
    private static double ThrustOf(PartInstance part, double throttle, bool reachableFuel)
        => part.Definition.SolidFuel
            ? BoosterRules.Thrust(part)
            : reachableFuel
                ? part.EffectiveThrust(throttle)
                : 0.0;

    /// <summary>
    /// ISP ponderado por empuje de los motores que responde al acelerador.
    ///
    /// Los boosters solidos no entran: su impulso es fijo y no forma parte del
    /// presupuesto de delta-v que el piloto administra con el acelerador.
    /// </summary>
    public double EffectiveIsp
    {
        get
        {
            double thrustSum = 0;
            double flowSum = 0;
            foreach (var part in _parts)
            {
                if (!part.Attached
                    || !part.EngineOn
                    || part.Definition.SolidFuel
                    || part.StageIndex != ActiveStageIndex)
                {
                    continue;
                }

                thrustSum += part.Definition.Thrust;
                flowSum += part.Definition.MaxMassFlow;
            }

            return flowSum > 0 ? thrustSum / flowSum : 0.0;
        }
    }

    /// <summary>
    /// Consumo masico de los motores que responde al acelerador, a plena
    /// potencia, en t/s.
    ///
    /// No incluye los boosters solidos: su carga se quema a ritmo fijo en
    /// <see cref="ConsumeFuel"/> y sumarla aca la descontaria dos veces.
    /// </summary>
    public double MassFlow
        => HasReachableFuel
            ? _parts
                .Where(p => p.Attached
                            && p.EngineOn
                            && !p.Definition.SolidFuel
                            && p.StageIndex == ActiveStageIndex)
                .Sum(p => p.Definition.MaxMassFlow)
            : 0.0;

    /// <summary>Relacion empuje-peso en la gravedad indicada.</summary>
    public double ThrustToWeight(double surfaceGravity)
        => TotalMass > 0 && surfaceGravity > 0 ? ActiveThrust / (TotalMass * surfaceGravity / MathUtil.G0) : 0.0;

    /// <summary>Delta-v total disponible con el combustible actual.</summary>
    public double DeltaV
    {
        get
        {
            double isp = EffectiveIsp;
            if (isp <= 0 || FuelMass <= 0 || DryMass <= 0)
            {
                return 0.0;
            }

            return isp * MathUtil.G0 * System.Math.Log(TotalMass / DryMass);
        }
    }

    /// <summary>
    /// Coeficiente de forma que convierte el ancho proyectado de la silueta en
    /// area frontal: 0,5. Es el del cono de 45 grados de la referencia, que aporta
    /// <c>w/2</c> de contorno por cada metro de ancho
    /// (analisis/AERO-TERMICA.md, fila 4). A 2 m de ancho de frente deja la
    /// nave en 1 m^2, la misma cifra que daba la formula anterior; los otros
    /// anchos y las otras orientaciones si cambian.
    /// </summary>
    public const double FrontalShapeCoefficient = 0.5;

    /// <summary>
    /// Area frontal expuesta al aire, en m^2, vista desde la direccion del flujo
    /// en coordenadas locales de la nave.
    ///
    /// La referencia no usa una sola seccion: recorre el contorno expuesto de cada
    /// pieza y lo suma, asi que el area es lineal en el ancho y depende de que
    /// pieza tapa a cual (analisis/AERO-TERMICA.md, fila 4). Aca se
    /// reutiliza <see cref="ThermalModel.ExposedLength"/>, que hace esa cuenta
    /// con los rectangulos de rejilla: proyecta cada pieza de costado al flujo y
    /// mide la union de las siluetas, de modo que el tramo compartido por dos
    /// piezas cuenta una sola vez. Es la misma magnitud geometrica que mueve la
    /// absorcion de calor, por eso sale de la misma funcion.
    ///
    /// Aproximacion declarada: sin poligonos por prefab no hay silueta real. Cada
    /// pieza aporta su rectangulo proyectado (ya descontada la rotacion), no la
    /// proyeccion exacta de su forma, y una aleta de canto aporta su rectangulo
    /// aunque su espesor sea menor. El coeficiente 0,5 es la forma de referencia,
    /// no la de cada pieza: un casco de costado queda algo por debajo de la
    /// longitud que la referencia le daria.
    /// </summary>
    /// <param name="flowAxisLocal">
    /// Direccion del aire en coordenadas locales de la nave, apuntando desde la
    /// cola hacia el frente. Si es nula se asume <see cref="Vec2d.Up"/>.
    /// </param>
    public double FrontalArea(Vec2d flowAxisLocal)
        => FrontalShapeCoefficient * ThermalModel.ExposedLength(this, flowAxisLocal);

    /// <summary>
    /// Area frontal de la nave en la orientacion de reposo: el flujo llega sobre
    /// +Y, es decir por la cola, como en una nave apoyada para despegar.
    ///
    /// La usan el HUD y el guardado, que no conocen la direccion del aire de un
    /// paso; la fisica usa <see cref="FrontalArea"/> con el eje real.
    /// </summary>
    public double DragArea => FrontalArea(Vec2d.Up);

    /// <summary>
    /// Area total de paracaidas desplegados, en m^2: la suma del area de cada
    /// pieza unida que tiene el paracaidas abierto.
    ///
    /// Es el unico lugar donde se recorre la nave buscando esa area. La fase de
    /// apertura es aparte: <see cref="Ors.Core.Physics.ParachuteRules.EffectiveDeployedArea"/>
    /// multiplica este total por la fraccion de la fase, asi que el arrastre y
    /// la regla del paracaidas no pueden separarse.
    ///
    /// La condicion incluye <see cref="PartDefinition.HasParachute"/> aunque
    /// equivale a <c>ParachuteArea &gt; 0</c>: con un area valida no cambia
    /// ninguna suma, y una pieza sin paracaidas no aporta area ni aunque un
    /// guardado manipulado le restaure la bandera de desplegado.
    /// </summary>
    public double DeployedParachuteArea => _parts
        .Where(p => p.Attached && p.ParachuteDeployed && p.Definition.HasParachute)
        .Sum(p => p.Definition.ParachuteArea);

    /// <summary>Indica si queda algun paracaidas unido sin desplegar.</summary>
    public bool HasUndeployedParachute
        => _parts.Any(p => p.Attached && p.Definition.HasParachute && !p.ParachuteDeployed);

    /// <summary>Temperatura de la pieza mas caliente, en grados sobre el ambiente.</summary>
    public double PeakTemperature
    {
        get
        {
            double peak = 0;
            foreach (var part in _parts)
            {
                if (part.Attached && part.Temperature > peak)
                {
                    peak = part.Temperature;
                }
            }

            return peak;
        }
    }

    /// <summary>
    /// Margen sobre la tolerancia nominal antes de desprender una pieza: 1,03,
    /// es decir un 3 % (analisis/AERO-TERMICA.md, fila 15;
    /// <c>gestor termico::ApplyHeat</c>,  ). La referencia
    /// no desprende a la temperatura nominal: la pieza aguanta la banda. Para
    /// el nivel bajo de 400 °C son 12 grados; para el escudo de 6000, 180.
    /// </summary>
    public const double HeatDetachmentMargin = 1.03;

    /// <summary>
    /// Pieza que supero su tolerancia termica con el margen de la referencia, o
    /// nula si ninguna. La comparacion es estricta: justo en el 3 % la pieza
    /// sigue unida, porque <c>ApplyHeat</c> usa <c>&gt;</c>.
    /// </summary>
    public PartInstance? OverheatedPart()
    {
        foreach (var part in _parts)
        {
            if (part.Attached
                && part.Temperature > part.Definition.HeatTolerance * HeatDetachmentMargin)
            {
                return part;
            }
        }

        return null;
    }

    /// <summary>
    /// Aplica calentamiento aerodinámico durante un paso.
    ///
    /// No se calienta toda la nave por igual: el aire golpea el frente. La
    /// exposición de cada pieza sale de la geometría —el tramo de su franja
    /// lateral que ninguna pieza de adelante tapa— y no de una distancia fija a
    /// la punta. La pieza tiende a esa fracción de la temperatura de equilibrio;
    /// la que queda tapada se enfría. Así un escudo térmico adelante protege de
    /// verdad a lo que lleva detrás, y una pieza que asoma de costado se
    /// calienta aunque su cara frontal quede atrás.
    /// </summary>
    /// <param name="equilibriumTemperature">Temperatura de equilibrio del aire.</param>
    /// <param name="flowAxisLocal">
    /// Direccion del aire en coordenadas locales de la nave, apuntando desde la
    /// cola hacia el frente.
    /// </param>
    /// <param name="exposedLength">
    /// Longitud de contorno expuesta de la nave, en metros. Es la que fija la
    /// tasa de absorcion (<see cref="ThermalModel.AbsorptionRate"/>); la nave se
    /// calienta por partes, asi que las expuestas comparten la tasa del conjunto.
    /// </param>
    /// <param name="deltaTime">Duracion del paso, en segundos.</param>
    public void ApplyHeating(
        double equilibriumTemperature,
        Vec2d flowAxisLocal,
        double exposedLength,
        double deltaTime)
    {
        if (deltaTime <= 0)
        {
            return;
        }

        Vec2d axis = flowAxisLocal.SqrMagnitude > 1e-12 ? flowAxisLocal.Normalized : Vec2d.Up;

        // La fracción expuesta de cada pieza la deja libre la silueta de las
        // piezas de adelante: 1 en el morro, 0 detrás de un escudo que la cubre,
        // y el tramo que asoma cuando la pieza es más ancha que la de delante.
        // Se calcula para toda la nave en una pasada, antes del bucle.
        double[] exposedFractions = ThermalModel.ExposureFractions(this, axis);

        for (int index = 0; index < _parts.Count; index++)
        {
            PartInstance part = _parts[index];
            if (!part.Attached)
            {
                continue;
            }

            double target = equilibriumTemperature * exposedFractions[index];
            part.Temperature = ThermalModel.Approach(part.Temperature, target, exposedLength, deltaTime);
        }
    }

    /// <summary>Agrega una pieza y recalcula masa y etapas.</summary>
    public PartInstance AddPart(PartDefinition definition, double gridX, double gridY, int rotation = 0)
    {
        var part = new PartInstance(_nextPartId++, definition, gridX, gridY, rotation);
        _parts.Add(part);
        RecalculateStages();
        RecalculateMassProperties();
        return part;
    }

    /// <summary>Quita una pieza por identificador.</summary>
    public bool RemovePart(int partId)
    {
        var part = _parts.FirstOrDefault(p => p.Id == partId);
        if (part is null)
        {
            return false;
        }

        _parts.Remove(part);
        RecalculateStages();
        RecalculateMassProperties();
        return true;
    }

    /// <summary>Busca una pieza por identificador.</summary>
    public PartInstance? FindPart(int partId) => _parts.FirstOrDefault(p => p.Id == partId);

    /// <summary>
    /// Valida la estructura: piezas conectadas, sin solapamientos y con modulo
    /// de mando. Es lo que impide que el editor acepte naves imposibles.
    /// </summary>
    public StructureReport Validate() => PartStructure.Validate(_parts);

    /// <summary>
    /// Agrega una pieza y su reflejo respecto del eje vertical indicado, que es
    /// como se construye un cohete simetrico en el editor.
    /// Devuelve ambas piezas; si la pieza queda centrada en el eje, no se
    /// duplica y se devuelve dos veces la misma.
    /// </summary>
    public (PartInstance First, PartInstance Second) AddMirrored(
        PartDefinition definition,
        double gridX,
        double gridY,
        int rotation,
        double axisX)
    {
        var first = AddPart(definition, gridX, gridY, rotation);

        double width = rotation % 2 == 0 ? definition.Width : definition.Height;
        double mirroredX = 2.0 * axisX - gridX - width;

        if (System.Math.Abs(mirroredX - gridX) < 1e-9)
        {
            return (first, first);
        }

        var second = AddPart(definition, mirroredX, gridY, (4 - rotation) % 4);
        return (first, second);
    }

    /// <summary>
    /// Recalcula masa, centro de masa e inercia.
    /// La inercia usa el teorema de ejes paralelos con el momento de una placa
    /// rectangular, que es una buena aproximacion para piezas de rejilla.
    ///
    /// La inercia es la unica magnitud de la nave que se calcula sumando, y por
    /// eso la cota por pieza de <see cref="PartCell.ErrorOf"/> no la alcanza:
    /// esa regla acota cada termino y no la suma (item 603). El tope de la
    /// magnitud compuesta es <see cref="MaxInertia"/> y lo aplica
    /// <see cref="InertiaError"/> sobre el valor que esta funcion deja, en las
    /// dos puertas de carga. El calculo no suma trabajo: el tope se mira una vez
    /// sobre el resultado, no por pieza.
    /// </summary>
    public void RecalculateMassProperties()
    {
        double mass = 0;
        Vec2d weighted = Vec2d.Zero;

        foreach (var part in _parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            double m = part.CurrentMass;
            mass += m;
            weighted += part.LocalCenter * m;
        }

        if (mass <= 0)
        {
            CenterOfMass = Vec2d.Zero;
            Inertia = 0;
            return;
        }

        CenterOfMass = weighted / mass;

        double inertia = 0;
        foreach (var part in _parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            double m = part.CurrentMass;
            double w = part.Definition.Width;
            double h = part.Definition.Height;
            if (part.Rotation % 2 == 1)
            {
                (w, h) = (h, w);
            }

            // Momento propio de la placa + teorema de ejes paralelos.
            double own = m * (w * w + h * h) / 12.0;
            double distanceSqr = (part.LocalCenter - CenterOfMass).SqrMagnitude;
            inertia += own + m * distanceSqr;
        }

        // La inercia es otra magnitud que los terminos que la forman: la cota
        // por pieza del 597 admite un termino `m * d^2` de 1e308 y la suma de
        // dos de esos ya no es representable (item 603). El tope de la suma se
        // comprueba sobre este valor en <see cref="InertiaError"/>, que es la
        // regla que aplican las dos puertas de carga; aca no se recorta para
        // que el infinito no se disimule. El calculo no cuesta nada nuevo: no
        // hay recorrido ni comparacion por pieza, el tope se mira una vez.
        Inertia = System.Math.Max(inertia, 1e-6);
    }

    /// <summary>
    /// Recalcula las etapas. Se agrupan las piezas de abajo hacia arriba y cada
    /// separador cierra la etapa que tiene debajo, igual que en el juego.
    /// </summary>
    public void RecalculateStages()
    {
        _stages.Clear();

        var ordered = _parts
            .Where(p => p.Attached)
            .OrderBy(p => p.GridY)
            .ThenBy(p => p.GridX)
            .ToList();

        var current = new VesselStage(0);
        _stages.Add(current);

        foreach (var part in ordered)
        {
            part.StageIndex = current.Index;
            current.Parts.Add(part);

            if (part.Definition.IsDecoupler)
            {
                current = new VesselStage(current.Index + 1);
                _stages.Add(current);
            }
        }

        if (ActiveStageIndex >= _stages.Count)
        {
            ActiveStageIndex = System.Math.Max(0, _stages.Count - 1);
        }
    }

    /// <summary>
    /// Aplica el empuje de los motores al cuerpo rigido.
    /// El empuje va en la direccion del eje local +Y del motor, rotada por la
    /// orientacion de la nave y por la vectorizacion.
    ///
    /// El desvio de la tobera suma par en el mismo sentido que el eje de giro
    /// pedido: el piloto pide un giro, no un lado. Para un motor debajo del
    /// centro de masa la tobera se inclina hacia el lado del mando y la reaccion
    /// empuja la cola al lado contrario, que es el giro pedido; un motor arriba
    /// del centro de masa necesita el desvio opuesto. Un motor a la altura del
    /// centro de masa no tiene brazo con el que girar y no desvia.
    ///
    /// El booster solido queda fuera del acelerador y del combustible alcanzable:
    /// empuja su propio empuje completo mientras quema su propia carga, aunque el
    /// piloto tenga el acelerador en cero. El motor liquido conserva la regla de
    /// siempre.
    /// </summary>
    public void ApplyThrust(RigidBody2D body, double throttle, double turnAxis = 0.0)
        => ApplyThrust(body, throttle, turnAxis, respectPartRotation: false);

    // Activación explícita sólo desde pruebas; FlightSimulator y guardados
    // mantienen el contrato histórico. No cambia el modelo de cobertura.
    internal void ApplyThrust(RigidBody2D body, double throttle, double turnAxis, bool respectPartRotation)
    {
        // Sin control no hay orden que llegue a los motores: la nave es un
        // objeto a la deriva, aunque tenga combustible.
        if (!HasControl)
        {
            return;
        }

        bool reachableFuel = HasReachableFuel;

        foreach (var part in _parts)
        {
            if (!part.Attached || !part.IsEngine || !part.EngineOn)
            {
                continue;
            }

            if (part.StageIndex != ActiveStageIndex)
            {
                continue;
            }

            double thrust;
            // El editor gira hacia la izquierda en coordenadas de pantalla;
            // en el marco local (Y arriba) equivale a cuartos positivos.
            int quarter = respectPartRotation ? part.Rotation & 3 : 0;

            if (part.Definition.SolidFuel)
            {
                // El booster no vectoriza ni modula: su empuje es el declarado.
                part.GimbalAngle = 0;
                thrust = BoosterRules.Thrust(part);
            }
            else
            {
                if (throttle <= 0 || !reachableFuel)
                {
                    continue;
                }

                // Vectorizacion: el piloto inclina el empuje para girar la nave.
                // El angulo es el de la tobera, y la fuerza de reaccion sale al
                // lado contrario (ver `localAngle` mas abajo). Para que el par
                // sume en el sentido pedido, la tobera de un motor debajo del
                // centro de masa se inclina hacia el mando y la de uno arriba, al
                // reves: el signo del brazo decide el lado.
                if (part.Definition.HasGimbal && part.GimbalOn)
                {
                    // Proyección sobre el eje nominal del motor. El signo
                    // decide el lado del cardán que suma par al mando.
                    var arm = CenterOfMass - part.LocalCenter;
                    double projection = quarter switch
                    {
                        1 => -arm.X,
                        2 => -arm.Y,
                        3 => arm.X,
                        _ => arm.Y,
                    };
                    double lever = System.Math.Sign(projection);
                    part.GimbalAngle = MathUtil.Clamp(
                        turnAxis * lever * part.Definition.GimbalRange,
                        -part.Definition.GimbalRange,
                        part.Definition.GimbalRange);
                }
                else
                {
                    part.GimbalAngle = 0;
                }

                thrust = part.EffectiveThrust(throttle);
            }

            if (thrust <= 0)
            {
                continue;
            }

            // El empuje apunta hacia arriba en el marco local del motor. La
            // tobera inclinada hacia el lado del mando expulsa el gas hacia ese
            // lado, asi que la fuerza sobre la nave va al contrario: el angulo
            // del empuje es el de la tobera cambiado de signo.
            double localAngle = System.Math.PI / 2.0 - part.GimbalAngle;
            if (quarter != 0)
                localAngle += quarter * (System.Math.PI / 2.0);
            Vec2d direction = Vec2d.FromAngle(localAngle + body.Angle);
            Vec2d force = direction * (thrust * MathUtil.G0);

            Vec2d worldPosition = body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass);
            body.AddForceAtPosition(force, worldPosition);
        }
    }

    /// <summary>
    /// Aplica control de actitud por propulsores RCS.
    ///
    /// Sin propulsores no hay control: girar en el vacio no es gratis. A
    /// diferencia del motor, el RCS conserva la alimentacion por etapa: sus
    /// valvulas trabajan con los tanques de la etapa en vuelo, asi que vaciar
    /// el combustible de una etapa que todavia no se encendio no es una
    /// maniobra valida. Quedarse sin combustible en la etapa activa tambien
    /// deja la nave sin gobierno.
    /// Devuelve el combustible consumido.
    /// </summary>
    public double ApplyReactionControl(RigidBody2D body, double turnAxis, double authority, double deltaTime)
    {
        // Sin control las válvulas no abren: no se gasta propelente ni batería.
        if (!HasControl || turnAxis == 0 || authority <= 0 || deltaTime <= 0)
        {
            return 0.0;
        }

        double consumed = DrainReactionControl(System.Math.Abs(turnAxis), deltaTime, out _);
        if (consumed <= 0)
        {
            return 0.0;
        }

        // El torque se escala con la inercia para que el giro sea predecible.
        double torque = turnAxis * authority * body.Inertia;
        body.AddTorque(torque);

        return consumed;
    }

    /// <summary>
    /// Aplica empuje traslacional con los propulsores RCS.
    ///
    /// El RCS dla obra de referencia no solo gira la nave: el modulo tiene un
    /// eje direccional ademas del eje de giro, asi que las valvulas empujan en
    /// la direccion pedida. Aca la fuerza se aplica en el centro de masa, de
    /// modo que desplaza sin generar torque, y la autoridad escala el empuje
    /// igual que el giro escala el par.
    ///
    /// <paramref name="localAxis"/> es una direccion en el marco local de la
    /// nave; se normaliza, asi que su longitud no cambia la fuerza. El consumo
    /// de propelente y de bateria pasa por el mismo drenaje que el giro: sin
    /// mando, sin propulsores, sin combustible en la etapa activa o sin bateria
    /// no hay empuje.
    /// Devuelve el combustible consumido.
    /// </summary>
    public double ApplyReactionTranslation(RigidBody2D body, Vec2d localAxis, double authority, double deltaTime)
    {
        // Sin mando las valvulas no abren, igual que en el giro: el empuje no
        // puede mover una nave que no responde a los controles.
        if (!HasControl || authority <= 0 || deltaTime <= 0)
        {
            return 0.0;
        }

        // Una direccion nula (o no numerica) no abre ninguna valvula.
        double magnitude = localAxis.Magnitude;
        if (!(magnitude > 0))
        {
            return 0.0;
        }

        // El traslado usa la misma apertura de valvulas que el giro a fondo.
        double consumed = DrainReactionControl(1.0, deltaTime, out double ratedThrust);
        if (consumed <= 0)
        {
            return 0.0;
        }

        Vec2d direction = (localAxis / magnitude).Rotate(body.Angle);
        double thrust = ratedThrust * MathUtil.G0 * authority;

        // En el centro de masa: empuja sin girar la nave.
        body.AddForce(direction * thrust);

        return consumed;
    }

    /// <summary>
    /// Aplica la tracción de las ruedas al cuerpo rígido.
    ///
    /// La fuerza se suma al resto de las fuerzas del paso del simulador y se
    /// integra con ellas, así que la rueda no reemplaza a ningún motor: el
    /// empuje de los motores y el drenaje de combustible siguen exactamente
    /// igual. La dirección es la tangente del
    /// suelo en la posición del cuerpo (<c>onGround</c> es dato de quien conoce
    /// el contacto: el simulador, que lo tiene en <see cref="FlightMode.Landed"/>)
    /// y se aplica en el centro de masa, de modo que traslada sin girar la
    /// nave. No se modela la dirección de la rueda: una rueda no gira el
    /// vehículo, lo empuja a lo largo de la superficie.
    ///
    /// Diferencia con la referencia: allá <c>modulo de rueda</c> no consume nada y su
    /// fuerza depende del patinaje; acá la rueda es eléctrica, como el RCS, y
    /// gasta batería a ritmo fijo mientras tracciona. Sin batería con carga no
    /// hay tracción y el resultado lo informa en
    /// <see cref="TractionResult.Rejection"/>.
    ///
    /// La rueda no conoce la pendiente: sólo empuja sobre la tangente del punto
    /// de apoyo. Quien la hace costar cuesta arriba es el paso de rodadura del
    /// simulador, que suma la componente tangencial de la gravedad
    /// (<see cref="TractionRules.SlopeAcceleration"/>).
    ///
    /// La tracción es fricción, no un empuje fijo: el peso de la nave se reparte
    /// por igual entre las ruedas unidas y cada una empuja el coeficiente de
    /// fricción por la carga que le tocó
    /// (<see cref="TractionRules.WheelLoad"/>). De ahí salen dos consecuencias
    /// buscadas: la nave pesada arrastra más que la liviana con la misma rueda, y
    /// la misma nave rinde distinto en la Luna que en la Tierra, porque la carga
    /// es un peso y la gravedad local es parte del cálculo. El reparto por igual
    /// es una simplificación declarada: no se resuelve el equilibrio del vehículo
    /// contra el suelo, así que todas las ruedas cuentan lo mismo.
    /// </summary>
    /// <param name="body">Cuerpo rígido de la nave.</param>
    /// <param name="drive">Intensidad pedida, de -1 a 1. El signo elige el sentido.</param>
    /// <param name="onGround">Indica si la nave toca el suelo.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    /// <param name="gravityMagnitude">
    /// Gravedad local del cuerpo, en m/s^2. Entra en la carga que lleva cada
    /// rueda, así que el que conoce el cuerpo tiene que pasarla; sin cuerpo a
    /// mano se toma la gravedad estándar del núcleo, que es la que usa cualquier
    /// llamador que sólo quiera saber si la rueda empujaría.
    /// </param>
    public TractionResult ApplyTraction(
        RigidBody2D body,
        double drive,
        bool onGround,
        double deltaTime,
        double gravityMagnitude = MathUtil.G0)
    {
        ArgumentNullException.ThrowIfNull(body);

        // Sin control no hay orden que llegue a las ruedas, igual que a los
        // motores.
        if (!HasControl)
        {
            return new TractionResult(0.0, 0.0, "la nave no responde a los controles");
        }

        // Sin pedido, o sin tiempo que avanzar, no hay nada que hacer: no se
        // gasta energía por tener las ruedas puestas.
        if (!(deltaTime > 0) || !(System.Math.Abs(drive) > 0))
        {
            return new TractionResult(0.0, 0.0, null);
        }

        double intensity = MathUtil.Clamp01(System.Math.Abs(drive));

        // Primero cuentan las ruedas: la carga de cada una sale de repartir el
        // peso entre todas.
        int wheels = _parts.Count(p => p.Attached && TractionRules.IsWheel(p.Definition));

        if (wheels == 0)
        {
            return new TractionResult(0.0, 0.0, "la nave no tiene ruedas");
        }

        double load = TractionRules.WheelLoad(TotalMass, gravityMagnitude, wheels);
        double available = 0;

        foreach (var part in _parts)
        {
            if (!part.Attached || !TractionRules.IsWheel(part.Definition))
            {
                continue;
            }

            available += TractionRules.WheelThrust(part.Definition, onGround, load);
        }

        if (!(available > 0))
        {
            return new TractionResult(0.0, 0.0, "la rueda no toca el suelo");
        }

        double thrust = available * intensity;

        // La rueda es eléctrica: sin batería con carga no hay tracción. Se
        // comprueba antes de drenar para que un paso sin fuente no deje el
        // estado a medias.
        if (!(PowerStored > 0))
        {
            return new TractionResult(0.0, 0.0, "la rueda no tiene energía: no hay batería con carga");
        }

        double consumed = DrainPower(TractionRules.WheelPowerDraw * wheels * intensity * deltaTime);
        if (!(consumed > 0))
        {
            return new TractionResult(0.0, 0.0, "la rueda no tiene energía: no hay batería con carga");
        }

        Vec2d up = body.Position.Magnitude > 0 ? body.Position.Normalized : Vec2d.Up;
        Vec2d direction = drive > 0 ? up.Perpendicular : -up.Perpendicular;

        body.AddForce(direction * (thrust * MathUtil.G0));

        return new TractionResult(thrust, consumed, null);
    }

    /// <summary>
    /// Abre las valvulas del RCS: comprueba propulsores unidos y bateria, cobra
    /// la energia y drena el propelente de la etapa activa.
    ///
    /// Es el paso comun del giro y del traslado, para que las dos maniobras
    /// gasten exactamente lo mismo por el mismo tiempo de valvula abierta. La
    /// comprobacion de propulsores y bateria es una sola, en
    /// <see cref="ReactionControlRejection"/>.
    /// </summary>
    /// <param name="intensity">
    /// Apertura de valvula pedida, en valor absoluto. Se recorta a 1 para el
    /// consumo de propelente.
    /// </param>
    /// <param name="ratedThrust">
    /// Empuje nominal de los propulsores unidos, en toneladas-fuerza.
    /// </param>
    /// <returns>Combustible consumido, en toneladas.</returns>
    private double DrainReactionControl(double intensity, double deltaTime, out double ratedThrust)
    {
        // Una sola guarda para el giro y el traslado: si devuelve motivo, las
        // valvulas no abren y no se gasta ni bateria ni propelente.
        if (ReactionControlRejection(out double available, out ratedThrust) is not null)
        {
            return 0.0;
        }

        // El RCS es eléctrico: la apertura se cobra de la batería. La guarda ya
        // garantizó carga, y un cobro parcial no cierra las válvulas (la misma
        // regla que el propelente), así que el sobrante no se mira.
        DrainPower(intensity * deltaTime * 2.0);

        double required = available * System.Math.Min(intensity, 1.0) * deltaTime;
        double consumed = DrainTanks(required);

        return consumed > 0 ? consumed : 0.0;
    }

    /// <summary>
    /// Motivo por el que las valvulas del RCS no pueden abrir, o nulo cuando
    /// pueden. Es la unica comprobacion de propulsores y bateria del RCS: la
    /// usan el giro y el traslado, porque los dos abren valvulas por el mismo
    /// drenaje.
    ///
    /// Publica ademas el caudal y el empuje nominal de las valvulas unidas,
    /// porque la recorrida de piezas que decide el motivo es la que los mide:
    /// repetir la suma en el drenaje dejaria dos fuentes para el mismo dato.
    ///
    /// El motivo no sale al exterior: <see cref="ApplyReactionControl"/> y
    /// <see cref="ApplyReactionTranslation"/> devuelven el combustible
    /// consumido y el rechazo se lee como cero. El HUD arma su etiqueta con
    /// <see cref="PowerStored"/>.
    /// </summary>
    /// <param name="available">Caudal total de las valvulas unidas, en toneladas por segundo.</param>
    /// <param name="ratedThrust">Empuje nominal de los propulsores unidos, en toneladas-fuerza.</param>
    private string? ReactionControlRejection(out double available, out double ratedThrust)
    {
        available = 0.0;
        ratedThrust = 0.0;

        foreach (var part in _parts)
        {
            if (part.Attached && part.Definition.Category == PartCategory.Rcs)
            {
                available += part.Definition.MaxMassFlow;
                ratedThrust += part.Definition.Thrust;
            }
        }

        if (available <= 0)
        {
            return "la nave no tiene propulsores RCS";
        }

        // El RCS es eléctrico: sin batería no hay válvulas que abrir.
        if (!(PowerStored > 0))
        {
            return "el RCS no tiene energía: no hay batería con carga";
        }

        return null;
    }

    /// <summary>Indica si la nave tiene propulsores RCS unidos.</summary>
    public bool HasReactionControl
        => _parts.Any(p => p.Attached && p.Definition.Category == PartCategory.Rcs);

    /// <summary>Energía almacenada en las baterías unidas.</summary>
    public double PowerStored
    {
        get
        {
            double total = 0;
            foreach (var part in _parts)
            {
                if (part.Attached)
                {
                    total += part.Power;
                }
            }

            return total;
        }
    }

    /// <summary>Capacidad total de almacenamiento de la nave.</summary>
    public double PowerCapacity
        => _parts.Where(p => p.Attached).Sum(p => p.Definition.PowerStorage);

    /// <summary>Generación instantánea de las piezas unidas.</summary>
    public double PowerGeneration
        => _parts.Where(p => p.Attached).Sum(p => p.Definition.PowerGeneration);

    /// <summary>
    /// Avanza la carga eléctrica de un paso. La generación carga primero la
    /// pieza que almacena, y el consumo sale de ahí. Sin batería no hay dónde
    /// guardar, así que la energía se pierde: es lo que obliga a diseñar con
    /// baterías si se quiere usar RCS.
    /// </summary>
    public void UpdatePower(double deltaTime)
    {
        if (deltaTime <= 0)
        {
            return;
        }

        double generated = PowerGeneration * deltaTime;
        if (generated <= 0)
        {
            return;
        }

        foreach (var battery in _parts.Where(p => p.Attached && p.Definition.PowerStorage > 0))
        {
            double room = battery.Definition.PowerStorage - battery.Power;
            if (room <= 0)
            {
                continue;
            }

            double stored = System.Math.Min(room, generated);
            battery.Power += stored;
            generated -= stored;

            if (generated <= 0)
            {
                break;
            }
        }
    }

    /// <summary>Consume energía de las baterías. Devuelve lo efectivamente consumido.</summary>
    public double DrainPower(double amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        double consumed = 0;

        foreach (var battery in _parts.Where(p => p.Attached && p.Power > 0))
        {
            if (consumed >= amount)
            {
                break;
            }

            double take = System.Math.Min(battery.Power, amount - consumed);
            battery.Power -= take;
            consumed += take;
        }

        return consumed;
    }

    /// <summary>
    /// Drena combustible para el RCS, que se alimenta solo de la etapa activa.
    /// Devuelve lo efectivamente consumido.
    /// </summary>
    private double DrainTanks(double required) => DrainFuelTanks(required, activeStageOnly: true);

    /// <summary>
    /// Drena combustible de los tanques unidos a la nave, de abajo hacia arriba.
    ///
    /// La etapa es una preferencia de orden, no un candado: se vacia primero la
    /// etapa activa y, si no alcanza, se sigue con los tanques unidos de las
    /// demas etapas. Una pieza desprendida no entra en la lista porque perdio su
    /// conectividad con la nave.
    ///
    /// La tuberia no extiende ese alcance: la lista se arma con todo tanque
    /// unido, y lo que devuelve <see cref="FuelPipeRules.ReachableThroughPipes"/>
    /// (los tanques que el motor alcanza cruzando una tuberia) solo entra en el
    /// desempate de orden. Hoy la pieza reordena el drenaje y nada mas; hacerla
    /// obligatoria entre etapas es una decision de producto no tomada (TODO.md,
    /// item 52). El orden es etapa activa, no alcanzado por tuberia, alcanzado
    /// por tuberia y, dentro de cada grupo, de abajo hacia arriba. Sin tuberias
    /// en la nave la lista y el orden son los de siempre.
    /// Devuelve lo efectivamente consumido.
    /// </summary>
    /// <param name="required">Cantidad pedida, en toneladas.</param>
    /// <param name="activeStageOnly">
    /// Restringe el drenaje a los tanques de la etapa activa. Lo usa el RCS,
    /// que mantiene la regla por etapa a proposito y no toma de la tuberia:
    /// sus valvulas trabajan con los tanques de la etapa en vuelo.
    /// </param>
    private double DrainFuelTanks(double required, bool activeStageOnly)
    {
        if (required <= 0)
        {
            return 0.0;
        }

        // Sandbox: con el combustible infinito no se descuenta nada. Se devuelve
        // lo pedido y no cero, porque cero es "la nave se quedo seca" y el
        // llamador apaga los motores: el truco tiene que dejar el motor
        // encendido y el tanque lleno. Es el unico corte del efecto, y por eso
        // esta aca y no en cada consumidor: el RCS y los motores drenan por esta
        // misma funcion.
        if (Sandbox.InfiniteFuel)
        {
            return required;
        }

        double consumed = 0;

        // Tanques que la tuberia alcanza. Hoy no suman candidatos: el drenaje ya
        // los incluye por conectividad y este conjunto solo los manda al final
        // del orden.
        var viaPipe = new HashSet<int>();
        if (!activeStageOnly)
        {
            foreach (var engine in _parts.Where(p => p.Attached
                                                     && p.IsEngine
                                                     && !p.Definition.SolidFuel
                                                     && p.StageIndex == ActiveStageIndex))
            {
                foreach (var tank in FuelPipeRules.ReachableThroughPipes(this, engine))
                {
                    viaPipe.Add(tank.Id);
                }
            }
        }

        var tanks = _parts
            .Where(p => p.Attached
                        && !p.Definition.SolidFuel
                        && p.Amount(ResourceId.Fuel) > 0
                        && (!activeStageOnly || p.StageIndex == ActiveStageIndex))
            .OrderBy(p => p.StageIndex == ActiveStageIndex ? 0 : 1)
            .ThenBy(p => viaPipe.Contains(p.Id) ? 1 : 0)
            .ThenBy(p => p.GridY)
            .ToList();

        foreach (var tank in tanks)
        {
            if (consumed >= required)
            {
                break;
            }

            double available = tank.Amount(ResourceId.Fuel);
            double take = System.Math.Min(available, required - consumed);
            tank.SetAmount(ResourceId.Fuel, available - take);
            consumed += take;
        }

        if (consumed > 0)
        {
            RecalculateMassProperties();
        }

        return consumed;
    }

    /// <summary>
    /// Consume combustible segun el empuje aplicado en este paso.
    /// Devuelve la masa consumida.
    ///
    /// Los boosters solidos se avanzan aparte y primero: no esperan al
    /// acelerador ni al combustible de la nave, se queman a ritmo fijo desde la
    /// ignición y su carga no alimenta a los motores liquidos.
    /// </summary>
    public double ConsumeFuel(double throttle, double deltaTime)
    {
        if (deltaTime <= 0)
        {
            return 0.0;
        }

        double burnedSolid = AdvanceSolidBoosters(deltaTime);
        double required = throttle > 0 ? MassFlow * throttle * deltaTime : 0.0;
        if (required <= 0)
        {
            return burnedSolid;
        }

        // La etapa activa va primero y despues lo alcanzable del resto de la
        // nave: apilar tanques para un motor central ya no lo deja seco.
        double consumed = DrainFuelTanks(required, activeStageOnly: false);

        // Si no alcanzo ni con todo lo alcanzable, la nave se quedo seca: los
        // motores de la etapa activa se apagan solos, igual que en el juego de
        // referencia. Un booster solido no se apaga: se queda sin carga.
        if (consumed < required - 1e-12)
        {
            foreach (var part in _parts)
            {
                if (part.Attached
                    && part.IsEngine
                    && !part.Definition.SolidFuel
                    && part.StageIndex == ActiveStageIndex)
                {
                    part.EngineOn = false;
                }
            }
        }

        return consumed + burnedSolid;
    }

    /// <summary>
    /// Avanza la combustión de cada booster encendido. Devuelve la masa
    /// consumida, en toneladas.
    /// </summary>
    private double AdvanceSolidBoosters(double deltaTime)
    {
        double consumed = 0;

        foreach (var part in _parts)
        {
            if (part.Attached && part.Definition.SolidFuel)
            {
                consumed += BoosterRules.Consume(part, deltaTime);
            }
        }

        if (consumed > 0)
        {
            RecalculateMassProperties();
        }

        return consumed;
    }

    /// <summary>
    /// Mueve un recurso entre dos piezas de esta nave.
    ///
    /// No forma parte del bucle de simulación: una transferencia imposible no
    /// lanza una excepción, devuelve el motivo y no toca ninguna pieza. Hoy no
    /// lo llama el juego; la transferencia que el jugador dispara es la de
    /// <see cref="DockedTransfer"/>, entre dos naves atracadas. La cantidad se
    /// calcula antes de mutar, así el movimiento nunca supera lo disponible en
    /// el origen ni el espacio libre del destino, y la masa se recalcula una
    /// sola vez al final.
    /// </summary>
    /// <param name="sourcePartId">Pieza de la que sale el recurso.</param>
    /// <param name="targetPartId">Pieza que lo recibe.</param>
    /// <param name="resource">Recurso transferido.</param>
    /// <param name="amount">Cantidad pedida, en toneladas.</param>
    /// <returns>Lo movido y, si se rechazó, el motivo del rechazo.</returns>
    public TransferResult TransferBetweenTanks(
        int sourcePartId,
        int targetPartId,
        ResourceId resource,
        double amount)
    {
        // La comparación rechaza también NaN y valores negativos.
        if (!(amount > 0))
        {
            return new TransferResult(0.0, "La cantidad a transferir tiene que ser positiva.");
        }

        PartInstance? source = FindPart(sourcePartId);
        PartInstance? target = FindPart(targetPartId);

        if (source is null || target is null)
        {
            return new TransferResult(0.0, "Alguna de las piezas no existe en esta nave.");
        }

        if (source.Id == target.Id)
        {
            return new TransferResult(0.0, "El origen y el destino son la misma pieza.");
        }

        if (!source.Attached || !target.Attached)
        {
            return new TransferResult(0.0, "Las dos piezas tienen que estar unidas a la nave.");
        }

        if ((int)resource < 0 || (int)resource >= Resources.Count)
        {
            return new TransferResult(0.0, "El recurso indicado no existe.");
        }

        double available = source.Amount(resource);
        if (available <= 0)
        {
            return new TransferResult(0.0, "El origen no tiene ese recurso.");
        }

        double capacity = target.Definition.ResourceCapacity(resource);
        if (capacity <= 0)
        {
            return new TransferResult(0.0, "El destino no puede almacenar ese recurso.");
        }

        double stored = target.Amount(resource);
        double freeSpace = System.Math.Max(0.0, capacity - stored);
        if (freeSpace <= 0)
        {
            return new TransferResult(0.0, "El destino ya está lleno.");
        }

        // Se calcula primero y se muta después: no hay forma de mover de más.
        double moved = System.Math.Min(amount, System.Math.Min(available, freeSpace));

        source.SetAmount(resource, available - moved);
        target.SetAmount(resource, stored + moved);
        RecalculateMassProperties();

        return new TransferResult(moved, null);
    }

    /// <summary>
    /// Desprende una pieza y suelta lo que quede desconectado del modulo de
    /// mando.
    ///
    /// Es danio parcial, no destruccion: la pieza que cede la elige quien
    /// llama y la causa solo decide si el desprendimiento cuenta como perdida
    /// termica. Un reingreso se lleva la cola y la capsula sigue viva; un golpe
    /// moderado arranca lo que estaba en el camino y deja volar el resto. Solo
    /// se pierde la nave si el mando cede o si no queda nada unido.
    /// Devuelve las piezas desprendidas.
    /// </summary>
    public IReadOnlyList<PartInstance> TryDetach(PartInstance part, DetachCause cause)
    {
        var lost = new List<PartInstance>();

        if (part is null || !part.Attached)
        {
            return lost;
        }

        part.Attached = false;
        part.EngineOn = false;
        lost.Add(part);

        // Solo el calor alimenta la estadistica de la mision: un impacto no es
        // una quemadura y no debe inflar ese contador.
        bool thermal = cause == DetachCause.Overheat;
        if (thermal)
        {
            BurnedOffCount++;
        }

        var attached = _parts.Where(p => p.Attached).ToList();
        if (attached.Count == 0)
        {
            RecalculateMassProperties();
            return lost;
        }

        PartInstance? command = attached.FirstOrDefault(p => p.Definition.Category == PartCategory.Command);
        if (command is null)
        {
            // Sin mando no hay nave que rescatar: no se recorta nada mas.
            RecalculateMassProperties();
            return lost;
        }

        HashSet<int> keep = PartStructure.ConnectedTo(attached, command);

        foreach (var orphan in attached)
        {
            if (!keep.Contains(orphan.Id))
            {
                orphan.Attached = false;
                orphan.EngineOn = false;
                lost.Add(orphan);

                if (thermal)
                {
                    BurnedOffCount++;
                }
            }
        }

        EnsureActiveStageHasParts();
        RecalculateMassProperties();
        return lost;
    }

    /// <summary>
    /// Desprende una pieza por sobrecalentamiento. Es el camino termico de
    /// siempre: una envoltura de <see cref="TryDetach"/> con causa Overheat.
    /// </summary>
    public IReadOnlyList<PartInstance> BurnOff(PartInstance part)
        => TryDetach(part, DetachCause.Overheat);

    /// <summary>Piezas perdidas por sobrecalentamiento en toda la mision.</summary>
    public int BurnedOffCount { get; private set; }

    /// <summary>
    /// Avanza la etapa activa si quedo vacia tras perder piezas.
    ///
    /// Lo usan el desprendimiento por dano (<see cref="TryDetach"/>) y el
    /// aborto de lanzamiento (<see cref="AbortRules.Abort"/>), que vacian la
    /// etapa activa de golpe y dejarian el indice apuntando a piezas que ya no
    /// estan en la nave.
    /// </summary>
    internal void EnsureActiveStageHasParts()
    {
        while (ActiveStageIndex < _stages.Count
               && _stages[ActiveStageIndex].Parts.All(p => !p.Attached))
        {
            ActiveStageIndex++;
        }

        if (ActiveStageIndex >= _stages.Count)
        {
            ActiveStageIndex = System.Math.Max(0, _stages.Count - 1);
        }
    }

    /// <summary>
    /// Separa la etapa activa con un impulso real.
    ///
    /// El impulso del separador se aplica solo a la nave que queda: la etapa
    /// descartada conserva la velocidad que tenia y por eso la distancia entre
    /// las dos crece a la velocidad de separacion. La magnitud sale del
    /// separador de la etapa y el delta-v depende de las masas: descartar mucho
    /// peso empuja mas.
    /// </summary>
    public StageSeparation SeparateStage() => SeparateStage(igniteNextStage: true);

    /// <summary>Separa el mismo grupo físico con o sin encendido inmediato.</summary>
    public StageSeparation SeparateStage(bool igniteNextStage)
    {
        if (ActiveStageIndex >= _stages.Count)
        {
            return StageSeparation.None;
        }

        var stage = _stages[ActiveStageIndex];

        double separatedMass = stage.Parts.Where(p => p.Attached).Sum(p => p.CurrentMass);

        double separationSpeed = stage.Parts
            .Where(p => p.Attached && p.Definition.IsDecoupler)
            .Select(p => p.Definition.SeparationImpulse)
            .DefaultIfEmpty(0.0)
            .Max();

        var jettisoned = AdvanceStage(igniteNextStage);

        double remainingMass = TotalMass;
        double deltaV = remainingMass > 0 && separationSpeed > 0
            ? separatedMass / remainingMass * separationSpeed
            : 0.0;

        return new StageSeparation(jettisoned, separatedMass, remainingMass, separationSpeed, deltaV);
    }

    /// <summary>
    /// Descarta la etapa activa y deja encendidos los motores de la siguiente.
    ///
    /// El encendido automatico no tiene su propia regla: pasa por
    /// <see cref="SetEngines"/>, asi que un motor tapado por una pieza tampoco
    /// enciende al cambiar de etapa.
    /// </summary>
    public IReadOnlyList<PartInstance> AdvanceStage() => AdvanceStage(igniteNextStage: true);

    private IReadOnlyList<PartInstance> AdvanceStage(bool igniteNextStage)
    {
        if (ActiveStageIndex >= _stages.Count)
        {
            return Array.Empty<PartInstance>();
        }

        var stage = _stages[ActiveStageIndex];
        var jettisoned = new List<PartInstance>();

        foreach (var part in stage.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            part.Attached = false;
            part.EngineOn = false;
            jettisoned.Add(part);
        }

        stage.Jettisoned = true;
        ActiveStageIndex++;

        // Se encienden los motores de la nueva etapa para que el jugador no
        // tenga que hacerlo a mano despues de cada separacion. El encendido pasa
        // por SetEngines, el mismo camino que el mando manual: un motor tapado
        // por una pieza tampoco enciende al cambiar de etapa.
        if (igniteNextStage)
            SetEngines(true);

        RecalculateMassProperties();
        return jettisoned;
    }

    /// <summary>
    /// Enciende o apaga todos los motores de la etapa activa.
    ///
    /// Es el unico camino de encendido de la nave: lo usa el mando manual y lo
    /// usa <see cref="AdvanceStage"/> al activar la etapa siguiente, asi que la
    /// regla no se puede saltear cambiando de etapa.
    ///
    /// Un motor tapado por otra pieza no enciende: <see cref="CoverageRules"/>
    /// decide la cobertura y la pieza queda apagada aunque se pida encender. Si
    /// todos los motores de la etapa estan tapados, la nave no enciende
    /// ninguno; al quitar la tapa, la siguiente orden de encendido los prende.
    ///
    /// El booster solido rompe la simetria a proposito: encenderlo lo enciende
    /// para siempre y apagarlo no lo apaga. Pedir "motores apagados" deja el
    /// booster quemando su carga hasta el final; sólo el agotamiento lo detiene.
    /// </summary>
    public void SetEngines(bool on)
    {
        foreach (var part in _parts)
        {
            if (!part.Attached || !part.IsEngine || part.StageIndex != ActiveStageIndex)
            {
                continue;
            }

            if (part.Definition.SolidFuel)
            {
                if (on && !CoverageRules.IsCovered(this, part))
                {
                    BoosterRules.Ignite(part);
                }

                continue;
            }

            part.EngineOn = on && !CoverageRules.IsCovered(this, part);
        }
    }

    /// <summary>
    /// Despliega todos los paracaidas unidos.
    ///
    /// No valida ninguna condicion: despliega aunque la nave este en el vacio, a
    /// exceso de velocidad o destruida. Para eso esta
    /// <see cref="TryDeployParachutes(FlightSimulator, out string)"/>, que aplica
    /// <see cref="ParachuteRules"/>.
    /// </summary>
    public void DeployParachutes()
    {
        foreach (var part in _parts)
        {
            if (part.Attached && part.Definition.HasParachute)
            {
                part.ParachuteDeployed = true;
            }
        }
    }

    /// <summary>
    /// Despliega los paracaidas solo si se cumplen las reglas de vuelo
    /// (<see cref="ParachuteRules"/>): queda un paracaidas sin abrir, el cuerpo
    /// tiene aire suficiente, la velocidad relativa al aire es segura y la nave
    /// no esta destruida ni apoyada en el suelo.
    ///
    /// El vuelo aporta el contexto porque la atmosfera, la velocidad y el estado
    /// no son propiedades de la nave. Si alguna regla falla no se toca la nave.
    /// </summary>
    /// <param name="simulator">Vuelo en el que se intenta el despliegue.</param>
    /// <param name="reason">Motivo del rechazo; vacio si se desplego.</param>
    public bool TryDeployParachutes(FlightSimulator simulator, out string reason)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        ParachuteCheck check = ParachuteRules.CanDeploy(simulator);
        if (!check.CanDeploy)
        {
            reason = check.Reason;
            return false;
        }

        DeployParachutes();
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Restaura la etapa activa al cargar una partida. Se aplica despues de
    /// reconstruir las piezas, para que la agrupacion ya exista.
    /// </summary>
    public void RestoreActiveStage(int index)
    {
        if (index >= 0 && index < _stages.Count)
        {
            ActiveStageIndex = index;
        }
    }

    /// <summary>
    /// Reconstruye la lista de etapas a partir del indice de etapa de cada
    /// pieza. Es lo que se usa al cargar una partida: las etapas ya separadas
    /// siguen existiendo, marcadas como descartadas, para que el indice activo
    /// no se renumere.
    /// </summary>
    public void RebuildStagesFromParts()
    {
        _stages.Clear();

        int maxIndex = _parts.Count == 0 ? 0 : _parts.Max(p => p.StageIndex);
        for (int i = 0; i <= maxIndex; i++)
        {
            _stages.Add(new VesselStage(i));
        }

        foreach (var part in _parts)
        {
            if (part.StageIndex >= 0 && part.StageIndex < _stages.Count)
            {
                _stages[part.StageIndex].Parts.Add(part);
            }
        }

        foreach (var stage in _stages)
        {
            stage.Jettisoned = stage.Parts.All(p => !p.Attached);
        }
    }

    /// <summary>Crea una copia independiente de la nave.</summary>
    public Vessel Clone(string? name = null)
    {
        var clone = new Vessel(name ?? Name)
        {
            _nextPartId = _nextPartId,
            ActiveStageIndex = ActiveStageIndex,
            IsAnchored = IsAnchored,

            // Las casillas son estado de juego escrito sobre la nave, igual que el
            // anclaje: una copia conserva las reglas con las que vuela.
            Sandbox = Sandbox,
        };
        foreach (var part in _parts)
        {
            clone._parts.Add(part.Clone());
        }

        clone.RecalculateStages();
        clone.RecalculateMassProperties();
        return clone;
    }

    /// <summary>Indica si la nave lleva al menos un motor unido.</summary>
    public bool HasAttachedEngine => _parts.Any(p => p.Attached && p.IsEngine);

    /// <summary>Indica si queda combustible en alguna pieza unida a la nave.</summary>
    public bool HasFuel => _parts.Any(p => p.Attached && p.Fuel > 0);

    /// <summary>
    /// Verifica que la nave tenga al menos un motor y un tanque con combustible.
    ///
    /// Es la unica definicion de "vuela": el editor la usa para decir la verdad
    /// en el aviso de lanzamiento, y las dos mitades se consultan por separado
    /// (<see cref="HasAttachedEngine"/> y <see cref="HasFuel"/>) para poder
    /// nombrar lo que falta sin repetir la condicion.
    /// </summary>
    public bool IsFlyable => HasAttachedEngine && HasFuel;

    /// <summary>
    /// Indica si algun motor liquido unido se quedo sin combustible alcanzable.
    ///
    /// Es una consulta distinta de <see cref="IsFlyable"/> y no la reemplaza: la
    /// nave puede volar con el empuje de un booster solido mientras su motor
    /// liquido no tiene nada que quemar. Sirve para que el editor nombre ese
    /// motor seco sin convertir en "no vuela" un diseno que si despega.
    /// </summary>
    /// <remarks>
    /// El grano de un booster no cuenta como combustible del motor liquido: cada
    /// booster quema su propia carga y <see cref="HasReachableFuel"/> excluye
    /// <see cref="PartDefinition.SolidFuel"/>. Por eso un diseno con un motor
    /// liquido y un booster cargado no tiene liquido alcanzable: este aviso
    /// aparece, aunque <see cref="IsFlyable"/> siga diciendo que la nave vuela.
    /// </remarks>
    public bool HasDryLiquidEngine
        => _parts.Any(p => p.Attached && p.IsEngine && !p.Definition.SolidFuel)
           && !HasReachableFuel;

    public override string ToString()
        => $"{Name}: {_parts.Count(p => p.Attached)} piezas, {TotalMass:0.##} t, Δv {DeltaV:0} m/s";
}
