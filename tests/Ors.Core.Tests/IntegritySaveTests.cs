using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el daño sobreviva a guardar y cargar: una pieza golpeada no
/// puede volver intacta por el solo hecho de cerrar el juego.
/// </summary>
public class IntegritySaveTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static FlightSimulator Launched(Vessel vessel)
    {
        var earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 20_000, 0), new Vec2d(0, 500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    [Fact]
    public void GuardarYCargar_ConservaLaIntegridadDeCadaPieza()
    {
        var vessel = TestVessels.SingleStage();
        vessel.Parts[0].Integrity = 0.42;
        vessel.Parts[1].Integrity = 0.75;

        var sim = Launched(vessel);
        FlightSimulator loaded = SaveGameService.Load(SaveGameService.ToJson(SaveGameService.Capture(sim)), World);

        Assert.Equal(0.42, loaded.Vessel.Parts[0].Integrity, 9);
        Assert.Equal(0.75, loaded.Vessel.Parts[1].Integrity, 9);
        Assert.Equal(1.0, loaded.Vessel.Parts[2].Integrity, 9);
    }

    [Fact]
    public void UnaPartidaViejaSinIntegridad_SeLeeIntacta()
    {
        var sim = Launched(TestVessels.SingleStage());
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        // Se simula el formato anterior a P16 quitando el campo, con su coma.
        string sinIntegridad = System.Text.RegularExpressions.Regex.Replace(
            json,
            ",\\s*\"Integrity\":\\s*[0-9.]+",
            string.Empty);

        Assert.DoesNotContain("Integrity", sinIntegridad, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(sinIntegridad, World);

        Assert.All(loaded.Vessel.Parts, part => Assert.Equal(1.0, part.Integrity));
    }

    [Fact]
    public void UnaPiezaDesprendida_VuelveDesprendidaYConSuDanio()
    {
        var vessel = TestVessels.SingleStage();
        var tank = vessel.Parts.Single(part => part.Definition.Id == "tank_2x4");
        tank.Integrity = 0.0;
        vessel.BurnOff(tank);

        var sim = Launched(vessel);
        FlightSimulator loaded = SaveGameService.Load(SaveGameService.ToJson(SaveGameService.Capture(sim)), World);

        PartInstance? restored = loaded.Vessel.Parts.FirstOrDefault(part => part.Definition.Id == "tank_2x4");
        Assert.NotNull(restored);
        Assert.False(restored!.Attached);
        Assert.Equal(0.0, restored.Integrity);
    }
}
