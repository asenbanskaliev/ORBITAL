using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la reversión de vuelo: una sola foto del lanzamiento, los cortes de
/// 30 s y 3 min como ventanas de habilitación, y que el retorno devuelva el
/// tiempo, la posición y el combustible del momento del lanzamiento.
/// </summary>
public class RevertTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    /// <summary>
    /// Vuelo en caída libre lejos de la superficie: a 1 000 km de altura y sin
    /// velocidad orbital, la gravedad es baja y la nave no llega a chocar en los
    /// pocos minutos que dura cada prueba.
    /// </summary>
    private static FlightSimulator InFlight(out SolarSystem system)
    {
        system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.TwoStage();
        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 1_000_000.0, 0), Vec2d.Zero));
    }

    [Fact]
    public void SinLanzamiento_NoSePuedeRevertir()
    {
        var stack = new RevertStack();

        Assert.False(stack.CanRevertToLaunch);
        Assert.False(stack.CanRevertTo(TimeSpan.FromSeconds(30)));
        Assert.False(stack.CanRevertTo(TimeSpan.FromMinutes(3)));
    }

    [Fact]
    public void RecienLanzado_SePuedeVolverAlLanzamiento()
    {
        var sim = InFlight(out var system);
        var stack = new RevertStack();
        stack.BeginFlight(sim);

        Assert.True(stack.CanRevertToLaunch);

        // Los cortes habilitan: recién lanzado todavía no hay 30 s de vuelo.
        Assert.False(stack.CanRevertTo(TimeSpan.FromSeconds(30)));

        FlightSimulator reverted = stack.RevertToLaunch(system);
        Assert.Equal(sim.Time, reverted.Time, 6);
    }

    [Fact]
    public void DespuesDeTresMinutos_SeSiguePudiendoVolverAlLanzamiento()
    {
        var sim = InFlight(out var system);
        var stack = new RevertStack();
        stack.BeginFlight(sim);
        sim.AdvancePhysics(181.0);

        // El corte de 3 min habilita el punto lejano; no bloquea nada.
        Assert.True(stack.CanRevertTo(TimeSpan.FromMinutes(3)));
        Assert.True(stack.CanRevertToLaunch);

        FlightSimulator reverted = stack.RevertTo(TimeSpan.FromMinutes(3), system);
        Assert.Equal(0.0, reverted.Time, 6);
    }

    /// <summary>
    /// Sólo existen los dos cortes documentados (30 s y 3 min). Con 181 s de
    /// vuelo los dos están superados, así que un corte cualquiera también lo
    /// estaría: si 45 s o 10 min se aceptaran, la habilitación dependería del
    /// tiempo y no del conjunto de puntos que ofrece el menú de fallo.
    /// </summary>
    [Fact]
    public void EnVueloDe181Segundos_UnCorteNoDocumentado_NoHabilitaLaRevercion()
    {
        var sim = InFlight(out var system);
        var stack = new RevertStack();
        stack.BeginFlight(sim);
        sim.AdvancePhysics(181.0);
        double flownTime = sim.Time;

        // El corte documentado de 30 s está superado y habilita.
        Assert.True(stack.CanRevertTo(TimeSpan.FromSeconds(30)));

        // 45 s y 10 min no son cortes del menú de fallo: no existen, no "faltan".
        Assert.False(stack.CanRevertTo(TimeSpan.FromSeconds(45)));
        Assert.False(stack.CanRevertTo(TimeSpan.FromMinutes(10)));

        // Pedir el corte inexistente rechaza y deja intacto el vuelo en curso.
        var error = Assert.Throws<InvalidOperationException>(
            () => stack.RevertTo(TimeSpan.FromSeconds(45), system));
        Assert.Contains("no es uno de los documentados", error.Message);
        Assert.Equal(flownTime, sim.Time, 6);
    }

    [Fact]
    public void LaRevercion_RestauraTiempoPosicionYCombustible()
    {
        var sim = InFlight(out var system);
        sim.Vessel.SetEngines(true);
        sim.Throttle = 1.0;

        var stack = new RevertStack();
        stack.BeginFlight(sim);

        double launchTime = sim.Time;
        Vec2d launchPosition = sim.RigidBody.Position;
        double launchFuel = sim.Vessel.FuelMass;

        sim.AdvancePhysics(5.0);

        Assert.True(sim.Time > launchTime, "el vuelo debería haber avanzado");
        Assert.True(sim.Vessel.FuelMass < launchFuel, "el motor debería haber consumido combustible");
        Assert.True((sim.RigidBody.Position - launchPosition).Magnitude > 1.0, "la nave debería haberse movido");

        FlightSimulator reverted = stack.RevertToLaunch(system);

        Assert.Equal(launchTime, reverted.Time, 6);
        Assert.Equal(launchPosition.X, reverted.RigidBody.Position.X, 3);
        Assert.Equal(launchPosition.Y, reverted.RigidBody.Position.Y, 3);
        Assert.Equal(launchFuel, reverted.Vessel.FuelMass, 6);
    }
}
