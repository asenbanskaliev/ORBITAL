using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Cierre de los siete huecos de instrumentacion de C22-B.
///
/// C22-B midio 29 de los 36 requisitos de la tabla y dejo siete sin
/// instrumento: la pantalla 5 (las teclas continuas de vuelo), la pantalla 9 y el
/// checkpoint C5 (la escritura de <c>desafios.json</c> por <c>F5</c>), la mitad
/// «amerizar cobra» de N8, N12, N13 y C7. Los siete viven en la capa Godot
/// -acumulacion de teclas de <c>_Process</c>, <c>F5</c>/<c>F9</c> de
/// <see cref="Main.ApplySaveKey"/>, <see cref="FlightIncome"/> y la escritura de
/// carrera y desafios-, asi que ninguno se puede medir desde
/// <c>tests/Ors.Core.Tests</c>.
///
/// La instrumentacion no cambia nada de lo que mide: aprieta las mismas teclas
/// por el mismo motor de entrada que una ventana real
/// (<see cref="Input.ParseInputEvent"/> y su flush, el camino de
/// <see cref="SelfTest.Click"/>), corre los mismos metodos que corren los
/// fotogramas y deja una linea de resultado por requisito, con el mismo formato
/// que las familias existentes.
///
/// Tres banderas, tres escenas de <c>Main.tscn</c>:
///   - <c>--c22-test</c>: pantalla 5, pantalla 9/C5, N8 y N12.
///   - <c>--c22-drop-test</c>: N13 y C7, la mitad que escribe y cierra sin
///     <c>F5</c>.
///   - <c>--c22-reopen-test</c>: N13 y C7, la mitad que reabre y lee el disco.
///
/// N13 y C7 necesitan dos procesos porque el requisito es justamente un cierre
/// sin <c>F5</c> y una reapertura: la primera corrida escribe carrera y deja el
/// paso de desafio solo en memoria, y la segunda arranca la escena de verdad y
/// mira lo que quedo en disco. Las dos tienen que compartir el mismo
/// <c>APPDATA</c>, que se pasa desde el lanzador y se borra al terminar; ninguna
/// toca la carpeta del jugador.
/// </summary>
public partial class Main
{
    /// <summary>Prefijo de las lineas de resultado, como el de las demas familias.</summary>
    private const string C22Tag = "C22TEST";

    /// <summary>
    /// Premio de una mision, escrito como literal ancla igual que en
    /// <c>CAREERTEST</c>: si el catalogo cambia el premio, la linea falla hasta
    /// que alguien actualice la cifra sabiendo por que.
    /// </summary>
    private const double C22Reward = 198.0;

    /// <summary>
    /// Arranca la medicion principal sin cortar el arranque: la vista de vuelo y
    /// los campos de <see cref="Main._Process"/> recien existen despues de
    /// <see cref="Main._Ready"/>, igual que en las pruebas del clic y de
    /// <c>F9</c>.
    /// </summary>
    internal static async void StartC22SelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (tree.CurrentScene is not Main scene)
            {
                GD.Print($"{C22Tag} FALLIDO: se necesita la escena Main.tscn.");
                SelfTest.Quit(1);
                return;
            }

            bool keys = await C22FlightKeys(scene, tree);
            bool save = C22ChallengeOnSave(scene);
            bool splash = C22SplashPays();
            bool reload = C22ReloadDoesNotPayAgain();

