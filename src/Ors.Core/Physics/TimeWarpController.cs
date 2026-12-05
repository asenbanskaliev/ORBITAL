using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>
/// Control de aceleracion temporal.
///
/// Reproduce el esquema dla obra de referencia: una escalera de velocidades de
/// fisica (1x, 2x, 3x, 5x) donde la nave sigue integrando fuerzas, y una escalera
/// de rieles (1x, 5x, 25x y multiplos de 100) donde la nave se propaga con la
/// ecuacion de Kepler y deja de calcular fisica.
/// </summary>
public sealed class TimeWarpController
{
    /// <summary>Velocidades de fisica permitidas.</summary>
    public static readonly double[] PhysicsSpeeds = { 1.0, 2.0, 3.0, 5.0 };

    /// <summary>Indice maximo de fisica por defecto (dificultad normal).</summary>
    public const int DefaultMaxPhysicsIndex = 3;

    public TimeWarpController(int maxPhysicsIndex = DefaultMaxPhysicsIndex)
    {
        MaxPhysicsIndex = System.Math.Clamp(maxPhysicsIndex, 0, PhysicsSpeeds.Length - 1);
        Index = 0;
    }

    /// <summary>Indice actual en la escalera completa.</summary>
    public int Index { get; private set; }

    /// <summary>Ultimo indice que sigue calculando fisica real.</summary>
    public int MaxPhysicsIndex { get; private set; }

    /// <summary>
    /// Cambia el limite de fisica, por ejemplo desde los ajustes de dificultad.
    /// Si el escalon actual queda por encima, se recorta.
    /// </summary>
    public void SetMaxPhysicsIndex(int index)
    {
        MaxPhysicsIndex = System.Math.Clamp(index, 0, PhysicsSpeeds.Length - 1);

        if (Index > MaxPhysicsIndex)
        {
            Index = MaxPhysicsIndex;
        }
    }

    /// <summary>Indica si la nave esta en modo fisica.</summary>
    public bool IsPhysicsMode => Index <= MaxPhysicsIndex;

    /// <summary>Multiplicador de tiempo actual.</summary>
    public double Speed => SpeedAt(Index);

    /// <summary>Sube un escalon.</summary>
    public bool Increase()
    {
        if (Index >= MaxIndex)
        {
            return false;
        }

        Index++;
        return true;
    }

    /// <summary>Baja un escalon.</summary>
    public bool Decrease()
    {
        if (Index <= 0)
        {
            return false;
        }

        Index--;
        return true;
    }

    /// <summary>Vuelve a tiempo real.</summary>
    public void Reset() => Index = 0;

    /// <summary>Fija el indice respetando los limites.</summary>
    public void SetIndex(int index) => Index = System.Math.Clamp(index, 0, MaxIndex);

    /// <summary>
    /// Indice maximo alcanzable: diez escalones de rieles por encima del ultimo
    /// de fisica. Es un tope fijo, no derivado del periodo orbital del sistema;
    /// la referencia si lo deriva, y esa diferencia esta declarada en
    /// <c>
    /// </summary>
    public int MaxIndex
    {
        get
        {
            // Se calcula sobre 10 pasos de rieles mas alla de la fisica.
            return MaxPhysicsIndex + 10;
        }
    }

    /// <summary>
    /// Velocidad de la escalera de rieles: 1, 5, 25, 100, 500, 2500, ...
    /// </summary>
    public static double RailsSpeed(int railsIndex)
    {
        if (railsIndex < 0)
        {
            return 1.0;
        }

        // No se crea un array en cada consulta de velocidad del fotograma.
        double baseSpeed = (railsIndex % 3) switch { 0 => 1.0, 1 => 5.0, _ => 25.0 };
        return baseSpeed * System.Math.Pow(100.0, railsIndex / 3);
    }

    /// <summary>
    /// Indice de aceleracion mas alto que no hace saltar el objetivo en un
    /// solo fotograma. Es lo que permite acelerar hasta el instante de una
    /// quema sin pasarse de largo.
    /// </summary>
    /// <param name="remainingSeconds">Tiempo simulado que falta.</param>
    /// <param name="frameSeconds">Duracion del fotograma, con margen de seguridad.</param>
    public int IndexThatDoesNotOvershoot(double remainingSeconds, double frameSeconds = 0.1)
    {
        if (remainingSeconds <= 0 || frameSeconds <= 0)
        {
            return 0;
        }

        for (int index = MaxIndex; index > 0; index--)
        {
            if (SpeedAt(index) * frameSeconds <= remainingSeconds)
            {
                return index;
            }
        }

        return 0;
    }

    /// <summary>Velocidad de un escalon concreto de la escalera.</summary>
    public double SpeedAt(int index)
    {
        if (index <= MaxPhysicsIndex)
        {
            return PhysicsSpeeds[System.Math.Clamp(index, 0, MaxPhysicsIndex)];
        }

        return RailsSpeed(index - MaxPhysicsIndex);
    }

    /// <summary>
    /// Indica si se puede acelerar estando a una altura dada sobre el cuerpo.
    /// Por debajo del radio de timewarp solo se permite fisica, para no
    /// atravesar el terreno.
    /// </summary>
    /// <remarks>La usa <see cref="FlightSimulator"/> en cada salto: vuelve a fisica bajo el radio y corta el salto al cruzarlo.</remarks>
    public bool CanWarpAtAltitude(CelestialBody body, double altitude, bool ascending)
    {
        if (IsPhysicsMode)
        {
            return true;
        }

        double limit = ascending ? body.TimewarpRadiusAscend : body.TimewarpRadiusDescend;
        return altitude + body.Radius > limit;
    }

    public override string ToString() => $"x{Speed:0.###} ({(IsPhysicsMode ? "física" : "rieles")})";
}
