using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Crew;
using Ors.Core.Challenges;
using Ors.Core.Parts;
using Ors.Core.Tutorials;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Ors.Core.Career;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Lo que el juego hace con una tecla fija. Es el extremo de
/// <c>Main.FixedDispatch</c>: el rol elige el efecto y el efecto es uno de estos
/// cinco metodos.
///
/// Existe para que la tabla se pueda medir sin una escena de vuelo: la prueba
/// del HUD ejecuta el manejador de cada rol contra un sumidero que anota cual se
/// llamo y con que tecla, y contrasta esa llamada con el nombre del rol. Con el
/// manejador atado a <c>Main</c>, intercambiar el de la vista y el del audio
/// dejaba los cinco campos de despacho en verde porque la escena apretaba
/// <c>ApplyViewKey</c> y <c>ApplyMuteKey</c> -las puertas- y no la tabla
/// (hallazgo 3 de `REVISION-509.md`).
///
/// <see cref="Main"/> lo implementa delegando en las mismas puertas que usa el
/// juego (<c>HandleViewKey</c> y <c>HandleAudioKey</c>), asi que el camino del
/// jugador no cambia: <c>DispatchFixedKey</c> le pasa la propia escena.
/// </summary>
internal interface IFixedKeySink
{
    /// <summary>Piloto de ascenso: lo enciende o lo apaga.</summary>
    void ToggleAscent();

    /// <summary>Mapa y vista del sistema: conmutan el estado que nombra la tecla.</summary>
    void ToggleView(Key keycode);

    /// <summary>Silencio de audio: lo alterna.</summary>
    void ToggleAudio(Key keycode);

    /// <summary>Salto a la orbita circular de 100 km.</summary>
    void JumpToOrbit();

    /// <summary>Salto a la superficie del cuerpo actual.</summary>
    void JumpToSurface();
}

/// <summary>
/// Escena de vuelo.
///
/// Construye el sistema solar, decide que nave volar (la construida en el
/// editor, la partida guardada o la de ejemplo) y conecta el bucle de Godot con
/// el simulador. La entrada discreta (etapas, lanzar, tiempo, guardar) se
/// procesa por eventos para que mantener una tecla no repita la accion; el
/// acelerador y el giro, que son continuos, se leen cada fotograma.
/// </summary>
public partial class Main : Node2D, IFixedKeySink
{
    private SolarSystem _system = null!;

    /// <summary>
    /// Mundo con el que arranco esta partida: el del archivo al continuar y el
    /// que dictan los ajustes al empezar una nueva.
    ///
    /// Es el unico dueno de la dificultad de la partida (item 472). El perfil de
    /// vuelo se compone con <see cref="WorldSettings.Difficulty"/> de aca y no
    /// con <see cref="GameFlow.Settings"/>, que la pantalla de partida nueva
    /// escribe al pulsar: sin esa distincion, tocar otro nivel y continuar
    /// dejaba los planetas con la dificultad del archivo y el calor y el
    /// paracaidas con la del boton.
    /// </summary>
    private WorldSettings _world = WorldSettings.Default;
    private Vessel _vessel = null!;
    private FlightSimulator _sim = null!;
    private WorldRenderer _renderer = null!;
    private Hud _hud = null!;
    private PauseMenu _pause = null!;
    private SandboxPanel _sandboxPanel = null!;
    private AudioSystem _audio = null!;

    /// <summary>
    /// Bitacora del vuelo que tiene el mando. La elige <see cref="ActivateFlight"/>
    /// de <see cref="_logs"/>: cada nave conserva la suya.
    /// </summary>
    private Ors.Core.Telemetry.TelemetryRecorder _telemetry = null!;
    private readonly Ors.Core.Telemetry.InterfaceStudyRecorder? _interfaceStudy =
        System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--ux-study") >= 0 ? new() : null;
    private readonly System.Diagnostics.Stopwatch _interfaceStudyClock = new();

    private void StudyInterface(Ors.Core.Telemetry.InterfaceAction action)
        => _interfaceStudy?.Record(action, _interfaceStudyClock.Elapsed.TotalSeconds);

    public override void _ExitTree()
    {
        if (_interfaceStudy is null || !_interfaceStudyClock.IsRunning) return;
        // Sólo diagnóstico solicitado expresamente; sin nombres, teclas,
        // archivos de partida ni transmisión de datos.
        GD.Print("ORBITAL_UX " + System.Text.Json.JsonSerializer.Serialize(_interfaceStudy.Snapshot()));
        _interfaceStudyClock.Stop();
    }

    /// <summary>
    /// Bitacoras de la sesion, una por vuelo.
    ///
    /// El recorder guarda el historial de UN vuelo y el estado observado de ese
    /// vuelo. Con uno solo para la escena, el relevo con <c>C</c> le dejaba a la
    /// nave nueva el historial de la anterior y, peor, el primer fotograma
    /// comparaba el modo de una contra el de la otra
    /// (<see cref="Ors.Core.Telemetry.TelemetryRecorder.Track"/>): pasar de una
    /// nave apoyada a una en orbita escribia "orbita alcanzada" y al reves
    /// escribia "aterrizaje". La bitacora escribia lo que no ocurrio (item 529).
    ///
    /// Con una por nave, volver a una nave con <c>C</c> devuelve su historial en
    /// vez de borrarlo, y la que nunca tomo el mando arranca con la suya vacia.
    /// </summary>
    private readonly Dictionary<FlightSimulator, Ors.Core.Telemetry.TelemetryRecorder> _logs = new();

    private VesselFleet? _fleet;

    /// <summary>
    /// Foto del lanzamiento. Se toma al empezar la partida y al despegar; F4
    /// devuelve la nave a ese instante. La regla de cuando se puede revertir la
    /// decide el nucleo, no la escena.
    /// </summary>
    private readonly RevertStack _revert = new();

    /// <summary>
    /// Desafio que se sigue en esta partida y su progreso medido. El progreso se
    /// guarda en <see cref="GameFlow.ChallengePath"/> y se relee al arrancar la
    /// escena, para que cerrar el juego no cueste los pasos ya cumplidos.
    ///
    /// Cual de los tres desafios del catalogo se juega no es fijo: lo elige el
    /// progreso guardado, que es la unica carrera que llevan, antes del primer
    /// fotograma. Por eso el campo no se inicializa con un desafio: si algun dia
    /// un camino se saltea la eleccion, conviene que se note.
    /// </summary>
    private Challenge _challenge = null!;
    private ChallengeProgress _challengeProgress = new();

    /// <summary>
    /// Carrera del jugador en esta sesion de vuelo y el observador que paga los
    /// aterrizajes. Se carga de <see cref="GameFlow.CareerPath"/>, el mismo
    /// archivo que usa el editor, y se guarda al acreditar un premio: es la
    /// unica via de ingreso de creditos del juego.
    ///
    /// Es tambien el unico estado de carrera de la escena: la tolerancia de
    /// aterrizaje de la flota sale de aca y no de una segunda lectura del disco
    /// (item 477), asi que economia y tolerancia no pueden ver archivos
    /// distintos.
    /// </summary>
    private FlightIncome? _income;

    /// <summary>
    /// El tiempo acelerado es uno solo para la flota. La escena escribe siempre
    /// aca y la flota lo copia a cada nave antes de avanzar; si se escribiera en
    /// la nave activa, la copia lo pisaria en el mismo fotograma.
    /// </summary>
    private TimeWarpController Warp => _fleet?.Warp ?? _sim.Warp;
    private bool _wasDestroyed;
    private bool _wasLanded;
    private AscentGuidance? _guidance;

    private double _throttle;
    private double _turn;
    private double _drive;
    private Vec2d _translate;
    private CrewMember? _outside;
    private bool _paused;
    private Tutorial _flightTutorial = FlightTutorial.Create();

    /// <summary>
    /// Indica que el tutorial de vuelo ya se marcó como completado en el
    /// progreso. La marca se hace una sola vez por transición: repetirla en cada
    /// cuadro no cambia nada.
    /// </summary>
    private bool _flightTutorialRecorded;

    /// <summary>
    /// Ultimo motivo anunciado de la mochila, uno por accion. El rechazo se
    /// produce en cada fotograma mientras la tecla esta apretada, asi que el
    /// motivo se guarda para avisar solo cuando cambia: repetirlo taparia el
    /// resto de los avisos del HUD.
    /// </summary>
    private string? _evaThrustRejection;
    private string? _evaTorqueRejection;

    /// <summary>
    /// Ultimo motivo anunciado del rechazo de traccion de la rueda. El motivo
    /// sale del nucleo (<see cref="FlightSimulator.TractionRejection"/>, que lo
    /// toma de <see cref="Vessel.ApplyTraction"/>); aca solo se guarda para
    /// avisarlo cuando cambia y no una vez por fotograma.
    /// </summary>
    private string? _driveRejection;

    /// <summary>
    /// Ultimo motivo anunciado del empuje pedido que el paso no pudo aplicar.
    /// Hoy el unico es el de rieles (<see cref="FlightSimulator.ThrottleRejection"/>):
    /// ahi el salto propaga la conica, el motor no se consulta, y el paso corta
    /// el acelerador para no dejarlo encendido sin efecto (item 714). Se guarda
    /// para avisar cuando cambia, igual que <see cref="_driveRejection"/>.
    /// </summary>
    private string? _throttleRejection;

    private ConicOrbit? _nodeOrbit;
    private double _nodeTime;
    private double _nodePrograde;
    private double _nodeRadial;

    private CelestialBody? _target;
    private TransferPlan? _plan;
    private double _planTime;

    private BurnAutopilot? _burnPilot;
    private ManoeuvreNode? _node;
    private TransferAutopilot? _transferPilot;

    /// <summary>
    /// Si algun piloto automatico tiene el mando del vuelo activo.
    ///
    /// Es una sola pregunta porque los tres comparten el canal: el fotograma le
    /// cede el mando con esta condicion -no copia los ejes del jugador y llama a
    /// la actualizacion del piloto sobre el vuelo activo- y la prueba de escena
    /// la mide despues del relevo, que tiene que soltarlos a los tres.
    /// </summary>
    internal bool Piloting => _guidance is not null || _transferPilot is not null || _burnPilot is not null;
    private IReadOnlyList<PredictedSegment>? _prediction;
    private double _predictionTime;

    public override void _Ready()
    {
        if (SelfTest.TryRun())
        {
            return;
        }

        GameFlow.EnsureKeyBindingsLoaded();
        if (_interfaceStudy is not null) _interfaceStudyClock.Start();

        Vessel? built = GameFlow.TakeVessel(out bool fromEditor);
        bool wantsSave = GameFlow.TakeStartFromSave();
        PreparedArchive? archive = GameFlow.TakeArchive();

        // El mundo y el progreso de tutoriales que dicta la partida solo se leen
        // al continuar. Una partida nueva arranca con los ajustes vigentes y el
        // tutorial de fabrica, no con lo que dejo la partida anterior.
        WorldSettings factoryWorld = FactoryWorld(wantsSave, GameFlow.Settings.Difficulty);

        string? systemError = null;
        _world = archive?.Loaded.World ?? WorldForStart(GameFlow.SavePath, wantsSave, factoryWorld);
        _system = archive?.Loaded.SolarSystem ?? LoadSolarSystem(GameFlow.SystemPath, _world, out systemError);

        GameFlow.BeginTutorials(archive?.Tutorials ?? GameFlow.TutorialsForStart(GameFlow.SavePath, wantsSave));

        List<FlightSimulator> loadedVessels = new();
        string? loadError = null;
        string? backupNotice = null;
        int? careerMissionsAtSave = null;
        int activeIndexAtSave = 0;
        double? alarmAtSave = null;

        if (archive is not null)
        {
            built = null;
            loadedVessels = archive.Loaded.Vessels;
            careerMissionsAtSave = archive.Loaded.CareerMissions;
            activeIndexAtSave = archive.Loaded.ActiveIndex;
            alarmAtSave = archive.Loaded.AlarmTime;
            if (archive.FromBackup)
                backupNotice = Localization.Current == Language.English ? "Backup loaded." : "Copia de respaldo cargada.";
        }
        else if (built is null && wantsSave)
        {
            try
            {
                loadedVessels = LoadStartVessels(
                    GameFlow.SavePath, _system, out bool fromBackup, out careerMissionsAtSave,
                    out activeIndexAtSave, out alarmAtSave);
                backupNotice = BackupNoticeFor(fromBackup, GameFlow.SavePath);
            }
            catch (System.Exception error) when (
                error is SaveGameException or FleetSaveException or System.IO.IOException or System.UnauthorizedAccessException)
            {
                loadError = error.Message;
            }
        }

        FlightSimulator? loaded = loadedVessels.Count > 0 ? loadedVessels[activeIndexAtSave] : null;

        _vessel = built ?? loaded?.Vessel ?? DemoRocket.Build();
        if (loaded is not null)
        {
            _sim = loaded;
        }
        else
        {
            OrbitalState spawn = SpawnState(fromEditor && built is not null, out bool onPlatform);
            _sim = new FlightSimulator(_system, _vessel, _system.Require("Earth"), spawn);
            double angle = spawn.Position.AngleRadians - System.Math.PI / 2.0;
            // Construir ya entrega la nave apoyada. No debe caer ni disparar
            // el contacto de vuelo; el apoyo existente usa velocidad relativa
            // al suelo y Launch aporta la corrotación al salir de él.
            if (onPlatform)
            {
                _sim.RestoreState(0, spawn.Position, Vec2d.Zero, angle, FlightMode.Landed, 0);
                // Igual que al revertir, iniciar apoyado no es un aterrizaje.
                _wasLanded = true;
            }
            else
                _sim.RigidBody.Angle = angle;
        }

        // Punto de retorno del vuelo: el instante en que la partida empieza a
        // contar. Es lo que restaura F4 mientras la nave siga en la plataforma.
        _revert.BeginFlight(_sim);

        _renderer = new WorldRenderer { Sim = _sim };
        AddChild(_renderer);

        // La flota adopta el simulador ya construido: reemplazarlo descartaria
        // el modo de vuelo y la actitud que vienen de la partida cargada. Si el
        // archivo traia varias naves, se incorporan todas y la primera queda
        // activa, igual que al cargar con F9.
        _fleet = new VesselFleet(_system);

        foreach (FlightSimulator vessel in loadedVessels)
        {
            _fleet.Adopt(vessel);
        }

        if (loadedVessels.Count == 0)
        {
            _fleet.Adopt(_sim);
        }

        _fleet.SetActive(activeIndexAtSave);
        _fleet.RestoreAlarm(alarmAtSave);
        _renderer.Fleet = _fleet.Vessels;

        _hud = new Hud { Sim = _sim, Vessel = _vessel, Fleet = _fleet.Vessels };
        AddChild(_hud);
        InstallCompactMapHud();
        InstallSystemExplorer();
        InstallMapPilot();
        InstallFlightCockpit();

        // El vuelo del arranque entra por la misma puerta que el relevo, revertir
        // y cargar: es lo que le elige su bitacora y la deja en el panel.
        ActivateFlight(_sim);

        _audio = new AudioSystem();
        AddChild(_audio);

        _pause = new PauseMenu();
        AddChild(_pause);
        _pause.ResumeRequested += ResumeGame;
        _pause.SaveRequested += SaveGame;
        _pause.LoadRequested += LoadGame;
        _pause.ArchivesRequested += OpenFlightArchives;
        _pause.EditorRequested += () => GetTree().ChangeSceneToFile("res://Scenes/Editor.tscn");
        _pause.MenuRequested += () => GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");

        // La pantalla de trucos es hermana del menu de pausa y escribe el estado
        // de la partida por la misma puerta que el arranque y la carga: el panel
        // no toca simuladores ni el mundo por su cuenta.
        _sandboxPanel = new SandboxPanel();
        AddChild(_sandboxPanel);
        InstallSandboxScreen(_sandboxPanel, _pause, _hud);

        // La carrera se lee una sola vez (item 477): de ese estado salen la
        // tolerancia de aterrizaje que hereda la flota y la economia que paga
        // los vuelos. Va antes de ApplySettings porque el perfil de vuelo ya
        // lleva la tolerancia.
        string? careerNotice = LoadCareer();

        // Al continuar, la partida puede ser anterior a un aterrizaje que la
        // carrera ya pago: el vuelo cargado repite ese aterrizaje y no se cobra
        // otra vez (item 712). Es la misma regla que aplica F9 al cargar.
        if (loaded is not null && _income is not null)
        {
            _income.MarkLandingPaidIfCareerAdvanced(loaded, careerMissionsAtSave);
        }

        ApplySettings();

        // El progreso de desafios vive en su propio archivo, al lado de la
        // partida. Un archivo roto no impide jugar: se avisa y se arranca sin
        // progreso, igual que con el sistema solar propio.
        string? challengeNotice = LoadChallengeProgress();

        string noticeText = string.Join(
            " ", StartNotices(systemError, loadError, backupNotice, challengeNotice, careerNotice));

        if (noticeText.Length > 0)
        {
            _hud.ShowMessage(noticeText);
        }

        if (SelfTest.HasFlag("--main-compact-map-test"))
            CallDeferred(nameof(RunMainCompactMapTest));
        if (SelfTest.HasFlag("--flight-cockpit-test"))
            CallDeferred(nameof(RunFlightCockpitTest));
        if (SelfTest.HasFlag("--map-flight-controls-test"))
            CallDeferred(nameof(RunMapFlightControlsTest));
        if (SelfTest.HasFlag("--pausa-contexto-test"))
            CallDeferred(nameof(RunPauseContextAudit));
    }

    /// <summary>
    /// Avisos con los que arranca la escena, en el orden en que los imprime el
    /// HUD. El texto del respaldo lo compone el núcleo
    /// (<see cref="PlayerFile.BackupNotice"/>) y entra detrás del fallo de carga
    /// porque es la explicación de una carga que sí funcionó.
    ///
    /// Es una función y no una lista armada en <see cref="_Ready"/> por la misma
    /// razón que <see cref="NewGameWorld"/>: la prueba de escena tiene que medir
    /// el tramo que hace la escena —de <c>fromBackup</c> al texto que el jugador
    /// ve— y no una copia de la cuenta (item 630).
    /// </summary>
    internal static List<string> StartNotices(
        string? systemError,
        string? loadError,
        string? backupNotice,
        string? challengeNotice,
        string? careerNotice)
    {
        var notices = new List<string>();

        if (systemError is not null)
        {
            notices.Add($"Sistema propio invalido, se usa el de fabrica: {systemError}");
        }

        if (loadError is not null)
        {
            notices.Add($"No se pudo cargar la partida: {loadError}");
        }

        if (backupNotice is not null)
        {
            notices.Add(backupNotice);
        }

        if (challengeNotice is not null)
        {
            notices.Add(challengeNotice);
        }

        if (careerNotice is not null)
        {
            notices.Add(careerNotice);
        }

        return notices;
    }

    /// <summary>
    /// Mundo con el que arranca una partida nueva: la dificultad de los ajustes y
    /// la semilla que el jugador eligio.
    ///
    /// Es una funcion y no un literal porque la prueba de escena tiene que
    /// recorrer el mismo tramo que la escena: elegir la semilla en la pantalla,
    /// tomarla con <see cref="GameFlow.TakeTerrainSeed"/> y construir el sistema
    /// con este mundo. Si la escena armara el mundo por su cuenta, la prueba
    /// podria quedar verde midiendo una copia de la cuenta.
    /// </summary>
    internal static WorldSettings NewGameWorld(int terrainSeed, Difficulty difficulty)
        => new()
        {
            Difficulty = difficulty,
            TerrainSeed = terrainSeed,
        };

    /// <summary>
    /// Mundo de fábrica de la partida que arranca, con la semilla que el jugador
    /// eligió en la pantalla de partida nueva (item 440).
    ///
    /// La semilla se gasta sólo cuando la partida es nueva (item 467). Continuar
    /// arranca con el mundo que dicta el archivo, no con la elección pendiente, así
    /// que gastarla ahí descartaba la elección del jugador: elegir 12345, tocar
    /// Continuar y volver al menú para empezar una partida nueva dejaba el
    /// terreno de fábrica. Sin elección, el mundo de fábrica es Normal/0.
    ///
    /// Es una función y no una línea de <see cref="_Ready"/> porque la prueba de
    /// escena tiene que recorrer el mismo tramo que la escena: elegir la semilla,
    /// arrancar y ver con qué mundo sale. Si la escena gastara la elección por su
    /// cuenta, la prueba podría quedar verde midiendo una copia de la cuenta.
    /// </summary>
    internal static WorldSettings FactoryWorld(bool wantsSave, Difficulty difficulty)
        => NewGameWorld(
            wantsSave ? WorldSettings.Default.TerrainSeed : GameFlow.TakeTerrainSeed(),
            difficulty);

    /// <summary>
    /// Ajustes del mundo con los que arranca la escena.
    ///
    /// El bloque <c>World</c> del archivo sólo se lee al continuar una partida.
    /// Una partida nueva no lo hereda: la dificultad sale de los ajustes vigentes
    /// y la semilla de la pantalla de partida nueva (item 440), y el archivo
    /// guardado no tiene voz. Sin esa distinción, «partida nueva» arrancaba con el
    /// mundo de la anterior y elegir otra dificultad en Ajustes no cambiaba nada.
    ///
    /// Continuar acepta las dos formas del archivo. Una partida individual lleva
    /// el mundo en la raíz y se lee como siempre. Un sobre de flota lo lleva en
    /// la raíz desde el item 439, pero una flota anterior lo guardaba por nave:
    /// en ese caso el texto se pasa primero por el lector de flota del núcleo,
    /// que migra el mundo al sobre (item 447), y se relee el sobre ya migrado.
    /// Sin ese paso, ese archivo arrancaba en Normal/0 aunque el vuelo cargara
    /// bien (item 449). El lector de una sola nave no sirve para mirar las copias
    /// por nave, y migrar aquí a mano duplicaría la regla del núcleo.
    ///
    /// Un archivo ilegible no impide jugar: cae en <paramref name="factory"/>,
    /// que es el mismo mundo de fábrica, salvo que el respaldo <c>.bak</c> de la
    /// misma partida sí se lea: entonces el mundo es el del respaldo, que es el
    /// mismo archivo del que salen las naves (item 630). Un sobre que el lector
    /// de flota rechaza (por ejemplo, una versión de flota no soportada) cae al
    /// lector de una sola nave sobre el texto original, así que conserva el mundo
    /// de la raíz si lo tenía y el de fábrica si no.
    /// </summary>
    internal static WorldSettings WorldForStart(string savePath, bool wantsSave, WorldSettings factory)
    {
        if (!wantsSave) return factory;

        try
        {
            if (!PlayerFile.Exists(savePath)) return factory;
            return PlayerFile.Read(savePath, ReadWorldForStart, out _);
        }
        catch (System.Exception exception) when (exception is SaveGameException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            return factory;
        }
    }

    /// <summary>
    /// Lector de mundo de la puerta del respaldo. Tiene que rechazar el archivo
    /// vivo cuando el mundo no se puede leer: es lo que hace que
    /// <see cref="PlayerFile.Read"/> mire el <c>.bak</c>. Con el mundo leído por
    /// fuera de la puerta, un vivo corrupto se recuperaba para las naves y caía
    /// a fábrica para el mundo (item 630).
    /// </summary>
    private static WorldSettings ReadWorldForStart(string text)
        => SaveGameService.ReadWorld(WorldTextForStart(text));