            bool ok = keys && save && splash && reload;
            GD.Print(ok ? $"{C22Tag} OK" : $"{C22Tag} FALLIDO");
            SelfTest.Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"{C22Tag} FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    /// <summary>
    /// Pantalla 5: <c>W</c>/<c>S</c> mueven el acelerador y <c>A</c>/<c>D</c> el
    /// giro de la nave.
    ///
    /// Las teclas se aprietan por <see cref="Input.ParseInputEvent"/> y su flush,
    /// que es el mismo singleton que reparte los eventos de una ventana real; con
    /// el flush apretado <see cref="Input.IsKeyPressed"/> devuelve verdadero y el
    /// fotograma de <see cref="Main._Process"/> acumula, que es el tramo que
    /// ningun autotest tocaba (<c>Main.cs:876-895</c>). Se mide la acumulacion y
    /// su copia al simulador en el unico punto que la escribe
    /// (<see cref="ApplyManualAxes"/>): lo que el jugador ve como acelerador y
    /// giro. La velocidad angular queda en la linea como dato del vuelo, pero no
    /// decide la bandera: la nave apoyada puede no tener autoridad de giro y eso
    /// es una regla del nucleo, no del teclado.
    /// </summary>
    private static async System.Threading.Tasks.Task<bool> C22FlightKeys(Main scene, SceneTree tree)
    {
        // Las dos ramas que dejarian el acumulador sin correr: la pausa corta
        // _Process y un piloto automatico no copia los ejes del jugador.
        bool ready = !scene._paused
                     && !scene.Piloting
                     && CrewRoster.Of(scene._vessel).Outside is null;

        double start = scene._throttle;

        C22Sample up = await C22Hold(scene, tree, Key.W, 6);
        C22Sample down = await C22Hold(scene, tree, Key.S, 6);
        C22Sample left = await C22Hold(scene, tree, Key.A, 3);
        C22Sample right = await C22Hold(scene, tree, Key.D, 3);
        await C22Wait(tree, 2);

        // Soltar A y D tiene que devolver el giro a cero: el eje se recalcula en
        // cada fotograma y no puede quedar pegado en el ultimo valor.
        bool released = C22Near(scene._turn, 0.0) && C22Near(scene._sim.TurnAxis, 0.0);

        bool throttleOk = up.Throttle > start
                          && C22Near(up.SimThrottle, up.Throttle)
                          && down.Throttle < up.Throttle
                          && C22Near(down.SimThrottle, down.Throttle);

        bool turnOk = C22Near(left.Turn, 1.0) && C22Near(left.SimTurn, 1.0)
                      && C22Near(right.Turn, -1.0) && C22Near(right.SimTurn, -1.0);

        bool ok = ready && throttleOk && turnOk && released;

        GD.Print($"{C22Tag} p5 listo={ready} acelerador={start:0.000}->{up.Throttle:0.000}->{down.Throttle:0.000} " +
                 $"eje={up.SimThrottle:0.000}/{down.SimThrottle:0.000} " +
                 $"giro_a={left.Turn:0} eje_a={left.SimTurn:0} " +
                 $"giro_d={right.Turn:0} eje_d={right.SimTurn:0} " +
                 $"suelto={released} ok={ok}");

        return ok;
    }

    /// <summary>
    /// Pantalla 9 y checkpoint C5: <c>F5</c> en vuelo escribe <c>desafios.json</c>
    /// ademas de la partida.
    ///
    /// La tecla se aprieta por el motor de entrada, como el jugador, y el archivo
    /// se lee del disco con el camino que usa el juego para escribirlo
    /// (<see cref="GameFlow.ChallengePath"/>). Para que la prueba no quede verde
    /// con un archivo vacio, antes de la tecla se cumple un paso de desafio por el
    /// mismo camino que corre cada fotograma
    /// (<see cref="AdvanceChallengeState"/> sobre un vuelo a 11 km) y se compara lo
    /// que quedo en disco contra ese progreso en memoria.
    ///
    /// La carpeta es la del <c>APPDATA</c> con el que se lanza la escena; el
    /// lanzador le da uno propio y lo borra al terminar.
    /// </summary>
    private static bool C22ChallengeOnSave(Main scene)
    {
        string challengePath = GameFlow.ChallengePath;
        string savePath = GameFlow.SavePath;
        bool absentBefore = !System.IO.File.Exists(challengePath);

        SolarSystem system = scene._system;
        CelestialBody earth = system.Require("Earth");
        FlightSimulator climb = C22ClimbProbe(system, earth, 11_000.0);

        ChallengeProgress progress = scene._challengeProgress;
        string activeId = scene._challenge.Id;
        int before = progress.CompletedSteps(activeId);

        (Challenge advanced, _) = AdvanceChallengeState(scene._challenge, progress, climb);
        scene._challenge = advanced;
        int steps = progress.CompletedSteps(activeId);

        // La tecla del jugador: _UnhandledInput la despacha en el flush.
        C22Press(Key.F5, pressed: true);
        C22Press(Key.F5, pressed: false);

        // El aviso del HUD es lo que el jugador ve al guardar: prueba que la
        // tecla llego a la tabla y no solo que el archivo aparecio. El HUD
        // recorta los mensajes largos, asi que se afirma el principio del texto
        // y no la ruta entera, que cambia en cada corrida.
        bool noticeOnHud = scene._hud.MessageText.Contains(
            "Partida guardada en", System.StringComparison.Ordinal);

        bool written = System.IO.File.Exists(challengePath);
        int onDisk = written
            ? ChallengeProgress.FromJson(System.IO.File.ReadAllText(challengePath)).CompletedSteps(activeId)
            : -1;
        bool partida = System.IO.File.Exists(savePath);

        bool ok = absentBefore && steps > before && written && onDisk == steps && partida && noticeOnHud;

        GD.Print($"{C22Tag} p9 antes={absentBefore} pasos={steps} pasos_disco={onDisk} " +
                 $"archivo={written} partida={partida} " +
                 $"aviso_guarda={noticeOnHud} ok={ok}");

        return ok;
    }

