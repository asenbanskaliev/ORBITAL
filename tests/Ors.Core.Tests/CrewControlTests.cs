using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el control tripulado: una sonda vuela sola, una cápsula vacía no
/// responde a los controles y, sin control, el motor no empuja la nave.
/// </summary>
public class CrewControlTests
{
    /// <summary>
    /// Nave con motor, tanque con combustible y la pieza de mando indicada.
    /// Así la única diferencia entre una sonda y una cápsula es el módulo de
    /// mando que llevan.
    /// </summary>
    private static Vessel ShipWith(string commandPartId)
    {
        var vessel = new Vessel("Prueba");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require(commandPartId), 0, 6);
        vessel.SetEngines(true);
        return vessel;
    }

    [Fact]
    public void UnaSondaSinTripulacion_TieneControl()
    {
        var vessel = ShipWith("probe_core");
        var roster = CrewRoster.Of(vessel);

        Assert.True(CrewControl.HasControl(vessel, roster));
        Assert.Null(CrewControl.WhyNoControl(vessel, roster));
    }

    [Fact]
    public void UnaCapsulaSinTripulante_NoTieneControl()
    {
        var vessel = ShipWith("capsule_small");
        var roster = CrewRoster.Of(vessel);

        Assert.False(CrewControl.HasControl(vessel, roster));
        Assert.NotNull(CrewControl.WhyNoControl(vessel, roster));
    }

    [Fact]
    public void ConUnTripulanteAdentro_VuelveATenerControl()
    {
        var vessel = ShipWith("capsule_small");
        var roster = CrewRoster.Of(vessel);

        roster.Add(new CrewMember("Ana"));

        Assert.True(CrewControl.HasControl(vessel, roster));
        Assert.Null(CrewControl.WhyNoControl(vessel, roster));
    }

    [Fact]
    public void SinControl_ElMotorNoEmpuja()
    {
        var vessel = ShipWith("capsule_small");

        // Con control la misma nave acelera: la prueba no atribuye al montaje
        // la ausencia de empuje.
        var conControl = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(conControl, 1.0);
        conControl.Step(1.0, Vec2d.Zero);
        Assert.True(conControl.Velocity.Magnitude > 0.0);

        vessel.HasControl = false;

        var sinControl = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(sinControl, 1.0);
        sinControl.Step(1.0, Vec2d.Zero);

        Assert.Equal(Vec2d.Zero, sinControl.Velocity);
    }
}
