using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>Resultado del calculo de arrastre atmosferico en un paso.</summary>
public readonly struct DragResult
{
    public readonly Vec2d Force;
    public readonly double DynamicPressure;

    public DragResult(Vec2d force, double dynamicPressure)
    {
        Force = force;
        DynamicPressure = dynamicPressure;
    }

    public static readonly DragResult None = new(Vec2d.Zero, 0);
}

/// <summary>
/// Modelo de arrastre y calentamiento atmosferico.
///
/// La fuerza sigue la forma dla obra de referencia:
///   F = 1.5 * area * v^2 * densidad
/// aplicada en contra del vector velocidad. El factor 1.5 y la forma cuadratica
/// son los que producen velocidades terminales de unos 200 m/s con la nave
/// cerrada y de 5.6 m/s con 4 t y el paracaidas desplegado, que es la cifra del
/// original.
/// </summary>
public static class DragModel
{
    /// <summary>Constante de arrastre del modelo.</summary>
    public const double DragConstant = 1.5;

    /// <summary>
    /// Valor de la curva de arrastre de la referencia en apertura total, por
    /// campana. La referencia suma `v^2 * curva(estado) * densidad` a la fuerza
    /// del casco, con la curva (0,0) (1,25) (2,250): 250 en apertura total.
    /// </summary>
    private const double ParachuteCurveFullOpen = 250.0;

    /// <summary>
    /// Area de catalogo de una campana, en m^2 (`parachute_2x1`). La curva del
    /// original es por campana, no por m^2; este es el area con la que el
    /// catalogo representa una campana.
    /// </summary>
    private const double ReferenceParachuteArea = 6.0;

    /// <summary>
    /// Factor entre el area de catalogo de una campana y el area frontal
    /// equivalente bajo el modelo de la referencia: 250 / 1.5 / 6 = 27.78.
    ///
    /// Una campana de 6 m^2 con la curva en 250 aporta lo mismo que
    /// 250/1.5 = 166.67 m^2 en la forma `1.5 * A * v^2 * densidad` que usa este
    /// modelo. Con 4 t en la superficie de la Tierra el descenso queda en
    /// `sqrt(4*9.8 / (250*0.005))` = 5.6 m/s, el de la referencia. El valor anterior,
    /// 12.0, daba 72 m^2 y 8.52 m/s: frenaba 2.3 veces menos.
    ///
    /// El area escala linealmente con los m^2 de la pieza; la referencia escala por
    /// campana, asi que dos campanas de 3 m^2 no frenan igual que una de 6 en un
    /// modelo ni en el otro. Con las piezas actuales del catalogo, todas de 6 m^2,
    /// las dos cuentas coinciden.
    /// </summary>
    public const double ParachuteAreaFactor =
        ParachuteCurveFullOpen / DragConstant / ReferenceParachuteArea;

    /// <summary>
    /// Calcula el arrastre para un cuerpo en un punto de la atmosfera.
    /// </summary>
    /// <param name="velocity">Velocidad relativa a la atmosfera.</param>
    /// <param name="density">Densidad del aire en ese punto.</param>
    /// <param name="area">Area frontal efectiva, en m^2.</param>
    /// <param name="parachuteArea">Area de paracaidas desplegado, en m^2.</param>
    /// <param name="parachuteMultiplier">
    /// Multiplicador de paracaidas de la atmosfera del cuerpo: hay mundos donde
    /// el paracaidas frena mas y otros donde casi no sirve.
    /// </param>
    public static DragResult Compute(
        Vec2d velocity,
        double density,
        double area,
        double parachuteArea = 0,
        double parachuteMultiplier = 1.0)
    {
        double speed = velocity.Magnitude;
        if (speed < 0.01 || density <= 0)
        {
            return DragResult.None;
        }

        double totalArea = EffectiveArea(area, parachuteArea, parachuteMultiplier);
        double magnitude = DragConstant * totalArea * speed * speed * density;
        Vec2d force = velocity.Normalized * -magnitude;

        // Presion dinamica q = v^2 * densidad. Se calcula y se devuelve en el
        // resultado, pero hoy ningun consumidor la lee.
        double dynamicPressure = speed * speed * density;

        // El calor lo calcula ThermalModel: aca habia un segundo modelo que nadie
        // leia y que solo servia para que los numeros dejaran de coincidir.
        return new DragResult(force, dynamicPressure);
    }

    /// <summary>
    /// Velocidad terminal para un area y densidad dadas. Sirve para verificar el
    /// modelo en las pruebas; el piloto automatico no la usa.
    /// </summary>
    /// <param name="massTonnes">Masa de la nave, en toneladas.</param>
    /// <param name="gravity">Gravedad local, en m/s^2.</param>
    /// <param name="density">Densidad del aire en ese punto.</param>
    /// <param name="area">Area frontal efectiva, en m^2.</param>
    /// <param name="parachuteArea">Area de paracaidas desplegado, en m^2.</param>
    /// <param name="parachuteMultiplier">
    /// Multiplicador de paracaidas de la atmosfera del cuerpo; el mismo que recibe
    /// <see cref="Compute"/>.
    /// </param>
    public static double TerminalVelocity(
        double massTonnes,
        double gravity,
        double density,
        double area,
        double parachuteArea = 0,
        double parachuteMultiplier = 1.0)
    {
        double totalArea = EffectiveArea(area, parachuteArea, parachuteMultiplier);
        double denominator = DragConstant * totalArea * density;
        if (denominator <= 0)
        {
            return double.PositiveInfinity;
        }

        // F = m*g  =>  1.5*A*v^2*rho = m*g
        return System.Math.Sqrt(massTonnes * gravity / denominator);
    }

    /// <summary>
    /// Area frontal total del cuerpo: la del casco mas la del paracaidas
    /// desplegado escalada por el multiplicador de la atmosfera.
    ///
    /// La comparten <see cref="Compute"/> y <see cref="TerminalVelocity"/> para
    /// que las dos cifras salgan del mismo criterio: si se separan, la terminal
    /// que informa el modelo deja de coincidir con la que produce el simulador.
    /// </summary>
    private static double EffectiveArea(
        double area,
        double parachuteArea,
        double parachuteMultiplier)
    {
        // El multiplicador viene de la atmosfera del cuerpo: hay mundos donde el
        // paracaidas frena mas y otros donde casi no sirve.
        return area + parachuteArea * ParachuteAreaFactor * System.Math.Max(parachuteMultiplier, 0.0);
    }
}
