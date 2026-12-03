using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Caminos por los que una nave deja de tener el mando del jugador: el relevo
/// entre naves de la flota (C), la salida a pie (EVA) y la carga de partida.
///
/// La nave que se deja atras no puede quedarse con los ejes del jugador: con el
/// acelerador, el giro, la traccion o el traslado a fondo seguiria acelerando,
/// girando, rodando o empujando con el RCS mientras el jugador pilota la otra o
/// maniobra a pie. Ninguna prueba del nucleo lo puede ver, porque el nucleo no
/// sabe quien tiene el mando: la escena es la unica que escribe esos ejes.
/// </summary>
public static partial class SelfTest
{
    /// <summary>
    /// Corre la prueba de flota de punta a punta: primero las reglas del nucleo
    /// (relevo, salida a pie y carga) y despues el mapa con la flota dibujada.
    /// La segunda parte necesita un cuadro del motor, por eso la bandera se
    /// atiende despues de _Ready y no en el arranque sincronico de
    /// <see cref="SelfTest.TryRun"/>.
    /// </summary>
    internal static async void StartFleetSelfTest()
    {
        try
        {
            // La prueba del piloto arma un HUD real y el HUD necesita el arbol:
            // se espera un cuadro para tener la escena actual, igual que las dos
            // pruebas de dibujo de mas abajo.
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Node? root = tree.CurrentScene;

            bool coreOk = RunFleetTest(root);
            bool guardOk = root is not null && await FleetDelegationInputGuards(tree, root);
            bool mapOk = await RunMapFleetDrawTest();
            bool systemOk = await RunSystemFleetDrawTest();
            bool ok = coreOk && guardOk && mapOk && systemOk;

            GD.Print(ok ? "FLEETTEST OK" : "FLEETTEST FALLIDO");
            Quit(ok ? 0 : 1);
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"FLEETTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            Quit(1);
        }
    }

