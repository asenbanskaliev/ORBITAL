using Ors.Core.Parts;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el sistema solar por defecto use los datos reales que el juego
/// de referencia publica en disco ("Custom Solar Systems/Example/Planet Data").
/// Cada cuerpo tiene su archivo con radio, gravedad, atmosfera y terreno; estos
/// casos fijan los de la Tierra y comprueban que ningun cuerpo quedo sin datos
/// fisicos validos.
/// </summary>
public class SystemDataTests
{
    [Fact]
    public void LaTierraTieneLosDatosDelOriginal()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        // Valores de "Planet Data/Earth.txt" (version 1.5).
        Assert.Equal(314_970.0, earth.Radius, 3);
        Assert.Equal(9.8, earth.SurfaceGravity, 6);
        Assert.Equal(25_000.0, earth.TimewarpHeight, 6);

        // ATMOSPHERE_PHYSICS_DATA: altura, densidad, curva y fraccion alta.
        var atmo = earth.Atmosphere;
        Assert.NotNull(atmo);
        Assert.Equal(30_000.0, atmo!.Height, 3);
        Assert.Equal(0.005, atmo.SurfaceDensity, 9);
        Assert.Equal(10.0, atmo.Curve, 6);
        Assert.Equal(0.333, atmo.UpperAtmosphere, 6);
        Assert.Equal(1.0, atmo.ParachuteMultiplier, 6);

