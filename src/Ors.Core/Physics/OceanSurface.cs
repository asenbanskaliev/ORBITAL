using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>Superficie radial de juego, común al agua visible y a la flotación terrestre.</summary>
public static class OceanSurface
{
    /// <summary>Límite absoluto del desplazamiento radial, en metros.</summary>
    public const double MaxHeight = .272;

    /// <summary>Primera entrega: sólo la Tierra con océano y atmósfera.</summary>
    public static bool HasWaves(CelestialBody body)
        => body.CodeName == "Earth" && body.HasAtmosphere && body.SeaLevel is not null;

    /// <summary>
    /// Altura sobre el nivel medio del mar, en metros. Se muestrea con ángulo de
    /// mundo y tiempo de simulación. El terreno de costa decide dónde hay agua.
    /// No hay ruido visual, estado persistido ni reloj de render en este campo.
    /// </summary>
    public static double HeightOffset(CelestialBody body, double seaRadius, double worldAngle, double simulationTime)
    {
        if (!HasWaves(body) || !double.IsFinite(seaRadius) || seaRadius <= 0 ||
            !double.IsFinite(worldAngle) || !double.IsFinite(simulationTime))
            return 0;
        double longitude = Math.IEEERemainder(worldAngle - body.RotationAt(simulationTime), Math.Tau);
        // Número entero de ondas alrededor del círculo: continuo en la costura.
        // Las frecuencias son parámetros de juego, no un pronóstico marítimo.
        double k = Math.Round(seaRadius * .235);
        double j = Math.Round(seaRadius * .391);
        double m = Math.Round(seaRadius * .108);
        return .160 * Math.Sin(longitude * k - simulationTime * 1.83)
            + .048 * Math.Sin(longitude * j + simulationTime * 2.67 + 1.7)
            + .064 * Math.Sin(longitude * m - simulationTime * 1.14 + 2.2);
    }
}
