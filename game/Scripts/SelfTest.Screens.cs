using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Verificacion de las pantallas de estado que ninguna otra prueba medía: la
/// tienda de mejoras, el panel de ajustes y el selector de dificultad.
///
/// Cada pantalla se mide por la escena que la monta —el editor para la tienda,
/// el menu para las otras dos— y se maneja por el mismo camino que el jugador:
/// el boton que dispara la compra o la eleccion, y el valor del deslizador, que
/// es lo que emite la senal que la pantalla escucha. Ninguna comprobacion llama
/// a un metodo interno de la pantalla ni compara el estado contra el texto que
/// ese mismo estado acaba de generar.
/// </summary>
public static partial class SelfTest
{
    /// <summary>
    /// Comprueba las pantallas de estado del menu: la franja de controles en
    /// ingles, aplicar un ajuste y cambiar la dificultad.
    ///
    /// Las tres guardan al moverse, asi que la prueba escribe el archivo real de
    /// preferencias. Se respalda antes y se deja como estaba al terminar: los
    /// datos del jugador no son de la prueba.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria cada pantalla.</param>
    public static bool RunScreensTest(Node host)
    {
        string path = System.IO.Path.Combine(OS.GetUserDataDir(), "ajustes.json");
        bool existed = System.IO.File.Exists(path);
        string? original = existed ? System.IO.File.ReadAllText(path) : null;

        // Foto de los ajustes en memoria. Guardar reemplaza la instancia, asi
        // que el respaldo tiene que ser de los valores y no de la referencia.
        GameSettings before = GameFlow.Settings.Clamped();

        // El veredicto se arma en una variable y se devuelve al final: un
        // `return` dentro del `try` ya tendria el valor calculado cuando corre
        // el `finally`, y la restauracion tambien puede fallar (item 495).
        bool passed = false;

        try
        {
            // El ingles va primero: las otras dos comprobaciones montan
            // pantallas que quedan colgadas del menu hasta el fin del cuadro y
            // sus textos se colarian en el barrido del menu.
            bool englishOk = CheckEnglishTexts(host);
            bool settingsOk = CheckSettingsPanel(host, path);

            // Un solo objeto de ajustes: se mide con un panel montado y un
            // cambio hecho por otro dueno en el medio, asi que necesita su
            // propio turno y siembra su propio archivo.
            bool ownerOk = CheckSettingsShareOneObject(host, path);

            // Abrir y cerrar va despues de mover los controles: siembra su
            // propio archivo y cierra la pantalla por el boton de volver, asi
            // que necesita su propio turno y no comparte el panel anterior.
            bool openOk = CheckSettingsOpenKeepsStored(host, path);

            // El motivo del rechazo de una tecla va despues de las otras
            // mediciones: reasigna el mapa y lo deja como estaba.
            bool keysOk = CheckKeyReasons(host);

            // El aviso de la carga va despues por la misma razon: carga un
            // archivo con una fila desplazada y restaura el mapa.
            bool movedNoticeOk = CheckKeyMovedNotice(host);

            bool difficultyOk = CheckDifficultySelector(host, path);
            bool muteOk = CheckMuteOwner(host, path);
            bool seedOk = CheckSeedChoice(host);
            bool continueOk = CheckSeedKeptForNewGame();
            bool flightDifficultyOk = CheckFlightDifficultyFollowsSave(host);
            bool sceneWiringOk = CheckSceneProfileUsesSaveDifficulty();
            bool sceneFieldsOk = CheckSceneFieldsReachArguments();
            bool ownSystemOk = CheckOwnSystemSeed(host);
            passed = settingsOk && openOk && keysOk && difficultyOk && englishOk && muteOk && seedOk
                     && continueOk && flightDifficultyOk && sceneWiringOk && sceneFieldsOk && ownSystemOk
                     && ownerOk && movedNoticeOk;
        }
        catch (System.Exception error)
        {
            // El menu llama sin try: una excepcion que subiera dejaba la escena
            // girando hasta el tope, sin veredicto y con codigo 0 (item 483).
            // Una medicion que revienta es un fallo, no una escena colgada.
            GD.Print($"MENUTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            passed = false;
        }
        finally
        {
            // La restauracion escribe dos veces y estaba fuera de la guarda: la
            // excepcion del propio `finally` subia a `Menu._Ready`, que llama
            // sin try, y la escena quedaba viva hasta el tope sin veredicto
            // (item 495). El veredicto no se salva al restaurar mal: un fallo
            // aca deja la corrida en fallo y no convierte un rojo en verde.
            if (!RestorePlayerState(host, path, existed, original, before))
            {
                passed = false;
            }
        }

        return passed;
    }

    /// <summary>
    /// Deja los ajustes y el archivo de preferencias como estaban antes de la
    /// prueba.
    ///
    /// Las dos escrituras van cada una bajo su propia guarda: <paramref name="path"/>
    /// puede estar bloqueado o sin permiso, y una restauracion que revienta no
    /// puede llevarse la otra. Devuelve <c>false</c> si alguna fallo, y el
    /// mensaje dice cual se estaba haciendo.
    /// </summary>
    /// <param name="host">Nodo donde el menu monto las pantallas.</param>
    /// <param name="path">Archivo de preferencias que las mediciones escribieron.</param>
    /// <param name="existed">Si el jugador ya tenia archivo antes de la prueba.</param>
    /// <param name="original">Contenido del archivo del jugador, si existia.</param>
    /// <param name="before">Ajustes vigentes antes de la prueba.</param>
    private static bool RestorePlayerState(
        Node host, string path, bool existed, string? original, GameSettings before)
    {
        bool settingsOk = TryRestore("restaurando los ajustes del jugador", () =>
        {
            GameFlow.SaveSettings(before);

            // Volver el idioma del archivo no reescribe el menu que ya esta
            // montado: el panel se fue y el menu no se reconstruye hasta el
            // proximo cambio de escena.
            (host as Menu)?.RefreshTexts();
        });

        bool fileOk = TryRestore("restaurando el archivo de preferencias del jugador", () =>
        {
            if (existed)
            {
                System.IO.File.WriteAllText(path, original!);
            }
            else if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        });

        return settingsOk && fileOk;
    }

    /// <summary>
    /// Corre una restauracion y convierte su excepcion en un fallo impreso con
    /// el nombre de lo que se estaba haciendo.
    ///
    /// Sin esta guarda la excepcion subia desde el `finally` hasta
    /// <c>Menu._Ready</c>, que llama sin try, y la escena no daba veredicto
    /// (item 495). Devuelve <c>false</c>: restaurar mal es un fallo, no un
    /// detalle que se pueda tragar.
    /// </summary>
    /// <param name="what">Que se estaba haciendo, para el mensaje.</param>
    /// <param name="action">La restauracion a ejecutar.</param>
    private static bool TryRestore(string what, System.Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (System.Exception error)
        {
            GD.Print($"MENUTEST FALLIDO: excepcion {what}: {error.GetType().Name}: {error.Message}");
            return false;
        }
    }

    /// <summary>
    /// Mueve los controles del panel y lee lo que quedó guardado y lo que la
    /// pantalla muestra al lado de cada uno.
    ///
    /// Cada valor se eligio distinto del que la pantalla muestra al montarse
    /// (volumen 0 %, calor 0.25, warp 1x, sin silencio, paracaidas 85 %): si la
    /// pantalla no aplicara el control, el valor leido seguiría siendo el
    /// anterior y la comparacion lo delata.
    ///
    /// El valor aplicado de video se lee de la ventana y no del ajuste: en
    /// headless no hay ventana que redimensionar, y ahi la linea informa el modo
    /// real del entorno. Eso no es un fallo: el ajuste queda guardado y el
    /// entorno aplica lo que puede.
    ///
    /// La etiqueta de la fila del paracaidas tambien se mide aca, y se mide en el
    /// control: se lee antes y despues de cambiar de idioma, y las dos veces
    /// tiene que coincidir con la tabla activa. Un texto copiado a mano se queda
    /// en castellano y la segunda lectura lo delata.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    /// <param name="path">Archivo de preferencias que la pantalla escribe al moverse.</param>
    private static bool CheckSettingsPanel(Node host, string path)
    {
        // Antes de montar la pantalla se deja el resto de los controles en un
        // valor conocido, distinto del de fabrica, para que la comparacion de
        // abajo no dependa del archivo que traiga el jugador. Abrir la pantalla
        // no escribe nada (eso lo mide `MENUTEST ajustes_abrir`, la prueba del
        // hallazgo 16 de `analisis/REVISION-455.md`): aca se mide que el control
        // muestre el valor guardado y que moverlo lo guarde.
        const int storedParachute = 85;
        GameSettings seeded = GameFlow.Settings.Clamped();
        seeded.MasterVolume = 0;
        seeded.HeatDifficulty = 0.25;
        seeded.MaxPhysicsTimewarpIndex = 0;
        seeded.Muted = false;
        seeded.ParachuteDifficulty = storedParachute / 100.0;
        GameFlow.SaveSettings(seeded);

        var panel = new SettingsPanel();
        host.AddChild(panel);

        HSlider[] sliders = panel.FindChildren("*", "HSlider", true, false).Cast<HSlider>().ToArray();
        CheckButton[] mutes = panel.FindChildren("*", "CheckButton", true, false).Cast<CheckButton>().ToArray();
        var fullscreen = panel.FindChild("Fullscreen", true, false) as CheckButton;
        var resolution = panel.FindChild("Resolution", true, false) as OptionButton;
        var language = panel.FindChild("Language", true, false) as OptionButton;

        // La fila del paracaidas se ubica por el nombre que le pone la pantalla,
        // igual que las otras tres, y no por indice ni por posicion: la fila
        // puede cambiar de lugar sin que la prueba mienta, y borrarla tiene que
        // ponerse rojo. Es la unica puerta del jugador a
        // `ParachuteDifficulty`, asi que su ausencia se informa como fallo.
        var parachute = panel.FindChild("Parachute", true, false) as SpinBox;

        if (sliders.Length != 3 || mutes.Length != 2 || parachute is null || fullscreen is null
            || resolution is null || language is null)
        {
            GD.Print($"MENUTEST ajustes FALLIDO: deslizadores={sliders.Length} casillas={mutes.Length} " +
                     "paracaidas=" + (parachute is null ? "falta" : "ok") +
                     " pantalla_completa=" + (fullscreen is null ? "falta" : "ok") +
                     " resolucion=" + (resolution is null ? "falta" : "ok") +
                     " idioma=" + (language is null ? "falta" : "ok") +
                     " (se esperaban volumen, calor, warp, silencio, paracaidas, pantalla completa, resolucion e idioma)");
            panel.QueueFree();
            return false;
        }

        // Releer: el valor guardado tiene que aparecer en el control al montar la
        // pantalla. Se mide antes de mover nada, porque el primer control que
        // cambie vuelve a escribir el ajuste desde este mismo SpinBox.
        bool rereadOk = System.Math.Abs(parachute.Value - storedParachute) < 1e-9;

        // Orden de la pantalla: volumen, calor y warp.
        sliders[0].Value = 57;
        sliders[1].Value = 150;
        sliders[2].Value = 1;
        mutes[0].ButtonPressed = true;

        // El paracaidas se mueve por el valor del control, que es lo que emite
        // la senal que la pantalla escucha, al area que el jugador elige en
        // pasos de 5. No coincide con el valor guardado (85) ni con el de
        // fabrica (100), asi que un control que no guardara se delata.
        const int chosenParachute = 135;
        parachute.Value = chosenParachute;

        // La resolucion se elige por su texto, que es lo que ve el jugador, y no
        // por una posicion que la lista podria cambiar.
        const string chosen = "1920x1080";
        int chosenIndex = -1;

        for (int i = 0; i < resolution.ItemCount; i++)
        {
            if (resolution.GetItemText(i) == chosen)
            {
                chosenIndex = i;
            }
        }

        if (chosenIndex < 0)
        {
            GD.Print($"MENUTEST ajustes FALLIDO: el panel no ofrece la resolucion {chosen}");
            panel.QueueFree();
            return false;
        }

        // El boton de pantalla completa guarda al pulsarse; la resolucion guarda
        // con la senal que emite el desplegable al elegir.
        fullscreen.ButtonPressed = true;
        resolution.Selected = chosenIndex;
        resolution.EmitSignal(OptionButton.SignalName.ItemSelected, chosenIndex);

        // El idioma se elige por su etiqueta, igual que la resolucion: el
        // jugador busca "English", no una posicion. Se elige el que no esta
        // activo, asi la prueba sirve en los dos sentidos y no depende del
        // idioma con el que arranco la escena.
        Language before = Localization.Current;
        Language chosenLanguage = before == Language.English ? Language.Spanish : Language.English;

        string titleBefore = Localization.Get("settings.title");
        string sloganBefore = Slogan(before);
        string sloganChosen = Slogan(chosenLanguage);
        List<string> beforeTexts = TextsOf(panel);

        // La etiqueta de la fila del paracaidas sale de la clave vigente y no de
        // un texto copiado: se lee del control que el jugador ve, en el idioma
        // de arranque y otra vez despues de cambiarlo. Un literal escrito a
        // mano queda en castellano en los dos idiomas y la segunda mitad lo
        // delata; una prueba que leyera la fuente de la pantalla, en cambio,
        // pasaria con esa copia escondida.
        Label? parachuteLabel = RowLabel(parachute);
        string parachuteLabelTable = Localization.Get("settings.parachute");
        string parachuteLabelBefore = parachuteLabel?.Text ?? string.Empty;

        int languageIndex = -1;
        for (int i = 0; i < language.ItemCount; i++)
        {
            if (language.GetItemText(i) == LanguageLabel(chosenLanguage))
            {
                languageIndex = i;
            }
        }

        if (languageIndex < 0)
        {
            GD.Print($"MENUTEST ajustes FALLIDO: el panel no ofrece el idioma {chosenLanguage}");
            panel.QueueFree();
            return false;
        }

        language.Selected = languageIndex;
        language.EmitSignal(OptionButton.SignalName.ItemSelected, languageIndex);

        // Aplicado en el acto: la tabla activa y esta misma pantalla tienen que
        // estar en el idioma elegido sin cerrarla. El titulo cambia de "AJUSTES"
        // a "SETTINGS" o al reves, dos cadenas distintas en los dos idiomas.
        string titleAfter = Localization.Get("settings.title");
        List<string> afterTexts = TextsOf(panel);

        bool instantOk = Localization.Current == chosenLanguage
                         && titleAfter != titleBefore
                         && beforeTexts.Contains(titleBefore)
                         && afterTexts.Contains(titleAfter)
                         && !afterTexts.Contains(titleBefore);

        // Las filas de teclas tambien son texto de la tabla: el nombre de la
        // accion sale de `keys.action.*` y el de la tecla de `keys.key.*`. Si la
        // pantalla no las reescribiera al cambiar de idioma, quedarian en el
        // anterior. Los textos van escritos a mano y no leidos de la tabla: la
        // prueba mide lo que la pantalla muestra.
        string[] keysBefore = KeyRowTexts(before);
        string[] keysChosen = KeyRowTexts(chosenLanguage);
        bool keysOk = keysBefore.All(beforeTexts.Contains)
                      && keysChosen.All(afterTexts.Contains)
                      && !keysBefore.Any(afterTexts.Contains);

        // El menu sigue montado detras del panel y no se reconstruye al cerrar
        // los ajustes: sus textos tambien tienen que haber cambiado.
        List<string> hostTexts = TextsOf(host);
        bool menuOk = hostTexts.Contains(sloganChosen) && !hostTexts.Contains(sloganBefore);

        GameSettings settings = GameFlow.Settings;
        var wanted = new VideoResolution(1920, 1080);

        // La pantalla crecio con dos controles: si la columna minima no entra en
        // el viewport, el boton de volver queda fuera y los ajustes no se pueden
        // cerrar. La altura necesaria se lee del contenedor, no de una cifra
        // escrita a mano que envejezca con el proximo control.
        //
        // No alcanza con "entra por un pixel": el item 435 exige que la columna
        // deje al menos 8 px libres en cada lado, porque con uno solo una fila
        // nueva la empuja fuera y nadie lo ve. El 8 va escrito aca y no leido de
        // SettingsPanel: la prueba tiene que medir la regla, no copiarla de la
        // fuente que mide.
        const int requiredMargin = 8;
        Vector2 viewport = host.GetViewport().GetVisibleRect().Size;
        var column = panel.GetChildCount() > 1 ? panel.GetChild(1) as VBoxContainer : null;
        Rect2 columnRect = column is null
            ? new Rect2(0, 0, float.MaxValue, float.MaxValue)
            : OccupiedRect(column);
        int columnMargin = column is null ? int.MinValue : SmallestMargin(columnRect, viewport);
        bool fitsOk = column is not null
                      && InsideScreen(columnRect, viewport)
                      && columnMargin >= requiredMargin;

        bool volumeOk = System.Math.Abs(settings.MasterVolume - 0.57) < 1e-9
                        && ValueText(sliders[0]) == $"{57}%";

        // El texto esperado se arma con el mismo formato que usa la pantalla y
        // no con un separador escrito a mano: el juego formatea con la cultura
        // de la maquina, y la prueba tiene que medir el valor, no la coma.
        bool heatOk = System.Math.Abs(settings.HeatDifficulty - 1.50) < 1e-9
                      && ValueText(sliders[1]) == $"x{1.50:0.00}";
        bool warpOk = settings.MaxPhysicsTimewarpIndex == 1
                      && ValueText(sliders[2]) == "2x";

        // La prueba mide el ajuste en el nucleo y no el texto del control: el
        // valor del SpinBox ya era 135 cuando se movio, asi que leerlo de vuelta
        // no probaria nada. Lo que tiene que haber cambiado es lo que el juego
        // usa para escalar el area de los paracaidas.
        bool parachuteOk = System.Math.Abs(settings.ParachuteDifficulty - chosenParachute / 100.0) < 1e-9;

        bool muteOk = settings.Muted && AudioServer.IsBusMute(0);
        bool videoOk = settings.Fullscreen && settings.Resolution == wanted;

        // La linea `Aplicado:` tiene que decir el video de la ventana en el
        // momento de leerla, no el que la ventana tenia cuando el control
        // guardo. Es el defecto V3 de `analisis/C08-VENTANA-RESULTADO.md`: al
        // elegir 1920x1080 la ventana ya medía 1920x1080 y la linea seguia
        // diciendo `Aplicado: Windowed 1280x720` hasta reabrir el panel.
        //
        // Se mide en dos tiempos. El primero compara el texto con la ventana:
        // en una corrida con ventana eso es el literal del defecto, y sin
        // ventana (`--headless`) la comparacion sigue midiendo que la linea no
        // se quede con un valor que la ventana ya no tiene.
        //
        // El segundo planta el texto viejo que el defecto mostraba y pide el
        // aviso de tamano que emite la ventana: la linea tiene que volver a
        // leer la ventana sin cerrar el panel. Sin ventana la senal no llega
        // sola, asi que esta mitad es la que deja el defecto en rojo siempre.
        var videoLabel = panel.FindChild("VideoApplied", true, false) as Label;
        string videoLine = $"{Localization.Get("settings.applied")}: {GameFlow.ActualVideo()}";
        bool videoLineOk = videoLabel is not null && videoLabel.Text == videoLine;

        bool videoRefreshOk = false;

        if (videoLabel is not null)
        {
            videoLabel.Text = $"{Localization.Get("settings.applied")}: Windowed 1280x720";
            panel.GetWindow().EmitSignal(Window.SignalName.SizeChanged);
            videoRefreshOk = videoLabel.Text == videoLine;
        }

        GD.Print($"MENUTEST ajustes_video rotulo=\"{videoLabel?.Text}\" " +
                 $"real=\"{GameFlow.ActualVideo()}\" coincide={videoLineOk} " +
                 $"refresco={videoRefreshOk} ok={videoLineOk && videoRefreshOk}");

        // El control guarda al moverse, sin boton de confirmar: el archivo tiene
        // que llevar los valores nuevos, no los de fabrica.
        GameSettings stored = GameSettingsStore.Load(path);
        bool storedOk = System.Math.Abs(stored.MasterVolume - 0.57) < 1e-9
                        && System.Math.Abs(stored.HeatDifficulty - 1.50) < 1e-9
                        && stored.MaxPhysicsTimewarpIndex == 1
                        && System.Math.Abs(stored.ParachuteDifficulty - chosenParachute / 100.0) < 1e-9
                        && stored.Muted
                        && stored.Fullscreen
                        && stored.Resolution == wanted
                        && stored.UiLanguage == chosenLanguage;

        GD.Print($"MENUTEST ajustes volumen={settings.MasterVolume:0.00}/{ValueText(sliders[0])} " +
                 $"calor={settings.HeatDifficulty:0.00}/{ValueText(sliders[1])} " +
                 $"warp={settings.MaxPhysicsTimewarpIndex}/{ValueText(sliders[2])} " +
                 $"paracaidas={settings.ParachuteDifficulty:0.00}/{chosenParachute} " +
                 $"silencio={settings.Muted} bus={AudioServer.IsBusMute(0)} " +
                 $"pantalla_completa={settings.Fullscreen} resolucion={settings.Resolution} " +
                 $"aplicado=\"{GameFlow.ActualVideo()}\" " +
                 $"ancho={Measure(columnRect.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(columnRect.Size.Y)}/{Measure(viewport.Y)} " +
                 $"margen={columnMargin} " +
                 $"guardado={storedOk} volumen_ok={volumeOk} calor_ok={heatOk} warp_ok={warpOk} " +
                 $"paracaidas_ok={parachuteOk} releido={rereadOk} " +
                 $"silencio_ok={muteOk} video_ok={videoOk} alto_ok={fitsOk}");

        GD.Print($"MENUTEST idioma antes={before} elegido={chosenLanguage} aplicado={Localization.Current} " +
                 $"texto_antes=\"{titleBefore}\" texto_despues=\"{titleAfter}\" " +
                 $"cambio={instantOk} filas_cambio={keysOk} menu_cambio={menuOk} guardado={stored.UiLanguage}");

        // La etiqueta se compara con la tabla activa en cada momento: el texto
        // de la tabla cambia con el idioma, y el de la fila tiene que haberlo
        // seguido. La segunda comparacion exige ademas que los dos textos de la
        // tabla sean distintos, para que el cambio de idioma no pase de largo.
        string parachuteLabelTableAfter = Localization.Get("settings.parachute");
        string parachuteLabelAfter = parachuteLabel?.Text ?? string.Empty;
        bool parachuteLabelOk = parachuteLabel is not null
                                && parachuteLabelBefore == parachuteLabelTable
                                && parachuteLabelAfter == parachuteLabelTableAfter
                                && parachuteLabelTable != parachuteLabelTableAfter;

        GD.Print($"MENUTEST ajustes_fila idioma_antes={before} idioma_despues={Localization.Current} " +
                 $"etiqueta_antes=\"{parachuteLabelBefore}\" tabla_antes=\"{parachuteLabelTable}\" " +
                 $"etiqueta_despues=\"{parachuteLabelAfter}\" tabla_despues=\"{parachuteLabelTableAfter}\" " +
                 $"ok={parachuteLabelOk}");

        // No se llama a Close: la pantalla vuelve a guardar al cerrarse y ya se
        // midio el guardado de cada control.
        panel.QueueFree();

        return volumeOk && heatOk && warpOk && muteOk && videoOk && storedOk && fitsOk
               && parachuteOk && rereadOk && instantOk && keysOk && menuOk && parachuteLabelOk
               && videoLineOk && videoRefreshOk;
    }

    /// <summary>
    /// Abrir y cerrar los ajustes no puede cambiar nada de lo guardado.
    ///
    /// La sonda de la unidad 462 midio el defecto: al refrescar, cada control que
    /// cambiaba emitia su senal, la llamada a `Apply` que disparaba escribia el
    /// paracaidas con el valor que el `SpinBox` tenia en ese momento —el minimo,
    /// 25— y abrir Ajustes dejaba `ParachuteDifficulty` en 0,25 en el archivo del
    /// jugador. Es el hallazgo 16 de `analisis/REVISION-455.md`.
    ///
    /// El caso es el mismo que midio la sonda: un valor sembrado que el control
    /// no tiene al construirse (1,35 = 135 %) y el resto de los controles tambien
    /// fuera de fabrica. Se compara el texto del archivo antes y despues, y no
    /// solo el ajuste en memoria, porque el defecto escribia el archivo desde
    /// `Refresh` sin esperar al cierre. Al final se pulsa el boton de volver, que
    /// es el camino del jugador y el unico que vuelve a guardar: esa segunda
    /// comparacion mide `Close`.
    ///
    /// El control tiene que mostrar el valor guardado. Sin esa mitad, un refresco
    /// que no poblara nada tambien dejaria el archivo intacto, y el jugador veria
    /// los valores de fabrica al abrir la pantalla.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    /// <param name="path">Archivo de preferencias que la pantalla escribe al moverse.</param>
    private static bool CheckSettingsOpenKeepsStored(Node host, string path)
    {
        const int storedParachute = 135;

        GameSettings seeded = GameFlow.Settings.Clamped();
        seeded.MasterVolume = 0.42;
        seeded.HeatDifficulty = 1.20;
        seeded.MaxPhysicsTimewarpIndex = 2;
        seeded.Muted = false;
        seeded.ParachuteDifficulty = storedParachute / 100.0;
        GameFlow.SaveSettings(seeded);

        string textBefore = System.IO.File.ReadAllText(path);

        var panel = new SettingsPanel();
        host.AddChild(panel);

        var parachute = panel.FindChild("Parachute", true, false) as SpinBox;
        HSlider[] sliders = panel.FindChildren("*", "HSlider", true, false).Cast<HSlider>().ToArray();

        bool rereadOk = parachute is not null
                        && sliders.Length == 3
                        && System.Math.Abs(parachute.Value - storedParachute) < 1e-9
                        && ValueText(sliders[0]) == $"{42}%"
                        && ValueText(sliders[1]) == $"x{1.20:0.00}";

        bool storedOnOpenOk = System.Math.Abs(
            GameSettingsStore.Load(path).ParachuteDifficulty - storedParachute / 100.0) < 1e-9;

        bool fileOnOpenOk = System.IO.File.ReadAllText(path) == textBefore;

        // El boton de volver es el del jugador: vuelve a guardar al cerrar.
        Button? back = panel.FindChildren("*", "Button", true, false)
            .Cast<Button>()
            .FirstOrDefault(candidate => candidate.Text == Localization.Get("settings.back"));

        back?.EmitSignal(BaseButton.SignalName.Pressed);

        if (back is null)
        {
            panel.QueueFree();
        }

        GameSettings after = GameSettingsStore.Load(path);
        bool storedOnCloseOk = System.Math.Abs(after.ParachuteDifficulty - storedParachute / 100.0) < 1e-9;
        bool fileOnCloseOk = System.IO.File.ReadAllText(path) == textBefore;
        bool othersOk = System.Math.Abs(after.MasterVolume - 0.42) < 1e-9
                        && System.Math.Abs(after.HeatDifficulty - 1.20) < 1e-9
                        && after.MaxPhysicsTimewarpIndex == 2
                        && !after.Muted;

        bool ok = back is not null && rereadOk && storedOnOpenOk && fileOnOpenOk
                  && storedOnCloseOk && fileOnCloseOk && othersOk;

        GD.Print($"MENUTEST ajustes_abrir paracaidas={storedParachute / 100.0:0.00} " +
                 $"control={(parachute is null ? "falta" : $"{parachute.Value:0}")} " +
                 $"abrir_ok={storedOnOpenOk} archivo_abrir_ok={fileOnOpenOk} " +
                 $"cerrar_ok={storedOnCloseOk} archivo_cerrar_ok={fileOnCloseOk} " +
                 $"resto_ok={othersOk} releido={rereadOk} ok={ok}");

        return ok;
    }

    /// <summary>
    /// Los ajustes son un solo objeto: el panel y el juego comparten la
    /// instancia vigente, y un cambio hecho por otro dueno sobrevive al proximo
    /// `Apply` de la pantalla.
    ///
    /// Es el hallazgo 7 de `analisis/REVISION-466.md`. La pantalla tomaba una
    /// copia recortada al montarse y cada guardado reemplazaba la instancia
    /// global, asi que a partir del primer guardado habia dos objetos de
    /// ajustes: el panel escribia el suyo y el juego leia o escribia otro.
    /// Cualquier cambio de un tercero en el medio desaparecia con el guardado
    /// siguiente del panel.
    ///
    /// Los dos duenos se miden por su camino real y no por un metodo interno de
    /// la pantalla: la tecla de silencio se aprieta con `Main.ApplyMuteKey`, que
    /// es el despacho del jugador, y el panel se maneja moviendo su deslizador
    /// y su `SpinBox`, que es la senal que la pantalla escucha. `Apply` no
    /// escribe `Muted`, asi que la unica forma de que el silencio desaparezca es
    /// que el panel guarde otra instancia. El silencio se aprieta despues de
    /// montar la pantalla: al reves, la copia ya nace con el valor y la prueba
    /// pasa sin que la instancia sea una sola.
    ///
    /// La segunda mitad es la referencia: se toma `GameFlow.Settings` antes de
    /// montar la pantalla, como lo hace cualquier lector, y despues del guardado
    /// del panel tiene que ser el mismo objeto y llevar los valores nuevos. Con
    /// la instancia reemplazada, el que la tomo se queda con los viejos.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    /// <param name="path">Archivo de preferencias que la pantalla escribe al moverse.</param>
    private static bool CheckSettingsShareOneObject(Node host, string path)
    {
        GameSettings seeded = GameFlow.Settings.Clamped();
        seeded.Muted = false;
        seeded.MasterVolume = 0.8;
        seeded.ParachuteDifficulty = 1.0;
        GameFlow.SaveSettings(seeded);

        GameSettings held = GameFlow.Settings;

        var panel = new SettingsPanel();
        host.AddChild(panel);

        HSlider[] sliders = panel.FindChildren("*", "HSlider", true, false).Cast<HSlider>().ToArray();
        var parachute = panel.FindChild("Parachute", true, false) as SpinBox;

        if (sliders.Length != 3 || parachute is null)
        {
            GD.Print($"MENUTEST ajustes_dueno FALLIDO: deslizadores={sliders.Length} " +
                     "paracaidas=" + (parachute is null ? "falta" : "ok"));
            panel.QueueFree();
            return false;
        }

        // 1. Un solo objeto: el guardado del panel llega a la instancia que ya
        //    tenia en la mano cualquier otro lector.
        sliders[0].Value = 33;
        bool sameObject = ReferenceEquals(held, GameFlow.Settings)
                          && System.Math.Abs(held.MasterVolume - 0.33) < 1e-9;

        // 2. El silencio lo escribe la tecla, fuera del panel; el paracaidas se
        //    mueve despues y pasa por `Apply` + `Persist`.
        bool mutedByKey = Main.ApplyMuteKey(Key.F2, out bool muted) && muted;
        parachute.Value = 145;

        bool survived = mutedByKey
                        && GameFlow.Settings.Muted
                        && AudioServer.IsBusMute(0)
                        && System.Math.Abs(GameFlow.Settings.ParachuteDifficulty - 1.45) < 1e-9;

        bool stored = GameSettingsStore.Load(path).Muted;

        panel.QueueFree();

        bool ok = sameObject && survived && stored;

        GD.Print($"MENUTEST ajustes_dueno mismo_objeto={sameObject} tecla={mutedByKey} " +
                 $"silencio={GameFlow.Settings.Muted} bus={AudioServer.IsBusMute(0)} " +
                 $"paracaidas={GameFlow.Settings.ParachuteDifficulty:0.00} " +
                 $"volumen={GameFlow.Settings.MasterVolume:0.00} sobrevive={survived} " +
                 $"guardado={stored} ok={ok}");

        return ok;
    }

    /// <summary>
    /// El panel explica el motivo del rechazo de una tecla: la que reserva el
    /// juego no dice lo mismo que la que ya usa otra accion.
    ///
    /// La fila se ubica por el nombre de la tecla que muestra su boton, que es
    /// el texto que ve el jugador, y la captura se arma pulsando ese boton y se
    /// resuelve con <c>_UnhandledKeyInput</c>, la misma puerta que abre el
    /// motor: no se llama a ningun metodo interno de la pantalla. Los textos van
    /// escritos a mano y el idioma se fija en espanol, porque lo que se mide es
    /// la frase que lee el jugador.
    ///
    /// Shift y P estan en `KeyBindings.Reserved`; Q es la tecla del cardan, una
    /// accion del mapa. Antes las dos respuestas eran la misma frase y el
    /// jugador no sabia si la tecla era del juego o de otra accion.
    ///
    /// Atar una tecla valida guarda el mapa en el archivo real (`teclas.json`);
    /// por eso el archivo y el mapa en memoria se respaldan y se dejan como
    /// estaban.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    private static bool CheckKeyReasons(Node host)
    {
        const KeyAction action = KeyAction.TimeWarpUp;
        const string reservedShift = "La tecla Shift esta reservada por el juego.";
        const string reservedP = "La tecla P esta reservada por el juego.";
        const string takenQ = "La tecla Q ya hace otra cosa.";
        const string saved = "Guardado.";

        string path = GameFlow.KeyBindingsPath;
        bool existed = System.IO.File.Exists(path);
        string? original = existed ? System.IO.File.ReadAllText(path) : null;

        // El mapa vigente se respalda en un archivo temporal, el mismo camino
        // que usa el autotest de vuelo: `KeyMap` no expone una forma de
        // reinstalar la tabla que traia el jugador.
        string snapshot = System.IO.Path.Combine(
            OS.GetTempDir(), $"ors-teclas-{System.Guid.NewGuid():N}.json");
        KeyMap.Save(snapshot);

        Language previous = Localization.Current;

        try
        {
            PinLanguage(Language.Spanish);
            KeyMap.ResetAll();

            var panel = new SettingsPanel();
            host.AddChild(panel);

            // La fila se ubica por la tecla que muestra su boton; el mapa de
            // fabrica deja "T" en esta accion.
            Button? row = panel.FindChildren("*", "Button", true, false)
                .Cast<Button>()
                .FirstOrDefault(button => button.Text == KeyMap.Label(action));

            if (row is null)
            {
                GD.Print($"MENUTEST teclas FALLIDO: falta la fila de {action}");
                panel.Free();
                return false;
            }

            row.EmitSignal(BaseButton.SignalName.Pressed);

            // Un rechazo deja la captura armada: el jugador reintenta sin
            // volver a pulsar el boton.
            SendKey(panel, Key.Shift);
            List<string> afterShift = TextsOf(panel);
            SendKey(panel, Key.P);
            List<string> afterP = TextsOf(panel);
            SendKey(panel, Key.Q);
            List<string> afterQ = TextsOf(panel);

            // La reservada y la ocupada no comparten frase, y la frase anterior
            // no queda en pantalla: la linea de estado se reescribe, no se suma.
            bool shiftOk = afterShift.Contains(reservedShift) && !afterShift.Contains(takenQ);
            bool pOk = afterP.Contains(reservedP) && !afterP.Contains(reservedShift);
            bool qOk = afterQ.Contains(takenQ) && !afterQ.Contains(reservedP);

            // Ningun rechazo toca el mapa: la accion conserva su tecla, las
            // reservadas no entran al indice y el cardan sigue en la suya.
            bool keptOk = KeyMap.KeyFor(action) == Key.T
                          && KeyMap.ActionFor(Key.P) is null
                          && KeyMap.ActionFor(Key.Shift) is null
                          && KeyMap.ActionFor(Key.Q) == KeyAction.Gimbal
                          && KeyMap.KeyFor(KeyAction.Gimbal) == Key.Q;

            // Una tecla valida si se ata, se guarda y no mueve el resto.
            SendKey(panel, Key.Z);
            bool boundOk = KeyMap.KeyFor(action) == Key.Z
                           && KeyMap.ActionFor(Key.Z) == action
                           && KeyMap.ActionFor(Key.T) is null
                           && KeyMap.KeyFor(KeyAction.TimeWarpDown) == Key.Comma
                           && KeyMap.KeyFor(KeyAction.Separate) == Key.Space
                           && KeyMap.KeyFor(KeyAction.Gimbal) == Key.Q;

            KeyBindings stored = KeyBindingsStore.Load(path);
            bool savedOk = stored.KeyFor(action) == "Z"
                           && stored.KeyFor(KeyAction.TimeWarpDown) == "Comma"
                           && stored.KeyFor(KeyAction.Gimbal) == "Q";
            bool statusOk = TextsOf(panel).Contains(saved);

            bool ok = shiftOk && pOk && qOk && keptOk && boundOk && savedOk && statusOk;

            GD.Print($"MENUTEST teclas shift={shiftOk} reservada=\"{reservedShift}\" " +
                     $"p={pOk} q={qOk} conflicto=\"{takenQ}\" mapa_intacto={keptOk} " +
                     $"atada={boundOk} guardada={savedOk} estado={statusOk} ok={ok}");

            panel.Free();
            return ok;
        }
        finally
        {
            KeyMap.Load(snapshot);
            System.IO.File.Delete(snapshot);

            if (existed)
            {
                System.IO.File.WriteAllText(path, original!);
            }
            else if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }

            PinLanguage(previous);
        }
    }

