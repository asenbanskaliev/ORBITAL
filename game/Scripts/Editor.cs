using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Parts;
using Ors.Core.Text;
using Ors.Core.Tutorials;
using Ors.Core.Persistence;

namespace Ors.Game;

/// <summary>
/// Editor visual de cohetes.
///
/// La nave se construye sobre una rejilla de un metro por celda. Se coloca con
/// clic izquierdo, se borra con clic derecho, se rota con R y se pinta con C,
/// que recorre la paleta de colores propios y vuelve al color del catalogo. La
/// simetria (X) refleja cada pieza respecto de la linea central, que es como se
/// construye un cohete de verdad: por mitades.
///
/// El editor no valida a mano: le pregunta a <see cref="PartStructure"/> si la
/// nave es valida y muestra los motivos. Asi la regla vive en un solo lugar y
/// la comparten el editor, las pruebas y el guardado.
/// </summary>
public partial class Editor : Node2D
{
    private const double PixelsPerUnit = 34.0;
    private const double GridHalfWidth = 6.0;
    private const double GridBottom = -2.0;
    private const double GridTop = 26.0;

    /// <summary>
    /// Lo que la ficha dice cuando la pieza no puede aportar delta-v por si
    /// misma. Es una frase y no un cero: el combustible de un tanque rinde a
    /// traves de un motor, que no es esa pieza, asi que un "0 m/s" se leeria
    /// como "esta pieza no sirve para el vuelo". El texto vive en la tabla
    /// (<c>editor.deltav.none</c>) porque es una frase de la interfaz.
    /// </summary>
    private Vessel _vessel = new("Nave");
    private PartDefinition _selected = null!;
    private ScrollContainer _catalogScroll = null!;
    private int _rotation;
    private bool _symmetry = true;
    private Label _status = null!;

    /// <summary>
    /// Titulo de la paleta. Se guarda para poder volver a escribirlo cuando
    /// cambia el idioma: es la unica etiqueta fija del editor.
    /// </summary>
    private Label _paletteTitle = null!;

    /// <summary>
    /// Caja de la paleta. Se guarda para medirla en el autotest: es el bloque
    /// que ocupa todo el alto izquierdo del editor, y su rectangulo contra el
    /// viewport es lo que dice si la pantalla entra.
    /// </summary>
    private ScrollContainer _paletteScroll = null!;

    private string _notice = string.Empty;
    private bool _launchSaveRefused;
    private bool _palettePurchaseSavePending;

    /// <summary>
    /// Posicion de lienzo que acompaña solo a una tecla sintetica. El teclado
    /// real la deja vacia y conserva la lectura del cursor del sistema.
    /// </summary>
    private Vector2? _syntheticPointer;

    private CareerState _career = new();
    private Tutorial _buildTutorial = BuildTutorial.Create();

    /// <summary>
    /// Indica que el tutorial de construccion ya se marcó como completado en el
    /// progreso. La marca se hace una sola vez por transición.
    /// </summary>
    private bool _buildTutorialRecorded;
    private UpgradeShop _shop = null!;

    /// <summary>
    /// Progreso de desafios leido del disco. El editor no juega desafios: lo
    /// conserva y lo vuelve a escribir junto con la carrera, para que pasar por
    /// aca no borre lo que el vuelo guardo.
    /// </summary>
    private ChallengeProgress _challenges = new();

    // Los archivos se leen y se escriben por estas rutas y no por GameFlow
    // directamente, para que el autotest del editor pueda trabajar sobre una
    // carpeta temporal en lugar de los datos del jugador.
    private string _careerPath = GameFlow.CareerPath;
    private string _upgradePath = GameFlow.UpgradePath;
    private string _challengePath = GameFlow.ChallengePath;

    // El diseno en construccion sigue la misma regla: el autotest guarda y
    // relee en una carpeta temporal y no pisa el ultimo cohete del jugador.
    private string _designPath = GameFlow.DesignPath;

    /// <summary>
    /// Botones de la paleta en el orden en que los ve el jugador. El autotest
    /// los pulsa uno por uno, asi comprueba la paleta real y no una lista
    /// armada aparte desde el catalogo.
    /// </summary>
    private readonly List<Button> _paletteButtons = new();

    /// <summary>
    /// Marca de una pieza dibujada por el editor: que pieza y con que color
    /// quedo pintada.
    ///
    /// No es un dato del nucleo: es el resultado del dibujo. Lo usa el autotest
    /// para comprobar que el editor lee el color propio de la pieza y no pinta
    /// todas con el del catalogo, que es el defecto que el item 440 encontro
    /// (la pieza se guardaba y se pintaba en vuelo, pero el editor no la leia).
    /// </summary>
    public readonly record struct PartMark(int PartId, Color Color);

    /// <summary>Marcas que dejo el ultimo dibujo del editor, en el orden de las piezas unidas.</summary>
    public IReadOnlyList<PartMark> PartMarks => _partMarks;

    private readonly List<PartMark> _partMarks = new();

    private Vector2 Origin => new(GetViewportRect().Size.X * 0.5f, GetViewportRect().Size.Y * 0.86f);

    public override void _Ready()
    {
        bool c22BuildLaunch = OS.GetCmdlineUserArgs().Contains(C22BuildLaunchFlag)
            && !Main.LossRecoveryReturningToEditor;
        if (c22BuildLaunch && !C22RequireFreshProfile())
            return;

        // El idioma guardado se aplica antes de armar la primera etiqueta, como
        // en el menu: si se aplicara despues, la paleta quedaria en el idioma
        // anterior hasta el proximo cambio de escena.
        GameFlow.ApplyLanguage(GameFlow.Settings);
        LoadCareer();
        LoadChallenges();
        _selected = PartCatalog.Require("tank_1x2");
        BuildPalette();
        BuildStatus();
        BuildConstructionUndo();
        BuildMountedRotation();
        BuildStageDraft();
        BuildStagePreview();
        BuildShop();
        BuildLocalWorkshop();

        // El editor abre con el ultimo cohete guardado: cerrar el juego no debe
        // costar el disenio.
        TryLoadDesign(announce: false);
        UpdateStatus();

        if (c22BuildLaunch)
        {
            RunC22BuildLaunch();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(PersistStageDraftTestFlag))
        {
            RunPersistStageDraftTest();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(StageDraftTestFlag))
        {
            RunStageDraftTest();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(UndoConstructionTestFlag))
        {
            RunUndoConstructionTest();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(StagePreviewTestFlag))
        {
            RunStagePreviewTest();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(FuelPreviewTestFlag))
        {
            RunFuelPreviewTest();
            return;
        }

        if (OS.GetCmdlineUserArgs().Contains(CornerContactTestFlag))
        {
            RunCornerContactTest();
            return;
        }

        // Verificacion sin ventana del editor: coloca una nave con el mismo
        // camino que usan los clics y comprueba que la estructura sea valida.
        if (System.Array.IndexOf(OS.GetCmdlineArgs(), "--editor-test") >= 0
            || System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--editor-test") >= 0)
        {
            RunEditorSelfTest();
        }
    }

    /// <summary>
    /// Arranca el autotest del editor.
    ///
    /// Un <c>async void</c> que falla despues del primer <c>await</c> no tiene
    /// quien reciba la excepcion: el motor la registra, la escena sigue girando
    /// y el lanzador la corta sin veredicto y con codigo 0. Por eso el cuerpo
    /// vive en una tarea propia y aca se atrapa todo: un fallo del autotest se
    /// informa como rojo y sale con codigo 1.
    /// </summary>
    private async void RunEditorSelfTest()
    {
        try
        {
            await RunEditorSelfTestBody();
        }
        catch (System.Exception error)
        {
            GD.Print($"EDITORTEST FALLIDO: excepcion {error.GetType().Name}: {error.Message}");
            GetTree().Quit(1);
        }
    }

    private async System.Threading.Tasks.Task RunEditorSelfTestBody()
    {
        // Partir de cero: el autotest no debe depender de que haya un disenio
        // guardado en la carpeta de usuario.
        _vessel = new Vessel("Nave");

        // El autotest mide el texto que el jugador ya leia, asi que fija el
        // idioma en espanol: con el archivo de preferencias en ingles, la barra
        // saldria traducida y las lineas de siempre dejarian de ser comparables.
        Localization.SetLanguage(Language.Spanish);

        // El autotest tampoco debe tocar los datos del jugador: arranca de una
        // carrera nueva y manda el progreso a una carpeta temporal, que despues
        // borra. La tienda se reengancha a la carrera nueva.
        _career = CareerRules.NewCareer();
        _shop.Initialize(_career);

        // El autotest verifica la mecanica del editor, no la economia: se le da
        // dinero y se desbloquea todo el catalogo con la misma API que usa el
        // jugador, para no abrir una puerta que el juego no tiene.
        CareerRules.Award(_career, 10_000_000.0);

        // Primero la tienda: comprar el arbol desbloquea las piezas que solo
        // entrega una mejora (no se compran sueltas). Despues se compra suelto
        // el resto del catalogo. La verificacion de la tienda va antes de que
        // las mejoras esten compradas, para ejercitar la compra real.
        bool shopOk = ReportUpgradeShop();

        // La compra suelta del catalogo tambien se mira: la tienda de mejoras ya
        // comprueba su propio descuento, pero estas compras descartaban el
        // resultado y nadie volvia a comparar el saldo, asi que un Buy que no
        // descuenta dejaba el autotest en verde.
        double fundsBeforeParts = _career.Funds;
        double expectedPartsCost = 0.0;

        foreach (PartDefinition part in PartCatalog.All)
        {
            // Solo suma el precio la compra aceptada: las piezas que ya entrego
            // una mejora, o las que arranca la carrera, no se cobran y contarlas
            // haria fallar la cuenta por un motivo que no es el que se mide.
            if (CareerRules.Buy(_career, part.Id).Success)
            {
                expectedPartsCost += CareerRules.PriceOf(part.Id);
            }
        }

        double fundsAfterParts = _career.Funds;
        bool partsDeducted = expectedPartsCost > 0.0
                             && System.Math.Abs(fundsBeforeParts - expectedPartsCost - fundsAfterParts) < 1e-6;

        GD.Print($"EDITORTEST catalogo_saldo antes={fundsBeforeParts:0} suma={expectedPartsCost:0} " +
                 $"despues={fundsAfterParts:0} descontado={partsDeducted}");

        _selected = PartCatalog.Require("engine_hawk");
        Place(new Vec2d(0, 0));

        _selected = PartCatalog.Require("tank_2x4");
        Place(new Vec2d(0, 2));
        Place(new Vec2d(0, 6));

        _selected = PartCatalog.Require("probe_core");
        Place(new Vec2d(0, 10));

        StructureReport report = _vessel.Validate();

        // Ademas de la estructura, el autotest comprueba que el tutorial de
        // construccion se pueda completar con lo que el jugador acaba de armar.
        // El paracaidas va sobre la ultima pieza de la pila, no en una celda fija.
        double top = _vessel.Parts.Max(p => p.GridY + p.Definition.Height);
        _selected = PartCatalog.Require("parachute_2x1");
        Place(new Vec2d(0, top));

        if (!WorkshopActive)
            _buildTutorial = BuildTutorial.Evaluate(_buildTutorial, _vessel);
        report = _vessel.Validate();

        // El mismo camino que recorre el jugador al colocar la ultima pieza:
        // UpdateStatus reevalua el tutorial y lo marca en el progreso. La linea
        // de abajo comprueba que la marca llegó a la puerta del guardado.
        UpdateStatus();
        bool tutorialRecorded = GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId);

        // Ojo: "piezas" cuenta la nave que acaba de construir el autotest, no el
        // catalogo. Con la simetria activa cada colocacion agrega dos instancias,
        // asi que cinco piezas distintas dan diez. Cuantas piezas ofrece la
        // paleta lo informa ReportCatalogCoverage.
        GD.Print($"EDITORTEST piezas={_vessel.Parts.Count} etapas={_vessel.Stages.Count} " +
                 $"masa={_vessel.TotalMass:0.00} valida={report.IsValid} " +
                 $"tutorial={(_buildTutorial.IsComplete ? "completo" : _buildTutorial.Current?.Id)} " +
                 $"tutorial_guardado={tutorialRecorded}");

        // Ademas de la estructura, se deja constancia de las dos reglas que el
        // editor aplica al dibujar la nave y al armar la paleta.
        ReportPaletteAndAdaptation();

        // Y de la dificultad con la que se escala cada pieza nueva: tiene que ser
        // la del vuelo que este editor abre, que es el de los ajustes.
        bool difficultyOk = ReportPartDifficulty();

        // Que la paleta ofrezca el catalogo entero y que cada pieza se pueda
        // elegir, colocar, guardar y releer.
        bool catalogOk = ReportCatalogCoverage();

        // Y que la colocacion funcione con clics de verdad, no solo llamando a
        // Place por codigo: es el unico caso que recorre el reparto de eventos.
        bool clicksOk = await ReportRealClicks();

        // Y del color por pieza: se pinta con la tecla, el dibujo del editor lo
        // lee y el diseno lo conserva al guardar y releer.
        bool colorOk = await ReportPartColor();

        // Y de la tienda de mejoras ya se dejo constancia arriba, antes de
        // comprar el resto del catalogo.

        // Y del progreso de desafios: se guarda y se relee sin perder pasos.
        bool challengesOk = ReportChallengePersistence();

        // Y del lanzamiento: la carrera se consulta tambien al despegar y no
        // solo al colocar piezas.
        bool careerGateOk = ReportCareerGate();

        // Y del aviso de lanzamiento: lanzar se permite igual, pero si la nave
        // no es volable el texto lo dice y nombra lo que falta.
        bool flyableOk = ReportFlyableNotice();

        // Y de la ficha de la pieza: informa su delta-v propio, o por que no hay
        // cifra que informar.
        bool partDeltaVOk = ReportPartDeltaVNotice();

        // Y del separador del aviso: la barra de estado pone el aviso en su
        // propia linea, y esa linea se abre con un salto de verdad.
        bool noticeOk = ReportNoticeLine();

        // Y de la barra y los avisos en ingles: la misma pantalla con el idioma
        // cambiado no puede conservar ninguna palabra castellana del bloque.
        bool englishOk = ReportEnglishTexts();

        // Y de la geometria de la pantalla: la paleta y la barra de estado
        // contra el viewport real. Antes el editor no imprimia ninguna medida y
        // un bloque que se saliera del lienzo pasaba en verde.
        bool screenOk = ReportScreenGeometry();

        bool ok = report.IsValid && _buildTutorial.IsComplete && tutorialRecorded
                  && shopOk && challengesOk && catalogOk
                  && partsDeducted && careerGateOk && flyableOk && partDeltaVOk && clicksOk
                  && englishOk && screenOk && colorOk && difficultyOk && noticeOk;

        // El veredicto nombra lo que fallo: con varias comprobaciones en juego,
        // "estructura valida" no explica por que el autotest no paso.
        var failures = new List<string>();
        if (!report.IsValid) { failures.Add($"estructura: {report}"); }
        if (!_buildTutorial.IsComplete) { failures.Add($"tutorial: {_buildTutorial.Current?.Id}"); }
        if (!tutorialRecorded) { failures.Add("tutorial: la marca no llegó al progreso"); }
        if (!catalogOk) { failures.Add("catalogo: la paleta no expone o no guarda alguna pieza"); }
        if (!partsDeducted)
        {
            failures.Add(
                $"saldo del catalogo: bajo {fundsBeforeParts - fundsAfterParts:0} y debia bajar {expectedPartsCost:0}");
        }
        if (!shopOk) { failures.Add("tienda de mejoras: una compra no desconto, no quedo registrada o no dejo respaldo"); }
        if (!challengesOk) { failures.Add("progreso de desafios: la ida y vuelta pierde pasos o no deja respaldo"); }
        if (!careerGateOk) { failures.Add("lanzamiento bloqueado por la carrera"); }
        if (!flyableOk) { failures.Add("aviso de vuelo: el texto no dice si la nave vuela o si un motor quedo seco"); }
        if (!partDeltaVOk) { failures.Add("ficha de pieza: falta el delta-v propio o aparece una cifra donde no hay propelente"); }
        if (!clicksOk) { failures.Add("clics reales: un clic sobre la paleta o sobre la rejilla no coloca la pieza"); }
        if (!englishOk) { failures.Add("ingles: la barra o los avisos conservan castellano o no dicen lo que la tabla traduce"); }
        if (!noticeOk) { failures.Add("aviso: la barra no pone el aviso en su propia linea con un salto de verdad"); }
        if (!screenOk) { failures.Add("medidas de pantalla: la barra horizontal de la paleta tapa una pieza o el bloque se sale del viewport"); }
        if (!colorOk) { failures.Add("color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva"); }
        if (!difficultyOk) { failures.Add("dificultad de la pieza: no se escala con la del vuelo que abre el editor"); }

        GD.Print(ok ? "EDITORTEST OK" : $"EDITORTEST FALLIDO: {string.Join("; ", failures)}");

        GetTree().Quit(ok ? 0 : 1);
    }

