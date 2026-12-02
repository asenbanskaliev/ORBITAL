using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Paso de impacto: se cumple cuando la nave acaba de tocar el terreno con una
/// velocidad de contacto dentro de la tolerancia.
///
/// Las formas de no cumplirlo se miden contra caídas reales y no contra vuelos
/// colocados a mano: el simulador sólo publica la velocidad del último impacto
/// después de un contacto de verdad, así que una prueba que no caiga no estaría
/// midiendo el paso. La caída suave se reutiliza con dos tolerancias, una por
/// encima y otra por debajo de la velocidad medida, para que el borde de la
/// comparación quede a la vista y no se confunda con «siempre verdadero» ni con
/// «siempre falso».
/// </summary>
public class ImpactStepTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo único sin agua ni atmósfera: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Deja caer la nave en vertical desde la altura pedida, con la actitud
    /// alineada a la vertical radial, y avanza hasta el contacto. La nave que se
    /// usa es la de <see cref="TestVessels.SingleStage"/>: su tolerancia de
    /// choque la publica el simulador en `CrashSpeed`, así que la prueba puede
    /// exigir que la caída no destruya la nave sin escribir la cifra a mano.
    /// </summary>
    private static FlightSimulator LandedFrom(SolarSystem system, double height)
    {
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));

        sim.RigidBody.Angle = -System.Math.PI / 2.0;
        sim.AdvancePhysics(1.0);

        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.InRange(sim.LastImpactSpeed, 0.5, sim.CrashSpeed);
        return sim;
    }

    /// <summary>
    /// Nave que cae al mar desde cinco centímetros sobre la superficie del agua
    /// de la Tierra. La altura es la misma que la de la caída suave: lo único
    /// que cambia es que abajo hay agua y no terreno.
    /// </summary>
    private static FlightSimulator SplashedIn(SolarSystem system, CelestialBody body)
    {
        double angle = 0.0;

        for (int i = 0; i < 720; i++)
        {
            double candidate = i * System.Math.Tau / 720.0;

            if (system.IsWaterAt(body, candidate))
            {
                angle = candidate;
                break;
            }
        }

        double radius = system.SurfaceRadiusAt(body, angle) + 0.05;
        Vec2d position = Vec2d.FromAngle(angle, radius);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, position, TestVessels.SurfaceVelocity(body, position)));

        sim.AdvancePhysics(0.5);

        Assert.Equal(FlightMode.Splashed, sim.Mode);
        return sim;
    }

    [Fact]
    public void UnContactoPorDebajoDeLaTolerancia_Cumple()
    {
        var system = FlatWorld();
        var step = new ImpactStep("step_toque", "Posarse a 5 m/s o menos.", 5.0);

        // Un metro de caída son 4,4 m/s: por debajo de la tolerancia y también
        // por debajo de la tolerancia de choque de la nave.
        var sim = LandedFrom(system, 1.0);

        Assert.InRange(sim.LastImpactSpeed, 4.0, 5.0);
        Assert.True(step.IsMet(sim));
    }

    [Fact]
    public void UnContactoPorEncimaDeLaTolerancia_NoCumple()
    {
        var system = FlatWorld();

        // La misma caída de la prueba anterior: el golpe no cambia, sólo la
        // tolerancia que se le pide.
        var sim = LandedFrom(system, 1.0);
        var strict = new ImpactStep("step_toque", "Posarse a 1 m/s o menos.", 1.0);

        Assert.False(strict.IsMet(sim));

        // Y el mismo vuelo sí cumple una tolerancia por encima de la velocidad
        // medida: si no, la prueba no distinguiría el borde de un paso que
        // devuelve siempre falso después de aterrizar.
        var loose = new ImpactStep("step_toque", "Posarse a 5 m/s o menos.", sim.LastImpactSpeed + 0.5);
        Assert.True(loose.IsMet(sim));
    }

    [Fact]
    public void UnContactoJustoEnLaTolerancia_Cumple()
    {
        var system = FlatWorld();

        // La misma caída suave, con la velocidad medida como tolerancia: el
        // contacto queda justo en el borde y el paso tiene que aceptarlo.
        // "Dentro de la tolerancia" incluye la igualdad; si la comparación la
        // dejara afuera, este vuelo no cumpliría.
        var sim = LandedFrom(system, 1.0);
        var step = new ImpactStep("step_toque", "Posarse justo en la velocidad medida.", sim.LastImpactSpeed);

        Assert.True(step.IsMet(sim));
    }

    [Fact]
    public void SinImpactoRegistrado_NoCumple()
    {
        var system = FlatWorld();
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);
        var step = new ImpactStep("step_toque", "Posarse a 50 m/s o menos.", 50.0);

        // En el aire: no tocó nada y el simulador no registró ningún impacto.
        var flying = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + 100.0, 0), Vec2d.Zero));

        Assert.Equal(FlightMode.Physics, flying.Mode);
        Assert.Equal(0.0, flying.LastImpactSpeed, 9);
        Assert.False(step.IsMet(flying));

        // Apoyada por una carga, no por un golpe: el modo es el mismo que deja
        // un aterrizaje, pero no hay velocidad de contacto que evaluar. Con una
        // tolerancia enorme, un paso que sólo mirara el modo daría verdadero.
        flying.RestoreState(0, new Vec2d(surface, 0), Vec2d.Zero, 0, FlightMode.Landed, 0);

        Assert.Equal(FlightMode.Landed, flying.Mode);
        Assert.Equal(0.0, flying.LastImpactSpeed, 9);
        Assert.False(step.IsMet(flying));
    }

    [Fact]
    public void Amerizar_NoCumple()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var step = new ImpactStep("step_toque", "Posarse a 5 m/s o menos.", 5.0);

        var sim = SplashedIn(system, earth);

        // El agua registra la velocidad de contacto igual que el terreno: lo que
        // decide el paso es el modo, no el número. Se comprueba que el número
        // esté dentro de la tolerancia para que el rojo no venga de ahí.
        Assert.InRange(sim.LastImpactSpeed, 0.1, 5.0);
        Assert.False(step.IsMet(sim));
    }

    [Fact]
    public void UnaToleranciaNoPositiva_SeRechaza()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ImpactStep("step_toque", "Posarse suave.", 0.0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ImpactStep("step_toque", "Posarse suave.", -1.0));
    }
}
