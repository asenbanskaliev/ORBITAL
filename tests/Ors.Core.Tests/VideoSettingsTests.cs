using Ors.Core.Settings;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el modelo de video de las preferencias: la pantalla completa y la
/// resolucion. La lista de resoluciones la pone el juego, asi que el recorte
/// tiene que dejar cualquier valor fuera de esa lista en la resolucion base y no
/// en la primera que aparezca.
/// </summary>
public class VideoSettingsTests
{
    [Fact]
    public void DeFabrica_VentanaConLaResolucionDelProyecto()
    {
        // Los literales van escritos a mano: el viewport del proyecto es
        // 1280x720 y la ventana tiene que abrirse ahi, en ventana y no en
        // pantalla completa.
        var settings = GameSettings.Default;

        Assert.False(settings.Fullscreen);
        Assert.Equal(1280, settings.Resolution.Width);
        Assert.Equal(720, settings.Resolution.Height);
    }

    [Fact]
    public void LaListaSoportada_EsLaEscrita()
    {
        // El panel ofrece exactamente esta lista y nada mas: si una resolucion
        // desaparece, el jugador que la tenia guardada cae en la base sin aviso.
        Assert.Collection(
            VideoModes.Supported,
            mode => Assert.Equal("1280x720", mode.ToString()),
            mode => Assert.Equal("1600x900", mode.ToString()),
            mode => Assert.Equal("1920x1080", mode.ToString()),
            mode => Assert.Equal("2560x1440", mode.ToString()),
            mode => Assert.Equal("3840x2160", mode.ToString()));
    }

    [Fact]
    public void LaResolucionBase_EsLaDelViewport()
    {
        Assert.Equal(new VideoResolution(1280, 720), VideoModes.Default);
        Assert.True(VideoModes.IsSupported(VideoModes.Default));
    }

    [Fact]
    public void UnaResolucionSoportada_SeConserva()
    {
        var settings = new GameSettings { Resolution = new VideoResolution(1920, 1080) }.Clamped();

        Assert.Equal(new VideoResolution(1920, 1080), settings.Resolution);
    }

    [Fact]
    public void UnaResolucionFueraDeLaLista_SeRecortaALaBase()
    {
        // Un ajustes.json editado a mano puede traer un tamano que el panel no
        // ofrece: el recorte tiene que dejarlo en la base, no aceptarlo ni caer
        // en la resolucion mas cercana por accidente.
        var settings = new GameSettings { Resolution = new VideoResolution(4000, 3000) }.Clamped();

        Assert.Equal(VideoModes.Default, settings.Resolution);
    }

    [Fact]
    public void GuardarYCargar_ConservaPantallaYResolucion()
    {
        var original = new GameSettings
        {
            Fullscreen = true,
            Resolution = new VideoResolution(2560, 1440),
        };

        var loaded = GameSettingsStore.FromJson(GameSettingsStore.ToJson(original));

        Assert.True(loaded.Fullscreen);
        Assert.Equal(new VideoResolution(2560, 1440), loaded.Resolution);
    }

    [Fact]
    public void UnArchivoSinCamposDeVideo_ConservaLoDemas()
    {
        // Un ajustes.json escrito antes de que existieran pantalla completa y
        // resolucion no trae esos campos: al leerlo tiene que conservar lo que ya
        // estaba y estrenar los valores de fabrica, no caer entero en fabrica.
        const string json = """
        { "MasterVolume": 0.35, "Muted": true, "MaxPhysicsTimewarpIndex": 1, "HeatDifficulty": 1.75 }
        """;

        var settings = GameSettingsStore.FromJson(json);

        Assert.Equal(0.35, settings.MasterVolume, 9);
        Assert.True(settings.Muted);
        Assert.False(settings.Fullscreen);
        Assert.Equal(VideoModes.Default, settings.Resolution);
    }

    [Fact]
    public void GuardarUnaResolucionInvalida_EscribeLaBase()
    {
        // Guardar tambien recorta: un archivo escrito desde una resolucion que la
        // lista no ofrece no puede dejar el tamano invalido en disco.
        string json = GameSettingsStore.ToJson(
            new GameSettings { Resolution = new VideoResolution(4000, 3000) });

        Assert.DoesNotContain("4000", json, System.StringComparison.Ordinal);
        Assert.Contains("\"Width\": 1280", json, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ElTextoDeLosAjustes_LlevaLaPantallaYLaResolucion()
    {
        // El texto de los ajustes es lo que se muestra junto a la pantalla: fuera
        // de pantalla completa nombra la resolucion elegida, y adentro dice que la
        // ventana ocupa la pantalla entera.
        var windowed = new GameSettings { Resolution = new VideoResolution(1920, 1080) };
        var fullscreen = new GameSettings
        {
            Fullscreen = true,
            Resolution = new VideoResolution(1920, 1080),
        };

        Assert.EndsWith("1920x1080", windowed.ToString(), System.StringComparison.Ordinal);
        Assert.EndsWith("pantalla completa", fullscreen.ToString(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnArchivoConResolucionInvalida_VuelveALaBase()
    {
        // El JSON de una resolucion es un objeto con ancho y alto. Ese tamano no
        // esta en la lista, asi que al entrar tiene que quedar recortado.
        const string json = """
        { "Fullscreen": true, "Resolution": { "Width": 4000, "Height": 3000 } }
        """;

        var settings = GameSettingsStore.FromJson(json);

        Assert.True(settings.Fullscreen);
        Assert.Equal(VideoModes.Default, settings.Resolution);
    }
}
