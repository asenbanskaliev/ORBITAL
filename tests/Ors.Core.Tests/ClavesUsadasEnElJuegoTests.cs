using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ors.Core.Parts;
using Ors.Core.Text;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Item 606 (P1-c), riesgo R29, tarea T-C14-18: las claves que usa la capa de
/// juego se cruzan contra las dos tablas en <c>dotnet test</c>, sin abrir Godot.
///
/// El hueco era medido: <c>LocalizationTests</c> fija familias nombradas y
/// <see cref="TextosConUnSoloDuenoTests"/> los duenos de textos concretos, pero
/// ninguna prueba cruzaba las claves de <c>game/</c> contra la tabla. La unica
/// que las ejercia era la escena, y una clave que solo usa una escena sin Godot
/// quedaba sin vigilar.
///
/// Se mira la fuente y no la pantalla por el mismo motivo que
/// <see cref="GravedadDeContactoTests"/>: <c>Ors.Core.Tests</c> no compila
/// <c>game/</c>, asi que una clave inventada sale igual en pantalla y ninguna
/// medida del nucleo la distingue.
///
/// Lo que se afirma es lo que se puede afirmar sin motor: que toda clave con
/// forma de clave que aparece en <c>game/Scripts/*.cs</c> exista en las dos
/// tablas y se traduzca, y que la derivacion del motivo del aborto tenga un solo
/// dueno. Lo que la escena muestra sigue siendo de la escena.
///
/// Se comparte la coleccion con <see cref="TextosConUnSoloDuenoTests"/> porque
/// cambia el idioma activo de la tabla.
/// </summary>
[Collection("TextosLocalizados")]
public class ClavesUsadasEnElJuegoTests
{
    /// <summary>
    /// Forma de una clave de la tabla: un segmento en minusculas y al menos un
    /// punto con su segmento. Los nombres de archivo de datos
    /// (<c>partida.json</c>, <c>carrera.json</c>) tienen la misma forma y se
    /// apartan por la extension, no por una lista escrita a mano.
    /// </summary>
    private static readonly Regex FormaDeClave = new(
        "\"([a-z][A-Za-z0-9]*(?:\\.[A-Za-z0-9_]+)+)\"", RegexOptions.Compiled);

    /// <summary>
    /// Medido el 01/12/2026 sobre los 37 archivos de <c>game/Scripts</c>: 324
    /// literales distintos con forma de clave, 312 claves y 12 nombres de archivo
    /// de datos. El piso no afirma una cifra del producto: avisa si el extractor
    /// dejo de mirar, que es la unica forma de que esta guarda pase en verde sin
    /// haber leido nada.
    /// </summary>
    private const int ClavesMinimas = 200;

