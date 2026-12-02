global using Ors.Core.Parts;
using System.Collections.Generic;

namespace Ors.Game;

/// <summary>
/// Naves de ejemplo del menu, en el orden en que las muestra.
///
/// Los constructores no viven aca: salen del unico origen del nucleo
/// (<see cref="ExampleVessels"/>), que es el mismo vehiculo que arman las
/// pruebas. Mientras el layout vivia en este archivo, la nave de fabrica que
/// lleva el paracaidas y la torre no se podia armar desde la suite, porque
/// <c>Ors.Core.Tests</c> solo referencia <c>Ors.Core</c> (TODO.md, item 272).
/// Esta clase solo conserva el listado y el orden del menu.
/// </summary>
public static class ExampleShips
{
    /// <summary>Naves de ejemplo en el orden en que las muestra el menu.</summary>
    public static IReadOnlyList<ExampleShip> All { get; } = new[]
    {
        new ExampleShip(ExampleVessels.ServiceId, ExampleVessels.ServiceName, ExampleVessels.BuildServiceShip),
        new ExampleShip(ExampleVessels.HeavyLiftId, ExampleVessels.HeavyLiftName, ExampleVessels.BuildHeavyLift),
    };

    /// <summary>
    /// Clave de la tabla con el nombre que lleva el boton de una nave de ejemplo.
    ///
    /// El nombre lo escribe la tabla y no el nucleo: el boton lo lee el jugador,
    /// asi que sigue el idioma elegido, mientras que
    /// <see cref="ExampleShip.DisplayName"/> queda como nombre de la nave que se
    /// guarda y que el HUD todavia muestra en espanol (item 417).
    /// </summary>
    public static string NameKey(string id) => id switch
    {
        ExampleVessels.ServiceId => "ship.service",
        ExampleVessels.HeavyLiftId => "ship.heavyLift",
        _ => id,
    };
}
