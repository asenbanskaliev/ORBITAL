using Ors.Core.Crew;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>
/// Conjunto de naves simuladas a la vez.
///
/// El reloj no se comparte: cada simulador avanza su propio tiempo y, como todos
/// reciben el mismo delta, quedan sincronizados. Lo que si es unico es la
/// aceleracion temporal, porque dos naves a distinta velocidad de tiempo no
/// pueden interactuar entre si.
///
/// La dificultad de vuelo tambien es unica: la flota la guarda y la escribe en
/// cada simulador al incorporarlo, asi que ninguna nave entra en vuelo con los
/// valores de fabrica mientras las otras tienen el ajuste del jugador. Las
/// casillas de sandbox siguen la misma regla y por el mismo motivo.
/// </summary>
public sealed class VesselFleet
{
    private readonly List<FlightSimulator> _simulators = new();
    // Memoria reutilizada sólo durante la planificación en rieles.
    private readonly List<FlightSimulator> _railsLive = new();
    private readonly List<double> _railsCuts = new();
    private readonly List<ConicOrbit?> _railsOrbits = new();
    /// <summary>Distancia mínima de seguridad entre centros antes de volver a física.</summary>
    public const double RailsProximityMargin = 100.0;
    /// <summary>Motivo del último corte automático, válido hasta el siguiente avance.</summary>
    public WarpStopReason LastWarpStop { get; private set; }
    public enum WarpStopReason { None, Restriction, OrbitalEvent, VesselProximity, Alarm, ClockMismatch, Eva }

    /// <summary>Instante absoluto de la alarma, en segundos de misión.</summary>
    public double? AlarmTime { get; private set; }

    public bool TrySetAlarm(double delaySeconds)
    {
        if (Active is not { Mode: not FlightMode.Destroyed } active
            || !double.IsFinite(delaySeconds) || delaySeconds <= 0) return false;
        double time = active.Time + delaySeconds;
        if (!double.IsFinite(time) || time <= active.Time) return false;
        AlarmTime = time;
        return true;
    }

    public void CancelAlarm() => AlarmTime = null;

    /// <summary>Restaura el instante absoluto; una alarma vencida se resolverá en el siguiente avance.</summary>
    public void RestoreAlarm(double? time)
    {
        if (time is double value && (!double.IsFinite(value) || value < 0))
            throw new ArgumentOutOfRangeException(nameof(time));
        AlarmTime = time;
    }

    private void FinishAlarm()
    {
        AlarmTime = null;
        Warp.Reset();
        foreach (var simulator in _simulators) simulator.StopFleetRails();
        LastWarpStop = WarpStopReason.Alarm;
    }
    private readonly SolarSystem _system;
    private FlightDifficulty _difficulty = FlightDifficulty.Default;
    private SandboxOptions _sandbox = SandboxOptions.None;

