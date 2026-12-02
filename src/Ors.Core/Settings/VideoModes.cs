namespace Ors.Core.Settings;

/// <summary>
/// Una resolucion de ventana en pixeles.
///
/// Es un valor y no dos numeros sueltos porque la pareja se compara, se guarda
/// y se recorta entera: un ancho valido con un alto de otra resolucion no es una
/// resolucion soportada.
/// </summary>
public readonly record struct VideoResolution(int Width, int Height)
{
    public override string ToString() => $"{Width}x{Height}";
}

/// <summary>
/// Resoluciones que el juego ofrece y valida.
///
/// La lista la pone el juego y no el sistema: Godot expone el tamano actual de la
/// pantalla, pero no una lista de resoluciones disponibles. Por eso el valor
/// guardado se recorta contra esta tabla y no contra lo que informe el entorno,
/// que en headless no informa ninguna.
/// </summary>
public static class VideoModes
{
    /// <summary>Resoluciones ofrecidas, de menor a mayor.</summary>
    public static System.Collections.Generic.IReadOnlyList<VideoResolution> Supported { get; } =
        new[]
        {
            new VideoResolution(1280, 720),
            new VideoResolution(1600, 900),
            new VideoResolution(1920, 1080),
            new VideoResolution(2560, 1440),
            new VideoResolution(3840, 2160),
        };

    /// <summary>Resolucion de fabrica: la del viewport del proyecto.</summary>
    public static VideoResolution Default => Supported[0];

    /// <summary>Dice si la resolucion es una de las ofrecidas.</summary>
    public static bool IsSupported(VideoResolution resolution) => Supported.Contains(resolution);
}