        // El relieve declarado tiene que cubrir el terreno que el generador
        // produce de verdad; el relieve de tierra firme de la referencia (71 m) no
        // sirve porque nuestro generador escala con el radio. La estrella no
        // tiene terreno en los datos de origen. El piso de 20 m es un limite
        // declarado con su costo medido: ver `ElPisoDe20m_...` en este archivo.
        Assert.Equal(0.0, system.Root.MaxTerrainHeight, 6);
        Assert.All(
            system.Bodies.Where(body => body.Parent is not null),
            body => Assert.Equal(System.Math.Max(20.0, body.Radius * 0.006), body.MaxTerrainHeight, 6));
    }

    [Fact]
    public void ElPisoDe20m_EsUnLimiteDeclaradoConSuCostoMedido()
    {
        var system = DefaultSolarSystem.Create();
        var asteroid = system.Require("Near_Earth_Asteroid");
        var earth = system.Require("Earth");

        // El piso manda mientras 0,006 * radio < 20, o sea por debajo de
        // 3 333,33 m de radio: ahi el relieve es 20 m y no la regla proporcional.
        // En el asteroide de 100 m son el 20 % del radio, 33,33 veces la regla.
        Assert.Equal(20.0, asteroid.MaxTerrainHeight, 6);
        Assert.Equal(0.2, asteroid.MaxTerrainHeight / asteroid.Radius, 6);

        // Por encima del corte el piso no toca nada: la Tierra y la Luna siguen
        // con 0,6 % del radio.
        Assert.Equal(1_889.82, earth.MaxTerrainHeight, 3);
        Assert.Equal(0.006, earth.MaxTerrainHeight / earth.Radius, 9);

        // Lo que el generador produce de verdad en el asteroide: 17,65 m, no los
        // 20 m del tope. El relieve declarado cubre el real.
        double maxReal = 0.0;
        for (int i = 0; i < 3_600; i++)
        {
            maxReal = System.Math.Max(maxReal, system.TerrainHeightAt(asteroid, i * System.Math.Tau / 3_600.0));
        }

        Assert.InRange(maxReal, 17.6, 17.7);
        Assert.True(maxReal <= asteroid.MaxTerrainHeight,
            $"el relieve declarado ({asteroid.MaxTerrainHeight} m) tiene que cubrir el real ({maxReal} m)");

        // Costo medido del piso: el tramo que el renderer dibuja sobre el
        // asteroide a zoom 0,25 (escala 4,2632 px/m, paso 2^-6 rad) interpola
        // con un error de 0,289 m, o sea 1,23 px: la peor diferencia en pixeles
        // del sistema. Sin el piso seria 0,0087 m = 0,037 px.
        TerrainChunk chunk = system.GetTerrainChunk(asteroid, 1.2345, 2.0 * 1.878543, 0.015625);
        double error = 0.0;
        for (int i = 0; i <= 20_000; i++)
        {
            double angle = 1.2345 - 1.878543 + 2.0 * 1.878543 * i / 20_000.0;
            error = System.Math.Max(error, System.Math.Abs(chunk.HeightAt(angle) - system.TerrainHeightAt(asteroid, angle)));
        }

        Assert.Equal(0.289251, error, 5);

        // Razón del piso: es la única fuente de cuestas que le ganan al freno de
        // la rueda. El tope es RollingBrake / 9,8 = 0,2041. Con el piso, el
        // asteroide llega a 1,1858; con la regla proporcional sola, a 0,035573 y
        // ningún cuerpo del sistema supera el tope (el máximo sería el 0,049189
        // de Ganimedes, que el piso no toca).
        double standstillLimit = TractionRules.RollingBrake / 9.8;
        double withFloor = SteepestSlope(system.GetTerrain(asteroid), asteroid.Radius);
        double withoutFloor = SteepestSlope(new TerrainGenerator("Near_Earth_Asteroid", 0.6), asteroid.Radius);

        Assert.True(withFloor > standstillLimit,
            $"con el piso el asteroide tiene que superar el tope; la pendiente maxima es {withFloor}");
        Assert.True(withoutFloor < standstillLimit,
            $"sin el piso el asteroide no supera el tope; la pendiente maxima es {withoutFloor}");
        Assert.Equal(1.185761, withFloor, 5);
        Assert.Equal(0.035573, withoutFloor, 6);
    }

    /// <summary>Pendiente maxima absoluta del relieve, barrida sobre la vuelta entera.</summary>
    private static double SteepestSlope(TerrainGenerator terrain, double radius)
    {
        double max = 0.0;
        for (int i = 0; i < 40_000; i++)
        {
            max = System.Math.Max(max, System.Math.Abs(terrain.SlopeAtAngle(i * System.Math.Tau / 40_000.0, radius)));
        }

        return max;
    }

    [Fact]
    public void TodosLosCuerposTienenRadioYGravedadPositivos()
    {
        var system = DefaultSolarSystem.Create();

        Assert.Equal(40, system.Bodies.Count);

        foreach (var body in system.Bodies)
        {
            Assert.True(body.Radius > 0.0, $"{body.CodeName} quedo sin radio");
            Assert.True(body.SurfaceGravity > 0.0, $"{body.CodeName} quedo sin gravedad");
            Assert.True(body.Mass > 0.0, $"{body.CodeName} quedo sin parametro gravitacional");
        }
    }

    [Fact]
    public void LaTierraTieneMar()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        Assert.True(earth.HasWater, "la Tierra tiene que tener oceano");

        // El nivel del mar tiene que caer dentro del relieve: por debajo del
        // terreno mas alto y por encima del fondo del generador.
        double seaLevel = earth.SeaLevel!.Value;
        Assert.True(seaLevel > 0.0, $"el nivel del mar quedo en {seaLevel:0} m");
        Assert.True(seaLevel < earth.MaxTerrainHeight,
            $"el nivel del mar ({seaLevel:0} m) tapa todo el relieve ({earth.MaxTerrainHeight:0} m)");

        // Con costa: algunas zonas quedan bajo el agua y otras son tierra firme.
        int water = 0;
        for (int i = 0; i < 720; i++)
        {
            if (system.IsWaterAt(earth, i * System.Math.Tau / 720.0))
            {
                water++;
            }
        }

        Assert.True(water > 0, "la Tierra no tiene ninguna zona bajo el agua");
        Assert.True(water < 720, "la Tierra quedo completamente inundada");
    }
}
