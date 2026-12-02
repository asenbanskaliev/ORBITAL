using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Lo que la regla de atraque mide para un par de naves, sin decidir todavia si
/// atracan. Las tres condiciones se exponen con sus valores y su veredicto por
/// separado para que el HUD pueda decir cual falla y cuanto le falta al jugador,
/// leyendo la misma medicion que usa <see cref="DockingRules.CanDock"/> en vez
/// de repetir el calculo con otras constantes.
///
/// <see cref="Distance"/> es la distancia entre el par de puertos mas cercano,
/// o infinito cuando alguna de las dos naves no tiene puertos.
///
/// El veredicto combinado no vive aqui: lo da <see cref="DockingRules.CanDock"/>
/// junto con el motivo del rechazo, para que no existan dos conjunciones que
/// puedan discrepar sobre si un par atraca.
/// </summary>
public readonly record struct DockingCheck(
    bool HasPorts,
    double Distance,
    double RelativeSpeed,
    double AngleError)
{
    /// <summary>Velocidad relativa dentro del maximo.</summary>
    public bool SpeedOk => RelativeSpeed <= DockingRules.MaxRelativeSpeed;

    /// <summary>Ejes dentro del error angular maximo.</summary>
    public bool AngleOk => AngleError <= DockingRules.MaxAngleError;

    /// <summary>Puertos dentro de la distancia maxima.</summary>
    public bool DistanceOk => Distance <= DockingRules.MaxDistance;
}

/// <summary>
/// Reglas de atraque entre dos naves.
///
/// Atracar no es "estar cerca": hacen falta puertos, poca velocidad relativa y
/// ejes alineados. Sin condiciones, dos naves que se rozan se fusionarian y el
/// jugador perderia una nave por pasar al lado.
/// </summary>
public static class DockingRules
{
    /// <summary>
    /// Distancia maxima entre puertos, en metros: dos celdas adyacentes, con
    /// margen para que el acople no dependa de un centimetro.
    /// </summary>
    public const double MaxDistance = 2.0;

    /// <summary>Velocidad relativa maxima, en m/s. Mas que esto es un choque.</summary>
    public const double MaxRelativeSpeed = 2.0;

    /// <summary>Error angular maximo entre ejes, en radianes.</summary>
    public const double MaxAngleError = 10.0 * System.Math.PI / 180.0;

    /// <summary>
    /// Distancia a la que se suelta un modulo de sonda, en metros.
    /// </summary>
    /// <remarks>
    /// Es mayor que <see cref="MaxDistance"/> a proposito: la sonda aparece
    /// fuera del alcance del atraque, asi que hay que acercarse para acoplarla.
    /// El aviso del HUD y el de la tecla se redactan con este numero, para que
    /// el texto no siga diciendo una distancia que ya no es.
    /// </remarks>
    public const double ProbeSpawnDistance = 25.0;

    /// <summary>
    /// Mide las tres condiciones de atraque entre dos naves sin decidir si
    /// atracan. Es la unica fuente de esos valores: <see cref="CanDock"/> la usa
    /// y el HUD tambien, asi el texto que ve el jugador no puede discrepar de la
    /// regla que aplica el vuelo.
    /// </summary>
    public static DockingCheck Evaluate(
        Vessel first,
        RigidBody2D bodyFirst,
        Vessel second,
        RigidBody2D bodySecond)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var portsFirst = Ports(first, bodyFirst);
        var portsSecond = Ports(second, bodySecond);

        double relativeSpeed = (bodyFirst.Velocity - bodySecond.Velocity).Magnitude;
        double angleError = System.Math.Abs(MathUtil.AngleDifference(bodyFirst.Angle, bodySecond.Angle + System.Math.PI));

        if (portsFirst.Count == 0 || portsSecond.Count == 0)
        {
            return new DockingCheck(false, double.PositiveInfinity, relativeSpeed, angleError);
        }

        return new DockingCheck(
            true,
            ClosestPortDistance(portsFirst, portsSecond),
            relativeSpeed,
            angleError);
    }

    /// <summary>Indica si las dos naves cumplen las condiciones de atraque.</summary>
    public static bool CanDock(
        Vessel first,
        RigidBody2D bodyFirst,
        Vessel second,
        RigidBody2D bodySecond,
        out string reason)
    {
        DockingCheck check = Evaluate(first, bodyFirst, second, bodySecond);

        if (!check.HasPorts)
        {
            reason = "hace falta un puerto de atraque en cada nave";
            return false;
        }

        if (!check.SpeedOk)
        {
            reason = $"velocidad relativa {check.RelativeSpeed:0.00} m/s demasiado alta";
            return false;
        }

        if (!check.AngleOk)
        {
            reason = $"ejes desalineados en {check.AngleError * MathUtil.Rad2Deg:0.0} grados";
            return false;
        }

        if (!check.DistanceOk)
        {
            reason = $"puertos a {check.Distance:0.00} m";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>Posiciones de los puertos de atraque en el marco del mundo.</summary>
    public static List<Vec2d> Ports(Vessel vessel, RigidBody2D body)
    {
        var ports = new List<Vec2d>();

        foreach (var part in vessel.Parts)
        {
            if (!part.Attached || part.Definition.Category != PartCategory.Docking)
            {
                continue;
            }

            ports.Add(body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass));
        }

        return ports;
    }

    private static double ClosestPortDistance(List<Vec2d> first, List<Vec2d> second)
    {
        double best = double.PositiveInfinity;

        foreach (var a in first)
        {
            foreach (var b in second)
            {
                double distance = (a - b).Magnitude;
                if (distance < best)
                {
                    best = distance;
                }
            }
        }

        return best;
    }
}
