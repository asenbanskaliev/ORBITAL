using System.Reflection;
using System.Text.Json.Serialization;

namespace Ors.Core.Settings;

/// <summary>
/// Acciones del juego que el jugador puede atar a una tecla.
///
/// Es la lista cerrada de la tabla de despacho de <c>Main</c>: cada accion tiene
/// una tecla de fabrica y una sola tecla a la vez. <c>WindowJump</c> no figura
/// como accion propia porque no tiene tecla: comparte la de <see cref="Transfer"/>
/// con Shift, y por eso se resuelve con esa tecla mas el modificador.
/// </summary>
public enum KeyAction
{
    TimeWarpUp,
    TimeWarpDown,
    TimeWarpReset,
    Revert,
    Save,
    Load,
    Pause,
    Log,
    Target,
    Manoeuvre,
    Transfer,
    Eva,
    Separate,
    Launch,
    Abort,
    Fleet,
    Pump,
    NodeCreate,
    NodeProgradeUp,
    NodeProgradeDown,
    NodeRadialUp,
    NodeRadialDown,
    NodeClear,
    Probe,
    Parachute,
    DockedTransfer,
    ZoomIn,
    ZoomOut,
    Editor,

    /// <summary>
    /// Conmuta la vectorizacion de los motores de la nave activa. La regla vive
    /// en <c>GimbalRules</c>; la tecla llega al vuelo por la tabla de
    /// <c>Main.ApplyGimbalKey</c>.
    /// </summary>
    Gimbal,
}

/// <summary>
/// Motivo por el que el mapa rechazo una tecla.
///
/// Lo clasifica el nucleo, que es quien conoce la lista de
/// <see cref="KeyBindings.Reserved"/> y la tabla de acciones; la frase la arma
/// la tabla de textos por <see cref="KeyBindings.ReasonKey"/>, asi que la
/// pantalla no decide por que se rechazo. Antes el panel publicaba el mismo
/// mensaje de conflicto para la tecla reservada, que es falso: la tecla no la
/// usa otra accion, la usa el juego (hallazgo 3 de `REVISION-455.md`).
/// </summary>
public enum KeyRefusal
{
    /// <summary>La tecla se ato a la accion.</summary>
    None,

    /// <summary>No se recibio ninguna tecla.</summary>
    Empty,

    /// <summary>La tecla esta en <see cref="KeyBindings.Reserved"/>.</summary>
    Reserved,

    /// <summary>La tecla ya la usa otra accion.</summary>
    Taken,
}

/// <summary>
/// Mapa accion -> tecla con valores de fabrica.
///
/// La tecla se guarda por su nombre (el nombre del enum <c>Key</c> de Godot:
/// <c>"T"</c>, <c>"Comma"</c>, <c>"Escape"</c>) para que el nucleo no dependa
/// del motor. El nombre es la identidad estable en el archivo, no el numero de
/// tecla, que cambia entre versiones del motor.
///
/// Dos acciones nunca comparten una tecla: <see cref="TryBind"/> rechaza el
/// cambio que la repetiria, y un archivo que declara la misma tecla para dos
/// acciones validas vuelve entero a los valores de fabrica en vez de dejar media
/// tabla atada a la misma tecla. Con <see cref="Clamped"/> la tecla de fabrica de
/// una fila reparada manda sobre el remapeo de otra fila.
///
/// Perder una fila no es silencioso: <see cref="Moved"/> nombra las que el
/// archivo declaraba de forma valida y que la carga no conservo, y la pantalla
/// de ajustes lo dice al abrirse. La politica de reparacion no cambia por eso;
/// el aviso describe lo que ya pasa.
///
/// Tampoco se puede atar una accion a una de las teclas de <see cref="Reserved"/>:
/// esas teclas las despacha el juego a mano y el mapa no debe poder taparlas.
/// </summary>
public sealed class KeyBindings
{
    /// <summary>Version del formato que entiende esta compilacion.</summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// Nombres de las teclas fijas, uno por rol. Son las entradas de
    /// <see cref="Reserved"/> que la pantalla nombra: la franja de controles las
    /// escribe desde aca y no desde un literal, y el despacho de la escena
    /// resuelve el rol de cada tecla contra las mismas constantes, asi que mover
    /// una tecla fija se hace en un solo lugar y la franja y el despacho la
    /// siguen.
    ///
    /// No es una segunda tabla: cada constante es la entrada de
    /// <see cref="Reserved"/>, y el rechazo del mapa usa las mismas. El nombre
    /// es el del enum <c>Key</c>, igual que la tabla de fabrica, y tambien el
    /// del rol del despacho (<c>Main.FixedKeyRole</c>), que se resuelve por
    /// nombre.
    ///
    /// <see cref="All"/> es la lista de las constantes, derivada y no escrita:
    /// es la unica fuente de las teclas fijas.
    /// </summary>
    public static class Fixed
    {
        /// <summary>P: piloto de ascenso (despega y vuela a orbita sola).</summary>
        public const string Ascent = "P";

