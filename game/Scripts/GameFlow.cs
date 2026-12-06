using Godot;
using Ors.Core.Persistence;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.Tutorials;

namespace Ors.Game;

/// <summary>
/// Estado compartido del flujo de juego entre escenas.
///
/// Godot descarga la escena anterior al cambiar, asi que lo que tiene que
/// sobrevivir al cambio (la nave construida y la decision de cargar partida)
/// vive aca y se consume una sola vez.
/// </summary>
public static class GameFlow
{
    private static (Ors.Core.Parts.Vessel? Vessel, bool FromEditor) _pendingLaunch;

    /// <summary>Nave pendiente sin origen de plataforma (por ejemplo, una nave de muestra).</summary>
    public static Ors.Core.Parts.Vessel? PendingVessel
    {
        get => _pendingLaunch.Vessel;
        set => _pendingLaunch = (value, false);
    }

    /// <summary>Entrega el diseño del editor junto con su origen en plataforma.</summary>
    internal static void QueueEditorLaunch(Ors.Core.Parts.Vessel vessel)
        => _pendingLaunch = (vessel, true);

    /// <summary>Pide que el vuelo arranque desde la partida guardada.</summary>
    public static bool StartFromSave { get; set; }

    /// <summary>
    /// Semilla del terreno que el jugador eligio para la proxima partida nueva,
    /// o <c>null</c> si no eligio ninguna.
    ///
    /// Vive aca y no en <c>GameSettings</c> a proposito: es una eleccion de la
    /// partida que se va a crear y no una preferencia del jugador, y la semilla
    /// ya viaja con la partida guardada (<c>WorldSettings.TerrainSeed</c>, item
    /// 411). Guardarla ademas en ajustes.json seria un campo de mas en un archivo
    /// que no lo necesita. Lo que no sobrevive a cerrar el juego es la eleccion,
    /// no la semilla de la partida: al volver a abrir, la partida nueva arranca
    /// en la semilla de fabrica hasta que el jugador elija otra.
    /// </summary>
    public static int? PendingTerrainSeed { get; set; }

    /// <summary>
    /// Toma la semilla elegida y la olvida. Sin eleccion devuelve la de fabrica
    /// (0), que es el terreno de siempre. Se consume una sola vez para que la
    /// partida siguiente no herede una semilla que el jugador no volvio a elegir.
    /// </summary>
    public static int TakeTerrainSeed()
    {
        int seed = PendingTerrainSeed ?? Ors.Core.World.WorldSettings.Default.TerrainSeed;
        PendingTerrainSeed = null;
        return seed;
    }

    private static string? _userDataDir;

    /// <summary>
    /// Carpeta de datos vigente: la del jugador salvo que una prueba de escena
    /// la redirija a una propia. El juego nunca la redirige, asi que para el
    /// jugador la ruta es la de siempre.
    /// </summary>
    public static string UserDataDir => _userDataDir ?? OS.GetUserDataDir();

    /// <summary>
    /// Apunta los archivos del juego a <paramref name="directory"/>. Lo usa
    /// <c>--hub-test</c>, que siembra carrera, mejoras y desafios: escribir y
    /// borrar esos archivos en la carpeta del jugador deja la carrera a merced
    /// de que la escena llegue a su <c>finally</c> (item 559).
    /// </summary>
    public static void UseUserDataDir(string directory) => _userDataDir = directory;

    /// <summary>Devuelve los archivos a la carpeta del jugador.</summary>
    public static void ResetUserDataDir() => _userDataDir = null;

    /// <summary>Ruta del archivo de partida en la carpeta de usuario del juego.</summary>
    public static string SavePath => System.IO.Path.Combine(UserDataDir, "partida.json");

    public static string ArchiveDirectory => System.IO.Path.Combine(UserDataDir, "mis-partidas");
    internal static Main.PreparedArchive? PendingArchive { get; set; }
    internal static Main.PreparedArchive? TakeArchive()
    {
        var archive = PendingArchive;
        PendingArchive = null;
        return archive;
    }

