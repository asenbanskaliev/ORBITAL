using Ors.Core.Numerics;

namespace Ors.Core.World;

/// <summary>
/// Generador de terreno determinista.
///
/// La obra de referencia usa mapas de altura guardados como cadenas de texto y
/// una formula de suma de ruido. Aca se usa ruido de valor con interpolacion
/// suave y semilla derivada del nombre del cuerpo, que produce el mismo tipo de
/// terreno (llanuras, crateres suaves, montanas) sin necesitar assets externos
/// y garantizando que el mismo angulo da siempre la misma altura.
///
/// La semilla del mundo se combina con el nombre del cuerpo: cada cuerpo tiene
/// su propio relieve dentro de una misma partida, y dos partidas con semillas
/// distintas generan relieves distintos en el mismo cuerpo. Con semilla 0 el
/// resultado es el de siempre, porque la combinacion es una xor y la xor con
/// cero no cambia nada.
/// </summary>
public sealed class TerrainGenerator
{
    private readonly int _seed;
    private readonly double[] _octaves;
    private readonly double[] _amplitudes;

    /// <param name="bodyCodeName">Nombre del cuerpo, que separa su relieve del de los demas.</param>
    /// <param name="maxHeight">Altura maxima del relieve sobre el radio, en metros.</param>
    /// <param name="roughness">Factor de las octavas finas.</param>
    /// <param name="seed">Semilla del mundo. 0 es el terreno de siempre.</param>
    public TerrainGenerator(string bodyCodeName, double maxHeight, double roughness = 1.0, int seed = 0)
    {
        _seed = StableHash(bodyCodeName) ^ seed;
        MaxHeight = maxHeight;
        Roughness = roughness;

        // Tres octavas: base ancha, detalle medio y rugosidad fina.
        _octaves = new[] { 3.0, 11.0, 47.0 };
        _amplitudes = new[] { 1.0, 0.28 * roughness, 0.09 * roughness };
    }

    /// <summary>Altura maxima del relieve sobre el radio del cuerpo.</summary>
    public double MaxHeight { get; }

    /// <summary>Factor de rugosidad aplicado a las octavas finas.</summary>
    public double Roughness { get; }

    /// <summary>Altura del terreno en un angulo dado, en metros sobre el radio.</summary>
    public double HeightAtAngle(double angleRadians)
    {
        double total = 0;
        double amplitudeSum = 0;

        for (int i = 0; i < _octaves.Length; i++)
        {
            total += ValueNoise(angleRadians * _octaves[i] + _seed * 0.001) * _amplitudes[i];
            amplitudeSum += _amplitudes[i];
        }

        // Normalizado a [0, 1] y escalado a la altura maxima.
        double normalized = (total / amplitudeSum + 1.0) * 0.5;
        return MathUtil.Clamp01(normalized) * MaxHeight;
    }

    /// <summary>
    /// Pendiente del terreno (derivada numerica). Se usa para saber si una nave
    /// puede apoyarse o si va a volcar.
    /// </summary>
    public double SlopeAtAngle(double angleRadians, double radius)
    {
        const double epsilon = 1e-4;
        double h1 = HeightAtAngle(angleRadians - epsilon);
        double h2 = HeightAtAngle(angleRadians + epsilon);
        double arc = 2.0 * epsilon * radius;
        return arc > 0 ? (h2 - h1) / arc : 0.0;
    }

    /// <summary>
    /// Normal del terreno en coordenadas locales del cuerpo (apunta hacia
    /// afuera). Se calcula a partir de la pendiente local.
    /// </summary>
    /// <remarks>Se queda; el renderer de superficie debe usarla para iluminar con normales.</remarks>
    public Vec2d NormalAtAngle(double angleRadians, double radius)
    {
        double slope = SlopeAtAngle(angleRadians, radius);
        Vec2d radial = Vec2d.FromAngle(angleRadians);
        Vec2d tangent = radial.Perpendicular;
        return (radial - tangent * slope).Normalized;
    }

    /// <summary>
    /// Ruido de valor con interpolacion smoothstep. Determinista y barato.
    /// </summary>
    private double ValueNoise(double x)
    {
        double floor = System.Math.Floor(x);
        double frac = x - floor;
        int i0 = (int)floor;

        double a = HashToUnit(i0);
        double b = HashToUnit(i0 + 1);

        // Smoothstep para que la derivada sea continua y no haya esquinas.
        double t = frac * frac * (3.0 - 2.0 * frac);
        return (a + (b - a) * t) * 2.0 - 1.0;
    }

    private double HashToUnit(int value)
    {
        unchecked
        {
            uint h = (uint)(value * 374761393 + _seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (double)0xFFFFFF;
        }
    }

    private static int StableHash(string text)
    {
        unchecked
        {
            int hash = 17;
            foreach (char c in text)
            {
                hash = hash * 31 + c;
            }

            return hash & 0x7FFFFFFF;
        }
    }
}
