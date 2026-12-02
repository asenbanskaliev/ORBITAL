using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Ors.Core.Career;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los overrides por cuerpo del preset de dificultad: la referencia no
/// escala todos los cuerpos con el mismo factor, algunos planetas y lunas
/// declaran el suyo.
///
/// Los datos salen de
/// `` dla obra de referencia:
///
/// - `RadiusScale(planet)` devuelve la entrada del cuerpo para la dificultad si
///   existe y, si no, la escala global del preset. El override reemplaza a la
///   global, no se multiplica con ella.
/// - `GravityScale(planet)` devuelve la entrada del cuerpo o 1.0. Es decir, la
///   gravedad de superficie se conserva salvo que el cuerpo declare otra cosa.
///
/// El parametro gravitacional mu = g * r^2 se recalcula solo, porque el cuerpo
/// lo deriva de la gravedad y el radio efectivos.
/// </summary>
public class SystemOverrideTests
{
    /// <summary>Tolerancia relativa de las comparaciones de punto flotante.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>
    /// Huella del sistema sin escalar tal como lo producia el codigo antes de
    /// introducir los overrides. Es el referencia diferencial: si Normal dejara de
    /// ser identico al de hoy, la huella cambia. Se calcula sobre <see cref="Dump"/>
    /// con SHA-256 y no depende de objetos creados por el codigo nuevo, porque
    /// los valores se fijaron con el codigo previo.
    /// </summary>
    private const string NormalDigestBeforeOverrides =
        "A613F5B7173B8C6E136E85E2A3DA93211C0761D4037A16C37D91916EF7BD57EB";

