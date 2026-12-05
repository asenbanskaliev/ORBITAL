using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el despliegue del carenado por fragmentos.
///
/// Las aletas y conos no se desprenden con el carenado, aunque lo toquen.
/// </summary>
public class FairingSplitTests
{
    private static Vessel ConCarenadoDeZona()
    {
        var vessel = new Vessel("Carenado");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        vessel.AddPart(PartCatalog.Require("fairing_2x2"), 2, 6);
        vessel.AddPart(PartCatalog.Require("fin_small"), 2, 4);
        vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 1, 8);
        return vessel;
    }

    private static PartInstance Carenado(Vessel vessel)
        => vessel.Parts.Single(p => p.Definition.IsFairing);

    private static FlightSimulator EnVuelo(Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 50_000, 0), new Vec2d(0, 500));
        return new FlightSimulator(system, vessel, earth, state);
    }

    [Fact]
    public void ElCarenadoAislado_SeDesprendeSinPiezasVecinas()
    {
        var vessel = new Vessel("Carenado aislado");
        PartInstance fairing = vessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 0);

        Assert.Same(fairing, Assert.Single(FairingSplit.Split(vessel, fairing)));
        Assert.False(fairing.Attached);
    }

    [Fact]
    public void SoloSeDesprendenLosCarenadosConectados_YNoCruzaUnaAleta()
    {
        var vessel = ConCarenadoDeZona();
        PartInstance fairing = Carenado(vessel);
        PartInstance vecino = vessel.AddPart(fairing.Definition, 4, 6);
        PartInstance otroGrupo = vessel.AddPart(fairing.Definition, 2, 2);
        double masaAntes = vessel.TotalMass;

        Assert.Equal(new[] { fairing, vecino }, FairingSplit.Split(vessel, fairing).ToArray());
        Assert.False(fairing.Attached);
        Assert.False(vecino.Attached);
        Assert.True(otroGrupo.Attached);
        Assert.All(vessel.Parts.Where(p => !p.Definition.IsFairing), p => Assert.True(p.Attached));
        Assert.Equal(masaAntes - fairing.Definition.DryMass - vecino.Definition.DryMass, vessel.TotalMass, 9);
        Assert.True(FairingSplit.SeparationSpeed(1.5) > FairingSplit.SeparationSpeed(1.0));
    }

    [Theory]
    [InlineData("tank_2x4")]
    [InlineData("nose_cone_2x2")]
    [InlineData("fin_small")]
    public void UnaPiezaQueNoEsCarenado_NoSeParte(string id)
    {
        var vessel = ConCarenadoDeZona();
        PartInstance pieza = vessel.Parts.Single(p => p.Definition.Id == id);
        var sim = EnVuelo(vessel);

        Assert.Empty(FairingSplit.Split(vessel, pieza));
        Assert.False(sim.SeparateFairing(pieza));
        Assert.Empty(sim.Debris);
        Assert.All(vessel.Parts, p => Assert.True(p.Attached));
    }

    [Fact]
    public void UnaPiezaDeOtraNave_NoSeParteAunqueCoincidaSuId()
    {
        var vessel = ConCarenadoDeZona();
        PartInstance ajena = Carenado(ConCarenadoDeZona());

        Assert.Equal(Carenado(vessel).Id, ajena.Id);
        Assert.Empty(FairingSplit.Split(vessel, ajena));
        Assert.True(ajena.Attached);
        Assert.All(vessel.Parts, p => Assert.True(p.Attached));
    }

    [Fact]
    public void ElCarenadoDesplegado_NoSePuedeVolverADesplegar()
    {
        var vessel = ConCarenadoDeZona();
        PartInstance carenado = Carenado(vessel);

        Assert.NotEmpty(FairingSplit.Split(vessel, carenado));

        IReadOnlyList<PartInstance> segunda = FairingSplit.Split(vessel, carenado);

        Assert.Empty(segunda);
    }

    [Fact]
    public void AlSepararElCarenado_QuedanEscombros()
    {
        var vessel = ConCarenadoDeZona();
        PartInstance carenado = vessel.Parts.Single(p => p.Definition.Id == "fairing_2x2");
        var sim = EnVuelo(vessel);

        Assert.Empty(sim.Debris);
        double masaAntes = sim.RigidBody.Mass;

        bool separado = ActivationZones.TryActivate(vessel, carenado, sim, out string motivo);

        Assert.True(separado, motivo);
        Assert.Empty(motivo);

        // La vista usa esta misma lista de escombros, donde no entra la aleta.
        Assert.Same(carenado, Assert.Single(sim.Debris).Part);
        Assert.All(vessel.Parts.Where(p => !p.Definition.IsFairing), p => Assert.True(p.Attached));
        Assert.All(sim.Debris, escombro => Assert.False(escombro.Part.Attached));
        Assert.All(sim.Debris, escombro => Assert.True(escombro.Body.Mass > 0));

        // La nave que sigue volando perdió la masa de los fragmentos.
        Assert.True(sim.RigidBody.Mass < masaAntes,
            $"la nave tiene que quedar más liviana: {masaAntes:0.###} t antes, " +
            $"{sim.RigidBody.Mass:0.###} t después");
    }

    [Fact]
    public void LosFragmentosSalenConVelocidadDeSeparacion()
    {
        var vessel = ConCarenadoDeZona();
        PartInstance carenado = vessel.Parts.Single(p => p.Definition.Id == "fairing_2x2");
        var sim = EnVuelo(vessel);

        Assert.True(ActivationZones.TryActivate(vessel, carenado, sim, out string motivo), motivo);

        // El manual promete 2 m/s de separación base: es la velocidad que el
        // vuelo publica y aplica, no una constante copiada en la presentación.
        double esperada = sim.FairingSeparationSpeed;
        Assert.Equal(2.0, esperada, 6);

        Assert.Single(sim.Debris);
        foreach (Debris escombro in sim.Debris)
        {
            Vec2d relativa = escombro.Body.Velocity - sim.RigidBody.Velocity;

            // La nave no recibe impulso: el fragmento arranca con la velocidad de
            // su punto más la separación, y esa diferencia es la esperada.
            Assert.Equal(esperada, relativa.Magnitude, 6);

            // Y la diferencia apunta hacia afuera, desde la nave hacia el
            // fragmento: se alejan, no se cruzan.
            Vec2d haciaAfuera = escombro.Body.Position - sim.RigidBody.Position;
            Assert.True(Vec2d.Dot(haciaAfuera, relativa) > 0.0,
                $"el fragmento tiene que salir alejándose de la nave: {relativa}");
        }

        // La velocidad publicada no es el default disfrazado: con la perilla del
        // vuelo en 2,0 el vuelo publica 4 m/s (2 m/s base por 2,0) y los
        // escombros salen exactamente a ese valor. El número esperado sale de la
        // fórmula, no de la salida del código.
        var vesselDos = ConCarenadoDeZona();
        PartInstance carenadoDos = vesselDos.Parts.Single(p => p.Definition.Id == "fairing_2x2");
        var simDos = EnVuelo(vesselDos);
        simDos.FairingForceMultiplier = 2.0;

        double publicada = simDos.FairingSeparationSpeed;
        Assert.Equal(4.0, publicada, 9);
        Assert.Equal(FairingSplit.SeparationSpeed(2.0), publicada, 9);

        Assert.True(ActivationZones.TryActivate(vesselDos, carenadoDos, simDos, out string motivoDos), motivoDos);

        Assert.Single(simDos.Debris);
        foreach (Debris escombro in simDos.Debris)
        {
            Vec2d relativa = escombro.Body.Velocity - simDos.RigidBody.Velocity;
            Assert.Equal(publicada, relativa.Magnitude, 6);
        }
    }
}
