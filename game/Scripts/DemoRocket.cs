using Ors.Core.Parts;

namespace Ors.Game;

/// <summary>
/// Cohete de demostracion de dos etapas: Hawk con dos tanques 2x4 abajo,
/// separador, y arriba Kolibri con tanque, capsula y el puerto de atraque en el
/// morro.
///
/// El layout no vive aca: sale del unico origen del nucleo
/// (<see cref="SampleVessel.Demo"/>), que es el mismo vehiculo que mide el
/// banco de balance. Antes este archivo armaba su propia copia y un cambio en
/// la nave de la partida rapida pasaba por verde sin que nadie lo midiera
/// (TODO.md, item 255). Esta clase solo conserva el nombre con el que el juego
/// la conoce.
/// </summary>
public static class DemoRocket
{
    public static Vessel Build() => SampleVessel.Demo();
}