        /// <summary>M: mapa del sistema.</summary>
        public const string Map = "M";

        /// <summary>V: vista del sistema desde la nave.</summary>
        public const string SystemView = "V";

        /// <summary>F2: silencio de audio.</summary>
        public const string Audio = "F2";

        /// <summary>F6: salto a una orbita circular de 100 km.</summary>
        public const string OrbitJump = "F6";

        /// <summary>F7: salto a la superficie del cuerpo actual.</summary>
        public const string SurfaceJump = "F7";

        /// <summary>
        /// Las teclas fijas con su rol: el nombre de la constante y el nombre de
        /// la tecla, en el orden en que se declaran.
        ///
        /// Se derivan de las constantes de arriba, asi que una constante nueva
        /// entra sola en <see cref="Reserved"/>, en la franja que la prueba
        /// exige y en la tabla de despacho de la escena; la prueba de escena
        /// nombra la que no tenga despacho. Con la lista escrita a mano, una
        /// constante nueva quedaba reservada, sin despacho y sin aviso
        /// (hallazgo 6 de <c>REVISION-501.md</c>).
        ///
        /// El nombre de la constante es el del rol del despacho; el orden es el
        /// de la declaracion (el del token de metadatos), que es el que la franja
        /// del HUD publica. Dos constantes con la misma tecla no se permiten y
        /// las nombra <see cref="Problems"/>: con el orden como desempate, el
        /// segundo rol quedaba muerto en silencio.
        /// </summary>
        public static IReadOnlyList<(string Role, string Key)> All { get; } = typeof(Fixed)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .OrderBy(field => field.MetadataToken)
            .Select(field => (field.Name, (string)field.GetRawConstantValue()!))
            .ToArray();

        /// <summary>
        /// Problemas de una lista de teclas fijas: que quede vacia o que dos
        /// roles nombren la misma tecla. Vacio es lo unico aceptable.
        ///
        /// Cada tecla fija tiene un solo dueno. El despacho la traduce a un rol
        /// y se queda con el primero que la nombre (<c>Main.FixedRoleFor</c>),
        /// <see cref="Reserved"/> la guarda una vez porque es un conjunto, y la
        /// franja del HUD exige que la tecla aparezca pero no que atienda a los
        /// dos roles: dos constantes con la misma tecla pasan todas esas
        /// comprobaciones y dejan al segundo rol sin efecto y sin aviso. Lo mismo
        /// si la lista quedara vacia: todas las comprobaciones por rol pasan, las
        /// teclas fijas quedan libres para el mapa y el juego pierde el piloto,
        /// las dos vistas y el silencio sin que nada lo diga (hallazgo 4 de
        /// <c>REVISION-509.md</c>).
        ///
        /// Recibe la lista como argumento para que las pruebas ejerzan el rechazo
        /// con una lista armada: la real se deriva de las constantes y no se
        /// puede repetir sin editar el archivo.
        /// </summary>
        public static IReadOnlyList<string> Problems(IEnumerable<(string Role, string Key)> entries)
        {
            var list = entries.ToList();

            if (list.Count == 0)
            {
                return new[] { "Fixed: la lista de teclas fijas esta vacia" };
            }

            var problems = new List<string>();
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach ((string role, string key) in list)
            {
                if (owners.TryGetValue(key, out string? first))
                {
                    problems.Add($"{role}: la tecla {key} ya la usa {first}");
                    continue;
                }

                owners[key] = role;
            }

            return problems;
        }

        /// <summary>Problemas de la lista real, la que reserva y despacha el juego.</summary>
        public static IReadOnlyList<string> Problems() => Problems(All);
    }

