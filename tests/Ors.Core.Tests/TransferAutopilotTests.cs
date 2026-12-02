using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el piloto de transferencia completa (item 388): que espere la
/// ventana, queme la salida, costee, apunte el periapsis del destino, frene y
/// declare la llegada; y que aborte cuando no puede hacerlo.
///
/// El plan sale de <see cref="TransferPlanner"/> con el sistema del juego, y el
/// autopiloto avanza con pasos, sin escena. Las llegadas se colocan con
/// <see cref="FlightSimulator.EnterSphereOfInfluence"/> y
/// <see cref="FlightSimulator.RestoreState"/>, que son API publica del
/// simulador, en lugar de volar cuarenta y cinco mil segundos de costa.
/// </summary>
public class TransferAutopilotTests
{
    private const double ParkingAltitude = 100_000.0;

    /// <summary>Nave en orbita baja terrestre con plan Tierra-Luna ya calculado.</summary>
    private static FlightSimulator Parking(out Vessel vessel, out CelestialBody moon, out TransferPlan plan)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        moon = system.Require("Moon");

        vessel = TestVessels.TwoStage();
        vessel.SetEngines(true);

        ConicOrbit shipOrbit = ConicOrbit.Circular(earth.Radius + ParkingAltitude, earth.Mass);
        plan = TransferPlanner.TryHohmann(shipOrbit, moon.Orbit!, earth.Mass, 0.0)
               ?? throw new InvalidOperationException("el planificador no encontro el plan Tierra-Luna");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0.0, shipOrbit.PositionAt(0.0), shipOrbit.VelocityAt(0.0)));
    }

    private static ManoeuvreNode DepartureNode(FlightSimulator sim, TransferPlan plan)
        => new(sim.CurrentOrbit!, plan.NextWindowTime, plan.DepartureDeltaV, 0);

    private static double DepartureBurn(FlightSimulator sim, TransferPlan plan)
        => DepartureNode(sim, plan).BurnDuration(
            sim.Vessel.EffectiveIsp,
            sim.Vessel.MassFlow,
            sim.Vessel.TotalMass);

    /// <summary>Mueve el reloj de mision sobre la orbita actual, sin volar la espera.</summary>
    private static void JumpTo(FlightSimulator sim, double time)
    {
        OrbitalState state = sim.CurrentOrbit!.StateAt(time);
        sim.RestoreState(time, state.Position, state.Velocity, 0.0, FlightMode.Physics, 0);
    }

    /// <summary>
    /// Lleva el autopiloto desde la espera hasta el costeo volando la quema de
    /// salida. Informa si la fase publica paso por <see cref="TransferPhase.Departure"/>.
    /// </summary>
    private static TransferAutopilot RunDeparture(
        FlightSimulator sim,
        CelestialBody moon,
        TransferPlan plan,
        out bool sawDeparture)
    {
        var autopilot = new TransferAutopilot(plan, sim.CurrentOrbit!, sim.Vessel, moon);

        JumpTo(sim, plan.NextWindowTime - DepartureBurn(sim, plan) * 0.5 - 30.0);

        sawDeparture = false;
        for (int i = 0; i < 40_000 && autopilot.Phase is TransferPhase.WaitWindow or TransferPhase.Departure; i++)
        {
            autopilot.Update(sim);
            sawDeparture |= autopilot.Phase == TransferPhase.Departure;
            sim.Advance(0.02);
        }

        return autopilot;
    }

    /// <summary>Coloca la nave en la esfera del destino con el estado indicado.</summary>
    private static void ArriveAt(FlightSimulator sim, CelestialBody moon, Vec2d position, Vec2d velocity)
    {
        sim.EnterSphereOfInfluence(moon);
        sim.RestoreState(sim.Time, position, velocity, 0.0, FlightMode.Physics, 0);
    }

    /// <summary>
    /// Estado de una hiperbola con periapsis y excentricidad dados, en la
    /// anomalia verdadera indicada, con el argumento del periapsis en cero.
    /// </summary>
    private static OrbitalState Hyperbola(
        double periapsis,
        double eccentricity,
        double trueAnomaly,
        double gravitationalParameter,
        double time)
    {
        double parameter = periapsis * (1.0 + eccentricity);
        double radius = parameter / (1.0 + eccentricity * System.Math.Cos(trueAnomaly));
        double speed = System.Math.Sqrt(gravitationalParameter / parameter);
        double radial = speed * eccentricity * System.Math.Sin(trueAnomaly);
        double transverse = speed * (1.0 + eccentricity * System.Math.Cos(trueAnomaly));

        Vec2d position = Vec2d.FromAngle(trueAnomaly, radius);
        var forward = new Vec2d(-System.Math.Sin(trueAnomaly), System.Math.Cos(trueAnomaly));

        return new OrbitalState(time, position, position.Normalized * radial + forward * transverse);
    }

    private static double CaptureRadius(CelestialBody moon)
        => moon.Radius + TransferAutopilot.DefaultCaptureAltitude;

    [Fact]
    public void SinCombustible_AbortaAntesDeSalir()
    {
        FlightSimulator sim = Parking(out Vessel vessel, out CelestialBody moon, out TransferPlan plan);

        foreach (PartInstance part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        var autopilot = new TransferAutopilot(plan, sim.CurrentOrbit!, vessel, moon);

        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
        Assert.True(autopilot.IsFinished);
        Assert.Null(autopilot.WarpTargetTime);
        Assert.False(autopilot.WantsRealtime);
        Assert.Same(moon, autopilot.Target);
    }

    [Fact]
    public void EsperandoLaVentana_PublicaElInstanteDeLaQuema()
    {
        FlightSimulator sim = Parking(out Vessel vessel, out CelestialBody moon, out TransferPlan plan);
        var autopilot = new TransferAutopilot(plan, sim.CurrentOrbit!, vessel, moon);

        // El piloto de la quema arranca media duracion antes del nodo.
        double start = DepartureNode(sim, plan).Time - DepartureBurn(sim, plan) * 0.5;

        Assert.Equal(TransferPhase.WaitWindow, autopilot.Phase);
        Assert.Equal(start, autopilot.WarpTargetTime!.Value, 6);
        Assert.False(autopilot.WantsRealtime);

        // Esperando, acelera justo hasta la quema con cinco fotogramas de margen.
        double remaining = autopilot.WarpTargetTime.Value - sim.Time;
        Assert.Equal(
            sim.Warp.IndexThatDoesNotOvershoot(remaining, 0.02 * 5.0),
            autopilot.SuggestedWarpIndex(sim, 0.02));
    }

    [Fact]
    public void LaQuemaDeSalida_PasaPorQuemaYTerminaCosteando()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);

        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out bool sawDeparture);

        Assert.True(sawDeparture, $"la fase publica quedo en {autopilot.Phase}");
        Assert.Equal(TransferPhase.Coast, autopilot.Phase);
        Assert.False(autopilot.WantsRealtime);
        Assert.Null(autopilot.WarpTargetTime);
    }

    [Fact]
    public void Costeando_EligeLaAceleracionQueNoSaltaLaLlegada()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);

        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        Assert.Equal(TransferPhase.Coast, autopilot.Phase);

        // Con fotogramas de 0,02 s el tope de 200 s por paso deja el indice 9:
        // 10 000 x 0,02 = 200. El 10 ya saltaria 1 000 s en un fotograma.
        Assert.Equal(9, autopilot.SuggestedWarpIndex(sim, 0.02));
    }

    [Fact]
    public void QuemandoLaSalida_PideTiempoReal()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        var autopilot = new TransferAutopilot(plan, sim.CurrentOrbit!, sim.Vessel, moon);

        JumpTo(sim, plan.NextWindowTime - DepartureBurn(sim, plan) * 0.5 - 30.0);

        for (int i = 0; i < 40_000 && autopilot.Phase == TransferPhase.WaitWindow; i++)
        {
            autopilot.Update(sim);
            sim.Advance(0.02);
        }

        Assert.Equal(TransferPhase.Departure, autopilot.Phase);
        Assert.True(autopilot.WantsRealtime);
        Assert.Null(autopilot.WarpTargetTime);
        Assert.Equal(0, autopilot.SuggestedWarpIndex(sim, 0.02));
    }

    [Fact]
    public void Llegada_ConOrbitaCerrada_DeclaraLaLlegada()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        double radius = CaptureRadius(moon);
        double speed = KeplerSolver.CircularVelocity(moon.Mass, radius);
        ArriveAt(sim, moon, new Vec2d(radius, 0.0), new Vec2d(0.0, speed));

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Done, autopilot.Phase);
        Assert.True(autopilot.IsFinished);
    }

    [Fact]
    public void Llegada_ConPeriapsisAlto_FrenaEnElPeriapsis()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        // Periapsis por encima de la altitud de captura: no hace falta la quema
        // transversal, se frena directamente en el periapsis del arribo.
        double radius = CaptureRadius(moon) + 100_000.0;
        double speed = System.Math.Sqrt(2.0 * moon.Mass / radius) * 1.02;
        ArriveAt(sim, moon, new Vec2d(radius, 0.0), new Vec2d(0.0, speed));

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Capture, autopilot.Phase);
    }

    [Fact]
    public void LaCaptura_AlTerminarLaQuema_CierraLaOrbita()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        double radius = CaptureRadius(moon) + 100_000.0;
        double speed = System.Math.Sqrt(2.0 * moon.Mass / radius) * 1.02;
        ArriveAt(sim, moon, new Vec2d(radius, 0.0), new Vec2d(0.0, speed));

        autopilot.Update(sim);
        Assert.Equal(TransferPhase.Capture, autopilot.Phase);

        for (int i = 0; i < 40_000 && autopilot.Phase == TransferPhase.Capture; i++)
        {
            autopilot.Update(sim);
            sim.Advance(0.02);
        }

        Assert.Equal(TransferPhase.Done, autopilot.Phase);
        Assert.True(sim.CurrentOrbit!.IsClosed);
    }

    [Fact]
    public void Llegada_ConPeriapsisBajo_SubeElPeriapsisAntesDeFrenar()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        // Periapsis de 280 km, por debajo de la altitud de captura de 200 km
        // sobre la superficie de la Luna (286,5 km de radio): hay que subirlo.
        double periapsis = moon.Radius + 194_000.0;
        OrbitalState approach = Hyperbola(periapsis, 1.2, -System.Math.PI / 2.0, moon.Mass, sim.Time);
        ArriveAt(sim, moon, approach.Position, approach.Velocity);

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Targeting, autopilot.Phase);
    }

    [Fact]
    public void LaQuemaDePeriapsis_AlTerminar_PasaAFrenar()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        double periapsis = moon.Radius + 194_000.0;
        OrbitalState approach = Hyperbola(periapsis, 1.2, -System.Math.PI / 2.0, moon.Mass, sim.Time);
        ArriveAt(sim, moon, approach.Position, approach.Velocity);

        autopilot.Update(sim);
        Assert.Equal(TransferPhase.Targeting, autopilot.Phase);

        for (int i = 0; i < 40_000 && autopilot.Phase == TransferPhase.Targeting; i++)
        {
            autopilot.Update(sim);
            sim.Advance(0.02);
        }

        Assert.Equal(TransferPhase.Capture, autopilot.Phase);
    }

    [Fact]
    public void QuemandoElPeriapsis_ConservaLaFaseDeApunteria()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        double periapsis = moon.Radius + 194_000.0;
        OrbitalState approach = Hyperbola(periapsis, 1.2, -System.Math.PI / 2.0, moon.Mass, sim.Time);
        ArriveAt(sim, moon, approach.Position, approach.Velocity);
        autopilot.Update(sim);
        Assert.Equal(TransferPhase.Targeting, autopilot.Phase);

        // Dos segundos: el piloto de la quema ya esta girando para apuntar y
        // pide tiempo real, pero la transferencia sigue apuntando el periapsis.
        for (int i = 0; i < 100; i++)
        {
            autopilot.Update(sim);
            Assert.Equal(TransferPhase.Targeting, autopilot.Phase);
            sim.Advance(0.02);
        }
    }

    [Fact]
    public void Llegada_SinOrbitaValida_Aborta()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        // Velocidad nula: sin momento angular no hay conica que apuntar.
        ArriveAt(sim, moon, new Vec2d(moon.Radius + 1_000_000.0, 0.0), Vec2d.Zero);

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
        Assert.True(autopilot.IsFinished);
    }

    [Fact]
    public void Llegada_SinCombustible_AbortaAntesDeFrenar()
    {
        FlightSimulator sim = Parking(out Vessel vessel, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        foreach (PartInstance part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        double radius = CaptureRadius(moon) + 100_000.0;
        double speed = System.Math.Sqrt(2.0 * moon.Mass / radius) * 1.02;
        ArriveAt(sim, moon, new Vec2d(radius, 0.0), new Vec2d(0.0, speed));

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
    }

    [Fact]
    public void Llegada_SinCombustibleConPeriapsisBajo_AbortaAntesDelApunteria()
    {
        FlightSimulator sim = Parking(out Vessel vessel, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        foreach (PartInstance part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        double periapsis = moon.Radius + 194_000.0;
        OrbitalState approach = Hyperbola(periapsis, 1.2, -System.Math.PI / 2.0, moon.Mass, sim.Time);
        ArriveAt(sim, moon, approach.Position, approach.Velocity);

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
    }

    [Fact]
    public void Llegada_ConPeriapsisYaPasado_Aborta()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        // Periapsis alto (no hace falta apuntarlo) pero ya quedado atras: en una
        // trayectoria abierta no hay segunda oportunidad de frenar.
        double periapsis = CaptureRadius(moon) + 14_000.0;
        OrbitalState approach = Hyperbola(periapsis, 1.2, System.Math.PI / 3.0, moon.Mass, sim.Time);
        ArriveAt(sim, moon, approach.Position, approach.Velocity);

        autopilot.Update(sim);

        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
    }

    [Fact]
    public void SinLlegar_AlVencimientoDelPlazo_Aborta()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);
        Assert.Equal(TransferPhase.Coast, autopilot.Phase);

        // Tres transferencias y una hora de holgura desde la ventana.
        double deadline = plan.NextWindowTime + plan.TransferTime * 3.0 + 3600.0;

        JumpTo(sim, deadline);
        autopilot.Update(sim);
        Assert.Equal(TransferPhase.Coast, autopilot.Phase);

        JumpTo(sim, deadline + 0.5);
        autopilot.Update(sim);
        Assert.Equal(TransferPhase.Aborted, autopilot.Phase);
    }

    [Fact]
    public void EnCosteo_NoSeDeclaraTerminada()
    {
        FlightSimulator sim = Parking(out _, out CelestialBody moon, out TransferPlan plan);
        TransferAutopilot autopilot = RunDeparture(sim, moon, plan, out _);

        Assert.Equal(TransferPhase.Coast, autopilot.Phase);
        Assert.False(autopilot.IsFinished);
        Assert.Contains("transferencia a Moon", autopilot.ToString());
        Assert.Contains("Coast", autopilot.ToString());
    }
}
