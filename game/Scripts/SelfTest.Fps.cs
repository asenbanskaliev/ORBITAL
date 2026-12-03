using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Telemetry;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Instrumento de FPS de ventana real (item 728, ampliado con escenarios C20.md:8).
///
/// <c>C20-B</c> quedo <c>NO_MEDIDO</c> porque el repositorio no tenia captura de
/// fotograma: <c>--perf-test</c> mide bucles del nucleo en microsegundos y corre
/// <c>--headless</c>, y el <c>--print-fps</c> del motor tampoco es una medicion
/// (imprime la tasa de un bucle, no la de un juego dibujado). Esta escena mide lo
/// que faltaba: el tiempo entre cuadros de una ventana real, con el juego
/// andando en cada escenario relevante (<c>vuelo</c>, <c>lanzamiento</c>,
/// <c>mapa</c>, <c>warp</c>, <c>flota</c>, <c>menu</c>, <c>editor</c>).
///
/// Cuenta con reloj de pared -<see cref="Time.GetTicksUsec"/>- y no con el
/// <c>delta</c> del motor, que respeta la escala de tiempo: una pausa o un
/// <c>Engine.TimeScale</c> distinto de uno cambiarian los FPS sin cambiar los
/// cuadros. El calculo -media, peor cuadro y percentil- vive en el nucleo
/// (<see cref="FrameTimeCounter"/>) y se prueba con intervalos conocidos en
/// <c>tests/Ors.Core.Tests/ContadorDeCuadrosTests.cs</c>; aca solo se acumula y
/// se imprime.
///
/// <b>Sin vsync.</b> Mientras el identificador esta activo se pide
/// <see cref="DisplayServer.VSyncMode.Disabled"/> y se restituye el modo anterior
/// pase lo que pase, en el <c>finally</c>. Con el identificador ausente esta
/// rama no corre: el juego arranca con la configuracion de siempre. Se consulta
/// el modo informado por Godot despues de solicitarlo y al terminar la ventana;
/// esta consulta no acredita que el controlador no fuerce sincronizacion. Si
/// alguno de los dos modos consultados no es Disabled, no se califica la ventana.
///
/// <b>Guardas.</b> Sin ventana -<c>--headless</c>- no se mide y la linea dice
/// <c>NO_MEDIDO</c> con codigo de salida 2 (distinto del 1 de una falla).
///
/// Uso:
/// <c>Godot ... --path game res://Scenes/Main.tscn -- --fps-instrument [--fps-escenario=vuelo|lanzamiento|mapa|warp|flota|menu|editor] [--fps-ventana-s=10]</c>.
/// </summary>
public partial class Main
{
    /// <summary>Prefijo de la linea de resultado, como el de las demas familias.</summary>
    private const string FpsTag = "FPSTEST";

    /// <summary>
    /// Tiempo que se descarta al principio: importacion del catalogo, compilacion
    /// de shaders y primer dibujo.
    /// </summary>
    private const double FpsWarmupSeconds = 2.0;

    /// <summary>Duracion por defecto de la ventana medida, despues del calentamiento.</summary>
    private const double FpsDefaultWindowSeconds = 10.0;

    /// <summary>Piso minimo para que la ventana cuente como medicion.</summary>
    private const double FpsMinimumWindowSeconds = 1.0;

    /// <summary>Percentil de cola publicado en la linea.</summary>
    private const double FpsPercentile = 99.0;

    /// <summary>
    /// Arranca la medicion sin cortar el arranque: la escena de vuelo se arma en
    /// <see cref="_Ready"/> y el bucle de cuadros empieza despues.
    /// </summary>
    internal static async void StartFpsInstrument()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        string scenario = ParseFpsArg("--fps-escenario=", "vuelo").ToLowerInvariant();
        bool proveWarp = scenario == "warp" && SelfTest.HasFlag("--fps-warp-witness");
        double windowSeconds = ParseFpsDoubleArg("--fps-ventana-s=", FpsDefaultWindowSeconds);