    [Fact]
    public void ElPresetNormal_NoAplicaNingunOverride()
    {
        string plain = Dump(DefaultSolarSystem.Create());
        string normal = Dump(DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Normal)));

        // Un la referencia diferencial, no una comparacion de objetos: los dos textos
        // tienen que coincidir valor por valor y en el mismo orden.
        Assert.Equal(plain, normal);

        // Y el referencia tiene que ser el mismo que producia el codigo anterior.
        Assert.Equal(NormalDigestBeforeOverrides, Digest(normal));
    }

    [Fact]
    public void EnRealista_LaLunaEscalaSuGravedadPorElFactorPropio()
    {
        // Dato de la referencia: Luna 1.0/1.0/1.141.
        const double MoonGravityScale = 1.141;

        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem realistic = DefaultSolarSystem.Create(preset);

        CelestialBody reference = plain.Require("Moon");
        CelestialBody moon = realistic.Require("Moon");

        // La Luna no declara radio propio: su radio sigue la escala global.
        double expectedRadius = reference.Radius * preset.SystemScale;
        AssertClose(expectedRadius, moon.Radius);

        // La gravedad deja de conservarse: usa su propio factor.
        double expectedGravity = reference.SurfaceGravity * MoonGravityScale;
        AssertClose(expectedGravity, moon.SurfaceGravity);

        // mu = g * r^2 se recalcula con la gravedad y el radio efectivos.
        AssertClose(expectedGravity * expectedRadius * expectedRadius, moon.Mass);

        // El factor propio no es la escala global: la gravedad no queda igual
        // que en Normal.
        Assert.True(
            System.Math.Abs(moon.SurfaceGravity - reference.SurfaceGravity) > Tolerance * reference.SurfaceGravity,
            $"La Luna escalo su gravedad a {moon.SurfaceGravity:R}, igual que en Normal.");
    }

    [Fact]
    public void EnRealista_UnCuerpoChicoUsaSuPropioRadio()
    {
        // Dato de la referencia: Deimos, Mimas,
        // Miranda y Phobos declaran 1.0/2.0/11.0, asi que en Realista su radio
        // escala por 11 y no por la escala global 20.
        const double SmallBodyRadiusScale = 11.0;

        DifficultyPreset preset = DifficultyPresets.For(Difficulty.Realistic);
        Assert.Equal(20.0, preset.SystemScale, 9);

        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem realistic = DefaultSolarSystem.Create(preset);

        foreach (string codeName in new[] { "Phobos", "Mimas" })
        {
            CelestialBody reference = plain.Require(codeName);
            CelestialBody body = realistic.Require(codeName);

            // El override reemplaza a la escala global.
            double expectedRadius = reference.Radius * SmallBodyRadiusScale;
            AssertClose(expectedRadius, body.Radius);

            // No es la escala global aplicada de otra forma.
            Assert.True(
                System.Math.Abs(body.Radius - reference.Radius * preset.SystemScale) > 1.0,
                $"{codeName}: el radio quedo en la escala global ({body.Radius:R}).");

            // No declara gravedad propia: se conserva la de superficie.
            AssertClose(reference.SurfaceGravity, body.SurfaceGravity);

            // mu = g * r^2 se recalcula con el radio propio del cuerpo.
            AssertClose(reference.SurfaceGravity * expectedRadius * expectedRadius, body.Mass);
        }
    }

    [Fact]
    public void ElSistemaEscalado_SigueSiendoValido()
    {
        // Se revisan las dos dificultades que declaran overrides. En Normal no
        // hay ninguno y el sistema es el de siempre.
        foreach (Difficulty difficulty in new[] { Difficulty.Hard, Difficulty.Realistic })
        {
            SolarSystem system = DefaultSolarSystem.Create(DifficultyPresets.For(difficulty));

            foreach (CelestialBody body in system.Bodies)
            {
                if (body.Parent is null)
                {
                    continue;
                }

                Assert.NotNull(body.Orbit);

                // Ningun satelite queda dentro de su planeta: ni siquiera el
                // punto mas cercano de su orbita alcanza el radio del padre.
                Assert.True(
                    body.Orbit!.Periapsis > body.Parent.Radius,
                    $"{difficulty}: {body.CodeName} (periapsis {body.Orbit.Periapsis:R}) queda dentro de " +
                    $"{body.Parent.CodeName} (radio {body.Parent.Radius:R}).");

                // La esfera de influencia sigue rodeando al cuerpo y su borde
                // atmosferico.
                double border = body.Atmosphere is null
                    ? body.Radius
                    : body.Radius + body.Atmosphere.Height;

                Assert.True(
                    body.SphereOfInfluence > border,
                    $"{difficulty}: la SOI de {body.CodeName} ({body.SphereOfInfluence:R}) no supera su borde ({border:R}).");
            }
        }
    }

    /// <summary>
    /// Volcado canonico de los valores que el escalado puede tocar. Una linea
    /// por cuerpo, en el orden de construccion, con los numeros en formato de
    /// ida y vuelta e invariante de cultura.
    /// </summary>
    private static string Dump(SolarSystem system)
    {
        var lines = new List<string>(system.Bodies.Count);

        foreach (CelestialBody body in system.Bodies)
        {
            var orbit = body.Orbit;
            var atmosphere = body.Atmosphere;

            lines.Add(string.Join(
                "|",
                body.CodeName,
                body.Parent?.CodeName ?? "-",
                Number(body.Radius),
                Number(body.SurfaceGravity),
                Number(body.Mass),
                Number(body.SphereOfInfluence),
                Number(body.SphereOfInfluenceMultiplier),
                Number(body.TimewarpHeight),
                Number(body.MaxTerrainHeight),
                body.SeaLevel is double seaLevel ? Number(seaLevel) : "-",
                Number(body.RotationPeriod),
                orbit is null ? "-" : Number(orbit.SemiMajorAxis),
                orbit is null ? "-" : Number(orbit.Eccentricity),
                orbit is null ? "-" : Number(orbit.ArgumentOfPeriapsis),
                orbit is null ? "-" : Number(orbit.GravitationalParameter),
                atmosphere is null ? "-" : Number(atmosphere.Height),
                atmosphere is null ? "-" : Number(atmosphere.SurfaceDensity),
                atmosphere is null ? "-" : Number(atmosphere.Curve),
                atmosphere is null ? "-" : Number(atmosphere.UpperAtmosphere),
                atmosphere is null ? "-" : Number(atmosphere.ShockwaveIntensity),
                atmosphere is null ? "-" : Number(atmosphere.ParachuteMultiplier),
                atmosphere is null ? "-" : Number(atmosphere.MinHeatingVelocityMultiplier)));
        }

        return string.Join("\n", lines);
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static string Digest(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>
    /// Compara con tolerancia relativa explicita. El infinito (la SOI de la
    /// estrella) solo es igual a si mismo.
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
