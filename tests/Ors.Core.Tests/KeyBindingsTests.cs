using Ors.Core.Settings;
using Ors.Core.Text;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el mapa de teclas: que la tabla de fabrica no se mueva, que el
/// remapeo se aplique sin tocar las demas acciones, que una tecla repetida se
/// rechace, que el archivo la conserve, que una version desconocida no se lea y
/// que un archivo ilegible devuelva las teclas de fabrica.
/// </summary>
/// <remarks>
/// Entra en la coleccion de textos localizados porque dos casos fijan el idioma
/// activo y lo restauran (item 721). Fuera de la coleccion, esa escritura podia
/// caer en medio de una lectura de otra clase que corre en paralelo.
/// </remarks>
[Collection("TextosLocalizados")]
public class KeyBindingsTests
{
    [Fact]
    public void LasTeclasDeFabrica_SonLasEscritas()
    {
        var bindings = KeyBindings.Default;

        // Los literales van escritos a mano a proposito: comparar contra
        // KeyBindings.Default seria comparar la tabla consigo misma, y un
        // remapeo accidental en el constructor no romperia nada.
        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", bindings.KeyFor(KeyAction.TimeWarpDown));
        Assert.Equal("R", bindings.KeyFor(KeyAction.TimeWarpReset));
        Assert.Equal("F4", bindings.KeyFor(KeyAction.Revert));
        Assert.Equal("F5", bindings.KeyFor(KeyAction.Save));
        Assert.Equal("F9", bindings.KeyFor(KeyAction.Load));
        Assert.Equal("Escape", bindings.KeyFor(KeyAction.Pause));
        Assert.Equal("F1", bindings.KeyFor(KeyAction.Log));
        Assert.Equal("Tab", bindings.KeyFor(KeyAction.Target));
        Assert.Equal("X", bindings.KeyFor(KeyAction.Manoeuvre));
        Assert.Equal("G", bindings.KeyFor(KeyAction.Transfer));
        Assert.Equal("H", bindings.KeyFor(KeyAction.Eva));
        Assert.Equal("Space", bindings.KeyFor(KeyAction.Separate));
        Assert.Equal("Enter", bindings.KeyFor(KeyAction.Launch));
        Assert.Equal("Backspace", bindings.KeyFor(KeyAction.Abort));
        Assert.Equal("C", bindings.KeyFor(KeyAction.Fleet));
        Assert.Equal("O", bindings.KeyFor(KeyAction.Pump));
        Assert.Equal("N", bindings.KeyFor(KeyAction.NodeCreate));
        Assert.Equal("J", bindings.KeyFor(KeyAction.NodeProgradeUp));
        Assert.Equal("L", bindings.KeyFor(KeyAction.NodeProgradeDown));
        Assert.Equal("I", bindings.KeyFor(KeyAction.NodeRadialUp));
        Assert.Equal("K", bindings.KeyFor(KeyAction.NodeRadialDown));
        Assert.Equal("B", bindings.KeyFor(KeyAction.NodeClear));
        Assert.Equal("Y", bindings.KeyFor(KeyAction.Probe));
        Assert.Equal("F", bindings.KeyFor(KeyAction.Parachute));
        Assert.Equal("U", bindings.KeyFor(KeyAction.DockedTransfer));
        Assert.Equal("Equal", bindings.KeyFor(KeyAction.ZoomIn));
        Assert.Equal("Minus", bindings.KeyFor(KeyAction.ZoomOut));
        Assert.Equal("E", bindings.KeyFor(KeyAction.Editor));
        Assert.Equal("Q", bindings.KeyFor(KeyAction.Gimbal));

        // La tabla tambien se consulta por accion suelta: es la que usa Reset y
        // la que completa un archivo al que le falta una accion.
        Assert.Equal("T", KeyBindings.DefaultKeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F5", KeyBindings.DefaultKeyFor(KeyAction.Save));
    }

    [Fact]
    public void LasTeclasDeFabrica_SonUnaParticion()
    {
        // El arreglo del 482 se apoya en que la tabla de fabrica no repita
        // teclas: el lazo de desplazamiento supone que cada fila tiene una tecla
        // libre a la que caer, y `used.Add` ignora si el alta choco. Si dos
        // acciones de fabrica compartieran tecla, la reparacion podria dejar una
        // fila fuera del mapa sin que ninguna prueba se pusiera roja.
        //
        // La prueba anterior fija los literales de 29 acciones y no nombra a
        // `Gimbal`, que es la que se agrego al final del enum: por eso el
        // conteo se exige aca, contra el tamano del enum y no contra la tabla.
        Dictionary<KeyAction, string> factory = KeyBindings.Defaults();

        Assert.Equal(30, System.Enum.GetValues<KeyAction>().Length);
        Assert.Equal(30, factory.Count);
        Assert.Equal(30, factory.Values.Distinct(System.StringComparer.Ordinal).Count());
        Assert.Equal("Q", factory[KeyAction.Gimbal]);
    }

    [Fact]
    public void Remapear_UnaAccion_NoTocaLasDemas()
    {
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(KeyAction.TimeWarpUp, "Z", out KeyRefusal refusal, out _);

        Assert.True(bound);
        Assert.Equal(KeyRefusal.None, refusal);
        Assert.Equal("Z", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", bindings.KeyFor(KeyAction.TimeWarpDown));
        Assert.Equal("Space", bindings.KeyFor(KeyAction.Separate));
    }

    [Fact]
    public void Remapear_RechazaLaTeclaQueYaUsaOtraAccion()
    {
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(
            KeyAction.TimeWarpUp, "Comma", out KeyRefusal refusal, out KeyAction conflict);

        Assert.False(bound);
        Assert.Equal(KeyRefusal.Taken, refusal);
        Assert.Equal(KeyAction.TimeWarpDown, conflict);

        // El rechazo no deja rastro: la accion conserva su tecla y la otra
        // tampoco se movio.
        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", bindings.KeyFor(KeyAction.TimeWarpDown));
    }

    [Fact]
    public void Remapear_RechazaUnaTeclaReservada()
    {
        // Las teclas fijas del juego (P, M, V, F2, F6, F7), las del movimiento
        // continuo (W/S/A/D y las flechas) y Shift, que separa el RCS lateral de
        // la rueda, no pasan por el mapa: atar una accion a una de ellas la
        // duplica o la tapa. El rechazo no toca el mapa.
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(
            KeyAction.Transfer, "P", out KeyRefusal refusal, out _);

        Assert.False(bound);

        // El motivo es el de la reserva y no el del conflicto: la tecla no la
        // usa otra accion del mapa, la despacha el juego.
        Assert.Equal(KeyRefusal.Reserved, refusal);
        Assert.Equal("G", bindings.KeyFor(KeyAction.Transfer));
    }

    [Theory]
    [InlineData("P")]
    [InlineData("M")]
    [InlineData("V")]
    [InlineData("F2")]
    [InlineData("F6")]
    [InlineData("F7")]
    [InlineData("W")]
    [InlineData("S")]
    [InlineData("A")]
    [InlineData("D")]
    [InlineData("Up")]
    [InlineData("Down")]
    [InlineData("Left")]
    [InlineData("Right")]
    [InlineData("Shift")]
    public void Remapear_RechazaCadaTeclaReservada(string key)
    {
        // Cada tecla reservada se rechaza con su motivo propio: el jugador tiene
        // que saber que la tecla la usa el juego, no otra accion. La frase que
        // lo dice sale de la tabla y nombra la tecla con un solo hueco; la
        // pantalla la arma con la clave del motivo y la etiqueta visible de la
        // tecla que pulso.
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(
            KeyAction.Transfer, key, out KeyRefusal refusal, out KeyAction conflict);

        Assert.False(bound);
        Assert.Equal(KeyRefusal.Reserved, refusal);
        Assert.Equal(KeyAction.Transfer, conflict);
        Assert.Contains(
            "{0}",
            Localization.Get(KeyBindings.ReasonKey(refusal)!),
            System.StringComparison.Ordinal);
        Assert.Equal("G", bindings.KeyFor(KeyAction.Transfer));
    }

    [Fact]
    public void Remapear_ClasificaElMotivoDelRechazo()
    {
        // El panel de ajustes necesita distinguir la tecla que reserva el juego
        // de la que usa otra accion: el motivo lo clasifica el mapa y no la
        // pantalla, que solo elige la frase.
        var bindings = KeyBindings.Default;

        Assert.True(bindings.TryBind(KeyAction.TimeWarpUp, "Z", out KeyRefusal bound, out _));
        Assert.Equal(KeyRefusal.None, bound);

        Assert.False(bindings.TryBind(
            KeyAction.Transfer, "Shift", out KeyRefusal reserved, out KeyAction reservedConflict));
        Assert.Equal(KeyRefusal.Reserved, reserved);
        Assert.Equal(KeyAction.Transfer, reservedConflict);

        Assert.False(bindings.TryBind(
            KeyAction.TimeWarpUp, "Comma", out KeyRefusal taken, out KeyAction takenConflict));
        Assert.Equal(KeyRefusal.Taken, taken);
        Assert.Equal(KeyAction.TimeWarpDown, takenConflict);

        Assert.False(bindings.TryBind(KeyAction.Save, "   ", out KeyRefusal empty, out _));
        Assert.Equal(KeyRefusal.Empty, empty);

        // Ningun rechazo toco el mapa.
        Assert.Equal("Z", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("G", bindings.KeyFor(KeyAction.Transfer));
        Assert.Equal("F5", bindings.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void Remapear_ElMotivoDelRechazo_SaleDeLaTabla()
    {
        // La reservada, la ocupada y la vacia tienen su propia clave: antes las
        // tres caian en el mismo mensaje y el jugador leia que la tecla del
        // juego la usaba otra accion. Es el hallazgo 3 de `REVISION-455.md`.
        Assert.Equal("settings.keyReserved", KeyBindings.ReasonKey(KeyRefusal.Reserved));
        Assert.Equal("settings.keyTaken", KeyBindings.ReasonKey(KeyRefusal.Taken));
        Assert.Equal("settings.keyEmpty", KeyBindings.ReasonKey(KeyRefusal.Empty));
        Assert.Null(KeyBindings.ReasonKey(KeyRefusal.None));

        foreach (string key in new[] { "settings.keyReserved", "settings.keyTaken", "settings.keyEmpty" })
        {
            Assert.True(Localization.Has(key), $"La tabla no tiene {key} en los dos idiomas.");
        }

        // La frase se arma desde la tabla y nombra la tecla que el jugador
        // pulso. Los literales van escritos a mano: comparar contra la tabla
        // seria compararla consigo misma.
        Language previous = Localization.Current;
        Localization.SetLanguage(Language.Spanish);

        try
        {
            // Una sola forma de explicar el rechazo: el mapa clasifica el motivo
            // y la pantalla arma la frase con su clave y la etiqueta de la tecla.
            var bindings = KeyBindings.Default;

            Assert.False(bindings.TryBind(
                KeyAction.Transfer, "Shift", out KeyRefusal reserved, out _));
            Assert.Equal(
                "La tecla Shift esta reservada por el juego.",
                string.Format(Localization.Get(KeyBindings.ReasonKey(reserved)!), "Shift"));

            Assert.False(bindings.TryBind(
                KeyAction.TimeWarpUp, "Q", out KeyRefusal taken, out _));
            Assert.Equal(
                "La tecla Q ya hace otra cosa.",
                string.Format(Localization.Get(KeyBindings.ReasonKey(taken)!), "Q"));

            Assert.True(bindings.TryBind(KeyAction.TimeWarpUp, "Z", out KeyRefusal bound, out _));
            Assert.Equal(KeyRefusal.None, bound);
            Assert.Null(KeyBindings.ReasonKey(KeyRefusal.None));
        }
        finally
        {
            Localization.SetLanguage(previous);
        }
    }

    [Fact]
    public void LasTeclasReservadas_SonLasFijasYLasDelMovimientoContinuo()
    {
        // La lista es la unica fuente del rechazo: las seis teclas fijas del
        // switch de Main (P, M, V, F2, F6, F7), las que ya usa el movimiento
        // continuo de _Process (W/S, A/D y las flechas) y Shift, que el mismo
        // _Process lee como modificador del RCS lateral. Se escribe a mano para
        // que agregar o quitar una sea una decision y no un descuido.
        string[] expected =
        {
            "P", "M", "V", "F2", "F6", "F7",
            "W", "S", "A", "D",
            "Up", "Down", "Left", "Right",
            "Shift",
        };

        Assert.Equal(
            expected.OrderBy(k => k, System.StringComparer.Ordinal),
            KeyBindings.Reserved.OrderBy(k => k, System.StringComparer.Ordinal));
    }

    [Fact]
    public void NingunaTeclaDeFabrica_EstaReservada()
    {
        // La tabla de fabrica no puede chocar consigo misma: si una tecla de
        // fabrica estuviera reservada, el mapa de fabrica seria rechazable y el
        // jugador perderia esa accion desde el arranque.
        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            string key = KeyBindings.DefaultKeyFor(action);

            Assert.False(
                KeyBindings.IsReserved(key),
                $"La tecla de fabrica {key} de {action} no puede estar reservada.");
        }
    }

    [Fact]
    public void UnArchivoConUnaTeclaReservada_VuelveALaFabrica()
    {
        // Un archivo editado a mano (o escrito por una version anterior) puede
        // traer una tecla reservada; cargarlo no reintroduce el defecto.
        const string json = "{\"Version\": 1, \"Bindings\": {\"Save\": \"P\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));
        Assert.Equal("G", loaded.KeyFor(KeyAction.Transfer));
    }

    [Fact]
    public void UnArchivoConUnaTeclaReservada_ConservaLosDemasRemapeos()
    {
        // Shift era una tecla legal antes del 451, asi que un archivo guardado
        // entonces puede traerla en una accion. El recorte es fila por fila: esa
        // accion vuelve a su tecla de fabrica y los otros 29 remapeos sobreviven,
        // en vez de que una sola fila invalida devuelva el mapa entero.
        var remapped = new Dictionary<KeyAction, string>();
        int index = 8;

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            remapped[action] = action == KeyAction.Transfer ? "Shift" : $"F{index++}";
        }

        string json = System.Text.Json.JsonSerializer.Serialize(
            new KeyBindings { Bindings = remapped });

        var loaded = KeyBindingsStore.FromJson(json);

        // Solo la fila reservada vuelve a fabrica.
        Assert.Equal("G", loaded.KeyFor(KeyAction.Transfer));

        // Las demas acciones conservan su remapeo: el archivo entero se compara
        // contra lo que se escribio, sin castigar ninguna otra fila.
        foreach ((KeyAction action, string key) in remapped)
        {
            if (action != KeyAction.Transfer)
            {
                Assert.Equal(key, loaded.KeyFor(action));
            }
        }
    }

    [Fact]
    public void UnArchivoIntegramenteValido_NoCambiaYLaFabricaSigueIntacta()
    {
        // El arreglo fila por fila no puede tocar un archivo que ya es valido ni
        // mutar la tabla de fabrica que se compara en las demas pruebas.
        var remapped = new Dictionary<KeyAction, string>();
        int index = 8;

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            remapped[action] = $"F{index++}";
        }

        var clamped = new KeyBindings { Bindings = remapped }.Clamped();

        foreach ((KeyAction action, string key) in remapped)
        {
            Assert.Equal(key, clamped.KeyFor(action));
        }

        Assert.Equal("T", KeyBindings.Default.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("G", KeyBindings.Default.KeyFor(KeyAction.Transfer));
        Assert.Equal("F5", KeyBindings.Default.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void Remapear_RechazaUnaTeclaVacia()
    {
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(KeyAction.TimeWarpUp, "   ", out KeyRefusal refusal, out _);

        Assert.False(bound);
        Assert.Equal(KeyRefusal.Empty, refusal);
        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
    }

    [Fact]
    public void Reset_VuelveALaTeclaDeFabrica()
    {
        var bindings = KeyBindings.Default;
        Assert.True(bindings.TryBind(KeyAction.TimeWarpUp, "Z", out _, out _));

        bindings.Reset(KeyAction.TimeWarpUp);

        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
    }

    [Fact]
    public void GuardarYCargar_ConservaElRemapeo()
    {
        var original = KeyBindings.Default;
        Assert.True(original.TryBind(KeyAction.TimeWarpUp, "Z", out _, out _));
        Assert.True(original.TryBind(KeyAction.Save, "F8", out _, out _));

        var loaded = KeyBindingsStore.FromJson(KeyBindingsStore.ToJson(original));

        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F8", loaded.KeyFor(KeyAction.Save));

        // Las acciones que no se remapearon siguen en la tecla de fabrica.
        Assert.Equal("Comma", loaded.KeyFor(KeyAction.TimeWarpDown));
        Assert.Equal("F9", loaded.KeyFor(KeyAction.Load));
    }

    [Fact]
    public void ElJson_LlevaLaVersionDelFormato()
    {
        string json = KeyBindingsStore.ToJson(KeyBindings.Default);

        Assert.Contains($"\"Version\": {KeyBindings.CurrentVersion}", json);
        Assert.Contains("\"TimeWarpUp\": \"T\"", json);
    }

    [Fact]
    public void UnaVersionDesconocida_SeRechaza()
    {
        const string json = "{\"Version\": 99, \"Bindings\": {\"TimeWarpUp\": \"Z\"}}";

        var error = Assert.Throws<KeyBindingsException>(() => KeyBindingsStore.FromJson(json));

        // El numero es lo unico que dice que archivo hay que migrar: el mensaje
        // nombra la version leida y la que entiende esta compilacion.
        Assert.Equal(
            "Version de teclas 99 no soportada (se esperaba 1).",
            error.Message);
    }

    [Fact]
    public void UnArchivoDeOtraVersion_SeCargaConLasTeclasDeFabrica()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, "{\"Version\": 99, \"Bindings\": {\"TimeWarpUp\": \"Z\"}}");

            var loaded = KeyBindingsStore.Load(path);

            Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void UnArchivoRoto_DevuelveLasTeclasDeFabrica()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, "{ esto no es json");

            var loaded = KeyBindingsStore.Load(path);

            Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica()
    {
        const string json =
            "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\", \"TimeWarpDown\": \"Z\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        // La repeticion no se reparte: el mapa entero vuelve a fabrica.
        Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", loaded.KeyFor(KeyAction.TimeWarpDown));
    }

    [Fact]
    public void UnaFilaReservadaYUnaValida_NoDevuelvenLaFabrica()
    {
        // Caso del informe 479 #2: `Transfer` trae P (reservada) y `Save` trae G.
        // La tecla de fabrica de Transfer es G, asi que reparar la fila reservada
        // despues de comprobar repeticiones la hacia chocar con Save y devolvia
        // el archivo entero a fabrica. El rojo se ve por los testigos: con las
        // dos filas solas el resultado coincide por valor con la fabrica, asi que
        // TimeWarpUp y Load remapeados son lo unico que prueba que el mapa no se
        // tiro entero.
        //
        // Regla: la tecla de fabrica de la fila reparada manda, porque es la
        // unica tecla legal que esa fila tiene; la fila valida desplazada vuelve
        // a su propia fabrica.
        const string json =
            "{\"Version\": 1, \"Bindings\": {\"Transfer\": \"P\", \"Save\": \"G\", "
            + "\"TimeWarpUp\": \"Z\", \"Load\": \"F8\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        // Los testigos sobreviven: la tabla no volvio a fabrica.
        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F8", loaded.KeyFor(KeyAction.Load));

        // La reservada se repara a su fabrica y la valida desplazada vuelve a la
        // suya: ninguna de las dos queda repetida.
        Assert.Equal("G", loaded.KeyFor(KeyAction.Transfer));
        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));
        Assert.NotEqual(loaded.KeyFor(KeyAction.Transfer), loaded.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void UnaFilaDesplazada_SeInformaEnLaCarga()
    {
        // Caso del informe 488 #3: `Transfer` trae una tecla reservada y su
        // reparacion a G desplaza a `Save`, que el archivo declaraba en G de
        // forma valida. El mapa ya no se pierde entero (482), pero el jugador
        // perdio ese remapeo sin que nada se lo dijera: la carga lo informa.
        const string json =
            "{\"Version\": 1, \"Bindings\": {\"Transfer\": \"Shift\", \"Save\": \"G\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("G", loaded.KeyFor(KeyAction.Transfer));
        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));

        // Se informa la fila que el archivo declaraba valida y no se conservo.
        // La reparada no cuenta: su tecla nunca fue legal y el jugador no
        // declaro un remapeo ahi.
        Assert.Equal(new[] { KeyAction.Save }, loaded.Moved);
    }

    [Fact]
    public void UnArchivoQueVuelveALaFabrica_InformaTodasLasFilasQueCambiaron()
    {
        // La repeticion entre dos filas validas sigue devolviendo la tabla
        // entera a fabrica: el aviso describe esa politica, no la cambia. Sin
        // el, esas dos filas se pierden en silencio.
        const string json =
            "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\", \"TimeWarpDown\": \"Z\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", loaded.KeyFor(KeyAction.TimeWarpDown));
        Assert.Equal(
            new[] { KeyAction.TimeWarpUp, KeyAction.TimeWarpDown },
            loaded.Moved);
    }