    /// <summary>
    /// Texto de la partida con el que se lee el mundo. Es el normalizador del
    /// sobre de flota: una flota anterior guardaba el mundo por nave y el lector
    /// de flota lo migra a la raíz (item 447). Si el sobre no se entiende queda
    /// el texto original, como antes del 449, y el lector de mundo decide.
    /// </summary>
    private static string WorldTextForStart(string text)
    {
        if (!IsFleetSave(text))
        {
            return text;
        }

        try
        {
            return FleetSaveService.ToJson(FleetSaveService.FromJson(text));
        }
        catch (FleetSaveException)
        {
            return text;
        }
    }

    /// <summary>
    /// Indica si el texto guardado es un sobre de flota y no una partida
    /// individual. La forma se decide por la estructura del documento, igual que
    /// en <see cref="FleetSaveService.FromJson"/>: la lista <c>Vessels</c> sólo
    /// existe en el sobre. Un texto que no es JSON no es un sobre; el lector de
    /// partida lo rechaza con su propio mensaje.
    /// </summary>
    internal static bool IsFleetSave(string text)
    {
        try
        {
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(text);

            return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                   && document.RootElement.TryGetProperty("Vessels", out _);
        }
        catch (System.Text.Json.JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Naves con las que arranca la escena al continuar una partida.
    ///
    /// Continuar acepta las dos formas del archivo: la partida individual y el
    /// sobre de flota. <see cref="FleetSaveService.LoadFile"/> lee las dos y una
    /// partida suelta se abre como flota de una nave; el lector de una sola nave
    /// no sirve para el sobre porque deserializa una nave sin piezas.
    /// </summary>
    internal static List<FlightSimulator> LoadStartVessels(string savePath, SolarSystem system)
        => LoadStartVessels(savePath, system, out _, out _);

    /// <summary>
    /// Igual que <see cref="LoadStartVessels(string, SolarSystem)"/> y además
    /// informa si las naves salieron del respaldo <c>.bak</c>, que es lo que el
    /// arranque necesita para avisar al jugador (item 630), y las misiones que la
    /// carrera tenía al guardar la partida (item 712).
    /// </summary>
    internal static List<FlightSimulator> LoadStartVessels(
        string savePath, SolarSystem system, out bool fromBackup, out int? careerMissions)
        => FleetSaveService.LoadFile(savePath, system, out fromBackup, out careerMissions);

    internal static List<FlightSimulator> LoadStartVessels(
        string savePath, SolarSystem system, out bool fromBackup, out int? careerMissions,
        out int activeIndex, out double? alarmTime)
        => FleetSaveService.LoadFile(savePath, system, out fromBackup, out careerMissions, out activeIndex, out alarmTime);

    /// <summary>
    /// Aviso del respaldo con el que arranca la escena, o nulo si la partida se
    /// leyó del archivo vivo. El texto lo compone el núcleo
    /// (<see cref="PlayerFile.BackupNotice"/>), así que el jugador ve uno solo.
    ///
    /// Es una función y no un <c>if</c> en <see cref="_Ready"/> por la misma
    /// razón que <see cref="WorldForStart"/>: la prueba de escena tiene que
    /// recorrer el tramo que hace la escena —de <c>fromBackup</c> al texto del
    /// HUD— y no una copia de la cuenta (item 630).
    /// </summary>
    internal static string? BackupNoticeFor(bool fromBackup, string savePath, bool localizeNotice = false)
    {
        if (!fromBackup)
        {
            return null;
        }

        if (!localizeNotice)
        {
            return PlayerFile.BackupNotice(savePath);
        }

        string file = System.IO.Path.GetFileName(savePath);
        return string.Format(
            Localization.Get("hub.notice.backup"),
            file, file + PlayerFile.BackupSuffix, file + PlayerFile.DamagedSuffix);
    }

    // El diagnóstico conserva el castellano histórico. En inglés se muestra
    // la acción que tomó el juego, no texto del núcleo o del sistema operativo.
    internal static string HubReadNotice(string key, System.Exception error)
        => Localization.Current == Language.Spanish
            ? string.Format(Localization.Get(key), error.Message)
            : Localization.Get(key);

    /// <summary>
    /// Carga el sistema solar del jugador si existe; si no, el de fabrica.
    /// Un archivo roto no impide jugar: se avisa y se usa el de fabrica.
    ///
    /// El mundo entra tambien cuando hay archivo (item 467). El sistema propio
    /// manda sobre la geometria —los cuerpos son los que declara—, pero la
    /// semilla del terreno no la declara el archivo y sin ese paso la eleccion
    /// del jugador se perdia: la pantalla prometia cambiar el terreno de la
    /// proxima partida nueva y el sistema propio arrancaba siempre en la semilla
    /// de fabrica. La dificultad no escala un sistema propio; la pantalla de
    /// dificultad lo dice cuando hay archivo.
    ///
    /// Es estatico y recibe la ruta por la misma razon que
    /// <see cref="NewGameWorld"/>: la prueba de escena tiene que entrar por la
    /// misma puerta que la escena, con su propio archivo temporal, y no por una
    /// copia de la carga.
    /// </summary>
    internal static SolarSystem LoadSolarSystem(string systemPath, WorldSettings world, out string? error)
    {
        error = null;

        if (!System.IO.File.Exists(systemPath))
        {
            return DefaultSolarSystem.Create(world);
        }

        try
        {
            return SolarSystemLoader.LoadFile(systemPath, world);
        }
        catch (System.Exception exception) when (exception is SolarSystemException or System.IO.IOException)
        {
            error = exception.Message;
            return DefaultSolarSystem.Create(world);
        }
    }

    /// <summary>
    /// Aplica al simulador lo que el jugador configuro, con las fuentes que
    /// tiene la escena.
    ///
    /// Es el unico lector de <c>_world</c>, <c>_fleet</c>, <c>_sim</c> e
    /// <c>_income</c> en este camino. La prueba de pantallas la mide desde el
    /// item 514: hasta entonces la escena solo apretaba la puerta estatica a la
    /// que reenvia, y mutar <c>_world</c> por <see cref="WorldSettings.Default"/>
    /// aca dejaba verde toda la escena del menu. Por eso es interna y por eso
    /// existe <see cref="InstallSettingsSources"/>.
    /// </summary>
    internal void ApplySettings()
        => ApplySettings(GameFlow.Settings, _world, _fleet, _sim, _income?.Career, Warp);

    /// <summary>
    /// Deja en la escena las cuatro fuentes que lee <c>ApplySettings</c>.
    ///
    /// La prueba de pantallas arma un <see cref="Main"/> fuera del arbol —no
    /// necesita el arranque completo, que leeria la partida del jugador— y le
    /// deja por aca el mundo, la flota, el simulador y la economia antes de
    /// llamar a la sobrecarga sin parametros. Esa linea es la que el jugador
    /// recorre al arrancar, al revertir y al cargar una partida, y medirla sin
    /// tocar nombres privados pide que los campos se puedan fijar por una
    /// funcion interna.
    ///
    /// Nombra los mismos cuatro campos que lee esa linea: si la llamada suma
    /// una quinta fuente, hay que sumarla aca tambien, o la prueba mediria una
    /// escena que el juego no arma.
    /// </summary>
    /// <param name="world">Mundo de la partida, el que manda sobre la dificultad.</param>
    /// <param name="fleet">Flota de la partida, o <c>null</c> si todavia no hay.</param>
    /// <param name="sim">Simulador activo.</param>
    /// <param name="income">Economia de la sesion, o <c>null</c> si no hay carrera.</param>
    internal void InstallSettingsSources(
        WorldSettings world,
        VesselFleet? fleet,
        FlightSimulator sim,
        FlightIncome? income)
    {
        _world = world;
        _fleet = fleet;
        _sim = sim;
        _income = income;
    }

    /// <summary>
    /// Aplica al simulador lo que el jugador configuro.
    ///
    /// Es estatica e interna para que la prueba de pantallas entre por la misma
    /// puerta que el juego (item 499): el 483 habia medido
    /// <see cref="ApplyFlightProfile"/>, que es solo el tramo que esta puerta
    /// llama, asi que elegir otro mundo aca —o dejar de pasar el de la partida—
    /// no lo veia nadie. La sobrecarga sin parametros es la unica que lee
    /// <c>_world</c>, <c>_fleet</c>, <c>_sim</c> e <c>_income</c>, y los tres
    /// llamadores del juego siguen entrando por ahi.
    ///
    /// El mundo entra como parametro y no se lee de los ajustes ni del sistema
    /// que ya trae el simulador: al continuar, el archivo de la partida manda
    /// sobre la dificultad (item 472) y el <c>Warp</c> es el de la flota si hay
    /// flota (item 458).
    /// </summary>
    internal static void ApplySettings(
        GameSettings settings,
        WorldSettings world,
        VesselFleet? fleet,
        FlightSimulator sim,
        CareerState? career,
        TimeWarpController warp)
    {
        warp.SetMaxPhysicsIndex(settings.MaxPhysicsTimewarpIndex);
        ApplyFlightProfile(settings, world, fleet, sim, career);
        GameFlow.ApplyAudio(settings);
    }

    /// <summary>
    /// Lleva a las naves el perfil de vuelo de la partida.
    ///
    /// La dificultad que se compone sale del mundo que abrio la escena —el
    /// archivo al continuar— y no de los ajustes ni del sistema que ya trae el
    /// simulador. Es el tramo que el item 478 declaro hueco: la prueba del
    /// continuar llama a <see cref="ApplyFlightSettings"/> con la dificultad que
    /// el archivo dicta y por eso no ve quien elige el argumento.
    ///
    /// Es estatica e interna para que la prueba de pantallas la apriete sin
    /// reflexion sobre nombres privados (item 483): un renombre de
    /// <c>ApplySettings</c> o de un campo lanzaba NullReferenceException, el
    /// menu no la capturaba y la escena quedaba viva hasta el tope en vez de
    /// fallar.
    /// </summary>
    internal static void ApplyFlightProfile(
        GameSettings settings,
        WorldSettings world,
        VesselFleet? fleet,
        FlightSimulator sim,
        CareerState? career)
        => ApplyFlightSettings(settings, world.Difficulty, world.Sandbox, fleet, sim, career);

    /// <summary>
    /// Lleva el perfil de vuelo de la partida a las naves.
    ///
    /// Es estatico e interno por la misma razon que <see cref="NewGameWorld"/>:
    /// la prueba de escena tiene que apretar la misma puerta que la escena y no
    /// una copia de la cuenta. La escena la llama desde
    /// <see cref="ApplyFlightProfile"/>, que es el tramo que
    /// <see cref="ApplySettings"/> usa en el arranque, al revertir y al cargar
    /// una partida.
    ///
    /// El ajuste del jugador llega ya combinado con el termico del preset de
    /// dificultad: el selector imprime el factor del preset y hasta el item 436
    /// ese factor no llegaba al calor. El paracaidas tiene la misma forma (item
    /// 442), y la tolerancia de aterrizaje sale de la carrera.
    ///
    /// La dificultad que se compone es <paramref name="difficulty"/>, la de la
    /// partida, y no la de <see cref="GameFlow.Settings"/> (item 472). El mundo
    /// de la partida sale del archivo al continuar, mientras que la pantalla de
    /// partida nueva escribe su eleccion en los ajustes al pulsar: si el perfil
    /// leyera los ajustes, tocar otro nivel y continuar dejaba planetas de una
    /// dificultad y calor/paracaidas de otra. El ajuste del jugador
    /// (<c>HeatDifficulty</c> y <c>ParachuteDifficulty</c>) sigue saliendo de los
    /// ajustes: es su preferencia, no el balance de la partida.
    ///
    /// La dificultad se escribe en la flota y no en el simulador activo (item
    /// 458): es un dato de la partida, no de una nave. Con una sola nave el
    /// resultado es el mismo de antes; con varias, todas la heredan al
    /// incorporarse y el relevo con <c>C</c> no puede devolver la fisica ni el
    /// HUD a Normal.
    ///
    /// La carrera entra como estado y no como multiplicador ya resuelto (item
    /// 477): asi la tolerancia de aterrizaje sale del mismo estado que paga los
    /// vuelos y no hay una segunda lectura del disco que pueda ver otra compra.
    /// Con carrera nula el perfil queda con la tolerancia nominal, que es lo
    /// que corresponde a una sesion sin carrera.
    /// </summary>
    internal static void ApplyFlightSettings(
        GameSettings settings,
        Difficulty difficulty,
        SandboxOptions sandbox,
        VesselFleet? fleet,
        FlightSimulator sim,
        CareerState? career)
    {
        System.ArgumentNullException.ThrowIfNull(settings);
        System.ArgumentNullException.ThrowIfNull(sim);

        double landingTolerance = career is null
            ? 1.0
            : PrecisionLandingRules.ToleranceMultiplier(career);

        var profile = new FlightDifficulty(
            settings.HeatMultiplierFor(difficulty),
            settings.ParachuteMultiplierFor(difficulty),
            landingTolerance);

        // Las casillas viajan en la misma pasada que la dificultad: son el otro
        // dato de la partida que la flota escribe en todas las naves, y separarlas
        // dejaria el defecto que el item 458 corrigio para el perfil (una nave con
        // el ajuste y las demas en los valores de fabrica).
        if (fleet is null)
        {
            profile.ApplyTo(sim);
            sandbox.ApplyTo(sim);
            return;
        }

        fleet.Difficulty = profile;
        fleet.Sandbox = sandbox;
    }

    /// <summary>
    /// Lee el progreso de carrera del disco en un solo punto: la carrera y sus
    /// mejoras. La escena reparte ese unico estado entre la tolerancia de
    /// aterrizaje de la flota y la economia que paga los vuelos (item 477).
    ///
    /// Antes eran dos lecturas con reglas distintas: la tolerancia leia carrera
    /// y mejoras, y la economia leia solo la carrera. Con una mejora comprada,
    /// una mitad la veia y la otra no; y un archivo de mejoras roto dejaba la
    /// tolerancia nominal sin avisar.
    ///
    /// Las mejoras se cargan solo sobre una carrera que existia: el progreso de
    /// un archivo viejo no puede regalar compras en una carrera nueva, la misma
    /// regla que aplica el editor. Un archivo roto no tira el vuelo: la carrera
    /// arranca de cero, o queda sin mejoras, y el aviso lo dice.
    ///
    /// Es estatico e interno por la misma razon que <see cref="WorldForStart"/>:
    /// la prueba de escena tiene que entrar por la misma puerta que la escena,
    /// con sus propios archivos temporales, y no por una copia de la carga.
    /// </summary>
    internal static CareerState LoadCareerProgress(
        string careerPath,
        string upgradePath,
        out string? notice,
        bool localizeNotice = false)
    {
        notice = null;

        CareerState career;
        try
        {
            if (!PlayerFile.Exists(careerPath)) return CareerRules.NewCareer();
            // El lector del nucleo es el unico que abre el respaldo cuando el
            // archivo vivo no valida (items 709 y 716); la escena solo recoge si
            // hubo que usarlo para avisarlo.
            career = CareerState.LoadFile(careerPath, out bool fromBackup);
            notice = BackupNoticeFor(fromBackup, careerPath, localizeNotice);
        }
        catch (System.Exception error)
            when (error is CareerException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            notice = localizeNotice
                ? HubReadNotice("hub.notice.careerRead", error)
                : $"No se pudo leer la carrera ({error.Message}). Se empieza de nuevo.";
            return CareerRules.NewCareer();
        }

        try
        {
            if (!PlayerFile.Exists(upgradePath)) return career;
            CareerUpgrades.LoadFile(upgradePath, career, out bool fromBackup);
            string? upgradeNotice = BackupNoticeFor(fromBackup, upgradePath, localizeNotice);

            if (upgradeNotice is not null)
            {
                notice = notice is null ? upgradeNotice : notice + " " + upgradeNotice;
            }
        }
        catch (System.Exception error)
            when (error is CareerException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            string upgradeError = localizeNotice
                ? HubReadNotice("hub.notice.upgradesRead", error)
                : $"No se pudo leer el progreso de mejoras ({error.Message}). Se vuela sin mejoras.";
            notice = notice is null ? upgradeError : notice + " " + upgradeError;
        }

        return career;
    }

    /// <summary>
    /// Estado inicial: nave apoyada en tierra firme, en el ecuador si se puede.
    ///
    /// La Tierra tiene mar, asi que un angulo fijo puede caer en el oceano y la
    /// nave empezaria amerizada; se busca el primer tramo de suelo seco.
    /// </summary>
    private OrbitalState SpawnState(bool fromEditor, out bool onPlatform)
    {
        var earth = _system.Require("Earth");
        double angle = 0.0;
        onPlatform = false;

        for (int i = 0; i < 720; i++)
        {
            double candidate = i * System.Math.Tau / 720.0;

            if (!_system.IsWaterAt(earth, candidate))
            {
                angle = candidate;
                onPlatform = fromEditor;
                break;
            }
        }

        double terrain = _system.TerrainHeightAt(earth, angle);
        Vec2d spawnPosition = Vec2d.FromAngle(angle, earth.Radius + terrain + (onPlatform ? 0.0 : 0.5));

        // Sin suelo seco detectable se conserva el arranque anterior, igual
        // que en los ejemplos: el estado físico usa el marco del cuerpo.
        return new OrbitalState(0, spawnPosition,
            onPlatform ? Vec2d.Zero : CoRotation.VelocityAt(earth, spawnPosition));
    }

    public override void _Process(double delta)
    {
        if (_mapNodeDrag is not null && (_paused || !Input.IsMouseButtonPressed(MouseButton.Left)))
            _mapNodeDrag = null;
        if (_renderer is null || _paused)
        {
            return;
        }

        // Entrada continua: acelerador y giro. Con un tripulante afuera las
        // manos estan en la mochila, asi que el mismo par de teclas lo mueve a
        // el y la nave queda sin ordenes: es la lectura directa de la referencia.
        //
        // Se consulta el plantel y no el campo que copia AdvanceCrew: el
        // tripulante sale en el manejador de entrada, y ese campo recien se
        // actualiza al final del fotograma. Con el campo, el mismo fotograma de
        // la salida todavia veia tripulacion a bordo y la nave recibia el giro
        // y el traslado que el jugador tenia apretados al bajarse.
        _outside = CrewRoster.Of(_vessel).Outside;
        bool evaActive = _outside is not null;

        // Shift separa el RCS lateral de la rueda: son las mismas flechas.
        bool shiftHeld = Input.IsKeyPressed(Key.Shift);

        if (evaActive)
        {
            DriveEva(delta);
        }
        else
        {
            if (Input.IsKeyPressed(Key.W))
            {
                _throttle = System.Math.Min(1.0, _throttle + delta * 0.8);
            }

            if (Input.IsKeyPressed(Key.S))
            {
                _throttle = System.Math.Max(0.0, _throttle - delta * 0.8);
            }

            _turn = 0;
            if (Input.IsKeyPressed(Key.A))
            {
                _turn += 1;
            }

            if (Input.IsKeyPressed(Key.D))
            {
                _turn -= 1;
            }

            ApplyMapPilotInput(delta);
            ApplyFlightPilotInput(delta);

            // Traslado con el RCS: la flecha arriba empuja la nave hacia el morro
            // y la de abajo hacia la cola, sin girarla. Es el eje direccional que
            // en la referencia comparte el mando con el giro; aca las flechas
            // laterales ya son de la rueda, asi que el eje del morro va en el
            // vertical y el lateral se pide con Shift, que estaba libre. Las dos
            // entran al mismo eje local: el nucleo gira el pedido con la nave.
            _translate = ManualTranslation(
                forward: Input.IsKeyPressed(Key.Up),
                backward: Input.IsKeyPressed(Key.Down),
                left: shiftHeld && Input.IsKeyPressed(Key.Left),
                right: shiftHeld && Input.IsKeyPressed(Key.Right));
        }

        // Traccion de ruedas: solo actua con la nave apoyada y con ruedas
        // (el nucleo lo decide). Las flechas no chocan con el giro, y con Shift
        // pasan al RCS lateral: la misma pulsacion no puede pedir las dos cosas.
        _drive = ManualDrive(
            shiftHeld,
            left: Input.IsKeyPressed(Key.Left),
            right: Input.IsKeyPressed(Key.Right));

        // Con un piloto al mando la nave no acepta ordenes de traslado: el eje se
        // limpia para que la ultima flecha que apreto el jugador no siga
        // empujando durante una maniobra automatica.
        if (Piloting)
        {
            _sim.TranslationAxis = Vec2d.Zero;
        }

        if (_guidance is not null)
        {
            _guidance.Update(_sim);

            if (_guidance.OrbitReached)
            {
                FinishAscent();
            }
        }
        else if (_transferPilot is not null)
        {
            Warp.SetIndex(_transferPilot.SuggestedWarpIndex(_sim, delta));
            _transferPilot.Update(_sim);

            if (_transferPilot.IsFinished)
            {
                FinishTransfer();
            }
        }
        else if (_burnPilot is not null)
        {
            // Con la maniobra en curso manda el piloto: acelera hasta el
            // encendido sin pasarse y vuelve a tiempo real para quemar.
            if (_burnPilot.WantsRealtime)
            {
                Warp.Reset();
            }
            else if (_burnPilot.Phase == BurnPhase.Waiting)
            {
                double remaining = _burnPilot.TimeUntilStart(_sim.Time);
                Warp.SetIndex(Warp.IndexThatDoesNotOvershoot(remaining, 0.1));
            }

            _burnPilot.Update(_sim);

            if (_burnPilot.IsFinished)
            {
                FinishBurn();
            }
        }
        else
        {
            // Unico punto donde la escena copia los cuatro ejes del jugador al
            // simulador. Con un tripulante afuera se apagan antes de la copia:
            // limpiarlos arriba, en la rama que lee las teclas sin EVA, dejaba
            // el giro y el traslado con el ultimo valor de a bordo y esta
            // escritura los reaplicaba sobre la nave que ToggleEva acaba de
            // soltar.
            ApplyManualAxes(_sim, evaActive, ref _throttle, ref _turn, ref _drive, ref _translate);
        }

        _fleet?.Advance(delta);
        if (_fleet is { LastWarpStop: not VesselFleet.WarpStopReason.None } stoppedFleet)
        {
            bool spanish = Localization.Current != Language.English;
            _hud.ShowMessage(stoppedFleet.LastWarpStop switch
            {
                VesselFleet.WarpStopReason.Eva => spanish
                    ? "Tiempo real: tripulante afuera." : "Real time: crew outside.",
                VesselFleet.WarpStopReason.ClockMismatch => spanish
                    ? "Tiempo real: relojes de flota distintos." : "Real time: fleet clocks differ.",
                VesselFleet.WarpStopReason.Alarm => spanish
                    ? "Alarma: tiempo real." : "Alarm: real time.",
                VesselFleet.WarpStopReason.VesselProximity => spanish
                    ? "Tiempo real: otra nave próxima." : "Real time: nearby vessel.",
                VesselFleet.WarpStopReason.OrbitalEvent => spanish
                    ? "Tiempo real: evento orbital." : "Real time: orbital event.",
                _ => spanish ? "Tiempo real: límite de seguridad." : "Real time: safety limit."
            });
        }

        // El motivo de la traccion lo produce el paso que acaba de correr: la
        // rueda solo se consulta con la nave apoyada, asi que en el aire el
        // nucleo no rechaza nada. Se avisa una vez por transicion y se cierra
        // al soltar las flechas.
        AnnounceRejection(ref _driveRejection, _drive != 0.0 ? _sim.TractionRejection : null);

        // El acelerador pedido tambien se avisa: bajo rieles el paso lo corta
        // porque el salto no aplica empuje. Sin el aviso el jugador ve el motor
        // apagado sin saber por que, y el pedido original era "no se simula ni
        // avisa" (item 714). El nucleo solo publica el motivo cuando hubo un
        // pedido, asi que no hace falta condicionarlo en la escena.
        AnnounceRejection(ref _throttleRejection, _sim.ThrottleRejection);

        TryDock();
        AnnounceFlightEvents();
        AdvanceCrew();
        AdvanceChallenge();
        _hud.CareerText = Hud.FundsLine(_income?.Career.Funds);
        AdvanceFlightTutorial();

        _audio.Tick(delta, _sim);
        _telemetry.TryRecord(_sim);

        if (_target is not null)
        {
            UpdateTransferPlan();
        }

        UpdatePrediction();

        _renderer.MapGiantWarpSpeed = Warp.Speed;
        _renderer.QueueRedraw();
        TickAutoSave(delta);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_renderer is null)
        {
            return;
        }

        if (TryStartMapNodeDrag(@event))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!_paused && HandleSystemChartCameraInput(@event))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!_paused && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left, AltPressed: false } systemClick
            && TrySelectSystemBody(systemClick.Position))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        // Alt + clic izquierdo activa la pieza que se toca en la vista de
        // vuelo. Alt lo separa de los controles que ya existen y deja el clic
        // simple libre para lo que se agregue despues.
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left, AltPressed: true } click)
        {
            if (!_paused)
            {
                ActivatePartAtClick(click.Position);
            }

            return;
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        // La pantalla de trucos se cierra con `Esc` antes que el menu de pausa:
        // es una pantalla abierta encima del vuelo, y la tecla tiene que cerrar
        // la de arriba. Con la pausa sola, `Esc` reanudaba el vuelo y dejaba los
        // trucos en pantalla.
        if (_sandboxPanel.IsOpen && key.Keycode == Key.Escape)
        {
            _sandboxPanel.Close();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (ApplyPauseKey(key.Keycode, _paused, out bool pausedAfter))
        {
            if (pausedAfter)
            {
                PauseGame();
            }
            else
            {
                ResumeGame();
            }
            GetViewport().SetInputAsHandled();
            return;
        }

        // La bitacora de vuelo se abre y se cierra por tabla y antes del corte
        // de pausa: es una consulta del historial, no una accion de vuelo, asi
        // que tambien responde con la pausa abierta.
        if (ApplyLogKey(key.Keycode, _hud.LogOpen, out bool logOpenAfter))
        {
            _hud.SetLogOpen(logOpenAfter);
            StudyInterface(logOpenAfter ? Ors.Core.Telemetry.InterfaceAction.LogOpened : Ors.Core.Telemetry.InterfaceAction.LogClosed);
            return;
        }

        if (_paused)
        {
            return;
        }

        // La escala de tiempo se despacha por una sola tabla, la misma que arma
        // la prueba de escena. Decrease ya existia en el nucleo y no tenia
        // llamador: el jugador podia subir y volver a x1, pero no bajar un
        // escalon sin reiniciar la escala.
        if (HandleManualWarpKey(key.Keycode))
        {
            return;
        }

        // La reversion se despacha por tabla, igual que la escala de tiempo: la
        // prueba de escena aprieta la misma tecla que el jugador, asi que la
        // tecla no puede volver a quedar sin llamador sin que el autotest lo
        // note.
        if (ApplyRevertKey(_revert, key.Keycode, _system, out FlightSimulator? reverted))
        {
            ApplyRevertedFlight(reverted);
            return;
        }

        // La partida en vuelo se despacha por tabla, igual que la escala de
        // tiempo y la reversion: la prueba de escena aprieta F5 y F9, las mismas
        // teclas del jugador, asi que ninguna de las dos puede quedar sin
        // llamador sin que el autotest lo note.
        if (ApplySaveKey(
                key.Keycode,
                _sim,
                _fleet,
                _system,
                GameFlow.SystemPath,
                GameFlow.SavePath,
                out LoadedSave? loadedGame,
                out bool loadOk,
                out string saveMessage,
                GameFlow.Tutorials,
                _income?.Career.CompletedMissions,
                _challengeProgress))
        {
            HandleSaveOutcome(loadedGame, loadOk, saveMessage);
            return;
        }

        // Las teclas del flujo de viaje tambien se despachan por tabla, por la
        // misma razon que la escala de tiempo, la reversion y la partida: la
        // prueba de escena aprieta la misma tecla que el jugador contra la
        // tabla, asi que ninguna de estas cinco puede quedar sin llamador sin
        // que el autotest lo note.
        if (ApplyTargetKey(key.Keycode, _sim, _target, out CelestialBody? selectedTarget, out string targetMessage))
        {
            HandleTargetOutcome(selectedTarget, targetMessage);
            return;
        }

        // Las seis teclas del nodo (crear, los dos ejes y borrar) se despachan
        // por tabla, igual que la escala de tiempo y el resto del flujo: la
        // prueba de escena aprieta las mismas teclas que el jugador, asi que
        // ninguna puede quedar sin llamador sin que el autotest lo note.
        if (ApplyNodeKey(
                key.Keycode,
                _sim,
                new NodePlan(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial),
                out NodePlan nodePlan,
                out bool nodeCancelled,
                out string nodeKeyMessage))
        {
            HandleNodeOutcome(nodePlan, nodeCancelled, nodeKeyMessage);
            return;
        }

        if (ApplyManoeuvreKey(
                key.Keycode,
                _sim,
                _vessel,
                _node,
                out BurnAutopilot? nodePilot,
                out string nodeMessage))
        {
            HandleManoeuvreOutcome(nodePilot, nodeMessage);
            return;
        }

        // El salto a la ventana se despacha por tabla, igual que el resto: la
        // prueba de escena aprieta Shift+G, la misma tecla del jugador, asi que
        // el salto no puede quedar sin llamador sin que el mixed test lo note.
        // Va antes que la transferencia porque comparte la tecla: sin Shift, la
        // tecla sigue siendo G transferir.
        if (ApplyWindowKey(
                key.Keycode,
                key.ShiftPressed,
                _sim,
                _plan,
                out _,
                out string windowMessage, _fleet))
        {
            _hud.ShowMessage(windowMessage);
            return;
        }

        if (ApplyTransferKey(
                key.Keycode,
                _sim,
                _vessel,
                _target,
                _plan,
                out TransferAutopilot? transferPilot,
                out string transferMessage))
        {
            HandleTransferOutcome(transferPilot, transferMessage);
            return;
        }

        if (ApplyEvaKey(key.Keycode, _sim, _vessel, out bool evaExited, out string evaMessage))
        {
            HandleEvaOutcome(evaExited, evaMessage);
            return;
        }

        // Las cinco teclas de vuelo que quedaban en el switch se despachan por
        // tabla, igual que la escala de tiempo y el resto del flujo: la prueba
        // de escena aprieta la misma tecla del jugador contra la tabla, asi que
        // Espacio, Retroceso, Enter, C y O no pueden quedar sin llamador ni
        // cambiar de efecto sin que el autotest lo note.

        // Espacio: separa la etapa activa. El sonido de la separacion se oye
        // siempre, como antes, aunque no hubiera etapa que descartar.
        if (ApplySeparateKey(key.Keycode, _sim, out _))
        {
            _audio.PlayStage();
            return;
        }

        // Aborto de lanzamiento. Retroceso no lo usa ninguna otra tecla ni el
        // sondeo continuo de _Process (W/S acelerador, A/D giro,
        // izquierda/derecha ruedas), y es la tecla de aborto del genero.
        if (ApplyAbortKey(key.Keycode, _sim, out AbortResult abort, out string abortMessage))
        {
            HandleAbortOutcome(abort, abortMessage);
            return;
        }

        if (ApplyLaunchKey(key.Keycode, _sim, _vessel, _revert))
        {
            return;
        }

        if (ApplyFleetKey(key.Keycode, _fleet, _sim, out FlightSimulator? fleetNext, out string fleetMessage))
        {
            HandleFleetOutcome(fleetNext, fleetMessage);
            return;
        }

        if (ApplyPumpKey(key.Keycode, _vessel, out TransferResult pumped, out string pumpMessage))
        {
            HandlePumpOutcome(pumped, pumpMessage);
            return;
        }

        // La sonda de prueba y el trasvase desde una nave acoplada tambien se
        // despachan por tabla, por la misma razon que el resto del flujo: la
        // prueba de escena aprieta Y y U, las mismas teclas del jugador, asi que
        // ninguna de las dos puede quedar sin llamador sin que el autotest lo
        // note.
        if (ApplyProbeKey(key.Keycode, _fleet, _sim, out FlightSimulator? probeDropped, out string probeMessage))
        {
            HandleProbeOutcome(probeDropped, probeMessage);
            return;
        }

        if (ApplyDockedTransferKey(
                key.Keycode,
                _fleet,
                _sim,
                out TransferResult dockedTransfer,
                out string dockedTransferMessage))
        {
            HandleDockedTransferOutcome(dockedTransfer, dockedTransferMessage);
            return;
        }

        // El paracaidas tambien se despacha por tabla: F es la tecla que salva
        // la nave en el descenso final y era la ultima tecla de vuelo con regla
        // en el nucleo que quedaba dentro del switch, donde ninguna escena la
        // apretaba. Con la tabla, la prueba de escena aprieta la misma tecla que
        // el jugador y el aviso queda cubierto.
        if (ApplyParachuteKey(key.Keycode, _vessel, _sim, out string parachuteMessage))
        {
            _hud.ShowMessage(parachuteMessage);
            return;
        }

        // Las teclas que cambian de vista se despachan por tabla, igual que el
        // resto: la prueba de escena aprieta las mismas teclas que el jugador
        // contra la tabla, asi que +, - y E no pueden quedar sin llamador ni
        // cambiar de efecto sin que el mixed test lo note.
        if (ApplyZoomKey(key.Keycode, _renderer.Zoom, out double zoomAfter))
        {
            _renderer.Zoom = zoomAfter;
            return;
        }

        if (ApplyEditorKey(key.Keycode, out string editorScene))
        {
            GetTree().ChangeSceneToFile(editorScene);
            return;
        }

        // El cardan se despacha por tabla, como el resto de las teclas de vuelo:
        // la prueba de escena aprieta Q contra la misma tabla, asi que el
        // interruptor no puede quedar sin llamador sin que el autotest lo note.
        if (ApplyGimbalKey(
                key.Keycode,
                _vessel,
                out _,
                out _,
                out string gimbalMessage))
        {
            _hud.ShowMessage(gimbalMessage);
            return;
        }

        // Las teclas fijas del juego (el piloto, las dos vistas, el silencio y
        // los dos teletransportes) no pasan por la tabla de acciones: se
        // despachan por la tabla de roles. Para que el jugador no pueda atarlas
        // a una accion y taparlas, el conjunto vive en KeyBindings.Reserved, que
        // se arma con KeyBindings.Fixed; el rol sale de FixedRoleFor, la misma
        // entrada que arma Reserved y que escribe la franja.
        //
        // El despacho se recorre en FixedDispatch y no se escribe a mano: con un
        // `switch` sin `default`, una septima tecla quedaba reservada, sin
        // despacho y sin aviso, porque las vistas y el silencio entran por otras
        // dos puertas (hallazgo 6 de REVISION-501.md).
        DispatchFixedKey(key.Keycode);
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla del aborto: el sonido de la separacion y
    /// el refresco de la nave en el HUD solo cuando de verdad abrio, y en todos
    /// los casos el aviso, que ya viene redactado por la tabla.
    ///
    /// La decision y el motivo los pone el nucleo
    /// (<see cref="AbortRules.CanAbort"/>); aca solo se avisa. Los escombros los
    /// crea el simulador en su propia lista, asi que la vista de vuelo los
    /// dibuja desde el fotograma siguiente sin que la escena haga nada.
    /// </summary>
    private void HandleAbortOutcome(AbortResult abort, string message)
    {
        if (abort.Aborted)
        {
            _audio.PlayStage();
            _hud.Vessel = _vessel;
        }

        _hud.ShowMessage(message);
    }

    /// <summary>
    /// Activa la pieza de la nave activa mas cercana al clic, si su centro cae a
    /// menos de metro y medio del punto tocado en el mundo.
    ///
    /// Solo traduce el clic: la accion de la zona y el motivo del rechazo los
    /// decide <see cref="ActivationZones.TryActivate"/> en el nucleo, con las
    /// mismas reglas de vuelo que usan las teclas.
    /// </summary>
    private void ActivatePartAtClick(Vector2 screen)
    {
        if (_renderer.SystemView || _renderer.MapMode)
        {
            _hud.ShowMessage("Las piezas se activan en la vista de vuelo.");
            return;
        }

        if (!_renderer.TryToWorld(screen, out Vec2d world))
        {
            _hud.ShowMessage("Todavia no hay una vista de vuelo para ubicar el clic.");
            return;
        }

        const double reach = 1.5;
        PartInstance? picked = null;
        double nearest = reach;

        foreach (PartInstance part in _vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            Vec2d center = _sim.RigidBody.LocalPointToWorld(
                part.LocalCenter - _sim.RigidBody.LocalCenterOfMass);
            double distance = (center - world).Magnitude;

            if (distance < nearest)
            {
                nearest = distance;
                picked = part;
            }
        }

        if (picked is null)
        {
            _hud.ShowMessage("No hay ninguna pieza de la nave en ese punto.");
            return;
        }

        // El nombre de la accion lo tiene la zona del nucleo, no la pieza. Se
        // lee antes de activar porque una accion consumada retira su zona: el
        // paracaidas ya desplegado no vuelve a ofrecer la suya. Una pieza sin
        // zona no tiene accion pendiente y el motivo del nucleo ya la nombra,
        // asi que se muestra tal cual en lugar de inventar un texto generico.
        ActivationZone? zone = ActivationZones.Zones(_vessel, _sim, _fleet!)
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Part, picked));

        if (!ActivationZones.TryActivate(_vessel, picked, _sim, _fleet!, out string reason))
        {
            _hud.ShowMessage($"{PartDisplayNames.InCurrentLanguage(picked.Definition)}: {reason}");
            return;
        }

        // Si la accion se ejecuto, la zona existia: el nucleo la habria
        // rechazado sin ella. Por eso el nombre de la accion esta disponible.
        _hud.ShowMessage($"{PartDisplayNames.InCurrentLanguage(picked.Definition)}: {zone!.Name}.");
    }

    private void PauseGame()
    {
        _mapPilot?.CancelInteraction();
        _flightPilot?.CancelInteraction();
        if (!_paused)
        {
            _pause.UseContextFrame(SnapshotPauseContext());
            StudyInterface(Ors.Core.Telemetry.InterfaceAction.PauseOpened);
        }
        _paused = true;
        if (_renderer is not null) _renderer.MapPlanetMotionPaused = true;
        _pause.Open(DescribeStatus());
    }

    private void ResumeGame()
    {
        if (_paused) StudyInterface(Ors.Core.Telemetry.InterfaceAction.Resumed);
        _paused = false;
        if (_renderer is not null) _renderer.MapPlanetMotionPaused = false;
        _pause.Close();
        _sandboxPanel.Close();
        _pause.UseContextFrame(null);
        _sandboxPanel.UseContextFrame(null);
    }

    private Texture2D? SnapshotPauseContext()
    {
        // El último fotograma del viewport es exactamente el vuelo, mapa o
        // vista de sistema previa al modal. No se crea una escena de fondo.
        if (_renderer is null || DisplayServer.GetName() == "headless") return null;
        using Image? frame = GetViewport().GetTexture().GetImage();
        return frame is not null && !frame.IsEmpty() ? ImageTexture.CreateFromImage(frame) : null;
    }

    /// <summary>
    /// Cablea la pantalla de trucos a la escena: las cuatro conexiones que
    /// convierten el toque del jugador en vuelo. La señal del menu de pausa la
    /// abre con las casillas de la partida, la casilla escribe la partida por
    /// <see cref="ApplySandbox"/>, el boton de relleno pasa por
    /// <see cref="RefillTanks"/> y el cierre reanuda el vuelo.
    ///
    /// Es un metodo y no cuatro lineas sueltas de <see cref="_Ready"/> porque la
    /// prueba de escena tiene que recorrer el mismo cableado (item 560): hasta
    /// esa unidad <c>--pause-test</c> armaba un panel suelto y disparaba la
    /// señal del menu contra un sumidero, asi que cambiar <see cref="ApplySandbox"/>
    /// o <see cref="RefillTanks"/> dejaba la escena verde —media la pantalla y
    /// no la puerta—. La prueba arma un <see cref="Main"/> fuera del arbol y
    /// entra por aca, con lo que las conexiones que se miden son las que corre
    /// el jugador y no una copia.
    ///
    /// Escribe las tres referencias que el cableado necesita
    /// (<c>_sandboxPanel</c>, <c>_pause</c> y <c>_hud</c>) porque la escena de la
    /// prueba no corre <see cref="_Ready"/>: sin ellas <see cref="OpenSandbox"/>
    /// y <see cref="RefillTanks"/> leerian campos nulos.
    /// </summary>
    internal void InstallSandboxScreen(SandboxPanel panel, PauseMenu menu, Hud hud)
    {
        _sandboxPanel = panel;
        _pause = menu;
        _hud = hud;

        _pause.SandboxRequested += OpenSandbox;
        _sandboxPanel.Changed += ApplySandbox;
        _sandboxPanel.RefillRequested += RefillTanks;
        _sandboxPanel.Closed += ResumeGame;
    }

    /// <summary>
    /// Abre la pantalla de trucos con las casillas de la partida. Cierra el menu
    /// de pausa para que no queden dos paneles apilados sobre el mismo vuelo.
    /// </summary>
    private void OpenSandbox()
    {
        _pause.Close();
        _sandboxPanel.UseContextFrame(_pause.ContextFrame);
        _sandboxPanel.Open(_world.Sandbox);
        StudyInterface(Ors.Core.Telemetry.InterfaceAction.SandboxOpened);
    }

    /// <summary>
    /// Aplica las casillas de sandbox a la partida en curso.
    ///
    /// Es la puerta unica del cambio en vivo, igual que
    /// <see cref="ApplyFlightProfile"/> lo es del arranque, la reversion y la
    /// carga: el mundo de la partida guarda el estado y el mismo metodo que arma
    /// el perfil de vuelo lo escribe en la flota. Si la pantalla escribiera cada
    /// simulador por su cuenta, el relevo con <c>C</c> devolveria la fisica a las
    /// reglas sin trucos, que es el defecto que el item 458 corrigio para la
    /// dificultad.
    ///
    /// El disco no se toca aca: el vuelo cambia en el acto y el archivo se
    /// escribe con <c>F5</c>, que es el unico escritor de la partida
    /// (<see cref="SaveGameService.Capture"/> lee <c>simulator.Sandbox</c>).
    /// Encender un truco y salir sin guardar pierde la casilla, igual que
    /// cualquier otro cambio en vuelo (item 560).
    /// </summary>
    internal void ApplySandbox(SandboxOptions sandbox)
    {
        _world = _world with { Sandbox = sandbox };
        ApplyFlightProfile(GameFlow.Settings, _world, _fleet, _sim, _income?.Career);
    }

    /// <summary>
    /// Rellena los tanques de la nave activa, que es el boton de la referencia. El
    /// numero de tanques lo cuenta el nucleo; la escena solo lo publica en la
    /// pantalla y en el HUD.
    /// </summary>
    private void RefillTanks()
    {
        int tanks = SandboxOptions.Refill(_sim.Vessel);
        _sandboxPanel.ShowRefillResult(tanks);

        _hud.ShowMessage(tanks > 0
            ? string.Format(Localization.Get("sandbox.refilled"), tanks)
            : Localization.Get("sandbox.refilledNone"));
    }

    private string DescribeStatus()
        => Hud.PauseStatusLine(
            _sim.AltitudeAboveSeaLevel,
            _sim.Speed,
            _sim.CurrentOrbit,
            _sim.CurrentBody.Radius);

    private void ToggleAutopilot()
    {
        _guidance = _guidance is null ? new AscentGuidance() : null;
        _hud.Guidance = _guidance;

        if (_guidance is not null)
        {
            _sim.Launch();
            _vessel.SetEngines(true);
        }
    }

    /// <summary>
    /// Cierra el piloto de ascenso cuando llega a su fase final. El marcador
    /// del HUD se apaga solo, porque sale de <see cref="AscentGuidance.OrbitReached"/>;
    /// la referencia se suelta igual porque, mientras el piloto sigue vivo, la
    /// escena le cede el mando y no vuelve a leer el acelerador ni el giro del
    /// jugador. Asi, despues de la insercion, las manos vuelven al jugador y
    /// volver a pulsar P arranca un piloto nuevo desde el principio.
    /// </summary>
    private void FinishAscent()
    {
        AscentGuidance pilot = _guidance!;

        _guidance = null;
        _hud.Guidance = null;

        _hud.ShowMessage(
            $"Ascenso completado: orbita con periapsis {pilot.LastPeriapsis - _sim.CurrentBody.Radius:0} m.");
    }

    /// <summary>
    /// Aplica lo que devolvio <see cref="ApplyNodeKey"/>. Cuando la tecla fue
    /// <c>B</c> corta la quema en curso antes de soltar el nodo; cuando hay un
    /// plan nuevo copia los cuatro campos de la escena y lo republica.
    ///
    /// El aviso se muestra solo si la tabla lo redacto: con nodo vivo la linea
    /// que ve el jugador es la de <see cref="ApplyNode"/>, que trae las cifras
    /// del plan, y repetirla desde aca la duplicaria.
    ///
    /// Es interna para que la prueba de escena apriete esta puerta y no una
    /// copia, igual que <see cref="HandleFleetOutcome"/>.
    /// </summary>
    internal void HandleNodeOutcome(NodePlan plan, bool cancelled, string message, bool announce = true)
    {
        if (cancelled)
        {
            _burnPilot?.Cancel();
            _burnPilot = null;
            _hud.Burn = null;
        }

        // Sin nodo nuevo ni borrado no se republica nada: el rechazo de "hace
        // falta estar en una orbita" no tiene que tocar el nodo que ya existia
        // ni cambiar la vista.
        if (cancelled || plan.Orbit is not null)
        {
            _nodeOrbit = plan.Orbit;
            _nodeTime = plan.Time;
            _nodePrograde = plan.Prograde;
            _nodeRadial = plan.Radial;

            RebuildManoeuvreNode(announce);
        }

        if (message.Length > 0)
        {
            _hud.ShowMessage(message);
        }
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla del nodo: si entrego un piloto lo pone a
    /// ejecutar en tiempo real, y en todos los casos muestra el aviso, que ya
    /// viene redactado por la tabla.
    ///
    /// Una quema no se puede hacer con el tiempo acelerado, asi que la tabla
    /// entrega el piloto y la escena fuerza tiempo real. La guia de ascenso se
    /// descarta porque los dos pilotos pelean por el mismo mando.
    ///
    /// Es interna para que la prueba de escena apriete esta puerta y no una
    /// copia, igual que <see cref="HandleFleetOutcome"/>.
    /// </summary>
    internal void HandleManoeuvreOutcome(BurnAutopilot? pilot, string message)
    {
        if (pilot is null)
        {
            _hud.ShowMessage(message);
            return;
        }

        Warp.Reset();
        _guidance = null;
        _hud.Guidance = null;

        _burnPilot = pilot;
        _hud.Burn = pilot;
        _hud.ShowMessage(message);
    }

    private void FinishBurn()
    {
        BurnAutopilot pilot = _burnPilot!;
        bool completed = pilot.Phase == BurnPhase.Done;

        _burnPilot = null;
        _hud.Burn = null;

        if (completed)
        {
            _nodeOrbit = null;
            ApplyNode(null);
            _node = null;
            _hud.ShowMessage($"Maniobra completada: {pilot.ExecutedDeltaV:0} m/s aplicados.");
        }
        else
        {
            _hud.ShowMessage("Maniobra abortada: sin combustible o sin motor.");
        }
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla de la transferencia: si entrego un piloto
    /// arranca el viaje, y en todos los casos muestra el aviso, que ya viene
    /// redactado por la tabla. Los otros pilotos se sueltan porque comparten el
    /// mando de la nave.
    ///
    /// Es interna para que la prueba de escena apriete esta puerta y no una
    /// copia, igual que <see cref="HandleFleetOutcome"/>.
    /// </summary>
    internal void HandleTransferOutcome(TransferAutopilot? pilot, string message)
    {
        if (pilot is null)
        {
            _hud.ShowMessage(message);
            return;
        }

        _guidance = null;
        _burnPilot = null;
        _hud.Guidance = null;
        _hud.Burn = null;

        _transferPilot = pilot;
        _hud.TransferPilot = pilot;
        _hud.ShowMessage(message);
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla de la EVA: suelta el mando del jugador
    /// cuando hubo salida y muestra el aviso, que ya viene redactado por la
    /// tabla.
    ///
    /// El piloto se baja y el mando queda en la mochila: si la nave conservara
    /// el acelerador a fondo, seguiria acelerando y gastando propelente mientras
    /// el jugador maniobra afuera. Los cuatro ejes se olvidan, no solo el
    /// acelerador: con giro o traslado apretados al salir, la nave quedaba
    /// girando y trasladandose sin nadie a bordo.
    /// </summary>
    private void HandleEvaOutcome(bool exited, string message)
    {
        if (exited)
        {
            ReleaseManualControl(_sim);
            ForgetManualAxes(ref _throttle, ref _turn, ref _drive, ref _translate);
        }

        // Sin aviso no se toca el mensaje del HUD: la tabla devuelve texto vacio
        // cuando la salida no ocurre y no hay motivo nuevo, y limpiar el aviso
        // anterior escondaria el rechazo que el jugador esta leyendo.
        if (message.Length > 0)
        {
            _hud.ShowMessage(message);
        }
    }

    /// <summary>
    /// Mantiene la tripulacion: la crea cuando hay cabina vacia y avanza al que
    /// esta afuera. Sin esto el tripulante quedaria congelado en el espacio.
    /// </summary>
    /// <summary>
    /// Mueve al tripulante que esta afuera. W y S empujan en el eje en que mira
    /// y A y D lo giran; el empuje y el giro gastan la misma mochila, asi que
    /// quedarse sin propelente lo deja a la deriva y sin poder orientarse. Las
    /// dos acciones avisan el motivo del rechazo en lugar de no hacer nada en
    /// silencio.
    /// </summary>
    private void DriveEva(double delta)
    {
        if (_outside is null)
        {
            return;
        }

        double thrust = 0.0;
        if (Input.IsKeyPressed(Key.W))
        {
            thrust += 1.0;
        }

        if (Input.IsKeyPressed(Key.S))
        {
            thrust -= 1.0;
        }

        if (thrust != 0.0)
        {
            Vec2d direction = Vec2d.FromAngle(_outside.Angle) * thrust;
            EvaRules.Thrust(_outside, direction, delta, out string reason);
            AnnounceRejection(ref _evaThrustRejection, reason);
        }
        else
        {
            // Soltar la tecla cierra el rechazo: la proxima pulsacion vuelve a
            // avisar aunque el motivo sea el mismo.
            AnnounceRejection(ref _evaThrustRejection, null);
        }

        double torque = 0.0;
        if (Input.IsKeyPressed(Key.A))
        {
            torque += 1.0;
        }

        if (Input.IsKeyPressed(Key.D))
        {
            torque -= 1.0;
        }

        if (torque != 0.0)
        {
            EvaRules.Torque(_outside, torque, delta, out string reason);
            AnnounceRejection(ref _evaTorqueRejection, reason);
        }
        else
        {
            AnnounceRejection(ref _evaTorqueRejection, null);
        }
    }

    /// <summary>
    /// Avisa el motivo de un rechazo una sola vez por transicion: guarda en
    /// <paramref name="last"/> el ultimo motivo mostrado y llama al HUD solo
    /// cuando cambia. Un motivo vacio o nulo (la orden salio bien) limpia el
    /// estado, de modo que el mismo rechazo vuelve a avisarse si reaparece.
    /// </summary>
    private void AnnounceRejection(ref string? last, string? reason)
    {
        if (reason == last)
        {
            return;
        }

        last = reason;

        if (!string.IsNullOrEmpty(reason))
        {
            _hud.ShowMessage(reason);
        }
    }

    private void AdvanceCrew()
    {
        CrewRoster roster = CrewRoster.Of(_vessel);

        // Sin tripulo a bordo una capsula no responde: la sonda si, porque su
        // mando no lleva gente.
        bool hadControl = _vessel.HasControl;
        _vessel.HasControl = CrewControl.HasControl(_vessel, roster);

        // Se avisa solo en la transicion: repetir el aviso cada fotograma lo
        // convertiria en ruido y taparia los mensajes que importan.
        if (hadControl && !_vessel.HasControl)
        {
            _hud.ShowMessage(CrewControl.WhyNoControl(_vessel, roster) ?? "La nave no responde.");
        }

        if (roster.Count == 0)
        {
            int capacity = _vessel.Parts
                .Where(part => part.Attached)
                .Sum(part => part.Definition.CrewCapacity);

            for (int i = 0; i < capacity; i++)
            {
                roster.Add(new CrewMember(Hud.CrewName(i + 1)));
            }
        }

        // El núcleo ya ha integrado la EVA en todos los subpasos.
        if (_outside is { State: CrewState.Lost } lost)
            _hud.ShowMessage($"{lost.Name} se quedo sin oxigeno.");
        CrewMember? outside = roster.Outside;
        _outside = outside;

        _hud.CrewText = roster.Count == 0
            ? string.Empty
            : Hud.CrewLine(
                roster.CountInside,
                roster.Count,
                outside?.Name,
                outside?.OxygenSeconds ?? 0.0);
    }

    /// <summary>
    /// Avanza el desafio de este fotograma y pasa al HUD el paso pendiente.
    ///
    /// Un desafio que se cumple aca mismo pasa la posta en este vuelo
    /// (<see cref="AdvanceChallengeState"/>): sin eso, quien llegaba a los 10 km
    /// seguia leyendo "completado" hasta cargar la escena de nuevo. El aviso
    /// dice el logro y el desafio nuevo en una sola linea, para que el cambio de
    /// linea del HUD no lo borre.
    /// </summary>
    private void AdvanceChallenge()
    {
        Challenge previous = _challenge;
        (Challenge challenge, string? notice) =
            AdvanceChallengeState(previous, _challengeProgress, _sim);

        _challenge = challenge;

        if (notice is not null)
        {
            _hud.ShowChallengeProgress(ChallengeLine(previous), ChallengeLine(challenge), notice,
                _renderer.MapMode && !_renderer.SystemView);
        }

        _hud.ChallengeText = ChallengeLine(_challenge);
    }

    /// <summary>
    /// Avanza el desafio contra el vuelo, lo anota en el progreso y devuelve el
    /// desafio que sigue junto con el aviso del cambio, o el mismo desafio y
    /// ningun aviso cuando no hay rotacion.
    ///
    /// El desafio en memoria arranca sembrado con los pasos del archivo, asi
    /// que el HUD continua donde quedo la partida anterior. El resguardo de
    /// comparar contra lo guardado sigue de pie por si el archivo viniera mas
    /// adelante que la memoria: guardar desde un desafio mas atrasado pisaria lo
    /// conseguido, y el progreso solo avanza.
    ///
    /// La rotacion no agrega regla: el proximo lo elige <see cref="ActiveChallenge"/>,
    /// la misma eleccion que hace la escena al arrancar. Lo unico que cambia es
    /// cuando se vuelve a preguntar, que antes era solo al cargar la escena. Con
    /// los tres cumplidos el activo sigue siendo el ultimo, ya cerrado, y el HUD
    /// lo dice en vez de inventar un cuarto desafio, volver al primero o repetir
    /// el aviso en cada fotograma.
    ///
    /// El progreso se anota antes de elegir el siguiente: si se eligiera primero,
    /// el desafio recien cumplido seguiria siendo el activo. Lo llama la escena
    /// cada fotograma y lo llama la prueba de carrera, para que la rotacion se
    /// mida por el mismo camino que la juega el jugador.
    /// </summary>
    /// <exception cref="ArgumentNullException">Alguno de los tres argumentos es nulo.</exception>
    internal static (Challenge Challenge, string? Notice) AdvanceChallengeState(
        Challenge challenge,
        ChallengeProgress progress,
        FlightSimulator flight)
    {
        System.ArgumentNullException.ThrowIfNull(challenge);
        System.ArgumentNullException.ThrowIfNull(progress);
        System.ArgumentNullException.ThrowIfNull(flight);

        challenge.Update(flight);

        if (progress.CompletedSteps(challenge.Id) <= challenge.CompletedStepCount)
        {
            progress.Track(challenge, flight);
        }

        if (!challenge.Completed)
        {
            return (challenge, null);
        }

        Challenge next = ActiveChallenge(progress);

        if (string.Equals(next.Id, challenge.Id, System.StringComparison.OrdinalIgnoreCase))
        {
            return (challenge, null);
        }

        return (next, Hud.ChallengeNotice(ChallengeLine(challenge), ChallengeLine(next)));
    }

    /// <summary>
    /// Desafio que se juega segun el progreso guardado, ya sembrado con los
    /// pasos que el archivo tenia cumplidos. Es el unico lugar que elige, y la
    /// prueba de carrera llama a esto mismo en vez de repetir la regla: el
    /// camino de los tres desafios se mide, no se supone.
    ///
    /// El progreso validado siempre trae un prefijo valido del desafio activo,
    /// asi que la siembra no puede fallar con un archivo leido por esta via. Si
    /// fallara, el desafio se queda sin avance en lugar de mostrar uno a medias.
    /// </summary>
    internal static Challenge ActiveChallenge(ChallengeProgress progress)
    {
        System.ArgumentNullException.ThrowIfNull(progress);

        Challenge challenge = ChallengeCatalog.Active(progress);

        if (progress.Find(challenge.Id)?.CompletedSteps is { } steps)
        {
            challenge.TryRestore(steps);
        }

        return challenge;
    }

    /// <summary>
    /// Linea del HUD del desafio: lo nombra y dice el paso pendiente, o si ya se
    /// cumplio o fallo. El paso se pide despues de avanzar para mostrar el de
    /// este fotograma, y cuando el desafio termina el HUD lo dice en vez de
    /// dejar la ultima instruccion como si siguiera pendiente.
    ///
    /// La frase la arma <see cref="Hud.ChallengeLine"/>: la escena solo elige el
    /// desafio. El nombre y el paso los entrega el catalogo en el idioma activo y
    /// la palabra que los rodea vive en la tabla: con la interfaz en ingles la
    /// linea entera esta en ingles (items 543 y 555).
    ///
    /// El HUD le quita los acentos al recibirla: el catalogo nombra la orbita
    /// con tilde y el resto del HUD se escribe sin ellas.
    /// </summary>
    internal static string ChallengeLine(Challenge challenge) => Hud.ChallengeLine(challenge);

    /// <summary>
    /// Avanza el tutorial de vuelo y lo muestra en el HUD. Se avisa cada paso
    /// cumplido: el tutorial no es un examen, es una guía, y el jugador tiene que
    /// enterarse de que lo logró sin ir a leer nada.
    /// </summary>
    private void ResetFlightTutorialAfterLoad()
    {
        _flightTutorial = FlightTutorial.Create();
        _flightTutorialRecorded = GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId);
        _hud.TutorialText = string.Empty;
    }

    private void AdvanceFlightTutorial()
    {
        // Una partida que ya trae el tutorial de vuelo completado no lo vuelve a
        // mostrar: el progreso viaja en el archivo y se releyó al arrancar.
        if (_flightTutorialRecorded || GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId))
        {
            _flightTutorialRecorded = true;
            _hud.TutorialText = string.Empty;
            return;
        }

        TutorialStep? before = _flightTutorial.Current;
        _flightTutorial = FlightTutorial.Evaluate(_flightTutorial, _sim);

        if (!ReferenceEquals(before, _flightTutorial.Current) && before is not null)
        {
            _hud.ShowMessage(Hud.StepDoneNotice(before.Title));
        }

        TutorialStep? current = _flightTutorial.Current;
        _hud.TutorialText = current is null
            ? string.Empty
            : Hud.TutorialLine(
                _flightTutorial.CompletedStepIds.Count + 1,
                _flightTutorial.Steps.Count,
                current.Title,
                current.Hint);

        // El progreso se marca una sola vez, al cerrar el último paso: repetirlo
        // en cada cuadro no cambiaría nada.
        if (_flightTutorial.IsComplete)
        {
            _flightTutorialRecorded = true;
            GameFlow.CompleteTutorial(FlightTutorial.TutorialId);
        }
    }

    private void AnnounceFlightEvents()
    {
        bool destroyed = _sim.Mode == FlightMode.Destroyed;
        bool landed = _sim.Mode == FlightMode.Landed || _sim.Mode == FlightMode.Splashed;

        if (destroyed && !_wasDestroyed)
        {
            _audio.PlayCrash();
        }
        else if (landed && !_wasLanded)
        {
            _audio.PlayLanding();
        }

        _wasDestroyed = destroyed;
        _wasLanded = landed;

        // El aterrizaje tambien paga: es la unica via de ingreso de la carrera.
        // El observador devuelve cero cuando no hubo premio, asi que el aviso y
        // el guardado solo corren en el aterrizaje que cobra.
        double reward = _income?.Observe(_sim) ?? 0.0;

        if (reward > 0.0 && _income is not null)
        {
            SaveCareer();
            _hud.ShowMessage(Hud.LandedPaidNotice(reward, _income.Career.Funds));
        }
    }

    /// <summary>
    /// Apaga todos los ejes que el jugador escribe sobre una nave: acelerador,
    /// giro, traccion de ruedas y traslado del RCS. Son los cuatro que la escena
    /// copia en <see cref="FlightSimulator"/> cada fotograma, y ninguno tiene
    /// otro escritor manual.
    ///
    /// Se usa siempre que una nave deja de estar al mando. Una nave abandonada
    /// con el mando a fondo sigue acelerando, girando, rodando o empujando con
    /// el RCS mientras el jugador pilota la otra: gasta propelente y se va sola,
    /// y en partida se ve, no en las pruebas, porque el nucleo no sabe quien
    /// tiene el mando.
    /// </summary>
    internal static void ReleaseManualControl(FlightSimulator sim)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        sim.Throttle = 0.0;
        sim.TurnAxis = 0.0;
        sim.Drive = 0.0;
        sim.TranslationAxis = Vec2d.Zero;
    }

    /// <summary>
    /// Copia al simulador los cuatro ejes que maneja el jugador. Con un
    /// tripulante afuera (<paramref name="handsAway"/>) el mando esta en la
    /// mochila: los ejes se apagan antes de la copia.
    ///
    /// Es el unico punto donde la escena escribe esos cuatro ejes, y por eso la
    /// limpieza va aca y no en la rama que lee las teclas sin EVA: ahi el giro y
    /// el traslado conservaban el ultimo valor de a bordo y esta copia los
    /// reaplicaba sobre la nave abandonada, que seguia girando y trasladandose
    /// mientras el jugador maniobraba a pie.
    /// </summary>
    internal static void ApplyManualAxes(
        FlightSimulator sim,
        bool handsAway,
        ref double throttle,
        ref double turn,
        ref double drive,
        ref Vec2d translate)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        if (handsAway)
        {
            ForgetManualAxes(ref throttle, ref turn, ref drive, ref translate);
        }

        sim.Throttle = throttle;
        sim.TurnAxis = turn;
        sim.Drive = drive;
        sim.TranslationAxis = translate;
    }

    /// <summary>
    /// Traduce las teclas de traslado al eje del RCS, en el marco local de la
    /// nave: +Y es el morro y +X el costado derecho. La flecha vertical pide el
    /// eje del morro y, con Shift, la horizontal pide el lateral. Las opuestas
    /// se anulan, igual que en el resto de los ejes del jugador.
    ///
    /// Es una funcion y no dos sumas en <c>_Process</c> porque la prueba de
    /// escena tiene que armar el eje por la misma via que el jugador: comprobar
    /// el signo y el marco aca y no en el simulador es lo que deja al traslado
    /// lateral cubierto sin abrir una ventana.
    /// </summary>
    internal static Vec2d ManualTranslation(bool forward, bool backward, bool left, bool right)
    {
        Vec2d axis = Vec2d.Zero;

        if (forward)
        {
            axis += Vec2d.Up;
        }

        if (backward)
        {
            axis -= Vec2d.Up;
        }

        if (right)
        {
            axis += Vec2d.Right;
        }

        if (left)
        {
            axis -= Vec2d.Right;
        }

        return axis;
    }

    /// <summary>
    /// Traduce las flechas horizontales a la traccion de ruedas. Con Shift
    /// apretado ese par le pertenece al RCS lateral y la rueda no recibe
    /// pedido: sin la guarda, una misma pulsacion empujaria de costado y haria
    /// rodar la nave sobre el suelo a la vez.
    ///
    /// Sin Shift la rueda se comporta como siempre: la guarda solo existe para
    /// el modificador que la comparte con el RCS.
    /// </summary>
    internal static double ManualDrive(bool shiftHeld, bool left, bool right)
    {
        if (shiftHeld)
        {
            return 0.0;
        }

        double drive = 0.0;

        if (right)
        {
            drive += 1.0;
        }

        if (left)
        {
            drive -= 1.0;
        }

        return drive;
    }

    /// <summary>
    /// Teclas de la escala de tiempo: <c>T</c> sube un escalon, <c>Coma</c> baja
    /// un escalon y <c>R</c> vuelve a tiempo real. Devuelve si la tecla era de
    /// esta tabla.
    ///
    /// Es una funcion y no tres casos del <c>switch</c> de <c>_UnhandledInput</c>
    /// porque la prueba de escena tiene que apretar las mismas teclas que el
    /// jugador: comprobando la tabla y no el controlador, bajar un escalon no
    /// puede volver a quedar sin llamador, que es como estaba
    /// <see cref="TimeWarpController.Decrease"/>.
    /// </summary>
    internal static bool ApplyTimeWarpKey(TimeWarpController warp, Key keycode)
    {
        System.ArgumentNullException.ThrowIfNull(warp);

        switch (KeyMap.ActionFor(keycode))
        {
            case KeyAction.TimeWarpUp:
                warp.Increase();
                return true;

            case KeyAction.TimeWarpDown:
                warp.Decrease();
                return true;

            case KeyAction.TimeWarpReset:
                warp.Reset();
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Teclas de reversion: <c>F4</c> devuelve el vuelo a la foto del
    /// lanzamiento. Devuelve si la tecla era de esta tabla y deja el vuelo
    /// restaurado en <paramref name="restored"/>; ahi adentro viene <c>null</c>
    /// cuando no hay foto, que es el caso en que la escena avisa que no hay un
    /// lanzamiento guardado.
    ///
    /// No hay una segunda tecla para los dos cortes del nucleo (30 s y 3 min) y
    /// es a proposito. La pila guarda una sola foto, la del lanzamiento, y
    /// <see cref="RevertStack.RevertTo"/> devuelve esa misma foto: una tecla
    /// atada al corte corto haria lo mismo que <c>F4</c> despues de 30 s y lo
    /// prohibiria antes, o sea que solo agregaria una negativa al jugador. Para
    /// que un retroceso de 30 s signifique algo habria que guardar historia, y
    /// esta pila no la guarda: la profundidad detras del instante actual es de
    /// 0 s contra los 30 s del corte corto y los 180 s del largo.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de
    /// escena tiene que apretar la misma tecla que el jugador, y asi la tecla no
    /// puede volver a quedar sin llamador sin que el autotest lo note.
    /// </summary>
    internal static bool ApplyRevertKey(
        RevertStack revert,
        Key keycode,
        SolarSystem system,
        out FlightSimulator? restored)
    {
        System.ArgumentNullException.ThrowIfNull(revert);
        System.ArgumentNullException.ThrowIfNull(system);

        restored = null;

        if (KeyMap.ActionFor(keycode) != KeyAction.Revert)
        {
            return false;
        }

        // La tecla no consulta CanRevertTo: volver al lanzamiento nunca se
        // deshabilita, ni siquiera en los primeros 30 s de vuelo.
        if (revert.CanRevertToLaunch)
        {
            restored = revert.RevertToLaunch(system);
        }

        return true;
    }

    /// <summary>
    /// Partida leida por <c>F9</c>: las naves y el mundo en el que se jugaron.
    ///
    /// Viajan juntos porque no son independientes: cada nave quedo construida
    /// sobre <see cref="SolarSystem"/>, y una escena que reemplazara el vuelo sin
    /// reemplazar el mundo dejaria los planetas de la sesion bajo naves cargadas
    /// en otro sistema (item 490). <see cref="World"/> es el mismo mundo que
    /// <see cref="SolarSystem"/> declara, para que el perfil de vuelo y el
    /// sistema no puedan discrepar.
    ///
    /// El sistema se llama <c>SolarSystem</c> y no <c>System</c> a proposito: un
    /// miembro con ese nombre tapa el namespace y rompe todo <c>System.X</c> del
    /// bloque, que es la trampa que ya costo una tanda de errores.
    /// </summary>
    internal sealed class LoadedSave
    {
        public LoadedSave(
            List<FlightSimulator> vessels,
            SolarSystem solarSystem,
            WorldSettings world,
            int? careerMissions, int activeIndex = 0, double? alarmTime = null)
        {
            System.ArgumentNullException.ThrowIfNull(vessels);
            System.ArgumentNullException.ThrowIfNull(solarSystem);
            System.ArgumentNullException.ThrowIfNull(world);

            Vessels = vessels;
            SolarSystem = solarSystem;
            World = world;
            CareerMissions = careerMissions;
            if (activeIndex < 0 || activeIndex >= vessels.Count) throw new System.ArgumentOutOfRangeException(nameof(activeIndex));
            ActiveIndex = activeIndex;
            AlarmTime = alarmTime;
        }

        /// <summary>Naves del archivo, ya construidas en <see cref="SolarSystem"/>.</summary>
        public List<FlightSimulator> Vessels { get; }

        /// <summary>Sistema solar del mundo del archivo.</summary>
        public SolarSystem SolarSystem { get; }

        /// <summary>Mundo de la partida: el que dicta el archivo.</summary>
        public WorldSettings World { get; }

        /// <summary>
        /// Misiones completadas que la carrera tenía al guardar la partida, o
        /// nulo si el archivo es anterior al campo. La escena la compara con la
        /// carrera viva para no cobrar dos veces el aterrizaje que ya se pagó
        /// después de ese archivo (item 712).
        /// </summary>
        public int? CareerMissions { get; }
        public int ActiveIndex { get; }
        public double? AlarmTime { get; }
    }

    /// <summary>
    /// Teclas de la partida en vuelo: <c>F5</c> guarda el vuelo y <c>F9</c> lo
    /// devuelve desde el archivo. Devuelve si la tecla era de esta tabla; deja
    /// en <paramref name="loaded"/> la partida cargada (null cuando la tecla
    /// guardo), en <paramref name="ok"/> si la operacion salio bien y en
    /// <paramref name="message"/> el aviso ya redactado para el HUD.
    ///
    /// La carga respeta el mundo del archivo (item 490). <paramref name="system"/>
    /// es el sistema de la sesion y <paramref name="systemPath"/> el archivo del
    /// sistema propio del jugador: el mundo se lee con el mismo lector que el
    /// arranque (<see cref="WorldForStart"/>) y, cuando difiere del de la sesion,
    /// las naves se construyen en el sistema de la partida. Cargarlas en el
    /// sistema de la sesion dejaba los planetas de otra dificultad y el
    /// siguiente <c>F5</c> reescribia la dificultad del archivo con la de la
    /// sesion.
    ///
    /// El mundo viaja con las naves (<see cref="LoadedSave"/>) porque las naves
    /// ya estan construidas sobre el: devolver solo la lista dejaba a la escena
    /// sin el sistema que las sostiene, que es el defecto que este tramo cierra.
    ///
    /// Es una funcion y no dos casos del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/> y
    /// <see cref="ApplyRevertKey"/>: la prueba de escena aprieta las teclas del
    /// jugador contra esta tabla, asi que <c>F5</c> y <c>F9</c> no pueden
    /// quedar sin llamador sin que el autotest lo note. El archivo llega por
    /// parametro para que la prueba escriba en una carpeta temporal y no pise la
    /// partida del jugador (<see cref="GameFlow.SavePath"/>).
    ///
    /// La tabla no lanza: los errores de disco y de formato salen como aviso,
    /// que es el mismo texto que la escena mostraba cuando cada tecla tenia su
    /// propio metodo.
    ///
    /// La lista de la carga incluye <see cref="FleetSaveException"/> porque el
    /// archivo de una flota danada no lanza <see cref="SaveGameException"/>:
    /// <see cref="FleetSaveService.LoadFile"/> rechaza el sobre roto con su
    /// propia excepcion. Sin ese caso la excepcion salia de
    /// <c>_UnhandledInput</c> y la partida quedaba a medias, y como la tabla no
    /// entrega naves cuando falla, la escena tampoco reemplaza el vuelo.
    /// </summary>
    /// <param name="tutorials">
    /// Progreso de tutoriales que viaja con el guardado. Es opcional: sin él la
    /// partida se guarda como antes, sin el bloque, y el tutorial abre de
    /// fábrica al cargarla.
    /// </param>
    /// <param name="careerMissions">
    /// Misiones completadas de la carrera al guardar. Viajan en la partida para
    /// que la carga sepa si la economía pagó un aterrizaje después del archivo
    /// (item 712). Es opcional: sin ella la partida no escribe el campo.
    /// </param>
    internal static bool ApplySaveKey(
        Key keycode,
        FlightSimulator sim,
        VesselFleet? fleet,
        SolarSystem system,
        string systemPath,
        string path,
        out LoadedSave? loaded,
        out bool ok,
        out string message,
        TutorialProgress? tutorials = null,
        int? careerMissions = null,
        ChallengeProgress? challenges = null)
    {
        System.ArgumentNullException.ThrowIfNull(sim);
        System.ArgumentNullException.ThrowIfNull(system);
        System.ArgumentNullException.ThrowIfNull(systemPath);
        System.ArgumentNullException.ThrowIfNull(path);

        loaded = null;
        ok = false;
        message = string.Empty;

        switch (KeyMap.ActionFor(keycode))
        {
            case KeyAction.Save:
                try
                {
                    // Se guarda la flota completa: si el jugador dejo dos naves
                    // en vuelo, perder una al cargar seria perder progreso sin
                    // avisar.
                    SaveSlotService.Save(sim, fleet, path, tutorials, careerMissions, challenges);

                    ok = true;
                    message = $"Partida guardada en {path}";
                }
                catch (System.Exception error)
                {
                    message = $"No se pudo guardar: {error.Message}";
                }

                return true;

            case KeyAction.Load:
                try
                {
                    if (!PlayerFile.Exists(path))
                    {
                        message = "Todavia no hay ninguna partida guardada (F5 para guardar).";
                        return true;
                    }
                    // El mundo del archivo manda tambien por esta puerta: es el
                    // mismo lector que usa el arranque al continuar, asi que las
                    // dos formas del archivo (partida individual y sobre de
                    // flota) se aceptan igual y un archivo ilegible cae en el
                    // mundo de la sesion, que es lo que hacia antes.
                    WorldSettings fileWorld = WorldForStart(path, wantsSave: true, system.Settings);
                    bool worldChanged = fileWorld != system.Settings;

                    SolarSystem loadSystem = system;
                    string? systemNotice = null;

                    if (worldChanged)
                    {
                        loadSystem = LoadSolarSystem(systemPath, fileWorld, out systemNotice);
                    }

                    List<FlightSimulator> vessels = FleetSaveService.LoadFile(
                        path, loadSystem, out _, out int? missionsAtSave, out int activeIndex, out double? alarmTime);

                    if (vessels.Count == 0)
                    {
                        message = "La partida no tiene ninguna nave.";
                        return true;
                    }

                    loaded = new LoadedSave(vessels, loadSystem, loadSystem.Settings, missionsAtSave, activeIndex, alarmTime);
                    ok = true;
                    message = LoadMessage(worldChanged, systemNotice);
                }
                catch (System.Exception error) when (
                    error is SaveGameException or FleetSaveException or System.IO.IOException or System.UnauthorizedAccessException)
                {
                    message = $"No se pudo cargar: {error.Message}";
                }

                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Aviso de una carga que salio bien, con el mundo y el sistema propio que
    /// cambiaron. Se compone aca y no en la escena porque el estado que lo
    /// decide (si el mundo del archivo difiere del de la sesion y si el sistema
    /// propio se pudo leer) vive en la tabla.
    ///
    /// El aviso del sistema propio repite el texto del arranque: un archivo roto
    /// no impide jugar, se sigue con el de fabrica y el jugador sabe por que.
    /// </summary>
    private static string LoadMessage(bool worldChanged, string? systemNotice)
    {
        string message = "Partida cargada.";

        if (worldChanged)
        {
            message += " Se abrio el mundo de la partida.";
        }

        if (systemNotice is not null)
        {
            message += $" Sistema propio invalido, se usa el de fabrica: {systemNotice}";
        }

        return message;
    }

    /// <summary>
    /// Tecla de pausa: <c>Esc</c> abre el menu de pausa y lo vuelve a cerrar.
    /// Devuelve si la tecla era de esta tabla y deja en
    /// <paramref name="pausedAfter"/> el estado que la escena tiene que aplicar.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de escena
    /// aprieta la misma tecla que el jugador, asi que <c>Esc</c> no puede quedar
    /// sin llamador ni dejar de alternar sin que el autotest lo note. El panel lo
    /// abre la escena; la tabla solo decide el estado.
    /// </summary>
    internal static bool ApplyPauseKey(Key keycode, bool paused, out bool pausedAfter)
    {
        pausedAfter = paused;

        if (KeyMap.ActionFor(keycode) != KeyAction.Pause)
        {
            return false;
        }

        pausedAfter = !paused;
        return true;
    }

    /// <summary>
    /// Tecla de la bitacora: <c>F1</c> abre el panel del historial y lo vuelve
    /// a cerrar. Devuelve si la tecla era de esta tabla y deja en
    /// <paramref name="openAfter"/> el estado que la escena tiene que aplicar.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyPauseKey"/>: la prueba de escena
    /// aprieta la misma tecla que el jugador, asi que <c>F1</c> no puede quedar
    /// sin llamador ni dejar de alternar el panel sin que el autotest lo note.
    /// El panel lo abre el HUD; la tabla solo decide el estado.
    /// </summary>
    internal static bool ApplyLogKey(Key keycode, bool open, out bool openAfter)
    {
        openAfter = open;

        if (KeyMap.ActionFor(keycode) != KeyAction.Log)
        {
            return false;
        }

        openAfter = !open;
        return true;
    }

    /// <summary>
    /// Tecla de destino: <c>Tab</c> recorre los cuerpos que orbitan el cuerpo
    /// actual y vuelve a "sin destino" despues del ultimo. Devuelve si la tecla
    /// era de esta tabla, deja en <paramref name="selected"/> el destino que
    /// queda elegido y en <paramref name="message"/> el aviso cuando no hay
    /// ninguno.
    ///
    /// Los candidatos son los hijos directos del cuerpo actual, en el orden en
    /// que el sistema solar los declara: es el orden que ya usaba la escena, y
    /// cambiarlo cambiaria cual destino aparece primero. El plan de
    /// transferencia no se calcula aca porque depende de la orbita del destino y
    /// del vuelo; la tabla solo elige.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: sin destino no hay
    /// transferencia, asi que <c>Tab</c> es la puerta de todo el flujo de viaje
    /// y no puede quedar sin llamador sin que el autotest lo note.
    /// </summary>
    internal static bool ApplyTargetKey(
        Key keycode,
        FlightSimulator sim,
        CelestialBody? current,
        out CelestialBody? selected,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        selected = current;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Target)
        {
            return false;
        }

        return NextMapTarget(sim, current, out selected, out message);
    }

    private static bool NextMapTarget(FlightSimulator sim, CelestialBody? current,
        out CelestialBody? selected, out string message)
    {
        message = string.Empty;
        var candidates = sim.World.Bodies
            .Where(body => body.Parent == sim.CurrentBody)
            .ToList();

        if (candidates.Count == 0)
        {
            selected = null;
            message = $"{sim.CurrentBody.DisplayName} no tiene destinos en orbita.";
            return true;
        }

        int index = current is null ? 0 : candidates.IndexOf(current) + 1;

        if (index >= candidates.Count)
        {
            selected = null;
            message = "Sin destino seleccionado.";
            return true;
        }

        selected = candidates[index];
        return true;
    }

    /// <summary>
    /// Tecla de ejecucion del nodo: <c>X</c> pone al piloto a quemar el nodo
    /// planificado. Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="pilot"/> el piloto nuevo (null cuando no hay nodo o no
    /// hay motor) y en <paramref name="message"/> el aviso ya redactado.
    ///
    /// El encendido del motor va aca y no en la escena porque
    /// <see cref="Vessel.MassFlow"/> suma solo motores encendidos: sin encender
    /// primero, la duracion de la quema sale infinita y la tecla se rechazaria a
    /// si misma. Es el mismo orden que tenia el caso del <c>switch</c>.
    /// </summary>
    internal static bool ApplyManoeuvreKey(
        Key keycode,
        FlightSimulator sim,
        Vessel vessel,
        ManoeuvreNode? node,
        out BurnAutopilot? pilot,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);
        System.ArgumentNullException.ThrowIfNull(vessel);

        pilot = null;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Manoeuvre)
        {
            return false;
        }

        if (node is null)
        {
            message = "No hay ningun nodo planificado (N para crear uno).";
            return true;
        }

        vessel.SetEngines(true);

        double burn = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);

        if (double.IsInfinity(burn))
        {
            message = "Sin motor en la etapa activa no hay quema posible.";
            return true;
        }

        pilot = new BurnAutopilot(node, burn);
        message = $"Ejecutando {node.TotalDeltaV:0} m/s: quema de {burn:0.0} s en {node.TimeUntil(sim.Time):0} s";
        return true;
    }

    /// <summary>
    /// Tecla de transferencia: <c>G</c> arranca el viaje al destino elegido con
    /// <c>Tab</c>. Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="pilot"/> el piloto nuevo (null cuando falta el destino, el
    /// plan o la orbita) y en <paramref name="message"/> el aviso ya redactado.
    ///
    /// La tabla no calcula el plan: lo recibe de la escena, que lo refresca como
    /// mucho cada dos segundos porque la busqueda de ventana recorre miles de
    /// posiciones.
    /// </summary>
    internal static bool ApplyTransferKey(
        Key keycode,
        FlightSimulator sim,
        Vessel vessel,
        CelestialBody? target,
        TransferPlan? plan,
        out TransferAutopilot? pilot,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);
        System.ArgumentNullException.ThrowIfNull(vessel);

        pilot = null;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Transfer)
        {
            return false;
        }

        if (target is null || plan is null)
        {
            message = "Elegi un destino con Tab y estate en orbita para transferir.";
            return true;
        }

        ConicOrbit? orbit = sim.CurrentOrbit;

        if (orbit is null)
        {
            message = "Hace falta estar en orbita para transferir.";
            return true;
        }

        vessel.SetEngines(true);

        pilot = new TransferAutopilot(plan, orbit, vessel, target);
        message = $"Transferencia a {target.DisplayName} iniciada.";
        return true;
    }

    /// <summary>
    /// Tecla del salto a la ventana: <c>Shift + G</c> mueve el vuelo al instante
    /// de salida del plan activo, el mismo que el HUD ya anuncia como "ventana
    /// en N h". Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="jumpedSeconds"/> el tiempo que se adelanto de verdad y en
    /// <paramref name="message"/> el aviso ya redactado para el HUD.
    ///
    /// El planificador ya calculaba <see cref="TransferPlan.NextWindowTime"/> y
    /// nadie llevaba al jugador hasta ahi: el piloto manual subia y bajaba
    /// escalones a ojo hasta pasar la hora anunciada. La regla la decide el
    /// nucleo (<see cref="WindowJump.TryPlan"/>); aca solo se ejecuta el salto
    /// y se redacta el aviso.
    ///
    /// Comparte la tecla con <see cref="ApplyTransferKey"/>: <c>G</c> sola
    /// sigue arrancando la transferencia automatica, y esta tabla solo toma la
    /// pulsacion con Shift. Por eso recibe <paramref name="shiftHeld"/> aparte
    /// del codigo de tecla.
    ///
    /// El salto es una propagacion por rieles, no un cambio del reloj: se sube
    /// la escalera al tope solo mientras dura el salto y se la devuelve a como
    /// estaba, asi la tecla no deja el vuelo acelerado. Si la trayectoria cruza
    /// la atmosfera o el terreno, el nucleo corta la propagacion antes de la
    /// ventana: el aviso publica el tiempo que si se adelanto y no llama
    /// llegada a lo que no llego.
    /// </summary>
    internal static bool ApplyWindowKey(
        Key keycode,
        bool shiftHeld,
        FlightSimulator sim,
        TransferPlan? plan,
        out double jumpedSeconds,
        out string message,
        VesselFleet? fleet = null)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        jumpedSeconds = 0.0;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Transfer || !shiftHeld)
        {
            return false;
        }

        WindowJumpResult jump = WindowJump.TryPlan(plan, sim.Time, WindowJump.MaxJumpSeconds);

        if (!jump.CanJump)
        {
            message = jump.Rejection!;
            return true;
        }

        var warp = fleet?.Warp ?? sim.Warp;
        var candidate = new TimeWarpController(warp.MaxPhysicsIndex);
        candidate.SetIndex(candidate.MaxIndex);
        var live = fleet is null ? new[] { sim } :
            fleet.Vessels.Where(v => v.Mode != FlightMode.Destroyed).ToArray();
        if (sim.Mode == FlightMode.Destroyed || !live.Contains(sim)
            || live.Any(v => System.Math.Abs(v.Time - sim.Time) >= 1e-6
                || v.Mode is FlightMode.Landed or FlightMode.Splashed
                || BlockRails(v, candidate, true) is not null))
        {
            message = "Salto no disponible: una nave no admite rieles o los relojes no coinciden.";
            return true;
        }

        double before = sim.Time;
        double planned = jump.Time - before;
        int previousIndex = warp.Index;

        warp.SetIndex(warp.MaxIndex);
        if (fleet is null) sim.Advance(planned / warp.Speed);
        else fleet.Advance(planned / warp.Speed);

        jumpedSeconds = sim.Time - before;
        bool arrived = live.All(v => System.Math.Abs(v.Time - jump.Time) < 1e-6);
        bool interrupted = !arrived || warp.IsPhysicsMode || live.Any(v => v.Warp.IsPhysicsMode);
        if (interrupted)
        {
            warp.Reset();
            foreach (var vessel in live) vessel.Warp.Reset();
        }
        else
        {
            warp.SetIndex(previousIndex);
            foreach (var vessel in live) vessel.Warp.SetIndex(previousIndex);
        }

        message = interrupted
            ? $"Salto cortado en {jumpedSeconds:0} s: límite de seguridad orbital."
            : $"Salto a la ventana: {jumpedSeconds:0} s";

        return true;
    }

    /// <summary>
    /// Tecla de EVA: <c>H</c> saca al tripulante o lo hace volver. Devuelve si
    /// la tecla era de esta tabla, deja en <paramref name="exited"/> si hubo
    /// salida (la escena suelta el mando del jugador solo en ese caso) y en
    /// <paramref name="message"/> el aviso ya redactado.
    ///
    /// La regla la decide el nucleo (<see cref="EvaRules"/>); aca se elige cual
    /// de las dos acciones corresponde y se redacta el motivo del rechazo, para
    /// que la tecla no deje de hacer nada en silencio.
    /// </summary>
    internal static bool ApplyEvaKey(
        Key keycode,
        FlightSimulator sim,
        Vessel vessel,
        out bool exited,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);
        System.ArgumentNullException.ThrowIfNull(vessel);

        exited = false;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Eva)
        {
            return false;
        }

        CrewRoster roster = CrewRoster.Of(vessel);

        // Sin tripulo a bordo una capsula no responde: la sonda si, porque su
        // mando no lleva gente.
        bool hadControl = vessel.HasControl;
        vessel.HasControl = CrewControl.HasControl(vessel, roster);

        // Se avisa solo en la transicion: repetir el aviso cada fotograma lo
        // convertiria en ruido y taparia los mensajes que importan.
        if (hadControl && !vessel.HasControl)
        {
            message = CrewControl.WhyNoControl(vessel, roster) ?? "La nave no responde.";
        }

        CrewMember? outside = roster.Outside;

        if (outside is not null)
        {
            if (!EvaRules.CanReturn(sim, outside, out string reason))
            {
                message = $"No puede volver: {reason}";
                return true;
            }

            EvaRules.Return(sim, outside);
            message = $"{outside.Name} volvio a bordo.";
            return true;
        }

        CrewMember? inside = roster.Members.FirstOrDefault(member => member.State == CrewState.Inside);

        if (inside is null)
        {
            message = "No queda tripulacion a bordo.";
            return true;
        }

        if (!EvaRules.CanExit(sim, out string why))
        {
            message = $"No se puede salir: {why}";
            return true;
        }

        if (EvaRules.Exit(sim, inside))
        {
            exited = true;
            message = $"{inside.Name} salio de la nave.";
        }

        return true;
    }

    /// <summary>
    /// Tecla de separacion: <c>Espacio</c> descarta la etapa activa y aplica el
    /// impulso del separador a lo que queda. Devuelve si la tecla era de esta
    /// tabla y deja en <paramref name="separation"/> lo que informo el nucleo,
    /// con <see cref="StageSeparation.Separated"/> en falso cuando ya no habia
    /// etapa que descartar.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de escena
    /// aprieta la misma tecla que el jugador contra esta tabla, asi que Espacio
    /// no puede quedar sin llamador sin que el autotest lo note.
    ///
    /// El sonido de la separacion lo sigue tocando la escena y sin mirar el
    /// resultado: era asi antes de la tabla y cambiar cuando suena cambiaria lo
    /// que el jugador oye.
    /// </summary>
    internal static bool ApplySeparateKey(Key keycode, FlightSimulator sim, out StageSeparation separation)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        separation = StageSeparation.None;

        if (KeyMap.ActionFor(keycode) != KeyAction.Separate)
        {
            return false;
        }

        separation = sim.SeparateStage();
        return true;
    }

    /// <summary>
    /// Tecla de lanzamiento: <c>Enter</c> despega y enciende los motores de la
    /// etapa activa. Devuelve si la tecla era de esta tabla.
    ///
    /// La foto de la reversion se toma aca, antes de despegar y solo si el vuelo
    /// esta apoyado: revertir tiene que dejar la nave en el suelo y lista para
    /// volver a encender motores, y una foto tomada en vuelo pisaria el punto
    /// original con un estado ya avanzado. Es el mismo orden que tenia el caso
    /// del <c>switch</c>.
    /// </summary>
    internal static bool ApplyLaunchKey(Key keycode, FlightSimulator sim, Vessel vessel, RevertStack revert)
    {
        System.ArgumentNullException.ThrowIfNull(sim);
        System.ArgumentNullException.ThrowIfNull(vessel);
        System.ArgumentNullException.ThrowIfNull(revert);

        if (KeyMap.ActionFor(keycode) != KeyAction.Launch)
        {
            return false;
        }

        LaunchConfiguredVessel(sim, vessel, revert);
        return true;
    }

    private static void LaunchConfiguredVessel(FlightSimulator sim, Vessel vessel, RevertStack revert)
    {
        if (sim.Mode == FlightMode.Landed)
            revert.BeginFlight(sim);
        sim.Launch();
        vessel.SetEngines(true);
    }

    /// <summary>
    /// Tecla de aborto: <c>Retroceso</c> desprende la capsula del resto del
    /// cohete y le aplica el impulso de la torre de escape. Devuelve si la tecla
    /// era de esta tabla, deja en <paramref name="abort"/> el resultado del
    /// nucleo y en <paramref name="message"/> el aviso ya redactado para el HUD.
    ///
    /// La regla y el motivo del rechazo los decide
    /// <see cref="AbortRules.CanAbort"/>; aca solo se redacta, para que el
    /// jugador vea por que no abrio en lugar de que la tecla no haga nada. El
    /// rechazo lo arma la tabla (<c>hud.telemetry.tower.rejected</c>) alrededor
    /// del motivo, que ya viene en el idioma activo: el prefijo y el motivo
    /// cambian juntos.
    /// </summary>
    internal static bool ApplyAbortKey(
        Key keycode,
        FlightSimulator sim,
        out AbortResult abort,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        abort = new AbortResult(false, System.Array.Empty<PartInstance>(), null, 0.0);
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Abort)
        {
            return false;
        }

        abort = sim.Abort();
        message = abort.Aborted
            ? $"Aborto: la capsula se separo del cohete ({abort.Detached.Count} pieza(s) sueltas)."
            : string.Format(
                Localization.Get("hud.telemetry.tower.rejected"),
                abort.Rejection);

        return true;
    }

    /// <summary>
    /// Tecla de flota: <c>C</c> rota la nave activa entre las de la flota.
    /// Devuelve si la tecla era de esta tabla, deja en <paramref name="next"/>
    /// la nave que queda activa (null cuando no hay a donde rotar) y en
    /// <paramref name="message"/> el aviso ya redactado.
    ///
    /// El relevo lo hace <see cref="CycleFleetToNext"/>, que respeta el orden de
    /// alta y suelta los ejes del jugador en la nave que deja el mando. La tabla
    /// solo decide si hay flota donde rotar.
    /// </summary>
    internal static bool ApplyFleetKey(
        Key keycode,
        VesselFleet? fleet,
        FlightSimulator current,
        out FlightSimulator? next,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(current);

        next = null;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Fleet)
        {
            return false;
        }

        if (fleet is null || fleet.Vessels.Count < 2)
        {
            message = "No hay otras naves en vuelo (Y suelta un modulo de prueba).";
            return true;
        }

        next = CycleFleetToNext(fleet, current);
        message = $"Nave activa: {next.Vessel.Name}";
        return true;
    }

    /// <summary>
    /// Tecla de trasvase: <c>O</c> pasa a la etapa de arriba el combustible que
    /// quede en la activa, que es la que se descarta con <c>Espacio</c>.
    /// Devuelve si la tecla era de esta tabla, deja en <paramref name="result"/>
    /// lo que movio el nucleo y en <paramref name="message"/> el aviso ya
    /// redactado.
    ///
    /// Elige el par de tanques y rechaza
    /// <see cref="PumpActiveStageUp"/>; aca solo se redacta el resultado, con
    /// las mismas dos frases que mostraba la escena cuando la tecla tenia su
    /// propio metodo.
    /// </summary>
    internal static bool ApplyPumpKey(
        Key keycode,
        Vessel vessel,
        out TransferResult result,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);

        result = default;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Pump)
        {
            return false;
        }

        result = PumpActiveStageUp(vessel);
        message = result.Moved > 0.0
            ? $"Trasvasados {result.Moved:0.00} t a la etapa de arriba."
            : $"No se pudo trasvasar: {result.Rejection}";

        return true;
    }

    /// <summary>
    /// Estado editable del nodo antes de convertirse en
    /// <see cref="ManoeuvreNode"/>: la orbita de referencia congelada, el
    /// instante del encendido y las dos componentes del cambio de velocidad.
    ///
    /// La escena lo guarda en cuatro campos y esta tabla lo devuelve entero, en
    /// vez de que cada tecla toque los campos por su cuenta: asi crear y mover
    /// comparten el mismo camino. Con la orbita en null no hay nodo.
    /// </summary>
    internal readonly record struct NodePlan(
        ConicOrbit? Orbit,
        double Time,
        double Prograde,
        double Radial)
    {
        /// <summary>Nodo inexistente: es el estado de antes de pulsar <c>N</c>.</summary>
        public static NodePlan Empty => default;

        /// <summary>Nodo ya calculado, o null cuando no hay orbita de referencia.</summary>
        public ManoeuvreNode? ToNode()
            => Orbit is null ? null : new ManoeuvreNode(Orbit, Time, Prograde, Radial);
    }

    /// <summary>
    /// Teclas del nodo de maniobra: <c>N</c> lo crea en el proximo apoapsis,
    /// <c>J</c> y <c>L</c> mueven el eje prograde, <c>I</c> y <c>K</c> el radial y
    /// <c>B</c> lo borra. Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="result"/> el estado nuevo del nodo, en
    /// <paramref name="cancelled"/> si hay que abortar la quema en curso (lo pide
    /// <c>B</c>) y en <paramref name="message"/> el aviso ya redactado, vacio
    /// cuando el nodo existe, porque en ese caso la escena publica el resumen del
    /// nodo con sus cifras.
    ///
    /// Es una funcion y no seis casos del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de escena
    /// aprieta las mismas teclas que el jugador contra esta tabla, asi que
    /// ninguna de las seis puede quedar sin llamador ni cambiar de eje sin que el
    /// autotest lo note. <c>--node-test</c> no cubre este frente: prueba la regla
    /// del nodo en el nucleo, no que la tecla llegue hasta ella.
    ///
    /// Mover con el nodo inexistente lo crea, igual que antes de la tabla: el
    /// primer <c>J</c> sobre una orbita deja un nodo de 50 m/s prograde. El unico
    /// rechazo es no estar en orbita, y lo dice el mismo texto de <c>N</c>.
    /// </summary>
    internal static bool ApplyNodeKey(
        Key keycode,
        FlightSimulator sim,
        NodePlan current,
        out NodePlan result,
        out bool cancelled,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        result = current;
        cancelled = false;
        message = string.Empty;

        switch (KeyMap.ActionFor(keycode))
        {
            case KeyAction.NodeCreate:
                TryCreateNodePlan(sim, current, out result, out message);
                return true;

            case KeyAction.NodeProgradeUp:
                TryAdjustNodePlan(sim, current, 50, 0, out result, out message);
                return true;

            case KeyAction.NodeProgradeDown:
                TryAdjustNodePlan(sim, current, -50, 0, out result, out message);
                return true;

            case KeyAction.NodeRadialUp:
                TryAdjustNodePlan(sim, current, 0, 25, out result, out message);
                return true;

            case KeyAction.NodeRadialDown:
                TryAdjustNodePlan(sim, current, 0, -25, out result, out message);
                return true;

            case KeyAction.NodeClear:
                result = NodePlan.Empty;
                cancelled = true;
                message = "Nodo eliminado.";
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Crea el nodo en el proximo apoapsis de la orbita actual. Sin orbita deja
    /// el plan como estaba y redacta el motivo, para que pulsar <c>N</c> en el
    /// suelo no borre un nodo anterior.
    /// </summary>
    private static void TryCreateNodePlan(
        FlightSimulator sim,
        NodePlan current,
        out NodePlan plan,
        out string message)
    {
        plan = current;
        message = string.Empty;

        ConicOrbit? orbit = sim.CurrentOrbit;

        if (orbit is null)
        {
            message = "Para planificar hace falta estar en una orbita.";
            return;
        }

        double now = sim.Time;
        double target = orbit.IsClosed ? orbit.NextTimeAtTrueAnomaly(now, System.Math.PI) : now + 60.0;

        if (double.IsInfinity(target) || target <= now + 1.0)
        {
            target = now + 60.0;
        }

        plan = new NodePlan(orbit, target, 0.0, 0.0);
    }

    /// <summary>
    /// Mueve el nodo los metros por segundo pedidos. Sobre un nodo inexistente
    /// primero lo crea: es el comportamiento que tenia la escena y el que hace
    /// que <c>J</c> sirva sin pulsar <c>N</c>. Si la creacion se rechaza, el
    /// plan queda como estaba y el motivo es el texto de <c>N</c>.
    /// </summary>
    private static void TryAdjustNodePlan(
        FlightSimulator sim,
        NodePlan current,
        double prograde,
        double radial,
        out NodePlan result,
        out string message)
    {
        result = current;
        message = string.Empty;

        if (result.Orbit is null)
        {
            TryCreateNodePlan(sim, result, out result, out message);

            if (result.Orbit is null)
            {
                return;
            }
        }

        result = result with
        {
            Prograde = result.Prograde + prograde,
            Radial = result.Radial + radial,
        };
    }

    /// <summary>
    /// Tecla de sonda: <c>Y</c> suelta un modulo de prueba a
    /// <see cref="DockingRules.ProbeSpawnDistance"/> metros de la nave
    /// activa, que es el unico camino del jugador para tener una nave con puerto
    /// de atraque al lado. Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="dropped"/> la nave soltada (null cuando no hay flota) y en
    /// <paramref name="message"/> el aviso ya redactado.
    ///
    /// Es una funcion y no un caso del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de escena
    /// aprieta la misma tecla del jugador contra esta tabla, asi que <c>Y</c> no
    /// puede quedar sin llamador sin que el autotest lo note. El modulo, su
    /// posicion y su actitud salen de aca; la escena solo rearma la vista de
    /// vuelo y muestra el aviso.
    /// </summary>
    internal static bool ApplyProbeKey(
        Key keycode,
        VesselFleet? fleet,
        FlightSimulator sim,
        out FlightSimulator? dropped,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        dropped = null;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Probe)
        {
            return false;
        }

        // Sin flota no hay donde soltar el modulo: la tecla se sigue despachando
        // y no deja aviso, que es lo que hacia antes de la tabla.
        if (fleet is null)
        {
            return true;
        }

        var module = new Vessel("Modulo");
        module.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        module.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);
        module.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);

        Vec2d offset = Vec2d.FromAngle(
            sim.RigidBody.Angle + System.Math.PI / 2.0, DockingRules.ProbeSpawnDistance);
        var state = new OrbitalState(sim.Time, sim.RigidBody.Position + offset, sim.RigidBody.Velocity);

        FlightSimulator spawned = fleet.Add(module, sim.CurrentBody, state);
        spawned.RigidBody.Angle = sim.RigidBody.Angle + System.Math.PI;

        dropped = spawned;
        message = $"Modulo soltado a {DockingRules.ProbeSpawnDistance:0} m. Acercate despacio y atraca.";
        return true;
    }

    /// <summary>
    /// Tecla de paracaidas: <c>F</c> despliega los paracaidas unidos que
    /// siguen cerrados. Devuelve si la tecla era de esta tabla y deja en
    /// <paramref name="message"/> el aviso ya redactado para el HUD.
    ///
    /// La regla la decide el nucleo
    /// (<see cref="ParachuteRules.CanDeploy"/>, aplicada por
    /// <see cref="Vessel.TryDeployParachutes(FlightSimulator, out string)"/>);
    /// aca solo se redacta, con las mismas dos frases que mostraba la escena
    /// cuando la tecla tenia su propio caso en el <c>switch</c>. Es la tecla que
    /// salva la nave en el descenso final y era la unica de vuelo que ninguna
    /// escena apretaba.
    /// </summary>
    internal static bool ApplyParachuteKey(Key keycode, Vessel vessel, FlightSimulator sim, out string message)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);
        System.ArgumentNullException.ThrowIfNull(sim);

        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Parachute)
        {
            return false;
        }

        message = vessel.TryDeployParachutes(sim, out string reason)
            ? "Paracaidas desplegados."
            : $"No se puede desplegar: {reason}";

        return true;
    }

    /// <summary>
    /// Tecla de trasvase acoplado: <c>U</c> pasa combustible de otra nave
    /// atracada a la activa. Devuelve si la tecla era de esta tabla, deja en
    /// <paramref name="result"/> lo que movio el nucleo y en
    /// <paramref name="message"/> el aviso ya redactado.
    ///
    /// El trasvase lo decide <see cref="DockedTransfer.TryTransfer"/>, que exige
    /// atraque: aca solo se elige la nave de origen y se redacta el resultado.
    /// Sin una segunda nave en la flota el aviso es el de la tabla, y es el mismo
    /// texto que mostraba la escena cuando la tecla tenia su propio metodo.
    /// </summary>
    internal static bool ApplyDockedTransferKey(
        Key keycode,
        VesselFleet? fleet,
        FlightSimulator sim,
        out TransferResult result,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(sim);

        result = default;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.DockedTransfer)
        {
            return false;
        }

        if (fleet is null || fleet.Vessels.Count < 2)
        {
            message = "No hay otra nave cerca para trasvasar.";
            return true;
        }

        foreach (FlightSimulator other in fleet.Vessels.ToList())
        {
            if (ReferenceEquals(other, sim) || other.CurrentBody != sim.CurrentBody)
            {
                continue;
            }

            result = DockedTransfer.TryTransfer(other, sim, ResourceId.Fuel, 0.5);

            if (result.Moved > 0.0)
            {
                message = $"Trasvasados {result.Moved:0.00} t de combustible.";
                return true;
            }

            if (!string.IsNullOrWhiteSpace(result.Rejection))
            {
                message = $"No se pudo trasvasar: {result.Rejection}";
                return true;
            }
        }

        // Ninguna otra nave de la flota esta en el mismo cuerpo: no hubo nada
        // que intentar y la escena no muestra aviso, igual que antes.
        result = default;
        return true;
    }

    /// <summary>
    /// Teclas de la escala de la vista: <c>+</c> acerca y <c>-</c> aleja. Paso
    /// de 1,25 y topes de 0,02 a 64, los mismos numeros que tenia el
    /// <c>switch</c>. Devuelve si la tecla era de esta tabla y deja en
    /// <paramref name="zoomAfter"/> la escala que la escena tiene que aplicar.
    ///
    /// Es una funcion y no dos casos del <c>switch</c> de <c>_UnhandledInput</c>
    /// por la misma razon que <see cref="ApplyTimeWarpKey"/>: la prueba de escena
    /// aprieta las mismas teclas que el jugador contra esta tabla, que es la
    /// unica que puede notar que acercar y alejar siguen siendo inversas y que
    /// los topes no se movieron.
    /// </summary>
    internal static bool ApplyZoomKey(Key keycode, double zoom, out double zoomAfter)
    {
        zoomAfter = zoom;

        switch (KeyMap.ActionFor(keycode))
        {
            case KeyAction.ZoomIn:
                zoomAfter = System.Math.Min(64.0, zoom * 1.25);
                return true;

            case KeyAction.ZoomOut:
                zoomAfter = System.Math.Max(0.02, zoom / 1.25);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Tecla del editor: <c>E</c> saca al jugador del vuelo y abre el editor.
    /// Devuelve si la tecla era de esta tabla y deja en
    /// <paramref name="scenePath"/> la escena que la vista tiene que abrir.
    ///
    /// La tabla devuelve la ruta en lugar de cambiar la escena: en headless no
    /// hay escena que abrir, asi que una tecla que navegara por dentro no
    /// dejaria nada observable que medir. El literal es el mismo que tenia el
    /// caso del <c>switch</c>, y la escena navega solo cuando la tabla la
    /// reconoce, asi que el efecto en partida no cambia.
    /// </summary>
    internal static bool ApplyEditorKey(Key keycode, out string scenePath)
    {
        scenePath = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Editor)
        {
            return false;
        }

        scenePath = "res://Scenes/Editor.tscn";
        return true;
    }

    /// <summary>
    /// Teclas de la vista: el mapa orbital y la vista del sistema. Devuelve si la
    /// tecla era de esta tabla y deja en <paramref name="mapAfter"/> y
    /// <paramref name="systemAfter"/> el estado que la escena tiene que aplicar, y
    /// en <paramref name="message"/> el aviso del HUD.
    ///
    /// Es la misma regla que tenia el <c>switch</c>, movida a una tabla por la
    /// misma razon que <see cref="ApplyZoomKey"/>: la prueba de escena aprieta
    /// las mismas teclas que el jugador y comprueba que las dos vistas sigan
    /// siendo excluyentes. El mapa no redacta aviso, como antes; la vista del
    /// sistema nombra la que queda. Las teclas no se reasignan —no son acciones
    /// de <c>KeyMap</c>, que cubre las que el jugador puede mover—, pero si
    /// salen de <see cref="KeyBindings.Fixed"/> por <see cref="FixedRoleFor"/>:
    /// antes estaban escritas como <c>Key.M</c> y <c>Key.V</c> y mover una
    /// dejaba la vista muerta.
    /// </summary>
    internal static bool ApplyViewKey(
        Key keycode,
        bool mapMode,
        bool systemView,
        out bool mapAfter,
        out bool systemAfter,
        out string message)
    {
        mapAfter = mapMode;
        systemAfter = systemView;
        message = string.Empty;

        switch (FixedRoleFor(keycode))
        {
            case FixedKeyRole.Map:
                mapAfter = !mapMode;
                systemAfter = false;
                return true;

            case FixedKeyRole.SystemView:
                systemAfter = !systemView;

                if (systemAfter)
                {
                    mapAfter = false;
                }

                message = Hud.ViewMessage(systemAfter);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Tecla del cardan: <c>Q</c> conmuta la vectorizacion de todos los motores
    /// con cardan unidos de la nave activa. Devuelve si la tecla era de esta
    /// tabla y deja en <paramref name="on"/> el estado nuevo, en
    /// <paramref name="motors"/> cuantos motores lo aceptaron y en
    /// <paramref name="message"/> el aviso del HUD.
    ///
    /// La regla la decide el nucleo (<see cref="GimbalRules.Toggle"/>); aca solo
    /// se redacta, con las dos redacciones y el caso sin motores en la tabla
    /// (<c>hud.telemetry.gimbal.*</c>). El aviso nombra la cantidad porque sin
    /// ella el jugador no distingue "apague el cardan" de "esta nave no tiene
    /// cardan": la nave de una capsula sola no cambia nada y tiene que decirlo.
    /// </summary>
    internal static bool ApplyGimbalKey(
        Key keycode,
        Vessel vessel,
        out bool on,
        out int motors,
        out string message)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);

        on = false;
        motors = 0;
        message = string.Empty;

        if (KeyMap.ActionFor(keycode) != KeyAction.Gimbal)
        {
            return false;
        }

        GimbalToggle toggle = GimbalRules.Toggle(vessel);
        on = toggle.On;
        motors = toggle.Parts;

        message = motors == 0
            ? Localization.Get("hud.telemetry.gimbal.none")
            : string.Format(
                Localization.Get(on ? "hud.telemetry.gimbal.on" : "hud.telemetry.gimbal.off"),
                motors);

        return true;
    }

    /// <summary>
    /// Tecla del silencio: invierte el sonido. Devuelve si la tecla era de esta
    /// tabla y deja en <paramref name="muted"/> el estado nuevo.
    ///
    /// El silencio vive en <see cref="GameFlow.ToggleMute"/>, que lo guarda en
    /// <c>GameSettings.Muted</c> y lo aplica al bus: la tecla y la casilla de
    /// ajustes escriben el mismo valor, asi que mover otro control no lo
    /// desmiente. Se despacha por tabla, como el resto de las teclas de vuelo,
    /// para que la prueba de escena apriete la misma tecla que el jugador, y la
    /// tecla sale de <see cref="KeyBindings.Fixed"/> por
    /// <see cref="FixedRoleFor"/>: antes estaba escrita como <c>Key.F2</c>.
    /// </summary>
    internal static bool ApplyMuteKey(Key keycode, out bool muted)
    {
        muted = false;

        if (FixedRoleFor(keycode) != FixedKeyRole.Audio)
        {
            return false;
        }

        muted = GameFlow.ToggleMute();
        return true;
    }

    /// <summary>
    /// Rol de una tecla fija del juego: lo que el despacho hace con ella.
    ///
    /// La lista cerrada de teclas es <see cref="KeyBindings.Fixed"/>; este enum
    /// solo nombra el efecto de cada rol y no es una segunda tabla de teclas.
    /// </summary>
    internal enum FixedKeyRole
    {
        None,
        Ascent,
        Map,
        SystemView,
        Audio,
        OrbitJump,
        SurfaceJump,
    }

    /// <summary>
    /// Teclas fijas ya traducidas a <see cref="Key"/>, una por nombre de
    /// <see cref="KeyBindings.Fixed"/>.
    ///
    /// Se arma recorriendo esa lista, no escribiendola: mover o agregar una
    /// tecla fija se hace en el nucleo y la escena la sigue sin tocar este
    /// archivo. El nombre de la constante es el del rol
    /// (<see cref="FixedKeyRole"/>); un nombre que no es rol, o un valor que no
    /// es una tecla, queda reservado igual y lo nombra
    /// <see cref="FixedNamesWithoutDispatch"/>. Dos constantes con la misma tecla
    /// no se permiten: el despacho resolveria una sola y el segundo rol quedaria
    /// muerto en silencio, asi que la lista los nombra
    /// (<see cref="KeyBindings.Fixed.Problems"/>) y la escena los imprime.
    /// </summary>
    private static readonly (string RoleName, FixedKeyRole Role, Key Key)[] FixedKeys = FixedKeyTable();

    /// <summary>
    /// Despacho de las teclas fijas: el rol y lo que el juego hace con el.
    ///
    /// Es el unico despacho de las fijas y la escena lo recorre
    /// (<see cref="DispatchFixedKey"/>). Las dos vistas y el silencio siguen
    /// resolviendose en <see cref="ApplyViewKey"/> y <see cref="ApplyMuteKey"/>,
    /// que son las puertas; aca solo se las enruta.
    ///
    /// El manejador no apunta a <see cref="Main"/> sino a
    /// <see cref="IFixedKeySink"/>, que es lo que deja medir el cableado: la
    /// prueba del HUD ejecuta el manejador de cada rol contra un sumidero que
    /// anota el efecto y la tecla, y compara esa llamada con el nombre del rol
    /// (<see cref="FixedHandlerFor"/>). Con el manejador atado a la escena,
    /// intercambiar el de la vista y el del audio dejaba los cinco campos de
    /// despacho en verde, porque la prueba apretaba las puertas y no la tabla
    /// (hallazgo 3 de `REVISION-509.md`).
    ///
    /// Un rol sin entrada en esta tabla queda reservado y sin efecto, y por eso
    /// la prueba de escena exige que cada nombre de
    /// <see cref="KeyBindings.Fixed.All"/> llegue a una entrada
    /// (<see cref="FixedNamesWithoutDispatch"/>). Antes habia un `switch` sin
    /// `default` que atendia tres de los seis roles: una septima tecla compilaba
    /// y no hacia nada (hallazgo 6 de `REVISION-501.md`).
    /// </summary>
    private static readonly (FixedKeyRole Role, System.Action<IFixedKeySink, Key> Handle)[] FixedDispatch =
    {
        (FixedKeyRole.Ascent, static (sink, _) => sink.ToggleAscent()),
        (FixedKeyRole.Map, static (sink, key) => sink.ToggleView(key)),
        (FixedKeyRole.SystemView, static (sink, key) => sink.ToggleView(key)),
        (FixedKeyRole.Audio, static (sink, key) => sink.ToggleAudio(key)),
        (FixedKeyRole.OrbitJump, static (sink, _) => sink.JumpToOrbit()),
        (FixedKeyRole.SurfaceJump, static (sink, _) => sink.JumpToSurface()),
    };

    /// <summary>
    /// Manejador que el despacho tiene para un rol, o nulo si no tiene entrada.
    /// Es la unica lectura de <see cref="FixedDispatch"/> que no es el despacho
    /// mismo: la prueba del HUD la ejecuta contra un sumidero para medir que
    /// cada rol llama al efecto que su nombre dice.
    /// </summary>
    internal static System.Action<IFixedKeySink, Key>? FixedHandlerFor(FixedKeyRole role)
    {
        foreach ((FixedKeyRole candidate, System.Action<IFixedKeySink, Key> handle) in FixedDispatch)
        {
            if (candidate == role)
            {
                return handle;
            }
        }

        return null;
    }

    /// <summary>Piloto de ascenso por el camino de la tecla fija.</summary>
    void IFixedKeySink.ToggleAscent() => ToggleAutopilot();

    /// <summary>Vistas por el camino de la tecla fija: la puerta de siempre.</summary>
    void IFixedKeySink.ToggleView(Key keycode) => HandleViewKey(keycode);

    /// <summary>Silencio por el camino de la tecla fija: la puerta de siempre.</summary>
    void IFixedKeySink.ToggleAudio(Key keycode) => HandleAudioKey(keycode);

    /// <summary>Salto a orbita por el camino de la tecla fija.</summary>
    void IFixedKeySink.JumpToOrbit() => TeleportToOrbit();

    /// <summary>Salto a superficie por el camino de la tecla fija.</summary>
    void IFixedKeySink.JumpToSurface() => TeleportToSurface();


    /// <summary>
    /// Rol de una tecla fija, resuelto contra <see cref="KeyBindings.Fixed"/>.
    ///
    /// Es la unica traduccion de tecla a rol, igual que
    /// <see cref="KeyMap.ActionFor"/> lo es para las acciones reasignables. El
    /// despacho la consulta en vez de comparar contra literales: antes
    /// <see cref="_UnhandledInput"/> escribia <c>Key.P/F6/F7</c>,
    /// <see cref="ApplyViewKey"/> <c>Key.M/V</c> y <see cref="ApplyMuteKey"/>
    /// <c>Key.F2</c>, asi que una tecla movida en la lista quedaba reservada por
    /// <see cref="KeyBindings.Reserved"/> y sin llamador, mientras la vieja
    /// quedaba libre para un remapeo: la accion moria sin aviso (hallazgo 3 de
    /// `REVISION-479.md`). Ahora la tecla que el mapa rechaza y la que el
    /// despacho atiende son la misma entrada de la lista.
    /// </summary>
    internal static FixedKeyRole FixedRoleFor(Key keycode)
    {
        foreach ((_, FixedKeyRole role, Key key) in FixedKeys)
        {
            if (key != Key.None && keycode == key)
            {
                return role;
            }
        }

        return FixedKeyRole.None;
    }

    /// <summary>
    /// Nombres de <see cref="KeyBindings.Fixed"/> que no resuelven rol, cuyo
    /// valor no es una tecla, o que no tienen entrada en
    /// <see cref="FixedDispatch"/>. Vacio es lo unico aceptable.
    ///
    /// La consulta la prueba de escena, que imprime los nombres que faltan; asi
    /// una tecla nueva no puede quedar reservada, sin despacho y sin aviso.
    /// </summary>
    internal static IReadOnlyList<string> FixedNamesWithoutDispatch()
    {
        var missing = new List<string>();

        foreach ((string roleName, FixedKeyRole role, Key key) in FixedKeys)
        {
            if (role == FixedKeyRole.None || key == Key.None || !HasFixedDispatch(role))
            {
                missing.Add(roleName);
            }
        }

        return missing;
    }

    /// <summary>Indica si el rol tiene entrada en <see cref="FixedDispatch"/>.</summary>
    internal static bool HasFixedDispatch(FixedKeyRole role)
        => FixedDispatch.Any(entry => entry.Role == role);

    /// <summary>
    /// Tabla de teclas fijas armada desde <see cref="KeyBindings.Fixed.All"/>.
    /// El nombre de cada constante es el del rol; el orden lo fija el nucleo.
    /// </summary>
    private static (string RoleName, FixedKeyRole Role, Key Key)[] FixedKeyTable()
    {
        var table = new (string RoleName, FixedKeyRole Role, Key Key)[KeyBindings.Fixed.All.Count];
        int index = 0;

        foreach ((string roleName, string key) in KeyBindings.Fixed.All)
        {
            table[index++] = (roleName, FixedRoleNamed(roleName), FixedKey(key));
        }

        return table;
    }

    /// <summary>
    /// Rol que nombra una constante de <see cref="KeyBindings.Fixed"/>. Se
    /// compara el nombre exacto contra <see cref="FixedKeyRole"/>; el nombre que
    /// no es rol devuelve <see cref="FixedKeyRole.None"/> y no se despacha.
    /// </summary>
    private static FixedKeyRole FixedRoleNamed(string name)
    {
        foreach (FixedKeyRole role in System.Enum.GetValues<FixedKeyRole>())
        {
            if (string.Equals(role.ToString(), name, System.StringComparison.Ordinal))
            {
                return role;
            }
        }

        return FixedKeyRole.None;
    }

    /// <summary>
    /// Despacha una tecla fija recorriendo <see cref="FixedDispatch"/>. La tecla
    /// que no es fija no hace nada.
    /// </summary>
    private void DispatchFixedKey(Key keycode)
    {
        FixedKeyRole role = FixedRoleFor(keycode);

        if (role == FixedKeyRole.None)
        {
            return;
        }

        foreach ((FixedKeyRole candidate, System.Action<Main, Key> handle) in FixedDispatch)
        {
            if (candidate == role)
            {
                handle(this, keycode);
                return;
            }
        }
    }

    /// <summary>
    /// Aplica al estado de la vista lo que devolvio <see cref="ApplyViewKey"/>.
    /// </summary>
    private void HandleViewKey(Key keycode)
    {
        if (!ApplyViewKey(
                keycode,
                _renderer.MapMode,
                _renderer.SystemView,
                out bool mapAfter,
                out bool systemAfter,
                out string message))
        {
            return;
        }

        if (_renderer.SystemView != systemAfter) ResetSystemChartCamera();
        if (_renderer.MapMode != mapAfter || _renderer.SystemView != systemAfter)
            StudyInterface(mapAfter ? Ors.Core.Telemetry.InterfaceAction.OrbitalMapOpened
                : systemAfter ? Ors.Core.Telemetry.InterfaceAction.SystemMapOpened
                : Ors.Core.Telemetry.InterfaceAction.FlightOpened);
        _renderer.MapMode = mapAfter;
        if (!mapAfter)
            _mapPilot?.CancelInteraction();
        _flightPilot?.CancelInteraction();
        _renderer.SystemView = systemAfter;
        _renderer.QueueRedraw();

        if (message.Length > 0)
        {
            _hud.ShowMessage(message);
        }
    }

    /// <summary>
    /// Aplica al bus lo que devolvio <see cref="ApplyMuteKey"/> y lo avisa.
    /// </summary>
    private void HandleAudioKey(Key keycode)
    {
        if (ApplyMuteKey(keycode, out bool muted))
        {
            _hud.ShowMessage(Hud.AudioMessage(muted));
        }
    }

    /// <summary>
    /// Tecla del nucleo por su nombre, como la guarda el mapa. Devuelve
    /// <see cref="Key.None"/> si el nombre no existe.
    /// </summary>
    private static Key FixedKey(string name)
        => System.Enum.TryParse(name, out Key key) ? key : Key.None;

    /// <summary>
    /// Olvida los ejes que el jugador tenia apretados. Se usa cuando el mando
    /// queda en la mochila y cuando el vuelo cambia de simulador (reversion y
    /// carga de partida): los cuatro campos sobreviven al cambio de nave, y el
    /// fotograma siguiente los copiaria sobre una nave que no recibio esas
    /// ordenes. Limpiar un solo eje alcanza para el acelerador y no para el
    /// giro, la traccion ni el traslado.
    /// </summary>
    private static void ForgetManualAxes(
        ref double throttle,
        ref double turn,
        ref double drive,
        ref Vec2d translate)
    {
        throttle = 0.0;
        turn = 0.0;
        drive = 0.0;
        translate = Vec2d.Zero;
    }

    /// <summary>
    /// Suelta el mando del vuelo que se reemplaza: apaga los ejes de la nave
    /// activa, los de todas las naves de la flota que sale de la escena y los
    /// cuatro que el jugador tenia apretados.
    ///
    /// La reversion y la carga de partida cambian de simulador. Sin los campos
    /// del jugador, la nave nueva recibiria en el fotograma siguiente el giro,
    /// la traccion y el traslado del vuelo anterior: cargar una partida dejaba
    /// la nave girando y trasladandose sola, y limpiar solo el acelerador
    /// tapaba el sintoma mas visible y no la causa.
    /// </summary>
    internal static void ReleaseFlightControl(
        VesselFleet? fleet,
        FlightSimulator current,
        ref double throttle,
        ref double turn,
        ref double drive,
        ref Vec2d translate)
    {
        ReleaseManualControl(current);

        if (fleet is not null)
        {
            foreach (FlightSimulator vessel in fleet.Vessels.ToList())
            {
                ReleaseManualControl(vessel);
            }
        }

        ForgetManualAxes(ref throttle, ref turn, ref drive, ref translate);
    }

    /// <summary>
    /// Pasa el mando a la nave siguiente de la flota y devuelve la que queda
    /// activa. El relevo respeta el orden de alta y envuelve de la ultima a la
    /// primera. La nave que deja el mando pierde los ejes del jugador en el
    /// mismo acto: sin eso seguiria acelerando o girando sin nadie al mando.
    /// </summary>
    internal static FlightSimulator CycleFleetToNext(VesselFleet fleet, FlightSimulator current)
    {
        System.ArgumentNullException.ThrowIfNull(fleet);
        System.ArgumentNullException.ThrowIfNull(current);

        int index = fleet.Vessels.ToList().IndexOf(current);

        if (index >= 0 && fleet.Vessels.Count > 0)
        {
            fleet.SetActive((index + 1) % fleet.Vessels.Count);
        }

        ReleaseManualControl(current);

        return fleet.Active ?? current;
    }

    /// <summary>
    /// Pasa a la etapa de arriba el combustible que quede en la etapa activa.
    ///
    /// La etapa activa es la que se descarta en la siguiente pulsacion de
    /// Espacio (<see cref="Vessel.SeparateStage"/>), y su combustible se va con
    /// ella: moverlo antes es la unica forma de conservarlo. La direccion la
    /// fija el nucleo, no esta pantalla: el motor drena la etapa activa primero
    /// (<see cref="Vessel.ConsumeFuel"/> llama a <c>DrainFuelTanks</c> con la
    /// etapa activa al frente), asi que el tanque de abajo es el que se pierde y
    /// el de arriba el que queda.
    ///
    /// Elige un solo par de tanques, como <see cref="DockedTransfer.Move"/>: el
    /// de la etapa activa con mas combustible y el de las etapas de arriba con
    /// mas hueco, desempatando por la pieza mas baja. La cantidad es todo lo que
    /// entra; el recorte por lo disponible y por el hueco, los rechazos y el
    /// recalculo de masa los pone <see cref="Vessel.TransferBetweenTanks"/>.
    ///
    /// El limite es deliberado (item 295): los tanques nacen llenos
    /// (<c>PartInstance</c> arma cada recurso a su capacidad), asi que en la nave
    /// de la partida rapida el de arriba arranca con 18 t y el primer O no tiene
    /// hueco: contesta "El destino ya está lleno." sin tocar nada. La tecla
    /// trabaja recien cuando la etapa de arriba tiene hueco, o sea despues de que
    /// esa etapa haya quemado parte de su combustible. No se elige la otra
    /// direccion a proposito: bajar el combustible a la etapa activa lo deja en
    /// la etapa que se descarta, y como esa bajada abre hueco arriba, la
    /// pulsacion siguiente lo devuelve (medido: 9,00 t abajo y 9,00 t arriba en
    /// dos pulsaciones), de modo que la tecla quedaria invertible y no
    /// conservaria nada.
    /// </summary>
    internal static TransferResult PumpActiveStageUp(Vessel vessel)
    {
        System.ArgumentNullException.ThrowIfNull(vessel);

        PartInstance? source = vessel.Parts
            .Where(p => p.Attached
                        && !p.Definition.SolidFuel
                        && p.StageIndex == vessel.ActiveStageIndex
                        && p.Definition.ResourceCapacity(ResourceId.Fuel) > 0)
            .OrderByDescending(p => p.Amount(ResourceId.Fuel))
            .ThenBy(p => p.GridY)
            .FirstOrDefault();

        if (source is null)
        {
            return new TransferResult(0.0, "la etapa activa no tiene tanque");
        }

        PartInstance? target = vessel.Parts
            .Where(p => p.Attached
                        && !p.Definition.SolidFuel
                        && p.StageIndex > vessel.ActiveStageIndex
                        && p.Definition.ResourceCapacity(ResourceId.Fuel) > 0)
            .OrderByDescending(p => p.Definition.ResourceCapacity(ResourceId.Fuel) - p.Amount(ResourceId.Fuel))
            .ThenBy(p => p.GridY)
            .FirstOrDefault();

        if (target is null)
        {
            return new TransferResult(0.0, "no hay un tanque arriba de la etapa activa");
        }

        return vessel.TransferBetweenTanks(
            source.Id,
            target.Id,
            ResourceId.Fuel,
            source.Amount(ResourceId.Fuel));
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla de la flota: si entrego una nave, el
    /// vuelo, el HUD y la vista pasan a esa nave; en todos los casos muestra el
    /// aviso, que ya viene redactado por la tabla.
    ///
    /// Es interna para que la prueba de escena apriete esta puerta y no una
    /// copia: el defecto del item 529 vivia justo aca, en lo que la puerta no
    /// hacia al cambiar <c>_sim</c>.
    /// </summary>
    internal void HandleFleetOutcome(FlightSimulator? next, string message)
    {
        if (next is not null)
        {
            ActivateFlight(next);
        }

        _hud.ShowMessage(message);
    }

    /// <summary>
    /// Pone un vuelo al mando de la escena: el simulador, la nave, la vista, el
    /// HUD, los pilotos y la bitacora.
    ///
    /// Es el UNICO punto que cambia de vuelo. Las cuatro puertas que lo ponen al
    /// mando -el arranque, el relevo de la flota con <c>C</c>, revertir al
    /// lanzamiento y cargar una partida- entran por aca, asi que ninguna puede
    /// olvidarse de un paso que las otras hacen. Antes cada puerta escribia sus
    /// propios campos y la del relevo se salteaba la telemetria: la nave nueva
    /// heredaba los eventos de la anterior y el primer fotograma comparaba los
    /// dos modos, que es lo que hacia escribir un aterrizaje o una orbita que no
    /// ocurrieron (item 529).
    ///
    /// Los pilotos se sueltan aca y solo aca (item 539). Son del vuelo y no de
    /// la nave: guardan el plan de la nave y del instante en que se armaron, y
    /// con otra nave al mando el fotograma llama a su actualizacion sobre el
    /// vuelo activo, asi que la nave nueva quedaba volada por el plan de la
    /// anterior. Revertir y cargar lo hacian por fuera y el relevo con <c>C</c>
    /// no. La nave que deja el mando no se queda con el piloto: la escena tiene
    /// un solo canal para el vuelo activo y el plan ya no describe esa nave.
    ///
    /// El plan corre la misma suerte y por la misma razon (item 542): el nodo,
    /// la transferencia y la prediccion se arman contra la orbita y el instante
    /// de la nave que tiene el mando, y las naves que quedan en la flota siguen
    /// avanzando, asi que un plan guardado por nave describiria una orbita que
    /// ya no existe. La nave que retoma el mando no lo recupera: lo rearma con
    /// <c>N</c> o <c>Tab</c> sobre su orbita de hoy. Revertir y cargar tambien
    /// lo descartaban por fuera; ahora lo descarta esta puerta para las cuatro.
    ///
    /// La bitacora es del vuelo y no de la escena, asi que se elige aca y no se
    /// borra: el vuelo que se deja no cuenta en las estadisticas del que empieza
    /// porque cada uno lleva la suya, y el que retoma el mando la recupera.
    /// </summary>
    private void ActivateFlight(FlightSimulator sim)
    {
        _sim = sim;
        _vessel = sim.Vessel;

        _renderer.Sim = _sim;
        _hud.Sim = _sim;
        _hud.Vessel = _vessel;

        _guidance = null;
        _burnPilot = null;
        _transferPilot = null;

        _hud.Guidance = null;
        _hud.Burn = null;
        _hud.TransferPilot = null;

        // El plan apuntaba al vuelo que deja el mando: el nodo quemaria en la
        // orbita equivocada, el mapa dibujaria el viaje de la otra nave y la
        // prediccion seria la de su trayectoria. Se descarta y se republica
        // vacio, para que el HUD y la vista no guarden la ultima copia.
        _node = null;
        _nodeOrbit = null;
        _prediction = null;
        _plan = null;

        ApplyNode(null);
        _renderer.Prediction = null;
        ApplyTarget();

        ForgetLogsOutsideFleet(sim);
        _telemetry = LogFor(_logs, sim);
        _hud.Telemetry = _telemetry;
    }

    /// <summary>
    /// Bitacora del vuelo dado, creada la primera vez que ese vuelo toma el
    /// mando. Es el unico lugar que crea una, para que dos puertas no puedan
    /// dejar dos historiales del mismo vuelo.
    /// </summary>
    internal static Ors.Core.Telemetry.TelemetryRecorder LogFor(
        IDictionary<FlightSimulator, Ors.Core.Telemetry.TelemetryRecorder> logs,
        FlightSimulator sim)
    {
        System.ArgumentNullException.ThrowIfNull(logs);
        System.ArgumentNullException.ThrowIfNull(sim);

        if (!logs.TryGetValue(sim, out Ors.Core.Telemetry.TelemetryRecorder? log))
        {
            log = new Ors.Core.Telemetry.TelemetryRecorder();
            logs.Add(sim, log);
        }

        return log;
    }

    /// <summary>
    /// Descarta las bitacoras de los vuelos que ya no estan en la flota: una
    /// sonda soltada con <c>Y</c> o una nave acoplada salen de la lista y su
    /// historial no vuelve a pedirse. Sin esto el mapa crece con cada nave que se
    /// deja atras.
    /// </summary>
    private void ForgetLogsOutsideFleet(FlightSimulator active)
    {
        if (_fleet is null || _logs.Count == 0)
        {
            return;
        }

        List<FlightSimulator> gone = _logs.Keys
            .Where(logged => !ReferenceEquals(logged, active)
                             && !_fleet.Vessels.Any(vessel => ReferenceEquals(vessel, logged)))
            .ToList();

        foreach (FlightSimulator logged in gone)
        {
            _logs.Remove(logged);
        }
    }

    /// <summary>
    /// Nombres de las naves que tienen bitacora en la escena, en el orden en que
    /// entraron al mando.
    ///
    /// Es la sonda del podado y la unica puerta a <c>_logs</c>: la prueba de
    /// escena necesita ver que la nave que sale de la flota pierde su historial
    /// y que las que siguen lo conservan, y el mapa es privado de la escena. Se
    /// devuelven nombres, no el diccionario, porque el observable del jugador es
    /// la bitacora de una nave y no una clave de referencia.
    /// </summary>
    internal IReadOnlyList<string> LoggedVessels =>
        _logs.Keys.Select(sim => sim.Vessel.Name).ToList();

    /// <summary>
    /// Deja en la escena la vista, el HUD y la flota, y pone un vuelo al mando.
    ///
    /// La prueba de escena arma un <see cref="Main"/> fuera del arbol -no
    /// necesita el arranque completo, que leeria la partida del jugador- y le
    /// deja por aca lo que <c>_Ready</c> crea, para recorrer el relevo por la
    /// misma puerta que el jugador. Nombra los mismos campos que escribe
    /// <see cref="ActivateFlight"/>: si esa funcion suma una quinta pieza, hay
    /// que sumarla aca tambien, o la prueba mediria una escena que el juego no
    /// arma.
    /// </summary>
    /// <param name="renderer">Vista que dibuja el vuelo activo.</param>
    /// <param name="hud">HUD que publica la telemetria y la bitacora.</param>
    /// <param name="fleet">Flota de la partida, o <c>null</c> si no hay.</param>
    /// <param name="sim">Vuelo que toma el mando.</param>
    internal void InstallFlightScene(
        WorldRenderer renderer,
        Hud hud,
        VesselFleet? fleet,
        FlightSimulator sim)
    {
        _renderer = renderer;
        _hud = hud;
        _fleet = fleet;
        ActivateFlight(sim);
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla de la sonda: la vista de vuelo rearma la
    /// lista de naves de la flota y el aviso se muestra solo cuando de verdad se
    /// solto un modulo. Sin flota la tecla no hace nada, como antes de la tabla.
    /// </summary>
    private void HandleProbeOutcome(FlightSimulator? dropped, string message)
    {
        if (dropped is null)
        {
            return;
        }

        _renderer.Fleet = _fleet!.Vessels;
        _hud.ShowMessage(message);
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla del trasvase acoplado: el HUD vuelve a
    /// leer la nave solo si paso combustible, porque la masa y el centro de masa
    /// cambiaron, y el aviso se muestra solo cuando la tabla redacto uno.
    /// </summary>
    private void HandleDockedTransferOutcome(TransferResult result, string message)
    {
        if (result.Moved > 0.0)
        {
            _hud.Vessel = _vessel;
        }

        if (message.Length > 0)
        {
            _hud.ShowMessage(message);
        }
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla del trasvase: el HUD vuelve a leer la
    /// nave solo si paso combustible, porque la masa y el centro de masa
    /// cambiaron, y el aviso, que ya viene redactado por la tabla, se muestra
    /// siempre.
    /// </summary>
    private void HandlePumpOutcome(TransferResult result, string message)
    {
        if (result.Moved > 0.0)
        {
            _hud.Vessel = _vessel;
        }

        _hud.ShowMessage(message);
    }

    /// <summary>Intenta acoplar la nave activa con otra de la flota.</summary>
    private void TryDock()
    {
        if (_fleet is null || _fleet.Vessels.Count < 2)
        {
            return;
        }

        foreach (FlightSimulator other in _fleet.Vessels.ToList())
        {
            if (ReferenceEquals(other, _sim) || other.CurrentBody != _sim.CurrentBody)
            {
                continue;
            }

            if (!DockingRules.CanDock(_vessel, _sim.RigidBody, other.Vessel, other.RigidBody, out _))
            {
                continue;
            }

            if (!VesselMerge.TryMerge(_vessel, _sim.RigidBody, other.Vessel, other.RigidBody, out string reason))
            {
                _hud.ShowMessage($"No se pudo acoplar: {reason}");
                continue;
            }

            _fleet.Remove(other);
            _sim.RefreshMass();
            _renderer.Fleet = _fleet.Vessels;
            _hud.Vessel = _vessel;

            // El acople es la unica transicion de vuelo que el simulador de una
            // sola nave no puede observar: la consuma esta escena al fusionar
            // las dos naves. Por eso la bitacora recibe el suceso desde aca y no
            // lo deduce de la masa.
            _telemetry.RecordDock(_sim, other.Vessel.Name);

            // La linea "Acople:" se apaga en este mismo paso porque la otra nave
            // acaba de salir de la flota. El aviso nombra la nave que entro y la
            // masa resultante del anfitrion, para que el jugador sepa que el
            // acople se consumio y no que perdio una nave.
            _hud.ShowMessage(Hud.DockedNotice(other.Vessel.Name, _vessel.TotalMass));
            return;
        }
    }

    private void FinishTransfer()
    {
        TransferAutopilot pilot = _transferPilot!;
        bool arrived = pilot.Phase == TransferPhase.Done;

        _transferPilot = null;
        _hud.TransferPilot = null;

        if (arrived)
        {
            _hud.ShowMessage($"Llegada a {pilot.Target.DisplayName} en orbita.");
            _target = null;
            _plan = null;
            ApplyTarget();
        }
        else
        {
            _hud.ShowMessage($"Transferencia a {pilot.Target.DisplayName} abortada.");
        }
    }

    private void RebuildManoeuvreNode(bool announce = true)
    {
        if (_nodeOrbit is null)
        {
            ApplyNode(null);
            return;
        }

        ApplyNode(new ManoeuvreNode(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial), announce);
    }

    private void ApplyNode(ManoeuvreNode? node, bool announce = true)
    {
        _node = node;
        _renderer.Node = node;
        _hud.Node = node;

        if (node is not null)
        {
            // Planificar sin ver la orbita resultante no sirve de nada.
            _renderer.SystemView = false;
            _renderer.MapMode = true;
            if (announce) _hud.ShowMessage(
                $"Nodo: {node.TotalDeltaV:0} m/s en {node.TimeUntil(_sim.Time):0} s " +
                $"(prograde {node.ProgradeDeltaV:+0;-0;0}, radial {node.RadialDeltaV:+0;-0;0})");
        }
    }

    /// <summary>
    /// Aplica lo que devolvio la tabla del destino: guarda el elegido, recalcula
    /// el plan de transferencia sobre la orbita actual y avisa. El aviso de "sin
    /// destino" lo redacta la tabla porque ahi se sabe si el cuerpo actual tiene
    /// hijos o si se llego al final de la lista.
    ///
    /// Es interna para que la prueba de escena apriete esta puerta y no una
    /// copia, igual que <see cref="HandleFleetOutcome"/>.
    /// </summary>
    internal void HandleTargetOutcome(CelestialBody? selected, string message)
    {
        _target = selected;
        _plan = null;

        if (_target is null)
        {
            ApplyTarget();
            _hud.ShowMessage(message);
            return;
        }

        // Elegir destino sin ver el mapa no sirve: el viaje se planifica mirando
        // la orbita resultante.
        _renderer.SystemView = false;
        _renderer.MapMode = true;
        UpdateTransferPlan();
        ApplyTarget();

        _hud.ShowMessage(_plan is null
            ? $"Destino: {_target.DisplayName} (sin orbita valida para planificar)"
            : $"Destino: {_target.DisplayName}   dv {_plan.TotalDeltaV:0} m/s   " +
              $"viaje {_plan.TransferTime / 3600.0:0.0} h");
    }

    /// <summary>
    /// Recalcula la prediccion por tramos como mucho cada dos segundos: buscar
    /// los cruces de esfera recorre miles de posiciones.
    ///
    /// Es interna para que la prueba de escena mida lo que el fotograma
    /// publica en el mapa sin correr un fotograma entero, que necesita el audio
    /// y la pausa del arranque.
    /// </summary>
    internal void UpdatePrediction()
    {
        if (!_renderer.MapMode && !_renderer.SystemView)
        {
            return;
        }

        if (_prediction is not null && System.Math.Abs(_sim.Time - _predictionTime) < 2.0)
        {
            return;
        }

        _prediction = TrajectoryPredictor.Predict(
            _sim.World,
            _sim.CurrentBody,
            new OrbitalState(_sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity));

        _predictionTime = _sim.Time;
        _renderer.Prediction = _prediction;
    }

    /// <summary>
    /// Recalcula el plan como mucho cada dos segundos de mision: la busqueda de
    /// ventana recorre miles de posiciones y no hace falta por fotograma.
    /// </summary>
    private void UpdateTransferPlan()
    {
        if (_target is null || _target.Parent != _sim.CurrentBody)
        {
            _plan = null;
            ApplyTarget();
            return;
        }

        if (_plan is not null && System.Math.Abs(_sim.Time - _planTime) < 2.0)
        {
            return;
        }

        ConicOrbit? orbit = _sim.CurrentOrbit;
        _plan = orbit is null || _target.Orbit is null
            ? null
            : TransferPlanner.TryHohmann(orbit, _target.Orbit, _sim.CurrentBody.Mass, _sim.Time);

        _planTime = _sim.Time;
        ApplyTarget();
    }

    private void ApplyTarget()
    {
        _renderer.Target = _target;
        _renderer.Transfer = _plan;
        _hud.Target = _target;
        _hud.Transfer = _plan;
    }

    /// <summary>
    /// Reemplaza el vuelo en curso por el que devolvio la tabla de teclas de
    /// reversion (la foto del lanzamiento). El simulador restaurado es una
    /// instancia nueva, asi que reemplaza el que tenian la flota, el
    /// renderizador y el HUD. Los pilotos y el plan -el nodo, la prediccion y la
    /// transferencia- los descarta la puerta del vuelo, que es el unico punto
    /// que cambia de mando (items 539 y 542).
    ///
    /// Con <paramref name="restored"/> en null no hay foto que restaurar y solo
    /// se avisa: es el caso de pulsar la tecla antes del primer lanzamiento.
    /// </summary>
    private void ApplyRevertedFlight(FlightSimulator? restored)
    {
        if (restored is null)
        {
            _hud.ShowMessage("No hay un lanzamiento guardado para revertir.");
            return;
        }

        // El vuelo que se abandona no puede quedar con el mando a fondo. Sus
        // naves salen de la escena, pero el invariante es el mismo que en el
        // cambio de nave: ninguna nave suelta sigue acelerando sola, y los ejes
        // del jugador no pasan al vuelo restaurado.
        ReleaseFlightControl(_fleet, _sim, ref _throttle, ref _turn, ref _drive, ref _translate);

        if (_fleet is not null)
        {
            // El vuelo revertido es el del lanzamiento, cuando solo habia una
            // nave: la flota se rearma con el simulador restaurado.
            _fleet.Clear();
            _fleet.Adopt(restored);
            _renderer.Fleet = _fleet.Vessels;
        }

        // La puerta suelta los pilotos y descarta el plan del vuelo abandonado:
        // el nodo quemaria en la orbita equivocada y la prediccion seria la de
        // la trayectoria que se deja.
        ActivateFlight(restored);

        // El estado que se anuncia por sonido cambia con la nave restaurada: sin
        // esto el primer fotograma despues de revertir sonaria como aterrizaje.
        _wasDestroyed = _sim.Mode == FlightMode.Destroyed;
        _wasLanded = _sim.Mode is FlightMode.Landed or FlightMode.Splashed;

        // El vuelo abandonado no cuenta en las estadisticas de la mision nueva:
        // el restaurado es otra instancia y trae su bitacora vacia, asi que la
        // puerta del vuelo ya lo dejo limpio sin borrar nada a mano.

        // El simulador restaurado trae los valores de fabrica del guardado: hay
        // que reaplicar dificultad termica y limite de tiempo acelerado.
        ApplySettings();

        _hud.ShowMessage("Vuelo revertido al lanzamiento.");
    }

    /// <summary>
    /// Pone la nave en una orbita circular de 100 km sobre el cuerpo actual, como
    /// el menu de teletransporte del juego. La regla la decide el nucleo; aca
    /// solo se informa el motivo cuando el traslado no se puede aplicar.
    /// </summary>
    private void TeleportToOrbit()
    {
        if (!Teleport.TryTeleportToOrbit(
            _sim,
            _sim.CurrentBody,
            Teleport.DefaultOrbitAltitude,
            prograde: true,
            out string reason))
        {
            _hud.ShowMessage($"No se pudo teletransportar: {reason}");
            return;
        }

        // La orbita cambio: el nodo planificado y el piloto que lo ejecutaba ya
        // no describen este vuelo.
        _burnPilot = null;
        _node = null;
        _nodeOrbit = null;
        _prediction = null;
        _hud.Burn = null;

        ApplyNode(null);

        // El traslado entra en tiempo real; acelerarlo cruzaria el cuerpo antes
        // del primer paso.
        Warp.Reset();

        _hud.ShowMessage($"En orbita de 100 km sobre {_sim.CurrentBody.DisplayName}.");
    }

    /// <summary>
    /// Deja la nave apoyada en la superficie del cuerpo actual, en la longitud
    /// donde esta: la otra mitad del teletransporte, que hasta ahora solo
    /// ofrecia orbita. La regla la decide el nucleo igual que en
    /// <see cref="TeleportToOrbit"/>; aca solo se informa el motivo cuando el
    /// traslado no se puede aplicar.
    ///
    /// El cuerpo no se elige: la escena de vuelo no tiene selector de planeta y
    /// este salto usa el que ya es central, como <c>F6</c>. Sobre el mar la
    /// nave queda en el nivel del agua y en modo amerizaje, y desde ahi flota o
    /// se hunde segun su densidad.
    /// </summary>
    private void TeleportToSurface()
    {
        double longitude = MathUtil.NormalizeAngle(_sim.RigidBody.Position.AngleRadians);

        if (!Teleport.TryTeleportToSurface(_sim, _sim.CurrentBody, longitude, out string reason))
        {
            _hud.ShowMessage($"No se pudo teletransportar: {reason}");
            return;
        }

        // El vuelo cambio de estado: el nodo planificado y el piloto que lo
        // ejecutaba ya no describen esta nave, igual que en el salto a orbita.
        _burnPilot = null;
        _node = null;
        _nodeOrbit = null;
        _prediction = null;
        _hud.Burn = null;

        ApplyNode(null);

        // El traslado entra en tiempo real: acelerarlo haria que una nave que
        // ameriza recorra el mar o el fondo sin que el paso lo vea.
        Warp.Reset();

        // El estado que se anuncia por sonido cambia con el traslado: sin esto
        // el primer fotograma despues de tocar el suelo sonaria como aterrizaje.
        _wasLanded = _sim.Mode is FlightMode.Landed or FlightMode.Splashed;

        _hud.ShowMessage($"En superficie de {_sim.CurrentBody.DisplayName}.");
    }

    /// <summary>
    /// Lee el progreso de desafios del disco. Devuelve el aviso que hay que
    /// mostrar, o nulo si no hubo nada que avisar.
    ///
    /// El progreso arranca siempre vacio y solo se reemplaza si el archivo
    /// existe y se valida entero: un archivo a medio leer no puede dejar medio
    /// progreso aplicado. Con el progreso ya decidido se elige el desafio que
    /// toca jugar, sembrado con sus pasos cumplidos, para que el HUD arranque
    /// donde quedo la partida anterior y no siempre con el primero del catalogo.
    /// </summary>
    private string? LoadChallengeProgress()
    {
        _challengeProgress = LoadChallengeProgress(GameFlow.ChallengePath, out string? notice);
        _challenge = ActiveChallenge(_challengeProgress);
        return notice;
    }

    /// <summary>
    /// Lee el progreso de desafios del disco y devuelve el aviso que hay que
    /// mostrar, o nulo si no hubo nada que avisar.
    ///
    /// Es estatica e interna por la misma razon que <see
    /// cref="LoadCareerProgress"/>: la prueba de escena tiene que entrar por la
    /// misma puerta que la escena, con su propio archivo temporal, y no por una
    /// copia de la carga. La escena la llama desde la sobrecarga sin parametros,
    /// que ademas elige el desafio activo.
    ///
    /// El progreso arranca siempre vacio y solo se reemplaza si el archivo
    /// existe y se valida entero: un archivo a medio leer no puede dejar medio
    /// progreso aplicado. El lector es el del nucleo, que abre el respaldo
    /// cuando el archivo vivo no valida (items 709 y 716); un archivo roto sin
    /// respaldo sano no tira el vuelo: se avisa y se empieza sin progreso.
    /// </summary>
    internal static ChallengeProgress LoadChallengeProgress(string challengePath, out string? notice)
    {
        notice = null;
        var progress = new ChallengeProgress();

        try
        {
            if (PlayerFile.Exists(challengePath))
            {
                progress = ChallengeProgress.LoadFile(challengePath, out bool fromBackup);
                notice = BackupNoticeFor(fromBackup, challengePath);
            }
        }
        catch (System.Exception error) when (error is ChallengeException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            progress = new ChallengeProgress();
            notice = $"No se pudo leer el progreso de desafios ({error.Message}). Se empieza sin progreso.";
        }

        return progress;
    }

    /// <summary>
    /// Carga la carrera del disco, la misma que usa el editor, con sus mejoras.
    /// Entra por <see cref="LoadCareerProgress"/>, que es la unica lectura: el
    /// mismo estado cobra los aterrizajes y escala la tolerancia de las patas
    /// (item 477). Si no existe, arranca una nueva en memoria; si esta rota,
    /// avisa y arranca de cero en lugar de dejar el vuelo sin economia. La
    /// carrera se guarda recien cuando un aterrizaje acredita un premio, que es
    /// el unico cambio que hace el vuelo.
    /// </summary>
    private string? LoadCareer()
    {
        _income = new FlightIncome(
            LoadCareerProgress(GameFlow.CareerPath, GameFlow.UpgradePath, out string? notice));

        return notice;
    }

    /// <summary>
    /// Escribe la carrera en su archivo. Un fallo no tira el vuelo: el premio ya
    /// esta acreditado en memoria y el aviso dice que no se guardo.
    /// </summary>
    private void SaveCareer()
    {
        if (_income is null)
        {
            return;
        }

        try
        {
            PlayerFile.Write(GameFlow.CareerPath, _income.Career.ToJson());
        }
        catch (System.Exception error) when (error is System.IO.IOException or System.UnauthorizedAccessException)
        {
            _hud.ShowMessage($"El premio se acredito, pero no se pudo guardar la carrera: {error.Message}");
        }
    }

    /// <summary>
    /// Guarda la partida desde el menu de pausa. Pasa por la misma tabla que el
    /// atajo de guardar: el boton y la tecla no pueden guardar cosas distintas.
    /// </summary>
    private void SaveGame() => RunSaveAction(KeyAction.Save);

    /// <summary>
    /// Carga la partida desde el menu de pausa, por la misma tabla que el atajo
    /// de cargar.
    /// </summary>
    private void LoadGame() => RunSaveAction(KeyAction.Load);

    /// <summary>
    /// Pasa una accion de la partida por la tabla y aplica el resultado. Lo usan
    /// el menu de pausa y el despacho de <c>_UnhandledInput</c>, asi que el
    /// atajo y el boton del menu hacen exactamente lo mismo.
    ///
    /// La tecla se resuelve con <see cref="KeyMap.KeyFor"/> y no con un literal:
    /// si el jugador remapea guardar o cargar, el boton del menu tiene que seguir
    /// funcionando con la tecla nueva.
    /// </summary>
    private void RunSaveAction(KeyAction action)
    {
        ApplySaveKey(
            KeyMap.KeyFor(action),
            _sim,
            _fleet,
            _system,
            GameFlow.SystemPath,
            GameFlow.SavePath,
            out LoadedSave? loaded,
            out bool ok,
            out string message,
            GameFlow.Tutorials,
            _income?.Career.CompletedMissions,
            _challengeProgress);

        HandleSaveOutcome(loaded, ok, message);
    }

    /// <summary>
    /// Aplica la carga y muestra su aviso. El guardado confirma el vuelo y
    /// los desafíos en la misma transacción antes de informar éxito.
    /// </summary>
    private void HandleSaveOutcome(LoadedSave? loaded, bool ok, string message)
    {
        if (loaded is not null)
        {
            ApplyLoadedFlight(loaded);
            _autoSaveClock.Reset();

            // La economia no se relee al cargar: el saldo ya pago el aterrizaje
            // que este vuelo repite si la carrera tiene mas misiones que la foto
            // del archivo. La marca evita que se cobre dos veces (item 712).
            if (_income is not null && loaded.Vessels.Count > 0)
            {
                _income.MarkLandingPaidIfCareerAdvanced(loaded.Vessels[loaded.ActiveIndex], loaded.CareerMissions);
            }

            // La partida que se acaba de cargar trae su propio progreso de
            // tutoriales: la memoria tenia el de la partida anterior.
            GameFlow.ReloadTutorials();
            ResetFlightTutorialAfterLoad();
        }

        _hud.ShowMessage(message);
    }

    /// <summary>
    /// Reemplaza el vuelo en curso por la partida que devolvio la tabla
    /// (<c>F9</c>).
    ///
    /// Las naves cargadas son instancias nuevas, asi que reemplazan las que
    /// tenian la flota, el renderizador y el HUD. La partida que se deja deja sus
    /// naves sin mando: los ejes se apagan antes de que salgan de la escena y los
    /// cuatro ejes del jugador tambien se olvidan, igual que en la reversion; si
    /// no, el fotograma siguiente los copiaria sobre la nave recien cargada y
    /// quedaria girando, rodando o trasladandose sin recibir la orden. Los
    /// pilotos, el nodo, la prediccion y la transferencia los descarta la puerta
    /// del vuelo: apuntaban al vuelo anterior y a otra orbita (items 539 y 542).
    ///
    /// El mundo de la sesion pasa a ser el del archivo (item 490). Es lo que la
    /// partida declara y lo que el arranque al continuar ya hacia: los planetas,
    /// el perfil de vuelo de <see cref="ApplySettings"/> y el siguiente guardado
    /// salen de <see cref="_world"/>, asi que sin este paso una partida Dificil
    /// abierta en una sesion Normal quedaba en planetas Normal y el <c>F5</c>
    /// siguiente reescribia su dificultad. Reconstruir el sistema no pierde nada
    /// que <c>F9</c> no reemplace: la carga ya descarta la flota en vuelo entera.
    /// </summary>
    private void ApplyLoadedFlight(LoadedSave loaded)
    {
        List<FlightSimulator> loadedVessels = loaded.Vessels;

        ReleaseFlightControl(_fleet, _sim, ref _throttle, ref _turn, ref _drive, ref _translate);

        bool worldChanged = !ReferenceEquals(_system, loaded.SolarSystem);
        int? carriedWarpIndex = null;

        if (worldChanged)
        {
            _system = loaded.SolarSystem;
            _world = loaded.World;

            // El destino apuntaba a cuerpos del mundo anterior: fuera de su
            // sistema no hay orbita que planificar. El plan lo descarta la
            // puerta del vuelo.
            _target = null;

            // La flota guarda el sistema con el que crea naves (tecla de sonda):
            // conservar el viejo la haria nacer en planetas que la partida ya no
            // tiene. La marcha de tiempo acelerado es del jugador, no del
            // sistema, y por eso se conserva y se repone despues del perfil.
            if (_fleet is not null)
            {
                carriedWarpIndex = _fleet.Warp.Index;
                _fleet = new VesselFleet(_system);
                _hud.Fleet = _fleet.Vessels;
            }
        }

        if (_fleet is not null)
        {
            _fleet.Clear();

            foreach (FlightSimulator vessel in loadedVessels)
            {
                _fleet.Adopt(vessel);
            }

            _renderer.Fleet = _fleet.Vessels;
        }

        // El vuelo anterior ya no existe: los pilotos y el plan -el nodo, la
        // prediccion y la transferencia- los descarta la puerta del vuelo, que
        // es el unico punto que cambia de mando. Dejarlos vivos hacia que el
        // piloto quemara en el lugar equivocado, o que reventara al ver el reloj
        // retrocedido.
        _fleet?.SetActive(loaded.ActiveIndex);
        _fleet?.RestoreAlarm(loaded.AlarmTime);
        ActivateFlight(loadedVessels[loaded.ActiveIndex]);

        // El simulador nuevo nace con los valores de fabrica: hay que
        // volver a aplicar dificultad termica y limite de tiempo acelerado.
        // Con el mundo de la sesion ya reemplazado, el perfil sale del de la
        // partida y el siguiente guardado no lo degrada.
        ApplySettings();

        if (carriedWarpIndex is int warpIndex)
        {
            _fleet?.Warp.SetIndex(warpIndex);
        }

        if (worldChanged)
        {
            // La foto de F4 estaba expresada en el mundo que se deja: revertir a
            // ella devolveria la nave al suelo de otro planeta. El ancla pasa a
            // ser el instante cargado, que es el unico punto de este vuelo que
            // la sesion conoce.
            _revert.BeginFlight(_sim);
        }
    }

    /// <summary>
    /// Aplica una partida cargada por la misma puerta que <c>F9</c> y devuelve
    /// que partes de la sesion no quedaron enganchadas a ella.
    ///
    /// Existe para el autotest de escena (item 593, hallazgo C3): ni
    /// <see cref="HandleSaveOutcome"/> ni <see cref="ApplyLoadedFlight"/> tenian
    /// llamador de prueba, asi que un reemplazo a medias -el renderer con la
    /// flota vieja, el HUD apuntando al vuelo anterior- dejaba la escena en
    /// verde. Devuelve <c>null</c> cuando la sesion quedo completa.
    /// </summary>
    internal string? ApplyLoadedSaveAndCheck(LoadedSave loaded)
    {
        System.ArgumentNullException.ThrowIfNull(loaded);
        System.ArgumentNullException.ThrowIfNull(loaded.Vessels);
        System.ArgumentNullException.ThrowIfNull(_hud);
        System.ArgumentNullException.ThrowIfNull(_renderer);

        HandleSaveOutcome(loaded, ok: true, message: "Partida cargada (prueba).");

        FlightSimulator expected = loaded.Vessels[loaded.ActiveIndex];
        var fallas = new System.Collections.Generic.List<string>();

        if (!ReferenceEquals(_sim, expected))
        {
            fallas.Add("vuelo_activo");
        }

        if (!ReferenceEquals(_hud.Sim, expected))
        {
            fallas.Add("hud");
        }

        if (!ReferenceEquals(_renderer.Sim, expected))
        {
            fallas.Add("renderer");
        }

        if (_fleet is null)
        {
            fallas.Add("flota_nula");
        }
        else
        {
            if (_fleet.Vessels.Count != loaded.Vessels.Count)
            {
                fallas.Add("flota_cantidad");
            }

            if (!ReferenceEquals(_renderer.Fleet, _fleet.Vessels))
            {
                fallas.Add("renderer_flota");
            }

            // El perfil de vuelo es lo que ApplySettings reaplica: si se saltea,
            // la partida cargada queda con la dificultad de la sesion y el
            // siguiente guardado la escribe. El mundo del archivo es el que manda.
            double expectedHeat = GameFlow.Settings.HeatMultiplierFor(loaded.World.Difficulty);
            if (System.Math.Abs(_fleet.Difficulty.HeatMultiplier - expectedHeat) > 1e-9)
            {
                fallas.Add("perfil");
            }

            if (_fleet.Sandbox != loaded.World.Sandbox)
            {
                fallas.Add("sandbox");
            }
        }

        if (!ReferenceEquals(_system, loaded.SolarSystem))
        {
            fallas.Add("sistema");
        }

        if (_world != loaded.World)
        {
            fallas.Add("mundo");
        }

        return fallas.Count == 0 ? null : string.Join(",", fallas);
    }

    /// <summary>
    /// Naves que la sesión tiene ahora: lo que el autotest de <c>F9</c> compara
    /// con el archivo después de aplicar la partida.
    /// </summary>
    internal int SessionFleetCount => _fleet?.Vessels.Count ?? -1;
}
