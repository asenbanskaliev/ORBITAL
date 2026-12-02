using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la mecanica orbital contra casos con solucion analitica conocida.
/// Cualquier error aca se propaga a la prediccion de trayectorias y al mapa.
/// </summary>
public class OrbitalTests
{
    // Parametro gravitacional de la Tierra del juego (la referencia): g=9.8, R=314970 m.
    private const double EarthG = 9.8;
    private const double EarthR = 314970.0;
    private const double EarthMu = EarthG * EarthR * EarthR;

    [Fact]
    public void OrbitaCircular_TienePeriodoCorrecto()
    {
        double radius = EarthR + 100_000.0;
        var orbit = ConicOrbit.Circular(radius, EarthMu);

        double expectedPeriod = System.Math.Tau * System.Math.Sqrt(radius * radius * radius / EarthMu);

        Assert.Equal(0.0, orbit.Eccentricity, 9);
        Assert.Equal(radius, orbit.Periapsis, 3);
        Assert.Equal(radius, orbit.Apoapsis, 3);
        Assert.Equal(expectedPeriod, orbit.Period, 6);
    }

    [Fact]
    public void OrbitaCircular_MantieneRadioEnTodasLasFases()
    {
        double radius = EarthR + 100_000.0;
        var orbit = ConicOrbit.Circular(radius, EarthMu);

        for (int i = 0; i < 8; i++)
        {
            double t = orbit.Period * i / 8.0;
            Assert.Equal(radius, orbit.PositionAt(t).Magnitude, 1);
        }
    }

    [Fact]
    public void OrbitaCircular_VelocidadConstanteYTangencial()
    {
        double radius = EarthR + 100_000.0;
        var orbit = ConicOrbit.Circular(radius, EarthMu);
        double expectedSpeed = System.Math.Sqrt(EarthMu / radius);

        for (int i = 0; i < 4; i++)
        {
            double t = orbit.Period * i / 4.0;
            var state = orbit.StateAt(t);

            Assert.Equal(expectedSpeed, state.Speed, 6);
            // En una orbita circular la velocidad es perpendicular al radio.
            Assert.Equal(0.0, Vec2d.Dot(state.Position.Normalized, state.Velocity.Normalized), 6);
        }
    }

    [Fact]
    public void OrbitaElipse_RecuperaLosElementosDeEntrada()
    {
        // Elipse con semieje mayor 500 km sobre el centro de la Tierra.
        double a = EarthR + 300_000.0;
        double e = 0.3;
        var orbit = ConicOrbit.FromElements(a, e, 0.5, 1.0, EarthMu);

        Assert.Equal(a, orbit.SemiMajorAxis, 0);
        Assert.Equal(e, orbit.Eccentricity, 9);
        Assert.Equal(0.5, orbit.ArgumentOfPeriapsis, 9);
        Assert.Equal(a * (1 - e), orbit.Periapsis, 1);
        Assert.Equal(a * (1 + e), orbit.Apoapsis, 1);
    }

    [Fact]
    public void OrbitaElipse_PasaPorPeriapsisYApoapsisEnLosTiemposEsperados()
    {
        double a = EarthR + 300_000.0;
        double e = 0.25;
        var orbit = ConicOrbit.FromElements(a, e, 0.0, System.Math.PI, EarthMu);

        // Arrancamos en apoapsis; medio periodo despues estamos en periapsis.
        double apoapsisRadius = orbit.PositionAt(0).Magnitude;
        double periapsisRadius = orbit.PositionAt(orbit.Period * 0.5).Magnitude;

        Assert.Equal(a * (1 + e), apoapsisRadius, 1);
        Assert.Equal(a * (1 - e), periapsisRadius, 1);
    }