        if (!IsSupportedFpsScenario(scenario))
        {
            GD.Print($"{FpsTag} FALLIDO: escenario desconocido '{scenario}'.");
            SelfTest.Quit(1);
            return;
        }

        // Fuera de una ventana no hay fotograma que medir. Se informa antes de
        // tocar DisplayServer: la rama sin ventana no cambia nada del motor.
        if (DisplayServer.GetName() == "headless")
        {
            GD.Print($"{FpsTag} NO_MEDIDO escenario={scenario} motivo=\"sin ventana: DisplayServer=headless\" " +
                     $"ventana_objetivo_s={G(windowSeconds)} calentamiento_s={G(FpsWarmupSeconds)} " +
                     $"percentil={G(FpsPercentile, "0")} cuadros=0 ventana_s=0.000");
            SelfTest.Quit(2);
            return;
        }

        DisplayServer.VSyncMode before = DisplayServer.WindowGetVsyncMode();
        bool vsyncRequested = false;
        string? tempDataDir = null;
        Main? flightScene = null;
        string fleetParts = "";
        FpsWarpProbe? warpProbe = null;

        try
        {
            // La escena tiene que estar armada antes de contar cuadros.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (scenario is "menu" or "editor")
            {
                if (scenario == "editor")
                {
                    tempDataDir = System.IO.Path.Combine(
                        System.IO.Path.GetTempPath(), $"ors-fps-{System.Guid.NewGuid():N}");
                    System.IO.Directory.CreateDirectory(tempDataDir);
                    GameFlow.UseUserDataDir(tempDataDir);
                    System.IO.File.WriteAllText(
                        GameFlow.DesignPath,
                        VesselDesignStore.ToJson(BuildRepresentativeCatalogVessel()));
                }

                SelfTest.SuppressTryRunForFps = true;
                string scenePath = scenario == "menu" ? "res://Scenes/Menu.tscn" : "res://Scenes/Editor.tscn";
                Error err = tree.ChangeSceneToFile(scenePath);
                if (err != Error.Ok)
                {
                    GD.Print($"{FpsTag} FALLIDO: no se pudo cambiar a {scenePath} ({err}).");
                    SelfTest.Quit(1);
                    return;
                }

                // Esperar a que la escena destino complete su _Ready y un cuadro de dibujo.
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            else
            {
                if (tree.CurrentScene is not Main mainScene)
                {
                    GD.Print($"{FpsTag} FALLIDO: se necesita res://Scenes/Main.tscn para el escenario '{scenario}'.");
                    SelfTest.Quit(1);
                    return;
                }

                bool teleported = ConfigureMainScenario(mainScene, scenario);
                if (proveWarp)
                {
                    warpProbe = new FpsWarpProbe(mainScene, teleported);
                }
                flightScene = mainScene;
                if (scenario == "flota")
                {
                    fleetParts = FpsFleetParts(mainScene);
                }
            }

            // Solo con el identificador activo se pide quitar el sincronismo;
            // el modo anterior se guarda para restituirlo en el finally.
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            vsyncRequested = true;
            DisplayServer.VSyncMode effective = DisplayServer.WindowGetVsyncMode();

            var counter = new FrameTimeCounter(FpsWarmupSeconds);
            ulong previous = Time.GetTicksUsec();

            while (counter.WindowSeconds < windowSeconds)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

                ulong now = Time.GetTicksUsec();
                double interval = (now - previous) / 1_000_000.0;
                double windowBefore = counter.WindowSeconds;
                counter.Add(interval);
                previous = now;
                warpProbe?.Sample(interval, counter.WindowSeconds > windowBefore);
            }

            FrameStats stats = counter.Report(FpsPercentile, FpsMinimumWindowSeconds);
            Vector2I screen = DisplayServer.WindowGetSize();
            DisplayServer.VSyncMode effectiveEnd = DisplayServer.WindowGetVsyncMode();
            if (scenario == "flota")
            {
                fleetParts = $" piezas_flota_inicio={fleetParts} piezas_flota_fin={FpsFleetParts(flightScene!)}";
            }

            if (effective != DisplayServer.VSyncMode.Disabled ||
                effectiveEnd != DisplayServer.VSyncMode.Disabled)
            {
                GD.Print($"{FpsTag} NO_MEDIDO escenario={scenario} motivo=\"vsync consultado no desactivado\" " +
                         $"ventana_s={G(stats.WindowSeconds)} cuadros={stats.Frames} " +
                         $"ventana_objetivo_s={G(windowSeconds)} calentamiento_s={G(FpsWarmupSeconds)} " +
                         $"percentil={G(stats.Percentile, "0")} pantalla={screen.X}x{screen.Y} " +
                         $"vsync_antes={Mode(before)} vsync_solicitado=disabled " +
                         $"vsync_consultado={Mode(effective)} vsync_consultado_fin={Mode(effectiveEnd)}{fleetParts}");
                SelfTest.Quit(2);
                return;
            }

            if (!stats.Measured)
            {
                GD.Print($"{FpsTag} NO_MEDIDO escenario={scenario} motivo=\"{stats.Why}\" " +
                         $"ventana_s={G(stats.WindowSeconds)} cuadros={stats.Frames} " +
                         $"ventana_objetivo_s={G(windowSeconds)} calentamiento_s={G(FpsWarmupSeconds)} " +
                         $"percentil={G(stats.Percentile, "0")} pantalla={screen.X}x{screen.Y} " +
                         $"vsync_antes={Mode(before)} vsync_solicitado=disabled " +
                         $"vsync_consultado={Mode(effective)} vsync_consultado_fin={Mode(effectiveEnd)}{fleetParts}");
                SelfTest.Quit(2);
                return;
            }

            string warpProof = "";
            if (warpProbe is not null)
            {
                if (!warpProbe.TryReport(stats.Frames, stats.WindowSeconds, out warpProof))
                {
                    GD.Print($"{FpsTag} NO_MEDIDO escenario=warp motivo=\"warp no acreditado\"{warpProof}");
                    SelfTest.Quit(2);
                    return;
                }
            }

            GD.Print($"{FpsTag} escenario={scenario} fps_medios={G(stats.MeanFps)} fps_minimo={G(stats.MinFps)} " +
                     $"fps_p99={G(stats.PercentileFps)} percentil={G(stats.Percentile, "0")} " +
                     $"ventana_s={G(stats.WindowSeconds)} cuadros={stats.Frames} " +
                     $"ventana_objetivo_s={G(windowSeconds)} calentamiento_s={G(FpsWarmupSeconds)} " +
                     $"pantalla={screen.X}x{screen.Y} vsync_antes={Mode(before)} " +
                     $"vsync_solicitado=disabled vsync_consultado={Mode(effective)} " +
                     $"vsync_consultado_fin={Mode(effectiveEnd)}{fleetParts}{warpProof} ok=True");
            SelfTest.Quit(0);
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"{FpsTag} FALLIDO: escenario={scenario} excepcion {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
        finally
        {
            SelfTest.SuppressTryRunForFps = false;

            if (tempDataDir is not null)
            {
                GameFlow.ResetUserDataDir();
                try
                {
                    if (System.IO.Directory.Exists(tempDataDir))
                    {
                        System.IO.Directory.Delete(tempDataDir, recursive: true);
                    }
                }
                catch
                {
                }
            }

            if (vsyncRequested)
            {
                DisplayServer.WindowSetVsyncMode(before);
            }
        }
    }

