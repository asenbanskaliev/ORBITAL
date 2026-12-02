using System.Reflection;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Item 721: el idioma activo de la tabla es un estático compartido por todo el
/// proceso y seis archivos de prueba lo leen o lo fijan. Mientras corrían en
/// colecciones distintas, una prueba podía fijar el español en medio de una
/// lectura en inglés: la primera corrida de la puerta del 714 salió roja en
/// <c>LocalizationTests.cs:257</c> y el mismo binario dio verde tres veces
/// seguidas.
///
/// La colección <c>TextosLocalizados</c> existe desde el item 450 y corre sola,
/// pero dos escritores se habían quedado afuera. Esta guarda mira la fuente y el
/// ensamblado, así que un archivo nuevo que toque el idioma sin entrar en la
/// colección cae acá y no en una corrida de suerte.
/// </summary>
public class ColeccionDeTextosLocalizadosTests
{
    /// <summary>Nombre de la colección, tal como lo declara su definición.</summary>
    private const string Coleccion = "TextosLocalizados";

    /// <summary>
    /// Las agujas se arman por concatenación a propósito: escritas enteras, este
    /// archivo se acusaría a sí mismo de tocar el idioma.
    /// </summary>
    private static readonly string[] Agujas =
    {
        "Localization." + "SetLanguage",
        "Localization." + "Current",
    };

    /// <summary>
    /// Todo archivo de prueba que nombre el estático tiene que declarar la misma
    /// colección. La lista de archivos va escrita a mano para que la guarda no se
    /// apague sola el día que el último deje de tocar el idioma: quien agregue un
    /// lector o un escritor nuevo lo agrega acá y en la colección, y si se olvida
    /// de lo segundo, la prueba cae.
    /// </summary>
    [Fact]
    public void NingunArchivoDePrueba_TocaElIdiomaActivoFueraDeLaColeccion()
    {
        string[] archivos = ArchivosQueTocanElIdioma();

        Assert.Equal(
            new[]
            {
                "ChallengeTests.cs",
                "ClavesUsadasEnElJuegoTests.cs",
                "KeyBindingsTests.cs",
                "LocalizationTests.cs",
                "TelemetryEventTests.cs",
                "TextosConUnSoloDuenoTests.cs",
            },
            archivos);

        foreach (string archivo in archivos)
        {
            string fuente = File.ReadAllText(Ruta(archivo));
            Assert.Contains($"[Collection(\"{Coleccion}\")]", fuente, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// La definición de la colección tiene que correr sola y cada clase que toca
    /// el idioma tiene que estar adentro. La primera mitad impide que la colección
    /// se vuelva paralela; la segunda, que una clase se escape con otro nombre o
    /// sin atributo. El texto del atributo no alcanza: xunit lee el ensamblado, y
    /// por eso la segunda mitad mira la clase y no el archivo.
    /// </summary>
    [Fact]
    public void LaColeccionDeTextosLocalizados_CorreSolaYContieneATodosSusEscritores()
    {
        CollectionDefinitionAttribute? definicion = typeof(TextosLocalizadosCollection)
            .GetCustomAttribute<CollectionDefinitionAttribute>();

        Assert.True(definicion is not null, "falta la definición de la colección TextosLocalizados");
        Assert.True(
            definicion!.DisableParallelization,
            "TextosLocalizados tiene que correr sola: en paralelo con otra colección, " +
            "una prueba cambia el idioma activo en medio de una lectura");
        Assert.Equal(Coleccion, NombreDeLaColeccion(typeof(TextosLocalizadosCollection)));

        foreach (string archivo in ArchivosQueTocanElIdioma())
        {
            string nombre = Path.GetFileNameWithoutExtension(archivo);
            Type? clase = typeof(LocalizationTests).Assembly.GetType($"Ors.Core.Tests.{nombre}");

            Assert.True(clase is not null, $"no se encontró la clase de {archivo} en el ensamblado");

            string? nombreColeccion = NombreDeLaColeccion(clase!);
            Assert.True(
                nombreColeccion is not null,
                $"{nombre} toca el idioma activo y no declara [Collection(\"{Coleccion}\")]");
            Assert.Equal(Coleccion, nombreColeccion);
        }
    }

    /// <summary>
    /// Nombre que declara el atributo de colección de una clase, o <c>null</c> si
    /// no declara ninguno. Se lee del argumento del constructor porque xunit 2.9
    /// no expone el nombre como propiedad pública: es el mismo dato que lee el
    /// runner.
    /// </summary>
    private static string? NombreDeLaColeccion(Type clase) =>
        clase.GetCustomAttributesData()
            .Where(dato => dato.AttributeType == typeof(CollectionAttribute)
                           || dato.AttributeType == typeof(CollectionDefinitionAttribute))
            .Select(dato => dato.ConstructorArguments[0].Value as string)
            .FirstOrDefault();

    /// <summary>Archivos de prueba que nombran el estático, ordenados.</summary>
    private static string[] ArchivosQueTocanElIdioma()
    {
        var encontrados = new List<string>();

        foreach (string archivo in Directory.GetFiles(CarpetaDePruebas(), "*.cs"))
        {
            string fuente = File.ReadAllText(archivo);
            if (Agujas.Any(aguja => fuente.Contains(aguja, StringComparison.Ordinal)))
            {
                encontrados.Add(Path.GetFileName(archivo));
            }
        }

        encontrados.Sort(StringComparer.Ordinal);
        return encontrados.ToArray();
    }

    /// <summary>Carpeta de esta prueba, que es la de todos los archivos vigilados.</summary>
    private static string CarpetaDePruebas() => Path.GetDirectoryName(Ruta("LocalizationTests.cs"))!;

    /// <summary>
    /// Sube desde el binario hasta el archivo pedido, igual que
    /// <c>LocalizationTests</c>: el proyecto de pruebas no copia las fuentes.
    /// </summary>
    private static string Ruta(string archivo)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(carpeta.FullName, "tests", "Ors.Core.Tests", archivo);
            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro tests/Ors.Core.Tests/{archivo} subiendo desde {AppContext.BaseDirectory}");
    }
}