    /// <summary>
    /// Mide el aviso de la carga de teclas: un archivo donde una fila reparada
    /// desplaza a una valida tiene que dejar la linea de estado del panel
    /// diciendo cual se movio, y un archivo sin filas movidas no deja aviso.
    ///
    /// Es la deuda 3 del informe `REVISION-488.md`: con
    /// <c>{"Transfer":"Shift","Save":"G"}</c> la reparada toma G y `Save` cae a
    /// F5, que es lo que la politica del 482 hace a proposito. El jugador no se
    /// enteraba; ahora lo lee. La frase va escrita a mano y el idioma se fija en
    /// espanol, como en la prueba del rechazo.
    ///
    /// El hallazgo 2 de `REVISION-501.md` agrega el otro extremo: el aviso
    /// describe la ultima carga, asi que se retira cuando el mapa deja de ser el
    /// que esa carga dejo. Reasignar a mano la accion desplazada o guardar el
    /// mapa lo borran; un rechazo y una segunda apertura sin tocar nada lo
    /// conservan, porque ahi el mapa sigue siendo el de la carga.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    private static bool CheckKeyMovedNotice(Node host)
    {
        const string notice = "Al cargar las teclas se movio Guardar partida (F5).";
        const string saving = "Los cambios se aplican y se guardan al momento. Puedes volver a cambiar cada opción aquí.";
        const string duplicate = "Los cambios se guardan solos.";
        bool InitialStatusIsClean(List<string> texts) => texts.Contains(saving) && !texts.Contains(duplicate);

        // El mapa vigente se respalda en un archivo temporal: no hay otra forma
        // de devolver a `KeyMap` la tabla que traia el jugador.
        string snapshot = System.IO.Path.Combine(
            OS.GetTempDir(), $"ors-teclas-vigentes-{System.Guid.NewGuid():N}.json");
        string source = System.IO.Path.Combine(
            OS.GetTempDir(), $"ors-teclas-{System.Guid.NewGuid():N}.json");
        string stored = System.IO.Path.Combine(
            OS.GetTempDir(), $"ors-teclas-guardadas-{System.Guid.NewGuid():N}.json");

        Language previous = Localization.Current;

        try
        {
            KeyMap.Save(snapshot);

            System.IO.File.WriteAllText(
                source,
                "{\"Version\": 1, \"Bindings\": {\"Transfer\": \"Shift\", \"Save\": \"G\"}}");
            KeyMap.Load(source);

            // La carga informa la fila y el mapa quedo con la reparacion del
            // 482: la valida desplazada vuelve a su fabrica.
            int movedCount = KeyMap.Moved.Count;
            bool movedOk = movedCount == 1 && KeyMap.Moved[0] == KeyAction.Save;
            bool mapOk = KeyMap.KeyFor(KeyAction.Transfer) == Key.G
                         && KeyMap.KeyFor(KeyAction.Save) == Key.F5;

            PinLanguage(Language.Spanish);
            var panel = new SettingsPanel();
            host.AddChild(panel);
            bool noticeOk = TextsOf(panel).Contains(notice);
            panel.Free();

            // El aviso que si corresponde no se pierde: con el mapa intacto, una
            // segunda apertura de Ajustes lo sigue mostrando.
            var again = new SettingsPanel();
            host.AddChild(again);
            bool keptOk = TextsOf(again).Contains(notice);
            again.Free();

            // Un rechazo no cambia el mapa, asi que tampoco retira el aviso.
            bool refusedOk = !KeyMap.TryBind(KeyAction.Save, Key.P, out KeyRefusal refused)
                             && refused == KeyRefusal.Reserved
                             && KeyMap.Moved.Count == 1;

            // Reasignar a mano la accion que la carga movio: el mapa ya no es el
            // de la carga y el aviso se retira.
            bool rebound = KeyMap.TryBind(KeyAction.Save, Key.F3, out KeyRefusal reboundRefusal)
                           && reboundRefusal == KeyRefusal.None
                           && KeyMap.KeyFor(KeyAction.Save) == Key.F3;
            var reboundPanel = new SettingsPanel();
            host.AddChild(reboundPanel);
            List<string> reboundTexts = TextsOf(reboundPanel);
            bool rebindOk = rebound
                            && !reboundTexts.Contains(notice)
                            && InitialStatusIsClean(reboundTexts);
            reboundPanel.Free();

            // Otra carga vuelve a dejar el aviso, y guardar el mapa lo retira:
            // el archivo pasa a decir lo mismo que el mapa, asi que la fila que
            // la carga movio ya no se informa.
            KeyMap.Load(source);
            bool reloadOk = KeyMap.Moved.Count == 1;
            KeyMap.Save(stored);
            var savedPanel = new SettingsPanel();
            host.AddChild(savedPanel);
            List<string> savedTexts = TextsOf(savedPanel);
            bool saveOk = System.IO.File.Exists(stored)
                          && KeyMap.Moved.Count == 0
                          && !savedTexts.Contains(notice)
                          && InitialStatusIsClean(savedTexts);
            savedPanel.Free();

            // Sin filas movidas el pie no inventa avisos ni repite la
            // explicación de guardado de la cabecera.
            KeyMap.Load(snapshot);
            var clean = new SettingsPanel();
            host.AddChild(clean);
            List<string> cleanTexts = TextsOf(clean);
            bool cleanOk = InitialStatusIsClean(cleanTexts) && !cleanTexts.Contains(notice);
            clean.Free();

            bool ok = movedOk && mapOk && noticeOk && keptOk && refusedOk && rebindOk
                      && reloadOk && saveOk && cleanOk;
            GD.Print($"MENUTEST teclas_aviso movidas={movedCount} mapa={mapOk} " +
                     $"aviso={noticeOk} repetido={keptOk} rechazo={refusedOk} " +
                     $"reasignada={rebindOk} recargada={reloadOk} guardado={saveOk} " +
                     $"limpio={cleanOk} ok={ok}");

            return ok;
        }
        finally
        {
            KeyMap.Load(snapshot);

            foreach (string path in new[] { snapshot, source, stored })
            {
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }

            PinLanguage(previous);
        }
    }

