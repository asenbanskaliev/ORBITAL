using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la flotabilidad: el agua empuja con el volumen sumergido, asi que
/// una nave menos densa que el mar flota y una mas densa se hunde. Amerizar
/// deja de congelar la nave en el punto de contacto.
/// </summary>
public class BuoyancyTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Nivel del mar por encima del relieve maximo del cuerpo de prueba.</summary>
    private const double SeaLevel = 700.0;

    /// <summary>Sistema de un solo cuerpo con mar en todo el ecuador.</summary>
    private static SolarSystem SystemWithSea()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Mar", Radius, Gravity);
        body.SeaLevel = SeaLevel;
        system.Seal();
        return system;
    }

    /// <summary>Cae en vertical desde una altura dada sobre la superficie del cuerpo.</summary>
    private static FlightSimulator DropFrom(SolarSystem system, CelestialBody body, Vessel vessel, double height)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Balsa de lastre: cuatro tanques llenos y una capsula. La capsula es
    /// obligatoria porque sin modulo de mando el contacto con el agua
    /// destruye la nave, y entonces no habria hundimiento que medir.
    /// </summary>
    private static Vessel Ballast()
    {
        var vessel = new Vessel("Lastre");
        vessel.AddPart(PartCatalog.Require("tank_2x8"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x8"), 0, 8);
        vessel.AddPart(PartCatalog.Require("tank_2x8"), 0, 16);
        vessel.AddPart(PartCatalog.Require("tank_2x8"), 0, 24);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 32);
        return vessel;
    }

    [Fact]
    public void UnaNaveLigera_FlotaYNoSeHunde()
    {
        var system = SystemWithSea();
        var body = system.Require("Mar");
        Vessel vessel = TestVessels.SingleStage();

        Assert.True(
            Buoyancy.CanFloat(vessel, Buoyancy.SeaWaterDensity),
            "la nave de prueba tiene que ser menos densa que el agua");

        var sim = DropFrom(system, body, vessel, 15.0);

        // Veinte segundos alcanzan para entrar al agua, hundirse, volver a subir
        // y quedar en reposo sobre la superficie. Con la masa seca real de la
        // cápsula el asentamiento es más profundo y más lento que con la
        // calibración anterior, así que diez segundos no llegaban a la
        // superficie. Con las tolerancias reales el impacto de agua del motor
        // Hawk es 16,5 m/s (5,5 x 3) y una caída de 20 m entra a 19,8 m/s: el
        // motor se desprende y el casco que queda, con menos reserva de empuje,
        // todavía no volvió a la superficie a los 20 s. 15 m entra a 16,9 m/s y
        // deja la nave entera, que es lo que esta prueba mide: la flotación, no
        // el daño por impacto.
        sim.AdvancePhysics(20.0);

        Assert.Equal(FlightMode.Splashed, sim.Mode);
        // Con la masa seca real de la cápsula el centro de masa queda unos
        // 0,96 m por debajo del nivel del mar: el empuje iguala al peso antes
        // de que el centro llegue a la superficie. Sigue flotando (no toca el
        // fondo), que es lo que esta prueba mide; el cero exacto era una
        // consecuencia de la masa calibrada anterior.
        Assert.InRange(sim.Altitude, -2.0, 1.0);

        double floor = body.Radius + system.TerrainHeightAt(body, 0);
        Assert.True(
            sim.RigidBody.Position.Magnitude > floor + 1.0,
            "la nave liviana no tiene que llegar al fondo del mar");
    }

    [Fact]
    public void UnaNaveMuyPesada_SeHunde()
    {
        var system = SystemWithSea();
        var body = system.Require("Mar");
        Vessel vessel = Ballast();

        Assert.True(
            Buoyancy.MeanDensity(vessel) > Buoyancy.SeaWaterDensity,
            "la balsa de lastre tiene que ser mas densa que el agua");
        Assert.False(Buoyancy.CanFloat(vessel, Buoyancy.SeaWaterDensity));

        var sim = DropFrom(system, body, vessel, 5.0);
        sim.AdvancePhysics(20.0);

        // Sigue en el agua, pero por debajo de la superficie y bajando: el
        // empuje del agua no alcanza para sostener su peso.
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        Assert.True(sim.VerticalSpeed < 0.0, "una nave mas densa que el agua sigue bajando");

        double surface = system.SurfaceRadiusAt(body, 0.0);
        double depth = surface - sim.RigidBody.Position.Magnitude;
        Assert.True(depth > 2.0, "una nave mas densa que el agua tiene que hundirse; quedo a " + depth.ToString("0.00") + " m");
    }

    [Fact]
    public void UnCuerpoSinAgua_NoRecibeEmpuje()
    {
        Vessel vessel = TestVessels.SingleStage();
        Vec2d up = Vec2d.Right;

        // La nave esta en el aire, con el agua diez metros mas abajo.
        var airborne = new Vec2d(Radius + 50.0, 0.0);
        double surfaceBelow = airborne.Magnitude - 10.0;

        Assert.Equal(0.0, Buoyancy.SubmergedFraction(vessel, airborne, surfaceBelow, Radius), 9);
        Assert.Equal(
            Vec2d.Zero,
            Buoyancy.Force(vessel, airborne, up, surfaceBelow, Buoyancy.SeaWaterDensity, Gravity));

        // Contraste: bien sumergida la fraccion es uno y el empuje no es nulo.
        double surfaceAbove = airborne.Magnitude + 500.0;

        Assert.Equal(1.0, Buoyancy.SubmergedFraction(vessel, airborne, surfaceAbove, Radius), 9);
        Assert.True(
            Buoyancy.Force(vessel, airborne, up, surfaceAbove, Buoyancy.SeaWaterDensity, Gravity).Magnitude > 0.0);
    }

    [Fact]
    public void AmerizarYaNoCongelaLaNave()
    {
        var system = SystemWithSea();
        var body = system.Require("Mar");
        // Misma caída de 15 m que la prueba anterior: entra al mar a 16,9 m/s,
        // por debajo del impacto que arranca el motor Hawk (16,5 m/s de
        // tolerancia en agua por el factor 3). El cuerpo llega entero para que
        // lo que se mida sea el contacto, no el desprendimiento.
        var sim = DropFrom(system, body, TestVessels.SingleStage(), 15.0);

        int guard = 0;
        while (sim.Mode == FlightMode.Physics && guard++ < 400)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        }

        Assert.Equal(FlightMode.Splashed, sim.Mode);

        // El contacto con el agua no anula la velocidad: la nave entra al mar
        // con lo que traia.
        Assert.True(
            System.Math.Abs(sim.VerticalSpeed) > 1.0,
            "amerizar no puede congelar la nave en la superficie");

        double splashAltitude = sim.Altitude;
        double lowest = splashAltitude;

        // Con la masa seca real de la cápsula el asentamiento tarda más que los
        // 200 pasos (~10 s) de la calibración anterior. 400 pasos dan el margen
        // para que la nave vuelva a la superficie con la misma regla.
        double settleStart = sim.Time;

        for (int i = 0; i < 400; i++)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
            lowest = System.Math.Min(lowest, sim.Altitude);
        }

        // La ventana de asentamiento son veinte segundos: 400 pasos del paso
        // documentado, 0,05 s. El literal va acá a proposito, porque las dos
        // llamadas de arriba leen el tope del simulador y con el tope mutado a
        // 0,5 s la ventana se vuelve diez veces mas larga sin que nada lo note
        // (diente corto del item 339, cerrado en el 587).
        Assert.Equal(20.0, sim.Time - settleStart, 6);

        // Se hunde un poco con el impulso de la entrada y despues el empuje la
        // devuelve a la superficie, donde queda en reposo.
        Assert.True(
            lowest < splashAltitude - 0.5,
            "la nave tiene que hundirse al entrar al agua y volver a subir");
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        // El centro de masa de un casco que flota queda levemente sumergido
        // (≈0,96 m con la masa real), no exactamente en el nivel del mar.
        Assert.InRange(sim.Altitude, -2.0, 1.0);
        Assert.True(sim.Speed < 0.01, $"la nave tiene que quedar en reposo; velocidad {sim.Speed:0.###} m/s");
    }
}
