using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el terreno por tramos: cobertura del arco, igualdad con el
/// generador en las muestras, generacion solo cerca de lo pedido y continuidad
/// en el borde compartido entre tramos contiguos.
/// </summary>
public class TerrainChunkTests
{
    /// <summary>Generador de prueba con el mismo relieve que usaria un cuerpo chico.</summary>
    private static TerrainGenerator EarthTerrain => new("Earth", 2000.0);

    [Fact]
    public void UnTramo_CubreSuArco()
    {
        const double center = 0.5;
        const double span = 0.04;
        const double step = 0.001;

        TerrainChunk chunk = TerrainChunks.For(EarthTerrain, center, span, step);

        // El arco pedido queda adentro: el tramo puede sobresalir a lo sumo un
        // paso por lado, nunca dejar un angulo sin cubrir.
        Assert.True(chunk.StartAngle <= center - span * 0.5 + 1e-12);
        Assert.True(chunk.EndAngle >= center + span * 0.5 - 1e-12);
        Assert.True(chunk.Width >= span - 1e-12);
        Assert.True(chunk.Contains(center));

        // Los extremos son muestras de una grilla de paso fijo.
        Assert.Equal(step, chunk.StepAngle, 1e-12);
        Assert.Equal(chunk.StartAngle + chunk.StepAngle * (chunk.SampleCount - 1), chunk.EndAngle, 1e-9);
        double steps = chunk.Width / chunk.StepAngle;
        Assert.Equal(0.0, steps - System.Math.Round(steps), 1e-9);
    }

    [Fact]
    public void LaAlturaDelTramo_CoincideConElGenerador()
    {
        TerrainGenerator terrain = EarthTerrain;
        TerrainChunk chunk = TerrainChunks.For(terrain, 0.3, 0.02, 0.0005);

        for (int i = 0; i < chunk.SampleCount; i++)
        {
            double angle = chunk.StartAngle + i * chunk.StepAngle;
            double expected = terrain.HeightAtAngle(angle);

            Assert.Equal(expected, chunk.Heights[i], 1e-6);
            Assert.Equal(expected, chunk.HeightAt(angle), 1e-6);
        }
    }

    /// <summary>
    /// Cubre lo que <see cref="LaAlturaDelTramo_CoincideConElGenerador"/> no
    /// puede ver: alli se evalua en los angulos muestreados, donde el error es
    /// cero por construccion. Aca se evalua entre muestras, con un angulo
    /// fraccionario, y se exige que el error de la interpolacion lineal quede
    /// bajo la cota que documenta <see cref="TerrainChunk"/>.
    /// </summary>
    [Fact]
    public void EntreMuestras_ElError_QuedaBajoLaCotaDocumentada()
    {
        TerrainGenerator terrain = EarthTerrain;

        // 1.2345 rad es fraccionario como numero, pero no cae entre muestras:
        // con el paso por defecto da 2469 muestras exactas y ahi HeightAt
        // devuelve el valor del generador. El angulo util es el de media
        // muestra, donde la interpolacion lineal tiene su error maximo.
        const double betweenSamples = 1.23475;
        TerrainChunk probe = TerrainChunks.For(terrain, betweenSamples, 0.02, 0.0005);
        double position = (betweenSamples - probe.StartAngle) / probe.StepAngle;
        Assert.Equal(0.5, position - System.Math.Floor(position), 1e-9);

        // Dos pasos: el de SolarSystem y uno cuatro veces mas grueso. La cota
        // es cuadratica en el paso; con el paso fijo solo no se verifica que la
        // formula se respete cuando el dibujo elige otro.
        foreach (double step in new[] { 0.0005, 0.002 })
        {
            TerrainChunk chunk = TerrainChunks.For(terrain, betweenSamples, 0.02, step);
            double bound = InterpolationBound(terrain, chunk.StepAngle);

            double worst = 0;
            double worstAngle = chunk.StartAngle;
            const int probes = 4000;
            for (int j = 0; j <= probes; j++)
            {
                double angle = chunk.StartAngle + chunk.Width * j / probes;
                double error = System.Math.Abs(chunk.HeightAt(angle) - terrain.HeightAtAngle(angle));
                if (error > worst)
                {
                    worst = error;
                    worstAngle = angle;
                }
            }

            // El error existe: hay un angulo entre muestras donde se nota.
            Assert.True(worst > 0, $"el tramo de paso {step} devolvio el generador en todo su arco");

            Assert.True(
                worst <= bound,
                $"paso {step}: el error interpolado {worst:0.#########} m en {worstAngle:0.######} rad " +
                $"supera la cota {bound:0.#########} m");
        }
    }

    [Fact]
    public void NoSeGeneranTramosLejanos()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Tierra", 100_000.0, 9.8);
        system.Seal();

        TerrainChunk near = system.GetTerrainChunk(body, 0.0);
        Assert.Equal(1, system.TerrainChunkCount);
        Assert.True(near.Contains(0.0));

        // Un angulo vecino cae en el mismo tramo: no se genera otro.
        TerrainChunk same = system.GetTerrainChunk(body, 0.001);
        Assert.Same(near, same);
        Assert.Equal(1, system.TerrainChunkCount);

