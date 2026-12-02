using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Reglas de la superficie de control aerodinámica (la aleta).
///
/// Regla de referencia: <c>modulo de superficie de control</c>
/// . Lo que ese módulo
/// dice, y que acá manda:
///
/// - <b>El par depende de la densidad y del cuadrado de la velocidad.</b> En
///   <c>Update</c> toma la densidad atmosférica de la altura
///   (<c>location.planet.GetAtmosphericDensity(location.Height)</c>, línea 44)
///   y la velocidad de la nave (<c>location.velocity.magnitude</c>, línea 45), y
///   escribe <c>torqueModule.torque.Value = coefficient * num * num2 * num2</c>
///   (línea 46). El coeficiente sale del prefab y el referencia no trae el número.
/// - <b>El ángulo lo manda el eje de giro.</b> El mismo <c>Update</c> lleva
///   <c>moveModule.time</c> hacia <c>turnAxis</c> (): la aleta se
///   deflecta con el mismo eje que el piloto usa para girar. El par que aplica
///   <c>Rocket.ApplyTorque</c> se multiplica por ese eje
///   (), así que la
///   intensidad sigue al pedido y no hay un interruptor todo-o-nada.
/// - <b>Sin aire no hay par.</b> Donde la densidad es cero el producto es cero
///   y la aleta no hace nada.
/// - <b>La referencia no desplaza el centro de presión.</b> El par es un valor
///   puro (<c>modulo de par.torque</c>, )
///   que se suma con los demás módulos de par y se aplica como cambio de
///   velocidad angular; no hay fuerza aplicada en un punto ni brazo calculado
///   desde el centro de masa. El coeficiente del prefab ya empaqueta el área y
///   el brazo.
///
/// Fórmula propia, con motivo. La forma es la de la referencia, ya en las unidades
/// del dominio:
///
/// <code>
/// par[kN·m] = Σ_aletas 0,5 · C_L · ancho[m] · alto[m] · brazo[m]
///             · densidad[t/m³] · v²[m²/s²] · eje
/// </code>
///
/// <c>densidad · v²</c> es la presión dinámica en kN/m² (la densidad del juego
/// está en t/m³), el área de la aleta sale de su tamaño de reja y el brazo es
/// una constante declarada (<see cref="PressureArm"/>), no la distancia real
/// desde el centro de masa. El
/// resultado es un par en kN·m, que es lo que espera
/// <see cref="Ors.Core.Physics.RigidBody2D"/>: al dividirlo por la inercia
/// (t·m²) da una aceleración angular en 1/s².
///
/// Diferencias declaradas con la referencia:
///
/// - El <c>coefficient</c> del prefab no está en el referencia, así que acá el
///   coeficiente se deriva del área de la pieza con <see cref="LiftCoefficient"/>
///   y <see cref="PressureArm"/> declarados.
/// - La referencia recorta el par de las naves de más de 200 t con
///   <c>masa^0,35</c>; acá no se recorta: la inercia ya reparte el efecto y un
///   recorte por masa sería una segunda perilla sobre lo mismo.
/// - La referencia usa la aleta también para frenar el giro cuando el eje está en
///   cero (<c>Rocket.GetTurnAxis</c> con <c>useStopRotation</c>); acá el eje en
///   cero no genera par, que es la aceptación del requisito.
/// - La referencia enciende y apaga la aleta con el interruptor <c>activated</c>
///   de cada pieza; acá no existe ese interruptor y la aleta actúa siempre que
///   la nave tenga control.
/// </summary>
public static class ControlSurfaceRules
{
    /// <summary>
    /// Prefijo de los identificadores de aleta del catálogo. Se reconoce por
    /// categoría y por id porque <see cref="PartDefinition"/> no declara un
    /// campo propio para marcarla, igual que la rueda
    /// (<see cref="TractionRules"/>) y el globo (<see cref="BalloonRules"/>).
    /// </summary>
    public const string IdPrefix = "fin_";

    /// <summary>
    /// Densidad mínima del aire para que la aleta genere par, en t/m³. Es el
    /// mismo umbral que usan el globo y el paracaídas: por debajo el aire es
    /// prácticamente vacío y no hay fuerza observable.
    /// </summary>
    public const double MinDensity = 1e-5;

    /// <summary>
    /// Velocidad mínima relativa al cuerpo para que la aleta muerda el aire, en
    /// m/s. En reposo no hay ángulo de ataque efectivo y el producto v² se
    /// apagaría solo; el umbral corta antes de evaluar el par con una velocidad
    /// que no describe vuelo.
    /// </summary>
    public const double MinSpeed = 0.1;

