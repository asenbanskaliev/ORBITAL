using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Puente entre el mapa de teclas del nucleo y las teclas de Godot.
///
/// <see cref="ActionFor"/> es la unica traduccion de tecla fisica a accion: las
/// tablas <c>Main.Apply*Key</c> la consultan en vez de comparar contra
/// <c>Key.X</c>, asi que remapear una tecla cambia a la vez todas las tablas sin
/// que ninguna tenga que enterarse. El nucleo guarda el nombre del enum
/// (<c>"T"</c>, <c>"Comma"</c>) y aca se pasa a <see cref="Key"/>.
/// </summary>
public static class KeyMap
{
    private static KeyBindings _bindings = KeyBindings.Default;
    private static Dictionary<Key, KeyAction> _byKey = BuildIndex(_bindings);

    /// <summary>
    /// Filas que el ultimo archivo cargado declaro con una tecla valida y que la
    /// carga no conservo (<see cref="KeyBindings.Moved"/>).
    ///
    /// Se guarda aparte de <see cref="_bindings"/> porque <see cref="Set"/>
    /// recorta el mapa otra vez y esa segunda pasada no mueve nada: el aviso es
    /// de la carga, no un estado del mapa. La pantalla de ajustes lo lee al
    /// abrirse, que es la primera pantalla que muestra el mapa.
    ///
    /// Su dueno es la ultima carga, y por eso mismo lo retira
    /// <see cref="ForgetMoved"/> en cuanto el mapa deja de ser el que esa carga
    /// dejo: reasignar a mano, volver a fabrica o guardar lo vuelven un aviso
    /// sobre una tabla que ya no existe. Mientras nadie toque el mapa, se sigue
    /// mostrando en cada apertura de Ajustes.
    /// </summary>
    private static IReadOnlyList<KeyAction> _moved = System.Array.Empty<KeyAction>();

    /// <summary>Mapa vigente.</summary>
    public static KeyBindings Bindings => _bindings;

    /// <summary>
    /// Remapeos que la ultima carga perdio por culpa de otra fila del archivo.
    /// Vacio mientras el archivo no haya movido ninguna fila valida, y desde que
    /// el mapa deja de ser el de esa carga.
    /// </summary>
    public static IReadOnlyList<KeyAction> Moved => _moved;

    /// <summary>Carga el archivo de teclas; si falta o esta roto, de fabrica.</summary>
    public static void Load(string path)
    {
        KeyBindings loaded = KeyBindingsStore.Load(path);
        _moved = loaded.Moved;
        Set(loaded);
    }

    /// <summary>
    /// Guarda el mapa vigente. El archivo pasa a declarar la tabla que el jugador
    /// tiene, asi que la fila que la carga movio ya no se mueve en la proxima
    /// carga: el aviso deja de describir el mapa guardado y se retira.
    /// </summary>
    public static void Save(string path)
    {
        KeyBindingsStore.Save(_bindings, path);
        ForgetMoved();
    }

    /// <summary>
    /// Ata una accion a una tecla y clasifica el rechazo, si lo hubo. Rechaza la
    /// tecla que ya usa otra accion, la que el juego reserva para una accion fija
    /// (<see cref="KeyBindings.Reserved"/>) y la que no existe; la clasificacion
    /// vive en el nucleo, que es quien conoce la lista y la tabla.
    ///
    /// Es la unica puerta: el motivo no es opcional, porque un autotest que la
    /// llamara sin recibirlo no mediria el rechazo que ve el jugador.
    ///
    /// Un alta retira el aviso de la carga (<see cref="ForgetMoved"/>): el mapa
    /// deja de ser el que la carga dejo. Un rechazo no lo toca, porque tampoco
    /// toca el mapa.
    /// </summary>
    public static bool TryBind(KeyAction action, Key key, out KeyRefusal refusal)
    {
        if (key == Key.None)
        {
            refusal = KeyRefusal.Empty;
            return false;
        }

        if (!_bindings.TryBind(action, key.ToString(), out refusal, out _))
        {
            return false;
        }

        Reindex();
        ForgetMoved();
        return true;
    }

    /// <summary>
    /// Devuelve una accion a su tecla de fabrica. El mapa deja de ser el de la
    /// carga, asi que el aviso se retira.
    /// </summary>
    public static void Reset(KeyAction action)
    {
        _bindings.Reset(action);
        Reindex();
        ForgetMoved();
    }

