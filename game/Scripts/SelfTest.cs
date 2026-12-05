using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Verificacion del juego real desde la linea de comandos, sin ventana.
///
/// No reemplaza a las pruebas del nucleo: comprueba lo que aquellas no pueden,
/// que la capa Godot arranque, construya una nave y la lleve a orbita usando el
/// mismo simulador que ve el jugador.
/// </summary>
public static partial class SelfTest
{
    private static bool _switchingScene;

    /// <summary>
    /// Evita que <see cref="Menu._Ready"/> vuelva a redirigir la escena cuando
    /// <c>--fps-instrument</c> mide <c>menu</c> o <c>editor</c>.
    /// </summary>
    internal static bool SuppressTryRunForFps { get; set; }

    /// <summary>
    /// Ejecuta el autotest si la linea de comandos lo pide.
    /// Devuelve true si lo corrio (en cuyo caso el llamador debe terminar).
    /// </summary>
    public static bool TryRun()
    {
        if (HasFlag("--c21-instrument"))
        {
            return Main.StartC21Instrument();
        }

        if (SuppressTryRunForFps)
        {
            return false;
        }
        if (HasFlag("--escombros-proyeccion-test"))
        {
            bool ok = RunDebrisProjectionAudit();
            if (Engine.GetMainLoop() is SceneTree scene)
                scene.Quit(ok ? 0 : 1);
            return true;
        }
        if (HasFlag("--mapa-ejecutar-nodo-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartMapNodeExecutionAudit();
            return false;
        }
        if (HasFlag("--mapa-editar-nodo-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartMapNodeEditorAudit();
            return false;
        }
        if (HasFlag("--cabina-paracaidas-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartParachuteCabinAudit();
            return false;
        }
        if (HasFlag("--mision-lunar-raton-auditoria"))
        {
            if (!TryPrepareMissionAudit())
                return true;
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartMissionMouseEntryAudit();
            return false;
        }
        if (HasFlag("--mision-lunar-completa-raton-test"))
        {
            if (!TryPrepareMissionAudit())
                return true;
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartMissionMouseRoundTrip();
            return false;
        }
        if (HasFlag("--mision-lunar-integral-test"))
        {
            if (!TryPrepareMissionAudit())
                return true;
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
                return true;
            Main.StartMissionAudit();
            return false;
        }
        if (HasFlag("--catalogo-planetas-estaticos-test"))
            return StartStaticPlanetCatalog();
        if (HasFlag("--gigantes-estaticos-test"))
            return EnsureScene("res://Diagnostics/GiantPlanetAudit.tscn", static scene => scene is GiantPlanetAudit);
        if (HasFlag("--saturno-anillos-estaticos-test"))
            return EnsureScene("res://Diagnostics/SaturnRingAudit.tscn", static scene => scene is SaturnRingAudit);
        if (HasFlag("--saturn-orbit-contrast-test"))
            return EnsureScene("res://Diagnostics/SaturnOrbitContrastAudit.tscn",
                static scene => scene is SaturnOrbitContrastAudit);
        if (HasFlag("--map-sun-combined-test"))
        {
            return StartMapSunCombinedTest();
        }
        if (HasFlag("--map-sun-test"))
        {
            return StartMapSunTest();
        }
        if (HasFlag("--map-planet-volume-backport-test"))
        {
            return StartMapPlanetVolumeBackport();
        }

        if (HasFlag("--editor-test") || HasFlag("--editor-pieza-arte-test"))
        {
            return EnsureScene("res://Scenes/Editor.tscn", static scene => scene is Editor);
        }

        if (HasFlag("--hub-test"))
        {
            return EnsureScene("res://Scenes/Hub.tscn", static scene => scene is Hub);
        }

        // El clic con Alt solo se puede medir con la escena de vuelo ya armada
        // (renderer, HUD y flota), asi que esta rama no corta el arranque: la
        // prueba queda diferida y corre despues de _Ready. Necesita que se
        // lance res://Scenes/Main.tscn; ver SelfTest.Click.cs.
        if (HasFlag("--click-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            Main.StartClickSelfTest();
            return false;
        }

        if (HasFlag("--autotest"))
        {
            Quit(RunFlightTest());
            return true;
        }

        if (HasFlag("--node-test"))
        {
            Quit(RunNodeTest());
            return true;
        }

        if (HasFlag("--band-test"))
        {
            Quit(RunBandTest());
            return true;
        }

        if (HasFlag("--transfer-test"))
        {
            Quit(RunTransferTest());
            return true;
        }

        if (HasFlag("--burn-test"))
        {
            Quit(RunBurnTest());
            return true;
        }

        if (HasFlag("--abort-test"))
        {
            Quit(RunAbortTest());
            return true;
        }

        if (HasFlag("--eva-test"))
        {
            Quit(RunEvaTest());
            return true;
        }

        if (HasFlag("--moon-test"))
        {
            Quit(RunMoonTest());
            return true;
        }

        if (HasFlag("--system-test"))
        {
            Quit(RunSystemTest());
            return true;
        }

        if (HasFlag("--mixed-test"))
        {
            Quit(RunMixedTest());
            return true;
        }

        if (HasFlag("--design-test"))
        {
            Quit(RunDesignTest());
            return true;
        }

        if (HasFlag("--career-test"))
        {
            Quit(RunCareerTest());
            return true;
        }

        if (HasFlag("--main-compact-map-test") || HasFlag("--map-flight-controls-test") || HasFlag("--manual-flight-staging-test"))
        {
            return EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main);
        }

        if (HasFlag("--hud-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            // La medicion en pixeles del item 612 necesita cuadros dibujados: la
            // captura del centro de camara no existe en el mismo cuadro en que se
            // arma el HUD. Se difiere despues de _Ready, como la de color.
            StartHudSelfTest();
            return false;
        }

        if (HasFlag("--fps-instrument"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            // Mide tiempos entre cuadros de una ventana real: necesita el juego
            // dibujado y el bucle de cuadros andando, asi que se difiere despues
            // de _Ready como el clic y el color. Ver SelfTest.Fps.cs.
            Main.StartFpsInstrument();
            return false;
        }

        if (HasFlag("--base-test"))
        {
            Quit(RunBaseTest());
            return true;
        }

        if (HasFlag("--save-test"))
        {
            Quit(RunSaveTest());
            return true;
        }

        if (HasFlag("--f9-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            // La partida cargada se aplica a la escena real -renderer, HUD,
            // flota y ancla de F4-, y eso necesita el arbol ya armado: se
            // difiere despues de _Ready como el clic. Ver SelfTest.Save.cs.
            StartLoadApplySelfTest();
            return false;
        }

        if (HasFlag("--fleet-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            // La prueba de flota incluye una navegacion real del mapa: necesita
            // un cuadro dibujado, asi que se difiere despues de _Ready como la
            // del clic. Ver SelfTest.Fleet.cs.
            StartFleetSelfTest();
            return false;
        }

        if (HasFlag("--color-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            // El color por pieza se comprueba sobre un cuadro real del renderer:
            // necesita un dibujo del motor, asi que se difiere despues de _Ready
            // como la prueba de flota. Ver SelfTest.Color.cs.
            StartColorSelfTest();
            return false;
        }

        if (HasFlag("--revert-test"))
        {
            Quit(RunRevertTest());
            return true;
        }

        if (HasFlag("--perf-test"))
        {
            Quit(RunPerformanceTest());
            return true;
        }

        if (HasFlag("--mar-test"))
        {
            Quit(RunWaterOrderTest());
            return true;
        }

        if (HasFlag("--world-test"))
        {
            Quit(RunWorldTest());
            return true;
        }

        if (HasFlag("--teleport-test"))
        {
            Quit(RunTeleportSurfaceTest());
            return true;
        }

        if (HasFlag("--pause-test"))
        {
            Quit(RunPauseTest());
            return true;
        }

        // Cierre de los huecos de instrumentacion de C22-B. Las tres necesitan
        // la vista de vuelo armada y el bucle de _Process corriendo, asi que se
        // difieren despues de _Ready como el clic y el F9. Ver SelfTest.C22.cs.
        if (HasFlag("--c22-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            Main.StartC22SelfTest();
            return false;
        }

        if (HasFlag("--c22-drop-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            Main.StartC22DropSelfTest();
            return false;
        }

        if (HasFlag("--c22-reopen-test"))
        {
            if (EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main))
            {
                return true;
            }

            Main.StartC22ReopenSelfTest();
            return false;
        }

        return false;
    }

    /// <summary>
    /// Cuando el binario exportado arranca desde la escena principal sin override
    /// de ruta en CLI (deshabilitado en plantillas release), cambia a la escena
    /// esperada antes de despachar el autotest. En Editor/Hub la propia escena
    /// lee su bandera al entrar; devuelve false si ya estamos en ella.
    /// </summary>
    private static bool EnsureScene(string scenePath, System.Func<Node?, bool> isTarget)
    {
        if (Engine.GetMainLoop() is not SceneTree tree || isTarget(tree.CurrentScene))
        {
            _switchingScene = false;
            return false;
        }

        if (_switchingScene)
        {
            return true;
        }

        _switchingScene = true;
        DeferredChangeScene(tree, scenePath);
        return true;
    }

    private static async void DeferredChangeScene(SceneTree tree, string scenePath)
    {
        try
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var err = tree.ChangeSceneToFile(scenePath);
            if (err != Error.Ok)
            {
                GD.Print($"SELFTEST ERR EnsureScene {scenePath}: {err}");
                tree.Quit(1);
            }
        }
        finally
        {
            _switchingScene = false;
        }
    }

    /// <summary>
    /// Angulo de un punto de tierra firme del cuerpo, para las pruebas que
    /// necesitan despegar desde suelo seco.
    /// </summary>
    private static double DryAngle(SolarSystem system, CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;

            if (!system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        return 0.0;
    }

    /// <summary>Busca una bandera en los argumentos del motor y en los del usuario.</summary>
    public static bool HasFlag(string flag)
        => System.Array.IndexOf(OS.GetCmdlineArgs(), flag) >= 0
           || System.Array.IndexOf(OS.GetCmdlineUserArgs(), flag) >= 0;

    /// <summary>Sale del bucle principal con el codigo indicado.</summary>
    public static void Quit(int code)
    {
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            tree.Quit(code);
        }
    }
}