    /// <summary>Comprueba el guardado tras recuperar una confirmación interrumpida.</summary>
    public static bool HasSavedFlight()
    {
        try { return PlayerFile.Exists(SavePath); }
        catch (System.Exception error) when (error is System.IO.IOException or System.UnauthorizedAccessException)
        {
            GD.PushWarning("No se pudo recuperar el progreso pendiente: " + error.GetType().Name);
            // Si existe una partida, permitir entrar para ver el aviso de carga.
            return System.IO.File.Exists(SavePath);
        }
    }

    /// <summary>Ruta del archivo donde vive el cohete en construccion.</summary>
    public static string DesignPath => System.IO.Path.Combine(UserDataDir, "diseno.json");

    /// <summary>Ruta de un sistema solar propio, si el jugador puso uno.</summary>
    public static string SystemPath => System.IO.Path.Combine(UserDataDir, "sistema.json");

    /// <summary>Ruta del archivo de preferencias.</summary>
    private static string SettingsPath => System.IO.Path.Combine(UserDataDir, "ajustes.json");

    /// <summary>Ruta del estado de carrera: fondos y piezas desbloqueadas.</summary>
    public static string CareerPath => System.IO.Path.Combine(UserDataDir, "carrera.json");

    /// <summary>
    /// Ruta de las mejoras compradas. Va en su propio archivo al lado de la
    /// carrera porque <c>CareerState</c> no las guarda: el progreso de mejoras
    /// lo escribe <c>CareerUpgrades</c>.
    /// </summary>
    public static string UpgradePath => System.IO.Path.Combine(UserDataDir, "mejoras.json");

    /// <summary>
    /// Ruta del progreso de desafios. Va en su propio archivo porque la partida
    /// guardada describe el vuelo y nada mas: lo que el jugador cumplio en los
    /// desafios lo escribe <c>ChallengeProgress</c> y sobrevive a cerrar el juego.
    /// </summary>
    public static string ChallengePath => System.IO.Path.Combine(UserDataDir, "desafios.json");

    /// <summary>
    /// Ruta del archivo de teclas reasignadas. Va aparte de los ajustes porque
    /// el mapa lo escribe <c>KeyMap</c> y no <c>GameSettings</c>: mezclar dos
    /// formatos en un archivo haria que recortar uno pisara al otro.
    /// </summary>
    public static string KeyBindingsPath => System.IO.Path.Combine(UserDataDir, "teclas.json");

    private static bool _keysLoaded;

    /// <summary>
    /// Carga el mapa de teclas una sola vez por arranque. La primera escena que
    /// se abre es la que lo pide; las siguientes encuentran el mapa ya cargado.
    /// </summary>
    public static void EnsureKeyBindingsLoaded()
    {
        if (_keysLoaded)
        {
            return;
        }

        _keysLoaded = true;
        KeyMap.Load(KeyBindingsPath);
    }

    /// <summary>Guarda el mapa de teclas vigente.</summary>
    public static void SaveKeyBindings() => KeyMap.Save(KeyBindingsPath);

    /// <summary>
    /// Reasigna una tecla y guarda el cambio. <paramref name="refusal"/> dice por
    /// que la rechazo cuando devuelve falso: el motivo lo clasifica el mapa y la
    /// frase la arma la tabla (<see cref="KeyBindings.ReasonKey"/>).
    /// </summary>
    public static bool BindKey(Ors.Core.Settings.KeyAction action, Key key, out KeyRefusal refusal)
    {
        bool bound = KeyMap.TryBind(action, key, out refusal);

        if (bound)
        {
            SaveKeyBindings();
        }

        return bound;
    }

    /// <summary>Devuelve una accion a su tecla de fabrica y guarda el cambio.</summary>
    public static void ResetKey(Ors.Core.Settings.KeyAction action)
    {
        KeyMap.Reset(action);
        SaveKeyBindings();
    }

    /// <summary>Devuelve todas las acciones a sus teclas de fabrica y guarda.</summary>
    public static void ResetAllKeys()
    {
        KeyMap.ResetAll();
        SaveKeyBindings();
    }

