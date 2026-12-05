using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>Fase del ascenso orbital.</summary>
public enum AscentPhase
{
    /// <summary>Ascenso vertical inicial, para separarse del suelo.</summary>
    Vertical,

    /// <summary>Giro gradual hacia el horizonte mientras se gana altura.</summary>
    PitchOver,

    /// <summary>Motor apagado, esperando llegar al apoapsis.</summary>
    Coast,

    /// <summary>Quema prograde para levantar el periapsis.</summary>
    Circularize,

    /// <summary>Insercion orbital completada.</summary>
    Done,
}

/// <summary>
/// Piloto automatico de ascenso orbital.
///
/// No es un adorno: sin el, un cohete con mas delta-v que la velocidad de escape
/// se va de la Tierra antes de poder circularizar. El guiado corta el motor
/// cuando el apoapsis alcanza el objetivo, costea hasta el apoapsis y recien ahi
/// quema prograde para levantar el periapsis. Es el perfil clasico de insercion
/// y el que usa el jugador cuando no quiere pilotar a mano.
/// </summary>
public sealed class AscentGuidance
{
    /// <summary>Altura objetivo sobre el nivel del mar, en metros.</summary>
    public double TargetAltitude { get; init; } = 100_000.0;

    /// <summary>Altura a la que termina el ascenso vertical.</summary>
    public double TurnStartAltitude { get; init; } = 1_000.0;

    /// <summary>Altura a la que el giro llega a su inclinacion maxima.</summary>
    /// <summary>
    /// Altura a la que termina el giro. Con motores de empuje real el ascenso
    /// sale casi vertical si el giro se estira hasta los cuarenta kilometros: el
    /// corte de apoapsis llega con demasiada velocidad vertical y la
    /// circularizacion se queda sin combustible. Veinte kilometros cierra la
    /// orbita con el mismo cohete.
    /// </summary>
    public double TurnEndAltitude { get; init; } = 20_000.0;

    /// <summary>Inclinacion maxima respecto de la vertical, en grados.</summary>
    public double MaxPitchDegrees { get; init; } = 88.0;

    /// <summary>
    /// Límite opcional de presión dinámica en kPa. Reduce la orden de potencia
    /// cuando se supera; no garantiza que la presión física quede bajo el valor.
    /// El perfil de fábrica conserva el comportamiento anterior.
    /// </summary>
    public double MaxDynamicPressureKPa { get; init; } = double.PositiveInfinity;

    /// <summary>Fraccion del radio objetivo que se acepta como orbita valida.</summary>
    public double OrbitTolerance { get; init; } = 0.98;

    /// <summary>Fase actual del guiado.</summary>
    public AscentPhase Phase { get; private set; } = AscentPhase.Vertical;

    /// <summary>Ultimo apoapsis calculado, en metros.</summary>
    public double LastApoapsis { get; private set; }

    /// <summary>Ultimo periapsis calculado, en metros.</summary>
    public double LastPeriapsis { get; private set; }

    /// <summary>Indica si ya se alcanzo una orbita estable sobre la atmosfera.</summary>
    public bool OrbitReached => Phase == AscentPhase.Done;