    private static bool RunFleetTest(Node? parent)
    {
        const double step = FlightSimulator.MaxPhysicsStep;
        const int steps = 20; // Un segundo simulado.

        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var fleet = new VesselFleet(system);

        // Cuatro naves en el mismo radio y a lados opuestos del planeta: sufren
        // la misma gravedad, no se tocan y ninguna queda dentro de la atmosfera.
        double radius = earth.Radius + 200_000.0;
        FlightSimulator abandoned = FleetSim(system, earth, "Abandonada", Vec2d.FromAngle(0.0, radius));
        FlightSimulator next = FleetSim(system, earth, "Siguiente", Vec2d.FromAngle(0.4, radius));
        FlightSimulator last = FleetSim(system, earth, "Tercera", Vec2d.FromAngle(0.8, radius));

        // Control: nunca recibe mando. Su caida es el patron con el que se
        // compara la de la nave abandonada, sin depender del valor de g.
        FlightSimulator control = FleetSim(system, earth, "Control", Vec2d.FromAngle(System.Math.PI, radius));

        fleet.Adopt(abandoned);
        fleet.Adopt(next);
        fleet.Adopt(last);
        fleet.Adopt(control);
        fleet.SetActive(0);

        string structureErrors = string.Join(
            " | ",
            new[] { abandoned, next, last, control }
                .Select(sim => sim.Vessel.Validate())
                .Where(report => !report.IsValid)
                .Select(report => string.Join("; ", report.Errors)));
        bool structureOk = structureErrors.Length == 0;

        // El jugador llega al cambio de nave con todo apretado: W, A, la flecha
        // de traslado y la de traccion.
        abandoned.Throttle = 1.0;
        abandoned.TurnAxis = 1.0;
        abandoned.Drive = 1.0;
        abandoned.TranslationAxis = Vec2d.Up;

        FlightSimulator active = Main.CycleFleetToNext(fleet, abandoned);

        // La nave abandonada queda en el mundo y sigue avanzando con la flota:
        // el observable es lo que hace ese paso, no lo que dice el campo.
        Vec2d velocityStart = abandoned.RigidBody.Velocity;
        double fuelStart = abandoned.Vessel.FuelMass;

        for (int i = 0; i < steps; i++)
        {
            fleet.Advance(step);
        }

        Vec2d gained = abandoned.RigidBody.Velocity - velocityStart;
        double fallen = control.RigidBody.Velocity.Magnitude;
        double spinAfter = System.Math.Abs(abandoned.RigidBody.AngularVelocity);
        double fuelSpent = fuelStart - abandoned.Vessel.FuelMass;

        bool axesClear = abandoned.Throttle == 0.0
                         && abandoned.TurnAxis == 0.0
                         && abandoned.Drive == 0.0
                         && abandoned.TranslationAxis == Vec2d.Zero;

        // Sin mando la nave abandonada cae como el control: misma gravedad,
        // mismo tiempo. Cualquier eje colgado agrega velocidad y se nota aca.
        bool fallsLikeControl = System.Math.Abs(gained.Magnitude - fallen) <= fallen * 0.001;
        bool noLateral = System.Math.Abs(gained.Y) < 0.01;
        bool noSpin = spinAfter < 1e-9;
        bool noFuel = fuelSpent < 1e-12;
        bool noInherit = next.Throttle == 0.0
                         && next.TurnAxis == 0.0
                         && next.Drive == 0.0
                         && next.TranslationAxis == Vec2d.Zero;
        bool switchOk = structureOk
                        && ReferenceEquals(active, next)
                        && axesClear && fallsLikeControl && noLateral && noSpin && noFuel
                        && noInherit;

        GD.Print($"FLEETTEST 1 abandono empuje={abandoned.Throttle:0.0} giro={abandoned.TurnAxis:0.0} " +
                 $"traccion={abandoned.Drive:0.0} traslado={abandoned.TranslationAxis.Magnitude:0.0} " +
                 $"activa={active.Vessel.Name} lateral={gained.Y:0.000000} m/s " +
                 $"giro_medido={spinAfter:0.000000} combustible={fuelSpent:0.0000} t " +
                 $"caida={gained.Magnitude:0.000}/{fallen:0.000} m/s ok={switchOk}");

        // PRESERVE: el relevo sigue el orden de alta (1 -> 2, 2 -> 3) y envuelve
        // de la ultima a la primera (3 -> 0). La limpieza sigue a la nave que
        // deja el mando, sea cual sea: la segunda se releva con el acelerador
        // pedido y queda en cero.
        next.Throttle = 0.5;
        FlightSimulator second = Main.CycleFleetToNext(fleet, next);
        FlightSimulator third = Main.CycleFleetToNext(fleet, second);
        FlightSimulator wrapped = Main.CycleFleetToNext(fleet, third);
        bool orderOk = ReferenceEquals(second, last)
                       && ReferenceEquals(third, control)
                       && ReferenceEquals(wrapped, abandoned);
        bool releaseFollows = next.Throttle == 0.0;
        bool wrapOk = orderOk && releaseFollows;

        GD.Print($"FLEETTEST 2 relevo segunda={second.Vessel.Name} tercera={third.Vessel.Name} " +
                 $"vuelta={wrapped.Vessel.Name} orden={orderOk} limpieza_sigue={releaseFollows} " +
                 $"valida={structureOk} motivo=\"{structureErrors}\" ok={wrapOk}");

        // Camino 2: salir a pie. El jugador llega a la escotilla con el mando a
        // fondo; al salir, la nave queda sin nadie a bordo y no puede seguir
        // girando ni trasladandose. La salida usa la regla real (EvaRules.Exit)
        // sobre una nave apoyada en la Luna: es el unico cuerpo donde la
        // escotilla acepta abrirse con el tripulante quieto.
        CelestialBody moon = system.Require("Moon");
        const double evaAngle = 0.0;
        FlightSimulator parked = FleetSim(
            system,
            moon,
            "A pie",
            Vec2d.FromAngle(evaAngle, moon.Radius + system.TerrainHeightAt(moon, evaAngle) + 1.5));

        for (int i = 0; i < 400 && parked.Mode != FlightMode.Landed; i++)
        {
            parked.AdvancePhysics(step);
        }

        CrewRoster parkedCrew = CrewRoster.Of(parked.Vessel);
        int parkedCapacity = parked.Vessel.Parts
            .Where(part => part.Attached)
            .Sum(part => part.Definition.CrewCapacity);

        for (int i = 0; i < parkedCapacity; i++)
        {
            parkedCrew.Add(new CrewMember($"A pie {i + 1}"));
        }

        CrewMember? walker = parkedCrew.Members.FirstOrDefault();
        bool walked = walker is not null && EvaRules.Exit(parked, walker);

        // La misma consulta que hace _Process: el plantel, no el campo que la
        // escena actualiza al final del fotograma.
        bool handsAway = CrewRoster.Of(parked.Vessel).Outside is not null;

        // El mando a fondo con el que el jugador se baja: son los cuatro
        // valores que la escena copia al simulador en cada fotograma.
        double evaThrottle = 1.0;
        double evaTurn = 1.0;
        double evaDrive = 1.0;
        Vec2d evaTranslate = Vec2d.Up;

        Main.ApplyManualAxes(parked, handsAway, ref evaThrottle, ref evaTurn, ref evaDrive, ref evaTranslate);

        bool evaAxesClear = parked.Throttle == 0.0
                            && parked.TurnAxis == 0.0
                            && parked.Drive == 0.0
                            && parked.TranslationAxis == Vec2d.Zero;
        bool evaFieldsClear = evaThrottle == 0.0
                              && evaTurn == 0.0
                              && evaDrive == 0.0
                              && evaTranslate == Vec2d.Zero;

        double evaFuelStart = parked.Vessel.FuelMass;
        Vec2d evaPositionStart = parked.RigidBody.Position;

        for (int i = 0; i < steps; i++)
        {
            parked.AdvancePhysics(step);
        }

        double evaFuelSpent = evaFuelStart - parked.Vessel.FuelMass;
        double evaSpin = System.Math.Abs(parked.RigidBody.AngularVelocity);
        double evaDrift = (parked.RigidBody.Position - evaPositionStart).Magnitude;

        // Sin ordenes la nave apoyada no gasta propelente, no gira y no se
        // corre: cualquier eje colgado se ve en alguno de los tres.
        bool evaStill = evaFuelSpent < 1e-12 && evaSpin < 1e-9 && evaDrift < 0.05;
        bool evaOk = walked && handsAway && evaAxesClear && evaFieldsClear
                     && evaStill && parked.Mode == FlightMode.Landed;

        GD.Print($"FLEETTEST 3 a pie salida={walked} fuera={handsAway} " +
                 $"empuje={parked.Throttle:0.0} giro={parked.TurnAxis:0.0} " +
                 $"traccion={parked.Drive:0.0} traslado={parked.TranslationAxis.Magnitude:0.0} " +
                 $"campos_limpios={evaFieldsClear} combustible={evaFuelSpent:0.0000} t " +
                 $"giro_medido={evaSpin:0.000000} deriva={evaDrift:0.000000} m " +
                 $"apoyada={parked.Mode == FlightMode.Landed} ok={evaOk}");

        // Camino 3: cargar partida. La nave que trae el archivo es otra
        // instancia y el jugador llega a la carga con el mando a fondo: los
        // cuatro ejes tienen que quedar en cero antes de que el fotograma
        // siguiente los copie. La carga limpiaba solo el acelerador.
        //
        // La nave cargada va en el angulo cero, donde la gravedad es puramente
        // radial sobre X: cualquier velocidad lateral solo puede venir de un eje
        // colgado. La de control, en el lado opuesto, marca la caida patron.
        var loadFleet = new VesselFleet(system);
        FlightSimulator replaced = FleetSim(system, earth, "Reemplazada", Vec2d.FromAngle(0.2, radius));
        FlightSimulator loaded = FleetSim(system, earth, "Cargada", Vec2d.FromAngle(0.0, radius));
        FlightSimulator loadControl = FleetSim(system, earth, "Control carga", Vec2d.FromAngle(System.Math.PI, radius));

        loadFleet.Adopt(replaced);
        loadFleet.Adopt(loaded);
        loadFleet.Adopt(loadControl);
        loadFleet.SetActive(1);

        double loadThrottle = 1.0;
        double loadTurn = 1.0;
        double loadDrive = 1.0;
        Vec2d loadTranslate = Vec2d.Up;

        Main.ReleaseFlightControl(
            loadFleet, replaced, ref loadThrottle, ref loadTurn, ref loadDrive, ref loadTranslate);

        // El fotograma siguiente a la carga copia los ejes del jugador sobre el
        // simulador que trajo el archivo.
        Main.ApplyManualAxes(
            loaded, handsAway: false, ref loadThrottle, ref loadTurn, ref loadDrive, ref loadTranslate);

        bool loadAxesClear = loaded.Throttle == 0.0
                             && loaded.TurnAxis == 0.0
                             && loaded.Drive == 0.0
                             && loaded.TranslationAxis == Vec2d.Zero;
        bool loadFieldsClear = loadThrottle == 0.0
                               && loadTurn == 0.0
                               && loadDrive == 0.0
                               && loadTranslate == Vec2d.Zero;
        bool replacedClear = replaced.Throttle == 0.0
                             && replaced.TurnAxis == 0.0
                             && replaced.Drive == 0.0
                             && replaced.TranslationAxis == Vec2d.Zero;

        Vec2d loadStart = loaded.RigidBody.Velocity;
        double loadFuelStart = loaded.Vessel.FuelMass;

        for (int i = 0; i < steps; i++)
        {
            loadFleet.Advance(step);
        }

        Vec2d loadGained = loaded.RigidBody.Velocity - loadStart;
        double loadFallen = loadControl.RigidBody.Velocity.Magnitude;
        double loadSpin = System.Math.Abs(loaded.RigidBody.AngularVelocity);
        double loadFuelSpent = loadFuelStart - loaded.Vessel.FuelMass;

        // La nave cargada cae como la de control: misma gravedad, mismo tiempo.
        bool loadFallsLikeControl = System.Math.Abs(loadGained.Magnitude - loadFallen) <= loadFallen * 0.001;
        bool loadNoLateral = System.Math.Abs(loadGained.Y) < 0.01;
        bool loadOk = loadAxesClear && loadFieldsClear && replacedClear
                      && loadFallsLikeControl && loadNoLateral
                      && loadSpin < 1e-9 && loadFuelSpent < 1e-12;

        GD.Print($"FLEETTEST 4 carga empuje={loaded.Throttle:0.0} giro={loaded.TurnAxis:0.0} " +
                 $"traccion={loaded.Drive:0.0} traslado={loaded.TranslationAxis.Magnitude:0.0} " +
                 $"campos_limpios={loadFieldsClear} anterior_limpia={replacedClear} " +
                 $"lateral={loadGained.Y:0.000000} m/s giro_medido={loadSpin:0.000000} " +
                 $"combustible={loadFuelSpent:0.0000} t " +
                 $"caida={loadGained.Magnitude:0.000}/{loadFallen:0.000} m/s ok={loadOk}");

        // PRESERVE: sin tripulante afuera la copia sigue siendo transparente.
        // Es la linea que la escena usa en todo el vuelo normal, y el error
        // opuesto seria apagar los ejes siempre: a pie se limpian, a bordo se
        // copian tal cual llegan.
        FlightSimulator manned = FleetSim(system, earth, "Al mando", Vec2d.FromAngle(1.0, radius));
        double manualThrottle = 0.75;
        double manualTurn = -1.0;
        double manualDrive = 1.0;
        Vec2d manualTranslate = Vec2d.Up;

        Main.ApplyManualAxes(
            manned, handsAway: false, ref manualThrottle, ref manualTurn, ref manualDrive, ref manualTranslate);

        bool passThrough = manned.Throttle == manualThrottle
                           && manned.TurnAxis == manualTurn
                           && manned.Drive == manualDrive
                           && manned.TranslationAxis == manualTranslate
                           && manualThrottle == 0.75 && manualTurn == -1.0 && manualDrive == 1.0
                           && manualTranslate == Vec2d.Up;

        GD.Print($"FLEETTEST 5 mando empuje={manned.Throttle:0.00} giro={manned.TurnAxis:0.0} " +
                 $"traccion={manned.Drive:0.0} traslado={manned.TranslationAxis.Magnitude:0.0} " +
                 $"copia_sin_cambios={passThrough} ok={passThrough}");

        // 7. Continuar: el arranque usa el lector que acepta las dos formas del
        //    archivo. Con un sobre de flota, el lector de una sola nave devuelve
        //    una nave con cero piezas; el de flota devuelve las dos naves con su
        //    estructura. Una partida individual sigue abriendo como flota de una.
        string continueFolder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-fleetcontinue-{System.Guid.NewGuid():N}");
        string fleetPath = System.IO.Path.Combine(continueFolder, "flota.json");
        string singlePath = System.IO.Path.Combine(continueFolder, "una-nave.json");

        int continuedCount;
        int continuedParts;
        int singleCount;
        int singleParts;
        bool continueOk;

        try
        {
            var savedFleet = new VesselFleet(system);
            savedFleet.Adopt(FleetSim(system, earth, "Guardada 1", Vec2d.FromAngle(0.1, radius)));
            savedFleet.Adopt(FleetSim(system, earth, "Guardada 2", Vec2d.FromAngle(0.5, radius)));
            FleetSaveService.Save(savedFleet, fleetPath);

            List<FlightSimulator> continued = Main.LoadStartVessels(fleetPath, system);
            continuedCount = continued.Count;
            continuedParts = continued.Count > 0 ? continued[0].Vessel.Parts.Count : 0;

            FlightSimulator single = FleetSim(system, earth, "Individual", Vec2d.FromAngle(0.9, radius));
            SaveGameService.Save(single, singlePath);

            List<FlightSimulator> individual = Main.LoadStartVessels(singlePath, system);
            singleCount = individual.Count;
            singleParts = individual.Count > 0 ? individual[0].Vessel.Parts.Count : 0;

            continueOk = continuedCount == savedFleet.Vessels.Count
                         && continuedParts > 0
                         && continued.All(sim => sim.Vessel.Parts.Count > 0
                                                 && sim.Vessel.Parts.All(part => part.Attached))
                         && singleCount == 1
                         && singleParts > 0;
        }
        finally
        {
            if (System.IO.Directory.Exists(continueFolder))
            {
                System.IO.Directory.Delete(continueFolder, recursive: true);
            }
        }

        GD.Print($"FLEETTEST 5b continuar naves={continuedCount} piezas={continuedParts} " +
                 $"individual={singleCount}/{singleParts} " +
                 $"archivo_borrado={!System.IO.Directory.Exists(continueFolder)} ok={continueOk}");

        // 5c. El mundo con el que arranca «continuar» sobre una flota anterior al
        //     439. Ese archivo guarda el mundo por nave y no en la raiz, y el
        //     arranque lee el mundo antes de construir el sistema: con el lector
        //     de una sola partida ese bloque no se ve y la partida arrancaba en
        //     Normal/0 aunque el lector del nucleo ya lo migrase (item 449).
        //
        //     El archivo viejo es el literal del 469 —los bytes que estaban en
        //     disco, no una foto del escritor de hoy—, que vive en el nucleo para
        //     que la escena y la prueba no tengan dos duenos.
        //
        //     Se comprueban los caminos del arranque: el sobre viejo, el sobre
        //     actual, un sobre que el lector de flota rechaza, la partida
        //     individual (que sigue leyendo su mundo como hoy) y una partida
        //     nueva (que es de fabrica por decision del 438).
        string worldFolder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-fleetworld-{System.Guid.NewGuid():N}");
        string oldFleetPath = System.IO.Path.Combine(worldFolder, "flota-vieja.json");
        string currentFleetPath = System.IO.Path.Combine(worldFolder, "flota-actual.json");
        string futureFleetPath = System.IO.Path.Combine(worldFolder, "flota-version-futura.json");
        string individualWorldPath = System.IO.Path.Combine(worldFolder, "individual.json");
        bool futureRejected = false;

        WorldSettings fileWorld = new() { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };

        // El mundo del literal viejo: viaja por nave y no en la raiz.
        WorldSettings literalWorld = new() { Difficulty = Difficulty.Easy, TerrainSeed = 135791 };

        WorldSettings factoryWorld = Main.NewGameWorld(0, Difficulty.Normal);

        WorldSettings fleetWorld;
        WorldSettings currentFleetWorld;
        WorldSettings futureFleetWorld;
        WorldSettings newGameWorld;
        WorldSettings individualWorld;

        try
        {
            System.IO.Directory.CreateDirectory(worldFolder);

            SolarSystem savedSystem = DefaultSolarSystem.Create(fileWorld);
            CelestialBody savedEarth = savedSystem.Require("Earth");
            double savedRadius = savedEarth.Radius + 200_000.0;

            var oldFleet = new VesselFleet(savedSystem);
            oldFleet.Adopt(FleetSim(savedSystem, savedEarth, "Flota vieja", Vec2d.FromAngle(0.2, savedRadius)));

            // La forma anterior al 439: el sobre no lleva mundo y cada nave lleva
            // el suyo. Se escribe el literal del nucleo (item 469), no una foto
            // de Capture: un escritor actual produce la forma de hoy, y solo los
            // bytes viejos prueban ese archivo. El literal trae Easy/135791.
            System.IO.File.WriteAllText(oldFleetPath, FleetSaveService.LegacyWorldPerVesselJson);

            fleetWorld = Main.WorldForStart(oldFleetPath, wantsSave: true, factory: factoryWorld);
            newGameWorld = Main.WorldForStart(oldFleetPath, wantsSave: false, factory: factoryWorld);

            // PRESERVE: un sobre con el mundo en la raiz se sigue leyendo igual,
            // y uno que el lector de flota rechaza (aqui, una nave con una version
            // que esta compilacion no conoce) conserva el mundo de la raiz por el
            // lector de una sola nave, como antes del 449.
            FleetSaveService.Save(oldFleet, currentFleetPath);
            currentFleetWorld = Main.WorldForStart(currentFleetPath, wantsSave: true, factory: factoryWorld);

            // El sobre ya no declara version: la declara cada nave (unidad 473).
            // Se sube la de las naves para que el lector de flota las rechace de
            // verdad; antes este parche buscaba la clave de la raiz, que el
            // escritor dejo de emitir, y el caso pasaba sin ejercitar el rechazo.
            System.IO.File.WriteAllText(
                futureFleetPath,
                System.IO.File.ReadAllText(currentFleetPath).Replace(
                    $"\"Version\": {SaveGameService.CurrentVersion}",
                    "\"Version\": 9"));

            try
            {
                FleetSaveService.LoadFile(futureFleetPath, savedSystem);
            }
            catch (FleetSaveException)
            {
                futureRejected = true;
            }

            futureFleetWorld = Main.WorldForStart(futureFleetPath, wantsSave: true, factory: factoryWorld);

            FlightSimulator individual = FleetSim(
                savedSystem, savedEarth, "Individual con mundo", Vec2d.FromAngle(0.6, savedRadius));
            SaveGameService.Save(individual, individualWorldPath);
            individualWorld = Main.WorldForStart(individualWorldPath, wantsSave: true, factory: factoryWorld);
        }
        finally
        {
            if (System.IO.Directory.Exists(worldFolder))
            {
                System.IO.Directory.Delete(worldFolder, recursive: true);
            }
        }

        bool SameWorld(WorldSettings world) => world.Difficulty == fileWorld.Difficulty
                                               && world.TerrainSeed == fileWorld.TerrainSeed;

        // El archivo viejo trae su propio mundo, distinto del que usan el sobre
        // actual y la partida individual: se compara contra el literal.
        bool fleetWorldOk = fleetWorld.Difficulty == literalWorld.Difficulty
                            && fleetWorld.TerrainSeed == literalWorld.TerrainSeed;
        bool currentFleetOk = SameWorld(currentFleetWorld);
        bool futureFleetOk = SameWorld(futureFleetWorld) && futureRejected;
        bool individualWorldOk = SameWorld(individualWorld);
        bool newGameStaysFactory = newGameWorld.Difficulty == factoryWorld.Difficulty
                                   && newGameWorld.TerrainSeed == factoryWorld.TerrainSeed;
        bool startWorldOk = fleetWorldOk && currentFleetOk && futureFleetOk
                            && individualWorldOk && newGameStaysFactory;

        GD.Print($"FLEETTEST 5c arranque archivo={literalWorld.Difficulty}/{literalWorld.TerrainSeed} " +
                 $"flota={fleetWorld.Difficulty}/{fleetWorld.TerrainSeed} " +
                 $"sobre={currentFleetWorld.Difficulty}/{currentFleetWorld.TerrainSeed} " +
                 $"version_futura={futureFleetWorld.Difficulty}/{futureFleetWorld.TerrainSeed} " +
                 $"rechazo={futureRejected} " +
                 $"individual={individualWorld.Difficulty}/{individualWorld.TerrainSeed} " +
                 $"nueva={newGameWorld.Difficulty}/{newGameWorld.TerrainSeed} " +
                 $"archivo_borrado={!System.IO.Directory.Exists(worldFolder)} ok={startWorldOk}");

        // 5d. Dificultad en toda la flota (item 458). La dificultad termica y la
        //     del paracaidas se escribian solo en el simulador activo: las demas
        //     naves de la flota nacian en 1,0 y al pasar el mando con C la fisica
        //     y el HUD volvian a Normal sin aviso. Se aprieta la misma puerta que
        //     la escena (Main.ApplyFlightSettings, la que llama ApplySettings en
        //     el arranque, al revertir y al cargar) y se mide la nave que no
        //     tenia el mando: la segunda del alta y la que queda activa despues
        //     del relevo.
        //
        //     Los dos niveles van cruzados (item 497, hallazgo 4 de la revision
        //     488): el ajuste del jugador queda en su valor de fabrica y la
        //     partida se pasa en Dificil. Antes las dos dificultades eran la
        //     misma, la expectativa salia de la constante que viajaba como
        //     argumento y la mutacion que compone con la preferencia -el defecto
        //     del 472- sobrevivia.
        var factorySettings = Ors.Core.Settings.GameSettings.Default;
        Difficulty savedDifficulty = GameFlow.Settings.Difficulty;
        double savedHeatDifficulty = GameFlow.Settings.HeatDifficulty;
        double savedParachuteDifficulty = GameFlow.Settings.ParachuteDifficulty;

        double hardHeat;
        double hardChute;
        double firstHeat;
        double firstChute;
        double secondHeat;
        double secondChute;
        string switchedTo;
        double switchedHeat;
        double switchedChute;
        bool difficultyOk;
        bool sandboxBoth;
        bool sandboxKept;
        bool sandboxInherits;
        bool sandboxOk;

        try
        {
            GameFlow.Settings.Difficulty = factorySettings.Difficulty;
            // El ajuste del jugador queda en su valor de fabrica: el otro factor
            // de la cuenta es el preset de la partida, y con los dos niveles
            // distintos lo que se mide es la puerta y no el ajuste.
            GameFlow.Settings.HeatDifficulty = factorySettings.HeatDifficulty;
            GameFlow.Settings.ParachuteDifficulty = factorySettings.ParachuteDifficulty;

            // La expectativa sale de una instancia de fabrica y no de los
            // ajustes que se acaban de mover, para que no pueda salir del mismo
            // estado que compone el perfil. Calor y paracaidas de Dificil son
            // 0,80 y 0,85 del ajuste del jugador.
            hardHeat = factorySettings.HeatMultiplierFor(Difficulty.Hard);
            hardChute = factorySettings.ParachuteMultiplierFor(Difficulty.Hard);

            var difficultyFleet = new VesselFleet(system);
            FlightSimulator mannedFirst = FleetSim(system, earth, "Dificil 1", Vec2d.FromAngle(1.2, radius));
            FlightSimulator mannedSecond = FleetSim(system, earth, "Dificil 2", Vec2d.FromAngle(1.6, radius));

            difficultyFleet.Adopt(mannedFirst);
            difficultyFleet.Adopt(mannedSecond);

            // El ajuste se aplica con las dos naves ya en la flota, que es el
            // orden de _Ready y el de la carga de partida. La partida va en
            // Dificil y el ajuste del jugador en Normal: la unica dificultad que
            // vale en el perfil es el argumento (item 472).
            Main.ApplyFlightSettings(
                GameFlow.Settings, Difficulty.Hard, SandboxOptions.None, difficultyFleet, mannedFirst, career: null);

            firstHeat = mannedFirst.HeatMultiplier;
            firstChute = mannedFirst.ParachuteMultiplier;
            secondHeat = mannedSecond.HeatMultiplier;
            secondChute = mannedSecond.ParachuteMultiplier;

            // El camino del jugador: C pasa el mando a la otra nave. El relevo no
            // reaplica nada, asi que lo medido es lo que la flota dejo escrito al
            // incorporarla, sin cascada ni reescritura en el cambio.
            FlightSimulator switched = Main.CycleFleetToNext(difficultyFleet, mannedFirst);

            switchedTo = switched.Vessel.Name;
            switchedHeat = switched.HeatMultiplier;
            switchedChute = switched.ParachuteMultiplier;

            // Si el preset no cambiara ninguno de los dos factores la prueba no
            // mediria la puerta: con el ajuste en fabrica, Dificil tiene que
            // diferir de Normal en calor y en paracaidas.
            bool hardIsVisible =
                System.Math.Abs(hardHeat - factorySettings.HeatMultiplierFor(Difficulty.Normal)) > 1e-9
                && System.Math.Abs(hardChute - factorySettings.ParachuteMultiplierFor(Difficulty.Normal)) > 1e-9;

            // PRESERVE: la nave activa sigue recibiendo el ajuste -es lo que
            // hacia antes del 458- y las otras dos lo tienen que tener igual.
            // El veredicto exige que las dos naves midan Dificil, no que midan
            // lo mismo que el ajuste del jugador.
            difficultyOk = hardIsVisible
                           && firstHeat == hardHeat
                           && firstChute == hardChute
                           && secondHeat == firstHeat
                           && secondChute == firstChute
                           && switchedHeat == firstHeat
                           && switchedChute == firstChute;

            // Las casillas de sandbox son el otro dato de la partida y siguen la
            // misma regla: la flota las escribe en todas las naves, las que se
            // incorporan despues las heredan y el relevo con C no las pierde.
            // Se asignan por la flota, que es la puerta que usa la escena.
            var sandboxChosen = new SandboxOptions(InfiniteFuel: true, NoHeatDamage: true);
            difficultyFleet.Sandbox = sandboxChosen;

            sandboxBoth = mannedFirst.Sandbox == sandboxChosen && mannedSecond.Sandbox == sandboxChosen;

            // El relevo ya ocurrio: la nave que tiene el mando ahora es la que
            // se midio arriba.
            sandboxKept = switched.Sandbox == sandboxChosen;

            FlightSimulator lateArrival = difficultyFleet.Add(
                DemoRocket.Build(), earth, new OrbitalState(0, Vec2d.FromAngle(2.4, radius), Vec2d.Zero));

            sandboxInherits = lateArrival.Sandbox == sandboxChosen;
            sandboxOk = sandboxBoth && sandboxKept && sandboxInherits;
        }
        finally
        {
            GameFlow.Settings.Difficulty = savedDifficulty;
            GameFlow.Settings.HeatDifficulty = savedHeatDifficulty;
            GameFlow.Settings.ParachuteDifficulty = savedParachuteDifficulty;
        }

        GD.Print($"FLEETTEST 5d ajuste={factorySettings.Difficulty} partida={Difficulty.Hard} " +
                 $"calor=x{firstHeat:0.00}/x{secondHeat:0.00} esperado=x{hardHeat:0.00}/x{hardChute:0.00} " +
                 $"paracaidas=x{firstChute:0.00}/x{secondChute:0.00} relevo={switchedTo} " +
                 $"tras_relevo=x{switchedHeat:0.00}/x{switchedChute:0.00} ok={difficultyOk}");

        // 5e. El relevo suelta al piloto automatico (item 539). Con P y despues
        //     C, la nave nueva no puede quedar volada por el plan de la anterior:
        //     el fotograma le cede el mando al piloto y llama a Update sobre el
        //     vuelo activo, asi que un piloto que sobrevive conduce la nave
        //     equivocada. Ver FleetPilotSwitch.
        bool pilotSwitchOk;

        if (parent is null)
        {
            GD.Print("FLEETTEST 5e piloto FALLIDO: no hay escena actual para armar el HUD.");
            pilotSwitchOk = false;
        }
        else
        {
            pilotSwitchOk = FleetPilotSwitch(parent);
        }

        GD.Print($"FLEETTEST 5f sandbox dos_naves={sandboxBoth} tras_relevo={sandboxKept} " +
                 $"nave_nueva={sandboxInherits} ok={sandboxOk}");

        // 5g. El plan no sobrevive al relevo (item 542). El nodo, la
        //     transferencia y la prediccion se armaban contra la orbita de la
        //     nave que tenia el mando y se limpiaban solo al revertir y al
        //     cargar: despues de C el HUD seguia mostrando el viaje de la nave
        //     anterior y la tecla del nodo lo rearmaba sobre esa orbita. Ver
        //     FleetPlanSwitch.
        bool planSwitchOk;

        if (parent is null)
        {
            GD.Print("FLEETTEST 5g plan FALLIDO: no hay escena actual para armar el HUD.");
            planSwitchOk = false;
        }
        else
        {
            planSwitchOk = FleetPlanSwitch(parent);
        }

        // 5h. El relevo poda la bitacora de la nave que sale de la flota (item
        //     569): el historial de la nave que se deja atras no vuelve a
        //     pedirse y el mapa crecia con cada nave que se soltaba. Ver
        //     FleetLogPrune.
        bool logPruneOk;

        if (parent is null)
        {
            GD.Print("FLEETTEST 5h bitacora FALLIDO: no hay escena actual para armar el HUD.");
            logPruneOk = false;
        }
        else
        {
            logPruneOk = FleetLogPrune(parent);
        }

        bool ok = switchOk && wrapOk && evaOk && loadOk && passThrough && continueOk && startWorldOk
                  && difficultyOk && sandboxOk && pilotSwitchOk && planSwitchOk && logPruneOk;

        return ok;
    }

