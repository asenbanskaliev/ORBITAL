using Ors.Core.Telemetry;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Calculo del instrumento de FPS (item 728).
///
/// Lo que se fija aca es la cuenta, no el rendimiento del juego: dados unos
/// intervalos conocidos entre cuadros, el resumen tiene que dar los FPS medios,
/// el peor cuadro y el percentil pedido, descartar el calentamiento declarado y
/// negarse a publicar un numero cuando la ventana no es una medicion.
///
/// La linea de la escena imprime lo que devuelve este calculo, asi que un error
/// aca se ve como una cifra de rendimiento equivocada, que es la peor clase de
/// error de esta unidad: nadie la revisa contra nada.
/// </summary>
public class ContadorDeCuadrosTests
{
    /// <summary>
    /// Serie de 100 intervalos: 98 de 10 ms y 2 de 20 ms. La ventana da 1,02 s,
    /// la media 100/1,02 = 98,0392 FPS, el peor cuadro 20 ms = 50 FPS y el p99
    /// (rango 99 de 100) cae en el primer intervalo de 20 ms, tambien 50 FPS.
    /// Los dos lentos son los ultimos del arreglo ordenado: con 2 de 20 ms el
    /// p95 queda en 10 ms, y ahi el percentil pedido cambia el numero.
    /// </summary>
    private const int Fast = 98;

    private const double FastSeconds = 0.010;

    private const double SlowSeconds = 0.020;

    [Fact]
    public void CienCuadrosConocidos_DanLaMediaElPeorCuadroYElP99()
    {
        FrameTimeCounter counter = SerieConocida();

        FrameStats stats = counter.Report(percentile: 99.0, minimumWindowSeconds: 1.0);

        Assert.True(stats.Measured, stats.Why);
        Assert.Equal(100, stats.Frames);
        Assert.Equal(1.020, stats.WindowSeconds, 9);

        // La media es cuadros / ventana, no el promedio de los FPS de cada
        // cuadro: promediar 1/dt le da el mismo peso a un cuadro de 1 ms que a
        // uno de 20 ms y devuelve una tasa que la ventana no tuvo.
        Assert.Equal(100.0 / 1.020, stats.MeanFps, 6);
        Assert.Equal(50.0, stats.MinFps, 6);
        Assert.Equal(99.0, stats.Percentile, 9);
        Assert.Equal(50.0, stats.PercentileFps, 6);
    }

    [Fact]
    public void ElPercentilPedido_EsElQueSeInforma()
    {
        FrameTimeCounter counter = SerieConocida();

        FrameStats p99 = counter.Report(percentile: 99.0, minimumWindowSeconds: 1.0);
        FrameStats p95 = counter.Report(percentile: 95.0, minimumWindowSeconds: 1.0);

        // Mismo arreglo, dos percentiles: el p95 no ve los dos cuadros lentos y
        // el p99 si. Si el resumen ignorara el parametro, las dos lineas serian
        // iguales y el numero publicado no diria que cola describe.
        Assert.Equal(50.0, p99.PercentileFps, 6);
        Assert.Equal(100.0, p95.PercentileFps, 6);
    }

    [Fact]
    public void ElCalentamientoDeclarado_NoEntraEnLaCuenta()
    {
        var counter = new FrameTimeCounter(warmupSeconds: 1.0);

        // Dos cuadros de medio segundo antes de la ventana: si el calentamiento
        // no se descarta, el peor cuadro pasa a ser de 500 ms (2 FPS) y la
        // ventana crece a 2,02 s.
        counter.Add(0.5);
        counter.Add(0.5);

        for (int i = 0; i < Fast; i++)
        {
            counter.Add(FastSeconds);
        }

        counter.Add(SlowSeconds);
        counter.Add(SlowSeconds);

        FrameStats stats = counter.Report(percentile: 99.0, minimumWindowSeconds: 1.0);

        Assert.True(stats.Measured, stats.Why);
        Assert.Equal(100, stats.Frames);
        Assert.Equal(1.020, stats.WindowSeconds, 9);
        Assert.Equal(50.0, stats.MinFps, 6);
        Assert.Equal(100.0 / 1.020, stats.MeanFps, 6);
    }

    [Fact]
    public void SinCuadros_NoSeInventaNingunNumero()
    {
        var counter = new FrameTimeCounter(warmupSeconds: 0.0);

        FrameStats stats = counter.Report(percentile: 99.0, minimumWindowSeconds: 1.0);

        Assert.False(stats.Measured);
        Assert.Equal(0, stats.Frames);
        Assert.Equal(0.0, stats.MeanFps);
        Assert.Equal(0.0, stats.MinFps);
        Assert.Equal(0.0, stats.PercentileFps);
        Assert.Contains("sin cuadros", stats.Why);
    }

    [Fact]
    public void UnSoloCuadro_NoEsUnaDistribucion()
    {
        var counter = new FrameTimeCounter(warmupSeconds: 0.0);
        counter.Add(0.016);

        FrameStats stats = counter.Report(percentile: 99.0, minimumWindowSeconds: 0.001);

        // La ventana minima no es la que falla: con un solo intervalo, media,
        // peor cuadro y percentil son el mismo numero disfrazado de tres.
        Assert.False(stats.Measured);
        Assert.Equal(1, stats.Frames);
        Assert.Equal(0.0, stats.MeanFps);
        Assert.Contains("un solo cuadro", stats.Why);
    }

    [Fact]
    public void UnaVentanaDemasiadoCorta_NoEsUnaMedicion()
    {
        var counter = new FrameTimeCounter(warmupSeconds: 0.0);

        // 100 cuadros de 2 ms: hay distribucion y hay cuadros de sobra, pero la
        // ventana dura 0,2 s y el minimo declarado es 1 s.
        for (int i = 0; i < 100; i++)
        {
            counter.Add(0.002);
        }

        FrameStats stats = counter.Report(percentile: 99.0, minimumWindowSeconds: 1.0);

        Assert.False(stats.Measured);
        Assert.Equal(100, stats.Frames);
        Assert.Equal(0.200, stats.WindowSeconds, 9);
        Assert.Equal(0.0, stats.MeanFps);
        Assert.Contains("0.200", stats.Why);
        Assert.Contains("1.000", stats.Why);
    }

    /// <summary>Los 100 intervalos de la serie documentada, sin calentamiento.</summary>
    private static FrameTimeCounter SerieConocida()
    {
        var counter = new FrameTimeCounter(warmupSeconds: 0.0);

        for (int i = 0; i < Fast; i++)
        {
            counter.Add(FastSeconds);
        }

        counter.Add(SlowSeconds);
        counter.Add(SlowSeconds);

        return counter;
    }
}
