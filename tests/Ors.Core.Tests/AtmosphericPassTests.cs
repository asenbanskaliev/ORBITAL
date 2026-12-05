using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class AtmosphericPassTests
{
    private static FlightSimulator Grazing(bool noDrag = false)
    {
        var world = new SolarSystem();
        var body = world.Add("Prueba", 1000, .01);
        body.Atmosphere = new AtmosphereModel { Height = 1000, SurfaceDensity = .00001, Curve = 2 };
        world.Seal();
        var vessel = TestVessels.SingleStage();
        vessel.SetEngines(false);
        var sim = new FlightSimulator(world, vessel, body,
            new OrbitalState(0, new Vec2d(2001, 0), new Vec2d(-20, 200)));
        if (noDrag) sim.Sandbox = sim.Sandbox with { NoAtmosphericDrag = true };
        return sim;
    }

    [Fact]
    public void PasoRasante_RegistraEntradaSalidaYDisipacionSinInventarImpacto()
    {
        var sim = Grazing();
        Assert.Null(sim.ActiveAtmosphericPass);
        double previousWork = 0;
        bool sawEntry = false;
        for (int i = 0; i < 500 && !sim.LastAtmosphericPass.HasValue; i++)
        {
            sim.AdvancePhysics(.02);
            if (sim.ActiveAtmosphericPass is { } pass)
            {
                sawEntry = true;
                Assert.False(pass.StartedInside);
                Assert.InRange(pass.StartAngleDegrees, -90, 0);
                Assert.True(pass.DragDissipationKJ >= previousWork);
                previousWork = pass.DragDissipationKJ;
            }
        }
        Assert.True(sawEntry);
        Assert.Null(sim.ActiveAtmosphericPass);
        var final = Assert.IsType<AtmosphericPassReport>(sim.LastAtmosphericPass);
        Assert.Equal(AtmosphericPassOutcome.Exited, final.Outcome);
        Assert.InRange(final.MinimumAltitude, 900, 999.999);
        Assert.True(final.EndTime > final.StartTime);
        Assert.True(final.PeakDynamicPressureKPa > 0);
        Assert.True(final.PeakDragAcceleration > 0);
        Assert.True(final.DragDissipationKJ > 0);
        Assert.Equal(AtmosphericExitKind.OpenToOpen, final.ExitKind);
        Assert.True(final.EntryOrbit.HasValue && final.ExitOrbit.HasValue);
        Assert.True(final.ExitOrbit!.Value.SpecificEnergy < final.EntryOrbit!.Value.SpecificEnergy);
        Assert.Equal(FlightMode.Physics, sim.Mode);
    }

    [Theory]
    [InlineData(false, false, 0, 0, AtmosphericExitKind.OpenToOpen)]
    [InlineData(false, true, 0, 20000, AtmosphericExitKind.OpenToClosed)]
    [InlineData(true, false, 20000, 0, AtmosphericExitKind.ClosedToOpen)]
    [InlineData(true, true, 20000, 18000, AtmosphericExitKind.ClosedLowerApoapsis)]
    [InlineData(true, true, 20000, 20000, AtmosphericExitKind.ClosedWithoutLowerApoapsis)]
    [InlineData(true, true, 20000, 19999.5, AtmosphericExitKind.ClosedWithoutLowerApoapsis)]
    public void CambioDeOrbita_ClasificaElResultadoSinAtribuirLaCausa(
        bool boundBefore, bool boundAfter, double apoBefore, double apoAfter, AtmosphericExitKind expected)
    {
        var before = new AtmosphericOrbitSnapshot(boundBefore, boundBefore ? -100 : 100, 1000, boundBefore ? apoBefore : null);
        var after = new AtmosphericOrbitSnapshot(boundAfter, boundAfter ? -120 : 80, 1000, boundAfter ? apoAfter : null);
        Assert.Equal(expected, AtmosphericOrbitSnapshot.Compare(before, after, false));
        Assert.Equal(AtmosphericExitKind.StartedInside, AtmosphericOrbitSnapshot.Compare(before, after, true));
        Assert.Equal(AtmosphericExitKind.Unknown, AtmosphericOrbitSnapshot.Compare(null, after, false));
    }

    [Fact]
    public void SinArrastre_MidePresionPeroNoAtribuyeFuerzaNiTrabajo()
    {
        var sim = Grazing(true);
        sim.AdvancePhysics(5);
        var report = Assert.IsType<AtmosphericPassReport>(sim.LastAtmosphericPass);
        Assert.Equal(AtmosphericPassOutcome.Exited, report.Outcome);
        Assert.True(report.PeakDynamicPressureKPa > 0);
        Assert.Equal(0d, report.PeakDragAcceleration);
        Assert.Equal(0d, report.DragDissipationKJ);
    }

    [Fact]
    public void AlRestaurar_NoSeReproduceLaPasadaAnterior()
    {
        var sim = Grazing();
        sim.AdvancePhysics(5);
        Assert.NotNull(sim.LastAtmosphericPass);
        sim.RestoreState(sim.Time, new Vec2d(1990, 0), new Vec2d(20, 0), 0, FlightMode.Physics, 0);
        Assert.Null(sim.LastAtmosphericPass);
        Assert.Null(sim.ActiveAtmosphericPass);
        sim.AdvancePhysics(.02);
        var report = Assert.IsType<AtmosphericPassReport>(sim.ActiveAtmosphericPass);
        Assert.True(report.StartedInside);
        Assert.True(report.StartAngleDegrees > 0);
    }

    [Theory]
    [InlineData("Earth")]
    [InlineData("Mars")]
    [InlineData("Venus")]
    [InlineData("Titan")]
    [InlineData("Jupiter")]
    [InlineData("Saturn")]
    [InlineData("Uranus")]
    [InlineData("Neptune")]
    public void AtmosferaDelCatalogo_DensidadDecreceYSeAnulaEnElBorde(string code)
    {
        var atmosphere = DefaultSolarSystem.Create().Require(code).Atmosphere;
        Assert.NotNull(atmosphere);
        Assert.True(atmosphere!.Height > 0);
        double previous = atmosphere.DensityAtHeight(0);
        Assert.True(previous > 0);
        for (int i = 1; i <= 256; i++)
        {
            double density = atmosphere.DensityAtHeight(atmosphere.Height * i / 256);
            Assert.InRange(density, 0, previous);
            previous = density;
        }
        Assert.Equal(0d, atmosphere.DensityAtHeight(atmosphere.Height));
        Assert.Equal(0d, atmosphere.DensityAtHeight(atmosphere.Height + 1));
    }

    [Theory]
    [InlineData("Moon")]
    [InlineData("Mercury")]
    public void CuerpoSinAire_NoCreaInformeAtmosferico(string code)
    {
        var world = DefaultSolarSystem.Create();
        var body = world.Require(code);
        var sim = new FlightSimulator(world, TestVessels.SingleStage(), body,
            new OrbitalState(0, new Vec2d(body.Radius + 10000, 0), new Vec2d(0, 100)));
        sim.Throttle = 0;
        sim.AdvancePhysics(.1);
        Assert.Null(sim.ActiveAtmosphericPass);
        Assert.Null(sim.LastAtmosphericPass);
    }
}
