using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class FixedSolarPanelTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static (FlightSimulator Sim, PartInstance Panel, PartInstance Battery) Craft(
        bool day = true, bool connected = true, bool batteryConnected = true)
    {
        var vessel = new Vessel("Panel fijo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        var battery = vessel.AddPart(PartCatalog.Require("battery_1x1"), batteryConnected ? 1 : 50, 0);
        var panel = vessel.AddPart(PartCatalog.Require(FixedSolarPanel.Id), connected ? 0 : 20, 1, rotation: 0);
        var earth = World.Require("Earth");
        Vec2d sun = (World.Root.SolarSystemPosition(0) - earth.SolarSystemPosition(0)).Normalized;
        var state = new OrbitalState(0, sun * ((day ? 1 : -1) * (earth.Radius + 100_000)), sun.Perpendicular * 1_500);
        return (new FlightSimulator(World, vessel, earth, state), panel, battery);
    }

    [Theory]
    [InlineData(true, true, true, SolarPanelState.Lit, 2.5)]
    [InlineData(false, true, true, SolarPanelState.Shadow, .5)]
    [InlineData(true, false, true, SolarPanelState.Disconnected, .5)]
    [InlineData(true, true, false, SolarPanelState.NoBattery, .5)]
    public void LaFisicaUsaLuzYCircuitoSinAlterarLaSonda(
        bool day, bool connected, bool batteryConnected, SolarPanelState state, double expected)
    {
        var (sim, _, battery) = Craft(day, connected, batteryConnected);
        sim.Vessel.DrainPower(120);
        Assert.Equal(state, sim.SolarPanel.State);
        Assert.Equal(expected - .5, sim.SolarPanel.Rate, 9);
        sim.AdvancePhysics(1);
        Assert.Equal(expected, battery.Power, 8);
        Assert.Equal(.5, sim.Vessel.PowerGeneration, 9);
    }

    [Fact]
    public void UnaPartidaAntiguaConSondaSigueCargandoComoAntes()
    {
        const string old = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Vessel": {
                "Name": "Anterior al panel",
                "Parts": [
                  { "DefinitionId": "probe_core" },
                  { "DefinitionId": "battery_1x1", "GridX": 1 }
                ]
              }
            }
            """;
        var sim = SaveGameService.Load(old, World);
        sim.Vessel.DrainPower(120);
        Assert.Equal(SolarPanelState.Absent, sim.SolarPanel.State);
        sim.AdvancePhysics(1);
        Assert.Equal(.5, sim.Vessel.PowerStored, 8);
    }

    [Fact]
    public void NuncaSobrepasaLaCapacidadNiGeneraDesdeUnPanelDesprendido()
    {
        var (sim, panel, battery) = Craft();
        Assert.Equal(SolarPanelState.Full, sim.SolarPanel.State);
        sim.Vessel.DrainPower(.6);
        sim.AdvancePhysics(1);
        Assert.Equal(120, battery.Power, 9);

        panel.Attached = false;
        sim.Vessel.DrainPower(120);
        Assert.Equal(SolarPanelState.Absent, sim.SolarPanel.State);
        sim.AdvancePhysics(1);
        Assert.Equal(.5, battery.Power, 8);
    }

    [Theory]
    [InlineData(true, SolarPanelState.Lit)]
    [InlineData(false, SolarPanelState.Shadow)]
    public void GuardarVuelveConLaPiezaCargaYEstadoDerivado(bool day, SolarPanelState state)
    {
        var (sim, panel, _) = Craft(day);
        sim.Vessel.DrainPower(120);
        sim.AdvancePhysics(1);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, World);
        var reloaded = Assert.Single(loaded.Vessel.Parts, p => p.Definition.Id == FixedSolarPanel.Id);
        Assert.Equal(panel.Rotation, reloaded.Rotation);
        Assert.Equal(panel.GridY, reloaded.GridY);
        Assert.Equal(sim.Vessel.PowerStored, loaded.Vessel.PowerStored, 9);
        Assert.Equal(state, loaded.SolarPanel.State);
    }
}