        // El lado opuesto del cuerpo no se materializo.
        Assert.False(near.Contains(System.Math.PI));
        Assert.Equal(1, system.TerrainChunkCount);
    }

    [Fact]
    public void ElBordeDeDosTramosEsContinuo()
    {
        TerrainGenerator terrain = EarthTerrain;
        const double span = 0.05;

        // El mismo control con el paso por defecto y con un paso variable
        // (el que derivaria el dibujo): la grilla global ancla las muestras sin
        // importar el paso, asi que el borde se comparte igual.
        foreach (double step in new[] { 0.0005, 0.0001234 })
        {
            // Dos tramos contiguos de la misma grilla: el borde de uno es el
            // comienzo del siguiente.
            TerrainChunk left = TerrainChunks.ForTile(terrain, 7, span, step);
            TerrainChunk right = TerrainChunks.ForTile(terrain, 8, span, step);

            Assert.Equal(step, left.StepAngle, 1e-12);
            Assert.Equal(left.EndAngle, right.StartAngle, 1e-12);

            double exact = terrain.HeightAtAngle(left.EndAngle);
            double fromLeft = left.HeightAt(left.EndAngle);
            double fromRight = right.HeightAt(right.StartAngle);

            // Misma altura desde los dos lados y contra el generador.
            Assert.Equal(exact, fromLeft, 1e-6);
            Assert.Equal(exact, fromRight, 1e-6);
            Assert.Equal(fromLeft, fromRight, 1e-12);

            // Sin escalon: a un instante a cada lado del borde la diferencia es
            // despreciable frente al relieve.
            const double epsilon = 1e-9;
            double leftInside = left.HeightAt(left.EndAngle - epsilon);
            double rightInside = right.HeightAt(right.StartAngle + epsilon);
            Assert.True(System.Math.Abs(leftInside - rightInside) < 0.01,
                $"salto en el borde con paso {step}: {System.Math.Abs(leftInside - rightInside):0.######} m");
        }
    }

    [Fact]
    public void ConPasoFino_ElTramoNoEsMasGruesoSQueLaMuestraDirecta()
    {
        TerrainGenerator terrain = EarthTerrain;

        // Mismo planteo que DrawTerrain: 220 vertices sobre el arco visible.
        const double halfSpan = 0.004;
        const int samples = 220;
        double window = 2.0 * halfSpan;
        double directSpacing = window / (samples - 1);

        double step = QuantizedStep(window, samples);
        TerrainChunk chunk = TerrainChunks.For(terrain, 0.0, window, step);

        // Polilinea directa: exactamente los vertices que dibujaria el render.
        var vertices = new double[samples];
        var heights = new double[samples];
        for (int i = 0; i < samples; i++)
        {
            vertices[i] = -halfSpan + window * i / (samples - 1);
            heights[i] = terrain.HeightAtAngle(vertices[i]);
        }

        double maxChunkError = 0;
        double maxDirectError = 0;
        const int probes = 2000;
        for (int j = 0; j <= probes; j++)
        {
            double angle = -halfSpan + window * j / probes;
            double exact = terrain.HeightAtAngle(angle);

            maxChunkError = System.Math.Max(
                maxChunkError,
                System.Math.Abs(chunk.HeightAt(angle) - exact));

            maxDirectError = System.Math.Max(
                maxDirectError,
                System.Math.Abs(DirectInterpolate(vertices, heights, angle) - exact));
        }

        // El tramo nunca muestrea mas grueso que la polilinea...
        Assert.True(step <= directSpacing + 1e-15,
            $"paso {step} mayor que la separacion de vertices {directSpacing}");

        // ... y por eso su interpolacion no puede ser peor que la directa.
        Assert.True(maxChunkError <= maxDirectError + 1e-12,
            $"error del tramo {maxChunkError:0.#########} m > error directo {maxDirectError:0.#########} m");
    }

    [Fact]
    public void DosTramosDelMismoAnguloConPasosDistintos_NoSeMezclan()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody body = system.Add("Tierra", 100_000.0, 9.8);
        system.Seal();

        const double angle = 0.3;
        const double span = 0.02;

        TerrainChunk coarse = system.GetTerrainChunk(body, angle, span, 0.001);
        TerrainChunk fine = system.GetTerrainChunk(body, angle, span, 0.0005);

        Assert.NotSame(coarse, fine);
        Assert.NotEqual(coarse.StepAngle, fine.StepAngle);
        Assert.Equal(2, system.TerrainChunkCount);

        // Repetir con el mismo paso devuelve el mismo tramo, no crea otro.
        Assert.Same(coarse, system.GetTerrainChunk(body, angle, span, 0.001));
        Assert.Equal(2, system.TerrainChunkCount);
    }

    /// <summary>
    /// Cota del error de interpolacion lineal documentada en
    /// <see cref="TerrainChunk"/>: <c>(StepAngle^2 / 8) * max|h''|</c> con
    /// <c>max|h''| &lt;= 1059 * MaxHeight</c> por radian cuadrado, es decir
    /// <c>132.3 * MaxHeight * StepAngle^2</c>.
    /// </summary>
    private static double InterpolationBound(TerrainGenerator terrain, double stepAngle)
        => 132.3 * terrain.MaxHeight * stepAngle * stepAngle;

    /// <summary>
    /// Paso cuantizado a potencia de dos hacia abajo, igual que
    /// <c>WorldRenderer.ChunkStep</c>.
    /// </summary>
    private static double QuantizedStep(double window, int samples)
    {
        double desired = window / samples;
        return System.Math.Pow(2.0, System.Math.Floor(System.Math.Log2(desired)));
    }

    /// <summary>Interpolacion lineal sobre los vertices, como la polilinea dibujada.</summary>
    private static double DirectInterpolate(double[] vertices, double[] heights, double angle)
    {
        double spacing = vertices[1] - vertices[0];
        double position = (angle - vertices[0]) / spacing;
        int index = (int)System.Math.Floor(position);
        index = System.Math.Clamp(index, 0, vertices.Length - 2);
        double fraction = position - index;
        return heights[index] + (heights[index + 1] - heights[index]) * fraction;
    }
}