    private static bool IsSupportedFpsScenario(string scenario)
        => scenario is "vuelo" or "lanzamiento" or "mapa" or "warp" or "flota" or "menu" or "editor";

    private static bool ConfigureMainScenario(Main scene, string scenario)
    {
        switch (scenario)
        {
            case "vuelo":
                return true;

            case "lanzamiento":
                scene._vessel.SetEngines(true);
                scene._throttle = 1.0;
                scene._sim.Throttle = 1.0;
                return true;

            case "mapa":
                scene._renderer.SystemView = false;
                scene._renderer.MapMode = true;
                return true;

            case "warp":
                bool teleported = scene.TeleportToOrbit();
                scene.Warp.SetIndex(System.Math.Min(2, scene.Warp.MaxIndex));
                scene._renderer.MapMode = true;
                return teleported;

            case "flota":
                if (scene._fleet is null)
                {
                    throw new System.InvalidOperationException("No hay flota para el escenario FPS.");
                }

                scene._fleet.Clear();
                CelestialBody earth = scene._system.Require("Earth");
                for (int i = 0; i < 3; i++)
                {
                    double alt = 160_000.0 + i * 90_000.0;
                    double angle = i * 1.1;
                    Vec2d pos = Vec2d.FromAngle(angle, earth.Radius + alt);
                    double speed = earth.CircularVelocityAt(earth.Radius + alt);
                    Vec2d vel = Vec2d.FromAngle(angle + System.Math.PI * 0.5, speed);
                    var vessel = BuildRepresentativeCatalogVessel();
                    vessel.Name = $"Flota {i + 1}";
                    scene._fleet.Add(vessel, earth, new OrbitalState(0, pos, vel));
                }
                scene._renderer.Fleet = scene._fleet.Vessels;
                scene.ActivateFlight(scene._fleet.Active!);
                scene.ApplySettings();
                scene._renderer.SystemView = false;
                scene._renderer.MapMode = true;
                return true;
        }

        return false;
    }

