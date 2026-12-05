using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class WaveWaterTests
{
    private static Vessel Capsule()
    {
        var vessel = new Vessel("Cápsula");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        return vessel;
    }

    private static Vessel Ballast()
    {
        var vessel = new Vessel("Lastre");
        for (int i = 0; i < 4; i++) vessel.AddPart(PartCatalog.Require("tank_2x8"), 0, 8 * i);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 32);
        return vessel;
    }

    private static (SolarSystem World, CelestialBody Body, double Sea) World(string name = "Earth")
    {
        var world = new SolarSystem();
        var body = world.Add(name, 100000, 9.8);
        body.SeaLevel = 720;
        body.RotationPeriod = 86400;
        body.Atmosphere = new AtmosphereModel { Height = 7500, SurfaceDensity = .001 };
        world.Seal();
        return (world, body, body.Radius + body.SeaLevel.Value);
    }

    private static FlightSimulator Drop(Vessel vessel, string bodyName = "Earth")
    {
        var (world, body, sea) = World(bodyName);
        var position = Vec2d.FromAngle(.18, sea + 1.35);
        var velocity = CoRotation.VelocityAt(body, position) - position.Normalized * 2.4;
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0, position, velocity));
        sim.RigidBody.Angle = .18 - Math.PI / 2;
        return sim;
    }

    private static void UntilContact(FlightSimulator sim)
    {
        for (int i = 0; i < 100 && sim.Mode == FlightMode.Physics; i++)
            sim.AdvancePhysics(.025);
        Assert.Equal(FlightMode.Splashed, sim.Mode);
    }

    [Fact]
    public void Flotadores_SeInflanSoloDespuesDelContactoYNoRepetirAlCargar()
    {
        var sim = Drop(Capsule());
        var part = sim.Vessel.Parts.Single();
        double F(int i) => RecoveryFloatBags.Inflation(sim, part, i);
        Assert.All(Enumerable.Range(0, RecoveryFloatBags.Count), i => Assert.Equal(0, F(i)));
        UntilContact(sim);
        Assert.Equal(0, F(0));
        sim.AdvancePhysics(.25);
        Assert.Equal(0, F(0));
        for (int i = 0; i < 10; i++) sim.AdvancePhysics(.05);
        Assert.InRange(F(0), .001, .99);
        Assert.True(F(0) > F(4));
        double stopped = F(0);
        Assert.Equal(stopped, F(0));
        for (int i = 0; i < 60; i++) sim.AdvancePhysics(.05);
        Assert.All(Enumerable.Range(0, RecoveryFloatBags.Count), i => Assert.Equal(1, F(i)));
        sim.RestoreState(sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity,
            sim.RigidBody.Angle, FlightMode.Splashed, 0);
        Assert.Null(sim.OceanContactTime);
        Assert.Equal(1, F(0));
        Assert.Equal(0, F(-1));
        Assert.Equal(0, F(RecoveryFloatBags.Count));
        part.Attached = false;
        Assert.Equal(0, F(0));
    }

    [Fact]
    public void Flotadores_NoAparecenEnOtroCuerpo()
    {
        var sim = Drop(Capsule(), "MarCalmo");
        UntilContact(sim);
        Assert.Equal(0, RecoveryFloatBags.Inflation(sim, sim.Vessel.Parts.Single(), 0));
    }

    [Fact]
    public void Flotadores_FuerzaFisicaSoloSiEstanInfladosYSumergidos()
    {
        var sim = Drop(Capsule());
        var rigid = sim.RigidBody;
        double sea = sim.CurrentBody.Radius + sim.CurrentBody.SeaLevel!.Value;
        Assert.Equal(0, RecoveryFloatBags.Apply(sim, sea, 9.8).Volume);
        UntilContact(sim);
        Assert.Equal(0, RecoveryFloatBags.Apply(sim, sea, 9.8).Volume);
        Assert.Equal(Vec2d.Zero, rigid.AccumulatedForce);
        var position = new Vec2d(sea - .3, 0);
        // Carga amerizada: bolsas abiertas sin repetir el impacto.
        sim.RestoreState(sim.Time, position, CoRotation.VelocityAt(sim.CurrentBody, position),
            Math.PI / 2 - .40, FlightMode.Splashed, 0);
        rigid.ClearForces();
        var wet = RecoveryFloatBags.Apply(sim, sea, 9.8);
        Assert.True(wet.Volume > 0);
        Assert.True(Vec2d.Dot(rigid.AccumulatedForce, rigid.Position.Normalized) > 0);
        Assert.True(rigid.AccumulatedTorque < 0); // gira alejándose de invertida
        rigid.ClearForces();
        sim.RestoreState(sim.Time, position, CoRotation.VelocityAt(sim.CurrentBody, position),
            Math.PI / 2 + .40, FlightMode.Splashed, 0);
        RecoveryFloatBags.Apply(sim, sea, 9.8);
        Assert.True(rigid.AccumulatedTorque > 0);
        rigid.ClearForces();
        var dry = new Vec2d(sea + 5, 0);
        sim.RestoreState(sim.Time, dry, CoRotation.VelocityAt(sim.CurrentBody, dry),
            -Math.PI / 2, FlightMode.Splashed, 0);
        Assert.Equal(0, RecoveryFloatBags.Apply(sim, sea, 9.8).Volume);
        Assert.Equal(Vec2d.Zero, rigid.AccumulatedForce);
    }

    [Fact]
    public void Flotadores_VolumenMonotonoYRecorteContinuo()
    {
        var part = Capsule().Parts.Single();
        for (int i = 0; i < RecoveryFloatBags.Count; i++)
        {
            double previous = 0;
            for (int k = 0; k <= 100; k++)
            {
                var shape = RecoveryFloatBags.Shape(part, i, k / 100.0);
                Assert.True(shape.Volume >= previous && double.IsFinite(shape.Volume));
                previous = shape.Volume;
            }
        }
        Assert.Equal(0, RecoveryFloatBags.WetFraction(-2, 1));
        Assert.Equal(.5, RecoveryFloatBags.WetFraction(0, 1));
        Assert.Equal(1, RecoveryFloatBags.WetFraction(2, 1));
    }

    [Theory]
    [InlineData(false, -1.0)]
    [InlineData(false, 1.0)]
    [InlineData(false, -2.7)]
    [InlineData(false, 2.7)]
    [InlineData(true, -1.0)]
    [InlineData(true, 1.0)]
    [InlineData(true, -2.7)]
    [InlineData(true, 2.7)]
    public void Recuperacion_EnderezamientoSinForzarLaPose(bool central, double tilt)
    {
        var vessel = Capsule();
        if (central)
        {
            var capsule = vessel.Parts.Single();
            var module = vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id),
                capsule.GridX, capsule.GridY + capsule.Definition.Height);
            Assert.True(CentralRecoveryModule.Fits(module, capsule));
        }
        var (world, body, sea) = World();
        var position = Vec2d.FromAngle(.18, sea - .3);
        var velocity = CoRotation.VelocityAt(body, position);
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0, position, velocity));
        // Semilla de una partida ya amerizada: el banco no mueve la nave
        // ni cambia el ángulo durante los pasos de recuperación.
        sim.RestoreState(0, position, velocity, .18 - Math.PI / 2 + tilt, FlightMode.Splashed, 0);
        double initialError = Math.Abs(tilt), sumError = 0, peakDepth = 0;
        int late = 0;
        for (int step = 0; step < 1600; step++)
        {
            sim.AdvancePhysics(.05);
            Assert.Equal(FlightMode.Splashed, sim.Mode);
            Assert.True(double.IsFinite(sim.RigidBody.Angle));
            Assert.True(MathUtil.IsFinite(sim.RigidBody.Position));
            Assert.Null(sim.OceanContactTime);
            peakDepth = Math.Max(peakDepth, sea - sim.RigidBody.Position.Magnitude);
            if (step < 1200) continue;
            double upright = sim.RigidBody.Position.AngleRadians - Math.PI / 2;
            sumError += Math.Abs(MathUtil.AngleDifference(upright, sim.RigidBody.Angle));
            late++;
        }
        double mean = sumError / late;
        Assert.True(mean < .75 && mean < initialError * .75,
            $"central={central} giro={tilt:F2} error medio final={mean:F3} rad profundidad máxima={peakDepth:F3} m");
        Assert.InRange(sim.RigidBody.Position.Magnitude - sea, -2.5, 1.5);
    }

    [Theory]
    [InlineData(false, -1.0, .18)]
    [InlineData(false, -1.0, .41)]
    [InlineData(false, 1.0, .18)]
    [InlineData(false, 1.0, .41)]
    [InlineData(false, -2.7, .18)]
    [InlineData(false, -2.7, .41)]
    [InlineData(false, 2.7, .18)]
    [InlineData(false, 2.7, .41)]
    [InlineData(true, -1.0, .18)]
    [InlineData(true, -1.0, .41)]
    [InlineData(true, 1.0, .18)]
    [InlineData(true, 1.0, .41)]
    [InlineData(true, -2.7, .18)]
    [InlineData(true, -2.7, .41)]
    [InlineData(true, 2.7, .18)]
    [InlineData(true, 2.7, .41)]
    public void Recuperacion_SeEstabilizaDesdeImpactoConInfladoEnVuelo(bool central, double tilt, double angle)
    {
        var vessel = Capsule();
        var capsule = vessel.Parts.Single();
        if (central)
        {
            var module = vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id),
                capsule.GridX, capsule.GridY + capsule.Definition.Height);
            Assert.True(CentralRecoveryModule.Fits(module, capsule));
        }
        var (world, body, sea) = World();
        var position = Vec2d.FromAngle(angle, sea + 1.35);
        var velocity = CoRotation.VelocityAt(body, position) - position.Normalized * 2.4;
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0, position, velocity));
        sim.RigidBody.Angle = angle - Math.PI / 2 + tilt;

        Assert.Equal(0, RecoveryFloatBags.Inflation(sim, capsule, 0));
        UntilContact(sim);
        var contact = Assert.IsType<double>(sim.OceanContactTime);
        var impact = sim.LastImpactSpeed;
        Assert.True(impact > 0);
        Assert.Equal(0, RecoveryFloatBags.Inflation(sim, capsule, 0));
        Assert.False(sim.AdvancePhysics(.9).Splashed);
        double first = RecoveryFloatBags.Inflation(sim, capsule, 0);
        double last = RecoveryFloatBags.Inflation(sim, capsule, RecoveryFloatBags.Count - 1);
        Assert.True(first > last && first < 1);

        double error = 0;
        for (int step = 0; step < 1600; step++)
        {
            Assert.False(sim.AdvancePhysics(.05).Splashed);
            Assert.Equal(FlightMode.Splashed, sim.Mode);
            Assert.True(double.IsFinite(sim.RigidBody.Angle));
            Assert.True(MathUtil.IsFinite(sim.RigidBody.Position));
            if (step >= 1200)
                error += Math.Abs(MathUtil.AngleDifference(
                    sim.RigidBody.Position.AngleRadians - Math.PI / 2, sim.RigidBody.Angle));
        }
        double mean = error / 400;
        Assert.True(mean < .75 && mean < Math.Abs(tilt) * .75,
            $"central={central} giro={tilt:F2} fase inicial={angle:F2} error medio final={mean:F3} rad");
        Assert.Equal(1, RecoveryFloatBags.Inflation(sim, capsule, RecoveryFloatBags.Count - 1));
        Assert.Equal(contact, sim.OceanContactTime);
        Assert.Equal(impact, sim.LastImpactSpeed);
        Assert.InRange(sim.RigidBody.Position.Magnitude - sea, -2.5, 1.5);
    }

    [Fact]
    public void Flotadores_AumentanBrazoLateralSinCambiarVolumenNiAnclaje()
    {
        var vessel = Capsule();
        var capsule = vessel.Parts.Single();
        Assert.False(RecoveryFloatBags.NeedsWideSupport(vessel, capsule));
        var module = vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id),
            capsule.GridX, capsule.GridY + capsule.Definition.Height);
        Assert.True(RecoveryFloatBags.NeedsWideSupport(vessel, capsule));
        for (int i = 0; i < RecoveryFloatBags.Count; i++)
        {
            var normal = RecoveryFloatBags.Shape(capsule, i, 1);
            var wide = RecoveryFloatBags.Shape(capsule, i, 1, true);
            Assert.Equal(normal.Volume, wide.Volume);
            Assert.Equal(normal.AnchorX, wide.AnchorX);
            Assert.Equal(normal.AnchorY, wide.AnchorY);
            Assert.Equal(normal.Y, wide.Y);
            if (i != 2) Assert.True(Math.Abs(wide.X) > Math.Abs(normal.X));
            else Assert.Equal(normal, wide);
        }
        var left = RecoveryFloatBags.Shape(capsule, 0, 1, true);
        var right = RecoveryFloatBags.Shape(capsule, 4, 1, true);
        Assert.Equal(-left.X, right.X, 12);
        module.Attached = false;
        Assert.False(RecoveryFloatBags.NeedsWideSupport(vessel, capsule));
    }

    [Fact]
    public void LaOlaComparteRelojCosturaYLímite()
    {
        var (_, earth, sea) = World();
        var (_, calm, _) = World("MarCalmo");
        Assert.True(OceanSurface.HasWaves(earth));
        Assert.False(OceanSurface.HasWaves(calm));
        Assert.Equal(0, OceanSurface.HeightOffset(calm, sea, .2, 1));
        double first = OceanSurface.HeightOffset(earth, sea, .2, 1);
        Assert.Equal(first, OceanSurface.HeightOffset(earth, sea, .2, 1));
        Assert.NotEqual(first, OceanSurface.HeightOffset(earth, sea, .2, 1.04));
        Assert.InRange(Math.Abs(first - OceanSurface.HeightOffset(earth, sea, .2 + Math.Tau, 1)), 0, 1e-8);
        for (int i = -150; i < 150; i++)
            Assert.InRange(Math.Abs(OceanSurface.HeightOffset(earth, sea, i * .093, i * .271)),
                0, OceanSurface.MaxHeight + 1e-10);
    }

    [Fact]
    public void ImpactoOriginalYVolumenFirmadoNoRepitenEvento()
    {
        var wave = Drop(Capsule());
        var calm = Drop(Capsule(), "MarCalmo");
        UntilContact(wave);
        UntilContact(calm);
        Assert.Equal(calm.LastImpactSpeed, wave.LastImpactSpeed, 9);
        Assert.Equal(calm.RigidBody.Position, wave.RigidBody.Position);
        Assert.Equal(calm.RigidBody.Velocity, wave.RigidBody.Velocity);
        double contact = Assert.IsType<double>(wave.OceanContactTime);
        Assert.Equal(wave.Time, contact);
        double longitude = Assert.IsType<double>(wave.OceanContactLongitude);
        Assert.Equal(wave.RigidBody.Position.AngleRadians,
            MathUtil.NormalizeAngle(longitude + wave.CurrentBody.RotationAt(contact)), 9);
        Assert.Null(wave.OceanImmersion);
        Assert.Equal(0, wave.OceanImpactPeakVolume);
        Assert.Equal(0, wave.OceanImpactPeakVolumeRate);
        var impact = wave.LastImpactSpeed;
        Assert.False(wave.AdvancePhysics(.025).Splashed);
        var first = Assert.IsType<OceanImmersionSample>(wave.OceanImmersion);
        Assert.True(first.SubmergedVolume > 0 && first.VolumeRate > 0 && first.Time == contact);
        Assert.Equal(first.SubmergedVolume, wave.OceanImpactPeakVolume);
        Assert.Equal(first.VolumeRate, wave.OceanImpactPeakVolumeRate);
        bool hasNegative = false;
        double peakVolume = 0, peakRate = 0;
        for (int i = 0; i < 240; i++)
        {
            Assert.False(wave.AdvancePhysics(.05).Splashed);
            var sample = Assert.IsType<OceanImmersionSample>(wave.OceanImmersion);
            Assert.InRange(sample.SubmergedVolume, 0, Buoyancy.DisplacedVolume(wave.Vessel));
            Assert.True(double.IsFinite(sample.VolumeRate));
            hasNegative |= sample.VolumeRate < -.001;
            if (i == 9)
            {
                peakVolume = wave.OceanImpactPeakVolume;
                peakRate = wave.OceanImpactPeakVolumeRate;
                Assert.InRange(peakVolume, first.SubmergedVolume, Buoyancy.DisplacedVolume(wave.Vessel));
                Assert.True(peakRate >= first.VolumeRate);
            }
            else if (i > 9)
            {
                Assert.Equal(peakVolume, wave.OceanImpactPeakVolume);
                Assert.Equal(peakRate, wave.OceanImpactPeakVolumeRate);
            }
        }
        Assert.True(hasNegative);
        Assert.Equal(contact, wave.OceanContactTime);
        Assert.Equal(longitude, wave.OceanContactLongitude);
        Assert.Equal(impact, wave.LastImpactSpeed);
        wave.RestoreState(wave.Time, wave.RigidBody.Position, wave.RigidBody.Velocity,
            wave.RigidBody.Angle, FlightMode.Splashed, 0);
        Assert.Null(wave.OceanContactTime);
        Assert.Null(wave.OceanContactLongitude);
        Assert.Null(wave.OceanImmersion);
        Assert.Equal(0, wave.OceanImpactPeakVolume);
        Assert.Equal(0, wave.OceanImpactPeakVolumeRate);
        wave.AdvancePhysics(.025);
        Assert.Null(wave.OceanContactTime);
        Assert.Equal(0, wave.OceanImmersion!.Value.VolumeRate);
    }

    [Fact]
    public void CascoLigeroSeAsientaYElLastreSigueHundido()
    {
        var light = Drop(Capsule());
        var heavy = Drop(Ballast());
        UntilContact(light);
        UntilContact(heavy);
        double deepestLight = 0;
        double maxLateSpeed = 0;
        for (int i = 0; i < 800; i++)
        {
            light.AdvancePhysics(.05);
            if (i < 300) heavy.AdvancePhysics(.05);
            deepestLight = Math.Min(deepestLight, light.Altitude);
            if (i > 600) maxLateSpeed = Math.Max(maxLateSpeed, Math.Abs(light.VerticalSpeed));
        }
        Assert.Equal(FlightMode.Splashed, light.Mode);
        Assert.Equal(FlightMode.Splashed, heavy.Mode);
        Assert.InRange(light.Altitude, -2.0, .6);
        Assert.True(light.Altitude > deepestLight + .25);
        Assert.InRange(maxLateSpeed, .008, 1.4);
        Assert.True(heavy.Altitude < -2.0);
    }

    [Fact]
    public void LosDosFlancosProducenParRestauradorYArrastreDisipa()
    {
        var (world, earth, sea) = World();
        var vessel = Capsule();
        var position = Vec2d.FromAngle(0, sea - .22);
        var rigid = new RigidBody2D(position, CoRotation.VelocityAt(earth, position), vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };
        double upright = -Math.PI / 2;
        rigid.Angle = upright + .42;
        var held = OceanHydrodynamics.Apply(world, earth, vessel, rigid, sea, 9.8, 2);
        Assert.True(held.SubmergedVolume > 0);
        Assert.True(rigid.AccumulatedTorque < -0.02);
        rigid.ClearForces();
        rigid.Angle = upright - .42;
        OceanHydrodynamics.Apply(world, earth, vessel, rigid, sea, 9.8, 2);
        Assert.True(rigid.AccumulatedTorque > 0.02);
        var velocity = new Vec2d(3, -9);
        var drag = OceanHydrodynamics.WaterDrag(velocity, 5, .55);
        Assert.True(Vec2d.Dot(velocity, drag) < 0);
        Assert.Equal(Vec2d.Zero, OceanHydrodynamics.WaterDrag(Vec2d.Zero, 5, 1));
        Assert.Equal(Vec2d.Zero, OceanHydrodynamics.WaterDrag(velocity, 5, 0));
    }

    [Fact]
    public void EnCalmaElEquilibrioNoGeneraEnergiaNiGiroEspurios()
    {
        var (world, earth, sea) = World();
        earth.RotationPeriod = 0;
        var vessel = Capsule();
        double fraction = vessel.TotalMass / Buoyancy.DisplacedVolume(vessel);
        double height = PartCatalog.Require("capsule_small").Height;
        var position = new Vec2d(sea - (fraction - .5) * height, 0);
        var rigid = new RigidBody2D(position, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            Angle = -Math.PI / 2,
            LocalCenterOfMass = vessel.CenterOfMass,
        };
        double maxSpeed = 0;
        for (int i = 0; i < 1000; i++)
        {
            OceanHydrodynamics.Apply(world, earth, vessel, rigid, sea, 9.8, i * .05, waves: false);
            rigid.Step(.05, new Vec2d(-9.8, 0));
            maxSpeed = Math.Max(maxSpeed, rigid.Velocity.Magnitude);
        }
        Assert.InRange(maxSpeed, 0, .003);
        Assert.InRange(Math.Abs(rigid.AngularVelocity), 0, .00001);
        Assert.InRange((rigid.Position - position).Magnitude, 0, .004);
    }

    [Fact]
    public void SueloTerrestreYLunaNoRecibenContactoNiVolumenDeAgua()
    {
        var world = DefaultSolarSystem.Create();
        foreach (var body in new[] { world.Require("Earth"), world.Require("Moon") })
        {
            double angle = Enumerable.Range(0, 2048).Select(i => i * Math.Tau / 2048)
                .First(a => !world.IsWaterAt(body, a));
            double floor = world.SurfaceRadiusAt(body, angle);
            var position = Vec2d.FromAngle(angle, floor + .3);
            var velocity = CoRotation.VelocityAt(body, position) - position.Normalized * .6;
            var sim = new FlightSimulator(world, Capsule(), body, new OrbitalState(0, position, velocity));
            for (int i = 0; i < 50 && sim.Mode == FlightMode.Physics; i++)
            {
                Assert.False(sim.AdvancePhysics(.025).Splashed);
                Assert.Null(sim.OceanImmersion);
            }
            Assert.Equal(FlightMode.Landed, sim.Mode);
            Assert.Null(sim.OceanContactTime);
            Assert.Null(sim.OceanContactLongitude);
        }
    }

    [Fact]
    public void PausaYSubpasosNoAlteranTiempoNiDuplicanImpacto()
    {
        var a = Drop(Capsule());
        var b = Drop(Capsule());
        UntilContact(a);
        UntilContact(b);
        double contact = a.OceanContactTime!.Value;
        var frozen = (a.Time, a.RigidBody.Position, a.RigidBody.Velocity, a.OceanImmersion);
        a.Advance(0);
        Assert.Equal(frozen, (a.Time, a.RigidBody.Position, a.RigidBody.Velocity, a.OceanImmersion));
        a.Warp.SetIndex(a.Warp.MaxIndex);
        Assert.False(a.Warp.IsPhysicsMode);
        a.Advance(.05);
        Assert.Equal(FlightMode.Splashed, a.Mode);
        Assert.Equal(contact, a.OceanContactTime);
        b.AdvancePhysics(.05);
        a.Warp.SetIndex(1);
        Assert.True(a.Warp.IsPhysicsMode);
        a.Advance(.05);
        b.AdvancePhysics(.1);
        a.AdvancePhysics(2);
        for (int i = 0; i < 40; i++) b.AdvancePhysics(.05);
        Assert.Equal(b.Time, a.Time, 9);
        Assert.Equal(b.RigidBody.Position, a.RigidBody.Position);
        Assert.Equal(b.RigidBody.Angle, a.RigidBody.Angle, 12);
        var left = b.OceanImmersion!.Value;
        var right = a.OceanImmersion!.Value;
        Assert.Equal(left.Time, right.Time, 12);
        Assert.Equal(left.SubmergedVolume, right.SubmergedVolume, 10);
        Assert.Equal(left.VolumeRate, right.VolumeRate, 9);
    }
}