    [Fact]
    public void OrbitaHiperbolica_EsAbiertaYNoTienePeriodo()
    {
        double radius = EarthR + 200_000.0;
        // Velocidad por encima de la de escape => trayectoria abierta.
        double escape = System.Math.Sqrt(2.0 * EarthMu / radius);
        var state = new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, escape * 1.2));

        var orbit = ConicOrbit.TryCreate(state, EarthMu);

        Assert.NotNull(orbit);
        Assert.True(orbit!.Eccentricity > 1.0);
        Assert.True(orbit.IsEscaping);
        Assert.Equal(0.0, orbit.Period);
        Assert.True(double.IsPositiveInfinity(orbit.Apoapsis));
    }

    [Fact]
    public void EstadoNulo_NoProduceOrbita()
    {
        var state = new OrbitalState(0, new Vec2d(EarthR, 0), Vec2d.Zero);

        Assert.Null(ConicOrbit.TryCreate(state, EarthMu));
    }

    [Fact]
    public void Propagacion_ConservaEnergiaYMomentoAngular()
    {
        var orbit = ConicOrbit.FromElements(EarthR + 400_000.0, 0.4, 1.1, 2.0, EarthMu);
        var start = orbit.StateAt(0);

        double energy0 = start.SpecificEnergy(EarthMu);
        double h0 = Vec2d.Cross(start.Position, start.Velocity);

        for (int i = 1; i <= 10; i++)
        {
            var state = orbit.StateAt(orbit.Period * i / 10.0);

            Assert.Equal(energy0, state.SpecificEnergy(EarthMu), 3);
            Assert.Equal(h0, Vec2d.Cross(state.Position, state.Velocity), 3);
        }
    }

    [Fact]
    public void Propagacion_EsReversible()
    {
        var orbit = ConicOrbit.FromElements(EarthR + 400_000.0, 0.2, 0.7, 0.3, EarthMu);
        double t = orbit.Period * 0.37;

        var forward = orbit.StateAt(t);
        var back = ConicOrbit.TryCreate(forward, EarthMu)!.StateAt(0);

        Assert.Equal(orbit.PositionAt(0).X, back.Position.X, 0);
        Assert.Equal(orbit.PositionAt(0).Y, back.Position.Y, 0);
    }

    [Fact]
    public void SolverDeKepler_ResuelveLaEcuacionParaExcentricidadesAltas()
    {
        foreach (double e in new[] { 0.0, 0.1, 0.5, 0.85, 0.95, 0.99 })
        {
            foreach (double m in new[] { 0.0, 0.5, 1.5, 3.0, 6.0 })
            {
                double E = KeplerSolver.EccentricAnomaly(m, e);
                double residual = E - e * System.Math.Sin(E) - m;

                Assert.True(System.Math.Abs(residual) < 1e-5, $"e={e} M={m} residual={residual}");
            }
        }
    }

    [Fact]
    public void AnomaliaVerdaderaYExcentrica_SonInversas()
    {
        foreach (double e in new[] { 0.0, 0.3, 0.9 })
        {
            foreach (double v in new[] { 0.1, 1.0, 2.5, -1.5 })
            {
                double E = KeplerSolver.EccentricAnomalyFromTrue(v, e);
                double back = KeplerSolver.TrueAnomalyFromEccentric(E, e);

                Assert.Equal(v, back, 6);
            }
        }
    }

    [Fact]
    public void VelocidadDeEscape_EsSqrt2VecesLaCircular()
    {
        double radius = EarthR;
        double circular = KeplerSolver.CircularVelocity(EarthMu, radius);
        double escape = KeplerSolver.EscapeVelocity(EarthMu, radius);

        Assert.Equal(System.Math.Sqrt(2.0), escape / circular, 9);
    }

    [Fact]
    public void EsferaDeInfluencia_UsaLaFormulaDeLaplace()
    {
        // Luna del juego: a = 11.2e6 m, m = 1.42*86500^2, padre Tierra.
        double moonMass = 1.42 * 86500.0 * 86500.0;
        double soi = KeplerSolver.SphereOfInfluence(11_200_000.0, moonMass, EarthMu, 1.35);

        // Comprobacion de orden de magnitud: la SOI lunar debe ser mucho menor
        // que la distancia orbital y mucho mayor que el radio de la Luna.
        Assert.True(soi > 86_500.0);
        Assert.True(soi < 11_200_000.0);
    }

    [Fact]
    public void ProximoPasoPorAnomalia_EsFuturoYCoherente()
    {
        var orbit = ConicOrbit.FromElements(EarthR + 300_000.0, 0.2, 0.0, 0.5, EarthMu);

        double next = orbit.NextTimeAtTrueAnomaly(0.0, 0.0);

        Assert.True(next > 0);
        Assert.True(next <= orbit.Period + 1e-6);
        Assert.Equal(0.0, orbit.TrueAnomalyAt(next), 5);
    }
}
