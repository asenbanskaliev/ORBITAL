using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el aborto de lanzamiento (LES): activarlo desprende la cápsula del
/// resto del cohete y apaga los motores de la etapa, sólo funciona si la torre
/// de escape está unida y se puede usar una sola vez.
///
/// En la obra de referencia lo resuelve <c>modulo de escape de lanzamiento</c>
/// (<c>modulo de escape de lanzamiento.cs</c>): apaga todos los motores de la nave y
/// después baja por las uniones desde la pieza del LES hasta el primer
/// <c>modulo de separacion</c> marcado con <c>activatedByLES</c>
/// (<c>modulo de escape de lanzamiento.cs</c>), que es el que separa la cápsula. Ahí
/// el uso único no es un contador: al cortar esa unión ya no queda punto de
/// desprendimiento debajo y el segundo intento no separa nada. Acá el estado
/// también se deriva de la estructura (ver <see cref="AbortRules"/>).
/// </summary>
public class AbortTests
{
    /// <summary>
    /// Cohete de una etapa con la torre de escape sobre la cápsula. La cápsula
    /// ocupa de y=6 a y=8, así que la torre se apoya en su cara superior.
    /// </summary>
    private static Vessel WithEscapeTower()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 8);
        return vessel;
    }

    [Fact]
    public void SinTorreDeEscape_NoSePuedeAbortar()
    {
        var vessel = TestVessels.SingleStage();
        double thrustBefore = vessel.ActiveThrust;
        double massBefore = vessel.TotalMass;

        Assert.False(AbortRules.HasEscapeSystem(vessel));
        Assert.False(AbortRules.CanAbort(vessel, out AbortRejection rejection));
        Assert.Equal(AbortRejection.EscapeMissing, rejection);

        AbortResult result = AbortRules.Abort(vessel);

        Assert.False(result.Aborted);
        Assert.Empty(result.Detached);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection), "el aborto rechazado tiene que explicar el motivo");

        // Sin sistema de escape la nave queda intacta: nada se separa ni se apaga.
        Assert.All(vessel.Parts, part => Assert.True(part.Attached));
        Assert.Equal(thrustBefore, vessel.ActiveThrust, 9);
        Assert.Equal(massBefore, vessel.TotalMass, 9);
    }

    [Fact]
    public void SinControl_NoSePuedeAbortar()
    {
        var vessel = WithEscapeTower();
        vessel.HasControl = false;

        double thrustBefore = vessel.ActiveThrust;
        double massBefore = vessel.TotalMass;

        Assert.False(AbortRules.CanAbort(vessel, out AbortRejection rejection));
        Assert.Equal(AbortRejection.NoControl, rejection);

        AbortResult result = AbortRules.Abort(vessel);

        Assert.False(result.Aborted);
        Assert.Empty(result.Detached);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection), "el aborto rechazado tiene que explicar el motivo");

        // Sin control no hay orden que llegue al sistema: la nave no se toca.
        Assert.All(vessel.Parts, part => Assert.True(part.Attached));
        Assert.Equal(thrustBefore, vessel.ActiveThrust, 9);
        Assert.Equal(massBefore, vessel.TotalMass, 9);
    }

    [Fact]
    public void ConTorreDeEscape_ElAbortoDesprendeLaCapsula()
    {
        var vessel = WithEscapeTower();
        PartInstance capsule = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        PartInstance tank = vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        // Un tripulante adentro: el aborto lo tiene que conservar.
        CrewRoster.Of(vessel).Add(new CrewMember("Ana"));

        AbortResult result = AbortRules.Abort(vessel);

        Assert.True(result.Aborted);
        Assert.Null(result.Rejection);

        // La cápsula deja de estar unida al cohete: no comparte estructura con
        // nada de lo que estaba debajo.
        HashSet<int> group = PartStructure.ConnectedTo(vessel.Parts.Where(p => p.Attached), capsule);
        Assert.Equal(new[] { capsule.Id }, group.ToArray());

        Assert.True(capsule.Attached);
        Assert.Contains(tank, result.Detached);
        Assert.False(tank.Attached);

        // Lo que queda volando es la cápsula: el cohete entero se fue con los
        // escombros.
        Assert.Equal(capsule.Definition.DryMass, vessel.TotalMass, 9);

        // Y conserva su tripulación: el aborto no expulsa a nadie.
        Assert.Equal(1, capsule.Definition.CrewCapacity);
        Assert.Equal(1, CrewRoster.Of(vessel).CountInside);
    }

    [Fact]
    public void ElAbortoApagaLosMotoresDeLaEtapa()
    {
        // El motor de abajo se va con la etapa, así que el desprendimiento ya lo
        // deja apagado y él solo no distingue "apagar" de "cortar". El motor de
        // arriba, en cambio, queda del lado de la cápsula y sobrevive al corte
        // con combustible alcanzable: sólo puede quedar apagado si el aborto da
        // la orden antes de cortar, que es el orden de la referencia.
        //
        // Por eso la torre de escape va al costado de la cápsula: deja libre la
        // cara superior para la pila que sobrevive.
        var vessel = TestVessels.SingleStage();
        PartInstance arriba = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 8);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 10);
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 2, 6);
        vessel.SetEngines(true);

        Assert.True(vessel.ActiveThrust > 0, "la nave de prueba tiene que arrancar con el motor encendido");
        Assert.True(arriba.EngineOn, "el motor de arriba tiene que arrancar encendido");

        AbortResult result = AbortRules.Abort(vessel);

        Assert.True(result.Aborted);

        // El motor de arriba no se desprende: la orden de apagar lo alcanza a él.
        Assert.True(arriba.Attached, "el motor de arriba sobrevive al corte");
        Assert.False(arriba.EngineOn, "la orden de apagar motores alcanza también al motor que se queda");

        // El empuje de la etapa que se queda abajo baja a cero. No lo explica el
        // desprendimiento: el motor de arriba sigue unido y con combustible.
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);

        // Y los motores de la etapa que se fue también quedan apagados, no sólo
        // desconectados: es el orden de la referencia, que apaga antes de cortar.
        Assert.All(vessel.Parts.Where(p => p.Definition.IsEngine), engine => Assert.False(engine.EngineOn));
    }

    [Fact]
    public void NoSePuedeAbortarDosVeces()
    {
        var vessel = WithEscapeTower();
        PartInstance capsule = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");

        AbortResult first = AbortRules.Abort(vessel);
        Assert.True(first.Aborted);

        double massAfterFirst = vessel.TotalMass;
        int attachedAfterFirst = vessel.Parts.Count(p => p.Attached);

        Assert.False(AbortRules.CanAbort(vessel, out AbortRejection rejection));
        Assert.Equal(AbortRejection.EscapeLost, rejection);

        AbortResult second = AbortRules.Abort(vessel);

        Assert.False(second.Aborted);
        Assert.Empty(second.Detached);
        Assert.False(string.IsNullOrWhiteSpace(second.Rejection), "el segundo aborto tiene que explicar el motivo");

        // El segundo intento no desprende nada más: la cápsula sigue sola y
        // con la misma masa.
        Assert.True(capsule.Attached);
        Assert.Equal(massAfterFirst, vessel.TotalMass, 9);
        Assert.Equal(attachedAfterFirst, vessel.Parts.Count(p => p.Attached));
    }

    [Fact]
    public void ElAbortoDesdeElSimulador_SueltaEscombros()
    {
        Vessel vessel = WithEscapeTower();

        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Suelo", 100_000.0, 9.8);
        system.Seal();

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0.0, new Vec2d(100_000.0, 0.0), Vec2d.Zero));

        AbortResult abort = sim.Abort();

        Assert.True(abort.Aborted);

        // Lo que se desprendió pasa a la lista de escombros con cuerpo propio:
        // es la misma lista que la vista dibuja, así que el escombro aparece.
        Assert.NotEmpty(sim.Debris);
        Assert.Equal(abort.Detached.Count, sim.Debris.Count);
        Assert.All(sim.Debris, debris => Assert.False(debris.Part.Attached));
        Assert.All(sim.Debris, debris => Assert.True(debris.Body.Mass > 0));

        // La nave del simulador sigue siendo la cápsula: el control y la cámara
        // no cambian de objetivo.
        Assert.Same(vessel, sim.Vessel);

        PartInstance capsule = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        Assert.True(capsule.Attached);
        Assert.Equal(capsule.Definition.DryMass, sim.RigidBody.Mass, 9);
    }
}
