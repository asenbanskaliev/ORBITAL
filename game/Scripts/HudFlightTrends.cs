using System;
using Godot;
using Ors.Core.Telemetry;
using Ors.Core.Text;

namespace Ors.Game;

// An F1-only rendering of existing game samples. Never samples or controls a simulator.
internal sealed partial class HudFlightTrends : Control
{
    internal const int SampleLimit = 60;
    internal const float BoxHeight = 112;
    private static readonly Color FuelColor = new(0.25f, 0.90f, 0.83f);
    private static readonly Color TemperatureColor = new(1f, 0.69f, 0.35f);
    private TelemetryRecorder? _source;
    private TelemetrySample? _last;
    private int _count;
    private Language _language;
    private Vector2 _box;

    private bool Es => Localization.Current == Language.Spanish;
    internal string EmptyText => Es ? "Historial insuficiente" : "Not enough history";
    internal string FuelText => Es ? "Combustible (t)" : "Fuel (t)";
    internal string TemperatureText => Es ? "Temp. maxima de pieza (°)" : "Highest part temperature (°)";

    internal (int Fuel, int Temperature) PointCounts
        => (Points(false, 29).Length, Points(true, 72).Length);

    internal void Present(TelemetryRecorder? source, Rect2 box)
    {
        Position = box.Position;
        Size = box.Size;
        TelemetrySample? last = source?.Latest;
        int count = source?.Samples.Count ?? 0;
        if (ReferenceEquals(source, _source) && Nullable.Equals(last, _last) && count == _count
            && Localization.Current == _language && _box == box.Size)
            return;
        _source = source;
        _last = last;
        _count = count;
        _language = Localization.Current;
        _box = box.Size;
        QueueRedraw();
    }

    private Vector2[] Points(bool temperature, float top)
    {
        var samples = _source?.Samples;
        if (samples is null || samples.Count < 2)
            return Array.Empty<Vector2>();

        int first = Math.Max(0, samples.Count - SampleLimit);
        double start = samples[first].Time, end = samples[^1].Time;
        if (!double.IsFinite(start) || !double.IsFinite(end) || !double.IsFinite(end - start) || end <= start)
            return Array.Empty<Vector2>();

        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        for (int i = first; i < samples.Count; i++)
        {
            double value = Read(samples[i], temperature);
            if (!double.IsFinite(value) || !double.IsFinite(samples[i].Time)
                || samples[i].Time < start || samples[i].Time > end)
                return Array.Empty<Vector2>();
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }
        double span = max - min;
        if (!double.IsFinite(span))
            return Array.Empty<Vector2>();
        Vector2[] points = new Vector2[samples.Count - first];
        for (int i = first; i < samples.Count; i++)
        {
            var sample = samples[i];
            float x = 8 + (Size.X - 16) * (float)((sample.Time - start) / (end - start));
            double relative = span == 0 ? 0.5 : (Read(sample, temperature) - min) / span;
            points[i - first] = new Vector2(x, top + 15 * (float)(1 - relative));
        }
        return points;
    }

    private static double Read(TelemetrySample sample, bool temperature)
        => temperature ? sample.PeakTemperature : sample.Fuel;

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.09f, 0.11f, 0.16f, 0.88f));
        Font font = GetThemeDefaultFont();
        Plot(font, FuelText, Points(false, 29), FuelColor, 17, 44);
        Plot(font, TemperatureText, Points(true, 72), TemperatureColor, 60, 87);
        DrawString(font, new Vector2(8, 106), Es ? "Ultimas muestras · cada curva con su escala" : "Recent samples · scales differ",
            HorizontalAlignment.Left, -1, 11, new Color(0.78f, 0.84f, 0.91f));
    }

    private void Plot(Font font, string title, Vector2[] points, Color color, float titleY, float plotY)
    {
        DrawString(font, new Vector2(8, titleY), title, HorizontalAlignment.Left, -1, 12, color);
        if (points.Length >= 2)
        {
            DrawPolyline(points, color, 2, true);
            return;
        }
        DrawString(font, new Vector2(8, plotY), EmptyText, HorizontalAlignment.Left, -1, 12,
            new Color(0.78f, 0.84f, 0.91f));
    }
}
