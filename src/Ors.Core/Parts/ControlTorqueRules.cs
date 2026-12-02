using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Par de control que aporta la propia pieza de mando.
///
/// En la obra de referencia el par no sale de un propulsor: lo declara la
/// pieza. <c>modulo de par</c> tiene tres miembros
/// (<c>enabled</c>, <c>torque</c> y la bandera de descripción del menú);
/// <c>Rocket.GetTorque</c> recorre los módulos de la nave, suma el
/// <c>torque</c> de los habilitados y <c>Rocket.ApplyTorque</c> lo aplica como
/// cambio directo de velocidad angular, normalizado por la masa. No consulta
/// el motor encendido, ni el combustible, ni la batería, ni el tope de la
/// pieza: sólo el eje que pide el piloto. Por eso una nave sin RCS, con el
/// motor apagado y sin aire se orienta igual, y en la referencia se frena sola
/// cuando el eje vuelve a cero.
///
/// Qué piezas lo llevan en la referencia
/// «Módulos»): la cápsula (#712, #715, #853), el lander can (#717), el asiento
/// (#718), la sonda (#713) y los cinco motores líquidos del catálogo (#225
/// Kolibri, #155 Hawk, #224 Valiant, #198 Frontier, #165 Titan). No lo lleva
/// el propulsor RCS (#783: da su par por <c>RcsModule</c>), ni el booster
/// sólido, ni los motores de la referencia que este catálogo no tiene (el A-7
/// #574 y el iónico #951 no montan el módulo).
///
/// La correspondencia en ORS es por categoría —mando y motor líquido—, que es
/// la misma forma con la que <see cref="ControlSurfaceRules.IsControlSurface"/>
/// y <c>AbortRules.IsEscapeSystem</c> reconocen su pieza. Así una pieza nueva
/// del catálogo no hereda el par sin que alguien lo escriba.
///
/// DECISIÓN DECLARADA, magnitud. En la referencia no publica el número: el campo
/// <c>torque</c> del módulo es un <c>Composed_Float</c> serializado en el
/// prefab y <c>
/// ISP, combustible y tolerancias. Las dos constantes de abajo son una
/// elección, no una paridad. Se expresan en rad/s² —la unidad de la autoridad
/// del RCS, 2,5 rad/s²— porque la referencia también normaliza por masa
/// (<c>torque / masa · dt</c>, que es una aceleración angular): así una misma
/// nave gira a la misma tasa con la misma pieza, sin importar cuánto pesa.
///
/// DECISIÓN DECLARADA, alcance. La referencia recorta el par cuando la nave pasa
/// de 200 t (<c>torque / (masa / 200)^0,35</c>) y frena el giro solo cuando el
/// eje está en cero. Acá no se recorta ni se frena: la nave pesada pierde la
/// maniobra por su propia inercia y no por una constante escondida, y frenar
/// sigue siendo trabajo del piloto. Tampoco se aplica sin mando: una nave sin
/// tripulación ni sonda no responde, igual que el empuje y el RCS.
/// </summary>
public static class ControlTorqueRules
{
    /// <summary>
    /// Aceleración angular que aporta una pieza de mando —cápsula, lander can,
    /// asiento o sonda— con el eje a fondo, en rad/s². Un cuarto de la
    /// autoridad del RCS: alcanza para orientar la nave inicial en el vacío y
    /// deja al RCS como la fuente fuerte. Decisión declarada.
    /// </summary>
    public const double CommandAuthority = 0.6;

    /// <summary>
    /// Aceleración angular que aporta un motor líquido con el eje a fondo, en
    /// rad/s². Es menor que la de la pieza de mando porque el motor ya gira la
    /// nave con el cardán mientras quema: acá se suma el gobierno que el
    /// original le da a la tobera aunque no haya empuje. Decisión declarada.
    /// </summary>
    public const double EngineAuthority = 0.15;

    /// <summary>
    /// Indica si la pieza declara par de control. Un booster sólido no lo hace
    /// aunque sea motor: su tobera no se mueve.
    /// </summary>
    public static bool HasControlTorque(PartDefinition definition)
        => Authority(definition) > 0.0;

    /// <summary>
    /// Aceleración angular de una pieza con el eje a fondo, en rad/s². Cero en
    /// las piezas que no declaran par de control.
    /// </summary>
    public static double Authority(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (definition.Category == PartCategory.Command)
        {
            return CommandAuthority;
        }

        if (definition.Category == PartCategory.Engine && !definition.SolidFuel)
        {
            return EngineAuthority;
        }

        return 0.0;
    }

    /// <summary>
    /// Aceleración angular de la nave: la suma de las piezas unidas que
    /// declaran par, en rad/s². Una pieza desprendida no cuenta.
    /// </summary>
    public static double Authority(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        double total = 0.0;
        foreach (PartInstance part in vessel.Parts)
        {
            if (part.Attached)
            {
                total += Authority(part.Definition);
            }
        }

        return MathUtil.IsFinite(total) ? total : 0.0;
    }

    /// <summary>
    /// Par que las piezas de mando aplican al cuerpo en un paso, en la unidad
    /// del par del motor (kN·m). Es la autoridad de las piezas por la inercia
    /// del cuerpo, para que el cambio de velocidad angular del paso sea la
    /// autoridad por <paramref name="turnAxis"/> por el tiempo, sin importar
    /// cuánto pesa la nave.
    /// </summary>
    /// <param name="vessel">Nave que pide el giro.</param>
    /// <param name="inertia">Inercia del cuerpo rígido, en t·m².</param>
    /// <param name="turnAxis">Eje de giro pedido, de -1 a 1.</param>
    public static double Torque(Vessel vessel, double inertia, double turnAxis)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!vessel.HasControl
            || !(System.Math.Abs(turnAxis) > 0.0)
            || !(inertia > 0.0)
            || !MathUtil.IsFinite(turnAxis)
            || !MathUtil.IsFinite(inertia))
        {
            return 0.0;
        }

        double authority = Authority(vessel);
        if (!(authority > 0.0))
        {
            return 0.0;
        }

        double axis = MathUtil.Clamp(turnAxis, -1.0, 1.0);
        double torque = axis * authority * inertia;
        return MathUtil.IsFinite(torque) ? torque : 0.0;
    }
}