    /// <summary>
    /// Verifica, sin ventana, que la paleta ofrezca el catalogo entero y que
    /// cada pieza se pueda elegir, colocar, guardar y volver a leer.
    ///
    /// La paleta se recorre pulsando sus botones, que es el mismo camino que un
    /// clic del jugador: si una pieza no tuviera boton, quedaria sin elegir. Con
    /// ellas se arma una nave que usa cada pieza del catalogo una vez, se valida
    /// y se guarda y relee con las teclas F5 y F9. El archivo va a una carpeta
    /// temporal que este metodo borra al terminar, para no pisar el ultimo
    /// cohete del jugador.
    /// </summary>
    private bool ReportCatalogCoverage()
    {
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-catalogo-{System.Environment.ProcessId}");

        string previousDesign = _designPath;
        bool previousSymmetry = _symmetry;
        int previousRotation = _rotation;

        _designPath = System.IO.Path.Combine(folder, "diseno.json");

        try
        {
            // 1. La paleta expone cada pieza del catalogo.
            var selectedIds = new List<string>();
            var wrongLabels = new List<string>();

            foreach (Button button in _paletteButtons)
            {
                // El mismo manejador que dispara el clic del jugador.
                button.EmitSignal(BaseButton.SignalName.Pressed);
                selectedIds.Add(_selected.Id);

                PartDefinition? chosen = PartCatalog.Find(_selected.Id);

                // El boton tiene que elegir la pieza que anuncia, no otra.
                if (chosen is null || chosen.DisplayName != button.Text)
                {
                    wrongLabels.Add(button.Text);
                }
            }

            List<string> missingFromPalette = PartCatalog.All
                .Where(part => !selectedIds.Contains(part.Id, System.StringComparer.OrdinalIgnoreCase))
                .Select(part => part.Id)
                .ToList();

            // Un boton desconectado deja la seleccion anterior y aparece aca.
            int repeated = selectedIds.Count
                           - selectedIds.Distinct(System.StringComparer.OrdinalIgnoreCase).Count();

            GD.Print($"EDITORTEST catalogo={PartCatalog.All.Count} paleta={_paletteButtons.Count} " +
                     $"seleccionadas={selectedIds.Count} faltan={Ids(missingFromPalette)} " +
                     $"repetidas={repeated} texto={(wrongLabels.Count == 0 ? "ok" : string.Join(",", wrongLabels))}");

            // 2. Cada pieza se coloca: una nave que las usa a todas. Sin simetria,
            //    porque la nave lleva una instancia por pieza y no el par
            //    reflejado, y cada pieza apoyada sobre la anterior.
            _symmetry = false;
            _rotation = 0;
            _vessel = new Vessel("Catalogo");

            double top = 0.0;
            foreach (PartDefinition part in PartCatalog.All)
            {
                _selected = part;
                Place(new Vec2d(-part.Width * 0.5, top));
                top += part.Height;
            }

            StructureReport report = _vessel.Validate();
            List<string> placedIds = _vessel.Parts.Select(part => part.Definition.Id).ToList();
            List<string> missingFromShip = PartCatalog.All
                .Where(part => !placedIds.Contains(part.Id, System.StringComparer.OrdinalIgnoreCase))
                .Select(part => part.Id)
                .ToList();

            GD.Print($"EDITORTEST nave_catalogo piezas={_vessel.Parts.Count}/{PartCatalog.All.Count} " +
                     $"valida={report.IsValid} faltan={Ids(missingFromShip)}");

            // 3. El diseno se guarda y se relee entero, con las teclas del
            //    jugador. El plano guarda identificador, posicion y rotacion; la
            //    definicion la repone el catalogo, que es lo que hace que el
            //    diseno no dependa de la dificultad con la que se construyo.
            var saved = _vessel.Parts
                .Select(part => (part.Definition.Id, part.GridX, part.GridY, part.Rotation))
                .ToList();

            PressKey(Key.F5);
            bool savedToDisk = System.IO.File.Exists(_designPath);

            // Se vacia la nave en memoria (lo mismo que hace Supr, sin reiniciar
            // el tutorial) para que la relectura no pueda confundirse con lo que
            // ya estaba puesto.
            _vessel = new Vessel("Nave");
            _notice = string.Empty;
            PressKey(Key.F9);

            var reloaded = _vessel.Parts
                .Select(part => (part.Definition.Id, part.GridX, part.GridY, part.Rotation))
                .ToList();

            bool sameDesign = saved.Count > 0 && reloaded.SequenceEqual(saved);
            bool reloadedValid = _vessel.Validate().IsValid;

            GD.Print($"EDITORTEST diseno piezas={reloaded.Count}/{saved.Count} archivo={savedToDisk} " +
                     $"igual={sameDesign} valida={reloadedValid} aviso=\"{_notice}\"");

            return PartCatalog.All.Count > 0
                && _paletteButtons.Count == PartCatalog.All.Count
                && missingFromPalette.Count == 0
                && repeated == 0
                && wrongLabels.Count == 0
                && missingFromShip.Count == 0
                && report.IsValid
                && savedToDisk && sameDesign && reloadedValid;
        }
        finally
        {
            _designPath = previousDesign;
            _symmetry = previousSymmetry;
            _rotation = previousRotation;

            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// La dificultad con la que el editor escala cada pieza nueva frente a la
    /// del vuelo que esa nave va a abrir.
    ///
    /// El editor no escala con el mundo de una partida en curso: <c>E</c> en
    /// vuelo abandona la partida (<c>docs/MANUAL.md:141</c>) y <see cref="Launch"/>
    /// abre una nueva, cuyo mundo arma <see cref="Main.FactoryWorld"/> con los
    /// ajustes vigentes en el momento de arrancar. Por eso la pieza se compone
    /// con <c>GameFlow.Settings.Difficulty</c> (<see cref="Scaled"/>) y el vuelo
    /// que se abre usa ese mismo nivel: los dos lectores coinciden.
    ///
    /// La preferencia se pone en Realista, que es el preset que mas separa los
    /// numeros de las piezas de los del catalogo (Normal y Dificil dejan el ISP y
    /// la masa seca iguales, <c>DifficultyPreset.cs:327-330</c> y
    /// <c>:346-350</c>): sin ese nivel la medicion no podria distinguir una
    /// lectura de la otra. El nivel se restaura en el <c>finally</c> y no se
    /// guarda, asi que el archivo del jugador queda como estaba.
    /// </summary>
    private bool ReportPartDifficulty()
    {
        var settings = GameFlow.Settings;
        Difficulty previous = settings.Difficulty;
        int? previousSeed = GameFlow.PendingTerrainSeed;
        Vessel previousVessel = _vessel;
        PartDefinition previousSelection = _selected;
        bool previousSymmetry = _symmetry;
        string previousNotice = _notice;

        try
        {
            settings.Difficulty = Difficulty.Realistic;

            _symmetry = false;
            _vessel = new Vessel("Dificultad");

            _selected = PartCatalog.Require("engine_hawk");
            Place(new Vec2d(0, 0));

            _selected = PartCatalog.Require("tank_2x4");
            Place(new Vec2d(0, 2));

            if (_vessel.Parts.Count != 2)
            {
                GD.Print($"EDITORTEST dificultad FALLIDO: se esperaban dos piezas y hay {_vessel.Parts.Count}");
                return false;
            }

            // El mundo del vuelo que este editor lanza, por la misma funcion que
            // usa el arranque de la escena de vuelo (Main.cs:158).
            var flightWorld = Main.FactoryWorld(wantsSave: false, settings.Difficulty);

            PartDefinition plainEngine = PartCatalog.Require("engine_hawk");
            PartDefinition plainTank = PartCatalog.Require("tank_2x4");
            PartDefinition engine = _vessel.Parts[0].Definition;
            PartDefinition tank = _vessel.Parts[1].Definition;

            PartDefinition expectedEngine = DifficultyPresets.For(flightWorld.Difficulty).Apply(plainEngine);
            PartDefinition expectedTank = DifficultyPresets.For(flightWorld.Difficulty).Apply(plainTank);

            bool engineOk = SameNumber(engine.Isp, expectedEngine.Isp)
                            && SameNumber(engine.DryMass, expectedEngine.DryMass);
            bool tankOk = SameNumber(tank.DryMass, expectedTank.DryMass);

            // El control negativo: en Realista los numeros del preset tienen que
            // separarse de los del catalogo. Si coincidieran, la linea de arriba
            // pasaria midiendo el catalogo y no la escala.
            bool separates = !SameNumber(expectedEngine.Isp, plainEngine.Isp)
                             || !SameNumber(expectedTank.DryMass, plainTank.DryMass);

            bool ok = engineOk && tankOk && separates;

            GD.Print($"EDITORTEST dificultad ajustes={settings.Difficulty} vuelo={flightWorld.Difficulty} " +
                     $"motor={engine.Id} isp={engine.Isp:0.##}/{expectedEngine.Isp:0.##} " +
                     $"motor_masa={engine.DryMass:0.##}/{expectedEngine.DryMass:0.##} " +
                     $"tanque_masa={tank.DryMass:0.##}/{expectedTank.DryMass:0.##} " +
                     $"catalogo_isp={plainEngine.Isp:0.##} catalogo_tanque={plainTank.DryMass:0.##} " +
                     $"escalada={engineOk && tankOk} separa={separates} ok={ok}");

            return ok;
        }
        finally
        {
            settings.Difficulty = previous;
            GameFlow.PendingTerrainSeed = previousSeed;
            _vessel = previousVessel;
            _selected = previousSelection;
            _symmetry = previousSymmetry;
            _notice = previousNotice;
        }
    }

    /// <summary>
    /// Compara dos magnitudes del balance sin depender del redondeo del texto: la
    /// escala de las piezas se multiplica, asi que el mismo numero llega por dos
    /// cuentas distintas y la tolerancia cubre el ultimo bit.
    /// </summary>
    private static bool SameNumber(double left, double right)
        => System.Math.Abs(left - right) < 1e-9;

    /// <summary>Lista de identificadores para la consola: "ninguna" cuando esta vacia.</summary>
    private static string Ids(IReadOnlyCollection<string> ids)
        => ids.Count == 0 ? "ninguna" : string.Join(",", ids);

    /// <summary>
    /// Verifica la colocacion con clics de verdad: uno sobre un boton de la
    /// paleta y otro sobre la rejilla, inyectados en el motor de entrada, que
    /// es el que reparte los eventos de la ventana. El resto del autotest llama
    /// a <see cref="Place"/> por codigo; aca se recorre el camino del jugador
    /// (elegir la pieza en la paleta y despues tocarla en la rejilla).
    ///
    /// El desvio de 200 px es el control negativo: si el clic cayera siempre en
    /// la celda esperada porque la prueba mira otra cosa, la celda de (0, 0)
    /// quedaria ocupada igual y este caso lo delata.
    /// </summary>
    private async System.Threading.Tasks.Task<bool> ReportRealClicks()
    {
        // Los contenedores ordenan a sus hijos en el diferido del cuadro: antes
        // de esa vuelta el boton de la paleta todavia no tiene rectangulo donde
        // caer, y el clic no probaria nada.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        bool previousSymmetry = _symmetry;
        int previousRotation = _rotation;
        PartDefinition previousSelection = _selected;
        Vessel previousVessel = _vessel;

        try
        {
            _symmetry = false;
            _rotation = 0;
            _vessel = new Vessel("Nave");

            // 1. Un clic sobre la paleta elige esa pieza y no coloca nada: el
            //    boton se queda con el evento antes de que llegue al editor.
            Button first = _atlasRows.Single(row => row.Part.Id == "capsule_small").Button;
            Rect2 buttonRect = first.GetGlobalRect();
            Click(buttonRect.GetCenter());

            bool chosenByClick = _selected.DisplayName == first.Text;
            int afterPalette = _vessel.Parts.Count;

            // 2. Un clic sobre la rejilla coloca la pieza elegida en la celda
            //    que esta debajo del puntero.
            Vector2 cell = ToScreen(0.5, 0.5);
            Click(cell);

            bool placedByClick = _vessel.Parts.Count == 1
                                 && _vessel.Parts[0].Definition.Id == _selected.Id
                                 && System.Math.Abs(_vessel.Parts[0].GridX) < 1e-6
                                 && System.Math.Abs(_vessel.Parts[0].GridY) < 1e-6;

            // 3. El control negativo: el mismo clic, 200 px mas arriba, no
            //    coloca nada en (0, 0). A 34 px por celda el desvio son casi
            //    seis celdas, asi que la pieza cae en otro lado.
            _vessel = new Vessel("Nave");
            Click(cell - new Vector2(0, 200));

            bool offTargetEmpty = !_vessel.Parts.Any(
                part => System.Math.Abs(part.GridX) < 1e-6 && System.Math.Abs(part.GridY) < 1e-6);

            bool ok = chosenByClick && afterPalette == 0 && placedByClick && offTargetEmpty;

            GD.Print($"EDITORTEST clics boton=\"{first.Text}\" " +
                     $"rect={buttonRect.Position.X:0},{buttonRect.Position.Y:0}/" +
                     $"{buttonRect.Size.X:0}x{buttonRect.Size.Y:0} elegida={chosenByClick} " +
                     $"piezas_tras_paleta={afterPalette} celda={cell.X:0},{cell.Y:0} " +
                     $"colocada={placedByClick} desvio={offTargetEmpty} ok={ok}");

            return ok;
        }
        finally
        {
            _vessel = previousVessel;
            _selected = previousSelection;
            _symmetry = previousSymmetry;
            _rotation = previousRotation;
        }
    }

    /// <summary>
    /// Color por pieza: la tecla C pinta la pieza que esta bajo el puntero, el
    /// dibujo del editor la pinta con ese color y el diseno lo conserva.
    ///
    /// Recorre el camino del jugador: el puntero se mueve por el motor de entrada
    /// y la tecla se emite como una pulsacion real. El observable del dibujo es
    /// <see cref="PartMarks"/>, que llena el propio <c>_Draw</c>: si el editor
    /// volviera a pintar con el color del catalogo, la marca lo delataria aunque
    /// el dato guardado sea correcto, que es el defecto que tenia antes del item
    /// 440. La ultima parte comprueba que el ciclo vuelve al color del catalogo:
    /// la misma tecla tiene que poder deshacer la eleccion.
    /// </summary>
    private async System.Threading.Tasks.Task<bool> ReportPartColor()
    {
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-color-{System.Environment.ProcessId}");

        Vessel previousVessel = _vessel;
        PartDefinition previousSelection = _selected;
        bool previousSymmetry = _symmetry;
        int previousRotation = _rotation;
        string previousDesign = _designPath;
        string previousNotice = _notice;

        _designPath = System.IO.Path.Combine(folder, "diseno.json");

        try
        {
            _symmetry = false;
            _rotation = 0;
            _vessel = new Vessel("Color");

            _selected = PartCatalog.Require("tank_2x4");
            Place(new Vec2d(0, 0));
            Place(new Vec2d(0, 4));

            if (_vessel.Parts.Count != 2)
            {
                GD.Print($"EDITORTEST color FALLIDO: se esperaban dos piezas y hay {_vessel.Parts.Count}");
                return false;
            }

            PartInstance first = _vessel.Parts[0];
            PartInstance second = _vessel.Parts[1];
            Color catalog = PartColors.For(first.Definition.Category);

            // El puntero sobre la primera pieza y C, el mismo camino del jugador.
            Vector2 pointer = ToScreen(0.5, 0.5);
            MoveMouse(pointer);
            PressKey(Key.C, pointer);

            PartColor? painted = first.CustomColor;
            bool paintedOk = painted == PartColorPalette.Colors[0] && second.CustomColor is null;

            // El dibujo lo pide el motor: se esperan cuadros hasta que la marca
            // de la pieza pintada lleve el color propio. Un solo cuadro no
            // alcanza siempre: el redibujo se atiende en el diferido del motor, y
            // la marca de la vuelta anterior todavia tendria el color del
            // catalogo.
            Editor.PartMark? markFirst = null;

            for (int i = 0; i < 8; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                markFirst = _partMarks.FirstOrDefault(mark => mark.PartId == first.Id);

                if (markFirst is Editor.PartMark paintedMark
                    && SameColor(paintedMark.Color, ExpectedColor(PartColorPalette.Colors[0])))
                {
                    break;
                }
            }

            Editor.PartMark? markSecond = _partMarks.FirstOrDefault(mark => mark.PartId == second.Id);
            Color expected = ExpectedColor(PartColorPalette.Colors[0]);

            bool drawn = markFirst is Editor.PartMark one
                         && SameColor(one.Color, expected)
                         && !SameColor(one.Color, catalog)
                         && markSecond is Editor.PartMark two
                         && SameColor(two.Color, catalog);

            // Persistencia del diseno: F5 guarda y F9 relee, con el color.
            PressKey(Key.F5);
            _vessel = new Vessel("Nave");
            PressKey(Key.F9);

            bool survived = _vessel.Parts.Count == 2 && _vessel.Parts[0].CustomColor == painted;

            // El ciclo deshace: cada toque avanza un escalon y el ultimo vuelve al
            // color del catalogo. No hay segunda tecla para borrar el color.
            int taps = 0;

            while (_vessel.Parts.Count > 0
                   && _vessel.Parts[0].CustomColor is not null
                   && taps <= PartColorPalette.Colors.Count)
            {
                PressKey(Key.C, pointer);
                taps++;
            }

            bool cleared = _vessel.Parts.Count > 0
                           && _vessel.Parts[0].CustomColor is null
                           && taps == PartColorPalette.Colors.Count;

            // Sobre una celda vacia no inventa nada: lo dice y no toca la nave.
            _vessel = new Vessel("Nave");
            MoveMouse(pointer);
            PressKey(Key.C, pointer);

            bool emptyNotice = _vessel.Parts.Count == 0
                               && _notice == Localization.Get("editor.notice.colorMissing");

            bool ok = paintedOk && drawn && survived && cleared && emptyNotice;

            GD.Print($"EDITORTEST color pintada={painted?.ToHex() ?? "ninguno"} " +
                     $"catalogo=#{catalog.ToHtml(false)} " +
                     $"dibujada={drawn} guardada={survived} deshecha={cleared} " +
                     $"ciclos={taps} vacia={emptyNotice} ok={ok}");

            return ok;
        }
        finally
        {
            _vessel = previousVessel;
            _selected = previousSelection;
            _symmetry = previousSymmetry;
            _rotation = previousRotation;
            _designPath = previousDesign;
            _notice = previousNotice;

            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// El aviso que el jugador acaba de disparar va en su propia linea, y esa
    /// linea se abre con un salto de verdad.
    ///
    /// El defecto que mide: la barra de estado pegaba el aviso y la ficha de la
    /// pieza con el separador de otro lenguaje escrito en C# (acento grave y
    /// ene, en vez del escape de salto), y la ventana terminaba imprimiendo ese
    /// par de caracteres entre los dos textos. El observable es el texto
    /// publicado en la barra, que es exactamente lo que la pantalla muestra; el
    /// aviso se dispara con la tecla C, el mismo camino del jugador, para que
    /// lo medido salga de la tabla de textos y no de una cadena de la prueba.
    /// </summary>
    private bool ReportNoticeLine()
    {
        Vessel previousVessel = _vessel;
        PartDefinition previousSelection = _selected;
        bool previousSymmetry = _symmetry;
        int previousRotation = _rotation;
        string previousNotice = _notice;

        try
        {
            _symmetry = false;
            _rotation = 0;
            _vessel = new Vessel("Aviso");

            _selected = PartCatalog.Require("tank_2x4");
            Place(new Vec2d(0, 0));

            Vector2 pointer = ToScreen(0.5, 0.5);
            MoveMouse(pointer);
            PressKey(Key.C, pointer);

            string notice = _notice;
            string published = _status.Text;

            // El aviso esta publicado, y lo sigue una linea nueva. Un aviso
            // pegado al resto del bloque deja el texto del jugador sin separar.
            bool shown = notice.Length > 0
                         && published.StartsWith(notice, System.StringComparison.Ordinal);
            bool newline = shown
                           && published.StartsWith(notice + "\n", System.StringComparison.Ordinal);

            // El separador no puede imprimirse: ni la barra invertida de un
            // escape escrito en otro lenguaje, ni el acento grave que la deja
            // en pantalla.
            bool noBarra = published.IndexOf('\\') < 0 && published.IndexOf('`') < 0;

            bool ok = shown && newline && noBarra;

            GD.Print($"EDITORTEST aviso_texto aviso=\"{notice}\" mostrado={shown} " +
                     $"salto={newline} no_barra={noBarra} ok={ok}");

            return ok;
        }
        finally
        {
            _vessel = previousVessel;
            _selected = previousSelection;
            _symmetry = previousSymmetry;
            _rotation = previousRotation;
            _notice = previousNotice;
            UpdateStatus();
        }
    }

    /// <summary>Compara dos colores de pantalla con la tolerancia de un canal de 8 bits.</summary>
    private static bool SameColor(Color left, Color right)
        => System.Math.Abs(left.R - right.R) < 1e-6
           && System.Math.Abs(left.G - right.G) < 1e-6
           && System.Math.Abs(left.B - right.B) < 1e-6;

    /// <summary>Color de pantalla que le corresponde a un color de pieza de 8 bits.</summary>
    private static Color ExpectedColor(PartColor color)
        => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>
    /// Deja constancia, sin ventana, de las reglas que el editor aplica al
    /// dibujar y a la paleta: qué familias comerciales conserva y con qué
    /// ancho se dibuja una pieza que adapta. No cambia el veredicto del autotest.
    /// </summary>
    private void ReportPaletteAndAdaptation()
    {
        var families = new List<string>();

        foreach (PartCategory category in System.Enum.GetValues<PartCategory>())
        {
            foreach ((string? familyName, List<PartDefinition> familyParts)
                     in GroupByFamily(PartCatalog.ByCategory(category).ToList()))
            {
                if (familyName is not null)
                {
                    families.Add($"{familyName} ({familyParts.Count})");
                }
            }
        }

        GD.Print($"EDITORTEST familias={string.Join(", ", families)}");

        // Una estructura de 1 m debajo de un tanque de 2 m es el caso tipico:
        // la pieza adapta al ancho del tanque y el dibujo la centra en su celda.
        var probe = new Vessel("Prueba");
        PartInstance collar = probe.AddPart(PartCatalog.Require("strut_1x1"), 0, 0);
        probe.AddPart(PartCatalog.Require("tank_2x4"), 0, 1);

        GD.Print($"EDITORTEST adaptado {collar.Definition.Id}={collar.Definition.Width:0.##}->" +
                 $"{AdaptationRules.AdaptedWidth(probe, collar):0.##}");
    }

    /// <summary>
    /// Geometria de la pantalla del editor contra el viewport real: la paleta
    /// (todo el alto izquierdo) y la barra de estado (el ancho derecho, arriba).
    ///
    /// Antes el editor no imprimia ninguna medida —<c>medidas=7</c> cuenta
    /// textos, no pixeles— y una paleta o una barra que se salieran del lienzo
    /// pasaban en verde. El tamano se lee del viewport y no de 1280x720 escrito
    /// a mano: headless ignora `--resolution`, pero el dia que lo respete la
    /// misma linea mide el lienzo nuevo sin tocar el codigo.
    /// </summary>
    private bool ReportScreenGeometry()
    {
        Vector2 viewport = GetViewportRect().Size;

        // La caja de la paleta se mide por su rectangulo real y no por el
        // minimo combinado: ya esta distribuida, y su minimo incluye el ancho
        // que el contenido pide, que es justo lo que hay que comparar contra la
        // caja y no confundir con ella.
        Rect2 palette = _paletteScroll.GetGlobalRect();
        Rect2 status = SelfTest.OccupiedRect(_status);

        int paletteMargin = SelfTest.SmallestMargin(palette, viewport);
        int statusMargin = SelfTest.SmallestMargin(status, viewport);

        bool paletteFits = SelfTest.InsideScreen(palette, viewport);
        bool statusFits = SelfTest.InsideScreen(status, viewport);

        // La primera pieza de la paleta contra la barra horizontal. Es el
        // defecto V4 de `analisis/C08-VENTANA-RESULTADO.md`: la paleta pedia
        // barra horizontal, la barra se dibujaba sobre la ultima fila visible y
        // `Estructura 1x4` quedaba cortada detras. Se mide el rectangulo real de
        // la primera pieza, el de la barra y cuantas piezas de la paleta quedan
        // tapadas por ella: la barra cae abajo, asi que la pieza tapada es la
        // ultima visible y no la primera. Solo cuentan las piezas que la caja
        // deja ver: una que ya esta fuera de la paleta no la tapa nadie.
        Button firstPart = _paletteButtons[0];
        Rect2 part = firstPart.GetGlobalRect();
        HScrollBar bar = _paletteScroll.GetHScrollBar();
        Rect2 barRect = new(bar.GlobalPosition, bar.Size);
        bool barVisible = bar.Visible && bar.Size.Y > 0f;
        bool partInside = palette.Encloses(part);

        int coveredParts = 0;

        foreach (Button button in _paletteButtons)
        {
            Rect2 visible = button.GetGlobalRect().Intersection(palette);

            if (barVisible && visible.Size.X > 0f && visible.Size.Y > 0f && barRect.Intersects(visible))
            {
                coveredParts++;
            }
        }

        GD.Print($"EDITORTEST medidas_pantalla " +
                 $"paleta_ancho={SelfTest.Measure(palette.Size.X)}/{SelfTest.Measure(viewport.X)} " +
                 $"paleta_alto={SelfTest.Measure(palette.Size.Y)}/{SelfTest.Measure(viewport.Y)} " +
                 $"paleta_margen={paletteMargin} " +
                 $"status_ancho={SelfTest.Measure(status.Size.X)}/{SelfTest.Measure(viewport.X)} " +
                 $"status_alto={SelfTest.Measure(status.Size.Y)}/{SelfTest.Measure(viewport.Y)} " +
                 $"status_margen={statusMargin} " +
                 $"separacion={Separation(palette, status)} " +
                 $"primera=\"{firstPart.Text}\" " +
                 $"pieza_ancho={SelfTest.Measure(part.Size.X)} " +
                 $"pieza_alto={SelfTest.Measure(part.Size.Y)} " +
                 $"barra_alto={SelfTest.Measure(barRect.Size.Y)} barra_visible={barVisible} " +
                 $"tapadas={coveredParts} pieza_dentro={partInside} " +
                 $"entra={paletteFits && statusFits}");

        // `barra_visible` es la regla: una paleta de una sola columna no tiene
        // nada que desplazar a lo ancho, y la barra era lo que tapaba la fila.
        // `tapadas` y `pieza_dentro` miden la consecuencia sobre las piezas,
        // para que el rojo diga tambien cuantas quedaban debajo. La separacion
        // evita que ensanchar la paleta le coma la barra de estado.
        return paletteFits && statusFits && partInside && !barVisible && coveredParts == 0
               && Separation(palette, status) >= 8;
    }

    /// <summary>
    /// Aire horizontal, en pixeles enteros y hacia abajo, entre dos bloques que
    /// se reparten el ancho de la pantalla. Negativo cuando se superponen.
    /// </summary>
    private static int Separation(Rect2 left, Rect2 right)
        => (int)System.Math.Floor(right.Position.X - (left.Position.X + left.Size.X));

    /// <summary>
    /// Verifica, sin ventana, la tienda de mejoras: que la tecla la abra y la
    /// cierre, que cada compra pase por <see cref="UpgradeRules.Buy"/>, que cada
    /// compra descuente del saldo exactamente el costo del catalogo, que la
    /// mejora quede registrada y sus piezas disponibles, que el progreso se
    /// escriba en el archivo que corresponde y se pueda releer, que una compra
    /// imposible muestre su motivo y que la linea de estado quede al dia con las
    /// mejoras y los fondos.
    ///
    /// El saldo se compara contra la foto tomada antes de comprar menos la suma
    /// de los costos del catalogo, nunca contra el numero que muestra la propia
    /// linea de estado: una comprobacion que compara el estado con el estado no
    /// mide nada.
    ///
    /// El archivo se escribe en una carpeta temporal que este metodo borra al
    /// terminar: el autotest nunca toca los datos del jugador.
    /// </summary>
    private bool ReportUpgradeShop()
    {
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-test-{System.Environment.ProcessId}");

        _careerPath = System.IO.Path.Combine(folder, "carrera.json");
        _upgradePath = System.IO.Path.Combine(folder, "mejoras.json");
        _challengePath = System.IO.Path.Combine(folder, "desafios.json");

        try
        {
            // La tienda se mide en sus dos estados de dinero: una compra con
            // saldo y una rechazada por falta de saldo. Va con las rutas ya
            // apuntando a la carpeta temporal, para que el progreso de esas
            // compras no toque los datos del jugador.
            bool statesOk = SelfTest.RunShopStatesTest(_shop, _career);

            // La tecla que usa el jugador abre la tienda, no una llamada directa.
            PressKey(Key.F7);
            bool opened = _shop.IsOpen;

            int total = UpgradeTree.All.Count;

            // Foto de partida, tomada antes de comprar: el saldo y cuantas
            // mejoras habia compradas. Sin ella, la comprobacion del saldo se
            // hacia contra el mismo numero que despues se muestra en pantalla y
            // una compra que no descuenta pasaba inadvertida.
            double fundsBefore = _career.Funds;
            int purchasedBefore = CareerUpgrades.Ids(_career).Count;

            int bought = 0;
            double expectedSpent = 0.0;
            var wrongDeductions = new List<string>();
            var notRecorded = new List<string>();
            var stillLocked = new List<string>();

            IReadOnlyList<CareerUpgrade> offers = UpgradeTree.Next(_career);

            while (offers.Count > 0 && bought <= total)
            {
                CareerUpgrade offer = offers[0];
                double fundsBeforeBuy = _career.Funds;

                // El mismo camino que el boton de la tienda.
                if (!_shop.Buy(offer))
                {
                    break;
                }

                // (a) El saldo bajo exactamente el costo, leido del catalogo y
                //     no de la tienda, para que la igualdad no sea circular.
                expectedSpent += offer.Cost;
                double deductedNow = fundsBeforeBuy - _career.Funds;

                if (System.Math.Abs(deductedNow - offer.Cost) > 1e-6)
                {
                    wrongDeductions.Add($"{offer.Id} costo={offer.Cost:0} bajo={deductedNow:0}");
                }

                // (b) La mejora figura comprada: es lo que la tienda deja de ofrecer.
                if (!CareerUpgrades.IsPurchased(_career, offer.Id))
                {
                    notRecorded.Add(offer.Id);
                }

                // (c) Las piezas que la mejora entrega quedaron disponibles: son
                //     las que el editor deja colocar y no se compran sueltas.
                foreach (string partId in offer.UnlockedParts)
                {
                    if (!CareerRules.IsUnlocked(_career, partId))
                    {
                        stillLocked.Add(partId);
                    }
                }

                bought++;
                offers = UpgradeTree.Next(_career);
            }

            PressKey(Key.F7);
            bool closed = !_shop.IsOpen;

            // Cuentas independientes del saldo y de los desbloqueos: se comparan
            // contra el estado y no contra el texto que el estado acaba de generar.
            double expectedFunds = fundsBefore - expectedSpent;
            int declaredParts = UpgradeTree.All.Sum(upgrade => upgrade.UnlockedParts.Count);
            int unlockedParts = declaredParts - stillLocked.Count;

            bool deducted = wrongDeductions.Count == 0
                            && System.Math.Abs(_career.Funds - expectedFunds) < 1e-6;
            bool recorded = notRecorded.Count == 0
                            && CareerUpgrades.Ids(_career).Count == purchasedBefore + bought;
            bool partsUnlocked = stillLocked.Count == 0;

            // La linea de estado del editor tiene que nombrar cada mejora
            // comprada y el saldo que quedo. El saldo se compara contra la resta
            // calculada arriba, no contra el numero que muestra el propio estado.
            string status = _status.Text;
            bool statusShowsUpgrades = UpgradeTree.All.All(upgrade => status.Contains(upgrade.Name));
            bool statusShowsFunds = status.Contains($"Fondos: {expectedFunds:0}");

            // Comprar de nuevo algo ya comprado tiene que fallar y decir por que.
            CareerUpgrade already = UpgradeTree.All[0];
            bool rejected = !_shop.Buy(already);
            string rejection = _shop.Notice;

            // El progreso se guardo al comprar (via el aviso de la tienda) y se
            // puede releer en una carrera nueva.
            bool saved = System.IO.File.Exists(_upgradePath);
            int reloaded = 0;

            if (saved)
            {
                var restored = CareerRules.NewCareer();
                ReadUpgrades(restored, _upgradePath);
                reloaded = UpgradeTree.All.Count(upgrade => CareerUpgrades.IsPurchased(restored, upgrade.Id));
            }

            // Cada compra guarda los tres archivos del progreso. Despues de la
            // primera escritura el anterior tiene que quedar en el respaldo de
            // cada uno: antes de esta unidad los tres se escribian sobre la ruta
            // viva y el respaldo no aparecia (hallazgo F1 de la revision C13).
            bool backupOk = System.IO.File.Exists(_careerPath + PlayerFile.BackupSuffix)
                            && System.IO.File.Exists(_upgradePath + PlayerFile.BackupSuffix)
                            && System.IO.File.Exists(_challengePath + PlayerFile.BackupSuffix);

            GD.Print($"EDITORTEST tienda abierta={opened} cerrada={closed} " +
                     $"compradas={bought}/{total} archivo={saved} releidas={reloaded} " +
                     $"saldo_inicial={fundsBefore:0} gastado={expectedSpent:0} saldo={_career.Funds:0} " +
                     $"descontado={deducted} registradas={recorded} piezas={unlockedParts}/{declaredParts} " +
                     $"estado={statusShowsUpgrades && statusShowsFunds} fondos={_career.Funds:0} " +
                     $"respaldos={backupOk}");
            GD.Print($"EDITORTEST tienda rechazo: {rejection}");

            // Cuando algo no cierra, se dice cual: la linea de arriba muestra el
            // resultado y esta, el detalle por compra.
            if (!deducted || !recorded || !partsUnlocked)
            {
                GD.Print($"EDITORTEST tienda fallo descuento=[{string.Join(", ", wrongDeductions)}] " +
                         $"sin_registrar=[{string.Join(", ", notRecorded)}] " +
                         $"bloqueadas=[{string.Join(", ", stillLocked)}]");
            }

            return opened && closed
                && bought == total
                && deducted && recorded && partsUnlocked
                && statusShowsUpgrades && statusShowsFunds
                && rejected && saved && reloaded == total
                && backupOk
                && statesOk;
        }
        finally
        {
            // Las rutas vuelven a las del juego: el autotest no deja al editor
            // apuntando a una carpeta que ya no existe.
            _careerPath = GameFlow.CareerPath;
            _upgradePath = GameFlow.UpgradePath;
            _challengePath = GameFlow.ChallengePath;

            // El autotest borra su propio rastro: nada queda fuera de lugar.
            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// Emite una tecla por el mismo camino que el teclado real. La posicion
    /// explicita pertenece solo a esta llamada sintetica y se retira al salir.
    /// </summary>
    private void PressKey(Key keycode, Vector2? canvas = null)
    {
        Vector2? previousPointer = _syntheticPointer;
        _syntheticPointer = canvas;

        try
        {
            _UnhandledInput(new InputEventKey { Keycode = keycode, Pressed = true });
        }
        finally
        {
            _syntheticPointer = previousPointer;
        }
    }

    /// <summary>
    /// Un clic completo —mover, apretar, soltar— inyectado en el motor de
    /// entrada. Es el mismo singleton que reparte los eventos de la ventana, y
    /// el flush es lo que los hace llegar: sin el quedan en el buffer, como
    /// pasa con las teclas de <c>SelfTest.Flight</c>.
    ///
    /// La posicion se recibe en coordenadas del lienzo, que son las de
    /// <see cref="Control.GetGlobalRect"/>, y se convierte a las de la ventana,
    /// que son las del evento. No es un detalle cosmetico: con el estiramiento
    /// <c>canvas_items</c> el motor divide por la transformacion final del
    /// viewport, y en headless la ventana mide 64x64 sobre un lienzo de
    /// 1280x720, asi que un clic sin convertir cae veinte veces mas lejos y no
    /// acierta ningun control.
    /// </summary>
    private void Click(Vector2 canvas)
    {
        MoveMouse(canvas);
        Vector2 position = GetViewport().GetFinalTransform() * canvas;

        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            Pressed = true,
        });

        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            Pressed = false,
        });

        Input.FlushBufferedEvents();
    }

    /// <summary>
    /// Mueve el puntero sin apretar, por el mismo motor de entrada y con la misma
    /// conversion de coordenadas que <see cref="Click"/>. Lo usa la prueba del
    /// color: la tecla C actua sobre la pieza que esta debajo del puntero, que es
    /// el camino del jugador, y sin moverlo la prueba mediria la celda (0, 0).
    /// </summary>
    private void MoveMouse(Vector2 canvas)
    {
        Vector2 position = GetViewport().GetFinalTransform() * canvas;

        Input.ParseInputEvent(new InputEventMouseMotion
        {
            Position = position,
            GlobalPosition = position,
        });

        Input.FlushBufferedEvents();
    }

    /// <summary>
    /// Verifica, sin ventana, que el progreso de desafios sobreviva a pasar por
    /// el editor: se escribe con el mismo camino que usa una compra, se relee
    /// con el camino que usa el juego al arrancar y tiene que traer el mismo
    /// paso cumplido.
    ///
    /// La segunda mitad mide el respaldo (item 591): un segundo guardado sobre
    /// el mismo archivo tiene que dejar el anterior en <c>desafios.json.bak</c>.
    /// El hash del respaldo es el de los bytes que quedaron en disco tras el
    /// primer guardado y el del archivo vivo es otro, asi que no alcanza con que
    /// exista un <c>.bak</c>: tiene que ser la version anterior. Con el escritor
    /// de antes el respaldo no aparecia.
    ///
    /// El archivo va a una carpeta temporal que se borra al terminar, para no
    /// tocar los datos del jugador.
    /// </summary>
    private bool ReportChallengePersistence()
    {
        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-challenges-{System.Environment.ProcessId}");

        string previousPath = _challengePath;
        ChallengeProgress previous = _challenges;
        _challengePath = System.IO.Path.Combine(folder, "desafios.json");
        string backupPath = _challengePath + PlayerFile.BackupSuffix;

        try
        {
            // Un progreso con un paso cumplido, escrito en el formato del juego:
            // asi la ida y vuelta pasa por la misma validacion que un archivo real.
            Challenge challenge = ChallengeCatalog.Create()[0];
            _challenges = ChallengeProgress.FromJson(
                "{\"Version\":1,\"Challenges\":[{" +
                $"\"ChallengeId\":\"{challenge.Id}\"," +
                $"\"CompletedSteps\":[\"{challenge.Steps[0].Id}\"]," +
                "\"Completed\":false,\"Failed\":false}]}");

            SaveChallenges();

            bool backupAfterFirst = System.IO.File.Exists(backupPath);
            string firstHash = SelfTest.Sha256OfFile(_challengePath);

            _challenges = new ChallengeProgress();
            _notice = string.Empty;
            LoadChallenges();

            bool saved = System.IO.File.Exists(_challengePath);
            int steps = _challenges.CompletedSteps(challenge.Id);
            bool firstNotice = _notice.Length > 0;

            // Segundo guardado con otro progreso: el desafio cumplido entero. La
            // ruta viva queda con este y el anterior pasa al respaldo.
            _challenges = ChallengeProgress.FromJson(
                "{\"Version\":1,\"Challenges\":[{" +
                $"\"ChallengeId\":\"{challenge.Id}\"," +
                $"\"CompletedSteps\":[\"{challenge.Steps[0].Id}\",\"{challenge.Steps[1].Id}\"]," +
                "\"Completed\":true,\"Failed\":false}]}");

            SaveChallenges();

            bool backupAfterSecond = System.IO.File.Exists(backupPath);
            string backupHash = backupAfterSecond ? SelfTest.Sha256OfFile(backupPath) : "sin-respaldo";
            string secondHash = SelfTest.Sha256OfFile(_challengePath);
            bool backupIsPrevious = backupHash == firstHash && secondHash != backupHash;

            _challenges = new ChallengeProgress();
            _notice = string.Empty;
            LoadChallenges();

            int completedSteps = _challenges.CompletedSteps(challenge.Id);
            bool completed = _challenges.IsCompleted(challenge.Id);
            bool secondNotice = _notice.Length > 0;

            GD.Print($"EDITORTEST desafios archivo={saved} pasos={steps} " +
                     $"desafio={challenge.Id} aviso={firstNotice} " +
                     $"segundo={completedSteps} cumplido={completed} " +
                     $"respaldo_antes={backupAfterFirst} respaldo={backupAfterSecond} " +
                     $"respaldo_es_el_anterior={backupIsPrevious} " +
                     $"hash_anterior={backupHash} hash_vivo={secondHash}");

            return saved && steps == 1 && !firstNotice && !secondNotice
                   && !backupAfterFirst
                   && backupAfterSecond && backupIsPrevious
                   && completedSteps == 2 && completed;
        }
        finally
        {
            _challengePath = previousPath;
            _challenges = previous;

            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// La carrera tambien se consulta al lanzar, no solo al colocar. La paleta
    /// impide colocar una pieza bloqueada, pero un diseno cargado del disco no
    /// pasa por ella: se arma una nave valida con una pieza que la carrera no
    /// compro, se pulsa Enter —el mismo camino que el jugador— y el lanzamiento
    /// tiene que quedar rechazado, con el motivo que devuelve el nucleo y sin
    /// tocar el destino del vuelo. Despues se compra la pieza y la misma nave
    /// deja de estar bloqueada.
    ///
    /// Las naves de ejemplo del menu se lanzan sin pasar por el editor, asi que
    /// el juego sin carrera no queda frenado por esta regla.
    /// </summary>
    private bool ReportCareerGate()
    {
        const string blockedPart = "engine_hawk";

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-carrera-{System.Environment.ProcessId}");

        Vessel previousVessel = _vessel;
        CareerState previousCareer = _career;
        string previousDesign = _designPath;
        Vessel? previousPending = GameFlow.PendingVessel;

        _designPath = System.IO.Path.Combine(folder, "diseno.json");

        try
        {
            _career = CareerRules.NewCareer();
            _vessel = new Vessel("Prueba de carrera");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            _vessel.AddPart(PartCatalog.Require(blockedPart), 0, -2);

            // La estructura tiene que estar bien: si no, el rechazo vendria del
            // armado y no de la carrera, que es lo que se mide aca.
            bool structureOk = _vessel.Validate().IsValid;

            // Un centinela marca si el lanzamiento llego a cambiar el destino
            // del vuelo. La carrera no gasta fondos al rechazar.
            var sentinel = new Vessel("Centinela");
            GameFlow.PendingVessel = sentinel;
            double fundsBefore = _career.Funds;
            _notice = string.Empty;

            PressKey(Key.Enter);

            bool blocked = ReferenceEquals(GameFlow.PendingVessel, sentinel)
                           && _notice.Contains(blockedPart)
                           && _notice.Contains("no está desbloqueada")
                           && System.Math.Abs(_career.Funds - fundsBefore) < 1e-6;

            // Comprada la pieza, la misma nave deja de estar bloqueada.
            bool bought = CareerRules.Buy(_career, blockedPart).Success;
            bool allowed = bought && CareerLaunchRejection().Length == 0;

            GD.Print($"EDITORTEST carrera estructura={structureOk} bloqueado={blocked} " +
                     $"comprada={bought} permitido={allowed} aviso=\"{_notice}\"");

            return structureOk && blocked && allowed;
        }
        finally
        {
            _vessel = previousVessel;
            _career = previousCareer;
            _designPath = previousDesign;
            GameFlow.PendingVessel = previousPending;

            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// El aviso de lanzamiento tiene que decir la verdad. Lanzar se permite
    /// igual —hay disenos de prueba que no vuelan a proposito— pero si la nave
    /// no es volable el texto lo dice y nombra lo que falta, en lugar de
    /// anunciar que esta lista. Se arman cinco naves con el mismo camino que
    /// usa el jugador y se lee la linea de estado, que es lo que el jugador ve.
    /// </summary>
    private bool ReportFlyableNotice()
    {
        Vessel previousVessel = _vessel;
        string previousNotice = _notice;

        try
        {
            // 1. Sin motor: capsula y tanque. Estructura valida y combustible
            //    de sobra; lo unico que falta es el motor.
            _vessel = new Vessel("Sin motor");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, -2);

            bool noEngineStructure = _vessel.Validate().IsValid;
            string noEngineText = StatusText();
            bool noEngineOk = noEngineText.Contains("No vuela: falta un motor")
                              && !noEngineText.Contains("Listo para lanzar");

            // 2. Sin combustible: capsula y motor, sin tanque. El motor no
            //    lleva combustible propio en el catalogo.
            _vessel = new Vessel("Sin combustible");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);

            bool noFuelStructure = _vessel.Validate().IsValid;
            string noFuelText = StatusText();
            bool noFuelOk = noFuelText.Contains("No vuela: falta combustible")
                            && !noFuelText.Contains("Listo para lanzar");

            // 3. Sin motor ni combustible: una capsula sola nombra las dos cosas.
            _vessel = new Vessel("Sola");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

            bool aloneStructure = _vessel.Validate().IsValid;
            bool aloneOk = StatusText().Contains("No vuela: falta un motor y combustible");

            // 4. Volable: la nave que si vuela conserva el aviso de siempre, para
            //    no cambiar lo que ya funcionaba.
            _vessel = new Vessel("Volable");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);

            bool flyableStructure = _vessel.Validate().IsValid;
            string flyableText = StatusText();
            bool flyableOk = flyableText.Contains("Listo para lanzar con Enter.")
                             && !flyableText.Contains("No vuela");

            bool structureOk = noEngineStructure && noFuelStructure && aloneStructure && flyableStructure;

            // 5. Motor liquido seco con booster: la nave vuela con la carga del
            //    booster, asi que conserva el "Listo" y ademas nombra el motor
            //    liquido que se quedo sin combustible. Al quitar el booster no
            //    queda ninguna carga: el aviso nuevo desaparece y vuelve el de
            //    "falta combustible" de siempre.
            _vessel = new Vessel("Motor seco");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);
            PartInstance booster = _vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 0.5, -4);

            string dryText = StatusText();
            bool dryOk = dryText.Contains("Listo para lanzar con Enter.")
                         && dryText.Contains("el motor liquido no tiene combustible")
                         && !dryText.Contains("No vuela");

            _vessel.RemovePart(booster.Id);
            string noBoosterText = StatusText();
            bool noBoosterOk = !noBoosterText.Contains("el motor liquido no tiene combustible")
                               && noBoosterText.Contains("No vuela: falta combustible");

            // 6. Lanzar sigue permitido: la nave sin motor pasa los dos mismos
            //    controles que mira Launch antes de cambiar de escena, la
            //    estructura y la carrera. Aca no se pulsa Enter porque el
            //    lanzamiento guarda el diseno y cambia de escena.
            bool launchAllowed = noEngineStructure && CareerLaunchRejection().Length == 0;

            GD.Print($"EDITORTEST vuelo estructura={structureOk} sin_motor={noEngineOk} " +
                     $"sin_combustible={noFuelOk} ambas={aloneOk} volable={flyableOk} " +
                     $"motor_seco={dryOk} sin_booster={noBoosterOk} lanzable={launchAllowed} " +
                     $"aviso_sin_motor=\"{StructureLine(noEngineText)}\" " +
                     $"aviso_motor_seco=\"{StructureLine(dryText)}\"");

            return structureOk && noEngineOk && noFuelOk && aloneOk && flyableOk
                   && dryOk && noBoosterOk && launchAllowed;
        }
        finally
        {
            _vessel = previousVessel;
            _notice = previousNotice;
        }
    }

    /// <summary>
    /// La ficha de la pieza elegida informa el delta-v que rinde su propio
    /// propelente con su propio motor, con la misma unidad y el mismo redondeo
    /// que el delta-v de la nave. La cifra se contrasta contra la cuenta de
    /// Tsiolkovsky con los valores del catalogo, no contra la propiedad que la
    /// ficha lee, para que un cambio en cualquiera de las dos se note.
    ///
    /// El numero solo existe cuando la pieza es motor y tanque a la vez. El
    /// separador, que no empuja ni guarda combustible, no puede mostrar una
    /// cifra: la ficha dice el motivo en lugar de un cero, que se leeria como
    /// "esta pieza no aporta nada al vuelo".
    /// </summary>
    private bool ReportPartDeltaVNotice()
    {
        PartDefinition previousSelection = _selected;
        string previousNotice = _notice;

        try
        {
            // 1. Booster solido: 225 s * 9,8 m/s2 * ln(10 t / 2 t) = 3548,8 m/s.
            //    Su grano de 8 t sobre 2 t secas es el unico caso del catalogo
            //    que declara empuje y combustible en la misma pieza.
            _selected = PartCatalog.Require("booster_solid_1x2");

            double expected = 225.0 * 9.8 * System.Math.Log(10.0 / 2.0);
            string expectedText = $"delta-v propio {expected:0} m/s sin carga";
            string boosterText = StatusText();
            bool boosterOk = boosterText.Contains(expectedText)
                             // La ficha conserva lo que ya decia: la pieza y su
                             // estado de desbloqueo siguen en la misma linea.
                             && boosterText.Contains("Pieza: Booster")
                             && boosterText.Contains("desbloqueada");

            // 2. Separador: sin empuje y sin capacidad, la cifra no aparece y el
            //    motivo si. Tampoco puede quedar el sufijo de la cifra, que es
            //    lo que delataria un 0 m/s disfrazado.
            _selected = PartCatalog.Require("decoupler_2x1");

            string separatorText = StatusText();
            bool separatorOk = separatorText.Contains("delta-v propio: solo en un motor con tanque propio")
                               && !separatorText.Contains(" m/s sin carga");

            GD.Print($"EDITORTEST ficha_deltav booster={boosterOk} separador={separatorOk} " +
                     $"cifra=\"{expectedText}\"");

            return boosterOk && separatorOk;
        }
        finally
        {
            _selected = previousSelection;
            _notice = previousNotice;
        }
    }

    /// <summary>
    /// Palabras castellanas que la barra y los avisos del editor no pueden
    /// mostrar con el idioma en ingles (item 426). Son los literales del bloque
    /// que el jugador ve al construir: pieza, simetria, desbloqueo, familia,
    /// delta-v, fondos, mejoras, tutorial, masa, etapas, validez, los avisos de
    /// lanzamiento y del diseno y la franja de teclas.
    ///
    /// No estan los nombres de las piezas: son datos del catalogo y se escriben
    /// igual en los dos idiomas. Los pasos del tutorial ya se traducen (item 555)
    /// y no hace falta vigilarlos. En la comparacion se ignoran mayusculas y
    /// minusculas, que es lo que permite vigilar el titulo `PIEZAS` sin
    /// confundirlo con una pieza.
    /// </summary>
    private static readonly string[] EditorSpanishWords =
    {
        "PIEZAS",
        "Pieza:",
        "rotacion",
        "simetria",
        "desbloqueada",
        "requiere la mejora",
        "bloqueada",
        "familia:",
        "delta-v propio",
        "sin carga",
        "Fondos:",
        "misiones",
        "Mejoras:",
        "ninguna comprada",
        "Tutorial de construccion",
        "completado",
        "piezas",
        "masa ",
        "etapas",
        "ESTRUCTURA",
        "Listo para lanzar",
        "No vuela",
        "falta ",
        "combustible",
        "un motor",
        "Se puede lanzar igual",
        "Clic izquierdo",
        "clic derecho",
        "guardar diseno",
        "tienda de mejoras",
        "No se puede comprar",
        "Compraste",
        "no esta desbloqueada",
        "se desbloquea con la mejora",
        "No se puede lanzar",
        "Diseno guardado",
        "Diseno cargado",
        "Todavia no hay ningun diseno",
        "No se pudo",
        "abrila con F7",
    };

    /// <summary>
    /// Arranques en ingles que la barra y los avisos tienen que mostrar, leidos
    /// de la tabla con el idioma ya en ingles: el trozo literal con el que
    /// arranca cada frase, que es lo primero que lee el jugador. No es una lista
    /// de palabras escrita a mano, asi que si una clave cambia de redaccion la
    /// guarda la sigue y no queda vigilando una cadena vieja.
    /// </summary>
    private static string[] EditorEnglishWords()
    {
        string[] keys =
        {
            "editor.palette",
            "editor.status.part",
            "editor.symmetry.on",
            "editor.part.unlocked",
            "editor.deltav.own",
            "editor.status.funds",
            "editor.status.upgrades",
            "editor.status.upgrades.none",
            "editor.tutorial.done",
            "editor.status.ship",
            "editor.state.valid",
            "editor.launch.ready",
            "editor.launch.dry",
            "editor.launch.missing",
            "editor.keys.strip",
            "editor.notice.designSaved",
            "editor.notice.designLoaded",
            "editor.notice.designMissing",
            "editor.structure.empty",
        };

        // Se pide con el idioma en ingles y se devuelve el que estaba: la guarda
        // no depende de en que idioma la llamen.
        Language current = Localization.Current;
        Localization.SetLanguage(Language.English);

        string[] words = keys.Select(OpeningOf).Distinct().ToArray();

        Localization.SetLanguage(current);

        return words;
    }

    /// <summary>
    /// Primer trozo literal del texto de una clave: lo que hay antes de la
    /// primera llave, o lo que sigue al primer cierre cuando la frase arranca
    /// con una cifra ("{0} parts   mass {1}" empieza en "parts   mass").
    /// </summary>
    private static string OpeningOf(string key)
    {
        foreach (string piece in Localization.Get(key).Split('{'))
        {
            int close = piece.IndexOf('}');
            string literal = (close >= 0 ? piece[(close + 1)..] : piece).Trim();

            if (literal.Length >= 4)
            {
                return literal;
            }
        }

        return Localization.Get(key);
    }

    /// <summary>Un texto de varios renglones en una sola linea para la consola.</summary>
    private static string Flatten(string text) => text.Replace("\n", " / ");

    /// <summary>
    /// La barra y los avisos del editor en ingles (item 426).
    ///
    /// Se mide el texto que el jugador ve al construir: el titulo de la paleta,
    /// la barra de estado entera —pieza, simetria, desbloqueo, fondos, mejoras,
    /// tutorial, masa, etapas y delta-v—, los tres avisos de lanzamiento y los
    /// tres del diseno. Cada medida se toma en espanol, en ingles y otra vez en
    /// espanol: la tercera tiene que ser igual a la primera, que es el texto que
    /// el jugador ya leia.
    ///
    /// No entran los nombres de las piezas: son datos del catalogo. Los pasos del
    /// tutorial si entran desde el item 555, porque ahora siguen al idioma, y el
    /// motivo de <c>StructureReport</c> desde el 572, porque tambien sale de la
    /// tabla: se mide sobre la nave vacia. Tampoco entran los motivos de
    /// <c>CareerRules</c> ni el panel de la tienda de mejoras: la nave y la pieza
    /// se eligen para que no aparezcan en el texto medido, y la tienda es otro
    /// bloque.
    /// </summary>
    private bool ReportEnglishTexts()
    {
        Language previousLanguage = Localization.Current;
        var found = new List<string>();
        var english = new List<string>();

        Vessel previousVessel = _vessel;
        PartDefinition previousSelection = _selected;
        string previousNotice = _notice;
        string previousDesign = _designPath;
        CareerState previousCareer = _career;

        string folder = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), $"ors-editor-idioma-{System.Environment.ProcessId}");

