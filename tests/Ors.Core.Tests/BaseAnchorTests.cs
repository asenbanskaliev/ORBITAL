using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el anclaje de una base (unidad 1 del diseño de bases): una base es
/// una nave apoyada en suelo seco, con un módulo de base unido e intacto y un
/// módulo de mando, que enciende la bandera <see cref="Vessel.IsAnchored"/>.
///
/// La regla se valida antes de mutar, igual que una transferencia de recurso:
/// un rechazo deja la nave exactamente como estaba.
/// </summary>
public class BaseAnchorTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Nivel del mar del cuerpo de prueba con costa.</summary>
    private const double SeaLevel = 700.0;

    /// <summary>Sistema de un cuerpo seco: no declara nivel del mar.</summary>
    private static SolarSystem DryWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Tierra", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>Sistema de un cuerpo con mar en todo el ecuador.</summary>
    private static SolarSystem SeaWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Mar", Radius, Gravity);
        body.SeaLevel = SeaLevel;
        system.Seal();
        return system;
    }

    /// <summary>
    /// Nave de descenso completa: módulo de base y módulo de mando. El mando va
    /// encima porque una pieza de mando tiene que quedar unida a la estructura.
    /// </summary>
    private static Vessel Lander(string name = "Lander")
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        return vessel;
    }

    /// <summary>
    /// Nave en el modo indicado, apoyada sobre la superficie del cuerpo en el
    /// ángulo pedido. Es la forma de dejar una nave apoyada sin simular la caída:
    /// el modo y la posición son datos del vuelo, no de la regla.
    /// </summary>
    private static FlightSimulator At(
        Vessel vessel,
        SolarSystem system,
        CelestialBody body,
        double angle,
        FlightMode mode)
    {
        Vec2d position = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle));
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, Vec2d.Zero));
        simulator.RestoreState(0, position, Vec2d.Zero, angle, mode, 0);
        return simulator;
    }

    /// <summary>Nave en vuelo libre sobre suelo seco, sin tocar el terreno.</summary>
    private static FlightSimulator InFlight(Vessel vessel)
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");
        double radius = system.SurfaceRadiusAt(body, 0.0) + 1_000.0;
        var state = new OrbitalState(0, Vec2d.FromAngle(0.0, radius), Vec2d.Zero);
        return new FlightSimulator(system, vessel, body, state);
    }

    [Fact]
    public void UnaNaveEnVueloNoSeAncla()
    {
        Vessel vessel = Lander();
        FlightSimulator simulator = InFlight(vessel);

        Assert.False(BaseRules.CanAnchor(simulator, out string reason));
        Assert.Equal("la nave tiene que estar apoyada en el suelo para anclarse", reason);

        AnchorResult result = BaseRules.Anchor(simulator);

        Assert.False(result.Anchored);
        Assert.Equal("la nave tiene que estar apoyada en el suelo para anclarse", result.Rejection);
        Assert.False(vessel.IsAnchored);

        // El rechazo no toca la nave: sigue siendo la misma estructura.
        Assert.Equal(2, vessel.Parts.Count);
        Assert.All(vessel.Parts, part => Assert.True(part.Attached));
    }

    [Fact]
    public void UnaBaseEnElAguaNoSeAncla()
    {
        SolarSystem system = SeaWorld();
        CelestialBody body = system.Require("Mar");
        Assert.True(system.IsWaterAt(body, 0.0), "la prueba necesita un punto de mar");

        Vessel vessel = Lander();
        FlightSimulator simulator = At(vessel, system, body, 0.0, FlightMode.Splashed);

        Assert.False(BaseRules.CanAnchor(simulator, out string reason));
        Assert.Equal("una base no se ancla en el agua", reason);

        Assert.False(BaseRules.Anchor(simulator).Anchored);
        Assert.False(vessel.IsAnchored);
    }

    [Fact]
    public void SinModuloDeBaseNoSeAncla()
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        // Sin ningún módulo de base: sólo el mando.
        var sinModulo = new Vessel("Sin base");
        sinModulo.AddPart(PartCatalog.Require("probe_core"), 0, 0);

        FlightSimulator simulator = At(sinModulo, system, body, 0.0, FlightMode.Landed);
        Assert.False(BaseRules.CanAnchor(simulator, out string sinModuloReason));
        Assert.Equal("hace falta un módulo de base unido e intacto", sinModuloReason);

        // Con un módulo de base roto: está unido pero no sirve.
        Vessel roto = Lander("Base rota");
        roto.Parts.Single(part => BaseRules.IsBaseModule(part.Definition)).Integrity = 0.0;

        simulator = At(roto, system, body, 0.0, FlightMode.Landed);
        Assert.False(BaseRules.CanAnchor(simulator, out string rotoReason));
        Assert.Equal("hace falta un módulo de base unido e intacto", rotoReason);

        // Con un módulo de base desprendido: ya no es parte de la nave.
        Vessel suelto = Lander("Base suelta");
        suelto.Parts.Single(part => BaseRules.IsBaseModule(part.Definition)).Attached = false;

        simulator = At(suelto, system, body, 0.0, FlightMode.Landed);
        Assert.False(BaseRules.CanAnchor(simulator, out string sueltoReason));
        Assert.Equal("hace falta un módulo de base unido e intacto", sueltoReason);

        Assert.False(roto.IsAnchored);
        Assert.False(suelto.IsAnchored);
    }

    [Fact]
    public void UnaNaveApoyadaConBaseYMandoSeAncla()
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        // El módulo de base solo no alcanza: hace falta el mando.
        var vessel = new Vessel("Lander");
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);

        FlightSimulator simulator = At(vessel, system, body, 0.0, FlightMode.Landed);

        Assert.False(BaseRules.CanAnchor(simulator, out string sinMando));
        Assert.Equal("la estructura no tiene módulo de mando", sinMando);

        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);

        Assert.True(BaseRules.CanAnchor(simulator, out string reason), reason);
        Assert.Empty(reason);

        AnchorResult result = BaseRules.Anchor(simulator);

        Assert.True(result.Anchored);
        Assert.Null(result.Rejection);
        Assert.True(vessel.IsAnchored);

        // La bandera es de la nave: una copia independiente la conserva, y la
        // copia sigue siendo independiente como siempre (mismas piezas, objetos
        // distintos).
        Vessel copia = vessel.Clone("Copia");
        Assert.True(copia.IsAnchored);
        Assert.Equal(vessel.Parts.Count, copia.Parts.Count);
        Assert.NotSame(vessel.Parts[0], copia.Parts[0]);

        // Y se puede soltar: es el camino de vuelta de la misma bandera.
        BaseRules.Release(vessel);
        Assert.False(vessel.IsAnchored);
        Assert.False(vessel.Clone("Copia suelta").IsAnchored);
    }
}
