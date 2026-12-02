using Ors.Core.Career;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los anillos planetarios y la capa de nubes frontal que el
/// renderizador consulta por nombre de cuerpo.
///
/// La referencia lee estos datos de sus assets (RingsModule y FrontCloudsModule)
/// y esos archivos no viajan en los datos de planetas que publica en disco, asi
/// que los numeros de abajo son una eleccion propia: conservan la forma del
/// fenomeno (anillos fuera del planeta, nubes sobre la superficie) sin pretender
/// copiar la apariencia exacta de la referencia.
/// </summary>
public class PlanetFeaturesTests
{
    [Fact]
    public void SaturnoTieneAnillosYElInteriorEsMenorQueElExterior()
    {
        var features = PlanetFeatures.Create();

        Assert.True(features.HasRing("Saturn"), "Saturno tiene que tener anillos");

        var ring = features.RingFor("Saturn");
        Assert.NotNull(ring);
        Assert.True(ring!.InnerRadius < ring.OuterRadius,
            $"el anillo interior ({ring.InnerRadius:0} m) no es menor que el exterior ({ring.OuterRadius:0} m)");
        Assert.InRange(ring.Opacity, 0.0, 1.0);
    }

    [Fact]
    public void LosAnillosEstanFueraDelRadioDelPlaneta()
    {
        var saturn = DefaultSolarSystem.Create().Require("Saturn");
        var ring = PlanetFeatures.Create().RingFor("Saturn");

        Assert.NotNull(ring);
        Assert.True(ring!.InnerRadius > saturn.Radius,
            $"el anillo interior ({ring.InnerRadius:0} m) quedaria dentro del planeta ({saturn.Radius:0} m)");
        Assert.True(ring.OuterRadius > saturn.Radius,
            $"el anillo exterior ({ring.OuterRadius:0} m) quedaria dentro del planeta ({saturn.Radius:0} m)");

        // La misma regla se rechaza en la construccion: un anillo que cae dentro
        // del planeta no se puede crear.
        Assert.Throws<ArgumentOutOfRangeException>(() => new PlanetRing(
            saturn.Radius * 0.5,
            saturn.Radius * 0.9,
            saturn.Radius,
            opacity: 0.5,
            color: (0.85f, 0.78f, 0.62f)));
    }

    [Fact]
    public void LaTierraTieneCapaDeNubes()
    {
        var features = PlanetFeatures.Create();

        Assert.True(features.HasClouds("Earth"), "la Tierra tiene que tener nubes");

        var clouds = features.CloudsFor("Earth");
        Assert.NotNull(clouds);
        Assert.True(clouds!.Height > 0.0, $"la capa de nubes quedo a {clouds.Height:0} m");
        Assert.InRange(clouds.Opacity, 0.0, 1.0);
        Assert.InRange(clouds.Coverage, 0.0, 1.0);

        // Altura no positiva: la capa no se puede construir.
        Assert.Throws<ArgumentOutOfRangeException>(() => new CloudLayer(
            height: 0.0,
            opacity: 0.5,
            coverage: 0.5));
    }

    [Fact]
    public void UnPlanetaSinDatos_NoTieneAnillosNiNubes()
    {
        var features = PlanetFeatures.Create();

        Assert.False(features.HasRing("Mars"), "Marte no tiene anillos");
        Assert.False(features.HasClouds("Mars"), "Marte no tiene capa de nubes");
        Assert.Null(features.RingFor("Mars"));
        Assert.Null(features.CloudsFor("Mars"));

        // Un nombre que no existe en el sistema tampoco rompe la consulta.
        Assert.False(features.HasRing("No_Existe"));
        Assert.False(features.HasClouds("No_Existe"));
    }

