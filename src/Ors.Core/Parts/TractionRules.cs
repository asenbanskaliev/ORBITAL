using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Reglas de la rueda y de la rodadura sobre la superficie.
///
/// Regla de referencia: <c>modulo de rueda</c> (la referencia de ingeniería
/// inversa en ). Lo que ese módulo
/// dice, y que acá manda:
///
/// - <b>Sólo tracciona con contacto.</b> Toda la fuerza vive dentro de
///   <c>OnCollisionStay2D</c>: el módulo toma el contacto
///   (<c>collision.contacts[0]</c>), calcula la tangente con
///   <c>Quaternion.Euler(0,0,-90) * normal</c> y aplica el empuje contra la
///   velocidad relativa. Sin un contacto no se ejecuta nada, así que una rueda
///   en el aire no empuja.
/// - <b>La tracción es un coeficiente, no un empuje fijo.</b> La fuerza es
///   <c>velocidad_relativa * traction * num2</c>, con
///   <c>num2 = 0,1 * gravedad_del_planeta</c> recortado por
///   <c>traction / masa * dt * 10</c> para no desestabilizar el integrador. Es
///   un modelo de fricción: cuanto más patina la rueda, más empuja.
/// - <b>No consume nada.</b> El módulo no toca <c>modulo de recurso</c> ni
///   batería; <c>power</c> es la tasa con la que el eje cambia su velocidad
///   angular y <c>maxAngularVelocity</c> el tope de esa velocidad, no potencia
///   eléctrica. El giro lo pide <c>Rocket</c> por el eje
///   <c>INJ_TurnAxisWheels</c> y se habilita con el interruptor <c>on</c>.
///
/// Diferencia con la referencia: acá la rueda es eléctrica, igual que el RCS de
/// este núcleo (<see cref="Vessel.ApplyReactionControl"/>), así que además del
/// contacto hace falta batería con carga y el gasto es fijo por segundo. No
/// hay eje angular ni patinaje: la rueda entrega una tracción disponible y el
/// piloto la pide con una intensidad de -1 a 1. Es más simple y suficiente para
/// el comportamiento observable, que es moverse sobre el suelo.
///
/// La tracción disponible es fricción, no un empuje fijo: el coeficiente de la
/// rueda por la carga que lleva encima (<see cref="WheelLoad"/>). Por eso una
/// nave pesada arrastra más que una liviana con la misma rueda, y la misma rueda
/// rinde menos donde la gravedad es menor. Sin ruedas unidas, o con la rueda
/// desprendida, no hay tracción que repartir.
///
/// Unidades: tracción en toneladas-fuerza (kN = tf × 9,8), energía en las
/// mismas unidades que la batería del catálogo.
/// </summary>
public static class TractionRules
{
    /// <summary>
    /// Prefijo de los identificadores de rueda del catálogo. La pieza se
    /// reconoce por su id porque <see cref="PartDefinition"/> no declara hoy un
    /// campo propio para marcarla: el id es el dato que viaja al archivo de
    /// piezas y al guardado sin agregar formato.
    /// </summary>
    public const string IdPrefix = "wheel_";

    /// <summary>
    /// Coeficiente de fricción de la rueda: qué fracción de la carga que apoya
    /// sobre ella puede convertir en empuje.
    ///
    /// Es ELECCIÓN DECLARADA: el referencia no trae el valor de <c>traction</c>
    /// porque el módulo de la referencia lo recibe del prefab y no hay tabla en
    ///
    /// asfalto seco: la rueda empuja, como mucho, lo que pesa lo que lleva
    /// encima.
    ///
    /// La tracción NO es un número fijo: sale de este coeficiente por la carga
    /// de la rueda (<see cref="WheelLoad"/>). Con 1,0, un vehículo cuyo peso lo
    /// lleva entero su propia rueda tracciona justo el peso de la rueda del
    /// catálogo (0,5 t), que es el número fijo que declaraba la versión anterior
    /// de esta regla.
    /// </summary>
    public const double FrictionCoefficient = 1.0;

    /// <summary>
    /// Masa de la rueda del catálogo (<c>wheel_1x1</c>), en toneladas: la carga
    /// que apoya una rueda que sólo carga su propio peso.
    ///
    /// La tracción real de una nave NO se calcula con este valor: sale del
    /// coeficiente por la carga repartida entre las ruedas
    /// (<see cref="WheelLoad"/>). Esta constante queda como el caso de
    /// referencia de la rueda sola, que las pruebas usan para fijar la magnitud
    /// y para distinguirla de la tracción repartida de la producción.
    /// </summary>
    public const double WheelMass = 0.5;

    /// <summary>
    /// Energía que gasta una rueda por segundo de tracción, en unidades.
    ///
    /// Es ELECCIÓN DECLARADA: la referencia no consume nada, así que no hay dato
    /// que copiar. Se toma la mitad del consumo del RCS (2 unidades por
    /// segundo), de modo que una batería de 120 unidades mueve una rueda
    /// durante dos minutos.
    /// </summary>
    public const double WheelPowerDraw = 1.0;

    /// <summary>
    /// Velocidad máxima de rodadura, en m/s.
    ///
    /// Es ELECCIÓN DECLARADA: la referencia limita el giro con
    /// <c>maxAngularVelocity</c> (y la velocidad de avance sale de
    /// <c>maxAngularVelocity * wheelSize</c>), pero el valor vive en el prefab y
    /// no está en el referencia. Se toma 20 m/s, unos 72 km/h, que es el tope
    /// razonable para un vehículo de exploración y evita que una rueda acelere
    /// hasta la velocidad orbital.
    /// </summary>
    public const double MaxRollingSpeed = 20.0;

