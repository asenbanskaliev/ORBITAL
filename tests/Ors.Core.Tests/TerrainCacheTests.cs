using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el techo de memoria de <see cref="TerrainChunkCache"/>: la cantidad
/// de tramos vivos nunca supera la capacidad declarada y, al desbordar, el
/// desalojo es por uso reciente (el menos usado se va).
///
/// Es la prueba que impide que el cache vuelva a crecer sin limite. Una fuga
/// de este tipo no se nota en una prueba de funcionalidad: se nota a la media
/// hora de jugar. Por eso se afirma directamente sobre <see cref="TerrainChunkCache.Count"/>.
///
/// Se usa una capacidad chica y explicita en lugar de la capacidad por defecto
/// para que desbordar cueste pocos tramos y el caso quede legible.
/// </summary>
public class TerrainCacheTests
{
    /// <summary>Paso angular de las claves de prueba, en radianes.</summary>
    private const double Step = 0.001;

    [Fact]
    public void ElCache_NoSuperaSuCapacidad()
    {
        const int capacidad = 8;
        var banco = new Banco(capacidad);

        Assert.Equal(capacidad, banco.Cache.Capacity);

        // Cientos de tramos distintos: un cuerpo entero recorrido de punta a
        // punta, que es justo el escenario que haria crecer un cache sin techo.
        for (long i = 0; i < 300; i++)
        {
            banco.Pedir(i);

            Assert.True(
                banco.Cache.Count <= banco.Cache.Capacity,
                $"el cache tiene {banco.Cache.Count} tramos y su capacidad es {banco.Cache.Capacity} " +
                $"despues de pedir el tramo {i}");
        }

        // Al final queda lleno, no vacio: se desaloja lo viejo, no se descarta todo.
        Assert.Equal(capacidad, banco.Cache.Count);
        // Cada pedido fue un tramo nuevo de verdad: 300 construcciones, no menos.
        Assert.Equal(300, banco.Construidos);
    }

    [Fact]
    public void AlDesbordar_SeDescartaElMenosUsado()
    {
        const int capacidad = 4;
        var banco = new Banco(capacidad);

        TerrainChunk primero = banco.Pedir(0);
        TerrainChunk segundo = banco.Pedir(1);
        banco.Pedir(2);
        banco.Pedir(3);
        Assert.Equal(capacidad, banco.Cache.Count);

        // Tocar el mas viejo lo vuelve el mas reciente: el menos usado pasa a ser
        // el segundo, que es el que no se volvio a pedir.
        Assert.Same(primero, banco.Pedir(0));

        // Un tramo nuevo desborda el cache y desaloja al menos usado.
        banco.Pedir(4);
        Assert.Equal(capacidad, banco.Cache.Count);

        // El tocado sobrevivio: mismo objeto, sin reconstruirlo.
        int construidosAntesDeTocarElDescartado = banco.Construidos;
        Assert.Same(primero, banco.Pedir(0));
        Assert.Equal(construidosAntesDeTocarElDescartado, banco.Construidos);

        // El que no se volvio a tocar se fue: pedirlo obliga a reconstruirlo.
        TerrainChunk segundoNuevo = banco.Pedir(1);
        Assert.NotSame(segundo, segundoNuevo);
        Assert.Equal(construidosAntesDeTocarElDescartado + 1, banco.Construidos);
    }

    [Fact]
    public void PedirElMismoTramoDosVeces_DevuelveElMismoObjeto()
    {
        var banco = new Banco(8);

        TerrainChunk primera = banco.Pedir(5);
        int vivosDespuesDeLaPrimera = banco.Cache.Count;

        TerrainChunk segunda = banco.Pedir(5);

        // Mismo objeto y ninguna entrada nueva: el cache no duplica tramos.
        Assert.Same(primera, segunda);
        Assert.Equal(vivosDespuesDeLaPrimera, banco.Cache.Count);
        Assert.Equal(1, banco.Construidos);
    }

    [Fact]
    public void ElTramoDescartado_SeRegeneraIdentico()
    {
        // Capacidad uno: cualquier tramo nuevo desaloja al unico vivo.
        var banco = new Banco(1);

        TerrainChunk original = banco.Pedir(3);
        double[] alturasOriginales = original.Heights.ToArray();

        banco.Pedir(9);
        Assert.Equal(1, banco.Cache.Count);
        int construidosConElOriginalYaDescartado = banco.Construidos;

        // El tramo descartado se vuelve a construir, no se recupera de un lado.
        TerrainChunk regenerado = banco.Pedir(3);
        Assert.NotSame(original, regenerado);
        Assert.Equal(construidosConElOriginalYaDescartado + 1, banco.Construidos);

        // El generador es determinista: mismas muestras, mismo arco, mismas alturas.
        Assert.Equal(original.StartAngle, regenerado.StartAngle);
        Assert.Equal(original.EndAngle, regenerado.EndAngle);
        Assert.Equal(original.SampleCount, regenerado.SampleCount);
        Assert.Equal(alturasOriginales, regenerado.Heights.ToArray());
        Assert.Equal(original.HeightAt(original.StartAngle), regenerado.HeightAt(regenerado.StartAngle));
    }

    /// <summary>
    /// Banco de prueba: un cuerpo, un generador y un cache, con claves derivadas
    /// del indice de muestra para no repetir la construccion en cada caso.
    /// Cuenta las construcciones para distinguir un acierto de una regeneracion.
    /// </summary>
    private sealed class Banco
    {
        private readonly TerrainGenerator _terrain = new("Tierra", 2000.0);
        private readonly CelestialBody _body = new("Tierra", 100_000.0, 9.8);

        public Banco(int capacity)
        {
            Cache = new TerrainChunkCache(capacity);
        }

        public TerrainChunkCache Cache { get; }

        /// <summary>Cantidad de tramos realmente construidos por la fabrica.</summary>
        public int Construidos { get; private set; }

        public TerrainChunk Pedir(long startSample)
            => Cache.GetOrAdd(Clave(startSample), () => Generar(startSample));

        /// <summary>Clave con dos pasos: cubre las muestras <c>[start, start + 2]</c>.</summary>
        private TerrainChunkKey Clave(long startSample)
            => new(_body, startSample, startSample + 2, Step);

        /// <summary>Tramo que cubre exactamente el arco de la clave.</summary>
        private TerrainChunk Generar(long startSample)
        {
            Construidos++;
            return TerrainChunks.For(_terrain, (startSample + 1) * Step, 2 * Step, Step);
        }
    }
}
