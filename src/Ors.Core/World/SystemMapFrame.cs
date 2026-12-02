using Ors.Core.Numerics;

namespace Ors.Core.World;

/// <summary>
/// Encuadre del mapa del sistema completo: donde centrar y a que escala dibujar
/// para que todos los cuerpos entren en pantalla.
///
/// La escala es unica para los dos ejes y se mide con el lado menor del
/// viewport, a proposito. Lo que se gana es que un circulo se dibuje como un
/// circulo: las orbitas del mapa conservan su forma y sirven para juzgar una
/// transferencia. Lo que se pierde es el lado largo, que queda como franja
/// vacia a los costados de una ventana ancha o arriba y abajo de una alta. La
/// alternativa -una escala por eje- llenaria el viewport, pero en una ventana
/// de 1920x720 convertiria los circulos en elipses de 2,67:1, es decir, en un
/// dato falso sobre la forma de la orbita; por eso se descarto.
///
/// Vive en el nucleo y no en el renderizador porque la cuenta tiene casos
/// incomodos -sistemas de un solo cuerpo, escalas de 10^11 metros- y conviene
/// poder verificarla sin abrir una ventana.
/// </summary>
public sealed class SystemMapFrame
{
    /// <summary>Margen relativo que se deja libre en el borde, de 0 a 1.</summary>
    public const double DefaultMargin = 0.08;

    public SystemMapFrame(
        SolarSystem system,
        double time,
        double viewportWidth,
        double viewportHeight,
        CelestialBody? focus = null,
        double margin = DefaultMargin)
    {
        ArgumentNullException.ThrowIfNull(system);

        Time = time;

        // El foco por defecto es la raiz: el sistema entero. Con foco en un
        // cuerpo se encuadra ese cuerpo y sus hijos directos, que es el nivel
        // util para planificar (Tierra y Luna, por ejemplo).
        Focus = focus ?? system.Root;
        Center = Focus.SolarSystemPosition(time);

        // El extremo se mide hasta el borde de cada cuerpo, no hasta su centro:
        // si no, el Sol o un gigante se salen del cuadro.
        double farthest = Focus.Radius;

        foreach (CelestialBody body in system.Bodies)
        {
            if (body.Parent != Focus)
            {
                continue;
            }

            double distance = (body.SolarSystemPosition(time) - Center).Magnitude + body.Radius;
            if (distance > farthest)
            {
                farthest = distance;
            }
        }

        FarthestRadius = farthest;

        // Una sola escala para los dos ejes, medida con el lado menor del
        // viewport: el mapa es cuadrado aunque la ventana no lo sea. El largo
        // sobrante queda como franja vacia, a proposito (ver el comentario de
        // la clase).
        double usable = System.Math.Min(viewportWidth, viewportHeight) * 0.5 * (1.0 - System.Math.Clamp(margin, 0.0, 0.9));
        Scale = farthest > 0 && usable > 0 ? usable / farthest : 1.0;
    }

    /// <summary>Cuerpo en el que esta encuadrado el mapa.</summary>
    public CelestialBody Focus { get; }

    /// <summary>Instante que representa el mapa.</summary>
    public double Time { get; }

    /// <summary>Punto del espacio que queda en el centro del mapa.</summary>
    public Vec2d Center { get; }

    /// <summary>Distancia, en metros, del centro al borde del cuerpo mas lejano.</summary>
    public double FarthestRadius { get; }

    /// <summary>
    /// Pixeles por metro. Es la unica escala del mapa: vale igual en el eje X y
    /// en el eje Y, para que un circulo se dibuje como un circulo.
    /// </summary>
    public double Scale { get; }

    /// <summary>Posicion del cuerpo relativa al centro del mapa, en metros.</summary>
    public Vec2d PositionOf(CelestialBody body)
        => body.SolarSystemPosition(Time) - Center;

    /// <summary>
    /// Radio con el que dibujar el cuerpo, en pixeles.
    ///
    /// Es una escala logaritmica a proposito: en un mapa que abarca 10^11 metros
    /// el Sol y un asteroide de 100 metros no pueden compartir escala lineal.
    /// El mapa es esquematico: las posiciones son reales, los tamanios no.
    /// </summary>
    public static float PixelRadius(CelestialBody body)
    {
        double scaled = 2.0 + 4.0 * System.Math.Log10(1.0 + body.Radius / 1000.0);
        return (float)System.Math.Clamp(scaled, 2.0, 16.0);
    }
}
