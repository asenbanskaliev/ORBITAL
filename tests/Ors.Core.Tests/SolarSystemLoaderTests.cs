using System.Reflection;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que un sistema solar definido en un archivo se juegue igual que el
/// que viene en codigo, y que los archivos invalidos den errores claros.
/// </summary>
public class SolarSystemLoaderTests
{
    private const string TwoBodies = """
        {
          "Version": 1,
          "Name": "Prueba",
          "Bodies": [
            { "Code": "Sun", "Radius": 100000, "Gravity": 100 },
            {
              "Code": "Rock", "DisplayName": "Roca", "Radius": 5000, "Gravity": 2,
              "Parent": "Sun", "SemiMajorAxis": 5000000, "Eccentricity": 0.1,
              "Atmosphere": { "Height": 1000, "Density": 0.01, "Curve": 8 }
            }
          ]
        }
        """;

    [Fact]
    public void UnSistemaDeArchivo_SeConstruyeConJerarquia()
    {
        var system = SolarSystemLoader.FromJson(TwoBodies);

        Assert.Equal("Prueba", system.Name);
        Assert.Equal(2, system.Bodies.Count);
        Assert.Equal("Sun", system.Root.CodeName);

        var rock = system.Require("Rock");
        Assert.Equal("Sun", rock.Parent!.CodeName);
        Assert.NotNull(rock.Orbit);
        Assert.NotNull(rock.Atmosphere);
        Assert.Equal(1000.0, rock.Atmosphere!.Height, 6);

        // La esfera de influencia se calcula al cerrar el sistema.
        Assert.True(rock.SphereOfInfluence > 0);
        Assert.True(rock.SphereOfInfluence < rock.Orbit!.SemiMajorAxis);
    }

    [Fact]
    public void ElSistemaPorDefecto_SobreviveLaIdaYVuelta()
    {
        var original = DefaultSolarSystem.Create();

        string json = SolarSystemLoader.ToJson(original);
        var loaded = SolarSystemLoader.FromJson(json);

        Assert.Equal(original.Bodies.Count, loaded.Bodies.Count);

        var originalEarth = original.Require("Earth");
        var earth = loaded.Require("Earth");
        Assert.Equal(314_970.0, earth.Radius, 3);
        Assert.Equal(9.8, earth.SurfaceGravity, 6);
        Assert.Equal("Sun", earth.Parent!.CodeName);
        Assert.Equal(originalEarth.Mass, earth.Mass, 3);

        // Las atmosferas y las orbitas tambien vuelven.
        Assert.NotNull(earth.Atmosphere);
        Assert.Equal(30_000.0, earth.Atmosphere!.Height, 3);
        Assert.Equal(originalEarth.Atmosphere!.SurfaceDensity, earth.Atmosphere.SurfaceDensity, 9);
        Assert.Equal(originalEarth.Atmosphere.Curve, earth.Atmosphere.Curve, 9);
        Assert.Equal(original.Require("Moon").Orbit!.SemiMajorAxis,
            loaded.Require("Moon").Orbit!.SemiMajorAxis, 3);

        // El relieve y el mar tambien vuelven: son los dos campos que la ida y
        // vuelta no miraba y que deciden donde termina el terreno y donde
        // empieza el oceano. La Tierra tiene oceano y la Luna no.
        Assert.Equal(1_889.82, earth.MaxTerrainHeight, 3);
        Assert.Equal(originalEarth.MaxTerrainHeight, earth.MaxTerrainHeight, 3);
        Assert.True(earth.HasWater);
        Assert.Equal(originalEarth.SeaLevel, earth.SeaLevel);

        var originalMoon = original.Require("Moon");
        var moon = loaded.Require("Moon");
        Assert.Equal(86_500.0, moon.Radius, 3);
        Assert.Equal(1.42, moon.SurfaceGravity, 6);
        Assert.Equal(519.0, moon.MaxTerrainHeight, 3);
        Assert.Equal(originalMoon.MaxTerrainHeight, moon.MaxTerrainHeight, 3);
        Assert.Null(moon.SeaLevel);
        Assert.False(moon.HasWater);
        Assert.Null(moon.Atmosphere);
    }

    /// <summary>
    /// El multiplicador de paracaídas viaja en el archivo. Es lo que decide a
    /// qué altura abre del todo el paracaídas: si se pierde, Marte vuelve de 1,8
    /// a 1 y los gigantes de 3,0 a 1 sin que nada lo delate.
    /// </summary>
    [Fact]
    public void ElSistemaPorDefecto_ConservaElMultiplicadorDeParacaidas()
    {
        var original = DefaultSolarSystem.Create();

        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        Assert.Equal(1.8, loaded.Require("Mars").Atmosphere!.ParachuteMultiplier, 9);
        Assert.Equal(original.Require("Mars").Atmosphere!.ParachuteMultiplier,
            loaded.Require("Mars").Atmosphere!.ParachuteMultiplier, 9);

        foreach (string giant in new[] { "Jupiter", "Saturn", "Uranus", "Neptune" })
        {
            Assert.Equal(3.0, loaded.Require(giant).Atmosphere!.ParachuteMultiplier, 9);
        }

        // La Tierra usa el valor por defecto del modelo: se escribe omitido y
        // vuelve igual.
        Assert.Equal(1.0, loaded.Require("Earth").Atmosphere!.ParachuteMultiplier, 9);
    }

    /// <summary>
    /// Un archivo escrito antes de que el campo existiera no lo trae y se lee
    /// sin excepcion: la atmosfera queda valiendo el defecto del modelo (1,0),
    /// no un cero silencioso. Es el mismo caso que un cuerpo que no declara
    /// multiplicador propio.
    /// </summary>
    [Fact]
    public void UnaAtmosferaSinElCampo_SeLeeConElDefectoDelModelo()
    {
        var rock = SolarSystemLoader.FromJson(TwoBodies).Require("Rock");

        Assert.Equal(AtmosphereModel.DefaultParachuteMultiplier, rock.Atmosphere!.ParachuteMultiplier, 9);
        Assert.Equal(1.0, rock.Atmosphere!.ParachuteMultiplier, 9);
    }