    /// <summary>
    /// Devuelve todas las acciones a sus teclas de fabrica. El aviso de la carga
    /// ya no describe el mapa que queda, asi que se descarta.
    /// </summary>
    public static void ResetAll()
    {
        ForgetMoved();
        Set(KeyBindings.Default);
    }

    /// <summary>
    /// Retira el aviso de la carga. Es la unica puerta para eso: reasignar,
    /// volver a fabrica y guardar lo llaman, asi que el aviso no puede quedar
    /// vivo sobre un mapa que ya no es el que la carga dejo.
    /// </summary>
    private static void ForgetMoved() => _moved = System.Array.Empty<KeyAction>();

    /// <summary>Tecla fisica de una accion; <see cref="Key.None"/> si el nombre guardado no existe.</summary>
    public static Key KeyFor(KeyAction action)
        => Enum.TryParse(_bindings.KeyFor(action), out Key key) ? key : Key.None;

    /// <summary>Accion de una tecla fisica, o null si ninguna la usa.</summary>
    public static KeyAction? ActionFor(Key key)
        => _byKey.TryGetValue(key, out KeyAction action) ? action : null;

    /// <summary>
    /// Indica si la tecla esta reservada por el juego: la despacha la escena a
    /// mano y el mapa no la puede tomar. La lista vive en el nucleo
    /// (<see cref="KeyBindings.Reserved"/>), no en la escena.
    /// </summary>
    public static bool IsReserved(Key key) => KeyBindings.IsReserved(key.ToString());

    /// <summary>Nombre de la tecla para la pantalla: "T", "Coma", "Retroceso".</summary>
    public static string Label(KeyAction action) => KeyLabel(KeyFor(action));

    /// <summary>
    /// Nombre de la accion para la pantalla de ajustes y la franja de controles.
    ///
    /// Sale de la tabla por <see cref="ActionKey"/>: el jugador lo lee en la
    /// lista de teclas y en el HUD, asi que tiene que seguir el idioma elegido.
    /// </summary>
    public static string ActionName(KeyAction action)
    {
        string key = ActionKey(action);

        // Una accion sin traduccion muestra su nombre de enum, como antes, en
        // vez de la clave cruda: `keys.action.x` no le dice nada al jugador.
        return Localization.Has(key) ? Localization.Get(key) : action.ToString();
    }

    /// <summary>
    /// Clave de la tabla con el nombre de una accion: `TimeWarpUp` pide
    /// `keys.action.timeWarpUp`. Las 30 acciones de <see cref="KeyAction"/>
    /// tienen la suya y la prueba del nucleo exige que exista en las dos tablas.
    /// </summary>
    private static string ActionKey(KeyAction action)
    {
        string name = action.ToString();
        return $"keys.action.{char.ToLowerInvariant(name[0])}{name[1..]}";
    }

    /// <summary>Nombre de una tecla para la pantalla, sin acentos.</summary>
    public static string KeyLabel(Key key) => key switch
    {
        Key.Comma => Localization.Get("keys.key.comma"),
        Key.Space => Localization.Get("keys.key.space"),
        Key.Backspace => Localization.Get("keys.key.backspace"),
        Key.Escape => Localization.Get("keys.key.escape"),
        Key.Enter => Localization.Get("keys.key.enter"),
        Key.Tab => Localization.Get("keys.key.tab"),
        Key.Equal => Localization.Get("keys.key.equal"),
        Key.Minus => Localization.Get("keys.key.minus"),
        Key.None => Localization.Get("keys.key.none"),
        _ => key.ToString(),
    };

    private static void Set(KeyBindings bindings)
    {
        _bindings = bindings.Clamped();
        Reindex();
    }

    private static void Reindex() => _byKey = BuildIndex(_bindings);

    private static Dictionary<Key, KeyAction> BuildIndex(KeyBindings bindings)
    {
        var index = new Dictionary<Key, KeyAction>();

        foreach (KeyAction action in Enum.GetValues<KeyAction>())
        {
            Key key = Enum.TryParse(bindings.KeyFor(action), out Key parsed) ? parsed : Key.None;

            if (key != Key.None)
            {
                index.TryAdd(key, action);
            }
        }

        return index;
    }
}
