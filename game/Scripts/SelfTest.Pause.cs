using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Claves del menu de pausa, en el orden en que el panel las muestra: el
    /// titulo y despues los seis botones.
    /// </summary>
    private static readonly string[] PauseKeys =
    {
        "pause.title",
        "pause.resume",
        "pause.save",
        "pause.load",
        "pause.archives",
        "pause.repeat_tutorial",
        "pause.sandbox",
        "pause.editor",
        "pause.menu",
    };

    /// <summary>
    /// Separacion, en pixeles, con la que el caso forzado pega una columna a cada
    /// borde del lienzo. No es el piso compartido de las familias
    /// (<c>HubRequiredMargin</c>): es la geometria del caso que ese piso tiene que
    /// rechazar. Se mide aparte porque el panel real de hoy deja 131 px y con solo
    /// mirarlo no se distingue un piso exigido de un margen impreso (item 564).
    /// </summary>
    private const float EdgeProbeGap = 4f;

    /// <summary>
    /// Menu de pausa instanciado en escena (item 347).
    ///
    /// Hasta esta unidad ninguna escena lo instanciaba: <c>--menu-test</c> arma
    /// el menu principal y se va, asi que el cableado de las siete etiquetas a
    /// <see cref="Localization"/> se sostenia leyendo la fuente. Una etiqueta
    /// vuelta a escribir a mano en <see cref="PauseMenu"/> pasaba sin que nada
    /// se pusiera rojo.
    ///
    /// Aca el menu se crea, se abre con la tecla de pausa y se leen las
    /// etiquetas de los nodos que el jugador ve, no de una lista armada al
    /// lado: una lista paralela puede coincidir con la tabla aunque el panel
    /// muestre otra cosa.
    ///
    /// Dos idiomas y no uno: comparar solo contra la tabla en espanol no
    /// distingue una etiqueta cableada de un literal que copie el texto de la
    /// tabla, porque los dos miden igual. Con la tabla en ingles, el literal en
    /// espanol se ve en el acto.
    ///
    /// La escena de vuelo completa no se instancia aca: su <c>AudioSystem</c>
    /// arranca el sonido del motor en bucle, y en headless ese playback queda
    /// sin mezclar y el motor lo informa como fuga de recursos al salir, que la
    /// puerta de <c>tools/verify.ps1</c> cuenta como fallo. El menu no depende
    /// de esa escena para nada: sus etiquetas y la tecla viven en el.
    /// </summary>
    private static int RunPauseTest()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        // Cuelga de la escena que corre el autotest y no de la raiz: mientras
        // arranca la escena, la raiz todavia esta armando sus hijos y rechaza
        // cualquier alta (mismo motivo que en la prueba del HUD).
        Node parent = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);

        var menu = new PauseMenu();
        parent.AddChild(menu);

        // 1. Cerrado al arrancar: la pausa no aparece sin que el jugador la
        //    pida. Cerrado, la linea de estado esta vacia y no entra en la
        //    lista de textos.
        bool startsClosed = !menu.IsOpen;

        // 2. Las siete etiquetas, leidas de los nodos y comparadas con la tabla.
        //    Las dos filas con tecla no se comparan contra la tabla cruda: la
        //    tabla lleva el hueco `{0}` y la tecla la pone la accion del mapa,
        //    asi que la expectativa se arma con las mismas dos fuentes.
        string[] expected = PauseKeys.Select(PauseText).ToArray();
        List<string> shown = TextsOf(menu.PanelRoot);
        bool labelsOk = shown.SequenceEqual(expected);

        // Una entrada que falta o que se renombro en la tabla no deja un hueco:
        // Localization.Get devuelve la clave, y la clave en pantalla es el
        // sintoma. Se afirma aparte para que el rojo diga cual es el problema:
        // sin esto, la comparacion de arriba sigue en verde porque el menu y la
        // expectativa muestran la misma clave.
        string[] leaked = shown
            .Where(text => text.StartsWith("pause.", System.StringComparison.Ordinal))
            .ToArray();
        bool noKeyLeaked = leaked.Length == 0;

        // 3. La tecla de pausa alterna: abre, cierra, abre y cierra otra vez.
        //    La segunda pausa es la que puede colgar la escena si abrir arma el
        //    panel cada vez, asi que se cuentan los paneles que cuelgan del
        //    menu antes y despues: pausar no puede acumular interfaz.
        int panelsBefore = menu.GetChildCount();

        bool escOpens = menu.ToggleOnKey(Key.Escape) && menu.IsOpen;
        bool escCloses = menu.ToggleOnKey(Key.Escape) && !menu.IsOpen;
        bool escReopens = menu.ToggleOnKey(Key.Escape) && menu.IsOpen;
        bool escClosesAgain = menu.ToggleOnKey(Key.Escape) && !menu.IsOpen;
        bool singlePanel = menu.GetChildCount() == panelsBefore;

        // Una tecla ajena no lo alterna ni la consume: la tecla de pausa es
        // `Esc` y no cualquiera.
        bool otherKeyIgnored = !menu.ToggleOnKey(Key.T) && !menu.IsOpen;

        // 4. Abrir y cerrar dos veces seguidas no duplica el panel.
        int beforeDouble = menu.GetChildCount();
        menu.Open();
        menu.Open("dos veces");
        bool openedTwice = menu.IsOpen && menu.GetChildCount() == beforeDouble;
        menu.Close();
        menu.Close();
        bool closedTwice = !menu.IsOpen && menu.GetChildCount() == beforeDouble;

        // 5. La tabla en ingles sobre un menu nuevo: un literal en espanol
        //    cableado en PauseMenu no coincide con la tabla inglesa.
        Language previous = Localization.Current;
        string[] english = System.Array.Empty<string>();
        bool englishOk = false;
        PauseMenu? fresh = null;

        try
        {
            Localization.SetLanguage(Language.English);

            fresh = new PauseMenu();
            parent.AddChild(fresh);

            english = TextsOf(fresh.PanelRoot).ToArray();
            englishOk = english.SequenceEqual(PauseKeys.Select(PauseText).ToArray());
        }
        finally
        {
            Localization.SetLanguage(previous);
        }

        // 6. La tecla de guardar y cargar sale de la accion del mapa, no de un
        //    literal dentro de la frase: se reasignan Save y Load y el boton
        //    tiene que mostrar la tecla nueva con el mismo texto de la tabla.
        //    Antes la tecla vivia escrita dentro de `pause.save`/`pause.load`,
        //    asi que reasignar dejaba el menu mintiendo.
        string[] remappedTexts = System.Array.Empty<string>();
        bool remapBound = false;
        bool saveFollowsMap = false;
        bool loadFollowsMap = false;

        try
        {
            // El autotest entra por la misma puerta que el jugador y recibe el
            // motivo: un alta que devuelva falso sin decir por que no puede
            // quedar como un remapeo que no ocurrio.
            bool saveBound = KeyMap.TryBind(KeyAction.Save, Key.Z, out KeyRefusal saveRefusal);
            bool loadBound = KeyMap.TryBind(KeyAction.Load, Key.F8, out KeyRefusal loadRefusal);

            remapBound = saveBound && loadBound
                         && saveRefusal == KeyRefusal.None
                         && loadRefusal == KeyRefusal.None;

            var remapped = new PauseMenu();
            parent.AddChild(remapped);
            remappedTexts = TextsOf(remapped.PanelRoot).ToArray();

            saveFollowsMap = remappedTexts.Length == PauseKeys.Length
                             && remappedTexts[2] == string.Format(
                                 Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save))
                             && remappedTexts[2].EndsWith(
                                 $"({KeyMap.Label(KeyAction.Save)})", System.StringComparison.Ordinal);
            loadFollowsMap = remappedTexts.Length == PauseKeys.Length
                             && remappedTexts[3] == string.Format(
                                 Localization.Get("pause.load"), KeyMap.Label(KeyAction.Load))
                             && remappedTexts[3].EndsWith(
                                 $"({KeyMap.Label(KeyAction.Load)})", System.StringComparison.Ordinal);

            remapped.Free();
        }
        finally
        {
            KeyMap.Reset(KeyAction.Save);
            KeyMap.Reset(KeyAction.Load);
        }

        // Geometria: el panel ocupa el lienzo entero, asi que se mide la columna
        // que apila titulo, botones y aviso. Antes el menu no imprimia medidas y
        // uno que creciera fuera del lienzo pasaba en verde.
        //
        // El margen tampoco alcanza con imprimirlo (item 564): el caso forzado
        // pega una columna a cuatro pixeles de cada borde y la mide con el mismo
        // criterio que el panel real, el de <see cref="ColumnFits"/>, que ya exige
        // el piso compartido. Ese caso tiene que ser rechazado: sin esa demanda, el
        // panel real de hoy (131 px) deja verde a un criterio sin piso.
        Vector2 viewport = menu.GetViewport().GetVisibleRect().Size;
        Rect2 columnRect = OccupiedRect(menu.PanelColumn);
        Rect2 edgeRect = EdgeColumn(viewport);
        int columnMargin = SmallestMargin(columnRect, viewport);
        int edgeMargin = SmallestMargin(edgeRect, viewport);
        bool fits = ColumnFits(columnRect, viewport);
        bool edgeFits = ColumnFits(edgeRect, viewport);
        bool rejectedEdge = !edgeFits;

        bool ok = startsClosed && labelsOk && noKeyLeaked && escOpens && escCloses
                  && escReopens && escClosesAgain && singlePanel && otherKeyIgnored
                  && openedTwice && closedTwice && englishOk && fits && rejectedEdge
                  && remapBound && saveFollowsMap && loadFollowsMap;

        GD.Print($"PAUSATEST inicio_cerrado={startsClosed} etiquetas={shown.Count} " +
                 $"tabla_es={labelsOk} claves_filtradas={leaked.Length} " +
                 $"esc_abre={escOpens} esc_cierra={escCloses} esc_reabre={escReopens} " +
                 $"esc_cierra_dos={escClosesAgain} panel_unico={singlePanel} " +
                 $"otra_tecla={otherKeyIgnored} abrir_dos={openedTwice} " +
                 $"cerrar_dos={closedTwice} tabla_en={englishOk} " +
                 $"remapeo={remapBound} tecla_mapa={saveFollowsMap && loadFollowsMap}");
        GD.Print($"PAUSATEST medida ancho={Measure(columnRect.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(columnRect.Size.Y)}/{Measure(viewport.Y)} " +
                 $"margen={columnMargin} entra={fits} ok={ok}");
        GD.Print($"PAUSATEST forzado ancho={Measure(edgeRect.Size.X)}/{Measure(viewport.X)} " +
                 $"alto={Measure(edgeRect.Size.Y)}/{Measure(viewport.Y)} " +
                 $"margen={edgeMargin} entra={edgeFits} ok={ok}");
        GD.Print($"PAUSATEST es=\"{string.Join(" | ", shown)}\"");
        GD.Print($"PAUSATEST esperado_es=\"{string.Join(" | ", expected)}\"");
        GD.Print($"PAUSATEST en=\"{string.Join(" | ", english)}\"");
        GD.Print($"PAUSATEST tecla_mapa_es=\"{string.Join(" | ", remappedTexts)}\"");
        GD.Print($"PAUSATEST filtradas=\"{string.Join(" | ", leaked)}\"");

        bool sandboxOk = RunSandboxPanelCase(parent, menu, viewport);

        // El caso de arriba mide la pantalla. Este mide el tramo que sigue, que
        // es donde vive el truco: señal del menu -> `OpenSandbox` -> casilla ->
        // `ApplySandbox` -> vuelo, y el boton de relleno -> `RefillTanks`
        // (item 560).
        bool sandboxFlightOk = RunSandboxScreenCase(parent, menu);

        // Una sola condicion de cierre, y es la misma para el texto y para el
        // codigo de salida. Antes habia dos: la linea miraba `sandboxOk` y el
        // `return` miraba solo `ok`, asi que un caso de sandbox roto imprimia
        // `PAUSATEST FALLIDO` y la escena salia con 0 —que es lo unico que lee
        // la puerta de `tools/verify.ps1`— (item 557). Tampoco se imprime un
        // veredicto antes de correr el ultimo caso: un `PAUSATEST OK` parcial
        // era la senal de que el cierre todavia no miraba todo.
        bool passed = ok && sandboxOk && sandboxFlightOk;

        GD.Print(passed ? "PAUSATEST OK" : "PAUSATEST FALLIDO");

        fresh?.Free();
        menu.Free();

        return passed ? 0 : 1;
    }

    /// <summary>
    /// Criterio de la columna de un panel de la familia de la pausa: entra en el
    /// lienzo y deja libre al menos <see cref="HubRequiredMargin"/>, el piso que
    /// comparten las pantallas medidas.
    ///
    /// El piso se toma de la constante y no se escribe de nuevo: dos ochos sueltos
    /// se separan en cuanto una familia sube el suyo, y la que quedo atras sigue
    /// midiendo como si nada. Una sola copia del criterio, entonces, para el panel
    /// real y para el caso forzado, y la misma para el menu y para los trucos.
    /// </summary>
    private static bool ColumnFits(Rect2 column, Vector2 viewport)
        => InsideScreen(column, viewport)
           && SmallestMargin(column, viewport) >= HubRequiredMargin;

    /// <summary>
    /// Columna de prueba pegada a <see cref="EdgeProbeGap"/> pixeles de cada borde
    /// del lienzo: la geometria que <see cref="ColumnFits"/> tiene que rechazar.
    ///
    /// Existe porque el panel real de hoy deja 131 px de margen: medido solo a el,
    /// exigir el piso y no exigirlo dan la misma linea, asi que el caso no se pondria
    /// rojo si alguien quita la exigencia (item 564).
    /// </summary>
    private static Rect2 EdgeColumn(Vector2 viewport)
        => new(
            new Vector2(EdgeProbeGap, EdgeProbeGap),
            viewport - new Vector2(EdgeProbeGap * 2f, EdgeProbeGap * 2f));

    /// <summary>
    /// Textos que la pantalla de trucos muestra, en el orden del arbol: titulo,
    /// ayuda, las cinco casillas, el relleno y volver. Sale de la tabla con las
    /// mismas claves que pide <see cref="SandboxPanel"/>.
    /// </summary>
    private static string[] ExpectedSandboxTexts()
        => new[] { "sandbox.title", "sandbox.hint" }
            .Concat(SandboxFlags.All.Select(flag => flag.Key))
            .Concat(new[] { "sandbox.refill", "sandbox.back" })
            .Select(Localization.Get)
            .ToArray();

    /// <summary>
    /// Cableado pantalla -> vuelo del sandbox (item 560).
    ///
    /// El caso <see cref="RunSandboxPanelCase"/> mide la pantalla: casillas,
    /// textos, margen. Este mide el tramo que sigue, que es donde vive el
    /// truco, y lo mide en el vuelo y no en el panel:
    ///
    /// 1. La señal del menu de pausa abre la pantalla con las casillas de la
    ///    partida (y cierra el menu).
    /// 2. La casilla toca el simulador: con `Sin gravedad` encendida la nave
    ///    deja de ganar velocidad en caida libre, y apagarla la recupera.
    /// 3. El boton de relleno llena el tanque de la nave activa y lo avisa en la
    ///    pantalla y en el HUD.
    ///
    /// Se arma un <see cref="Main"/> fuera del arbol, como
    /// <c>CheckSceneFieldsReachArguments</c>: no corre `_Ready`, asi que no lee
    /// ni escribe la partida del jugador y no arranca el audio. Las conexiones
    /// no las hace la prueba: las hace <see cref="Main.InstallSandboxScreen"/>,
    /// que es el tramo que corre la escena. Si el cableado deja de llamar a
    /// `ApplySandbox` o a `RefillTanks`, esta linea se pone roja aunque el panel
    /// siga mostrando lo mismo.
    /// </summary>
    private static bool RunSandboxScreenCase(Node parent, PauseMenu menu)
    {
        Main? scene = null;
        SandboxPanel? panel = null;
        Hud? hud = null;

        try
        {
            SolarSystem system = DefaultSolarSystem.Create();
            CelestialBody earth = system.Require("Earth");
            Vessel vessel = DemoRocket.Build();

            // Cien kilometros sobre la superficie de la Tierra (la atmosfera
            // llega a treinta) y desde el reposo: la unica fuerza del paso es la
            // gravedad, asi que la casilla se mide en el vuelo y no en una
            // bandera del panel.
            var sim = new FlightSimulator(
                system,
                vessel,
                earth,
                new OrbitalState(0, Vec2d.FromAngle(0.0, earth.Radius + 100_000.0), Vec2d.Zero));

            var fleet = new VesselFleet(system);
            fleet.Adopt(sim);

            // La partida arranca con otra casilla encendida: abrir la pantalla
            // tiene que mostrar el mundo y no el estado de fabrica del panel, y
            // la casilla que se toque tiene que viajar junto con la otra.
            var world = WorldSettings.Default with
            {
                Sandbox = new SandboxOptions(NoAtmosphericDrag: true),
            };

            panel = new SandboxPanel();
            parent.AddChild(panel);

            hud = new Hud { Sim = sim, Vessel = vessel };
            parent.AddChild(hud);

            scene = new Main();
            scene.InstallSettingsSources(world, fleet, sim, income: null);
            scene.InstallSandboxScreen(panel, menu, hud);

            // 1. El boton del menu abre la pantalla con las casillas de la
            //    partida y cierra el menu de pausa.
            menu.Open();
            Button? sandboxButton = FindButton(menu.PanelRoot, Localization.Get("pause.sandbox"));
            sandboxButton?.EmitSignal(Button.SignalName.Pressed);

            bool opens = sandboxButton is not null && panel.IsOpen && !menu.IsOpen;
            bool showsWorld = panel.Current == world.Sandbox;

            // 2. La casilla llega al vuelo. Se mide la velocidad que la nave gana
            //    al caer: sin la casilla es la del peso del cuerpo; con `Sin
            //    gravedad` encendida es cero. El estado se resetea en cada
            //    medicion para que la segunda no herede la caida de la primera.
            double falling = SpeedGainedInFall(sim);
            CheckButton gravity = FindCheckButtons(panel.PanelRoot)
                .Single(box => box.Name == "NoGravity");
            gravity.ButtonPressed = true;

            bool inSimulator = sim.Sandbox == new SandboxOptions(NoGravity: true, NoAtmosphericDrag: true);
            double held = SpeedGainedInFall(sim);

            // Apagarla devuelve la gravedad: la casilla manda en los dos
            // sentidos y no solo al abrir la pantalla.
            gravity.ButtonPressed = false;
            double again = SpeedGainedInFall(sim);

            bool reachesFlight = falling > 1.0 && held < 1e-6;
            bool bothWays = again > 1.0;
            bool wholeState = sim.Sandbox == new SandboxOptions(NoAtmosphericDrag: true);

            // 3. El boton de relleno llena los tanques de la nave activa. Se
            //    vacia medio tanque antes: con todo lleno el recuento seria cero
            //    por la otra razon y el caso no probaria nada.
            PartInstance? tank = vessel.Parts.FirstOrDefault(part =>
                part.Attached && part.Definition.ResourceCapacity(ResourceId.Fuel) > 0.0);
            double capacity = tank?.Definition.ResourceCapacity(ResourceId.Fuel) ?? 0.0;

            if (tank is not null)
            {
                tank.SetAmount(ResourceId.Fuel, capacity * 0.5);
            }

            int expectedTanks = vessel.Parts.Count(part =>
                part.Attached
                && part.Definition.ResourceCapacity(ResourceId.Fuel) > 0.0
                && part.Amount(ResourceId.Fuel) < part.Definition.ResourceCapacity(ResourceId.Fuel));

            Button? refillButton = FindButton(panel.PanelRoot, Localization.Get("sandbox.refill"));
            refillButton?.EmitSignal(Button.SignalName.Pressed);

            string refillNotice = string.Format(Localization.Get("sandbox.refilled"), expectedTanks);
            bool refilled = tank is not null && refillButton is not null && expectedTanks > 0
                            && tank.Amount(ResourceId.Fuel) >= capacity - 1e-9;
            bool announced = hud.MessageText == refillNotice
                             && TextsOf(panel.PanelRoot).Contains(refillNotice);

            bool ok = opens && showsWorld && inSimulator && reachesFlight && bothWays && wholeState
                      && refilled && announced;

            GD.Print($"PAUSATEST 9 sandbox_vuelo abre={opens} partida={showsWorld} " +
                     $"sim={inSimulator} caida={falling:0.000}/{held:0.000000}/{again:0.000} m/s " +
                     $"entera={wholeState} tanques={expectedTanks} lleno={refilled} " +
                     $"aviso={announced} ok={ok}");
            GD.Print($"PAUSATEST 9 aviso=\"{hud.MessageText}\" esperado=\"{refillNotice}\"");

            return ok;
        }
        finally
        {
            // Los nodos entraron al arbol: se liberan aca y no en el cuadro
            // siguiente, que es lo que mide la fuga de recursos de la escena.
            panel?.Free();
            hud?.Free();
            scene?.Free();
        }
    }

    /// <summary>
    /// Velocidad que la nave gana en medio segundo de caida libre desde el
    /// reposo, en el estado en que la dejo la medicion anterior. Es la gravedad
    /// del paso medida como respuesta del vuelo: con `Sin gravedad` encendida
    /// el vector es cero y la nave conserva la velocidad que tenia, por eso cada
    /// medicion parte de velocidad nula.
    /// </summary>
    private static double SpeedGainedInFall(FlightSimulator sim)
    {
        const double step = 0.05;
        const int frames = 10;

        sim.RigidBody.Velocity = Vec2d.Zero;

        for (int i = 0; i < frames; i++)
        {
            sim.Advance(step);
        }

        return sim.RigidBody.Velocity.Magnitude;
    }

    /// <summary>Boton visible con ese texto, o nulo si el menu no lo tiene.</summary>
    private static Button? FindButton(Node root, string text)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is Button button && button.Text == text)
            {
                return button;
            }

            Button? found = FindButton(child, text);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Casillas de la pantalla, en el orden del arbol.</summary>
    private static List<CheckButton> FindCheckButtons(Node root)
    {
        var boxes = new List<CheckButton>();

        foreach (Node child in root.GetChildren())
        {
            if (child is CheckButton box)
            {
                boxes.Add(box);
            }

            boxes.AddRange(FindCheckButtons(child));
        }

        return boxes;
    }

    /// <summary>
    /// Pantalla de trucos (item 536): el boton del menu de pausa la abre, tiene
    /// las cinco casillas, cada casilla escribe el estado de la partida al
    /// tocarla, el indicador del HUD nombra exactamente las encendidas y `Esc`
    /// la cierra.
    ///
    /// Se leen los nodos de verdad y las etiquetas de la tabla en los dos
    /// idiomas, igual que el menu de pausa: un literal en castellano dentro del
    /// panel se ve en el acto con la tabla en ingles, y una casilla de mas o de
    /// menos cambia el conteo.
    /// </summary>
    private static bool RunSandboxPanelCase(Node parent, PauseMenu menu, Vector2 viewport)
    {
        var panel = new SandboxPanel();
        parent.AddChild(panel);

        // 1. El boton del menu avisa: es el cableado que la escena usa para
        //    abrirla, y hasta el item 536 el menu no tenia esa fila.
        bool requested = false;
        menu.SandboxRequested += () => requested = true;

        Button? sandboxButton = FindButton(menu.PanelRoot, Localization.Get("pause.sandbox"));
        sandboxButton?.EmitSignal(Button.SignalName.Pressed);

        bool buttonOk = requested && sandboxButton is not null;

        // 2. Abierta con una casilla encendida: cinco casillas, la tabla en
        //    castellano y el estado de la partida reflejado.
        panel.Open(new SandboxOptions(InfiniteFuel: true));

        List<CheckButton> boxes = FindCheckButtons(panel.PanelRoot);
        bool fiveBoxes = boxes.Count == SandboxFlags.All.Length && boxes.Count == 5;
        bool stateShown = panel.Current == new SandboxOptions(InfiniteFuel: true);

        string[] expectedTexts = ExpectedSandboxTexts();
        List<string> shownTexts = TextsOf(panel.PanelRoot);
        bool labelsOk = shownTexts.SequenceEqual(expectedTexts);

        // 3. Tocar dos casillas escribe el estado: el panel avisa lo que el
        //    jugador dejo encendido, y el indicador del HUD nombra esas dos y
        //    solo esas dos.
        SandboxOptions announced = SandboxOptions.None;
        panel.Changed += options => announced = options;

        boxes.Single(box => box.Name == "NoGravity").ButtonPressed = true;

        bool changedOk = announced == new SandboxOptions(InfiniteFuel: true, NoGravity: true);
        string indicator = SandboxFlags.ActiveNames(panel.Current);
        bool indicatorOk = indicator == string.Join(
            ", ",
            new[] { Localization.Get("sandbox.infiniteFuel"), Localization.Get("sandbox.noGravity") });

        // Apagar una tambien avisa: el estado publicado es el de la pantalla.
        boxes.Single(box => box.Name == "InfiniteFuel").ButtonPressed = false;
        bool offOk = announced == new SandboxOptions(NoGravity: true);

        // 4. `Esc` la cierra y la tecla es la de la pausa, no cualquiera.
        bool otherKey = !panel.ToggleOnKey(Key.T, panel.Current);
        bool escCloses = panel.ToggleOnKey(Key.Escape, panel.Current) && !panel.IsOpen;

        // 5. Geometria: la columna que apila casillas y botones tiene que entrar
        //    en el lienzo y dejar el mismo piso libre que las otras pantallas
        //    medidas. Antes (item 558) el margen solo se imprimia: una columna
        //    pegada al borde dejaba `margen=4 entra=True` y el caso salia
        //    verde. El 8 no se escribe de nuevo aca: `HubRequiredMargin` ya es
        //    el piso compartido de las familias, y el criterio vive en
        //    <see cref="ColumnFits"/> para que este caso y el del menu midan
        //    igual (item 564).
        Rect2 columnRect = OccupiedRect(panel.PanelColumn);
        int columnMargin = SmallestMargin(columnRect, viewport);
        bool fits = ColumnFits(columnRect, viewport);

        // 6. La tabla en ingles sobre un panel nuevo: una etiqueta escrita a
        //    mano en castellano no coincide con la tabla inglesa.
        Language previous = Localization.Current;
        List<string> english = new();
        bool englishOk = false;

        try
        {
            Localization.SetLanguage(Language.English);

            var fresh = new SandboxPanel();
            parent.AddChild(fresh);
            fresh.Open(SandboxOptions.None);

            english = TextsOf(fresh.PanelRoot);
            englishOk = english.SequenceEqual(ExpectedSandboxTexts());

            fresh.Free();
        }
        finally
        {
            Localization.SetLanguage(previous);
        }

        bool ok = buttonOk && fiveBoxes && stateShown && labelsOk && changedOk
                  && indicatorOk && offOk && otherKey && escCloses && fits && englishOk;

        GD.Print($"PAUSATEST 8 sandbox boton={buttonOk} casillas={boxes.Count} " +
                 $"estado={stateShown} tabla_es={labelsOk} aviso={changedOk} " +
                 $"indicador=\"{indicator}\" indicador_ok={indicatorOk} apagar={offOk} " +
                 $"otra_tecla={otherKey} esc_cierra={escCloses} tabla_en={englishOk} " +
                 $"alto={Measure(columnRect.Size.Y)}/{Measure(viewport.Y)} margen={columnMargin} " +
                 $"entra={fits} ok={ok}");
        GD.Print($"PAUSATEST 8 es=\"{string.Join(" | ", shownTexts)}\"");
        GD.Print($"PAUSATEST 8 esperado=\"{string.Join(" | ", expectedTexts)}\"");
        GD.Print($"PAUSATEST 8 en=\"{string.Join(" | ", english)}\"");

        return ok;
    }

    /// <summary>
    /// Texto que el menu muestra en una fila, armado con las mismas dos fuentes
    /// que usa <see cref="PauseMenu"/>: la frase de la tabla y, para las dos
    /// filas con tecla, la tecla viva de la accion del mapa.
    ///
    /// `pause.save` y `pause.load` guardan el hueco `{0}` porque `F5` y `F9` se
    /// pueden reasignar; escribir la tecla en la tabla la volveria a congelar.
    /// Las demas filas no llevan tecla y salen crudas.
    /// </summary>
    private static string PauseText(string key) => key switch
    {
        "pause.save" => string.Format(Localization.Get(key), KeyMap.Label(KeyAction.Save)),
        "pause.load" => string.Format(Localization.Get(key), KeyMap.Label(KeyAction.Load)),
        _ => Localization.Get(key),
    };

    /// <summary>
    /// Textos que el jugador ve dentro de un nodo, en el orden del arbol: cada
    /// etiqueta y cada boton con texto.
    ///
    /// Recorre los nodos de verdad y no una lista armada al lado de las
    /// etiquetas: una lista paralela puede coincidir con la tabla aunque el
    /// menu muestre otra cosa.
    /// </summary>
    private static List<string> TextsOf(Node root)
    {
        var texts = new List<string>();

        foreach (Node child in root.GetChildren())
        {
            string text = child switch
            {
                Label label => label.Text,
                Button button => button.Text,
                _ => string.Empty,
            };

            if (!string.IsNullOrWhiteSpace(text))
            {
                texts.Add(text);
            }

            texts.AddRange(TextsOf(child));
        }

        return texts;
    }
}
