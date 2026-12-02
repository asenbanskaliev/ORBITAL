using Ors.Core.Settings;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la lista unica de teclas fijas: que las seis teclas del juego sean
/// distintas y esten reservadas, que una tecla repetida nombre al rol que la
/// pierde y que una lista vacia sea un problema y no un silencio.
///
/// La repeticion y la lista vacia se ejercen con una lista armada: la real se
/// deriva de las constantes de <see cref="KeyBindings.Fixed"/>, asi que no se
/// puede repetir ni vaciar sin editar el codigo fuente. La lista real se fija
/// entera, rol y tecla en el orden de declaracion, porque
/// <see cref="KeyBindings.Reserved"/> se arma con ella y no puede ver un par
/// invertido.
/// </summary>
public class FixedKeysTests
{
    [Fact]
    public void LasTeclasFijas_NoSeRepiten()
    {
        // La lista real no puede tener ni un problema y cada tecla tiene que
        // aparecer una sola vez: es la invariante que el despacho y la reserva
        // dan por sentada.
        Assert.Empty(KeyBindings.Fixed.Problems());
        Assert.Equal(6, KeyBindings.Fixed.All.Count);
        Assert.Equal(
            6,
            KeyBindings.Fixed.All.Select(entry => entry.Key).Distinct(StringComparer.Ordinal).Count());

        // Reservado se arma con las teclas de esta misma lista, asi que la
        // prueba de la reserva no puede distinguir un rol de su tecla: si el
        // par se invirtiera, las dos seguirian de acuerdo. Aca se fija el par
        // completo, en el orden de declaracion, que es el que la franja del HUD
        // publica.
        Assert.Equal(
            new[]
            {
                ("Ascent", "P"),
                ("Map", "M"),
                ("SystemView", "V"),
                ("Audio", "F2"),
                ("OrbitJump", "F6"),
                ("SurfaceJump", "F7"),
            },
            KeyBindings.Fixed.All);
    }

    [Fact]
    public void UnaTeclaRepetida_NombraElRolQueLaPierde()
    {
        // El rol que se queda sin efecto es el segundo: el despacho resuelve la
        // tecla una sola vez. El problema nombra a los dos para que el aviso
        // diga quien pierde la tecla y quien la tiene.
        var problems = KeyBindings.Fixed.Problems(new[]
        {
            ("Ascent", "P"),
            ("Audio", "P"),
        });

        Assert.Equal(new[] { "Audio: la tecla P ya la usa Ascent" }, problems);

        // Con tres roles sobre la misma tecla, los dos repetidos nombran al
        // mismo dueno: el despacho se queda con el primero y el aviso no puede
        // pasar la tecla al rol anterior.
        Assert.Equal(
            new[]
            {
                "Audio: la tecla P ya la usa Ascent",
                "Map: la tecla P ya la usa Ascent",
            },
            KeyBindings.Fixed.Problems(new[]
            {
                ("Ascent", "P"),
                ("Audio", "P"),
                ("Map", "P"),
            }));
    }

    [Fact]
    public void UnaListaVacia_EsUnProblema()
    {
        // Sin constantes, todas las comprobaciones por rol pasan y las teclas
        // fijas quedan libres para el mapa: la lista vacia se nombra como lo que
        // es.
        var problems = KeyBindings.Fixed.Problems(Array.Empty<(string Role, string Key)>());

        Assert.Equal(new[] { "Fixed: la lista de teclas fijas esta vacia" }, problems);
    }

    [Fact]
    public void LasTeclasFijas_QuedanReservadas()
    {
        // El mapa rechaza lo reservado y `Reserved` se arma con esta misma
        // lista: una fija que no entrara dejaria al jugador atar la misma
        // pulsacion a una accion, y las dos responderian.
        foreach ((string role, string key) in KeyBindings.Fixed.All)
        {
            Assert.True(KeyBindings.IsReserved(key), $"{role}: {key}");
        }
    }
}
