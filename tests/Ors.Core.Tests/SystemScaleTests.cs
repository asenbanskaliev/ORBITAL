using Ors.Core.Career;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el preset de dificultad escale el sistema solar y no solo las
/// piezas: radio, distancia orbital, atmosfera y, a traves de ellos, la esfera
/// de influencia.
///
/// Lo que se conserva al escalar es la gravedad de superficie. Por eso mu
/// (= g * r^2) crece con el cuadrado del radio y la velocidad orbital
/// (v = sqrt(mu / r) = sqrt(g * r)) crece con la raiz del radio: en Realista la
/// misma nave que llega a orbita en Normal se queda corta.
///
/// La excepcion son los cuerpos que declaran su propia escala de radio o de
/// gravedad (``), que se validan con su propio factor; sus
/// casos estan en <see cref="SystemOverrideTests"/>.
/// </summary>
public class SystemScaleTests
{
    /// <summary>Tolerancia relativa de las comparaciones geometricas.</summary>
    private const double Tolerance = 1e-9;

    [Fact]
    public void ElPresetNormal_NoCambiaNingunCuerpo()
    {
        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem normal = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Normal));

        Assert.Equal(plain.Bodies.Count, normal.Bodies.Count);

        foreach (CelestialBody reference in plain.Bodies)
        {
            CelestialBody actual = normal.Require(reference.CodeName);

            AssertClose(reference.Radius, actual.Radius);
            AssertClose(reference.SurfaceGravity, actual.SurfaceGravity);
            AssertClose(reference.Mass, actual.Mass);
            AssertClose(reference.SphereOfInfluence, actual.SphereOfInfluence);
            AssertClose(reference.TimewarpHeight, actual.TimewarpHeight);
            AssertClose(reference.MaxTerrainHeight, actual.MaxTerrainHeight);
            AssertClose(reference.RotationPeriod, actual.RotationPeriod);
            Assert.Equal(reference.DisplayName, actual.DisplayName);

            if (reference.Orbit is null)
            {
                Assert.Null(actual.Orbit);
            }
            else
            {
                Assert.NotNull(actual.Orbit);
                AssertClose(reference.Orbit.SemiMajorAxis, actual.Orbit!.SemiMajorAxis);
                AssertClose(reference.Orbit.Eccentricity, actual.Orbit.Eccentricity);
            }

            Assert.Equal(reference.Atmosphere is null, actual.Atmosphere is null);

            if (reference.Atmosphere is not null)
            {
                AssertClose(reference.Atmosphere.Height, actual.Atmosphere!.Height);
                AssertClose(reference.Atmosphere.Curve, actual.Atmosphere.Curve);
                AssertClose(reference.Atmosphere.SurfaceDensity, actual.Atmosphere.SurfaceDensity);
            }
        }
    }

    [Fact]
    public void ElPresetRealista_EscalaElRadio()
    {
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        Assert.Equal(20.0, preset.SystemScale, 9);

        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem realistic = DefaultSolarSystem.Create(preset);

        foreach (CelestialBody reference in plain.Bodies)
        {
            CelestialBody actual = realistic.Require(reference.CodeName);

            // : el radio de un cuerpo sale de su propia
            // entrada de radiusDifficultyScale si la declara y, si no, de la
            // escala global. El override reemplaza a la global, no se multiplica
            // con ella, así que el cuerpo se valida con su propio factor.
            double radiusScale = preset.BodyOverrides.TryGetRadiusScale(reference.CodeName, out double ownRadius)
                ? ownRadius
                : preset.SystemScale;

            AssertClose(reference.Radius * radiusScale, actual.Radius);

            // : la gravedad de superficie se conserva con
            // factor 1.0 salvo que el cuerpo declare gravityDifficultyScale; en
            // ese caso se valida con su propio factor (la Luna, 1.141).
            double gravityScale = preset.BodyOverrides.TryGetGravityScale(reference.CodeName, out double ownGravity)
                ? ownGravity
                : 1.0;

            AssertClose(reference.SurfaceGravity * gravityScale, actual.SurfaceGravity);

            // Se conserva la gravedad de superficie; mu crece con el radio al
            // cuadrado porque mu = g * r^2, con la gravedad y el radio efectivos
            // de este cuerpo.
            AssertClose(reference.Mass * gravityScale * radiusScale * radiusScale, actual.Mass);
        }

        // El dolor de Realista, medido: la velocidad orbital en la superficie
        // crece con la raiz del radio. Se mide en la Tierra, que no declara
        // ningun override.
        CelestialBody plainEarth = plain.Require("Earth");
        CelestialBody realisticEarth = realistic.Require("Earth");

        AssertClose(
            plainEarth.CircularVelocityAt(plainEarth.Radius) * System.Math.Sqrt(preset.SystemScale),
            realisticEarth.CircularVelocityAt(realisticEarth.Radius));
    }

    [Fact]
    public void ElPresetRealista_EscalaLaAtmosferaYLaSOI()
    {
        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        Assert.Equal(3.3333333, preset.AtmosphereScale, 9);
        Assert.Equal(3.0, preset.AtmosphereCurveScale, 9);

        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem realistic = DefaultSolarSystem.Create(preset);

        foreach (CelestialBody reference in plain.Bodies)
        {
            CelestialBody actual = realistic.Require(reference.CodeName);

            if (reference.Atmosphere is not null)
            {
                Assert.NotNull(actual.Atmosphere);
                AssertClose(reference.Atmosphere.Height * preset.AtmosphereScale, actual.Atmosphere!.Height);
                AssertClose(reference.Atmosphere.Curve * preset.AtmosphereCurveScale, actual.Atmosphere.Curve);
            }

            if (reference.Orbit is null)
            {
                continue;
            }

            // La distancia orbital escala con el radio global. Por eso la SOI,
            // que sale de la distancia y de las masas, escala con el mismo
            // factor y sigue rodeando al cuerpo: ninguna luna queda enterrada en
            // su planeta.
            AssertClose(reference.Orbit.SemiMajorAxis * preset.SystemScale, actual.Orbit!.SemiMajorAxis);

            //  y :173-180: si el cuerpo o su padre declaran
            // radio o gravedad propia, el override reemplaza a la escala global
            // y la relacion de masas cambia. En ese caso la SOI se valida contra
            // su propio factor; si no, la igualdad uniforme de siempre.
            double soiScale = HasOwnScale(preset, reference.CodeName) || HasOwnScale(preset, reference.Parent!.CodeName)
                ? preset.SystemScale * System.Math.Pow(
                    MassScale(preset, reference.CodeName) / MassScale(preset, reference.Parent!.CodeName), 0.4)
                : preset.SystemScale;

            AssertClose(reference.SphereOfInfluence * soiScale, actual.SphereOfInfluence);

            // La SOI sigue siendo la mayor de las tres magnitudes del cuerpo.
            double atmosphereTop = actual.Atmosphere is null
                ? actual.Radius
                : actual.Radius + actual.Atmosphere.Height;

            Assert.True(
                actual.SphereOfInfluence > atmosphereTop,
                $"{actual.CodeName}: la SOI ({actual.SphereOfInfluence:R}) no supera el borde de la atmosfera ({atmosphereTop:R}).");
        }
    }

    [Fact]
    public void DosPresetsDistintos_NoCompartenInstanciasDeCuerpo()
    {
        SolarSystem normal = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Normal));
        SolarSystem realistic = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Realistic));

        Assert.NotSame(normal, realistic);

        CelestialBody normalEarth = normal.Require("Earth");
        CelestialBody realisticEarth = realistic.Require("Earth");

        Assert.NotSame(normalEarth, realisticEarth);
        Assert.NotSame(normalEarth.Atmosphere, realisticEarth.Atmosphere);

        double radius = normalEarth.Radius;
        double atmosphereHeight = normalEarth.Atmosphere!.Height;
        double terrain = normalEarth.MaxTerrainHeight;
        double sphereOfInfluence = normalEarth.SphereOfInfluence;
        double timewarpHeight = normalEarth.TimewarpHeight;

        // Se muta el cuerpo de un preset; el otro no debe enterarse.
        realisticEarth.DisplayName = "mutado";
        realisticEarth.SphereOfInfluence = -1.0;
        realisticEarth.MaxTerrainHeight = -1.0;
        realisticEarth.TimewarpHeight = -1.0;
        realisticEarth.Atmosphere = null;

        Assert.Equal(radius, normalEarth.Radius);
        Assert.Equal(atmosphereHeight, normalEarth.Atmosphere!.Height);
        Assert.Equal(terrain, normalEarth.MaxTerrainHeight);
        Assert.Equal(sphereOfInfluence, normalEarth.SphereOfInfluence);
        Assert.Equal(timewarpHeight, normalEarth.TimewarpHeight);
        Assert.Equal("Tierra", normalEarth.DisplayName);
    }

    /// <summary>
    /// Indica si el cuerpo declara su propia escala de radio o de gravedad
    /// .
    /// </summary>
    private static bool HasOwnScale(DifficultyPreset preset, string codeName)
        => preset.BodyOverrides.TryGetRadiusScale(codeName, out _)
           || preset.BodyOverrides.TryGetGravityScale(codeName, out _);

    /// <summary>
    /// Factor con el que el cuerpo escala su parametro gravitacional
    /// mu = g * r^2: su gravedad y su radio efectivos, propios si los declara y
    /// globales si no. La relacion de dos de estos factores es lo que escala la
    /// esfera de influencia.
    /// </summary>
    private static double MassScale(DifficultyPreset preset, string codeName)
    {
        double radiusScale = preset.BodyOverrides.TryGetRadiusScale(codeName, out double ownRadius)
            ? ownRadius
            : preset.SystemScale;

        double gravityScale = preset.BodyOverrides.TryGetGravityScale(codeName, out double ownGravity)
            ? ownGravity
            : 1.0;

        return gravityScale * radiusScale * radiusScale;
    }

    /// <summary>
    /// Compara con tolerancia relativa explicita. El infinito (la SOI de la
    /// estrella) solo es igual a si mismo. La comparacion se separa en un
    /// metodo propio para que la tolerancia este declarada una sola vez.
    /// </summary>
    private static void AssertClose(double expected, double actual)
    {
        if (double.IsInfinity(expected) || double.IsInfinity(actual))
        {
            Assert.Equal(expected, actual);
            return;
        }

        double tolerance = Tolerance * System.Math.Max(1.0, System.Math.Abs(expected));

        Assert.True(
            System.Math.Abs(expected - actual) <= tolerance,
            $"Se esperaba {expected:R} y se obtuvo {actual:R} (tolerancia relativa {Tolerance:R}).");
    }
}