    /// <summary>
    /// El relevo suelta al piloto automatico (item 539).
    ///
    /// Se recorren las tres armas por las puertas del jugador: el rol de tecla
    /// fija que despacha <c>P</c> (<see cref="IFixedKeySink.ToggleAscent"/>), las
    /// tablas de <c>X</c> y de <c>G</c>, y <see cref="Main.HandleFleetOutcome"/>
    /// para <c>C</c>. El observable es doble: el marcador del HUD que ve el
    /// jugador y <see cref="Main.Piloting"/>, la misma condicion con la que el
    /// fotograma le cede el mando. Un relevo que solo apagara el marcador
    /// dejaria al piloto volando la nave nueva.
    ///
    /// Decision: el piloto es del vuelo y no de la nave, asi que el relevo lo
    /// suelta entero; la nave anterior tampoco se lo queda, porque la escena
    /// tiene un solo canal de piloto para el vuelo activo y el plan se armo para
    /// otra nave y otro instante. Revertir y cargar ya lo soltaban.
    ///
    /// Imprime cada arma como <c>armado/soltado</c>: una sonda que no consiguiera
    /// armar el piloto diria <c>False</c> por el motivo equivocado.
    /// </summary>
    private static bool FleetPilotSwitch(Node parent)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        CelestialBody moon = system.Require("Moon");
        double radius = earth.Radius + 200_000.0;

