using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Core.Challenges;

/// <summary>
/// Paso de un desafío: una condición medible sobre un vuelo en curso.
///
/// El paso no sabe de orden ni de progreso: sólo responde "¿el vuelo, tal como
/// está ahora, cumple esta condición?". El orden lo impone <see cref="Challenge"/>,
/// que evalúa siempre el paso pendiente más antiguo. Por eso un paso nunca
/// debería consultar el avance de otro.
///
/// La excepción deliberada es <see cref="DistanceTravelledStep"/>, que necesita
/// anclar su punto de partida la primera vez que mira el vuelo; está documentado
/// en esa clase.
/// </summary>
public abstract class ChallengeStep
{
    /// <param name="id">Identificador estable, sin espacios. Es lo que se guarda en el progreso.</param>
    /// <param name="description">
    /// Clave de la tabla con lo que tiene que lograr el jugador, en el idioma
    /// activo. El catálogo la deriva de los identificadores
    /// (<c>challenge.&lt;desafío&gt;.&lt;paso&gt;</c>); si la clave no existe se
    /// devuelve el texto tal cual, que es lo que hace <see cref="Localization.Get"/>.
    /// </param>
    protected ChallengeStep(string id, string description)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("El paso necesita un identificador.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                $"El paso '{id}' necesita una descripción visible para el jugador.",
                nameof(description));
        }

        Id = id.Trim();
        DescriptionKey = description.Trim();
    }

    /// <summary>Identificador estable del paso dentro de su desafío.</summary>
    public string Id { get; }

    /// <summary>Clave de la tabla de la condición que ve el jugador.</summary>
    public string DescriptionKey { get; }

    /// <summary>
    /// Condición que ve el jugador, en el idioma activo. Se resuelve al leerla y
    /// no al construir el desafío: un cambio de idioma se ve en la línea siguiente
    /// sin volver a armar el catálogo.
    /// </summary>
    public string Description => Localization.Get(DescriptionKey);

    /// <summary>
    /// Indica si el vuelo cumple el paso en este instante. Es una foto, no una
    /// acumulación: el avance lo lleva <see cref="Challenge"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">El vuelo es nulo.</exception>
    public abstract bool IsMet(FlightSimulator flight);
}

/// <summary>
/// Paso de altura mínima: se cumple cuando la nave supera una altura sobre el
/// terreno del cuerpo actual.
///
/// Se mide sobre la superficie y no sobre el nivel del mar para que despegar
/// desde una montaña no regale altura: la altura que cuenta es la que la nave
/// ganó volando.
/// </summary>
public sealed class MinimumAltitudeStep : ChallengeStep
{
    public MinimumAltitudeStep(string id, string description, double minimumAltitude)
        : base(id, description)
    {
        if (minimumAltitude <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumAltitude), minimumAltitude, "La altura mínima tiene que ser positiva.");
        }

        MinimumAltitude = minimumAltitude;
    }

    /// <summary>Altura sobre el terreno que hay que superar, en metros.</summary>
    public double MinimumAltitude { get; }

    public override bool IsMet(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        return flight.Altitude >= MinimumAltitude;
    }
}

/// <summary>
/// Paso de distancia recorrida: se cumple cuando la nave se alejó lo suficiente
/// del punto donde empezó a mirarse el desafío, medida como arco sobre la
/// superficie del cuerpo de partida.
///
/// El origen se fija la primera vez que se evalúa el paso, no cuando se crea.
/// Dentro de un desafío eso ocurre cuando el paso anterior ya se cumplió, que
/// es el momento en que la distancia empieza a importar. Un segundo vuelo exige
/// un desafío nuevo, y el catálogo los entrega nuevos en cada llamada
/// justamente para que el anclaje viejo no se arrastre.
///
/// Si la nave cambia de cuerpo, el paso se da por cumplido: llegar a otro cuerpo
/// recorre más distancia que cualquier objetivo de superficie que este paso
/// pueda pedir, y medir arcos entre cuerpos distintos no significa nada.
/// </summary>
public sealed class DistanceTravelledStep : ChallengeStep
{
    private double _originAngle;
    private string? _originBody;
    private bool _anchored;

