using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Carga de una partida guardada cuando la esfera de influencia del cuerpo
    /// declarado ya no contiene a la nave.
    ///
    /// La esfera de un cuerpo sale de su distancia y de las masas, asi que
    /// cambia cuando cambia el sistema. Un archivo guardado con la esfera
    /// anterior deja la nave declarada en un cuerpo que ya no la contiene; al
    /// cargar sin corregir, la nave vuela alrededor de un cuerpo cuya esfera no
    /// la incluye. La carga sube por la jerarquia hasta el ancestro que si la
    /// contiene y reexpresa el estado en su marco (el cableado del 278, en el
    /// nucleo).
    ///
    /// Este autotest recorre el mismo servicio que arranca la escena
    /// (<c>Main.cs</c>, <see cref="SaveGameService.LoadFile"/>) sobre un archivo
    /// real en disco. El caso vigente fija que una partida corriente vuelve con
    /// su cuerpo; el caso roto escribe el archivo con una posicion fuera de la
    /// esfera del cuerpo declarado y exige que la carga la reancles al
    /// ancestro. Si el reanclaje desaparece, el segundo caso conserva el cuerpo
    /// declarado y la invariante "el cuerpo actual contiene la nave" falla.
    ///
    /// El tercer caso es el atajo del jugador: guarda con <c>F5</c> y carga con
    /// <c>F9</c> por la misma tabla que despacha <c>_UnhandledInput</c>
    /// (<see cref="Main.ApplySaveKey"/>), y entre las dos teclas el vuelo gasta
    /// combustible, cambia de orbita y separa una etapa. Si la tecla de carga
    /// desaparece, el vuelo se queda con el estado que cambio y no con el
    /// guardado. El cuarto caso fija la otra mitad de la tabla: una tecla ajena
    /// no se reclama y <c>F9</c> sin archivo avisa en vez de crear una partida.
    ///
    /// El quinto caso es el archivo de flota danado: el jugador pulsa <c>F9</c>
    /// sobre un archivo que la tabla no puede leer. El nucleo lo rechaza con
    /// <see cref="FleetSaveException"/>, y esa excepcion no puede salir de
    /// <c>_UnhandledInput</c> dejando la partida a medias: la tabla la captura,
    /// devuelve el motivo y no entrega naves. Sin naves cargadas la escena no
    /// tiene nada que reemplazar, asi que el vuelo en curso sigue con su tiempo,
    /// su combustible y su etapa.
    ///
    /// El ultimo caso es la puerta de escritura (item 591): dos guardados de
    /// <c>F5</c> sobre el mismo archivo tienen que dejar la version anterior en
    /// el respaldo, y el formato —individual o sobre de flota— lo decide el
    /// nucleo por la misma tabla que usa el jugador.
    ///
    /// Despues de la puerta va la lectura del respaldo (item 626): un archivo
    /// vivo corrupto con un <c>.bak</c> sano tiene que abrirse con la version
    /// anterior, avisar al jugador y conservar el roto.
    ///
    /// El ultimo caso lleva ese respaldo hasta la pantalla (item 630): el aviso
    /// que el HUD imprime, el mundo con sus cuerpos y los tutoriales tienen que
    /// salir del respaldo, y el mismo arranque sobre un archivo sano no puede
    /// avisar nada.
    ///
    /// Los archivos van a carpetas temporales propias que se borran al
    /// terminar; no se pisa la partida del jugador
    /// (<see cref="GameFlow.SavePath"/>).
    /// </summary>
    private static int RunSaveTest()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var earth = system.Require("Earth");

        // Nave minima valida: el mismo armado que usan los autotests de vuelo.
        var vessel = new Vessel("Carga");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);

        // Dentro de la esfera de la Luna, con velocidad lateral: el estado
        // guardado tiene posicion y velocidad no triviales.
        const double frameVelocity = 700.0;
        Vec2d savedPosition = Vec2d.FromAngle(0.0, moon.SphereOfInfluence * 0.5);
        var savedVelocity = new Vec2d(0, frameVelocity);
        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(0, savedPosition, savedVelocity));

        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-savetest-{System.Guid.NewGuid():N}",
            "partida.json");

        double savedTime = sim.Time;
        FlightSimulator control;
        FlightSimulator loaded;
        Vec2d broken;

        try
        {
            // 1. Archivo vigente: la nave esta dentro de la esfera de la Luna y
            //    el servicio que usa la escena al arrancar la devuelve igual.
            SaveGameService.Save(sim, path);
            control = SaveGameService.LoadFile(path, system);

            // 2. Romper la esfera del archivo: la misma partida, pero con la
            //    posicion guardada fuera de la esfera de la Luna y hacia la
            //    Tierra. Es una partida valida para su sistema y rota para el
            //    actual, el caso que el reanclaje del 278 corrige al cargar.
            SaveGame saved = SaveGameService.Capture(sim);
            Vec2d towardEarth =
                (earth.SolarSystemPosition(saved.Time) - moon.SolarSystemPosition(saved.Time)).Normalized;
            broken = towardEarth * (moon.SphereOfInfluence * 1.1);
            saved.PositionX = broken.X;
            saved.PositionY = broken.Y;
            System.IO.File.WriteAllText(path, SaveGameService.ToJson(saved));

            loaded = SaveGameService.LoadFile(path, system);
        }
        finally
        {
            string? folder = System.IO.Path.GetDirectoryName(path);
            if (folder is not null && System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        // 1. Control: la esfera vigente no mueve la nave ni le cambia el cuerpo.
        double controlError = (control.RigidBody.Position - savedPosition).Magnitude;
        bool controlBody = control.CurrentBody.CodeName == moon.CodeName;
        bool controlInside = !control.CurrentBody.IsOutsideSphereOfInfluence(control.RigidBody.Position);
        bool controlOk = controlBody && controlInside && controlError < 1e-6;

        GD.Print($"SAVETEST 1 vigente cuerpo={control.CurrentBody.CodeName} " +
                 $"posicion_error={controlError:0.000000} dentro={controlInside} ok={controlOk}");

        // 2. Roto: el archivo declara la Luna con la nave fuera de su esfera; la
        //    carga sube a la Tierra y conserva posicion y velocidad absolutas.
        Vec2d guardadaAbsoluta = moon.SolarSystemPosition(savedTime) + broken;
        Vec2d cargadaAbsoluta = earth.SolarSystemPosition(savedTime) + loaded.RigidBody.Position;
        double positionError = (cargadaAbsoluta - guardadaAbsoluta).Magnitude;

        Vec2d guardadaVelocidad = moon.SolarSystemVelocity(savedTime) + savedVelocity;
        Vec2d cargadaVelocidad = earth.SolarSystemVelocity(savedTime) + loaded.RigidBody.Velocity;
        double velocityError = (cargadaVelocidad - guardadaVelocidad).Magnitude;

        bool archivoRoto = moon.IsOutsideSphereOfInfluence(broken);
        bool loadedBody = loaded.CurrentBody.CodeName == earth.CodeName;
        bool loadedInside = !loaded.CurrentBody.IsOutsideSphereOfInfluence(loaded.RigidBody.Position);
        bool brokenOk = archivoRoto
                        && loadedBody
                        && loadedInside
                        && positionError < 1e-3
                        && velocityError < 1e-6;

        GD.Print($"SAVETEST 2 roto archivo_fuera={archivoRoto} cargado_de={moon.CodeName} " +
                 $"cargado_a={loaded.CurrentBody.CodeName} dentro={loadedInside} " +
                 $"posicion_error={positionError:0.000000} velocidad_error={velocityError:0.000000} ok={brokenOk}");

        // 3. Las teclas del jugador en vuelo: F5 guarda y F9 carga por la misma
        //    tabla que usa _UnhandledInput. Entre las dos el vuelo cambia de
        //    verdad (gasta combustible, se aleja y separa la etapa inferior), asi
        //    que una carga que devolviera el estado que quedo en pantalla en vez
        //    del guardado no pasa.
        var flightVessel = new Vessel("Vuelo");
        flightVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        flightVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        flightVessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        flightVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);

        var flight = new FlightSimulator(
            system,
            flightVessel,
            moon,
            new OrbitalState(0, savedPosition, savedVelocity));

        // La carpeta va fuera del worktree (la del sistema) y se borra abajo: la
        // prueba no pisa la partida del jugador ni deja archivos en el
        // repositorio.
        string flightFolder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-vuelotest-{System.Guid.NewGuid():N}");
        string flightPath = System.IO.Path.Combine(flightFolder, "vuelo.json");
        string emptyPath = System.IO.Path.Combine(flightFolder, "sin-partida.json");
        string damagedPath = System.IO.Path.Combine(flightFolder, "flota-danada.json");
        string hollowPath = System.IO.Path.Combine(flightFolder, "flota-sin-naves.json");
        string tutorialPath = System.IO.Path.Combine(flightFolder, "tutorial.json");

        // Ruta de un sistema propio que no existe: las cargas de esta prueba
        // resuelven el mundo con el de fabrica, sin leer el archivo del jugador.
        string systemPath = System.IO.Path.Combine(flightFolder, "sistema-propio.json");

        bool saveHandled;
        bool saveOk;
        bool loadedHandled;
        bool loadedOk;
        bool otherHandled;
        bool otherOk;
        bool emptyHandled;
        bool emptyOk;
        string saveMessage;
        string loadMessage;
        string otherMessage;
        string emptyMessage;
        Main.LoadedSave? savedNothing;
        Main.LoadedSave? otherLoaded;
        Main.LoadedSave? emptyLoaded;
        Main.LoadedSave? flightLoaded = null;

        bool damagedHandled;
        bool damagedOk;
        string damagedMessage;
        Main.LoadedSave? damagedLoaded;
        bool hollowHandled;
        bool hollowOk;
        string hollowMessage;
        Main.LoadedSave? hollowLoaded;
        double damagedTimeBefore;
        double damagedFuelBefore;
        int damagedStageBefore;
        int damagedPartsBefore;

        bool tutorialSaveHandled;
        bool tutorialSaveOk;
        bool tutorialFirst;
        string tutorialSaveMessage;
        TutorialProgress tutorialReloaded;
        TutorialProgress legacyProgress;

        WorldSettings newGameWorld = WorldSettings.Default;
        WorldSettings continuedWorld = WorldSettings.Default;
        TutorialProgress newGameTutorials = new();
        TutorialProgress continuedTutorials = new();

        double savedFuel;
        double savedFlightTime;
        Vec2d savedFlightPosition;
        int savedStage;
        double burned;
        double moved;
        int stageAfter;
        bool savedFile;
        bool outsideWorktree;
        bool deleted;

        try
        {
            saveHandled = Main.ApplySaveKey(
                Key.F5,
                flight,
                null,
                system,
                systemPath,
                flightPath,
                out savedNothing,
                out saveOk,
                out saveMessage);

            savedFile = System.IO.File.Exists(flightPath);

            string globalRes = ProjectSettings.GlobalizePath("res://");
            string? project = string.IsNullOrWhiteSpace(globalRes)
                ? null
                : System.IO.Path.GetFullPath(globalRes);
            string temp = System.IO.Path.GetFullPath(System.IO.Path.GetTempPath());
            string folder = System.IO.Path.GetFullPath(flightFolder);
            outsideWorktree = folder.StartsWith(temp, System.StringComparison.OrdinalIgnoreCase)
                              && (project is null || !folder.StartsWith(project, System.StringComparison.OrdinalIgnoreCase));

            savedFuel = flight.Vessel.FuelMass;
            savedFlightTime = flight.Time;
            savedFlightPosition = flight.RigidBody.Position;
            savedStage = flight.Vessel.ActiveStageIndex;

            // El vuelo sigue sin la partida guardada: quema combustible, cambia
            // de orbita y separa la etapa inferior. Las tres cosas se afirman
            // abajo, asi que el estado que devuelve F9 no puede ser el mismo por
            // casualidad. El motor se enciende antes porque el consumo masico
            // solo cuenta los motores encendidos de la etapa activa.
            flight.Vessel.SetEngines(true);
            flight.Throttle = 1.0;

            for (int i = 0; i < 50; i++)
            {
                flight.AdvancePhysics(0.02);
            }

            flight.Throttle = 0.0;
            burned = savedFuel - flight.Vessel.FuelMass;

            flight.SetOrbit(200_000.0);
            moved = (flight.RigidBody.Position - savedFlightPosition).Magnitude;

            flight.SeparateStage();
            stageAfter = flight.Vessel.ActiveStageIndex;

            loadedHandled = Main.ApplySaveKey(
                Key.F9,
                flight,
                null,
                system,
                systemPath,
                flightPath,
                out flightLoaded,
                out loadedOk,
                out loadMessage);

            // Una tecla ajena a la tabla no toca nada, y F9 sin archivo avisa con
            // el texto del juego en vez de crear una partida vacia.
            otherHandled = Main.ApplySaveKey(
                Key.Z,
                flight,
                null,
                system,
                systemPath,
                flightPath,
                out otherLoaded,
                out otherOk,
                out otherMessage);

            emptyHandled = Main.ApplySaveKey(
                Key.F9,
                flight,
                null,
                system,
                systemPath,
                emptyPath,
                out emptyLoaded,
                out emptyOk,
                out emptyMessage);

            // 5. Archivo de flota danado: texto que no es JSON y un sobre sin
            //    naves. Los dos los rechaza el nucleo con FleetSaveException, y
            //    la tabla tiene que devolver el motivo en vez de dejar escapar
            //    la excepcion. Se toma la foto del vuelo justo antes para
            //    afirmar que la carga fallida no lo toca.
            System.IO.File.WriteAllText(damagedPath, "{ esto no es una flota");
            System.IO.File.WriteAllText(hollowPath, "{\"Version\":2,\"Vessels\":[]}");

            damagedTimeBefore = flight.Time;
            damagedFuelBefore = flight.Vessel.FuelMass;
            damagedStageBefore = flight.Vessel.ActiveStageIndex;
            damagedPartsBefore = flight.Vessel.Parts.Count;

            damagedHandled = Main.ApplySaveKey(
                Key.F9,
                flight,
                null,
                system,
                systemPath,
                damagedPath,
                out damagedLoaded,
                out damagedOk,
                out damagedMessage);

            hollowHandled = Main.ApplySaveKey(
                Key.F9,
                flight,
                null,
                system,
                systemPath,
                hollowPath,
                out hollowLoaded,
                out hollowOk,
                out hollowMessage);

            // 6. El progreso de tutoriales viaja con la partida: se completa el
            //    tutorial de vuelo, se guarda por la misma tabla que usa el
            //    jugador y se relee del archivo como cumplido. Una partida
            //    escrita sin el bloque arranca en fabrica, que es la
            //    compatibilidad declarada con las partidas viejas.
            var tutorialProgress = new TutorialProgress();
            tutorialFirst = tutorialProgress.Complete(FlightTutorial.TutorialId);

            string legacyPath = System.IO.Path.Combine(flightFolder, "sin-tutorial.json");

            tutorialSaveHandled = Main.ApplySaveKey(
                Key.F5,
                flight,
                null,
                system,
                systemPath,
                tutorialPath,
                out _,
                out tutorialSaveOk,
                out tutorialSaveMessage,
                tutorialProgress);

            tutorialReloaded = SaveGameService.ReadTutorials(
                System.IO.File.ReadAllText(tutorialPath));

            System.IO.File.WriteAllText(
                legacyPath,
                SaveGameService.ToJson(SaveGameService.Capture(flight)));
            legacyProgress = SaveGameService.ReadTutorials(
                System.IO.File.ReadAllText(legacyPath));

            // 7. Arranque: el mundo y el tutorial son de la partida, no de la
            //    instalación. Se deja un archivo con mundo Hard/4242 y el tutorial
            //    de vuelo completado; una partida nueva tiene que arrancar con el
            //    mundo que dictan los ajustes y el tutorial de fábrica, mientras
            //    que continuar sí lee los dos del archivo.
            string startPath = System.IO.Path.Combine(flightFolder, "partida-previa.json");
            WorldSettings savedWorld = new() { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };
            SolarSystem savedSystem = DefaultSolarSystem.Create(savedWorld);
            CelestialBody savedEarth = savedSystem.Require("Earth");
            var previous = new FlightSimulator(
                savedSystem,
                DemoRocket.Build(),
                savedEarth,
                new OrbitalState(0, Vec2d.FromAngle(0.0, savedEarth.Radius + 100.0), Vec2d.Zero));
            var previousTutorials = new TutorialProgress();
            previousTutorials.Complete(FlightTutorial.TutorialId);
            SaveGameService.Save(previous, startPath, previousTutorials);

            var factoryWorld = new WorldSettings
            {
                Difficulty = Difficulty.Normal,
                TerrainSeed = WorldSettings.Default.TerrainSeed,
            };

            newGameWorld = Main.WorldForStart(startPath, wantsSave: false, factoryWorld);
            continuedWorld = Main.WorldForStart(startPath, wantsSave: true, factoryWorld);
            newGameTutorials = GameFlow.TutorialsForStart(startPath, fromSave: false);
            continuedTutorials = GameFlow.TutorialsForStart(startPath, fromSave: true);
        }
        finally
        {
            if (System.IO.Directory.Exists(flightFolder))
            {
                System.IO.Directory.Delete(flightFolder, recursive: true);
            }
        }

        deleted = !System.IO.Directory.Exists(flightFolder) && !System.IO.File.Exists(flightPath);

        FlightSimulator? restoredFlight = loadedOk && flightLoaded is { Vessels.Count: > 0 }
            ? flightLoaded.Vessels[0]
            : null;

        double flightFuelError = restoredFlight is null
            ? double.NaN
            : System.Math.Abs(restoredFlight.Vessel.FuelMass - savedFuel);
        double restoredPositionError = restoredFlight is null
            ? double.NaN
            : (restoredFlight.RigidBody.Position - savedFlightPosition).Magnitude;
        double restoredTimeError = restoredFlight is null
            ? double.NaN
            : System.Math.Abs(restoredFlight.Time - savedFlightTime);
        int restoredStage = restoredFlight?.Vessel.ActiveStageIndex ?? -1;
        bool restoredAttached = restoredFlight is not null && restoredFlight.Vessel.Parts.All(p => p.Attached);

        bool flightOk = saveHandled
                        && saveOk
                        && savedNothing is null
                        && saveMessage == $"Partida guardada en {flightPath}"
                        && savedFile
                        && outsideWorktree
                        && burned > 1e-6
                        && moved > 1000.0
                        && stageAfter == savedStage + 1
                        && loadedHandled
                        && loadedOk
                        && loadMessage == "Partida cargada."
                        && flightFuelError < 1e-9
                        && restoredPositionError < 1e-6
                        && restoredTimeError < 1e-9
                        && restoredStage == savedStage
                        && restoredAttached
                        && deleted;

        GD.Print($"SAVETEST 3 vuelo guardado={saveHandled}/{saveOk} archivo={savedFile} " +
                 $"fuera={outsideWorktree} combustible_gastado={burned:0.000000} t " +
                 $"alejado={moved:0.00} m etapa={savedStage}->{stageAfter} " +
                 $"cargado={loadedHandled}/{loadedOk} combustible_error={flightFuelError:0.000000} t " +
                 $"posicion_error={restoredPositionError:0.000000} m " +
                 $"tiempo_error={restoredTimeError:0.000000} s etapa_cargada={restoredStage} " +
                 $"piezas_pegadas={restoredAttached} borrado={deleted} " +
                 $"aviso_carga=\"{loadMessage}\" ok={flightOk}");

        bool keysOk = !otherHandled
                      && !otherOk
                      && otherLoaded is null
                      && otherMessage.Length == 0
                      && emptyHandled
                      && !emptyOk
                      && emptyLoaded is null
                      && emptyMessage == "Todavia no hay ninguna partida guardada (F5 para guardar).";

        GD.Print($"SAVETEST 4 tabla otra_tecla={otherHandled}/{otherOk} " +
                 $"sin_partida={emptyHandled}/{emptyOk} aviso=\"{emptyMessage}\" ok={keysOk}");

        // 5. El vuelo sigue igual despues de las dos cargas fallidas: el tiempo,
        //    el combustible, la etapa y las piezas son los de la foto tomada
        //    antes. Las naves que devuelve la tabla son nulas, asi que la escena
        //    tampoco tiene nada que reemplazar.
        bool damagedSceneIntact = System.Math.Abs(flight.Time - damagedTimeBefore) < 1e-12
                                  && System.Math.Abs(flight.Vessel.FuelMass - damagedFuelBefore) < 1e-9
                                  && flight.Vessel.ActiveStageIndex == damagedStageBefore
                                  && flight.Vessel.Parts.Count == damagedPartsBefore;

        bool damagedKeysOk = damagedHandled
                             && !damagedOk
                             && damagedLoaded is null
                             && damagedMessage == "No se pudo cargar: La flota guardada no es JSON valido."
                             && hollowHandled
                             && !hollowOk
                             && hollowLoaded is null
                             && hollowMessage == "No se pudo cargar: La flota guardada no tiene naves."
                             && damagedSceneIntact;

        GD.Print($"SAVETEST 5 danado={damagedHandled}/{damagedOk} naves={damagedLoaded?.Vessels.Count.ToString() ?? "nula"} " +
                 $"aviso=\"{damagedMessage}\" sin_naves={hollowHandled}/{hollowOk} " +
                 $"aviso=\"{hollowMessage}\" escena_intacta={damagedSceneIntact} ok={damagedKeysOk}");

        bool tutorialOk = tutorialFirst
                          && tutorialSaveHandled
                          && tutorialSaveOk
                          && tutorialSaveMessage == $"Partida guardada en {tutorialPath}"
                          && tutorialReloaded.IsCompleted(FlightTutorial.TutorialId)
                          && !tutorialReloaded.IsCompleted(BuildTutorial.TutorialId)
                          && legacyProgress.CompletedTutorials.Count == 0;

        GD.Print($"SAVETEST 6 tutorial nuevo={tutorialFirst} guardado={tutorialSaveHandled}/{tutorialSaveOk} " +
                 $"releido={tutorialReloaded.IsCompleted(FlightTutorial.TutorialId)} " +
                 $"sin_bloque={legacyProgress.CompletedTutorials.Count} ok={tutorialOk}");

        bool newGameWorldOk = newGameWorld.Difficulty == Difficulty.Normal
                              && newGameWorld.TerrainSeed == WorldSettings.Default.TerrainSeed;
        bool continuedWorldOk = continuedWorld.Difficulty == Difficulty.Hard
                                && continuedWorld.TerrainSeed == 4242;
        bool newGameTutorialOk = newGameTutorials.CompletedTutorials.Count == 0;
        bool continuedTutorialOk = continuedTutorials.IsCompleted(FlightTutorial.TutorialId);
        bool startOk = newGameWorldOk && continuedWorldOk
                       && newGameTutorialOk && continuedTutorialOk;

        GD.Print($"SAVETEST 7 arranque nueva={newGameWorld.Difficulty}/{newGameWorld.TerrainSeed} " +
                 $"continuar={continuedWorld.Difficulty}/{continuedWorld.TerrainSeed} " +
                 $"tutorial_nueva={newGameTutorials.CompletedTutorials.Count} " +
                 $"tutorial_continuar={continuedTutorials.IsCompleted(FlightTutorial.TutorialId)} " +
                 $"ok={startOk}");

        bool loadWorldOk = RunLoadWorldCase();

        bool sandboxSaveOk = RunSandboxSaveCase();

        bool saveDoorOk = RunSaveDoorCase();

        bool backupRecoveryOk = RunBackupRecoveryCase();

        bool backupStartOk = RunBackupStartCase();

        bool ok = controlOk && brokenOk && flightOk && keysOk && damagedKeysOk && tutorialOk
                  && startOk && loadWorldOk && sandboxSaveOk && saveDoorOk && backupRecoveryOk
                  && backupStartOk;

        GD.Print(ok ? "SAVETEST OK" : "SAVETEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Respaldo y forma del archivo de partida por la puerta del jugador
    /// (item 591, hallazgos C1 y F1 de la revision C13).
    ///
    /// El jugador guarda dos veces con <c>F5</c> sobre el mismo archivo. La
    /// segunda escritura tiene que dejar la version anterior en
    /// <c>partida.json.bak</c>: el hash del respaldo es el del primero de los dos
    /// guardados y el del archivo vivo es otro, asi que el respaldo no es una
    /// copia del archivo que quedo. Antes de esta unidad la escena escribia la
    /// partida sobre la ruta viva: un corte a mitad dejaba el archivo truncado y
    /// sin la version anterior (F1).
    ///
    /// La forma del archivo la decide el nucleo y se ejerce por la misma tabla
    /// que el jugador: una nave escribe una partida individual, una flota de mas
    /// de una escribe el sobre de flota y la frontera es "mas de una" —una flota
    /// de una nave vuelve a ser partida individual—. La escena tenia esa
    /// decision escrita a mano (C1), asi que el formato del archivo que ve el
    /// jugador no lo cubria ninguna prueba.
    ///
    /// Los archivos van a una carpeta temporal propia que se borra al terminar:
    /// la partida del jugador (<see cref="GameFlow.SavePath"/>) no se toca.
    /// </summary>
    private static bool RunSaveDoorCase()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        double radius = earth.Radius + 200_000.0;

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-savepuerta-{System.Guid.NewGuid():N}");
        string path = System.IO.Path.Combine(folder, "partida.json");
        string backup = path + PlayerFile.BackupSuffix;
        string temp = path + PlayerFile.TempSuffix;
        string systemPath = System.IO.Path.Combine(folder, "sistema-propio.json");

        bool firstHandled;
        bool firstWrote;
        bool secondHandled;
        bool secondWrote;
        bool fleetHandled;
        bool fleetWrote;
        bool loneHandled;
        bool loneWrote;
        Main.LoadedSave? firstLoaded;
        Main.LoadedSave? secondLoaded;
        Main.LoadedSave? fleetLoaded;
        Main.LoadedSave? loneLoaded;
        string firstMessage;
        string secondMessage;
        string fleetMessage;
        string loneMessage;

        string firstHash = string.Empty;
        string secondHash = string.Empty;
        string backupHash = string.Empty;
        string envelopeHash = string.Empty;
        bool firstIndividual = false;
        bool backupAfterFirst = false;
        bool backupAfterSecond = false;
        bool secondIndividual = false;
        bool fleetEnvelope = false;
        int fleetCount = 0;
        int fleetVessels = 0;
        bool backupKeepsSecond = false;
        bool loneIndividual = false;
        bool backupIsEnvelope = false;
        int loneCount = 0;
        bool noTemp = false;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            // 1. Primer guardado: una nave sola. No habia archivo anterior, asi
            //    que no puede haber respaldo.
            FlightSimulator single = FleetSim(
                system, earth, "Individual", Vec2d.FromAngle(0.0, radius));

            firstHandled = Main.ApplySaveKey(
                Key.F5, single, null, system, systemPath, path,
                out firstLoaded, out firstWrote, out firstMessage);

            firstIndividual = !Main.IsFleetSave(System.IO.File.ReadAllText(path));
            backupAfterFirst = System.IO.File.Exists(backup);
            firstHash = Sha256OfFile(path);

            // 2. Segundo guardado, otra nave, mismo archivo: el anterior pasa al
            //    respaldo y la ruta viva queda con este.
            FlightSimulator second = FleetSim(
                system, earth, "Individual dos", Vec2d.FromAngle(0.4, radius));

            secondHandled = Main.ApplySaveKey(
                Key.F5, second, null, system, systemPath, path,
                out secondLoaded, out secondWrote, out secondMessage);

            secondHash = Sha256OfFile(path);
            backupAfterSecond = System.IO.File.Exists(backup);
            backupHash = backupAfterSecond ? Sha256OfFile(backup) : "sin-respaldo";
            secondIndividual = !Main.IsFleetSave(System.IO.File.ReadAllText(path));

            // 3. Flota de dos naves por la misma tabla: la decision de formato
            //    del nucleo tiene que escribir el sobre, y el respaldo tiene que
            //    seguir siendo la partida individual anterior.
            var fleet = new VesselFleet(system);
            fleet.Adopt(FleetSim(system, earth, "Flota uno", Vec2d.FromAngle(0.8, radius)));
            fleet.Adopt(FleetSim(system, earth, "Flota dos", Vec2d.FromAngle(1.2, radius)));
            fleetVessels = fleet.Vessels.Count;

            fleetHandled = Main.ApplySaveKey(
                Key.F5, fleet.Vessels[0], fleet, system, systemPath, path,
                out fleetLoaded, out fleetWrote, out fleetMessage);

            envelopeHash = Sha256OfFile(path);
            fleetEnvelope = Main.IsFleetSave(System.IO.File.ReadAllText(path));
            fleetCount = FleetSaveService.LoadFile(path, system).Count;
            backupKeepsSecond = System.IO.File.Exists(backup) && Sha256OfFile(backup) == secondHash;

            // 4. La frontera de la regla: una flota de una sola nave no es un
            //    sobre, se guarda como partida individual.
            var lone = new VesselFleet(system);
            FlightSimulator loneSim = FleetSim(
                system, earth, "Individual tres", Vec2d.FromAngle(1.6, radius));
            lone.Adopt(loneSim);

            loneHandled = Main.ApplySaveKey(
                Key.F5, loneSim, lone, system, systemPath, path,
                out loneLoaded, out loneWrote, out loneMessage);

            loneIndividual = !Main.IsFleetSave(System.IO.File.ReadAllText(path));
            loneCount = lone.Vessels.Count;
            backupIsEnvelope = System.IO.File.Exists(backup)
                               && Main.IsFleetSave(System.IO.File.ReadAllText(backup))
                               && Sha256OfFile(backup) == envelopeHash;

            // 5. Un guardado que termino bien no deja el temporal de la puerta.
            noTemp = !System.IO.File.Exists(temp);
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        bool folderDeleted = !System.IO.Directory.Exists(folder);

        bool firstOk = firstHandled
                       && firstWrote
                       && firstLoaded is null
                       && firstMessage == $"Partida guardada en {path}"
                       && firstIndividual
                       && !backupAfterFirst;

        bool secondOk = secondHandled
                        && secondWrote
                        && secondLoaded is null
                        && secondMessage == $"Partida guardada en {path}"
                        && backupAfterSecond
                        && backupHash == firstHash
                        && secondHash != backupHash
                        && secondIndividual;

        bool fleetOk = fleetHandled
                       && fleetWrote
                       && fleetLoaded is null
                       && fleetMessage == $"Partida guardada en {path}"
                       && fleetEnvelope
                       && fleetVessels == 2
                       && fleetCount == 2
                       && backupKeepsSecond;

        bool loneOk = loneHandled
                      && loneWrote
                      && loneLoaded is null
                      && loneMessage == $"Partida guardada en {path}"
                      && loneCount == 1
                      && loneIndividual
                      && backupIsEnvelope;

        bool ok = firstOk && secondOk && fleetOk && loneOk && noTemp && folderDeleted;

        GD.Print($"SAVETEST 10a respaldo guardados={firstWrote}/{secondWrote} " +
                 $"individual={firstIndividual}/{secondIndividual} " +
                 $"respaldo_tras_primero={backupAfterFirst} respaldo_tras_segundo={backupAfterSecond} " +
                 $"hash_primero={firstHash} hash_respaldo={backupHash} hash_vivo={secondHash} " +
                 $"respaldo_es_el_anterior={backupHash == firstHash} " +
                 $"vivo_distinto={secondHash != backupHash} ok={firstOk && secondOk}");

        GD.Print($"SAVETEST 10b formato sobre={fleetEnvelope} naves={fleetCount}/{fleetVessels} " +
                 $"respaldo_individual={backupKeepsSecond} una_nave={loneIndividual} " +
                 $"respaldo_sobre={backupIsEnvelope} queda_temporal={!noTemp} " +
                 $"borrado={folderDeleted} ok={fleetOk && loneOk && noTemp && folderDeleted}");

        return ok;
    }

    /// <summary>
    /// Respaldo leido: el archivo danado se abre con la version anterior
    /// (item 626).
    ///
    /// La puerta del 591 deja la version anterior en <c>partida.json.bak</c> en
    /// cada guardado, pero hasta el 626 ningun lector abria ese archivo: la
    /// recuperacion era renombrar a mano. El caso escribe dos veces por la misma
    /// puerta que el jugador, rompe el archivo vivo con un texto que no es JSON y
    /// exige que la carga devuelva la version anterior desde el respaldo, que
    /// informe que la uso y que el archivo roto siga en su sitio byte a byte.
    /// Se corre con las dos formas -partida individual y sobre de flota- porque
    /// una partida suelta se abre como flota de una nave.
    ///
    /// La carpeta es temporal y se borra al terminar: la partida del jugador
    /// (<see cref="GameFlow.SavePath"/>) no se toca.
    /// </summary>
    private static bool RunBackupRecoveryCase()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-bak626-{System.Guid.NewGuid():N}");
        string individualPath = System.IO.Path.Combine(folder, "partida.json");
        string fleetPath = System.IO.Path.Combine(folder, "flota.json");

        bool individualOk = false;
        bool fleetOk = false;
        string notice = string.Empty;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            FlightSimulator previous = FleetSim(
                system, earth, "Anterior", Vec2d.FromAngle(0.0, earth.Radius + 100_000.0));
            FlightSimulator current = FleetSim(
                system, earth, "Vigente", Vec2d.FromAngle(0.4, earth.Radius + 200_000.0));

            // 1. Partida individual: el segundo guardado deja el primero en el
            //    respaldo y despues el vivo se rompe.
            SaveSlotService.Save(previous, null, individualPath);
            SaveSlotService.Save(current, null, individualPath);

            string individualBackup = individualPath + PlayerFile.BackupSuffix;
            string individualBackupText = System.IO.File.ReadAllText(individualBackup);
            System.IO.File.WriteAllText(individualPath, "{ archivo corrupto");
            string individualCorruptText = System.IO.File.ReadAllText(individualPath);

            FlightSimulator recovered = SaveGameService.LoadFile(
                individualPath, system, out bool individualFromBackup);

            individualOk = individualFromBackup
                           && recovered.Vessel.Name == "Anterior"
                           && System.IO.File.ReadAllText(individualPath) == individualCorruptText
                           && System.IO.File.ReadAllText(individualBackup) == individualBackupText;

            // 2. Sobre de flota: misma regla por el lector del arranque. El
            //    respaldo de este archivo es la partida individual anterior, y
            //    el lector acepta las dos formas.
            var fleet = new VesselFleet(system);
            fleet.Adopt(previous);
            fleet.Adopt(current);

            SaveSlotService.Save(previous, null, fleetPath);
            SaveSlotService.Save(fleet.Vessels[0], fleet, fleetPath);

            string fleetBackup = fleetPath + PlayerFile.BackupSuffix;
            string fleetBackupText = System.IO.File.ReadAllText(fleetBackup);
            System.IO.File.WriteAllText(fleetPath, "{\"Vessels\": [");
            string fleetCorruptText = System.IO.File.ReadAllText(fleetPath);

            List<FlightSimulator> vessels = FleetSaveService.LoadFile(
                fleetPath, system, out bool fleetFromBackup);

            fleetOk = fleetFromBackup
                      && vessels.Count == 1
                      && vessels[0].Vessel.Name == "Anterior"
                      && System.IO.File.ReadAllText(fleetPath) == fleetCorruptText
                      && System.IO.File.ReadAllText(fleetBackup) == fleetBackupText;

            notice = PlayerFile.BackupNotice(individualPath);
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        bool folderDeleted = !System.IO.Directory.Exists(folder);

        GD.Print($"SAVETEST 10c respaldo individual={individualOk} flota={fleetOk} " +
                 $"borrado={folderDeleted} aviso=\"{notice}\" " +
                 $"ok={individualOk && fleetOk && folderDeleted}");

        return individualOk && fleetOk && folderDeleted;
    }

    /// <summary>
    /// El respaldo llega a la pantalla: aviso, mundo y tutoriales (item 630).
    ///
    /// La lectura del respaldo del 626 vive en el nucleo, pero la escena no la
    /// cableaba: el jugador no veia el aviso y el mundo y los tutoriales del
    /// archivo recuperado caian a fabrica. El caso deja en <c>partida.json.bak</c>
    /// una partida con mundo Dificil/4242 y el tutorial de vuelo cumplido, guarda
    /// encima otra partida distinta y rompe el archivo vivo. Despues mide las tres
    /// cosas por las puertas que usa <see cref="Main._Ready"/>: las naves, el
    /// mundo —con sus cuerpos—, los tutoriales y el texto que imprime el HUD.
    ///
    /// El control es un archivo sano con su propio <c>.bak</c>: ahi no hay aviso
    /// aunque el respaldo exista, y el mundo y los tutoriales son los del archivo
    /// vivo. Sin ese control, un aviso pegado en cada arranque pasaria la prueba
    /// del recuperado.
    ///
    /// La carpeta es temporal y se borra al terminar: la partida del jugador
    /// (<see cref="GameFlow.SavePath"/>) no se toca.
    /// </summary>
    private static bool RunBackupStartCase()
    {
        var backupWorld = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };
        SolarSystem backupSystem = DefaultSolarSystem.Create(backupWorld);
        CelestialBody backupEarth = backupSystem.Require("Earth");

        var healthyWorld = new WorldSettings { Difficulty = Difficulty.Easy, TerrainSeed = 77 };
        SolarSystem healthySystem = DefaultSolarSystem.Create(healthyWorld);
        CelestialBody healthyEarth = healthySystem.Require("Earth");

        var liveWorld = new WorldSettings
        {
            Difficulty = Difficulty.Normal,
            TerrainSeed = WorldSettings.Default.TerrainSeed,
        };
        SolarSystem liveSystem = DefaultSolarSystem.Create(liveWorld);
        CelestialBody liveEarth = liveSystem.Require("Earth");

        var factoryWorld = new WorldSettings
        {
            Difficulty = Difficulty.Normal,
            TerrainSeed = WorldSettings.Default.TerrainSeed,
        };

        var backupTutorials = new TutorialProgress();
        backupTutorials.Complete(FlightTutorial.TutorialId);

        var liveTutorials = new TutorialProgress();
        liveTutorials.Complete(BuildTutorial.TutorialId);

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-bakarranque-{System.Guid.NewGuid():N}");
        string recoveredPath = System.IO.Path.Combine(folder, "partida.json");
        string healthyPath = System.IO.Path.Combine(folder, "sana.json");
        string systemPath = System.IO.Path.Combine(folder, "sistema-propio.json");

        bool fromBackup = false;
        bool healthyFromBackup = false;
        List<FlightSimulator> healthyTwoArg = new();
        int recoveredVessels = 0;
        string recoveredName = string.Empty;
        WorldSettings recoveredWorld = factoryWorld;
        WorldSettings healthyWorldRead = factoryWorld;
        TutorialProgress recoveredTutorials = new();
        TutorialProgress healthyTutorials = new();
        int recoveredBodies = 0;
        double recoveredEarthRadius = 0.0;
        double factoryEarthRadius = DefaultSolarSystem.Create(factoryWorld).Require("Earth").Radius;
        string recoveredHud = string.Empty;
        string healthyHud = string.Empty;
        string notice = string.Empty;
        bool folderDeleted;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            // 1. El respaldo: una partida Dificil/4242 con el tutorial de vuelo
            //    cumplido, escrita por la misma puerta que el jugador y despues
            //    tapada por otra partida, que es lo que la manda a `.bak`.
            FlightSimulator previous = FleetSim(
                backupSystem,
                backupEarth,
                "Respaldo",
                Vec2d.FromAngle(0.0, backupEarth.Radius + 100_000.0));
            SaveSlotService.Save(previous, null, recoveredPath, backupTutorials);

            FlightSimulator current = FleetSim(
                liveSystem,
                liveEarth,
                "Vigente",
                Vec2d.FromAngle(0.4, liveEarth.Radius + 200_000.0));
            SaveSlotService.Save(current, null, recoveredPath, liveTutorials);

            System.IO.File.WriteAllText(recoveredPath, "{ archivo corrupto");

            // 2. Las puertas del arranque sobre el archivo roto: naves, mundo,
            //    tutoriales y aviso tienen que salir del respaldo.
            List<FlightSimulator> recovered = Main.LoadStartVessels(
                recoveredPath, backupSystem, out fromBackup, out _);
            recoveredVessels = recovered.Count;
            recoveredName = recovered.Count > 0 ? recovered[0].Vessel.Name : "sin-naves";
            recoveredWorld = Main.WorldForStart(recoveredPath, wantsSave: true, factoryWorld);
            recoveredTutorials = GameFlow.TutorialsForStart(recoveredPath, fromSave: true);
            notice = Main.BackupNoticeFor(fromBackup, recoveredPath) ?? string.Empty;
            recoveredHud = StartNoticeOnHud(notice);

            SolarSystem recoveredSystem = Main.LoadSolarSystem(systemPath, recoveredWorld, out _);
            recoveredBodies = recoveredSystem.Bodies.Count;
            recoveredEarthRadius = recoveredSystem.Require("Earth").Radius;

            // 3. El control sano: dos guardados dejan `.bak` y el vivo valido. No
            //    hay aviso y el mundo y los tutoriales son los del vivo.
            FlightSimulator healthyPrevious = FleetSim(
                backupSystem,
                backupEarth,
                "Anterior sana",
                Vec2d.FromAngle(0.8, backupEarth.Radius + 300_000.0));
            SaveSlotService.Save(healthyPrevious, null, healthyPath, backupTutorials);

            FlightSimulator healthyCurrent = FleetSim(
                healthySystem,
                healthyEarth,
                "Sana",
                Vec2d.FromAngle(1.2, healthyEarth.Radius + 400_000.0));
            SaveSlotService.Save(healthyCurrent, null, healthyPath, liveTutorials);

            Main.LoadStartVessels(healthyPath, healthySystem, out healthyFromBackup, out _);
            healthyTwoArg = Main.LoadStartVessels(healthyPath, healthySystem);
            healthyWorldRead = Main.WorldForStart(healthyPath, wantsSave: true, factoryWorld);
            healthyTutorials = GameFlow.TutorialsForStart(healthyPath, fromSave: true);
            healthyHud = StartNoticeOnHud(
                Main.BackupNoticeFor(healthyFromBackup, healthyPath));
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        folderDeleted = !System.IO.Directory.Exists(folder);

        bool vesselsOk = fromBackup && recoveredVessels == 1 && recoveredName == "Respaldo";
        bool worldOk = recoveredWorld.Difficulty == Difficulty.Hard
                       && recoveredWorld.TerrainSeed == 4242
                       && recoveredEarthRadius > factoryEarthRadius;
        bool tutorialOk = recoveredTutorials.IsCompleted(FlightTutorial.TutorialId)
                          && !recoveredTutorials.IsCompleted(BuildTutorial.TutorialId);
        bool noticeOk = notice == PlayerFile.BackupNotice(recoveredPath)
                        && recoveredHud == notice;
        bool healthyOk = !healthyFromBackup
                         && healthyHud.Length == 0
                         && healthyWorldRead.Difficulty == Difficulty.Easy
                         && healthyWorldRead.TerrainSeed == 77
                         && healthyTutorials.IsCompleted(BuildTutorial.TutorialId)
                         && !healthyTutorials.IsCompleted(FlightTutorial.TutorialId);

        // Preservación (items 440/467/449): la sobrecarga de dos argumentos que
        // usan la escena del clic y la de flota sigue devolviendo las mismas
        // naves, y los avisos que ya existían conservan su texto y su orden con
        // el del respaldo detrás del fallo de carga.
        bool twoArgOk = healthyTwoArg.Count == 1 && healthyTwoArg[0].Vessel.Name == "Sana";

        string existingNotices = string.Join(
            " ",
            Main.StartNotices("sistema roto", "carga rota", "respaldo", "desafios", "carrera"));

        bool noticeOrderOk = existingNotices
                             == "Sistema propio invalido, se usa el de fabrica: sistema roto "
                                + "No se pudo cargar la partida: carga rota respaldo desafios carrera";

        bool ok = vesselsOk && worldOk && tutorialOk && noticeOk && healthyOk && folderDeleted
                  && twoArgOk && noticeOrderOk;

        GD.Print($"SAVETEST 10d arranque_respaldo naves={recoveredVessels} " +
                 $"desde_respaldo={fromBackup} nombre=\"{recoveredName}\" " +
                 $"mundo={recoveredWorld.Difficulty}/{recoveredWorld.TerrainSeed} " +
                 $"cuerpos={recoveredBodies} tierra={recoveredEarthRadius:0} " +
                 $"tierra_fabrica={factoryEarthRadius:0} " +
                 $"tutorial_vuelo={recoveredTutorials.IsCompleted(FlightTutorial.TutorialId)} " +
                 $"tutorial_construir={recoveredTutorials.IsCompleted(BuildTutorial.TutorialId)} " +
                 $"aviso=\"{notice}\" hud=\"{recoveredHud}\" " +
                 $"ok={vesselsOk && worldOk && tutorialOk && noticeOk && folderDeleted}");

        GD.Print($"SAVETEST 10e control_sano desde_respaldo={healthyFromBackup} " +
                 $"mundo={healthyWorldRead.Difficulty}/{healthyWorldRead.TerrainSeed} " +
                 $"tutorial_vuelo={healthyTutorials.IsCompleted(FlightTutorial.TutorialId)} " +
                 $"tutorial_construir={healthyTutorials.IsCompleted(BuildTutorial.TutorialId)} " +
                 $"hud=\"{healthyHud}\" dos_argumentos={healthyTwoArg.Count}/" +
                 $"{(healthyTwoArg.Count > 0 ? healthyTwoArg[0].Vessel.Name : "sin-naves")} " +
                 $"avisos_antiguos=\"{existingNotices}\" " +
                 $"ok={healthyOk && twoArgOk && noticeOrderOk && folderDeleted}");

        return ok;
    }

    /// <summary>
    /// Texto que la escena entrega al HUD al arrancar: es el aviso literal que ve
    /// el jugador. Se compone con <see cref="Main.StartNotices"/> y la misma unión
    /// que <see cref="Main._Ready"/>, no con un HUD real, porque <c>--save-test</c>
    /// corre dentro de <c>Main._Ready</c> y Godot rechaza agregar nodos mientras
    /// el padre arma sus hijos ("Parent node is busy setting up children"); la
    /// escritura de la etiqueta la mide <c>--hud-test</c>.
    /// </summary>
    private static string StartNoticeOnHud(string? backupNotice)
        => string.Join(" ", Main.StartNotices(null, null, backupNotice, null, null));

    /// <summary>
    /// Hash de los bytes de un archivo, en hexadecimal. Lo usan las pruebas que
    /// comparan el respaldo con el archivo anterior: se comparan bytes, no el
    /// texto, porque el respaldo tiene que ser exactamente ese archivo.
    /// </summary>
    internal static string Sha256OfFile(string path)
        => System.Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.IO.File.ReadAllBytes(path)));

    /// <summary>
    /// Cargar con <c>F9</c> en una sesion cuyo mundo no es el de la partida
    /// (item 490).
    ///
    /// El jugador arranco una partida Normal y abre con <c>F9</c> un archivo
    /// Dificil. Se miden las dos mitades del recorrido: al cargar, el vuelo tiene
    /// que quedar en el mundo del archivo —los planetas del tamano de Dificil, no
    /// solo la etiqueta— con el perfil que ese mundo compone; despues, el
    /// <c>F5</c> que sigue no puede reescribir la dificultad del archivo con la
    /// de la sesion.
    ///
    /// La partida del archivo se escribe con la misma tabla que el jugador, y la
    /// diferencia de tamano de la Tierra (Dificil duplica el radio) es lo que
    /// separa «el mundo es Dificil» de «el mundo dice Dificil»: una dificultad
    /// que solo viaja en el texto del bloque no cambia un metro de suelo.
    ///
    /// La carpeta es temporal y se borra al terminar: la partida del jugador
    /// (<see cref="GameFlow.SavePath"/>) no se toca.
    /// </summary>
    private static bool RunLoadWorldCase()
    {
        var sessionWorld = new WorldSettings
        {
            Difficulty = Difficulty.Normal,
            TerrainSeed = WorldSettings.Default.TerrainSeed,
        };
        var fileWorld = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };

        SolarSystem sessionSystem = DefaultSolarSystem.Create(sessionWorld);
        SolarSystem fileSystem = DefaultSolarSystem.Create(fileWorld);
        CelestialBody sessionEarth = sessionSystem.Require("Earth");
        CelestialBody fileEarth = fileSystem.Require("Earth");

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-f9mundo-{System.Guid.NewGuid():N}");
        string systemPath = System.IO.Path.Combine(folder, "sistema-propio.json");
        string savedPath = System.IO.Path.Combine(folder, "partida-dificil.json");
        string rewrittenPath = System.IO.Path.Combine(folder, "partida-reescrita.json");

        bool savedOk;
        bool loadHandled;
        bool loadOk;
        string saveMessage;
        string loadMessage;
        WorldSettings loadedWorld;
        WorldSettings loadedSystemWorld;
        WorldSettings rewrittenWorld;
        double loadedEarthRadius;
        double profileHeat;
        double fileHeat;
        double sessionHeat;
        bool folderDeleted;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            // La partida esta jugada en el mundo Dificil: se escribe por la
            // misma tabla, asi el archivo lo produce el escritor del juego y no
            // una copia armada a mano.
            FlightSimulator fileFlight = FleetSim(
                fileSystem, fileEarth, "Dificil", Vec2d.FromAngle(0.0, fileEarth.Radius + 5000.0));

            Main.ApplySaveKey(
                Key.F5,
                fileFlight,
                null,
                fileSystem,
                systemPath,
                savedPath,
                out _,
                out savedOk,
                out saveMessage);

            // La sesion es Normal y no conoce el archivo: el jugador pulsa F9.
            FlightSimulator sessionFlight = FleetSim(
                sessionSystem, sessionEarth, "Sesion", Vec2d.FromAngle(0.0, sessionEarth.Radius + 5000.0));

            loadHandled = Main.ApplySaveKey(
                Key.F9,
                sessionFlight,
                null,
                sessionSystem,
                systemPath,
                savedPath,
                out Main.LoadedSave? loaded,
                out loadOk,
                out loadMessage);

            FlightSimulator? recovered = loadOk && loaded is { Vessels.Count: > 0 }
                ? loaded.Vessels[0]
                : null;

            // Las dos cosas que la escena instala: el mundo que la carga entrega
            // (lo que compone el perfil) y el mundo que declara el sistema en el
            // que quedaron las naves.
            loadedWorld = loaded?.World ?? WorldSettings.Default;
            loadedSystemWorld = loaded?.SolarSystem.Settings ?? WorldSettings.Default;
            loadedEarthRadius = loaded is null ? double.NaN : loaded.SolarSystem.Require("Earth").Radius;

            fileHeat = GameFlow.Settings.HeatMultiplierFor(fileWorld.Difficulty);
            sessionHeat = GameFlow.Settings.HeatMultiplierFor(sessionWorld.Difficulty);
            profileHeat = double.NaN;

            if (recovered is not null)
            {
                // El perfil se compone con el mundo que devolvio la carga, que es
                // lo que hace ApplySettings en la escena despues de cargar.
                var loadedFleet = new VesselFleet(recovered.World);
                loadedFleet.Adopt(recovered);
                Main.ApplyFlightProfile(
                    GameFlow.Settings, loadedWorld, loadedFleet, recovered, career: null);
                profileHeat = loadedFleet.Difficulty.HeatMultiplier;

                // El siguiente guardado del jugador. Si el vuelo cargado quedo
                // en el mundo de la sesion, este archivo se reescribe Normal.
                Main.ApplySaveKey(
                    Key.F5,
                    recovered,
                    loadedFleet,
                    recovered.World,
                    systemPath,
                    rewrittenPath,
                    out _,
                    out _,
                    out _);
            }

            rewrittenWorld = System.IO.File.Exists(rewrittenPath)
                ? SaveGameService.ReadWorld(System.IO.File.ReadAllText(rewrittenPath))
                : WorldSettings.Default;
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        folderDeleted = !System.IO.Directory.Exists(folder);

        bool worldOk = loadedWorld.Difficulty == fileWorld.Difficulty
                       && loadedWorld.TerrainSeed == fileWorld.TerrainSeed;
        bool systemOk = loadedSystemWorld.Difficulty == fileWorld.Difficulty
                        && loadedSystemWorld.TerrainSeed == fileWorld.TerrainSeed;
        bool groundOk = System.Math.Abs(loadedEarthRadius - fileEarth.Radius) < 1e-6
                        && System.Math.Abs(fileEarth.Radius - sessionEarth.Radius) > 1.0;
        bool profileOk = System.Math.Abs(profileHeat - fileHeat) < 1e-9
                         && System.Math.Abs(fileHeat - sessionHeat) > 1e-9;
        bool rewrittenOk = rewrittenWorld.Difficulty == fileWorld.Difficulty
                           && rewrittenWorld.TerrainSeed == fileWorld.TerrainSeed;
        bool messageOk = loadMessage == "Partida cargada. Se abrio el mundo de la partida.";

        bool ok = savedOk && loadHandled && loadOk && messageOk
                  && worldOk && systemOk && groundOk && profileOk && rewrittenOk && folderDeleted;

        GD.Print($"SAVETEST 8 f9 mundo_sesion={sessionWorld.Difficulty} " +
                 $"archivo={fileWorld.Difficulty}/{fileWorld.TerrainSeed} " +
                 $"cargado={loadedWorld.Difficulty}/{loadedWorld.TerrainSeed} " +
                 $"sistema={loadedSystemWorld.Difficulty}/{loadedSystemWorld.TerrainSeed} " +
                 $"tierra_cargada={loadedEarthRadius:0} " +
                 $"tierra_archivo={fileEarth.Radius:0} tierra_sesion={sessionEarth.Radius:0} " +
                 $"perfil={profileHeat:0.000}/{fileHeat:0.000}/{sessionHeat:0.000} " +
                 $"reescrito={rewrittenWorld.Difficulty}/{rewrittenWorld.TerrainSeed} " +
                 $"borrado={folderDeleted} aviso=\"{loadMessage}\" ok={ok}");

        return ok;
    }

    /// <summary>
    /// Las casillas de sandbox viajan con la partida (item 536).
    ///
    /// Se guarda con dos casillas encendidas y se relee en un mundo nuevo: las
    /// mismas dos vuelven encendidas y las otras tres apagadas, tanto en los
    /// ajustes del mundo como en el vuelo cargado. Despues se arma la partida
    /// que escribiria la compilacion anterior -la version 4, sin el bloque de
    /// casillas- y se exige que abra con las cinco apagadas: subir la version no
    /// puede dejar ilegible un archivo que ya esta en disco.
    ///
    /// La carpeta es temporal y se borra al terminar: la partida del jugador no
    /// se toca.
    /// </summary>
    private static bool RunSandboxSaveCase()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var chosen = new SandboxOptions(InfiniteFuel: true, NoHeatDamage: true);

        FlightSimulator sim = FleetSim(
            system, earth, "Trucos", Vec2d.FromAngle(0.3, earth.Radius + 5_000.0));
        sim.Sandbox = chosen;

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-sandboxsave-{System.Guid.NewGuid():N}");
        string path = System.IO.Path.Combine(folder, "partida.json");
        string legacyPath = System.IO.Path.Combine(folder, "partida-v4.json");

        WorldSettings savedWorld;
        WorldSettings legacyWorld;
        FlightSimulator loaded;
        FlightSimulator legacy;
        bool folderDeleted;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            SaveGameService.Save(sim, path);

            string json = System.IO.File.ReadAllText(path);

            savedWorld = SaveGameService.ReadWorld(json);
            loaded = SaveGameService.LoadFile(path, system);

            // La partida de la compilacion anterior: el mismo archivo sin el
            // bloque de casillas y con la version 4.
            SaveGame previous = SaveGameService.Capture(sim);
            previous.World!.Sandbox = null;
            previous.Version = 4;
            System.IO.File.WriteAllText(legacyPath, SaveGameService.ToJson(previous));

            string legacyJson = System.IO.File.ReadAllText(legacyPath);

            legacyWorld = SaveGameService.ReadWorld(legacyJson);
            legacy = SaveGameService.LoadFile(legacyPath, system);
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        folderDeleted = !System.IO.Directory.Exists(folder);

        bool savedOk = savedWorld.Sandbox == chosen && loaded.Sandbox == chosen;
        bool offOk = !savedWorld.Sandbox.NoGravity
                     && !savedWorld.Sandbox.NoAtmosphericDrag
                     && !savedWorld.Sandbox.UnbreakableParts;

        bool legacyOk = legacyWorld.Sandbox == SandboxOptions.None
                        && legacy.Sandbox == SandboxOptions.None
                        && legacy.Vessel.Parts.Count == sim.Vessel.Parts.Count;

        bool ok = savedOk && offOk && legacyOk && folderDeleted;

        GD.Print($"SAVETEST 9 sandbox guardado={savedWorld.Sandbox.InfiniteFuel}/" +
                 $"{savedWorld.Sandbox.NoHeatDamage} cargado={loaded.Sandbox.InfiniteFuel}/" +
                 $"{loaded.Sandbox.NoHeatDamage} otras_apagadas={offOk} " +
                 $"v4={legacyWorld.Sandbox.Any}/{legacy.Sandbox.Any} " +
                 $"piezas={legacy.Vessel.Parts.Count} borrado={folderDeleted} ok={ok}");

        return ok;
    }

    /// <summary>
    /// La partida cargada se aplica a la escena de verdad (item 593, hallazgo C3
    /// de la revision C13).
    ///
    /// <see cref="Main.ApplySaveKey"/> devolvia la partida y la prueba miraba
    /// <c>loaded</c>, pero nadie llamaba a <c>HandleSaveOutcome</c> ni a
    /// <c>ApplyLoadedFlight</c>: el reemplazo de la flota, el HUD, el renderer,
    /// el mundo y el ancla de <c>F4</c> no tenia una sola llamada de prueba. Una
    /// sesion reemplazada a medias -el renderer con las naves viejas, el HUD
    /// apuntando al vuelo anterior- dejaba la escena en verde.
    ///
    /// La prueba corre sobre <c>Main.tscn</c> despues de <c>_Ready</c> y por eso
    /// necesita la escena: los objetos que se comparan los crea la escena. El
    /// archivo lo escribe la tabla del jugador con dos naves, en un mundo
    /// distinto del de la sesion: asi se ejerce la rama que rehace el sistema y
    /// la flota, que es la que mas piezas reemplaza.
    ///
    /// La carpeta es temporal y se borra al terminar: la partida del jugador
    /// (<see cref="GameFlow.SavePath"/>) no se toca.
    /// </summary>
    internal static async void StartLoadApplySelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();

            // La escena termina de armarse despues de _Ready.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (tree.CurrentScene is not Main scene)
            {
                GD.Print("F9TEST FALLIDO: se necesita la escena Main.tscn.");
                Quit(1);
                return;
            }

            bool ok = RunLoadApplyCase(scene);
            GD.Print(ok ? "F9TEST OK" : "F9TEST FALLIDO");
            Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"F9TEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            Quit(1);
        }
    }

    private static bool RunLoadApplyCase(Main scene)
    {
        var fileWorld = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };
        SolarSystem fileSystem = DefaultSolarSystem.Create(fileWorld);
        CelestialBody fileEarth = fileSystem.Require("Earth");

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-f9aplica-{System.Guid.NewGuid():N}");
        string systemPath = System.IO.Path.Combine(folder, "sistema-propio.json");
        string savedPath = System.IO.Path.Combine(folder, "partida-dificil.json");

        bool savedOk = false;
        bool readOk = false;
        bool folderDeleted = false;
        int loadedVessels = 0;
        int sessionVessels = 0;
        bool continuedActive = false;
        bool f9Active = false;
        string? failure = null;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            FlightSimulator first = FleetSim(
                fileSystem, fileEarth, "Uno", Vec2d.FromAngle(0.0, fileEarth.Radius + 5000.0));

            // La segunda nave va pegada a la primera (microrradianes, metros de
            // distancia): el cuadro se dibuja a escala de nave y una nave a
            // kilometros del centro colapsa su poligono a menos de un pixel, que
            // Godot rechaza con "triangulation failed". Lo que se mide aca es que
            // la flota se reemplace, no como se ve una nave lejana.
            FlightSimulator second = FleetSim(
                fileSystem, fileEarth, "Dos", Vec2d.FromAngle(1e-6, fileEarth.Radius + 5000.0));

            var fileFleet = new VesselFleet(fileSystem);
            fileFleet.Adopt(first);
            fileFleet.Adopt(second);

            // El archivo lo escribe la misma tabla que el jugador: dos naves en
            // el mundo Dificil producen el sobre de flota.
            Main.ApplySaveKey(
                Key.F5,
                second,
                fileFleet,
                fileSystem,
                systemPath,
                savedPath,
                out _,
                out savedOk,
                out _);

            List<FlightSimulator> vessels = Main.LoadStartVessels(savedPath, fileSystem, out _, out _, out int selection);
            loadedVessels = vessels.Count;
            continuedActive = loadedVessels == 2 && selection == 1
                && vessels[0].Vessel.Name == "Uno" && vessels[selection].Vessel.Name == "Dos";
            bool handled = Main.ApplySaveKey(Key.F9, first, fileFleet, fileSystem, systemPath, savedPath,
                out Main.LoadedSave? loaded, out readOk, out _);
            f9Active = handled && readOk && loaded is not null
                && loaded.ActiveVessel.Vessel.Name == "Dos" && loaded.Vessels[0].Vessel.Name == "Uno";

            if (loaded is not null)
            {
                // La puerta real de aplicacion: la misma que atiende F9. Las
                // comprobaciones del vuelo activo, el HUD, el renderer, la flota,
                // el sistema y el mundo viven ahi, porque son esos mismos campos.
                failure = scene.ApplyLoadedSaveAndCheck(loaded);
                sessionVessels = scene.SessionFleetCount;
            }
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        folderDeleted = !System.IO.Directory.Exists(folder);

        bool ok = savedOk && readOk && continuedActive && f9Active && failure is null && sessionVessels == loadedVessels
                  && folderDeleted;

        GD.Print($"F9TEST carga guardado={savedOk} leidas={loadedVessels} " +
                 $"continua_activa={continuedActive} f9_activa={f9Active} sesion_naves={sessionVessels} fallas={failure ?? "ninguna"} " +
                 $"borrado={folderDeleted} ok={ok}");

        return ok;
    }
}
