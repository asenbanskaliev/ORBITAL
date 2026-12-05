using Ors.Core.Numerics;

namespace Ors.Core.World;

/// <summary>
/// Posiciones aproximadas para la carta didáctica, no para el modelo de vuelo.
/// NASA/JPL SSD, «Approximate Positions of the Planets», tabla 1:
/// https://ssd.jpl.nasa.gov/planets/approx_pos.html
/// Plano de la eclíptica media J2000, origen en el Sol y coordenadas en UA.
/// «Earth» representa el baricentro Tierra-Luna, no el centro de la Tierra.
/// Los segundos se cuentan desde el 1 de enero de 2026, 00:00 TDB.
/// Se rechazan fechas antes de 1800 o a partir de 2050; no son efemérides en vivo.
/// </summary>
public static class SolarChartEphemeris
{
    public const double EpochJulianDayTdb = 2_461_041.5;
    public const double SecondsPerDay = 86_400;
    public const double MinimumElapsedSeconds = (2_378_496.5 - EpochJulianDayTdb) * SecondsPerDay;
    public const double EndElapsedSeconds = (2_469_807.5 - EpochJulianDayTdb) * SecondsPerDay;
    private const double RadiansPerDegree = Math.PI / 180;

    // Valores e incrementos por siglo: a, e, inclinación, longitud media,
    // longitud del perihelio y longitud del nodo ascendente, en ese orden.
    private readonly record struct Elements(double A, double E, double I, double L, double P, double N);
    private readonly record struct Fit(Elements Base, Elements Rate);
    private static readonly Dictionary<string, Fit> Fits = new(StringComparer.Ordinal)
    {
        ["Mercury"] = new(new(0.38709927, 0.20563593, 7.00497902, 252.25032350, 77.45779628, 48.33076593),
            new(0.00000037, 0.00001906, -0.00594749, 149472.67411175, 0.16047689, -0.12534081)),
        ["Venus"] = new(new(0.72333566, 0.00677672, 3.39467605, 181.97909950, 131.60246718, 76.67984255),
            new(0.00000390, -0.00004107, -0.00078890, 58517.81538729, 0.00268329, -0.27769418)),
        ["Earth"] = new(new(1.00000261, 0.01671123, -0.00001531, 100.46457166, 102.93768193, 0),
            new(0.00000562, -0.00004392, -0.01294668, 35999.37244981, 0.32327364, 0)),
        ["Mars"] = new(new(1.52371034, 0.09339410, 1.84969142, -4.55343205, -23.94362959, 49.55953891),
            new(0.00001847, 0.00007882, -0.00813131, 19140.30268499, 0.44441088, -0.29257343)),
        ["Jupiter"] = new(new(5.20288700, 0.04838624, 1.30439695, 34.39644051, 14.72847983, 100.47390909),
            new(-0.00011607, -0.00013253, -0.00183714, 3034.74612775, 0.21252668, 0.20469106)),
        ["Saturn"] = new(new(9.53667594, 0.05386179, 2.48599187, 49.95424423, 92.59887831, 113.66242448),
            new(-0.00125060, -0.00050991, 0.00193609, 1222.49362201, -0.41897216, -0.28867794)),
        ["Uranus"] = new(new(19.18916464, 0.04725744, 0.77263783, 313.23810451, 170.95427630, 74.01692503),
            new(-0.00196176, -0.00004397, -0.00242939, 428.48202785, 0.40805281, 0.04240589)),
        ["Neptune"] = new(new(30.06992276, 0.00859048, 1.77004347, -55.12002969, 44.96476227, 131.78422574),
            new(0.00026291, 0.00005105, 0.00035372, 218.45945325, -0.32241464, -0.00508664))
    };

    private static bool IsSupportedTime(double elapsedSeconds) =>
        elapsedSeconds >= MinimumElapsedSeconds && elapsedSeconds < EndElapsedSeconds;

    public static bool TryPosition(string bodyCode, double elapsedSeconds, out Vec2d au)
    {
        au = Vec2d.Zero;
        if (!IsSupportedTime(elapsedSeconds))
            return false;
        if (bodyCode == "Sun")
            return true;
        if (!TryElements(bodyCode, elapsedSeconds, out var elements))
            return false;

        double mean = Math.IEEERemainder(elements.L - elements.P, 360) * RadiansPerDegree;
        double eccentric = mean + elements.E * Math.Sin(mean);
        for (int i = 0; i < 10; i++)
        {
            double step = (eccentric - elements.E * Math.Sin(eccentric) - mean)
                / (1 - elements.E * Math.Cos(eccentric));
            eccentric -= step;
            if (Math.Abs(step) < 1e-13)
                break;
        }
        au = Project(elements, eccentric);
        return true;
    }

    /// <summary>Proyecta un punto de la misma elipse instantánea que usa la posición.</summary>
    public static bool TryOrbitPoint(string bodyCode, double elapsedSeconds, double eccentricAnomalyRadians, out Vec2d au)
    {
        au = Vec2d.Zero;
        if (!double.IsFinite(eccentricAnomalyRadians) || !TryElements(bodyCode, elapsedSeconds, out var elements))
            return false;
        au = Project(elements, eccentricAnomalyRadians);
        return true;
    }

    private static bool TryElements(string bodyCode, double elapsedSeconds, out Elements elements)
    {
        elements = default;
        if (!IsSupportedTime(elapsedSeconds) || bodyCode is null || !Fits.TryGetValue(bodyCode, out var fit))
            return false;
        double centuries = (EpochJulianDayTdb - 2_451_545 + elapsedSeconds / SecondsPerDay) / 36_525;
        var b = fit.Base;
        var r = fit.Rate;
        elements = new(b.A + centuries * r.A, b.E + centuries * r.E, b.I + centuries * r.I,
            b.L + centuries * r.L, b.P + centuries * r.P, b.N + centuries * r.N);
        return true;
    }

    private static Vec2d Project(Elements elements, double eccentricAnomaly)
    {
        double x = elements.A * (Math.Cos(eccentricAnomaly) - elements.E);
        double y = elements.A * Math.Sqrt(1 - elements.E * elements.E) * Math.Sin(eccentricAnomaly);
        double argument = (elements.P - elements.N) * RadiansPerDegree;
        double inclination = elements.I * RadiansPerDegree;
        double node = elements.N * RadiansPerDegree;
        double alongNode = Math.Cos(argument) * x - Math.Sin(argument) * y;
        double acrossNode = (Math.Sin(argument) * x + Math.Cos(argument) * y) * Math.Cos(inclination);
        return new(Math.Cos(node) * alongNode - Math.Sin(node) * acrossNode,
            Math.Sin(node) * alongNode + Math.Cos(node) * acrossNode);
    }
}