    private static GameSettings? _settings;

    /// <summary>
    /// Preferencias vigentes. Se cargan la primera vez que se piden y son un
    /// solo objeto mientras el juego corre.
    ///
    /// La identidad importa: la pantalla de ajustes, el selector de dificultad,
    /// la tecla de silencio y el arranque del vuelo trabajan sobre el ajuste
    /// vigente. Si guardar reemplazara la instancia, cada uno se quedaria con una
    /// copia vieja y el proximo guardado de otro pisaria lo que el primero
    /// acaba de escribir.
    /// </summary>
    public static GameSettings Settings => _settings ??= GameSettingsStore.Load(SettingsPath);

    /// <summary>
    /// Guarda las preferencias y las aplica al idioma, al audio y a la ventana.
    ///
    /// Los valores recortados se copian sobre la instancia vigente en vez de
    /// reemplazarla, para que todo el que ya tenia la referencia siga leyendo el
    /// ajuste guardado. Los campos los conoce
    /// <see cref="GameSettings.CopyFrom"/>; aca no se toca ninguno a mano.
    /// </summary>
    public static void SaveSettings(GameSettings settings)
    {
        GameSettings current = Settings;
        current.CopyFrom(settings.Clamped());

        GameSettingsStore.Save(current, SettingsPath);
        ApplyLanguage(current);
        ApplyAudio(current);
        ApplyVideo(current);
    }

    /// <summary>
    /// Pasa el idioma guardado a las tablas de texto.
    ///
    /// La escena de arranque lo llama antes de armar su primera etiqueta: si se
    /// aplicara despues, la pantalla quedaria en el idioma anterior hasta el
    /// proximo cambio de escena. Cambiar el idioma en los ajustes pasa por
    /// <see cref="SaveSettings"/>, que lo aplica en el acto.
    /// </summary>
    public static void ApplyLanguage(GameSettings settings) => Localization.SetLanguage(settings.UiLanguage);