    /// <summary>
    /// Pulsa una tecla con una captura abierta. Es la puerta que abre el motor
    /// para la tecla fisica: la pantalla lee la captura y la resuelve ahi.
    /// </summary>
    private static void SendKey(SettingsPanel panel, Key key)
        => panel._UnhandledKeyInput(new InputEventKey { Pressed = true, Keycode = key });
    /// <summary>
    /// Los cuatro textos de las dos filas de teclas que la prueba mide: el
    /// nombre de la accion y su tecla. Coma baja el tiempo y Espacio separa la
    /// etapa, que es el mapa de fabrica. Van escritos a mano, como el lema del
    /// menu, para no copiar la expectativa de la misma tabla que se mide.
    /// </summary>
    private static string[] KeyRowTexts(Language language) => language == Language.English
        ? new[] { "Time warp down", "Comma", "Separate stage", "Space" }
        : new[] { "Bajar tiempo", "Coma", "Separar etapa", "Espacio" };

    /// <summary>
    /// Elige dos niveles de dificultad seguidos y comprueba que la eleccion
    /// quede guardada, que la marca se mueva de un boton al otro y que el preset
    /// que el juego va a usar sea el del nivel elegido.
    ///
    /// Se elige primero Normal y después Realista —los dos sin acento en el
    /// nombre— para no depender de la dificultad que traiga el archivo del
    /// jugador: si el primer clic no se aplicara, la segunda comparacion no
    /// distinguiria entre "no cambio" y "ya estaba".
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    /// <param name="path">Archivo de preferencias que la pantalla escribe al elegir.</param>
    private static bool CheckDifficultySelector(Node host, string path)
    {
        // El nivel se pulsa por el nombre que ve el jugador y la linea de abajo
        // compara contra el texto espanol: se fija el idioma para medir las
        // palabras y no lo que la pantalla de ajustes dejo elegido un rato
        // antes. El ingles lo mide `CheckEnglishTexts`, con su propia linea.
        Language previous = Localization.Current;
        PinLanguage(Language.Spanish);

        var panel = new DifficultySelector();
        host.AddChild(panel);

        // Geometria del selector: el panel es un CanvasLayer, no un contenedor
        // con rect propio, asi que se mide su columna —la que apila titulo,
        // ayuda, cuatro niveles y el boton de volver— contra el viewport real.
        // Antes la pantalla no imprimia ninguna medida y un selector que se
        // saliera del lienzo pasaba en verde.
        Vector2 viewport = host.GetViewport().GetVisibleRect().Size;
        var column = panel.GetChildren().OfType<VBoxContainer>().FirstOrDefault();
        Rect2 columnRect = column is null
            ? new Rect2(0, 0, float.MaxValue, float.MaxValue)
            : OccupiedRect(column);
        int columnMargin = column is null ? int.MinValue : SmallestMargin(columnRect, viewport);
        bool fits = column is not null && InsideScreen(columnRect, viewport);

        bool normalClicked = ClickLevel(panel, "Normal");
        Difficulty afterNormal = GameFlow.Settings.Difficulty;

        bool realisticClicked = ClickLevel(panel, "Realista");
        Difficulty afterRealistic = GameFlow.Settings.Difficulty;

        // El preset es lo que escala las piezas nuevas del editor y el sistema
        // solar al construirlo: se lee del nucleo con la dificultad guardada.
        DifficultyPreset preset = DifficultyPresets.For(afterRealistic);

        string marked = MarkedLevel(panel);

        // El boton guarda al elegir: el archivo tiene que llevar el nivel nuevo.
        Difficulty stored = GameSettingsStore.Load(path).Difficulty;

        bool ok = normalClicked && afterNormal == Difficulty.Normal
                  && realisticClicked && afterRealistic == Difficulty.Realistic
                  && stored == Difficulty.Realistic
                  && preset.Difficulty == Difficulty.Realistic
                  && preset.IspMultiplier == 1.5
                  && preset.SystemScale == 20.0
                  && marked == "Realista"
                  && fits;

        GD.Print($"MENUTEST dificultad primero={afterNormal} despues={afterRealistic} guardado={stored} " +
                 $"preset={preset.Difficulty} isp={preset.IspMultiplier:0.##} " +
                 $"sistema={preset.SystemScale:0.##} marcada={(marked.Length == 0 ? "ninguna" : marked)} ok={ok}");
        GD.Print($"MENUTEST dificultad medida " +
                 $"ancho={Measure(columnRect.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(columnRect.Size.Y)}/{Measure(viewport.Y)} " +
                 $"margen={columnMargin} entra={fits}");

        panel.QueueFree();
        PinLanguage(previous);

        return ok;
    }

