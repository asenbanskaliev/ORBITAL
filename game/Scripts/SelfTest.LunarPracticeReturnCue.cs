using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private static bool C22ReturnCueProbeEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_LUNAR_RETURN_CUE") == "1";

    private string C22ReadVisibleReturnCue()
    {
        var label = _hud.MeasureTelemetry();
        bool visible = _hud.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(item => item.IsVisibleInTree() && item.Text == label.Text);
        C22RequireFlight(visible && LunarPracticeGuide.Enabled, "No se pudo leer la etiqueta real de práctica");
        return label.Text;
    }

    private void C22CheckLunarMapWithoutEncounter(FlightSimulator flight)
    {
        if (!C22ReturnCueProbeEnabled)
            return;
        string mapCue = LunarPracticeGuide.Text("Mapa lunar: esta trayectoria no prevé Tierra.",
            "Lunar map: this path does not predict Earth.");
        // G abre el mapa al transferir. Medimos ambos estados por la tecla
        // real y restituimos el que había, no suponemos que quedó cerrado.
        bool startedOpen = _renderer.MapMode;
        C22RequireFlight(!_renderer.SystemView, "La ruta usa mapa orbital, no la vista de sistema");
        if (startedOpen)
            C22TapFlightKey(Key.M);
        C22RequireFlight(!_renderer.MapMode && !_renderer.SystemView
            && !C22ReadVisibleReturnCue().Contains(mapCue, StringComparison.Ordinal),
            "El pronóstico del mapa aparece cuando está cerrado");
        C22TapFlightKey(Key.M);
        // Actualiza lo que publica Main, no prepara órbitas ni punteros de prueba.
        UpdatePrediction();
        C22RequireFlight(_renderer.MapMode && flight.CurrentBody.CodeName == "Moon"
            && flight.CurrentOrbit is { IsClosed: true } && C22ReadVisibleReturnCue().Contains(mapCue, StringComparison.Ordinal),
            "El mapa no distingue órbita lunar cerrada sin encuentro previsto");
        C22TapFlightKey(Key.M);
        C22RequireFlight(!_renderer.MapMode && !C22ReadVisibleReturnCue().Contains(mapCue, StringComparison.Ordinal),
            "El mapa cerrado retuvo una predicción visible");
        if (startedOpen)
            C22TapFlightKey(Key.M);
        C22RequireFlight(_renderer.MapMode == startedOpen, "No se conservó el mapa original de G");
        GD.Print($"LUNARRETURNCUETST NO ENCOUNTER OK moon=True mapOnly=True restoredMapOpen={startedOpen}");
    }

    private void C22CheckLunarMapEarthForecast(FlightSimulator flight, CelestialBody earth)
    {
        if (!C22ReturnCueProbeEnabled)
            return;
        var segments = _renderer.Prediction;
        C22RequireFlight(_renderer.MapMode && segments is { Count: >= 2 } && segments[0].Body == flight.CurrentBody
            && segments[0].NextBody == earth && segments[1].Body == earth,
            "No se publicó el tramo real que usa el mapa");
        var first = segments![0];
        var next = segments[1];
        double remain = first.EndTime - flight.Time;
        int mins = (int)Math.Ceiling(remain / 60);
        string eta = mins < 60 ? $"{mins} min" : $"{mins / 60} h {mins % 60:00} min";
        double peri = next.Orbit.Periapsis - earth.Radius;
        string line = C22ReadVisibleReturnCue();
        C22RequireFlight(remain > 0 && peri >= earth.AtmosphereHeight
            && line.Contains(LunarPracticeGuide.Text($"Tierra prevista en {eta}", $"Earth predicted in {eta}"), StringComparison.Ordinal)
            && line.Contains(C22PeriapsisExpectation(peri, earth.AtmosphereHeight), StringComparison.Ordinal)
            && line.Contains(LunarPracticeGuide.Text("fuera: baja", "outside: lower"), StringComparison.Ordinal)
            && !line.Contains(LunarPracticeGuide.Text("aproximación actual", "current approach"), StringComparison.Ordinal),
            "La etiqueta no coincide con ETA y periapsis publicados, o confunde pronóstico con llegada");
        GD.Print(FormattableString.Invariant(
            $"LUNARRETURNCUETST FORECAST OK destination=Earth etaSeconds={remain:F3} periapsis={peri:F3} atmosphere={earth.AtmosphereHeight:F3} action=lower"));
    }

    private void C22CheckEarthMapActualApproach(FlightSimulator flight, CelestialBody earth)
    {
        if (!C22ReturnCueProbeEnabled)
            return;
        C22RequireFlight(!_renderer.MapMode && !_renderer.SystemView
            && flight.CurrentBody == earth && flight.CurrentOrbit is { IsClosed: true },
            "No se parte de la transición y quema reales hacia Tierra");
        C22TapFlightKey(Key.M);
        double peri = flight.CurrentOrbit!.Periapsis - earth.Radius;
        string line = C22ReadVisibleReturnCue();
        C22RequireFlight(_renderer.MapMode && flight.AltitudeAboveSeaLevel > earth.AtmosphereHeight
            && peri > 0 && peri < earth.AtmosphereHeight
            && line.Contains(LunarPracticeGuide.Text("Tierra: aproximación actual.", "Earth: current approach."), StringComparison.Ordinal)
            && line.Contains(C22PeriapsisExpectation(peri, earth.AtmosphereHeight), StringComparison.Ordinal)
            && line.Contains(LunarPracticeGuide.Text("entra: R, tiempo real", "entry: R, real time"), StringComparison.Ordinal)
            && !line.Contains(LunarPracticeGuide.Text("Tierra prevista", "Earth predicted"), StringComparison.Ordinal),
            "La pista no cambió de predicción lunar a aproximación terrestre medida");
        C22TapFlightKey(Key.M);
        GD.Print(FormattableString.Invariant(
            $"LUNARRETURNCUETST ACTUAL OK body=Earth periapsis={peri:F3} atmosphere={earth.AtmosphereHeight:F3} action=realtime"));
    }

    private static string C22PeriapsisExpectation(double altitude, double atmosphere)
    {
        var culture = Localization.Current == Language.English ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo("es-ES");
        string periKm = (altitude / 1_000.0).ToString("F1", culture);
        string atmosphereKm = (atmosphere / 1_000.0).ToString("F1", culture);
        return $"Periapsis {periKm} km / atm. {atmosphereKm} km";
    }
}