        bool restored;
        string englishBar;
        bool motivoOk;

        try
        {
            // 1. La barra: nave volable y una pieza del conjunto inicial. La
            //    carrera es nueva para que la linea de mejoras no arrastre los
            //    nombres de las mejoras compradas: esos son datos del arbol y se
            //    llaman igual en los dos idiomas, como los nombres de las piezas.
            _career = CareerRules.NewCareer();
            _vessel = new Vessel("Nave");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);
            _selected = PartCatalog.Require("tank_1x2");

            Localization.SetLanguage(Language.Spanish);
            string spanishBar = StatusText();
            string spanishTitle = _paletteTitle.Text;

            Localization.SetLanguage(Language.English);
            englishBar = StatusText();
            english.Add(englishBar);
            english.Add(_paletteTitle.Text);

            Localization.SetLanguage(Language.Spanish);
            restored = StatusText() == spanishBar && _paletteTitle.Text == spanishTitle;

            // 2. Los tres avisos de lanzamiento, cada uno con la nave que lo
            //    produce y por el mismo camino que el jugador: la linea de estado.
            Localization.SetLanguage(Language.English);

            _vessel = new Vessel("Nave");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);
            _vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 0.5, -4);
            english.Add(StatusText());

            _vessel = new Vessel("Nave");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            english.Add(StatusText());

            // 2b. El motivo de la nave vacia (item 572, defecto 3 de la tercera
            //     pasada de C08). Nace en el nucleo (`PartStructure`) y lo
            //     imprime esta barra, asi que con el idioma en ingles tiene que
            //     salir de la tabla; en espanol tiene que ser la frase que el
            //     jugador ya leia, con la estructura invalida delante.
            Localization.SetLanguage(Language.Spanish);
            _vessel = new Vessel("Nave");
            string spanishEmpty = StructureLine(StatusText());

            Localization.SetLanguage(Language.English);
            string englishBarEmpty = StatusText();
            english.Add(englishBarEmpty);
            string englishEmpty = StructureLine(englishBarEmpty);

            motivoOk = string.Equals(
                spanishEmpty,
                "ESTRUCTURA INVALIDA: La nave no tiene piezas.",
                System.StringComparison.Ordinal);

            // El paso 3 guarda y carga un diseno, y un diseno sin piezas no se
            // puede cargar (`VesselDesignStore` lo rechaza): vuelve la nave del
            // paso 2.
            _vessel = new Vessel("Nave");
            _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

            // 3. Los tres avisos del diseno, con las teclas del jugador y una
            //    carpeta temporal que este metodo borra al terminar.
            _designPath = System.IO.Path.Combine(folder, "diseno.json");
            PressKey(Key.F5);
            english.Add(_notice);

            PressKey(Key.F9);
            english.Add(_notice);

            _designPath = System.IO.Path.Combine(folder, "no-existe.json");
            PressKey(Key.F9);
            english.Add(_notice);

            string measured = string.Join("\n", english);

            foreach (string word in EditorSpanishWords)
            {
                if (measured.Contains(word, System.StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(word);
                }
            }

            string[] missing = EditorEnglishWords()
                .Where(word => !measured.Contains(word, System.StringComparison.Ordinal))
                .ToArray();

            bool ok = found.Count == 0 && missing.Length == 0 && restored && motivoOk;

            GD.Print($"EDITORTEST ingles_editor medidas={english.Count} " +
                     $"restan_espanol={(found.Count == 0 ? "ninguna" : string.Join(" | ", found))} " +
                     $"faltan_ingles={(missing.Length == 0 ? "ninguna" : string.Join(" | ", missing))} " +
                     $"restaurado_espanol={restored} motivo_vacio={motivoOk} ok={ok}");
            GD.Print($"EDITORTEST ingles_editor barra=\"{Flatten(englishBar)}\"");
            GD.Print($"EDITORTEST ingles_editor motivo_es=\"{Flatten(spanishEmpty)}\" " +
                     $"motivo_en=\"{Flatten(englishEmpty)}\"");

            return ok;
        }
        finally
        {
            _vessel = previousVessel;
            _selected = previousSelection;
            _notice = previousNotice;
            _designPath = previousDesign;
            _career = previousCareer;
            Localization.SetLanguage(previousLanguage);

            if (System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// Linea de estado del aviso de lanzamiento, sin el resto del panel. El
    /// arranque sale de la tabla, asi la misma linea se encuentra en los dos
    /// idiomas.
    /// </summary>
    private static string StructureLine(string status)
        => status.Split('\n')
                 .FirstOrDefault(line =>
                     line.StartsWith(Localization.Get("editor.state.valid"), System.StringComparison.Ordinal)
                     || line.StartsWith(Localization.Get("editor.state.invalid"), System.StringComparison.Ordinal))
           ?? status;

    /// <summary>
    /// Vuelve a escribir las etiquetas fijas del editor desde la tabla: hoy el
    /// titulo de la paleta. La llama el arranque despues de aplicar el idioma
    /// guardado, y cada actualizacion de la barra, para que un cambio de idioma
    /// no deje una palabra en el anterior.
    /// </summary>
    private void RefreshTexts()
    {
        _paletteTitle.Text = Localization.Get("editor.atlas.title");
        RefreshAtlasCatalog();
    }

    /// <summary>
    /// Reevalua la linea de estado sobre la nave actual y devuelve el texto
    /// completo, que es lo que ve el jugador en el panel.
    /// </summary>
    private string StatusText()
    {
        _notice = string.Empty;
        UpdateStatus();
        return _status.Text;
    }

    private void BuildPalette()
    {
        BuildAtlasControls();
        var scroll = _catalogScroll = new ScrollContainer
        {
            Position = new Vector2(12, 108),

            // La paleta se ensancha a lo que mide su etiqueta mas larga
            // (`Tuberia de combustible 1x1`, 222 px) mas el ancho de la barra
            // vertical: 240 deja 6 px de aire a la izquierda de esa barra. Con
            // 210 no entraba, el pedido horizontal sobraba y la barra resultante
            // se dibujaba encima de la ultima fila visible, cortando
            // `Estructura 1x4` (defecto V4 de
            // `analisis/C08-VENTANA-RESULTADO.md`; lo mide `EDITORTEST
            // medidas_pantalla`). La barra de estado arranca en 264 para dejar
            // 12 px entre los dos bloques.
            CustomMinimumSize = new Vector2(240, GetViewportRect().Size.Y - 361),
            Size = new Vector2(240, GetViewportRect().Size.Y - 361),

            // Sin barra horizontal: la columna mide lo que el boton y no hay
            // nada que desplazar a lo ancho. Con la barra permitida, la caja le
            // sumaba su alto al contenido y estiraba los botones mas alla de si
            // misma, justo donde la barra los tapaba.
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };

        var column = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(190, 0),

            // La columna mide lo que el boton y no se estira al ancho de la
            // caja: estirada, el ScrollContainer la dejaba debajo de su barra
            // vertical.
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
        };

        _atlasEmpty = new Label { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(_atlasEmpty);

        foreach (PartCategory category in System.Enum.GetValues<PartCategory>())
        {
            var parts = PartCatalog.ByCategory(category).ToList();
            if (parts.Count == 0)
            {
                continue;
            }

            var header = new Label { Text = category.ToString(), MouseFilter = Control.MouseFilterEnum.Ignore };
            header.AddThemeFontSizeOverride("font_size", 15);
            header.AddThemeColorOverride("font_color", new Color("#e1eef9"));
            column.AddChild(header);
            _atlasHeaders.Add((header, category));

            // El ancho del catálogo es una medida de la huella sin girar,
            // no el diámetro de un puerto ni garantía de unión.
            foreach (var group in parts.GroupBy(part => part.Width).OrderBy(group => group.Key))
            {
                var widthHeader = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
                widthHeader.AddThemeFontSizeOverride("font_size", 12);
                widthHeader.AddThemeColorOverride("font_color", new Color("#9fc4d7"));
                column.AddChild(widthHeader);
                _atlasWidthGroups.Add((widthHeader, category, group.Key));

                foreach (PartDefinition part in group.OrderBy(part => part.Height))
                {
                    Button button = PartButton(part);
                    _paletteButtons.Add(button);
                    _atlasRows.Add((part, button, widthHeader));
                    column.AddChild(button);
                }
            }
        }

        scroll.AddChild(column);
        _paletteScroll = scroll;
        AddChild(scroll);
    }

    /// <summary>
    /// Botón de catálogo: permite inspeccionar y seleccionar piezas disponibles sin comprar.
    /// </summary>
    private Button PartButton(PartDefinition part)
    {
        var button = new Button
        {
            Text = part.DisplayName,
            FocusMode = Control.FocusModeEnum.None,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ToggleMode = false,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = new Vector2(214, 26),
        };

        button.Pressed += () =>
        {
            InspectAtlasPart(part);
        };

        return button;
    }

    /// <summary>
    /// Agrupa las piezas de una categoria por familia de variantes, en el orden
    /// en que aparecen. El nombre es nulo cuando la pieza va suelta: una familia
    /// de una sola variante no lleva encabezado.
    /// </summary>
    private static List<(string? FamilyName, List<PartDefinition> Parts)> GroupByFamily(
        IReadOnlyList<PartDefinition> parts)
    {
        var groups = new List<(string? FamilyName, List<PartDefinition> Parts)>();
        var emitted = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        foreach (PartDefinition part in parts)
        {
            IReadOnlyList<PartVariant> family = PartVariants.For(part.Id);

            if (family.Count <= 1)
            {
                groups.Add((null, new List<PartDefinition> { part }));
                continue;
            }

            // Todas las variantes comparten familia: se emiten una sola vez, en
            // la posicion de la primera que aparece en la categoria.
            if (!emitted.Add(family[0].BasePartId))
            {
                continue;
            }

            var variants = new List<PartDefinition>(family.Count);
            foreach (PartVariant variant in family)
            {
                PartDefinition? definition = PartCatalog.Find(variant.Id);

                if (definition is not null)
                {
                    variants.Add(definition);
                }
            }

            // Una familia cuyas piezas no estuvieran en esta categoria no es un
            // caso real, porque la familia se arma por prefijo y categoria. Si
            // pasara, la pieza se muestra suelta antes que quedar sin boton.
            if (variants.Count == 0)
            {
                variants.Add(part);
            }

            groups.Add((variants.Count > 1 ? FamilyNameOf(family) : null, variants));
        }

        return groups;
    }

    /// <summary>
    /// Nombre de la familia para el encabezado: el prefijo comun de los nombres
    /// de sus variantes, cortado en el ultimo espacio para no dejar media
    /// palabra. Asi "Tanque 1×2" y "Tanque 4×8" dan "Tanque", y "Motor Hawk" y
    /// "Motor Titan" dan "Motor".
    /// </summary>
    private static string FamilyNameOf(IReadOnlyList<PartVariant> family)
    {
        string common = family[0].DisplayName;

        for (int i = 1; i < family.Count && common.Length > 0; i++)
        {
            string name = family[i].DisplayName;
            int shared = 0;

            while (shared < common.Length && shared < name.Length && common[shared] == name[shared])
            {
                shared++;
            }

            common = common[..shared];
        }

        int cut = common.LastIndexOf(' ');
        if (cut > 0)
        {
            common = common[..cut];
        }

        common = common.Trim();
        return common.Length > 0 ? common : family[0].DisplayName;
    }

    /// <summary>Carga la carrera del disco; si no existe, arranca una nueva.</summary>
    private void LoadCareer()
    {
        if (!System.IO.File.Exists(_careerPath))
        {
            _career = CareerRules.NewCareer();
            return;
        }

        try
        {
            _career = CareerState.FromJson(System.IO.File.ReadAllText(_careerPath));
        }
        catch (System.Exception error)
        {
            // Una carrera ilegible no puede dejar el editor sin piezas: se
            // arranca de cero y se avisa, en lugar de romper el editor.
            _career = CareerRules.NewCareer();
            _notice = string.Format(Localization.Get("editor.notice.careerRead"), error.Message);
            return;
        }

        // Las mejoras se cargan solo sobre una carrera que si existia: el
        // progreso de un archivo viejo no puede regalar compras en una carrera
        // nueva.
        LoadUpgrades();
    }

    private bool SaveCareer()
    {
        try
        {
            _career.SaveFile(_careerPath);
            _palettePurchaseSavePending = false;
            return true;
        }
        catch (System.Exception error)
        {
            _notice = string.Format(Localization.Get("editor.notice.careerSave"), error.Message);
            return false;
        }
    }

    /// <summary>
    /// Carga las mejoras compradas, que viven en un archivo propio al lado de la
    /// carrera. Un archivo ilegible deja la carrera sin mejoras y avisa, en
    /// lugar de romper el editor.
    /// </summary>
    private void LoadUpgrades()
    {
        try
        {
            ReadUpgrades(_career, _upgradePath);
        }
        catch (System.Exception error) when (error is CareerException or System.IO.IOException)
        {
            _notice = string.Format(Localization.Get("editor.notice.upgradesRead"), error.Message);
        }
    }

    private void SaveUpgrades()
    {
        try
        {
            WriteUpgrades(_career, _upgradePath);
        }
        catch (System.Exception error)
        {
            _notice = string.Format(Localization.Get("editor.notice.upgradesSave"), error.Message);
        }
    }

    /// <summary>
    /// Guarda todo lo que cambia una compra: los fondos viven en el archivo de
    /// carrera, las mejoras en el suyo y el progreso de desafios en el tercero.
    /// Guardar solo uno regalaria mejoras al reiniciar, o perderia los desafios
    /// que el vuelo ya habia cumplido.
    /// </summary>
    private void SaveProgress()
    {
        SaveCareer();
        SaveUpgrades();
        SaveChallenges();
    }

    /// <summary>
    /// Carga el progreso de desafios, que vive en su archivo al lado de la
    /// carrera. Un archivo ilegible deja el progreso vacio y avisa, en lugar de
    /// romper el editor.
    /// </summary>
    private void LoadChallenges()
    {
        _challenges = new ChallengeProgress();

        if (!System.IO.File.Exists(_challengePath))
        {
            return;
        }

        try
        {
            _challenges = ChallengeProgress.FromJson(System.IO.File.ReadAllText(_challengePath));
        }
        catch (System.Exception error) when (error is ChallengeException or System.IO.IOException)
        {
            _challenges = new ChallengeProgress();
            _notice = string.Format(Localization.Get("editor.notice.challengesRead"), error.Message);
        }
    }

    /// <summary>Escribe el progreso de desafios tal como lo dejo el vuelo.</summary>
    private void SaveChallenges()
    {
        try
        {
            PlayerFile.Write(_challengePath, _challenges.ToJson());
        }
        catch (System.Exception error)
        {
            _notice = string.Format(Localization.Get("editor.notice.challengesSave"), error.Message);
        }
    }

    /// <summary>Asocia a la carrera las mejoras del archivo indicado, si existe.</summary>
    private static void ReadUpgrades(CareerState career, string path)
    {
        if (!System.IO.File.Exists(path))
        {
            return;
        }

        CareerUpgrades.FromJson(System.IO.File.ReadAllText(path), career);
    }

    /// <summary>Escribe las mejoras de la carrera en el archivo indicado.</summary>
    private static void WriteUpgrades(CareerState career, string path)
    {
        PlayerFile.Write(path, CareerUpgrades.ToJson(career));
    }

    /// <summary>
    /// Crea la tienda de mejoras y la deja cerrada hasta que se pulse F7. La
    /// tienda compra sobre la misma carrera que usa la paleta y avisa cada
    /// compra para que el editor sea el unico que escriba archivos.
    /// </summary>
    private void BuildShop()
    {
        _shop = new UpgradeShop();
        AddChild(_shop);
        _shop.Initialize(_career);
        _shop.Purchased += OnUpgradePurchased;
    }

    private void OnUpgradePurchased()
    {
        SaveProgress();
        UpdateStatus();
    }

    /// <summary>
    /// Autoriza la compra explícita o selecciona una pieza de la paleta ya disponible.
    /// </summary>
    private void SelectPart(PartDefinition part)
    {
        _notice = string.Empty;
        if (WorkshopActive)
        {
            _selected = part;
            UpdateStatus();
            return;
        }

        if (!CareerRules.IsUnlocked(_career, part.Id))
        {
            UnlockResult purchase = CareerRules.Buy(_career, part.Id);

            if (!purchase.Success)
            {
                _notice = string.Format(
                    Localization.Get("editor.notice.buyFailed"), part.DisplayName, purchase.Rejection);
                UpdateStatus();
                return;
            }

            if (SaveCareer())
            {
                _notice = string.Format(
                    Localization.Get("editor.notice.bought"),
                    part.DisplayName,
                    CareerRules.PriceOf(part.Id));
            }
            else
            {
                _palettePurchaseSavePending = true;
                _notice = Localization.Get("editor.notice.purchaseSaveFailedRetry");
            }
        }
        else if (_palettePurchaseSavePending)
        {
            // Entro al estado de esta sesion: reintentar guardarlo sin volver a cobrar.
            _notice = Localization.Get(SaveCareer()
                ? "editor.notice.purchaseSaved"
                : "editor.notice.purchaseSaveFailedRetry");
        }

        _selected = part;
        LeaveMountedSelection();
        UpdateStatus();
    }

    private void BuildStatus()
    {
        // El texto reunido alimenta los bancos de traducción y de estado;
        // el jugador ve la versión compacta y abre el resto a demanda.
        _status = new Label
        {
            Visible = false,
            // La columna de estado arranca donde termina la paleta mas 12 px de
            // aire: con la paleta en 240 (12..252) el margen derecho sigue en
            // 12 px al ancho del viewport.
            Position = new Vector2(264, 12),
            Size = new Vector2(GetViewportRect().Size.X - 276, 120),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };

        _status.AddThemeFontSizeOverride("font_size", 15);
        _status.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        _status.AddThemeConstantOverride("outline_size", 4);
        AddChild(_status);
        BuildClearDeck();
    }

    /// <summary>
    /// Aviso del panel cuando la estructura esta bien. Lanzar se permite
    /// siempre —hay disenos de prueba que no vuelan a proposito— pero el texto
    /// tiene que decir la verdad: si la nave no es volable, nombra lo que falta
    /// en lugar de anunciar que esta lista.
    ///
    /// La nave puede volar y aun asi tener un motor liquido seco, porque un
    /// booster solido la despega con su propia carga. Ese caso conserva el
    /// "Listo" y agrega el aviso del motor sin combustible
    /// (<see cref="Vessel.HasDryLiquidEngine"/>), que es una pregunta distinta de
    /// <see cref="Vessel.IsFlyable"/>.
    /// </summary>
    private string LaunchNotice()
    {
        if (_vessel.IsFlyable)
        {
            return Localization.Get(
                _vessel.HasDryLiquidEngine ? "editor.launch.dry" : "editor.launch.ready");
        }

        var missing = new List<string>();

        if (!_vessel.HasAttachedEngine)
        {
            missing.Add(Localization.Get("editor.launch.engine"));
        }

        if (!_vessel.HasFuel)
        {
            missing.Add(Localization.Get("editor.launch.fuel"));
        }

        return string.Format(
            Localization.Get("editor.launch.missing"),
            string.Join(Localization.Get("editor.launch.and"), missing));
    }

    private void UpdateStatus()
    {
        // Las etiquetas fijas —hoy el titulo de la paleta— se reescriben desde la
        // tabla con cada cambio de la nave: si el idioma cambia, no queda una
        // palabra en el idioma anterior.
        RefreshTexts();
        RefreshConstructionUndo();

        StructureReport report = _vessel.Validate();
        UpdateCornerJoins(report);
        UpdateStagePreview(report);
        UpdateStageDraft(report);
        RefreshLocalWorkshop();
        RefreshMountedRotation();

        // El tutorial de construccion avanza solo: se reevalua sobre la nave
        // actual cada vez que cambia algo, y muestra unicamente el paso que toca.
        _buildTutorial = BuildTutorial.Evaluate(_buildTutorial, _vessel);

        // El progreso completado viaja en la partida: se marca una sola vez, al
        // cerrar el ultimo paso, y una partida que ya lo trae no lo vuelve a
        // empezar en la sesion siguiente.
        if (!WorkshopActive && _buildTutorial.IsComplete && !_buildTutorialRecorded)
        {
            _buildTutorialRecorded = true;
            GameFlow.CompleteTutorial(BuildTutorial.TutorialId);
        }

        bool buildDone = _buildTutorial.IsComplete
                         || GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId);

        string tutorial = WorkshopActive
            ? WorkshopText("Taller local · prueba sin carrera ni partida normal.", "Local workshop · no career or regular saves.")
            : buildDone
            ? Localization.Get("editor.tutorial.done")
            : string.Format(
                Localization.Get("editor.tutorial.step"),
                _buildTutorial.CompletedStepIds.Count + 1,
                _buildTutorial.Steps.Count,
                _buildTutorial.Current!.Title,
                _buildTutorial.Current!.Hint);

        string state = Localization.Get(report.IsValid ? "editor.state.valid" : "editor.state.invalid");
        string details = WorkshopActive && report.IsValid
            ? WorkshopText("Usa Vuelo libre para probar; Enter no abre carrera.", "Use Free flight to test; Enter does not open career.")
            : StageDraftActive ? Localization.Get("editor.stageDraft.launchPaused") : report.IsValid
            ? _launchSaveRefused ? Localization.Get("editor.launch.saveRequired") : LaunchNotice()
            : string.Join("\n", report.Errors);
        string symmetry = Localization.Get(_symmetry ? "editor.symmetry.on" : "editor.symmetry.off");
        bool _isUnlocked = WorkshopActive || CareerRules.IsUnlocked(_career, _selected.Id);
        CareerUpgrade? gate = _isUnlocked ? null : UpgradeTree.UpgradeForPart(_selected.Id);
        int price = _isUnlocked || gate is not null ? 0 : CareerRules.PriceOf(_selected.Id);

        // La pieza elegida puede ser una variante de una familia: se avisa
        // cuantas tiene, que es lo mismo que la paleta muestra agrupado.
        IReadOnlyList<PartVariant> family = PartVariants.For(_selected.Id);
        string familyNote = family.Count > 1
            ? string.Format(Localization.Get("editor.part.family"), family.Count)
            : string.Empty;

        string unlock = _isUnlocked
            ? Localization.Get("editor.part.unlocked")
            : gate is not null
                ? string.Format(Localization.Get("editor.part.upgrade"), gate.Name)
                : string.Format(Localization.Get("editor.part.locked"), price);

        // El aviso se separa de la ficha con un salto de linea de C#, no con la
        // secuencia de otro lenguaje: escrito de la otra forma, el separador se
        // imprime en pantalla entre el aviso y la primera linea de estado.
        // Una reselección de paleta puede limpiar _notice al soltar Enter.
        string notice = _launchSaveRefused ? Localization.Get("editor.notice.launchSaveRetry") : _notice;
        string selectedInfo = string.Format(
                Localization.Get("editor.status.part"),
                _selected.DisplayName,
                _rotation * 90,
                symmetry,
                unlock) +
            familyNote +
            $"{PartDeltaVText(_selected)}\n" +
            SelectedFuelPreview(report);
        string keys = WorkshopActive ? WorkshopText("F5 guardar taller · F9 reabrir · Salir del taller vuelve al plano normal.",
                "F5 save workshop · F9 reopen · Leave workshop returns to the regular blueprint.")
                : Localization.Get(StageDraftActive ? "editor.stageDraft.keys" : "editor.keys.strip");
        _status.Text = (notice.Length > 0 ? notice + "\n" : string.Empty) + selectedInfo +
            string.Format(
                Localization.Get("editor.status.funds"), _career.Funds, _career.CompletedMissions) + "\n" +
            string.Format(Localization.Get("editor.status.upgrades"), PurchasedUpgradesLine()) + "\n" +
            $"{tutorial}\n" +
            string.Format(
                Localization.Get("editor.status.ship"),
                _vessel.Parts.Count,
                _vessel.TotalMass,
                _vessel.Stages.Count,
                _vessel.DeltaV) + "\n" +
            $"{state}: {details}\n" +
            (_cornerJoins.Count == 0 ? string.Empty :
                string.Format(Localization.Get("editor.structure.cornerAdvice"), _cornerJoins.Count) + "\n") +
            keys;

        RefreshClearDeck(report, state, details, notice, tutorial, selectedInfo, keys);
        LayoutMountedContext();

        if (report.IsValid && !_launchSaveRefused)
        {
            _status.Modulate = new Color(0.7f, 1.0f, 0.7f);
        }
        else
        {
            _status.Modulate = new Color(1.0f, 0.75f, 0.65f);
        }
    }

    /// <summary>
    /// Cola de la ficha con el delta-v propio de la pieza, o el motivo por el
    /// que no hay cifra.
    ///
    /// <see cref="PartDefinition.DeltaVCapacity"/> mide el delta-v ideal que
    /// rinde el propelente de la propia pieza con su propio motor, sin carga
    /// util: es el techo de la pieza sola, no lo que suma a la nave, y por eso
    /// la cifra lleva el "sin carga" al lado. La unidad y el redondeo son los
    /// del resto del panel (m/s, sin decimales, como el delta-v de la nave). La
    /// frase sale de la tabla: el orden de las palabras y la unidad son texto.
    /// </summary>
    private static string PartDeltaVText(PartDefinition part)
        => part.DeltaVCapacity > 0
            ? string.Format(Localization.Get("editor.deltav.own"), part.DeltaVCapacity)
            : "   " + Localization.Get("editor.deltav.none");

    /// <summary>
    /// Nombres de las mejoras compradas, para la linea de estado. Los nombres
    /// salen del arbol: el archivo guarda identificadores, no textos.
    /// </summary>
    private string PurchasedUpgradesLine()
    {
        IReadOnlyList<string> purchased = CareerUpgrades.Ids(_career);

        if (purchased.Count == 0)
        {
            return Localization.Get("editor.status.upgrades.none");
        }

        return string.Join(", ", purchased.Select(id => UpgradeTree.Find(id)?.Name ?? id));
    }

    // -----------------------------------------------------------------------
    // Entrada
    // -----------------------------------------------------------------------

    public override void _UnhandledInput(InputEvent @event)
    {
        if (HandleStageDraftInput(@event) || HandleWorkshopModal(@event)) return;

        if (@event is InputEventKey { Pressed: true } key)
        {
            if (_atlasSearch.HasFocus() || _atlasCategory.HasFocus() || _atlasWidth.HasFocus() || AtlasFilterPopupVisible)
            {
                if (key.Keycode == Key.Escape)
                {
                    _atlasSearch.ReleaseFocus();
                    _atlasCategory.ReleaseFocus();
                    _atlasWidth.ReleaseFocus();
                }
                GetViewport().SetInputAsHandled();
                return;
            }

            // F7 abre y cierra la tienda de mejoras; es la unica tecla que
            // funciona con la tienda abierta, junto con Esc para cerrarla.
            if (key.Keycode == Key.F7)
            {
                if (WorkshopActive)
                    return;
                _shop.Toggle();
                UpdateStatus();
                QueueRedraw();
                return;
            }

            // Con la tienda a la vista, el editor no interpreta sus atajos: Enter
            // no lanza ni R rota mientras el jugador esta comprando.
            if (_shop.IsOpen)
            {
                if (key.Keycode == Key.Escape)
                {
                    _shop.Close();
                    UpdateStatus();
                }

                return;
            }

            switch (key.Keycode)
            {
                case Key.F1:
                    ToggleBuildPopover(BuildPopover.Help);
                    return;

                case Key.F2:
                    ToggleBuildPopover(BuildPopover.Details);
                    return;

                case Key.F3:
                    ToggleStageShelf();
                    return;

                case Key.F4:
                    ToggleBuildPopover(BuildPopover.Menu);
                    return;

                case Key.R:
                    _rotation = (_rotation + 1) % 4;
                    UpdateStatus();
                    QueueRedraw();
                    return;

                case Key.X:
                    _symmetry = !_symmetry;
                    UpdateStatus();
                    QueueRedraw();
                    return;

                case Key.C:
                    PaintUnderPointer(_syntheticPointer);
                    return;

                case Key.Delete:
                    if (_vessel.Parts.Count > 0) RememberConstructionEdit();
                    _vessel = new Vessel("Nave");
                    _buildTutorial = BuildTutorial.Create();
                    UpdateStatus();
                    QueueRedraw();
                    return;

                case Key.Enter:
                    if (_c22ObservedEnter is int count)
                        _c22ObservedEnter = count + 1;
                    Launch();
                    return;

                case Key.F5:
                    SaveDesign();
                    return;

                case Key.F9:
                    TryLoadDesign(announce: true);
                    return;

                case Key.Escape:
                    if (LeaveMountedSelection())
                    {
                        RefreshMountedRotation();
                        QueueRedraw();
                        return;
                    }
                    if (WorkshopActive)
                    {
                        LeaveLocalWorkshop();
                        return;
                    }
                    // Volver al menu, no al vuelo: el editor es el punto de
                    // partida, y salir de el no debe lanzar una nave.
                    GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");
                    return;
            }
        }

        if (@event is InputEventMouseButton mouse && mouse.Pressed)
        {
            // El velo de la tienda tapa el editor, pero la entrada no manejada
            // podria llegar igual: con la tienda abierta no se construye.
            if (_shop.IsOpen)
            {
                return;
            }

            _atlasSearch.ReleaseFocus();
            _atlasCategory.ReleaseFocus();
            _atlasWidth.ReleaseFocus();
            Vec2d grid = ToGrid(mouse.Position);

            if (mouse.ButtonIndex == MouseButton.Left)
            {
                if (!SelectMountedAt(grid)) PlaceFromPointer(grid);
            }
            else if (mouse.ButtonIndex == MouseButton.Right && !_selectMounted)
            {
                RemoveAt(grid);
            }
        }
    }

    /// <summary>
    /// Aplica el preset de dificultad a la pieza antes de colocarla.
    ///
    /// El nivel sale de los ajustes y no de una partida en curso: <c>E</c> en
    /// vuelo abandona la partida (<c>docs/MANUAL.md:141</c>) y lanzar abre una
    /// nueva, cuyo mundo arma <see cref="Main.FactoryWorld"/> con esos mismos
    /// ajustes (<c>Main.cs:158</c>). Los dos lectores coinciden, y
    /// <see cref="ReportPartDifficulty"/> lo mide en cada corrida de
    /// <c>--editor-test</c>.
    ///
    /// Normal y Dificil dejan las piezas como el catalogo; Realista es el unico
    /// preset que cambia el ISP y la masa seca (<c>DifficultyPreset.cs:346-350</c>
    /// frente a <c>:368-371</c>). La copia escalada vive en la instancia y viaja
    /// al archivo con sus dos cifras propias, el ISP y la masa seca (item 494);
    /// sin ese dato, al releer la definicion volvia del catalogo y la nave
    /// perdia el escalado.
    /// </summary>
    private PartDefinition Scaled(PartDefinition part)
        => DifficultyPresets.For(GameFlow.Settings.Difficulty).Apply(part);

    private void Place(Vec2d grid)
    {
        double x = System.Math.Floor(grid.X);
        double y = System.Math.Floor(grid.Y);

        // La regla de la carrera: no se construye con lo que no esta comprado.
        if (!WorkshopActive && !CareerRules.IsUnlocked(_career, _selected.Id))
        {
            // Una pieza que entrega una mejora no se compra en la paleta: se
            // avisa cual es la mejora en lugar de mandar al jugador a un boton
            // que la rechazaria.
            CareerUpgrade? upgrade = UpgradeTree.UpgradeForPart(_selected.Id);
            _notice = upgrade is null
                ? string.Format(Localization.Get("editor.notice.locked"), _selected.DisplayName)
                : string.Format(Localization.Get("editor.notice.upgradeGate"), _selected.DisplayName, upgrade.Name);
            UpdateStatus();
            return;
        }

        RememberConstructionEdit();
        if (_symmetry)
        {
            _vessel.AddMirrored(Scaled(_selected), x, y, _rotation, axisX: 0.0);
        }
        else
        {
            _vessel.AddPart(Scaled(_selected), x, y, _rotation);
        }

        UpdateStatus();
        QueueRedraw();
    }

    private void RemoveAt(Vec2d grid)
    {
        PartInstance? target = PartAt(grid);

        if (target is not null)
        {
            RememberConstructionEdit();
            _vessel.RemovePart(target.Id);
            UpdateStatus();
            QueueRedraw();
        }
    }

    /// <summary>
    /// Pieza unida que cae bajo la celda de la rejilla, o <c>null</c> si la celda
    /// esta vacia. Es la misma consulta para borrar y para pintar: el jugador
    /// apunta a una pieza en los dos casos y las dos acciones no pueden elegir
    /// piezas distintas sobre la misma celda.
    /// </summary>
    private PartInstance? PartAt(Vec2d grid)
    {
        double x = System.Math.Floor(grid.X);
        double y = System.Math.Floor(grid.Y);

        PartInstance? target = null;

        foreach (PartInstance part in _vessel.Parts.Where(p => p.Attached))
        {
            GridRect rect = GridRect.Of(part);

            if (x >= rect.MinX - 0.001 && x < rect.MaxX + 0.001
                && y >= rect.MinY - 0.001 && y < rect.MaxY + 0.001)
            {
                target = part;
            }
        }

        return target;
    }

    /// <summary>
    /// Pinta la pieza que esta bajo el puntero con el siguiente color de la
    /// paleta y avisa cual quedo.
    ///
    /// Es la autoria del color por pieza: el dato (<see cref="PartInstance.CustomColor"/>)
    /// y su viaje al diseno y a la partida ya existian, y el editor ya lo pinta
    /// desde el item 440, pero nadie lo escribia. El ciclo incluye la vuelta al
    /// color del catalogo, asi que la misma tecla deshace la eleccion; no hay un
    /// segundo control para borrar un color que en realidad es "sin color
    /// propio". Sobre una celda vacia no inventa una pieza: lo dice y no toca la
    /// nave.
    /// </summary>
    private void PaintUnderPointer(Vector2? canvas = null)
    {
        Vector2 pointer = canvas ?? GetViewport().GetMousePosition();
        PartInstance? target = PartAt(ToGrid(pointer));

        if (target is null)
        {
            _notice = Localization.Get("editor.notice.colorMissing");
            UpdateStatus();
            QueueRedraw();
            return;
        }

        RememberConstructionEdit();
        target.CustomColor = PartColorPalette.Next(target.CustomColor);

        _notice = target.CustomColor is PartColor color
            ? string.Format(Localization.Get("editor.notice.colorPainted"), color.ToHex())
            : Localization.Get("editor.notice.colorCleared");

        UpdateStatus();
        QueueRedraw();
    }

    private void Launch()
    {
        if (WorkshopActive)
        {
            _notice = WorkshopText("El taller solo permite vuelo libre.", "The workshop only supports free flight.");
            UpdateStatus();
            return;
        }
        _launchSaveRefused = false;
        StructureReport report = _vessel.Validate();
        if (!report.IsValid)
        {
            UpdateStatus();
            return;
        }

        // La carrera se consulta al lanzar y no solo al colocar: la paleta ya
        // impide colocar una pieza bloqueada, pero un diseno cargado del disco
        // no pasa por ella. El motivo es el que devuelve el nucleo, para que
        // diga cual pieza falta en lugar de un "no se puede" sin salida.
        string careerRejection = CareerLaunchRejection();
        if (careerRejection.Length > 0)
        {
            _notice = string.Format(Localization.Get("editor.notice.launchRejected"), careerRejection);
            UpdateStatus();
            return;
        }

        // No deja el editor si no pudo conservar el cohete para reintentar.
        if (!SaveDesign(forLaunch: true))
            return;

        GameFlow.PrepareEditorLaunch(_vessel);
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    /// <summary>
    /// Motivo por el que la carrera no permite lanzar el diseno en construccion,
    /// o cadena vacia cuando lo permite. <see cref="CareerRules.CanBuild"/> mira
    /// el diseno entero de una vez: la paleta ya impide colocar una pieza
    /// bloqueada, pero un diseno cargado del disco no pasa por ella.
    /// </summary>
    private string CareerLaunchRejection()
        => CareerRules.CanBuild(
                _career,
                _vessel.Parts.Select(part => part.Definition.Id),
                out string rejection)
            ? string.Empty
            : rejection;

    /// <summary>Guarda el cohete actual como plano reutilizable y devuelve si se guardó.</summary>
    private bool SaveDesign(bool forLaunch = false)
    {
        if (WorkshopActive)
            return SaveWorkshop();
        bool saved = false;
        try
        {
            if (_savedStageDraft is { } previous)
            {
                _savedStageDraft = VesselDesignStore.SaveStageDraft(_vessel, _designPath, previous.TargetByRuntimePart, previous);
                // The commit allocates durable IDs; never restore a history entry
                // whose earlier runtime ID counter could subsequently reuse one.
                _constructionUndo = null;
            }
            else
                VesselDesignStore.Save(_vessel, _designPath);
            _notice = string.Format(Localization.Get("editor.notice.designSaved"), _vessel.Parts.Count);
            saved = true;
            _launchSaveRefused = false;
        }
        catch (System.Exception error)
        {
            _notice = string.Format(Localization.Get("editor.notice.designSaveFailed"), error.Message);
            _launchSaveRefused |= forLaunch;
        }

        UpdateStatus();
        return saved;
    }

    /// <summary>Carga el ultimo disenio guardado, si existe.</summary>
    private void TryLoadDesign(bool announce)
    {
        if (WorkshopActive)
        {
            LoadWorkshop(enter: false);
            return;
        }
        if (!System.IO.File.Exists(_designPath))
        {
            if (announce)
            {
                _notice = Localization.Get("editor.notice.designMissing");
                UpdateStatus();
            }

            return;
        }

        try
        {
            EditorBlueprint loaded = VesselDesignStore.LoadEditorFile(_designPath);
            _vessel = loaded.Model;
            _savedStageDraft = loaded.StageDraft;
            _constructionUndo = null;
            _notice = announce
                ? string.Format(Localization.Get("editor.notice.designLoaded"), loaded.Model.Parts.Count)
                : string.Empty;
        }
        catch (System.Exception error) when (error is DesignException or System.IO.IOException)
        {
            _notice = announce
                ? string.Format(Localization.Get("editor.notice.designLoadFailed"), error.Message)
                : string.Empty;
        }

        if (announce)
        {
            UpdateStatus();
            QueueRedraw();
        }
    }

    // -----------------------------------------------------------------------
    // Dibujo
    // -----------------------------------------------------------------------

    public override void _Draw()
    {
        var size = GetViewportRect().Size;
        DrawEditorBackdrop(size);

        DrawGrid();
        StructureReport structure = _vessel.Validate();
        DrawVessel(structure);
        DrawPlacementPreview(structure);
        DrawCornerJoins();
    }

    private void DrawGrid()
    {
        Vector2 origin = Origin;
        double height = (GridTop - GridBottom) * PixelsPerUnit;
        double width = GridHalfWidth * 2 * PixelsPerUnit;

        DrawRect(
            new Rect2(new Vector2(origin.X - (float)(GridHalfWidth * PixelsPerUnit), origin.Y - (float)(GridTop * PixelsPerUnit)),
                new Vector2((float)width, (float)height)),
            new Color(0.10f, 0.13f, 0.19f));

        var lineColor = new Color(0.20f, 0.26f, 0.34f, 0.55f);

        for (double x = -GridHalfWidth; x <= GridHalfWidth; x += 1.0)
        {
            Vector2 from = ToScreen(x, GridBottom);
            Vector2 to = ToScreen(x, GridTop);
            DrawLine(from, to, lineColor, 1.0f);
        }

        for (double y = GridBottom; y <= GridTop; y += 1.0)
        {
            Vector2 from = ToScreen(-GridHalfWidth, y);
            Vector2 to = ToScreen(GridHalfWidth, y);
            DrawLine(from, to, lineColor, 1.0f);
        }

        // Linea central: es el eje de simetria.
        DrawLine(ToScreen(0, GridBottom), ToScreen(0, GridTop), new Color(0.45f, 0.70f, 1.0f, 0.8f), 1.5f);
        // Linea del suelo.
        DrawLine(ToScreen(-GridHalfWidth, 0), ToScreen(GridHalfWidth, 0), new Color(0.45f, 0.75f, 0.45f, 0.8f), 2.0f);
    }

    private void DrawVessel(StructureReport report)
    {
        _partMarks.Clear();
        _drawnMountedOutline = null;
        PartInstance? focus = null;
        Vector2[]? focusCorners = null;

        // Las piezas que adaptan se dibujan con el ancho de su vecina de arriba
        // y no con el de catalogo. El ancho se pide una vez por cuadro porque
        // cada consulta recorre la nave.
        var adaptedWidths = new Dictionary<int, double>();
        foreach (PartInstance adaptable in AdaptationRules.AdaptablePieces(_vessel))
        {
            adaptedWidths[adaptable.Id] = AdaptationRules.AdaptedWidth(_vessel, adaptable);
        }

        foreach (PartInstance part in _vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            GridRect rect = GridRect.Of(part);

            // El ancho adaptado se centra en la pieza: la envoltura crece o se
            // achica por igual hacia los dos lados.
            if (adaptedWidths.TryGetValue(part.Id, out double adaptedWidth))
            {
                double centerX = (rect.MinX + rect.MaxX) * 0.5;
                rect = new GridRect(
                    centerX - adaptedWidth * 0.5, rect.MinY,
                    centerX + adaptedWidth * 0.5, rect.MaxY);
            }

            var corners = new[]
            {
                ToScreen(rect.MinX, rect.MinY),
                ToScreen(rect.MaxX, rect.MinY),
                ToScreen(rect.MaxX, rect.MaxY),
                ToScreen(rect.MinX, rect.MaxY),
            };

            bool disconnected = report.DisconnectedPartIds.Contains(part.Id);
            Color color = disconnected ? new Color(0.85f, 0.30f, 0.25f) : PartColors.Of(part);

            _partMarks.Add(new PartMark(part.Id, color));
            DrawColoredPolygon(corners, color);
            DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] },
                new Color(0, 0, 0, 0.55f), 1.0f);
            DrawStagePreviewOutline(corners, part.Id);
            DrawStageDraftSelection(corners, part.Id);
            bool selected = _selectMounted && ReferenceEquals(_mounted, part) && !_atlasCategory.GetPopup().Visible;
            PartEmblem.Draw(this, corners, part, previewUnmarked: selected);
            if (selected)
            {
                focus = part;
                focusCorners = corners;
            }
        }
        if (focus is not null && focusCorners is not null)
            DrawMountedFocus(focusCorners, focus);
    }

    // -----------------------------------------------------------------------
    // Coordenadas
    // -----------------------------------------------------------------------

    private Vector2 ToScreen(double x, double y)
    {
        Vector2 origin = Origin;
        return new Vector2(
            origin.X + (float)(x * PixelsPerUnit),
            origin.Y - (float)(y * PixelsPerUnit));
    }

    private Vec2d ToGrid(Vector2 screen)
    {
        Vector2 origin = Origin;
        return new Vec2d(
            (screen.X - origin.X) / PixelsPerUnit,
            (origin.Y - screen.Y) / PixelsPerUnit);
    }

    public override void _Process(double delta)
    {
        LayoutMountedContext();
        QueueRedraw();
    }
}