    /// <summary>
    /// Fija el idioma en las dos tablas y en las preferencias a la vez.
    ///
    /// Con `Localization.SetLanguage` solo no alcanza: las pantallas guardan al
    /// construirse y al moverse, y guardar reaplica el idioma GUARDADO
    /// (<see cref="GameFlow.SaveSettings"/>). Con las tablas en un idioma y el
    /// archivo en otro, la pantalla que se mide volveria al idioma del archivo
    /// a mitad de la medicion, o al reves. Las dos cosas se mueven juntas o la
    /// medicion miente.
    /// </summary>
    private static void PinLanguage(Language language)
    {
        var settings = GameFlow.Settings.Clamped();
        settings.UiLanguage = language;
        GameFlow.SaveSettings(settings);
    }

    /// <summary>
    /// Literales en espanol que la interfaz en ingles no puede mostrar: los
    /// nombres de tecla que la franja de controles escribia a mano, los
    /// nombres de nivel del selector de dificultad y el boton de carrera del
    /// menu (item 572). <c>Dificil</c> va sin tilde porque la comparacion
    /// ignora las tildes.
    /// </summary>
    private static readonly string[] LeftoversInEnglish =
    {
        "Coma",
        "Espacio",
        "Retroceso",
        "Normal",
        "Realista",
        "Dificil",
        "Naves",
        "Carrera",
    };

    /// <summary>
    /// Comprueba que la interfaz en ingles no muestre ninguno de los literales
    /// espanoles que el item 417 paso a la tabla: la franja de controles (las
    /// filas de accion y tecla que escribe la pantalla de ajustes), el selector
    /// de dificultad, los nombres de las naves de ejemplo y el boton de carrera
    /// (item 572).
    ///
    /// Las tres pantallas se montan de verdad y se recorren sus etiquetas y
    /// botones: no se le pregunta a la tabla que texto tiene, se lee lo que la
    /// pantalla muestra. El nombre de cada nave se busca por su clave para que
    /// una tecla sin traducir no cuente como exito.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria cada pantalla.</param>
    private static bool CheckEnglishTexts(Node host)
    {
        Language previous = Localization.Current;
        var found = new List<string>();
        int franja = 0;
        int levels = 0;
        bool shipsOk = false;
        bool careerOk = false;
        bool tableOk = false;

        try
        {
            PinLanguage(Language.English);
            (host as Menu)?.RefreshTexts();

            // Nombres de las naves de ejemplo, como los pinta el menu.
            List<string> menu = TextsOf(host);
            shipsOk = true;
            foreach (string key in new[] { "ship.service", "ship.heavyLift" })
            {
                shipsOk &= menu.Contains(Localization.Get(key));
            }

            // El boton de carrera (item 572): con la interfaz en ingles tiene
            // que pedir su clave a la tabla como los otros seis.
            careerOk = menu.Contains(Localization.Get("menu.career"));

            Scan(menu, "naves", found);

            // Franja de controles: una fila por accion con el nombre y la tecla.
            var settings = new SettingsPanel();
            host.AddChild(settings);
            List<string> rows = TextsOf(settings);
            franja = rows.Count;
            Scan(rows, "franja", found);
            settings.Free();

            // Selector de dificultad: titulo, ayuda, cuatro niveles y estado.
            var difficulty = new DifficultySelector();
            host.AddChild(difficulty);
            List<string> shown = TextsOf(difficulty);
            levels = shown.Count;
            Scan(shown, "dificultad", found);
            difficulty.Free();

            // Que el barrido mire filas de verdad: la franja tiene que llevar el
            // nombre de tecla que la tabla da en ingles y el selector su titulo.
            // Sin esto, una pantalla que no dibujara sus filas pasaria el
            // barrido por vacia, no por traducida.
            tableOk = rows.Contains(Localization.Get("keys.key.comma"))
                      && rows.Contains(Localization.Get("keys.key.space"))
                      && shown.Contains(Localization.Get("difficulty.title"));
        }
        finally
        {
            PinLanguage(previous);
        }

        bool ok = shipsOk && careerOk && tableOk && franja > 0 && levels > 0 && found.Count == 0;

        GD.Print($"MENUTEST ingles franja={franja} dificultad={levels} naves={shipsOk} " +
                 $"carrera={careerOk} tabla={tableOk} halladas=\"{string.Join(",", found)}\" ok={ok}");

        return ok;
    }

    /// <summary>Anota cada literal espanol encontrado en los textos de una pantalla.</summary>
    private static void Scan(List<string> texts, string screen, List<string> found)
    {
        foreach (string text in texts)
        {
            foreach (string leftover in LeftoversInEnglish)
            {
                if (WithoutAccents(text).Contains(leftover, System.StringComparison.Ordinal)
                    && !found.Contains($"{leftover}@{screen}"))
                {
                    found.Add($"{leftover}@{screen}");
                }
            }
        }
    }

    /// <summary>
    /// Texto sin tildes, para que <c>Dificil</c> encuentre a <c>Difícil</c>: la
    /// lista de prohibidos va sin acentos y no puede depender de que el
    /// espanol de la pantalla los lleve.
    /// </summary>
    private static string WithoutAccents(string text) => text
        .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i')
        .Replace('ó', 'o').Replace('ú', 'u').Replace('ü', 'u')
        .Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I')
        .Replace('Ó', 'O').Replace('Ú', 'U').Replace('Ü', 'U');