    /// <summary>
    /// Desaceleración de la rueda cuando no está empujando, en m/s^2.
    ///
    /// Es ELECCIÓN DECLARADA: modela la resistencia a la rodadura, que el
    /// original resuelve con la misma fricción contra el suelo que usa para
    /// traccionar. Sin esto, una rueda suelta dejaría la nave deslizando para
    /// siempre; con esto se detiene en unos segundos, como un vehículo real.
    ///
    /// Además de la resistencia, este número es el TOPE de la rueda quieta: es
    /// la aceleración que el freno de la rueda puede sostener con el mando en
    /// cero. Una nave estacionada sólo se desliza si la componente tangencial de
    /// la gravedad le gana, y eso pide una pendiente de
    /// <c>2,0 / g</c> (unos 11,5° en un cuerpo de 1 g). Las lomas del sistema por
    /// defecto sí superan ese ángulo en los cuerpos chicos (hasta 49,9° en el
    /// asteroide cercano), pero su gravedad es ínfima: la componente tangencial
    /// no llega a 0,03 m/s² contra los 2,0 del freno, así que un vehículo
    /// aparcado no se va solo. Una ladera de un cuerpo con gravedad real sí lo
    /// baja.
    /// </summary>
    public const double RollingBrake = 2.0;

    /// <summary>
    /// Aceleración tangencial que la gravedad imprime a una nave apoyada en una
    /// pendiente, en m/s^2, con signo.
    ///
    /// La gravedad tira hacia el centro del cuerpo y en una cuesta esa dirección
    /// no es perpendicular al suelo: la parte que la superficie no absorbe
    /// empuja a la nave pendiente abajo. Es lo que la rueda tiene que vencer
    /// para subir y lo que hace que una cuesta demasiado empinada baje la nave
    /// aunque nadie pida tracción.
    ///
    /// El signo es el de la tangente positiva en la posición del cuerpo (el
    /// mismo sentido en el que empuja la rueda con pedido positivo), de modo que
    /// un valor positivo ayuda a la rodada y uno negativo la frena: cuesta
    /// arriba siempre da negativo.
    /// </summary>
    /// <param name="slope">
    /// Pendiente del suelo como tangente del ángulo: la altura ganada por metro
    /// de arco, la que da <c>TerrainGenerator.SlopeAtAngle</c>. Positiva es
    /// cuesta arriba en el sentido de la tangente positiva.
    /// </param>
    /// <param name="gravityMagnitude">Gravedad local, en m/s^2.</param>
    public static double SlopeAcceleration(double slope, double gravityMagnitude)
    {
        // sen(atan(pendiente)) escrito sin pasar por la arcotangente.
        double sine = slope / System.Math.Sqrt(1.0 + slope * slope);
        return -gravityMagnitude * sine;
    }

    /// <summary>Indica si la definición es una rueda.</summary>
    /// <remarks>
    /// Se exige además la categoría <see cref="PartCategory.Structural"/>: un
    /// id que empiece con el prefijo en otra categoría no es una pieza de
    /// estructura y no se toma por rueda.
    /// </remarks>
    public static bool IsWheel(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Structural
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Carga que le toca a cada rueda unida, en toneladas-fuerza: el peso de la
    /// nave repartido por igual entre las ruedas.
    ///
    /// El reparto por igual es una SIMPLIFICACIÓN DECLARADA: no se mira dónde
    /// está cada rueda ni qué parte del peso soporta de verdad, que exigiría
    /// resolver el equilibrio del vehículo contra el suelo. Una nave con dos
    /// ruedas de un lado y una del otro cuenta tres cargas iguales, aunque en la
    /// realidad la de la pata sola cargue más. Alcanza para lo observable: la
    /// nave pesada arrastra más y la misma rueda rinde distinto donde la
    /// gravedad es distinta.
    /// </summary>
    /// <param name="totalMass">Masa de la nave con todo lo que lleva, en toneladas.</param>
    /// <param name="gravityMagnitude">Gravedad local del cuerpo, en m/s^2.</param>
    /// <param name="wheels">Ruedas unidas de la nave.</param>
    public static double WheelLoad(double totalMass, double gravityMagnitude, int wheels)
    {
        if (wheels <= 0 || !(totalMass > 0) || !(gravityMagnitude > 0))
        {
            return 0.0;
        }

        // El peso en toneladas-fuerza: masa por gravedad local, medido contra la
        // gravedad estándar con la que el núcleo cuenta las toneladas-fuerza.
        return totalMass * gravityMagnitude / MathUtil.G0 / wheels;
    }

    /// <summary>
    /// Fuerza de tracción que una rueda pone a disposición, en
    /// toneladas-fuerza: la fricción de la rueda contra el suelo, o sea el
    /// coeficiente por la carga que lleva.
    ///
    /// Sin contacto con el suelo devuelve cero: es la regla de la referencia, que
    /// sólo empuja dentro de <c>OnCollisionStay2D</c>. La intensidad que pide
    /// el piloto la aplica <see cref="Vessel.ApplyTraction"/>.
    /// </summary>
    /// <param name="definition">Definición de la pieza.</param>
    /// <param name="onGround">Indica si la rueda toca el suelo.</param>
    /// <param name="wheelLoad">Carga de la rueda, en toneladas-fuerza.</param>
    public static double WheelThrust(PartDefinition definition, bool onGround, double wheelLoad)
        => onGround && IsWheel(definition)
            ? FrictionCoefficient * System.Math.Max(wheelLoad, 0.0)
            : 0.0;
}
