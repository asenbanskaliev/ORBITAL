using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Reversión de vuelo por la misma tecla que aprieta el jugador.
    ///
    /// La pila guarda una sola foto, tomada al lanzar
    /// (<see cref="RevertStack.BeginFlight"/>), y la reemplaza en cada
    /// lanzamiento. Por eso los dos cortes del núcleo (30 s y 180 s) devuelven
    /// el mismo instante que <c>F4</c>: la foto no acumula historia y no hay
    /// ningún estado intermedio al que volver. Este autotest fija las dos
    /// mitades de esa frontera:
    ///
    /// - la tecla del jugador revierte siempre, incluso antes de los 30 s, y el
    ///   vuelo restaurado es el del lanzamiento y no el que se abandonó;
    /// - los cortes existen como habilitación y no como destino: con 5 s de
    ///   vuelo el corte de 30 s se rechaza, con 40 s se habilita y devuelve la
    ///   misma foto, y un punto que no es 30 s ni 180 s se rechaza siempre.
    ///
    /// Los cortes no tienen tecla a propósito: una tecla atada a
    /// <see cref="RevertStack.RevertTo"/> haría lo mismo que <c>F4</c> después de
    /// 30 s y lo prohibiría antes, o sea que sólo agregaría una negativa. La
    /// profundidad que falta para un retroceso real es la historia: este núcleo
    /// guarda 0 s detrás del instante actual y un corte de 30 s necesitaría una
    /// foto 30 s más vieja (180 s el largo).
    /// </summary>
    private static int RunRevertTest()
    {
        const double frame = 0.02;

        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        // 1. Corte corto: con 40 s de vuelo simulado está habilitado, y el
        // vuelo restaurado es la foto del lanzamiento, no el vuelo abandonado.
        RevertProbe shortProbe = LaunchProbe(system, moon, frame, 40.0);
        double shortElapsed = shortProbe.Revert.ElapsedSeconds;
        bool shortOpen = shortProbe.Revert.CanRevertTo(RevertStack.ShortRevert);
        bool longClosed = !shortProbe.Revert.CanRevertTo(RevertStack.LongRevert);
        double fuelBurned = shortProbe.LaunchFuel - shortProbe.Sim.Vessel.FuelMass;
        Vec2d abandonedPosition = shortProbe.Sim.RigidBody.Position;

        // El corte se pide solo si esta habilitado: el rechazo se comprueba
        // aparte y el autotest tiene que cerrar en rojo, no quedarse colgado
        // dentro de una excepcion del nucleo.
        FlightSimulator shortRestored = shortOpen
            ? shortProbe.Revert.RevertTo(RevertStack.ShortRevert, system)
            : shortProbe.Sim;
        double shortTime = shortRestored.Time;
        double shortPositionError = (shortRestored.RigidBody.Position - shortProbe.LaunchPosition).Magnitude;
        double shortFuelError = System.Math.Abs(shortRestored.Vessel.FuelMass - shortProbe.LaunchFuel);
        double abandonedDistance = (abandonedPosition - shortRestored.RigidBody.Position).Magnitude;
        double historyDepth = shortProbe.Revert.ElapsedSeconds;
        bool newInstance = !ReferenceEquals(shortRestored, shortProbe.Sim);

        bool shortOk = shortOpen
                       && longClosed
                       && shortProbe.LaunchMode == FlightMode.Landed
                       && shortRestored.Mode == FlightMode.Landed
                       && System.Math.Abs(shortTime - shortProbe.LaunchTime) < 1e-9
                       && shortPositionError < 1e-6
                       && shortFuelError < 1e-9
                       && fuelBurned > 0.0
                       && abandonedDistance > 100.0
                       && System.Math.Abs(historyDepth) < 1e-9
                       && newInstance;

        GD.Print($"REVERTTEST 1 corto transcurrido={shortElapsed:0.00} s habilitado={shortOpen} " +
                 $"largo_cerrado={longClosed} restaurado_t={shortTime:0.00} modo={shortRestored.Mode} " +
                 $"posicion_error={shortPositionError:0.000000} m combustible_gastado={fuelBurned:0.0000} t " +
                 $"combustible_error={shortFuelError:0.000000} t abandonado={abandonedDistance:0.00} m " +
                 $"profundidad={historyDepth:0.00} s instancia_nueva={newInstance} ok={shortOk}");

        // 2. Corte largo: 180 s de vuelo lo habilitan y devuelve la misma foto
        // que el corto. Es la prueba de que los dos cortes no son dos destinos.
        RevertProbe longProbe = LaunchProbe(system, moon, frame, 200.0);
        double longElapsed = longProbe.Revert.ElapsedSeconds;
        bool longOpen = longProbe.Revert.CanRevertTo(RevertStack.LongRevert);
        FlightSimulator longRestored = longOpen
            ? longProbe.Revert.RevertTo(RevertStack.LongRevert, system)
            : longProbe.Sim;
        double longPositionError = (longRestored.RigidBody.Position - longProbe.LaunchPosition).Magnitude;
        double sameAsShort = (longRestored.RigidBody.Position - shortRestored.RigidBody.Position).Magnitude;

        bool longOk = longOpen
                      && System.Math.Abs(longRestored.Time - longProbe.LaunchTime) < 1e-9
                      && longPositionError < 1e-6
                      && sameAsShort < 1e-6
                      && System.Math.Abs(longRestored.Vessel.FuelMass - longProbe.LaunchFuel) < 1e-9;

        GD.Print($"REVERTTEST 2 largo transcurrido={longElapsed:0.00} s " +
                 $"habilitado={longOpen} restaurado_t={longRestored.Time:0.00} " +
                 $"posicion_error={longPositionError:0.000000} m igual_al_corto={sameAsShort:0.000000} m " +
                 $"ok={longOk}");

        // 3. El corte es una habilitación, no un destino: con 5 s de vuelo el
        // corto se rechaza, y un punto que no es 30 s ni 180 s se rechaza
        // siempre. El mensaje es el del núcleo, no una copia de la escena.
        RevertProbe earlyProbe = LaunchProbe(system, moon, frame, 5.0);
        double earlyElapsed = earlyProbe.Revert.ElapsedSeconds;
        bool earlyClosed = !earlyProbe.Revert.CanRevertTo(RevertStack.ShortRevert);
        bool inventedClosed = !longProbe.Revert.CanRevertTo(System.TimeSpan.FromSeconds(10));

        string refusal;
        bool refused;

        try
        {
            earlyProbe.Revert.RevertTo(RevertStack.ShortRevert, system);
            refusal = string.Empty;
            refused = false;
        }
        catch (System.InvalidOperationException error)
        {
            refusal = error.Message;
            refused = true;
        }

        bool gateOk = earlyClosed
                      && inventedClosed
                      && refused
                      && refusal.StartsWith("No se puede revertir a 30 s", System.StringComparison.Ordinal);

        GD.Print($"REVERTTEST 3 corte transcurrido={earlyElapsed:0.00} s cerrado={earlyClosed} " +
                 $"inventado_cerrado={inventedClosed} rechazo={refused} ok={gateOk}");
        GD.Print($"REVERTTEST 3 motivo=\"{refusal}\"");

        // 4. La tecla: la tabla que despacha _UnhandledInput devuelve el vuelo
        // restaurado para F4 y no toca las demás teclas. Antes de los 30 s
        // también revierte: el corte no puede gobernar la tecla del jugador,
        // porque prohibiría deshacer justo cuando la misión recién empieza.
        RevertProbe keyProbe = LaunchProbe(system, moon, frame, 5.0);
        bool keyHandled = Main.ApplyRevertKey(keyProbe.Revert, Key.F4, system, out FlightSimulator? keyRestored);
        bool keyBeforeCut = keyHandled
                            && keyRestored is not null
                            && keyRestored.Mode == FlightMode.Landed
                            && System.Math.Abs(keyRestored.Time - keyProbe.LaunchTime) < 1e-9;

        bool otherHandled = Main.ApplyRevertKey(keyProbe.Revert, Key.Z, system, out FlightSimulator? otherRestored);

        bool emptyHandled = Main.ApplyRevertKey(
            new RevertStack(), Key.F4, system, out FlightSimulator? emptyRestored);

        bool keyOk = keyBeforeCut
                     && !otherHandled
                     && otherRestored is null
                     && emptyHandled
                     && emptyRestored is null;

        GD.Print($"REVERTTEST 4 tecla f4={keyHandled} antes_de_30s={keyBeforeCut} " +
                 $"restaurado_t={(keyRestored is null ? "ninguno" : keyRestored.Time.ToString("0.00"))} " +
                 $"otra_tecla={otherHandled} pila_vacia={emptyHandled}/{emptyRestored is null} ok={keyOk}");

        // 5. Los dos números de la frontera: los cortes son 30 s y 180 s, y la
        // foto guarda una sola instantánea, así que la historia detrás del
        // instante actual es 0 s. Es lo que falta para un retroceso real.
        double shortCut = RevertStack.ShortRevert.TotalSeconds;
        double longCut = RevertStack.LongRevert.TotalSeconds;

        bool limitOk = System.Math.Abs(shortCut - 30.0) < 1e-9
                       && System.Math.Abs(longCut - 180.0) < 1e-9
                       && System.Math.Abs(historyDepth) < 1e-9;

        GD.Print($"REVERTTEST 5 limite cortes={shortCut:0}/{longCut:0} s " +
                 $"profundidad={historyDepth:0.00} s foto=1 ok={limitOk}");

        bool ok = shortOk && longOk && gateOk && keyOk && limitOk;

        GD.Print(ok ? "REVERTTEST OK" : "REVERTTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Vuelo de prueba con la foto del lanzamiento ya tomada, por el mismo
    /// camino que la escena: la nave se apoya en la Luna, <c>Enter</c> toma la
    /// foto, despega y sigue en una órbita de 200 km, así que el tiempo
    /// simulado corre y el vuelo abandonado queda lejos del punto de
    /// lanzamiento cuando se pide volver.
    ///
    /// La Luna y no la Tierra porque no hay mar ni atmósfera: el apoyo y el
    /// ascenso no dependen de dónde cae la nave ni de la resistencia del aire,
    /// y el autotest mide la reversión, no el vuelo.
    /// </summary>
    private static RevertProbe LaunchProbe(
        SolarSystem system,
        CelestialBody body,
        double frame,
        double flewSeconds)
    {
        var vessel = new Vessel("Reversion");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);

        const double angle = 0.0;
        double terrain = system.TerrainHeightAt(body, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + 0.5), Vec2d.Zero));

        for (int i = 0; i < 400 && sim.Mode != FlightMode.Landed; i++)
        {
            sim.AdvancePhysics(frame);
        }

        var revert = new RevertStack();

        // El orden es el de la escena: la foto se toma antes de despegar, para
        // que revertir deje la nave apoyada y lista para volver a encender.
        revert.BeginFlight(sim);

        FlightMode launchMode = sim.Mode;
        double launchTime = sim.Time;
        Vec2d launchPosition = sim.RigidBody.Position;
        double launchFuel = vessel.FuelMass;

        sim.Launch();

        // Un paso con el motor a fondo: el vuelo abandonado gasta combustible
        // de verdad, asi que no vuelve con el mismo tanque que la foto.
        sim.Throttle = 1.0;
        sim.AdvancePhysics(frame);
        sim.Throttle = 0.0;

        // El vuelo sigue arriba por el mismo camino que el teletransporte de
        // F6, y no por el ascenso: una nave apoyada congela el reloj
        // (StepRolling no avanza el tiempo sin ruedas), asi que el corte de 30 s
        // nunca se habilitaria. Lo que se mide aca es la reversion, no el
        // ascenso, y lo que tiene que ser cierto es que la nave abandonada este
        // lejos del punto de lanzamiento cuando se pide volver.
        sim.SetOrbit(200_000.0);

        int steps = (int)System.Math.Ceiling(flewSeconds / frame);
        for (int i = 0; i < steps; i++)
        {
            sim.AdvancePhysics(frame);
        }

        return new RevertProbe(revert, sim, launchMode, launchTime, launchPosition, launchFuel);
    }

    /// <summary>
    /// Vuelo de prueba y su foto del lanzamiento. Se guarda el estado de la foto
    /// por valor: la pila no lo expone y compararlo contra el vuelo abandonado
    /// es lo único que distingue una reversión real de una que no hizo nada.
    /// </summary>
    private sealed class RevertProbe
    {
        public RevertProbe(
            RevertStack revert,
            FlightSimulator sim,
            FlightMode launchMode,
            double launchTime,
            Vec2d launchPosition,
            double launchFuel)
        {
            Revert = revert;
            Sim = sim;
            LaunchMode = launchMode;
            LaunchTime = launchTime;
            LaunchPosition = launchPosition;
            LaunchFuel = launchFuel;
        }

        public RevertStack Revert { get; }

        public FlightSimulator Sim { get; }

        public FlightMode LaunchMode { get; }

        public double LaunchTime { get; }

        public Vec2d LaunchPosition { get; }

        public double LaunchFuel { get; }
    }
}