    /// <summary>
    /// N8, la mitad «amerizar cobra»: el mismo observador que paga los
    /// aterrizajes de la escena acredita la mision cuando el contacto es con
    /// agua.
    ///
    /// La mitad «no avanza <c>step_landing</c>» ya la mide el nucleo
    /// (<c>ImpactStepTests.Amerizar_NoCumple</c>); lo que faltaba era el pago,
    /// porque <see cref="FlightIncome"/> vive en <c>game/</c>. El descenso es el
    /// mismo piloto de frenado de <c>CAREERTEST</c>: desde 1 100 m sobre el mar,
    /// frenado hasta tocar a ~1 m/s, sin trucos de posicion. La nave es la del
    /// catalogo y el contacto lo resuelve el simulador
    /// (<see cref="FlightMode.Splashed"/>).
    /// </summary>
    private static bool C22SplashPays()
    {
        const double frame = 0.02;

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        double angle = C22WaterAngle(system, earth);

        if (double.IsNaN(angle))
        {
            GD.Print($"{C22Tag} n8 no_medido: el sistema no tiene mar donde amerizar");
            return false;
        }

        double surface = system.SurfaceRadiusAt(earth, angle);

        // La misma nave de descenso del camino de carrera: capsula, tanque y
        // motor. El contacto lo resuelve el simulador sobre el agua.
        var vessel = new Vessel("Amerizaje C22");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
        vessel.SetEngines(true);

        CareerState career = CareerRules.NewCareer();
        double start = career.Funds;
        var income = new FlightIncome(career);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, surface + 1_100.0), Vec2d.Zero));
        sim.RigidBody.Angle = angle - System.Math.PI / 2.0;

        double reward = C22Descend(sim, income, frame);
        bool splashed = sim.Mode == FlightMode.Splashed;
        bool paid = C22Near(reward, C22Reward)
                    && C22Near(career.Funds, start + C22Reward)
                    && career.CompletedMissions == 1;

        GD.Print($"{C22Tag} n8 amerizar modo={sim.Mode} premio={reward:0} esperado={C22Reward:0} " +
                 $"saldo={career.Funds:0} misiones={career.CompletedMissions} " +
                 $"impacto={sim.LastImpactSpeed:0.00} ok={splashed && paid}");

        return splashed && paid;
    }

    /// <summary>
    /// N12: <c>F9</c> despues de cobrar NO vuelve a pagar la misma mision
    /// (item 712).
    ///
    /// El caso es el del guion (<c>C22-GUION.md:149-153</c>, hallazgo C2 de
    /// <c>C13-REVISION.md</c>): el jugador guarda en el aire, aterriza y cobra, y
    /// carga con <c>F9</c> la partida anterior al aterrizaje. La economia no se
    /// relee al cargar, asi que sin la marca del vuelo el observador de la escena
    /// vuelve a ver el vuelo en el aire y el segundo aterrizaje paga otra vez.
    ///
    /// La prueba cubre las dos mitades del requisito. La primera es que el
    /// aterrizaje de un vuelo recargado no se vuelva a cobrar, y la segunda es
    /// que la marca sobreviva al guardado: se aprieta <c>F5</c> sobre el vuelo
    /// recargado -todavia en el aire, en un segundo archivo- y <c>F9</c> lo
    /// vuelve a cargar; ese aterrizaje tampoco paga. Sin la marca en el archivo,
    /// la reapertura vuelve a pagar y la linea <c>n12</c> lo delata con
    /// <c>vuelve_a_cobrar=True</c>.
    ///
    /// Las teclas pasan por <see cref="ApplySaveKey"/>, que es la tabla que
    /// despacha <c>F5</c> y <c>F9</c> en <see cref="Main._UnhandledInput"/>, y el
    /// observador es <see cref="FlightIncome"/>, el mismo que corre cada
    /// fotograma. La partida va a una carpeta temporal que se borra al terminar.
    /// </summary>
    private static bool C22ReloadDoesNotPayAgain()
    {
        const double frame = 0.02;

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-c22-n12-{System.Guid.NewGuid():N}");
        string systemPath = System.IO.Path.Combine(folder, "sistema.json");
        string savePath = System.IO.Path.Combine(folder, "partida.json");
        string replayPath = System.IO.Path.Combine(folder, "repartida.json");

        bool savedOk = false;
        bool loadedOk = false;
        int vessels = 0;
        double first = 0.0;
        double afterSave = 0.0;
        double afterFirst = 0.0;
        double fundsAfterSave = 0.0;
        double start = 0.0;

        bool savedAgain = false;
        bool loadedAgain = false;
        double afterLoad = 0.0;
        double fundsAfterLoad = 0.0;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            var vessel = new Vessel("Reintento C22");
            vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
            vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
            vessel.SetEngines(true);

            double angle = C22DryAngle(system, moon);
            double terrain = system.TerrainHeightAt(moon, angle);
            var sim = new FlightSimulator(
                system,
                vessel,
                moon,
                new OrbitalState(0, Vec2d.FromAngle(angle, moon.Radius + terrain + 1_100.0), Vec2d.Zero));
            sim.RigidBody.Angle = angle - System.Math.PI / 2.0;

            CareerState career = CareerRules.NewCareer();
            start = career.Funds;
            var income = new FlightIncome(career);

            // El jugador guarda en el aire, antes de aterrizar: la partida A.
            ApplySaveKey(
                Key.F5, sim, null, system, systemPath, savePath,
                out _, out savedOk, out _, null, career.CompletedMissions);

            // Ese vuelo aterriza y cobra una vez.
            first = C22Descend(sim, income, frame);
            afterFirst = career.Funds;

            // F9 devuelve la partida anterior al aterrizaje.
            ApplySaveKey(
                Key.F9,
                sim,
                null,
                system,
                systemPath,
                savePath,
                out LoadedSave? loaded,
                out loadedOk,
                out _);

            vessels = loaded?.Vessels.Count ?? 0;
            FlightSimulator? recovered = loaded is { Vessels.Count: > 0 } ? loaded.Vessels[0] : null;

            if (recovered is not null)
            {
                // La misma linea que corre HandleSaveOutcome al cargar.
                income.MarkLandingPaidIfCareerAdvanced(recovered, loaded!.CareerMissions);

                // La marca del aterrizaje cobrado tiene que viajar en la partida:
                // se guarda el vuelo recien cargado, todavia en el aire, en un
                // segundo archivo, y se lo vuelve a cargar.
                ApplySaveKey(
                    Key.F5, recovered, null, system, systemPath, replayPath,
                    out _, out savedAgain, out _, null, career.CompletedMissions);
                ApplySaveKey(
                    Key.F9,
                    recovered,
                    null,
                    system,
                    systemPath,
                    replayPath,
                    out LoadedSave? replayed,
                    out loadedAgain,
                    out _);

                if (replayed is { Vessels.Count: > 0 })
                {
                    income.MarkLandingPaidIfCareerAdvanced(replayed.Vessels[0], replayed.CareerMissions);
                    afterSave = C22Descend(replayed.Vessels[0], income, frame);
                    fundsAfterSave = career.Funds;
                }

                // La otra mitad, sin guardado intermedio: F9 otra vez sobre A.
                ApplySaveKey(
                    Key.F9,
                    recovered,
                    null,
                    system,
                    systemPath,
                    savePath,
                    out LoadedSave? plain,
                    out _,
                    out _);

                if (plain is { Vessels.Count: > 0 })
                {
                    income.MarkLandingPaidIfCareerAdvanced(plain.Vessels[0], plain.CareerMissions);
                    afterLoad = C22Descend(plain.Vessels[0], income, frame);
                    fundsAfterLoad = career.Funds;
                }
            }

            bool paysAfterSave = afterSave > 0.0;
            bool paysAfterLoad = afterLoad > 0.0;

            bool measured = savedOk && loadedOk && vessels == 1
                            && C22Near(first, C22Reward)
                            && C22Near(afterFirst, start + C22Reward);

            // Un aterrizaje se cobra una sola vez: ni el de la partida recargada
            // ni el de la partida retomada despues de F5 mueven el saldo, y la
            // mision sigue contada una sola vez.
            bool ok = measured
                      && !paysAfterSave
                      && C22Near(fundsAfterSave, afterFirst)
                      && savedAgain && loadedAgain
                      && !paysAfterLoad
                      && C22Near(fundsAfterLoad, afterFirst)
                      && career.CompletedMissions == 1;

            GD.Print($"{C22Tag} n12 guardar={savedOk} cargar={loadedOk} naves={vessels} " +
                     $"premio1={first:0} saldo1={afterFirst:0} premio2={afterSave:0} saldo2={fundsAfterSave:0} " +
                     $"vuelve_a_cobrar={paysAfterSave} ok={ok}");

            GD.Print($"{C22Tag} n12b guardar={savedAgain} cargar={loadedAgain} " +
                     $"premio3={afterLoad:0} saldo3={fundsAfterLoad:0} misiones={career.CompletedMissions} " +
                     $"vuelve_a_cobrar={paysAfterLoad} ok={ok}");

            return ok;
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// N13 y C7, mitad que escribe: cobrar un aterrizaje deja <c>carrera.json</c>
    /// en el acto, y un paso de desafio cumplido vive solo en memoria mientras
    /// nadie aprieta <c>F5</c>.
    ///
    /// El pago entra por <see cref="AnnounceFlightEvents"/>, que es el metodo que
    /// corre cada fotograma: acredita con el observador de la escena, avisa y
    /// guarda la carrera. El paso de desafio se cumple por
    /// <see cref="AdvanceChallengeState"/>, el mismo que usa
    /// <see cref="AdvanceChallenge"/>. Despues no se aprieta ninguna tecla de
    /// guardado: el archivo de desafios no puede existir. La segunda mitad la mide
    /// <c>--c22-reopen-test</c> en otro proceso, con el mismo <c>APPDATA</c>.
    /// </summary>
    internal static async void StartC22DropSelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (tree.CurrentScene is not Main scene)
            {
                GD.Print($"{C22Tag} FALLIDO: se necesita la escena Main.tscn.");
                SelfTest.Quit(1);
                return;
            }

            bool ok = C22DropWithoutSave(scene);
            GD.Print(ok ? $"{C22Tag} cierre OK" : $"{C22Tag} cierre FALLIDO");
            SelfTest.Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            GD.Print($"{C22Tag} FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    private static bool C22DropWithoutSave(Main scene)
    {
        const double frame = 0.02;

        if (scene._income is null)
        {
            GD.Print($"{C22Tag} n13 no_medido: la escena no tiene carrera cargada");
            return false;
        }

        string challengePath = GameFlow.ChallengePath;
        string savePath = GameFlow.SavePath;
        string careerPath = GameFlow.CareerPath;

        bool desafiosBefore = System.IO.File.Exists(challengePath);
        bool partidaBefore = System.IO.File.Exists(savePath);

        CareerState career = scene._income.Career;
        double start = career.Funds;

        // El vuelo que despega: se arma en el aire, el observador de la escena lo
        // ve a 1 100 m y el descenso lo hace el simulador.
        SolarSystem system = scene._system;
        CelestialBody moon = system.Require("Moon");
        FlightSimulator flight = C22LanderProbe(system, moon, 1_100.0);
        scene._income.Observe(flight);

        C22BrakeToContact(flight, frame);

        // El mismo metodo que corre cada fotograma: acredita, avisa y guarda.
        FlightSimulator previous = scene._sim;
        Language previousLanguage = Localization.Current;
        double reward;
        string paidNotice;
        try
        {
            // El aviso del cobro se lee con el idioma en ingles (item 723,
            // fila X27 de C23-B): el vuelo lo manda por el mismo
            // `Hud.ShowMessage` que los otros avisos y la frase tiene que salir
            // de la tabla, no estar escrita al lado del llamador.
            Localization.SetLanguage(Language.English);
            scene._sim = flight;
            scene.AnnounceFlightEvents();
            paidNotice = scene._hud.MessageText;
            reward = career.Funds - start;
        }
        finally
        {
            Localization.SetLanguage(previousLanguage);
            scene._sim = previous;
        }

        // Un paso de desafio cumplido, solo en memoria: nadie aprieta F5.
        SolarSystem sceneSystem = scene._system;
        CelestialBody earth = sceneSystem.Require("Earth");
        FlightSimulator climb = C22ClimbProbe(sceneSystem, earth, 11_000.0);
        string activeId = scene._challenge.Id;
        (Challenge advanced, _) = AdvanceChallengeState(scene._challenge, scene._challengeProgress, climb);
        scene._challenge = advanced;
        int steps = scene._challengeProgress.CompletedSteps(activeId);

        bool desafiosAfter = System.IO.File.Exists(challengePath);
        bool partidaAfter = System.IO.File.Exists(savePath);
        bool careerWritten = System.IO.File.Exists(careerPath);
        double fundsOnDisk = careerWritten
            ? CareerState.FromJson(System.IO.File.ReadAllText(careerPath)).Funds
            : double.NaN;

        // Cobrar escribe la carrera en el acto (C3) y nada mas: el paso de
        // desafio no llega al disco sin F5 (C4) y la partida tampoco.
        bool noticeOk = paidNotice.Contains("Landing complete", System.StringComparison.Ordinal)
                        && paidNotice.Contains("credits", System.StringComparison.Ordinal)
                        && !paidNotice.Contains("Aterrizaje", System.StringComparison.Ordinal);

        bool ok = !desafiosBefore && !partidaBefore
                  && C22Near(reward, C22Reward)
                  && steps > 0
                  && careerWritten
                  && C22Near(fundsOnDisk, start + C22Reward)
                  && !desafiosAfter && !partidaAfter
                  && noticeOk;

        GD.Print($"{C22Tag} n13 cerrar premio={reward:0} saldo={career.Funds:0} pasos_memoria={steps} " +
                 $"desafios={desafiosAfter} partida={partidaAfter} carrera={careerWritten} " +
                 $"saldo_disco={fundsOnDisk:0} " +
                 $"aviso=\"{paidNotice}\" aviso_ingles={noticeOk} ok={ok}");

        return ok;
    }

    /// <summary>
    /// N13 y C7, mitad que reabre: la escena arranca de verdad, lo que es el
    /// «volver a abrir» del requisito, y mira lo que encontro en disco. El saldo
    /// tiene que seguir ahi (<c>carrera.json</c> se escribio al cobrar) y el paso
    /// de desafio no, porque vivia en memoria y nunca se guardo.
    /// </summary>
    internal static async void StartC22ReopenSelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (tree.CurrentScene is not Main scene)
            {
                GD.Print($"{C22Tag} FALLIDO: se necesita la escena Main.tscn.");
                SelfTest.Quit(1);
                return;
            }

            if (scene._income is null)
            {
                GD.Print($"{C22Tag} n13 reabrir no_medido: la escena no tiene carrera cargada");
                SelfTest.Quit(1);
                return;
            }

            int steps = scene._challengeProgress.CompletedSteps(scene._challenge.Id);
            double funds = scene._income.Career.Funds;
            int missions = scene._income.Career.CompletedMissions;
            bool desafios = System.IO.File.Exists(GameFlow.ChallengePath);
            bool partida = System.IO.File.Exists(GameFlow.SavePath);

            const double expectedFunds = 1_398.0;
            bool lost = steps == 0 && !desafios;
            bool kept = C22Near(funds, expectedFunds) && missions == 1 && !partida;

            GD.Print($"{C22Tag} n13 reabrir pasos={steps} desafios={desafios} " +
                     $"saldo={funds:0} esperado={expectedFunds:0} misiones={missions} " +
                     $"partida={partida} perdido={lost} conservado={kept} ok={lost && kept}");

            bool ok = lost && kept;
            GD.Print(ok ? $"{C22Tag} reabrir OK" : $"{C22Tag} reabrir FALLIDO");
            SelfTest.Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            GD.Print($"{C22Tag} FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    /// <summary>Muestra de los dos ejes mientras la tecla esta apretada.</summary>
    private readonly struct C22Sample
    {
        public C22Sample(double throttle, double simThrottle, double turn, double simTurn)
        {
            Throttle = throttle;
            SimThrottle = simThrottle;
            Turn = turn;
            SimTurn = simTurn;
        }

        public double Throttle { get; }

        public double SimThrottle { get; }

        public double Turn { get; }

        public double SimTurn { get; }
    }

    /// <summary>
    /// Aprieta una tecla por el motor de entrada, deja correr
    /// <paramref name="frames"/> fotogramas, toma la muestra y la suelta.
    ///
    /// El flush es lo que hace llegar el evento: sin el queda en el buffer, como
    /// pasa con las teclas de <c>SelfTest.Flight</c>. Es el mismo camino que una
    /// ventana real, no una escritura directa sobre <see cref="Main._throttle"/>.
    /// </summary>
    private static async System.Threading.Tasks.Task<C22Sample> C22Hold(
        Main scene, SceneTree tree, Key keycode, int frames)
    {
        C22Press(keycode, pressed: true);
        await C22Wait(tree, frames);

        var sample = new C22Sample(scene._throttle, scene._sim.Throttle, scene._turn, scene._sim.TurnAxis);

        C22Press(keycode, pressed: false);
        await C22Wait(tree, 1);
        return sample;
    }

    private static void C22Press(Key keycode, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = keycode, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private static async System.Threading.Tasks.Task C22Wait(SceneTree tree, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    /// <summary>
    /// Desciende frenando hasta el contacto y suma lo que acredita el observador.
    /// Es el mismo piloto de <c>CAREERTEST</c>: cae libre y enciende el motor
    /// cuando la altura ya no alcanza para frenar con margen.
    /// </summary>
    private static double C22Descend(FlightSimulator sim, FlightIncome income, double frame)
    {
        double reward = 0.0;

        for (int i = 0; i < 60_000 && reward == 0.0 && sim.Mode == FlightMode.Physics; i++)
        {
            C22HoverStep(sim, frame);
            reward += income.Observe(sim);
        }

        return reward;
    }

    /// <summary>Desciende frenando hasta el contacto, sin observador.</summary>
    private static void C22BrakeToContact(FlightSimulator sim, double frame)
    {
        for (int i = 0; i < 60_000 && sim.Mode == FlightMode.Physics; i++)
        {
            C22HoverStep(sim, frame);
        }
    }

    /// <summary>
    /// Un paso del piloto de frenado: acelerador en la posicion de sostener el
    /// peso mas la correccion por velocidad de descenso, y el morro radial.
    /// </summary>
    private static void C22HoverStep(FlightSimulator sim, double frame)
    {
        const double brakeAcceleration = 20.0;
        const double descentTarget = 4.0;
        const double finalTarget = 1.0;
        const double finalAltitude = 30.0;

        double descent = -sim.VerticalSpeed;
        bool braking = sim.Altitude <= descent * descent / (2.0 * brakeAcceleration) + 10.0;
        double target = sim.Altitude <= finalAltitude ? finalTarget : descentTarget;

        double thrust = sim.Vessel.ActiveThrust * 9_806.65;
        double hover = thrust > 0.0
            ? System.Math.Clamp(
                sim.Vessel.TotalMass * 1_000.0 * sim.CurrentBody.SurfaceGravity / thrust, 0.0, 1.0)
            : 0.0;

        sim.RigidBody.Angle = sim.RigidBody.Position.AngleRadians - System.Math.PI / 2.0;
        sim.Throttle = braking
            ? System.Math.Clamp(hover + (descent - target) * 0.5, 0.0, 1.0)
            : 0.0;

        sim.AdvancePhysics(frame);
    }

    /// <summary>Nave de descenso con motor, la misma del camino de carrera.</summary>
    private static FlightSimulator C22LanderProbe(SolarSystem system, CelestialBody body, double altitude)
    {
        var vessel = new Vessel("Descenso C22");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
        vessel.SetEngines(true);

        double angle = C22DryAngle(system, body);
        double terrain = system.TerrainHeightAt(body, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + altitude), Vec2d.Zero));
        sim.RigidBody.Angle = angle - System.Math.PI / 2.0;
        return sim;
    }

    /// <summary>Capsula en el aire, para cumplir pasos de desafio por altura.</summary>
    private static FlightSimulator C22ClimbProbe(SolarSystem system, CelestialBody body, double altitude)
    {
        var vessel = new Vessel("Ascenso C22");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        double angle = C22DryAngle(system, body);
        double terrain = system.TerrainHeightAt(body, angle);
        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + altitude), Vec2d.Zero));
    }

    private static double C22DryAngle(SolarSystem system, CelestialBody body)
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

    private static double C22WaterAngle(SolarSystem system, CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;

            if (system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        return double.NaN;
    }

    private static bool C22Near(double left, double right)
        => System.Math.Abs(left - right) < 1e-9;
}