    /// <summary>
    /// Pulsa el boton de un nivel, que es el mismo manejador que dispara el clic
    /// del jugador.
    /// </summary>
    private static bool ClickLevel(DifficultySelector panel, string level)
    {
        Button? button = panel.FindChildren("*", "Button", true, false)
            .Cast<Button>()
            .FirstOrDefault(candidate => candidate.Text.StartsWith(level, System.StringComparison.Ordinal));

        if (button is null)
        {
            GD.Print($"MENUTEST dificultad FALLIDO: no hay boton para '{level}'");
            return false;
        }

        button.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>Nivel que la pantalla marca como elegido; vacio si no marca ninguno.</summary>
    private static string MarkedLevel(DifficultySelector panel)
        => panel.FindChildren("*", "Button", true, false)
            .Cast<Button>()
            .Where(button => button.Text.Contains("(elegida)", System.StringComparison.Ordinal))
            .Select(button => button.Text.Replace("  (elegida)", string.Empty))
            .FirstOrDefault() ?? string.Empty;

    /// <summary>Texto del valor que la pantalla muestra al lado de un deslizador.</summary>
    private static string ValueText(HSlider slider) => slider.GetParent().GetChild<Label>(2).Text;

    /// <summary>
    /// Etiqueta de la fila de un control: la hermana del control dentro de la
    /// misma fila. Se ubica por la estructura de la fila y no por su posicion en
    /// la pantalla, para que agregar una fila arriba no haga mentir la medicion.
    /// Devuelve <c>null</c> si el control no esta en una fila con etiqueta.
    /// </summary>
    private static Label? RowLabel(Node control)
        => control.GetParent() is Node row
            ? row.GetChildren().OfType<Label>().FirstOrDefault()
            : null;

    /// <summary>
    /// Rectangulo que ocupa un control en la pantalla. Un contenedor que todavia
    /// no fue distribuido no tiene <c>Size</c> propio: informa el minimo
    /// combinado que reclama, que es la medida con la que se decide si entra. Una
    /// etiqueta o un boton informan el <c>Size</c> que la pantalla les fijo.
    ///
    /// Se toma el mayor de los dos: cuando el motor ya ajusto el <c>Size</c> al
    /// minimo, los dos coinciden, y cuando no, el que importa es el minimo.
    /// </summary>
    internal static Rect2 OccupiedRect(Control control)
    {
        Vector2 size = control.Size;
        Vector2 needed = control.GetCombinedMinimumSize();

        return new Rect2(control.Position, new Vector2(
            System.Math.Max(size.X, needed.X),
            System.Math.Max(size.Y, needed.Y)));
    }

    /// <summary>
    /// Menor margen libre, en pixeles enteros y hacia abajo, entre un rectangulo
    /// y los cuatro bordes del viewport. Negativo cuando el rectangulo se sale:
    /// asi una pantalla que no entra deja un numero que lo dice, y no un
    /// <c>False</c> sin cifra.
    /// </summary>
    internal static int SmallestMargin(Rect2 bounds, Vector2 viewport)
        => (int)System.Math.Floor(System.Math.Min(
            System.Math.Min(bounds.Position.X, bounds.Position.Y),
            System.Math.Min(
                viewport.X - bounds.Position.X - bounds.Size.X,
                viewport.Y - bounds.Position.Y - bounds.Size.Y)));

    /// <summary>
    /// Lema del menu en cada idioma, escrito a mano y no leido de la tabla: la
    /// prueba tiene que medir el texto, no copiar la expectativa de la fuente.
    /// </summary>
    private static string Slogan(Language language)
        => language == Language.English ? "Build. Launch. Explore." : "Construye. Despega. Explora.";

    /// <summary>Nombre del idioma en su propio idioma, como lo muestra el selector.</summary>
    private static string LanguageLabel(Language language)
        => language == Language.English ? "English" : "Espanol";

    /// <summary>
    /// El silencio tiene un solo dueno: <c>GameSettings.Muted</c>.
    ///
    /// La prueba recorre el camino del jugador: aprieta F2, despues mueve el
    /// volumen del panel real y por ultimo relee el archivo. Antes la tecla
    /// muteaba el bus por su cuenta y el proximo guardado desde los ajustes
    /// volvia a aplicar <c>Muted</c> en falso: mover el volumen desmudeaba en
    /// silencio y el silencio no sobrevivia al archivo.
    ///
    /// El punto de partida se fija en "sin silencio" para que un silencio que
    /// ya venia guardado no haga pasar la prueba sin que la tecla haga nada.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    /// <param name="path">Archivo de preferencias que la pantalla escribe al moverse.</param>
    private static bool CheckMuteOwner(Node host, string path)
    {
        GameSettings start = GameFlow.Settings.Clamped();
        start.Muted = false;
        GameFlow.SaveSettings(start);

        // F2 por el mismo camino que despacha la escena de vuelo.
        bool handled = Main.ApplyMuteKey(Key.F2, out bool muted);

        // 1. La tecla silencia y deja el valor en el unico dueno, aplicado al bus.
        bool afterKey = handled && muted && GameFlow.Settings.Muted && AudioServer.IsBusMute(0);

        // La misma tecla devuelve el audio: el silencio alterna, no solo se
        // enciende. Se vuelve a silenciar para el resto de la prueba.
        bool restored = Main.ApplyMuteKey(Key.F2, out bool unmuted)
                        && !unmuted
                        && !GameFlow.Settings.Muted
                        && !AudioServer.IsBusMute(0);
        bool mutedAgain = Main.ApplyMuteKey(Key.F2, out bool remuted)
                          && remuted
                          && GameFlow.Settings.Muted
                          && AudioServer.IsBusMute(0);

        // 2. Mover otro control del panel no lo desmiente: el panel arranca del
        //    ajuste vigente y guarda ese mismo silencio.
        var panel = new SettingsPanel();
        host.AddChild(panel);

        HSlider[] sliders = panel.FindChildren("*", "HSlider", true, false).Cast<HSlider>().ToArray();
        bool panelFound = sliders.Length == 3;

        if (panelFound)
        {
            sliders[0].Value = 31;
        }

        bool afterVolume = panelFound
                           && GameFlow.Settings.Muted
                           && AudioServer.IsBusMute(0)
                           && System.Math.Abs(GameFlow.Settings.MasterVolume - 0.31) < 1e-9;

        panel.QueueFree();

        // 3. El silencio sobrevive a guardar y releer.
        bool stored = GameSettingsStore.Load(path).Muted;

        GD.Print($"MENUTEST silencio tecla={handled}/{muted} tras_tecla={afterKey} " +
                 $"restaurado={restored} silenciado_otra_vez={mutedAgain} " +
                 $"tras_volumen={afterVolume} guardado={stored} " +
                 $"ajuste={GameFlow.Settings.Muted} bus={AudioServer.IsBusMute(0)}");

        return afterKey && restored && mutedAgain && afterVolume && stored;
    }

    /// <summary>
    /// La semilla del terreno se elige en la pantalla de partida nueva y el vuelo
    /// la usa al armar el mundo: es el recorrido completo del item 440.
    ///
    /// Se recorre el mismo tramo que el jugador: el campo real de la pantalla, la
    /// confirmacion con Enter (la senal del campo), el consumo de la eleccion por
    /// la escena de vuelo y el mundo que sale de
    /// <see cref="Main.NewGameWorld"/>. Despues se guarda una partida con esa
    /// semilla y se relee con <see cref="SaveGameService.ReadWorld"/>: la semilla
    /// viaja con la partida (item 411) y reconstruye el mismo terreno.
    ///
    /// El caso invalido importa tanto como el valido: un texto que no es una
    /// semilla no puede cambiar la eleccion anterior ni crear un mundo con un
    /// valor inventado. La eleccion se restaura al terminar: la prueba no deja
    /// armada una semilla para la proxima partida del jugador.
    /// </summary>
    private static bool CheckSeedChoice(Node host)
    {
        int? previousSeed = GameFlow.PendingTerrainSeed;
        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-semilla-{System.Guid.NewGuid():N}.json");

        var panel = new DifficultySelector();
        host.AddChild(panel);

        try
        {
            var field = panel.FindChild("Seed", true, false) as LineEdit;
            if (field is null)
            {
                GD.Print("MENUTEST semilla FALLIDO: la pantalla no ofrece el campo Seed");
                return false;
            }

            // El largo del campo sale del tope del nucleo y no de un seis
            // propio: si alguien sube TerrainSeeds.Maximum, el campo tiene que
            // dejar escribir la semilla nueva.
            if (field.MaxLength != TerrainSeeds.MaximumDigits)
            {
                GD.Print($"MENUTEST semilla FALLIDO: el campo acepta {field.MaxLength} digitos " +
                         $"y el tope del nucleo pide {TerrainSeeds.MaximumDigits}");
                return false;
            }

            // 1. Escribir no elige: la eleccion se aplica al confirmar con Enter,
            //    que es la senal que emite el campo.
            field.Text = "4242";
            field.EmitSignal(LineEdit.SignalName.TextSubmitted, "4242");
            int? chosen = GameFlow.PendingTerrainSeed;

            // 2. Un texto invalido no reemplaza la eleccion valida.
            field.Text = "12a";
            field.EmitSignal(LineEdit.SignalName.TextSubmitted, "12a");
            bool invalidKept = GameFlow.PendingTerrainSeed == chosen;

            // 3. El boton aleatorio escribe una semilla dentro del rango.
            Button? random = panel.FindChildren("*", "Button", true, false)
                .Cast<Button>()
                .FirstOrDefault(button => button.Text == Localization.Get("difficulty.seedRandom"));
            random?.EmitSignal(BaseButton.SignalName.Pressed);
            bool randomOk = random is not null
                            && TerrainSeeds.TryParse(field.Text, out int randomSeed)
                            && randomSeed == (GameFlow.PendingTerrainSeed ?? -1);

            // 4. Se vuelve a la semilla tipeada y el vuelo la toma y arma el mundo.
            field.Text = "4242";
            field.EmitSignal(LineEdit.SignalName.TextSubmitted, "4242");

            int taken = GameFlow.TakeTerrainSeed();
            WorldSettings world = Main.NewGameWorld(taken, Difficulty.Normal);
            SolarSystem system = DefaultSolarSystem.Create(world);
            SolarSystem factory = DefaultSolarSystem.Create(WorldSettings.Default);

            CelestialBody earth = system.Require("Earth");
            CelestialBody factoryEarth = factory.Require("Earth");

            int distintas = 0;
            double diferencia = 0.0;

            for (int i = 0; i < 360; i++)
            {
                double angle = i * System.Math.Tau / 360.0;
                double height = system.TerrainHeightAt(earth, angle);
                double baseline = factory.TerrainHeightAt(factoryEarth, angle);
                diferencia += System.Math.Abs(height - baseline);

                if (height != baseline)
                {
                    distintas++;
                }
            }

            // 5. Persistencia: la semilla viaja con la partida y reconstruye el
            //    mismo terreno.
            double dryAngle = DryAngle(system, earth);
            var state = new OrbitalState(
                0,
                Vec2d.FromAngle(dryAngle, earth.Radius + system.TerrainHeightAt(earth, dryAngle) + 500.0),
                Vec2d.Zero);

            var sim = new FlightSimulator(system, DemoRocket.Build(), earth, state);
            SaveGameService.Save(sim, path);

            WorldSettings reread = SaveGameService.ReadWorld(System.IO.File.ReadAllText(path));
            SolarSystem rebuilt = DefaultSolarSystem.Create(reread);
            CelestialBody rebuiltEarth = rebuilt.Require("Earth");

            bool terrainKept = reread.TerrainSeed == taken && reread.Difficulty == Difficulty.Normal;
            bool sameTerrain = true;

            for (int i = 0; i < 360; i++)
            {
                double angle = i * System.Math.Tau / 360.0;

                sameTerrain &= system.TerrainHeightAt(earth, angle)
                               == rebuilt.TerrainHeightAt(rebuiltEarth, angle);
            }

            bool ok = taken == 4242
                      && world.TerrainSeed == 4242
                      && distintas > 180
                      && diferencia > 1.0
                      && terrainKept
                      && sameTerrain
                      && invalidKept
                      && randomOk;

            GD.Print($"MENUTEST semilla campo=4242 elegida={chosen} tomada={taken} " +
                     $"invalida_conserva={invalidKept} aleatoria={randomOk} " +
                     $"alturas_distintas={distintas}/360 diferencia={diferencia:0} m " +
                     $"guardada={reread.TerrainSeed} terreno_igual={sameTerrain} ok={ok}");

            return ok;
        }
        finally
        {
            GameFlow.PendingTerrainSeed = previousSeed;
            panel.QueueFree();

            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }

    /// <summary>
    /// La semilla elegida no se gasta al continuar una partida: se aplica cuando
    /// la partida es nueva (item 467, hallazgo 12 de la revision 455).
    ///
    /// El recorrido es el del jugador: elige 4242 en la pantalla de partida
    /// nueva, toca Continuar, vuelve al menu y arranca una partida nueva. La
    /// puerta que se aprieta es la que usa la escena de vuelo
    /// (<see cref="Main.FactoryWorld"/>), no una copia de su cuenta. Se mira el
    /// mundo que sale y la eleccion pendiente, no el campo interno: Continuar
    /// tiene que dejar la semilla en pie y la partida nueva siguiente tiene que
    /// aplicarla y gastarla, de modo que la otra vuelva a la de fabrica.
    ///
    /// La semilla se restaura al terminar: la prueba no deja armada una eleccion
    /// para la proxima partida del jugador.
    /// </summary>
    private static bool CheckSeedKeptForNewGame()
    {
        int? previousSeed = GameFlow.PendingTerrainSeed;

        try
        {
            // 1. Elegir no gasta la semilla.
            GameFlow.PendingTerrainSeed = 4242;

            // 2. Continuar arranca con el mundo del archivo y no con la eleccion.
            //    El mundo de fabrica de esa partida es Normal/0 —solo se usa si
            //    la partida no se puede leer— y la eleccion tiene que seguir en
            //    pie para la proxima partida nueva.
            WorldSettings continued = Main.FactoryWorld(wantsSave: true, Difficulty.Hard);
            bool kept = GameFlow.PendingTerrainSeed == 4242
                        && continued.TerrainSeed == WorldSettings.Default.TerrainSeed
                        && continued.Difficulty == Difficulty.Hard;

            // 3. La partida nueva siguiente la aplica y la gasta.
            WorldSettings fresh = Main.FactoryWorld(wantsSave: false, Difficulty.Normal);
            bool applied = fresh.TerrainSeed == 4242 && GameFlow.PendingTerrainSeed is null;

            // 4. Gastada una vez, la partida siguiente arranca en la de fabrica.
            WorldSettings again = Main.FactoryWorld(wantsSave: false, Difficulty.Normal);
            bool spent = again.TerrainSeed == WorldSettings.Default.TerrainSeed
                         && GameFlow.PendingTerrainSeed is null;

            // 5. La semilla aplicada cambia el terreno de verdad, que es lo que
            //    el aviso promete.
            SolarSystem system = DefaultSolarSystem.Create(fresh);
            SolarSystem factory = DefaultSolarSystem.Create(WorldSettings.Default);
            CelestialBody earth = system.Require("Earth");
            CelestialBody factoryEarth = factory.Require("Earth");
            int distintas = 0;

            for (int i = 0; i < 360; i++)
            {
                double angle = i * System.Math.Tau / 360.0;

                if (system.TerrainHeightAt(earth, angle) != factory.TerrainHeightAt(factoryEarth, angle))
                {
                    distintas++;
                }
            }

            bool terrain = distintas > 180;
            bool ok = kept && applied && spent && terrain;

            GD.Print($"MENUTEST semilla_continuar continuar={continued.TerrainSeed} conservada={kept} " +
                     $"nueva={fresh.TerrainSeed} aplicada={applied} otra={again.TerrainSeed} " +
                     $"gastada={spent} alturas_distintas={distintas}/360 ok={ok}");

            return ok;
        }
        finally
        {
            GameFlow.PendingTerrainSeed = previousSeed;
        }
    }

    /// <summary>
    /// La dificultad de la partida tiene un solo dueno: el archivo (item 472).
    ///
    /// El recorrido del jugador que fallaba: elegir Dificil en la pantalla de
    /// partida nueva, guardar, tocar Normal en esa misma pantalla, salir y
    /// continuar. El mundo se reconstruia con la dificultad del archivo y el
    /// perfil de vuelo se componia con los ajustes vigentes, que la pantalla
    /// escribe al pulsar, asi que los planetas quedaban escalados con Dificil y
    /// el calor y el paracaidas con Normal.
    ///
    /// Se recorre el tramo de la escena y no una copia: la eleccion es el boton
    /// real del selector, el archivo lo escribe <see cref="SaveGameService"/>, el
    /// mundo lo dicta <see cref="Main.WorldForStart"/> y el perfil lo compone
    /// <see cref="Main.ApplyFlightSettings"/>. Los valores esperados salen del
    /// preset del nucleo y del ajuste del jugador, no de la puerta que se mide.
    /// La partida nueva se mide antes de continuar: el arreglo no puede apagar
    /// la eleccion del jugador.
    ///
    /// Los ajustes del jugador se fijan en 1,0 para que la linea sea legible y
    /// se restauran al terminar, igual que la semilla pendiente y el idioma.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria la pantalla.</param>
    private static bool CheckFlightDifficultyFollowsSave(Node host)
    {
        Difficulty previousDifficulty = GameFlow.Settings.Difficulty;
        double previousHeat = GameFlow.Settings.HeatDifficulty;
        double previousParachute = GameFlow.Settings.ParachuteDifficulty;
        int? previousSeed = GameFlow.PendingTerrainSeed;
        Language previousLanguage = Localization.Current;

        // El nivel se pulsa por el nombre que ve el jugador, asi que la pantalla
        // tiene que construirse en espanol.
        PinLanguage(Language.Spanish);

        var panel = new DifficultySelector();
        host.AddChild(panel);

        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-dificultad-{System.Guid.NewGuid():N}.json");

        try
        {
            GameFlow.Settings.HeatDifficulty = 1.0;
            GameFlow.Settings.ParachuteDifficulty = 1.0;

            // 1. Elegir Dificil en la pantalla de partida nueva.
            bool hardClicked = ClickLevel(panel, Localization.Get("difficulty.hard"));

            // 2. La partida nueva sigue saliendo con la eleccion, en el mundo y
            //    en el perfil: es lo que el 458 y el 467 ya fijaban.
            WorldSettings fresh = Main.FactoryWorld(wantsSave: false, GameFlow.Settings.Difficulty);
            SolarSystem freshSystem = DefaultSolarSystem.Create(fresh);
            CelestialBody freshEarth = freshSystem.Require("Earth");
            var freshSim = new FlightSimulator(
                freshSystem,
                DemoRocket.Build(),
                freshEarth,
                new OrbitalState(0, Vec2d.FromAngle(0.0, freshEarth.Radius + 100.0), Vec2d.Zero));
            var freshFleet = new VesselFleet(freshSystem);
            freshFleet.Adopt(freshSim);
            Main.ApplyFlightSettings(GameFlow.Settings, fresh.Difficulty, SandboxOptions.None, freshFleet, freshSim, career: null);

            // 3. Guardar la partida con esa dificultad.
            SaveGameService.Save(freshSim, path);
            WorldSettings saved = SaveGameService.ReadWorld(System.IO.File.ReadAllText(path));

            // 4. Tocar Normal: la pantalla escribe la preferencia, no la partida.
            bool normalClicked = ClickLevel(panel, "Normal");
            Difficulty tapped = GameFlow.Settings.Difficulty;

            // 5. Salir y continuar: el mundo y el perfil salen del archivo.
            WorldSettings factory = Main.FactoryWorld(wantsSave: true, GameFlow.Settings.Difficulty);
            WorldSettings continued = Main.WorldForStart(path, wantsSave: true, factory);
            SolarSystem system = DefaultSolarSystem.Create(continued);
            List<FlightSimulator> loaded = Main.LoadStartVessels(path, system);
            var fleet = new VesselFleet(system);

            foreach (FlightSimulator vessel in loaded)
            {
                fleet.Adopt(vessel);
            }

            FlightSimulator continuedSim = loaded[0];
            Main.ApplyFlightSettings(GameFlow.Settings, continued.Difficulty, SandboxOptions.None, fleet, continuedSim, career: null);

            // El perfil que dicta la partida, calculado con el preset del nucleo
            // y el ajuste del jugador: la prueba no mide la puerta con la puerta.
            double hardHeat = GameFlow.Settings.HeatDifficulty
                              * DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier;
            double hardParachute = GameFlow.Settings.ParachuteDifficulty
                                   * DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier;
            double normalHeat = GameFlow.Settings.HeatDifficulty
                                * DifficultyPresets.For(Difficulty.Normal).HeatVelocityMultiplier;
            double normalParachute = GameFlow.Settings.ParachuteDifficulty
                                     * DifficultyPresets.For(Difficulty.Normal).ParachuteMultiplier;

            double hardRadius = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Hard })
                .Require("Earth").Radius;
            double normalRadius = DefaultSolarSystem.Create().Require("Earth").Radius;

            bool freshApplies = hardClicked
                                && fresh.Difficulty == Difficulty.Hard
                                && freshSim.HeatMultiplier == hardHeat
                                && freshSim.ParachuteMultiplier == hardParachute;
            bool screenTapped = normalClicked && tapped == Difficulty.Normal;
            bool worldFromFile = saved.Difficulty == Difficulty.Hard
                                 && continued.Difficulty == saved.Difficulty
                                 && system.Require("Earth").Radius == hardRadius
                                 && hardRadius != normalRadius;
            bool profileFromFile = continuedSim.HeatMultiplier == hardHeat
                                   && continuedSim.ParachuteMultiplier == hardParachute;

            // Si los dos niveles dieran el mismo factor la prueba no mediria
            // nada: con Dificil contra Normal tienen que diferir.
            bool readingsDiffer = hardHeat != normalHeat && hardParachute != normalParachute;
            bool ok = freshApplies && screenTapped && worldFromFile && profileFromFile && readingsDiffer;

            GD.Print($"MENUTEST dificultad_partida nueva={fresh.Difficulty} " +
                     $"guardada={saved.Difficulty} pantalla={tapped} continuar={continued.Difficulty} " +
                     $"radio={system.Require("Earth").Radius:0}/{hardRadius:0} " +
                     $"perfil=x{continuedSim.HeatMultiplier:0.00}/x{continuedSim.ParachuteMultiplier:0.00} " +
                     $"esperado=x{hardHeat:0.00}/x{hardParachute:0.00} ok={ok}");

            return ok;
        }
        finally
        {
            panel.QueueFree();
            GameFlow.PendingTerrainSeed = previousSeed;
            GameFlow.Settings.Difficulty = previousDifficulty;
            GameFlow.Settings.HeatDifficulty = previousHeat;
            GameFlow.Settings.ParachuteDifficulty = previousParachute;
            PinLanguage(previousLanguage);

            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }

    /// <summary>
    /// El arranque de la escena pasa a la puerta la dificultad del mundo, no la
    /// de los ajustes ni la del sistema que ya trae el simulador (item 478,
    /// hueco declarado del 472; sin reflexion desde el item 483).
    ///
    /// <see cref="CheckFlightDifficultyFollowsSave"/> recorre el tramo del
    /// continuar y llama a <see cref="Main.ApplyFlightSettings"/> con la
    /// dificultad que el archivo dicta; por eso no ve el cableado de
    /// <see cref="Main.ApplyFlightProfile"/>, que es quien elige el argumento, ni
    /// el de <see cref="Main.ApplySettings"/>, que es quien le pasa el mundo de
    /// la partida (item 499).
    ///
    /// Esta medicion aprieta <see cref="Main.ApplySettings"/>, la misma puerta
    /// que usan el arranque, el revertir y la carga de una partida, con el mundo
    /// Dificil que traeria el archivo, los ajustes en Normal que dejaria la
    /// pantalla y una flota con una nave. El perfil observado tiene que ser el de
    /// Dificil.
    ///
    /// El sistema del simulador se arma Normal a proposito: su dificultad
    /// difiere de la del archivo, asi que una medicion que leyera la del
    /// simulador en vez de la del archivo cae en vez de pasar por casualidad.
    ///
    /// El <c>Warp</c> que se pasa es el de la flota: es lo que resuelve la
    /// sobrecarga sin parametros cuando hay flota (item 458).
    ///
    /// Se entra por una funcion interna y no por reflexion sobre nombres
    /// privados: un renombre lanzaba NullReferenceException, el menu no la
    /// capturaba y la escena quedaba viva hasta el tope en vez de fallar.
    ///
    /// El ajuste del jugador se fija en 1,0 para que la linea sea legible y se
    /// restaura al terminar.
    /// </summary>
    private static bool CheckSceneProfileUsesSaveDifficulty()
    {
        Difficulty previousDifficulty = GameFlow.Settings.Difficulty;
        double previousHeat = GameFlow.Settings.HeatDifficulty;
        double previousParachute = GameFlow.Settings.ParachuteDifficulty;

        try
        {
            // La pantalla dejo los ajustes en Normal; el archivo de la partida
            // dice Dificil.
            GameFlow.Settings.Difficulty = Difficulty.Normal;
            GameFlow.Settings.HeatDifficulty = 1.0;
            GameFlow.Settings.ParachuteDifficulty = 1.0;

            WorldSettings world = new() { Difficulty = Difficulty.Hard };
            SolarSystem system = DefaultSolarSystem.Create(
                new WorldSettings { Difficulty = Difficulty.Normal });
            CelestialBody earth = system.Require("Earth");
            var sim = new FlightSimulator(
                system,
                DemoRocket.Build(),
                earth,
                new OrbitalState(0, Vec2d.FromAngle(0.0, earth.Radius + 100.0), Vec2d.Zero));
            var fleet = new VesselFleet(system);
            fleet.Adopt(sim);

            Main.ApplySettings(GameFlow.Settings, world, fleet, sim, career: null, fleet.Warp);

            double hardHeat = DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier;
            double hardParachute = DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier;
            double normalHeat = DifficultyPresets.For(Difficulty.Normal).HeatVelocityMultiplier;

            double observedHeat = fleet.Difficulty.HeatMultiplier;
            double observedParachute = fleet.Difficulty.ParachuteMultiplier;

            bool profileFromWorld = observedHeat == hardHeat && observedParachute == hardParachute;
            bool readingsDiffer = hardHeat != normalHeat;

            // Con las dos dificultades iguales el cruce no prueba nada: leer el
            // sistema o leer el archivo daria el mismo perfil.
            bool sourcesDiffer = system.Settings.Difficulty != world.Difficulty;
            bool ok = profileFromWorld && readingsDiffer && sourcesDiffer;

            GD.Print($"MENUTEST escena_dificultad archivo={world.Difficulty} " +
                     $"sistema={system.Settings.Difficulty} ajustes={GameFlow.Settings.Difficulty} " +
                     $"flota=x{observedHeat:0.00}/x{observedParachute:0.00} " +
                     $"esperado=x{hardHeat:0.00}/x{hardParachute:0.00} normal=x{normalHeat:0.00} " +
                     $"ok={ok}");

            return ok;
        }
        finally
        {
            GameFlow.Settings.Difficulty = previousDifficulty;
            GameFlow.Settings.HeatDifficulty = previousHeat;
            GameFlow.Settings.ParachuteDifficulty = previousParachute;
        }
    }

    /// <summary>
    /// La linea de <see cref="Main"/> que convierte los campos de la escena en
    /// los argumentos del perfil de vuelo (item 514, hueco declarado del 499).
    ///
    /// <see cref="CheckSceneProfileUsesSaveDifficulty"/> mide la puerta estatica
    /// y le pasa el mundo como parametro; el tramo que elige ese mundo, esa
    /// flota y esa economia seguia sin lector, asi que mutar <c>_world</c> por
    /// <see cref="WorldSettings.Default"/> en la sobrecarga sin parametros
    /// dejaba verde toda la escena del menu.
    ///
    /// Esta medicion arma un <see cref="Main"/> fuera del arbol —no corre
    /// <c>_Ready</c>, asi que no lee ni escribe la partida del jugador—, le deja
    /// las fuentes por <see cref="Main.InstallSettingsSources"/> y llama a la
    /// sobrecarga sin parametros, que es la que corre al arrancar, al revertir y
    /// al cargar una partida. Se miden tres de sus cuatro fuentes:
    ///
    /// 1. El mundo: instalado en Dificil y <see cref="WorldSettings.Default"/> en
    ///    Normal, asi que la mutacion no puede pasar por casualidad.
    /// 2. La flota: sin ella el perfil iria al simulador y la flota quedaria en
    ///    los valores de fabrica.
    /// 3. La economia: la carrera de la prueba compro el aterrizaje de
    ///    precision, asi que la tolerancia esperada es la de la mejora y no la
    ///    nominal que deja una carrera nula.
    ///
    /// El simulador es la cuarta y no se mide aparte: con flota no llega al
    /// perfil, solo lo lee <c>Warp</c> cuando no hay flota.
    ///
    /// Se comprueba ademas que el perfil de la flota antes de la llamada sea
    /// otro, para que el verde no venga de un valor inicial igual al esperado.
    /// </summary>
    private static bool CheckSceneFieldsReachArguments()
    {
        Difficulty previousDifficulty = GameFlow.Settings.Difficulty;
        double previousHeat = GameFlow.Settings.HeatDifficulty;
        double previousParachute = GameFlow.Settings.ParachuteDifficulty;
        Main? scene = null;

        try
        {
            // Los ajustes quedan en Normal: la dificultad que se mide sale del
            // mundo instalado y de ningun otro lado.
            GameFlow.Settings.Difficulty = Difficulty.Normal;
            GameFlow.Settings.HeatDifficulty = 1.0;
            GameFlow.Settings.ParachuteDifficulty = 1.0;

            SolarSystem system = DefaultSolarSystem.Create();
            CelestialBody earth = system.Require("Earth");
            var sim = new FlightSimulator(
                system,
                DemoRocket.Build(),
                earth,
                new OrbitalState(0, Vec2d.FromAngle(0.0, earth.Radius + 100.0), Vec2d.Zero));
            var fleet = new VesselFleet(system);
            fleet.Adopt(sim);

            // La carrera llega por el mismo lector que usa el juego (item 477):
            // un archivo de mejoras con el aterrizaje de precision comprado.
            CareerState career = CareerRules.NewCareer();
            CareerUpgrades.FromJson(
                "{\"Version\":1,\"PurchasedUpgrades\":[\"upgrade_thermal\",\"upgrade_landing\"]}",
                career);
            var income = new FlightIncome(career);

            WorldSettings world = new() { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };

            double expectedHeat = DifficultyPresets.For(Difficulty.Hard).HeatVelocityMultiplier;
            double expectedParachute = DifficultyPresets.For(Difficulty.Hard).ParachuteMultiplier;
            double expectedTolerance = PrecisionLandingRules.ToleranceMultiplier(career);
            double defaultHeat = DifficultyPresets.For(WorldSettings.Default.Difficulty).HeatVelocityMultiplier;
            double defaultTolerance = PrecisionLandingRules.ToleranceBoost;

            double beforeHeat = fleet.Difficulty.HeatMultiplier;
            double beforeTolerance = fleet.Difficulty.LandingToleranceMultiplier;

            scene = new Main();
            scene.InstallSettingsSources(world, fleet, sim, income);
            scene.ApplySettings();

            double observedHeat = fleet.Difficulty.HeatMultiplier;
            double observedParachute = fleet.Difficulty.ParachuteMultiplier;
            double observedTolerance = fleet.Difficulty.LandingToleranceMultiplier;

            bool fromInstalledWorld = observedHeat == expectedHeat && observedParachute == expectedParachute;
            bool fromInstalledCareer = observedTolerance == expectedTolerance;
            bool startedDifferent = beforeHeat != expectedHeat || beforeTolerance != expectedTolerance;

            // Con el mundo por defecto en la misma dificultad, o una carrera sin
            // la mejora, el cruce no prueba nada: pasar el campo o pasar el
            // defecto daria el mismo perfil.
            bool defaultDiffers = defaultHeat != expectedHeat && defaultTolerance != 1.0;
            bool ok = fromInstalledWorld && fromInstalledCareer && startedDifferent && defaultDiffers;

            GD.Print($"MENUTEST escena_campo instalado={world.Difficulty} " +
                     $"defecto={WorldSettings.Default.Difficulty} ajustes={GameFlow.Settings.Difficulty} " +
                     $"flota=x{observedHeat:0.00}/x{observedParachute:0.00} " +
                     $"esperado=x{expectedHeat:0.00}/x{expectedParachute:0.00} " +
                     $"tolerancia=x{observedTolerance:0.00}/x{expectedTolerance:0.00} " +
                     $"antes=x{beforeHeat:0.00}/x{beforeTolerance:0.00} ok={ok}");

            return ok;
        }
        finally
        {
            // El nodo no entro al arbol: no hay cuadro que lo libere.
            scene?.Free();

            GameFlow.Settings.Difficulty = previousDifficulty;
            GameFlow.Settings.HeatDifficulty = previousHeat;
            GameFlow.Settings.ParachuteDifficulty = previousParachute;
        }
    }

    /// <summary>
    /// Con un <c>sistema.json</c> presente, la semilla elegida llega al terreno
    /// del sistema propio y el archivo manda sobre el resto del mundo (item 467,
    /// hallazgo 20 de la revision 455).
    ///
    /// Se escribe un sistema propio de verdad —el de fabrica guardado con
    /// <see cref="SolarSystemLoader.Save"/>, que no lleva semilla— en la ruta que
    /// el juego lee, y se entra por la puerta de la escena
    /// (<see cref="Main.LoadSolarSystem"/>). Se miden tres cosas:
    ///
    /// 1. Dos semillas dan dos relieves sobre los mismos cuerpos: la semilla no
    ///    la declara el archivo, asi que es el ajuste del mundo que si llega.
    /// 2. Los numeros del archivo no se escalan: con dificultad Realista la
    ///    Tierra sigue midiendo lo que el archivo dice. Escalarla contradiria
    ///    los radios y orbitas que el jugador escribio y dejaria el relieve
    ///    declarado por debajo del que genera el simulador. La dificultad si
    ///    viaja: el mundo informa la que eligio la partida, para que el
    ///    guardado la devuelva (item 481).
    /// 3. La pantalla lo dice: con un sistema propio, la linea de estado del
    ///    selector avisa que manda el archivo y que la dificultad no escala el
    ///    mundo.
    ///
    /// El archivo del jugador se respalda y se deja como estaba.
    /// </summary>
    /// <param name="host">Nodo donde el menu montaria el selector.</param>
    private static bool CheckOwnSystemSeed(Node host)
    {
        string path = GameFlow.SystemPath;
        bool existed = System.IO.File.Exists(path);
        string? original = existed ? System.IO.File.ReadAllText(path) : null;
        Language previousLanguage = Localization.Current;
        SolarSystem factorySystem = DefaultSolarSystem.Create();
        CelestialBody factoryEarth = factorySystem.Require("Earth");

        try
        {
            SolarSystemLoader.Save(factorySystem, path);

            // 1. Dos semillas sobre el mismo archivo.
            WorldSettings chosen = Main.NewGameWorld(4242, Difficulty.Realistic);
            SolarSystem own = Main.LoadSolarSystem(path, chosen, out string? error);
            SolarSystem plain = Main.LoadSolarSystem(
                path, Main.NewGameWorld(WorldSettings.Default.TerrainSeed, Difficulty.Normal), out string? plainError);

            CelestialBody ownEarth = own.Require("Earth");
            CelestialBody plainEarth = plain.Require("Earth");

            int distintas = 0;
            int comoFabrica = 0;

            for (int i = 0; i < 360; i++)
            {
                double angle = i * System.Math.Tau / 360.0;

                if (own.TerrainHeightAt(ownEarth, angle) != plain.TerrainHeightAt(plainEarth, angle))
                {
                    distintas++;
                }

                if (plain.TerrainHeightAt(plainEarth, angle) == factorySystem.TerrainHeightAt(factoryEarth, angle))
                {
                    comoFabrica++;
                }
            }

            bool seedOk = error is null
                          && plainError is null
                          && own.Settings.TerrainSeed == 4242
                          && distintas > 180;

            // 2. El archivo manda sobre la geometria: Realista no la escala y la
            //    semilla de fabrica reproduce el terreno que el archivo describe.
            //    La dificultad viaja sin tocar un cuerpo: el mundo informa la de
            //    la partida, no Normal (item 481).
            bool fileOk = own.Settings.Difficulty == chosen.Difficulty
                          && ownEarth.Radius == factoryEarth.Radius
                          && comoFabrica == 360;

            // 3. El aviso de la pantalla.
            PinLanguage(Language.Spanish);
            var panel = new DifficultySelector();
            host.AddChild(panel);
            var status = panel.FindChild("Status", true, false) as Label;
            string expected = Localization.Get("difficulty.statusOwn");
            bool noticeOk = status is not null && status.Text == expected;
            panel.QueueFree();

            bool ok = seedOk && fileOk && noticeOk;

            GD.Print($"MENUTEST semilla_sistema archivo={error ?? "ok"} semilla={own.Settings.TerrainSeed} " +
                     $"dificultad={own.Settings.Difficulty} alturas_distintas={distintas}/360 " +
                     $"como_fabrica={comoFabrica}/360 radio={ownEarth.Radius:0}/{factoryEarth.Radius:0} " +
                     $"aviso={noticeOk} ok={ok}");

            return ok;
        }
        finally
        {
            PinLanguage(previousLanguage);

            if (existed)
            {
                System.IO.File.WriteAllText(path, original!);
            }
            else if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Comprueba la tienda de mejoras en sus dos estados de dinero: una compra
    /// con saldo y una rechazada por falta de saldo.
    ///
    /// La compra va por <see cref="UpgradeShop.Buy"/>, que es el mismo metodo que
    /// dispara el boton de la oferta. El saldo se compara contra la foto tomada
    /// antes de comprar menos el costo del catalogo, nunca contra la linea de
    /// estado que la tienda acaba de escribir. El caso sin saldo prepara el
    /// estado aca mismo —cero creditos— porque ninguna carrera real llega a esta
    /// prueba con el saldo justo que hace falta, y comprueba que el rechazo no
    /// mueva fondos ni desbloquee piezas.
    /// </summary>
    /// <param name="shop">Tienda montada por el editor.</param>
    /// <param name="editorCareer">Carrera del editor, a la que la tienda vuelve al terminar.</param>
    public static bool RunShopStatesTest(UpgradeShop shop, CareerState editorCareer)
    {
        GD.Print($"EDITORTEST tienda idioma guardado={GameFlow.Settings.UiLanguage}");
        var career = CareerRules.NewCareer();
        shop.Initialize(career);

        IReadOnlyList<CareerUpgrade> offers = UpgradeTree.Next(career);

        if (offers.Count == 0)
        {
            GD.Print("EDITORTEST tienda estados FALLIDO: la carrera nueva no ofrece ninguna mejora");
            shop.Initialize(editorCareer);
            return false;
        }

        // (1) Con saldo: la carrera nueva trae 1200 creditos y la primera oferta
        //     cuesta 250. La foto se toma antes de comprar; si la compra no
        //     descontara, el saldo quedaria igual y la igualdad de abajo lo dice.
        CareerUpgrade affordable = offers[0];
        double fundsBefore = career.Funds;
        bool bought = shop.Buy(affordable);
        double spent = fundsBefore - career.Funds;

        bool paid = bought
                    && System.Math.Abs(spent - affordable.Cost) < 1e-6
                    && CareerUpgrades.IsPurchased(career, affordable.Id)
                    && affordable.UnlockedParts.All(partId => CareerRules.IsUnlocked(career, partId))
                    && shop.Notice.Contains("Compra realizada", System.StringComparison.Ordinal);

        // (2) Sin saldo: se deja la carrera en cero y se intenta la mejora mas
        //     barata que el arbol todavia ofrece sin requisito. Tiene que
        //     rechazarse, dejar el saldo como estaba y no desbloquear piezas.
        CareerUpgrade unaffordable = UpgradeTree.All
            .Where(upgrade => upgrade.Requires is null
                              && !CareerUpgrades.IsPurchased(career, upgrade.Id))
            .OrderBy(upgrade => upgrade.Cost)
            .First();

        career.Funds = 0.0;
        double frozen = career.Funds;
        bool rejected = !shop.Buy(unaffordable);

        bool untouched = rejected
                         && System.Math.Abs(career.Funds - frozen) < 1e-6
                         && !CareerUpgrades.IsPurchased(career, unaffordable.Id)
                         && unaffordable.UnlockedParts.All(partId => !CareerRules.IsUnlocked(career, partId));

        // El motivo que se lee en pantalla es el de la regla, no un texto propio.
        bool reasonShown = shop.Notice.Contains("fondos insuficientes", System.StringComparison.Ordinal);

        // La tienda vuelve a la carrera del editor: el resto del autotest compra
        // sobre ella.
        shop.Initialize(editorCareer);

        // (3) El titulo y el cuerpo en los dos idiomas (item 723 fila X26 y item
        //     727, C23-B). El cuerpo se mide con la carrera del editor, que es a
        //     la que la tienda vuelve arriba.
        bool titleOk = ReportShopTitle(shop);
        bool bodyOk = ReportShopBody(shop, editorCareer);

        GD.Print($"EDITORTEST tienda estados con_saldo={affordable.Id} compra={bought} " +
                 $"saldo_inicial={fundsBefore:0} bajo={spent:0} costo={affordable.Cost} pago={paid} " +
                 $"sin_saldo={unaffordable.Id} costo_sin_saldo={unaffordable.Cost} rechazada={rejected} " +
                 $"saldo={career.Funds:0} intacta={untouched} motivo={reasonShown} titulo={titleOk} " +
                 $"cuerpo={bodyOk}");

        return paid && untouched && reasonShown && titleOk && bodyOk;
    }

    /// <summary>
    /// El titulo de la tienda en los dos idiomas (item 723, fila X26 de C23-B).
    /// La tienda lo escribe al abrirse, que es la misma puerta que usa el jugador
    /// con F7; la prueba cambia el idioma en memoria y abre la tienda, sin tocar
    /// los ajustes guardados.
    ///
    /// En ingles el titulo tiene que ser el de la tabla y el literal castellano
    /// no puede quedar; en espanol tiene que decir lo mismo que antes, o cablear
    /// la tabla habria cambiado lo que el jugador ya leia.
    /// </summary>
    private static bool ReportShopTitle(UpgradeShop shop)
    {
        Language previous = Localization.Current;
        bool englishShown = false;
        bool spanishGone = false;
        bool spanishKept = false;
        string englishTitle = string.Empty;
        string spanishTitle = string.Empty;

        try
        {
            Localization.SetLanguage(Language.English);
            englishTitle = Localization.Get("shop.title");
            shop.Toggle();
            List<string> english = TextsOf(shop);
            shop.Toggle();

            englishShown = english.Contains(englishTitle);
            spanishGone = !english.Contains("TIENDA DE MEJORAS");

            Localization.SetLanguage(Language.Spanish);
            spanishTitle = Localization.Get("shop.title");
            shop.Toggle();
            List<string> espanol = TextsOf(shop);
            shop.Toggle();

            spanishKept = espanol.Contains(spanishTitle) && espanol.Contains("TIENDA DE MEJORAS");
        }
        finally
        {
            Localization.SetLanguage(previous);
        }

        bool ok = englishShown && spanishGone && spanishKept;

        GD.Print($"EDITORTEST tienda ingles titulo=\"{englishTitle}\" " +
                 $"es_titulo={englishShown} castellano_fuera={spanishGone} " +
                 $"castellano_igual={spanishKept} ok={ok}");

        return ok;
    }

    /// <summary>
    /// Foto del castellano de la tienda antes del item 727: la clave nueva y el
    /// literal que el codigo escribia a mano. La no-regresion se mide contra la
    /// tabla, no contra la pantalla, para que una frase copiada se delate.
    /// </summary>
    private static readonly (string Key, string Spanish)[] ShopLanguagePhoto =
    {
        ("shop.title", "TIENDA DE MEJORAS"),
        ("shop.header", "Fondos: {0:0} créditos   Mejoras compradas: {1} de {2}"),
        ("shop.hint", "Las mejoras compradas habilitan piezas en la paleta. F7 cierra la tienda."),
        ("shop.close", "Cerrar (F7)"),
        ("shop.noCareer", "La tienda no tiene una carrera cargada."),
        ("shop.buyFailed", "No se pudo comprar {0}: {1}."),
        ("shop.bought", "Compra realizada: {0} por {1} créditos."),
        ("shop.empty",
            "No hay mejoras comprables ahora: hacen falta más fondos o la mejora anterior de la rama."),
        ("shop.offer", "{0}   {1} créditos"),
        ("shop.refusal.unknown", "la mejora '{0}' no existe en el árbol"),
        ("shop.refusal.owned", "la mejora '{0}' ya está comprada"),
        ("shop.refusal.requirement", "la mejora '{0}' requiere '{1}'"),
        ("shop.refusal.funds", "fondos insuficientes para '{0}': cuesta {1} y hay {2}"),
    };

    /// <summary>
    /// El cuerpo de la tienda en los dos idiomas (item 727, fila X26 de C23-B).
    ///
    /// La foto fija el castellano de cada frase. Las dos pasadas abren la tienda
    /// por la misma puerta que F7 —<see cref="UpgradeShop.Toggle"/>, que escribe
    /// titulo, ayuda, cabecera, ofertas y boton de cerrar— y comparan lo que la
    /// pantalla muestra contra la tabla y el estado de la carrera. La frase de
    /// "no hay ofertas" se mide aparte con una cartera vacia, porque con la del
    /// editor siempre hay mejoras ofrecidas.
    /// </summary>
    /// <param name="shop">Tienda montada por el editor.</param>
    /// <param name="career">Carrera del editor, a la que la tienda vuelve al terminar.</param>
    private static bool ReportShopBody(UpgradeShop shop, CareerState career)
    {
        Language previous = Localization.Current;
        var changedSpanish = new List<string>();
        var missingSpanish = new List<string>();
        var missingEnglish = new List<string>();
        var missingSpanishDescriptions = new List<string>();
        var missingEnglishDescriptions = new List<string>();
        string spanishTexts = string.Empty;
        string englishTexts = string.Empty;
        string spanishDescriptions = string.Empty;
        string englishDescriptions = string.Empty;
        bool emptyOk = false;
        bool messagesOk = false;

        try
        {
            Localization.SetLanguage(Language.Spanish);

            foreach ((string key, string spanish) in ShopLanguagePhoto)
            {
                if (!string.Equals(Localization.Get(key), spanish, System.StringComparison.Ordinal))
                {
                    changedSpanish.Add(key);
                }
            }

            shop.Initialize(career);
            shop.Toggle();
            List<string> espanol = TextsOf(shop);
            missingSpanish.AddRange(ShopBodyLines(career).Where(line => !espanol.Contains(line)));
            spanishTexts = string.Join(" | ", espanol);
            List<string> tooltipsEspanol = ShopTooltipTexts(shop);
            List<string> descripcionesEspanol = ShopDescriptionLines(career);
            missingSpanishDescriptions.AddRange(
                descripcionesEspanol.Where(line => !tooltipsEspanol.Contains(line)));
            if (tooltipsEspanol.Count != descripcionesEspanol.Count)
            {
                missingSpanishDescriptions.Add("cantidad");
            }
            spanishDescriptions = string.Join(" | ", tooltipsEspanol);
            shop.Toggle();

            Localization.SetLanguage(Language.English);
            shop.Initialize(career);
            shop.Toggle();
            List<string> english = TextsOf(shop);
            missingEnglish.AddRange(ShopBodyLines(career).Where(line => !english.Contains(line)));
            englishTexts = string.Join(" | ", english);
            List<string> tooltipsIngles = ShopTooltipTexts(shop);
            List<string> descripcionesIngles = ShopDescriptionLines(career);
            missingEnglishDescriptions.AddRange(
                descripcionesIngles.Where(line => !tooltipsIngles.Contains(line)));
            if (tooltipsIngles.Count != descripcionesIngles.Count)
            {
                missingEnglishDescriptions.Add("cantidad");
            }
            englishDescriptions = string.Join(" | ", tooltipsIngles);
            shop.Toggle();

            // La frase de la lista vacia solo se pinta con la cartera en cero.
            var broke = CareerRules.NewCareer();
            broke.Funds = 0.0;

            Localization.SetLanguage(Language.Spanish);
            shop.Initialize(broke);
            shop.Toggle();
            bool emptyEspanol = TextsOf(shop).Contains(
                "No hay mejoras comprables ahora: hacen falta más fondos o la mejora anterior de la rama.");
            shop.Toggle();

            Localization.SetLanguage(Language.English);
            shop.Initialize(broke);
            shop.Toggle();
            bool emptyEnglish = TextsOf(shop).Contains(Localization.Get("shop.empty"));
            shop.Toggle();

            emptyOk = emptyEspanol && emptyEnglish;
            messagesOk = ReportShopMessages(shop);
        }
        finally
        {
            Localization.SetLanguage(previous);
            shop.Initialize(career);
        }

        bool ok = changedSpanish.Count == 0 && missingSpanish.Count == 0
                  && missingEnglish.Count == 0 && missingSpanishDescriptions.Count == 0
                  && missingEnglishDescriptions.Count == 0 && emptyOk && messagesOk;

        GD.Print($"EDITORTEST tienda cuerpo foto={(changedSpanish.Count == 0 ? "si" : string.Join(" | ", changedSpanish))} " +
                 $"faltan_espanol={(missingSpanish.Count == 0 ? "ninguna" : string.Join(" | ", missingSpanish))} " +
                 $"faltan_ingles={(missingEnglish.Count == 0 ? "ninguna" : string.Join(" | ", missingEnglish))} " +
                 $"descripciones_espanol={(missingSpanishDescriptions.Count == 0 ? "ok" : string.Join(" | ", missingSpanishDescriptions))} " +
                 $"descripciones_ingles={(missingEnglishDescriptions.Count == 0 ? "ok" : string.Join(" | ", missingEnglishDescriptions))} " +
                 $"vacia={emptyOk} mensajes={messagesOk} ok={ok}");
        GD.Print($"EDITORTEST tienda cuerpo espanol textos=\"{spanishTexts}\"");
        GD.Print($"EDITORTEST tienda cuerpo ingles textos=\"{englishTexts}\"");
        GD.Print($"EDITORTEST tienda descripciones espanol textos=\"{spanishDescriptions}\"");
        GD.Print($"EDITORTEST tienda descripciones ingles textos=\"{englishDescriptions}\"");

        return ok;
    }

    /// <summary>Descripciones que las ofertas vigentes tienen que llevar en su tooltip.</summary>
    private static List<string> ShopDescriptionLines(CareerState career)
        => UpgradeTree.Next(career)
            .Select(upgrade => Localization.Get($"upgrade.{upgrade.Id}.description"))
            .ToList();

    /// <summary>Tooltips reales de los botones de oferta, leidos del arbol de la escena.</summary>
    private static List<string> ShopTooltipTexts(UpgradeShop shop)
        => shop.FindChildren("*", "Button", true, false)
            .Cast<Button>()
            .Where(button => !string.IsNullOrWhiteSpace(button.TooltipText))
            .Select(button => button.TooltipText)
            .ToList();

    /// <summary>
    /// Mensajes de compra en los dos idiomas. Cada pasada usa una tienda nueva:
    /// la primera llamada puede medir la rama sin carrera y las siguientes siembran
    /// sus propias carteras para recorrer compra, requisito, fondos y rechazos.
    /// </summary>
    private static bool ReportShopMessages(UpgradeShop mounted)
    {
        Language previous = Localization.Current;
        var spanish = new List<string>();
        var english = new List<string>();
        bool spanishOk;
        bool englishOk;

        try
        {
            Node host = mounted.GetParent();
            spanishOk = CheckShopMessages(host, Language.Spanish, spanish);
            englishOk = CheckShopMessages(host, Language.English, english);
        }
        finally
        {
            Localization.SetLanguage(previous);
        }

        bool ok = spanishOk && englishOk;
        GD.Print($"EDITORTEST tienda mensajes espanol={spanishOk} ingles={englishOk} ok={ok}");
        GD.Print($"EDITORTEST tienda mensajes espanol textos=\"{string.Join(" | ", spanish)}\"");
        GD.Print($"EDITORTEST tienda mensajes ingles textos=\"{string.Join(" | ", english)}\"");

        return ok;
    }

    /// <summary>Recorre todos los avisos visibles de la tienda en un idioma.</summary>
    private static bool CheckShopMessages(Node host, Language language, List<string> observed)
    {
        Localization.SetLanguage(language);
        observed.Clear();

        var shop = new UpgradeShop();
        host.AddChild(shop);

        try
        {
            CareerUpgrade rcs = UpgradeTree.Find("upgrade_rcs")!;
            CareerUpgrade docking = UpgradeTree.Find("upgrade_docking")!;

            bool noCareer = !shop.Buy(rcs);
            observed.Add(shop.Notice);
            noCareer &= shop.Notice == Localization.Get("shop.noCareer");

            var boughtCareer = CareerRules.NewCareer();
            shop.Initialize(boughtCareer);
            bool bought = shop.Buy(rcs);
            observed.Add(shop.Notice);
            bought &= shop.Notice == string.Format(
                Localization.Get("shop.bought"),
                Localization.Get($"upgrade.{rcs.Id}.name"),
                rcs.Cost);

            bool owned = !shop.Buy(rcs);
            observed.Add(shop.Notice);
            owned &= shop.Notice == ExpectedShopBuyFailure(
                rcs, "shop.refusal.owned", rcs.Id);

            var gatedCareer = CareerRules.NewCareer();
            shop.Initialize(gatedCareer);
            bool requirement = !shop.Buy(docking);
            observed.Add(shop.Notice);
            requirement &= shop.Notice == ExpectedShopBuyFailure(
                docking, "shop.refusal.requirement", docking.Id, docking.Requires ?? string.Empty);

            var broke = CareerRules.NewCareer();
            broke.Funds = 0.0;
            shop.Initialize(broke);
            bool funds = !shop.Buy(rcs);
            observed.Add(shop.Notice);
            funds &= shop.Notice == ExpectedShopBuyFailure(
                rcs, "shop.refusal.funds", rcs.Id, rcs.Cost, broke.Funds);

            var missing = new CareerUpgrade
            {
                Id = "upgrade_missing",
                Name = "Mejora sin traducción",
                Description = "Descripción sin traducción",
            };
            shop.Initialize(CareerRules.NewCareer());
            bool unknown = !shop.Buy(missing);
            observed.Add(shop.Notice);
            unknown &= shop.Notice == string.Format(
                Localization.Get("shop.buyFailed"),
                missing.Id,
                string.Format(Localization.Get("shop.refusal.unknown"), missing.Id));

            return noCareer && bought && owned && requirement && funds && unknown;
        }
        finally
        {
            shop.Free();
        }
    }

    /// <summary>Aviso de rechazo esperado, con el nombre visible y los datos estables.</summary>
    private static string ExpectedShopBuyFailure(
        CareerUpgrade upgrade, string reasonKey, params object[] reasonArgs)
        => string.Format(
            Localization.Get("shop.buyFailed"),
            Localization.Get($"upgrade.{upgrade.Id}.name"),
            string.Format(Localization.Get(reasonKey), reasonArgs));

    /// <summary>
    /// Las lineas que la tienda tiene que mostrar con esa carrera, en el idioma
    /// activo. El nombre de la mejora se resuelve contra la tabla por su
    /// identificador; el dato del catalogo no se toca.
    /// </summary>
    private static List<string> ShopBodyLines(CareerState career)
    {
        var lines = new List<string>
        {
            Localization.Get("shop.title"),
            Localization.Get("shop.hint"),
            string.Format(
                Localization.Get("shop.header"),
                career.Funds,
                CareerUpgrades.Ids(career).Count,
                UpgradeTree.All.Count),
            Localization.Get("shop.close"),
        };

        foreach (CareerUpgrade upgrade in UpgradeTree.Next(career))
        {
            lines.Add(string.Format(
                Localization.Get("shop.offer"),
                Localization.Get($"upgrade.{upgrade.Id}.name"),
                upgrade.Cost));
        }

        return lines;
    }
}
