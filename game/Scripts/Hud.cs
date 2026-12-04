using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// HUD de vuelo: telemetria en la esquina y ayuda de controles abajo.
/// Solo lee del simulador; no modifica nada.
/// </summary>
public partial class Hud : CanvasLayer
{
    public FlightSimulator Sim { get; set; } = null!;
    public Vessel Vessel { get; set; } = null!;
    internal WorldRenderer? LaunchArtworkRenderer { get; init; }

    /// <summary>
    /// Piloto de ascenso en curso, si hay uno. El marcador del HUD no guarda
    /// una copia del estado: se deriva de la fase real del piloto, asi que
    /// cuando el nucleo reporta la insercion completada la marca se apaga sola
    /// aunque la escena todavia conserve la referencia.
    /// </summary>
    public AscentGuidance? Guidance { get; set; }

    /// <summary>Maniobra planificada, si hay una.</summary>
    public ManoeuvreNode? Node { get; set; }

    /// <summary>Destino de transferencia elegido.</summary>
    public CelestialBody? Target { get; set; }

    /// <summary>Plan de transferencia hacia el destino.</summary>
    public TransferPlan? Transfer { get; set; }

    /// <summary>Piloto que esta ejecutando una maniobra, si hay uno activo.</summary>
    public BurnAutopilot? Burn { get; set; }

    /// <summary>Historial de vuelo para las estadisticas de la mision.</summary>
    public Ors.Core.Telemetry.TelemetryRecorder? Telemetry { get; set; }

    /// <summary>Transferencia automatica en curso, si hay una.</summary>
    public TransferAutopilot? TransferPilot { get; set; }

    /// <summary>
    /// Paso actual del tutorial de vuelo, ya formateado. Vacío cuando no hay
    /// tutorial activo o ya se completó: el HUD no tiene que adivinar nada.
    /// </summary>
    public string TutorialText { get; set; } = string.Empty;

    /// <summary>Estado de la tripulación, ya formateado. Vacío si la nave no lleva gente.</summary>
    public string CrewText { get; set; } = string.Empty;

    /// <summary>
    /// Desafío en curso, ya formateado. Vacío cuando no hay desafío activo.
    ///
    /// El nombre viene del catálogo y uno de los tres desafíos lleva tilde
    /// ("Poner una nave en órbita"), así que el HUD la quita al recibir el
    /// texto: todo lo que el jugador lee se escribe sin acentos.
    /// </summary>
    public string ChallengeText
    {
        get => _challengeText;
        set => _challengeText = AccentFree(value);
    }

    /// <summary>
    /// Fondos de la carrera, ya formateados. Vacío cuando el vuelo no tiene
    /// carrera cargada. El editor ya mostraba los fondos, pero el vuelo no: sin
    /// esta línea, ganar un premio no cambiaba nada visible para el jugador.
    /// </summary>
    public string CareerText { get; set; } = string.Empty;

    /// <summary>
    /// Aviso temporal del cambio de desafío en pleno vuelo: nombra el que se
    /// cumplió y el que empieza, con su paso pendiente. Lleva las dos cosas en
    /// una línea porque el aviso se borra solo a los cinco segundos y la línea
    /// del HUD ya pasó al desafío nuevo; sin el logro acá, cumplirlo no dejaría
    /// rastro visible.
    ///
    /// Se arma en el HUD para que pase por el mismo filtro de acentos que la
    /// línea del desafío: el catálogo nombra la órbita y la atmósfera con tilde,
    /// y un aviso es texto de pantalla como cualquier otro.
    /// </summary>
    internal static string ChallengeNotice(string completedLine, string nextLine)
        => AccentFree($"{completedLine.Trim()} {nextLine.Trim()}");

    /// <summary>
    /// Flota en vuelo, para la señal de acople. Acepta null o una lista vacia:
    /// sin flota el HUD funciona igual y la linea de acople simplemente no
    /// aparece. La escena le pasa la vista viva de la flota, asi que las altas y
    /// bajas de naves se ven sin reasignar la propiedad.
    /// </summary>
    public IReadOnlyList<FlightSimulator>? Fleet { get; set; }

    private Label _telemetry = null!;
    private Label _controls = null!;
    private Label _message = null!;
    private Label _log = null!;
    private Button _atlasDetails = null!;
    private bool _atlasVisible;
    private bool _atlasExpanded;
    internal Button AtlasDetails => _atlasDetails;
    internal Button AtlasZoomOut { get; private set; } = null!;
    internal Button AtlasZoomIn { get; private set; } = null!;
    internal event System.Action<bool>? AtlasZoomRequested;

    internal bool AtlasLegacyVisible => _telemetry.Visible && _strip.Visible;

    /// <summary>
    /// Banda opaca que el HUD reserva detras de la telemetria. El mapa se dibuja
    /// sobre todo el viewport y la telemetria escribe encima: sin banda, el
    /// texto blanco cae sobre el disco del cuerpo y solo se lee por su contorno
    /// (item 563). Es del HUD y no del mapa a proposito: la franja la decide el
    /// texto, que es el que sabe cuanto ocupa, y asi el mapa no necesita copiar
    /// un ancho del HUD que se desincronizaria.
    ///
    /// Mide exactamente el rectangulo del texto mas <see cref="StripPadding"/>,
    /// nunca mas: una banda mas ancha se mete en el centro de camara, que es
    /// donde el renderizador dibuja la nave, y la tapa (item 612).
    /// </summary>
    private ColorRect _strip = null!;