    /// <summary>
    /// En la referencia de la referencia escala la altura de la capa de nubes con la
    /// escala de atmosfera y no con la del radio (:
    /// <c>frontClouds.height *= num2</c>, con <c>num2 = AtmosphereScale</c>).
    /// La capa se queda entonces a la misma fraccion de la atmosfera en todos
    /// los presets; si la altura fuera un literal fijo cambiaria de fraccion.
    /// </summary>
    [Fact]
    public void LaAlturaDeLasNubes_SigueLaAtmosferaDelPreset()
    {
        SolarSystem normal = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Normal));
        SolarSystem realistic = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Realistic));

        double normalHeight = normal.Require("Earth").AtmosphereHeight;
        double realisticHeight = realistic.Require("Earth").AtmosphereHeight;

        double normalClouds = PlanetFeatures.Create(normal).CloudsFor("Earth")!.Height;
        double realisticClouds = PlanetFeatures.Create(realistic).CloudsFor("Earth")!.Height;

        // La fraccion de fabrica es un decimo de la atmosfera.
        Assert.Equal(0.1, normalClouds / normalHeight, 9);
        Assert.Equal(0.1, realisticClouds / realisticHeight, 9);

        // Y el numero que se ve: Normal deja la Tierra en 3000 m y Realista la
        // lleva a 10 000 m porque su atmosfera mide 100 000 m.
        Assert.Equal(3_000.0, normalClouds, 6);
        Assert.Equal(10_000.0, realisticClouds, 2);
    }

    /// <summary>
    /// La fabrica sin argumentos conserva los numeros de siempre: es lo que
    /// dibuja el juego en Normal y no puede moverse al derivar la altura de la
    /// atmosfera.
    /// </summary>
    [Fact]
    public void LaFabricaSinPreset_ConservaLasNubesDeLaTierraEn3000M()
    {
        PlanetFeatures features = PlanetFeatures.Create();
        SolarSystem system = DefaultSolarSystem.Create();

        Assert.Equal(3_000.0, features.CloudsFor("Earth")!.Height, 6);

        double saturnRadius = system.Require("Saturn").Radius;
        PlanetRing ring = features.RingFor("Saturn")!;
        Assert.Equal(saturnRadius * 1.2, ring.InnerRadius, 6);
        Assert.Equal(saturnRadius * 2.3, ring.OuterRadius, 6);
    }

    /// <summary>
    /// Los anillos salen del radio de Saturno del sistema recibido, no de uno
    /// capturado antes. Es lo que necesita el renderer: divide los radios del
    /// anillo por el radio del cuerpo dibujado, asi que con el anillo sin
    /// escalar y el cuerpo escalado la banda quedaria dentro del disco.
    /// La referencia escala con el radio (``).
    /// </summary>
    [Fact]
    public void LosAnillos_TomanElRadioDelSistemaQueSeLesDa()
    {
        SolarSystem realistic = DefaultSolarSystem.Create(DifficultyPresets.For(Difficulty.Realistic));
        double saturnRadius = realistic.Require("Saturn").Radius;
        PlanetRing ring = PlanetFeatures.Create(realistic).RingFor("Saturn")!;

        Assert.Equal(saturnRadius * 1.2, ring.InnerRadius, 6);
        Assert.Equal(saturnRadius * 2.3, ring.OuterRadius, 6);
        Assert.Equal(saturnRadius, ring.PlanetRadius, 6);
    }

    /// <summary>
    /// Un sistema del jugador puede no tener Saturno ni Tierra. La fabrica
    /// devuelve lo que exista y no revienta: el renderer la consulta por cuadro
    /// con el sistema en vuelo.
    /// </summary>
    [Fact]
    public void UnSistemaSinEsosCuerpos_DevuelveUnaFabricaVacia()
    {
        var system = new SolarSystem { Name = "Minimo" };
        system.Add("Mars", 169_500.0, 3.61);

        PlanetFeatures features = PlanetFeatures.Create(system);

        Assert.Null(features.RingFor("Mars"));
        Assert.Null(features.CloudsFor("Mars"));
        Assert.False(features.HasRing("Saturn"));
        Assert.False(features.HasClouds("Earth"));
    }
}
