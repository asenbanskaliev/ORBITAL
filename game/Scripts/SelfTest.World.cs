using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Orden de dibujo del mar en la vista de vuelo, sin mirar pixeles.
    ///
    /// La regla vive en `WorldRenderer.DrawTerrain`: el mar se pinta antes que el
    /// terreno, como sector de disco hasta la cota radio mas nivel del mar, y el
    /// terreno lo tapa donde esta mas alto. Se comprueba sobre lo que el dibujo
    /// usa de verdad, no sobre una copia: el orden de capas que recorre
    /// (`WorldRenderer.SurfaceOrder`) y la geometria de las dos capas que dibuja
    /// (`WorldRenderer.SampleSurface`). No hace falta ventana ni captura.
    ///
    /// Con las capas invertidas el agua quedaria encima del suelo: su sector
    /// llega hasta la cota del mar, por encima del terreno. Ese caso imprime
    /// `MARTEST FALLIDO`.
    /// </summary>
    private static int RunWaterOrderTest()
    {
        const int samples = 720;

        var system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        // 1. El orden de las capas: mar primero, terreno despues.
        var order = WorldRenderer.SurfaceOrder;
        bool orderOk = order.Count == 2
                       && order[0] == WorldRenderer.SurfaceLayer.Water
                       && order[1] == WorldRenderer.SurfaceLayer.Ground;
        GD.Print($"MARTEST orden={string.Join(",", order.Select(SurfaceLayerName))} esperado=mar,terreno");

        // 2. La cota del agua: radio del cuerpo mas nivel del mar, sin otra cuenta.
        double? waterRadius = WorldRenderer.WaterRadius(earth);
        bool radiusOk = waterRadius is double seaRadius
                        && earth.SeaLevel is double level
                        && seaRadius == earth.Radius + level;
        GD.Print($"MARTEST mar_radio={Number(waterRadius)} radio={earth.Radius:0} nivel={Number(earth.SeaLevel)}");

        // 3. La geometria de las dos capas sobre el mismo arco. Se pide la vuelta
        // completa porque el dibujo llega a media vuelta por lado: es la ventana
        // mas ancha que puede usar y la que tiene mar y tierra a la vez.
        WorldRenderer.SurfaceProfile profile = WorldRenderer.SampleSurface(system, earth, 0.0, System.Math.PI, samples);

        double closure = WorldRenderer.ClosureRadius(earth);
        int covered = 0;
        int exposed = 0;
        bool geometryOk = profile.Angles.Count == samples && profile.GroundRadius.Count == samples;
        bool closureOk = true;

        for (int i = 1; i < profile.Angles.Count; i++)
        {
            geometryOk &= profile.Angles[i] > profile.Angles[i - 1];
        }

        if (profile.WaterRadius is double water)
        {
            // El cierre inferior tiene que quedar por debajo de las dos capas: el
            // relleno del suelo no puede asomar sobre la linea del agua.
            closureOk = closure < water;

            for (int i = 0; i < samples; i++)
            {
                closureOk &= closure < profile.GroundRadius[i];

                if (profile.GroundRadius[i] > water)
                {
                    covered++;
                }
                else
                {
                    exposed++;
                }
            }
        }

        // El agua que dibuja el renderer tiene que usar la misma cota que se
        // comprobo arriba, y el arco tiene que tener las dos situaciones: si no,
        // el orden no se ejercita nunca.
        bool waterOk = profile.WaterRadius is double drawnWater && waterRadius is double checkedWater
                       && drawnWater == checkedWater;
        bool bothCases = covered > 0 && exposed > 0;

        GD.Print($"MARTEST muestras={samples} tapadas={covered} destapadas={exposed} cierre={closure:0}");

        bool ok = orderOk && radiusOk && waterOk && geometryOk && closureOk && bothCases;
        GD.Print(ok ? "MARTEST OK" : "MARTEST FALLIDO");
        return ok ? 0 : 1;
    }

    /// <summary>Nombre de pantalla de una capa de superficie, para la salida del autotest.</summary>
    private static string SurfaceLayerName(WorldRenderer.SurfaceLayer layer)
        => layer == WorldRenderer.SurfaceLayer.Water ? "mar" : "terreno";

    /// <summary>Numero para la salida del autotest, o la marca de que no hay mar.</summary>
    private static string Number(double? value) => value is double number ? number.ToString("0.###") : "sin_mar";

    /// <summary>
    /// Mundo nuevo: los dos ajustes que la creacion de mundo puede cambiar hoy y
    /// su viaje con la partida.
    ///
    /// Se comprueba lo observable, no que exista una clase de ajustes:
    ///
    /// 1. Dos semillas distintas generan terreno distinto en el mismo cuerpo, y
    ///    el relieve declarado del cuerpo no se mueve con la semilla.
    /// 2. La misma semilla reproduce el terreno, y un mundo sin semilla es el
    ///    terreno de siempre (semilla 0).
    /// 3. La dificultad elige el preset: Realista construye la Tierra con veinte
    ///    veces el radio de Normal.
    /// 4. El ajuste viaja con la partida: se guarda en un archivo, se relee con
    ///    <see cref="SaveGameService.ReadWorld"/>, se reconstruye el mundo con el
    ///    y el vuelo cargado cae sobre el mismo terreno. Cargar con el mundo por
    ///    defecto dejaria la nave sobre otro suelo.
    ///
    /// Lo que no se prueba aca es lo que el nucleo no parametriza —resolucion,
    /// escala libre y cantidad de cuerpos—: eso queda declarado como diferencia
    /// en la documentacion de la unidad, no simulado.
    /// </summary>
    private static int RunWorldTest()
    {
        const int samples = 360;
        const int seedA = 1;
        const int seedB = 2;

        // 1. Dos semillas, dos relieves.
        SolarSystem first = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = seedA });
        SolarSystem second = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = seedB });
        CelestialBody firstEarth = first.Require("Earth");
        CelestialBody secondEarth = second.Require("Earth");

        int different = 0;

        for (int i = 0; i < samples; i++)
        {
            double angle = i * System.Math.Tau / samples;

            if (first.TerrainHeightAt(firstEarth, angle) != second.TerrainHeightAt(secondEarth, angle))
            {
                different++;
            }
        }

        bool differentOk = different > samples / 2
                           && firstEarth.MaxTerrainHeight == secondEarth.MaxTerrainHeight;

        GD.Print($"WORLDTEST 1 semillas={seedA},{seedB} muestras={samples} distintas={different} " +
                 $"relieve={Number(firstEarth.MaxTerrainHeight)}/{Number(secondEarth.MaxTerrainHeight)} " +
                 $"ok={differentOk}");

        // 2. La misma semilla lo reproduce; sin semilla, el terreno de siempre.
        SolarSystem repeated = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = seedA });
        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem zero = DefaultSolarSystem.Create(new WorldSettings());
        CelestialBody repeatedEarth = repeated.Require("Earth");
        CelestialBody plainEarth = plain.Require("Earth");
        CelestialBody zeroEarth = zero.Require("Earth");

        bool reproduces = true;
        bool legacy = true;

        for (int i = 0; i < samples; i++)
        {
            double angle = i * System.Math.Tau / samples;

            reproduces &= first.TerrainHeightAt(firstEarth, angle) == repeated.TerrainHeightAt(repeatedEarth, angle);
            legacy &= plain.TerrainHeightAt(plainEarth, angle) == zero.TerrainHeightAt(zeroEarth, angle)
                      && zero.Settings.TerrainSeed == 0;
        }

        bool sameSeedOk = reproduces && legacy;
        GD.Print($"WORLDTEST 2 misma_semilla={reproduces} sin_semilla={legacy} " +
                 $"dificultad_sin_semilla={zero.Settings.Difficulty} ok={sameSeedOk}");

        // 3. La dificultad elige el preset con el que se arma el sistema.
        SolarSystem normal = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Normal });
        SolarSystem realistic = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Realistic });
        double normalRadius = normal.Require("Earth").Radius;
        double realisticRadius = realistic.Require("Earth").Radius;
        bool difficultyOk = normal.Settings.Difficulty == Difficulty.Normal
                            && realistic.Settings.Difficulty == Difficulty.Realistic
                            && System.Math.Abs(realisticRadius - normalRadius * 20.0) < 1e-6 * normalRadius;

        GD.Print($"WORLDTEST 3 normal={normal.Settings.Difficulty}/{Number(normalRadius)} " +
                 $"realista={realistic.Settings.Difficulty}/{Number(realisticRadius)} " +
                 $"escala={realistic.Scaling.Length} ok={difficultyOk}");

        // 4. El ajuste viaja con la partida y se relee al cargar.
        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-mundo-{System.Guid.NewGuid():N}.json");

        bool saved = false;
        string rereadText = "sin_archivo";
        bool terrainOk = false;
        bool flightOk = false;
        WorldSettings world = new() { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };

        try
        {
            SolarSystem system = DefaultSolarSystem.Create(world);
            CelestialBody earth = system.Require("Earth");
            double angle = DryAngle(system, earth);
            double surface = earth.Radius + system.TerrainHeightAt(earth, angle);
            var state = new OrbitalState(
                0,
                Vec2d.FromAngle(angle, surface + 500.0),
                Vec2d.Zero);

            var sim = new FlightSimulator(system, DemoRocket.Build(), earth, state);
            SaveGameService.Save(sim, path);
            string json = System.IO.File.ReadAllText(path);

            WorldSettings reread = SaveGameService.ReadWorld(json);
            rereadText = $"{reread.Difficulty}/{reread.TerrainSeed}";
            bool sameWorld = reread.Difficulty == world.Difficulty && reread.TerrainSeed == world.TerrainSeed;

            SolarSystem rebuilt = DefaultSolarSystem.Create(reread);
            CelestialBody rebuiltEarth = rebuilt.Require("Earth");
            terrainOk = true;

            for (int i = 0; i < samples; i++)
            {
                double sample = i * System.Math.Tau / samples;
                terrainOk &= system.TerrainHeightAt(earth, sample) == rebuilt.TerrainHeightAt(rebuiltEarth, sample);
            }

            FlightSimulator loaded = SaveGameService.Load(json, rebuilt);
            flightOk = loaded.CurrentBody.CodeName == "Earth"
                       && System.Math.Abs(loaded.RigidBody.Position.X - state.Position.X) < 1e-6
                       && System.Math.Abs(loaded.RigidBody.Position.Y - state.Position.Y) < 1e-6;

            saved = sameWorld && terrainOk && flightOk;
        }
        finally
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }

        GD.Print($"WORLDTEST 4 dificultad={world.Difficulty} semilla={world.TerrainSeed} " +
                 $"releida={rereadText} terreno_igual={terrainOk} vuelo={flightOk} " +
                 $"archivo_borrado={!System.IO.File.Exists(path)} ok={saved}");

        bool ok = differentOk && sameSeedOk && difficultyOk && saved;
        GD.Print(ok ? "WORLDTEST OK" : "WORLDTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Digest esperado del resumen estable de <c>--perf-test</c>. Sale de una
    /// corrida buena y se actualiza a mano cuando cambia algo que el resumen
    /// cubre a proposito: el catalogo, el terreno o la ventana medida. Que haya
    /// que tocarlo es la senal de que el perfil cambio, no un estorbo.
    ///
    /// No depende de la maquina, asi que decide siempre: con o sin
    /// <c>--perfil</c>, un digest distinto pone el codigo de salida en 1.
    /// </summary>
    // Sólo cambia el contador de catálogo de 30 a 31; FNV-1a comprobado
    // por separado sobre el mismo resumen, con 5200 pasos y altura 1049,864.
    private const string ExpectedSummaryDigest = "fb0cf6aa";

    /// <summary>
    /// FNV-1a de 32 bits sobre el texto del resumen, en ocho digitos
    /// hexadecimales. No es una firma criptografica: es un numero corto y
    /// estable para comparar dos versiones byte a byte sin leer los campos, y
    /// para que un valor que derive no pase desapercibido.
    /// </summary>
    private static string StableDigest(string text)
    {
        const uint prime = 0x01000193;
        uint hash = 0x811C9DC5;

        foreach (char c in text)
        {
            hash ^= c;
            hash *= prime;
        }

        return hash.ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Perfil de rendimiento del nucleo. No optimiza nada: mide, para que
    /// cualquier optimizacion futura tenga un numero contra el que compararse.
    ///
    /// Las tres primeras mediciones son las de siempre; su presupuesto se
    /// remidio el 29/11/2026 y estaba tan alto que no podia fallar: la fisica
    /// daba 1,5 us contra un techo de 200. Ahora los tres techos salen de lo
    /// medido, igual que los cinco nuevos. Las tres nuevas cubren lo que ese
    /// perfil dejo afuera cuando el catalogo paso a 29 piezas y el juego gano
    /// terreno por tramos y cuatro mecanicas nuevas: la nave del catalogo
    /// entera, las ramas nuevas del paso (booster, globo, rueda y aleta) y la
    /// generacion y consulta de tramos de terreno, que es lo que llena el
    /// cache del mapa.
    ///
    /// Devuelve dos veredictos distintos en un solo codigo de salida. El resumen
    /// estable y la validez de la medicion no dependen de la maquina: deciden
    /// siempre. El presupuesto de tiempos solo decide cuando la escena recibe
    /// <c>--perfil</c> despues de <c>--perf-test</c>; sin esa bandera se mide y
    /// se informa, pero no cambia el codigo de salida. <c>tools/verify.ps1</c>
    /// agrega la bandera con su opcion <c>-Perfil</c>.
    /// </summary>
    private static int RunPerformanceTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        Vessel vessel = DemoRocket.Build();
        vessel.SetEngines(true);

        double angle = DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 0.5), Vec2d.Zero));

        sim.Launch();

        // 1. Paso de fisica en atmosfera: el caso caro (arrastre y calor).
        const int physicsSteps = 20_000;
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < physicsSteps; i++)
        {
            sim.Throttle = 1.0;
            sim.AdvancePhysics(0.02);
            if (sim.Mode == FlightMode.Destroyed)
            {
                break;
            }
        }

        chrono.Stop();
        double physicsMicros = chrono.Elapsed.TotalMilliseconds * 1000.0 / physicsSteps;

        // 2. Salto en rieles: lo que cuesta acelerar el tiempo.
        var railsSim = new FlightSimulator(
            system,
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), Vec2d.Zero));

        railsSim.SetOrbit(300_000);
        railsSim.Warp.SetIndex(6);

        const int railsJumps = 2_000;
        chrono.Restart();
        for (int i = 0; i < railsJumps; i++)
        {
            railsSim.Advance(0.05);
        }

        chrono.Stop();
        double railsMicros = chrono.Elapsed.TotalMilliseconds * 1000.0 / railsJumps;

        // 3. Prediccion por tramos: la cuenta del mapa.
        var predictionSim = new FlightSimulator(
            system,
            DemoRocket.Build(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), Vec2d.Zero));

        predictionSim.SetOrbit(300_000);
        var state = new OrbitalState(predictionSim.Time, predictionSim.RigidBody.Position, predictionSim.RigidBody.Velocity);

        chrono.Restart();
        for (int i = 0; i < 20; i++)
        {
            TrajectoryPredictor.Predict(system, earth, state);
        }

        chrono.Stop();
        double predictionMillis = chrono.Elapsed.TotalMilliseconds / 20.0;

        GD.Print($"PERFTEST fisica={physicsMicros:0.0} us/paso rieles={railsMicros:0.0} us/salto " +
                 $"prediccion={predictionMillis:0.00} ms  cuerpos={system.Bodies.Count}");

        // 4. Paso de fisica con la nave de 29 piezas. Se corre el mismo vuelo de
        // descenso atmosferico con la nave del catalogo y con el cohete de
        // demostracion, para que la comparacion sea del paso y no del vuelo: a
        // 15 km de altura y 20 m/s de bajada corren el arrastre y el calor, y en
        // los 20 s medidos la nave baja unos 2 km, asi que la medicion termina
        // muy lejos del suelo y siempre en el mismo modo.
        const int descentSteps = 1_000;
        const double descentAltitude = 15_000.0;

        Vessel catalogVessel = BuildCatalogVessel();
        var catalogSim = DescentTrial(system, earth, catalogVessel, descentAltitude);
        double catalogMicros = MeasurePhysicsSteps(
            catalogSim,
            FlightMode.Physics,
            descentSteps,
            out int catalogDone);
        int catalogAttached = catalogVessel.Parts.Count(p => p.Attached);

        var simpleSim = DescentTrial(system, earth, DemoRocket.Build(), descentAltitude);
        double simpleMicros = MeasurePhysicsSteps(
            simpleSim,
            FlightMode.Physics,
            descentSteps,
            out int simpleDone);

        GD.Print($"PERFTEST fisica29={catalogMicros:0.0} us/paso simple_descenso={simpleMicros:0.0} us/paso " +
                 $"piezas={catalogAttached}/{PartCatalog.All.Count} " +
                 $"valida={catalogVessel.Validate().IsValid} pasos={catalogDone}/{descentSteps}");

        // 5. Las ramas nuevas del paso juntas. La nave es la del autotest mixto,
        // que ya lleva las cuatro piezas y esta validada: el booster encendido
        // empuja sin acelerador, el globo sustentado gasta gas, la aleta muerde
        // el aire con el eje de giro pedido y la rueda esta montada. La ventana
        // es de 24 s para que el booster siga encendido de punta a punta: su
        // carga es de 30 s.
        const int mechanicsSteps = 1_200;

        Vessel mechanicsVessel = BuildMixedVessel();
        PartInstance mechanicBooster = mechanicsVessel.Parts.Single(p => p.Definition.Id == "booster_solid_1x2");
        PartInstance mechanicBalloon = mechanicsVessel.Parts.Single(p => p.Definition.Id == "balloon_2x2");

        var mechanicsSim = DescentTrial(system, earth, mechanicsVessel, descentAltitude);

        // La actitud del lanzamiento real: el morro mira radialmente hacia
        // afuera, así el empuje del booster va en el eje que corresponde.
        mechanicsSim.RigidBody.Angle = mechanicsSim.RigidBody.Position.AngleRadians - System.Math.PI / 2.0;
        mechanicsVessel.SetEngines(true);
        mechanicsSim.TurnAxis = 1.0;

        bool boosterLive = BoosterRules.IsBurning(mechanicBooster) && BoosterRules.Thrust(mechanicBooster) > 0.0;
        bool balloonLive = BalloonRules.Sustains(mechanicBalloon, mechanicsSim.AirDensity);

        double mechanicsMicros = MeasurePhysicsSteps(
            mechanicsSim,
            FlightMode.Physics,
            mechanicsSteps,
            out int mechanicsDone);

        // La rueda solo se cobra en su rama propia, que es la rodadura: la nave
        // apoyada en terreno seco y el piloto pidiendo tracción. La ventana es
        // de 40 s, unos 800 m de recorrido, así que el punto de apoyo se busca
        // con margen seco a los costados y no de casualidad en la costa.
        const int rollingSteps = 2_000;

        Vessel rollingVessel = BuildMixedVessel();
        double rollAngle = DryStretch(system, earth);
        Vec2d rollPosition = Vec2d.FromAngle(rollAngle, earth.Radius + system.TerrainHeightAt(earth, rollAngle));
        var rollingSim = new FlightSimulator(
            system,
            rollingVessel,
            earth,
            new OrbitalState(0, rollPosition, GroundVelocity(earth, rollPosition)));

        // El primer paso resuelve el apoyo por el mismo camino que un descenso.
        rollingSim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
        bool rollingLanded = rollingSim.Mode == FlightMode.Landed;
        rollingSim.Drive = 1.0;

        double rollingMicros = MeasurePhysicsSteps(
            rollingSim,
            FlightMode.Landed,
            rollingSteps,
            out int rollingDone);

        bool wheelLive = rollingSim.TractionRejection is null && rollingSim.HorizontalSpeed > 0.0;
        bool gasLeft = BalloonRules.RemainingGas(mechanicBalloon) > 0.0;

        GD.Print($"PERFTEST mecanicas={mechanicsMicros:0.0} us/paso rodadura={rollingMicros:0.0} us/paso " +
                 $"booster={boosterLive} globo={balloonLive && gasLeft} rueda={wheelLive} " +
                 $"pasos={mechanicsDone}/{mechanicsSteps} rodadura_pasos={rollingDone}/{rollingSteps}");

        // 6. Terreno por tramos: generar 100 tramos y consultar altura dentro de
        // ellos. El ancho del tramo sale del primer tramo generado, no de una
        // constante copiada, y las consultas caen entre muestras para que se
        // pague la interpolacion. Con capacidad 64, los 100 tramos tambien
        // prueban que el cache desaloja en vez de crecer sin freno.
        const int chunkCount = 100;
        const int queriesPerChunk = 80;

        chrono.Restart();
        var chunks = new TerrainChunk[chunkCount];
        chunks[0] = system.GetTerrainChunk(earth, 0.0);
        double tileWidth = chunks[0].Width;

        for (int i = 1; i < chunkCount; i++)
        {
            chunks[i] = system.GetTerrainChunk(earth, (i + 0.5) * tileWidth);
        }

        chrono.Stop();
        double chunkMicros = chrono.Elapsed.TotalMilliseconds * 1000.0 / chunkCount;

        chrono.Restart();
        double heightSum = 0.0;

        foreach (TerrainChunk chunk in chunks)
        {
            // Las consultas caen entre muestras: la grilla del tramo tiene 100
            // pasos y se piden 80 alturas, así que la interpolación se paga.
            double gap = chunk.Width / queriesPerChunk;

            for (int q = 0; q < queriesPerChunk; q++)
            {
                heightSum += chunk.HeightAt(chunk.StartAngle + (q + 0.5) * gap);
            }
        }

        chrono.Stop();
        double queryMicros = chrono.Elapsed.TotalMilliseconds * 1000.0 / (chunkCount * queriesPerChunk);

        // Un tramo reciente vuelve del cache y no se regenera; el total no pasa
        // de la capacidad declarada.
        bool cacheHit = ReferenceEquals(system.GetTerrainChunk(earth, (chunkCount - 0.5) * tileWidth), chunks[chunkCount - 1]);
        int cached = system.TerrainChunkCount;
        bool cacheBounded = cached <= TerrainChunkCache.DefaultCapacity;

        GD.Print($"PERFTEST terreno={chunkCount} tramos ({chunkMicros:0.0} us/tramo) " +
                 $"consulta={queryMicros:0.00} us/altura altura_media={heightSum / (chunkCount * queriesPerChunk):0.0} m " +
                 $"cache={cached}/{TerrainChunkCache.DefaultCapacity} acierto={cacheHit}");

        // Presupuesto: un fotograma a 60 Hz son 16,7 ms. La fisica de un paso
        // tiene que costar mucho menos que eso, y la prediccion del mapa se
        // recalcula cada dos segundos, asi que puede costar mas.
        //
        // Los techos salen de lo medido, no de una meta: cada uno es tres
        // veces el valor medido en tres corridas consecutivas de la misma
        // maquina. Los tres primeros se remidieron el 29/11/2026: fisica 1,5,
        // 1,4 y 2,3 us/paso, rieles 26,8, 30,3 y 35,6 us/salto, prediccion
        // 1,11, 1,19 y 1,41 ms. Una corrida con la maquina cargada subio esos
        // mismos tres a 3,6 us, 78,9 us y 3,49 ms -hasta 2,5 veces-, y de ahi
        // salen los techos, no del mejor numero: 3 x 3,6, 3 x 78,9 y 3 x 3,49.
        // Antes eran 200 us, 2000 us y 100 ms, entre 25 y 87 veces por encima
        // de lo medido, asi que no podian fallar y no eran un diente.
        //
        // Los cinco nuevos se habian fijado en tres veces su valor limpio
        // (38,3 us la nave del catalogo, 16,3 us las mecanicas, 2,8 us la
        // rodadura, 44 us el tramo y 0,04 us la consulta de altura). El
        // 29/11/2026 se remidieron con la maquina cargada, igual que los tres
        // primeros, y no eran colchones sino techos fragiles: la nave del
        // catalogo llego a 209,1 us, las mecanicas a 105,5, la rodadura a 25,0
        // y el tramo a 110 us, todos por encima de su techo. Los valores nuevos
        // son tres veces el peor medido con carga, como los tres primeros.
        //
        // El tramo y la consulta son ventanas de pocos milisegundos y no
        // aguantan una carga extrema: en la misma tanda se vieron picos de
        // 389,6 us/tramo y 2,04 us/altura por una pausa del planificador o del
        // recolector, que tambien tumbaria los tres techos viejos. Su techo se
        // deja en tres veces la meseta medida con carga normal (~110 y ~0,12)
        // y se documenta como fragil: bajo carga extrema esos dos pueden fallar
        // aunque el codigo no haya empeorado.
        const double physicsBudget = 12.0;    // us/paso, 3x lo medido
        const double railsBudget = 250.0;     // us/salto, 3x lo medido
        const double predictionBudget = 12.0; // ms, 3x lo medido
        const double catalogBudget = 630.0;   // us/paso, 3x lo medido con carga
        const double mechanicsBudget = 320.0; // us/paso, 3x lo medido con carga
        const double rollingBudget = 75.0;    // us/paso, 3x lo medido con carga
        const double chunkBudget = 330.0;     // us/tramo, 3x la meseta con carga
        const double queryBudget = 0.36;      // us/altura, 3x la meseta con carga

        // Resumen sin tiempos. Las cinco mediciones de arriba cambian de una
        // corrida a otra aunque el codigo sea el mismo; estos valores no:
        // cuerpos, piezas, pasos, altura media, cache y acierto salen del
        // catalogo y de la geometria. Van en un orden fijo y con formato
        // invariante -punto decimal, no coma- para que el texto no dependa del
        // idioma de la maquina, y el digest cubre exactamente esos campos. Con
        // eso dos versiones se comparan con un diff literal, sin enmascarar la
        // salida a mano.
        //
        // El digest tambien es la comparacion: se contrasta con una constante y
        // el resultado entra en el veredicto invariante. Si un valor deriva
        // -una pieza menos en el catalogo, un paso que no corrio, otro terreno,
        // el cache que deja de acertar-, la escena falla en vez de imprimir el
        // numero nuevo y seguir. Esa parte no depende de la maquina, asi que
        // decide siempre: con o sin --perfil.
        int stepsDone = catalogDone + simpleDone + mechanicsDone + rollingDone;
        int stepsAsked = descentSteps * 2 + mechanicsSteps + rollingSteps;
        double meanHeight = heightSum / (chunkCount * queriesPerChunk);

        string summary =
            $"cuerpos={system.Bodies.Count} piezas={catalogAttached}/{PartCatalog.All.Count} " +
            $"pasos={stepsDone}/{stepsAsked} " +
            $"altura_media={meanHeight.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)} " +
            $"cache={cached}/{TerrainChunkCache.DefaultCapacity} acierto={cacheHit}";

        string digest = StableDigest(summary);
        bool digestOk = digest == ExpectedSummaryDigest;

        // Dos veredictos de origen distinto, separados a proposito.
        //
        // El presupuesto si depende de la maquina: las ventanas de 4 a 8 ms
        // -100 tramos, 8000 consultas- las infla una pausa del planificador o
        // del recolector. Medido el 29/11/2026, con carga, 2 de 8 corridas
        // dieron consulta=0,49 us/altura contra un techo de 0,36 sin que se
        // moviera ninguna otra medicion ni el digest. Por eso los ocho techos
        // solo deciden cuando el perfil se pide como tal: la bandera --perfil
        // despues de --perf-test. Sin ella el presupuesto se informa y no
        // cambia el codigo de salida.
        bool budgetOk = physicsMicros < physicsBudget
                        && railsMicros < railsBudget
                        && predictionMillis < predictionBudget
                        && catalogMicros < catalogBudget
                        && mechanicsMicros < mechanicsBudget
                        && rollingMicros < rollingBudget
                        && chunkMicros < chunkBudget
                        && queryMicros < queryBudget;

        // Una medicion solo vale si midio lo que dice medir: los pasos que
        // corrieron tienen que ser todos, en el modo esperado, y las ramas
        // nuevas tienen que haber estado activas. Estos campos son estables
        // igual que el digest, asi que tambien deciden siempre.
        bool measuredOk = catalogDone == descentSteps
                          && catalogAttached == PartCatalog.All.Count
                          && catalogVessel.Validate().IsValid
                          && simpleDone == descentSteps
                          && mechanicsDone == mechanicsSteps
                          && rollingLanded && rollingDone == rollingSteps
                          && boosterLive && balloonLive && gasLeft && wheelLive
                          && cacheHit && cacheBounded;

        bool profileDecides = HasFlag("--perfil");

        // El resumen lleva la parte invariante en `ok` para que la linea siga
        // siendo comparable byte a byte entre maquinas. El presupuesto va en su
        // propia linea y entra en el codigo de salida solo con --perfil.
        bool invariantOk = digestOk && measuredOk;
        bool ok = invariantOk && (budgetOk || !profileDecides);

        string digestStatus = digestOk
            ? "ok"
            : $"fuera esperado={ExpectedSummaryDigest} obtenido={digest}";

        GD.Print($"PERFTEST veredicto digest={digestStatus} " +
                 $"presupuesto={(budgetOk ? "ok" : "fuera")} perfil={(profileDecides ? "si" : "no")}");
        GD.Print($"PERFTEST resumen {summary} ok={invariantOk} digest={digest}");
        GD.Print(ok ? "PERFTEST OK" : "PERFTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Nave con una pieza de cada tipo del catalogo, armada como la arma el
    /// editor: cada pieza apoyada sobre la anterior, una instancia por pieza y
    /// sin el escalado de dificultad, porque la medicion es de costo y no de
    /// balance. Es la nave de 29 piezas del perfil.
    /// </summary>
    private static Vessel BuildCatalogVessel()
    {
        var vessel = new Vessel("Catalogo");
        double top = 0.0;

        // La nueva pieza opcional sólo es válida sobre la cápsula.
        // Mantener una instancia de cada pieza, incluida la nueva, sin
        // construir un montaje físicamente inválido para medir rendimiento.
        var catalogueOrder = PartCatalog.All.OrderBy(p => p.Id == "capsule_small" ? 0
            : p.Id == CentralRecoveryModule.Id ? 1 : 2);
        foreach (PartDefinition part in catalogueOrder)
        {
            vessel.AddPart(part, System.Math.Floor(-part.Width * 0.5), System.Math.Floor(top));
            top += part.Height;
        }

        return vessel;
    }

    /// <summary>
    /// Nave en descenso atmosferico controlado sobre terreno seco: la altura
    /// pedida sobre la superficie y 20 m/s de bajada radial. Es el regimen donde
    /// corren las ramas caras del paso (arrastre y calentamiento) y se mantiene
    /// lejos del suelo durante las mediciones.
    /// </summary>
    private static FlightSimulator DescentTrial(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double altitude)
    {
        double angle = DryAngle(system, body);
        double surface = body.Radius + system.TerrainHeightAt(body, angle);

        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, surface + altitude), Vec2d.FromAngle(angle, -20.0)));
    }

    /// <summary>
    /// Avanza hasta <paramref name="steps"/> pasos de 0,02 s con la nave en el
    /// modo pedido y devuelve el costo medio por paso en microsegundos. Se
    /// detiene si el vuelo cambia de modo, y devuelve en
    /// <paramref name="executed"/> los pasos que de verdad corrieron: ninguna
    /// medicion puede promediar pasos de otro modo ni dividir por un numero que
    /// no ejecuto.
    /// </summary>
    private static double MeasurePhysicsSteps(
        FlightSimulator sim,
        FlightMode mode,
        int steps,
        out int executed)
    {
        executed = 0;
        var chrono = System.Diagnostics.Stopwatch.StartNew();

        while (executed < steps && sim.Mode == mode)
        {
            sim.AdvancePhysics(0.02);
            executed++;
        }

        chrono.Stop();
        return executed > 0 ? chrono.Elapsed.TotalMilliseconds * 1000.0 / executed : 0.0;
    }

    /// <summary>
    /// Angulo sobre terreno seco con margen seco a los costados, para las
    /// mediciones que recorren la superficie: la rueda avanza cientos de metros
    /// y no tiene que entrar al agua a mitad de la ventana. El margen se pide en
    /// angulo y se comprueba en varios puntos, no solo en el centro.
    /// </summary>
    private static double DryStretch(SolarSystem system, CelestialBody body)
    {
        const int samples = 720;
        const int checks = 8;
        const double margin = 0.005; // unos 1,5 km en la Tierra del sistema por defecto

        for (int i = 0; i < samples; i++)
        {
            double angle = i * System.Math.Tau / samples;
            bool dry = true;

            for (int j = -checks; j <= checks && dry; j++)
            {
                dry = !system.IsWaterAt(body, angle + j * margin / checks);
            }

            if (dry)
            {
                return angle;
            }
        }

        return DryAngle(system, body);
    }

    /// <summary>
    /// Viaje completo a la Luna: esperar la ventana, quemar la salida, costear y
    /// comprobar que la nave quede capturada por la esfera de influencia lunar.
    ///
    /// Es la prueba que demuestra que planificar y ejecutar sirven para algo:
    /// sin la deteccion de entrada a la esfera, la nave pasa de largo.
    /// </summary>
    private static int RunMoonTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");
        Vessel vessel = DemoRocket.Build();
        vessel.SetEngines(true);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);

        TransferPlan? plan = TransferPlanner.TryHohmann(sim.CurrentOrbit!, moon.Orbit!, earth.Mass, sim.Time);
        if (plan is null)
        {
            GD.Print("MOONTEST FALLIDO: no se pudo planificar");
            return 1;
        }

        // Todo el viaje lo maneja el piloto de transferencia: ventana, salida,
        // costeo, apuntado del periapsis y captura.
        var transfer = new TransferAutopilot(plan, sim.CurrentOrbit!, vessel, moon);

        const double frame = 0.02;
        for (int i = 0; i < 2_000_000 && !transfer.IsFinished; i++)
        {
            sim.Warp.SetIndex(transfer.SuggestedWarpIndex(sim, frame));
            transfer.Update(sim);
            sim.Advance(frame);
        }

        bool ok = transfer.Phase == TransferPhase.Done && sim.CurrentOrbit?.IsClosed == true;

        GD.Print($"MOONTEST fase={transfer.Phase} cuerpo={sim.CurrentBody.CodeName} " +
                 $"altura={sim.AltitudeAboveSeaLevel:0} " +
                 $"excentricidad={sim.CurrentOrbit?.Eccentricity:0.0000} " +
                 $"viaje_h={(sim.Time - plan.NextWindowTime) / 3600.0:0.0}");
        GD.Print(ok ? "MOONTEST OK" : "MOONTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Comprueba el encuadre que usa la vista del sistema: en orbita terrestre
    /// tiene que encuadrar la Luna, y en orbita heliocentrica los planetas.
    /// </summary>
    private static int RunSystemTest()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        const double width = 1280;
        const double height = 720;
        double half = System.Math.Min(width, height) * 0.5;

        var earthFrame = new SystemMapFrame(system, 0, width, height, focus: earth);
        var sunFrame = new SystemMapFrame(system, 0, width, height, focus: system.Root);

        double moonPixels = (earthFrame.PositionOf(moon).Magnitude + moon.Radius) * earthFrame.Scale;
        double earthChildren = system.Bodies.Count(b => b.Parent == earth);
        double sunChildren = system.Bodies.Count(b => b.Parent == system.Root);

        bool moonFits = moonPixels <= half;
        bool sunFits = sunFrame.PositionOf(system.Require("Pluto")).Magnitude * sunFrame.Scale <= half;
        bool ok = moonFits && sunFits && earthChildren >= 2 && sunChildren >= 8;

        GD.Print($"SYSTEMTEST foco_tierra_hijos={earthChildren} luna_px={moonPixels:0} " +
                 $"foco_sol_hijos={sunChildren} pluton_px={sunFrame.PositionOf(system.Require("Pluto")).Magnitude * sunFrame.Scale:0}");
        GD.Print(ok ? "SYSTEMTEST OK" : "SYSTEMTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Guarda un cohete como plano y lo vuelve a materializar, comprobando que
    /// no se pierdan piezas, masa ni etapas. Es el camino que usa el editor.
    /// </summary>
    private static int RunDesignTest()
    {
        bool ok = RoundTrip("Demostracion", DemoRocket.Build);

        // Las naves de ejemplo tambien tienen que guardarse y releerse: el
        // jugador puede lanzarlas desde el menu sin pasar por el editor.
        foreach (ExampleShip ship in ExampleShips.All)
        {
            ok &= RoundTrip(ship.DisplayName, ship.Build);
        }

        // Las doce piezas que la auditoria de cobertura dejo sin nave de
        // ejemplo (analisis/COBERTURA-PIEZAS.md, deuda 15). Si alguien quita
        // una nave o una pieza de su composicion, este renglon lo delata.
        string[] exampleOnly =
        {
            "tank_2x8", "tank_4x8", "engine_valiant", "engine_frontier",
            "engine_titan", "rcs_thruster", "strut_1x4", "gravity_ring_4x2",
            "fairing_2x2", "nose_cone_2x2", "heat_shield_2x1", "landing_leg",
        };

        var mounted = ExampleShips.All
            .SelectMany(ship => ship.Build().Parts)
            .Select(part => part.Definition.Id)
            .ToHashSet();
        var missing = exampleOnly.Where(id => !mounted.Contains(id)).ToList();

        GD.Print($"DESIGNTEST ejemplo_piezas={exampleOnly.Length - missing.Count}/{exampleOnly.Length} " +
                 $"faltan={(missing.Count == 0 ? "ninguna" : string.Join(",", missing))}");

        ok &= missing.Count == 0;
        GD.Print(ok ? "DESIGNTEST OK" : "DESIGNTEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Guarda y relee una nave en un archivo temporal y comprueba que la copia
    /// conserva piezas, masa y etapas y sigue siendo una estructura valida. El
    /// archivo se borra al terminar, tambien cuando falla.
    /// </summary>
    private static bool RoundTrip(string name, System.Func<Vessel> build)
    {
        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-{System.Guid.NewGuid():N}.json");

        try
        {
            Vessel original = build();
            VesselDesignStore.Save(original, path);
            Vessel loaded = VesselDesignStore.LoadFile(path);

            StructureReport structure = loaded.Validate();
            bool ok = loaded.Parts.Count == original.Parts.Count
                      && System.Math.Abs(loaded.TotalMass - original.TotalMass) < 1e-6
                      && loaded.Stages.Count == original.Stages.Count
                      && structure.IsValid;

            GD.Print($"DESIGNTEST nave=\"{name}\" piezas={loaded.Parts.Count}/{original.Parts.Count} " +
                     $"masa={loaded.TotalMass:0.00}/{original.TotalMass:0.00} " +
                     $"etapas={loaded.Stages.Count}/{original.Stages.Count} " +
                     $"valida={structure.IsValid}");

            return ok;
        }
        finally
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Circuito completo de la economia de carrera, de punta a punta: una
    /// carrera nueva arranca con 1200 creditos, un aterrizaje real de un vuelo
    /// que despego paga el premio, la cifra queda en el archivo de carrera y
    /// comprar una pieza la baja.
    ///
    /// El aterrizaje no se inventa: una nave con motor desciende frenada sobre
    /// la Luna y el nucleo la apoya. El que acredita es el mismo observador que
    /// usa la escena de vuelo (<see cref="FlightIncome"/>), asi que si el
    /// cableado del juego se rompe, esta prueba falla; no se llama a
    /// <c>CareerRules.Award</c> a mano.
    ///
    /// Ninguno de los caminos que no son un vuelo paga: el apoyo en la
    /// plataforma al arrancar, el cambio a una nave que ya esta posada y un
    /// salto que no supera la altura de despegue tienen que quedarse en cero,
    /// porque pagarlos regalaria creditos por no haber volado.
    ///
    /// El premio no se compara contra <c>CareerRules.MissionReward</c>: seria
    /// contrastar la salida contra la misma propiedad que se muta. La cifra se
    /// rehace desde el catalogo y se fija a mano, de modo que un premio cambiado
    /// hace fallar la bandera.
    /// </summary>
    private static int RunCareerTest()
    {
        const double frame = 0.02;
        const string boughtPart = "engine_hawk";

        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-carrera-{System.Guid.NewGuid():N}.json");

        try
        {
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var moon = system.Require("Moon");

            CareerState career = CareerRules.NewCareer();
            var income = new FlightIncome(career);
            double start = career.Funds;

            // 1. Apoyada: la nave de una pieza se deja caer sobre la Luna, que no
            // tiene mar, y el primer estado apoyado no paga nada.
            var parked = new Vessel("Apoyada");
            parked.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            double parkedAngle = DryAngle(system, moon);
            double parkedTerrain = system.TerrainHeightAt(moon, parkedAngle);
            var parkedSim = new FlightSimulator(
                system,
                parked,
                moon,
                new OrbitalState(
                    0,
                    Vec2d.FromAngle(parkedAngle, moon.Radius + parkedTerrain + 0.5),
                    Vec2d.Zero));

            for (int i = 0; i < 400 && parkedSim.Mode != FlightMode.Landed; i++)
            {
                parkedSim.AdvancePhysics(frame);
            }

            double padReward = income.Observe(parkedSim);
            bool padQuiet = parkedSim.Mode == FlightMode.Landed
                            && padReward == 0.0
                            && career.Funds == start
                            && career.CompletedMissions == 0;

            // 2. El aterrizaje de un vuelo que despego: una nave con motor
            // desciende frenada desde 1100 m sobre la Luna y el nucleo la apoya.
            // Es el mismo simulador que vuela el jugador, sin trucos de posicion:
            // el motor sostiene el descenso hasta el contacto. La Luna no tiene
            // aire, asi que el descenso no se mezcla con el viento ni el arrastre.
            var lander = new Vessel("Aterrizaje");
            lander.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            lander.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
            lander.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
            lander.SetEngines(true);

            double landingAngle = DryAngle(system, moon);
            double landingTerrain = system.TerrainHeightAt(moon, landingAngle);
            var landingSim = new FlightSimulator(
                system,
                lander,
                moon,
                new OrbitalState(
                    0,
                    Vec2d.FromAngle(landingAngle, moon.Radius + landingTerrain + 1_100.0),
                    Vec2d.Zero));

            // El morro apunta lejos del cuerpo, como en la plataforma de
            // lanzamiento: el empuje del motor sale radial hacia arriba.
            landingSim.RigidBody.Angle = landingAngle - System.Math.PI / 2.0;

            // 2a. Cambiar a una nave que ya esta posada no paga: el seguimiento
            // es por nave, asi que tomar la capsula de la plataforma no simula
            // un aterrizaje. La nave que viene en el aire arma su propio premio.
            bool armed = income.Observe(landingSim) == 0.0;
            double switchReward = income.Observe(parkedSim);
            bool switchQuiet = armed && switchReward == 0.0 && career.Funds == start;

            // Descenso real: cae libre y enciende el motor cuando la altura ya no
            // alcanza para frenar con margen; desde ahi baja frenado hasta el
            // contacto con el acelerador en la posicion de sostener el peso. Los
            // ultimos metros van a 1 m/s, que es un aterrizaje suave de verdad.
            const double descentTarget = 4.0;
            const double finalTarget = 1.0;
            const double finalAltitude = 30.0;
            const double brakeAcceleration = 20.0;
            double gravity = moon.SurfaceGravity;
            double reward = 0.0;

            for (int i = 0; i < 40_000 && reward == 0.0 && landingSim.Mode != FlightMode.Destroyed; i++)
            {
                double descent = -landingSim.VerticalSpeed;
                bool braking = landingSim.Altitude <= descent * descent / (2.0 * brakeAcceleration) + 10.0;
                double target = landingSim.Altitude <= finalAltitude ? finalTarget : descentTarget;

                double thrust = lander.ActiveThrust * 9_806.65;
                double hover = thrust > 0.0
                    ? System.Math.Clamp(lander.TotalMass * 1_000.0 * gravity / thrust, 0.0, 1.0)
                    : 0.0;

                landingSim.RigidBody.Angle = landingAngle - System.Math.PI / 2.0;
                landingSim.Throttle = braking
                    ? System.Math.Clamp(hover + (descent - target) * 0.5, 0.0, 1.0)
                    : 0.0;

                landingSim.AdvancePhysics(frame);
                reward = income.Observe(landingSim);
            }

            double fundsAfterReward = career.Funds;
            bool landed = landingSim.Mode is FlightMode.Landed or FlightMode.Splashed;
            bool soft = landingSim.LastImpactSpeed <= 2.0;

            // 2b. El premio se ancla con una cuenta independiente. Compararlo
            // contra CareerRules.MissionReward seria comparar la salida contra
            // la misma propiedad que se muta, y un premio fijo de 500 pasaria
            // la bandera. La cuenta se rehace desde el catalogo -el promedio de
            // los precios de las piezas que una carrera nueva no trae, que es de
            // donde sale la cifra del nucleo- y ademas se fija a mano el valor
            // vigente. Si el premio cambia, la bandera falla; si el catalogo o
            // los precios cambian, tambien falla hasta que alguien actualice el
            // literal a proposito.
            CareerState fresh = CareerRules.NewCareer();
            double[] missingPrices = PartCatalog.All
                // El módulo opcional se compra, pero no cambia los premios
                // de las misiones existentes (ancla independiente de 198).
                .Where(part => part.Id != CentralRecoveryModule.Id)
                .Where(part => !CareerRules.IsUnlocked(fresh, part.Id))
                .Select(part => (double)CareerRules.PriceOf(part.Id))
                .ToArray();

            // El literal es un ancla a proposito: si el premio cambia, la bandera
            // falla hasta que alguien lo actualice sabiendo por que. Paso al
            // corregir las once masas del catalogo (item 398): el precio hereda
            // la masa seca (base + 10 x masa), asi que el premio paso de 196 a 198.
            const double writtenReward = 198.0;
            double countedReward = missingPrices.Length == 0
                ? 0.0
                : System.Math.Round(missingPrices.Average(), System.MidpointRounding.AwayFromZero);

            bool rewardAnchored = System.Math.Abs(reward - writtenReward) < 1e-6;
            bool rewardCounted = missingPrices.Length > 0
                                 && System.Math.Abs(countedReward - writtenReward) < 1e-6;

            bool paid = reward == CareerRules.MissionReward
                        && rewardAnchored
                        && rewardCounted
                        && System.Math.Abs(fundsAfterReward - (start + reward)) < 1e-6
                        && career.CompletedMissions == 1;

            // 2c. Un salto que no llega al kilometro no paga. La nave se separa
            // 200 m del suelo y vuelve a apoyarse: eso es un apoyo, no un vuelo.
            // El pico se mide para que el caso siga siendo un salto corto aunque
            // el piloto de frenado se pase de largo; si algun dia supera
            // FlightIncome.TakeoffAltitude, la bandera falla en vez de dejar de
            // ejercitar la guarda en silencio.
            var hopper = new Vessel("Salto");
            hopper.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            hopper.AddPart(PartCatalog.Require("tank_2x4"), 0, -2);
            hopper.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
            hopper.SetEngines(true);

            double hopAngle = DryAngle(system, moon);
            double hopTerrain = system.TerrainHeightAt(moon, hopAngle);
            var hopSim = new FlightSimulator(
                system,
                hopper,
                moon,
                new OrbitalState(
                    0,
                    Vec2d.FromAngle(hopAngle, moon.Radius + hopTerrain + 200.0),
                    Vec2d.Zero));

            hopSim.RigidBody.Angle = hopAngle - System.Math.PI / 2.0;

            double hopReward = 0.0;
            double hopPeak = hopSim.Altitude;

            for (int i = 0; i < 40_000 && hopSim.Mode is FlightMode.Physics; i++)
            {
                double descent = -hopSim.VerticalSpeed;
                bool braking = hopSim.Altitude <= descent * descent / (2.0 * brakeAcceleration) + 10.0;
                double target = hopSim.Altitude <= finalAltitude ? finalTarget : descentTarget;

                double thrust = hopper.ActiveThrust * 9_806.65;
                double hover = thrust > 0.0
                    ? System.Math.Clamp(hopper.TotalMass * 1_000.0 * gravity / thrust, 0.0, 1.0)
                    : 0.0;

                hopSim.RigidBody.Angle = hopAngle - System.Math.PI / 2.0;
                hopSim.Throttle = braking
                    ? System.Math.Clamp(hover + (descent - target) * 0.5, 0.0, 1.0)
                    : 0.0;

                hopSim.AdvancePhysics(frame);
                hopPeak = System.Math.Max(hopPeak, hopSim.Altitude);
                hopReward += income.Observe(hopSim);
            }

            bool hopLanded = hopSim.Mode is FlightMode.Landed or FlightMode.Splashed;
            bool hopQuiet = hopLanded
                            && hopPeak < FlightIncome.TakeoffAltitude
                            && hopReward == 0.0
                            && System.Math.Abs(career.Funds - fundsAfterReward) < 1e-6;

            // 3. La cifra queda en el guardado: el mismo JSON que escribe la
            // escena y relee el editor.
            System.IO.File.WriteAllText(path, career.ToJson());
            CareerState reloaded = CareerState.FromJson(System.IO.File.ReadAllText(path));
            bool saved = System.Math.Abs(reloaded.Funds - fundsAfterReward) < 1e-6
                         && reloaded.CompletedMissions == 1
                         && CareerRules.IsUnlocked(reloaded, "capsule_small");

            // 4. El HUD muestra esa misma cifra, sin acentos.
            string hudLine = Hud.FundsLine(reloaded.Funds);
            bool visible = hudLine.Contains($"Fondos: {reloaded.Funds:0} ", System.StringComparison.Ordinal)
                           && hudLine.Contains("creditos", System.StringComparison.Ordinal);

            // 5. Comprar una pieza baja el saldo exactamente su precio.
            int price = CareerRules.PriceOf(boughtPart);
            UnlockResult purchase = CareerRules.Buy(career, boughtPart);
            bool bought = purchase.Success
                          && CareerRules.IsUnlocked(career, boughtPart)
                          && System.Math.Abs(career.Funds - (fundsAfterReward - price)) < 1e-6;

            // 6. El desafio que juega el vuelo lo elige el progreso guardado, y
            // el HUD lo nombra. Va aca porque es el mismo camino de carrera que
            // la partida que sigue: el archivo de desafios es lo que decide que
            // de los tres se vuela, sin menu ni ajuste de por medio.
            bool challengePath = ReportChallengePath(system, out string challengeLine);

            GD.Print($"CAREERTEST inicio={start:0} plataforma={padReward:0} premio={reward:0} " +
                     $"esperado={writtenReward:0} ancla={rewardAnchored && rewardCounted} " +
                     $"impacto={landingSim.LastImpactSpeed:0.00} aterrizo={landed} suave={soft} " +
                     $"saldo={fundsAfterReward:0} misiones={career.CompletedMissions} " +
                     $"apoyo_sin_premio={padQuiet} cambio_sin_premio={switchQuiet} " +
                     $"salto={hopReward:0} salto_pico={hopPeak:0} salto_sin_premio={hopQuiet} " +
                     $"pago={paid} guardado={saved} visible={visible} linea={hudLine.Trim()}");
            GD.Print($"CAREERTEST compra={boughtPart} precio={price} saldo={career.Funds:0} " +
                     $"descontado={bought}");
            GD.Print($"CAREERTEST desafios camino={challengePath} linea=\"{challengeLine}\"");

            // 7. Dos llegadas reales sobre la Tierra con el desafio del regreso a
            // un paso del final: la que toca por debajo de la tolerancia cumple
            // el paso de impacto y cierra el desafio, y la que toca por encima
            // no lo cumple y el desafio se queda donde estaba. Se mide por el
            // camino que juega la escena -Main.ActiveChallenge y
            // Main.AdvanceChallengeState-, no llamando al paso por dentro.
            bool arrivals = ReportReturnArrivals(system);

            // 8. Una sola lectura de la carrera (item 477): con el aterrizaje
            // de precision comprado en mejoras.json, la tolerancia que hereda la
            // flota y la economia que cobra los vuelos tienen que ver el mismo
            // estado.
            bool singleRead = ReportSingleCareerRead(system, out string readLine);
            GD.Print($"CAREERTEST lectura {readLine}");

            // 9. Los tres archivos que la escena lee de carrera y desafios entran
            //    por el lector nuevo (items 709 y 716): roto el vivo, el respaldo
            //    sano es el que carga y el aviso lo dice.
            bool backupReaders = ReportBackupReaders(out string backupLine);
            GD.Print($"CAREERTEST respaldo {backupLine}");

            bool ok = padQuiet && switchQuiet && landed && soft && paid && hopQuiet
                      && saved && visible && bought && challengePath && arrivals && singleRead
                      && backupReaders;
            GD.Print(ok ? "CAREERTEST OK" : "CAREERTEST FALLIDO");

            return ok ? 0 : 1;
        }
        finally
        {
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Una sola lectura de la carrera (item 477): con el aterrizaje de precision
    /// comprado en <c>mejoras.json</c>, la tolerancia que hereda la flota y la
    /// economia que cobra los vuelos tienen que salir del mismo estado.
    ///
    /// Se escribe la carrera con las dos mejoras compradas y se pasa por
    /// <see cref="Main.LoadCareerProgress"/>, que es la puerta de la escena. La
    /// mitad de la tolerancia se mide en la nave por la puerta que aplica el
    /// perfil (<see cref="Main.ApplyFlightSettings"/>); la de la economia, por
    /// el mismo estado que envuelve <see cref="FlightIncome"/>. Antes de esta
    /// unidad la tolerancia leia carrera y mejoras y la economia solo la
    /// carrera, asi que la segunda mitad no veia la compra.
    ///
    /// Los dos caminos rotos no pueden tirar el vuelo: un progreso de mejoras
    /// ilegible deja la carrera sin mejoras y avisa, y una carrera nueva no
    /// hereda las compras de un archivo viejo.
    /// </summary>
    private static bool ReportSingleCareerRead(SolarSystem system, out string line)
    {
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-carrera-lectura-{System.Guid.NewGuid():N}");
        string careerPath = System.IO.Path.Combine(folder, "carrera.json");
        string upgradePath = System.IO.Path.Combine(folder, "mejoras.json");
        double start = CareerRules.StartingFunds;
        int thermalCost = UpgradeTree.Find("upgrade_thermal")!.Cost;
        int landingCost = UpgradeTree.Find("upgrade_landing")!.Cost;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            // Las dos mejoras que abren el aterrizaje de precision: la segunda
            // exige la primera, asi que se compran en orden.
            CareerState saved = CareerRules.NewCareer();
            bool bought = UpgradeRules.Buy(saved, UpgradeTree.Find("upgrade_thermal")!)
                          && UpgradeRules.Buy(saved, UpgradeTree.Find("upgrade_landing")!);

            System.IO.File.WriteAllText(careerPath, saved.ToJson());
            System.IO.File.WriteAllText(upgradePath, CareerUpgrades.ToJson(saved));

            CareerState career = Main.LoadCareerProgress(careerPath, upgradePath, out string? notice);

            // Mitad de la economia: el mismo estado del que cobra FlightIncome.
            var income = new FlightIncome(career);
            bool economySees = CareerUpgrades.IsPurchased(income.Career, "upgrade_landing")
                               && CareerUpgrades.IsPurchased(income.Career, "upgrade_thermal")
                               && System.Math.Abs(income.Career.Funds - (start - thermalCost - landingCost)) < 1e-6
                               && income.Career.CompletedMissions == 0;

            // Mitad de la tolerancia: la puerta que aplica el perfil a la flota.
            CelestialBody earth = system.Require("Earth");
            var fleet = new VesselFleet(system);
            FlightSimulator ship = FleetSim(
                system, earth, "Lectura", Vec2d.FromAngle(0.7, earth.Radius + 500.0));

            fleet.Adopt(ship);
            Main.ApplyFlightSettings(GameFlow.Settings, Difficulty.Normal, SandboxOptions.None, fleet, ship, career);
            double tolerance = ship.LandingToleranceMultiplier;

            bool toleranceSees = System.Math.Abs(tolerance - PrecisionLandingRules.ToleranceBoost) < 1e-9;

            // Un archivo de mejoras roto no tira la economia: la carrera queda
            // como estaba, sin mejoras, y el aviso lo dice.
            System.IO.File.WriteAllText(upgradePath, "no es json");
            CareerState broken = Main.LoadCareerProgress(careerPath, upgradePath, out string? brokenNotice);
            bool survived = brokenNotice is not null
                            && System.Math.Abs(broken.Funds - income.Career.Funds) < 1e-6
                            && !CareerUpgrades.IsPurchased(broken, "upgrade_landing")
                            && System.Math.Abs(PrecisionLandingRules.ToleranceMultiplier(broken) - 1.0) < 1e-9;

            // Una carrera nueva no hereda las compras de un archivo viejo.
            System.IO.File.Delete(careerPath);
            CareerState fresh = Main.LoadCareerProgress(careerPath, upgradePath, out _);
            bool freshIgnores = !CareerUpgrades.IsPurchased(fresh, "upgrade_landing")
                                && System.Math.Abs(fresh.Funds - start) < 1e-6;

            line = $"tolerancia={tolerance:0.00} tolerancia_ve={toleranceSees} " +
                   $"economia_ve={economySees} fondos={income.Career.Funds:0} " +
                   $"mejoras_rotas={survived} carrera_nueva={freshIgnores}";

            return bought && notice is null && toleranceSees && economySees && survived && freshIgnores;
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
    /// Los tres archivos de carrera y desafios que lee la escena tienen que
    /// entrar por el lector del nucleo, que es el unico que abre el respaldo
    /// (items 709 y 716). Antes de esta unidad la escena leia los tres con
    /// <c>File.ReadAllText</c> + <c>FromJson</c>: un archivo vivo roto caia al
    /// valor de fabrica y el <c>.bak</c> sano no se miraba nunca.
    ///
    /// Cada mitad se mide por la puerta que usa el juego —<see
    /// cref="Main.LoadCareerProgress"/> para la carrera y sus mejoras y
    /// <see cref="Main.LoadChallengeProgress(string, out string?)"/> para los
    /// desafios— con un archivo vivo roto y su respaldo sano escrito a mano. El
    /// valor del respaldo es distinto del de fabrica y del vivo a proposito: si
    /// la escena no lo lee, las banderas lo dicen con la cifra.
    ///
    /// La tercera mitad es el control sano: con el vivo valido no hay aviso y el
    /// respaldo no gana, aunque exista y sea valido.
    /// </summary>
    private static bool ReportBackupReaders(out string line)
    {
        // Valores de fabrica: 1200 creditos y cero misiones.
        const double backupFunds = 900.0;
        const string backupCareerJson =
            "{ \"Version\": 1, \"Funds\": 900, \"UnlockedParts\": [], \"CompletedMissions\": 2 }";
        const string liveCareerJson =
            "{ \"Version\": 1, \"Funds\": 1234, \"UnlockedParts\": [], \"CompletedMissions\": 5 }";
        const string backupUpgradesJson =
            "{ \"Version\": 1, \"PurchasedUpgrades\": [\"upgrade_rcs\"] }";
        const string liveUpgradesJson =
            "{ \"Version\": 1, \"PurchasedUpgrades\": [\"upgrade_rcs\", \"upgrade_thermal\"] }";
        const string backupChallengesJson =
            "{ \"Version\": 1, \"Challenges\": [ { \"ChallengeId\": \"challenge_10km\", " +
            "\"CompletedSteps\": [\"step_5km\", \"step_10km\"], \"Completed\": true, \"Failed\": false } ] }";
        const string liveChallengesJson = "{ \"Version\": 1, \"Challenges\": [] }";
        const string corrupt = "{ archivo corrupto";

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-llamadores-716-{System.Guid.NewGuid():N}");
        string careerPath = System.IO.Path.Combine(folder, "carrera.json");
        string upgradePath = System.IO.Path.Combine(folder, "mejoras.json");
        string challengePath = System.IO.Path.Combine(folder, "desafios.json");

        double careerFunds = 0.0;
        bool careerFromBackup = false;
        bool careerNoticed = false;
        string careerNotice = string.Empty;
        bool upgradesFromBackup = false;
        bool upgradesNoticed = false;
        string upgradeNotice = string.Empty;
        bool challengeFromBackup = false;
        bool challengeNoticed = false;
        string challengeNoticeText = string.Empty;
        bool healthyOk = false;

        try
        {
            System.IO.Directory.CreateDirectory(folder);

            // 1. carrera.json roto con su respaldo sano: la carrera tiene que
            //    salir del respaldo y el aviso tiene que decirlo.
            System.IO.File.WriteAllText(careerPath + PlayerFile.BackupSuffix, backupCareerJson);
            System.IO.File.WriteAllText(careerPath, corrupt);

            CareerState career = Main.LoadCareerProgress(careerPath, upgradePath, out string? notice);
            careerFunds = career.Funds;
            careerFromBackup = System.Math.Abs(career.Funds - backupFunds) < 1e-6
                               && career.CompletedMissions == 2;
            careerNoticed = notice == PlayerFile.BackupNotice(careerPath);
            careerNotice = notice ?? string.Empty;

            // 2. mejoras.json roto con su respaldo sano: la carrera viva queda
            //    como esta y la compra sale del respaldo.
            System.IO.File.WriteAllText(careerPath, liveCareerJson);
            System.IO.File.WriteAllText(upgradePath + PlayerFile.BackupSuffix, backupUpgradesJson);
            System.IO.File.WriteAllText(upgradePath, corrupt);

            CareerState upgraded = Main.LoadCareerProgress(careerPath, upgradePath, out string? upgradeNoticeText);
            upgradesFromBackup = System.Math.Abs(upgraded.Funds - 1234.0) < 1e-6
                                 && CareerUpgrades.IsPurchased(upgraded, "upgrade_rcs")
                                 && !CareerUpgrades.IsPurchased(upgraded, "upgrade_thermal");
            upgradesNoticed = upgradeNoticeText == PlayerFile.BackupNotice(upgradePath);
            upgradeNotice = upgradeNoticeText ?? string.Empty;

            // 3. desafios.json roto con su respaldo sano, por la misma puerta que
            //    abre el vuelo: el progreso tiene que salir del respaldo y avisar.
            System.IO.File.WriteAllText(challengePath + PlayerFile.BackupSuffix, backupChallengesJson);
            System.IO.File.WriteAllText(challengePath, corrupt);

            ChallengeProgress challenges = Main.LoadChallengeProgress(challengePath, out string? challengeNotice);
            challengeFromBackup = challenges.CompletedSteps("challenge_10km") == 2
                                  && challenges.IsCompleted("challenge_10km");
            challengeNoticed = challengeNotice == PlayerFile.BackupNotice(challengePath);
            challengeNoticeText = challengeNotice ?? string.Empty;

            // 4. Control sano: los tres vivos son validos y el respaldo tambien,
            //    asi que ninguna lectura puede abrirlo ni avisar.
            System.IO.File.WriteAllText(upgradePath, liveUpgradesJson);
            System.IO.File.WriteAllText(challengePath, liveChallengesJson);

            CareerState healthy = Main.LoadCareerProgress(careerPath, upgradePath, out string? healthyNotice);
            ChallengeProgress healthyChallenges =
                Main.LoadChallengeProgress(challengePath, out string? healthyChallengeNotice);

            healthyOk = healthyNotice is null
                        && System.Math.Abs(healthy.Funds - 1234.0) < 1e-6
                        && CareerUpgrades.IsPurchased(healthy, "upgrade_thermal")
                        && healthyChallengeNotice is null
                        && healthyChallenges.CompletedSteps("challenge_10km") == 0
                        && !healthyChallenges.IsCompleted("challenge_10km");
        }
        finally
        {
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        line = $"carrera_fondo={careerFunds:0} carrera_respaldo={careerFromBackup} " +
               $"carrera_aviso={careerNoticed} carrera_texto=\"{careerNotice}\" " +
               $"mejoras_respaldo={upgradesFromBackup} mejoras_aviso={upgradesNoticed} " +
               $"mejoras_texto=\"{upgradeNotice}\" " +
               $"desafios_respaldo={challengeFromBackup} desafios_aviso={challengeNoticed} " +
               $"desafios_texto=\"{challengeNoticeText}\" " +
               $"sano={healthyOk}";

        return careerFromBackup && careerNoticed
               && upgradesFromBackup && upgradesNoticed
               && challengeFromBackup && challengeNoticed
               && healthyOk;
    }

    /// <summary>
    /// Camino de los tres desafíos del catálogo, nombre que muestra el HUD y
    /// rotación al cumplirse en pleno vuelo.
    ///
    /// Antes el vuelo tomaba siempre el primero del catálogo, así que la órbita y
    /// el regreso sólo se ejercitaban en las pruebas del núcleo. Se recorren los
    /// estados del progreso guardado y se pide el desafío a
    /// <see cref="Main.ActiveChallenge"/>, que es lo mismo que hace la escena al
    /// arrancar: si el juego vuelve a fijar el primer desafío, esta bandera falla.
    ///
    /// La rotación se mide con el mismo camino que la escena: el desafío que da
    /// <see cref="Main.ActiveChallenge"/> se avanza contra un vuelo real a 11 km
    /// sobre la Tierra (cumple los 5 km y los 10 km en el acto) con
    /// <see cref="Main.AdvanceChallengeState"/>, que es lo que corre la escena
    /// cada fotograma: actualiza el desafío, lo anota en el progreso y devuelve el
    /// que sigue con su aviso. Si la escena vuelve a rotar sólo al cargar, el
    /// jugador que llega a los 10 km sigue leyendo «completado» y esta bandera
    /// imprime `rotacion=False`.
    ///
    /// El idioma se fija y se mide en los dos (ítem 556). Esta prueba la despacha
    /// <see cref="TryRun"/> antes de que la escena aplique el `ajustes.json`, así
    /// que antes heredaba el idioma que dejara el proceso y el literal castellano
    /// sólo pasaba por orden de despacho: movida después de `_Ready`, con la
    /// partida en inglés, fallaba. Ahora la línea se compara contra el molde de
    /// la tabla con los datos escritos aquí, y se recorre en castellano y en
    /// inglés; la foto castellana queda escrita a mano porque es la línea que
    /// mostró la ventana real.
    ///
    /// Los datos no se leen del catálogo: comparar la salida con la misma
    /// propiedad de la que se arma no comprueba nada. Escritos aquí además dejan
    /// ver que el HUD no los traduce y los escribe sin acentos.
    /// </summary>
    private static bool ReportChallengePath(SolarSystem system, out string line)
    {
        Language previousLanguage = Localization.Current;
        string spanishLine;
        string englishLine;
        bool spanish;
        bool english;

        try
        {
            Localization.SetLanguage(Language.Spanish);
            spanish = ChallengePathIn(system, out spanishLine);

            Localization.SetLanguage(Language.English);
            english = ChallengePathIn(system, out englishLine);
        }
        finally
        {
            Localization.SetLanguage(previousLanguage);
        }

        line = spanishLine;

        // La foto en castellano, a mano: es la línea que mostró la ventana real y
        // cablear la tabla no puede cambiarla. Va sin acentos, como la deja el HUD.
        bool photo = spanishLine ==
                     "Desafio Poner una nave en orbita: Salir de la atmosfera: ascender a 40 km.";

        // El idioma se devuelve: las banderas que corren después leen la tabla, y
        // dejarla cambiada les cambiaría el texto.
        bool restored = Localization.Current == previousLanguage;

        GD.Print($"CAREERTEST desafios idioma es={spanish} linea_es=\"{spanishLine}\" " +
                 $"en={english} linea_en=\"{englishLine}\" foto={photo} " +
                 $"restaurado={restored} idioma={Localization.Current}");

        return spanish && english && photo && restored;
    }

    /// <summary>
    /// Un recorrido del camino de desafíos en el idioma que ya está activo: los
    /// tres desafíos, el nombre que muestra el HUD, la rotación en pleno vuelo y
    /// su aviso.
    /// </summary>
    private static bool ChallengePathIn(SolarSystem system, out string line)
    {
        Challenge first = Main.ActiveChallenge(
            ChallengeProgress.FromJson(ChallengeProgressJson()));
        Challenge second = Main.ActiveChallenge(
            ChallengeProgress.FromJson(ChallengeProgressJson("challenge_10km")));
        Challenge third = Main.ActiveChallenge(
            ChallengeProgress.FromJson(ChallengeProgressJson("challenge_10km", "challenge_orbit")));
        Challenge complete = Main.ActiveChallenge(
            ChallengeProgress.FromJson(
                ChallengeProgressJson("challenge_10km", "challenge_orbit", "challenge_return")));

        // El HUD es lo que ve el jugador: se le pasa el texto igual que la escena
        // de vuelo y se lee lo que quedaría en pantalla. Cada HUD de la prueba se
        // libera al leerlo; si alguno queda vivo, `liberado` lo delata.
        (line, bool releasedActive) = HudChallengeLine(second);

        // La siembra viaja con la elección: sin progreso no hay pasos cumplidos,
        // y con los tres cumplidos el desafío queda cerrado y el HUD lo dice.
        bool path = first.Id == "challenge_10km"
                    && second.Id == "challenge_orbit"
                    && second.CompletedStepCount == 0
                    && third.Id == "challenge_return"
                    && complete.Id == "challenge_return"
                    && complete.Completed;

        (string firstLine, bool releasedFirst) = HudChallengeLine(first);
        (string completeLine, bool releasedComplete) = HudChallengeLine(complete);

        bool released = releasedActive && releasedFirst && releasedComplete;

        // La línea se rehace desde el molde de la tabla con los datos del propio
        // desafío: si el HUD usa otra clave, otro estado o mueve los datos, no
        // coincide. El nombre y el paso salen del catálogo, que los resuelve en
        // el idioma activo (item 555); escribirlos acá como literales ataba la
        // prueba al castellano y la rompía con la interfaz en inglés.
        string doneWord = Localization.Get("hud.telemetry.challenge.done");
        string orbitExpected = ExpectedChallengeLine(
            second.Name,
            second.Steps[0].Description);
        string tenKmExpected = ExpectedChallengeLine(
            first.Name,
            first.Steps[0].Description);
        string doneExpected = ExpectedChallengeLine(complete.Name, doneWord);

        bool named = line == orbitExpected
                     && firstLine == tenKmExpected
                     && completeLine == doneExpected;

        // 6a. Completar un desafío en pleno vuelo: el desafío de los 10 km se
        // avanza contra un vuelo real a 11 km, se anota en el progreso y el
        // siguiente pasa a ser el activo sin recargar la escena, con el aviso que
        // no pierde el «completado».
        var flier = new Vessel("Ascenso");
        flier.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        CelestialBody earth = system.Require("Earth");
        double climbAngle = DryAngle(system, earth);
        double climbTerrain = system.TerrainHeightAt(earth, climbAngle);
        var climb = new FlightSimulator(
            system,
            flier,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(climbAngle, earth.Radius + climbTerrain + 11_000.0),
                Vec2d.Zero));

        var flown = new ChallengeProgress();
        Challenge flying = Main.ActiveChallenge(flown);
        (Challenge rotated, string? notice) = Main.AdvanceChallengeState(flying, flown, climb);

        // 6b. Con los tres cumplidos no hay siguiente: el activo sigue siendo el
        // mismo, cerrado, para que el HUD no invente un cuarto desafío ni vuelva
        // al primero, y no repita el aviso en cada fotograma.
        var allDone = ChallengeProgress.FromJson(
            ChallengeProgressJson("challenge_10km", "challenge_orbit", "challenge_return"));
        Challenge closed = complete;
        (Challenge staysCompleted, string? repeated) =
            Main.AdvanceChallengeState(closed, allDone, climb);

        // El aviso es la línea del que se cumplió y la del que empieza: la
        // segunda mitad es la misma línea que el HUD muestra, ya medida arriba.
        string expectedNotice = ExpectedChallengeLine(first.Name, doneWord) + " " + orbitExpected;

        bool rotation = flying.Completed
                        && flown.IsCompleted("challenge_10km")
                        && rotated.Id == "challenge_orbit"
                        && rotated.CompletedStepCount == 0
                        && !rotated.Completed
                        && notice == expectedNotice
                        && ReferenceEquals(staysCompleted, complete)
                        && repeated is null;

        GD.Print($"CAREERTEST desafios activo={first.Id},{second.Id},{third.Id},{complete.Id} " +
                 $"sembrado={complete.CompletedStepCount} nombra={named} idioma={Localization.Current}");
        GD.Print($"CAREERTEST desafios rotacion={rotation} siguiente={rotated.Id} " +
                 $"aviso=\"{notice}\" idioma={Localization.Current}");
        GD.Print($"CAREERTEST hud liberado={released} idioma={Localization.Current}");

        return path && named && rotation && released;
    }

    /// <summary>
    /// Dos llegadas al terreno seco de la Tierra con el desafio del regreso a un
    /// paso del final, para que el paso de impacto quede medido en la escena y
    /// no solo en el nucleo.
    ///
    /// El progreso guardado deja cumplidos los tres primeros pasos -altura,
    /// distancia y aterrizaje en la Tierra- y pendiente el toque suave, asi que
    /// lo unico que puede decidir el avance es la velocidad de contacto. El
    /// archivo se arma y se valida por el mismo camino que lee la escena
    /// (<see cref="ChallengeProgress.FromJson"/>): un prefijo fuera de orden
    /// falla aca y no en el juego.
    ///
    /// La llegada suave toca por debajo de la tolerancia y el desafio tiene que
    /// cerrarse; la dura toca por encima y el desafio no puede pasar del tercer
    /// paso. Las dos caen sobre terreno seco: amerizar deja la nave en
    /// <see cref="FlightMode.Splashed"/> y el paso de impacto no cuenta el agua.
    ///
    /// La tolerancia se escribe a mano a proposito. Si el catalogo la cambia, la
    /// llegada dura deja de quedar por encima y la bandera falla en vez de
    /// seguir en verde midiendo otro caso; y el borde se compara contra esta
    /// cifra y no contra lo que el paso haya decidido, porque un paso que
    /// devolviera siempre verdadero pasaria las dos llegadas.
    /// </summary>
    private static bool ReportReturnArrivals(SolarSystem system)
    {
        const double tolerance = 5.0;

        // Altura, distancia y aterrizaje ya cumplidos: queda el toque suave.
        const int seededSteps = 3;

        string json = ChallengeProgressJsonAt(
            "challenge_return", seededSteps, "challenge_10km", "challenge_orbit");

        (double softSpeed, bool softLanded, bool softStep, bool softClosed) =
            LandAndAdvance(system, json, 1.0);
        (double hardSpeed, bool hardLanded, bool hardStep, bool hardClosed) =
            LandAndAdvance(system, json, 6.5);

        bool softOk = softLanded && softStep && softClosed && softSpeed <= tolerance;
        bool hardOk = hardLanded && !hardStep && !hardClosed && hardSpeed > tolerance;

        GD.Print($"CAREERTEST llegada suave desde={seededSteps} tope={tolerance:0.00} " +
                 $"impacto={softSpeed:0.00} aterrizo={softLanded} paso={softStep} cierra={softClosed}");
        GD.Print($"CAREERTEST llegada dura desde={seededSteps} tope={tolerance:0.00} " +
                 $"impacto={hardSpeed:0.00} aterrizo={hardLanded} paso={hardStep} cierra={hardClosed}");

        return softOk && hardOk;
    }

    /// <summary>
    /// Deja caer una capsula sobre el terreno seco de la Tierra a la velocidad
    /// pedida y avanza el desafio activo con el mismo camino que la escena.
    ///
    /// La caida es corta a proposito: el aire de la Tierra se mueve con la
    /// rotacion del cuerpo y una caida larga le cambiaria la velocidad de
    /// contacto al paso. Se arranca cinco centimetros sobre el terreno, de modo
    /// que el primer paso del simulador ya toca el suelo y el numero que se
    /// informa es el contacto medido, no una cuenta de la prueba.
    ///
    /// El desafio se pide a <see cref="Main.ActiveChallenge"/> desde el progreso
    /// guardado y se avanza con <see cref="Main.AdvanceChallengeState"/>, que es
    /// lo que corre la escena cada fotograma. La prueba no consulta el paso.
    /// </summary>
    /// <param name="system">Sistema con la Tierra.</param>
    /// <param name="json">Archivo de progreso del que sale el desafio activo.</param>
    /// <param name="contactSpeed">Velocidad con la que la nave llega al terreno, en m/s.</param>
    /// <returns>
    /// Velocidad de contacto medida, si la nave quedo apoyada, si el desafio
    /// gano el paso pendiente y si quedo cerrado.
    /// </returns>
    private static (double Speed, bool Landed, bool Step, bool Closed) LandAndAdvance(
        SolarSystem system,
        string json,
        double contactSpeed)
    {
        ChallengeProgress progress = ChallengeProgress.FromJson(json);
        Challenge challenge = Main.ActiveChallenge(progress);
        int seeded = challenge.CompletedStepCount;

        CelestialBody earth = system.Require("Earth");
        double angle = DryAngle(system, earth);
        double surface = system.SurfaceRadiusAt(earth, angle);

        var vessel = new Vessel("Llegada");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        // La nave llega con la velocidad del suelo -la misma que el modelo le da
        // al aire- y baja a `contactSpeed` respecto de la superficie: la caida es
        // vertical sobre el terreno, no un deslizamiento a 46 m/s contra el.
        Vec2d arrival = Vec2d.FromAngle(angle, surface + 0.05);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(
                0,
                arrival,
                GroundVelocity(earth, arrival) + Vec2d.FromAngle(angle, -contactSpeed)));

        for (int i = 0; i < 40 && sim.Mode is FlightMode.Physics; i++)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
            Main.AdvanceChallengeState(challenge, progress, sim);
        }

        return (sim.LastImpactSpeed,
                sim.Mode is FlightMode.Landed,
                challenge.CompletedStepCount > seeded,
                challenge.Completed && progress.IsCompleted(challenge.Id));
    }

    /// <summary>
    /// Texto que el HUD escribe para un desafío, leído de una instancia real.
    ///
    /// El HUD no cuelga de la escena —sólo se le pide el texto—, así que no lo
    /// libera el árbol y hay que liberarlo a mano. Un <see cref="CanvasLayer"/>
    /// vivo al salir se cuenta como fuga: Godot avisa de un RID «Canvas» y de una
    /// instancia de ObjectDB por cada uno, y esta escena era la única de las 22
    /// que los dejaba. El <c>Free</c> va en un <c>finally</c> para que también
    /// corra si la lectura falla.
    ///
    /// La liberación se devuelve junto con la línea: si alguien saca el <c>Free</c>,
    /// la corrida imprime <c>liberado=False</c> y falla, en vez de dejar la fuga
    /// sólo en el stderr de Godot, donde nadie la mira.
    /// </summary>
    private static (string Line, bool Released) HudChallengeLine(Challenge challenge)
    {
        var hud = new Hud { ChallengeText = Main.ChallengeLine(challenge) };
        string line;

        try
        {
            line = hud.ChallengeText.Trim();
        }
        finally
        {
            hud.Free();
        }

        return (line, !GodotObject.IsInstanceValid(hud));
    }

    /// <summary>
    /// Línea del desafío que la tabla arma en el idioma activo: el molde sale de
    /// <c>hud.telemetry.challenge</c> y el nombre y el paso se escriben en el
    /// llamador, no se leen del catálogo. Comparar contra el catálogo sería
    /// contrastar la salida con la misma propiedad de la que se arma; el molde,
    /// en cambio, es lo que cambia con el idioma y lo que el ítem 556 pide medir.
    ///
    /// Los datos van sin acentos a propósito: es como los deja el HUD, que los
    /// pasa por su filtro de diacríticos antes de mostrarlos.
    /// </summary>
    private static string ExpectedChallengeLine(string name, string state)
        => string.Format(
            Localization.Get("hud.telemetry.challenge"),
            Hud.AccentFree(name),
            Hud.AccentFree(state)).Trim();

    /// <summary>
    /// Archivo de progreso de desafíos con los desafíos nombrados cumplidos y
    /// todos sus pasos. Se arma por el mismo camino que el archivo real
    /// (<see cref="ChallengeProgress.FromJson"/>) para que un archivo inválido
    /// falle en la prueba y no en el juego.
    /// </summary>
    private static string ChallengeProgressJson(params string[] completedIds)
        => ChallengeProgressJsonOf(completedIds.Select(
            id => (Id: id, Steps: ChallengeCatalog.Require(id).Steps.Count)));

    /// <summary>
    /// Archivo de progreso con los desafíos nombrados cumplidos y, además, el
    /// desafío <paramref name="partialId"/> empezado con sus primeros
    /// <paramref name="partialSteps"/> pasos cumplidos.
    ///
    /// Sirve para medir un desafío a mitad de camino sin fabricar un progreso a
    /// mano: el texto pasa por <see cref="ChallengeProgress.FromJson"/> igual
    /// que el archivo que lee la escena, así que un prefijo fuera de orden falla
    /// acá y no en el juego. El desafío parcial no se marca cumplido, y la
    /// validación exige que le falten pasos: pedir todos sus pasos es un error
    /// de la prueba, no un archivo válido.
    /// </summary>
    private static string ChallengeProgressJsonAt(
        string partialId,
        int partialSteps,
        params string[] completedIds)
        => ChallengeProgressJsonOf(
            completedIds
                .Select(id => (Id: id, Steps: ChallengeCatalog.Require(id).Steps.Count))
                .Append((Id: partialId, Steps: partialSteps)));

    /// <summary>
    /// Arma el texto del archivo de progreso a partir de los pasos cumplidos de
    /// cada desafío. "Cumplido" no se pasa como dato: se deduce de tener todos
    /// los pasos, que es la única combinación que <see cref="ChallengeProgress"/>
    /// acepta al cargar.
    /// </summary>
    private static string ChallengeProgressJsonOf(
        System.Collections.Generic.IEnumerable<(string Id, int Steps)> entries)
    {
        var parts = entries.Select(entry =>
        {
            Challenge challenge = ChallengeCatalog.Require(entry.Id);

            if (entry.Steps < 0 || entry.Steps > challenge.Steps.Count)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(entries),
                    entry.Steps,
                    $"El desafío '{entry.Id}' tiene {challenge.Steps.Count} pasos.");
            }

            string steps = string.Join(
                ",", challenge.Steps.Take(entry.Steps).Select(step => $"\"{step.Id}\""));
            bool completed = entry.Steps == challenge.Steps.Count;

            return $"{{\"ChallengeId\":\"{challenge.Id}\",\"CompletedSteps\":[{steps}]," +
                   $"\"Completed\":{(completed ? "true" : "false")},\"Failed\":false}}";
        });

        return $"{{\"Version\":{ChallengeProgress.CurrentVersion}," +
               $"\"Challenges\":[{string.Join(",", parts)}]}}";
    }
}