    /// <summary>
    /// Teclas que el juego reserva para acciones que no pasan por este mapa.
    ///
    /// Son las fijas que la escena de vuelo despacha por su cuenta, nombradas en
    /// <see cref="Fixed"/> (el piloto, el mapa, la vista del sistema, el
    /// silencio y los dos teletransportes), y las que ya usa el
    /// movimiento continuo de <c>Main._Process</c> (W/S del acelerador,
    /// A/D del giro y las flechas del traslado, las ruedas y el RCS). Shift
    /// entra por la misma razon: <c>_Process</c> la consulta en cada fotograma
    /// para separar el RCS lateral de la rueda, que son las mismas flechas, y
    /// <c>Shift</c>+G adelanta el vuelo a la ventana de transferencia. La lista
    /// vive aca, en el nucleo, para que el rechazo del mapa, el despacho de la
    /// escena y lo que la pantalla muestra lean el mismo conjunto: una tecla que
    /// esta lista no puede quedar sin dueno, porque el despacho de las fijas
    /// resuelve su rol contra <see cref="Fixed"/>.
    ///
    /// Las fijas entran por <see cref="Fixed.All"/>, no por una segunda lista:
    /// agregar una constante la reserva sola, y la prueba de escena exige que la
    /// tecla tenga despacho.
    ///
    /// El nombre es el mismo que produce <c>Key.ToString</c>, igual que en la
    /// tabla de fabrica.
    /// </summary>
    public static IReadOnlySet<string> Reserved { get; } = new HashSet<string>(
        Fixed.All.Select(entry => entry.Key).Concat(new[]
        {
            "W", "S", "A", "D",
            "Up", "Down", "Left", "Right",

            // Modificador continuo del RCS lateral y de Shift+G: el mapa no
            // puede quedarse con una tecla que la escena lee en cada fotograma.
            "Shift",
        }),
        StringComparer.Ordinal);

    /// <summary>Indica si la tecla esta reservada por el juego.</summary>
    public static bool IsReserved(string key) => Reserved.Contains(key);

    /// <summary>Teclas de fabrica, por accion. Es la tabla que se compara en las pruebas.</summary>
    private static readonly IReadOnlyDictionary<KeyAction, string> Factory = new Dictionary<KeyAction, string>
    {
        [KeyAction.TimeWarpUp] = "T",
        [KeyAction.TimeWarpDown] = "Comma",
        [KeyAction.TimeWarpReset] = "R",
        [KeyAction.Revert] = "F4",
        [KeyAction.Save] = "F5",
        [KeyAction.Load] = "F9",
        [KeyAction.Pause] = "Escape",
        [KeyAction.Log] = "F1",
        [KeyAction.Target] = "Tab",
        [KeyAction.Manoeuvre] = "X",
        [KeyAction.Transfer] = "G",
        [KeyAction.Eva] = "H",
        [KeyAction.Separate] = "Space",
        [KeyAction.Launch] = "Enter",
        [KeyAction.Abort] = "Backspace",
        [KeyAction.Fleet] = "C",
        [KeyAction.Pump] = "O",
        [KeyAction.NodeCreate] = "N",
        [KeyAction.NodeProgradeUp] = "J",
        [KeyAction.NodeProgradeDown] = "L",
        [KeyAction.NodeRadialUp] = "I",
        [KeyAction.NodeRadialDown] = "K",
        [KeyAction.NodeClear] = "B",
        [KeyAction.Probe] = "Y",
        [KeyAction.Parachute] = "F",
        [KeyAction.DockedTransfer] = "U",
        [KeyAction.ZoomIn] = "Equal",
        [KeyAction.ZoomOut] = "Minus",
        [KeyAction.Editor] = "E",

        // Q estaba libre en la tabla y en el sondeo continuo de la escena: W, S,
        // A y D son el acelerador y el giro, y las flechas la rueda y el RCS. La
        // tecla del cardan no comparte pulsacion con ninguna otra accion.
        [KeyAction.Gimbal] = "Q",
    };

    /// <summary>Version del archivo. Un archivo de otra version no se lee.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Tecla de cada accion, por nombre.</summary>
    public Dictionary<KeyAction, string> Bindings { get; set; } = Defaults();