        FlightSimulator piloted = FleetSim(system, earth, "Piloto anterior", Vec2d.FromAngle(0.6, radius));
        FlightSimulator next = FleetSim(system, earth, "Piloto nuevo", Vec2d.FromAngle(1.4, radius));

        var fleet = new VesselFleet(system);
        fleet.Adopt(piloted);
        fleet.Adopt(next);
        fleet.SetActive(0);

        var hud = new Hud { Sim = piloted, Vessel = piloted.Vessel, Fleet = fleet.Vessels };
        var renderer = new WorldRenderer { Sim = piloted, Fleet = fleet.Vessels };

        parent.AddChild(hud);

        Main? scene = null;
        bool ascentArmed = false;
        bool ascentReleased = false;
        bool burnArmed = false;
        bool burnReleased = false;
        bool transferArmed = false;
        bool transferReleased = false;
        bool priorQuiet = false;
        bool switchedTwice = false;

        try
        {
            Main current = new();
            scene = current;
            current.InstallFlightScene(renderer, hud, fleet, piloted);

            // P: el piloto de ascenso por el mismo rol que despacha la tecla.
            ((IFixedKeySink)current).ToggleAscent();
            ascentArmed = hud.Guidance is not null && current.Piloting;

            // C: la tabla entrega la otra nave y la escena la pone al mando.
            FlightSimulator back = Main.CycleFleetToNext(fleet, piloted);
            current.HandleFleetOutcome(back, $"Nave activa: {back.Vessel.Name}");

            ascentReleased = ReferenceEquals(back, next)
                             && hud.Guidance is null && hud.Burn is null && hud.TransferPilot is null
                             && !current.Piloting;

            // La nave que dejo el mando no se queda con el piloto: no hay un
            // segundo canal y sus ejes ya los suelta el relevo.
            priorQuiet = piloted.Throttle == 0.0
                         && piloted.TurnAxis == 0.0
                         && piloted.Drive == 0.0
                         && piloted.TranslationAxis == Vec2d.Zero;

            // X: la quema del nodo, por la tabla de la tecla.
            ConicOrbit nodeOrbit = ConicOrbit.Circular(radius, earth.Mass, next.Time);
            var node = new ManoeuvreNode(nodeOrbit, next.Time + 600.0, 20.0, 0.0);
            Main.ApplyManoeuvreKey(
                Key.X, next, next.Vessel, node, out BurnAutopilot? burnPilot, out string burnMessage);
            current.HandleManoeuvreOutcome(burnPilot, burnMessage);
            burnArmed = hud.Burn is not null && current.Piloting;

            FlightSimulator again = Main.CycleFleetToNext(fleet, next);
            current.HandleFleetOutcome(again, $"Nave activa: {again.Vessel.Name}");
            burnReleased = ReferenceEquals(again, piloted)
                           && hud.Guidance is null && hud.Burn is null && hud.TransferPilot is null
                           && !current.Piloting;

            // G: la transferencia, con una orbita real y su plan hacia la Luna.
            bool inOrbit = Teleport.TryTeleportToOrbit(again, earth, 200_000.0, prograde: true, out _);
            TransferPlan? plan = inOrbit
                ? TransferPlanner.TryHohmann(again.CurrentOrbit!, moon.Orbit!, earth.Mass, again.Time)
                : null;

            Main.ApplyTransferKey(
                Key.G, again, again.Vessel, moon, plan,
                out TransferAutopilot? transferPilot, out string transferMessage);
            current.HandleTransferOutcome(transferPilot, transferMessage);
            transferArmed = inOrbit && plan is not null
                            && hud.TransferPilot is not null && current.Piloting;

            FlightSimulator third = Main.CycleFleetToNext(fleet, again);
            current.HandleFleetOutcome(third, $"Nave activa: {third.Vessel.Name}");
            transferReleased = ReferenceEquals(third, next)
                               && hud.Guidance is null && hud.Burn is null && hud.TransferPilot is null
                               && !current.Piloting;

            // Explicit opt-in is the only change to the stock C contract.
            FlightSimulator fourth = Main.CycleFleetToNext(fleet, next);
            current.HandleFleetOutcome(fourth, string.Empty);
            Main.ApplyTransferKey(Key.G, again, again.Vessel, moon, plan,
                out TransferAutopilot? delegated, out string delegatedMessage);
            current.HandleTransferOutcome(delegated, delegatedMessage);
            current.ToggleTransferDelegation();
            current.HandleFleetOutcome(Main.CycleFleetToNext(fleet, again), string.Empty);
            next.Throttle = 0.41;
            next.TurnAxis = -0.5;
            current.TickBackgroundTransfer(1.0 / 60.0);
            bool isolated = !current.Piloting && hud.TransferPilot is null &&
                current.HasDelegatedTransferFor(again) && next.Throttle == 0.41 &&
                next.TurnAxis == -0.5 && fleet.Warp.Index == 0;
            current.ToggleTransferDelegation();
            bool cancelled = !current.HasDelegatedTransferFor(again) &&
                again.Throttle == 0.0 && again.TurnAxis == 0.0 &&
                next.Throttle == 0.41 && next.TurnAxis == -0.5;
            GD.Print($"FLEETTEST P8 fixture: isolation={isolated} cancel={cancelled}");
            priorQuiet &= isolated && cancelled;

            switchedTwice = ReferenceEquals(back, next) && ReferenceEquals(third, next);
        }
        finally
        {
            parent.RemoveChild(hud);
            hud.Free();
            renderer.Free();
            scene?.Free();
        }

