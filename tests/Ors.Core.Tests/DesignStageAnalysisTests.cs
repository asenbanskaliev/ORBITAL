using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignStageAnalysisTests
{
    [Fact]
    public void DosEtapas_ReservanCombustibleYContabilizanLaMasaSuperior()
    {
        var v = new Vessel("Dos");
        double y = 0;
        foreach (string id in new[] {"engine_hawk","tank_2x4","decoupler_2x1","engine_hawk","tank_2x4","capsule_small"})
        {
            var d = PartCatalog.Require(id);
            v.AddPart(d, 0, y);
            y += d.Height;
        }
        Assert.True(v.Validate().IsValid);
        string before = VesselDesignStore.ToJson(v);
        var rows = DesignStageAnalysis.Evaluate(v);
        Assert.Equal(2, rows.Count);
        var engine = PartCatalog.Require("engine_hawk");
        for (int i = 0; i < 2; i++)
        {
            double mass = v.Parts.Where(p => p.StageIndex >= i).Sum(p => p.CurrentMass);
            double fuel = v.Stages[i].FuelMass;
            double expected = engine.Isp * MathUtil.G0 * Math.Log(mass / (mass - fuel));
            Assert.InRange(Math.Abs(rows[i].DeltaV - expected), 0, 1e-8);
            Assert.InRange(Math.Abs(rows[i].MassAtIgnition - mass), 0, 1e-8);
            Assert.InRange(Math.Abs(rows[i].ThrustToWeightAtOneG - engine.Thrust / mass), 0, 1e-8);
        }
        Assert.Equal(before, VesselDesignStore.ToJson(v));
        Assert.All(v.Parts, p => Assert.True(p.Attached));
    }

    [Fact]
    public void Solido_UsaDuracionYCaudalRealesNoElIspDeclarado()
    {
        var v = new Vessel("Sólido");
        var booster = PartCatalog.Require("booster_solid_1x2");
        v.AddPart(booster, 0, 0);
        v.AddPart(PartCatalog.Require("probe_core"), 0, booster.Height + 2);
        var row = Assert.Single(DesignStageAnalysis.Evaluate(v));
        double expected = booster.Thrust * MathUtil.G0 / (booster.FuelCapacity / booster.BurnSeconds)
            * Math.Log(v.TotalMass / (v.TotalMass - booster.FuelCapacity));
        Assert.InRange(Math.Abs(row.DeltaV - expected), 0, 1e-8);
        Assert.Equal(booster.BurnSeconds, row.BurnSeconds, 8);
        Assert.Equal(booster.Thrust / v.TotalMass, row.ThrustToWeightAtOneG, 8);
    }

    [Fact]
    public void MotorTapado_NoOfreceEmpujeNiReservaFicticia()
    {
        var v = new Vessel("Tapado");
        var engine = PartCatalog.Require("engine_hawk");
        v.AddPart(engine, 0, 0);
        v.AddPart(PartCatalog.Require("strut_1x1"), 0, engine.Height);
        v.AddPart(PartCatalog.Require("tank_2x4"), 0, engine.Height + 1);
        var row = Assert.Single(DesignStageAnalysis.Evaluate(v));
        Assert.Equal(1, row.CoveredEngines);
        Assert.Equal(0d, row.DeltaV);
        Assert.Equal(0d, row.ThrustToWeightAtOneG);
        Assert.Null(row.ThrustOffset);
        Assert.Null(row.ThrustCenterAtIgnition);
    }

    [Fact]
    public void Centros_ConservanElMomentoPonderadoYDesalineacion()
    {
        var vessel = new Vessel("Asimétrica");
        var first = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        var second = vessel.AddPart(PartCatalog.Require("engine_kolibri"), 3, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, first.Definition.Height);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, first.Definition.Height + 4);
        var row = Assert.Single(DesignStageAnalysis.Evaluate(vessel));
        var center = Assert.IsType<Vec2d>(row.ThrustCenterAtIgnition);
        var expected = (first.LocalCenter * first.Definition.Thrust + second.LocalCenter * second.Definition.Thrust)
            / (first.Definition.Thrust + second.Definition.Thrust);
        Assert.InRange((center - expected).Magnitude, 0, 1e-9);
        Assert.InRange((row.CenterOfMassAtIgnition - vessel.CenterOfMass).Magnitude, 0, 1e-9);
        Assert.Equal(center.X - row.CenterOfMassAtIgnition.X, row.ThrustOffset!.Value, 9);
    }

    [Fact]
    public void CombustibleSuperior_NoSeCuentaDosVeces()
    {
        var v = new Vessel("Alimentación superior");
        var engine = PartCatalog.Require("engine_hawk");
        v.AddPart(engine, 0, 0);
        v.AddPart(PartCatalog.Require("decoupler_2x1"), 0, engine.Height);
        v.AddPart(engine, 0, engine.Height + 1);
        v.AddPart(PartCatalog.Require("tank_2x4"), 0, engine.Height * 2 + 1);
        var rows = DesignStageAnalysis.Evaluate(v);
        Assert.Equal(2, rows.Count);
        Assert.True(rows[0].NeedsUpperLiquid);
        Assert.Equal(0d, rows[0].DeltaV);
        Assert.True(rows[1].DeltaV > 0);
        Assert.Empty(DesignStageAnalysis.Evaluate(new Vessel("Vacía")));
    }
}
