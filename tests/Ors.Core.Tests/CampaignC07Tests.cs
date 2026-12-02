using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-07 (item 664): la escala del empuje, el gasto masico y el delta-v medido
/// contra Tsiolkovsky dentro del error propio del esquema de integracion.
///
/// El oraculo es la ley fisica y los literales del catalogo, no el codigo:
///
/// <code>
/// a_0  = 120 tf * 9,8 / 27,5 t = 42,7636 m/s^2
/// mdot = 120 / 240 = 0,5 t/s              (de T = mdot * ISP * g0)
/// t_agotamiento = 18,0 / 0,5 = 36,0 s
/// dv   = 240 * 9,8 * ln(27,5 / 9,5) = 2500,0 m/s
/// </code>
///
/// El delta-v medido no puede coincidir con Tsiolkovsky a 1e-9: el simulador
/// aplica el empuje con la masa del paso anterior (<c>FlightSimulator.cs:774</c>,
/// <c>:779-780</c>), o sea la regla del rectangulo izquierdo sobre
/// <c>integral F dt / m(t)</c>, cuyo error propio vale 2,3e-3 relativo. De ahi
/// la tolerancia de 2,5e-3 (C19-TOLERANCIAS.md:138-191). El 1e-9 del inventario
/// mide otra cosa: la identidad algebraica de <c>Vessel.DeltaV</c> contra
/// Simpson, que ya guarda <c>PropertyIntegratorTests.cs:283</c>. La mitad contra
/// la suma discreta exacta, a 1e-12, es la que ata el esquema; la de
/// Tsiolkovsky, a 2,5e-3, la que dice que esto es un cohete.
///
/// Fixture (C19-CAMPANAS.md:460-519): <c>TestVessels.SingleStage</c> --Hawk
/// 120 tf / 240 s (<c>PartCatalog.cs:197-208</c>), tanque 2x4 con 2,0 t secas y
/// 18,0 t de combustible (<c>:131-139</c>), capsula 4,0 t (<c>:66-81</c>)-- en un
/// estado radial <c>v_0 = 0</c> a dos radios lunares. Con
/// <c>Sandbox.NoGravity</c> y sin conica (<c>ConicOrbit.cs:142-147</c>),
/// <c>InOrbit</c> es falso (<c>FlightSimulator.cs:371-386</c>) y la gravedad del
/// paso queda en cero, asi que lo unico que acelera la nave es el motor.
/// </summary>
public class CampaignC07Tests
{
    /// <summary>Paso de integracion, en segundos: el paso documentado del vuelo.</summary>
    private const double StepSeconds = 0.05;

    /// <summary>Radio de la Luna, en metros: literal de <c>DefaultSolarSystem.cs:237</c>.</summary>
    private const double LunarRadius = 86_500.0;

    /// <summary>Aceleracion estandar del juego, en m/s^2: literal de <c>MathUtil.cs:13</c>.</summary>
    private const double StandardGravity = 9.8;

    /// <summary>Empuje del Hawk, en toneladas-fuerza: literal de <c>PartCatalog.cs:202</c>.</summary>
    private const double EngineThrust = 120.0;

    /// <summary>ISP del Hawk, en segundos: literal de <c>PartCatalog.cs:203</c>.</summary>
    private const double EngineIsp = 240.0;

    /// <summary>Masa cargada del fixture, en toneladas: 3,5 + 2,0 + 18,0 + 4,0.</summary>
    private const double WetMass = 27.5;

    /// <summary>Masa seca del fixture, en toneladas: 3,5 + 2,0 + 4,0.</summary>
    private const double DryMass = 9.5;

    /// <summary>Combustible del fixture, en toneladas: capacidad del tanque 2x4.</summary>
    private const double FuelMass = 18.0;

    /// <summary>Gasto masico derivado de la ecuacion del cohete, en t/s: <c>empuje / ISP</c>.</summary>
    private const double ExpectedMassFlow = EngineThrust / EngineIsp;

    /// <summary>Aceleracion inicial de la ley, en m/s^2: <c>empuje * g0 / masa cargada</c>.</summary>
    private const double ExpectedAcceleration = EngineThrust * StandardGravity / WetMass;

    /// <summary>Tiempo hasta agotar el combustible, en segundos: <c>combustible / gasto</c>.</summary>
    private const double ExpectedBurnSeconds = FuelMass / ExpectedMassFlow;

    /// <summary>Delta-v de Tsiolkovsky, en m/s: <c>ISP * g0 * ln(masa cargada / masa seca)</c>.</summary>
    private static readonly double ExpectedDeltaV = EngineIsp * StandardGravity * System.Math.Log(WetMass / DryMass);

    /// <summary>
    /// Tolerancia de las magnitudes algebraicas (aceleracion inicial, gasto
    /// masico y la suma discreta exacta): 1e-12 relativa, una division y una
    /// multiplicacion sobre literales.
    /// </summary>
    private const double SchemeTolerance = 1e-12;

    /// <summary>
    /// Tolerancia del delta-v medido contra Tsiolkovsky: 2,5e-3 relativa.
    /// El error del rectangulo izquierdo sobre <c>integral dt / m</c> es
    /// <c>(T dt / 2) F mdot / m_min^2 = 5,864 m/s</c>, o sea 2,34e-3 sobre
    /// 2500 m/s; 2,5e-3 deja 7 % sobre esa cota y 3,1x sobre el error real de
    /// 8,10e-4 (C19-TOLERANCIAS.md:157-177).
    /// </summary>
    private const double TsiolkovskyTolerance = 2.5e-3;