    /// <summary>
    /// Actualiza la actitud y el acelerador del simulador para el proximo paso.
    /// Debe llamarse antes de cada <see cref="FlightSimulator.Advance"/>.
    /// </summary>
    public void Update(FlightSimulator sim)
    {
        if (Phase == AscentPhase.Done)
        {
            sim.Throttle = 0;
            return;
        }

        TrySeparateSpentStage(sim);

        var orbit = sim.CurrentOrbit;
        double targetRadius = sim.CurrentBody.Radius + TargetAltitude;

        double apoapsis = orbit?.Apoapsis ?? 0.0;
        if (double.IsInfinity(apoapsis) || double.IsNaN(apoapsis))
        {
            apoapsis = double.MaxValue;
        }

        double periapsis = orbit?.Periapsis ?? 0.0;
        if (double.IsNaN(periapsis))
        {
            periapsis = 0.0;
        }

        LastApoapsis = apoapsis;
        LastPeriapsis = periapsis;

        switch (Phase)
        {
            case AscentPhase.Coast:
                sim.Throttle = 0;
                if (AtApoapsis(sim))
                {
                    Phase = AscentPhase.Circularize;
                }

                return;

            case AscentPhase.Circularize:
                if (orbit is { IsClosed: true } && sim.InOrbit && periapsis >= targetRadius * OrbitTolerance)
                {
                    Phase = AscentPhase.Done;
                    sim.Throttle = 0;
                    return;
                }

                AimAlongVelocity(sim);
                sim.Throttle = 1;
                return;

            default:
                AimAlongAscentProfile(sim);
                if (apoapsis >= targetRadius)
                {
                    sim.Throttle = 0;
                    Phase = AscentPhase.Coast;
                }
                else
                {
                    sim.Throttle = AscentThrottle(sim);
                }

                return;
        }
    }

    private double AscentThrottle(FlightSimulator sim)
    {
        if (!double.IsFinite(MaxDynamicPressureKPa) || MaxDynamicPressureKPa <= 0)
            return 1;
        double? pressure = FlightEnvelope.DynamicPressureKPa(sim);
        return pressure is double q && q > MaxDynamicPressureKPa
            ? MaxDynamicPressureKPa / q : 1;
    }

    /// <summary>
    /// Cambia de etapa cuando la activa se quedo sin combustible, para no
    /// perder empuje a mitad del ascenso.
    /// </summary>
    private static void TrySeparateSpentStage(FlightSimulator sim)
    {
        var vessel = sim.Vessel;
        if (vessel.HasFuelInActiveStage || vessel.ActiveStageIndex >= vessel.Stages.Count - 1)
        {
            return;
        }

        sim.SeparateStage();
    }

    /// <summary>
    /// Indica si conviene empezar a circularizar: la nave esta cerca del
    /// apoapsis (deja de subir) y ya salio de la atmosfera.
    /// </summary>
    private bool AtApoapsis(FlightSimulator sim)
    {
        double radius = sim.RigidBody.Position.Magnitude;
        bool closeToApoapsis = MathUtil.IsFinite(LastApoapsis) && radius >= LastApoapsis * 0.98;
        bool stoppedClimbing = sim.VerticalSpeed <= 1.0;
        bool outsideAtmosphere = sim.AltitudeAboveSeaLevel > sim.CurrentBody.AtmosphereHeight;

        return stoppedClimbing && (closeToApoapsis || outsideAtmosphere);
    }

    /// <summary>
    /// Perfil de ascenso: vertical hasta la altura de giro y despues inclinacion
    /// progresiva hacia el horizonte.
    /// </summary>
    private void AimAlongAscentProfile(FlightSimulator sim)
    {
        double altitude = sim.AltitudeAboveSeaLevel;
        double radial = sim.RigidBody.Position.AngleRadians;

        double pitch = 0;
        if (altitude > TurnStartAltitude)
        {
            Phase = AscentPhase.PitchOver;
            double span = System.Math.Max(1.0, TurnEndAltitude - TurnStartAltitude);
            double ramp = MathUtil.Clamp01((altitude - TurnStartAltitude) / span);
            pitch = ramp * MaxPitchDegrees * MathUtil.Deg2Rad;
        }

        sim.RigidBody.Angle = radial + pitch - System.Math.PI / 2.0;
    }

    /// <summary>Orienta el empuje en la direccion de la velocidad.</summary>
    private static void AimAlongVelocity(FlightSimulator sim)
    {
        double angle = sim.RigidBody.Velocity.AngleRadians;
        sim.RigidBody.Angle = angle - System.Math.PI / 2.0;
    }
}