    /// <summary>
    /// Acciones que el archivo declaro con una tecla valida y que
    /// <see cref="Clamped"/> no conservo: el jugador las remapeo y las perdio
    /// sin pedirlo. Es lo que la pantalla de ajustes informa al abrirse.
    ///
    /// Solo cuenta lo que el archivo declaraba legal (tecla presente, no vacia
    /// y no reservada). Una fila reparada no entra: su tecla nunca fue legal, y
    /// el jugador no declaro un remapeo ahi. Tampoco entra una accion que el
    /// archivo no nombra, porque no habia nada que conservar. La lista la llena
    /// <see cref="Clamped"/>; no se escribe en el archivo, asi que el formato
    /// guardado no cambia.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<KeyAction> Moved { get; set; } = Array.Empty<KeyAction>();

    /// <summary>Mapa de fabrica, nuevo en cada llamada para que nadie lo mute.</summary>
    public static KeyBindings Default => new();

    /// <summary>Copia mutable de la tabla de fabrica.</summary>
    public static Dictionary<KeyAction, string> Defaults() => new(Factory);

    /// <summary>Tecla de fabrica de una accion.</summary>
    public static string DefaultKeyFor(KeyAction action) => Factory[action];

    /// <summary>Tecla vigente de una accion; si falta, la de fabrica.</summary>
    public string KeyFor(KeyAction action)
        => Bindings is not null
           && Bindings.TryGetValue(action, out string? key)
           && !string.IsNullOrWhiteSpace(key)
            ? key
            : Factory[action];

    /// <summary>
    /// Ata una accion a una tecla y clasifica el rechazo. Devuelve falso y no
    /// toca el mapa cuando la tecla esta vacia, es una tecla reservada por el
    /// juego (<see cref="Reserved"/>) o ya la usa otra accion;
    /// <paramref name="conflict"/> nombra la accion que la tiene, o la misma
    /// accion si el rechazo fue por tecla vacia o reservada.
    ///
    /// Es la unica puerta para proponer una tecla, y por eso siempre dice el
    /// motivo: <paramref name="refusal"/> queda en <see cref="KeyRefusal.None"/>
    /// cuando ato y, cuando no, dice si la tecla estaba vacia, la reserva el
    /// juego o la usa otra accion. Las variantes que devolvian solo el booleano
    /// dejaban el rechazo mudo; las llamaban pruebas y dos autotests, que dejan
    /// de medir lo mismo que el jugador cuando no reciben el motivo.
    /// </summary>
    public bool TryBind(KeyAction action, string key, out KeyRefusal refusal, out KeyAction conflict)
    {
        conflict = action;
        refusal = KeyRefusal.None;

        if (string.IsNullOrWhiteSpace(key))
        {
            refusal = KeyRefusal.Empty;
            return false;
        }

        if (IsReserved(key))
        {
            refusal = KeyRefusal.Reserved;
            return false;
        }

        Bindings ??= Defaults();

        foreach ((KeyAction other, string bound) in Bindings)
        {
            if (other != action && string.Equals(bound, key, StringComparison.Ordinal))
            {
                conflict = other;
                refusal = KeyRefusal.Taken;
                return false;
            }
        }

        Bindings[action] = key;
        return true;
    }

    /// <summary>
    /// Clave de la tabla con la frase que explica un rechazo; nula cuando la
    /// tecla se ato (<see cref="KeyRefusal.None"/>).
    ///
    /// Es la unica forma de explicar el rechazo, igual que
    /// <c>AbortRules.ReasonKey</c> para el aborto: el nucleo clasifica el motivo
    /// y la pantalla arma la frase con esta clave y la etiqueta visible de la
    /// tecla, que es lo unico que la pantalla sabe y el nucleo no. Antes habia
    /// una segunda forma, una sobrecarga que devolvia la frase ya armada con el
    /// nombre guardado de la tecla (`"Comma"` en vez de `"Coma"`); no tenia
    /// ningun lector de juego y se retiro en el item 485.
    /// </summary>
    public static string? ReasonKey(KeyRefusal refusal) => refusal switch
    {
        KeyRefusal.Empty => "settings.keyEmpty",
        KeyRefusal.Reserved => "settings.keyReserved",
        KeyRefusal.Taken => "settings.keyTaken",
        _ => null,
    };

    /// <summary>Devuelve una accion a su tecla de fabrica.</summary>
    public void Reset(KeyAction action)
    {
        Bindings ??= Defaults();
        Bindings[action] = Factory[action];
    }

    /// <summary>Devuelve todas las acciones a sus teclas de fabrica.</summary>
    public void ResetAll() => Bindings = Defaults();