    [Fact]
    public void UnaCargaQueConservaTodo_NoInformaNingunaFila()
    {
        // El aviso describe lo que la carga movio, no un estado del mapa: un
        // archivo valido, la tabla de fabrica y una segunda pasada sobre el
        // mapa ya recortado no informan nada.
        var remapped = new Dictionary<KeyAction, string>();
        int index = 8;

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            remapped[action] = $"F{index++}";
        }

        string json = System.Text.Json.JsonSerializer.Serialize(
            new KeyBindings { Bindings = remapped });
        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Empty(loaded.Moved);
        Assert.Empty(loaded.Clamped().Moved);
        Assert.Empty(KeyBindings.Default.Moved);
    }

    [Fact]
    public void ElAviso_NoSeEscribeEnElArchivo()
    {
        // El aviso es de la carga, no del mapa: el formato guardado no cambia y
        // una lista de filas movidas no puede viajar en el archivo y reaparecer
        // en la proxima lectura.
        var bindings = new KeyBindings
        {
            Bindings = KeyBindings.Defaults(),
            Moved = new[] { KeyAction.Save },
        };

        string json = KeyBindingsStore.ToJson(bindings);

        Assert.DoesNotContain("Moved", json, System.StringComparison.Ordinal);
        Assert.Equal("F5", KeyBindingsStore.FromJson(json).KeyFor(KeyAction.Save));
    }

    [Fact]
    public void LasFrasesDelAviso_SalenDeLaTablaYSinAcentos()
    {
        // El aviso lo arma la pantalla con dos claves: una sola fila se nombra
        // con su tecla nueva y varias se cuentan, porque la linea de estado es
        // una sola y la lista de abajo ya muestra cada tecla. Los literales van
        // escritos a mano, sin acentos como el resto de la pantalla.
        Assert.True(Localization.Has("settings.keyMoved"));
        Assert.True(Localization.Has("settings.keyMovedMany"));

        foreach (string key in new[] { "settings.keyMoved", "settings.keyMovedMany" })
        {
            Assert.Contains("{0}", Localization.Get(key), System.StringComparison.Ordinal);
        }

        Language previous = Localization.Current;
        Localization.SetLanguage(Language.Spanish);

        try
        {
            Assert.Equal(
                "Al cargar las teclas se movio {0}.",
                Localization.Get("settings.keyMoved"));
            Assert.Equal(
                "Al cargar las teclas se movio Guardar partida (F5).",
                string.Format(Localization.Get("settings.keyMoved"), "Guardar partida (F5)"));
            Assert.Equal(
                "Al cargar las teclas se movieron 3 teclas.",
                string.Format(Localization.Get("settings.keyMovedMany"), 3));
        }
        finally
        {
            Localization.SetLanguage(previous);
        }
    }

    [Fact]
    public void UnArchivoConUnaAccionDesconocida_ConservaLasFilasValidas()
    {
        // Una fila que nombra una accion que esta compilacion no tiene no puede
        // llevarse el archivo entero: es la misma garantia que ya vale para una
        // tecla reservada. La fila desconocida se pierde y las otras sobreviven,
        // porque perder el remapeo entero por una fila es lo que no tiene aviso.
        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(
                path,
                "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\", \"Save\": \"F8\", "
                + "\"Launch\": \"F11\", \"AterrizajeAutomatico\": \"F12\"}}");

            var loaded = KeyBindingsStore.Load(path);

            Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
            Assert.Equal("F8", loaded.KeyFor(KeyAction.Save));
            Assert.Equal("F11", loaded.KeyFor(KeyAction.Launch));

            // Las acciones que el archivo no nombra siguen en su tecla de
            // fabrica, y la fila desconocida no queda guardada en ningun lado.
            Assert.Equal("Comma", loaded.KeyFor(KeyAction.TimeWarpDown));
            Assert.Equal("G", loaded.KeyFor(KeyAction.Transfer));
            Assert.Equal(System.Enum.GetValues<KeyAction>().Length, loaded.Bindings.Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void UnArchivoConUnaTeclaQueNoEsTexto_ConservaLasFilasValidas()
    {
        // Una fila rota por el valor, no por el nombre: el numero no es una tecla
        // y esa accion vuelve a fabrica; la fila valida del mismo archivo queda.
        const string json = "{\"Version\": 1, \"Bindings\": {\"Save\": 5, \"TimeWarpUp\": \"Z\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));
        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
    }

    [Fact]
    public void UnArchivoConUnaFilaDesconocidaYUnaRepeticion_VuelveALaFabrica()
    {
        // El arreglo fila por fila no gana sobre la regla declarada: si dos
        // acciones comparten tecla, el mapa entero vuelve a fabrica aunque la
        // fila desconocida ya se hubiera podido descartar sola.
        const string json =
            "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\", \"TimeWarpDown\": \"Z\", "
            + "\"AterrizajeAutomatico\": \"F12\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("Comma", loaded.KeyFor(KeyAction.TimeWarpDown));
    }

    [Fact]
    public void UnArchivoIntegramenteValido_SeCargaLasTreintaFilas()
    {
        // El arreglo de filas no puede tocar un archivo que ya es valido: las
        // treinta acciones se releen tal como se escribieron y la fabrica queda
        // intacta para las demas pruebas.
        var remapped = new Dictionary<KeyAction, string>();
        int index = 8;

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            remapped[action] = $"F{index++}";
        }

        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            KeyBindingsStore.Save(new KeyBindings { Bindings = remapped }, path);

            var loaded = KeyBindingsStore.Load(path);

            foreach ((KeyAction action, string key) in remapped)
            {
                Assert.Equal(key, loaded.KeyFor(action));
            }

            Assert.Equal("T", KeyBindings.Default.KeyFor(KeyAction.TimeWarpUp));
            Assert.Equal("G", KeyBindings.Default.KeyFor(KeyAction.Transfer));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            var original = KeyBindings.Default;
            Assert.True(original.TryBind(KeyAction.Separate, "F8", out _, out _));

            KeyBindingsStore.Save(original, path);
            var loaded = KeyBindingsStore.Load(path);

            Assert.Equal("F8", loaded.KeyFor(KeyAction.Separate));
            Assert.Equal("Enter", loaded.KeyFor(KeyAction.Launch));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void UnaTeclaEnBlanco_DevuelveLaDeFabrica()
    {
        // Un mapa a mano puede quedar con una tecla en blanco o sin una accion:
        // en los dos casos KeyFor responde con la de fabrica en vez de devolver
        // el blanco a la pantalla.
        var bindings = KeyBindings.Default;
        bindings.Bindings[KeyAction.TimeWarpUp] = "   ";
        bindings.Bindings.Remove(KeyAction.Save);

        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F5", bindings.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void UnMapaSinDiccionario_SigueRespondiendoConLaFabrica()
    {
        // El diccionario se puede vaciar desde afuera; las tres operaciones del
        // mapa lo reconstruyen con la tabla de fabrica en vez de fallar.
        var bindings = new KeyBindings { Bindings = null! };

        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.True(bindings.TryBind(KeyAction.TimeWarpUp, "Z", out _, out _));
        Assert.Equal("Z", bindings.KeyFor(KeyAction.TimeWarpUp));

        var reset = new KeyBindings { Bindings = null! };
        reset.Reset(KeyAction.TimeWarpUp);
        Assert.Equal("T", reset.KeyFor(KeyAction.TimeWarpUp));
    }

    [Fact]
    public void Remapear_AlaMismaTecla_NoEsConflicto()
    {
        // La accion que se esta remapeando no compite consigo misma: atarla a la
        // tecla que ya tiene es una operacion valida y no un rechazo.
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(
            KeyAction.TimeWarpUp, "T", out KeyRefusal refusal, out KeyAction conflict);

        Assert.True(bound);
        Assert.Equal(KeyRefusal.None, refusal);
        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal(KeyAction.TimeWarpUp, conflict);
    }

    [Fact]
    public void Remapear_ConTeclaVacia_NombraLaMismaAccion()
    {
        // El rechazo por tecla vacia no tiene otra accion que culpar: el
        // conflicto que informa es la accion que se quizo atar.
        var bindings = KeyBindings.Default;

        bool bound = bindings.TryBind(
            KeyAction.Save, "   ", out KeyRefusal refusal, out KeyAction conflict);

        Assert.False(bound);
        Assert.Equal(KeyRefusal.Empty, refusal);
        Assert.Equal(KeyAction.Save, conflict);
        Assert.Equal("F5", bindings.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void ResetAll_VuelveTodasLasAccionesALaFabrica()
    {
        var bindings = KeyBindings.Default;
        Assert.True(bindings.TryBind(KeyAction.TimeWarpUp, "Z", out _, out _));
        Assert.True(bindings.TryBind(KeyAction.Save, "F8", out _, out _));

        bindings.ResetAll();

        Assert.Equal("T", bindings.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F5", bindings.KeyFor(KeyAction.Save));
    }

    [Fact]
    public void UnArchivoParcial_CompletaLasAccionesQueFaltan()
    {
        // Un archivo con una sola accion no deja el mapa a medias: la accion
        // escrita manda y las que faltan vuelven a su tecla de fabrica.
        const string json = "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \"Z\"}}";

        var loaded = KeyBindingsStore.FromJson(json);

        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));
        Assert.Equal("F9", loaded.KeyFor(KeyAction.Load));
    }

    [Fact]
    public void UnaTeclaConEspacios_SeRecortaAlCargar()
    {
        // El nombre de la tecla se escribe sin espacios alrededor aunque el
        // archivo los traiga.
        const string json = "{\"Version\": 1, \"Bindings\": {\"TimeWarpUp\": \" Z \"}}";

        Assert.Equal("Z", KeyBindingsStore.FromJson(json).KeyFor(KeyAction.TimeWarpUp));
    }

    [Fact]
    public void UnArchivoVacio_LanzaConSuMotivo()
    {
        // El archivo vacio se distingue de uno roto por el mensaje: son dos
        // problemas distintos para el jugador.
        var error = Assert.Throws<KeyBindingsException>(() => KeyBindingsStore.FromJson("   "));

        Assert.Equal("El archivo de teclas esta vacio.", error.Message);
    }

    [Fact]
    public void UnDocumentoNulo_LanzaComoVacio()
    {
        // El texto "null" es JSON valido y no tiene mapa adentro: se rechaza
        // como un archivo vacio en vez de romper con una referencia nula.
        var error = Assert.Throws<KeyBindingsException>(() => KeyBindingsStore.FromJson("null"));

        Assert.Equal("El archivo de teclas esta vacio.", error.Message);
    }

    [Fact]
    public void UnArchivoBloqueado_DevuelveLasTeclasDeFabrica()
    {
        // Archivo ilegible: otro proceso lo tiene abierto sin compartir. Load es
        // tolerante aunque no haya JSON que leer.
        string path = Path.Combine(Path.GetTempPath(), $"ors-teclas-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, KeyBindingsStore.ToJson(KeyBindings.Default));

            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                KeyBindings loaded = KeyBindingsStore.Load(path);

                Assert.Equal("T", loaded.KeyFor(KeyAction.TimeWarpUp));
                Assert.Equal("Escape", loaded.KeyFor(KeyAction.Pause));
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void GuardarUnMapaIncompleto_EscribeLaTablaCompleta()
    {
        // Lo que se escribe se puede volver a leer: ToJson completa las acciones
        // que el mapa no trae antes de serializar.
        var partial = new KeyBindings
        {
            Bindings = new Dictionary<KeyAction, string>
            {
                [KeyAction.TimeWarpUp] = "Z",
            },
        };

        string json = KeyBindingsStore.ToJson(partial);

        Assert.Contains("\"Save\": \"F5\"", json, System.StringComparison.Ordinal);

        var loaded = KeyBindingsStore.FromJson(json);
        Assert.Equal("Z", loaded.KeyFor(KeyAction.TimeWarpUp));
        Assert.Equal("F5", loaded.KeyFor(KeyAction.Save));
    }
}
