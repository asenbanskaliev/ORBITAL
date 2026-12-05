using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica separacion con impulso real y control de actitud con combustible.
///
/// Antes, separar una etapa soltaba peso sin empujar nada, y girar en el vacio
/// era gratis: el RCS no gastaba ni hacia falta.
/// </summary>
public class SeparationAndRcsTests
{
    private static FlightSimulator InOrbit(Vessel vessel, out SolarSystem system)
    {
        system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), new Vec2d(0, 1200)));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.7, 0.0)]
    [InlineData(-2.1, 0.4)]
    [InlineData(1.9, -0.8)]
    public void Separacion_ConservaMasaMomentoYPosicionMaterial(double angle, double spin)
    {
        var vessel = TestVessels.TwoStage();
        var sim = InOrbit(vessel, out _);
        var rigid = sim.RigidBody;
        rigid.Angle = angle;
        rigid.AngularVelocity = spin;
        double mass = vessel.TotalMass;
        Vec2d momentum = rigid.Velocity * mass;
        var centers = vessel.Parts.Where(p => p.Attached).ToDictionary(
            p => p.Id, p => rigid.LocalPointToWorld(p.LocalCenter - rigid.LocalCenterOfMass));
        StageSeparation separation = sim.SeparateStage();
        Assert.True(separation.Separated);
        Assert.Equal(mass, rigid.Mass + sim.Debris.Sum(d => d.Body.Mass), 8);
        Vec2d after = sim.Debris.Aggregate(rigid.Velocity * rigid.Mass,
            (sum, d) => sum + d.Body.Velocity * d.Body.Mass);
        Assert.InRange((after - momentum).Magnitude, 0, 1e-7);
        foreach (var part in vessel.Parts.Where(p => p.Attached))
            Assert.InRange((rigid.LocalPointToWorld(part.LocalCenter - rigid.LocalCenterOfMass)
                - centers[part.Id]).Magnitude, 0, 1e-7);
        foreach (var debris in sim.Debris)
            Assert.InRange((debris.Body.Position - centers[debris.Part.Id]).Magnitude, 0, 1e-7);
    }

    [Fact]
    public void PrevisionDeEtapa_NoMutaYCoincideConElImpulsoReal()
    {
        var vessel = TestVessels.TwoStage();
        var sim = InOrbit(vessel, out _);
        var before = vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel)).ToArray();
        int stage = vessel.ActiveStageIndex;
        var predicted = vessel.PreviewStageSeparation();
        Assert.Equal(before, vessel.Parts.Select(p => (p.Id, p.Attached, p.EngineOn, p.Fuel)).ToArray());
        Assert.Equal(stage, vessel.ActiveStageIndex);
        Assert.Empty(sim.Debris);
        var actual = sim.SeparateStage();
        Assert.Equal(actual.SeparatedMass, predicted.SeparatedMass, 9);
        Assert.Equal(actual.RemainingMass, predicted.RemainingMass, 9);
        Assert.Equal(actual.SeparationSpeed, predicted.SeparationSpeed, 9);
        Assert.Equal(actual.DeltaV, predicted.DeltaV, 9);
    }

    [Fact]
    public void SepararEtapa_EmpujaLaNaveHaciaAdelante()
    {
        var vessel = TestVessels.TwoStage();
        var sim = InOrbit(vessel, out _);

        Vec2d before = sim.RigidBody.Velocity;
        StageSeparation separation = sim.SeparateStage();

        Assert.True(separation.Separated);
        Assert.True(separation.DeltaV > 0, $"delta-v {separation.DeltaV}");

        Vec2d gained = sim.RigidBody.Velocity - before;
        Assert.Equal(separation.DeltaV, gained.Magnitude, 6);

        // El empuje va en el eje de la nave, hacia el morro.
        Vec2d forward = Vec2d.FromAngle(sim.RigidBody.Angle + System.Math.PI / 2.0);
        Assert.Equal(1.0, Vec2d.Dot(gained.Normalized, forward), 6);
    }

    [Fact]
    public void ElImpulso_DependeDeLasMasas()
    {
        var vessel = TestVessels.TwoStage();
        var sim = InOrbit(vessel, out _);

        double separatedMass = vessel.Stages[0].Parts.Sum(p => p.CurrentMass);
        double remainingMass = vessel.TotalMass - separatedMass;

        StageSeparation separation = sim.SeparateStage();

        Assert.Equal(separatedMass, separation.SeparatedMass, 6);
        Assert.Equal(remainingMass, separation.RemainingMass, 6);
        Assert.Equal(2.5, separation.SeparationSpeed, 6);
        Assert.Equal(separatedMass / remainingMass * 2.5, separation.DeltaV, 6);
    }

    [Fact]
    public void SepararSinEtapa_NoHaceNada()
    {
        var vessel = TestVessels.SingleStage();
        var sim = InOrbit(vessel, out _);

        // Una sola etapa sin separador: no hay nada que descartar con impulso.
        Vec2d before = sim.RigidBody.Velocity;
        StageSeparation separation = sim.SeparateStage();

        Assert.True(separation.Separated);
        Assert.Equal(0.0, separation.SeparationSpeed, 6);
        Assert.Equal(0.0, separation.DeltaV, 6);
        Assert.True((sim.RigidBody.Velocity - before).Magnitude < 1e-9);
    }

    [Fact]
    public void SinPropulsoresRcs_ElRcsNoGira()
    {
        // El RCS no es la unica fuente de par —la pieza de mando gira la nave
        // sin propulsores (ControlTorqueTests)—, pero esta valvula no abre si
        // la nave no lleva ninguna: no consume y no aporta par.
        var vessel = TestVessels.SingleStage();
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

        Assert.False(vessel.HasReactionControl);

        double consumed = vessel.ApplyReactionControl(body, 1.0, 2.5, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
    }

    [Fact]
    public void ConPropulsoresRcs_GiraYConsume()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);

        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

        Assert.True(vessel.HasReactionControl);

        double fuelBefore = vessel.FuelMass;
        double consumed = vessel.ApplyReactionControl(body, 1.0, 2.5, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.True(consumed > 0, "el RCS tiene que gastar combustible");
        Assert.Equal(fuelBefore - consumed, vessel.FuelMass, 9);
        Assert.NotEqual(0.0, body.AngularVelocity);
    }

    [Fact]
    public void ElRcs_NoUsaCombustibleDeOtraEtapa()
    {
        var vessel = TestVessels.TwoStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);

        // Se vacia solo la etapa activa: la de arriba conserva su combustible.
        foreach (var part in vessel.Parts.Where(p => p.Fuel > 0 && p.StageIndex == vessel.ActiveStageIndex))
        {
            part.Fuel = 0;
        }

        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

        vessel.ApplyReactionControl(body, 1.0, 2.5, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, body.AngularVelocity, 9);
    }

    [Fact]
    public void SinCombustible_ElRcsNoGira()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 7);
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0.5, 7);

        foreach (var part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

        double consumed = vessel.ApplyReactionControl(body, 1.0, 2.5, 0.05);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
    }
}
