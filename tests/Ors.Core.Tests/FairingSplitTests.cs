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
/// El carenado no es una sola pieza que desaparece: al desplegarse se parte en
/// sus fragmentos aerodinámicos y cada uno se desprende de la nave. El resto
/// del cohete, con la cápsula y los tanques, sigue volando.
/// </summary>
public class FairingSplitTests
{
    /// <summary>
    /// Nave de prueba con un carenado (cono aerodinámico) y una aleta que forma
    /// parte de él, montados sobre un tanque con motor y cápsula.
    /// </summary>
    private static Vessel ConCarenado()
    {
        var vessel = new Vessel("Carenado");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 6);
        vessel.AddPart(PartCatalog.Require("fin_small"), 2, 6);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 8);
        return vessel;
    }

    private static PartInstance Carenado(Vessel vessel)
        => vessel.Parts.Single(p => p.Definition.Id == "nose_cone_2x2");

    /// <summary>
    /// Nave con el carenado del catálogo (<c>fairing_2x2</c>), que es la pieza
    /// que ofrece la zona de activación, y una aleta que se desprende con él.
    /// </summary>
    private static Vessel ConCarenadoDeZona()
    {
        var vessel = new Vessel("Carenado");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 6);
        vessel.AddPart(PartCatalog.Require("fin_small"), 2, 6);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 8);
        return vessel;
    }

    /// <summary>
    /// Simulador de la nave en vuelo libre lejos de la atmósfera: el
    /// desprendimiento se mira en el instante de la activación, sin arrastre ni
    /// gravedad de por medio. La velocidad inicial es la del cuerpo, así que la
    /// única diferencia entre nave y fragmento es la separación.
    /// </summary>
    private static FlightSimulator EnVuelo(Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 50_000, 0), new Vec2d(0, 500));
        return new FlightSimulator(system, vessel, earth, state);
    }

    [Fact]
    public void DesplegarUnCarenado_DesprendeSusPiezas()
    {
        var vessel = ConCarenado();
        PartInstance carenado = Carenado(vessel);
        double masaAntes = vessel.TotalMass;

        IReadOnlyList<PartInstance> desprendidas = FairingSplit.Split(vessel, carenado);

        // El carenado se parte en sus fragmentos aerodinámicos: el cono y la aleta.
        Assert.Equal(2, desprendidas.Count);
        Assert.Contains(carenado, desprendidas);
        Assert.Contains(desprendidas, p => p.Definition.Id == "fin_small");

        // Ninguna pieza desprendida sigue unida y la nave pierde su masa.
        Assert.All(desprendidas, p => Assert.False(p.Attached));
        Assert.True(vessel.TotalMass < masaAntes);

        // La cápsula y el tanque siguen unidos: el carenado se va solo.
        Assert.Contains(vessel.Parts, p => p.Attached && p.Definition.Id == "capsule_small");
        Assert.Contains(vessel.Parts, p => p.Attached && p.Definition.Id == "tank_2x4");

        // La velocidad de separación crece con la fuerza aplicada.
        Assert.True(FairingSplit.SeparationSpeed(1.5) > FairingSplit.SeparationSpeed(1.0));
    }

    [Fact]
    public void UnaPiezaQueNoEsCarenado_NoSeParte()
    {
        var vessel = ConCarenado();
        PartInstance tanque = vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        IReadOnlyList<PartInstance> desprendidas = FairingSplit.Split(vessel, tanque);

        Assert.Empty(desprendidas);
        Assert.True(tanque.Attached);

        // La nave queda intacta: no se recortó ninguna pieza.
        Assert.All(vessel.Parts, p => Assert.True(p.Attached));
    }

    [Fact]
    public void ElCarenadoDesplegado_NoSePuedeVolverADesplegar()
    {
        var vessel = ConCarenado();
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

        // El carenado y la aleta no desaparecen: pasan a la lista de escombros
        // con cuerpo propio, que es la misma lista que la vista dibuja.
        Assert.Equal(2, sim.Debris.Count);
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

        Assert.Equal(2, sim.Debris.Count);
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

        Assert.Equal(2, simDos.Debris.Count);
        foreach (Debris escombro in simDos.Debris)
        {
            Vec2d relativa = escombro.Body.Velocity - simDos.RigidBody.Velocity;
            Assert.Equal(publicada, relativa.Magnitude, 6);
        }
    }
}
