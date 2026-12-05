using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Telemetry;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Teclas del HUD que el autotest comprueba por nombre. La lista es
    /// explicita a proposito: no se puede leer <see cref="Main"/> en tiempo de
    /// ejecucion para contrastar cada tecla, asi que esta es la muestra que
    /// vigila la redaccion y el desborde. El resto de la lista se audita
    /// leyendo las teclas de <see cref="Main"/> (continuas en _Process,
    /// discretas en _UnhandledInput y en su tabla de tiempo
    /// <see cref="Main.ApplyTimeWarpKey"/>) contra el texto de controles del HUD.
    ///
    /// Las etiquetas que declaro la unidad de etiquetas (T, Coma y R del tiempo
    /// y Y, F de las acciones) estan aca para que cambiar su redaccion rompa el
    /// autotest en vez de pasar inadvertido. Shift+G se suma con el salto a la
    /// ventana: es la unica tecla de la franja que no lleva a un control directo
    /// sino a un instante calculado por el planificador.
    ///
    /// Las seis teclas fijas no figuran aca: su tecla y su frase salen de
    /// <see cref="KeyBindings.Fixed"/>, que es la misma lista que la franja, el
    /// rechazo del mapa y el despacho. Escribirlas otra vez en esta tabla
    /// obligaba a editar la prueba para mover una tecla fija, y el campo
    /// `fijas` ya las exige con la tecla y la frase de la fuente.
    /// </summary>
    private static readonly string[] HudKeys =
    {
        "Retroceso abortar",
        "Flechas izq/der ruedas",
        "Flechas arriba/abajo traslacion",
        "Shift+flechas izq/der lateral",
        "Tab destino",
        "E editor",
        "F4 revertir",
        "F5 guardar",
        "F9 cargar",
        "T sube tiempo",
        "Coma baja tiempo",
        "R tiempo real",
        "Y suelta sonda a 25 m",
        "O trasvasar arriba",
        "F paracaidas con aire",
        "F1 bitacora",
        "Shift+G ventana",
    };

    /// <summary>
    /// Linea que la franja solo muestra con un tripulante afuera. Es la unica
    /// parte condicional del texto y por eso la que cambia el alto de la franja.
    /// </summary>
    private const string HudEvaBlock = "EVA afuera: W/S empujar   A/D girar; la nave no responde";

    /// <summary>
    /// Aviso con el que se mide el rectangulo del aviso del HUD. Es una frase
    /// real del vuelo (<see cref="SelfTest.Click"/> la espera literal), asi que
    /// el ancho medido es el de un aviso que el jugador ve y no el de una
    /// cadena de relleno.
    /// </summary>
    private const string HudNoticeProbe = "Paracaidas 2x1: Desplegar paracaidas.";

    /// <summary>
    /// Palabras que delatan una franja sin traducir. El item 417 dejo escrito a
    /// mano lo que rodea a las teclas, asi que en ingles la franja mezclaba
    /// etiquetas de tecla traducidas con frases en castellano. La lista es la
    /// que nombra el item 422: si alguna vuelve a aparecer con el idioma en
    /// ingles, la prueba la imprime en vez de dejarla pasar.
    ///
    /// No incluye las palabras de la linea de EVA ni las de la telemetria: la
    /// linea de EVA es parte de la franja y se vigila con
    /// <see cref="HudEnglishBandWords"/>, y el resto es el bloque que sigue.
    /// </summary>
    private static readonly string[] HudSpanishBandWords =
    {
        "acelerador",
        "giro",
        "ruedas",
        "etapa",
        "lanzar",
        "abortar",
        "tiempo",
        "destino",
        "traslacion",
        "paracaidas",
        "trasvasar",
        "editor",
    };

    /// <summary>
    /// Frases que la franja tiene que mostrar en ingles, leidas de la tabla con
    /// el idioma ya en ingles. No es una lista de palabras escrita a mano: si
    /// una clave cambia de texto, la guarda sigue a la tabla y no queda
    /// vigilando una cadena vieja.
    ///
    /// Las dos claves con cifra se formatean aca con el mismo valor que usa la
    /// franja, porque el texto que se busca es el que ve el jugador.
    /// </summary>
    private static string[] HudEnglishBandWords()
    {
        string[] keys =
        {
            "hud.controls.throttle",
            "hud.controls.turn",
            "hud.controls.wheels",
            "hud.controls.stage",
            "hud.controls.launch",
            "hud.controls.abort",
            "hud.controls.timeUp",
            "hud.controls.timeDown",
            "hud.controls.realTime",
            "hud.controls.ascent",
            "hud.controls.map",
            "hud.controls.system",
            "hud.controls.target",
            "hud.controls.zoom",
            "hud.controls.node",
            "hud.controls.prograde",
            "hud.controls.radial",
            "hud.controls.clear",
            "hud.controls.execute",
            "hud.controls.transfer",
            "hud.controls.window",
            "hud.controls.translate",
            "hud.controls.lateral",
            "hud.controls.parachute",
            "hud.controls.ship",
            "hud.controls.dockedTransfer",
            "hud.controls.pumpAbove",
            "hud.controls.partClick",
            "hud.controls.editor",
            "hud.controls.revert",
            "hud.controls.surfaceJump",
            "hud.controls.log",
            "hud.controls.save",
            "hud.controls.load",
            "hud.controls.audio",
            "hud.controls.pause",
            "hud.controls.evaHint",
            "hud.controls.eva",
        };

        var words = keys.Select(key => Localization.Get(key)).ToList();

        words.Add(string.Format(
            Localization.Get("hud.controls.probe"),
            DockingRules.ProbeSpawnDistance));
        words.Add(string.Format(
            Localization.Get("hud.controls.orbitJump"),
            Teleport.DefaultOrbitAltitude / 1000));

        return words.ToArray();
    }

    /// <summary>
    /// Palabras castellanas que la telemetria no puede mostrar con el idioma en
    /// ingles. Son las del item 424: la etiqueta de cada linea y las palabras de
    /// estado que el jugador lee en vuelo. Si alguna aparece, la prueba la
    /// imprime en vez de dejarla pasar.
    ///
    /// No estan "EVA" ni "RCS": son siglas que se escriben igual en los dos
    /// idiomas y sus claves conservan el mismo texto, como `hud.controls.eva`
    /// desde el item 450. En su lugar se vigilan las palabras que si cambian,
    /// "propelente" y "rumbo".
    /// </summary>
    private static readonly string[] HudSpanishTelemetryWords =
    {
        "Modo",
        "Combustible",
        "Velocidad",
        "Carga térmica",
        "Consumo",
        "Altura",
        "apoyada",
        "vuelo",
        "orbita",
        "Nodo",
        "Destino",
        "Mision",
        "propelente",
        "rumbo",
        "quema",
        "viaje",
        "sin plan",
        "masa ",
        "empuje",
        "energia",
        "generacion",
        "calor max",
        "altura max",
        "velocidad max",
        "tolerancia",
    };

    /// <summary>
    /// Palabras castellanas que delatan un texto del nucleo sin traducir en la
    /// familia `ingles_nucleo`: la torre, el destino sin plan y las dos fases de
    /// los pilotos automaticos, que son las frases que el nucleo publicaba en
    /// espanol y el HUD solo republicaba. Desde el item 427 el nucleo devuelve
    /// clave o dato y la frase entera vive en la tabla, asi que con el idioma en
    /// ingles no puede quedar ninguna de estas.
    /// </summary>
    private static readonly string[] HudSpanishCoreWords =
    {
        "Torre",
        "armada",
        "sin poder abortar",
        "no responde a los controles",
        "no se puede abortar",
        "Destino",
        "sin plan",
        "hace falta estar en orbita",
        "Piloto",
        "en espera",
        "Transferencia",
        "esperando ventana",
    };

    /// <summary>
    /// Arranques en ingles que la telemetria tiene que mostrar, leidos de la
    /// tabla con el idioma ya en ingles: de cada clave se toma el texto hasta el
    /// primer hueco. No es una lista de palabras escrita a mano, asi que si una
    /// clave cambia de redaccion la guarda la sigue y no queda vigilando una
    /// cadena vieja. "apoapsis" y "periapsis" no estan: se escriben igual en los
    /// dos idiomas y su clave conserva el mismo texto.
    /// </summary>
    private static string[] HudEnglishTelemetryWords()
    {
        string[] keys =
        {
            "hud.telemetry.altitude",
            "hud.telemetry.speed",
            "hud.telemetry.orbit.none",
            "hud.telemetry.node",
            "hud.telemetry.target",
            "hud.telemetry.mission",
            "hud.telemetry.mode",
            "hud.telemetry.mode.flight",
            "hud.telemetry.mode.landed",
            "hud.telemetry.fuel",
            "hud.telemetry.motorFuelRate",
            "hud.telemetry.stage",
            "hud.telemetry.thermal",
            "hud.telemetry.eva",
        };

        // Se pide con el idioma en ingles y se devuelve el que estaba: la guarda
        // no depende de en que idioma la llamen.
        Language current = Localization.Current;
        Localization.SetLanguage(Language.English);

        string[] words = keys
            .Select(key => Localization.Get(key))
            .Select(value => value.Split('{')[0])
            .Distinct()
            .ToArray();

        Localization.SetLanguage(current);

        return words;
    }

    /// <summary>
    /// Textos que las marcas del HUD tienen que mostrar en ingles, leidos de la
    /// tabla con el idioma ya en ingles y con las cifras de esta corrida: el
    /// porcentaje de la pieza danada, el nombre de la nave invitada y la masa
    /// resultante del acople. No es una lista escrita a mano, asi que si una
    /// clave cambia de redaccion la guarda la sigue; y como las tres frases con
    /// cifras se arman con el mismo formato de la tabla, la unidad y el orden
    /// de las palabras tambien quedan vigilados.
    /// </summary>
    private static string[] EnglishMarkPhrases(int damagePercent, string guestName, double mass)
    {
        Language current = Localization.Current;
        Localization.SetLanguage(Language.English);

        string[] phrases =
        {
            Localization.Get("hud.marks.autopilot"),
            Localization.Get("hud.marks.anchor"),
            string.Format(Localization.Get("hud.marks.damage"), HudDamagePart, damagePercent),
            MarkPrefix(Localization.Get("hud.marks.descent")),
            Localization.Get("hud.marks.dock.range"),
            string.Format(Localization.Get("hud.marks.docked"), guestName, mass),
            Localization.Get("hud.phase.burn.waiting"),
            Localization.Get("hud.phase.transfer.waitWindow"),
        };

        Localization.SetLanguage(current);

        return phrases;
    }

    /// <summary>
    /// Arranque de una frase de la tabla: el texto hasta el primer hueco, sin el
    /// salto de linea del comienzo. Es lo que se busca en el texto medido cuando
    /// la frase lleva cifras que produce el vuelo.
    /// </summary>
    private static string MarkPrefix(string value) => value.Split('{')[0].Trim();

    /// <summary>
    /// Los cuatro estados de la linea de descenso en ingles, leidos de la tabla
    /// con el idioma ya en ingles. Uno de ellos tiene que estar en el texto
    /// medido, y la prueba no elige cual: depende de la velocidad del vuelo.
    /// </summary>
    private static string[] EnglishDescentStates()
    {
        Language current = Localization.Current;
        Localization.SetLanguage(Language.English);

        string[] states =
        {
            Localization.Get("hud.marks.descent.braking"),
            Localization.Get("hud.marks.descent.near"),
            Localization.Get("hud.marks.descent.above"),
            Localization.Get("hud.marks.descent.ascending"),
        };

        Localization.SetLanguage(current);

        return states;
    }

    /// <summary>
    /// Palabras castellanas que delatan una marca del HUD sin traducir. Son las
    /// del item 425: la marca del piloto de ascenso, la de anclaje y la de dano
    /// de la linea de modo, la linea de descenso, la de acople y la fase de los
    /// dos pilotos automaticos. Si alguna aparece con el idioma en ingles, la
    /// prueba la imprime en vez de dejarla pasar.
    ///
    /// "Capsula" no esta: el nombre de la pieza es un dato que el catalogo
    /// publica tal cual, y traducirlo seria inventar un nombre que el juego no
    /// tiene. En su lugar la prueba exige que se conserve, en los dos idiomas.
    /// </summary>
    private static readonly string[] HudSpanishMarkWords =
    {
        "piloto",
        "automatico",
        "anclada",
        "dano",
        "Descenso",
        "Acople",
        "en espera",
        "esperando",
    };

    /// <summary>
    /// Nombres de los enums de fase que la telemetria llegaba a imprimir tal
    /// cual. El HUD escribe en castellano: si alguno vuelve a aparecer en el
    /// texto medido, la prueba lo delata como texto en ingles que el jugador no
    /// tiene por que entender.
    /// </summary>
    private static readonly string[] EnglishPhaseNames =
    {
        "Waiting",
        "Align",
        "Burn",
        "Done",
        "Aborted",
        "WaitWindow",
        "Departure",
        "Coast",
        "Targeting",
        "Capture",
    };

    /// <summary>
    /// Arranque de la linea de descenso de la telemetria. Se busca en el texto
    /// medido: la linea aparece con aire y desaparece en el vacio, y esa es la
    /// parte condicional que el autotest vigila.
    /// </summary>
    private const string HudDescentLine = "Descenso:";

    /// <summary>
    /// Arranque de la linea de aletas de la telemetria. Es la linea que la
    /// franja solo muestra cuando la nave lleva una aleta: su ancho se medía
    /// como argumento de caracteres porque ningún vuelo medido llevaba la pieza,
    /// así que ahora un vuelo con aleta lo mide de verdad.
    /// </summary>
    private const string HudFinLine = "Aletas:";

    /// <summary>
    /// Estado más largo de la linea de aletas: el del alabeo pedido. Se busca en
    /// el texto medido para que la medición sea del ancho real de la variante
    /// más ancha y no de una más corta que no es la que ve el jugador.
    /// </summary>
    private const string HudFinSweep = "alabeando izq";

    /// <summary>
    /// Arranque de la linea de energia. Antes la carga solo se publicaba dentro
    /// del bloque de ruedas, asi que una nave con bateria y sin ruedas no tenia
    /// ninguna lectura. La linea ahora es propia y se mide con el texto real.
    /// </summary>
    private const string HudEnergyLine = "Energia: ";

    /// <summary>
    /// Arranque de la linea del booster solido. La linea existia desde que el
    /// HUD nombro la ignicion unica, pero ninguna medicion la cubria: el ancho
    /// de la variante mas larga era un argumento de caracteres, como paso con
    /// las aletas. Es la deuda 14 de COBERTURA-PIEZAS.
    /// </summary>
    private const string HudBoosterLine = "Booster solido ";

    /// <summary>Arranque de la linea de la sonda sin tripulacion.</summary>
    private const string HudProbeLine = "Sonda: ";

    /// <summary>Arranque de la linea de los propulsores RCS.</summary>
    private const string HudRcsLine = "RCS: ";

    /// <summary>Arranque de la linea del anillo de gravedad.</summary>
    private const string HudRingLine = "Anillo: ";

    /// <summary>
    /// Arranque de la linea del paracaidas. La pieza no tenia lectura en vuelo:
    /// el despliegue se anunciaba una vez y el aviso se borraba a los cinco
    /// segundos. La linea aparece con la pieza unida y dice si esta plegada o
    /// desplegada.
    /// </summary>
    private const string HudParachuteLine = "Paracaidas: ";

    /// <summary>
    /// Arranque de la linea de la torre de escape. La pieza solo se nombraba en
    /// el aviso del aborto, asi que el jugador no veia si seguia armada. La
    /// linea aparece mientras la pieza exista en la nave, unida o desprendida,
    /// que es como el nucleo deriva el uso unico.
    /// </summary>
    private const string HudTowerLine = "Torre: ";

    /// <summary>
    /// Arranque de la linea del carenado. La separacion solo se anunciaba en el
    /// momento del toque; despues no habia forma de saber si el carenado seguia
    /// puesto. La linea publica el estado y la velocidad de separacion que usa
    /// el vuelo.
    /// </summary>
    private const string HudFairingLine = "Carenado: ";

    /// <summary>
    /// Etiqueta de la senal de acople en la telemetria. Se busca en el texto
    /// medido: la linea es condicional, y su ausencia sin puerto propio o sin
    /// otra nave en rango es tan parte de la regla como su presencia cuando
    /// aplica.
    /// </summary>
    private const string HudDockingLine = "Acople: ";

    /// <summary>
    /// Sufijo de anclaje de la linea de modo, con sus tres espacios, igual que
    /// la marca del piloto. Se busca en el texto medido: la marca es
    /// condicional y su ausencia en un vuelo sin anclar es tan parte de la
    /// regla como su presencia en uno anclado.
    /// </summary>
    private const string HudAnchorMark = "   [anclada]";

    /// <summary>
    /// Sufijo del piloto de ascenso. Se usa junto con la marca de anclaje para
    /// comprobar que los dos condicionales conviven en la misma linea de modo.
    /// </summary>
    private const string HudAutopilotMark = "[piloto automatico]";

    /// <summary>
    /// Marca condicional de dano de la linea de modo. Se busca en el texto
    /// medido: con una pieza unida por debajo del umbral tiene que estar, y con
    /// la nave entera tiene que faltar.
    /// </summary>
    private const string HudDamageMark = "[dano:";

    /// <summary>
    /// Nombre sin acentos de la capsula que usa el caso de dano. El HUD quita
    /// las tildes del DisplayName ("Capsula pequena").
    /// </summary>
    private const string HudDamagePart = "Capsula pequena";

    /// <summary>
    /// Comprueba que la franja de controles y la etiqueta de telemetria del HUD
    /// entren en el viewport. En la franja, en los dos estados que cambian su
    /// alto: sin tripulante afuera y con la linea de EVA agregada. En la
    /// telemetria, en cuatro vuelos reales: descenso con paracaidas desplegado,
    /// descenso sin paracaidas, descenso en la Luna, donde la linea de descenso
    /// no tiene que aparecer, y descenso con aleta, que es el unico que muestra
    /// la linea de aletas y el que mide su ancho de verdad.
    ///
    /// Se miden las etiquetas reales de <see cref="Hud"/> con la fuente del
    /// tema, no una estimacion: el texto viejo de la franja se salia de 1280 px
    /// y nadie lo noto porque el ancho daba igual hasta que la fuente lo hacia
    /// crecer. Un cambio futuro de fuente, de tamano de ventana o de texto
    /// vuelve a inclinar esta prueba antes que la pantalla del jugador.
    ///
    /// Tambien comprueba que la linea de EVA aparezca solo con el tripulante
    /// afuera: si el texto la mostrara de entrada, el alto medido no seria el
    /// del estado sin EVA y la prueba estaria midiendo otra cosa.
    ///
    /// Y mide la franja otra vez con el idioma en ingles: las frases que rodean
    /// a las teclas pasaron a la tabla en el item 422, asi que con el idioma en
    /// ingles no puede quedar ninguna palabra en castellano de las que nombra
    /// ese item, y las frases que declara la tabla tienen que estar. La vuelta
    /// al espanol se compara contra la medida de arriba: cablear la tabla no
    /// cambio el texto que el jugador ya leia.
    ///
    /// Y comprueba la marca de anclaje sobre el mismo vuelo: las bases
    /// planetarias existen en el nucleo pero el HUD no las nombraba, asi que
    /// anclar no cambiaba nada visible. El mismo vuelo apoyado se mide anclado
    /// y suelto, con el piloto de ascenso emitiendo su marca en el primer caso
    /// para que los dos sufijos tengan que convivir en la linea de modo.
    ///
    /// El paracaidas se suma a la lista de piezas medidas: el mismo vuelo se
    /// mide plegado y desplegado, con la linea ausente al desprender la pieza,
    /// y su ancho se mide con la fuente del tema como el de las demas.
    ///
    /// El booster solido es la ultima pieza medida: sin encender, encendido y
    /// agotado, con el estado que deduce el nucleo de la pieza y de su carga, y
    /// la linea ausente al desprenderla. Cierra la deuda 14 de COBERTURA-PIEZAS,
    /// que era la unica linea del frente de sistemas sin medicion.
    /// </summary>
    /// <summary>
    /// Arranca el autotest del HUD despues de _Ready.
    ///
    /// Antes corria dentro de `Main._Ready`, antes de que la escena armara su
    /// renderizador (Main.cs:213 corre antes que Main.cs:266). La medicion en
    /// pixeles del item 612 -cuantos pixeles de nave quedan en el centro de
    /// camara- necesita un cuadro dibujado con la banda puesta, y eso solo existe
    /// unos cuadros despues.
    /// </summary>
    internal static async void StartHudSelfTest()
    {
        int result;
        try
        {
            result = await RunHudTest();
        }
        catch (System.Exception error)
        {
            // Una excepcion despues de un await no tiene quien la reciba: la
            // escena seguiria girando y el lanzador la cortaria sin veredicto.
            GD.Print($"HUDTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            result = 1;
        }

        // La escena real arrancó el bucle de audio, también con el driver
        // Dummy. Detén el vuelo y suelta los streams antes de salir: el
        // mezclador retiene los playbacks hasta su siguiente actualización.
        if (Engine.GetMainLoop() is SceneTree tree && tree.CurrentScene is Main main)
        {
            main.SetProcess(false);
            bool hadPlayback = false;
            foreach (var audio in main.GetChildren().OfType<AudioSystem>())
            foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>())
            {
                hadPlayback |= player.Stream is not null;
                player.Stop();
                player.Stream = null;
            }

            if (hadPlayback)
            {
                // Tiempo real: el banco también admite --fixed-fps, que puede
                // avanzar muchos cuadros simulados antes de mezclar audio.
                ulong deadline = Time.GetTicksMsec() + 100;
                do
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                while (Time.GetTicksMsec() < deadline);
            }
        }

        Quit(result);
    }

    private static async System.Threading.Tasks.Task<int> RunTelemetryReadoutTest(string mode)
    {
        Vector2I size = mode switch
        {
            "720es" => new(1280, 720),
            "1080en" => new(1920, 1080),
            "960es" => new(960, 540),
            _ => throw new System.ArgumentException("Tamaño de telemetría desconocido: " + mode),
        };
        bool es = mode != "1080en";
        Localization.SetLanguage(es ? Language.Spanish : Language.English);
        string folder = System.Environment.GetEnvironmentVariable("ORS_QA_HUD_TELEMETRY_OUT")
            ?? throw new System.InvalidOperationException("Falta la carpeta de evidencias del HUD.");
        if (DisplayServer.GetName() == "headless")
            throw new System.InvalidOperationException("El HUD de telemetría exige un framebuffer nativo.");

        var tree = (SceneTree)Engine.GetMainLoop();
        Node parent = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        var viewport = new SubViewport
        {
            Size = size,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        var world = DefaultSolarSystem.Create();
        var body = world.Require("Earth");
        var vessel = DemoRocket.Build();
        vessel.SetEngines(true);
        var p = new Vec2d(body.Radius + 12_000, 0);
        var sim = new FlightSimulator(world, vessel, body,
            new OrbitalState(0, p, new Vec2d(-825, GroundVelocity(body, p).Y)));
        sim.RigidBody.Angle = -System.Math.PI / 2;
        sim.Throttle = 0.35;
        double before = vessel.FuelMass;
        sim.AdvancePhysics(0.3);
        double applied = sim.MotorFuelRate;
        Require(applied > 0 && vessel.FuelMass < before && sim.PeakTemperature > 0 && sim.Mode == FlightMode.Physics,
            "El escenario no produjo consumo efectivo y calentamiento de reentrada.");

        var renderer = new WorldRenderer { Sim = sim };
        var hud = new Hud { Sim = sim, Vessel = vessel };
        parent.AddChild(viewport);
        viewport.AddChild(renderer);
        viewport.AddChild(hud);

        try
        {
            var fired = await VerifyFrame("motor");
            sim.Throttle = 0;
            double remaining = vessel.FuelMass;
            sim.AdvancePhysics(0.02);
            Require(sim.MotorFuelRate == 0 && vessel.FuelMass == remaining,
                "Al cortar cambió la reserva o quedó un consumo del cuadro anterior.");
            var cut = await VerifyFrame("corte");
            await VerifyContact("luna", world.Require("Moon"), false);
            await VerifyContact("agua", body, true);
            GD.Print($"HUDTELEMETRY OK modo={mode} raster={size.X}x{size.Y} logico={viewport.Size.X}x{viewport.Size.Y} " +
                $"ventana={tree.Root.Size.X}x{tree.Root.Size.Y} consumoKg={applied * 1000:F1} corteKg={sim.MotorFuelRate * 1000:F1} " +
                $"calor={sim.PeakTemperature:F1} encuadres={fired.Width}x{fired.Height}|{cut.Width}x{cut.Height}");
            return 0;
        }
        finally
        {
            parent.RemoveChild(viewport);
            viewport.QueueFree();
        }

        static void Require(bool ok, string issue)
        {
            if (!ok) throw new System.InvalidOperationException(issue);
        }

        async System.Threading.Tasks.Task VerifyContact(string scene, CelestialBody target, bool water)
        {
            double angle = Enumerable.Range(0, 720).Select(i => i * System.Math.Tau / 720)
                .First(a => world.IsWaterAt(target, a) == water);
            var capsule = new Vessel("Cápsula de contacto");
            capsule.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            var pos = Vec2d.FromAngle(angle, world.SurfaceRadiusAt(target, angle) + 1);
            var landing = new FlightSimulator(world, capsule, target,
                new OrbitalState(0, pos, GroundVelocity(target, pos) - pos.Normalized));
            landing.RigidBody.Angle = angle - System.Math.PI / 2;
            for (int i = 0; i < 500 && landing.Mode == FlightMode.Physics; i++)
                landing.AdvancePhysics(.02);
            Require(landing.Mode == (water ? FlightMode.Splashed : FlightMode.Landed)
                && landing.LastContact.HasValue, "No se produjo un contacto físico real.");
            var contact = landing.LastContact!.Value;
            renderer.Sim = landing;
            hud.Sim = landing;
            hud.Vessel = capsule;
            for (int i = 0; i < 4; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            var (readout, box) = hud.MeasureTelemetry();
            string expected = string.Format(Localization.Get(water
                ? "hud.telemetry.contact.water" : "hud.telemetry.contact.ground"),
                contact.ImpactSpeed, contact.NominalTolerance);
            var view = new Vector2(size.X, size.Y);
            (Rect2 strip, _) = hud.MeasureTelemetryStrip();
            Require(readout.Contains(expected, System.StringComparison.Ordinal)
                && InsideScreen(box, view) && InsideScreen(strip, view)
                && !strip.HasPoint(view * .5f), "Informe de contacto ausente o fuera de pantalla.");
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = viewport.GetTexture().GetImage();
            Require(image is not null && image.GetSize() == size
                && image.SavePng(System.IO.Path.Combine(folder, mode + "-" + scene + ".png")) == Error.Ok,
                "No se pudo guardar la captura de contacto.");
            GD.Print($"HUDCONTACT OK modo={mode} caso={scene} impacto={contact.ImpactSpeed:F3} nominal={contact.NominalTolerance:F3}");
        }

        async System.Threading.Tasks.Task<(int Width, int Height)> VerifyFrame(string scene)
        {
            for (int i = 0; i < 4; i++)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            var (text, bounds) = hud.MeasureTelemetry();
            var view = new Vector2(size.X, size.Y);
            string stock = string.Format(Localization.Get("hud.telemetry.fuel"), vessel.FuelMass, vessel.TotalMass, vessel.DeltaV);
            string use = string.Format(Localization.Get("hud.telemetry.motorFuelRate"), sim.MotorFuelRate * 1000.0);
            string heat = string.Format(Localization.Get("hud.telemetry.thermal"), sim.PeakTemperature);
            var pass = sim.ActiveAtmosphericPass;
            Require(pass.HasValue && pass.Value.PeakDragAcceleration > 0
                && pass.Value.PeakDynamicPressureKPa > 0, "No se registró la pasada atmosférica.");
            string atmosphere = string.Format(Localization.Get("hud.telemetry.atmosphere"),
                FlightEnvelope.DynamicPressureKPa(sim)!.Value,
                pass!.Value.PeakDragAcceleration / MathUtil.G0);
            Require(text.Contains(stock, System.StringComparison.Ordinal)
                && text.Contains(use + " · " + heat, System.StringComparison.Ordinal)
                && text.Contains(atmosphere, System.StringComparison.Ordinal)
                && InsideScreen(bounds, view),
                $"Falta una lectura completa o sale del área de {size.X}x{size.Y}: {Flatten(text)}");
            (Rect2 strip, _) = hud.MeasureTelemetryStrip();
            Require(InsideScreen(strip, view) && !strip.HasPoint(view * 0.5f),
                "La banda tapa el centro de navegación o invade el borde.");

            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = viewport.GetTexture().GetImage();
            Require(image is not null && image.GetSize() == size,
                "El PNG no tiene el tamaño real de la medición.");
            Require(image!.SavePng(System.IO.Path.Combine(folder, mode + "-" + scene + ".png")) == Error.Ok,
                "No se pudo guardar la captura nativa.");
            return ((int)bounds.Size.X, (int)bounds.Size.Y);
        }
    }

    /// <summary>
    /// Autotest del HUD: franja de controles, telemetria, banda de la telemetria
    /// y lineas de cada sistema.
    ///
    /// <para>
    /// Es asincrono por una sola razon: la ultima medicion -los pixeles de nave
    /// que quedan en el centro de camara (item 612)- se hace sobre una captura del
    /// viewport y necesita que el motor dibuje la banda y la nave. El resto de las
    /// mediciones son de fuente y rectangulos y no esperan nada.
    /// </para>
    /// </summary>
    private static async System.Threading.Tasks.Task<int> RunHudTest()
    {
        string? instrumentMode = System.Environment.GetEnvironmentVariable("ORS_QA_HUD_TELEMETRY_MODE");
        if (!string.IsNullOrEmpty(instrumentMode))
            return await RunTelemetryReadoutTest(instrumentMode);

        const double frame = 0.02;

        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        var vessel = new Vessel("Hud");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        // La Luna no tiene mar, asi que el angulo cero es suelo firme y la
        // capsula se apoya en el primer paso. El HUD solo lee el vuelo; el
        // cuerpo elegido no cambia la franja, pero el apoyo si hace falta para
        // abrir la escotilla y tener la linea de EVA.
        const double angle = 0.0;
        double terrain = system.TerrainHeightAt(moon, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(0, Vec2d.FromAngle(angle, moon.Radius + terrain + 0.5), Vec2d.Zero));

        for (int i = 0; i < 400 && sim.Mode != FlightMode.Landed; i++)
        {
            sim.AdvancePhysics(frame);
        }

        // La tripulacion se crea igual que en la escena: una plaza por capacidad.
        CrewRoster roster = CrewRoster.Of(vessel);
        int capacity = vessel.Parts.Where(part => part.Attached)
            .Sum(part => part.Definition.CrewCapacity);

        for (int i = 0; i < capacity; i++)
        {
            roster.Add(new CrewMember($"Tripulante {i + 1}"));
        }

        var hud = new Hud { Sim = sim, Vessel = vessel };

        // Cuelga de la escena que corre el autotest, no de la raiz: mientras
        // arranca la escena la raiz todavia esta armando sus hijos y rechaza
        // cualquier alta. El HUD necesita estar en el arbol para que _Ready
        // cree su etiqueta y para medir contra el viewport real.
        var tree = (SceneTree)Engine.GetMainLoop();
        Node parent = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        parent.AddChild(hud);

        // El viewport real de la escena: es lo que el jugador tiene delante y
        // lo que un cambio de tamano de ventana mueve.
        Vector2 viewport = hud.GetViewport().GetVisibleRect().Size;

        (string text, Rect2 bounds) = hud.MeasureControls();
        bool fitsWithoutEva = InsideScreen(bounds, viewport);
        bool evaHidden = !text.Contains(HudEvaBlock);
        string[] missingWithoutEva = HudKeys.Where(key => !text.Contains(key)).ToArray();

        CrewMember? member = roster.Members.FirstOrDefault();
        bool exited = member is not null && EvaRules.Exit(sim, member);

        (string evaText, Rect2 evaBounds) = hud.MeasureControls();
        bool fitsWithEva = InsideScreen(evaBounds, viewport);
        bool evaShown = evaText.Contains(HudEvaBlock);
        bool tallerWithEva = evaBounds.Size.Y > bounds.Size.Y;
        string[] missingWithEva = HudKeys.Where(key => !evaText.Contains(key)).ToArray();

        GD.Print($"HUDTEST ancho={Measure(bounds.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(bounds.Size.Y)}/{Measure(viewport.Y)} " +
                 $"lineas={LineCount(text)} con_eva=0 entra={fitsWithoutEva} " +
                 $"sin_bloque_eva={evaHidden}");
        GD.Print($"HUDTEST ancho={Measure(evaBounds.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(evaBounds.Size.Y)}/{Measure(viewport.Y)} " +
                 $"lineas={LineCount(evaText)} con_eva=1 entra={fitsWithEva} " +
                 $"salida={exited} bloque_eva={evaShown} mas_alto={tallerWithEva}");

        string missing = string.Join(" | ", missingWithoutEva.Concat(missingWithEva).Distinct());

        // Las teclas fijas que la franja escribe salen de la lista unica
        // (`KeyBindings.Fixed`, la misma que alimenta `KeyBindings.Reserved` y
        // el rechazo del mapa). Se contrastan contra el texto medido y contra la
        // lista entera (`Fixed.All`, no una copia de las seis): si una tecla
        // se mueve en la lista y la franja no la sigue, o si una constante nueva
        // no llega a la franja, la que falta se imprime en `fijas` en vez de
        // pasar inadvertida.
        (string Key, string Phrase)[] fixedKeys =
        {
            (KeyBindings.Fixed.Ascent, Localization.Get("hud.controls.ascent")),
            (KeyBindings.Fixed.Map, Localization.Get("hud.controls.map")),
            (KeyBindings.Fixed.SystemView, Localization.Get("hud.controls.system")),
            (KeyBindings.Fixed.OrbitJump, string.Format(
                Localization.Get("hud.controls.orbitJump"), Teleport.DefaultOrbitAltitude / 1000)),
            (KeyBindings.Fixed.SurfaceJump, Localization.Get("hud.controls.surfaceJump")),
            (KeyBindings.Fixed.Audio, Localization.Get("hud.controls.audio")),
        };
        string[] fixedOutside = fixedKeys
            .Where(pair => !KeyBindings.IsReserved(pair.Key)
                           || !text.Contains($"{pair.Key} {pair.Phrase}"))
            .Select(pair => pair.Key)
            .Concat(KeyBindings.Fixed.All
                .Where(entry => !KeyBindings.IsReserved(entry.Key)
                                || !text.Contains($"{entry.Key} "))
                .Select(entry => entry.Key))
            .Distinct()
            .ToArray();
        bool fixedOk = fixedOutside.Length == 0;

        // El despacho de las teclas fijas se recorre, no se escribe: cada nombre
        // de `KeyBindings.Fixed` tiene que resolver su rol y tener entrada en la
        // tabla de despacho de `Main`. Antes cada constante estaba escrita a
        // mano aca, en `Main` y en `KeyBindings.Reserved`, y un `switch` sin
        // `default` atendia tres de los seis roles: una septima tecla compilaba,
        // quedaba reservada y no hacia nada, sin que ninguna linea lo dijera
        // (hallazgo 6 de `REVISION-501.md`).
        //
        // Las dos puertas con funcion propia (la vista y el silencio) siguen
        // despachando la tecla de la constante, no un literal. Con `Fixed` en
        // sus valores de fabrica el jugador no nota nada: las teclas son las de
        // siempre.
        string[] withoutRole = Main.FixedNamesWithoutDispatch().ToArray();

        // El cableado de la tabla se mide ejecutandola, no comparandola con una
        // copia. Cada rol de `KeyBindings.Fixed` se resuelve a su manejador y se
        // ejecuta contra un sumidero que anota que efecto llamo y con que tecla.
        // La expectativa sale del nombre del rol: Ascent enciende el piloto, Map
        // y SystemView conmutan la vista con su propia tecla, Audio el silencio,
        // y los dos saltos trasladan. Antes la escena apretaba `ApplyViewKey` y
        // `ApplyMuteKey`, que son las puertas de abajo: intercambiar el manejador
        // de la vista y el del audio dejaba los cinco campos de despacho en
        // verde (hallazgo 3 de `REVISION-509.md`).
        var wiringProbe = new FixedKeyProbe();
        var miswired = new List<string>();

        foreach ((string roleName, string keyName) in KeyBindings.Fixed.All)
        {
            Key probeKey = FixedKey(keyName);
            Main.FixedKeyRole probeRole = Main.FixedRoleFor(probeKey);
            System.Action<IFixedKeySink, Key>? handle = Main.FixedHandlerFor(probeRole);
            string expected = FixedKeyEffect(roleName, keyName);

            if (handle is null || expected.Length == 0)
            {
                // El rol sin despacho y el nombre que no es rol ya los imprime
                // `despacho=`: acá no se repiten.
                continue;
            }

            wiringProbe.Calls.Clear();
            handle(wiringProbe, probeKey);

            if (wiringProbe.Calls.Count != 1 || wiringProbe.Calls[0] != expected)
            {
                string called = wiringProbe.Calls.Count == 0
                    ? "nada"
                    : string.Join("|", wiringProbe.Calls);
                miswired.Add($"{roleName}: esperaba {expected}, llamo {called}");
            }
        }

        // La lista tambien se revisa: dos constantes con la misma tecla dejan al
        // segundo rol sin efecto, porque el despacho resuelve una sola y el
        // conjunto de reservadas colapsa el duplicado; y una lista vacia deja
        // todas las comprobaciones por rol en verde con las fijas sin reservar
        // (hallazgo 4 de `REVISION-509.md`).
        string[] listProblems = KeyBindings.Fixed.Problems().ToArray();

        bool mapByFixed = Main.ApplyViewKey(
            FixedKey(KeyBindings.Fixed.Map),
            mapMode: false,
            systemView: false,
            out bool mapAfterFixed,
            out _,
            out _) && mapAfterFixed;

        bool systemByFixed = Main.ApplyViewKey(
            FixedKey(KeyBindings.Fixed.SystemView),
            mapMode: false,
            systemView: false,
            out _,
            out bool systemAfterFixed,
            out _) && systemAfterFixed;

        // El silencio se apaga y se vuelve a encender con la misma tecla de la
        // lista: las dos llamadas tienen que atender y el estado tiene que
        // volver al que estaba, aunque arrancara silenciado.
        bool muteByFixed =
            Main.ApplyMuteKey(FixedKey(KeyBindings.Fixed.Audio), out bool mutedAfterFixed)
            && Main.ApplyMuteKey(FixedKey(KeyBindings.Fixed.Audio), out bool unmutedAfterFixed)
            && mutedAfterFixed != unmutedAfterFixed;

        // La tecla de fabrica del piloto no despacha por su cuenta: si la lista
        // la mueve, la vieja queda libre y sin efecto, que es la otra mitad del
        // sintoma (quedaba atada a lo que el jugador remapeara ahi).
        bool oldFactoryFree = KeyBindings.Fixed.Ascent == "P"
                              || Main.FixedRoleFor(Key.P) == Main.FixedKeyRole.None;

        bool dispatchOk = withoutRole.Length == 0
                          && miswired.Count == 0
                          && listProblems.Length == 0
                          && mapByFixed
                          && systemByFixed
                          && muteByFixed
                          && oldFactoryFree;

        GD.Print($"HUDTEST faltan={(missing.Length == 0 ? "ninguna" : missing)} " +
                 $"fijas={(fixedOk ? "ninguna" : string.Join(" | ", fixedOutside))} " +
                 $"despacho={(withoutRole.Length == 0 ? "ninguna" : string.Join(" | ", withoutRole))} " +
                 $"cableado={(miswired.Count == 0 ? "ninguna" : string.Join(" | ", miswired))} " +
                 $"lista={(listProblems.Length == 0 ? "ninguna" : string.Join(" | ", listProblems))} " +
                 $"despacho_mapa={mapByFixed} despacho_sistema={systemByFixed} " +
                 $"despacho_audio={muteByFixed} viejo_libre={oldFactoryFree} " +
                 $"franja=\"{Flatten(text)}\"");

        // La franja en ingles: lo que rodea a las teclas estaba escrito a mano,
        // asi que en ingles la franja mezclaba etiquetas de tecla traducidas con
        // frases en castellano. Se mide la misma etiqueta con el idioma en
        // ingles, con la linea de EVA ya puesta, y se vuelve al espanol en la
        // misma linea: la variante en espanol tiene que quedar igual a la ultima
        // medida, que es la que el jugador ve hasta hoy. Si el texto en espanol
        // cambia aunque sea un espacio, la prueba lo dice.
        Localization.SetLanguage(Language.English);
        (string englishText, Rect2 englishBounds) = hud.MeasureControls();
        string[] stillSpanish = HudSpanishBandWords
            .Where(word => englishText.Contains(word))
            .ToArray();
        string[] englishMissing = HudEnglishBandWords()
            .Where(word => !englishText.Contains(word))
            .ToArray();
        bool englishFits = InsideScreen(englishBounds, viewport);

        Localization.SetLanguage(Language.Spanish);
        (string restoredText, Rect2 restoredBounds) = hud.MeasureControls();
        bool spanishRestored = restoredText == evaText && restoredBounds.Size == evaBounds.Size;

        bool englishOk = stillSpanish.Length == 0
                         && englishMissing.Length == 0
                         && englishFits
                         && spanishRestored;

        GD.Print($"HUDTEST ingles ancho={Measure(englishBounds.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(englishBounds.Size.Y)}/{Measure(viewport.Y)} " +
                 $"lineas={LineCount(englishText)} entra={englishFits} " +
                 $"restan_espanol={(stillSpanish.Length == 0 ? "ninguna" : string.Join(" | ", stillSpanish))} " +
                 $"faltan_ingles={(englishMissing.Length == 0 ? "ninguna" : string.Join(" | ", englishMissing))} " +
                 $"restaurado_espanol={spanishRestored} ok={englishOk}");

        // El marcador del piloto de ascenso salia de una bandera copiada en la
        // escena y seguia encendido cuando el piloto llegaba a su fase final.
        // Ahora se deriva de la fase real del piloto, asi que se comprueban sus
        // tres estados: vuelo, terminado y sin piloto. La fase final se alcanza
        // por el camino real del nucleo sobre una orbita circular de 100 km.
        var ascentVessel = new Vessel("Ascenso");
        ascentVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var ascentSim = new FlightSimulator(
            system,
            ascentVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        ascentSim.SetOrbit(100_000);

        var pilot = new AscentGuidance();
        for (int i = 0; i < 10 && !pilot.OrbitReached; i++)
        {
            pilot.Update(ascentSim);
        }

        bool pilotFlying = Hud.AutopilotMark(new AscentGuidance()).Contains("piloto automatico");
        bool pilotDone = Hud.AutopilotMark(pilot).Length == 0;
        bool pilotIdle = Hud.AutopilotMark(null).Length == 0;
        bool markOk = pilotFlying && pilotDone && pilotIdle;

        GD.Print($"HUDTEST piloto marca_en_vuelo={pilotFlying} marca_al_terminar={pilotDone} " +
                 $"sin_piloto={pilotIdle} fase={pilot.Phase} ok={markOk}");

        // La familia `ingles_vuelo`: las lineas que el vuelo arma con las cifras
        // del jugador (item 543, fila V13 de C08). Se mide sobre el vuelo del
        // piloto de ascenso, que ya esta en orbita circular y sirve para las dos
        // formas de la linea de estado de la pausa.
        bool englishFlightOk = RunHudEnglishFlightProbe(ascentSim, hud);

        // La telemetria: la franja ya tenia su medicion y la etiqueta de arriba
        // no, asi que la linea de descenso que se sumo ultima podia desbordar
        // sin que nadie lo notara. Se miden tres vuelos reales: el descenso con
        // el paracaidas desplegado, el mismo descenso sin paracaidas y el
        // descenso en la Luna, donde no hay aire y la linea no tiene que
        // aparecer.
        (Vessel Vessel, FlightSimulator Sim) chute = DescendingFlight(system, earth, withParachute: true);
        (Vessel Vessel, FlightSimulator Sim) bare = DescendingFlight(system, earth, withParachute: false);
        (Vessel Vessel, FlightSimulator Sim) vacuum = DescendingFlight(system, moon, withParachute: false);

        var telemetryChute = MeasureTelemetry(hud, chute.Sim, chute.Vessel, viewport);
        var telemetryBare = MeasureTelemetry(hud, bare.Sim, bare.Vessel, viewport);
        var telemetryVacuum = MeasureTelemetry(hud, vacuum.Sim, vacuum.Vessel, viewport);

        // La linea de aletas se sumo ultima y ninguna nave medida la llevaba: su
        // ancho era un argumento de caracteres. Este vuelo desciende con la
        // aleta montada y el eje de giro pedido, asi que el par del ultimo paso
        // queda publicado y la linea sale en su variante mas ancha.
        (Vessel Vessel, FlightSimulator Sim) finned = DescendingFlight(
            system,
            earth,
            withParachute: false,
            withFin: true);

        var telemetryFin = MeasureTelemetry(hud, finned.Sim, finned.Vessel, viewport);

        // La linea de fondos de la carrera se suma a la telemetria del vuelo: es
        // la cifra que sube cuando se acredita un premio, y tiene que entrar en
        // pantalla con la misma fuente que las demas. Se mide una vez con el
        // texto real y se limpia para no cambiar los anchos ya medidos.
        hud.CareerText = Hud.FundsLine(CareerRules.StartingFunds);
        var telemetryCareer = MeasureTelemetry(hud, chute.Sim, chute.Vessel, viewport);
        hud.CareerText = string.Empty;
        bool careerLine = telemetryCareer.Fits
                          && telemetryCareer.Text.Contains("Fondos: 1200 creditos", System.StringComparison.Ordinal);

        GD.Print($"HUDTEST telemetria ancho={telemetryChute.Width}/{Measure(viewport.X)} " +
                 $"alto={telemetryChute.Height}/{Measure(viewport.Y)} " +
                 $"entra={telemetryChute.Fits} con_descenso={telemetryChute.HasDescent} " +
                 $"aletas={telemetryChute.HasFin} modo={telemetryChute.Mode} caso=paracaidas");
        GD.Print($"HUDTEST telemetria ancho={telemetryBare.Width}/{Measure(viewport.X)} " +
                 $"alto={telemetryBare.Height}/{Measure(viewport.Y)} " +
                 $"entra={telemetryBare.Fits} con_descenso={telemetryBare.HasDescent} " +
                 $"aletas={telemetryBare.HasFin} modo={telemetryBare.Mode} caso=sin_paracaidas");
        GD.Print($"HUDTEST telemetria ancho={telemetryVacuum.Width}/{Measure(viewport.X)} " +
                 $"alto={telemetryVacuum.Height}/{Measure(viewport.Y)} " +
                 $"entra={telemetryVacuum.Fits} con_descenso={telemetryVacuum.HasDescent} " +
                 $"aletas={telemetryVacuum.HasFin} modo={telemetryVacuum.Mode} caso=luna");
        GD.Print($"HUDTEST telemetria ancho={telemetryFin.Width}/{Measure(viewport.X)} " +
                 $"alto={telemetryFin.Height}/{Measure(viewport.Y)} " +
                 $"entra={telemetryFin.Fits} con_descenso={telemetryFin.HasDescent} " +
                 $"aletas={telemetryFin.HasFin} alabeando={telemetryFin.Sweeping} " +
                 $"par={finned.Sim.ControlTorque:0.00} kNm " +
                 $"modo={telemetryFin.Mode} caso=aleta");
        GD.Print($"HUDTEST telemetria ancho={telemetryCareer.Width}/{Measure(viewport.X)} " +
                 $"alto={telemetryCareer.Height}/{Measure(viewport.Y)} " +
                 $"entra={telemetryCareer.Fits} con_fondos={careerLine} caso=carrera");

        // La linea de descenso tiene que estar en los dos descensos con aire y
        // faltar en el vacio. Los tres vuelos estan en modo fisica: si alguno
        // hubiera quedado apoyado, la linea faltaria por el motivo equivocado.
        bool descentShown = telemetryChute.HasDescent && telemetryBare.HasDescent;
        bool descentHiddenInVacuum = !telemetryVacuum.HasDescent;
        bool descending = telemetryChute.Mode == FlightMode.Physics
                          && telemetryBare.Mode == FlightMode.Physics
                          && telemetryVacuum.Mode == FlightMode.Physics;
        bool telemetryFits = telemetryChute.Fits && telemetryBare.Fits && telemetryVacuum.Fits;

        // La linea de aletas: presente y medida con la aleta, y ausente en las
        // tres naves que no la llevan, que es lo que permite atribuir el ancho
        // medido a la linea y no a otra cosa.
        bool finShown = telemetryFin.HasFin && telemetryFin.Sweeping;
        bool finTorque = finned.Sim.ControlTorque > 0.0;
        bool finOnlyWithFin = !telemetryChute.HasFin && !telemetryBare.HasFin && !telemetryVacuum.HasFin;
        bool finFits = telemetryFin.Fits && telemetryFin.Mode == FlightMode.Physics;
        bool finOk = finShown && finTorque && finOnlyWithFin && finFits;

        bool telemetryOk = telemetryFits && descentShown && descentHiddenInVacuum && descending && finOk
                           && careerLine;

        // Redaccion de la telemetria. El manual del HUD tuvo que explicar siete
        // etiquetas porque el codigo no las explicaba: dos numeros con una sola
        // unidad, nombres de enum en ingles, una sigla medida con otro empuje
        // que la palabra de al lado, unidades de masa usadas como empuje, piezas
        // sin unidad y un parentesis que repetia el modo con acento. Se
        // comprueba sobre el texto medido, que es el mismo que ve el jugador.
        bool descentNamed = DescentLineNamed(telemetryChute.Text) && DescentLineNamed(telemetryBare.Text);
        bool stageNamed = StageLineNamed(telemetryChute.Text);
        bool modeNamed = ModeLineNamed(telemetryChute.Text);

        // El paracaidas de dificultad (item 442) llego al vuelo y no al HUD: la
        // terminal se calculaba solo con el factor del cuerpo, asi que en Dificil
        // el HUD publicaba un numero que el vuelo ya no usaba. Se mide el mismo
        // descenso dos veces, con el multiplicador que la produccion compone para
        // esa dificultad (Main.ApplyFlightSettings) y con 1, y las dos cifras que
        // imprime el HUD tienen que ser las que el vuelo usa. La puerta es la del
        // juego y no una lectura propia de la escena (item 486): asi el numero
        // medido sale de la misma funcion que usa el vuelo. La dificultad es
        // Dificil porque el preset Normal vale 1 y esconderia el defecto; el
        // ajuste del jugador se devuelve como estaba para no dejar la escena con
        // otro valor.
        double savedParachuteDifficulty = GameFlow.Settings.ParachuteDifficulty;
        GameFlow.Settings.ParachuteDifficulty = 1.0;
        double sceneParachute = GameFlow.Settings.ParachuteMultiplierFor(Difficulty.Hard);

        (Vessel Vessel, FlightSimulator Sim) hardChute = DescendingFlight(
            system,
            earth,
            withParachute: true,
            parachuteMultiplier: sceneParachute);
        var chuteHard = MeasureTelemetry(hud, hardChute.Sim, hardChute.Vessel, viewport);

        (Vessel Vessel, FlightSimulator Sim) bodyChute = DescendingFlight(
            system,
            earth,
            withParachute: true,
            parachuteMultiplier: 1.0);
        var chuteBody = MeasureTelemetry(hud, bodyChute.Sim, bodyChute.Vessel, viewport);

        GameFlow.Settings.ParachuteDifficulty = savedParachuteDifficulty;

        bool hardRead = TryReadDescentTerminal(chuteHard.Text, out double hardHud);
        bool bodyRead = TryReadDescentTerminal(chuteBody.Text, out double bodyHud);
        double hardFlight = FlightTerminal(hardChute.Sim, hardChute.Vessel);
        double bodyFlight = FlightTerminal(bodyChute.Sim, bodyChute.Vessel);

        // El factor efectivo lo publica el vuelo y la escena lo lee: no rearma
        // el producto. La Tierra declara el factor de fabrica de su atmosfera
        // (AtmosphereModel.DefaultParachuteMultiplier, 1,0), asi que en este
        // vuelo el factor publicado es exactamente la dificultad que la escena
        // escribio; la prueba lo compara contra esa puerta y contra 1 y no
        // multiplica nada por su cuenta. Si el cuerpo medido dejara de declarar
        // el factor de fabrica, la comparacion falla y lo publica en `factor`
        // en vez de pasar en falso. Que el factor del cuerpo entre al producto
        // lo mide `DifficultyParachuteTests` sobre Marte (1,8) contra el
        // descenso medido, que es donde el cuerpo deja de valer 1.
        double hardFactor = hardChute.Sim.EffectiveParachuteMultiplier;
        double bodyFactor = bodyChute.Sim.EffectiveParachuteMultiplier;
        bool factorFromDoor = hardFactor == sceneParachute && bodyFactor == 1.0;

        // La terminal del HUD se imprime con un decimal entero (`{1:0}`), asi que
        // se compara el entero que ve el jugador contra el que produce el vuelo.
        bool difficultyReachesHud = sceneParachute < 1.0
                                    && hardRead
                                    && bodyRead
                                    && hardHud == System.Math.Round(hardFlight)
                                    && bodyHud == System.Math.Round(bodyFlight)
                                    && hardHud != bodyHud
                                    && factorFromDoor;

        GD.Print($"HUDTEST dificultad_paracaidas escena=x{sceneParachute:0.00} " +
                 $"factor={hardFactor:0.00}/{bodyFactor:0.00} " +
                 $"hud={hardHud:0}/{bodyHud:0} vuelo={hardFlight:0.0}/{bodyFlight:0.0} " +
                 $"linea=\"{TaggedLine(chuteHard.Text, HudDescentLine)}\" ok={difficultyReachesHud}");

        // Piezas con mecanica propia: la linea de ruedas informaba la bateria
        // sin unidad y con forma de caudal, y la del globo llamaba "gas" a un
        // tiempo de sustentacion. Se mide una nave que lleva las dos piezas, que
        // ademas vigila el ancho de esas lineas con la fuente del tema.
        var systemsVessel = new Vessel("Sistemas");
        systemsVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        systemsVessel.AddPart(PartCatalog.Require("wheel_1x1"), -1, 1);
        systemsVessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 2);
        systemsVessel.AddPart(PartCatalog.Require("balloon_2x2"), -3, 2);

        double systemsAngle = DryAngle(system, earth);
        double systemsTerrain = system.TerrainHeightAt(earth, systemsAngle);
        var systemsSim = new FlightSimulator(
            system,
            systemsVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(systemsAngle, earth.Radius + systemsTerrain + 1_000.0),
                Vec2d.Zero));

        for (int i = 0; i < 20; i++)
        {
            systemsSim.AdvancePhysics(frame);
        }

        var systemsTelemetry = MeasureTelemetry(hud, systemsSim, systemsVessel, viewport);

        // La energia tiene su propia linea: carga en unidades y generacion en
        // unidades por segundo. Antes la carga vivia dentro del bloque de
        // ruedas y una nave sin ruedas no la publicaba. La linea de ruedas
        // conserva la traccion en toneladas-fuerza y el estado.
        string[] energyCells = (TaggedLine(systemsTelemetry.Text, HudEnergyLine) ?? string.Empty)
            .Split("   ");
        bool energyNamed = energyCells.Length == 2
                           && energyCells[0].StartsWith("Energia: ", System.StringComparison.Ordinal)
                           && energyCells[0].EndsWith(" unidades", System.StringComparison.Ordinal)
                           && energyCells[1].StartsWith("generacion ", System.StringComparison.Ordinal)
                           && energyCells[1].EndsWith(" unidades/s", System.StringComparison.Ordinal);

        string[] wheelCells = (TaggedLine(systemsTelemetry.Text, "Ruedas: traccion ") ?? string.Empty)
            .Split("   ");
        bool wheelNamed = wheelCells.Length == 2
                          && wheelCells[0].StartsWith("Ruedas: traccion ", System.StringComparison.Ordinal)
                          && wheelCells[0].EndsWith(" tf", System.StringComparison.Ordinal)
                          && wheelCells[1].Length > 0;
        bool balloonNamed = SystemsLineNamed(systemsTelemetry.Text, "Globo: sustentacion ", " s");

        // Motivo del globo. La linea decidia el estado con dos datos -sustenta y
        // le queda gas- y el nucleo distingue una causa mas: la bolsa purgada,
        // que conserva la reserva pero no esta inflada
        // (`BalloonRules.IsInflated`). Con la bolsa purgada en plena atmosfera
        // el HUD decia "hace falta atmosfera", que es falso y aparta al jugador
        // del unico control que acaba de tocar. Se miden las tres causas sobre
        // el texto del jugador: bolsa purgada con aire, reserva agotada y globo
        // inflado sin aire, y cada una tiene que decir lo suyo.
        (Vessel Vessel, PartInstance Balloon, FlightSimulator Sim) balloonAir =
            BalloonFlight(system, earth);
        (Vessel Vessel, PartInstance Balloon, FlightSimulator Sim) balloonVacuum =
            BalloonFlight(system, moon);

        bool balloonSustainsAtStart = BalloonRules.Sustains(balloonAir.Balloon, balloonAir.Sim.AirDensity);
        var balloonFull = MeasureTelemetry(hud, balloonAir.Sim, balloonAir.Vessel, viewport);

        bool purged = BalloonRules.TryDeflate(balloonAir.Balloon, out _);
        var balloonPurged = MeasureTelemetry(hud, balloonAir.Sim, balloonAir.Vessel, viewport);

        // Purgar no gasta la reserva: el globo se vuelve a inflar con el mismo
        // gas, y por eso el estado tiene que volver a sustentar.
        bool refilled = BalloonRules.TryInflate(
            balloonAir.Balloon,
            balloonAir.Sim.AirDensity,
            out _);
        var balloonRefilled = MeasureTelemetry(hud, balloonAir.Sim, balloonAir.Vessel, viewport);

        double reserveBeforeEmpty = BalloonRules.RemainingGas(balloonAir.Balloon);
        balloonAir.Balloon.GasRemaining = 0.0;
        var balloonEmpty = MeasureTelemetry(hud, balloonAir.Sim, balloonAir.Vessel, viewport);
        balloonAir.Balloon.GasRemaining = reserveBeforeEmpty;

        var balloonWithoutAir = MeasureTelemetry(hud, balloonVacuum.Sim, balloonVacuum.Vessel, viewport);

        string balloonFullState = BalloonState(balloonFull.Text);
        string balloonPurgedState = BalloonState(balloonPurged.Text);
        string balloonRefilledState = BalloonState(balloonRefilled.Text);
        string balloonEmptyState = BalloonState(balloonEmpty.Text);
        string balloonVacuumState = BalloonState(balloonWithoutAir.Text);

        bool balloonFullSustains = balloonFullState == "sustentando";
        bool balloonPurgedNamed = purged
                                  && balloonPurgedState == "sin sustentacion (bolsa purgada)"
                                  && balloonPurged.Text.Contains("Globo: sustentacion 90 s", System.StringComparison.Ordinal);
        bool balloonRefilledSustains = refilled && balloonRefilledState == "sustentando";
        bool balloonEmptyNamed = balloonEmptyState == "desinflado";
        bool balloonVacuumNamed = balloonVacuumState == "sin sustentacion (hace falta atmosfera)";
        bool balloonReasonsDiffer = new[] { balloonPurgedState, balloonEmptyState, balloonVacuumState }
            .Distinct().Count() == 3;
        bool balloonReasonOk = balloonSustainsAtStart && balloonFullSustains && balloonPurgedNamed
                               && balloonRefilledSustains && balloonEmptyNamed && balloonVacuumNamed
                               && balloonReasonsDiffer
                               && balloonFull.Fits && balloonPurged.Fits && balloonRefilled.Fits
                               && balloonEmpty.Fits && balloonWithoutAir.Fits;

        GD.Print($"HUDTEST redaccion globo lleno=\"{balloonFullState}\" " +
                 $"purgado=\"{balloonPurgedState}\" reinflado=\"{balloonRefilledState}\" " +
                 $"sin_gas=\"{balloonEmptyState}\" sin_aire=\"{balloonVacuumState}\" " +
                 $"motivos_distintos={balloonReasonsDiffer} linea=\"{TaggedLine(balloonPurged.Text, "Globo: sustentacion ")}\" " +
                 $"entra={balloonPurged.Fits} ok={balloonReasonOk}");

        // La nave de arriba esta en el aire, y alli el overload de referencia y
        // el de la carga real devuelven cero los dos: la linea probaria la
        // etiqueta pero no que el numero salga del peso. Se apoya una nave con
        // rueda en la Luna y se exige que la celda de traccion sea exactamente
        // la que calcula el nucleo con la carga repartida, que en este caso no
        // es la referencia de la rueda suelta (0,5 tf).
        var groundedVessel = new Vessel("Rodante");
        groundedVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        groundedVessel.AddPart(PartCatalog.Require("wheel_1x1"), -1, 1);
        groundedVessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 2);

        const double groundedAngle = 0.0;
        double groundedTerrain = system.TerrainHeightAt(moon, groundedAngle);
        var groundedSim = new FlightSimulator(
            system,
            groundedVessel,
            moon,
            new OrbitalState(
                0,
                Vec2d.FromAngle(groundedAngle, moon.Radius + groundedTerrain + 0.5),
                Vec2d.Zero));

        for (int i = 0; i < 400 && groundedSim.Mode != FlightMode.Landed; i++)
        {
            groundedSim.AdvancePhysics(frame);
        }

        var groundedTelemetry = MeasureTelemetry(hud, groundedSim, groundedVessel, viewport);
        string[] groundedWheelCells = (TaggedLine(groundedTelemetry.Text, "Ruedas: traccion ") ?? string.Empty)
            .Split("   ");

        double groundedGravity = moon.GravityAt(groundedSim.RigidBody.Position).Magnitude;
        int groundedWheels = groundedVessel.Parts
            .Count(p => p.Attached && TractionRules.IsWheel(p.Definition));
        double groundedLoad = TractionRules.WheelLoad(
            groundedVessel.TotalMass, groundedGravity, groundedWheels);
        double groundedThrust = TractionRules.WheelThrust(
            PartCatalog.Require("wheel_1x1"), onGround: true, groundedLoad);
        string expectedTraction = $"traccion {groundedThrust:0.00} tf";

        bool wheelLoadOk = groundedSim.Mode == FlightMode.Landed
                           && groundedThrust > 0
                           && groundedThrust != TractionRules.WheelMass
                           && groundedWheelCells.Length == 2
                           && groundedWheelCells[0] == $"Ruedas: {expectedTraction}";

        GD.Print($"HUDTEST ruedas apoyada={groundedSim.Mode == FlightMode.Landed} " +
                 $"traccion=\"{groundedWheelCells.ElementAtOrDefault(0)}\" " +
                 $"esperada=\"{expectedTraction}\" entra={groundedTelemetry.Fits} ok={wheelLoadOk}");

        // Energia sin ruedas: la nave lleva bateria y ninguna rueda. La celda de
        // energia tiene que aparecer aunque la nave no pueda rodar, y la cifra
        // tiene que ser la que el nucleo ya tiene cargada, no una copia.
        var batteryVessel = new Vessel("Energia");
        batteryVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance batteryPack = batteryVessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 1);
        batteryPack.Power = 73.0;

        double batteryAngle = DryAngle(system, earth);
        double batteryTerrain = system.TerrainHeightAt(earth, batteryAngle);
        var batterySim = new FlightSimulator(
            system,
            batteryVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(batteryAngle, earth.Radius + batteryTerrain + 1_000.0),
                Vec2d.Zero));

        var batteryTelemetry = MeasureTelemetry(hud, batterySim, batteryVessel, viewport);
        string[] batteryEnergyCells = (TaggedLine(batteryTelemetry.Text, HudEnergyLine) ?? string.Empty)
            .Split("   ");
        string expectedEnergy =
            $"Energia: {batteryVessel.PowerStored:0}/{batteryVessel.PowerCapacity:0} unidades";
        bool noWheels = !batteryVessel.Parts.Any(p => p.Attached && TractionRules.IsWheel(p.Definition));
        bool batteryOk = noWheels
                         && batteryEnergyCells.Length == 2
                         && batteryEnergyCells[0] == expectedEnergy
                         && batteryEnergyCells[1] == $"generacion {batteryVessel.PowerGeneration:0.00} unidades/s"
                         && batteryTelemetry.Fits;

        GD.Print($"HUDTEST energia sin_ruedas={noWheels} " +
                 $"cifra=\"{batteryEnergyCells.ElementAtOrDefault(0)}\" " +
                 $"esperada=\"{expectedEnergy}\" entra={batteryTelemetry.Fits} ok={batteryOk}");

        // Una linea por pieza nueva. La nave lleva sonda, RCS y anillo unidos y
        // ninguna rueda: la energia ya tiene que salir. Se mide con las tres
        // piezas y despues se desprende cada una para comprobar que su linea
        // desaparece y que el ancho medido es el de la variante mas larga.
        var piecesVessel = new Vessel("Piezas");
        piecesVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance probe = piecesVessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        PartInstance rcs = piecesVessel.AddPart(PartCatalog.Require("rcs_thruster"), 1, 1);
        PartInstance ring = piecesVessel.AddPart(PartCatalog.Require("gravity_ring_4x2"), -2, 2);
        PartInstance piecesBattery = piecesVessel.AddPart(PartCatalog.Require("battery_1x1"), 1, 2);
        piecesBattery.Power = piecesVessel.Parts.Sum(p => p.Definition.PowerStorage);

        double piecesAngle = DryAngle(system, earth);
        double piecesTerrain = system.TerrainHeightAt(earth, piecesAngle);
        var piecesSim = new FlightSimulator(
            system,
            piecesVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(piecesAngle, earth.Radius + piecesTerrain + 1_000.0),
                Vec2d.Zero));

        // El anillo se gira por su zona real, no por una bandera: un toque
        // enciende el interruptor y el paso de vuelo mueve la rampa, asi que la
        // linea tiene que publicar el giro que el nucleo guarda.
        ActivationZones.TryActivate(piecesVessel, ring, piecesSim, out _);
        piecesSim.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        var piecesTelemetry = MeasureTelemetry(hud, piecesSim, piecesVessel, viewport);

        string[] probeCells = (TaggedLine(piecesTelemetry.Text, HudProbeLine) ?? string.Empty)
            .Split("   ");
        bool probeShown = probeCells.Length == 2
                          && probeCells[0] == $"Sonda: masa {probe.Definition.DryMass:0.00} t"
                          && probeCells[1] == $"genera {probe.Definition.PowerGeneration:0.00} unidades/s";

        double stageFuel = piecesVessel.ActiveStageIndex < piecesVessel.Stages.Count
            ? piecesVessel.Stages[piecesVessel.ActiveStageIndex].FuelMass
            : piecesVessel.FuelMass;
        string[] rcsCells = (TaggedLine(piecesTelemetry.Text, HudRcsLine) ?? string.Empty)
            .Split("   ");
        bool rcsShown = rcsCells.Length == 5
                        && rcsCells[0] == "RCS: 1 propulsor"
                        && rcsCells[1] == $"empuje {rcs.Definition.Thrust:0.00} tf"
                        && rcsCells[2] == $"autoridad {piecesSim.ReactionAuthority:0.00}"
                        && rcsCells[3] == $"combustible etapa {stageFuel:0.00} t"
                        && rcsCells[4] == "sin combustible";

        // El radio lo publica el nucleo (ActivationZones.GravityRingRadius), la
        // misma fuente que usa el giro de la zona y el HUD: con la cuenta
        // copiada aca, la prueba comparaba la gravedad del nucleo contra otra
        // derivacion y una variante de anillo la habria hecho fallar sin que el
        // HUD estuviera mal.
        double ringRadius = ActivationZones.GravityRingRadius(ring.Definition);
        double ringOmega = ArtificialGravity.AngularVelocity(piecesSim);
        double ringGravity = ArtificialGravity
            .AccelerationAt(ringOmega, Vec2d.Zero, new Vec2d(ringRadius, 0.0), ringRadius)
            .Magnitude;
        string[] ringCells = (TaggedLine(piecesTelemetry.Text, HudRingLine) ?? string.Empty)
            .Split("   ");
        bool ringShown = ringOmega > 0.0
                         && ringGravity > 0.0
                         && ringCells.Length == 3
                         && ringCells[0] == $"Anillo: giro {ringOmega:0.000} rad/s"
                         && ringCells[1] == $"gravedad {ringGravity:0.00} m/s2"
                         && ringCells[2] == "girando";

        probe.Attached = false;
        var withoutProbe = MeasureTelemetry(hud, piecesSim, piecesVessel, viewport);
        probe.Attached = true;

        rcs.Attached = false;
        var withoutRcs = MeasureTelemetry(hud, piecesSim, piecesVessel, viewport);
        rcs.Attached = true;

        ring.Attached = false;
        var withoutRing = MeasureTelemetry(hud, piecesSim, piecesVessel, viewport);
        ring.Attached = true;

        bool probeHidden = !withoutProbe.Text.Contains(HudProbeLine, System.StringComparison.Ordinal);
        bool rcsHidden = !withoutRcs.Text.Contains(HudRcsLine, System.StringComparison.Ordinal);
        bool ringHidden = !withoutRing.Text.Contains(HudRingLine, System.StringComparison.Ordinal);
        bool piecesFit = piecesTelemetry.Fits
                         && withoutProbe.Fits
                         && withoutRcs.Fits
                         && withoutRing.Fits;
        bool piecesOk = probeShown && rcsShown && ringShown
                        && probeHidden && rcsHidden && ringHidden
                        && piecesFit;

        if (!rcsShown)
            GD.Print($"HUDTEST diagnóstico RCS linea={string.Join("|", rcsCells)} masaEtapa={stageFuel:0.00} autoridad={piecesSim.ReactionAuthority:0.00}");
        GD.Print($"HUDTEST piezas sonda={probeShown} rcs={rcsShown} anillo={ringShown} " +
                 $"sonda_oculta={probeHidden} rcs_oculto={rcsHidden} anillo_oculto={ringHidden} " +
                 $"entra={piecesFit} ok={piecesOk}");
        GD.Print($"HUDTEST telemetria ancho={piecesTelemetry.Width}/{Measure(viewport.X)} " +
                 $"alto={piecesTelemetry.Height}/{Measure(viewport.Y)} " +
                 $"entra={piecesTelemetry.Fits} caso=piezas");

        // El aviso del HUD se dibujaba en un `y` fijo (168) y la telemetria
        // crece con el vuelo: en este caso mide 321 px desde y=14, o sea que
        // termina en 335 y el aviso cae dentro de la columna de texto. Las dos
        // son etiquetas sin fondo, asi que el cruce no lo delataba nada: el
        // autotest comparaba el texto del aviso, nunca su rectangulo (hallazgo
        // R1 de UI-433).
        //
        // Se miden los dos extremos de esta corrida -el vuelo mas alto
        // (piezas, 321) y el mas bajo (luna, 159)- con un aviso visible, porque
        // el cruce depende del alto de la telemetria y los dos numeros ya estan
        // impresos arriba. El margen minimo es 8 px: cada etiqueta dibuja
        // contorno de 4 px (Hud.CreateLabel), y el contorno sobresale de la caja
        // de texto, asi que con menos de 8 px entre dos cajas los contornos se
        // tocan aunque las cajas no se crucen.
        (bool Overlaps, int Separation, int TelemetryBottom, int MessageTop, bool Fits, bool BandOverlaps, string Text)
            tallestNotice = MeasureNotice(hud, piecesSim, piecesVessel, viewport);
        (bool Overlaps, int Separation, int TelemetryBottom, int MessageTop, bool Fits, bool BandOverlaps, string Text)
            lowestNotice = MeasureNotice(hud, vacuum.Sim, vacuum.Vessel, viewport);
        hud.ShowMessage(string.Empty);

        const int NoticeGapMinimum = 8;
        bool noticeMeasured = tallestNotice.Text.Length > 0 && lowestNotice.Text.Length > 0;
        bool noticeSeparated = !tallestNotice.Overlaps && tallestNotice.Separation >= NoticeGapMinimum
                               && !lowestNotice.Overlaps && lowestNotice.Separation >= NoticeGapMinimum;
        bool noticeOnScreen = tallestNotice.Fits && lowestNotice.Fits;
        bool noticeClearOfBand = !tallestNotice.BandOverlaps && !lowestNotice.BandOverlaps;
        bool noticeSpaceOk = noticeMeasured && noticeSeparated && noticeOnScreen && noticeClearOfBand;

        GD.Print($"HUDTEST aviso caso=piezas telemetria_fin={tallestNotice.TelemetryBottom} " +
                 $"aviso_y={tallestNotice.MessageTop} cruce={tallestNotice.Overlaps} " +
                 $"separacion={tallestNotice.Separation} entra={tallestNotice.Fits} " +
                 $"banda={tallestNotice.BandOverlaps}");
        GD.Print($"HUDTEST aviso caso=luna telemetria_fin={lowestNotice.TelemetryBottom} " +
                 $"aviso_y={lowestNotice.MessageTop} cruce={lowestNotice.Overlaps} " +
                 $"separacion={lowestNotice.Separation} entra={lowestNotice.Fits} " +
                 $"banda={lowestNotice.BandOverlaps} margen_min={NoticeGapMinimum} " +
                 $"texto=\"{Flatten(tallestNotice.Text)}\" ok={noticeSpaceOk}");

        // Booster solido: la linea existia y ninguna medicion la cubria, asi que
        // su estado y su ancho solo estaban en el codigo (deuda 14 de
        // COBERTURA-PIEZAS). Se mide el mismo vuelo sin encender, encendido y
        // agotado, y despues sin la pieza. El estado no lo escribe la prueba: es
        // el que el nucleo deduce de la pieza encendida y de la carga que le
        // queda (BoosterRules.Ignited e IsBurning), y el tiempo restante sale de
        // BoosterRules.Burned. La ignicion va por el pedido que usa el juego.
        var solidVessel = new Vessel("Booster");
        solidVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance solid = solidVessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 0, 2);

        double solidAngle = DryAngle(system, earth);
        double solidTerrain = system.TerrainHeightAt(earth, solidAngle);
        var solidSim = new FlightSimulator(
            system,
            solidVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(solidAngle, earth.Radius + solidTerrain + 1_000.0),
                Vec2d.Zero));

        double solidBurnTotal = solid.Definition.BurnSeconds;
        double solidLeftCold = solidBurnTotal - BoosterRules.Burned(solid);
        var solidColdTelemetry = MeasureTelemetry(hud, solidSim, solidVessel, viewport);
        string[] coldSolidCells =
            (TaggedLine(solidColdTelemetry.Text, HudBoosterLine) ?? string.Empty).Split("   ");
        bool solidColdShown = coldSolidCells.Length == 2
                              && coldSolidCells[0].StartsWith(
                                  $"Booster solido {solidLeftCold:0.0}/{solidBurnTotal:0.0} s",
                                  System.StringComparison.Ordinal)
                              && coldSolidCells[1] == "sin encender";

        solidVessel.SetEngines(true);
        double solidLeftBurning = solidBurnTotal - BoosterRules.Burned(solid);
        var solidBurningTelemetry = MeasureTelemetry(hud, solidSim, solidVessel, viewport);
        string[] burningSolidCells =
            (TaggedLine(solidBurningTelemetry.Text, HudBoosterLine) ?? string.Empty).Split("   ");
        bool solidBurningShown = BoosterRules.IsBurning(solid)
                                 && burningSolidCells.Length == 2
                                 && burningSolidCells[0].StartsWith(
                                     $"Booster solido {solidLeftBurning:0.0}/{solidBurnTotal:0.0} s",
                                     System.StringComparison.Ordinal)
                                 && burningSolidCells[1] == "encendido, no se apaga";

        // Agotado por el camino real: queda la carga de un solo paso y el paso
        // la consume. El estado "agotado" sale de que el nucleo ya no lo ve
        // ardiendo, no de una bandera que ponga la prueba.
        solid.Fuel = solid.Definition.FuelCapacity / solidBurnTotal * frame;
        solidSim.AdvancePhysics(frame);
        double solidLeftEmpty = solidBurnTotal - BoosterRules.Burned(solid);
        var solidEmptyTelemetry = MeasureTelemetry(hud, solidSim, solidVessel, viewport);
        string[] emptySolidCells =
            (TaggedLine(solidEmptyTelemetry.Text, HudBoosterLine) ?? string.Empty).Split("   ");
        bool solidEmptyShown = BoosterRules.Ignited(solid)
                               && !BoosterRules.IsBurning(solid)
                               && emptySolidCells.Length == 2
                               && emptySolidCells[0].StartsWith(
                                   $"Booster solido {solidLeftEmpty:0.0}/{solidBurnTotal:0.0} s",
                                   System.StringComparison.Ordinal)
                               && emptySolidCells[1] == "encendido, agotado";

        // Los tres estados tienen que ser textos distintos: si la linea copiara
        // uno fijo, el jugador no distinguiria un booster sin encender de uno
        // ya gastado.
        bool solidStatesDiffer = coldSolidCells.Length == 2
                                 && burningSolidCells.Length == 2
                                 && emptySolidCells.Length == 2
                                 && coldSolidCells[1] != burningSolidCells[1]
                                 && burningSolidCells[1] != emptySolidCells[1];

        solid.Attached = false;
        var solidWithout = MeasureTelemetry(hud, solidSim, solidVessel, viewport);
        solid.Attached = true;
        bool solidHidden = !solidWithout.Text.Contains(HudBoosterLine, System.StringComparison.Ordinal);

        bool solidFit = solidColdTelemetry.Fits
                        && solidBurningTelemetry.Fits
                        && solidEmptyTelemetry.Fits
                        && solidWithout.Fits;
        bool solidOk = solidColdShown && solidBurningShown && solidEmptyShown
                       && solidStatesDiffer && solidHidden && solidFit;

        GD.Print($"HUDTEST booster frio=\"{string.Join("   ", coldSolidCells)}\" " +
                 $"encendido=\"{string.Join("   ", burningSolidCells)}\" " +
                 $"agotado=\"{string.Join("   ", emptySolidCells)}\" " +
                 $"ancho={solidBurningTelemetry.Width}/{Measure(viewport.X)} " +
                 $"entra={solidFit} falta_sin_pieza={solidHidden} " +
                 $"estados_distintos={solidStatesDiffer} ok={solidOk}");

        // El paracaidas no tenia linea: su estado se veia solo en el aviso de
        // cinco segundos al desplegar y en la velocidad terminal, que ademas
        // desaparece sin aire. Se mide el mismo vuelo plegado y desplegado, y
        // despues sin la pieza. La linea lee el estado que el nucleo guarda y,
        // desplegada, el area de la fase en curso; la prueba lo contrasta
        // contra ParachuteRules en vez de contra una copia del formateo.
        //
        // El vuelo queda a 1.000 m sobre la Tierra, por encima del limite de la
        // apertura total (2.500 m x 0,2 x 1,8 = 900 m), asi que la fase medida
        // es la media apertura: aporta la fraccion del area de la regla y no el
        // area nominal. "apertura parcial" es ademas la variante mas larga de
        // la linea desplegada.
        var chuteVessel = new Vessel("Paracaidas");
        chuteVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance chutePart = chuteVessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 2);

        double chuteAngle = DryAngle(system, earth);
        double chuteTerrain = system.TerrainHeightAt(earth, chuteAngle);
        var chuteSim = new FlightSimulator(
            system,
            chuteVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(chuteAngle, earth.Radius + chuteTerrain + 1_000.0),
                Vec2d.Zero));

        var foldedTelemetry = MeasureTelemetry(hud, chuteSim, chuteVessel, viewport);

        chuteVessel.DeployParachutes();
        var deployedTelemetry = MeasureTelemetry(hud, chuteSim, chuteVessel, viewport);

        ParachutePhase chutePhase = ParachuteRules.PhaseOf(chuteSim);
        double chuteEffective = ParachuteRules.EffectiveDeployedArea(chuteSim);

        string[] foldedChuteCells = (TaggedLine(foldedTelemetry.Text, HudParachuteLine) ?? string.Empty)
            .Split("   ");
        string[] deployedChuteCells = (TaggedLine(deployedTelemetry.Text, HudParachuteLine) ?? string.Empty)
            .Split("   ");

        bool chuteFolded = foldedChuteCells.Length == 3
                           && foldedChuteCells[0] == "Paracaidas: 1 plegado"
                           && foldedChuteCells[1] == $"area {chutePart.Definition.ParachuteArea:0.00} m2"
                           && foldedChuteCells[2] ==
                           $"abre entre {ParachuteRules.MinDeploySpeed:0} y {ParachuteRules.MaxDeploySpeed:0} m/s";
        bool chuteDeployed = deployedChuteCells.Length == 3
                             && deployedChuteCells[0] == "Paracaidas: 1 desplegado"
                             && deployedChuteCells[1] == $"area efectiva {chuteEffective:0.00} m2"
                             && deployedChuteCells[2] == (chutePhase == ParachutePhase.Full
                                 ? "apertura total"
                                 : "apertura parcial");
        bool chuteStatesDiffer = foldedChuteCells.Length == 3
                                 && deployedChuteCells.Length == 3
                                 && foldedChuteCells[0] != deployedChuteCells[0];

        // El area no es el area de la pieza: la media apertura aporta la
        // fraccion que declara la regla. Si el HUD devolviera el area nominal,
        // el jugador leeria una resistencia que el vuelo no aplica.
        bool chuteReadsCore = chutePhase == ParachutePhase.Partial
                              && System.Math.Abs(
                                  chuteEffective
                                  - chutePart.Definition.ParachuteArea * ParachuteRules.AreaFraction(chutePhase))
                              < 1e-9;

        // Sin la pieza unida la linea no tiene que estar: es lo que permite
        // atribuir el texto medido al paracaidas y no a otra pieza.
        chutePart.Attached = false;
        var withoutChute = MeasureTelemetry(hud, chuteSim, chuteVessel, viewport);
        chutePart.Attached = true;
        bool chuteHidden = !withoutChute.Text.Contains(HudParachuteLine, System.StringComparison.Ordinal);

        // Que la prueba muerda: con la pieza desplegada se fuerza el estado a
        // plegado y la linea tiene que dejar de coincidir con la desplegada.
        chutePart.ParachuteDeployed = false;
        var forcedFolded = MeasureTelemetry(hud, chuteSim, chuteVessel, viewport);
        string[] forcedChuteCells = (TaggedLine(forcedFolded.Text, HudParachuteLine) ?? string.Empty)
            .Split("   ");
        bool chuteForcedRed = forcedChuteCells.Length == 3
                              && forcedChuteCells[0] == "Paracaidas: 1 plegado"
                              && forcedChuteCells[0] != deployedChuteCells[0];

        chutePart.ParachuteDeployed = true;
        var restoredTelemetry = MeasureTelemetry(hud, chuteSim, chuteVessel, viewport);
        bool chuteRestored =
            TaggedLine(restoredTelemetry.Text, HudParachuteLine) == string.Join("   ", deployedChuteCells);

        // El caso nuevo se mide con la fuente del tema: el peor ancho medido
        // hoy es 756/1280, y una linea de pieza nueva tiene que entrar.
        bool chuteFit = foldedTelemetry.Fits && deployedTelemetry.Fits && withoutChute.Fits;
        bool chuteOk = chuteFolded && chuteDeployed && chuteStatesDiffer && chuteReadsCore
                       && chuteHidden && chuteForcedRed && chuteRestored && chuteFit;

        GD.Print($"HUDTEST paracaidas estado=plegado/desplegado " +
                 $"linea=\"{string.Join("   ", deployedChuteCells)}\" " +
                 $"plegada=\"{string.Join("   ", foldedChuteCells)}\" " +
                 $"ancho={deployedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"ancho_plegada={foldedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"entra={chuteFit} falta_sin_pieza={chuteHidden} " +
                 $"forzado={chuteForcedRed} restaurada={chuteRestored} ok={chuteOk}");

        // Torre de escape y carenado: las dos piezas de la deuda 12 solo se
        // nombraban en el aviso de la accion, asi que el jugador no sabia si la
        // torre seguia armada ni si el carenado continuaba puesto. Se mide una
        // nave con la torre unida, la misma con la nave sin mando (el nucleo
        // rechaza el aborto por un motivo que el HUD publica) y la torre
        // desprendida. El carenado se mide puesto y despues de separarlo por el
        // camino real del simulador. Los valores salen del nucleo: el estado de
        // la torre de AbortRules.CanAbort y la velocidad de FairingSplit.
        var towerVessel = new Vessel("Torre");
        towerVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance tower = towerVessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0, 2);

        double towerAngle = DryAngle(system, earth);
        double towerTerrain = system.TerrainHeightAt(earth, towerAngle);
        var towerSim = new FlightSimulator(
            system,
            towerVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(towerAngle, earth.Radius + towerTerrain + 1_000.0),
                Vec2d.Zero));

        bool towerCanAbort = AbortRules.CanAbort(towerVessel, out _);
        var towerArmedTelemetry = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        string[] armedTowerCells =
            (TaggedLine(towerArmedTelemetry.Text, HudTowerLine) ?? string.Empty).Split("   ");

        bool towerArmedShown = towerCanAbort
                               && armedTowerCells.Length == 2
                               && armedTowerCells[0] == "Torre: 1 torre"
                               && armedTowerCells[1] == "armada";

        // Con la nave sin mando el aborto no se puede ordenar, pero la torre
        // sigue montada: el estado lo dice y el motivo sale del nucleo, no de
        // una condicion copiada en el HUD.
        towerVessel.HasControl = false;
        bool towerCanAbortWithoutControl = AbortRules.CanAbort(towerVessel, out AbortRejection towerRejection);
        var towerBlockedTelemetry = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        towerVessel.HasControl = true;

        string[] blockedTowerCells =
            (TaggedLine(towerBlockedTelemetry.Text, HudTowerLine) ?? string.Empty).Split("   ");
        bool towerBlockedShown = !towerCanAbortWithoutControl
                                 && blockedTowerCells.Length == 3
                                 && blockedTowerCells[1] == "armada, sin poder abortar"
                                 && blockedTowerCells[2]
                                     .Contains("no responde a los controles", System.StringComparison.Ordinal);

        // La torre desprendida es el unico rastro del aborto ya usado: el
        // nucleo no guarda un contador, deduce el uso unico de Attached. El HUD
        // no inventa un estado que el codigo no tiene.
        tower.Attached = false;
        var towerDetachedTelemetry = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        string[] detachedTowerCells =
            (TaggedLine(towerDetachedTelemetry.Text, HudTowerLine) ?? string.Empty).Split("   ");

        bool towerDetachedShown = detachedTowerCells.Length == 2
                                  && detachedTowerCells[0] == "Torre: 1 torre"
                                  && detachedTowerCells[1] == "usada o desprendida";

        // Que la prueba muerda: la torre medida como armada, repetida con la
        // pieza desprendida, ya no puede seguir diciendo "armada".
        bool towerForcedRed = armedTowerCells.Length == 2
                              && armedTowerCells[1] == "armada"
                              && detachedTowerCells.Length == 2
                              && detachedTowerCells[1] != armedTowerCells[1];

        tower.Attached = true;
        var towerRestoredTelemetry = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        bool towerRestored = TaggedLine(towerRestoredTelemetry.Text, HudTowerLine)
                             == string.Join("   ", armedTowerCells);

        // Sin torre en la nave la linea no existe: el vuelo de piezas no la
        // lleva, y es lo que permite atribuir el texto medido a la torre.
        bool towerHidden = !piecesTelemetry.Text.Contains(HudTowerLine, System.StringComparison.Ordinal);

        bool towerFit = towerArmedTelemetry.Fits
                        && towerBlockedTelemetry.Fits
                        && towerDetachedTelemetry.Fits
                        && towerRestoredTelemetry.Fits;
        bool towerOk = towerArmedShown && towerBlockedShown && towerDetachedShown
                       && towerForcedRed && towerRestored && towerHidden && towerFit;

        // Carenado: puesto y separado por el camino real del simulador.
        var fairingVessel = new Vessel("Carenado");
        fairingVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance fairing = fairingVessel.AddPart(PartCatalog.Require("fairing_2x2"), 0, 2);

        double fairingAngle = DryAngle(system, earth);
        double fairingTerrain = system.TerrainHeightAt(earth, fairingAngle);
        var fairingSim = new FlightSimulator(
            system,
            fairingVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(fairingAngle, earth.Radius + fairingTerrain + 1_000.0),
                Vec2d.Zero));

        // El texto del default no cambia: antes de mover la perilla, el HUD
        // tiene que seguir publicando la velocidad base de siempre. Es la
        // comprobacion de que leer el valor efectivo no altera el caso normal.
        var fairingDefaultTelemetry = MeasureTelemetry(hud, fairingSim, fairingVessel, viewport);
        string[] defaultFairingCells =
            (TaggedLine(fairingDefaultTelemetry.Text, HudFairingLine) ?? string.Empty).Split("   ");

        bool fairingDefaultShown = defaultFairingCells.Length == 2
                                   && defaultFairingCells[0] == "Carenado: 1 puesto"
                                   && defaultFairingCells[1]
                                       == $"separa a {FairingSplit.SeparationSpeed(1.0):0.00} m/s";

        // La velocidad de separacion es la que aplica el vuelo, no una constante
        // copiada. Se sube la perilla a 2,0 y se pide el valor efectivo al
        // simulador: si el HUD siguiera copiando el default, la linea diria
        // 2,00 m/s y la comparacion de abajo la delataria.
        fairingSim.FairingForceMultiplier = 2.0;
        double fairingSpeed = fairingSim.FairingSeparationSpeed;
        var fairingAttachedTelemetry = MeasureTelemetry(hud, fairingSim, fairingVessel, viewport);
        string[] attachedFairingCells =
            (TaggedLine(fairingAttachedTelemetry.Text, HudFairingLine) ?? string.Empty).Split("   ");

        bool fairingAttachedShown = attachedFairingCells.Length == 2
                                    && attachedFairingCells[0] == "Carenado: 1 puesto"
                                    && attachedFairingCells[1] == $"separa a {fairingSpeed:0.00} m/s";

        bool fairingSeparatedByCore = fairingSim.SeparateFairing(fairing);
        var fairingSeparatedTelemetry = MeasureTelemetry(hud, fairingSim, fairingVessel, viewport);
        string[] separatedFairingCells =
            (TaggedLine(fairingSeparatedTelemetry.Text, HudFairingLine) ?? string.Empty).Split("   ");

        bool fairingSeparatedShown = fairingSeparatedByCore
                                     && !fairing.Attached
                                     && separatedFairingCells.Length == 2
                                     && separatedFairingCells[0] == "Carenado: separado"
                                     && separatedFairingCells[1] == $"se separo a {fairingSpeed:0.00} m/s";

        // El campo `aplicada=` comparaba la velocidad de los escombros con la
        // del simulador, no con el número que el HUD publica: una lectura
        // equivocada de la línea lo dejaba en verde. Ahora el número se extrae
        // del texto que ve el jugador, la celda `se separo a X m/s`, y se
        // contrasta contra la velocidad real de los escombros. La comparación
        // de la celda contra el simulador sigue estando arriba
        // (`fairingSeparatedShown`), así que con las dos el escombro queda
        // atado a la regla por transitividad.
        double debrisSpeed = fairingSim.Debris.Count > 0
            ? fairingSim.Debris
                .Max(d => (d.Body.Velocity - fairingSim.RigidBody.Velocity).Magnitude)
            : double.NaN;

        double publishedSpeed = double.NaN;
        bool fairingSpeedApplied = fairingSeparatedByCore
                                   && separatedFairingCells.Length == 2
                                   && TryReadSpeedCell(separatedFairingCells[1], out publishedSpeed)
                                   && System.Math.Abs(publishedSpeed - debrisSpeed)
                                   <= SpeedCellTolerance;

        // Que la prueba muerda: el caso puesto, repetido despues de separar, ya
        // no puede seguir diciendo "puesto".
        bool fairingForcedRed = attachedFairingCells.Length == 2
                                && attachedFairingCells[0] == "Carenado: 1 puesto"
                                && separatedFairingCells.Length == 2
                                && separatedFairingCells[0] != attachedFairingCells[0];

        fairing.Attached = true;
        fairingVessel.RecalculateMassProperties();
        var fairingRestoredTelemetry = MeasureTelemetry(hud, fairingSim, fairingVessel, viewport);
        bool fairingRestored = TaggedLine(fairingRestoredTelemetry.Text, HudFairingLine)
                               == string.Join("   ", attachedFairingCells);

        bool fairingHidden = !piecesTelemetry.Text.Contains(HudFairingLine, System.StringComparison.Ordinal);

        bool fairingFit = fairingDefaultTelemetry.Fits
                          && fairingAttachedTelemetry.Fits
                          && fairingSeparatedTelemetry.Fits
                          && fairingRestoredTelemetry.Fits;
        bool fairingOk = fairingDefaultShown && fairingAttachedShown && fairingSeparatedShown
                         && fairingSpeedApplied && fairingForcedRed && fairingRestored
                         && fairingHidden && fairingFit;

        GD.Print($"HUDTEST torre armada=\"{string.Join("   ", armedTowerCells)}\" " +
                 $"sin_mando=\"{string.Join("   ", blockedTowerCells)}\" " +
                 $"desprendida=\"{string.Join("   ", detachedTowerCells)}\" " +
                 $"motivo=\"{towerRejection}\" ancho={towerBlockedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"entra={towerFit} falta_sin_pieza={towerHidden} " +
                 $"forzado={towerForcedRed} restaurada={towerRestored} ok={towerOk}");
        GD.Print($"HUDTEST carenado puesto=\"{string.Join("   ", attachedFairingCells)}\" " +
                 $"separado=\"{string.Join("   ", separatedFairingCells)}\" " +
                 $"default=\"{string.Join("   ", defaultFairingCells)}\" " +
                 $"ancho={fairingAttachedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"ancho_separado={fairingSeparatedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"entra={fairingFit} falta_sin_pieza={fairingHidden} " +
                 $"aplicada={fairingSpeedApplied} " +
                 $"celda={publishedSpeed:0.00} escombros={debrisSpeed:0.00} " +
                 $"forzado={fairingForcedRed} restaurado={fairingRestored} ok={fairingOk}");

        // Senal de acople. Las tres condiciones existen en DockingRules y el
        // jugador no veia ninguna: no sabia si sus puertos estaban en rango ni
        // cuanto le faltaba para acoplar. Se mide un caso en rango y uno por
        // cada condicion que falla, cada uno con la linea que ve el jugador, y
        // despues los dos silencios: sin puerto propio y sin otra nave. Los
        // valores de la linea salen de la regla medida, no de una copia: si el
        // HUD recalculara la distancia o el angulo, el texto no coincidiria con
        // lo que DockingRules mide para el mismo par de naves.
        (Vessel Vessel, FlightSimulator Sim) ownDock = DockingFlight(system, earth, withPort: true);
        (Vessel Vessel, FlightSimulator Sim) otherDock = DockingFlight(system, earth, withPort: true);
        (Vessel Vessel, FlightSimulator Sim) bareDock = DockingFlight(system, earth, withPort: false);

        var dockInRange = MeasureDocking(hud, ownDock, otherDock, 1.0, 0.0, 0.0, viewport);

        // El veredicto del caso en rango se pide a DockingRules.CanDock, la misma
        // funcion que decide el vuelo y que dice que condicion falla: con el
        // motivo vacio, la linea "en rango" y el acople real no pueden discrepar.
        // La consulta va antes de mover el par para los casos que fallan.
        bool dockVerdict = DockingRules.CanDock(
            ownDock.Vessel,
            ownDock.Sim.RigidBody,
            otherDock.Vessel,
            otherDock.Sim.RigidBody,
            out string dockVerdictReason);

        var dockFar = MeasureDocking(hud, ownDock, otherDock, 3.2, 0.0, 0.0, viewport);
        var dockFast = MeasureDocking(hud, ownDock, otherDock, 0.5, 2.4, 0.0, viewport);
        var dockTurned = MeasureDocking(hud, ownDock, otherDock, 0.5, 0.0, 17.0, viewport);

        // Cada caso tiene que fallar por una sola condicion: si fallaran dos, la
        // linea esperada no diria cual de las tres reporta el HUD.
        bool dockInRangeLine = dockInRange.Line == "Acople: en rango"
                               && dockVerdict
                               && dockVerdictReason.Length == 0;

        string dockExpectedFar = $"Acople: falta {dockFar.Check.Distance - DockingRules.MaxDistance:0.0} m";
        bool dockDistanceLine = dockFar.Line == dockExpectedFar
                                && !dockFar.Check.DistanceOk
                                && dockFar.Check.SpeedOk
                                && dockFar.Check.AngleOk;

        string dockExpectedFast =
            $"Acople: acerca {dockFast.Check.RelativeSpeed - DockingRules.MaxRelativeSpeed:0.0} m/s";
        bool dockSpeedLine = dockFast.Line == dockExpectedFast
                             && !dockFast.Check.SpeedOk
                             && dockFast.Check.DistanceOk
                             && dockFast.Check.AngleOk;

        string dockExpectedTurned =
            $"Acople: gira {dockTurned.Check.AngleError * MathUtil.Rad2Deg:0} grados";
        bool dockAngleLine = dockTurned.Line == dockExpectedTurned
                             && !dockTurned.Check.AngleOk
                             && dockTurned.Check.SpeedOk
                             && dockTurned.Check.DistanceOk;

        // El umbral de aviso tiene su borde: a 60 m la vecina ya no es "cerca" y
        // la linea falta; a 49 m aparece, con lo que falta para llegar a los 2 m
        // de la regla. Sin este par, el umbral de presentacion no estaria
        // medido por ningun caso.
        var dockBeyond = MeasureDocking(hud, ownDock, otherDock, 60.0, 0.0, 0.0, viewport);
        var dockInside = MeasureDocking(hud, ownDock, otherDock, 49.0, 0.0, 0.0, viewport);
        bool dockRangeGate = dockBeyond.Line.Length == 0
                             && dockInside.Line ==
                             $"Acople: falta {dockInside.Check.Distance - DockingRules.MaxDistance:0.0} m";

        // Sin otra nave la linea no existe aunque la geometria este en rango, y
        // sin puerto propio tampoco, aunque la vecina tenga el suyo a un metro.
        hud.Fleet = null;
        var dockNoNeighbour = MeasureTelemetry(hud, ownDock.Sim, ownDock.Vessel, viewport);
        bool dockHiddenWithoutNeighbour =
            !dockNoNeighbour.Text.Contains(HudDockingLine, System.StringComparison.Ordinal);

        DockingPlace(bareDock.Sim, otherDock.Sim, 1.0, 0.0, 0.0);
        hud.Fleet = new[] { otherDock.Sim };
        var dockNoPort = MeasureTelemetry(hud, bareDock.Sim, bareDock.Vessel, viewport);
        bool dockHiddenWithoutPort =
            !dockNoPort.Text.Contains(HudDockingLine, System.StringComparison.Ordinal);

        // Que la prueba muerda: con el caso en rango medido se invierte una
        // condicion por el camino real (la otra nave se acerca demasiado rapido)
        // y la linea tiene que dejar de decir "en rango". Despues se restaura la
        // geometria y la linea vuelve a su texto.
        DockingPlace(ownDock.Sim, otherDock.Sim, 1.0, 5.0, 0.0);
        hud.Fleet = new[] { otherDock.Sim };
        var dockForced = MeasureTelemetry(hud, ownDock.Sim, ownDock.Vessel, viewport);
        string dockForcedLine = TaggedLine(dockForced.Text, HudDockingLine) ?? string.Empty;
        bool dockForcedRed = dockForcedLine != dockInRange.Line
                             && dockForcedLine.StartsWith(
                                 "Acople: acerca ", System.StringComparison.Ordinal);

        DockingPlace(ownDock.Sim, otherDock.Sim, 1.0, 0.0, 0.0);
        var dockRestored = MeasureTelemetry(hud, ownDock.Sim, ownDock.Vessel, viewport);
        bool dockRestoredLine = TaggedLine(dockRestored.Text, HudDockingLine) == dockInRange.Line;

        hud.Fleet = null;

        // El caso nuevo se mide con la fuente del tema: el peor ancho medido hoy
        // es 756/1280, y la linea de acople tiene que entrar igual que las demas.
        bool dockFits = dockInRange.Fits && dockFar.Fits && dockFast.Fits && dockTurned.Fits
                        && dockNoNeighbour.Fits && dockNoPort.Fits;
        bool dockOk = dockInRangeLine && dockDistanceLine && dockSpeedLine && dockAngleLine
                      && dockRangeGate
                      && dockHiddenWithoutNeighbour && dockHiddenWithoutPort
                      && dockForcedRed && dockRestoredLine && dockFits;

        GD.Print($"HUDTEST acople en_rango=\"{dockInRange.Line}\" " +
                 $"distancia=\"{dockFar.Line}\" (puertos a {dockFar.Check.Distance:0.000} m) " +
                 $"velocidad=\"{dockFast.Line}\" (relativa {dockFast.Check.RelativeSpeed:0.000} m/s) " +
                 $"angulo=\"{dockTurned.Line}\" " +
                 $"(error {dockTurned.Check.AngleError * MathUtil.Rad2Deg:0.0} grados) " +
                 $"veredicto={dockVerdict} motivo=\"{dockVerdictReason}\" " +
                 $"lineas={dockInRangeLine} distancia_ok={dockDistanceLine} " +
                 $"velocidad_ok={dockSpeedLine} angulo_ok={dockAngleLine}");
        GD.Print($"HUDTEST acople umbral={dockRangeGate} a_fuera=\"{dockBeyond.Line}\" " +
                 $"a_dentro=\"{dockInside.Line}\" sin_puerto={dockHiddenWithoutPort} " +
                 $"sin_vecina={dockHiddenWithoutNeighbour} forzado={dockForcedRed} " +
                 $"linea_forzada=\"{dockForcedLine}\" restaurado={dockRestoredLine} ok={dockOk}");
        GD.Print($"HUDTEST acople ancho={dockInRange.Width} distancia={dockFar.Width} " +
                 $"velocidad={dockFast.Width} angulo={dockTurned.Width} " +
                 $"alto={dockTurned.Height} limite={Measure(viewport.X)} entra={dockFits}");

        // La nave de la partida rapida, la que arma DemoRocket. Sin puerto
        // propio la linea "Acople:" que se mide arriba no puede aparecer nunca en
        // la partida normal: el modulo de la tecla Y si trae puerto y su aviso
        // invita a atracar, pero DockingRules exige puerto en las dos naves.
        // La comprobacion arma la nave real del jugador y cuenta los puertos por
        // la misma condicion que usa DockingRules.Ports: pieza unida y categoria
        // Docking. El nombre de la nave va en la linea para que un rojo diga cual
        // vehiculo hay que arreglar.
        Vessel demoShip = DemoRocket.Build();
        int demoPorts = demoShip.Parts
            .Count(part => part.Attached && part.Definition.Category == PartCategory.Docking);
        bool demoPortOk = demoPorts > 0;

        GD.Print($"HUDTEST acople nave=\"{demoShip.Name}\" puertos={demoPorts} " +
                 $"piezas={demoShip.Parts.Count} masa={demoShip.TotalMass:0.00} ok={demoPortOk}");

        if (!demoPortOk)
        {
            GD.Print($"HUDTEST acople FALLA nave=\"{demoShip.Name}\" sin puerto de atraque: " +
                     $"la linea Acople: no puede aparecer en la partida rapida");
        }

        // Aviso de acople consumado. La linea "Acople:" se apaga justo cuando la
        // otra nave sale de la flota, asi que el jugador veia irse la senal y una
        // nave sin ninguna confirmacion. Se consume un acople real por el mismo
        // camino que usa el vuelo (VesselMerge.TryMerge) y se mide el aviso que
        // queda: la invitada nombrada y la masa resultante del anfitrion, que es
        // la que la telemetria publica despues de la fusion.
        (Vessel Vessel, FlightSimulator Sim) hostDock = DockingMergeFlight(system, earth, "Estacion");
        (Vessel Vessel, FlightSimulator Sim) guestDock = DockingMergeFlight(system, earth, "Modulo");

        // Geometria del acople: puertos enfrentados, el de la invitada una celda
        // por encima del anfitrion, que es la colocacion con la que el nucleo
        // fusiona sin solapar piezas. Se apoya en los puertos que mide
        // DockingRules, no en una conversion copiada.
        hostDock.Sim.RigidBody.Angle = 0.0;
        guestDock.Sim.RigidBody.Angle = System.Math.PI;
        var hostOrigin = new Vec2d(earth.Radius + 200_000.0, 0.0);
        hostDock.Sim.RigidBody.Position = hostOrigin;
        guestDock.Sim.RigidBody.Position = hostOrigin;
        guestDock.Sim.RigidBody.Position +=
            DockingRules.Ports(hostDock.Vessel, hostDock.Sim.RigidBody)[0]
            - DockingRules.Ports(guestDock.Vessel, guestDock.Sim.RigidBody)[0]
            + new Vec2d(0.0, 1.0);

        double dockMassBefore = hostDock.Vessel.TotalMass;
        bool dockConsumed = VesselMerge.TryMerge(
            hostDock.Vessel,
            hostDock.Sim.RigidBody,
            guestDock.Vessel,
            guestDock.Sim.RigidBody,
            out string dockConsumedReason);
        hostDock.Sim.RefreshMass();

        string dockExpectedNotice = $"Acople con Modulo: masa {hostDock.Vessel.TotalMass:0.00} t.";
        hud.ShowMessage(Hud.DockedNotice(guestDock.Vessel.Name, hostDock.Vessel.TotalMass));
        string dockNotice = hud.MessageText;
        bool dockNoticeShown = dockConsumed && dockNotice == dockExpectedNotice;

        // Que la prueba muerda: el mismo aviso con la masa de antes del acople
        // tiene que quedar distinto. Si la senal negara la masa resultante, el
        // texto no coincidiria con la que publica la telemetria del anfitrion.
        string dockStaleNotice = Hud.DockedNotice(guestDock.Vessel.Name, dockMassBefore);
        bool dockNoticeForcedRed = dockStaleNotice != dockExpectedNotice
                                   && dockMassBefore < hostDock.Vessel.TotalMass;

        bool dockNoticeOk = dockNoticeShown && dockNoticeForcedRed;

        GD.Print($"HUDTEST acople aviso=\"{dockNotice}\" " +
                 $"esperado=\"{dockExpectedNotice}\" consumado={dockConsumed} " +
                 $"masa_antes={dockMassBefore:0.00} masa_despues={hostDock.Vessel.TotalMass:0.00} " +
                 $"motivo=\"{dockConsumedReason}\" viejo=\"{dockStaleNotice}\" " +
                 $"forzado={dockNoticeForcedRed} ok={dockNoticeOk}");

        // Marca permanente de anclaje. El vuelo de arriba es la misma capsula
        // apoyada en la Luna: se mide primero anclada y con el piloto de
        // ascenso emitiendo su marca, para que las dos marcas condicionales de
        // la linea de modo tengan que convivir, y despues suelta, que es el
        // caso existente en el que la marca tiene que faltar.
        vessel.IsAnchored = true;
        hud.Guidance = new AscentGuidance();
        bool anchoredWhenMeasured = vessel.IsAnchored;
        var anchoredTelemetry = MeasureTelemetry(hud, sim, vessel, viewport);

        vessel.IsAnchored = false;
        hud.Guidance = null;
        var releasedTelemetry = MeasureTelemetry(hud, sim, vessel, viewport);

        bool anchorShown = anchoredTelemetry.Text.Contains(HudAnchorMark);
        bool anchorCoexists = anchorShown
                              && anchoredTelemetry.Text.Contains(HudAutopilotMark);
        bool anchorHidden = !releasedTelemetry.Text.Contains(HudAnchorMark);
        bool anchorOk = anchoredTelemetry.Fits && releasedTelemetry.Fits
                        && anchorShown && anchorCoexists && anchorHidden;

        GD.Print($"HUDTEST anclaje anclada={anchoredWhenMeasured} " +
                 $"marca={anchorShown} entra={anchoredTelemetry.Fits}");
        GD.Print($"HUDTEST telemetria ancho={anchoredTelemetry.Width}/{Measure(viewport.X)} " +
                 $"alto={anchoredTelemetry.Height}/{Measure(viewport.Y)} " +
                 $"entra={anchoredTelemetry.Fits} caso=anclada " +
                 $"piloto={anchoredTelemetry.Text.Contains(HudAutopilotMark)} " +
                 $"suelta_marca={releasedTelemetry.Text.Contains(HudAnchorMark)} " +
                 $"modo={anchoredTelemetry.Mode}");

        // Danio visible. PartInstance.Integrity no se publicaba en ninguna linea
        // y el renderer pinta por categoria, no por estado, asi que el jugador
        // volaba con una pieza al 40 % sin enterarse. Se mide la linea de modo de
        // una nave con la capsula al 0,4 y las dos marcas condicionales que ya
        // existian (piloto y anclaje), para comprobar que la de dano aparece,
        // nombra la pieza y su porcentaje, y no pisa a las otras dos. Despues se
        // cura la pieza y la marca tiene que faltar.
        PartInstance damagedPart = vessel.Parts.First();
        damagedPart.Integrity = 0.4;
        int damagedPercent = (int)System.Math.Round(damagedPart.Integrity * 100.0);

        vessel.IsAnchored = true;
        hud.Guidance = new AscentGuidance();
        var damagedTelemetry = MeasureTelemetry(hud, sim, vessel, viewport);

        vessel.IsAnchored = false;
        hud.Guidance = null;

        damagedPart.Integrity = 1.0;
        var healedTelemetry = MeasureTelemetry(hud, sim, vessel, viewport);

        string damagedMode = TaggedLine(damagedTelemetry.Text, "Modo ") ?? string.Empty;
        bool damageShown = damagedMode.Contains(HudDamageMark)
                           && damagedMode.Contains(HudDamagePart)
                           && damagedMode.Contains($"{damagedPercent}%");
        bool damageCoexists = damagedMode.Contains(HudAutopilotMark)
                              && damagedMode.Contains(HudAnchorMark);
        bool damageHidden = !healedTelemetry.Text.Contains(HudDamageMark)
                            && !healedTelemetry.Text.Contains(HudDamagePart);

        // La marca se afirma entera y no por tres subcadenas: el texto completo,
        // con sus tres espacios delante y su corchete cerrado, para que invertir
        // la pieza y el porcentaje tambien ponga la corrida en rojo.
        bool damageExact = damagedMode.EndsWith(
            $"   [dano: {HudDamagePart} {damagedPercent}%]",
            System.StringComparison.Ordinal);
        bool damageOk = damagedTelemetry.Fits && damageShown && damageExact
                        && damageCoexists && damageHidden;

        GD.Print($"HUDTEST dano pieza={damagedPart.Definition.Id}/{damagedPercent}% " +
                 $"entra={damagedTelemetry.Fits} " +
                 $"ancho={damagedTelemetry.Width}/{Measure(viewport.X)} " +
                 $"marca={damageShown} convive={damageCoexists} sana_falta={damageHidden} " +
                 $"linea=\"{damagedMode}\" ok={damageOk}");

        // Fases del piloto de maniobra y de la transferencia automatica: la
        // telemetria imprimia el nombre del enum en ingles. Se arma un piloto
        // esperando el encendido y una transferencia esperando la ventana, que
        // son las dos fases en las que el jugador pasa mas tiempo mirando la
        // linea, y se revisa el texto medido.
        var phaseVessel = DemoRocket.Build();
        phaseVessel.SetEngines(true);
        var phaseSim = new FlightSimulator(
            system,
            phaseVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
        phaseSim.SetOrbit(100_000);

        ConicOrbit phaseOrbit = phaseSim.CurrentOrbit!;
        var phaseNode = new ManoeuvreNode(
            phaseOrbit,
            phaseOrbit.NextTimeAtTrueAnomaly(phaseSim.Time, System.Math.PI),
            150,
            0);

        hud.Burn = new BurnAutopilot(
            phaseNode,
            phaseNode.BurnDuration(phaseVessel.EffectiveIsp, phaseVessel.MassFlow, phaseVessel.TotalMass));

        TransferPlan? phasePlan = TransferPlanner.TryHohmann(
            phaseOrbit,
            moon.Orbit!,
            earth.Mass,
            phaseSim.Time);

        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null
            : new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);

        var phaseTelemetry = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        string pilotLine = TaggedLine(phaseTelemetry.Text, "Piloto ") ?? string.Empty;
        string transferPhaseLine = TaggedLine(phaseTelemetry.Text, "Transferencia ") ?? string.Empty;
        bool phaseSpanish = phasePlan is not null
                            && pilotLine.Contains("Piloto en espera", System.StringComparison.Ordinal)
                            && transferPhaseLine.Contains("esperando ventana", System.StringComparison.Ordinal)
                            && !EnglishPhaseNames.Any(pilotLine.Contains)
                            && !EnglishPhaseNames.Any(transferPhaseLine.Contains);

        // Todas las fases, no solo las dos del vuelo medido: si un enum gana un
        // valor, el HUD no puede terminar filtrando el nombre interno ni
        // repitiendo el texto de otra fase. La prueba recorre los valores del
        // enum, asi que un valor nuevo entra solo.
        string[] burnWords = System.Enum.GetValues<BurnPhase>().Select(Hud.BurnPhaseText).ToArray();
        string[] transferWords = System.Enum.GetValues<TransferPhase>().Select(Hud.TransferPhaseText).ToArray();
        bool phasesComplete = burnWords.Distinct().Count() == burnWords.Length
                              && transferWords.Distinct().Count() == transferWords.Length
                              && burnWords.All(word => word.Length > 0 && word != "desconocido"
                                                       && !HasAccentedLetter(word))
                              && transferWords.All(word => word.Length > 0 && word != "desconocida"
                                                           && !HasAccentedLetter(word));

        // Estado del vuelo, combustible, velocidad y aviso termico. Las cuatro
        // lineas se dibujan en cada fotograma y el autotest solo vigilaba que
        // entraran en pantalla: la palabra de modo, la cifra de combustible y la
        // de velocidad podian cambiar de redaccion sin que nada se pusiera rojo.
        // La linea de modo se afirmaba por su forma ("Modo " y "tiempo x") y no
        // por sus palabras; la de dano, por tres subcadenas y no por el texto
        // completo. Cada caso lee la celda del texto medido (lo que ve el
        // jugador) y la contrasta con las cifras del nucleo, no con una copia
        // del formateo: la carga de combustible, la masa, el delta-v y las tres
        // velocidades salen de las propiedades del vuelo.
        hud.Node = null;
        hud.Burn = null;
        hud.Transfer = null;
        hud.Target = null;
        hud.TransferPilot = null;
        hud.Guidance = null;
        hud.Fleet = null;
        vessel.IsAnchored = false;

        var landedText = MeasureTelemetry(hud, sim, vessel, viewport);
        var flyingText = MeasureTelemetry(hud, bare.Sim, bare.Vessel, viewport);

        string[] landedModeCells = (TaggedLine(landedText.Text, "Modo ") ?? string.Empty).Split("   ");
        string[] flyingModeCells = (TaggedLine(flyingText.Text, "Modo ") ?? string.Empty).Split("   ");

        // Los dos unicos modos que los vuelos medidos alcanzan por el camino
        // real: la capsula apoyada en la Luna y el descenso con aire. Las
        // palabras son las que lee el jugador, y el multiplicador de tiempo sale
        // del control de tiempo del propio vuelo.
        bool modeWordsShown = landedText.Mode == FlightMode.Landed
                              && flyingText.Mode == FlightMode.Physics
                              && landedModeCells.ElementAtOrDefault(0) == "Modo apoyada"
                              && landedModeCells.ElementAtOrDefault(1) == $"tiempo x{sim.Warp.Speed:0.###}"
                              && flyingModeCells.ElementAtOrDefault(0) == "Modo vuelo"
                              && flyingModeCells.ElementAtOrDefault(1) == $"tiempo x{bare.Sim.Warp.Speed:0.###}";

        // Combustible: la linea que dice cuanto queda, cuanto pesa la nave y que
        // delta-v le queda. Antes de esta medicion no habia ninguna asercion
        // sobre ella en todo el autotest. Se mide sobre la nave de la partida
        // rapida, que es la que lleva tanques y motores de verdad.
        var fuelVessel = DemoRocket.Build();
        fuelVessel.SetEngines(true);

        double fuelAngle = DryAngle(system, earth);
        double fuelTerrain = system.TerrainHeightAt(earth, fuelAngle);
        var fuelSim = new FlightSimulator(
            system,
            fuelVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(fuelAngle, earth.Radius + fuelTerrain + 1_000.0),
                Vec2d.Zero));

        var fuelTelemetry = MeasureTelemetry(hud, fuelSim, fuelVessel, viewport);
        string fuelLine = TaggedLine(fuelTelemetry.Text, "Combustible ") ?? string.Empty;
        string expectedFuelLine =
            $"Combustible {fuelVessel.FuelMass:0.00} t   masa {fuelVessel.TotalMass:0.00} t   " +
            $"delta-v {fuelVessel.DeltaV:0} m/s";
        bool fuelLineOk = fuelVessel.FuelMass > 0
                          && fuelVessel.DeltaV > 0
                          && fuelLine == expectedFuelLine
                          && fuelTelemetry.Fits;

        double fuelBeforeBurn = fuelVessel.FuelMass;
        fuelSim.Throttle = 0.35;
        fuelSim.AdvancePhysics(frame);
        var poweredHud = MeasureTelemetry(hud, fuelSim, fuelVessel, viewport);
        double fuelRateKg = fuelSim.MotorFuelRate * 1000;
        var poweredLine = TaggedLine(poweredHud.Text, "Consumo ");
        double poweredHeat = fuelSim.PeakTemperature;
        fuelSim.Throttle = 0;
        fuelSim.AdvancePhysics(frame);
        var cutHud = MeasureTelemetry(hud, fuelSim, fuelVessel, viewport);
        var cutLine = TaggedLine(cutHud.Text, "Consumo ");
        bool poweredConsumption = fuelRateKg > 0 && fuelVessel.FuelMass < fuelBeforeBurn
            && poweredHud.Fits && cutHud.Fits
            && poweredLine == $"Consumo {fuelRateKg:0.0} kg/s · Carga térmica {poweredHeat:0} (modelo)"
            && cutLine == $"Consumo {0.0:0.0} kg/s · Carga térmica {fuelSim.PeakTemperature:0} (modelo)";
        GD.Print($"HUDTEST consumo_descenso potencia={fuelRateKg:F1} corte={fuelSim.MotorFuelRate:F1} ok={poweredConsumption}");

        // Velocidad: la linea del segundo renglon, con la vertical y la
        // horizontal en el parentesis. Tampoco tenia asercion. Se mide sobre el
        // descenso real en la atmosfera, que trae los tres numeros no nulos.
        string speedLine = TaggedLine(flyingText.Text, "Velocidad ") ?? string.Empty;
        string expectedSpeedLine =
            $"Velocidad {bare.Sim.Speed:0} m/s   " +
            $"(vertical {bare.Sim.VerticalSpeed:0}   horizontal {bare.Sim.HorizontalSpeed:0})";
        bool speedLineOk = bare.Sim.Speed > 0
                           && speedLine == expectedSpeedLine;

        // En una cápsula fría sin motor no se necesita el renglón. El aviso aparece
        // solo por encima del 70 % de la tolerancia. Se mide una capsula sola
        // con la temperatura puesta a mano por debajo y por encima de ese
        // umbral, y despues fria, para que el sufijo condicional quede medido en
        // sus dos estados. La tolerancia no se copia: sale de la pieza.
        var heatVessel = new Vessel("Termico");
        PartInstance heatPart = heatVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        double heatAngle = DryAngle(system, earth);
        double heatTerrain = system.TerrainHeightAt(earth, heatAngle);
        var heatSim = new FlightSimulator(
            system,
            heatVessel,
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(heatAngle, earth.Radius + heatTerrain + 1_000.0),
                Vec2d.Zero));

        double heatTolerance = heatVessel.Parts
            .Where(part => part.Attached)
            .Select(part => part.Definition.HeatTolerance)
            .DefaultIfEmpty(400)
            .Min();
        double coolPeak = System.Math.Round(heatTolerance * 0.5);
        double hotPeak = System.Math.Round(heatTolerance * 0.8);

        heatPart.Temperature = coolPeak;
        var coolTelemetry = MeasureTelemetry(hud, heatSim, heatVessel, viewport);
        string coolLine = TaggedLine(coolTelemetry.Text, "Carga térmica ") ?? string.Empty;
        bool coolNamed = coolLine == $"Carga térmica {coolPeak:0} (modelo)"
                         && !coolLine.Contains("SOBRECALENTANDO", System.StringComparison.Ordinal);

        heatPart.Temperature = hotPeak;
        var hotTelemetry = MeasureTelemetry(hud, heatSim, heatVessel, viewport);
        string hotLine = TaggedLine(hotTelemetry.Text, "Carga térmica ") ?? string.Empty;
        bool hotNamed = hotLine
                        == $"Carga térmica {hotPeak:0} (modelo)   SOBRECALENTANDO";

        heatPart.Temperature = 0.0;
        var coldTelemetry = MeasureTelemetry(hud, heatSim, heatVessel, viewport);
        bool coldQuiet = TaggedLine(coldTelemetry.Text, "Carga térmica ") is null
            && TaggedLine(coldTelemetry.Text, "Consumo ") is null;

        bool thermalOk = coolNamed && hotNamed && coldQuiet
                         && coolTelemetry.Fits
                         && hotTelemetry.Fits
                         && coldTelemetry.Fits;

        // La marca de dano se afirma entera en el bloque que la mide
        // (`damageExact`); aca solo se suma a la corrida.
        bool textOk = modeWordsShown && fuelLineOk && poweredConsumption && speedLineOk && thermalOk;

        GD.Print($"HUDTEST texto modo_apoyada=\"{landedModeCells.ElementAtOrDefault(0)}\" " +
                 $"modo_vuelo=\"{flyingModeCells.ElementAtOrDefault(0)}\" " +
                 $"combustible=\"{fuelLine}\" velocidad=\"{speedLine}\" " +
                 $"termico=\"{coolLine}\"|\"{hotLine}\" dano=\"{damagedMode}\" " +
                 $"modo_ok={modeWordsShown} combustible_ok={fuelLineOk} " +
                 $"velocidad_ok={speedLineOk} termico_ok={thermalOk} " +
                 $"dano_exacto={damageExact} " +
                 $"entra={fuelTelemetry.Fits && coolTelemetry.Fits && hotTelemetry.Fits && coldTelemetry.Fits} " +
                 $"ok={textOk}");

        // Renglones de altura, orbita, nodo, destino, mision y EVA (item 359).
        //
        // Eran los seis que ningun aserto miraba: la altura y la orbita pasaban
        // por `FormatDistance`, el destino por el reparto de `TransferPlanner` y
        // el resumen por `TelemetryRecorder`, todos privados del HUD, asi que
        // afirmarlos obligaba a copiar la regla de formato dentro de la prueba.
        // Ahora esa regla vive en `Hud.Format.cs` y la escena contrasta el
        // renglon medido (el que ve el jugador) contra la misma pieza con las
        // cifras del vuelo: aca no hay una segunda interpolacion.
        //
        // La pieza tiene un solo autor, y compararla consigo misma no muerde:
        // `renglonesPieza` fija su redaccion con cifras fijas, y es lo que se
        // pone en rojo si alguien cambia una unidad o un decimal. Sin esas
        // muestras, cambiar "km" en la pieza dejaria verdes los dos lados del
        // aserto porque cambian juntos.
        //
        // El separador decimal sale de la cultura en curso a proposito: el HUD
        // escribe con la del jugador ("54,00 t" en es-ES) y fijar un punto aca
        // haria que la prueba midiera otra cosa que lo que ve el jugador.
        string decimalMark = System.Globalization.CultureInfo.CurrentCulture
            .NumberFormat.NumberDecimalSeparator;

        bool renglonesPieza =
            Hud.Distance(987.64) == $"987{decimalMark}6 m"
            && Hud.Distance(1_500.0) == $"1{decimalMark}50 km"
            && Hud.Distance(2_250_000.0) == $"2{decimalMark}250 Mm"
            && Hud.AltitudeLine(1_500.0) == $"Altura 1{decimalMark}50 km"
            && Hud.OrbitLine(null, earth.Radius) == "sin orbita"
            && Hud.OrbitLine(ConicOrbit.Circular(2_250_000.0, earth.Mass), 600_000.0)
                == $"apoapsis 1{decimalMark}650 Mm   periapsis 1{decimalMark}650 Mm"
            && Hud.NodeLine(60, 150, 0, 150, 12.3)
                == $"\nNodo en 60 s: prograde +150   radial 0   total 150 m/s   " +
                   $"quema 12{decimalMark}3 s"
            && Hud.NodeLine(60, 0, -5, 5, double.PositiveInfinity)
                == "\nNodo en 60 s: prograde 0   radial -5   total 5 m/s   quema sin motor encendido"
            && Hud.WindowText(true, 3.5) == $"ventana en 3{decimalMark}5 h"
            && Hud.WindowText(false, double.PositiveInfinity) == "sin ventana proxima"
            && Hud.TransferLine("Moon", 3_900, -100, 400, 12.5, Hud.WindowText(true, 3.5))
                == $"\nDestino Moon: dv 3900 m/s (-100 + 400)   " +
                   $"viaje 12{decimalMark}5 h   ventana en 3{decimalMark}5 h"
            && Hud.NoPlanLine("Moon", null) == "\nDestino Moon: sin plan"
            && Hud.NoPlanLine("Moon", TransferBlock.SameOrbit)
                == "\nDestino Moon: sin plan (ya esta en la orbita del destino)"
            && Hud.MissionLine(1_500, 300, 25, 8, 4.5)
                == $"\nMision: altura max 1{decimalMark}50 km   velocidad max 300 m/s   " +
                   $"calor max 25°   combustible 8{decimalMark}00 -> 4{decimalMark}50 t"
            && Hud.EvaLine("Tripulante 1", 100, 100, 0)
                == "\nEVA Tripulante 1: propelente 100/100   rumbo 0°";

        // La capsula apoyada en la Luna, con el tripulante ya afuera, aporta la
        // altura en metros, la ausencia de orbita y la linea de EVA.
        var restText = MeasureTelemetry(hud, sim, vessel, viewport);

        string altitudeRestLine = TaggedLine(restText.Text, "Altura ") ?? string.Empty;
        bool altitudeRestOk = altitudeRestLine == Hud.AltitudeLine(sim.Altitude);

        string noOrbitLine = TaggedLine(restText.Text, "sin orbita") ?? string.Empty;
        bool noOrbitOk = sim.CurrentOrbit is null
                         && noOrbitLine == Hud.OrbitLine(null, moon.Radius);

        CrewMember? outsideNow = CrewRoster.Of(vessel).Outside;
        string evaLine = TaggedLine(restText.Text, "EVA ") ?? string.Empty;
        bool evaOk = outsideNow is not null
                     && restText.Text.Contains(
                         Hud.EvaLine(
                             outsideNow.Name,
                             outsideNow.Propellant,
                             outsideNow.MaxPropellant,
                             outsideNow.Angle * MathUtil.Rad2Deg),
                         System.StringComparison.Ordinal);

        // El vuelo en orbita de 100 km con el nodo y el plan de los pilotos
        // aporta la altura en kilometros, los dos radios de la orbita y los dos
        // renglones del destino. El nodo y el destino se ponen y se sacan aca
        // para medir sus renglones sin tocar los de los pilotos, que ya se
        // midieron arriba.
        hud.Node = phaseNode;
        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = null;
        var planText = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        string altitudeOrbitLine = TaggedLine(planText.Text, "Altura ") ?? string.Empty;
        bool altitudeOrbitOk = phaseSim.Altitude > 1_000.0
                               && altitudeOrbitLine == Hud.AltitudeLine(phaseSim.Altitude);

        string orbitLine = TaggedLine(planText.Text, "apoapsis ") ?? string.Empty;
        bool orbitOk = orbitLine == Hud.OrbitLine(phaseOrbit, earth.Radius);

        // Las piezas de abajo devuelven el renglon con su salto de linea, porque
        // el HUD solo las concatena: por eso el aserto busca el bloque entero
        // dentro del texto medido y no la linea recortada.
        string nodeLine = TaggedLine(planText.Text, "Nodo en ") ?? string.Empty;
        bool nodeOk = planText.Text.Contains(
            Hud.NodeLine(
                phaseNode.TimeUntil(phaseSim.Time),
                phaseNode.ProgradeDeltaV,
                phaseNode.RadialDeltaV,
                phaseNode.TotalDeltaV,
                phaseNode.BurnDuration(
                    phaseVessel.EffectiveIsp,
                    phaseVessel.MassFlow,
                    phaseVessel.TotalMass)),
            System.StringComparison.Ordinal);

        string targetLine = TaggedLine(planText.Text, "Destino ") ?? string.Empty;
        bool targetPlanOk = phasePlan is not null
                            && planText.Text.Contains(
                                Hud.TransferLine(
                                    moon.DisplayName,
                                    phasePlan.TotalDeltaV,
                                    phasePlan.DepartureDeltaV,
                                    phasePlan.ArrivalDeltaV,
                                    phasePlan.TransferTime / 3600.0,
                                    Hud.WindowText(
                                        phasePlan.HasWindow,
                                        phasePlan.WaitTime(phaseSim.Time) / 3600.0)),
                                System.StringComparison.Ordinal);

        // El mismo destino con el plan anulado: el motivo lo escribe el
        // planificador y el HUD solo lo publica, asi que la prueba se lo pide a
        // la misma funcion en vez de copiar el texto.
        hud.Transfer = null;
        var noPlanText = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);
        string noPlanLine = TaggedLine(noPlanText.Text, "Destino ") ?? string.Empty;
        bool targetNoPlanOk = noPlanText.Text.Contains(
            Hud.NoPlanLine(
                moon.DisplayName,
                TransferPlanner.NoPlanReason(
                    phaseSim.CurrentOrbit,
                    moon.Orbit,
                    earth.Mass,
                    phaseSim.Time)),
            System.StringComparison.Ordinal);

        hud.Node = null;
        hud.Target = null;

        // Resumen de la mision: el historial se llena con dos muestras reales
        // del mismo vuelo (al soltarlo y dos segundos despues), asi que las
        // cifras las produce TelemetryRecorder y no la prueba. Antes la escena
        // del HUD no lo llenaba y el renglon no se medía.
        var missionVessel = DemoRocket.Build();
        missionVessel.SetEngines(true);
        var missionSim = new FlightSimulator(
            system,
            missionVessel,
            moon,
            new OrbitalState(0, Vec2d.FromAngle(0.0, moon.Radius + 100_000.0), Vec2d.Zero));
        missionSim.Throttle = 1.0;

        var missionRecorder = new TelemetryRecorder();
        missionRecorder.TryRecord(missionSim);

        for (int i = 0; i < 120; i++)
        {
            missionSim.AdvancePhysics(frame);
        }

        missionRecorder.TryRecord(missionSim);

        hud.Telemetry = missionRecorder;
        var missionText = MeasureTelemetry(hud, missionSim, missionVessel, viewport);
        hud.Telemetry = null;

        string missionLine = TaggedLine(missionText.Text, "Mision: ") ?? string.Empty;
        bool missionOk = missionRecorder.Samples.Count > 1
                         && missionText.Text.Contains(
                             Hud.MissionLine(
                                 missionRecorder.PeakAltitude,
                                 missionRecorder.PeakSpeed,
                                 missionRecorder.PeakTemperature,
                                 missionRecorder.InitialFuel,
                                 missionRecorder.FinalFuel),
                             System.StringComparison.Ordinal);

        // Bitacora de vuelo. El TelemetryRecorder guarda una muestra por segundo
        // de nueve campos y hasta hoy solo la leian las pruebas: el HUD publicaba
        // cinco agregados y el historial no tenia lector. El panel pide las
        // ultimas muestras a TelemetryRecorder.Log y la escena cuenta los
        // renglones: con un vuelo corto tiene que mostrar mas de uno, y un
        // historial largo se recorta al tope del panel.
        var logVessel = DemoRocket.Build();
        logVessel.SetEngines(true);
        var logSim = new FlightSimulator(
            system,
            logVessel,
            moon,
            new OrbitalState(0, Vec2d.FromAngle(0.0, moon.Radius + 100_000.0), Vec2d.Zero));
        logSim.Throttle = 1.0;

        var logRecorder = new TelemetryRecorder(intervalSeconds: 1.0);

        for (int i = 0; i < 3; i++)
        {
            logRecorder.TryRecord(logSim);

            for (int step = 0; step < 55; step++)
            {
                logSim.AdvancePhysics(frame);
            }
        }

        hud.Telemetry = logRecorder;
        hud.SetLogOpen(true);
        var logText = hud.MeasureLog();

        int logSamples = logRecorder.Samples.Count;
        int shownRows = logText.Text.Split('\n')
            .Count(line => line.StartsWith("t ", System.StringComparison.Ordinal));
        int expectedRows = logRecorder.Log(Hud.LogRowLimit).Count;

        bool logCounts = logSamples > 2 && expectedRows > 1 && shownRows == expectedRows;
        bool logNewest = logText.Text.Contains(
            Hud.LogLine(logRecorder.Log(Hud.LogRowLimit)[^1]),
            System.StringComparison.Ordinal);
        bool logHeader = logText.Text.StartsWith(Hud.LogHeader, System.StringComparison.Ordinal);
        bool logFits = InsideScreen(logText.Bounds, viewport);

        // Nueve muestras mas: el historial pasa el tope y el panel tiene que
        // mostrar exactamente Hud.LogRowLimit renglones, no todos.
        for (int i = 0; i < 9; i++)
        {
            logRecorder.TryRecord(logSim);

            for (int step = 0; step < 55; step++)
            {
                logSim.AdvancePhysics(frame);
            }
        }

        var logCappedText = hud.MeasureLog();
        int cappedRows = logCappedText.Text.Split('\n')
            .Count(line => line.StartsWith("t ", System.StringComparison.Ordinal));

        bool logCapped = logRecorder.Samples.Count > Hud.LogRowLimit
                         && cappedRows == Hud.LogRowLimit
                         && cappedRows < logRecorder.Samples.Count
                         && logCappedText.Text.StartsWith(
                             Hud.LogCountLine(Hud.LogRowLimit, logRecorder.Samples.Count),
                             System.StringComparison.Ordinal)
                         && InsideScreen(logCappedText.Bounds, viewport);

        // Sin historial el panel lo dice; no muestra solo el encabezado.
        hud.Telemetry = new TelemetryRecorder();
        var logEmptyText = hud.MeasureLog();
        bool logEmpty = logEmptyText.Text == Hud.LogEmptyLine;

        hud.SetLogOpen(false);
        bool logClosed = !hud.LogOpen;
        hud.Telemetry = null;

        // La tecla del panel, por su tabla: F1 alterna y otra tecla no la toca.
        bool logKeyOpens = Main.ApplyLogKey(Key.F1, open: false, out bool logKeyOpenState);
        bool logKeyCloses = Main.ApplyLogKey(Key.F1, open: true, out bool logKeyClosedState);
        bool logKeyOther = !Main.ApplyLogKey(Key.Z, open: true, out bool logKeyUntouched);
        bool logKeys = logKeyOpens && logKeyOpenState
                       && logKeyCloses && !logKeyClosedState
                       && logKeyOther && logKeyUntouched;

        // El relevo con C (item 529). La nave que toma el mando no puede heredar
        // el historial de la que lo deja: el recorder guarda el estado observado
        // de UN vuelo, y comparar el modo de la nave nueva contra el de la vieja
        // escribe un aterrizaje o una orbita que no ocurrieron.
        (bool fleetLogSeparate, bool fleetLogClean, bool fleetLogNoPhantom, bool fleetLogBack) =
            FleetLogSwitch(parent);
        bool logRelayOk = fleetLogSeparate && fleetLogClean && fleetLogNoPhantom && fleetLogBack;

        // El podado de la bitacora (item 566). El panel descarta las muestras y
        // los eventos que pasan su tope, y hasta este caso nada lo estaba
        // midiendo con el tope escrito aparte: `logCapped` decide contra
        // `Hud.LogRowLimit`, asi
        // que bajar el tope del codigo mueve la asercion que lo vigila. Aca el
        // tope es literal de la escena y ademas se miden los eventos, que no
        // tenian sonda: borrar el recorte de `Hud.LogText` dejaba la corrida
        // verde.
        (int trimSamples, int trimRows, int trimEvents, int trimEventRows,
            bool trimOldRowGone, bool trimNewRowKept,
            bool trimOldEventGone, bool trimNewEventKept) = LogTrim(parent);

        bool logTrimOk = trimSamples > LogRowsTope
                         && trimEvents > LogEventsTope
                         && trimRows == LogRowsTope
                         && trimEventRows == LogEventsTope
                         && trimOldRowGone && trimNewRowKept
                         && trimOldEventGone && trimNewEventKept;

        bool logOk = logCounts && logNewest && logHeader && logFits
                     && logCapped && logEmpty && logClosed && logKeys && logRelayOk
                     && logTrimOk;

        GD.Print($"HUDTEST bitacora muestras={logSamples} renglones={shownRows} " +
                 $"esperados={expectedRows} tope={cappedRows}/{Hud.LogRowLimit} " +
                 $"lineas_tope={logCappedText.Text.Split('\n').Length} " +
                 $"ancho={Measure(logText.Bounds.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(logText.Bounds.Size.Y)}/{Measure(viewport.Y)} " +
                 $"entra={logFits && InsideScreen(logCappedText.Bounds, viewport)} " +
                 $"ultima={logNewest} vacia={logEmpty} tecla={logKeys} cerrada={logClosed} " +
                 $"relevo={fleetLogSeparate} sin_heredar={fleetLogClean} " +
                 $"sin_fantasma={fleetLogNoPhantom} vuelta={fleetLogBack} ok={logOk}");

        GD.Print($"HUDTEST bitacora_podado muestras={trimSamples} quedan={trimRows} " +
                 $"tope={LogRowsTope} eventos={trimEvents} quedan_eventos={trimEventRows} " +
                 $"tope_eventos={LogEventsTope} vieja_fuera={trimOldRowGone} " +
                 $"nueva_dentro={trimNewRowKept} evento_viejo_fuera={trimOldEventGone} " +
                 $"evento_nuevo_dentro={trimNewEventKept} ok={logTrimOk}");

        bool renglonesOk = renglonesPieza
                           && altitudeRestOk && altitudeOrbitOk
                           && orbitOk && noOrbitOk
                           && nodeOk && targetPlanOk && targetNoPlanOk
                           && missionOk && evaOk;

        GD.Print($"HUDTEST renglones pieza={renglonesPieza} " +
                 $"orbita=\"{orbitLine}\" sin_orbita=\"{noOrbitLine}\" " +
                 $"nodo=\"{nodeLine}\" destino=\"{targetLine}\" " +
                 $"sin_plan=\"{noPlanLine}\" mision=\"{missionLine}\" eva=\"{evaLine}\" " +
                 $"altura_ok={altitudeRestOk && altitudeOrbitOk} orbita_ok={orbitOk} " +
                 $"sin_orbita_ok={noOrbitOk} nodo_ok={nodeOk} destino_ok={targetPlanOk} " +
                 $"sin_plan_ok={targetNoPlanOk} mision_ok={missionOk} eva_ok={evaOk} " +
                 $"ok={renglonesOk}");

        // La telemetria en ingles (item 424). El item 422 paso la franja de
        // controles a la tabla y dejo declarado que las lineas de la telemetria
        // seguian escritas a mano en `Hud.Telemetry.cs` y `Hud.Format.cs`. Esta
        // es la medicion que faltaba: la misma etiqueta, con el idioma en
        // ingles, sobre tres vuelos que juntos traen todas las lineas del
        // bloque.
        //
        // El primero es el plan de orbita con el nodo y el destino: altura,
        // velocidad, orbita, nodo y destino. El segundo es la capsula apoyada en
        // la Luna con el tripulante afuera y el aviso termico: modo apoyado,
        // combustible, etapa, calor y EVA. El tercero es el vuelo que ya lleno
        // el historial de la mision, que se mide arriba en castellano.
        //
        // Cada caso se mide en espanol, en ingles y otra vez en espanol: la
        // segunda vuelta tiene que ser igual a la primera, que es el texto que
        // el jugador ya leia. Las cifras y las unidades no son texto, asi que
        // ademas de las palabras se comparan los numeros de las dos lenguas: el
        // ingles tiene que publicar los mismos digitos, en el mismo orden y con
        // las mismas unidades ("54,00 t", "x1", "°").
        hud.Node = phaseNode;
        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = null;
        hud.Burn = null;
        hud.Guidance = null;
        hud.Fleet = null;
        hud.Telemetry = null;
        var planSpanish = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.English);
        var planEnglish = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var planRestored = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        hud.Node = null;
        hud.Target = null;
        hud.Transfer = null;

        // La capsula apoyada en la Luna ya trae la linea de EVA. El calor se
        // pone a mano: es la unica forma de que el aviso termico aparezca en un
        // vuelo apoyado, y se retira al terminar para no dejar el vuelo caliente.
        PartInstance englishPart = vessel.Parts.First();
        double englishTolerance = vessel.Parts
            .Where(part => part.Attached)
            .Select(part => part.Definition.HeatTolerance)
            .DefaultIfEmpty(400)
            .Min();
        englishPart.Temperature = System.Math.Round(englishTolerance * 0.5);
        var landedSpanish = MeasureTelemetry(hud, sim, vessel, viewport);

        Localization.SetLanguage(Language.English);
        var landedEnglish = MeasureTelemetry(hud, sim, vessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var landedRestored = MeasureTelemetry(hud, sim, vessel, viewport);
        englishPart.Temperature = 0.0;

        // El resumen de la mision sale del historial que ya se lleno arriba con
        // dos muestras reales del vuelo de `missionSim`: aca solo se vuelve a
        // medir el mismo renglon en los dos idiomas.
        hud.Telemetry = missionRecorder;
        var summarySpanish = MeasureTelemetry(hud, missionSim, missionVessel, viewport);

        Localization.SetLanguage(Language.English);
        var summaryEnglish = MeasureTelemetry(hud, missionSim, missionVessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var summaryRestored = MeasureTelemetry(hud, missionSim, missionVessel, viewport);
        hud.Telemetry = null;

        string englishTelemetry = planEnglish.Text + "\n" + landedEnglish.Text
                                  + "\n" + summaryEnglish.Text;
        string[] telemetryStillSpanish = HudSpanishTelemetryWords
            .Where(word => englishTelemetry.Contains(word, System.StringComparison.Ordinal))
            .ToArray();
        string[] telemetryEnglishMissing = HudEnglishTelemetryWords()
            .Where(word => !englishTelemetry.Contains(word, System.StringComparison.Ordinal))
            .ToArray();

        bool telemetryRestored = planRestored.Text == planSpanish.Text
                                 && landedRestored.Text == landedSpanish.Text
                                 && summaryRestored.Text == summarySpanish.Text;
        bool planNumbersSame = Numbers(planSpanish.Text).SequenceEqual(Numbers(planEnglish.Text));
        bool landedNumbersSame = Numbers(landedSpanish.Text).SequenceEqual(Numbers(landedEnglish.Text));
        bool summaryNumbersSame =
            Numbers(summarySpanish.Text).SequenceEqual(Numbers(summaryEnglish.Text));
        bool englishTelemetryFits = planEnglish.Fits && landedEnglish.Fits && summaryEnglish.Fits;
        bool englishTelemetryOk = telemetryStillSpanish.Length == 0
                                  && telemetryEnglishMissing.Length == 0
                                  && telemetryRestored
                                  && planNumbersSame && landedNumbersSame && summaryNumbersSame
                                  && englishTelemetryFits;

        GD.Print($"HUDTEST ingles_telemetria plano_ancho={planEnglish.Width}/{Measure(viewport.X)} " +
                 $"apoyada_ancho={landedEnglish.Width}/{Measure(viewport.X)} " +
                 $"mision_ancho={summaryEnglish.Width}/{Measure(viewport.X)} " +
                 $"entra={englishTelemetryFits} " +
                 $"restan_espanol={(telemetryStillSpanish.Length == 0 ? "ninguna" : string.Join(" | ", telemetryStillSpanish))} " +
                 $"faltan_ingles={(telemetryEnglishMissing.Length == 0 ? "ninguna" : string.Join(" | ", telemetryEnglishMissing))} " +
                 $"cifras_iguales={planNumbersSame && landedNumbersSame && summaryNumbersSame} " +
                 $"restaurado_espanol={telemetryRestored} ok={englishTelemetryOk}");
        GD.Print($"HUDTEST ingles_telemetria lineas plano=\"{Flatten(planEnglish.Text)}\" " +
                 $"apoyada=\"{Flatten(landedEnglish.Text)}\" " +
                 $"mision=\"{Flatten(summaryEnglish.Text)}\"");

        // Los textos del nucleo (item 428). El 427 saco del nucleo las frases de
        // la torre, del destino sin plan y de las dos fases de los pilotos: el
        // nucleo devuelve un enum y la frase entera sale de la tabla
        // (`hud.telemetry.*` y `hud.phase.*`). Las claves de fase estaban
        // escritas y sin lector, asi que con el idioma en ingles el jugador
        // seguia leyendo media frase en castellano. Esta familia mide las
        // cuatro lineas en ingles, exige que no quede ninguna palabra castellana
        // de las que el nucleo publicaba y compara el espanol contra el texto de
        // hoy, que no puede cambiar.
        hud.Burn = new BurnAutopilot(
            phaseNode,
            phaseNode.BurnDuration(phaseVessel.EffectiveIsp, phaseVessel.MassFlow, phaseVessel.TotalMass));
        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null
            : new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);

        towerVessel.HasControl = false;
        var coreSpanishTower = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        towerVessel.HasControl = true;

        hud.Target = moon;
        hud.Transfer = null;
        var coreSpanishNoPlan = MeasureTelemetry(hud, towerSim, towerVessel, viewport);

        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null
            : new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);
        var coreSpanishPhase = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.English);

        towerVessel.HasControl = false;
        var coreEnglishTower = MeasureTelemetry(hud, towerSim, towerVessel, viewport);
        towerVessel.HasControl = true;

        hud.Target = moon;
        hud.Transfer = null;
        var coreEnglishNoPlan = MeasureTelemetry(hud, towerSim, towerVessel, viewport);

        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null
            : new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);
        var coreEnglishPhase = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        string coreEnglishTowerLine =
            TaggedLine(coreEnglishTower.Text, TableLabel("hud.telemetry.tower")) ?? string.Empty;
        string coreEnglishNoPlanLine =
            TaggedLine(coreEnglishNoPlan.Text, TableLabel("hud.telemetry.target.noPlanReason")) ?? string.Empty;
        string coreEnglishPilotLine =
            TaggedLine(coreEnglishPhase.Text, TableLabel("hud.telemetry.pilot")) ?? string.Empty;
        string coreEnglishTransferLine =
            TaggedLine(coreEnglishPhase.Text, TableLabel("hud.telemetry.transferPilot")) ?? string.Empty;

        // El arranque de la linea del piloto se pide con su etiqueta de la tabla
        // para que la fase de la quema no quede tapada por la de la
        // transferencia: "waiting" es subcadena de "waiting for the window", y
        // buscarla sola dejaria pasar una fase de quema sin cablear.
        string[] coreEnglishExpected =
        {
            Localization.Get("hud.telemetry.tower.reason.noControl"),
            Localization.Get("hud.telemetry.noPlan.shipNotInOrbit"),
            TableLabel("hud.telemetry.pilot") + Localization.Get("hud.phase.burn.waiting"),
            Localization.Get("hud.phase.transfer.waitWindow"),
        };

        Localization.SetLanguage(Language.Spanish);

        string coreSpanishTowerLine =
            TaggedLine(coreSpanishTower.Text, TableLabel("hud.telemetry.tower")) ?? string.Empty;
        string[] coreSpanishTowerCells = coreSpanishTowerLine.Split("   ");
        string coreSpanishNoPlanLine =
            TaggedLine(coreSpanishNoPlan.Text, TableLabel("hud.telemetry.target.noPlanReason")) ?? string.Empty;
        string coreSpanishPilotLine =
            TaggedLine(coreSpanishPhase.Text, TableLabel("hud.telemetry.pilot")) ?? string.Empty;
        string coreSpanishTransferLine =
            TaggedLine(coreSpanishPhase.Text, TableLabel("hud.telemetry.transferPilot")) ?? string.Empty;

        string coreEnglish = string.Join(
            "\n",
            coreEnglishTowerLine,
            coreEnglishNoPlanLine,
            coreEnglishPilotLine,
            coreEnglishTransferLine);

        string[] coreStillSpanish = HudSpanishCoreWords
            .Where(word => coreEnglish.Contains(word, System.StringComparison.Ordinal))
            .ToArray();
        string[] coreEnglishMissing = coreEnglishExpected
            .Where(text => !coreEnglish.Contains(text, System.StringComparison.Ordinal))
            .ToArray();

        bool coreSpanishSame = coreSpanishTowerCells.Length == 3
                               && coreSpanishTowerCells[1] == "armada, sin poder abortar"
                               && coreSpanishTowerCells[2]
                                   == "La nave no responde a los controles: no se puede abortar."
                               && coreSpanishNoPlanLine
                                   == $"Destino {moon.DisplayName}: sin plan (hace falta estar en orbita)"
                               && coreSpanishPilotLine.StartsWith("Piloto en espera: ", System.StringComparison.Ordinal)
                               && coreSpanishTransferLine
                                   == $"Transferencia {moon.DisplayName}: esperando ventana";
        bool coreEnglishFits = coreEnglishTower.Fits && coreEnglishNoPlan.Fits && coreEnglishPhase.Fits;
        bool coreOk = coreSpanishSame
                      && coreStillSpanish.Length == 0
                      && coreEnglishMissing.Length == 0
                      && coreEnglishFits;

        hud.Burn = null;
        hud.Transfer = null;
        hud.Target = null;
        hud.TransferPilot = null;

        GD.Print($"HUDTEST ingles_nucleo torre_ancho={coreEnglishTower.Width}/{Measure(viewport.X)} " +
                 $"destino_ancho={coreEnglishNoPlan.Width}/{Measure(viewport.X)} " +
                 $"fases_ancho={coreEnglishPhase.Width}/{Measure(viewport.X)} " +
                 $"entra={coreEnglishFits} " +
                 $"restan_espanol={(coreStillSpanish.Length == 0 ? "ninguna" : string.Join(" | ", coreStillSpanish))} " +
                 $"faltan_ingles={(coreEnglishMissing.Length == 0 ? "ninguna" : string.Join(" | ", coreEnglishMissing))} " +
                 $"espanol_igual={coreSpanishSame} ok={coreOk}");
        GD.Print($"HUDTEST ingles_nucleo lineas torre=\"{Flatten(coreEnglishTowerLine)}\" " +
                 $"destino=\"{coreEnglishNoPlanLine}\" " +
                 $"piloto=\"{coreEnglishPilotLine}\" " +
                 $"transferencia=\"{coreEnglishTransferLine}\"");

        // Los avisos de tecla con un solo dueno (item 457). El prefijo del
        // rechazo de aborto y los dos avisos del cardan se escribian a mano en
        // `Main`, asi que con el idioma en ingles el motivo del rechazo salia
        // traducido y la frase que lo introduce no, y el cardan quedaba entero
        // en castellano. La familia ata los tres avisos a su clave canonica y
        // mide el espanol antes y despues: el texto que el jugador ya leia no
        // puede cambiar. Lo unico escrito a mano aca es ese texto espanol
        // anterior, que es justamente lo que hay que conservar.
        Localization.SetLanguage(Language.Spanish);

        var noticeAbortVessel = new Vessel("Aviso aborto");
        noticeAbortVessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        noticeAbortVessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        noticeAbortVessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        noticeAbortVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);
        noticeAbortVessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 0.5, 9);

        var noticeAbortSim = new FlightSimulator(
            system,
            noticeAbortVessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));

        // El primer aborto consume la torre: el segundo es el rechazo que se
        // mide, y no toca las piezas ni los escombros.
        noticeAbortSim.Abort();
        Main.ApplyAbortKey(Key.Backspace, noticeAbortSim, out _, out string noticeAbortSpanish);

        var noticeGimbalVessel = DemoRocket.Build();
        Main.ApplyGimbalKey(
            Key.Q,
            noticeGimbalVessel,
            out _,
            out int noticeGimbalSpanishMotors,
            out string noticeGimbalSpanish);

        var noticeNoGimbalVessel = new Vessel("Aviso sin cardan");
        noticeNoGimbalVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        Main.ApplyGimbalKey(
            Key.Q, noticeNoGimbalVessel, out _, out _, out string noticeNoGimbalSpanish);

        string noticeAbortBefore = "No se puede abortar: "
                                   + Localization.Get("hud.telemetry.tower.reason.escapeLost");
        string noticeGimbalBefore = "Cardan apagado en 2 motor(es).";
        string noticeNoGimbalBefore = "La nave no tiene motores con cardan.";

        Localization.SetLanguage(Language.English);

        Main.ApplyAbortKey(Key.Backspace, noticeAbortSim, out _, out string noticeAbortEnglish);

        // La segunda pulsacion sobre la misma nave enciende el cardan, asi que
        // las dos redacciones del aviso quedan medidas con su cantidad.
        Main.ApplyGimbalKey(
            Key.Q,
            noticeGimbalVessel,
            out _,
            out int noticeGimbalEnglishMotors,
            out string noticeGimbalEnglish);

        Main.ApplyGimbalKey(
            Key.Q, noticeNoGimbalVessel, out _, out _, out string noticeNoGimbalEnglish);

        string noticeAbortExpected = string.Format(
            Localization.Get("hud.telemetry.tower.rejected"),
            Localization.Get("hud.telemetry.tower.reason.escapeLost"));
        string noticeGimbalExpected = string.Format(
            Localization.Get("hud.telemetry.gimbal.on"), noticeGimbalEnglishMotors);
        string noticeNoGimbalExpected = Localization.Get("hud.telemetry.gimbal.none");

        Localization.SetLanguage(Language.Spanish);

        Main.ApplyAbortKey(Key.Backspace, noticeAbortSim, out _, out string noticeAbortRestored);

        Main.ApplyGimbalKey(
            Key.Q, noticeGimbalVessel, out _, out _, out string noticeGimbalRestored);

        Main.ApplyGimbalKey(
            Key.Q, noticeNoGimbalVessel, out _, out _, out string noticeNoGimbalRestored);

        bool noticeAbortEnglishOk = noticeAbortEnglish == noticeAbortExpected
                                    && noticeAbortEnglish != noticeAbortBefore;
        bool noticeGimbalEnglishOk = noticeGimbalEnglish == noticeGimbalExpected
                                     && noticeGimbalEnglish != noticeGimbalBefore;
        bool noticeNoGimbalEnglishOk = noticeNoGimbalEnglish == noticeNoGimbalExpected
                                       && noticeNoGimbalEnglish != noticeNoGimbalBefore;
        bool noticeSpanishSame = noticeAbortSpanish == noticeAbortBefore
                                 && noticeGimbalSpanish == noticeGimbalBefore
                                 && noticeNoGimbalSpanish == noticeNoGimbalBefore
                                 && noticeGimbalSpanishMotors == 2
                                 && noticeAbortRestored == noticeAbortBefore
                                 && noticeGimbalRestored == noticeGimbalBefore
                                 && noticeNoGimbalRestored == noticeNoGimbalBefore;
        bool noticeOk = noticeAbortEnglishOk && noticeGimbalEnglishOk
                        && noticeNoGimbalEnglishOk && noticeSpanishSame;

        GD.Print($"HUDTEST ingles_avisos aborto={noticeAbortEnglishOk} cardan={noticeGimbalEnglishOk} " +
                 $"sin_motor={noticeNoGimbalEnglishOk} espanol_igual={noticeSpanishSame} ok={noticeOk}");
        GD.Print($"HUDTEST ingles_avisos lineas rechazo=\"{noticeAbortEnglish}\" " +
                 $"cardan=\"{noticeGimbalEnglish}\" sin_motor=\"{noticeNoGimbalEnglish}\" " +
                 $"espanol_antes=\"{noticeAbortBefore} | {noticeGimbalBefore} | {noticeNoGimbalBefore}\" " +
                 $"espanol_despues=\"{noticeAbortRestored} | {noticeGimbalRestored} | {noticeNoGimbalRestored}\"");

        // Las marcas del HUD (item 425). El 424 dejo la telemetria en la tabla,
        // pero las marcas de la linea de modo, la linea de descenso, la de
        // acople y las fases de los dos pilotos automaticos seguian escritas a
        // mano: con el idioma en ingles el jugador leia "Pilot en espera", media
        // frase en cada idioma. Se mide el mismo vuelo en espanol, en ingles y
        // otra vez en espanol, y en ingles no puede quedar ninguna palabra
        // castellana de las marcas.
        //
        // Las tres marcas condicionales de la linea de modo se miden juntas
        // sobre la capsula apoyada en la Luna, que es el caso que ya las mide
        // arriba: anclada, con el piloto de ascenso emitiendo su marca y con la
        // pieza al 40 %. La linea de descenso sale del mismo descenso con aire
        // y la de acople del par en rango, con la geometria puesta a mano.
        vessel.IsAnchored = true;
        hud.Guidance = new AscentGuidance();
        damagedPart.Integrity = 0.4;

        var markSpanish = MeasureTelemetry(hud, sim, vessel, viewport);

        Localization.SetLanguage(Language.English);
        var markEnglish = MeasureTelemetry(hud, sim, vessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var markRestored = MeasureTelemetry(hud, sim, vessel, viewport);

        damagedPart.Integrity = 1.0;
        vessel.IsAnchored = false;
        hud.Guidance = null;

        var descentMarkSpanish = MeasureTelemetry(hud, bare.Sim, bare.Vessel, viewport);

        Localization.SetLanguage(Language.English);
        var descentMarkEnglish = MeasureTelemetry(hud, bare.Sim, bare.Vessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var descentMarkRestored = MeasureTelemetry(hud, bare.Sim, bare.Vessel, viewport);

        var dockMarkSpanish = MeasureDocking(hud, ownDock, otherDock, 1.0, 0.0, 0.0, viewport);

        Localization.SetLanguage(Language.English);
        var dockMarkEnglish = MeasureDocking(hud, ownDock, otherDock, 1.0, 0.0, 0.0, viewport);
        string dockedNoticeEnglish = Hud.DockedNotice(guestDock.Vessel.Name, hostDock.Vessel.TotalMass);

        Localization.SetLanguage(Language.Spanish);
        var dockMarkRestored = MeasureDocking(hud, ownDock, otherDock, 1.0, 0.0, 0.0, viewport);
        string dockedNoticeSpanish = Hud.DockedNotice(guestDock.Vessel.Name, hostDock.Vessel.TotalMass);
        hud.Fleet = null;

        // Fases de los dos pilotos automaticos: es la linea donde se leia media
        // frase en cada idioma. Se arma otra vez el piloto esperando el
        // encendido y la transferencia esperando la ventana, que son las dos
        // fases en las que el jugador pasa mas tiempo mirando la linea.
        hud.Burn = new BurnAutopilot(
            phaseNode,
            phaseNode.BurnDuration(phaseVessel.EffectiveIsp, phaseVessel.MassFlow, phaseVessel.TotalMass));
        hud.Target = moon;
        hud.Transfer = phasePlan;
        hud.TransferPilot = phasePlan is null
            ? null
            : new TransferAutopilot(phasePlan, phaseOrbit, phaseVessel, moon);

        var markPhaseSpanish = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.English);
        var markPhaseEnglish = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        Localization.SetLanguage(Language.Spanish);
        var markPhaseRestored = MeasureTelemetry(hud, phaseSim, phaseVessel, viewport);

        hud.Burn = null;
        hud.Target = null;
        hud.Transfer = null;
        hud.TransferPilot = null;

        // Las fases del enum en los dos idiomas: una fase que quede escrita a
        // mano en castellano se delata como palabra repetida entre las dos
        // lenguas, sin que la prueba tenga que nombrar cada traduccion.
        string[] burnSpanishWords = System.Enum.GetValues<BurnPhase>().Select(Hud.BurnPhaseText).ToArray();
        string[] transferSpanishWords = System.Enum.GetValues<TransferPhase>()
            .Select(Hud.TransferPhaseText)
            .ToArray();

        Localization.SetLanguage(Language.English);
        string[] burnEnglishWords = System.Enum.GetValues<BurnPhase>().Select(Hud.BurnPhaseText).ToArray();
        string[] transferEnglishWords = System.Enum.GetValues<TransferPhase>()
            .Select(Hud.TransferPhaseText)
            .ToArray();

        Localization.SetLanguage(Language.Spanish);
        bool phasesEnglishOk = burnEnglishWords.Concat(transferEnglishWords)
            .All(word => word.Length > 0
                         && !burnSpanishWords.Concat(transferSpanishWords).Contains(word));

        string englishMarks = markEnglish.Text + "\n" + descentMarkEnglish.Text + "\n"
                              + dockMarkEnglish.Text + "\n" + dockedNoticeEnglish + "\n"
                              + markPhaseEnglish.Text;
        string[] marksStillSpanish = HudSpanishMarkWords
            .Where(word => englishMarks.Contains(word, System.StringComparison.Ordinal))
            .ToArray();
        string[] englishMarksMissing = EnglishMarkPhrases(
                damagedPercent,
                guestDock.Vessel.Name,
                hostDock.Vessel.TotalMass)
            .Where(mark => !englishMarks.Contains(mark, System.StringComparison.Ordinal))
            .ToArray();
        bool descentStateTranslated = EnglishDescentStates()
            .Any(state => descentMarkEnglish.Text.Contains(state, System.StringComparison.Ordinal));

        // El nombre de la pieza es un dato: la marca de dano lo conserva igual
        // en los dos idiomas y la prueba lo exige, en vez de pedir una
        // traduccion que el catalogo no tiene.
        bool damagePartKept = markSpanish.Text.Contains(HudDamagePart, System.StringComparison.Ordinal)
                              && markEnglish.Text.Contains(HudDamagePart, System.StringComparison.Ordinal);

        bool marksRestored = markRestored.Text == markSpanish.Text
                             && descentMarkRestored.Text == descentMarkSpanish.Text
                             && dockMarkRestored.Line == dockMarkSpanish.Line
                             && markPhaseRestored.Text == markPhaseSpanish.Text
                             && dockedNoticeSpanish == dockExpectedNotice;
        bool markNumbersSame = Numbers(markSpanish.Text).SequenceEqual(Numbers(markEnglish.Text))
                               && Numbers(descentMarkSpanish.Text).SequenceEqual(Numbers(descentMarkEnglish.Text))
                               && Numbers(markPhaseSpanish.Text).SequenceEqual(Numbers(markPhaseEnglish.Text))
                               && Numbers(dockedNoticeSpanish).SequenceEqual(Numbers(dockedNoticeEnglish));
        bool englishMarksFit = markEnglish.Fits
                               && descentMarkEnglish.Fits
                               && dockMarkEnglish.Fits
                               && markPhaseEnglish.Fits;
        bool englishMarksOk = marksStillSpanish.Length == 0
                              && englishMarksMissing.Length == 0
                              && descentStateTranslated
                              && damagePartKept
                              && marksRestored
                              && markNumbersSame
                              && phasesEnglishOk
                              && englishMarksFit;

        GD.Print($"HUDTEST ingles_marcas ancho={markEnglish.Width}/{Measure(viewport.X)} " +
                 $"descenso_ancho={descentMarkEnglish.Width}/{Measure(viewport.X)} " +
                 $"acople_ancho={dockMarkEnglish.Width}/{Measure(viewport.X)} " +
                 $"entra={englishMarksFit} " +
                 $"restan_espanol={(marksStillSpanish.Length == 0 ? "ninguna" : string.Join(" | ", marksStillSpanish))} " +
                 $"faltan_ingles={(englishMarksMissing.Length == 0 ? "ninguna" : string.Join(" | ", englishMarksMissing))} " +
                 $"estado_descenso={descentStateTranslated} pieza_dato={damagePartKept} " +
                 $"fases_ingles={phasesEnglishOk} cifras_iguales={markNumbersSame} " +
                 $"restaurado_espanol={marksRestored} ok={englishMarksOk}");
        GD.Print($"HUDTEST ingles_marcas lineas modo=\"{Flatten(markEnglish.Text)}\" " +
                 $"descenso=\"{Flatten(descentMarkEnglish.Text)}\" " +
                 $"acople=\"{Flatten(dockMarkEnglish.Text)}\" " +
                 $"aviso=\"{dockedNoticeEnglish}\" " +
                 $"fases=\"{Flatten(markPhaseEnglish.Text)}\"");

        // Las etiquetas heredadas conservan su verificación. La única
        // excepción es «Carga térmica», que tiene su tilde verificada
        // explícitamente arriba en las escenas de arranque y calentamiento.
        bool hudAccentFree = !HasAccentedLetter(text)
                             && !HasAccentedLetter(telemetryChute.Text)
                             && !HasAccentedLetter(telemetryBare.Text)
                             && !HasAccentedLetter(systemsTelemetry.Text)
                             && !HasAccentedLetter(anchoredTelemetry.Text)
                             && !HasAccentedLetter(balloonPurged.Text)
                             && !HasAccentedLetter(balloonWithoutAir.Text)
                             && !HasAccentedLetter(damagedTelemetry.Text)
                             && !HasAccentedLetter(phaseTelemetry.Text)
                             && !HasAccentedLetter(batteryTelemetry.Text)
                             && !HasAccentedLetter(piecesTelemetry.Text)
                             && !HasAccentedLetter(foldedTelemetry.Text)
                             && !HasAccentedLetter(deployedTelemetry.Text)
                             && !HasAccentedLetter(towerArmedTelemetry.Text)
                             && !HasAccentedLetter(towerBlockedTelemetry.Text)
                             && !HasAccentedLetter(towerDetachedTelemetry.Text)
                             && !HasAccentedLetter(fairingAttachedTelemetry.Text)
                             && !HasAccentedLetter(fairingSeparatedTelemetry.Text)
                             && !HasAccentedLetter(dockInRange.Text)
                             && !HasAccentedLetter(dockFar.Text)
                             && !HasAccentedLetter(dockFast.Text)
                             && !HasAccentedLetter(dockTurned.Text)
                             && !HasAccentedLetter(solidColdTelemetry.Text)
                             && !HasAccentedLetter(solidBurningTelemetry.Text)
                             && !HasAccentedLetter(solidEmptyTelemetry.Text)
                             && !HasAccentedLetter(landedText.Text)
                             && !HasAccentedLetter(flyingText.Text)
                             && !HasAccentedLetter(fuelTelemetry.Text)
                             && !HasAccentedLetter(coolTelemetry.Text)
                             && !HasAccentedLetter(hotTelemetry.Text)
                             && !HasAccentedLetter(coldTelemetry.Text)
                             && !HasAccentedLetter(restText.Text)
                             && !HasAccentedLetter(planText.Text)
                             && !HasAccentedLetter(noPlanText.Text)
                             && !HasAccentedLetter(missionText.Text)
                             && !HasAccentedLetter(logText.Text)
                             && !HasAccentedLetter(logCappedText.Text)
                             && !HasAccentedLetter(coreSpanishTower.Text)
                             && !HasAccentedLetter(coreSpanishNoPlan.Text)
                             && !HasAccentedLetter(coreSpanishPhase.Text)
                             && !HasAccentedLetter(coreEnglishTower.Text)
                             && !HasAccentedLetter(coreEnglishNoPlan.Text)
                             && !HasAccentedLetter(coreEnglishPhase.Text);

        GD.Print($"HUDTEST telemetria ancho={systemsTelemetry.Width}/{Measure(viewport.X)} " +
                 $"alto={systemsTelemetry.Height}/{Measure(viewport.Y)} " +
                 $"entra={systemsTelemetry.Fits} caso=sistemas");
        GD.Print($"HUDTEST telemetria ancho={phaseTelemetry.Width}/{Measure(viewport.X)} " +
                 $"alto={phaseTelemetry.Height}/{Measure(viewport.Y)} " +
                 $"entra={phaseTelemetry.Fits} caso=pilotos");
        GD.Print($"HUDTEST redaccion descenso={descentNamed} empuje={stageNamed} modo={modeNamed} " +
                 $"ruedas={wheelNamed} globo={balloonNamed} energia={energyNamed} fase={phaseSpanish} " +
                 $"fases={phasesComplete} sin_acentos={hudAccentFree} " +
                 $"piloto=\"{pilotLine}\" " +
                 $"transferencia=\"{transferPhaseLine}\" " +
                 $"linea_descenso=\"{TaggedLine(telemetryChute.Text, HudDescentLine)}\"");

        bool wordingOk = descentNamed && stageNamed && modeNamed
                         && wheelNamed && balloonNamed
                         && energyNamed
                         && phaseSpanish && phasesComplete
                         && phaseTelemetry.Fits && systemsTelemetry.Fits
                         && hudAccentFree;

        // Etiquetas del mapa (item 516, paridad P4). El mapa dibujaba orbitas y
        // no escribia un solo nombre: no decia que cuerpo era cual ni como se
        // llamaba la nave. Se arma un renderizador real en modo mapa con un
        // destino elegido y se le piden las etiquetas con el viewport del
        // jugador: la misma lista que recorre el dibujo. Cada cuerpo visible
        // escribe su DisplayName y la nave activa el suyo, y el rectangulo de
        // ninguna se sale de la pantalla, medido con la comparacion de
        // rectangulos del resto del HUD.
        var mapSystem = DefaultSolarSystem.Create();
        var mapEarth = mapSystem.Require("Earth");
        var mapMoon = mapSystem.Require("Moon");
        var mapFar = mapSystem.Require("Near_Earth_Asteroid");

        var mapVessel = new Vessel("Nave mapa");
        mapVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        var mapSim = new FlightSimulator(
            mapSystem,
            mapVessel,
            mapEarth,
            new OrbitalState(0, new Vec2d(mapEarth.Radius + 200_000.0, 0), Vec2d.Zero));

        // Los nodos no entran al arbol: se les pide la lista y se liberan. Una
        // instancia viva al salir es una fuga que el verificador cuenta.
        var mapRenderer = new WorldRenderer { Sim = mapSim, MapMode = true, Target = mapMoon };
        WorldRenderer.MapDisc mapDisc = mapRenderer.MapDiscFor(viewport);
        IReadOnlyList<WorldRenderer.MapLabel> mapLabels = mapRenderer.BuildMapLabels(viewport);
        int mapCount = mapLabels.Count;
        string[] mapTexts = mapLabels.Select(label => label.Text).ToArray();
        int mapOutside = mapLabels.Count(label => !InsideScreen(label.Rect, viewport));
        mapRenderer.Free();

        // Caso de borde: un destino cuyo ancla cae fuera del encuadre. Su
        // nombre no puede arrastrar el texto fuera de la pantalla, asi que la
        // etiqueta se mueve hacia adentro. Sin ese movimiento, el rectangulo
        // sale por la izquierda y la medicion lo delata.
        var edgeRenderer = new WorldRenderer { Sim = mapSim, MapMode = true, Target = mapFar };
        WorldRenderer.MapDisc edgeDisc = edgeRenderer.MapDiscFor(viewport);
        IReadOnlyList<WorldRenderer.MapLabel> edgeLabels = edgeRenderer.BuildMapLabels(viewport);
        int edgeCount = edgeLabels.Count;
        int edgeOutside = edgeLabels.Count(label => !InsideScreen(label.Rect, viewport));
        bool edgeNamed = edgeLabels.Any(label => label.Text == mapFar.DisplayName);
        edgeRenderer.Free();

        bool mapCounted = mapCount == 3;
        bool mapBodyNamed = mapTexts.Contains(mapEarth.DisplayName);
        bool mapTargetNamed = mapTexts.Contains(mapMoon.DisplayName);
        bool mapShipNamed = mapTexts.Contains(mapVessel.Name);
        bool mapOk = mapCounted && mapBodyNamed && mapTargetNamed && mapShipNamed
                     && mapOutside == 0
                     && edgeNamed && edgeOutside == 0;

        GD.Print($"HUDTEST mapa etiquetas={mapCount}/3 fuera={mapOutside} " +
                 $"cuerpo={mapBodyNamed} destino={mapTargetNamed} nave={mapShipNamed} " +
                 $"nombres=\"{string.Join(" | ", mapTexts)}\" " +
                 $"borde={edgeCount} fuera_borde={edgeOutside} " +
                 $"borde_nombrado={edgeNamed} ok={mapOk}");

        // Nombres largos (hallazgo R4 de UI-433). El renglon del destino, la
        // linea de EVA y el aviso de acople insertan nombres que no escribe el
        // juego: el DisplayName lo trae el sistema solar del jugador
        // (`SolarSystemLoader.cs:248`) y el nombre de la nave y del tripulante
        // los pone el jugador. Sin tope, un nombre de doscientos caracteres
        // empuja el renglon fuera de la columna.
        //
        // Se mide un vuelo con el cuerpo, la nave y el tripulante nombrados con
        // doscientos caracteres, y el aviso de acople con el nombre largo de la
        // nave. La prueba exige tres cosas: que el nombre siga a la vista -se
        // recorta, no se borra-, que el recorte este marcado, y que el ancho
        // entre. El ancho lo revisa el tope global de abajo, con las dos
        // medidas sumadas a las demas.
        var longSystem = DefaultSolarSystem.Create();
        var longBody = longSystem.Require("Moon");
        longBody.DisplayName = LongName("Cuerpo");

        var longVessel = new Vessel(LongName("Nave"));
        longVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        double longTerrain = longSystem.TerrainHeightAt(longBody, angle);
        var longSim = new FlightSimulator(
            longSystem,
            longVessel,
            longBody,
            new OrbitalState(0, Vec2d.FromAngle(angle, longBody.Radius + longTerrain + 0.5), Vec2d.Zero));

        for (int i = 0; i < 400 && longSim.Mode != FlightMode.Landed; i++)
        {
            longSim.AdvancePhysics(frame);
        }

        // El tripulante sale con el mismo camino que en el vuelo: la linea de
        // EVA solo aparece con alguien afuera, y su nombre es el que se mide.
        var longMember = new CrewMember(LongName("Tripulante"));
        CrewRoster.Of(longVessel).Add(longMember);
        bool longExited = EvaRules.Exit(longSim, longMember);

        hud.Target = longBody;
        var longText = MeasureTelemetry(hud, longSim, longVessel, viewport);

        // Item 537: la bitacora con el nombre de la nave invitada. El evento de
        // acople inserta el nombre que no escribe el juego y el panel se apoya
        // contra el borde derecho, asi que un nombre largo lo empujaba fuera de
        // la pantalla y encima de la telemetria. Se mide con la telemetria en su
        // peor ancho -la de este mismo vuelo largo, que esta puesta arriba- y se
        // publican las dos coordenadas que deciden el veredicto: el borde
        // izquierdo del panel y el borde derecho de la telemetria.
        var logLongRecorder = new TelemetryRecorder();
        logLongRecorder.TryRecord(longSim);
        logLongRecorder.RecordDock(longSim, longVessel.Name);

        hud.Telemetry = logLongRecorder;
        hud.SetLogOpen(true);
        (_, Rect2 logLongTelemetry) = hud.MeasureTelemetry();
        (string logLongPanel, Rect2 logLongBounds) = hud.MeasureLog();
        hud.SetLogOpen(false);
        hud.Telemetry = null;

        bool logLongFits = InsideScreen(logLongBounds, viewport);
        bool logLongClear = !logLongBounds.Intersects(logLongTelemetry);
        bool logLongOk = logLongFits && logLongClear;

        GD.Print($"HUDTEST bitacora_ancho ancho={Measure(logLongBounds.Size.X)}/{Measure(viewport.X)} " +
                 $"borde={Measure(logLongBounds.Position.X)} " +
                 $"telemetria={Measure(logLongTelemetry.Position.X + logLongTelemetry.Size.X)} " +
                 $"nombre={logLongPanel.Contains(longVessel.Name[..12], System.StringComparison.Ordinal)} " +
                 $"entra={logLongFits} cruce={!logLongClear} ok={logLongOk}");

        hud.Target = null;

        hud.ShowMessage(Hud.DockedNotice(longVessel.Name, longVessel.TotalMass));
        (string longNotice, Rect2 longNoticeBounds) = hud.MeasureMessage();
        hud.ShowMessage(string.Empty);

        // El nombre no se borra: su principio sigue a la vista y el recorte se
        // marca. Un tope que vaciara la linea pasaria el ancho y no serviria de
        // nada.
        //
        // El recorte se busca en el renglon que lleva el nombre y no en el texto
        // entero (hallazgo 10 de la revision 535): con un `Contains` sobre todo
        // el bloque, otra linea recortada -la del tripulante, por ejemplo-
        // ponia los puntos y la prueba pasaba aunque la del destino quedara
        // cortada sin marca. La linea se busca por la etiqueta de la tabla, que
        // es la misma que el HUD usa, y la marca tiene que cerrarla.
        string longTargetLine = TaggedLine(longText.Text, TableLabel("hud.telemetry.target"))
                                ?? string.Empty;
        bool longKept = longText.Text.Contains(longBody.DisplayName[..12], System.StringComparison.Ordinal)
                        && longNotice.Contains(longVessel.Name[..12], System.StringComparison.Ordinal);
        bool longMarked = longTargetLine.EndsWith("...", System.StringComparison.Ordinal)
                          && longNotice.EndsWith("...", System.StringComparison.Ordinal);
        bool longOk = longExited && longKept && longMarked;

        GD.Print($"HUDTEST nombres largo_cuerpo={longBody.DisplayName.Length} " +
                 $"largo_nave={longVessel.Name.Length} eva={longExited} " +
                 $"ancho={longText.Width}/{Measure(viewport.X)} " +
                 $"aviso_ancho={Measure(longNoticeBounds.Size.X)}/{Measure(viewport.X)} " +
                 $"conserva={longKept} recorte={longMarked} ok={longOk}");
        // Item 530: la etiqueta del mapa flota lejos de su disco y dos
        // etiquetas se escriben una encima de la otra. Las dos cosas tienen su
        // medicion propia, contra el disco que el renderizador cuenta
        // (MapDiscFor) y con la separacion que el mapa usa para desplazar
        // (MapLabelGap). La linea `mapa` de arriba no cambia: mide otra cosa.
        //
        // Techo del ancla en pixeles: es un literal de la escena a proposito.
        // El numero que el renderizador usa para anclar (MapLabelBodyGap) no
        // puede moverlo, asi que subir ese margen hasta despegar el nombre del
        // disco se delata aca aunque ancla y medicion compartan la constante.
        const float MapLabelMaxBodyGap = 12.0f;

        // Caso de orbita: es el que ya media la linea de arriba, con las mismas
        // etiquetas y el mismo disco.
        float orbitBodyGap = LabelGapFromDisc(
            mapLabels.First(label => label.Text == mapEarth.DisplayName).Rect, mapDisc);
        (float orbitMinGap, int orbitOverlaps) = LabelSeparation(mapLabels);

        // Caso de borde: el de arriba, medido tambien para el solape.
        float edgeBodyGap = LabelGapFromDisc(
            edgeLabels.First(label => label.Text == mapEarth.DisplayName).Rect, edgeDisc);
        (float edgeMinGap, int edgeOverlaps) = LabelSeparation(edgeLabels);

        // Caso de superficie: la nave apoyada en el punto del disco donde el mapa
        // escribe el nombre de su cuerpo. El ancla del texto es el borde derecho
        // del disco, asi que un cuerpo en el +Y del mundo pone las dos etiquetas
        // a la misma altura y a 2,5 px una de la otra: es el caso en que un
        // nombre tapa al otro. El ancla se mide otra vez para comprobar que
        // sigue al disco cuando la escala cambia, que es lo que la linea de
        // orbita sola no puede distinguir.
        var surfaceVessel = new Vessel("Nave superficie");
        surfaceVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        var surfaceSim = new FlightSimulator(
            mapSystem,
            surfaceVessel,
            mapEarth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(System.Math.PI / 2.0, mapEarth.Radius + 0.5),
                Vec2d.Zero));

        var surfaceRenderer = new WorldRenderer { Sim = surfaceSim, MapMode = true, Target = mapMoon };
        WorldRenderer.MapDisc surfaceDisc = surfaceRenderer.MapDiscFor(viewport);
        IReadOnlyList<WorldRenderer.MapLabel> surfaceLabels = surfaceRenderer.BuildMapLabels(viewport);
        float surfaceBodyGap = LabelGapFromDisc(
            surfaceLabels.First(label => label.Text == mapEarth.DisplayName).Rect, surfaceDisc);
        (float surfaceMinGap, int surfaceOverlaps) = LabelSeparation(surfaceLabels);
        surfaceRenderer.Free();

        bool mapAnchorOk = LabelAnchored(orbitBodyGap, MapLabelMaxBodyGap)
                           && LabelAnchored(edgeBodyGap, MapLabelMaxBodyGap)
                           && LabelAnchored(surfaceBodyGap, MapLabelMaxBodyGap);
        bool mapSeparationOk = orbitOverlaps == 0 && edgeOverlaps == 0 && surfaceOverlaps == 0;
        float mapSmallestGap = Mathf.Min(orbitMinGap, Mathf.Min(edgeMinGap, surfaceMinGap));

        GD.Print($"HUDTEST mapa_ancla orbita={orbitBodyGap:0.0} borde={edgeBodyGap:0.0} " +
                 $"superficie={surfaceBodyGap:0.0} tope={MapLabelMaxBodyGap:0} " +
                 $"declarada={WorldRenderer.MapLabelBodyGap:0.0} ok={mapAnchorOk}");
        GD.Print($"HUDTEST mapa_solape orbita={orbitOverlaps} borde={edgeOverlaps} " +
                 $"superficie={surfaceOverlaps} hueco={mapSmallestGap:0.0} " +
                 $"margen={WorldRenderer.MapLabelMargin:0.0} ok={mapSeparationOk}");

        // Item 563 (V8): el disco del mapa se mete bajo la telemetria. El mapa se
        // dibuja sobre todo el viewport y la telemetria escribe encima: en el
        // estado que midio la ventana real -desafio y tutorial puestos- el disco
        // del cuerpo llega al rectangulo del texto y la marca de la nave activa,
        // apoyada sobre el borde del disco, entra en la columna. El texto blanco
        // sobre el disco azul solo se distingue por su contorno.
        //
        // Se miden las dos mitades del defecto. Primero el cruce: el disco del
        // cuerpo y la marca de la nave activa, proyectados con las cuentas del
        // propio renderizador (MapDiscFor y MapPointFor), contra el rectangulo
        // medido de la telemetria. El caso chico esta porque el cruce depende
        // del tamano de la ventana -el texto mide lo mismo en cualquier ventana y
        // el disco se encoge con la altura-: sin el, la medicion del viewport de
        // la escena podria salir sin cruce y no ejercer nada. El rectangulo del
        // HUD no cambia con ese tamano mientras el tope de ancho no muerda, y con
        // texto normal no muerde.
        //
        // Despues la banda: si el HUD reserva su franja, lo que el mapa pinta
        // debajo deja de verse. Se miden las dos cosas que la hacen valer: que
        // cubra el rectangulo del texto sin inflarse de mas, y que sobre el color
        // mas claro que el mapa puede poner ahi -el blanco puro, mas claro que
        // cualquier tinta- el tinte que queda sea oscuro. Los topes son literales
        // de la escena a proposito: las constantes del HUD no pueden moverlos.
        const float MapStripMaxPadding = 12.0f;
        const float MapStripMaxLuminance = 0.20f;
        Vector2 narrowViewport = new(1024, 600);

        var bandSystem = DefaultSolarSystem.Create();
        var bandEarth = bandSystem.Require("Earth");

        var bandVessel = new Vessel("Nave banda");
        bandVessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        // En el marco del mapa la horizontal de pantalla es el +Y del mundo, asi
        // que el borde oeste del disco es el angulo -pi/2: es donde la ventana
        // real vio el disco blanco de la nave apoyada.
        const double bandAngle = -System.Math.PI / 2.0;
        double bandTerrain = bandSystem.TerrainHeightAt(bandEarth, bandAngle);
        var bandSim = new FlightSimulator(
            bandSystem,
            bandVessel,
            bandEarth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(bandAngle, bandEarth.Radius + bandTerrain + 0.5),
                Vec2d.Zero));

        var bandRenderer = new WorldRenderer { Sim = bandSim, MapMode = true };
        WorldRenderer.MapDisc bandDisc = bandRenderer.MapDiscFor(viewport);
        Vector2 bandMark = bandRenderer.MapPointFor(viewport, bandSim.RigidBody.Position);
        WorldRenderer.MapDisc bandNarrowDisc = bandRenderer.MapDiscFor(narrowViewport);
        bandRenderer.Free();

        Challenge bandChallenge = ChallengeCatalog.Require("challenge_10km");
        TutorialStep bandStep = FlightTutorial.Create().Current!;

        hud.Sim = bandSim;
        hud.Vessel = bandVessel;
        hud.ChallengeText = Main.ChallengeLine(bandChallenge);
        hud.TutorialText = Hud.TutorialLine(1, 4, bandStep.Title, bandStep.Hint);
        (_, Rect2 bandTelemetry) = hud.MeasureTelemetry();
        (Rect2 bandRect, Color bandInk) = hud.MeasureTelemetryStrip();
        hud.ChallengeText = string.Empty;
        hud.TutorialText = string.Empty;
        hud.Sim = sim;
        hud.Vessel = vessel;

        Rect2 bandCross = DiscBounds(bandDisc.Center, bandDisc.Radius).Intersection(bandTelemetry);
        Rect2 bandMarkCross = DiscBounds(bandMark, WorldRenderer.ActiveMarkerRadius)
            .Intersection(bandTelemetry);
        Rect2 bandNarrowCross = DiscBounds(bandNarrowDisc.Center, bandNarrowDisc.Radius)
            .Intersection(bandTelemetry);

        // Lo que queda detras del texto cuando la banda cubre al blanco puro: se
        // compone el color de la banda sobre el tinte mas claro posible.
        float bandAlpha = bandInk.A;
        var bandWorst = new Color(
            (bandInk.R * bandAlpha) + (1.0f - bandAlpha),
            (bandInk.G * bandAlpha) + (1.0f - bandAlpha),
            (bandInk.B * bandAlpha) + (1.0f - bandAlpha));
        float bandLuminance = (0.2126f * bandWorst.R) + (0.7152f * bandWorst.G) + (0.0722f * bandWorst.B);
        bool bandDark = bandLuminance <= MapStripMaxLuminance;

        float bandPadLeft = bandTelemetry.Position.X - bandRect.Position.X;
        float bandPadTop = bandTelemetry.Position.Y - bandRect.Position.Y;
        float bandPadRight = bandRect.Position.X + bandRect.Size.X
                             - (bandTelemetry.Position.X + bandTelemetry.Size.X);
        float bandPadBottom = bandRect.Position.Y + bandRect.Size.Y
                              - (bandTelemetry.Position.Y + bandTelemetry.Size.Y);
        float bandPadMin = Mathf.Min(Mathf.Min(bandPadLeft, bandPadTop), Mathf.Min(bandPadRight, bandPadBottom));
        float bandPadMax = Mathf.Max(Mathf.Max(bandPadLeft, bandPadTop), Mathf.Max(bandPadRight, bandPadBottom));

        bool bandCovers = bandPadMin >= 0.0f;
        bool bandTight = bandPadMax <= MapStripMaxPadding;
        bool bandInside = InsideScreen(bandRect, viewport);
        bool bandCrossing = bandCross.Size.X > 0.0f
                            || bandMarkCross.Size.X > 0.0f
                            || bandNarrowCross.Size.X > 0.0f;
        bool mapBandOk = bandCovers && bandTight && bandInside && (!bandCrossing || bandDark);

        GD.Print($"HUDTEST mapa_banda cruce={Measure(bandCross.Size.X)}x{Measure(bandCross.Size.Y)} " +
                 $"marca={Measure(bandMarkCross.Size.X)}x{Measure(bandMarkCross.Size.Y)} " +
                 $"chico={Measure(bandNarrowCross.Size.X)}x{Measure(bandNarrowCross.Size.Y)} " +
                 $"disco={Measure(bandDisc.Center.X - bandDisc.Radius)} " +
                 $"texto={Measure(bandTelemetry.Position.X + bandTelemetry.Size.X)} " +
                 $"banda={Measure(bandRect.Size.X)}x{Measure(bandRect.Size.Y)} " +
                 $"tinta={bandLuminance:0.00}/{MapStripMaxLuminance:0.00} " +
                 $"aire={Measure(bandPadMin)}/{Measure(bandPadMax)} tope={MapStripMaxPadding:0} " +
                 $"ok={mapBandOk}");

        // Item 612 (P3 del 610): la franja de la telemetria tapa la nave en
        // vuelo. El renderizador dibuja la nave en el centro exacto del viewport
        // (WorldRenderer.DrawFlight: `center = size * 0.5`) y la banda es opaca:
        // cuando la telemetria suma las lineas del vuelo -descenso, orbita,
        // destino, sistemas- la banda baja hasta la fila del centro y, si su
        // linea mas larga pasa la columna del centro, la nave queda debajo.
        //
        // Se mide en las dos ventanas que midio el informe del 610, convertidas
        // al lienzo en el que miden el HUD y el renderizador: con
        // `display/window/stretch/mode = canvas_items` y la base del proyecto, la
        // escala es el menor de los dos cocientes ventana/base, y el lienzo es la
        // ventana dividida por esa escala. En pixeles de ventana el informe vio
        // 1582x853 y 1920x991; aca son 1336x720 y 1395x720.
        //
        // El estado es el vuelo rico: la nave de piezas con un destino elegido,
        // el desafio, el tutorial y los fondos de la carrera. Es el mismo tipo de
        // estado que midio el 610 -telemetria larga y con una linea ancha- y el
        // que el jugador tiene delante en cuanto encadena mision y destino.
        //
        // El halo de 4 px alrededor del centro es un literal de la escena a
        // proposito: la regla que se comprueba es que el centro de camara quede
        // fuera de la banda, y con el halo una banda que apenas lo roce tambien
        // delata.
        const float CameraHalo = 4.0f;

        Vector2 stripBase = new(
            ProjectSettings.GetSetting("display/window/size/viewport_width").AsSingle(),
            ProjectSettings.GetSetting("display/window/size/viewport_height").AsSingle());

        hud.Sim = piecesSim;
        hud.Vessel = piecesVessel;
        hud.ChallengeText = Main.ChallengeLine(bandChallenge);
        hud.TutorialText = Hud.TutorialLine(1, 4, bandStep.Title, bandStep.Hint);
        hud.CareerText = Hud.FundsLine(CareerRules.StartingFunds);
        hud.Target = moon;

        bool stripCenterOk = true;

        foreach (Vector2 stripWindow in new[] { new Vector2(1582, 853), new Vector2(1920, 991) })
        {
            float stripScale = Mathf.Min(stripWindow.X / stripBase.X, stripWindow.Y / stripBase.Y);
            Vector2 stripCanvas = stripScale > 0.0f ? stripWindow / stripScale : stripWindow;
            Vector2 stripCamera = stripCanvas * 0.5f;
            Rect2 stripHalo = new(
                stripCamera - new Vector2(CameraHalo, CameraHalo),
                new Vector2(CameraHalo, CameraHalo) * 2.0f);

            (Rect2 stripRect, Rect2 stripText) = hud.MeasureTelemetryStripFor(stripCanvas);

            bool stripOutside = !stripRect.Intersects(stripHalo) && !stripRect.HasPoint(stripCamera);
            bool stripCovers = stripRect.Encloses(stripText);
            stripCenterOk &= stripOutside && stripCovers;

            GD.Print($"HUDTEST franja_centro ventana={Measure(stripWindow.X)}x{Measure(stripWindow.Y)} " +
                $"lienzo={Measure(stripCanvas.X)}x{Measure(stripCanvas.Y)} " +
                $"banda={Measure(stripRect.Position.X)},{Measure(stripRect.Position.Y)} " +
                $"{Measure(stripRect.Size.X)}x{Measure(stripRect.Size.Y)} " +
                $"borde_x={Measure(stripRect.Position.X + stripRect.Size.X)} " +
                $"borde_y={Measure(stripRect.Position.Y + stripRect.Size.Y)} " +
                $"centro={Measure(stripCamera.X)},{Measure(stripCamera.Y)} " +
                $"texto={Measure(stripText.Size.X)}x{Measure(stripText.Size.Y)} " +
                $"fuera={stripOutside} cubre={stripCovers}");
        }

        // La medicion en pixeles: solo con ventana. En `--headless` no hay
        // framebuffer que leer y el instrumento no miente: dice que no midio.
        // Item 615: antes esta familia se saltaba a si misma -toda la medicion
        // dentro de `if (headless)` y el veredicto `headless || shipPixels > 0`-
        // y publicaba `nave_px=0 ... tapada=False` sin contar un pixel, asi que
        // la puerta la sumaba como verde. Una regla que se puede medir se
        // registra como NO_MEDIDO: no es un PASS ni un fallo. Con ventana se lee
        // una captura y se cuentan los pixeles del blanco de la nave en una caja
        // centrada, que es el punto donde el renderizador del juego la dibuja.
        //
        // Item 650: el numero tenia que decir lo que su nombre dice. La captura
        // del viewport raiz no sirve para eso: en esta maquina esa lectura
        // devuelve el primer cuadro pintado y no se actualiza -se verifico con
        // un color de fondo magenta y con veinte cuadros de espera, y la imagen
        // no cambia-, asi que el cuadro leido era el del menu de arranque y los
        // 94 px eran el texto de sus botones. Por eso el conteo se hace sobre un
        // `SubViewport` propio que solo contiene el renderizador de la nave: esa
        // lectura si es viva (cielo arriba, suelo abajo, la nave en el centro).
        // La banda de telemetria se sigue excluyendo del conteo porque es un
        // `CanvasLayer` opaco por encima del mundo: restar su rectangulo es
        // restar lo que taparia, y si llegara al centro el conteo daria 0.
        const int ShipBox = 20;
        Vector2 liveViewport = hud.GetViewport().GetVisibleRect().Size;
        int shipPixels = 0;
        string shotInfo = "sin_ventana";
        Rect2 liveStrip = new();
        bool shipMeasured = false;

        if (DisplayServer.GetName() != "headless")
        {
            (liveStrip, _) = hud.MeasureTelemetryStrip();

            // La nave que se cuenta la dibuja un renderizador propio con el mismo
            // vuelo de la banda: la del juego se dibuja en el centro del area de
            // dibujo, y asi el punto que se cuenta no depende de donde este la
            // nave de la escena. Se esperan cuadros hasta que el dibujo cierra,
            // igual que la prueba de color (SelfTest.Color.cs).
            var stripRenderer = new WorldRenderer { Sim = piecesSim };
            var shotViewport = new SubViewport
            {
                Size = new Vector2I((int)liveViewport.X, (int)liveViewport.Y),
                RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
                TransparentBg = false,
            };
            parent.AddChild(shotViewport);
            shotViewport.AddChild(stripRenderer);

            for (int i = 0; i < 3; i++)
            {
                stripRenderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            Image shot = shotViewport.GetTexture().GetImage();
            if (shot is not null && shot.GetWidth() > 0 && shot.GetHeight() > 0)
            {
                shipPixels = CountShipPixels(shot, ShipBox, liveStrip, liveViewport);
                shotInfo = $"{shot.GetWidth()}x{shot.GetHeight()}";
                shipMeasured = true;
            }
            else
            {
                shotInfo = "sin_imagen";
            }

            parent.RemoveChild(shotViewport);
            shotViewport.QueueFree();
        }

        // Tres estados, no dos: medido y visible, medido y tapado, y no medido.
        // La geometria mide siempre y sigue decidiendo; el criterio de pixeles
        // solo entra al veredicto cuando se midio, y en ventana es obligatorio.
        bool shipVisible = shipMeasured && shipPixels > 0;
        stripCenterOk &= !shipMeasured || shipVisible;

        string shipPixelsText = shipMeasured ? shipPixels.ToString() : "no_medido";
        string shipTapadaText = shipMeasured ? (!shipVisible).ToString() : "no_medido";
        string shipOkText = shipMeasured ? shipVisible.ToString() : "no_medido";

        GD.Print($"HUDTEST franja_pixeles imagen={shotInfo} caja={ShipBox * 2 + 1} " +
                 $"nave_px={shipPixelsText} banda={Measure(liveStrip.Position.X)},{Measure(liveStrip.Position.Y)} " +
                 $"{Measure(liveStrip.Size.X)}x{Measure(liveStrip.Size.Y)} " +
                 $"centro={Measure(liveViewport.X * 0.5f)},{Measure(liveViewport.Y * 0.5f)} " +
                 $"tapada={shipTapadaText} ok={shipOkText}");

        hud.ChallengeText = string.Empty;
        hud.TutorialText = string.Empty;
        hud.CareerText = string.Empty;
        hud.Target = null;
        hud.Sim = sim;
        hud.Vessel = vessel;

        GD.Print($"HUDTEST franja_centro halo={CameraHalo:0} ok={stripCenterOk}");


        // Tope global del ancho. Cada caso ya comprueba que entra en el
        // viewport, pero nadie miraba el conjunto: el ancho creció a los saltos
        // (397 px, 756 px con las líneas de piezas, 826 px con el motivo del
        // aborto) y una línea nueva podía dejar el peor caso pegado al borde
        // sin que ninguna prueba individual lo delatara. El tope no reemplaza
        // la comprobación de desborde: la complementa.
        int[] measuredWidths =
        {
            Measure(bounds.Size.X),
            Measure(evaBounds.Size.X),
            telemetryChute.Width,
            telemetryBare.Width,
            telemetryVacuum.Width,
            telemetryFin.Width,
            telemetryCareer.Width,
            systemsTelemetry.Width,
            groundedTelemetry.Width,
            planText.Width,
            missionText.Width,
            batteryTelemetry.Width,
            piecesTelemetry.Width,
            withoutProbe.Width,
            withoutRcs.Width,
            withoutRing.Width,
            foldedTelemetry.Width,
            deployedTelemetry.Width,
            withoutChute.Width,
            forcedFolded.Width,
            restoredTelemetry.Width,
            solidColdTelemetry.Width,
            solidBurningTelemetry.Width,
            solidEmptyTelemetry.Width,
            solidWithout.Width,
            towerArmedTelemetry.Width,
            towerBlockedTelemetry.Width,
            towerDetachedTelemetry.Width,
            towerRestoredTelemetry.Width,
            fairingDefaultTelemetry.Width,
            fairingAttachedTelemetry.Width,
            fairingSeparatedTelemetry.Width,
            fairingRestoredTelemetry.Width,
            dockInRange.Width,
            dockFar.Width,
            dockFast.Width,
            dockTurned.Width,
            dockBeyond.Width,
            dockInside.Width,
            dockNoNeighbour.Width,
            dockNoPort.Width,
            dockForced.Width,
            dockRestored.Width,
            anchoredTelemetry.Width,
            releasedTelemetry.Width,
            damagedTelemetry.Width,
            healedTelemetry.Width,
            phaseTelemetry.Width,
            balloonFull.Width,
            balloonPurged.Width,
            balloonRefilled.Width,
            balloonEmpty.Width,
            balloonWithoutAir.Width,
            landedText.Width,
            flyingText.Width,
            fuelTelemetry.Width,
            coolTelemetry.Width,
            hotTelemetry.Width,
            coldTelemetry.Width,
            planEnglish.Width,
            landedEnglish.Width,
            summaryEnglish.Width,
            coreEnglishTower.Width,
            coreEnglishNoPlan.Width,
            coreEnglishPhase.Width,
            markEnglish.Width,
            descentMarkEnglish.Width,
            dockMarkEnglish.Width,
            markPhaseEnglish.Width,
            longText.Width,
            Measure(longNoticeBounds.Size.X),
        };

        // El tope sale del viewport medido, no de un literal del propio archivo.
        // Antes era `const int HudWidthCap = 1000` y la aserción comparaba el
        // texto medido contra esa constante: subirla a 2000 dejaba la corrida
        // verde porque el número y la aserción vivían en el mismo lugar. Ahora
        // el tope es una cuota del ancho visible: el HUD es la columna
        // izquierda y no puede pasar del 78 %, así que el 22 % restante queda
        // libre para el mundo. Hoy, con el viewport de 1280, la cuenta es
        // 1280 * 0,78 = 998,4 y el tope al techo es 999, contra un peor ancho
        // de 826: margen de 173 px y columna libre de 281. No hay píxeles
        // sueltos que subir; el único parámetro es la cuota, y la línea impresa
        // muestra tanto la cuota como el margen y la columna que produce, así
        // que aflojarla es un cambio visible de la política y no un umbral
        // escondido.
        const double HudWidthShare = 0.78;
        int widthCap = Measure(viewport.X * HudWidthShare);
        int freeWidth = Measure(viewport.X) - widthCap;
        int worstWidth = measuredWidths.Max();
        int widthMargin = widthCap - worstWidth;
        bool widthOk = worstWidth <= widthCap
                       && freeWidth > 0
                       && widthCap < Measure(viewport.X);

        GD.Print($"HUDTEST ancho peor={worstWidth}/{Measure(viewport.X)} tope={widthCap} " +
                 $"cuota={HudWidthShare:0.00} margen={widthMargin} libre={freeWidth} " +
                 $"ok={widthOk}");

        bool ok = exited
                  && fitsWithoutEva && evaHidden
                  && fitsWithEva && evaShown && tallerWithEva
                  && missingWithoutEva.Length == 0 && missingWithEva.Length == 0
                  && fixedOk
                  && dispatchOk
                  && englishOk
                  && englishFlightOk
                  && englishTelemetryOk
                  && coreOk
                  && noticeOk
                  && englishMarksOk
                  && markOk
                  && anchorOk
                  && damageOk
                  && telemetryOk
                  && difficultyReachesHud
                  && wheelLoadOk
                  && groundedTelemetry.Fits
                  && batteryOk
                  && piecesOk
                  && noticeSpaceOk
                  && solidOk
                  && chuteOk
                  && towerOk
                  && fairingOk
                  && dockOk
                  && dockNoticeOk
                  && demoPortOk
                  && balloonReasonOk
                  && wordingOk
                  && textOk
                  && renglonesOk
                  && logOk
                  && mapOk
                  && longOk
                  && logLongOk
                  && mapAnchorOk
                  && mapSeparationOk
                  && mapBandOk
                  && stripCenterOk
                  && widthOk;

        // Tres cierres, y el del medio es el que el item 615 agrega: verde solo si
        // todo lo que la escena imprime se midio. Una corrida sin ventana deja
        // `franja_pixeles` en NO_MEDIDO y no puede cerrar como OK: el verde de la
        // puerta y el verde de la ventana no son la misma prueba. El codigo de
        // salida sigue siendo 0 porque no hay defecto observado; lo que no hay es
        // medicion, y la puerta lo nombra aparte en vez de sumarlo al verde.
        if (!ok) GD.Print("HUDTEST FALLIDO");
        else if (!shipMeasured) GD.Print("HUDTEST NO_MEDIDO");
        else GD.Print("HUDTEST OK");

        // El liberado es diferido y aun asi seguro: `QueueFree` borra el nodo al
        // cerrar el cuadro, y `Quit` (SelfTest.cs:181) solo pide la salida, no
        // corta el cuadro. El motor vacia la cola de borrado en esa misma
        // iteracion, antes de salir del bucle, asi que nunca hay un `Quit` que
        // llegue antes del borrado. Control de la fuga inducida: sin esta linea,
        // `--hud-test` imprime "WARNING: 12 ObjectDB instances were leaked at
        // exit" aunque el stdout diga "HUDTEST OK"; con ella, el stderr queda
        // vacio.
        parent.RemoveChild(hud);
        hud.QueueFree();

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Palabras castellanas que delatan la frase de una linea de vuelo sin
    /// traducir con el idioma en ingles (items 543 y 572, fila V13 de C08). Son
    /// las que la ventana real mostro en castellano alrededor de los datos: la
    /// tripulacion, el desafio, el aviso del paso cumplido, el audio, la vista, la
    /// linea de estado de la pausa y la bitacora.
    ///
    /// No estan los datos: "Despegue", "Ascenso", "Alcanzar" y "Ascender" salen
    /// de <see cref="FlightTutorial"/> y de <see cref="ChallengeCatalog"/>. Desde
    /// el item 555 esos textos viven en la tabla, y cada linea los mide con su
    /// propia foto en vez de con una lista de palabras: la foto es la que la
    /// ventana mostro y se lee de la tabla, no se escribe aca.
    /// </summary>
    private static readonly string[] HudSpanishFlightWords =
    {
        "Tripulacion",
        "a bordo",
        "afuera",
        "Desafio",
        "completado",
        "fallido",
        "Altura",
        "velocidad",
        "sin orbita",
        "Audio activado",
        "Audio silenciado",
        "Vista del",
        "Aterrizaje",
        "listo",
        "Bitacora",
        "muestras",
        "altura",
        "comb",
        "se descartan",
    };

    /// <summary>
    /// Arranques en ingles que las lineas de vuelo tienen que mostrar, leidos de
    /// la tabla con el idioma ya en ingles. No es una lista de palabras escrita a
    /// mano, asi que si una clave cambia de redaccion la guarda la sigue.
    /// </summary>
    private static string[] HudEnglishFlightWords()
    {
        Language current = Localization.Current;
        Localization.SetLanguage(Language.English);

        string[] words =
        {
            Localization.Get("hud.telemetry.crew").Split('{')[0].Trim(),
            Localization.Get("hud.telemetry.challenge").Split('{')[0].Trim(),
            Localization.Get("hud.notice.audioOn"),
            Localization.Get("hud.notice.audioOff"),
            Localization.Get("hud.notice.systemView"),
            Localization.Get("hud.notice.flightView"),
            Localization.Get("hud.notice.landingPaid").Split(':', '{')[0].Trim(),
            Localization.Get("hud.pause.status").Split('{')[0].Trim(),
            Localization.Get("hud.log.header").Trim(),
            Localization.Get("hud.log.empty"),
            Localization.Get("hud.log.trimmed"),
        };

        // El renglon de la bitacora lleva sus cifras en medio, asi que su
        // arranque (`t`) no sirve de guarda. Lo que se exige es cada palabra de
        // cuatro letras o mas del valor ingles: `altitude`, `speed` y `fuel`.
        string[] row = Localization.Get("hud.log.row")
            .Split(new[] { ' ', '{', '}' }, System.StringSplitOptions.RemoveEmptyEntries)
            .Where(piece => piece.Length >= 4 && piece.All(char.IsLetter))
            .Distinct()
            .ToArray();

        Localization.SetLanguage(current);

        return words.Concat(row).ToArray();
    }

    /// <summary>
    /// Familia `ingles_vuelo`: las cadenas que la ventana real mostro en
    /// castellano con la interfaz en ingles (items 543 y 572, fila V13 de C08).
    ///
    /// Cada linea se mide dos veces sobre el mismo dato. En espanol tiene que ser
    /// exactamente la foto de la ventana, para que cablear la tabla no cambie lo
    /// que el jugador ya leia; en ingles no puede quedar ninguna de las palabras
    /// castellanas de arriba y tiene que estar el arranque que declara la tabla.
    ///
    /// Los datos que la linea lleva dentro —el nombre y el paso del desafio, el
    /// titulo y la ayuda del tutorial, el nombre del tripulante y el titulo del
    /// aviso— se leen del catalogo con el idioma ya puesto y se miden dos veces:
    /// con el espanol tienen que estar en la foto, con el ingles tienen que
    /// aparecer traducidos y su version castellana no puede quedar (item 555).
    /// Antes se exigia que fueran iguales en los dos idiomas, que es justo el
    /// defecto que la ventana mostro.
    ///
    /// Las cuatro ultimas lineas son la bitacora (item 572): el encabezado sale
    /// de un vuelo de 30 muestras con 8 renglones en pantalla, el renglon de una
    /// muestra fija con las cifras que la ventana tenia delante, y los dos avisos
    /// del panel —sin muestras y descarte— de recorders armados para cada caso.
    /// </summary>
    private static bool RunHudEnglishFlightProbe(FlightSimulator ascent, Hud hud)
    {
        (string Nombre, System.Func<string> Leer, System.Func<string[]> Datos, string Espanol)[] probes =
            FlightLineProbes(ascent, hud);

        Language previous = Localization.Current;
        var medidoEspanol = new List<string>();
        var medidoIngles = new List<string>();
        var datosEspanol = new List<string[]>();
        var rotosEspanol = new List<string>();
        var restan = new List<string>();
        var faltan = new List<string>();
        bool datosCambian = true;

        try
        {
            Localization.SetLanguage(Language.Spanish);

            foreach ((string nombre, System.Func<string> leer, System.Func<string[]> datos, string espanol)
                     in probes)
            {
                string leido = leer();
                string[] dato = datos();

                medidoEspanol.Add(leido);
                datosEspanol.Add(dato);

                if (!string.Equals(leido, espanol, System.StringComparison.Ordinal))
                {
                    rotosEspanol.Add(nombre);
                }

                // La foto no es solo la frase que la rodea: sus datos tambien
                // tienen que estar ahi, o cablear el catalogo cambiaria la linea
                // sin que nadie lo pida.
                if (dato.Any(texto => !leido.Contains(texto, System.StringComparison.Ordinal)))
                {
                    rotosEspanol.Add($"{nombre}:datos");
                }
            }

            Localization.SetLanguage(Language.English);

            for (int i = 0; i < probes.Length; i++)
            {
                (string nombre, System.Func<string> leer, System.Func<string[]> datos, _) = probes[i];

                string leido = leer();
                medidoIngles.Add(leido);

                // Con el ingles puesto el catalogo devuelve el dato en ingles: si
                // no esta en la linea, la traduccion se perdio por el camino.
                foreach (string ingles in datos())
                {
                    if (!leido.Contains(ingles, System.StringComparison.Ordinal))
                    {
                        faltan.Add($"{nombre}={ingles}");
                    }
                }

                // Y el dato castellano del mismo catalogo no puede quedar.
                foreach (string castellano in datosEspanol[i])
                {
                    if (castellano.Length > 0
                        && leido.Contains(castellano, System.StringComparison.Ordinal))
                    {
                        restan.Add($"{nombre}={castellano}");
                    }
                }

                string? palabra = HudSpanishFlightWords
                    .FirstOrDefault(word => leido.Contains(word, System.StringComparison.Ordinal));

                if (palabra is not null)
                {
                    restan.Add($"{nombre}={palabra}");
                }

                if (string.Equals(leido, medidoEspanol[i], System.StringComparison.Ordinal))
                {
                    datosCambian = false;
                }
            }

            foreach (string palabra in HudEnglishFlightWords())
            {
                if (!medidoIngles.Any(line => line.Contains(palabra, System.StringComparison.Ordinal)))
                {
                    faltan.Add(palabra);
                }
            }

            bool ok = rotosEspanol.Count == 0 && restan.Count == 0 && faltan.Count == 0 && datosCambian;

            GD.Print($"HUDTEST ingles_vuelo lineas={probes.Length} " +
                     $"restan_espanol={(restan.Count == 0 ? "ninguna" : string.Join(" | ", restan))} " +
                     $"faltan_ingles={(faltan.Count == 0 ? "ninguna" : string.Join(" | ", faltan))} " +
                     $"datos_cambian={datosCambian} " +
                     $"espanol_igual={(rotosEspanol.Count == 0 ? "foto" : string.Join(" | ", rotosEspanol))} " +
                     $"ok={ok}");
            GD.Print($"HUDTEST ingles_vuelo texto=\"{Flatten(string.Join(" | ", medidoIngles))}\" " +
                     $"texto_es=\"{Flatten(string.Join(" | ", medidoEspanol))}\"");

            return ok;
        }
        finally
        {
            Localization.SetLanguage(previous);
        }
    }

    /// <summary>
    /// Las lineas de la familia `ingles_vuelo`, con la foto en espanol de cada
    /// una (la que se vio en la ventana real) y los datos que la linea lleva
    /// dentro. Los datos se piden con <c>Datos</c> y no al armar la lista: el
    /// catalogo los resuelve en el idioma que este puesto cuando se leen, que es
    /// lo que la prueba necesita para medirlos en los dos.
    /// </summary>
    private static (string Nombre, System.Func<string> Leer, System.Func<string[]> Datos, string Espanol)[]
        FlightLineProbes(FlightSimulator ascent, Hud hud)
    {
        Challenge challenge = ChallengeCatalog.Require("challenge_10km");
        Tutorial tutorial = FlightTutorial.Create();
        tutorial.TryComplete("launch");
        TutorialStep step = tutorial.Current!;

        // El primer paso del tutorial de vuelo es el despegue: su titulo es el
        // que anuncia el aviso del paso cumplido, y sale de la tabla como los
        // demas datos.
        TutorialStep launch = FlightTutorial.Create().Current!;

        // La bitacora (item 572, defecto 2 de la tercera pasada de C08): el
        // encabezado, el renglon y los dos avisos del panel son texto de
        // interfaz. La foto de la ventana es de 30 muestras con 8 renglones en
        // pantalla; el aviso de descarte necesita el buffer lleno, asi que sale
        // de un recorder propio con tope de tres. El vuelo es el mismo tipo que
        // arma `LogTrim` -caida libre sobre la Luna, sin atmosfera- porque en la
        // ventana de muestreo no llega al suelo y no deja eventos.
        SolarSystem logSystem = DefaultSolarSystem.Create();
        CelestialBody logMoon = logSystem.Require("Moon");
        FlightSimulator logSim = FleetSim(
            logSystem,
            logMoon,
            "Bitacora idioma",
            Vec2d.FromAngle(0.0, logMoon.Radius + 50_000.0));

        var logRecorder = new TelemetryRecorder(intervalSeconds: 1.0);
        var fullRecorder = new TelemetryRecorder(capacity: 3, intervalSeconds: 1.0);

        for (int i = 0; i < 30; i++)
        {
            logRecorder.TryRecord(logSim);

            if (i < 5)
            {
                fullRecorder.TryRecord(logSim);
            }

            for (int tick = 0; tick < 55; tick++)
            {
                logSim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
            }
        }

        // El separador decimal sale de la cultura en curso, igual que en
        // `renglonesPieza`: el HUD escribe con la del jugador.
        string decimalMark = System.Globalization.CultureInfo.CurrentCulture
            .NumberFormat.NumberDecimalSeparator;

        // El panel se lee con el recorder puesto y se devuelve el anterior: la
        // prueba de vuelo corre antes que la bitacora de la escena y no puede
        // dejarle otro telemetry.
        string LogLineOf(TelemetryRecorder recorder, int line)
        {
            TelemetryRecorder? previous = hud.Telemetry;
            try
            {
                hud.Telemetry = recorder;
                string[] lines = hud.LogText().Split('\n');
                return lines[line < 0 ? lines.Length - 1 : line];
            }
            finally
            {
                hud.Telemetry = previous;
            }
        }

        string ViewMessage(bool systemView)
        {
            Main.ApplyViewKey(
                FixedKey(KeyBindings.Fixed.SystemView),
                mapMode: false,
                systemView: systemView,
                out _,
                out _,
                out string message);

            return message;
        }

        return new (string Nombre, System.Func<string> Leer, System.Func<string[]> Datos, string Espanol)[]
        {
            (
                "tripulacion",
                () => Hud.CrewLine(1, 1, null, 0.0),
                () => System.Array.Empty<string>(),
                "\nTripulacion 1/1 a bordo"),
            (
                "tripulacion_afuera",
                () => Hud.CrewLine(1, 1, Hud.CrewName(1), 100.0),
                () => new[] { Hud.CrewName(1) },
                "\nTripulacion 1/1 a bordo   Tripulante 1 afuera, oxigeno 100 s"),
            (
                "desafio",
                () => Main.ChallengeLine(challenge),
                () => new[] { challenge.Name, challenge.NextStep?.Description ?? string.Empty },
                "\nDesafio Alcanzar 10 km: Ascender a 5 km sobre el terreno."),
            (
                "tutorial",
                () => Hud.TutorialLine(2, 4, step.Title, step.Hint),
                () => new[] { step.Title, step.Hint },
                "\nTutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura."),
            (
                "paso_listo",
                () => Hud.StepDoneNotice(launch.Title),
                () => new[] { launch.Title },
                "Despegue — listo."),
            (
                "audio_apagado",
                () => Hud.AudioMessage(true),
                () => System.Array.Empty<string>(),
                "Audio silenciado"),
            (
                "audio_encendido",
                () => Hud.AudioMessage(false),
                () => System.Array.Empty<string>(),
                "Audio activado"),
            (
                "vista_sistema",
                () => ViewMessage(systemView: false),
                () => System.Array.Empty<string>(),
                "Vista del sistema"),
            (
                "vista_vuelo",
                () => ViewMessage(systemView: true),
                () => System.Array.Empty<string>(),
                "Vista de vuelo"),
            // El aviso del aterrizaje que cobra (item 723, fila X27 de C23-B):
            // el vuelo lo manda por `Hud.ShowMessage` como los otros y la frase
            // sale de la tabla. La foto en espanol es la que el jugador leia
            // cuando la cadena vivia en `Main.cs`.
            (
                "aterrizaje_cobrado",
                () => Hud.LandedPaidNotice(450.0, 1200.0),
                () => System.Array.Empty<string>(),
                "Aterrizaje completo: +450 creditos. Fondos: 1200."),
            (
                "pausa_sin_orbita",
                () => Hud.PauseStatusLine(1505.0, 0.0, null, 0.0),
                () => System.Array.Empty<string>(),
                "Altura 1505 m   velocidad 0 m/s   sin orbita"),
            (
                "pausa_con_orbita",
                () => Hud.PauseStatusLine(
                    1505.0,
                    0.0,
                    ascent.CurrentOrbit,
                    ascent.CurrentBody.Radius),
                () => System.Array.Empty<string>(),
                $"Altura 1505 m   velocidad 0 m/s   apoapsis " +
                $"{(int)(ascent.CurrentOrbit!.Apoapsis - ascent.CurrentBody.Radius)} m"),
            (
                "bitacora_cabecera",
                () => LogLineOf(logRecorder, 0),
                () => System.Array.Empty<string>(),
                "Bitacora: 8 de 30 muestras"),
            (
                "bitacora_renglon",
                () => Hud.LogLine(new TelemetryLogRow(22, 1590.0, 47, 4.5)),
                () => System.Array.Empty<string>(),
                $"t 22 s   altura 1{decimalMark}59 km   vel 47 m/s   " +
                $"comb 4{decimalMark}50 t"),
            (
                "bitacora_vacia",
                () => LogLineOf(new TelemetryRecorder(), 0),
                () => System.Array.Empty<string>(),
                "Bitacora: sin muestras"),
            (
                "bitacora_llena",
                () => LogLineOf(fullRecorder, -1),
                () => System.Array.Empty<string>(),
                "se descartan las muestras viejas"),
        };
    }

    /// <summary>
    /// Bitacora del relevo (item 529): la nave que toma el mando con <c>C</c> no
    /// puede heredar el historial de la que lo deja, y la que lo retoma no puede
    /// perder el suyo.
    ///
    /// Se recorre la puerta de la escena -<see cref="Main.HandleFleetOutcome"/>,
    /// la que aplica lo que devuelve <see cref="Main.ApplyFleetKey"/>- sobre una
    /// escena armada fuera del arbol, igual que la prueba de pantallas mide
    /// <c>ApplySettings</c>. La primera nave cae y se apoya de verdad en la Luna,
    /// asi que el evento que la segunda no puede traer ocurrio; la segunda queda
    /// en orbita circular sobre la Tierra, que es el par de modos que hacia
    /// escribir la transicion falsa.
    ///
    /// Devuelve las cuatro mitades por separado para que la linea impresa diga
    /// cual fallo: el historial compartido, el evento heredado, la transicion
    /// inventada en el primer fotograma o el historial que se pierde al volver.
    /// </summary>
    private static (bool Separate, bool Clean, bool NoPhantom, bool Back) FleetLogSwitch(Node parent)
    {
        const double step = FlightSimulator.MaxPhysicsStep;

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        CelestialBody earth = system.Require("Earth");

        // La primera nave arranca metro y medio sobre el suelo lunar y cae hasta
        // apoyarse: el aterrizaje es una transicion medida y no un modo puesto a
        // mano.
        const double moonAngle = 0.0;
        FlightSimulator landing = FleetSim(
            system,
            moon,
            "Bitacora apoyada",
            Vec2d.FromAngle(moonAngle, moon.Radius + system.TerrainHeightAt(moon, moonAngle) + 1.5));

        // La segunda queda en orbita circular a 200 km sobre la Tierra: conica
        // cerrada y periapsis sobre la atmosfera, o sea el otro extremo del par.
        double orbitRadius = earth.Radius + 200_000.0;
        FlightSimulator orbiting = FleetSim(
            system, earth, "Bitacora en orbita", Vec2d.FromAngle(0.4, orbitRadius));
        bool placedInOrbit = Teleport.TryTeleportToOrbit(
            orbiting, earth, 200_000.0, prograde: true, out _);

        var fleet = new VesselFleet(system);
        fleet.Adopt(landing);
        fleet.Adopt(orbiting);
        fleet.SetActive(0);

        var hud = new Hud { Sim = landing, Vessel = landing.Vessel, Fleet = fleet.Vessels };
        var renderer = new WorldRenderer { Sim = landing, Fleet = fleet.Vessels };
        parent.AddChild(hud);

        Main? scene = null;

        try
        {
            scene = new Main();
            scene.InstallFlightScene(renderer, hud, fleet, landing);

            // La primera observacion siembra el modo y no deja linea: la bitacora
            // arranca con la nave en vuelo y la apoyada es la transicion.
            TelemetryRecorder firstLog = hud.Telemetry!;
            firstLog.TryRecord(landing);

            for (int i = 0; i < 400 && landing.Mode != FlightMode.Landed; i++)
            {
                landing.AdvancePhysics(step);
            }

            firstLog.TryRecord(landing);

            bool landedForReal = landing.Mode == FlightMode.Landed
                                 && firstLog.Events.Any(e => e.Kind == FlightEventKind.Landed);
            string landingLine = landedForReal
                ? Hud.LogEventLine(firstLog.Events.First(e => e.Kind == FlightEventKind.Landed))
                : string.Empty;

            // El relevo con C: la tabla entrega la otra nave y la escena la pone
            // al mando por la misma puerta que el jugador.
            FlightSimulator switched = Main.CycleFleetToNext(fleet, landing);
            scene.HandleFleetOutcome(switched, $"Nave activa: {switched.Vessel.Name}");

            TelemetryRecorder secondLog = hud.Telemetry!;
            bool separate = !ReferenceEquals(secondLog, firstLog);
            bool clean = landedForReal
                         && !secondLog.Events.Any(e => e.Kind == FlightEventKind.Landed)
                         && !hud.LogText().Contains(landingLine, System.StringComparison.Ordinal);

            // El primer fotograma del vuelo nuevo no es una transicion: la nave
            // esta en orbita y la anterior estaba apoyada, que es exactamente el
            // par que escribia "orbita alcanzada" sin que hubiera pasado nada.
            secondLog.TryRecord(switched);
            bool noPhantom = placedInOrbit && secondLog.Events.Count == 0;

            // La vuelta: la nave que retoma el mando conserva lo que vivio y no
            // suma ninguna transicion por el camino.
            FlightSimulator back = Main.CycleFleetToNext(fleet, switched);
            scene.HandleFleetOutcome(back, $"Nave activa: {back.Vessel.Name}");

            TelemetryRecorder backLog = hud.Telemetry!;
            bool backOk = landedForReal
                          && ReferenceEquals(back, landing)
                          && ReferenceEquals(backLog, firstLog)
                          && backLog.Events.Count == 1
                          && backLog.Events.Any(e => e.Kind == FlightEventKind.Landed)
                          && hud.LogText().Contains(landingLine, System.StringComparison.Ordinal);

            return (separate, clean, noPhantom, backOk);
        }
        finally
        {
            parent.RemoveChild(hud);
            hud.Free();
            renderer.Free();
            scene?.Free();
        }
    }

    /// <summary>
    /// Renglones que la bitacora tiene que mostrar cuando el historial pasa su
    /// tope. Es un literal de la escena a proposito: comparar contra
    /// <see cref="Hud.LogRowLimit"/> hace que bajar el tope del codigo mueva la
    /// asercion que lo vigila y la corrida siga verde. Medido en el arbol el
    /// 01/12/2026: `Hud.LogRowLimit` vale 8, y la linea impresa publica los dos
    /// numeros para que el dia que se muevan el rojo diga cual cambio.
    /// </summary>
    private const int LogRowsTope = 8;

    /// <summary>
    /// Eventos que la bitacora tiene que mostrar cuando el historial pasa su
    /// tope, tambien literal. Medido en el arbol el 01/12/2026:
    /// `Hud.LogEventLimit` vale 4.
    /// </summary>
    private const int LogEventsTope = 4;

    /// <summary>
    /// Podado de la bitacora (item 566 y hallazgo #8 de <c>REVISION-535.md</c>):
    /// el panel no puede mostrar el historial entero. Sobre un vuelo con mas
    /// muestras y mas eventos que los topes, mide cuantas filas quedan, que
    /// sobreviva la mas nueva y que la mas vieja se haya descartado.
    ///
    /// Se mide el texto que el jugador tiene delante -la salida de
    /// <see cref="Hud.MeasureLog"/>-, no lo que devuelve el recorder: el recorte
    /// es del panel y lo que crece sin tope es lo que se pinta.
    ///
    /// La nave cae libre sobre la Luna desde 50 km, sin atmosfera, y en los
    /// doce segundos de muestreo no llega al suelo: no hay reingreso, ni
    /// aterrizaje, ni orbita, asi que los unicos eventos del recorder son los
    /// seis acoples que anota el final del recorrido.
    /// </summary>
    private static (int Samples, int Rows, int Events, int EventRows,
        bool OldRowGone, bool NewRowKept, bool OldEventGone, bool NewEventKept)
        LogTrim(Node parent)
    {
        const double step = FlightSimulator.MaxPhysicsStep;

        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");

        FlightSimulator sim = FleetSim(
            system,
            moon,
            "Bitacora podada",
            Vec2d.FromAngle(0.0, moon.Radius + 50_000.0));

        var recorder = new TelemetryRecorder(intervalSeconds: 1.0);

        // Cuatro muestras mas que el tope de renglones.
        for (int i = 0; i < LogRowsTope + 4; i++)
        {
            recorder.TryRecord(sim);

            for (int s = 0; s < 55; s++)
            {
                sim.AdvancePhysics(step);
            }
        }

        // Dos acoples mas que el tope de eventos, cada uno con un nombre propio
        // para poder decir cual sobrevivio y cual se descarto.
        for (int i = 0; i < LogEventsTope + 2; i++)
        {
            recorder.RecordDock(sim, $"Invitada {i + 1}");
        }

        var hud = new Hud { Sim = sim, Vessel = sim.Vessel };
        parent.AddChild(hud);

        try
        {
            hud.Telemetry = recorder;
            hud.SetLogOpen(true);

            string[] lines = hud.MeasureLog().Text.Split('\n');

            // Una linea de evento se reconoce por ser exactamente la que el HUD
            // escribe para ese suceso, sin depender del idioma en curso.
            var eventLines = new HashSet<string>(
                recorder.Events.Select(Hud.LogEventLine),
                System.StringComparer.Ordinal);

            int rows = lines.Count(line => line.StartsWith("t ", System.StringComparison.Ordinal));
            int eventRows = lines.Count(eventLines.Contains);

            IReadOnlyList<TelemetryLogRow> allRows = recorder.Log(recorder.Samples.Count);
            IReadOnlyList<FlightEvent> allEvents = recorder.LogEvents(recorder.Events.Count);

            string oldestRow = Hud.LogLine(allRows[0]);
            string newestRow = Hud.LogLine(allRows[^1]);
            string oldestEvent = Hud.LogEventLine(allEvents[0]);
            string newestEvent = Hud.LogEventLine(allEvents[^1]);

            string text = string.Join("\n", lines);

            bool oldRowGone = !text.Contains(oldestRow, System.StringComparison.Ordinal);
            bool newRowKept = text.Contains(newestRow, System.StringComparison.Ordinal);
            bool oldEventGone = !text.Contains(oldestEvent, System.StringComparison.Ordinal);
            bool newEventKept = text.Contains(newestEvent, System.StringComparison.Ordinal);

            return (recorder.Samples.Count, rows, recorder.Events.Count, eventRows,
                oldRowGone, newRowKept, oldEventGone, newEventKept);
        }
        finally
        {
            parent.RemoveChild(hud);
            hud.Free();
        }
    }

    /// <summary>
    /// Tecla del nucleo por su nombre, como la guarda la tabla. Devuelve
    /// <see cref="Key.None"/> si el nombre no existe, que es lo que hace el mapa
    /// al leer el archivo: la prueba despacha la misma tecla que el jugador.
    /// </summary>
    private static Key FixedKey(string name)
        => System.Enum.TryParse(name, out Key key) ? key : Key.None;

    /// <summary>
    /// Mide el aviso temporal contra la telemetria del vuelo dado. Devuelve si
    /// los dos rectangulos se cruzan, la separacion vertical entre ellos
    /// (negativa cuando el aviso empieza antes de que termine la telemetria) y
    /// las dos coordenadas que deciden el veredicto: el borde inferior de la
    /// telemetria y el borde superior del aviso.
    ///
    /// Tambien informa si el aviso entra en el viewport y si se cruza con la
    /// franja de controles. Lo segundo no es parte del hallazgo R1: es la
    /// vecina de abajo del aviso, y bajarlo sin mirarla cambiaria un cruce por
    /// otro.
    /// </summary>
    private static (bool Overlaps, int Separation, int TelemetryBottom, int MessageTop, bool Fits, bool BandOverlaps, string Text)
        MeasureNotice(Hud hud, FlightSimulator sim, Vessel vessel, Vector2 viewport)
    {
        hud.Sim = sim;
        hud.Vessel = vessel;

        (_, Rect2 telemetry) = hud.MeasureTelemetry();
        hud.ShowMessage(HudNoticeProbe);
        (string text, Rect2 notice) = hud.MeasureMessage();
        (_, Rect2 band) = hud.MeasureControls();

        double telemetryBottom = telemetry.Position.Y + telemetry.Size.Y;

        return (
            telemetry.Intersects(notice),
            Measure(notice.Position.Y - telemetryBottom),
            Measure(telemetryBottom),
            Measure(notice.Position.Y),
            InsideScreen(notice, viewport),
            band.Intersects(notice),
            text);
    }

    /// <summary>
    /// Mide la etiqueta de telemetria del HUD para un vuelo dado con la fuente
    /// del tema y decide si entra en el viewport. Devuelve ademas el texto
    /// medido, que es el que se revisa por redaccion: el ancho entra o no entra,
    /// pero un numero sin unidad o un nombre de enum en ingles entra igual.
    /// Tambien informa si el texto lleva la linea de descenso y en que modo
    /// quedo el vuelo, para que la prueba no pueda atribuir la ausencia de la
    /// linea al motivo equivocado.
    /// </summary>
    private static (bool Fits, bool HasDescent, bool HasFin, bool Sweeping, int Width, int Height, FlightMode Mode, string Text) MeasureTelemetry(
        Hud hud,
        FlightSimulator sim,
        Vessel vessel,
        Vector2 viewport)
    {
        hud.Sim = sim;
        hud.Vessel = vessel;

        (string text, Rect2 bounds) = hud.MeasureTelemetry();

        return (
            InsideScreen(bounds, viewport),
            text.Contains(HudDescentLine),
            text.Contains(HudFinLine),
            text.Contains(HudFinSweep),
            Measure(bounds.Size.X),
            Measure(bounds.Size.Y),
            sim.Mode,
            text);
    }

    /// <summary>
    /// Nave de acople para medir la linea del HUD: capsula y, si se pide, un
    /// puerto unido. El vuelo queda en fisica a 200 km sobre el cuerpo dado y
    /// sin pasos de simulacion, porque cada caso fija la geometria a mano.
    /// </summary>
    private static (Vessel Vessel, FlightSimulator Sim) DockingFlight(
        SolarSystem system,
        CelestialBody body,
        bool withPort)
    {
        var vessel = new Vessel("Acople");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        if (withPort)
        {
            vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);
        }

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(body.Radius + 200_000.0, 0), Vec2d.Zero));

        return (vessel, sim);
    }

    /// <summary>
    /// Nave de acople para consumar una fusion: nucleo de sonda y puerto encima,
    /// la misma forma minima que usan las pruebas del nucleo.
    ///
    /// <see cref="DockingFlight"/> sirve para medir la linea del HUD, pero sus
    /// piezas ya se pisan entre si (la capsula de 2x2 ocupa la celda del
    /// puerto), y <see cref="VesselMerge.TryMerge"/> rechaza justamente un
    /// solapamiento: con esa nave el acople real nunca ocurre. El vuelo queda en
    /// fisica a 200 km sobre el cuerpo dado y sin pasos de simulacion, porque
    /// cada caso fija la geometria a mano.
    /// </summary>
    private static (Vessel Vessel, FlightSimulator Sim) DockingMergeFlight(
        SolarSystem system,
        CelestialBody body,
        string name)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(body.Radius + 200_000.0, 0), Vec2d.Zero));

        return (vessel, sim);
    }

    /// <summary>
    /// Coloca dos naves para que el puerto mas cercano quede a la distancia
    /// pedida, con la velocidad relativa y el error de ejes indicados. Los
    /// puertos se leen de <see cref="DockingRules.Ports"/>, la misma medicion
    /// que usa la regla de atraque: la prueba no reimplementa la conversion de
    /// la pieza al marco del mundo. Los dos cuerpos arrancan en el mismo punto,
    /// se apoyan los puertos y despues se corre la segunda nave sobre el eje X,
    /// asi la distancia final es exactamente la pedida.
    /// </summary>
    private static void DockingPlace(
        FlightSimulator own,
        FlightSimulator other,
        double distance,
        double relativeSpeed,
        double angleDegrees)
    {
        double angleError = angleDegrees * MathUtil.Deg2Rad;

        // Con el angulo de la primera en cero, el error de ejes es el error
        // angular con el que queda la segunda: AngleDifference(0, segundo + pi).
        own.RigidBody.Angle = 0.0;
        other.RigidBody.Angle = angleError - System.Math.PI;

        own.RigidBody.Velocity = Vec2d.Zero;
        other.RigidBody.Velocity = new Vec2d(relativeSpeed, 0.0);

        var origin = new Vec2d(own.CurrentBody.Radius + 200_000.0, 0.0);
        own.RigidBody.Position = origin;
        other.RigidBody.Position = origin;

        var ownPorts = DockingRules.Ports(own.Vessel, own.RigidBody);
        var otherPorts = DockingRules.Ports(other.Vessel, other.RigidBody);

        if (ownPorts.Count > 0 && otherPorts.Count > 0)
        {
            other.RigidBody.Position += ownPorts[0] - otherPorts[0];
        }

        other.RigidBody.Position += new Vec2d(distance, 0.0);
    }

    /// <summary>
    /// Mide la telemetria del HUD para un par de naves colocado a mano y
    /// devuelve la linea de acople junto con lo que la regla mide para el mismo
    /// par: el texto se contrasta contra <see cref="DockingRules.Evaluate"/>, no
    /// contra una copia del calculo del HUD.
    /// </summary>
    private static (string Text, string Line, bool Fits, int Width, int Height, DockingCheck Check)
        MeasureDocking(
            Hud hud,
            (Vessel Vessel, FlightSimulator Sim) own,
            (Vessel Vessel, FlightSimulator Sim) other,
            double distance,
            double relativeSpeed,
            double angleDegrees,
            Vector2 viewport)
    {
        DockingPlace(own.Sim, other.Sim, distance, relativeSpeed, angleDegrees);
        hud.Fleet = new[] { other.Sim };

        DockingCheck check = DockingRules.Evaluate(
            own.Vessel,
            own.Sim.RigidBody,
            other.Vessel,
            other.Sim.RigidBody);

        var measured = MeasureTelemetry(hud, own.Sim, own.Vessel, viewport);

        return (
            measured.Text,
            TaggedLine(measured.Text, HudDockingLine) ?? string.Empty,
            measured.Fits,
            measured.Width,
            measured.Height,
            check);
    }

    /// <summary>
    /// Vuelo con un globo unido para medir el motivo que publica su linea: la
    /// misma forma que ya mide la linea de sistemas (capsula, rueda, bateria y
    /// globo), a 1 km sobre el terreno del cuerpo dado y sin pasos de
    /// simulacion, porque cada caso fija el estado del globo a mano. Sobre la
    /// Tierra hay aire; sobre la Luna no, y ese es el caso de la atmosfera.
    /// </summary>
    private static (Vessel Vessel, PartInstance Balloon, FlightSimulator Sim) BalloonFlight(
        SolarSystem system,
        CelestialBody body)
    {
        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        vessel.AddPart(PartCatalog.Require("wheel_1x1"), -1, 1);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 2);
        PartInstance balloon = vessel.AddPart(PartCatalog.Require("balloon_2x2"), -3, 2);

        double angle = DryAngle(system, body);
        double terrain = system.TerrainHeightAt(body, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + 1_000.0), Vec2d.Zero));

        return (vessel, balloon, sim);
    }

    /// <summary>
    /// Estado de la linea del globo: la ultima celda de
    /// "Globo: sustentacion N s   &lt;estado&gt;". Se lee del texto que ve el
    /// jugador y no de una constante de la prueba, para que cambiar el texto del
    /// HUD cambie lo que la prueba compara.
    /// </summary>
    private static string BalloonState(string text)
    {
        string[] cells = (TaggedLine(text, "Globo: sustentacion ") ?? string.Empty).Split("   ");
        return cells.Length == 2 ? cells[1] : string.Empty;
    }

    /// <summary>
    /// Vuelo de descenso lejos del suelo para medir la telemetria del HUD: la
    /// capsula baja a la velocidad de un descenso real dentro de la atmosfera y
    /// el simulador lo confirma con sus propios pasos, no con una constante.
    ///
    /// Con <paramref name="withParachute"/> lleva el paracaidas desplegado; sin
    /// el, la capsula sola. El mismo vuelo sobre la Luna sirve para comprobar
    /// que la linea de descenso desaparece cuando no hay aire.
    ///
    /// Con <paramref name="withFin"/> lleva la aleta montada al costado y el eje
    /// de giro pedido durante todo el descenso, asi que el ultimo paso publica un
    /// par positivo y la linea de aletas sale en su variante mas larga. Es el
    /// unico vuelo medido que hace aparecer esa linea.
    /// </summary>
    private static (Vessel Vessel, FlightSimulator Sim) DescendingFlight(
        SolarSystem system,
        CelestialBody body,
        bool withParachute,
        bool withFin = false,
        double parachuteMultiplier = 1.0)
    {
        const double altitude = 3_000.0;
        const double descentSpeed = 20.0;
        const double frame = 0.02;

        var vessel = new Vessel("Telemetria");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        if (withParachute)
        {
            vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 2);
            vessel.DeployParachutes();
        }

        if (withFin)
        {
            // Pegada al costado de la capsula, como la monta el editor.
            vessel.AddPart(PartCatalog.Require("fin_small"), 2, 1);
        }

        double angle = DryAngle(system, body);
        double terrain = system.TerrainHeightAt(body, angle);
        Vec2d down = Vec2d.FromAngle(angle, -descentSpeed);

        var sim = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, body.Radius + terrain + altitude), down));

        // El multiplicador de dificultad se fija antes de los pasos: si se
        // pusiera despues, el vuelo habria descendido sin el y la medicion del
        // HUD no estaria atada a lo que el vuelo hizo.
        sim.ParachuteMultiplier = parachuteMultiplier;

        if (withFin)
        {
            sim.TurnAxis = 1.0;
        }

        for (int i = 0; i < 20; i++)
        {
            sim.AdvancePhysics(frame);
        }

        return (vessel, sim);
    }

    /// <summary>
    /// Indica si el rectangulo de una franja queda dentro del viewport. La
    /// comparacion es la del desborde: borde derecho contra ancho y borde
    /// inferior contra alto.
    /// </summary>
    internal static bool InsideScreen(Rect2 bounds, Vector2 viewport)
        => bounds.Position.X >= 0
           && bounds.Position.Y >= 0
           && bounds.Position.X + bounds.Size.X <= viewport.X
           && bounds.Position.Y + bounds.Size.Y <= viewport.Y;

    /// <summary>
    /// Distancia, en pixeles, entre el borde de un disco dibujado y el
    /// rectangulo de una etiqueta. Cero es "pegada al disco"; un valor negativo
    /// es "encima del disco". Se mide contra el disco que el mapa cuenta
    /// (<see cref="WorldRenderer.MapDiscFor"/>), que es el mismo que pinta.
    /// </summary>
    private static float LabelGapFromDisc(Rect2 rect, WorldRenderer.MapDisc disc)
    {
        float horizontal = Mathf.Max(
            rect.Position.X - disc.Center.X,
            disc.Center.X - (rect.Position.X + rect.Size.X));

        float vertical = Mathf.Max(
            rect.Position.Y - disc.Center.Y,
            disc.Center.Y - (rect.Position.Y + rect.Size.Y));

        float distance = Mathf.Sqrt(
            Mathf.Max(0.0f, horizontal) * Mathf.Max(0.0f, horizontal)
            + Mathf.Max(0.0f, vertical) * Mathf.Max(0.0f, vertical));

        return distance - disc.Radius;
    }

    /// <summary>
    /// Rectangulo que ocupa en pantalla un disco del mapa con un radio dado. La
    /// usa la escena para medir el cruce del disco del cuerpo y el de la marca
    /// activa contra la franja del HUD: los radios salen del renderizador
    /// (<see cref="WorldRenderer.MapDiscFor"/> y
    /// <see cref="WorldRenderer.ActiveMarkerRadius"/>), no de una copia.
    /// </summary>
    private static Rect2 DiscBounds(Vector2 center, float radius)
        => new(center - new Vector2(radius, radius), new Vector2(radius * 2.0f, radius * 2.0f));

    /// <summary>
    /// Indica si el ancla de una etiqueta cae a la distancia declarada del
    /// borde de su disco: ni encima del disco (distancia negativa) ni mas lejos
    /// que el margen del renderizador ni que el techo propio de la escena.
    /// </summary>
    private static bool LabelAnchored(float gap, float maxGap)
        => gap >= -0.01f
           && gap <= WorldRenderer.MapLabelBodyGap + 0.01f
           && gap <= maxGap;

    /// <summary>
    /// Menor separacion entre las etiquetas de una lista, en pixeles, y cuantas
    /// parejas quedan por debajo del margen declarado. La cuenta es la del
    /// renderizador: la escena no trae su propia formula, porque mediria su
    /// formula y no el mapa.
    /// </summary>
    private static (float MinGap, int Overlaps) LabelSeparation(
        IReadOnlyList<WorldRenderer.MapLabel> labels)
    {
        float minGap = float.MaxValue;
        int overlaps = 0;

        for (int i = 0; i < labels.Count; i++)
        {
            for (int j = i + 1; j < labels.Count; j++)
            {
                float gap = WorldRenderer.MapLabelGap(labels[i].Rect, labels[j].Rect);
                if (gap < WorldRenderer.MapLabelMargin - 0.01f)
                {
                    overlaps++;
                }

                minGap = Mathf.Min(minGap, gap);
            }
        }

        return (labels.Count < 2 ? 0.0f : minGap, overlaps);
    }

    /// <summary>Cantidad de lineas de un texto multilinea.</summary>
    private static int LineCount(string text)
        => text.Split('\n').Length;

    /// <summary>
    /// Cadenas con algun digito de un texto, en el orden en que aparecen. Sirve
    /// para comparar las cifras y las unidades de dos idiomas: las palabras
    /// cambian y los numeros no. Una celda puede traer el numero con su unidad
    /// ("54,00"), su signo ("+150") o su formato ("x1", "100°").
    /// </summary>
    private static string[] Numbers(string text)
        => text.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries)
            .Where(cell => cell.Any(char.IsDigit))
            .ToArray();

    /// <summary>
    /// Texto de una medicion en una sola linea, para que el salto de linea no
    /// corte el campo en el informe del autotest.
    /// </summary>
    private static string Flatten(string text) => text.Replace("\n", " / ");

    /// <summary>
    /// Etiqueta de una frase de la tabla: el texto hasta el primer hueco. Sirve
    /// para buscar la linea medida por su arranque sin escribir la etiqueta a
    /// mano, que es lo que ata la busqueda a la clave que el HUD usa de verdad.
    /// </summary>
    private static string TableLabel(string key)
    {
        string text = Localization.Get(key);
        int hole = text.IndexOf('{');
        return hole < 0 ? text : text[..hole];
    }

    /// <summary>
    /// Primera linea del texto que empieza con la etiqueta dada, o null si no
    /// esta. Se busca por etiqueta y no por contenido porque varias lineas
    /// comparten palabras ("empuje" aparece en la etapa y en la maniobra).
    /// </summary>
    private static string? TaggedLine(string text, string label)
        => text.Split('\n').FirstOrDefault(line => line.StartsWith(label, System.StringComparison.Ordinal));

    /// <summary>
    /// Nombre de mas de doscientos caracteres para medir el tope del HUD. No es
    /// una cadena de relleno: imita lo que puede traer el sistema solar propio
    /// (un DisplayName escrito por el jugador) o el nombre de una nave, y lleva
    /// palabras y espacios como un nombre real para que el ancho medido sea el
    /// de un texto que se puede leer y no el de una sola letra repetida.
    /// </summary>
    private static string LongName(string prefix)
        => $"{prefix} " + string.Concat(Enumerable.Repeat("de investigacion orbital ", 8)).Trim();

    /// <summary>
    /// Comprueba la forma de la linea de descenso: la caida actual con su unidad
    /// y la terminal nombrada como tal, tambien con su unidad. Antes decia
    /// "38/52 m/s", dos numeros con una sola unidad y sin decir cual era cual.
    /// </summary>
    private static bool DescentLineNamed(string text)
    {
        string[] cells = (TaggedLine(text, HudDescentLine) ?? string.Empty).Split("   ");
        if (cells.Length != 3)
        {
            return false;
        }

        // El estado es el que ya usaba el HUD y no cambia con esta redaccion:
        // sigue siendo el que compara la caida contra la terminal.
        bool knownState = cells[2] is "frenando" or "casi terminal"
            or "superando la terminal" or "ascendiendo";

        return cells[0].StartsWith("Descenso: ", System.StringComparison.Ordinal)
               && cells[0].EndsWith(" m/s", System.StringComparison.Ordinal)
               && cells[1].StartsWith("terminal ", System.StringComparison.Ordinal)
               && cells[1].EndsWith(" m/s", System.StringComparison.Ordinal)
               && knownState;
    }

    /// <summary>
    /// Comprueba la linea de etapa: el empuje en toneladas-fuerza (tf, no t, que
    /// en el resto del HUD es masa), nombrado como el maximo de la etapa, y la
    /// relacion empuje-peso que se calcula con ese mismo empuje maximo. La sigla
    /// TWR no se muestra: es la que obligaba a leer el codigo.
    /// </summary>
    private static bool StageLineNamed(string text)
    {
        string line = TaggedLine(text, "Etapa ") ?? string.Empty;
        string[] cells = line.Split("   ");
        if (cells.Length != 3)
        {
            return false;
        }

        return cells[1].StartsWith("empuje max ", System.StringComparison.Ordinal)
               && cells[1].EndsWith(" tf", System.StringComparison.Ordinal)
               && cells[2].StartsWith("empuje/peso ", System.StringComparison.Ordinal)
               && !line.Contains("TWR", System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Comprueba la linea de modo: el multiplicador de tiempo sin el parentesis
    /// que repetia, con otro vocabulario y con acento, si la nave estaba en
    /// fisica o en rieles. El modo ya lo dice la primera palabra de la linea.
    /// </summary>
    private static bool ModeLineNamed(string text)
    {
        string line = TaggedLine(text, "Modo ") ?? string.Empty;
        string[] cells = line.Split("   ");

        // La palabra de modo no cambia: sigue siendo vuelo, rieles, apoyada,
        // amerizada o destruida. Lo que se va es el parentesis que la repetia.
        return cells.Length >= 2
               && cells[0].StartsWith("Modo ", System.StringComparison.Ordinal)
               && cells[0].Length > "Modo ".Length
               && cells[1].StartsWith("tiempo x", System.StringComparison.Ordinal)
               && !line.Contains('(');
    }

    /// <summary>
    /// Comprueba una linea de sistema (ruedas, globo) por su etiqueta y la
    /// unidad con la que cierra el valor: la bateria se informaba como un caudal
    /// y el globo en segundos sin decir de que.
    /// </summary>
    private static bool SystemsLineNamed(string text, string label, string unit)
    {
        string[] cells = (TaggedLine(text, label) ?? string.Empty).Split("   ");
        return cells.Length == 2
               && cells[0].Length > label.Length
               && cells[0].EndsWith(unit, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Indica si el texto trae alguna letra acentuada. El HUD se escribe sin
    /// acentos y el grado si esta permitido: las etiquetas se dibujan sobre el
    /// vuelo y el resto de la telemetria ya usa ese formato.
    /// </summary>
    private static bool HasAccentedLetter(string text)
    {
        foreach (char letter in text.Replace("Carga térmica ", "Carga termica ", System.StringComparison.Ordinal))
        {
            if (letter >= '\u00C0' && letter <= '\u024F' && letter != '\u00D7' && letter != '\u00F7')
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tolerancia de la celda de velocidad del HUD: la celda redondea a dos
    /// decimales, asi que la diferencia con la velocidad medida no puede pasar
    /// de medio centesimo.
    /// </summary>
    private const double SpeedCellTolerance = 0.005;

    /// <summary>
    /// Lee el numero de una celda de velocidad con la forma "texto X m/s" y lo
    /// devuelve como <see cref="double"/>. El numero sale del texto que ve el
    /// jugador, con el separador decimal de la cultura del juego, y no de un
    /// formateo hecho por la prueba: si el HUD publicara otra velocidad, el
    /// valor leido cambia y la comparacion contra el vuelo lo delata.
    /// </summary>
    private static bool TryReadSpeedCell(string cell, out double value)
    {
        const string unit = " m/s";
        value = double.NaN;

        if (!cell.EndsWith(unit, System.StringComparison.Ordinal))
        {
            return false;
        }

        string body = cell[..^unit.Length];
        int split = body.LastIndexOf(' ');

        if (split < 0 || split == body.Length - 1)
        {
            return false;
        }

        string number = body[(split + 1)..].Replace(',', '.');

        return double.TryParse(
            number,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }

    /// <summary>
    /// Terminal que el vuelo usa en el instante medido: la misma funcion del
    /// nucleo que aplica el paso de arrastre (<see cref="DragModel.TerminalVelocity"/>)
    /// con los datos del vuelo y el factor efectivo que el propio vuelo publica
    /// (<see cref="FlightSimulator.EffectiveParachuteMultiplier"/>, el del cuerpo
    /// por el del ajuste). La prueba no rearma ese producto: con una copia, un
    /// cambio de formula en el vuelo dejaba la copia y el HUD de acuerdo en el
    /// valor viejo y la escena no podia delatarlo.
    /// </summary>
    private static double FlightTerminal(FlightSimulator sim, Vessel vessel)
    {
        CelestialBody body = sim.CurrentBody;

        return DragModel.TerminalVelocity(
            vessel.TotalMass,
            body.GravityAt(sim.RigidBody.Position).Magnitude,
            sim.AirDensity,
            vessel.DragArea,
            ParachuteRules.EffectiveDeployedArea(sim),
            sim.EffectiveParachuteMultiplier);
    }

    /// <summary>
    /// Lee la terminal de la linea de descenso del HUD, que es la segunda celda
    /// del texto que ve el jugador (`terminal &lt;n&gt; m/s`).
    /// </summary>
    private static bool TryReadDescentTerminal(string text, out double terminal)
    {
        string[] cells = (TaggedLine(text, HudDescentLine) ?? string.Empty).Split("   ");

        terminal = double.NaN;
        return cells.Length == 3 && TryReadSpeedCell(cells[1], out terminal);
    }

    /// <summary>
    /// Pixels redondeados hacia arriba para informar mediciones: el texto se
    /// mide en fracciones y el numero que se lee tiene que ser el ancho que
    /// ocupa, no uno que parezca entrar por redondeo.
    /// </summary>
    internal static int Measure(double pixels)
        => (int)System.Math.Ceiling(pixels);

    /// <summary>
    /// Cuenta, en una captura del vuelo, los pixeles del color de la nave dentro
    /// de una caja centrada. El renderizador de vuelo pinta la nave con un blanco
    /// casi puro y la dibuja en el centro exacto del area de dibujo
    /// (<see cref="WorldRenderer"/>, `center = size * 0.5`), asi que contar en esa
    /// caja es medir si la nave queda a la vista o debajo de algo opaco. El umbral
    /// es el del blanco: el cielo, el suelo y el terreno que hay detras quedan muy
    /// por debajo.
    ///
    /// La banda de telemetria se resta del conteo (item 650). Es un
    /// <see cref="CanvasLayer"/> opaco por encima del mundo (<c>Hud</c>): lo que
    /// caiga debajo de su rectangulo no se ve, asi que sus pixeles no cuentan como
    /// nave. Se mide en el lienzo del HUD y se pasa a pixeles de la captura con el
    /// cociente de tamanos -1 en la ventana de la puerta-. Si la banda llegara al
    /// centro, la nave quedaria fuera del conteo y el numero daria 0: el criterio
    /// `nave_px > 0` sigue mordiendo (item 612).
    ///
    /// Solo la usa la medicion en ventana del item 612: en `--headless` no hay
    /// framebuffer que leer.
    /// </summary>
    private static int CountShipPixels(Image shot, int half, Rect2 band, Vector2 canvas)
    {
        const float ShipWhite = 0.75f;

        int centerX = shot.GetWidth() / 2;
        int centerY = shot.GetHeight() / 2;
        int count = 0;

        float scaleX = canvas.X > 0.0f ? shot.GetWidth() / canvas.X : 1.0f;
        float scaleY = canvas.Y > 0.0f ? shot.GetHeight() / canvas.Y : 1.0f;
        Rect2 bandShot = new(
            new Vector2(band.Position.X * scaleX, band.Position.Y * scaleY),
            new Vector2(band.Size.X * scaleX, band.Size.Y * scaleY));

        for (int y = centerY - half; y <= centerY + half; y++)
        {
            if (y < 0 || y >= shot.GetHeight())
            {
                continue;
            }

            for (int x = centerX - half; x <= centerX + half; x++)
            {
                if (x < 0 || x >= shot.GetWidth())
                {
                    continue;
                }

                if (bandShot.HasPoint(new Vector2(x + 0.5f, y + 0.5f)))
                {
                    continue;
                }

                Color pixel = shot.GetPixel(x, y);
                if (pixel.R >= ShipWhite && pixel.G >= ShipWhite && pixel.B >= ShipWhite)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Efecto que el rol de una tecla fija tiene que llamar, con la tecla que le
    /// toca. Es la expectativa contra la que la escena mide el manejador de
    /// <see cref="Main.FixedHandlerFor"/>; el nombre del rol sale de
    /// <see cref="Main.FixedKeyRole"/> y el de la tecla de
    /// <see cref="KeyBindings.Fixed"/>, no de una copia.
    /// </summary>
    private static string FixedKeyEffect(string roleName, string keyName)
        => roleName switch
        {
            nameof(Main.FixedKeyRole.Ascent) => "ascent",
            nameof(Main.FixedKeyRole.Map) or nameof(Main.FixedKeyRole.SystemView) => $"view:{keyName}",
            nameof(Main.FixedKeyRole.Audio) => $"audio:{keyName}",
            nameof(Main.FixedKeyRole.OrbitJump) => "orbit",
            nameof(Main.FixedKeyRole.SurfaceJump) => "surface",
            _ => string.Empty,
        };

    /// <summary>
    /// Sumidero de la prueba de cableado: anota el efecto que llamo el manejador
    /// y con que tecla, sin escena de vuelo. Es lo que permite medir el par rol a
    /// efecto de <c>Main.FixedDispatch</c> desde la escena del HUD: la tabla
    /// despacha contra <see cref="IFixedKeySink"/>, asi que el rol que llama al
    /// efecto equivocado -el de la vista cuando le tocaba el del audio- se ve en
    /// la anotacion.
    /// </summary>
    private sealed class FixedKeyProbe : IFixedKeySink
    {
        /// <summary>Efectos llamados desde la ultima limpieza, en orden.</summary>
        public List<string> Calls { get; } = new();

        /// <inheritdoc/>
        public void ToggleAscent() => Calls.Add("ascent");

        /// <inheritdoc/>
        public void ToggleView(Key keycode) => Calls.Add($"view:{keycode}");

        /// <inheritdoc/>
        public void ToggleAudio(Key keycode) => Calls.Add($"audio:{keycode}");

        /// <inheritdoc/>
        public void JumpToOrbit() => Calls.Add("orbit");

        /// <inheritdoc/>
        public void JumpToSurface() => Calls.Add("surface");
    }
}
