using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la gravedad artificial por rotacion: un anillo que gira empuja
/// hacia su borde interior con la aceleracion centrifuga, y la velocidad
/// angular se elige para que en ese borde valga la gravedad pedida. Girar
/// consume bateria, y sin bateria o con la nave destruida no se gira.
/// </summary>
public class ArtificialGravityTests
{
    private const double Gravity = 9.8;

    private const double RingRadius = 50.0;

    /// <summary>Simulador en orbita circular, sin atmosfera de por medio.</summary>
    private static FlightSimulator InOrbit(Vessel vessel)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Cohete de prueba con una bateria cargada: la capsula solo genera, asi
    /// que sin bateria no hay energia que gastar en el giro.
    /// </summary>
    private static Vessel Powered()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
        return vessel;
    }

    /// <summary>Nave estrellada contra tierra firme: queda en modo destruida.</summary>
    private static FlightSimulator Crashed()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        double angle = TestVessels.DryAngle(system, earth);
        double radius = earth.Radius + system.TerrainHeightAt(earth, angle) + 200.0;

        var sim = new FlightSimulator(
            system,
            Powered(),
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero));

        sim.AdvancePhysics(30.0);
        return sim;
    }

    [Fact]
    public void LaVelocidadAngular_DaLaGravedadPedida()
    {
        double omega = ArtificialGravity.SpinRate(Gravity, RingRadius);

        Assert.Equal(System.Math.Sqrt(Gravity / RingRadius), omega, 9);

        // En el borde interior del anillo la aceleracion centrifuga vale la
        // gravedad pedida y apunta hacia afuera, hacia el borde.
        var center = new Vec2d(-30.0, 12.0);
        Vec2d rim = center + new Vec2d(0.0, RingRadius);

        Vec2d acceleration = ArtificialGravity.AccelerationAt(omega, center, rim, RingRadius);

        Assert.Equal(Gravity, acceleration.Magnitude, 6);
        Assert.True(
            acceleration.IsApproximately(new Vec2d(0.0, Gravity), 1e-6),
            "la gravedad artificial empuja hacia el borde interior del anillo");

        // Sin gravedad pedida o sin radio no hay giro que calcular.
        Assert.Equal(0.0, ArtificialGravity.SpinRate(0.0, RingRadius));
        Assert.Equal(0.0, ArtificialGravity.SpinRate(Gravity, 0.0));
    }

    [Fact]
    public void FueraDelRadio_NoHayAceleracion()
    {
        var center = new Vec2d(100.0, 50.0);
        const double omega = 0.5;

        // Fuera del anillo el punto no gira con el, asi que no siente nada.
        Assert.Equal(
            Vec2d.Zero,
            ArtificialGravity.AccelerationAt(omega, center, center + new Vec2d(RingRadius + 0.5, 0.0), RingRadius));
        Assert.Equal(
            Vec2d.Zero,
            ArtificialGravity.AccelerationAt(omega, center, center + new Vec2d(0.0, RingRadius + 0.5), RingRadius));
        Assert.Equal(
            Vec2d.Zero,
            ArtificialGravity.AccelerationAt(omega, center, center + new Vec2d(0.0, -3.0 * RingRadius), RingRadius));

        // En el centro tampoco: no hay brazo de giro.
        Assert.Equal(Vec2d.Zero, ArtificialGravity.AccelerationAt(omega, center, center, RingRadius));

        // Contraste: adentro la aceleracion existe y crece con la distancia.
        Vec2d near = ArtificialGravity.AccelerationAt(
            omega, center, center + new Vec2d(0.5 * RingRadius, 0.0), RingRadius);
        Vec2d far = ArtificialGravity.AccelerationAt(
            omega, center, center + new Vec2d(0.9 * RingRadius, 0.0), RingRadius);

        Assert.True(near.Magnitude > 0.0, "adentro del anillo tiene que haber aceleracion");
        Assert.True(far.Magnitude > near.Magnitude, "mas lejos del eje, mas gravedad artificial");
    }

    [Fact]
    public void SinEnergia_NoSePuedeGirar()
    {
        var empty = Powered();
        empty.DrainPower(empty.PowerStored);
        var sim = InOrbit(empty);

        Assert.False(ArtificialGravity.CanSpin(sim, out string reason));
        Assert.False(string.IsNullOrWhiteSpace(reason), "el motivo del bloqueo tiene que explicarse");

        // Sin energia la rampa no avanza: el anillo sigue quieto.
        ArtificialGravity.Spin(sim, Gravity, RingRadius, 1.0);
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(sim));

        // Contraste: con la bateria cargada si se puede girar.
        var charged = InOrbit(Powered());

        Assert.True(ArtificialGravity.CanSpin(charged, out string okReason));
        Assert.Equal(string.Empty, okReason);

        // Con la nave destruida tampoco se gira: la regla es "nave viva y con
        // bateria", no solo bateria.
        var wreck = Crashed();

        Assert.Equal(FlightMode.Destroyed, wreck.Mode);
        Assert.False(ArtificialGravity.CanSpin(wreck, out string deadReason));
        Assert.False(string.IsNullOrWhiteSpace(deadReason));

        // El motivo dice cual de las dos condiciones falla: la nave. Sin este
        // valor, quitar la guarda de destruida pasa desapercibido porque la
        // nave estrellada tampoco tiene bateria con carga.
        Assert.Equal("la nave esta destruida", deadReason);

        ArtificialGravity.Spin(wreck, Gravity, RingRadius, 1.0);
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(wreck));
    }

    [Fact]
    public void LaRampa_AlcanzaLaVelocidadObjetivo()
    {
        var sim = InOrbit(Powered());
        double target = ArtificialGravity.SpinRate(Gravity, RingRadius);
        double step = ArtificialGravity.SpinUpSeconds / 8.0;
        double energyBefore = sim.Vessel.PowerStored;

        Assert.True(energyBefore > 0.0);

        ArtificialGravity.Spin(sim, Gravity, RingRadius, step);

        double afterFirst = ArtificialGravity.AngularVelocity(sim);

        Assert.True(afterFirst > 0.0, "la rampa tiene que empezar a girar");
        Assert.True(afterFirst < target, "la rampa no puede saltar a la velocidad objetivo");

        // La pendiente es la declarada: el accelerationTime de la referencia son
        // 2 s, asi que un paso de `step` deja `target * step / 2`. Sin este
        // valor, duplicar la pendiente no cambia ninguna otra asercion.
        Assert.Equal(target * step / 2.0, afterFirst, 9);

        Assert.True(sim.Vessel.PowerStored < energyBefore, "acelerar el anillo consume bateria");

        for (int i = 0; i < 16; i++)
        {
            ArtificialGravity.Spin(sim, Gravity, RingRadius, step);
        }

        Assert.Equal(target, ArtificialGravity.AngularVelocity(sim), 9);

        // En regimen no se sigue drenando: solo acelera lo que cuesta.
        double energyAtTarget = sim.Vessel.PowerStored;

        ArtificialGravity.Spin(sim, Gravity, RingRadius, step);

        Assert.Equal(energyAtTarget, sim.Vessel.PowerStored, 9);
        Assert.Equal(target, ArtificialGravity.AngularVelocity(sim), 9);
    }

    [Fact]
    public void SinPedidoDeFreno_LaRampaDirectaConservaElGiro()
    {
        // `Spin` sube la rampa y no toca el interruptor: un anillo que solo
        // subio por ahi queda con el interruptor apagado y sin freno pedido.
        var sim = InOrbit(Powered());
        double target = ArtificialGravity.SpinRate(Gravity, RingRadius);

        ArtificialGravity.Spin(sim, Gravity, RingRadius, ArtificialGravity.SpinUpSeconds);

        Assert.Equal(target, ArtificialGravity.AngularVelocity(sim), 9);
        Assert.False(ArtificialGravity.IsEnabled(sim));
        Assert.False(ArtificialGravity.IsStopping(sim));

        // Un paso de vuelo entero: sin pedido de freno el giro no baja ni un
        // tramo de rampa. Sin esta regla, `Advance` frena solo y el anillo que
        // nadie apago termina en cero.
        ArtificialGravity.Advance(sim, ArtificialGravity.SpinUpSeconds);

        Assert.Equal(target, ArtificialGravity.AngularVelocity(sim), 9);
        Assert.False(ArtificialGravity.IsEnabled(sim));
        Assert.False(ArtificialGravity.IsStopping(sim));
    }
}