    public VesselFleet(SolarSystem system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    /// <summary>Control de tiempo acelerado de toda la flota.</summary>
    public TimeWarpController Warp { get; } = new();

    /// <summary>Naves en vuelo, en orden de alta.</summary>
    public IReadOnlyList<FlightSimulator> Vessels => _simulators;

    /// <summary>Nave que recibe la entrada del jugador.</summary>
    public FlightSimulator? Active { get; private set; }

    /// <summary>
    /// Dificultad de vuelo de la flota entera.
    ///
    /// Al asignarla se escribe en todas las naves que ya estan en vuelo, y las
    /// que se incorporen despues la heredan. Es el unico dueno del valor: sin
    /// esto la escena lo escribia solo en el simulador activo y al pasar el mando
    /// con <c>C</c> la fisica y el HUD volvian a los valores de fabrica.
    /// </summary>
    public FlightDifficulty Difficulty
    {
        get => _difficulty;
        set
        {
            _difficulty = value;

            foreach (FlightSimulator simulator in _simulators)
            {
                _difficulty.ApplyTo(simulator);
            }
        }
    }

    /// <summary>
    /// Casillas de sandbox de la partida.
    ///
    /// Igual que la dificultad, es un dato de la partida y no de una nave: al
    /// asignarlo se escribe en todos los simuladores en vuelo y las naves que se
    /// incorporen despues lo heredan. Sin ese unico dueno, encender una casilla
    /// mientras se pilota una nave dejaba a las otras con el vuelo de siempre y
    /// pasar el mando con <c>C</c> devolvia la fisica a las reglas sin trucos.
    /// </summary>
    public SandboxOptions Sandbox
    {
        get => _sandbox;
        set
        {
            _sandbox = value;

            foreach (FlightSimulator simulator in _simulators)
            {
                _sandbox.ApplyTo(simulator);
            }
        }
    }

    public FlightSimulator Add(Vessel vessel, CelestialBody body, OrbitalState state)
    {        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(body);

        var simulator = new FlightSimulator(_system, vessel, body, state);
        _difficulty.ApplyTo(simulator);
        _sandbox.ApplyTo(simulator);
        _simulators.Add(simulator);
        Active ??= simulator;

        return simulator;
    }

    /// <summary>
    /// Incorpora un simulador ya existente. Es lo que usa la escena al cargar una
    /// partida: crear uno nuevo descartaria el modo de vuelo, el tiempo acelerado
    /// y la actitud que la persistencia ya habia restaurado.
    /// </summary>
    public void Adopt(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        if (_simulators.Contains(simulator))
        {
            return;
        }

        _difficulty.ApplyTo(simulator);
        _sandbox.ApplyTo(simulator);
        _simulators.Add(simulator);
        Active ??= simulator;
    }

    /// <summary>Vacia la flota. Se usa al cargar una partida.</summary>
    public void Clear()
    {
        _simulators.Clear();
        _railsLive.Clear();
        _railsCuts.Clear();
        _railsOrbits.Clear();
        LastWarpStop = WarpStopReason.None;
        CancelAlarm();
        Active = null;
    }

    /// <summary>Cambia la nave activa por indice.</summary>
    public void SetActive(int index)
    {
        if (index >= 0 && index < _simulators.Count)
        {
            Active = _simulators[index];
        }
    }

    /// <summary>Quita una nave de la flota, por ejemplo al acoplarse.</summary>
    public bool Remove(FlightSimulator simulator)
    {
        bool removed = _simulators.Remove(simulator);

        if (removed && ReferenceEquals(Active, simulator))
        {
            Active = _simulators.FirstOrDefault();
        }

        return removed;
    }

    /// <summary>
    /// Avanza todas las naves el mismo tiempo real. La aceleracion temporal se
    /// copia antes de avanzar para que ninguna quede en un modo distinto.
    /// </summary>
    public void Advance(double realDeltaSeconds)
    {
        LastWarpStop = WarpStopReason.None;
        if (!double.IsFinite(realDeltaSeconds) || realDeltaSeconds <= 0)
        {
            return;
        }

        // Un índice solo representa el mismo factor si todas las escaleras
        // tienen el mismo límite físico, incluido el elegido en ajustes.
        foreach (var simulator in _simulators)
        {
            if (simulator.Warp.MaxPhysicsIndex != Warp.MaxPhysicsIndex)
                simulator.Warp.SetMaxPhysicsIndex(Warp.MaxPhysicsIndex);
        }

        // La EVA de cualquier nave viva impide acelerar toda la flota.
        if (Warp.Index != 0 && _simulators.Any(s => s.Mode != FlightMode.Destroyed
            && CrewRoster.Find(s.Vessel)?.Outside is not null))
        {
            Warp.Reset();
            LastWarpStop = WarpStopReason.Eva;
        }

        // No se propaga en rieles una flota cuyos relojes ya divergen:
        // el salto independiente no puede reparar la diferencia existente.
        if (!Warp.IsPhysicsMode && !IsSynchronized)
        {
            Warp.Reset();
            LastWarpStop = WarpStopReason.ClockMismatch;
        }

        // Antes de mover ninguna nave, una negativa inmediata a los rieles
        // obliga a toda la flota viva a usar el mismo tiempo real.
        if (!Warp.IsPhysicsMode && _simulators.Count(s => s.Mode != FlightMode.Destroyed) > 1
            && _simulators.Any(s => s.Mode != FlightMode.Destroyed
                && (s.Mode is FlightMode.Landed or FlightMode.Splashed
                    || s.CurrentBody.IsInsideAtmosphere(s.RigidBody.Position)
                    || !Warp.CanWarpAtAltitude(s.CurrentBody, s.AltitudeAboveSeaLevel, s.VerticalSpeed >= 0)
                    || s.CurrentOrbit is null)))
        {
            Warp.Reset();
            LastWarpStop = WarpStopReason.Restriction;
        }

        // Recorta el avance, no adelanta el reloj a mano. Los cortes de
        // seguridad anteriores a la alarma siguen teniendo prioridad.
        if (AlarmTime is double alarm && Active is { Mode: not FlightMode.Destroyed } active)
        {
            double remaining = alarm - active.Time;
            if (remaining <= 1e-8)
            {
                FinishAlarm();
                return;
            }
            realDeltaSeconds = Math.Min(realDeltaSeconds, remaining / Warp.Speed);
        }

        foreach (var simulator in _simulators)
        {
            simulator.Warp.SetIndex(Warp.Index);
        }

        if (Warp.IsPhysicsMode || !TryAdvanceSharedRails(realDeltaSeconds))
        {
            bool requestedRails = !Warp.IsPhysicsMode;
            foreach (var simulator in _simulators)
                simulator.Advance(realDeltaSeconds);
            if (requestedRails && _simulators.Any(s => s.Mode != FlightMode.Destroyed && s.Warp.IsPhysicsMode))
            {
                Warp.Reset();
                LastWarpStop = WarpStopReason.Restriction;
                foreach (var simulator in _simulators) simulator.StopFleetRails();
            }
        }

        if (AlarmTime is double deadline && Active is { } clock && clock.Time >= deadline - 1e-8)
            FinishAlarm();

        ResolveCollisions();
    }

    private bool TryAdvanceSharedRails(double realDeltaSeconds)
    {
        _railsLive.Clear();
        _railsCuts.Clear();
        _railsOrbits.Clear();
        foreach (var simulator in _simulators)
            if (simulator.Mode != FlightMode.Destroyed) _railsLive.Add(simulator);

        // No se oculta una desincronización previa moviendo una nave en el tiempo.
        if (_railsLive.Count <= 1)
        {
            _railsLive.Clear();
            return false;
        }
        double now = _railsLive[0].Time;
        foreach (var simulator in _railsLive)
        {
            if (System.Math.Abs(simulator.Time - now) < 1e-6) continue;
            _railsLive.Clear();
            return false;
        }

        double target = now + realDeltaSeconds * Warp.Speed;
        double first = target;
        bool blocked = false;
        foreach (var simulator in _railsLive)
        {
            double cut = simulator.PreviewRailsBlockingTime(target);
            _railsCuts.Add(cut);
            _railsOrbits.Add(simulator.Mode == FlightMode.OnRails ? simulator.RailsOrbit ?? simulator.CurrentOrbit : simulator.CurrentOrbit);
            if (double.IsFinite(cut) && cut <= first)
            {
                first = cut;
                blocked = true;
            }
        }

        // Se anticipa el encuentro con otra nave en el mismo marco orbital.
        // La búsqueda conserva el horizonte más corto, incluidos los cortes de cuerpos.
        for (int i = 0; i < _railsLive.Count; i++)
        {
            for (int j = i + 1; j < _railsLive.Count; j++)
            {
                if (_railsLive[i].CurrentBody != _railsLive[j].CurrentBody) continue;
                if (_railsOrbits[i] is not { } a || _railsOrbits[j] is not { } b) continue;
                double limit = Math.Max(RailsProximityMargin,
                    VesselCollision.BoundingRadius(_railsLive[i].Vessel)
                    + VesselCollision.BoundingRadius(_railsLive[j].Vessel) + RailsProximityMargin);
                double near = RailsEncounterBoundary.FirstEntryOrSafeLimit(a, b, limit, now, first);
                if (!double.IsFinite(near) || near > first) continue;
                first = near;
                blocked = true;
                LastWarpStop = WarpStopReason.VesselProximity;
            }
        }

        for (int i = 0; i < _railsLive.Count; i++)
        {
            double cut = _railsCuts[i];
            _railsLive[i].AdvanceFleetRailsTo(first,
                double.IsFinite(cut) && cut <= first ? cut : double.NaN);
            blocked |= _railsLive[i].Warp.IsPhysicsMode;
        }

        if (blocked)
        {
            if (LastWarpStop == WarpStopReason.None) LastWarpStop = WarpStopReason.OrbitalEvent;
            Warp.Reset();
            foreach (var simulator in _railsLive) simulator.StopFleetRails();
        }

        _railsLive.Clear();
        _railsCuts.Clear();
        _railsOrbits.Clear();
        return true;
    }

    /// <summary>
    /// Resuelve el contacto entre todos los pares de naves una vez avanzadas.
    ///
    /// Los pares que cumplen <see cref="DockingRules.CanDock"/> quedan fuera. Sin
    /// esa exclusion, el impulso de contacto separaria las naves justo cuando
    /// intentan acoplarse y el atraque nunca llegaria a ocurrir: atracar es
    /// tocarse a proposito.
    ///
    /// Se resuelve una sola vez por paso: <see cref="VesselCollision.Resolve"/>
    /// ya corrige la posicion la penetracion medida, asi que el contacto no se
    /// repite en el paso siguiente. Se filtra antes de consultar el atraque:
    /// el contacto sólo puede actuar entre naves en física del mismo cuerpo.
    /// </summary>
    private void ResolveCollisions()
    {
        for (int i = 0; i < _simulators.Count; i++)
        {
            FlightSimulator first = _simulators[i];
            if (first.Mode != FlightMode.Physics) continue;

            for (int j = i + 1; j < _simulators.Count; j++)
            {
                FlightSimulator second = _simulators[j];
                if (second.Mode != FlightMode.Physics || first.CurrentBody != second.CurrentBody) continue;

                if (DockingRules.CanDock(
                        first.Vessel,
                        first.RigidBody,
                        second.Vessel,
                        second.RigidBody,
                        out _))
                {
                    continue;
                }

                VesselCollision.Resolve(first, second);
            }
        }
    }

    /// <summary>Las naves vivas comparten el mismo instante de misión.</summary>
    /// <remarks>Se queda: la comprueban las pruebas de flota; el HUD de flota deberia avisar si se desincronizan.</remarks>
    public bool IsSynchronized
    {
        get
        {
            double? first = null;
            foreach (var simulator in _simulators)
            {
                if (simulator.Mode == FlightMode.Destroyed) continue;
                if (!double.IsFinite(simulator.Time)) return false;
                first ??= simulator.Time;
                if (System.Math.Abs(simulator.Time - first.Value) >= 1e-6) return false;
            }
            return true;
        }
    }
}
