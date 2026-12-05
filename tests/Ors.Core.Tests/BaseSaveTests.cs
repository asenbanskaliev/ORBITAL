using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el anclaje de una base sobreviva a guardar y cargar (unidad 2
/// del diseño de bases): la bandera <see cref="Vessel.IsAnchored"/> viaja como
/// un campo aditivo de la nave, una partida escrita antes de que existiera ese
/// campo abre con la nave sin anclar, y una flota conserva el anclaje de cada
/// nave por separado.
///
/// El cuerpo de prueba es seco a propósito: el anclaje rechaza el agua, así que
/// un mundo con mar haría depender la prueba del ángulo elegido.
/// </summary>
public class BaseSaveTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    private static SolarSystem DryWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Tierra", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave de descenso completa: módulo de base y módulo de mando. El mando va
    /// encima porque una pieza de mando tiene que quedar unida a la estructura.
    /// </summary>
    private static Vessel Lander(string name)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        return vessel;
    }

    /// <summary>
    /// Nave apoyada sobre la superficie del cuerpo de prueba. Es la forma de
    /// dejar una nave en modo <see cref="FlightMode.Landed"/> sin simular la
    /// caída: el modo y la posición son datos del vuelo, no de la regla.
    /// </summary>
    private static FlightSimulator LandedAt(
        Vessel vessel,
        SolarSystem system,
        CelestialBody body,
        double angle = 0.0)
    {
        Vec2d position = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle));
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, Vec2d.Zero));
        simulator.RestoreState(0, position, Vec2d.Zero, angle, FlightMode.Landed, 0);
        return simulator;
    }

    private static (SolarSystem World, CelestialBody Body) DryGround()
    {
        SolarSystem world = DryWorld();
        return (world, world.Require("Tierra"));
    }

    [Fact]
    public void UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada()
    {
        (SolarSystem world, CelestialBody body) = DryGround();

        FlightSimulator simulator = LandedAt(Lander("Base"), world, body);
        Assert.True(BaseRules.Anchor(simulator).Anchored);
        Assert.True(simulator.Vessel.IsAnchored);

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        // El archivo declara la versión del formato que esta compilación escribe;
        // el campo sólo aparece cuando la nave está anclada.
        Assert.Contains($"\"Version\": {SaveGameService.CurrentVersion}", json, System.StringComparison.Ordinal);
        Assert.Contains("\"IsAnchored\": true", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, world);

        // El modo de vuelo sigue siendo el apoyo: la base cargada no es una
        // nave en vuelo.
        Assert.Equal(FlightMode.Landed, loaded.Mode);
        Assert.True(loaded.Vessel.IsAnchored);

        // En carrera la base cargada sigue siendo una base y el jugador puede
        // soltarla: es la vuelta de la misma bandera.
        BaseRules.Release(loaded.Vessel);
        Assert.False(loaded.Vessel.IsAnchored);

        // Una nave que no está anclada no escribe el campo: no hay estado que
        // conservar y el archivo queda igual que antes de esta unidad.
        FlightSimulator suelta = LandedAt(Lander("Suelta"), world, body);
        Assert.False(suelta.Vessel.IsAnchored);
        Assert.DoesNotContain(
            "IsAnchored",
            SaveGameService.ToJson(SaveGameService.Capture(suelta)),
            System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar()
    {
        (SolarSystem world, CelestialBody body) = DryGround();

        // Un ángulo distinto de cero: con la nave derecha el archivo podría
        // perder la actitud y la prueba no lo notaría.
        const double Angle = 0.375;
        FlightSimulator simulator = LandedAt(Lander("Base"), world, body, Angle);
        Assert.True(BaseRules.Anchor(simulator).Anchored);
        Assert.Equal(Angle, simulator.RigidBody.Angle, 9);

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        FlightSimulator loaded = SaveGameService.Load(json, world);

        // Criterio 5: la actitud de la base sobrevive la ida y vuelta con una
        // tolerancia explícita de 1e-6, igual que la posición.
        Assert.Equal(FlightMode.Landed, loaded.Mode);
        Assert.True(loaded.Vessel.IsAnchored);
        Assert.True(
            System.Math.Abs(loaded.RigidBody.Angle - Angle) < 1e-6,
            $"el ángulo cargado ({loaded.RigidBody.Angle}) no coincide con {Angle}");
    }

    [Fact]
    public void UnaPartidaSinElCampo_AbreConLaNaveSinAnclar()
    {
        // Así se escribía una partida versión 2 antes de que el anclaje viajara
        // al archivo: sin IsAnchored. Al abrirla la nave queda como la construyó
        // su constructor, que es una nave no anclada.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Tierra",
              "PositionX": 100000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Landed",
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "base_core_2x2" },
                  { "DefinitionId": "probe_core" }
                ]
              }
            }
            """;

        (SolarSystem world, CelestialBody body) = DryGround();

        FlightSimulator loaded = SaveGameService.Load(json, world);

        Assert.Equal(FlightMode.Landed, loaded.Mode);
        Assert.False(loaded.Vessel.IsAnchored);
        Assert.Equal(body.CodeName, loaded.CurrentBody.CodeName);
    }

    [Fact]
    public void LaFlotaConservaElAnclajeDeCadaNave()
    {
        (SolarSystem world, CelestialBody body) = DryGround();

        FlightSimulator anchored = LandedAt(Lander("Base"), world, body);
        Assert.True(BaseRules.Anchor(anchored).Anchored);

        // La segunda nave está en el suelo pero no anclada: cada nave tiene su
        // propia bandera y el archivo no puede confundirlas.
        FlightSimulator loose = LandedAt(Lander("Suelta"), world, body);
        Assert.False(loose.Vessel.IsAnchored);

        var fleet = new VesselFleet(world);
        fleet.Adopt(anchored);
        fleet.Adopt(loose);

        string json = FleetSaveService.ToJson(FleetSaveService.Capture(fleet));

        // Una sola nave está anclada: sólo ella escribe el campo, y la otra no
        // hereda el anclaje de su vecina.
        Assert.Equal(1, CountOf(json, "\"IsAnchored\": true"));
        Assert.Equal(1, CountOf(json, "IsAnchored"));

        var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(json), world);

        Assert.Equal(2, loaded.Count);
        Assert.True(loaded[0].Vessel.IsAnchored);
        Assert.False(loaded[1].Vessel.IsAnchored);
    }

    private static int CountOf(string text, string fragment)
    {
        int count = 0;
        int index = 0;

        while ((index = text.IndexOf(fragment, index, System.StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += fragment.Length;
        }

        return count;
    }
}
