using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la sustentación del globo: en atmósfera el globo empuja hacia
/// arriba con la densidad del aire y sostiene su carga; en el vacío no empuja;
/// cuando se le acaba el gas deja de sustentar y la nave cae. La última prueba
/// es la regresión del camino del agua, que no puede cambiar.
/// </summary>
public class BalloonTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Altura de la prueba: dentro de la atmósfera y lejos del suelo.</summary>
    private const double Height = 500.0;

    /// <summary>Sistema de un cuerpo con atmósfera densa en la superficie.</summary>
    private static SolarSystem SystemWithAir()
    {
        var system = new SolarSystem { Name = "Aire" };
        CelestialBody body = system.Add("Aire", Radius, Gravity);
        body.Atmosphere = new AtmosphereModel
        {
            Height = 30_000.0,
            SurfaceDensity = 0.005,
            Curve = 10.0,
        };
        system.Seal();
        return system;
    }

    /// <summary>Sistema de un cuerpo sin atmósfera, como una luna sin aire.</summary>
    private static SolarSystem SystemWithoutAir()
    {
        var system = new SolarSystem { Name = "Vacio" };
        system.Add("Vacio", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>Cae en vertical desde una altura dada sobre la superficie.</summary>
    private static FlightSimulator DropFrom(SolarSystem system, CelestialBody body, Vessel vessel, double height)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Nave mínima con globo: un núcleo de sonda de 3 t (fila 713, ítem 398) y un
    /// globo de 0,4 t. Pesa 3,4 t y el globo sustenta 2,01 t, así que ya no la
    /// levanta: la masa de la referencia dejó al globo sin su caso de uso con una
    /// sonda. Las pruebas de vacío y de gas la usan igual porque no dependen de
    /// la sustentación; la de sustentación usa <see cref="LiftableBalloonVessel"/>.
    /// </summary>
    private static Vessel BalloonVessel()
    {
        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 2);
        return vessel;
    }

    /// <summary>
    /// Carga que el globo sí puede sustentar: el globo de 0,4 t más un lastre de
    /// una batería de 0,5 t, 0,9 t contra las 2,01 t de empuje del globo. Se usa
    /// para medir la regla de sustentación sin la sonda de 3 t, que ya no entra.
    /// </summary>
    private static Vessel LiftableBalloonVessel()
    {
        var vessel = new Vessel("Globo liviano");
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 2);
        return vessel;
    }

    private static PartInstance BalloonOf(Vessel vessel)
        => vessel.Parts.First(p => BalloonRules.IsBalloon(p.Definition));

    [Fact]
    public void SinAtmosfera_ElGloboNoSustenta()
    {
        var system = SystemWithoutAir();
        var body = system.Require("Vacio");
        Vessel vessel = BalloonVessel();
        var sim = DropFrom(system, body, vessel, Height);

        double density = sim.AirDensity;
        double gravity = body.GravityAt(sim.RigidBody.Position).Magnitude;

        // Sin aire no hay volumen desalojado: el empuje es exactamente cero.
        Assert.Equal(0.0, density, 9);
        Assert.Equal(Vec2d.Zero, BalloonRules.Force(vessel, sim.RigidBody.Position.Normalized, density, gravity));

        // Sin sustentación, la nave cae: sólo actúa la gravedad.
        sim.AdvancePhysics(2.0);

        Assert.True(sim.VerticalSpeed < 0.0, "sin atmósfera el globo no puede frenar la caída");
        Assert.True(sim.Altitude < Height, "la nave tiene que bajar");

        // Sin sustentación tampoco se gasta gas: el globo sigue lleno para
        // cuando vuelva a haber aire.
        Assert.Equal(BalloonRules.InflationSeconds, BalloonRules.RemainingGas(BalloonOf(vessel)), 9);
    }

    [Fact]
    public void ConDensidad_ElGloboSustenta()
    {
        var system = SystemWithAir();
        var body = system.Require("Aire");

        // El globo del catálogo sustenta 2,01 t. Con la sonda en 3 t (fila 713,
        // ítem 398) la nave de BalloonVessel pesa 3,4 t y ya no asciende: la
        // masa de la referencia dejó al globo sin su caso de uso con una sonda. La
        // regla de sustentación no cambió; se mide con una carga que el globo sí
        // puede levantar.
        Vessel vessel = LiftableBalloonVessel();
        var sim = DropFrom(system, body, vessel, Height);

        double density = sim.AirDensity;
        double gravity = body.GravityAt(sim.RigidBody.Position).Magnitude;
        Vec2d lift = BalloonRules.Force(vessel, sim.RigidBody.Position.Normalized, density, gravity);

        Assert.True(density > 0.0, "la atmósfera de prueba tiene densidad");
        Assert.True(
            lift.Magnitude > vessel.TotalMass * gravity,
            "el empuje del globo tiene que superar el peso de la nave");

        // La fuerza está cableada al paso de física: la nave asciende sin motor
        // y, mientras sustenta, el paso le gasta gas.
        sim.AdvancePhysics(2.0);

        Assert.True(sim.VerticalSpeed > 0.0, "con atmósfera el globo tiene que hacer subir la nave");
        Assert.True(sim.Altitude > Height, "la nave tiene que ganar altura");
        Assert.True(
            BalloonRules.RemainingGas(BalloonOf(vessel)) < BalloonRules.InflationSeconds,
            "el paso de física tiene que gastar el gas mientras el globo sustenta");
    }

    [Fact]
    public void AgotadoElGas_ElGloboDejaDeSustentarYCae()
    {
        var system = SystemWithAir();
        var body = system.Require("Aire");
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);
        var sim = DropFrom(system, body, vessel, Height);

        double density = sim.AirDensity;
        double gravity = body.GravityAt(sim.RigidBody.Position).Magnitude;

        // Control: con gas el globo sustenta.
        Assert.True(BalloonRules.IsInflated(balloon));
        Assert.True(BalloonRules.Force(vessel, sim.RigidBody.Position.Normalized, density, gravity).Magnitude > 0.0);

        // Se consume la reserva completa.
        double spent = BalloonRules.Consume(vessel, density, gravity, BalloonRules.InflationSeconds);

        Assert.True(spent > 0.0, "el globo tiene que gastar gas mientras sustenta");
        Assert.False(BalloonRules.IsInflated(balloon));
        Assert.Equal(0.0, BalloonRules.RemainingGas(balloon), 9);
        Assert.Equal(Vec2d.Zero, BalloonRules.Force(vessel, sim.RigidBody.Position.Normalized, density, gravity));

        // Desinflado, la nave cae.
        sim.AdvancePhysics(3.0);

        Assert.True(sim.VerticalSpeed < 0.0, "sin gas el globo deja caer la nave");
        Assert.True(sim.Altitude < Height, "la nave tiene que bajar");
    }

    [Fact]
    public void ElGloboNoAlteraLaFlotacionEnAgua()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Mar", Radius, Gravity);
        body.SeaLevel = 700.0;
        system.Seal();

        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);

        Assert.True(
            Buoyancy.CanFloat(vessel, Buoyancy.SeaWaterDensity),
            "la nave con globo tiene que ser menos densa que el agua");

        double surface = system.SurfaceRadiusAt(body, 0.0);
        var start = new Vec2d(surface - 5.0, 0);

        var sim = new FlightSimulator(system, vessel, body, new OrbitalState(0, start, Vec2d.Zero));
        sim.RestoreState(0, start, Vec2d.Zero, 0, FlightMode.Splashed, 0);
        sim.AdvancePhysics(2.0);

        // El agua sigue sosteniéndola en la superficie, igual que antes del globo.
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        Assert.Equal(0.0, sim.Altitude, 6);

        // El globo no agrega empuje dentro del agua ni gasta gas ahí.
        Assert.Equal(BalloonRules.InflationSeconds, BalloonRules.RemainingGas(balloon), 9);

        // El empuje del agua es exactamente el de Arquímedes sobre el casco: el
        // globo no suma ninguna fuerza escondida al camino que ya funcionaba.
        double fullySubmerged = sim.RigidBody.Position.Magnitude + 100.0;
        Vec2d water = Buoyancy.Force(
            vessel,
            sim.RigidBody.Position,
            sim.RigidBody.Position.Normalized,
            fullySubmerged,
            Buoyancy.SeaWaterDensity,
            Gravity,
            sim.RigidBody.Angle);

        double expected = Buoyancy.DisplacedVolume(vessel) * Buoyancy.SeaWaterDensity * Gravity;
        Assert.Equal(expected, water.Magnitude, 6);
    }
}