    private double _messageAge;

    /// <summary>
    /// Texto de la franja de controles que se esta mostrando. Se guarda para no
    /// volver a dar forma a la etiqueta en cada fotograma: el texto solo cambia
    /// cuando el tripulante sale o vuelve a la nave.
    /// </summary>
    private string _controlsText = string.Empty;

    /// <summary>
    /// Texto del desafío tal como lo escribió la escena, ya sin acentos. Es el
    /// respaldo de <see cref="ChallengeText"/>, que limpia al recibirlo porque
    /// el nombre viene del catálogo y uno de los tres desafíos lleva tilde.
    /// </summary>
    private string _challengeText = string.Empty;

    public override void _Ready()
    {
        // La banda se crea antes que las etiquetas: los hijos de una CanvasLayer
        // se dibujan en el orden del arbol, y esta tiene que quedar detras del
        // texto y delante del mundo.
        _strip = new ColorRect
        {
            Color = StripColor,

            // Como las etiquetas del HUD, no se traga el clic de las piezas en
            // vuelo (ver CreateLabel).
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        AddChild(_strip);

        _telemetry = CreateLabel(new Vector2(18, 14), 17);

        // El aviso no tiene un `y` fijo: se apoya debajo de la telemetria
        // (PlaceMessage), porque la telemetria crece con el vuelo y un valor
        // fijo lo dejaba dentro de la columna de texto.
        _message = CreateLabel(new Vector2(18, 0), 15);
        _message.Modulate = new Color(1.0f, 0.86f, 0.35f);
        _controls = CreateLabel(new Vector2(18, 0), 13);
        _controls.Modulate = new Color(1, 1, 1, 0.65f);
        _compactMapAlert = CreateLabel(new Vector2(18, 82), 15);
        _compactMapAlert.Modulate = new Color(1.0f, 0.73f, 0.39f);
        _compactMapAlert.Hide();

        // La bitacora arranca cerrada: el historial se consulta a pedido con su
        // tecla, no ocupa la columna derecha durante todo el vuelo.
        _log = CreateLabel(new Vector2(0, 14), 13);
        _log.Visible = false;
        _log.Modulate = new Color(1, 1, 1, 0.85f);
        _atlasDetails = new Button { Name = "AtlasDetails", Position = new Vector2(18, 14),
            Size = new Vector2(164, 44), FocusMode = Control.FocusModeEnum.All, Visible = false,
            MouseForcePassScrollEvents = false };
        _atlasDetails.Pressed += () =>
        {
            if (!_atlasVisible) return;
            _atlasExpanded = !_atlasExpanded;
            UpdateAtlasDetails();
            PlaceMessage();
        };
        AddChild(_atlasDetails);
        AtlasZoomOut = AddAtlasZoomButton("AtlasZoomOut", "−", 190, false);
        AtlasZoomIn = AddAtlasZoomButton("AtlasZoomIn", "+", 242, true);


        UpdateControls();
        PlaceMessage();
        PlaceStrip();
    }

    /// <summary>Muestra un aviso temporal debajo de la telemetria.</summary>
    public void ShowMessage(string text)
    {
        SetText(_message, text);
        _messageAge = 0;
        PlaceMessage();
    }

    /// <summary>
    /// Separacion entre el aviso y la telemetria. Cada etiqueta del HUD dibuja
    /// contorno de 4 px (<see cref="CreateLabel"/>), y el contorno sobresale de
    /// la caja de texto, asi que con menos de 8 px entre las dos cajas los
    /// contornos se tocan aunque las cajas no se crucen.
    /// </summary>
    private const float MessageGap = 8.0f;

    /// <summary>
    /// Apoya el aviso debajo de la telemetria. La telemetria crece con el vuelo
    /// -321 px en el peor caso medido, desde y=14- asi que un `y` fijo dejaba el
    /// aviso dentro de la columna de texto en cualquier estado rico; las dos son
    /// etiquetas sin fondo y el cruce solo se veia en la pantalla. El alto lo
    /// mide la propia etiqueta, igual que la franja de controles, para no
    /// repetir una constante de alto de renglon que el tema desincronizaria.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea las dos etiquetas.
    /// </summary>
    private void PlaceMessage()
    {
        if (_compactMapHud)
        {
            _message.Position = new Vector2(18, 52);
            return;
        }
        _message.Position = new Vector2(
            _telemetry.Position.X,
            _telemetry.Position.Y + _telemetry.GetMinimumSize().Y + MessageGap);
    }

    /// <summary>
    /// Color y opacidad de la franja que el HUD reserva detras de la telemetria
    /// (item 563). Es negro opaco y no un tinte: abajo hay un mapa que pinta un
    /// disco opaco, y cualquier transparencia deja pasar el disco blanco de la
    /// nave activa, que es justo lo que hay que dejar de ver. Sobre el vacio del
    /// mapa -0,02 / 0,03 / 0,07- el negro no se distingue, asi que la banda solo
    /// se nota donde de verdad hay algo debajo.
    /// </summary>
    internal static readonly Color StripColor = new(0.0f, 0.0f, 0.0f);

    /// <summary>
    /// Pixels de aire que la banda deja alrededor del rectangulo del texto. El
    /// contorno de la etiqueta mide 4 px y crece hacia afuera del glifo
    /// (<see cref="CreateLabel"/>), asi que la banda tiene que pasar del borde
    /// del texto: se reusa <see cref="OutlineReserve"/>, que ya reserva 8 px
    /// para ese contorno en el tope de ancho.
    /// </summary>
    internal const float StripPadding = OutlineReserve;

    /// <summary>
    /// Pixels de aire entre el borde derecho de la banda y la columna del centro
    /// de camara.
    ///
    /// La nave se dibuja en el centro exacto del area de dibujo
    /// (<c>WorldRenderer.DrawFlight</c>: `center = size * 0.5`), asi que una
    /// banda que llega a esa columna y baja hasta esa fila la tapa. El vivo de
    /// esta holgura lo mide el autotest del HUD con un halo de 4 px: la regla es
    /// que el centro quede fuera, no que quede a una distancia concreta.
    /// </summary>
    internal const float CameraClearance = 8.0f;

    /// <summary>
    /// Apoya la banda sobre el rectangulo de la telemetria. El alto y el ancho
    /// los mide la propia etiqueta, igual que la franja de controles y el aviso:
    /// la telemetria crece con el vuelo y una constante de tamano dejaria lineas
    /// fuera de la banda en cuanto se agregara un sistema.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> crea la
    /// banda y la etiqueta.
    /// </summary>
    private void PlaceStrip()
    {
        Rect2 bounds = StripRectFor(TelemetryRect());
        _strip.Position = bounds.Position;
        _strip.Size = bounds.Size;
    }

    /// <summary>
    /// Rectangulo que ocupa la etiqueta de telemetria ahora mismo. El alto y el
    /// ancho salen de <see cref="Control.GetMinimumSize"/>, que es el tamano que
    /// el motor le da al texto que la etiqueta tiene puesto.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> crea la
    /// etiqueta.
    /// </summary>
    private Rect2 TelemetryRect() => new(_telemetry.Position, _telemetry.GetMinimumSize());

    /// <summary>
    /// Banda que corresponde a un rectangulo de telemetria: el texto mas
    /// <see cref="StripPadding"/> de aire en los cuatro lados. Es la unica
    /// cuenta de la banda, y por eso la usan el fotograma
    /// (<see cref="PlaceStrip"/>) y la medicion
    /// (<see cref="MeasureTelemetryStripFor"/>): una copia se desincronizaria en
    /// cuanto cambie el relleno.
    /// </summary>
    private static Rect2 StripRectFor(Rect2 telemetry)
    {
        Vector2 pad = new(StripPadding, StripPadding);
        return new Rect2(telemetry.Position - pad, telemetry.Size + (pad * 2.0f));
    }

    /// <summary>
    /// Escribe la telemetria con el tope de ancho de la columna del HUD. El tope
    /// se mide contra el viewport pedido y no contra el vivo para que el
    /// autotest pueda medir una ventana que no es la de la corrida: el ancho de
    /// la columna es una cuota de la ventana (ver <see cref="HudWidthShare"/>).
    ///
    /// Cuando la banda llega a la fila del centro de camara su ancho se acota a
    /// la columna que queda a la izquierda del centro (item 612). El recorte es
    /// el de siempre -<see cref="FitText"/> con puntos suspensivos-: lo unico que
    /// cambia es el presupuesto de ancho, y solo en el vuelo que hace crecer la
    /// columna hasta esa fila. Con la telemetria de tierra o de orbita la banda
    /// termina antes y el texto no se toca.
    /// </summary>
    private void WriteTelemetry(Vector2 viewport)
    {
        string text = TelemetryText();
        float column = MaxTextWidth(viewport);

        SetText(_telemetry, text, column);

        if (StripReachesCameraRow(viewport))
        {
            column = Mathf.Min(column, CameraColumnCap(viewport));
            SetText(_telemetry, text, column);
        }

        // Cerca del suelo la nave ocupa más que el punto de cámara; deja margen
        // frente a su proyección real, sólo cuando la banda llega a tocarla.
        if (LaunchArtworkRenderer is { } renderer && renderer.TryGetLaunchSilhouette(out Rect2 ship)
            && StripRectFor(TelemetryRect()).Intersects(ship.Grow(CameraClearance)))
        {
            float clear = ship.Position.X - CameraClearance - StripPadding - _telemetry.Position.X;
            float width = Mathf.Min(column, Mathf.Max(0, clear));
            SetText(_telemetry, WrapLaunchTutorial(text, width), width);
        }
        else if (LaunchArtworkRenderer is { } pointRenderer
            && pointRenderer.TryGetPointHeadingFootprint(out Rect2 point)
            && StripRectFor(TelemetryRect()).Intersects(point))
        {
            float clear = point.Position.X - StripPadding - _telemetry.Position.X;
            float width = Mathf.Min(column, Mathf.Max(0, clear));
            SetText(_telemetry, WrapLaunchTutorial(text, width), width);
        }
    }

    /// <summary>
    /// True cuando la banda, con el texto que la etiqueta tiene puesto, llega a
    /// la fila del centro de camara: esa fila es la del punto donde el
    /// renderizador dibuja la nave. El recorte de ancho solo hace falta ahi.
    ///
    /// Requiere que el texto ya este escrito: el alto sale de la etiqueta.
    /// </summary>
    private string WrapLaunchTutorial(string text, float width)
    {
        string tutorial = TutorialText.TrimStart('\n');
        Font? font = _telemetry.GetThemeFont("font");
        int size = _telemetry.GetThemeFontSize("font_size");
        if (font is null || tutorial.Length == 0 || tutorial.Contains('\n')
            || font.GetStringSize(tutorial, HorizontalAlignment.Left, -1, size).X <= width)
            return text;

        string[] words = tutorial.Split(' ');
        var rows = new List<string>();
        string row = string.Empty;
        foreach (string word in words)
        {
            string joined = row.Length == 0 ? word : row + " " + word;
            if (row.Length != 0 && font.GetStringSize(joined, HorizontalAlignment.Left, -1, size).X > width)
            {
                rows.Add(row);
                row = word;
            }
            else
                row = joined;
        }
        rows.Add(row);
        return text.Replace("\n" + tutorial, "\n" + string.Join("\n", rows), System.StringComparison.Ordinal);
    }

    private bool StripReachesCameraRow(Vector2 viewport)
    {
        Rect2 bounds = StripRectFor(TelemetryRect());
        return bounds.Position.Y + bounds.Size.Y >= viewport.Y * 0.5f;
    }

    /// <summary>
    /// Ancho maximo del texto de la telemetria cuando la banda llega a la fila
    /// del centro: el borde derecho de la banda -texto mas
    /// <see cref="StripPadding"/>- tiene que quedar <see cref="CameraClearance"/>
    /// px a la izquierda de la columna del centro, que es donde el renderizador
    /// dibuja la nave. Es el tope de la columna de la telemetria y no un
    /// porcentaje del viewport: el centro de camara no es una cuota.
    /// </summary>
    private float CameraColumnCap(Vector2 viewport)
        => Mathf.Max(
            0.0f,
            (viewport.X * 0.5f) - CameraClearance - StripPadding - _telemetry.Position.X);

    /// <summary>
    /// Rehace la franja de controles solo si su texto cambio y la vuelve a
    /// apoyar sobre el borde inferior. La linea de EVA aparece y desaparece con
    /// el tripulante, asi que el alto de la franja cambia en vuelo y la
    /// posicion no se puede fijar una sola vez en _Ready.
    /// </summary>
    private void UpdateControls()
    {
        string text = ControlsText();
        if (text == _controlsText)
        {
            return;
        }

        _controlsText = text;
        SetText(_controls, text);
        PlaceControls();
    }

    /// <summary>
    /// Apoya la franja en el borde inferior de la vista. La altura la mide la
    /// propia etiqueta: una constante de alto de linea se desincronizaria del
    /// tema y dejaria la ultima linea cortada.
    /// </summary>
    private void PlaceControls()
    {
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        float height = _controls.GetMinimumSize().Y;
        _controls.Position = new Vector2(18, viewport.Y - height - 18);
    }

    /// <summary>
    /// Texto y rectangulo de la franja de controles del estado actual, medidos
    /// con la fuente del tema. Lo usa el autotest del HUD: para comprobar que
    /// la franja entre en pantalla no hace falta levantar la escena de vuelo
    /// completa, pero si medir la misma etiqueta que ve el jugador, porque el
    /// desborde depende de la fuente y del tamano de la ventana.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la etiqueta.
    /// </summary>
    internal void ShowKeyboardHintsWithAtlas(bool atlasVisible)
    {
        _atlasVisible = atlasVisible;
        if (!atlasVisible)
            _atlasExpanded = false;
        UpdateAtlasDetails();
    }

    private Button AddAtlasZoomButton(string name, string text, float x, bool closer)
    {
        var button = new Button
        {
            Name = name, Text = text, Position = new Vector2(x, 14), Size = new Vector2(48, 44),
            FocusMode = Control.FocusModeEnum.All, Visible = false, MouseForcePassScrollEvents = false
        };
        button.Pressed += () =>
        {
            if (_atlasVisible)
                AtlasZoomRequested?.Invoke(closer);
        };
        AddChild(button);
        return button;
    }

    private void UpdateAtlasDetails()
    {
        _atlasDetails.Visible = _atlasVisible && !_compactMapHud;
        AtlasZoomOut.Visible = _atlasVisible && !_compactMapHud;
        AtlasZoomIn.Visible = _atlasVisible && !_compactMapHud;
        AtlasZoomOut.TooltipText = LunarPracticeGuide.Text("Alejar cámara", "Zoom camera out");
        AtlasZoomIn.TooltipText = LunarPracticeGuide.Text("Acercar cámara", "Zoom camera in");

        _atlasDetails.Text = _atlasExpanded
            ? LunarPracticeGuide.Text("Ocultar detalles", "Hide details")
            : LunarPracticeGuide.Text("Ver detalles", "Show details");
        _telemetry.Visible = !_compactMapHud && (!_atlasVisible || _atlasExpanded);
        _strip.Visible = _telemetry.Visible;
        _controls.Visible = !_compactMapHud && (!_atlasVisible || _atlasExpanded);
        _telemetry.Position = new Vector2(18, _atlasVisible && _atlasExpanded ? 67 : 14);
    }

    internal (string Text, Rect2 Bounds) MeasureControls()
    {
        UpdateControls();
        return (_controlsText, new Rect2(_controls.Position, _controls.GetMinimumSize()));
    }
    /// <summary>
    /// Texto y rectangulo de la etiqueta de telemetria del estado actual,
    /// medidos con la fuente del tema. Lo usa el autotest del HUD: la franja de
    /// controles ya tenia su medicion y la telemetria no, asi que una linea
    /// nueva podia salirse de la pantalla sin que nadie lo notara.
    ///
    /// Escribe el texto en la etiqueta antes de medirla: el alto y el ancho
    /// salen de <see cref="Label.GetMinimumSize"/>, que solo conoce el texto que
    /// la etiqueta tiene puesto.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la etiqueta.
    /// </summary>
    internal (string Text, Rect2 Bounds) MeasureTelemetry()
    {
        WriteTelemetry(GetViewport().GetVisibleRect().Size);
        return (_telemetry.Text, TelemetryRect());
    }

    /// <summary>
    /// Texto del aviso temporal, el que ve el jugador debajo de la telemetria.
    /// Lo usa el autotest del HUD: el aviso se borra solo a los cinco segundos,
    /// pero mientras dura es la unica confirmacion de lo que acaba de pasar en
    /// el vuelo.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la etiqueta.
    /// </summary>
    internal string MessageText => _message.Text;

    /// <summary>
    /// Texto y rectangulo del aviso temporal, medidos con la fuente del tema.
    /// Lo usa el autotest del HUD: el aviso y la telemetria son dos etiquetas
    /// sin fondo en la misma columna, asi que lo unico que decide si se pisan
    /// es la geometria, y hasta ahora ninguna escena media la del aviso.
    ///
    /// Apoya el aviso antes de medirlo: el rectangulo que devuelve es el que
    /// queda en pantalla, no el de la ultima vez que se mostro un aviso.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la etiqueta.
    /// </summary>
    internal (string Text, Rect2 Bounds) MeasureMessage()
    {
        PlaceMessage();
        return (_message.Text, new Rect2(_message.Position, _message.GetMinimumSize()));
    }

    /// <summary>
    /// Rectangulo y color de la banda que el HUD reserva detras de su
    /// telemetria, medidos con la fuente del tema. Lo usa el autotest del HUD:
    /// el mapa se dibuja sobre todo el viewport y la telemetria escribe encima,
    /// asi que lo que decide si el texto se lee no es solo el texto.
    ///
    /// Escribe el texto antes de medir y apoya la banda, igual que
    /// <see cref="MeasureTelemetry"/> y <see cref="MeasureMessage"/>: el
    /// rectangulo que devuelve es el que queda en pantalla, no el de la ultima
    /// vez que se dibujo un fotograma.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la banda y las etiquetas.
    /// </summary>
    internal (Rect2 Bounds, Color Color) MeasureTelemetryStrip()
    {
        (Rect2 bounds, _) = MeasureTelemetryStripFor(GetViewport().GetVisibleRect().Size);
        return (bounds, _strip.Color);
    }

    /// <summary>
    /// La misma banda medida para un viewport pedido. El rectangulo del texto y
    /// el de la banda salen de las mismas cuentas que el fotograma, asi que lo
    /// que devuelve es lo que quedaria en pantalla en una ventana de ese
    /// tamano; solo el tope de ancho cambia con el viewport.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> crea la
    /// banda y las etiquetas.
    /// </summary>
    internal (Rect2 Strip, Rect2 Telemetry) MeasureTelemetryStripFor(Vector2 viewport)
    {
        WriteTelemetry(viewport);
        PlaceMessage();

        Rect2 telemetryBounds = TelemetryRect();
        Rect2 stripBounds = StripRectFor(telemetryBounds);
        _strip.Position = stripBounds.Position;
        _strip.Size = stripBounds.Size;

        return (stripBounds, telemetryBounds);
    }

    /// <summary>
    /// Ayuda de controles agrupada por tema, en el formato tecla + accion que
    /// ya usaba el HUD.
    ///
    /// Cada tecla que figura aca existe en <see cref="Main"/>: las continuas las
    /// lee _Process (acelerador, giro, traccion de ruedas y traslado RCS) y las
    /// discretas las maneja _UnhandledInput. Los tirantes se reparten en varias
    /// lineas porque con todo en una sola el texto se salia de la pantalla y el
    /// jugador solo veia el principio de la lista.
    ///
    /// Cada etiqueta nombra lo que el codigo hace, no lo que sugiere el nombre
    /// de la tecla:
    ///
    /// - T y Coma forman un par: suben y bajan un escalon de la misma escalera,
    ///   y bajar conserva el resto del camino recorrido. R no es ese par:
    ///   vuelve a tiempo real de una vez.
    /// - P es el piloto de ascenso: enciende la etapa activa, despega si la
    ///   nave esta apoyada y vuela hasta una orbita de 100 km sola.
    /// - F necesita aire con densidad suficiente; sin atmosfera el nucleo
    ///   rechaza el despliegue y el aviso dice por que.
    /// - Y no desprende una pieza de la nave: crea otra nave de prueba a
    ///   <see cref="DockingRules.ProbeSpawnDistance"/> metros (nucleo de sonda,
    ///   puerto de atraque y tanque).
    /// - U y O son dos trasvases distintos y por eso llevan dos etiquetas: U
    ///   pide una nave atracada al lado, O trabaja dentro de la propia nave y
    ///   mueve a la etapa de arriba lo que quede en la activa, que es la que se
    ///   pierde al separar.
    /// - F6 no es una vista como M y V: salta la nave a una orbita circular de
    ///   100 km y descarta el vuelo que traia.
    /// - F7 es la otra mitad del teletransporte: deja la nave apoyada en la
    ///   superficie del cuerpo actual, en la longitud donde esta. No elige
    ///   planeta, igual que F6, y sobre el mar ameriza.
    /// - F1 abre y cierra la bitacora de vuelo: las ultimas muestras del
    ///   historial de telemetria, que hasta ahora se guardaban sin lector.
    ///   Tambien responde con la pausa abierta, porque es una consulta y no
    ///   una accion de vuelo.
    /// - G arranca la transferencia automatica al destino elegido con Tab.
    ///   Shift+G no arranca nada: adelanta el vuelo al instante de salida que la
    ///   misma linea publica como "ventana en N h", y sin plan avisa que no hay
    ///   plan en vez de mover el tiempo.
    /// - Las flechas verticales empujan con el RCS, no con el motor: arriba
    ///   traslada hacia el morro y abajo hacia la cola, sin girar la nave. Las
    ///   horizontales, sin modificador, siguen siendo de la rueda; con Shift
    ///   piden el eje lateral del mismo RCS, y por eso el texto nombra las tres
    ///   acciones por separado: son tres cosas distintas sobre el mismo grupo de
    ///   teclas.
    ///
    /// Con un tripulante afuera se agrega su linea: W/S y A/D dejan de mandar
    /// sobre la nave y pasan a empujar y girar a la persona, igual que el resto
    /// del HUD de mecanicas, que solo nombra lo que el jugador tiene delante.
    ///
    /// Las frases salen de la tabla (`hud.controls.*`, item 422): hasta entonces
    /// estaban escritas a mano y en ingles la franja mezclaba etiquetas de tecla
    /// traducidas con frases en castellano. Lo que NO pasa por la tabla son las
    /// teclas: el nombre de la tecla de una accion lo da
    /// <see cref="KeyMap.Label"/>, y las seis teclas fijas que no tienen accion
    /// en el mapa (P, M, V, F2, F6 y F7) salen de
    /// <see cref="KeyBindings.Fixed"/>, la misma lista que alimenta
    /// <see cref="KeyBindings.Reserved"/>: mover una de esas teclas se hace en
    /// un solo lugar y la franja la sigue. W/S, A/D y el prefijo Shift+ viven
    /// dentro de las frases de la tabla y no son teclas sueltas de esta linea.
    /// La linea de EVA tambien pasa
    /// por la tabla, con su propia clave `hud.controls.eva`: la franja no toma
    /// prestado el nombre de la accion de `keys.action.*`, que es de la lista de
    /// ajustes. La telemetria y las marcas pasan por la tabla (items 424 y
    /// 425); los avisos que `Main.cs` escribe a mano siguen en espanol (R6).
    ///
    /// La clave `hud.controls.editor` no dice "editor" en ingles: esa palabra se
    /// escribe igual en los dos idiomas y el autotest la prohibe en ingles
    /// justamente porque es la que el castellano deja a la vista, asi que la
    /// franja nombra en ingles lo que hace la pantalla ("build").
    private string ControlsText()
    {
        string text =
            $"{Localized("hud.controls.throttle")}   {Localized("hud.controls.turn")}   " +
            $"{Localized("hud.controls.wheels")}   " +
            $"{KeyMap.Label(KeyAction.Separate)} {Localized("hud.controls.stage")}   " +
            $"{KeyMap.Label(KeyAction.Launch)} {Localized("hud.controls.launch")}   " +
            $"{KeyMap.Label(KeyAction.Abort)} {Localized("hud.controls.abort")}\n" +
            $"{KeyMap.Label(KeyAction.TimeWarpUp)} {Localized("hud.controls.timeUp")}   " +
            $"{KeyMap.Label(KeyAction.TimeWarpDown)} {Localized("hud.controls.timeDown")}   " +
            $"{KeyMap.Label(KeyAction.TimeWarpReset)} {Localized("hud.controls.realTime")}   " +
            $"{KeyBindings.Fixed.Ascent} {Localized("hud.controls.ascent")}   " +
            $"{KeyBindings.Fixed.Map} {Localized("hud.controls.map")}   " +
            $"{KeyBindings.Fixed.SystemView} {Localized("hud.controls.system")}   " +
            $"{KeyMap.Label(KeyAction.Target)} {Localized("hud.controls.target")}   " +
            $"{KeyMap.Label(KeyAction.ZoomIn)}/{KeyMap.Label(KeyAction.ZoomOut)} " +
            $"{Localized("hud.controls.zoom")}\n" +
            $"{KeyMap.Label(KeyAction.NodeCreate)} {Localized("hud.controls.node")}   " +
            $"{KeyMap.Label(KeyAction.NodeProgradeUp)}/{KeyMap.Label(KeyAction.NodeProgradeDown)} " +
            $"{Localized("hud.controls.prograde")}   " +
            $"{KeyMap.Label(KeyAction.NodeRadialUp)}/{KeyMap.Label(KeyAction.NodeRadialDown)} " +
            $"{Localized("hud.controls.radial")}   " +
            $"{KeyMap.Label(KeyAction.NodeClear)} {Localized("hud.controls.clear")}   " +
            $"{KeyMap.Label(KeyAction.Manoeuvre)} {Localized("hud.controls.execute")}   " +
            $"{KeyMap.Label(KeyAction.Transfer)} {Localized("hud.controls.transfer")}   " +
            $"Shift+{KeyMap.Label(KeyAction.Transfer)} {Localized("hud.controls.window")}   " +
            $"{Localized("hud.controls.translate")}   " +
            $"{Localized("hud.controls.lateral")}\n" +
            $"{KeyMap.Label(KeyAction.Parachute)} {Localized("hud.controls.parachute")}   " +
            $"{KeyMap.Label(KeyAction.Gimbal)} {Localized("hud.controls.gimbal")}   " +
            $"{KeyMap.Label(KeyAction.Fleet)} {Localized("hud.controls.ship")}   " +
            $"{KeyMap.Label(KeyAction.Probe)} " +
            $"{DistanceText("hud.controls.probe", DockingRules.ProbeSpawnDistance)}   " +
            $"{KeyMap.Label(KeyAction.DockedTransfer)} {Localized("hud.controls.dockedTransfer")}   " +
            $"{KeyMap.Label(KeyAction.Pump)} {Localized("hud.controls.pumpAbove")}   " +
            $"{Localized("hud.controls.partClick")}   " +
            $"{KeyMap.Label(KeyAction.Editor)} {Localized("hud.controls.editor")}\n" +
            $"{KeyMap.Label(KeyAction.Revert)} {Localized("hud.controls.revert")}   " +
            $"{KeyBindings.Fixed.OrbitJump} " +
            $"{DistanceText("hud.controls.orbitJump", Teleport.DefaultOrbitAltitude / 1000)}   " +
            $"{KeyBindings.Fixed.SurfaceJump} {Localized("hud.controls.surfaceJump")}   " +
            $"{KeyMap.Label(KeyAction.Log)} {Localized("hud.controls.log")}   " +
            $"{KeyMap.Label(KeyAction.Save)} {Localized("hud.controls.save")}   " +
            $"{KeyMap.Label(KeyAction.Load)} {Localized("hud.controls.load")}   " +
            $"{KeyBindings.Fixed.Audio} {Localized("hud.controls.audio")}   " +
            $"{KeyMap.Label(KeyAction.Eva)} {Localized("hud.controls.eva")}   " +
            $"{KeyMap.Label(KeyAction.Pause)} {Localized("hud.controls.pause")}";

        if (CrewRoster.Of(Vessel).Outside is not null)
        {
            text += "\n" + Localized("hud.controls.evaHint");
        }

        return text;
    }

    /// <summary>
    /// Frase de la franja de controles en el idioma activo. Se nombra una sola
    /// vez para que la franja no repita el sufijo de la clave en cada tramo.
    /// </summary>
    private static string Localized(string key) => Localization.Get(key);

    /// <summary>
    /// Frase de la franja con una cifra adentro, como "salto a orbita 100 km".
    /// El valor va en la tabla (`{0:0}`), igual que las cifras del selector de
    /// dificultad, para que el orden de la frase lo decida la traduccion.
    /// </summary>
    private static string DistanceText(string key, double value)
        => string.Format(Localization.Get(key), value);

    public override void _Process(double delta)
    {
        if (Sim is null)
        {
            return;
        }

        RefreshCompactMapHud();
        if (!_compactMapHud)
            UpdateControls();

        // Los avisos se borran solos para no tapar la telemetria.
        if (_message.Text.Length > 0)
        {
            _messageAge += delta;
            if (_messageAge > 5.0)
            {
                _message.Text = string.Empty;
            }
        }

        // El aviso se apoya sobre el alto real de la telemetria, que cambia con
        // el vuelo: con la posicion fija el aviso caia dentro de la columna.
        if (!_compactMapHud)
            WriteTelemetry(GetViewport().GetVisibleRect().Size);
        PlaceMessage();

        // La banda sigue al texto: se reacomoda con el mismo alto que se acaba
        // de escribir, asi que una linea nueva del vuelo queda dentro.
        PlaceStrip();

        // La bitacora se refresca solo mientras esta abierta: el historial
        // crece una vez por segundo y no hace falta armar su texto en cada
        // fotograma cuando el panel esta cerrado.
        if (LogOpen)
        {
            RefreshLog();
        }
    }

    private Label CreateLabel(Vector2 position, int fontSize)
    {
        var label = new Label
        {
            Position = position,
            Text = string.Empty,
            // El HUD es solo texto: no debe tragarse el clic de las piezas en
            // vuelo, que se procesa como entrada no manejada por la escena.
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(0.92f, 0.95f, 1.0f));
        label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        label.AddThemeConstantOverride("outline_size", 4);
        AddChild(label);
        return label;
    }

    /// <summary>
    /// Cuota del ancho visible que puede ocupar el texto del HUD, de 0 a 1.
    ///
    /// Es una perilla de presentacion, no de fisica. La columna del HUD es la
    /// izquierda y el resto de la pantalla es el mundo: el 78 % deja 281 px
    /// libres en una ventana de 1280. El peor renglon medido antes de este tope
    /// ocupaba 915 px (0,71 del ancho), asi que ninguna linea con nombres
    /// normales se recorta. El tope solo muerde con nombres que no escribe el
    /// juego: el DisplayName del sistema solar propio, el nombre de la nave o
    /// el del tripulante.
    ///
    /// Es el tope de la columna, no el unico: cuando la banda baja hasta la fila
    /// del centro de camara la telemetria se acota ademas a la columna que queda
    /// a la izquierda del centro (<see cref="CameraColumnCap"/>), porque mas alla
    /// esta la nave (item 612).
    /// </summary>
    private const double HudWidthShare = 0.78;

    /// <summary>
    /// Pixels que se le reservan al contorno de la etiqueta. El contorno mide
    /// 4 px (<see cref="CreateLabel"/>) y se dibuja hacia afuera del glifo, asi
    /// que el texto se corta 8 px antes del tope para que el contorno tambien
    /// entre en la columna.
    /// </summary>
    private const float OutlineReserve = 8.0f;

    /// <summary>
    /// Marca con la que termina un renglon recortado. Son tres puntos y no el
    /// caracter de puntos suspensivos para que el texto siga siendo ASCII, como
    /// el resto del HUD.
    /// </summary>
    private const string TrimMark = "...";

    /// <summary>
    /// Ancho maximo, en pixels, que puede ocupar el texto de una etiqueta del
    /// HUD en la ventana actual. Se mide contra el viewport real, asi que
    /// agrandar la ventana agranda el tope y no deja un literal fijo que la
    /// ventana desmienta.
    /// </summary>
    private float MaxTextWidth()
        => MaxTextWidth(GetViewport().GetVisibleRect().Size);

    /// <summary>
    /// El mismo tope para un viewport pedido. Solo la telemetria lo pide con un
    /// tamano distinto del vivo: el autotest mide dos ventanas que no son la de
    /// la corrida.
    /// </summary>
    private static float MaxTextWidth(Vector2 viewport)
        => (float)(viewport.X * HudWidthShare) - OutlineReserve;

    /// <summary>
    /// Escribe el texto de una etiqueta del HUD con el tope de ancho aplicado.
    ///
    /// Es el unico punto donde se recorta, junto con <see cref="CreateLabel"/>,
    /// que es donde se crean todas las etiquetas: los renglones los arma
    /// <c>Hud.Format</c> y <c>Hud.Marks</c> con los nombres que llegan del
    /// vuelo, y un nombre largo -el DisplayName que trae el sistema solar del
    /// jugador o el nombre que le puso a la nave- empujaba el renglon fuera de
    /// la columna. Recortar en cada autor de renglon seria la misma regla
    /// escrita cuatro veces.
    ///
    /// El recorte es por renglon y con puntos suspensivos: la linea conserva su
    /// principio y el jugador ve que hay mas. Un renglon que ya entra se escribe
    /// igual, asi que el texto con nombres normales no cambia.
    /// </summary>
    private void SetText(Label label, string text) => SetText(label, text, MaxTextWidth());

    /// <summary>
    /// La misma escritura con un ancho distinto del global. Solo lo usa el panel
    /// de bitacora, que se apoya contra el borde derecho y comparte la columna
    /// con la telemetria: su ancho lo decide el hueco que deja la telemetria
    /// (<see cref="LogMaxWidth"/>), no la cuota del ancho visible.
    ///
    /// La regla no se duplica: el unico recorte sigue siendo
    /// <see cref="FitText"/>, y lo que cambia de una etiqueta a otra es el
    /// presupuesto de ancho. Escribir el texto por fuera de este punto fue el
    /// defecto del item 537: el panel escribia su etiqueta a mano y el nombre
    /// que inserta el evento de acople se saltaba el tope.
    /// </summary>
    private void SetText(Label label, string text, float cap)
    {
        string fitted = FitText(label, text, cap);
        if (label.Text != fitted)
        {
            label.Text = fitted;
        }
    }

    /// <summary>
    /// Texto con cada renglon recortado al ancho dado. Devuelve el mismo texto
    /// cuando entra entero, que es el caso de todas las lineas con nombres
    /// normales.
    ///
    /// La medicion es una consulta de fuente por renglon, del mismo orden que
    /// el <see cref="Control.GetMinimumSize"/> que el HUD ya pide en cada
    /// fotograma para apoyar el aviso.
    /// </summary>
    private string FitText(Label label, string text, float cap)
    {
        if (text.Length == 0)
        {
            return text;
        }

        Font? font = label.GetThemeFont("font");
        if (font is null)
        {
            return text;
        }

        int size = label.GetThemeFontSize("font_size");
        string[] lines = text.Split('\n');
        bool trimmed = false;

        for (int i = 0; i < lines.Length; i++)
        {
            if (font.GetStringSize(lines[i], HorizontalAlignment.Left, -1, size).X <= cap)
            {
                continue;
            }

            lines[i] = TrimTo(font, size, lines[i], cap);
            trimmed = true;
        }

        return trimmed ? string.Join("\n", lines) : text;
    }

    /// <summary>
    /// Prefijo mas largo del renglon que, con la marca del recorte, entra en el
    /// ancho dado. Busca por biseccion: medir letra por letra seria una consulta
    /// de fuente por caracter y el HUD escribe en cada fotograma.
    /// </summary>
    private static string TrimTo(Font font, int size, string line, float cap)
    {
        int low = 0;
        int high = line.Length;

        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            float width = font.GetStringSize(
                line[..middle] + TrimMark, HorizontalAlignment.Left, -1, size).X;

            if (width <= cap)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low <= 0 ? TrimMark : line[..low].TrimEnd() + TrimMark;
    }
}