    /// <summary>
    /// Coeficiente de sustentación de la aleta. Es ELECCIÓN DECLARADA: el
    /// prefab de la referencia no trae el valor y el referencia no lo incluye. 0,5 es
    /// el de una placa plana delgada en régimen subsónico, el caso de una aleta
    /// de cohete.
    /// </summary>
    public const double LiftCoefficient = 0.5;

    /// <summary>
    /// Brazo declarado, en metros. Es ELECCIÓN DECLARADA: no se mide desde el
    /// centro de masa hasta el centro de presión; la referencia tampoco calcula
    /// ese brazo porque el coeficiente del prefab ya lo empaqueta. Se toma el
    /// alto de la aleta pequeña (2 m) como orden de magnitud de una aleta
    /// montada al costado del tanque, sin depender de dónde la colocó el
    /// jugador.
    /// </summary>
    public const double PressureArm = 2.0;

    /// <summary>
    /// Indica si la definición es una superficie de control: categoría
    /// aerodinámica y prefijo de id. Un id con el prefijo en otra categoría no
    /// es una aleta y no se toma como tal.
    /// </summary>
    public static bool IsControlSurface(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Aerodynamic
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Coeficiente de par de la pieza, en kN·m por unidad de presión dinámica:
    /// <c>0,5 · C_L · ancho · alto · brazo</c>. Es cero para una pieza que no
    /// es superficie de control.
    /// </summary>
    public static double TorqueCoefficient(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!IsControlSurface(definition))
        {
            return 0.0;
        }

        double area = System.Math.Max(0.0, definition.Width)
                      * System.Math.Max(0.0, definition.Height);
        double coefficient = 0.5 * LiftCoefficient * area * PressureArm;
        return MathUtil.IsFinite(coefficient) ? coefficient : 0.0;
    }

    /// <summary>
    /// Par que aporta una sola aleta, en kN·m, con la densidad y la velocidad
    /// dadas:
    /// <c>coeficiente · densidad · v² · eje</c>. Cero sin densidad, en reposo,
    /// con el eje en cero o si los datos no son utilizables.
    /// </summary>
    /// <param name="definition">Definición de la pieza.</param>
    /// <param name="airDensity">Densidad del aire en la posición de la nave, en t/m³.</param>
    /// <param name="speed">Velocidad de la nave relativa al cuerpo, en m/s.</param>
    /// <param name="turnAxis">Eje de giro pedido, de -1 a 1. El signo elige el sentido y el valor absoluto la intensidad.</param>
    public static double Torque(
        PartDefinition definition,
        double airDensity,
        double speed,
        double turnAxis)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!IsControlSurface(definition)
            || !(airDensity > MinDensity)
            || !(speed > MinSpeed)
            || !(System.Math.Abs(turnAxis) > 0.0)
            || !MathUtil.IsFinite(airDensity)
            || !MathUtil.IsFinite(speed)
            || !MathUtil.IsFinite(turnAxis))
        {
            return 0.0;
        }

        double axis = System.Math.Clamp(turnAxis, -1.0, 1.0);
        double torque = TorqueCoefficient(definition) * airDensity * speed * speed * axis;
        return MathUtil.IsFinite(torque) ? torque : 0.0;
    }

    /// <summary>
    /// Par total de todas las aletas unidas de la nave, en kN·m.
    ///
    /// Sin control la aleta no se deflecta y devuelve cero, igual que los
    /// motores y el RCS: la nave sin gobierno es un objeto a la deriva. Sin
    /// densidad, en reposo o con el eje en cero también devuelve cero.
    /// </summary>
    /// <param name="vessel">Nave que lleva las aletas.</param>
    /// <param name="airDensity">Densidad del aire en la posición de la nave, en t/m³.</param>
    /// <param name="speed">Velocidad de la nave relativa al cuerpo, en m/s.</param>
    /// <param name="turnAxis">Eje de giro pedido, de -1 a 1.</param>
    public static double Torque(Vessel vessel, double airDensity, double speed, double turnAxis)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!vessel.HasControl)
        {
            return 0.0;
        }

        double total = 0.0;
        foreach (PartInstance part in vessel.Parts)
        {
            if (!part.Attached || !IsControlSurface(part.Definition))
            {
                continue;
            }

            total += Torque(part.Definition, airDensity, speed, turnAxis);
        }

        return MathUtil.IsFinite(total) ? total : 0.0;
    }
}
