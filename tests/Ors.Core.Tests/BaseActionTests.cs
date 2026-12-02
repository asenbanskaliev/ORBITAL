using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la acción de vuelo que ancla y suelta una base (unidad 3 del diseño
/// de bases): el módulo de base ofrece su zona en el Alt+clic, la acción delega
/// en <see cref="BaseRules"/> y el rechazo conserva el motivo que ve el jugador.
/// </summary>
public class BaseActionTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Sistema de un cuerpo seco: no declara nivel del mar.</summary>
    private static SolarSystem DryWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Tierra", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave de descenso con módulo de base y, si se pide, módulo de mando. El
    /// mando va encima porque una pieza de mando tiene que quedar unida a la
    /// estructura.
    /// </summary>
    private static Vessel Lander(string name = "Lander", bool withCommand = true)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        if (withCommand)
        {
            vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        }

        return vessel;
    }

    /// <summary>Vuelo de la nave apoyada sobre suelo seco en el ángulo cero.</summary>
    private static FlightSimulator Landed(Vessel vessel)
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");
        Vec2d position = Vec2d.FromAngle(0.0, system.SurfaceRadiusAt(body, 0.0));
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, Vec2d.Zero));
        simulator.RestoreState(0, position, Vec2d.Zero, 0.0, FlightMode.Landed, 0);
        return simulator;
    }

    /// <summary>Módulo de base de la nave.</summary>
    private static PartInstance Module(Vessel vessel)
        => vessel.Parts.Single(part => BaseRules.IsBaseModule(part.Definition));

    /// <summary>Zona que ofrece la pieza indicada.</summary>
    private static ActivationZone Zone(Vessel vessel, PartInstance part)
        => ActivationZones.Zones(vessel).Single(zone => ReferenceEquals(zone.Part, part));

    [Fact]
    public void ConBaseSinAnclar_LaZonaOfreceAnclar()
    {
        Vessel vessel = Lander();
        PartInstance module = Module(vessel);

        ActivationZone zone = Zone(vessel, module);

        Assert.Equal(ActivationAction.AnchorBase, zone.Action);
        Assert.Equal("Anclar base", zone.Name);

        // La zona solo se ofrece con el módulo unido y entero.
        module.Integrity = 0.0;
        Assert.DoesNotContain(ActivationZones.Zones(vessel), z => ReferenceEquals(z.Part, module));

        module.Integrity = 1.0;
        module.Attached = false;
        Assert.DoesNotContain(ActivationZones.Zones(vessel), z => ReferenceEquals(z.Part, module));
    }

    [Fact]
    public void AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar()
    {
        Vessel vessel = Lander();
        PartInstance module = Module(vessel);
        FlightSimulator simulator = Landed(vessel);

        Assert.True(ActivationZones.TryActivate(vessel, module, simulator, out string reason), reason);
        Assert.Empty(reason);
        Assert.True(vessel.IsAnchored);

        ActivationZone zone = Zone(vessel, module);

        Assert.Equal(ActivationAction.ReleaseBase, zone.Action);
        Assert.Equal("Soltar base", zone.Name);
    }

    [Fact]
    public void SinMando_NoSePuedeAnclar()
    {
        Vessel vessel = Lander("Sin mando", withCommand: false);
        PartInstance module = Module(vessel);
        FlightSimulator simulator = Landed(vessel);

        // La zona se ofrece igual: el jugador recibe el motivo en lugar de un
        // silencio cuando el anclaje no procede.
        ActivationZone zone = Zone(vessel, module);
        Assert.Equal(ActivationAction.AnchorBase, zone.Action);

        Assert.False(ActivationZones.TryActivate(vessel, module, simulator, out string reason));
        Assert.Equal("la estructura no tiene módulo de mando", reason);
        Assert.False(vessel.IsAnchored);
    }

    [Fact]
    public void AlSoltar_LaNaveDejaDeEstarAnclada()
    {
        Vessel vessel = Lander();
        PartInstance module = Module(vessel);
        FlightSimulator simulator = Landed(vessel);

        Assert.True(ActivationZones.TryActivate(vessel, module, simulator, out string anchoredReason), anchoredReason);
        Assert.True(vessel.IsAnchored);

        Assert.True(ActivationZones.TryActivate(vessel, module, simulator, out string reason));
        Assert.Empty(reason);
        Assert.False(vessel.IsAnchored);

        // Vuelve a ofrecer el anclaje: la base se puede volver a anclar.
        ActivationZone zone = Zone(vessel, module);
        Assert.Equal(ActivationAction.AnchorBase, zone.Action);
    }
}
