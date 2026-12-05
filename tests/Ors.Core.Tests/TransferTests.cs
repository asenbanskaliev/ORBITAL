using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el planeador de transferencias de Hohmann contra numeros calculados
/// a mano para el sistema del juego.
/// </summary>
public class TransferTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;

    /// <summary>Orbita baja terrestre de 100 km.</summary>
    private static ConicOrbit LowEarthOrbit() => ConicOrbit.Circular(314_970.0 + 100_000.0, EarthMu);

    private static ConicOrbit MoonOrbit()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");
        return moon.Orbit!;
    }

    [Fact]
    public void TierraLuna_QuemaDeSalida()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.NotNull(plan);

        // v1 = sqrt(mu/r1) = 1530.6 m/s; sqrt(2*r2/(r1+r2)) - 1 = 0.3887.
        Assert.InRange(plan!.DepartureDeltaV, 590.0, 600.0);
    }

    /// <summary>
    /// La segunda mitad de la cifra que el HUD imprime como "(+595 +216)": el
    /// delta-v de circularizacion al llegar. Se calcula con la formula de
    /// Hohmann, v2*(1 - sqrt(2*r1/(r1+r2))), y para la orbita baja terrestre y
    /// la Luna da 215,9 m/s.
    /// </summary>
    [Fact]
    public void TierraLuna_CircularizacionAlLlegar()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.NotNull(plan);
        Assert.InRange(plan!.ArrivalDeltaV, 215.0, 217.0);
    }

    [Fact]
    public void TierraLuna_DuracionDeLaTransferencia()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        // Medio periodo de la elipse con a = (414 970 + 11 200 000) / 2.
        Assert.InRange(plan!.TransferTime, 43_000.0, 46_000.0);
    }

    [Fact]
    public void TierraLuna_AnguloDeFaseNecesario()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        // pi - n_luna * t_transferio = 1.97 rad, unos 113 grados por delante.
        double degrees = plan!.RequiredPhaseAngle * MathUtil.Rad2Deg;

        Assert.InRange(degrees, 105.0, 120.0);
    }

    [Fact]
    public void TierraLuna_HayVentanaEnElFuturo()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.True(plan!.HasWindow, "deberia existir una ventana de salida");
        Assert.True(plan.NextWindowTime > 0, $"ventana en {plan.NextWindowTime}");
        Assert.True(plan.WaitTime(0) < 3.0 * MoonOrbit().Period);
    }

    /// <summary>
    /// La espera hasta la ventana se mide desde el instante que se pide: en la
    /// propia ventana es cero. Con `now = 0` la resta y la suma de
    /// <c>WaitTime</c> coinciden, asi que hay que preguntar en la ventana.
    /// </summary>
    [Fact]
    public void EsperarHastaLaVentana_EsCeroEnLaVentana()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.True(plan!.HasWindow);
        Assert.Equal(0.0, plan.WaitTime(plan.NextWindowTime), 9);
    }

    /// <summary>
    /// La cifra que el HUD imprime —"ventana en 0,3 h"— es la espera hasta la
    /// PRIMERA geometria de salida: 912 s, que a un decimal son 0,3 h. Un
    /// muestreo mas grueso tambien encuentra raices de la fase, todas validas,
    /// pero no la primera, y la cifra del HUD se va a miles de horas.
    /// </summary>
    [Fact]
    public void TierraLuna_LaVentanaEsLaPrimera()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.Equal(0.3, plan!.WaitTime(0) / 3600.0, 1);
    }

    [Fact]
    public void EnLaVentana_LaFaseCoincide()
    {
        var ship = LowEarthOrbit();
        var moon = MoonOrbit();
        var plan = TransferPlanner.TryHohmann(ship, moon, EarthMu, now: 0);

        double phase = TransferPlanner.PhaseAt(ship, moon, plan!.NextWindowTime);
        double error = System.Math.Abs(MathUtil.AngleDifference(phase, plan.RequiredPhaseAngle));

        Assert.True(error < 1e-4, $"error de fase {error}");
    }

    /// <summary>
    /// La misma afirmacion que <see cref="EnLaVentana_LaFaseCoincide"/>, pero
    /// midiendo el angulo con las posiciones y no con
    /// <see cref="TransferPlanner.PhaseAt"/>: si el signo de PhaseAt se
    /// invierte, la ventana se busca para la geometria espejada y la prueba
    /// anterior sigue verde porque se contrasta contra si misma.
    /// </summary>
    [Fact]
    public void EnLaVentana_LaFaseGeometricaCoincide()
    {
        var ship = LowEarthOrbit();
        var moon = MoonOrbit();
        var plan = TransferPlanner.TryHohmann(ship, moon, EarthMu, now: 0);

        double angle = MathUtil.NormalizeAngle(
            moon.PositionAt(plan!.NextWindowTime).AngleRadians
            - ship.PositionAt(plan.NextWindowTime).AngleRadians);
        double error = System.Math.Abs(MathUtil.AngleDifference(angle, plan.RequiredPhaseAngle));

        Assert.True(error < 1e-4, $"error de fase geometrica {error}");
    }

    [Fact]
    public void ElipseDeTransferencia_TocaLosDosRadios()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        double inner = System.Math.Min(plan!.FromRadius, plan.ToRadius);
        double outer = System.Math.Max(plan.FromRadius, plan.ToRadius);

        Assert.Equal(inner, plan.TransferOrbit.Periapsis, 1);
        Assert.Equal(outer, plan.TransferOrbit.Apoapsis, 1);
    }

    [Fact]
    public void DeltaVTotal_SumaSalidaYCircularizacion()
    {
        var plan = TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.Equal(
            System.Math.Abs(plan!.DepartureDeltaV) + System.Math.Abs(plan.ArrivalDeltaV),
            plan.TotalDeltaV,
            6);
        Assert.True(plan.TotalDeltaV > plan.DepartureDeltaV);
    }

    [Fact]
    public void DestinoMasCercano_PideFrenar()
    {
        var ship = ConicOrbit.Circular(1_000_000.0, EarthMu);
        var target = ConicOrbit.Circular(600_000.0, EarthMu);

        var plan = TransferPlanner.TryHohmann(ship, target, EarthMu, now: 0);

        Assert.NotNull(plan);
        Assert.True(plan!.DepartureDeltaV < 0, $"dv de salida = {plan.DepartureDeltaV}");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.1)]
    [InlineData(2.7)]
    [InlineData(-2.7)]
    public void OrbitasCircularesCercanas_EncuentraLaPrimeraVentanaAunqueTardeMuchosPeriodos(double phase)
    {
        const double r1 = 1_000_000, r2 = 1_001_000;
        var ship = ConicOrbit.Circular(r1, EarthMu);
        var target = ConicOrbit.Circular(r2, EarthMu, phase: phase);
        var plan = TransferPlanner.TryHohmann(ship, target, EarthMu, now: 0)!;
        // Oráculo: la velocidad angular de la órbita interior es mayor.
        // La fase decrece de forma lineal; la siguiente raíz se obtiene
        // recorriendo menos de una vuelta relativa.
        double n1 = Math.Sqrt(EarthMu / (r1 * r1 * r1));
        double n2 = Math.Sqrt(EarthMu / (r2 * r2 * r2));
        double delta = (phase - plan.RequiredPhaseAngle) % Math.Tau;
        if (delta < 0) delta += Math.Tau;
        double expected = delta / (n1 - n2);
        Assert.True(plan.HasWindow);
        Assert.InRange(Math.Abs(plan.NextWindowTime - expected), 0, .001);
        Assert.InRange(Math.Abs(MathUtil.AngleDifference(
            TransferPlanner.PhaseAt(ship, target, plan.NextWindowTime), plan.RequiredPhaseAngle)), 0, 1e-7);
        Assert.True(plan.WaitTime(0) <= Math.Tau / (n1 - n2));
    }

    [Fact]
    public void VentanaCircularExacta_NoEsperaOtraRevolucion()
    {
        var ship = ConicOrbit.Circular(1_000_000, EarthMu);
        var target = ConicOrbit.Circular(2_000_000, EarthMu);
        var plan = TransferPlanner.TryHohmann(ship, target, EarthMu, 0)!;
        var aligned = ConicOrbit.Circular(2_000_000, EarthMu, phase: plan.RequiredPhaseAngle);
        var now = TransferPlanner.TryHohmann(ship, aligned, EarthMu, 0)!;
        Assert.Equal(0d, now.NextWindowTime);
    }

    [Fact]
    public void ParametroNoFinito_RechazaSinCrearConicaInvalida()
    {
        Assert.Equal(TransferBlock.UnknownCentralMass,
            TransferPlanner.TryPlan(LowEarthOrbit(), MoonOrbit(), double.NaN, 0).Rejection);
        Assert.Equal(TransferBlock.UnknownCentralMass,
            TransferPlanner.TryPlan(LowEarthOrbit(), MoonOrbit(), double.PositiveInfinity, 0).Rejection);
    }

    [Fact]
    public void OrbitasCoincidentes_NoProducenPlan()
    {
        var ship = ConicOrbit.Circular(500_000.0, EarthMu);

        Assert.Null(TransferPlanner.TryHohmann(ship, ship, EarthMu, now: 0));
    }

    [Fact]
    public void ParametroGravitacionalInvalido_NoProducePlan()
    {
        Assert.Null(TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), 0, now: 0));
    }

    [Fact]
    public void OrbitaDeDestinoAbierta_NoProducePlan()
    {
        var ship = LowEarthOrbit();
        var escape = ConicOrbit.TryCreate(
            new OrbitalState(0, new Vec2d(1_000_000, 0), new Vec2d(0, 2000)),
            EarthMu)!;

        Assert.True(escape.IsEscaping);

        // Un destino hiperbolico no tiene semieje mayor positivo: no hay
        // Hohmann contra el. Devolver null es lo correcto, no inventar un plan.
        Assert.Null(TransferPlanner.TryHohmann(ship, escape, EarthMu, now: 0));
    }

    [Fact]
    public void OrbitasCasiIguales_ProducenPlanAunqueLaVentanaTarde()
    {
        var ship = ConicOrbit.Circular(1_000_000.0, EarthMu);
        var target = ConicOrbit.Circular(1_001_000.0, EarthMu);

        var plan = TransferPlanner.TryHohmann(ship, target, EarthMu, now: 0);

        Assert.NotNull(plan);
        // El periodo sinodico es enorme: puede no encontrarse ventana en el
        // horizonte, y eso no debe romper nada.
        Assert.True(plan!.HasWindow || double.IsPositiveInfinity(plan.NextWindowTime));
    }

    /// <summary>
    /// La causa que el HUD confundia: la nave YA esta en orbita, pero coincide
    /// con la del destino, asi que no hay transferencia que hacer. El aviso no
    /// puede decir "hace falta estar en orbita" porque seria falso.
    /// </summary>
    [Fact]
    public void SinPlan_YaEnLaOrbitaDelDestino_PublicaEseMotivo()
    {
        var ship = ConicOrbit.Circular(500_000.0, EarthMu);
        var target = ConicOrbit.Circular(500_000.5, EarthMu);

        var result = TransferPlanner.TryPlan(ship, target, EarthMu, now: 0);

        Assert.Null(result.Plan);
        Assert.Equal(TransferBlock.SameOrbit, result.Rejection);
        Assert.Equal(result.Rejection, TransferPlanner.NoPlanReason(ship, target, EarthMu, now: 0));
    }

    /// <summary>
    /// Sin orbita actual el motivo es el que el HUD ya nombraba, y ahora lo
    /// escribe el planificador: es la unica causa en la que esa frase es cierta.
    /// </summary>
    [Fact]
    public void SinPlan_FueraDeOrbita_PublicaQueFaltaEstarEnOrbita()
    {
        var result = TransferPlanner.TryPlan(null, MoonOrbit(), EarthMu, now: 0);

        Assert.Null(result.Plan);
        Assert.Equal(TransferBlock.ShipNotInOrbit, result.Rejection);
        Assert.Equal(
            TransferBlock.ShipNotInOrbit,
            TransferPlanner.NoPlanReason(null, MoonOrbit(), EarthMu, now: 0));
    }

    /// <summary>
    /// Con destino y sin orbita de destino el motivo es del destino, no de la
    /// nave: el jugador esta en orbita y el aviso no puede culparlo a el.
    /// </summary>
    [Fact]
    public void SinPlan_DestinoSinOrbita_PublicaElMotivoDelDestino()
    {
        var result = TransferPlanner.TryPlan(LowEarthOrbit(), null, EarthMu, now: 0);

        Assert.Null(result.Plan);
        Assert.Equal(TransferBlock.TargetWithoutOrbit, result.Rejection);
    }

    /// <summary>
    /// Cuando el plan existe no hay motivo que publicar: agregar el motivo no
    /// cambio el camino feliz.
    /// </summary>
    [Fact]
    public void ConPlan_NoPublicaMotivo()
    {
        var result = TransferPlanner.TryPlan(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0);

        Assert.NotNull(result.Plan);
        Assert.Null(result.Rejection);
        Assert.Null(TransferPlanner.NoPlanReason(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0));
        Assert.Equal(
            TransferPlanner.TryHohmann(LowEarthOrbit(), MoonOrbit(), EarthMu, now: 0)!.DepartureDeltaV,
            result.Plan!.DepartureDeltaV,
            9);
    }

    [Fact]
    public void TransferenciaHeliocentrica_TierraMarte()
    {
        var earth = World.Require("Earth");
        var mars = World.Require("Mars");
        double sunMu = World.Root.Mass;

        var ship = ConicOrbit.Circular(earth.Orbit!.SemiMajorAxis, sunMu);
        var plan = TransferPlanner.TryHohmann(ship, mars.Orbit!, sunMu, now: 0);

        Assert.NotNull(plan);

        // v1 = sqrt(mu/a) = 6327 m/s y el factor de Hohmann es 0.0988.
        Assert.InRange(plan!.DepartureDeltaV, 600.0, 660.0);

        // a_t = 9.4375e9 m: medio periodo de 5.26e6 s, unos 61 dias.
        Assert.InRange(plan.TransferTime, 4.5e6, 6.0e6);
    }

    /// <summary>
    /// La ventana de salida tambien es una cifra del HUD. El periodo sinodico
    /// Tierra-Marte es de unos 780 dias: cabe en los tres periodos que usa el
    /// horizonte del planificador, pero no en el cuarto de periodo que dejaria
    /// de buscar un horizonte recortado.
    /// </summary>
    [Fact]
    public void TierraMarte_LaVentanaSeEncuentraDentroDelHorizonte()
    {
        var earth = World.Require("Earth");
        var mars = World.Require("Mars");
        double sunMu = World.Root.Mass;

        var ship = ConicOrbit.Circular(earth.Orbit!.SemiMajorAxis, sunMu);
        var plan = TransferPlanner.TryHohmann(ship, mars.Orbit!, sunMu, now: 0);

        Assert.True(plan!.HasWindow, $"sin ventana: {plan.NextWindowTime}");
        Assert.True(plan.WaitTime(0) > 0.0, $"ventana en {plan.WaitTime(0)} s");
    }
}
