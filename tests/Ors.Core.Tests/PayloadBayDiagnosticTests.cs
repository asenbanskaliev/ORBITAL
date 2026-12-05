using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Persistence;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>Diagnóstico del carenado legado; no define las reglas de una bahía futura.</summary>
public class PayloadBayDiagnosticTests
{
    private static Vessel Carrier()
    {
        var vessel = new Vessel("Transporte de robot");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 2);
        return vessel;
    }

    private static Vessel Robot()
    {
        var vessel = new Vessel("Robot de exploración");
        AddRobot(vessel, 0, 0);
        return vessel;
    }

    private static void AddRobot(Vessel vessel, int x, int y, bool wide = false)
    {
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), x, y);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), x + 1, y);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), x, y + 1);
        vessel.AddPart(PartCatalog.Require("probe_core"), x + 1, y + 1);
        if (wide)
            vessel.AddPart(PartCatalog.Require("wheel_1x1"), x + 2, y);
    }

    [Fact]
    public void RobotIndependiente_Valido_ConMasaEnergiaYPlanoPropios()
    {
        var robot = VesselDesignStore.FromJson(VesselDesignStore.ToJson(Robot()));
        Assert.True(PartStructure.Validate(robot.Parts).IsValid);
        Assert.Equal(4, robot.Parts.Count);
        Assert.Equal(4.5, robot.TotalMass);
        Assert.Equal(120, robot.PowerCapacity);
        Assert.Equal(0.5, robot.PowerGeneration);
        Assert.Equal(2, robot.Parts.Count(part => part.Definition.Id == "wheel_1x1"));
    }

    [Theory]
    [InlineData(false, 2, 4)]
    [InlineData(true, 3, 5)]
    public void SuperponerAlCarenado_NoCreaUnInterior(bool wide, int width, int partCount)
    {
        var carrier = Carrier();
        AddRobot(carrier, 0, 2, wide);
        carrier = VesselDesignStore.FromJson(VesselDesignStore.ToJson(carrier));

        var fairing = Assert.Single(carrier.Parts, p => p.Definition.Id == "fairing_2x2");
        var robotParts = carrier.Parts.Skip(2).ToArray();
        Assert.Equal(partCount, robotParts.Length);
        Assert.Equal(width, robotParts.Max(p => p.GridX + p.Definition.Width) - robotParts.Min(p => p.GridX));
        var report = PartStructure.Validate(carrier.Parts);
        Assert.False(report.IsValid);
        // En ambos casos las cuatro piezas compactas pisan el carenado. La
        // rueda extra sobresale, pero no existe comprobación de vano interior.
        Assert.Equal(4, report.OverlappingPairs.Count(p => p.First == fairing.Id || p.Second == fairing.Id));
    }

    [Fact]
    public void SepararCarenado_DesprendeSuMasaComoEscombro_NoCreaRobotEnLaFlota()
    {
        var carrier = Carrier();
        double launchMass = carrier.TotalMass;
        var fairing = Assert.Single(carrier.Parts, p => p.Definition.Id == "fairing_2x2");
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var fleet = new VesselFleet(world);
        var sim = fleet.Add(carrier, earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), new Vec2d(0, 500)));

        Assert.True(ActivationZones.TryActivate(carrier, fairing, sim, out string reason), reason);
        Assert.False(fairing.Attached);
        Assert.Equal(launchMass - fairing.Definition.DryMass, carrier.TotalMass, precision: 9);
        Assert.Same(fairing, Assert.Single(sim.Debris).Part);
        Assert.Same(sim, Assert.Single(fleet.Vessels));

        var saved = FleetSaveService.FromJson(FleetSaveService.ToJson(FleetSaveService.Capture(fleet)));
        var loaded = Assert.Single(FleetSaveService.Restore(saved, world));
        Assert.DoesNotContain(loaded.Vessel.Parts, p => p.Attached && p.Definition.Id == "fairing_2x2");
        Assert.Equal(carrier.TotalMass, loaded.Vessel.TotalMass, precision: 9);
        Assert.False(ActivationZones.TryActivate(carrier, fairing, sim, out _));
    }
}
