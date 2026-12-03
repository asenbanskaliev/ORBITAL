using System;
using System.Collections.Generic;
using System.Globalization;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>Lectura de la misma trayectoria que ya dibuja el mapa; no calcula ni ejecuta maniobras.</summary>
internal static class LunarPracticeMapCue
{
    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    // Main publica al abrir mapa o sistema y renueva a los dos segundos de
    // simulación. Nunca usar un tramo anterior al cuerpo que controla el HUD.
    internal static string TextFor(FlightSimulator flight, IReadOnlyList<PredictedSegment>? shown)
    {
        if (flight.Mode is not (FlightMode.Physics or FlightMode.OnRails))
            return string.Empty;
        var body = flight.CurrentBody;
        if (body.CodeName == "Moon")
        {
            if (shown is not { Count: > 0 } || !ReferenceEquals(shown[0].Body, body)
                || Math.Abs(shown[0].StartTime - flight.Time) > 2.5)
            {
                return "\n" + Text("Mapa lunar: esperando la trayectoria actual.", "Lunar map: waiting for the current path.");
            }

            var here = shown[0];
            if (here.NextBody?.CodeName != "Earth" || shown.Count < 2 || !ReferenceEquals(here.NextBody, shown[1].Body))
                return "\n" + Text("Mapa lunar: esta trayectoria no prevé Tierra.", "Lunar map: this path does not predict Earth.");

            var earth = shown[1];
            double time = here.EndTime - flight.Time;
            if (!(time > 0) || !double.IsFinite(time) || time > 1e7
                || Math.Abs(earth.StartTime - here.EndTime) > 0.1)
                return "\n" + Text("Mapa lunar: esperando la trayectoria actual.", "Lunar map: waiting for the current path.");

            int minutes = (int)Math.Ceiling(time / 60);
            string eta = minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60:00} min";
            string lead = "\n" + Text($"Tierra prevista en {eta} (reloj de vuelo).", $"Earth predicted in {eta} (flight time).");
            if (Vec2d.Dot(earth.Orbit.Origin.Position, earth.Orbit.Origin.Velocity) >= 0)
                return lead + "\n" + Text("Tramo de salida: no es una aproximación.", "Outbound path: not an approach.");
            return lead + PeriapsisLine(earth.Orbit.Periapsis - earth.Body.Radius, earth.Body.AtmosphereHeight);
        }

        if (EarthApproachFor(flight) is { } approach && !approach.InAtmosphere
            && flight.AltitudeAboveSeaLevel > approach.Atmosphere && approach.Periapsis is double periapsis)
            return "\n" + Text("Tierra: aproximación actual.", "Earth: current approach.")
                + PeriapsisLine(periapsis, approach.Atmosphere);
        return string.Empty;
    }

    internal readonly record struct EarthApproach(double Atmosphere, double? Periapsis, bool InAtmosphere);

    internal static EarthApproach? EarthApproachFor(FlightSimulator flight)
    {
        if (flight.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || flight.CurrentBody.CodeName != "Earth" || !(flight.VerticalSpeed < 0))
            return null;
        var body = flight.CurrentBody;
        if (!double.IsFinite(body.AtmosphereHeight) || body.AtmosphereHeight <= 0)
            return null;
        double? periapsis = flight.CurrentOrbit?.Periapsis - body.Radius;
        return new EarthApproach(body.AtmosphereHeight,
            periapsis is double value && double.IsFinite(value) ? value : null,
            body.IsInsideAtmosphere(flight.RigidBody.Position));
    }

    internal static string PeriapsisNumbers(double altitude, double atmosphere)
    {
        var culture = Localization.Current == Language.English ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo("es-ES");
        string peri = (altitude / 1_000.0).ToString("F1", culture);
        string air = (atmosphere / 1_000.0).ToString("F1", culture);
        return $"Periapsis {peri} km / atm. {air} km";
    }

    private static string PeriapsisLine(double altitude, double atmosphere)
    {
        if (!double.IsFinite(altitude) || !double.IsFinite(atmosphere) || atmosphere <= 0)
            return "\n" + Text("Sin periapsis terrestre válido.", "No valid Earth periapsis.");
        string action = altitude <= 0
            ? Text("bajo suelo: eleva", "below ground: raise")
            : altitude >= atmosphere
                ? Text("fuera: baja", "outside: lower")
                : Text("entra: R, tiempo real", "entry: R, real time");
        return "\n" + PeriapsisNumbers(altitude, atmosphere) + $" · {action}.";
    }
}