    /// <summary>Aplica volumen y silencio al bus principal.</summary>
    public static void ApplyAudio(GameSettings settings)
    {
        AudioServer.SetBusMute(0, settings.Muted);
        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb((float)settings.MasterVolume));
    }

    /// <summary>
    /// Invierte el silencio guardado y lo aplica al bus.
    ///
    /// Es la unica puerta de entrada del silencio: la tecla del jugador y la
    /// casilla de ajustes escriben <see cref="GameSettings.Muted"/>, y el bus se
    /// aplica desde ahi. Antes la tecla muteaba el bus por su cuenta y el
    /// proximo guardado desde los ajustes lo desmentia, porque volvia a aplicar
    /// el <c>Muted</c> viejo.
    /// </summary>
    public static bool ToggleMute()
    {
        GameSettings settings = Settings.Clamped();
        settings.Muted = !settings.Muted;
        SaveSettings(settings);
        return settings.Muted;
    }

    private static VideoResolution _appliedResolution;
    private static bool _appliedFullscreen;
    private static bool _videoApplied;

    /// <summary>
    /// Aplica pantalla completa y resolucion a la ventana.
    ///
    /// Solo toca la ventana cuando el valor de video cambio: los deslizadores de
    /// volumen y calor guardan al moverse, y no tienen por que redimensionar la
    /// ventana en cada paso. En headless no hay ventana que mover, asi que el
    /// pedido se descarta; <see cref="ActualVideo"/> informa lo que el entorno
    /// tiene de verdad.
    /// </summary>
    public static void ApplyVideo(GameSettings settings)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        if (_videoApplied
            && _appliedFullscreen == settings.Fullscreen
            && _appliedResolution == settings.Resolution)
        {
            return;
        }

        if (settings.Fullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else
        {
            // Primero ventana, despues el tamano: al salir de pantalla completa
            // la ventana conserva el tamano de la pantalla hasta que se pide el
            // elegido, y pedirlo sobre pantalla completa no hace nada.
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new Vector2I(settings.Resolution.Width, settings.Resolution.Height));
        }

        _appliedResolution = settings.Resolution;
        _appliedFullscreen = settings.Fullscreen;
        _videoApplied = true;
    }

    /// <summary>
    /// Modo y tamano que la ventana tiene realmente. Es la unica fuente para
    /// informar el valor aplicado: el driver headless no tiene ventana, y ahi
    /// esto devuelve lo que ese entorno informa en vez del valor pedido.
    /// </summary>
    public static string ActualVideo()
    {
        Vector2I size = DisplayServer.WindowGetSize();
        return $"{DisplayServer.WindowGetMode()} {size.X}x{size.Y}";
    }

    /// <summary>Consume juntos la nave y su origen para el próximo vuelo.</summary>
    internal static Ors.Core.Parts.Vessel? TakeVessel(out bool fromEditor)
    {
        var pending = _pendingLaunch;
        _pendingLaunch = default;
        fromEditor = pending.FromEditor;
        return pending.Vessel;
    }

    /// <summary>Consume la peticion de cargar partida.</summary>
    public static bool TakeStartFromSave()
    {
        bool value = StartFromSave;
        StartFromSave = false;
        return value;
    }

    private static TutorialProgress? _tutorials;
    private static bool _tutorialsLoaded;

    /// <summary>
    /// Progreso de tutoriales de la partida guardada.
    ///
    /// Vive dentro de la partida, no en un archivo aparte: se relee del mismo
    /// archivo al arrancar, una sola vez, y sin partida arranca en fábrica. Una
    /// partida vieja sin el bloque, o una ilegible, también arranca en fábrica:
    /// el tutorial no puede impedir jugar.
    /// </summary>
    public static TutorialProgress Tutorials
    {
        get
        {
            if (!_tutorialsLoaded)
            {
                _tutorialsLoaded = true;
                _tutorials = ReadTutorials();
            }

            return _tutorials!;
        }
    }

    /// <summary>
    /// Marca un tutorial como completado y dice si era nuevo. Es la única puerta
    /// de entrada: las escenas no tocan la lista. No escribe el archivo; eso lo
    /// hace el guardado de la partida.
    /// </summary>
    public static bool CompleteTutorial(string tutorialId) => Tutorials.Complete(tutorialId);

    /// <summary>
    /// Progreso de tutoriales con el que arranca una escena.
    ///
    /// Al continuar una partida se relee del archivo; al empezar una partida
    /// nueva queda en fábrica. Sin esa distinción, la partida nueva heredaba los
    /// tutoriales ya completados en la anterior. Un archivo ilegible también
    /// arranca en fábrica: el tutorial no puede impedir jugar.
    ///
    /// El archivo se lee por la puerta del jugador (<see cref="PlayerFile.Read"/>)
    /// para que un vivo corrupto con respaldo sano arranque con los tutoriales
    /// del respaldo y no con los de fábrica, igual que el mundo y las naves
    /// (item 630).
    /// </summary>
    public static TutorialProgress TutorialsForStart(string savePath, bool fromSave)
    {
        if (!fromSave) return new TutorialProgress();

        try
        {
            if (!PlayerFile.Exists(savePath)) return new TutorialProgress();
            return PlayerFile.Read(savePath, SaveGameService.ReadTutorials, out _);
        }
        catch (System.Exception error) when (
            error is SaveGameException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            return new TutorialProgress();
        }
    }

    /// <summary>
    /// Fija el progreso de tutoriales con el que arranca la escena. La escena de
    /// vuelo lo llama antes de leer <see cref="Tutorials"/> por primera vez.
    /// </summary>
    public static void BeginTutorials(TutorialProgress progress)
    {
        _tutorialsLoaded = true;
        _tutorials = progress;
    }

    /// <summary>
    /// Vuelve a leer el progreso del archivo de partida. Se llama al cargar una
    /// partida, porque la que estaba en memoria era la de antes.
    /// </summary>
    public static void ReloadTutorials() => BeginTutorials(TutorialsForStart(SavePath, fromSave: true));

    private static TutorialProgress ReadTutorials() => TutorialsForStart(SavePath, fromSave: true);
}