        bool ok = ascentArmed && ascentReleased
                  && burnArmed && burnReleased
                  && transferArmed && transferReleased
                  && priorQuiet && switchedTwice;

        GD.Print($"FLEETTEST 5e piloto ascenso={ascentArmed}/{ascentReleased} " +
                 $"quema={burnArmed}/{burnReleased} transferencia={transferArmed}/{transferReleased} " +
                 $"anterior_quieta={priorQuiet} relevo={switchedTwice} ok={ok}");
        return ok;
    }

    /// <summary>
    /// El plan no sobrevive al relevo (item 542).
    ///
    /// Se arma un nodo con <c>N</c> y un plan de transferencia con <c>Tab</c> por
    /// las mismas tablas que despacha la escena, se pasa el mando con <c>C</c>
    /// por <see cref="Main.HandleFleetOutcome"/> y se mira lo que ve el jugador:
    /// el nodo y el plan que publican el HUD y la vista, y la prediccion que
    /// dibuja el mapa. La vuelta con <c>C</c> mide la decision: la nave anterior
    /// tampoco los recupera.
    ///
    /// Decision: el plan es del vuelo y no de la nave, como los pilotos del 539.
    /// El nodo y la transferencia guardan la orbita y el instante en que se
    /// armaron, y las naves que quedan en la flota siguen avanzando, asi que un
    /// plan guardado por nave describiria una orbita que ya no existe. La escena
    /// tiene un solo canal -un nodo, un plan y una prediccion para el vuelo
    /// activo- y la nave que retoma el mando lo rearma con <c>N</c> o <c>Tab</c>
    /// sobre su orbita de hoy.
    ///
    /// Imprime cada pieza como <c>armado/soltado</c>: una sonda que no
    /// consiguiera armar el plan diria <c>False</c> por el motivo equivocado.
    /// </summary>
    private static bool FleetPlanSwitch(Node parent)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        double radius = earth.Radius + 200_000.0;

        FlightSimulator planned = FleetSim(system, earth, "Plan anterior", Vec2d.FromAngle(0.6, radius));
        FlightSimulator next = FleetSim(system, earth, "Plan nuevo", Vec2d.FromAngle(1.4, radius));

        var fleet = new VesselFleet(system);
        fleet.Adopt(planned);
        fleet.Adopt(next);
        fleet.SetActive(0);

        var hud = new Hud { Sim = planned, Vessel = planned.Vessel, Fleet = fleet.Vessels };
        var renderer = new WorldRenderer { Sim = planned, Fleet = fleet.Vessels };

        parent.AddChild(hud);

        Main? scene = null;
        bool nodeArmed = false;
        bool nodeReleased = false;
        bool planArmed = false;
        bool planReleased = false;
        bool predictionArmed = false;
        bool predictionReleased = false;
        bool backEmpty = false;
        bool switchedTwice = false;

        try
        {
            Main current = new();
            scene = current;
            current.InstallFlightScene(renderer, hud, fleet, planned);

            // El nodo y la transferencia necesitan orbita: la nave se pone en
            // una circular con la regla del nucleo, igual que la prueba de G
            // del 539.
            bool inOrbit = Teleport.TryTeleportToOrbit(planned, earth, 200_000.0, prograde: true, out _);

            // N: la tabla de la tecla crea el nodo en el proximo apoapsis.
            Main.ApplyNodeKey(
                Key.N,
                planned,
                Main.NodePlan.Empty,
                out Main.NodePlan nodePlan,
                out bool nodeCancelled,
                out string nodeMessage);
            current.HandleNodeOutcome(nodePlan, nodeCancelled, nodeMessage);
            nodeArmed = inOrbit && hud.Node is not null && renderer.Node is not null;

            // La prediccion la calcula el fotograma con el mapa abierto, que es
            // lo que dejo el nodo al publicarse: se llama a la misma puerta.
            current.UpdatePrediction();
            predictionArmed = renderer.Prediction is not null;

            // Tab: el destino y, con el, el plan de transferencia de esta nave.
            Main.ApplyTargetKey(
                Key.Tab, planned, null, out CelestialBody? target, out string targetMessage);
            current.HandleTargetOutcome(target, targetMessage);
            planArmed = inOrbit && hud.Transfer is not null && renderer.Transfer is not null;

            // C: la tabla entrega la otra nave y la escena la pone al mando.
            FlightSimulator back = Main.CycleFleetToNext(fleet, planned);
            current.HandleFleetOutcome(back, $"Nave activa: {back.Vessel.Name}");

            nodeReleased = ReferenceEquals(back, next) && hud.Node is null && renderer.Node is null;
            planReleased = hud.Transfer is null && renderer.Transfer is null;
            predictionReleased = renderer.Prediction is null;

            // La vuelta con C: el plan es del vuelo, asi que la nave anterior
            // tampoco lo recupera; lo rearma con N o Tab sobre su orbita de hoy.
            FlightSimulator again = Main.CycleFleetToNext(fleet, back);
            current.HandleFleetOutcome(again, $"Nave activa: {again.Vessel.Name}");

            backEmpty = ReferenceEquals(again, planned)
                        && hud.Node is null && renderer.Node is null
                        && hud.Transfer is null && renderer.Transfer is null;

            switchedTwice = ReferenceEquals(back, next) && ReferenceEquals(again, planned);
        }
        finally
        {
            parent.RemoveChild(hud);
            hud.Free();
            renderer.Free();
            scene?.Free();
        }

        bool ok = nodeArmed && nodeReleased
                  && planArmed && planReleased
                  && predictionArmed && predictionReleased
                  && backEmpty && switchedTwice;

        GD.Print($"FLEETTEST 5g plan nodo={nodeArmed}/{nodeReleased} " +
                 $"transferencia={planArmed}/{planReleased} " +
                 $"prediccion={predictionArmed}/{predictionReleased} " +
                 $"vuelta_limpia={backEmpty} relevo={switchedTwice} ok={ok}");

        return ok;
    }

    /// <summary>
    /// El relevo poda la bitacora de las naves que salen de la flota (item 569).
    ///
    /// Cada vuelo tiene su historial en el mapa privado de la escena, asi que el
    /// observable es <see cref="Main.LoggedVessels"/> -que naves tienen bitacora
    /// y no cual es su clave- mas las muestras del vuelo al mando en el HUD. Se
    /// recorre la puerta del jugador: <c>C</c> con
    /// <see cref="Main.CycleFleetToNext"/> y <see cref="Main.HandleFleetOutcome"/>,
    /// y la carga de partida con <see cref="Main.InstallFlightScene"/>.
    ///
    /// Tres actos, porque con dos naves el podado medido no se distingue de un
    /// podado que solo respete la nave activa -las dos reglas dejan la misma
    /// lista-. Uno: la nave del medio sale de la flota por el mismo camino que
    /// usa el acople y el cambio de mando descarta su historial, mientras las
    /// dos que siguen en la flota conservan el suyo. Dos: cargar otra partida
    /// rearma la flota y los historiales de la anterior no vuelven a pedirse.
    /// Tres: la flota se queda sin la nave que tiene el mando y el vuelo que
    /// toma el mando conserva su bitacora con las muestras que ya tenia, porque
    /// lo que se poda es la nave que no esta en la flota, no la que esta al
    /// mando.
    /// </summary>
    private static bool FleetLogPrune(Node parent)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        double radius = earth.Radius + 200_000.0;

        FlightSimulator first = FleetSim(system, earth, "Bitacora-uno", Vec2d.FromAngle(0.6, radius));
        FlightSimulator second = FleetSim(system, earth, "Bitacora-dos", Vec2d.FromAngle(1.4, radius));
        FlightSimulator third = FleetSim(system, earth, "Bitacora-tres", Vec2d.FromAngle(2.2, radius));

        var fleet = new VesselFleet(system);
        fleet.Adopt(first);
        fleet.Adopt(second);
        fleet.Adopt(third);
        fleet.SetActive(0);

        var hud = new Hud { Sim = first, Vessel = first.Vessel, Fleet = fleet.Vessels };
        var renderer = new WorldRenderer { Sim = first, Fleet = fleet.Vessels };

        parent.AddChild(hud);

        Main? scene = null;
        string afterExit = string.Empty;
        string afterLoad = string.Empty;
        bool exitOk = false;
        bool loadOk = false;
        bool activeKept = false;
        int activeSamples = 0;

        try
        {
            Main current = new();
            scene = current;
            current.InstallFlightScene(renderer, hud, fleet, first);

            // Las tres naves toman el mando una vez: la bitacora se crea en la
            // puerta del vuelo, y sin pasar por ella no habria nada que podar.
            FlightSimulator toSecond = Main.CycleFleetToNext(fleet, first);
            current.HandleFleetOutcome(toSecond, $"Nave activa: {toSecond.Vessel.Name}");
            FlightSimulator toThird = Main.CycleFleetToNext(fleet, toSecond);
            current.HandleFleetOutcome(toThird, $"Nave activa: {toThird.Vessel.Name}");
            FlightSimulator toFirst = Main.CycleFleetToNext(fleet, toThird);
            current.HandleFleetOutcome(toFirst, $"Nave activa: {toFirst.Vessel.Name}");

            // Acto 1: la nave del medio sale de la flota -el mismo camino que usa
            // el acople- y el jugador cambia de nave con C. Con el podado quedan
            // las dos que siguen en la flota; sin el, la que salio tambien.
            bool removed = fleet.Remove(second);
            FlightSimulator survivor = Main.CycleFleetToNext(fleet, toFirst);
            current.HandleFleetOutcome(survivor, $"Nave activa: {survivor.Vessel.Name}");
            afterExit = string.Join(
                "+",
                current.LoggedVessels.OrderBy(name => name, System.StringComparer.Ordinal));
            exitOk = removed
                     && ReferenceEquals(survivor, third)
                     && afterExit == "Bitacora-tres+Bitacora-uno";

            // Acto 2: se carga otra partida y la flota se rearma con la nave del
            // archivo. Los historiales de la flota anterior no vuelven a pedirse.
            FlightSimulator loaded = FleetSim(
                system, earth, "Bitacora-carga", Vec2d.FromAngle(3.0, radius));
            var loadedFleet = new VesselFleet(system);
            loadedFleet.Adopt(loaded);
            current.InstallFlightScene(renderer, hud, loadedFleet, loaded);
            afterLoad = string.Join(
                "+",
                current.LoggedVessels.OrderBy(name => name, System.StringComparer.Ordinal));
            loadOk = afterLoad == "Bitacora-carga";

            // Acto 3: la flota se queda sin la nave que tiene el mando -la ultima
            // sale por el mismo camino que el acople- y el vuelo cambia de mando
            // igual. El que toma el mando conserva su bitacora con la muestra que
            // ya tenia: el podado es de la nave que no esta en la flota, no de la
            // que esta al mando.
            hud.Telemetry?.TryRecord(loaded);
            loadedFleet.Remove(loaded);
            FlightSimulator alone = Main.CycleFleetToNext(loadedFleet, loaded);
            current.HandleFleetOutcome(alone, $"Nave activa: {alone.Vessel.Name}");
            activeSamples = hud.Telemetry?.Samples.Count ?? -1;
            activeKept = ReferenceEquals(alone, loaded) && activeSamples == 1;
        }
        finally
        {
            parent.RemoveChild(hud);
            hud.Free();
            renderer.Free();
            scene?.Free();
        }

        bool ok = exitOk && loadOk && activeKept;

        GD.Print($"FLEETTEST 5h bitacora tras_salida={afterExit} tras_carga={afterLoad} " +
                 $"activa_conserva={activeKept} muestras={activeSamples} ok={ok}");
        return ok;
    }

    /// <summary>
    /// Prueba de que el mapa dibuja la flota entera y no solo la nave activa.
    ///
    /// Se arma un <see cref="WorldRenderer"/> real, se le da la flota y se lo
    /// mete en la escena para que lo pinte el motor: la lista que se cuenta es
    /// la que llena el propio mapa al dibujar, no una cuenta paralela. Con tres
    /// naves en angulos distintos, un mapa que pinte solo la activa deja una
    /// marca y esta prueba falla.
    /// </summary>
    private static async System.Threading.Tasks.Task<bool> RunMapFleetDrawTest()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        // La escena tiene que estar armada antes de colgarle un nodo.
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        Node? root = tree.CurrentScene;
        if (root is null)
        {
            GD.Print("FLEETTEST 6 mapa FALLIDO: no hay escena actual.");
            return false;
        }

        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var fleet = new VesselFleet(system);

        // Tres naves en el mismo radio y en angulos distintos: cualquier escala
        // razonable del mapa las separa y ninguna queda en la atmosfera.
        double radius = earth.Radius + 200_000.0;
        FlightSimulator active = FleetSim(system, earth, "Activa mapa", Vec2d.FromAngle(0.0, radius));
        FlightSimulator second = FleetSim(system, earth, "Segunda mapa", Vec2d.FromAngle(0.6, radius));
        FlightSimulator third = FleetSim(system, earth, "Tercera mapa", Vec2d.FromAngle(1.2, radius));

        fleet.Adopt(active);
        fleet.Adopt(second);
        fleet.Adopt(third);
        fleet.SetActive(0);

        var renderer = new WorldRenderer
        {
            Sim = active,
            Fleet = fleet.Vessels,
            MapMode = true,
        };

        int drawn;
        int activeMarks;
        int dimmed;
        bool separated = true;

        root.AddChild(renderer);
        try
        {
            // El dibujo lo pide el motor: se refresca y se esperan cuadros hasta
            // que el mapa haya pintado al menos una marca.
            for (int i = 0; i < 8 && renderer.MapMarkers.Count == 0; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            drawn = renderer.MapMarkers.Count;
            activeMarks = renderer.MapMarkers.Count(marker => marker.Active);
            dimmed = renderer.MapMarkers.Count(marker => !marker.Active && marker.Color.A < 1.0f);

            // Las marcas tienen que estar en puntos distintos: tres naves
            // dibujadas encima de la activa no son tres naves en el mapa.
            for (int i = 0; i < renderer.MapMarkers.Count; i++)
            {
                for (int j = i + 1; j < renderer.MapMarkers.Count; j++)
                {
                    if (renderer.MapMarkers[i].Position.DistanceTo(renderer.MapMarkers[j].Position) < 1.0f)
                    {
                        separated = false;
                    }
                }
            }
        }
        finally
        {
            renderer.GetParent()?.RemoveChild(renderer);
            renderer.Free();
        }

        bool counted = drawn == fleet.Vessels.Count;
        bool singleActive = activeMarks == 1;
        bool distinct = dimmed == fleet.Vessels.Count - 1;
        bool ok = counted && singleActive && distinct && separated;

        GD.Print($"FLEETTEST 6 mapa naves={drawn}/{fleet.Vessels.Count} activa={activeMarks} " +
                 $"tenues={dimmed} separadas={separated} ok={ok}");

        return ok;
    }

    /// <summary>
    /// Prueba de que la vista del sistema dibuja la flota entera y de que la
    /// tecla <c>V</c> es la que la abre.
    ///
    /// El item 440 encontro que el mapa dibujaba las tres naves y la vista del
    /// sistema una sola: el dato de la flota llegaba al renderizador y la segunda
    /// vista lo ignoraba. Se recorre el mismo camino que el jugador: la tecla se
    /// despacha por la tabla de la escena y el dibujo lo pide el motor sobre un
    /// <see cref="WorldRenderer"/> real. La lista que se cuenta es la que llena
    /// el propio dibujo.
    ///
    /// Las tres naves van en el mismo radio con angulos distintos y lejos del
    /// disco terrestre (30 000 km): a la escala del sistema, tres naves en orbita
    /// baja caerian dentro del mismo par de pixeles y "separadas" no probaria
    /// nada.
    /// </summary>
    private static async System.Threading.Tasks.Task<bool> RunSystemFleetDrawTest()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        Node? root = tree.CurrentScene;
        if (root is null)
        {
            GD.Print("FLEETTEST 7 sistema FALLIDO: no hay escena actual.");
            return false;
        }

        // La puerta: V abre la vista del sistema por la misma tabla que despacha
        // la escena, y avisa lo que el jugador acaba de ver.
        bool openHandled = Main.ApplyViewKey(
            Key.V, mapMode: false, systemView: false,
            out bool mapAfterOpen, out bool systemAfterOpen, out string openMessage);

        // La misma tecla vuelve a la vista de vuelo.
        bool closeHandled = Main.ApplyViewKey(
            Key.V, mapAfterOpen, systemAfterOpen,
            out bool mapAfterClose, out bool systemAfterClose, out string closeMessage);

        // M abre el mapa y la vista del sistema deja de estar: las dos vistas de
        // conjunto son excluyentes, como en el switch que se reemplazo.
        bool mapHandled = Main.ApplyViewKey(
            Key.M, mapMode: false, systemView: true,
            out bool mapOnly, out bool systemOff, out _);

        // Los dos avisos se comparan contra la tabla y no contra el texto
        // castellano: la escena arranca con el idioma guardado en los ajustes, y
        // esta prueba corre despues de `_Ready` con ese idioma puesto. Desde el
        // item 543 los avisos siguen al idioma, asi que un literal en castellano
        // hacia fallar la prueba en una partida en ingles.
        bool viewKeyOk = openHandled && systemAfterOpen && !mapAfterOpen
                         && openMessage == Localization.Get("hud.notice.systemView")
                         && closeHandled && !systemAfterClose && !mapAfterClose
                         && closeMessage == Localization.Get("hud.notice.flightView")
                         && mapHandled && mapOnly && !systemOff;

        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var fleet = new VesselFleet(system);

        double radius = earth.Radius + 30_000_000.0;
        FlightSimulator active = FleetSim(system, earth, "Activa sistema", Vec2d.FromAngle(0.0, radius));
        FlightSimulator second = FleetSim(system, earth, "Segunda sistema", Vec2d.FromAngle(0.6, radius));
        FlightSimulator third = FleetSim(system, earth, "Tercera sistema", Vec2d.FromAngle(1.2, radius));

        fleet.Adopt(active);
        fleet.Adopt(second);
        fleet.Adopt(third);
        fleet.SetActive(0);

        var renderer = new WorldRenderer
        {
            Sim = active,
            Fleet = fleet.Vessels,
            SystemView = true,
        };

        int drawn;
        int activeMarks;
        int dimmed;
        bool separated = true;

        root.AddChild(renderer);
        try
        {
            for (int i = 0; i < 8 && renderer.MapMarkers.Count == 0; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            drawn = renderer.MapMarkers.Count;
            activeMarks = renderer.MapMarkers.Count(marker => marker.Active);
            dimmed = renderer.MapMarkers.Count(marker => !marker.Active && marker.Color.A < 1.0f);

            for (int i = 0; i < renderer.MapMarkers.Count; i++)
            {
                for (int j = i + 1; j < renderer.MapMarkers.Count; j++)
                {
                    if (renderer.MapMarkers[i].Position.DistanceTo(renderer.MapMarkers[j].Position) < 1.0f)
                    {
                        separated = false;
                    }
                }
            }
        }
        finally
        {
            renderer.GetParent()?.RemoveChild(renderer);
            renderer.Free();
        }

        bool counted = drawn == fleet.Vessels.Count;
        bool singleActive = activeMarks == 1;
        bool distinct = dimmed == fleet.Vessels.Count - 1;
        bool ok = viewKeyOk && counted && singleActive && distinct && separated;

        GD.Print($"FLEETTEST 7 sistema naves={drawn}/{fleet.Vessels.Count} activa={activeMarks} " +
                 $"tenues={dimmed} separadas={separated} vista={viewKeyOk} ok={ok}");

        return ok;
    }

    /// <summary>
    /// Nave de la prueba de flota: el cohete de demostracion, que ya es valido y
    /// lleva motor para que el acelerador empuje. Apunta al +Y del mundo y
    /// arranca en reposo en la posicion dada.
    /// </summary>
    private static FlightSimulator FleetSim(
        SolarSystem system,
        CelestialBody earth,
        string name,
        Vec2d position)
    {
        Vessel vessel = DemoRocket.Build();
        vessel.Name = name;
        vessel.SetEngines(true);

        return new FlightSimulator(system, vessel, earth, new OrbitalState(0, position, Vec2d.Zero));
    }
}