    /// <summary>
    /// El multiplicador que viaja en el archivo llega al vuelo: con el de Marte
    /// el paracaidas ya abre del todo a una altura donde, sin el, seguiria a
    /// media apertura.
    /// </summary>
    [Fact]
    public void ElMultiplicadorCargado_CambiaLaAperturaDelParacaidasEnVuelo()
    {
        var original = DefaultSolarSystem.Create();
        var system = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));
        var mars = system.Require("Mars");

        // El umbral que declara el sistema original, no el que trae el archivo:
        // asi la prueba falla si el multiplicador no llego, en vez de mover el
        // umbral junto con el valor leido.
        double declarado = original.Require("Mars").Atmosphere!.ParachuteMultiplier;
        double umbral = ParachuteRules.FullOpenAltitude(ParachuteRules.MaxDeployHeight, declarado);
        double altura = umbral - 1.0;

        // La misma altura, con la regla de un cuerpo sin multiplicador, todavia
        // pide media apertura: esa diferencia es la que aporta el archivo.
        Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseAt(altura, ParachuteRules.MaxDeployHeight));

        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        vessel.SetEngines(true);

        // El simulador mide la altura contra el terreno, no contra el radio.
        double radio = system.SurfaceRadiusAt(mars, 0.0) - mars.Radius + altura;
        var position = new Vec2d(mars.Radius + radio, 0);
        var sim = new FlightSimulator(system, vessel, mars, new OrbitalState(0, position, new Vec2d(0, -30)));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason), reason);
        Assert.Equal(ParachutePhase.Full, ParachuteRules.PhaseOf(sim));
    }

    /// <summary>
    /// El multiplicador de la raiz tambien viaja en el archivo. La raiz no se
    /// resuelve contra ningun padre, pero el dato es parte del sistema: si se
    /// pierde, guardar y cargar cambia el sistema en silencio.
    ///
    /// Ojo: en el sistema por defecto la estrella vale 1,0, que es justo el
    /// valor con el que se queda una raiz a la que se le perdio el campo, asi
    /// que esta prueba sola no distingue el defecto. La que lo distingue es
    /// <see cref="UnaRaizConMultiplicadorPropio_LoConservaAlGuardarYCargar"/>.
    /// </summary>
    [Fact]
    public void ElSistemaPorDefecto_ConservaElMultiplicadorDeEsferaDeInfluenciaDeLaRaiz()
    {
        var original = DefaultSolarSystem.Create();

        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        Assert.Equal(
            original.Root.SphereOfInfluenceMultiplier,
            loaded.Root.SphereOfInfluenceMultiplier,
            9);
        Assert.Equal(1.0, loaded.Root.SphereOfInfluenceMultiplier, 9);

        // El campo es aditivo, como el del paracaidas: una raiz en el defecto
        // del modelo se escribe omitida y el archivo no crece.
        Assert.Null(SolarSystemLoader.FromSystem(original).Bodies.Single(b => b.Code == "Sun")
            .SphereOfInfluenceMultiplier);
    }

    /// <summary>
    /// Una raiz que declara su propio multiplicador lo conserva al guardar y
    /// cargar, y lo vuelve a escribir en el archivo siguiente.
    /// </summary>
    [Fact]
    public void UnaRaizConMultiplicadorPropio_LoConservaAlGuardarYCargar()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              { "Code": "Estrella", "Radius": 100000, "Gravity": 100, "SphereOfInfluenceMultiplier": 4.0 },
              {
                "Code": "Roca", "Radius": 5000, "Gravity": 2,
                "Parent": "Estrella", "SemiMajorAxis": 5000000,
                "SphereOfInfluenceMultiplier": 2.0
              }
            ] }
            """;

        var original = SolarSystemLoader.FromJson(json);
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        Assert.Equal(4.0, loaded.Root.SphereOfInfluenceMultiplier, 9);
        Assert.Equal(2.0, loaded.Require("Roca").SphereOfInfluenceMultiplier, 9);

        // El campo sigue en el archivo: una segunda vuelta tampoco lo borra.
        var again = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(loaded));
        Assert.Equal(4.0, again.Root.SphereOfInfluenceMultiplier, 9);
    }

    /// <summary>
    /// Una raiz de un archivo escrito antes de que el campo existiera se lee
    /// con el defecto del modelo, no con un cero silencioso.
    /// </summary>
    [Fact]
    public void UnaRaizSinElCampo_SeLeeConElDefectoDelModelo()
    {
        var sun = SolarSystemLoader.FromJson(TwoBodies).Root;

        Assert.Equal(
            CelestialBody.DefaultSphereOfInfluenceMultiplier,
            sun.SphereOfInfluenceMultiplier,
            9);
        Assert.Equal(1.0, sun.SphereOfInfluenceMultiplier, 9);
    }

    /// <summary>
    /// El multiplicador del hijo sigue mandando en la esfera de influencia
    /// calculada: la raiz se restaura aparte y no cambia ese calculo.
    /// </summary>
    [Fact]
    public void ElMultiplicadorDelHijo_SigueMandandoEnLaEsferaDeInfluencia()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              { "Code": "Estrella", "Radius": 100000, "Gravity": 100 },
              {
                "Code": "Roca", "Radius": 5000, "Gravity": 2,
                "Parent": "Estrella", "SemiMajorAxis": 5000000,
                "SphereOfInfluenceMultiplier": 2.0
              }
            ] }
            """;

        var system = SolarSystemLoader.FromJson(json);
        var rock = system.Require("Roca");

        Assert.Equal(
            KeplerSolver.SphereOfInfluence(5_000_000.0, rock.Mass, system.Root.Mass, 2.0),
            rock.SphereOfInfluence,
            3);
        Assert.NotEqual(
            KeplerSolver.SphereOfInfluence(5_000_000.0, rock.Mass, system.Root.Mass, 1.0),
            rock.SphereOfInfluence,
            3);
    }

    [Fact]
    public void ElSistemaPorDefecto_ConservaLaFormaYElSentidoDeLasOrbitas()
    {
        var original = DefaultSolarSystem.Create();
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        // Excentricidad y argumento del periapsis son los dos datos que mueven el
        // periapsis del cuerpo: sin ellos un sobrevuelo pasa por donde no es.
        // Mercurio (0.20), Marte (0.10) y Pluto (0.24) son los que mas se alejan
        // de una circunferencia en el sistema por defecto.
        Assert.Equal(0.20, loaded.Require("Mercury").Orbit!.Eccentricity, 6);
        Assert.Equal(0.10, loaded.Require("Mars").Orbit!.Eccentricity, 6);
        Assert.Equal(0.24, loaded.Require("Pluto").Orbit!.Eccentricity, 6);
        Assert.Equal(0.055, loaded.Require("Moon").Orbit!.Eccentricity, 6);

        // El argumento del periapsis viaja en grados y vuelve en radianes. El
        // vector excentricidad se normaliza a (-pi, pi], asi que los 286 grados
        // de Marte vuelven como -74 grados.
        Assert.Equal(29.0 * System.Math.PI / 180.0, loaded.Require("Mercury").Orbit!.ArgumentOfPeriapsis, 6);
        Assert.Equal(-74.0 * System.Math.PI / 180.0, loaded.Require("Mars").Orbit!.ArgumentOfPeriapsis, 6);
        Assert.Equal(339.39 * System.Math.PI / 180.0 - 2.0 * System.Math.PI,
            loaded.Require("Saturn").Orbit!.ArgumentOfPeriapsis, 6);
        Assert.Equal(304.0 * System.Math.PI / 180.0 - 2.0 * System.Math.PI,
            loaded.Require("Moon").Orbit!.ArgumentOfPeriapsis, 6);

        Assert.All(original.Bodies.Where(body => body.Orbit is not null), body =>
            Assert.Equal(body.Orbit!.Eccentricity, loaded.Require(body.CodeName).Orbit!.Eccentricity, 9));

        // El argumento del periapsis solo se compara donde la orbita es
        // excentrica: con excentricidad cero el vector excentricidad no tiene
        // direccion, y el valor que devuelve la orbita es ruido numerico (0 en
        // la original, pi al volver del archivo). Compararlo ahi seria afirmar
        // algo que el dato no define.
        Assert.All(
            original.Bodies.Where(body => body.Orbit is not null && body.Orbit.Eccentricity >= 0.01),
            body => Assert.Equal(
                body.Orbit!.ArgumentOfPeriapsis,
                loaded.Require(body.CodeName).Orbit!.ArgumentOfPeriapsis,
                9));

        // Direccion: Triton es el unico cuerpo retrogrado del sistema. Si el
        // cargador pierde ese -1, la luna gira al reves de lo que dictan los datos.
        var retrograde = Assert.Single(loaded.Bodies, body => body.Orbit?.Direction == -1);
        Assert.Equal("Triton", retrograde.CodeName);
        Assert.Equal(-1, loaded.Require("Triton").Orbit!.Direction);
        Assert.Equal(1, loaded.Require("Mars").Orbit!.Direction);
    }

    [Fact]
    public void ElSistemaPorDefecto_ConservaElMultiplicadorDeEsferaDeInfluencia()
    {
        var original = DefaultSolarSystem.Create();
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        // El multiplicador agranda la SOI de Laplace (a * (m / M)^0.4 * k) y por
        // eso decide en que marco de referencia entra la nave. Los valores del
        // sistema son muy distintos entre cuerpos: 8.0 en Tebe y 1.25 en Ganimedes.
        Assert.Equal(2.5, loaded.Require("Earth").SphereOfInfluenceMultiplier, 9);
        Assert.Equal(8.0, loaded.Require("Thebe").SphereOfInfluenceMultiplier, 9);
        Assert.Equal(1.25, loaded.Require("Ganymede").SphereOfInfluenceMultiplier, 9);
        Assert.Equal(1.0, loaded.Require("Charon").SphereOfInfluenceMultiplier, 9);

        Assert.All(original.Bodies, body => Assert.Equal(
            body.SphereOfInfluenceMultiplier, loaded.Require(body.CodeName).SphereOfInfluenceMultiplier, 9));

        // La SOI que calcula el cierre del sistema coincide con la de la referencia:
        // demuestra que el multiplicador llego antes del calculo y no despues.
        Assert.Equal(
            original.Require("Thebe").SphereOfInfluence,
            loaded.Require("Thebe").SphereOfInfluence,
            3);
        Assert.Equal(
            original.Require("Earth").SphereOfInfluence,
            loaded.Require("Earth").SphereOfInfluence,
            3);
    }

    [Fact]
    public void ElSistemaPorDefecto_ConservaElTiempoDeWarpYLaRotacion()
    {
        var original = DefaultSolarSystem.Create();
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        // La altura de timewarp es el corte de jugabilidad: por debajo se vuela
        // con fisica real. Va de 250 m en el asteroide cercano a 500 km en el Sol.
        Assert.Equal(25_000.0, loaded.Require("Earth").TimewarpHeight, 6);
        Assert.Equal(500_000.0, loaded.Root.TimewarpHeight, 6);
        Assert.Equal(250.0, loaded.Require("Near_Earth_Asteroid").TimewarpHeight, 6);
        Assert.All(original.Bodies, body =>
            Assert.Equal(body.TimewarpHeight, loaded.Require(body.CodeName).TimewarpHeight, 6));

        // El periodo de rotacion tiene signo (Venus gira al reves) y cero para
        // los cuerpos que no rotan; los dos casos tienen que sobrevivir tal cual.
        Assert.Equal(43_200.0, loaded.Require("Earth").RotationPeriod, 6);
        Assert.Equal(-20_995_200.0, loaded.Require("Venus").RotationPeriod, 6);
        Assert.Equal(0.0, loaded.Require("Near_Earth_Asteroid").RotationPeriod, 6);
        Assert.Equal(-508_000.0, loaded.Require("Triton").RotationPeriod, 6);
        Assert.All(original.Bodies, body =>
            Assert.Equal(body.RotationPeriod, loaded.Require(body.CodeName).RotationPeriod, 6));
    }

    [Fact]
    public void ElSistemaPorDefecto_ConservaNombreYColorDeCadaCuerpo()
    {
        var original = DefaultSolarSystem.Create();
        SolarSystemFile file = SolarSystemLoader.FromSystem(original);
        var loaded = SolarSystemLoader.FromFile(file);

        // Presentacion, en bloque: ningun cuerpo pierde su nombre visible ni su
        // color. Los dos literales de abajo son la referencia.
        Assert.All(original.Bodies, body => Assert.False(string.IsNullOrWhiteSpace(body.DisplayName)));
        Assert.All(original.Bodies, body => Assert.Equal(
            body.DisplayName, loaded.Require(body.CodeName).DisplayName));
        Assert.Equal("Sol", loaded.Root.DisplayName);
        Assert.Equal("Tierra", loaded.Require("Earth").DisplayName);

        // El color viaja como "#RRGGBB" y vuelve redondeado a 8 bits, asi que se
        // afirma el hexadecimal escrito y el color que vuelve con 2 decimales
        // (el redondeo pierde hasta 1/255 = 0.004).
        Assert.Equal("#FFD84C", file.Bodies.Single(body => body.Code == "Sun").Color);
        Assert.Equal("#72ADFF", file.Bodies.Single(body => body.Code == "Earth").Color);
        Assert.Equal("#D86B3F", file.Bodies.Single(body => body.Code == "Mars").Color);

        var earth = loaded.Require("Earth").MapColor;
        Assert.Equal(0.45, earth.R, 2);
        Assert.Equal(0.68, earth.G, 2);
        Assert.Equal(1.0, earth.B, 2);
    }

    [Fact]
    public void ElSistemaPorDefecto_ConservaLaAtmosferaAltaYElChoque()
    {
        var original = DefaultSolarSystem.Create();
        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));

        // La fraccion de atmosfera alta y la intensidad del frente de choque son
        // los dos datos de atmosfera que no dependen de la altura ni de la curva.
        // El Sol y Marte son los unicos que declaran choque distinto de 1.0.
        //
        // MinHeatingVelocityMultiplier no se afirma: vale 1.0 en todos los
        // cuerpos del sistema por defecto, que es tambien el valor por defecto
        // del modelo, asi que una prueba no podria distinguir si el cargador lo
        // escribe o lo deja puesto.
        Assert.Equal(0.5, loaded.Root.Atmosphere!.UpperAtmosphere, 6);
        Assert.Equal(0.5, loaded.Root.Atmosphere!.ShockwaveIntensity, 6);

        var mars = loaded.Require("Mars").Atmosphere!;
        Assert.Equal(0.15, mars.UpperAtmosphere, 6);
        Assert.Equal(0.35, mars.ShockwaveIntensity, 6);

        var earth = loaded.Require("Earth").Atmosphere!;
        Assert.Equal(0.333, earth.UpperAtmosphere, 6);
        Assert.Equal(1.0, earth.ShockwaveIntensity, 6);

        Assert.All(original.Bodies.Where(body => body.Atmosphere is not null), body =>
        {
            var atmosphere = loaded.Require(body.CodeName).Atmosphere!;
            Assert.Equal(body.Atmosphere!.UpperAtmosphere, atmosphere.UpperAtmosphere, 9);
            Assert.Equal(body.Atmosphere.ShockwaveIntensity, atmosphere.ShockwaveIntensity, 9);
        });
    }

    [Fact]
    public void UnSistemaConDosRaices_SeRechaza()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              { "Code": "A", "Radius": 1000, "Gravity": 1 },
              { "Code": "B", "Radius": 1000, "Gravity": 1 }
            ] }
            """;

        var error = Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(json));

        Assert.Contains("raiz", error.Message);
    }

    [Fact]
    public void UnPadreInexistente_SeRechaza()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              { "Code": "Sun", "Radius": 1000, "Gravity": 1 },
              { "Code": "Hijo", "Radius": 10, "Gravity": 1, "Parent": "NoExiste", "SemiMajorAxis": 1000 }
            ] }
            """;

        var error = Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(json));

        Assert.Contains("NoExiste", error.Message);
    }

    [Fact]
    public void UnCodigoRepetido_SeRechaza()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              { "Code": "Sun", "Radius": 1000, "Gravity": 1 },
              { "Code": "Sun", "Radius": 1000, "Gravity": 1 }
            ] }
            """;

        var error = Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(json));

        Assert.Contains("repetido", error.Message);
    }

    [Fact]
    public void UnCuerpoSinRadio_SeRechaza()
    {
        const string json = """{ "Version": 1, "Bodies": [ { "Code": "Sun", "Radius": 0, "Gravity": 1 } ] }""";

        var error = Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson(json));

        Assert.Contains("invalido", error.Message);
    }

    [Fact]
    public void JsonInvalido_ProduceErrorClaro()
    {
        var error = Assert.Throws<SolarSystemException>(() => SolarSystemLoader.FromJson("{ roto"));

        Assert.Contains("JSON", error.Message);
    }

    [Fact]
    public void VersionNoSoportada_ProduceErrorClaro()
    {
        var error = Assert.Throws<SolarSystemException>(
            () => SolarSystemLoader.FromJson("""{ "Version": 9, "Bodies": [ { "Code": "A", "Radius": 1, "Gravity": 1 } ] }"""));

        Assert.Contains("9", error.Message);
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-sistema-{Guid.NewGuid():N}.json");

        try
        {
            SolarSystemLoader.Save(DefaultSolarSystem.Create(), path);
            var loaded = SolarSystemLoader.LoadFile(path);

            Assert.Equal(40, loaded.Bodies.Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>Cae en vertical desde una altura dada sobre la superficie del cuerpo.</summary>
    private static FlightSimulator DropFrom(SolarSystem system, CelestialBody body, double height)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + height, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Un cuerpo que declara su multiplicador de impacto en agua y su rotacion
    /// inicial propios los conserva al guardar y cargar. El sistema por defecto
    /// no declara ninguno de los dos, asi que hoy nadie lo nota, pero un sistema
    /// escrito en codigo los perderia en silencio: el multiplicador volveria a
    /// 3,0 y la rotacion a 0.
    /// </summary>
    [Fact]
    public void UnCuerpoConMultiplicadorDeAguaYRotacionPropios_LosConservaAlGuardarYCargar()
    {
        const string json = """
            { "Version": 1, "Bodies": [
              {
                "Code": "Estrella", "Radius": 100000, "Gravity": 100,
                "RotationPeriod": 3600.0,
                "WaterImpactMultiplier": 2.5,
                "InitialRotation": 0.7
              }
            ] }
            """;

        var original = SolarSystemLoader.FromJson(json);
        Assert.Equal(2.5, original.Root.WaterImpactMultiplier, 9);
        Assert.Equal(0.7, original.Root.InitialRotation, 9);

        var loaded = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(original));
        Assert.Equal(2.5, loaded.Root.WaterImpactMultiplier, 9);
        Assert.Equal(0.7, loaded.Root.InitialRotation, 9);

        // Una segunda vuelta tampoco los borra.
        var again = SolarSystemLoader.FromJson(SolarSystemLoader.ToJson(loaded));
        Assert.Equal(2.5, again.Root.WaterImpactMultiplier, 9);
        Assert.Equal(0.7, again.Root.InitialRotation, 9);
    }

    /// <summary>
    /// Un archivo escrito antes de que los campos existieran no los trae y se lee
    /// sin excepcion: los dos quedan valiendo el defecto del modelo, no un cero
    /// silencioso.
    /// </summary>
    [Fact]
    public void UnCuerpoSinLosCamposDeAguaYRotacion_SeLeeConLosDefectosDelModelo()
    {
        var sun = SolarSystemLoader.FromJson(TwoBodies).Root;

        Assert.Equal(CelestialBody.DefaultWaterImpactMultiplier, sun.WaterImpactMultiplier, 9);
        Assert.Equal(3.0, sun.WaterImpactMultiplier, 9);
        Assert.Equal(CelestialBody.DefaultInitialRotation, sun.InitialRotation, 9);
        Assert.Equal(0.0, sun.InitialRotation, 9);
    }

    /// <summary>
    /// Los dos campos son aditivos, como el del paracaidas y el de la esfera de
    /// influencia: un cuerpo en el defecto del modelo se escribe omitido, asi que
    /// el sistema por defecto no engorda el JSON.
    /// </summary>
    [Fact]
    public void ElSistemaPorDefecto_NoEscribeLosCamposDeAguaYRotacion()
    {
        var original = DefaultSolarSystem.Create();

        string json = SolarSystemLoader.ToJson(original);
        Assert.DoesNotContain("WaterImpactMultiplier", json);
        Assert.DoesNotContain("InitialRotation", json);

        var loaded = SolarSystemLoader.FromJson(json);
        Assert.All(loaded.Bodies, body =>
        {
            Assert.Equal(CelestialBody.DefaultWaterImpactMultiplier, body.WaterImpactMultiplier, 9);
            Assert.Equal(CelestialBody.DefaultInitialRotation, body.InitialRotation, 9);
        });
    }

    /// <summary>
    /// El multiplicador de agua que viaja en el archivo llega al vuelo: el mismo
    /// golpe de 40 m/s contra el mar destruye la nave con 1,0 y ameriza con el
    /// defecto de 3,0. El archivo es lo unico que cambia entre los dos casos.
    /// </summary>
    [Fact]
    public void ElMultiplicadorDeAguaCargado_DecideElAmericajeEnVuelo()
    {
        const string conUno = """
            { "Version": 1, "Bodies": [
              { "Code": "Mar", "Radius": 100000, "Gravity": 9.8, "SeaLevel": 700.0,
                "WaterImpactMultiplier": 1.0 }
            ] }
            """;

        const string sinCampo = """
            { "Version": 1, "Bodies": [
              { "Code": "Mar", "Radius": 100000, "Gravity": 9.8, "SeaLevel": 700.0 }
            ] }
            """;

        var fragile = SolarSystemLoader.FromJson(conUno);
        var fragileBody = fragile.Require("Mar");
        var fragileSim = DropFrom(fragile, fragileBody, 82.0);
        var fragileResult = fragileSim.AdvancePhysics(20.0);

        Assert.Equal(1.0, fragileBody.WaterImpactMultiplier, 9);
        Assert.True(
            fragileSim.LastImpactSpeed > fragileSim.CrashSpeed * FlightSimulator.CatastrophicImpactFactor,
            $"el golpe tiene que pasar el umbral del agua con 1,0: {fragileSim.LastImpactSpeed:0.00} m/s");
        Assert.True(fragileResult.Crashed);
        Assert.Equal(FlightMode.Destroyed, fragileSim.Mode);

        var normal = SolarSystemLoader.FromJson(sinCampo);
        var normalBody = normal.Require("Mar");
        var normalSim = DropFrom(normal, normalBody, 82.0);
        var normalResult = normalSim.AdvancePhysics(20.0);

        Assert.Equal(CelestialBody.DefaultWaterImpactMultiplier, normalBody.WaterImpactMultiplier, 9);
        Assert.Equal(fragileSim.LastImpactSpeed, normalSim.LastImpactSpeed, 6);
        Assert.False(normalResult.Crashed);
        Assert.True(normalResult.Splashed);
        Assert.Equal(FlightMode.Splashed, normalSim.Mode);
    }

    [Fact]
    public void ElSistemaCargado_SePuedeVolar()
    {
        var system = SolarSystemLoader.FromJson(TwoBodies);
        var rock = system.Require("Rock");

        double radius = rock.Radius + 500;
        double circular = rock.CircularVelocityAt(radius);

        var orbit = Orbital.ConicOrbit.Circular(radius, rock.Mass);

        Assert.True(circular > 0);
        Assert.Equal(radius, orbit.SemiMajorAxis, 3);
        Assert.Equal(0.0, orbit.Eccentricity, 9);
    }

    // ---------------------------------------------------------------------
    // Prueba reflexiva del cargador (TODO 244).
    //
    // Cada campo de datos del cuerpo se persiste a mano: su propiedad en
    // BodyFile, su escritura en FromSystem y su lectura en FromFile. Un campo
    // nuevo que se olvide de una de las tres puntas se pierde en silencio, y ya
    // paso con el paracaidas, la esfera de influencia, el agua y la rotacion.
    // Esta prueba recorre el modelo y el archivo por reflexion, y ademas mueve
    // cada campo con un valor distinto para comprobar que viaja de verdad en
    // las dos direcciones.
    // ---------------------------------------------------------------------

    /// <summary>
    /// Campo del modelo (con "Atmosphere." para lo que vive dentro de la
    /// atmosfera) y campo del archivo que lo guarda. Una entrada de mas o de
    /// menos hace fallar la prueba: la lista es el contrato entre las dos
    /// puntas.
    /// </summary>
    private static readonly Dictionary<string, string> CamposPersistidos = new(StringComparer.Ordinal)
    {
        ["CodeName"] = "Code",
        ["DisplayName"] = "DisplayName",
        ["Radius"] = "Radius",
        ["SurfaceGravity"] = "Gravity",
        ["SphereOfInfluenceMultiplier"] = "SphereOfInfluenceMultiplier",
        ["MaxTerrainHeight"] = "MaxTerrainHeight",
        ["SeaLevel"] = "SeaLevel",
        ["RotationPeriod"] = "RotationPeriod",
        ["InitialRotation"] = "InitialRotation",
        ["WaterImpactMultiplier"] = "WaterImpactMultiplier",
        ["MapColor"] = "Color",
        ["TimewarpHeight"] = "TimewarpHeight",
        ["Atmosphere"] = "Atmosphere",
        ["Atmosphere.Height"] = "Atmosphere.Height",
        ["Atmosphere.SurfaceDensity"] = "Atmosphere.Density",
        ["Atmosphere.Curve"] = "Atmosphere.Curve",
        ["Atmosphere.ParachuteMultiplier"] = "Atmosphere.ParachuteMultiplier",
        ["Atmosphere.UpperAtmosphere"] = "Atmosphere.UpperAtmosphere",
        ["Atmosphere.ShockwaveIntensity"] = "Atmosphere.ShockwaveIntensity",
        ["Atmosphere.MinHeatingVelocityMultiplier"] = "Atmosphere.MinHeatingVelocityMultiplier",
    };

    /// <summary>
    /// Campos publicos del modelo que a proposito no viajan al archivo. Cada uno
    /// lleva su motivo: si no esta aca y tampoco en <see cref="CamposPersistidos"/>,
    /// la prueba falla y lo nombra.
    /// </summary>
    private static readonly Dictionary<string, string> CamposSinSitioEnElArchivo = new(StringComparer.Ordinal)
    {
        ["Mass"] = "derivado del constructor: g * r^2, sale de Radius y SurfaceGravity",
        ["SphereOfInfluence"] = "derivado: lo calcula SolarSystem.Seal con la orbita y el multiplicador",
        ["HasWater"] = "derivado: SeaLevel is not null",
        ["HasAtmosphere"] = "derivado: Atmosphere is not null",
        ["AtmosphereHeight"] = "derivado: Atmosphere?.Height",
        ["TimewarpRadiusAscend"] = "derivado: Radius mas la altura de warp redondeada",
        ["TimewarpRadiusDescend"] = "derivado: el mayor entre warp, terreno y atmosfera",
        ["Parent"] = "navegacion: el archivo guarda el codigo del padre en BodyFile.Parent",
        ["Orbit"] = "navegacion: el archivo lo guarda desarmado en SemiMajorAxis, Eccentricity, ArgumentOfPeriapsis y Direction",
    };

    /// <summary>
    /// Campos del archivo que no tienen par directo en el modelo porque guardan
    /// la jerarquia y la orbita desarmadas. Se comprueban aparte, con una orbita
    /// real y en las dos direcciones (ver <see cref="RevisarNavegacion"/>).
    /// </summary>
    private static readonly string[] CamposDeNavegacionDelArchivo =
    {
        "Parent",
        "SemiMajorAxis",
        "Eccentricity",
        "ArgumentOfPeriapsis",
        "Direction",
    };

    /// <summary>
    /// TODO 244: ningun campo de datos del cuerpo puede quedar sin sitio en el
    /// archivo, y ninguno del archivo puede quedar sin escribir en FromSystem o
    /// sin leer en FromFile. El mensaje nombra cada campo que se separo.
    /// </summary>
    [Fact]
    public void TodoCampoDeDatosDelCuerpo_TieneSitioEnElArchivoYViajaEnLasDosDirecciones()
    {
        List<string> delModelo = CamposDelModelo();
        List<string> delArchivo = CamposDelArchivo();
        var fallos = new List<string>();

        RevisarCamposDelModelo(delModelo, fallos);
        RevisarCamposDelArchivo(delArchivo, fallos);
        RevisarEscrituraYLectura(fallos);
        RevisarNavegacion(fallos);

        Assert.True(
            fallos.Count == 0,
            "El cargador y el modelo se separaron en estos campos:" + Environment.NewLine +
            string.Join(Environment.NewLine, fallos.Select(fallo => "  - " + fallo)));
    }

    /// <summary>
    /// Propiedades publicas de instancia de <see cref="CelestialBody"/> y de
    /// <see cref="AtmosphereModel"/>, con el prefijo "Atmosphere." para las de
    /// la atmosfera.
    /// </summary>
    private static List<string> CamposDelModelo()
    {
        var campos = PropiedadesDe(typeof(CelestialBody));
        campos.AddRange(PropiedadesDe(typeof(AtmosphereModel)).Select(nombre => "Atmosphere." + nombre));
        return campos;
    }

    /// <summary>
    /// Propiedades publicas de instancia de <see cref="BodyFile"/> y de
    /// <see cref="AtmosphereFile"/>, con el mismo prefijo.
    /// </summary>
    private static List<string> CamposDelArchivo()
    {
        var campos = PropiedadesDe(typeof(BodyFile));
        campos.AddRange(PropiedadesDe(typeof(AtmosphereFile)).Select(nombre => "Atmosphere." + nombre));
        return campos;
    }

    private static List<string> PropiedadesDe(Type tipo)
        => tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(propiedad => propiedad.Name)
            .ToList();

    private static void RevisarCamposDelModelo(List<string> delModelo, List<string> fallos)
    {
        foreach (string campo in delModelo)
        {
            if (CamposPersistidos.ContainsKey(campo) || CamposSinSitioEnElArchivo.ContainsKey(campo))
            {
                continue;
            }

            fallos.Add(
                $"El modelo tiene '{campo}' y el archivo no tiene sitio para el: " +
                "agreguelo a BodyFile/AtmosphereFile con su escritura en FromSystem y su lectura en FromFile, " +
                "o documente en CamposSinSitioEnElArchivo por que no se persiste.");
        }

        foreach (string campo in CamposPersistidos.Keys)
        {
            if (!delModelo.Contains(campo))
            {
                fallos.Add($"CamposPersistidos nombra '{campo}', que ya no es una propiedad del modelo: quite la linea.");
            }
        }

        foreach (string campo in CamposSinSitioEnElArchivo.Keys)
        {
            if (!delModelo.Contains(campo))
            {
                fallos.Add($"CamposSinSitioEnElArchivo nombra '{campo}', que ya no es una propiedad del modelo: quite la linea.");
            }

            if (CamposPersistidos.ContainsKey(campo))
            {
                fallos.Add($"'{campo}' esta en las dos listas: se persiste o no se persiste, pero no las dos.");
            }
        }
    }

    private static void RevisarCamposDelArchivo(List<string> delArchivo, List<string> fallos)
    {
        var vigilados = new HashSet<string>(CamposPersistidos.Values, StringComparer.Ordinal);
        vigilados.UnionWith(CamposDeNavegacionDelArchivo);

        foreach (string campo in delArchivo)
        {
            if (vigilados.Contains(campo))
            {
                continue;
            }

            fallos.Add(
                $"El archivo tiene '{campo}' y la prueba no lo vigila: " +
                "agreguelo a CamposPersistidos (si el modelo lo tiene) o a CamposDeNavegacionDelArchivo " +
                "(si es del padre o de la orbita).");
        }

        foreach (string campo in vigilados)
        {
            if (!delArchivo.Contains(campo))
            {
                fallos.Add($"La prueba vigila '{campo}' y el archivo no lo tiene: quite la linea.");
            }
        }
    }

    private static void RevisarEscrituraYLectura(List<string> fallos)
    {
        foreach ((string campoModelo, string campoArchivo) in CamposPersistidos)
        {
            try
            {
                RevisarIda(campoModelo, campoArchivo, fallos);
                RevisarVuelta(campoModelo, campoArchivo, fallos);
            }
            catch (Exception error)
            {
                fallos.Add(
                    $"'{campoModelo}' no se pudo comprobar " +
                    $"({error.GetType().Name}: {error.Message}).");
            }
        }
    }

    /// <summary>
    /// FromSystem: se mueve el campo en el modelo y el archivo tiene que cambiar.
    /// </summary>
    private static void RevisarIda(string campoModelo, string campoArchivo, List<string> fallos)
    {
        // CodeName, Radius y SurfaceGravity solo se fijan en el constructor: el
        // cuerpo de la sonda se construye distinto en vez de asignar despues.
        bool vieneDelConstructor = campoModelo is "CodeName" or "Radius" or "SurfaceGravity";

        SolarSystem baseSistema = SistemaDeSonda();
        SolarSystem sondaSistema = SistemaDeSonda(vieneDelConstructor ? campoModelo : null);

        CelestialBody baseCuerpo = baseSistema.Bodies[1];
        CelestialBody sondaCuerpo = sondaSistema.Bodies[1];

        object? valorBase = Leer(baseCuerpo, campoModelo);

        if (!vieneDelConstructor)
        {
            Escribir(sondaCuerpo, campoModelo, ValorDistinto(valorBase, TipoDe(sondaCuerpo, campoModelo)));
        }

        object? valorSonda = Leer(sondaCuerpo, campoModelo);
        object? archivoBase = Leer(SolarSystemLoader.FromSystem(baseSistema).Bodies[1], campoArchivo);
        object? archivoSonda = Leer(SolarSystemLoader.FromSystem(sondaSistema).Bodies[1], campoArchivo);

        if (Equals(archivoBase, archivoSonda))
        {
            fallos.Add(
                $"FromSystem no escribe '{campoModelo}': el archivo '{campoArchivo}' sigue en " +
                $"{Mostrar(archivoBase)} aunque el modelo pasa de {Mostrar(valorBase)} a {Mostrar(valorSonda)}.");
        }
    }

    /// <summary>
    /// FromFile: se mueve el campo en el archivo y el modelo tiene que cambiar.
    /// </summary>
    private static void RevisarVuelta(string campoModelo, string campoArchivo, List<string> fallos)
    {
        SolarSystemFile baseArchivo = SolarSystemLoader.FromSystem(SistemaDeSonda());
        object? valorBase = Leer(SolarSystemLoader.FromFile(baseArchivo).Bodies[1], campoModelo);

        SolarSystemFile sondaArchivo = SolarSystemLoader.FromSystem(SistemaDeSonda());
        BodyFile sondaEntrada = sondaArchivo.Bodies[1];

        object? archivoBase = Leer(sondaEntrada, campoArchivo);
        Escribir(sondaEntrada, campoArchivo, ValorDistinto(archivoBase, TipoDe(sondaEntrada, campoArchivo)));
        object? archivoSonda = Leer(sondaEntrada, campoArchivo);

        object? valorSonda = Leer(SolarSystemLoader.FromFile(sondaArchivo).Bodies[1], campoModelo);

        if (Equals(valorBase, valorSonda))
        {
            fallos.Add(
                $"FromFile no lee '{campoArchivo}': el modelo '{campoModelo}' sigue en " +
                $"{Mostrar(valorBase)} aunque el archivo pasa de {Mostrar(archivoBase)} a {Mostrar(archivoSonda)}.");
        }
    }

    /// <summary>
    /// El archivo guarda el padre y la orbita desarmados, asi que estos cinco
    /// campos no tienen par directo en el modelo. Se comprueban con una orbita
    /// real, escritura y lectura.
    /// </summary>
    private static void RevisarNavegacion(List<string> fallos)
    {
        SolarSystem sistema = SistemaDeSonda();
        ConicOrbit orbita = sistema.Bodies[1].Orbit!;
        BodyFile escrito = SolarSystemLoader.FromSystem(sistema).Bodies[1];

        if (escrito.Parent != "Sun")
        {
            fallos.Add($"FromSystem no escribe 'Parent': guardo '{escrito.Parent}' en vez de 'Sun'.");
        }

        if (System.Math.Abs(escrito.SemiMajorAxis - orbita.SemiMajorAxis) > 1e-6)
        {
            fallos.Add(
                $"FromSystem no escribe 'SemiMajorAxis': guardo {escrito.SemiMajorAxis} " +
                $"en vez de {orbita.SemiMajorAxis}.");
        }

        if (System.Math.Abs(escrito.Eccentricity - orbita.Eccentricity) > 1e-9)
        {
            fallos.Add(
                $"FromSystem no escribe 'Eccentricity': guardo {escrito.Eccentricity} " +
                $"en vez de {orbita.Eccentricity}.");
        }

        double grados = orbita.ArgumentOfPeriapsis * 180.0 / System.Math.PI;
        if (System.Math.Abs(escrito.ArgumentOfPeriapsis - grados) > 1e-9)
        {
            fallos.Add(
                $"FromSystem no escribe 'ArgumentOfPeriapsis': guardo {escrito.ArgumentOfPeriapsis} " +
                $"en vez de {grados}.");
        }

        if (escrito.Direction != orbita.Direction)
        {
            fallos.Add(
                $"FromSystem no escribe 'Direction': guardo {escrito.Direction} " +
                $"en vez de {orbita.Direction}.");
        }

        SolarSystemFile leido = SolarSystemLoader.FromSystem(SistemaDeSonda());
        BodyFile entrada = leido.Bodies[1];
        entrada.SemiMajorAxis = 1_500_000;
        entrada.Eccentricity = 0.35;
        entrada.ArgumentOfPeriapsis = 45;
        entrada.Direction = -1;

        CelestialBody cargado = SolarSystemLoader.FromFile(leido).Bodies[1];
        ConicOrbit vuelta = cargado.Orbit!;

        if (cargado.Parent?.CodeName != "Sun")
        {
            fallos.Add($"FromFile no lee 'Parent': el cuerpo quedo colgado de '{cargado.Parent?.CodeName}'.");
        }

        if (System.Math.Abs(vuelta.SemiMajorAxis - 1_500_000) > 1e-6)
        {
            fallos.Add($"FromFile no lee 'SemiMajorAxis': el modelo quedo en {vuelta.SemiMajorAxis}.");
        }

        if (System.Math.Abs(vuelta.Eccentricity - 0.35) > 1e-9)
        {
            fallos.Add($"FromFile no lee 'Eccentricity': el modelo quedo en {vuelta.Eccentricity}.");
        }

        double radianes = 45 * System.Math.PI / 180.0;
        if (System.Math.Abs(vuelta.ArgumentOfPeriapsis - radianes) > 1e-9)
        {
            fallos.Add($"FromFile no lee 'ArgumentOfPeriapsis': el modelo quedo en {vuelta.ArgumentOfPeriapsis}.");
        }

        if (vuelta.Direction != -1)
        {
            fallos.Add($"FromFile no lee 'Direction': el modelo quedo en {vuelta.Direction}.");
        }
    }

    /// <summary>
    /// Sistema de dos cuerpos con todos los campos en valores que no son el
    /// defecto del modelo, para que una sonda distinta se note en el archivo.
    /// <paramref name="variacionDelConstructor"/> cambia un campo que solo se
    /// puede fijar al construir el cuerpo.
    /// </summary>
    private static SolarSystem SistemaDeSonda(string? variacionDelConstructor = null)
    {
        var system = new SolarSystem { Name = "Sonda" };

        CelestialBody sun = system.Add("Sun", 120_000, 90);
        sun.DisplayName = "Sonda Estrella";
        sun.TimewarpHeight = 40_000;
        sun.RotationPeriod = 900;
        sun.MaxTerrainHeight = 3_500;
        sun.SphereOfInfluenceMultiplier = 4;
        sun.MapColor = (0.25f, 0.5f, 0.75f);

        string codigo = variacionDelConstructor == "CodeName" ? "RockDos" : "Rock";
        double radio = variacionDelConstructor == "Radius" ? 7_000 : 6_000;
        double gravedad = variacionDelConstructor == "SurfaceGravity" ? 4 : 3;

        CelestialBody rock = system.Add(codigo, radio, gravedad);
        rock.DisplayName = "Sonda Roca";
        rock.TimewarpHeight = 32_000;
        rock.RotationPeriod = 7_200;
        rock.MaxTerrainHeight = 640;
        rock.SeaLevel = 150;
        rock.SphereOfInfluenceMultiplier = 2;
        rock.MapColor = (0.75f, 0.25f, 0.5f);
        rock.Parent = sun;
        rock.Orbit = ConicOrbit.FromElements(900_000, 0.2, 0.4, trueAnomaly: 0.0, sun.Mass, direction: 1);
        rock.Atmosphere = new AtmosphereModel
        {
            Height = 12_000,
            SurfaceDensity = 0.009,
            Curve = 9,
            ParachuteMultiplier = 1.7,
            UpperAtmosphere = 0.2,
            ShockwaveIntensity = 2.5,
            MinHeatingVelocityMultiplier = 1.4,
        };

        system.Seal();
        return system;
    }

    /// <summary>
    /// Valor distinto del actual y valido para la clase del campo, para notar si
    /// el archivo lo ignora.
    /// </summary>
    private static object? ValorDistinto(object? actual, Type tipo)
    {
        if (tipo == typeof(double))
        {
            double numero = actual is double valor ? valor : 0.0;
            return System.Math.Abs(numero) < 1e-9 ? 3.5 : numero * 2 + 1;
        }

        if (tipo == typeof(float))
        {
            float numero = actual is float valor ? valor : 0f;
            return System.Math.Abs(numero) < 1e-9f ? 0.5f : numero / 2;
        }

        if (tipo == typeof(int))
        {
            int numero = actual is int valor ? valor : 0;
            return numero == 0 ? 1 : -numero;
        }

        if (tipo == typeof(string))
        {
            string texto = actual as string ?? string.Empty;

            // Un color tiene que seguir siendo un "#RRGGBB" valido: si el lector
            // no lo entiende devuelve gris y la sonda se confunde con el respaldo.
            return texto.Length == 7 && texto[0] == '#'
                ? "#" + (texto[1] == 'F' ? "0" : "1") + texto[2..]
                : texto + "X";
        }

        if (Nullable.GetUnderlyingType(tipo) is Type interno)
        {
            // Un nullable ausente no se sondea con el defecto del tipo: el modelo
            // respalda el nulo con ese mismo valor (InitialRotation cae en 0.0),
            // y "el lector no leyo" quedaria indistinguible de "leyo el defecto".
            return actual is null ? ValorDistinto(null, interno) : null;
        }

        if (tipo.IsValueType)
        {
            return Activator.CreateInstance(tipo);
        }

        return actual is null ? Activator.CreateInstance(tipo) : null;
    }

    private static object? Leer(object raiz, string ruta)
    {
        object? actual = raiz;

        foreach (string tramo in ruta.Split('.'))
        {
            if (actual is null)
            {
                return null;
            }

            actual = Propiedad(actual.GetType(), tramo).GetValue(actual);
        }

        return actual;
    }

    private static void Escribir(object raiz, string ruta, object? valor)
    {
        string[] tramos = ruta.Split('.');
        object actual = raiz;

        for (int i = 0; i < tramos.Length - 1; i++)
        {
            actual = Propiedad(actual.GetType(), tramos[i]).GetValue(actual)
                ?? throw new InvalidOperationException($"'{tramos[i]}' esta en null en la ruta '{ruta}'.");
        }

        PropertyInfo propiedad = Propiedad(actual.GetType(), tramos[^1]);

        if (propiedad.SetMethod is null)
        {
            throw new InvalidOperationException($"'{ruta}' no tiene setter: la sonda tiene que cambiar el constructor.");
        }

        propiedad.SetValue(actual, valor);
    }

    private static Type TipoDe(object raiz, string ruta)
    {
        Type tipo = raiz.GetType();

        foreach (string tramo in ruta.Split('.'))
        {
            tipo = Propiedad(tipo, tramo).PropertyType;
        }

        return tipo;
    }

    private static PropertyInfo Propiedad(Type tipo, string nombre)
        => tipo.GetProperty(nombre, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"'{nombre}' no es una propiedad publica de {tipo.Name}.");

    private static string Mostrar(object? valor) => valor switch
    {
        null => "null",
        double numero => numero.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
        _ => valor.ToString() ?? "null",
    };
}