    // Only the explicit warp witness uses this. Not present in Main._Process or
    // ordinary play; within the benchmark it samples the state without per-frame
    // allocations or I/O. Measurements belong to this instrumented build.
    private sealed class FpsWarpProbe
    {
        private readonly Main _scene;
        private readonly FlightSimulator _sim;
        private readonly CelestialBody _body;
        private readonly bool _teleported;
        private readonly bool _started;
        private readonly int _index;
        private readonly double _factor;
        private readonly double _altitudeStart;
        private readonly double _floor;
        private double _previousSimTime;
        private bool _previousState;
        private bool _windowStarted;
        private FpsWarpWindowEvidence _evidence;

        public FpsWarpProbe(Main scene, bool teleported)
        {
            _scene = scene;
            _sim = scene._sim;
            _body = _sim.CurrentBody;
            _teleported = teleported;
            _index = System.Math.Min(2, scene.Warp.MaxIndex);
            _factor = scene.Warp.SpeedAt(_index);
            _altitudeStart = _sim.AltitudeAboveSeaLevel;
            _floor = _body.Radius + (_body.Atmosphere?.Height ?? 0.0);
            _started = teleported && _factor > 1.0 && _sim.InOrbit;
            _previousSimTime = _sim.Time;
            _previousState = HasExpectedState();
        }

        public void Sample(double interval, bool inWindow)
        {
            bool expectedState = HasExpectedState();
            if (!inWindow)
            {
                _previousSimTime = _sim.Time;
                _previousState = expectedState;
                return;
            }

            if (!_windowStarted)
            {
                _evidence = new FpsWarpWindowEvidence(_started, _previousSimTime);
                _windowStarted = true;
            }

            _evidence.Observe(interval, _sim.Time, _previousState && expectedState);
            _previousState = expectedState;
        }

