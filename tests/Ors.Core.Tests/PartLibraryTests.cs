using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que una biblioteca de piezas se pueda definir en un archivo y que
/// vuelva al juego sin perder campos, y que los archivos invalidos den errores
/// claros en lugar de piezas rotas.
/// </summary>
public class PartLibraryTests
{
    [Fact]
    public void IdaYVuelta_ConservaTodosLosCampos()
    {
        var original = new PartLibrary(new[]
        {
            new PartDefinition
            {
                Id = "engine_probe",
                DisplayName = "Motor de prueba",
                Category = PartCategory.Engine,
                Width = 2.5,
                Height = 3.5,
                DryMass = 1.25,
                FuelCapacity = 0.5,
                Thrust = 42.5,
                Isp = 330,
                HasGimbal = true,
                GimbalRange = 0.05,
                HeatTolerance = 1750,
                SeparationImpulse = 1.5,
                CrashTolerance = 15,
                PowerGeneration = 0.25,
                PowerConsumption = 0.125,
                CrewCapacity = 2,
                ParachuteArea = 3.5,
            },
            new PartDefinition
            {
                Id = "strut_probe",
                DisplayName = "Estructura de prueba",
                Category = PartCategory.Structural,
            },
        });

        string path = Path.Combine(Path.GetTempPath(), $"ors-piezas-{Guid.NewGuid():N}.json");

        try
        {
            PartLibraryLoader.Save(original, path);
            var loaded = PartLibraryLoader.LoadFile(path);

            Assert.Equal(original.All.Count, loaded.All.Count);

            // PartDefinition es un record: la igualdad cubre todos los campos,
            // asi que esto detecta cualquier campo que se pierda al serializar.
            for (int i = 0; i < original.All.Count; i++)
            {
                Assert.Equal(original.All[i], loaded.All[i]);
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void CatalogoPorDefecto_SobreviveLaIdaYVuelta()
    {
        var file = PartLibraryLoader.FromLibrary(PartCatalog.Default);

        Assert.Equal(PartLibraryLoader.CurrentVersion, file.Version);
        Assert.Equal(PartCatalog.All.Count, file.Parts.Count);

        var loaded = PartLibraryLoader.FromJson(PartLibraryLoader.ToJson(file));

        Assert.Equal(PartCatalog.All.Count, loaded.All.Count);
        Assert.Equal(PartCatalog.All.Select(p => p.Id), loaded.All.Select(p => p.Id));

        foreach (PartDefinition original in PartCatalog.All)
        {
            PartDefinition? copy = loaded.Find(original.Id);

            Assert.NotNull(copy);
            Assert.Equal(original.Thrust, copy!.Thrust, 9);
            Assert.Equal(original.Isp, copy.Isp, 9);
            Assert.Equal(original, copy);
        }
    }

    [Fact]
    public void CatalogoPorDefecto_ExponeElMotorHawk()
    {
        Assert.Equal(PartCatalog.All.Count, PartCatalog.Default.All.Count);
        Assert.Equal(
            PartCatalog.ByCategory(PartCategory.Engine).Select(p => p.Id),
            PartCatalog.Default.ByCategory(PartCategory.Engine).Select(p => p.Id));

        PartDefinition? hawk = PartCatalog.Default.Find("engine_hawk");

        Assert.NotNull(hawk);
        Assert.Equal(PartCatalog.Require("engine_hawk"), hawk);
    }

    [Fact]
    public void Buscar_NoDistingueMayusculas()
    {
        var library = new PartLibrary(new[]
        {
            new PartDefinition { Id = "Tanque_Especial", DisplayName = "Tanque" },
        });

        Assert.Equal("Tanque_Especial", library.Find("tanque_especial")!.Id);
        Assert.Equal("Tanque_Especial", library.Find("TANQUE_ESPECIAL")!.Id);
        Assert.Null(library.Find("no_existe"));
        Assert.Throws<KeyNotFoundException>(() => library.Require("no_existe"));
    }

    [Fact]
    public void IdDuplicado_SeRechaza()
    {
        var duplicated = new[]
        {
            new PartDefinition { Id = "dup", DisplayName = "Uno" },
            new PartDefinition { Id = "DUP", DisplayName = "Dos" },
        };

        var error = Assert.Throws<PartLibraryException>(() => new PartLibrary(duplicated));
        Assert.Contains("duplicado", error.Message);

        const string json = """
            { "Version": 1, "Parts": [
              { "Id": "dup", "DisplayName": "Uno" },
              { "Id": "dup", "DisplayName": "Dos" }
            ] }
            """;

        var loadError = Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson(json));
        Assert.Contains("duplicado", loadError.Message);
    }

    [Fact]
    public void EstructuraDelArchivoInvalida_SeRechaza()
    {
        var emptyParts = Assert.Throws<PartLibraryException>(
            () => PartLibraryLoader.FromJson("""{ "Version": 1, "Parts": [] }"""));
        Assert.Contains("no tiene piezas", emptyParts.Message);

        var nullParts = Assert.Throws<PartLibraryException>(
            () => PartLibraryLoader.FromJson("""{ "Version": 1, "Parts": null }"""));
        Assert.Contains("no tiene piezas", nullParts.Message);

        var nullEntry = Assert.Throws<PartLibraryException>(
            () => PartLibraryLoader.FromJson("""{ "Version": 1, "Parts": [ null ] }"""));
        Assert.Contains("vacia", nullEntry.Message);
    }

    [Fact]
    public void IdVacio_SeRechaza()
    {
        var error = Assert.Throws<PartLibraryException>(
            () => PartLibraryLoader.FromJson("""{ "Version": 1, "Parts": [ { "Id": "  " } ] }"""));

        Assert.Contains("sin id", error.Message);
    }

    [Theory]
    [InlineData("""{ "Id": "p", "Width": 0 }""", "dimensiones")]
    [InlineData("""{ "Id": "p", "Height": -1 }""", "dimensiones")]
    [InlineData("""{ "Id": "p", "DryMass": -0.1 }""", "masa seca")]
    [InlineData("""{ "Id": "p", "FuelCapacity": -1 }""", "combustible")]
    [InlineData("""{ "Id": "p", "Thrust": 10 }""", "ISP")]
    public void PiezaConValoresInvalidos_SeRechaza(string part, string expected)
    {
        string json = $$"""{ "Version": 1, "Parts": [ {{part}} ] }""";

        var error = Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson(json));

        Assert.Contains(expected, error.Message);
    }

    [Fact]
    public void PiezaConValoresNoFinitos_SeRechaza()
    {
        // NaN no es JSON valido, asi que estos valores entran por FromFile y no
        // por FromJson. La comparacion !(x > 0) rechaza NaN y -infinito, pero
        // +infinito la satisface: un ancho infinito pasaba la validacion entera.
        // La finitud se mira en todos los campos numericos, no solo en las
        // dimensiones.
        var fields = new (string Phrase, Action<PartFile, double> Assign)[]
        {
            ("el ancho", (part, value) => part.Width = value),
            ("el alto", (part, value) => part.Height = value),
            ("la masa seca", (part, value) => part.DryMass = value),
            ("la capacidad de combustible", (part, value) => part.FuelCapacity = value),
            ("el empuje", (part, value) => part.Thrust = value),
            ("el ISP", (part, value) => part.Isp = value),
            ("el rango de vectorizacion", (part, value) => part.GimbalRange = value),
            ("la tolerancia termica", (part, value) => part.HeatTolerance = value),
            ("el impulso de separacion", (part, value) => part.SeparationImpulse = value),
            ("la tolerancia de impacto", (part, value) => part.CrashTolerance = value),
            ("el almacenamiento de energia", (part, value) => part.PowerStorage = value),
            ("la generacion de energia", (part, value) => part.PowerGeneration = value),
            ("el consumo de energia", (part, value) => part.PowerConsumption = value),
            ("el area de paracaidas", (part, value) => part.ParachuteArea = value),
            ("la duracion de combustion", (part, value) => part.BurnSeconds = value),
        };

        // El +infinito va primero: es el caso que !(x > 0) dejaba pasar, asi
        // que si la guarda desaparece el rojo lo nombra sin rodeos.
        double[] nonFinite = { double.PositiveInfinity, double.NaN, double.NegativeInfinity };

        foreach ((string phrase, Action<PartFile, double> assign) in fields)
        {
            foreach (double value in nonFinite)
            {
                var part = new PartFile { Id = "p" };
                assign(part, value);

                var file = new PartLibraryFile
                {
                    Parts = new List<PartFile> { part },
                };

                var error = Assert.Throws<PartLibraryException>(
                    () => PartLibraryLoader.FromFile(file));

                Assert.Contains($"no finito en {phrase}", error.Message);
                // El mensaje nombra la pieza: sin el id, un archivo largo no
                // dice cual de todas falla.
                Assert.Contains("'p'", error.Message);
            }
        }
    }

    [Fact]
    public void JsonInvalidoOArchivoVacio_SeRechaza()
    {
        var broken = Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson("{ roto"));
        Assert.Contains("JSON", broken.Message);

        // "null" es JSON valido pero no describe ninguna biblioteca.
        var empty = Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson("null"));
        Assert.Contains("vacio", empty.Message);
    }

    [Fact]
    public void VersionNoSoportada_SeRechaza()
    {
        var error = Assert.Throws<PartLibraryException>(
            () => PartLibraryLoader.FromJson("""{ "Version": 9, "Parts": [ { "Id": "p" } ] }"""));

        Assert.Contains("no soportada", error.Message);
        Assert.Contains("9", error.Message);
    }
}