    /// <summary>
    /// La regla: el delta-v que produce el vuelo coincide con Tsiolkovsky dentro
    /// del error del esquema, y las tres magnitudes que lo componen --escala del
    /// empuje, gasto masico y tiempo de agotamiento-- son las de la ley.
    /// </summary>
    [Fact]
    public void EmpujeYConsumo_ElDeltaVMedidoCoincideConTsiolkovskyDentroDelErrorDelEsquema()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        Vessel vessel = TestVessels.SingleStage();

        Assert.True(
            System.Math.Abs(vessel.TotalMass - WetMass) <= SchemeTolerance * WetMass,
            $"masa cargada {vessel.TotalMass:0.############} t contra {WetMass:0.############} t del fixture");
        Assert.True(
            System.Math.Abs(vessel.DryMass - DryMass) <= SchemeTolerance * DryMass,
            $"masa seca {vessel.DryMass:0.############} t contra {DryMass:0.############} t del fixture");

        // El gasto se lee antes del quemado: despues la nave queda seca y
        // MassFlow devuelve cero por falta de combustible alcanzable.
        double measuredMassFlow = vessel.MassFlow;

        var state = new OrbitalState(0.0, new Vec2d(0.0, 2.0 * LunarRadius), Vec2d.Zero);
        var simulator = new FlightSimulator(system, vessel, moon, state);
        simulator.Sandbox = new SandboxOptions(NoGravity: true);
        simulator.Throttle = 1.0;

        // El fixture solo mide empuje si el paso no tiene otra fuerza: sin aire
        // no hay arrastre, y sin conica la casilla de gravedad anula la del
        // cuerpo en vez de dejar la excepcion de orbita.
        Assert.False(moon.HasAtmosphere, "la Luna del catalogo tiene atmosfera: el paso no seria solo empuje");
        Assert.Equal(0.0, simulator.AirDensity);
        Assert.False(simulator.InOrbit, "el estado radial de la campana no debe ser una orbita cerrada");

        // Primer paso: la masa del paso es la cargada, asi que la aceleracion
        // medida aisla la conversion tf -> m/s^2.
        simulator.AdvancePhysics(StepSeconds);
        double measuredAcceleration = simulator.RigidBody.Velocity.Magnitude / StepSeconds;

        int burnSteps = 1;
        while (burnSteps < 10_000 && vessel.ActiveThrust > 0.0)
        {
            simulator.AdvancePhysics(StepSeconds);
            burnSteps++;
        }

        double measuredBurnSeconds = burnSteps * StepSeconds;
        double measuredDeltaV = simulator.RigidBody.Velocity.Magnitude;

        Assert.True(
            System.Math.Abs(measuredAcceleration - ExpectedAcceleration) <= SchemeTolerance * ExpectedAcceleration,
            $"aceleracion inicial {measuredAcceleration:0.############} m/s^2 contra {ExpectedAcceleration:0.############} m/s^2 " +
            $"(empuje {EngineThrust} tf, g0 {StandardGravity}, masa {WetMass} t)");

        Assert.True(
            System.Math.Abs(measuredMassFlow - ExpectedMassFlow) <= SchemeTolerance * ExpectedMassFlow,
            $"gasto masico {measuredMassFlow:0.############} t/s contra {ExpectedMassFlow:0.############} t/s " +
            $"(empuje {EngineThrust} / ISP {EngineIsp})");

        // La deteccion del agotamiento solo puede ocurrir en un paso, asi que un
        // paso es el piso fisico de esta medicion: 0,05 s sobre 36 s.
        Assert.True(
            System.Math.Abs(measuredBurnSeconds - ExpectedBurnSeconds) <= StepSeconds,
            $"agotamiento medido a {measuredBurnSeconds:0.####} s contra {ExpectedBurnSeconds:0.####} s " +
            $"(tolerancia un paso de {StepSeconds} s) en {burnSteps} pasos");

        // Suma discreta exacta del esquema: el empuje del paso i se aplica con
        // la masa anterior, m_i = m_0 - i * mdot * dt.
        double mass = WetMass;
        double discreteDeltaV = 0.0;

        for (int i = 0; i < burnSteps; i++)
        {
            discreteDeltaV += EngineThrust * StandardGravity / mass * StepSeconds;
            mass -= ExpectedMassFlow * StepSeconds;
        }

        Assert.True(
            System.Math.Abs(measuredDeltaV - discreteDeltaV) <= SchemeTolerance * discreteDeltaV,
            $"delta-v medido {measuredDeltaV:0.############} m/s contra la suma discreta {discreteDeltaV:0.############} m/s " +
            $"en {burnSteps} pasos de {StepSeconds} s");

        Assert.True(
            System.Math.Abs(measuredDeltaV - ExpectedDeltaV) <= TsiolkovskyTolerance * ExpectedDeltaV,
            $"delta-v medido {measuredDeltaV:0.############} m/s contra Tsiolkovsky {ExpectedDeltaV:0.############} m/s " +
            $"({System.Math.Abs(measuredDeltaV - ExpectedDeltaV) / ExpectedDeltaV:E3} relativo, " +
            $"tolerancia {TsiolkovskyTolerance:E3}): ISP {EngineIsp} s, m0 {WetMass} t, m1 {DryMass} t");
    }
}