        private bool HasExpectedState()
        {
            var effective = _sim.Warp;
            return System.Object.ReferenceEquals(_sim, _scene._sim) &&
                System.Object.ReferenceEquals(_body, _sim.CurrentBody) &&
                !_scene._paused && _scene._renderer.MapMode && !_scene._renderer.SystemView &&
                _scene.Warp.Index == _index && effective.Index == _index && effective.Speed == _factor &&
                FpsWarpWindowEvidence.ClosedOrbitAbove(_sim.RigidBody.Position, _sim.RigidBody.Velocity, _body.Mass, _floor);
        }

        public bool TryReport(int frames, double seconds, out string proof)
        {
            proof = $" warp_version=1 warp_teleportado={_teleported} warp_cuerpo={_body.CodeName}" +
                    $" warp_indice_solicitado={_index} warp_factor_solicitado={G(_factor)}" +
                    $" warp_indice_efectivo={_sim.Warp.Index} warp_factor_efectivo={G(_sim.Warp.Speed)}" +
                    $" warp_muestras={_evidence.Samples} warp_validas={_evidence.ValidSamples}" +
                    $" warp_s={G(_evidence.WindowSeconds)} warp_tsim_s={G(_evidence.SimulatedSeconds)}" +
                    $" warp_alt_inicio_m={G(_altitudeStart)} warp_alt_fin_m={G(_sim.AltitudeAboveSeaLevel)}";
            return _evidence.Sustained(frames, seconds, _sim.InOrbit);
        }
    }

    private static string FpsFleetParts(Main scene)
    {
        var fleet = scene._fleet;
        if (fleet is null || fleet.Vessels.Count != 3 ||
            !System.Object.ReferenceEquals(fleet.Active, scene._sim))
        {
            throw new System.InvalidOperationException("El escenario FPS requiere tres naves y una nave activa.");
        }

        string counts = "";
        foreach (FlightSimulator sim in fleet.Vessels)
        {
            int attached = 0;
            foreach (PartInstance part in sim.Vessel.Parts)
            {
                if (part.Attached)
                {
                    attached++;
                }
            }

            if (sim.Vessel.Parts.Count != 30 || attached != 30)
            {
                throw new System.InvalidOperationException(
                    $"El escenario FPS requiere 30 piezas unidas por nave: piezas={sim.Vessel.Parts.Count} unidas={attached}.");
            }

            counts += counts.Length == 0 ? attached.ToString() : $",{attached}";
        }

        return counts;
    }

    /// <summary>
    /// Construye una nave representativa de 30 piezas del catalogo para medir el
    /// editor y la flota multi-nave sin depender de archivos en disco.
    /// </summary>
    private static Vessel BuildRepresentativeCatalogVessel()
    {
        var vessel = new Vessel("Representativa 30");
        int y = 0;
        foreach (PartDefinition def in PartCatalog.All)
        {
            vessel.AddPart(def, 0, y);
            y -= 2;
        }

        return vessel;
    }

    private static string ParseFpsArg(string prefix, string fallback)
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                return arg.Substring(prefix.Length);
            }
        }

        foreach (string arg in OS.GetCmdlineArgs())
        {
            if (arg.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                return arg.Substring(prefix.Length);
            }
        }

        return fallback;
    }

    private static double ParseFpsDoubleArg(string prefix, double fallback)
    {
        string raw = ParseFpsArg(prefix, string.Empty);
        return double.TryParse(
                   raw,
                   System.Globalization.NumberStyles.Float,
                   System.Globalization.CultureInfo.InvariantCulture,
                   out double parsed)
               && parsed > 0
            ? parsed
            : fallback;
    }

    /// <summary>Nombre del modo de sincronismo, en minusculas y sin depender del idioma.</summary>
    private static string Mode(DisplayServer.VSyncMode mode) => mode.ToString().ToLowerInvariant();

    /// <summary>
    /// Numero con punto decimal y sin depender del idioma de la maquina, para que
    /// la linea se pueda parsear con un split y un parse invariante.
    /// </summary>
    private static string G(double value, string format = "0.000")
        => value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
}