    /// <summary>
    /// Toda clave que el juego escribe como literal existe en las dos tablas y se
    /// traduce en los dos idiomas.
    ///
    /// Una clave ausente no se ve como un error: <c>Localization.Get</c> devuelve
    /// la clave, asi que el jugador lee <c>hud.controls.algo</c> en la franja de
    /// controles. Por eso se exige las dos cosas: que la clave exista y que su
    /// valor no sea la clave misma.
    /// </summary>
    [Fact]
    public void LasClavesQueUsaElJuego_ExistenEnLasDosTablas()
    {
        string[] archivos = Directory
            .GetFiles(RutaDelRepositorio("game", "Scripts"), "*.cs")
            .OrderBy(ruta => ruta, System.StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(archivos);

        var claves = new SortedSet<string>(System.StringComparer.Ordinal);
        var nombresDeDatos = new SortedSet<string>(System.StringComparer.Ordinal);

        foreach (string archivo in archivos)
        {
            foreach (Match coincidencia in FormaDeClave.Matches(File.ReadAllText(archivo)))
            {
                string literal = coincidencia.Groups[1].Value;

                if (literal.EndsWith(".json", System.StringComparison.Ordinal))
                {
                    nombresDeDatos.Add(literal);
                    continue;
                }

                claves.Add(literal);
            }
        }

        Assert.True(
            claves.Count >= ClavesMinimas,
            $"se extrajeron {claves.Count} claves de {archivos.Length} archivos: el extractor dejo de mirar");

        string[] faltantes = claves
            .Where(clave => !Localization.Has(clave))
            .ToArray();

        Assert.True(
            faltantes.Length == 0,
            "el juego usa claves que no estan en las dos tablas: " + string.Join(", ", faltantes));

        var crudas = new System.Collections.Generic.List<string>();

        try
        {
            foreach (Language idioma in new[] { Language.Spanish, Language.English })
            {
                Localization.SetLanguage(idioma);

                foreach (string clave in claves)
                {
                    string texto = Localization.Get(clave);

                    if (string.IsNullOrWhiteSpace(texto) || texto == clave)
                    {
                        crudas.Add($"{idioma}:{clave}");
                    }
                }
            }
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }

        Assert.True(
            crudas.Count == 0,
            "el juego usa claves que se muestran como la clave cruda o vacias: " + string.Join(", ", crudas));

        // La excepcion de los nombres de archivo se gana su lugar: si alguno fuera
        // una clave de la tabla, la exclusion estaria escondiendo una clave usada.
        Assert.All(
            nombresDeDatos,
            nombre => Assert.False(
                Localization.Has(nombre),
                $"{nombre} es una clave de la tabla y no un archivo de datos: la exclusion no puede taparla"));
    }

    /// <summary>
    /// El motivo con el que se rechaza el aborto lo deriva el nucleo
    /// (<see cref="AbortRules.ReasonKey"/>) y lo piden el aviso de vuelo y el HUD.
    /// Dos cosas se afirman aca: que cada motivo tenga su clave en las dos tablas
    /// y que <c>game/</c> no vuelva a armar el prefijo por su cuenta.
    ///
    /// La segunda es la mitad que una tabla no puede dar: si el juego reconstruye
    /// el prefijo, hay dos duenos de la misma traduccion y renombrar la familia
    /// deja una de las dos pidiendo una clave que ya no existe. La interpolacion
    /// y la concatenacion se miran por separado porque son las dos formas de
    /// armarlo sin escribir la clave entera.
    ///
    /// <see cref="AbortRejection.None"/> queda fuera a proposito: significa que la
    /// nave puede abortar, asi que no lleva motivo.
    /// </summary>
    [Fact]
    public void LosMotivosDelAborto_TienenSuClaveYUnSoloDueno()
    {
        string[] sinClave = System.Enum
            .GetValues<AbortRejection>()
            .Where(rechazo => rechazo != AbortRejection.None)
            .Where(rechazo =>
            {
                string clave = AbortRules.ReasonKey(rechazo);
                return clave.Length == 0 || !Localization.Has(clave);
            })
            .Select(rechazo => $"{rechazo} -> '{AbortRules.ReasonKey(rechazo)}'")
            .ToArray();

        Assert.True(
            sinClave.Length == 0,
            "motivos de aborto sin clave en las dos tablas: " + string.Join(", ", sinClave));

        string nucleo = File.ReadAllText(
            RutaDelRepositorio("src", "Ors.Core", "Parts", "AbortRules.cs"));
        Assert.Contains("hud.telemetry.tower.reason.", nucleo, System.StringComparison.Ordinal);

        foreach (string archivo in Directory.GetFiles(RutaDelRepositorio("game", "Scripts"), "*.cs"))
        {
            string fuente = File.ReadAllText(archivo);

            Assert.DoesNotContain("hud.telemetry.tower.reason.{", fuente, System.StringComparison.Ordinal);
            Assert.DoesNotContain(
                "\"hud.telemetry.tower.reason.\"", fuente, System.StringComparison.Ordinal);
        }
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(System.AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());

            // El destino puede ser un archivo o una carpeta: la guarda recorre
            // game/Scripts entera y tambien abre archivos sueltos del nucleo.
            if (File.Exists(candidato) || Directory.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new System.InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {System.AppContext.BaseDirectory}");
    }
}
