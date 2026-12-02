using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica las zonas clicables por pieza en vuelo.
///
/// En la obra de referencia cada pieza declara un polígono de activación que el
/// jugador toca para disparar una acción propia (abrir su paracaídas, encender
/// su motor). Acá la rejilla del núcleo no tiene geometría de pantalla, así que
/// la zona es la pieza entera. Las pruebas fijan las dos mitades de la regla:
/// qué piezas ofrecen zona y qué hace activarla.
/// </summary>
public class ActivationZoneTests
{
    /// <summary>Altura de prueba dentro de la atmósfera terrestre, en metros.</summary>
    private const double AlturaEnAtmosfera = 5_000.0;

    /// <summary>Cohete de una etapa con un paracaídas encima de la cápsula.</summary>
    private static Vessel ConParacaidas()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Crea el simulador de una nave descendiendo dentro de la atmósfera
    /// terrestre, que es el escenario donde el paracaídas puede desplegarse.
    /// </summary>
    private static FlightSimulator EnDescenso(Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var position = new Vec2d(earth.Radius + AlturaEnAtmosfera, 0);
        return new FlightSimulator(system, vessel, earth, new OrbitalState(0, position, new Vec2d(0, -60)));
    }

    [Fact]
    public void UnParacaidasSinDesplegar_TieneZona()
    {
        var vessel = ConParacaidas();
        var parachute = vessel.Parts.Single(p => p.Definition.HasParachute);

        IReadOnlyList<ActivationZone> zones = ActivationZones.Zones(vessel);

        ActivationZone zone = Assert.Single(zones);
        Assert.Same(parachute, zone.Part);
        Assert.Equal(ActivationAction.DeployParachute, zone.Action);
        Assert.NotEmpty(zone.Name);
    }

    [Fact]
    public void ActivarLaZona_DespliegaElParacaidas()
    {
        var vessel = ConParacaidas();
        var parachute = vessel.Parts.Single(p => p.Definition.HasParachute);
        var simulator = EnDescenso(vessel);

        Assert.False(parachute.ParachuteDeployed);

        bool activated = ActivationZones.TryActivate(vessel, parachute, simulator, out string reason);

        Assert.True(activated, reason);
        Assert.Empty(reason);
        Assert.True(parachute.ParachuteDeployed);
        Assert.True(simulator.Vessel.DeployedParachuteArea > 0);
    }

    [Fact]
    public void UnaPiezaSinAccion_NoTieneZona()
    {
        var vessel = ConParacaidas();
        var capsule = vessel.Parts.Single(p => p.Definition.Category == PartCategory.Command);
        var simulator = EnDescenso(vessel);

        Assert.DoesNotContain(ActivationZones.Zones(vessel), z => z.Part == capsule);

        bool activated = ActivationZones.TryActivate(vessel, capsule, simulator, out string reason);

        Assert.False(activated);
        Assert.NotEmpty(reason);
        Assert.True(capsule.Attached);
        Assert.False(capsule.ParachuteDeployed);
        Assert.False(capsule.EngineOn);
    }
}
