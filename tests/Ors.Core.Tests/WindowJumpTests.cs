using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la regla del salto a la ventana: que instante devuelve y cuando se
/// niega. El planificador ya calculaba la ventana y el HUD ya publicaba la
/// espera, pero nadie decia a que instante lleva la tecla ni con que guardas.
/// </summary>
public class WindowJumpTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;

    /// <summary>Orbita baja terrestre de 100 km, la del caso real del juego.</summary>
    private static ConicOrbit LowEarthOrbit()
        => ConicOrbit.Circular(314_970.0 + 100_000.0, EarthMu);

    private static TransferPlan? EarthToMoon(double now)
        => TransferPlanner.TryHohmann(
            LowEarthOrbit(),
            World.Require("Moon").Orbit!,
            EarthMu,
            now);

    [Fact]
    public void SinPlan_NoHayInstanteAlQueSaltar()
    {
        var jump = WindowJump.TryPlan(null, now: 500.0, WindowJump.MaxJumpSeconds);

        Assert.False(jump.CanJump);
        Assert.Equal(500.0, jump.Time);
        Assert.Equal("No hay plan de transferencia.", jump.Rejection);
    }

    /// <summary>
    /// Con plan, el instante destino es el que ya calculo el planificador: no se
    /// recalcula nada ni se adelanta la ventana.
    /// </summary>
    [Fact]
    public void ConPlan_DevuelveElInstanteDeLaVentana()
    {
        var plan = EarthToMoon(now: 0.0);
        Assert.NotNull(plan);

        var jump = WindowJump.TryPlan(plan, now: 0.0, WindowJump.MaxJumpSeconds);

        Assert.True(jump.CanJump);
        Assert.Null(jump.Rejection);
        Assert.Equal(plan!.NextWindowTime, jump.Time);
        Assert.True(jump.Time > 0.0);

        // El caso real tiene que caber en el tope: si no, la tecla no serviria
        // para la transferencia que el juego propone por defecto.
        Assert.True(plan.WaitTime(0.0) < WindowJump.MaxJumpSeconds);
    }

    /// <summary>
    /// La ventana que ya quedo atras no se salta hacia atras: la tecla avisa en
    /// vez de mover el tiempo al pasado.
    /// </summary>
    [Fact]
    public void VentanaPasada_SeRechaza()
    {
        var plan = EarthToMoon(now: 0.0);
        Assert.NotNull(plan);

        double now = plan!.NextWindowTime + 60.0;
        var jump = WindowJump.TryPlan(plan, now, WindowJump.MaxJumpSeconds);

        Assert.False(jump.CanJump);
        Assert.Equal("La ventana de salida ya paso.", jump.Rejection);
        Assert.Equal(now, jump.Time);

        // El borde exacto del mismo `if`: con la espera en cero la ventana no
        // esta atras, pero saltar seria quedarse quieto, asi que tampoco se
        // salta y se avisa con el mismo motivo.
        var exact = WindowJump.TryPlan(plan, plan.NextWindowTime, WindowJump.MaxJumpSeconds);

        Assert.False(exact.CanJump);
        Assert.Equal("La ventana de salida ya paso.", exact.Rejection);
        Assert.Equal(plan.NextWindowTime, exact.Time);
    }

    /// <summary>
    /// Una ventana mas lejos que el tope de warp no se simula: se dice. El tope
    /// llega por parametro para poder probar la guarda con un plan real.
    /// </summary>
    [Fact]
    public void VentanaFueraDelTope_SeRechaza()
    {
        var plan = EarthToMoon(now: 0.0);
        Assert.NotNull(plan);

        var jump = WindowJump.TryPlan(plan, now: 0.0, maxJumpSeconds: 600.0);

        Assert.False(jump.CanJump);
        Assert.Equal("La ventana queda fuera del tope de warp.", jump.Rejection);
        Assert.Equal(0.0, jump.Time);

        // El borde exacto del mismo `if`: el tope es inclusivo, una espera igual
        // al tope cabe en el paso mas alto de la escalera y sí se salta.
        var atTop = WindowJump.TryPlan(plan, now: 0.0, maxJumpSeconds: plan.WaitTime(0.0));

        Assert.True(atTop.CanJump);
        Assert.Null(atTop.Rejection);
        Assert.Equal(plan.NextWindowTime, atTop.Time);
    }

    [Fact]
    public void SinVentana_SeRechaza()
    {
        // El contrato del salto no depende del método de búsqueda del
        // planificador. Construir un plan sin ventana conserva esta guarda.
        var existing = EarthToMoon(0)!;
        var plan = new TransferPlan(existing.FromRadius, existing.ToRadius,
            existing.DepartureDeltaV, existing.ArrivalDeltaV, existing.TransferTime,
            existing.RequiredPhaseAngle, double.PositiveInfinity, existing.TransferOrbit);
        Assert.False(plan.HasWindow);
        var jump = WindowJump.TryPlan(plan, 0, WindowJump.MaxJumpSeconds);
        Assert.False(jump.CanJump);
        Assert.Equal("El plan no tiene ventana de salida.", jump.Rejection);
        Assert.Equal(0d, jump.Time);
    }

    [Fact]
    public void VentanaLejanaCircular_ExistePeroNoSaltaFueraDelTope()
    {
        var target = ConicOrbit.Circular(414_975, EarthMu, phase: Math.PI / 2);
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), target, EarthMu, 0)!;
        Assert.True(plan.HasWindow);
        Assert.True(plan.WaitTime(0) > WindowJump.MaxJumpSeconds);
        var jump = WindowJump.TryPlan(plan, 0, WindowJump.MaxJumpSeconds);
        Assert.False(jump.CanJump);
        Assert.Equal("La ventana queda fuera del tope de warp.", jump.Rejection);
        Assert.Equal(0d, jump.Time);
    }

    /// <summary>
    /// El tope es un paso de simulador en el escalon mas alto de la escalera:
    /// 0,05 s por 5 000 000, o sea 250 000 s (unas 69 h). Es el unico salto que
    /// la escalera de warp cubre de una vez.
    /// </summary>
    [Fact]
    public void TopeDeWarp_EsUnPasoEnElEscalonMasAlto()
    {
        Assert.Equal(250_000.0, WindowJump.MaxJumpSeconds);
        Assert.Equal(
            FlightSimulator.MaxPhysicsStep * TimeWarpController.RailsSpeed(10),
            WindowJump.MaxJumpSeconds);
    }
}
