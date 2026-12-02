using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Salto a superficie por el mismo camino del núcleo que usa la tecla del
    /// jugador: <see cref="Teleport.TryTeleportToSurface"/> con la longitud
    /// donde está la nave. Es la mitad que faltaba del teletransporte, que sólo
    /// ofrecía órbita.
    ///
    /// Fija tres cosas a nivel de escena, que es donde se ve el efecto:
    ///
    /// - en tierra firme la nave queda apoyada en el relieve de su longitud, sin
    ///   velocidad y en modo <see cref="FlightMode.Landed"/>;
    /// - sobre el mar la superficie es el agua y no el fondo, y el paso de
    ///   simulación la pasa a <see cref="FlightMode.Splashed"/> en vez de
    ///   dejarla congelada sobre el océano como si fuera suelo;
    /// - con la nave destruida el traslado se rechaza con motivo, que es el
    ///   texto que la escena muestra después de «No se pudo teletransportar: ».
    /// </summary>
    private static int RunTeleportSurfaceTest()
    {
        const double frame = 0.02;
        const int samples = 720;

        var system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        // 1. Tierra firme: se conserva la longitud y la nave se apoya en el
        // relieve de ese ángulo, no en el radio nominal del cuerpo.
        double dry = DryAngle(system, earth);
        FlightSimulator drySim = Orbiting(system, earth, dry);
        bool dryMoved = Teleport.TryTeleportToSurface(
            drySim,
            drySim.CurrentBody,
            MathUtil.NormalizeAngle(drySim.RigidBody.Position.AngleRadians),
            out string dryReason);

        double dryRadius = drySim.RigidBody.Position.Magnitude;
        double dryExpected = system.SurfaceRadiusAt(earth, dry);
        double dryAngle = MathUtil.NormalizeAngle(drySim.RigidBody.Position.AngleRadians);

        bool dryOk = dryMoved
                     && string.IsNullOrEmpty(dryReason)
                     && drySim.Mode == FlightMode.Landed
                     && System.Math.Abs(dryRadius - dryExpected) < 1e-6
                     && System.Math.Abs(dryAngle - MathUtil.NormalizeAngle(dry)) < 1e-9
                     && drySim.Speed < 1e-9
                     && System.Math.Abs(drySim.Altitude) < 1e-6;

        GD.Print($"TELEPORTTEST 1 tierra cuerpo={earth.CodeName} modo={drySim.Mode} " +
                 $"radio={dryRadius:0.000} esperado={dryExpected:0.000} " +
                 $"altura={drySim.Altitude:0.000000} velocidad={drySim.Speed:0.000000} " +
                 $"longitud={dryAngle:0.000000} motivo=\"{dryReason}\" ok={dryOk}");

        // 2. Mar: se cuenta qué parte de la vuelta es agua, que es la chance de
        // caer en el océano si se teletransporta a una longitud al azar.
        double sea = 0.0;
        int wet = 0;

        for (int i = 0; i < samples; i++)
        {
            double angle = i * System.Math.Tau / samples;

            if (system.IsWaterAt(earth, angle))
            {
                wet++;

                if (wet == 1)
                {
                    sea = angle;
                }
            }
        }

        FlightSimulator seaSim = Orbiting(system, earth, sea);
        bool seaMoved = Teleport.TryTeleportToSurface(
            seaSim,
            seaSim.CurrentBody,
            MathUtil.NormalizeAngle(seaSim.RigidBody.Position.AngleRadians),
            out string seaReason);

        double seaRadius = seaSim.RigidBody.Position.Magnitude;
        double seaExpected = earth.Radius + (earth.SeaLevel ?? 0.0);
        FlightMode landMode = seaSim.Mode;
        seaSim.AdvancePhysics(frame);

        bool seaOk = seaMoved
                     && string.IsNullOrEmpty(seaReason)
                     && System.Math.Abs(seaRadius - seaExpected) < 1e-6
                     && seaSim.Mode == FlightMode.Splashed;

        GD.Print($"TELEPORTTEST 2 mar muestras={samples} mojadas={wet} " +
                 $"porcentaje={100.0 * wet / samples:0.0} nivel={Number(earth.SeaLevel)} " +
                 $"radio={seaRadius:0.000} esperado={seaExpected:0.000} " +
                 $"modo_apoyo={landMode} modo_paso={seaSim.Mode} ok={seaOk}");

        // 3. Nave destruida: el traslado no se aplica y devuelve el motivo, para
        // que la tecla avise en vez de mover algo que ya no vuela.
        FlightSimulator deadSim = Orbiting(system, earth, dry);
        deadSim.RestoreState(
            deadSim.Time,
            deadSim.RigidBody.Position,
            Vec2d.Zero,
            0.0,
            FlightMode.Destroyed,
            0);
        Vec2d deadPosition = deadSim.RigidBody.Position;

        bool refused = !Teleport.TryTeleportToSurface(deadSim, earth, dry, out string refusal);
        bool refusalOk = refused
                         && !string.IsNullOrEmpty(refusal)
                         && deadSim.Mode == FlightMode.Destroyed
                         && (deadSim.RigidBody.Position - deadPosition).Magnitude < 1e-9;

        GD.Print($"TELEPORTTEST 3 rechazo={refused} motivo=\"{refusal}\" " +
                 $"modo={deadSim.Mode} quieta={refusalOk}");

        bool ok = dryOk && seaOk && refusalOk;
        GD.Print(ok ? "TELEPORTTEST OK" : "TELEPORTTEST FALLIDO");
        return ok ? 0 : 1;
    }

    /// <summary>
    /// Nave en órbita circular de 100 km sobre el cuerpo, en la longitud pedida.
    /// Es el estado del que parte el jugador cuando pide el salto.
    /// </summary>
    private static FlightSimulator Orbiting(SolarSystem system, CelestialBody body, double longitude)
    {
        var sim = new FlightSimulator(
            system,
            DemoRocket.Build(),
            body,
            new OrbitalState(0, Vec2d.FromAngle(longitude, body.Radius + 100_000.0), Vec2d.Zero));

        sim.SetOrbit(100_000.0, longitude);
        return sim;
    }
}
