using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Telemetry;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el historial de telemetria: que muestree por intervalo, que el buffer
/// circular no crezca sin limite y que las estadisticas salgan de las muestras.
/// </summary>
public class TelemetryTests
{
    private static FlightSimulator InOrbit(out SolarSystem system)
    {
        system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1500)));

        sim.SetOrbit(100_000);
        return sim;
    }

    [Fact]
    public void SinMuestras_LasEstadisticasSonCero()
    {
        var recorder = new TelemetryRecorder();

        Assert.Null(recorder.Latest);
        Assert.Empty(recorder.Samples);
        Assert.Equal(0.0, recorder.PeakAltitude, 9);
        Assert.Equal(0.0, recorder.PeakSpeed, 9);
    }

    [Fact]
    public void RegistraUnaMuestraPorIntervalo()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder(capacity: 100, intervalSeconds: 1.0);

        Assert.True(recorder.TryRecord(sim));
        sim.AdvancePhysics(0.2);
        Assert.False(recorder.TryRecord(sim));
        sim.AdvancePhysics(1.0);
        Assert.True(recorder.TryRecord(sim));

        Assert.Equal(2, recorder.Samples.Count);
    }

    [Fact]
    public void ElBufferCircular_DescartaLoViejo()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder(capacity: 3, intervalSeconds: 0.5);

        for (int i = 0; i < 10; i++)
        {
            recorder.TryRecord(sim);
            sim.AdvancePhysics(0.6);
        }

        Assert.Equal(3, recorder.Samples.Count);
        Assert.True(recorder.IsFull);

        // Las muestras guardadas son las ultimas, no las primeras.
        Assert.True(recorder.Samples[^1].Time > recorder.Samples[0].Time);
        Assert.True(recorder.Latest!.Value.Time > sim.Time - 2.0);
    }

    [Fact]
    public void LasMuestras_GuardanAltitudVelocidadYCombustible()
    {
        var sim = InOrbit(out var system);
        var recorder = new TelemetryRecorder();

        recorder.TryRecord(sim);

        TelemetrySample sample = recorder.Latest!.Value;

        // La muestra guarda altura sobre el nivel del mar, no distancia al centro.
        Assert.Equal(100_000.0, sample.Altitude, 0);
        Assert.Equal(sim.Speed, sample.Speed, 6);
        Assert.Equal(sim.Vessel.FuelMass, sample.Fuel, 6);
    }

    [Fact]
    public void LasEstadisticas_SalenDeLasMuestras()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder(intervalSeconds: 0.5);

        // Tres alturas distintas sobre el nivel del mar: 100 km, 250 km y 50 km.
        // La primera muestra no es la mas alta ni la ultima la mas baja, asi que
        // una estadistica atada a Samples[0] o a Samples[^1] queda al descubierto.
        recorder.TryRecord(sim);
        sim.AdvancePhysics(1.0);

        sim.SetOrbit(250_000);
        recorder.TryRecord(sim);
        sim.AdvancePhysics(1.0);

        sim.SetOrbit(50_000);
        recorder.TryRecord(sim);

        Assert.Equal(3, recorder.Samples.Count);
        Assert.Equal(100_000.0, recorder.Samples[0].Altitude, 6);
        Assert.Equal(250_000.0, recorder.Samples[1].Altitude, 6);
        Assert.Equal(50_000.0, recorder.Samples[2].Altitude, 6);

        // El pico es la mayor de las muestras, no la primera: vale 250 km.
        Assert.Equal(250_000.0, recorder.PeakAltitude, 6);
        // El valle es la menor de las muestras, no la ultima por casualidad.
        Assert.Equal(50_000.0, recorder.Samples.Min(s => s.Altitude), 6);

        Assert.True(recorder.PeakSpeed >= recorder.Samples[0].Speed);
        Assert.Equal(recorder.Samples[0].Fuel, recorder.InitialFuel, 9);
        Assert.Equal(recorder.Samples[^1].Fuel, recorder.FinalFuel, 9);
    }

    [Fact]
    public void Limpiar_BorraElHistorial()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder();

        recorder.TryRecord(sim);
        recorder.Clear();

        Assert.Empty(recorder.Samples);
        Assert.Null(recorder.Latest);

        // Despues de limpiar vuelve a registrar en el acto.
        Assert.True(recorder.TryRecord(sim));
    }

    [Fact]
    public void ParametrosInvalidos_SeRechazan()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TelemetryRecorder(capacity: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TelemetryRecorder(intervalSeconds: 0));
    }

    /// <summary>
    /// La bitacora entrega los ultimos renglones del historial, del mas viejo al
    /// mas nuevo, y no el historial entero: el panel tiene un tope dela
    /// consulta es la que lo aplica.
    /// </summary>
    [Fact]
    public void Bitacora_DevuelveLasUltimasMuestras_DeViejaANueva()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder(intervalSeconds: 0.5);

        for (int i = 0; i < 4; i++)
        {
            recorder.TryRecord(sim);
            sim.AdvancePhysics(1.0);
        }

        Assert.Equal(4, recorder.Samples.Count);

        IReadOnlyList<TelemetryLogRow> rows = recorder.Log(2);

        Assert.Equal(2, rows.Count);

        // Son las dos ultimas muestras, no las dos primeras.
        Assert.Equal((int)System.Math.Round(recorder.Samples[^2].Time), rows[0].TimeSeconds);
        Assert.Equal((int)System.Math.Round(recorder.Samples[^1].Time), rows[1].TimeSeconds);
        Assert.True(rows[1].TimeSeconds > rows[0].TimeSeconds);
    }

    /// <summary>
    /// Cada renglon lleva las cuatro cifras que muestra la bitacora con la
    /// precision de pantalla: tiempo en segundos enteros, altura en metros,
    /// velocidad en m/s enteros y combustible en toneladas con dos decimales.
    /// Las tres primeras cifras salen de la muestra; la consulta no las
    /// recalcula.
    /// </summary>
    [Fact]
    public void Bitacora_FormateaLasCifrasDeLaMuestra()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder();

        recorder.TryRecord(sim);
        TelemetrySample sample = recorder.Latest!.Value;

        TelemetryLogRow row = Assert.Single(recorder.Log(10));

        Assert.Equal((int)System.Math.Round(sample.Time), row.TimeSeconds);
        Assert.Equal(sample.Altitude, row.AltitudeMeters, 6);
        Assert.Equal((int)System.Math.Round(sample.Speed), row.SpeedMetersPerSecond);
        Assert.Equal(sample.Fuel, row.FuelTonnes, 2);

        // La velocidad de la orbita no es un entero: el renglon la redondea en
        // vez de arrastrar la precision del vuelo.
        Assert.NotEqual(sample.Speed, row.SpeedMetersPerSecond);
    }

    [Fact]
    public void Bitacora_SinMuestras_EstaVacia()
    {
        var recorder = new TelemetryRecorder();

        Assert.Empty(recorder.Log(5));
    }

    /// <summary>
    /// El tope nunca devuelve mas renglones que muestras, y el tope invalido se
    /// rechaza como los demas parametros del recorder.
    /// </summary>
    [Fact]
    public void Bitacora_RespetaElTopeYRechazaTopeInvalido()
    {
        var sim = InOrbit(out _);
        var recorder = new TelemetryRecorder(intervalSeconds: 0.5);

        for (int i = 0; i < 3; i++)
        {
            recorder.TryRecord(sim);
            sim.AdvancePhysics(1.0);
        }

        Assert.Equal(3, recorder.Log(10).Count);
        Assert.Equal(1, recorder.Log(1).Count);

        Assert.Throws<ArgumentOutOfRangeException>(() => recorder.Log(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => recorder.Log(-1));
    }
}
