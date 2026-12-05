using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CapsuleRecoveryPhysicsTests
{
    [Theory]
    [InlineData(1.0, 0.0, true, 7.8, 8.0)]
    [InlineData(1.0, 0.15, true, 7.8, 8.0)]
    [InlineData(2.0, 0.0, false, 250, 265)]
    [InlineData(2.0, 0.15, true, 10.5, 10.8)]
    public void LaMasaYLaActitudCambianLaRecuperacionContinua(
        double factorMasa, double actitud, bool ameriza, double impactoMinimo, double impactoMaximo)
    {
        var sim = Preparar(factorMasa, trayectoria: 0, actitud, "Earth");
        bool abierto = false, parcial = false, completo = false;
        double maximoInterior = 0;
        var capsula = sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");

        // Una sola trayectoria; la apertura se pide al cumplirse las reglas
        // y no se cambia a mano la velocidad, altura o fase.
        for (int i = 0; i < 10_000 && sim.Mode == FlightMode.Physics; i++)
        {
            if (!abierto)
                abierto = sim.Vessel.TryDeployParachutes(sim, out _);
            if (abierto)
            {
                parcial |= ParachuteRules.PhaseOf(sim) == ParachutePhase.Partial;
                completo |= ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
            }
            sim.AdvancePhysics(.05);
            maximoInterior = Math.Max(maximoInterior, capsula.Temperature);
        }

        Assert.Equal(ameriza, abierto);
        Assert.Equal(ameriza, parcial);
        Assert.Equal(ameriza, completo);
        Assert.Equal(ameriza ? FlightMode.Splashed : FlightMode.Destroyed, sim.Mode);
        Assert.InRange(sim.LastImpactSpeed, impactoMinimo, impactoMaximo);
        Assert.True(maximoInterior > 0);
    }

    [Fact]
    public void AnguloDeTrayectoriaYDeCabinaNoSonIntercambiables()
    {
        double baseT = Temperatura(Preparar(1, 0, 0, "Earth"));
        double soloActitud = Temperatura(Preparar(1, 0, .60, "Earth"));
        double soloTrayectoria = Temperatura(Preparar(1, .55, 0, "Earth"));
        double ambos = Temperatura(Preparar(1, .55, .60, "Earth"));
        double luna = Temperatura(Preparar(1, 0, 0, "Moon"));

        Assert.True(soloActitud > baseT + 30);
        Assert.True(soloTrayectoria > baseT + 30);
        Assert.True(ambos < Math.Min(soloActitud, soloTrayectoria) - 25);
        Assert.Equal(0, luna);
    }

    private static double Temperatura(FlightSimulator sim)
    {
        for (int i = 0; i < 40; i++) sim.AdvancePhysics(.05);
        return sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small").Temperature;
    }

    private static FlightSimulator Preparar(double factorMasa, double trayectoria, double actitud, string cuerpo)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var body = system.Require(cuerpo);
        double agua = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(a => system.IsWaterAt(earth, a));
        Vec2d posicion = Vec2d.FromAngle(agua, system.SurfaceRadiusAt(body, agua) + 12_000);
        Vec2d velocidadRelativa = Vec2d.FromAngle(agua + trayectoria, -825);
        var vessel = new Vessel("Recuperación de prueba");
        var capsule = PartCatalog.Require("capsule_small");
        vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, 0);
        vessel.AddPart(capsule with { DryMass = capsule.DryMass * factorMasa }, 0, 1);
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 1 + capsule.Height);
        vessel.SetEngines(false);
        var sim = new FlightSimulator(system, vessel, body,
            new OrbitalState(0, posicion, CoRotation.VelocityAt(body, posicion) + velocidadRelativa));
        sim.RigidBody.Angle = agua - Math.PI / 2 + actitud;
        return sim;
    }
}