    /// <summary>
    /// Copia con todas las acciones presentes y sin teclas repetidas ni
    /// reservadas. Una fila con una tecla reservada se arregla sola: vuelve a
    /// su tecla de fabrica y el resto del archivo se conserva, porque Shift fue
    /// una tecla legal antes del 451 y una sola fila no puede borrar los otros
    /// remapeos.
    ///
    /// Cuando la tecla de fabrica de una fila reparada choca con el remapeo de
    /// otra fila valida, gana la de fabrica: es la unica tecla legal que la fila
    /// reparada tiene, mientras que la fila desplazada siempre conserva una
    /// salida en su propia tecla de fabrica. Una repeticion entre dos filas que
    /// el archivo declara de forma valida si devuelve la tabla de fabrica
    /// entera: media tabla repartida no es un estado jugable.
    /// </summary>
    public KeyBindings Clamped()
    {
        KeyAction[] actions = Enum.GetValues<KeyAction>();

        // Lo que el archivo declara de forma valida: tecla presente, no vacia y
        // no reservada. Las demas filas se reparan con su tecla de fabrica.
        var stored = new Dictionary<KeyAction, string>();
        var repaired = new HashSet<KeyAction>();

        foreach (KeyAction action in actions)
        {
            string? value = Bindings is not null
                            && Bindings.TryGetValue(action, out string? raw)
                            && !string.IsNullOrWhiteSpace(raw)
                ? raw.Trim()
                : null;

            if (value is not null && !IsReserved(value))
            {
                stored[action] = value;
            }
            else
            {
                repaired.Add(action);
            }
        }

        // La repeticion entre dos filas validas sigue devolviendo la tabla
        // entera a fabrica: es el caso declarado en PERSISTENCIA-434.md.
        if (stored.Values.Distinct(StringComparer.Ordinal).Count() != stored.Count)
        {
            KeyBindings fallback = Default;
            fallback.Moved = Displaced(stored, Factory);
            return fallback;
        }

        // La tecla de fabrica de una fila reparada manda: se coloca primero. Una
        // fila valida que caia en esa tecla vuelve a su propia fabrica, y su
        // fabrica puede desplazar a otra, asi que se repite hasta que ninguna
        // quede fuera. La tabla de fabrica es una particion sin colisiones, de
        // modo que cada desplazamiento llega a una tecla libre.
        var assigned = new Dictionary<KeyAction, string>();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var toFactory = new HashSet<KeyAction>(repaired);

        foreach (KeyAction action in actions)
        {
            if (repaired.Contains(action))
            {
                assigned[action] = Factory[action];
                used.Add(Factory[action]);
            }
        }

        bool displaced = true;

        while (displaced)
        {
            displaced = false;

            foreach (KeyAction action in actions)
            {
                if (toFactory.Contains(action) || !used.Contains(stored[action]))
                {
                    continue;
                }

                toFactory.Add(action);
                assigned[action] = Factory[action];
                used.Add(Factory[action]);
                displaced = true;
            }
        }

        foreach (KeyAction action in actions)
        {
            if (!toFactory.Contains(action))
            {
                assigned[action] = stored[action];
            }
        }

        var result = new Dictionary<KeyAction, string>();

        foreach (KeyAction action in actions)
        {
            result[action] = assigned[action];
        }

        // El aviso describe lo que esta pasada movio: una segunda pasada sobre
        // el mapa ya recortado no encuentra ninguna fila distinta y no informa
        // nada, asi que el aviso es de la carga y no un estado del mapa.
        return new KeyBindings
        {
            Version = CurrentVersion,
            Bindings = result,
            Moved = Displaced(stored, result),
        };
    }

    /// <summary>
    /// Acciones que el archivo declaro de forma valida y que la tabla resultante
    /// no conservo, en el orden del enum.
    ///
    /// Compara lo declarado contra lo que quedo: una fila cuya tecla valida se
    /// perdio es un remapeo que el jugador pierde, y es lo unico que el aviso
    /// tiene que nombrar.
    /// </summary>
    private static IReadOnlyList<KeyAction> Displaced(
        IReadOnlyDictionary<KeyAction, string> declared,
        IReadOnlyDictionary<KeyAction, string> kept)
    {
        var moved = new List<KeyAction>();

        foreach (KeyAction action in Enum.GetValues<KeyAction>())
        {
            if (declared.TryGetValue(action, out string? key)
                && !string.Equals(key, kept[action], StringComparison.Ordinal))
            {
                moved.Add(action);
            }
        }

        return moved;
    }
}
