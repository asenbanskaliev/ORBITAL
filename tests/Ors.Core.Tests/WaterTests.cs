using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el contacto con el agua: el mar tapa el terreno, un impacto que en
/// tierra destruye la nave en el mar solo la deja flotando, y desde el agua no
/// se despega.
/// </summary>
public class WaterTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Nivel del mar por encima del relieve maximo del cuerpo de prueba.</summary>
    private const double SeaLevel = 700.0;

    /// <summary>
    /// Sistema de un solo cuerpo con el nivel del mar indicado. El cuerpo es la
    /// raiz, asi que no necesita orbita.
    /// </summary>
    private static SolarSystem SystemWith(string code, double? seaLevel)
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add(code, Radius, Gravity);
        body.SeaLevel = seaLevel;
        system.Seal();
        return system;
    }

    /// <summary>Cae en vertical desde una altura dada sobre la superficie del cuerpo.</summary>
    private static FlightSimulator DropFrom(SolarSystem system, CelestialBody body, double height)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));
    }

    [Fact]
    public void SinAgua_ElContactoSigueSiendoAterrizaje()
    {
        var system = SystemWith("Tierra", seaLevel: null);
        var body = system.Require("Tierra");

        // Regresion: el camino de siempre, sin agua, sigue aterrizando.
        double terrain = system.TerrainHeightAt(body, 0);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(body.Radius + terrain + 1.0, 0), Vec2d.Zero));

        var result = sim.AdvancePhysics(10.0);

        Assert.False(body.HasWater);
        Assert.True(result.Landed);
        Assert.False(result.Splashed);
        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.Equal(0.0, sim.Speed, 9);
    }

    [Fact]
    public void EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza()
    {
        // La misma caida de 12,5 m: en tierra se destruye, en el mar flota.
        // El umbral de tierra es la tolerancia de choque de la nave, que es la
        // de su pieza mas fragil (el motor Hawk: 5,5 m/s), no la del mando. En
        // el agua ese umbral se multiplica por 3 (5,5 x 3 = 16,5 m/s), asi que
        // el impacto de la caida cae entre los dos y es lo que la prueba
        // compara.
        var land = SystemWith("Tierra", seaLevel: null);
        var landBody = land.Require("Tierra");
        double landSurface = landBody.Radius + land.TerrainHeightAt(landBody, 0);

        var landSim = new FlightSimulator(
            land,
            TestVessels.SingleStage(),
            landBody,
            new OrbitalState(0, new Vec2d(landSurface + 12.5, 0), Vec2d.Zero));

        var landResult = landSim.AdvancePhysics(10.0);

        Assert.True(landResult.Crashed, "15 m/s contra el suelo tiene que destruir la nave");
        Assert.Equal(FlightMode.Destroyed, landSim.Mode);

        var sea = SystemWith("Mar", SeaLevel);
        var seaBody = sea.Require("Mar");
        var seaSim = DropFrom(sea, seaBody, 12.5);

        var seaResult = seaSim.AdvancePhysics(20.0);

        Assert.False(seaResult.Crashed);
        Assert.True(seaResult.Splashed);
        Assert.Equal(FlightMode.Splashed, seaSim.Mode);
        Assert.True(seaSim.Speed < 0.01, $"la nave tiene que quedar en reposo; velocidad {seaSim.Speed:0.###} m/s");
        // El impacto cae entre la tolerancia de tierra y la del agua.
        Assert.True(seaSim.LastImpactSpeed > seaSim.CrashSpeed);
        Assert.True(seaSim.LastImpactSpeed < seaSim.CrashSpeed * seaBody.WaterImpactMultiplier);
    }

    [Fact]
    public void EnElMar_UnImpactoMuyViolentoDestruye()
    {
        var system = SystemWith("Mar", SeaLevel);
        var body = system.Require("Mar");
        var sim = DropFrom(system, body, 200.0);

        var result = sim.AdvancePhysics(30.0);

        Assert.True(result.Crashed);
        Assert.False(result.Splashed);
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.True(sim.LastImpactSpeed > sim.CrashSpeed * body.WaterImpactMultiplier);
    }

    [Fact]
    public void EnElMar_UnGolpeSobreElUmbralDeTierra_Ameriza()
    {
        var system = SystemWith("Mar", SeaLevel);
        var body = system.Require("Mar");
        var sim = DropFrom(system, body, 82.0);

        // El umbral se mide con la nave que llega, antes del dano: la tolerancia
        // de la pieza mas fragil del cohete (el motor Hawk, 5,5 m/s).
        double crashSpeed = sim.CrashSpeed;
        double landThreshold = crashSpeed * FlightSimulator.CatastrophicImpactFactor;
        double waterThreshold = landThreshold * body.WaterImpactMultiplier;

        var result = sim.AdvancePhysics(20.0);

        // 40 m/s pasa el umbral catastrofico de tierra (22 m/s) y sigue por
        // debajo del del agua (66 m/s): el factor del agua es lo unico que
        // separa el amerizaje de la destruccion.
        Assert.True(sim.LastImpactSpeed > landThreshold,
            $"el golpe tiene que destruir en tierra: {sim.LastImpactSpeed:0.00} contra {landThreshold:0.00}");
        Assert.True(sim.LastImpactSpeed < waterThreshold,
            $"el golpe no llega al umbral del agua: {sim.LastImpactSpeed:0.00} contra {waterThreshold:0.00}");
        Assert.False(result.Crashed);
        Assert.True(result.Splashed, $"modo={sim.Mode} v={sim.LastImpactSpeed:0.00}");
        Assert.Equal(FlightMode.Splashed, sim.Mode);
    }

    [Fact]
    public void Amerizado_NoSePuedeDespegar()
    {
        var system = SystemWith("Mar", SeaLevel);
        var body = system.Require("Mar");
        var sim = DropFrom(system, body, 12.0);

        sim.AdvancePhysics(10.0);
        Assert.Equal(FlightMode.Splashed, sim.Mode);

        sim.Launch();

        Assert.Equal(FlightMode.Splashed, sim.Mode);
    }

    [Fact]
    public void LaSuperficieDelMarTapaElTerreno()
    {
        var system = SystemWith("Mar", SeaLevel);
        var body = system.Require("Mar");
        double terrain = system.TerrainHeightAt(body, 0);

        Assert.True(terrain < SeaLevel, "el fondo tiene que quedar por debajo del nivel del mar");
        Assert.True(system.IsWaterAt(body, 0));
        Assert.Equal(body.Radius + SeaLevel, system.SurfaceRadiusAt(body, 0), 6);

        var sim = DropFrom(system, body, 5.0);
        sim.AdvancePhysics(20.0);

        Assert.Equal(FlightMode.Splashed, sim.Mode);
        // La nave flota con el centro de masa levemente sumergido; el nivel del
        // mar es el tope, no una cota exacta del centro.
        Assert.InRange(sim.RigidBody.Position.Magnitude, body.Radius + SeaLevel - 2.0, body.Radius + SeaLevel + 1.0);
        Assert.True(sim.RigidBody.Position.Magnitude > body.Radius + terrain,
            "la nave se apoya en el agua, no en el fondo");
    }

    [Fact]
    public void ElSistemaConservaElNivelDelMar()
    {
        var sea = SystemWith("Mar", SeaLevel);
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(sea));
        var seaBody = loaded.Require("Mar");

        Assert.True(seaBody.HasWater);
        Assert.Equal(SeaLevel, seaBody.SeaLevel!.Value, 6);

        var dry = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(SystemWith("Tierra", seaLevel: null)));
        var dryBody = dry.Require("Tierra");

        Assert.False(dryBody.HasWater);
        Assert.Null(dryBody.SeaLevel);
    }

    [Fact]
    public void LaTierraDelSistemaPorDefecto_TieneMarYRelieve()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        Assert.True(earth.MaxTerrainHeight > 0.0);
        Assert.True(earth.HasWater);
        Assert.True(earth.SeaLevel!.Value > 0.0);
        Assert.True(earth.SeaLevel.Value < earth.MaxTerrainHeight);
    }

    [Fact]
    public void LaTierraDelSistemaPorDefecto_TieneCosta()
    {
        // Con relieve y nivel del mar tiene que haber agua en unos angulos y
        // tierra en otros: si todo quedara sumergido no habria donde aterrizar.
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        int water = 0;
        int land = 0;

        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;

            if (system.IsWaterAt(earth, angle))
            {
                water++;
            }
            else
            {
                land++;
            }
        }

        Assert.True(water > 0, "la Tierra no tiene ninguna zona bajo el agua");
        Assert.True(land > 0, "la Tierra quedo completamente inundada");
    }
}
