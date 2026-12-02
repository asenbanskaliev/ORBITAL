using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Reglas de la semilla del terreno que elige el jugador antes de una partida
/// nueva: qué texto se acepta, qué rango y qué terreno produce.
///
/// La pantalla de partida nueva escribe el valor en la partida y el generador lo
/// usa; la única regla que vive fuera de esas dos es la lectura del campo, y es
/// la que se fija acá. El efecto sobre el relieve se mide contra el mundo de
/// fábrica, que es el terreno de siempre (semilla 0).
///
/// El largo del texto sale de <see cref="TerrainSeeds.Maximum"/>: subir el rango
/// tiene que bastar para que el lector y el campo acepten la semilla nueva, y eso
/// es lo que fijan las pruebas del largo (item 461).
/// </summary>
public class TerrainSeedTests
{
    [Theory]
    [InlineData("4242", 4242)]
    [InlineData(" 7 ", 7)]
    [InlineData("0", 0)]
    [InlineData("999999", 999999)]
    [InlineData("000042", 42)]
    public void SemillaEscrita_SeLeeComoElNumeroQueEscribioElJugador(string texto, int esperada)
    {
        Assert.True(TerrainSeeds.TryParse(texto, out int semilla));
        Assert.Equal(esperada, semilla);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12a")]
    [InlineData("-5")]
    [InlineData("4 2")]
    [InlineData("1000000")]
    [InlineData("1234567")]
    [InlineData("0000000")]
    [InlineData("1,5")]
    public void SemillaInvalida_SeRechazaSinInventarUnValor(string texto)
    {
        Assert.False(TerrainSeeds.TryParse(texto, out int semilla));
        Assert.Equal(0, semilla);
    }

    [Fact]
    public void SinTexto_NoHaySemilla()
    {
        Assert.False(TerrainSeeds.TryParse(null, out int semilla));
        Assert.Equal(0, semilla);
    }

    /// <summary>
    /// El largo del texto sale del tope y no de un seis escrito aparte. Si
    /// alguien sube <see cref="TerrainSeeds.Maximum"/> a siete cifras, esta
    /// prueba vuelve a correr el caso y delata al lector que se quedo con el
    /// largo viejo.
    /// </summary>
    [Fact]
    public void LaSemillaDelTope_SeLeeAunqueElTopeSubaDeSeisCifras()
    {
        string tope = TerrainSeeds.Maximum.ToString(System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(tope.Length, TerrainSeeds.MaximumDigits);

        Assert.True(
            TerrainSeeds.TryParse(tope, out int semilla),
            $"el lector rechaza la semilla de {tope.Length} cifras que el tope admite");
        Assert.Equal(TerrainSeeds.Maximum, semilla);
    }

    /// <summary>
    /// El mismo lector con topes de siete y de ocho cifras: la regla del largo
    /// se mide sin depender de que el tope de la pantalla sea hoy de seis. Es el
    /// caso del item 461: subir el rango y seguir leyendo la semilla nueva.
    /// </summary>
    [Theory]
    [InlineData(999_999, "999999", 999_999)]
    [InlineData(9_999_999, "9999999", 9_999_999)]
    [InlineData(9_999_999, "1234567", 1_234_567)]
    [InlineData(99_999_999, "99999999", 99_999_999)]
    [InlineData(99_999_999, " 7 ", 7)]
    public void OtroTope_LeeElLargoQueLeCorresponde(int tope, string texto, int esperada)
    {
        Assert.True(TerrainSeeds.TryParse(texto, tope, out int semilla));
        Assert.Equal(esperada, semilla);
    }

    /// <summary>
    /// Un digito mas que el tope sigue siendo invalido, con el tope de la
    /// pantalla y con uno mayor: el largo no se estira solo.
    /// </summary>
    [Theory]
    [InlineData(999_999, "1000000")]
    [InlineData(9_999_999, "10000000")]
    [InlineData(9_999_999, "12345678")]
    public void UnDigitoMasQueElTope_SeRechaza(int tope, string texto)
    {
        Assert.False(TerrainSeeds.TryParse(texto, tope, out int semilla));
        Assert.Equal(0, semilla);
    }

    /// <summary>
    /// La semilla de fabrica y el formato de pantalla no cambian: 4242 se lee y
    /// se escribe igual que siempre y la de fabrica sigue siendo "0" y no una
    /// cadena vacia.
    /// </summary>
    [Fact]
    public void LaSemillaDeFabricaYElFormatoDePantalla_NoCambian()
    {
        Assert.Equal(0, WorldSettings.Default.TerrainSeed);
        Assert.Equal("0", TerrainSeeds.Format(WorldSettings.Default.TerrainSeed));

        Assert.True(TerrainSeeds.TryParse("4242", out int semilla));
        Assert.Equal(4242, semilla);
        Assert.Equal("4242", TerrainSeeds.Format(semilla));
    }

    /// <summary>
    /// El largo del texto tiene un solo dueno: el lector lo deriva del tope y la
    /// pantalla toma de ahi su <c>MaxLength</c>, sin un seis escrito aparte. Es
    /// una guarda de fuente porque `game/` es Godot y este proyecto no lo
    /// referencia; el campo real lo mide `--menu-test`.
    /// </summary>
    [Fact]
    public void ElLargoDelTexto_TieneUnSoloDueno()
    {
        string nucleo = File.ReadAllText(RutaDelRepositorio("src", "Ors.Core", "World", "TerrainSeeds.cs"));
        string pantalla = File.ReadAllText(RutaDelRepositorio("game", "Scripts", "DifficultySelector.cs"));

        Assert.Contains("DigitsOf(maximum)", nucleo);
        Assert.DoesNotContain("span.Length > 6", nucleo);

        Assert.Contains("MaxLength = TerrainSeeds.MaximumDigits", pantalla);
        Assert.DoesNotContain("MaxLength = 6", pantalla);
    }

    [Fact]
    public void ElRangoSeRecortaYSeEscribeEnElFormatoDeLaPantalla()
    {
        Assert.Equal(999_999, TerrainSeeds.Normalize(1_000_000));
        Assert.Equal(0, TerrainSeeds.Normalize(-3));
        Assert.Equal(42, TerrainSeeds.Normalize(42));
        Assert.Equal("42", TerrainSeeds.Format(42));
        Assert.Equal("0", TerrainSeeds.Format(-3));
    }

    [Fact]
    public void LaSemillaElegida_CambiaElRelieveYLaDeFabricaEsElTerrenoDeSiempre()
    {
        const int muestras = 360;

        SolarSystem elegido = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = 4242 });
        SolarSystem fabrica = DefaultSolarSystem.Create(WorldSettings.Default);

        Assert.Equal(4242, elegido.Settings.TerrainSeed);
        Assert.Equal(0, fabrica.Settings.TerrainSeed);

        int distintas = 0;

        for (int i = 0; i < muestras; i++)
        {
            double angulo = i * System.Math.Tau / muestras;

            if (System.Math.Abs(
                    elegido.TerrainHeightAt(elegido.Require("Earth"), angulo)
                    - fabrica.TerrainHeightAt(fabrica.Require("Earth"), angulo)) > 0.0)
            {
                distintas++;
            }
        }

        Assert.True(distintas > muestras / 2, $"solo {distintas} de {muestras} alturas cambiaron");
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());

            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {AppContext.BaseDirectory}");
    }
}
