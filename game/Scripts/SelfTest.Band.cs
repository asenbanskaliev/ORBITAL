using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Banda casi parabolica en vuelo, el caso que el 307 dejo rechazado en el
    /// nucleo. Una orbita de aparcamiento circular a 100 km recibe la quema del
    /// defecto: frenar la componente prograde hasta 1 mm/s y empujar 100 km/s
    /// hacia adentro. La excentricidad queda a pocos ulps de 1
    /// (e = 1 + 8,9e-16), donde la conica pierde todos los digitos de (1 - e) y
    /// la propagacion devuelve NaN.
    ///
    /// El nucleo rechaza ese estado en <see cref="ConicOrbit.TryCreate"/>, asi
    /// que <see cref="FlightSimulator.CurrentOrbit"/> y la orbita de rieles son
    /// nulas y <see cref="TrajectoryPredictor.Predict"/> corta sin tramos. Ese
    /// camino no lo ejercia ninguna escena: el estado limite se arma aca con la
    /// misma maniobra que usa la prueba del 307 y se comprueba que el simulador
    /// queda en fisica, que la posicion y la velocidad siguen finitas y que el
    /// mapa no recibe ninguna conica que pueda dibujar NaN.
    /// </summary>
    private static int RunBandTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        // Orbita de aparcamiento circular a 100 km, la misma del caso del 307.
        const double parkingRadius = 314_970.0 + 100_000.0;
        var orbit = ConicOrbit.Circular(parkingRadius, earth.Mass);
        double speed = orbit.VelocityAt(0).Magnitude;

        // La quema del 307: el nodo aplica el cambio de velocidad sobre la
        // orbita de aparcamiento y deja la resultante sin conica.
        var node = new ManoeuvreNode(orbit, 0, -(speed - 1e-6), -100_000.0);
        bool bandRejected = node.ResultingOrbit is null;

        // Estado justo despues de la quema, tomado de los valores que el nodo
        // publica (estado en el encendido, direccion y delta-v total).
        OrbitalState burned = node.NodeState.WithVelocity(
            node.NodeState.Velocity + node.BurnDirection * node.TotalDeltaV);

        var sim = new FlightSimulator(
            system,
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));

        // Entrar en vuelo con el estado limite por el mismo camino con que la
        // persistencia reanuda un vuelo.
        sim.RestoreState(0, burned.Position, burned.Velocity, 0.0, FlightMode.Physics, 0);

        // 1. El simulador no tiene conica para el estado: la guarda del nucleo
        // la rechaza y el HUD muestra "sin orbita".
        bool rejected = bandRejected && sim.CurrentOrbit is null;

        // 2. La prediccion corta sin muestras: no inventa un tramo que despues
        // el mapa dibuje con NaN.
        var prediction = TrajectoryPredictor.Predict(
            system,
            earth,
            new OrbitalState(sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity));
        bool predictionEmpty = prediction.Count == 0;

        // 3. Pedir rieles con la conica ausente vuelve a fisica sin colgarse:
        // la orbita de rieles es nula y el salto no se ejecuta.
        sim.Warp.SetIndex(6);
        _ = sim.Advance(0.05);
        bool railsToPhysics = sim.Mode == FlightMode.Physics && sim.Warp.IsPhysicsMode;

        // 4. El paso de fisica sigue finito: la ausencia de conica no toca la
        // posicion ni la velocidad integradas, y el modo no cambia.
        for (int i = 0; i < 5; i++)
        {
            sim.AdvancePhysics(0.02);
        }

        bool finiteState = MathUtil.IsFinite(sim.RigidBody.Position)
                           && MathUtil.IsFinite(sim.RigidBody.Velocity);
        bool stillPhysics = sim.Mode == FlightMode.Physics;
        bool noOrbitAfter = sim.CurrentOrbit is null;

        // 5. Apoapsis y periapsis: sin conica no hay elemento que dibujar; si
        // hubiera una, sus valores no pueden ser NaN.
        double apoapsis = sim.CurrentOrbit?.Apoapsis ?? 0.0;
        double periapsis = sim.CurrentOrbit?.Periapsis ?? 0.0;
        bool finiteElements = !double.IsNaN(apoapsis) && !double.IsNaN(periapsis);

        bool ok = rejected && predictionEmpty && railsToPhysics
                  && finiteState && stillPhysics && noOrbitAfter && finiteElements;

        GD.Print($"BANDTEST estado_limite rechazada={rejected} " +
                 $"orbita={(sim.CurrentOrbit is null ? "sin orbita" : "presente")} " +
                 $"prediccion={prediction.Count} rieles_a_fisica={railsToPhysics} " +
                 $"modo={sim.Mode} posicion_finita={MathUtil.IsFinite(sim.RigidBody.Position)} " +
                 $"velocidad_finita={MathUtil.IsFinite(sim.RigidBody.Velocity)} " +
                 $"apoapsis={(sim.CurrentOrbit is null ? "sin orbita" : BandValue(apoapsis))} " +
                 $"periapsis={(sim.CurrentOrbit is null ? "sin orbita" : BandValue(periapsis))}");

        GD.Print(ok ? "BANDTEST OK" : "BANDTEST FALLIDO");
        return ok ? 0 : 1;
    }

    /// <summary>
    /// Imprime un elemento orbital sin acentos y marca el NaN, que es lo que la
    /// escena no puede dejar pasar.
    /// </summary>
    private static string BandValue(double value)
        => double.IsNaN(value)
            ? "NaN"
            : value.ToString("0.###E0", System.Globalization.CultureInfo.InvariantCulture);
}