    public DistanceTravelledStep(string id, string description, double minimumDistance)
        : base(id, description)
    {
        if (minimumDistance <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumDistance), minimumDistance, "La distancia mínima tiene que ser positiva.");
        }

        MinimumDistance = minimumDistance;
    }

    /// <summary>Distancia a recorrer sobre la superficie, en metros.</summary>
    public double MinimumDistance { get; }

    public override bool IsMet(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        // Anclaje del punto de partida. Se guarda también el cuerpo porque el
        // radio con el que se convierte el ángulo en metros cambia con él.
        if (!_anchored)
        {
            _originAngle = MathUtil.PositiveAngle(flight.RigidBody.Position.AngleRadians);
            _originBody = flight.CurrentBody.CodeName;
            _anchored = true;
        }

        if (!string.Equals(flight.CurrentBody.CodeName, _originBody, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        double angle = MathUtil.PositiveAngle(flight.RigidBody.Position.AngleRadians);
        double swept = System.Math.Abs(MathUtil.NormalizeAngle(angle - _originAngle));
        double travelled = swept * flight.CurrentBody.Radius;

        return travelled >= MinimumDistance;
    }
}

/// <summary>
/// Paso de órbita alcanzada: se cumple cuando la nave queda en una órbita
/// cerrada cuyo periapsis no vuelve a entrar en la atmósfera.
///
/// Las dos condiciones son necesarias. Una trayectoria de escape no es una
/// órbita, y una órbita cuya parte más baja roza el aire termina en el suelo en
/// la primera vuelta: darla por buena sería mentirle al jugador.
/// </summary>
public sealed class OrbitReachedStep : ChallengeStep
{
    public OrbitReachedStep(string id, string description, double minimumPeriapsisAltitude)
        : base(id, description)
    {
        if (minimumPeriapsisAltitude < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumPeriapsisAltitude), minimumPeriapsisAltitude, "La altura mínima no puede ser negativa.");
        }

        MinimumPeriapsisAltitude = minimumPeriapsisAltitude;
    }

    /// <summary>Altura mínima del periapsis sobre el radio del cuerpo, en metros.</summary>
    public double MinimumPeriapsisAltitude { get; }

    public override bool IsMet(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        if (flight.CurrentOrbit is not { IsClosed: true } orbit)
        {
            return false;
        }

        CelestialBody body = flight.CurrentBody;
        double atmosphere = body.Atmosphere?.Height ?? 0.0;
        double clearance = System.Math.Max(MinimumPeriapsisAltitude, atmosphere);

        return orbit.Periapsis > body.Radius + clearance;
    }
}

/// <summary>
/// Paso de impacto: se cumple cuando la nave acaba de tocar el terreno del
/// cuerpo actual con una velocidad relativa dentro de la tolerancia.
///
/// A diferencia de <see cref="LandingStep"/>, que sólo mira dónde está la nave,
/// este paso mira con qué llegó: exige que el último impacto registrado por el
/// simulador —el mismo número con el que decide el daño— no supere la
/// tolerancia. El agua no cuenta, igual que en <see cref="LandingStep"/>:
/// amerizar deja la nave en <see cref="FlightMode.Splashed"/> y no es un apoyo
/// sobre el terreno.
///
/// Se apoya en <see cref="FlightSimulator.LastImpactSpeed"/> y no en la
/// velocidad viva porque el simulador la anula al posarse: después de un
/// aterrizaje la nave queda congelada y su velocidad actual siempre sería cero,
/// de modo que cualquier tolerancia se cumpliría con cualquier golpe. Por la
/// misma razón un vuelo sin impacto registrado no cumple el paso aunque esté
/// apoyado: una nave cargada sobre el suelo llegó por el archivo, no por un
/// contacto medido, y no hay golpe que evaluar.
/// </summary>
public sealed class ImpactStep : ChallengeStep
{
    public ImpactStep(string id, string description, double maximumImpactSpeed)
        : base(id, description)
    {
        if (maximumImpactSpeed <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumImpactSpeed),
                maximumImpactSpeed,
                "La tolerancia de impacto tiene que ser positiva.");
        }

        MaximumImpactSpeed = maximumImpactSpeed;
    }

    /// <summary>Velocidad de contacto máxima tolerada, en metros por segundo.</summary>
    public double MaximumImpactSpeed { get; }

    public override bool IsMet(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        return flight.Mode is FlightMode.Landed
            && flight.LastImpactSpeed > 0.0
            && flight.LastImpactSpeed <= MaximumImpactSpeed;
    }
}

/// <summary>
/// Paso de aterrizaje: se cumple cuando la nave queda apoyada sobre el terreno
/// del cuerpo indicado.
///
/// El cuerpo se compara por su nombre de código, no por la instancia: el mismo
/// cuerpo puede venir de dos sistemas distintos y sigue siendo el mismo destino.
/// Amerizar no cuenta como aterrizar.
/// </summary>
public sealed class LandingStep : ChallengeStep
{
    public LandingStep(string id, string description, CelestialBody targetBody)
        : this(id, description, targetBody?.CodeName ?? throw new ArgumentNullException(nameof(targetBody)))
    {
    }

    public LandingStep(string id, string description, string targetBodyCode)
        : base(id, description)
    {
        if (string.IsNullOrWhiteSpace(targetBodyCode))
        {
            throw new ArgumentException("El paso de aterrizaje necesita un cuerpo destino.", nameof(targetBodyCode));
        }

        TargetBodyCode = targetBodyCode.Trim();
    }

    /// <summary>Nombre de código del cuerpo donde hay que posarse.</summary>
    public string TargetBodyCode { get; }

    public override bool IsMet(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        return flight.Mode is FlightMode.Landed
            && string.Equals(flight.CurrentBody.CodeName, TargetBodyCode, StringComparison.OrdinalIgnoreCase);
    }
}
