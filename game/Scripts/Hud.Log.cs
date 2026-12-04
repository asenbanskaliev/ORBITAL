using System.Collections.Generic;
using Godot;
using Ors.Core.Telemetry;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Bitacora de vuelo del HUD: el historial que <see cref="TelemetryRecorder"/>
/// guarda en memoria, muestra por muestra y evento por evento.
///
/// Hasta el item 387 el recorder guardaba 600 muestras de nueve campos y nadie
/// las podia leer: el HUD publicaba cinco agregados del historial
/// (<see cref="Hud.MissionLine"/>) y el propio recorder anotaba que el panel
/// faltaba. Este panel no calcula nada: pide las ultimas muestras ya
/// formateadas como datos a <see cref="TelemetryRecorder.Log"/> y los eventos a
/// <see cref="TelemetryRecorder.LogEvents"/>, y solo agrega las unidades, la
/// frase de cada evento desde la tabla y el filtro de acentos del resto del HUD.
/// Desde el item 572 el encabezado, el recuento, el renglon y los dos avisos del
/// panel tambien salen de la tabla (<c>hud.log.*</c>): con la interfaz en ingles
/// el panel seguia en castellano y solo los eventos se traducian.
///
/// Desde el item 517 cada transicion de vuelo deja su renglon: aterrizaje,
/// choque, orbita alcanzada, reingreso y acople. El detector es el nucleo; aca
/// solo se escribe.
///
/// El panel se abre y se cierra con la tecla de la tabla de <see cref="Main"/>
/// (<see cref="Main.ApplyLogKey"/>, <c>F1</c>) y vive en la columna derecha
/// para no tapar la telemetria de la izquierda. La cantidad de renglones esta
/// topeada: un historial de 600 muestras no puede convertirse en una pared de
/// texto sobre el vuelo.
/// </summary>
public partial class Hud
{
    /// <summary>
    /// Renglones de historial que muestra el panel. Es el tope de lineas que
    /// evita que la bitacora tape la pantalla; la consulta del nucleo recibe
    /// este numero y devuelve como mucho esta cantidad.
    /// </summary>
    internal const int LogRowLimit = 8;

    /// <summary>
    /// Eventos que muestra el panel, ademas de las muestras. Son pocos por
    /// vuelo, pero un tope propio evita que una mision con muchos reingresos
    /// convierta la bitacora en una pared: el nucleo guarda el historial entero
    /// y aca se recorta.
    /// </summary>
    internal const int LogEventLimit = 4;

    /// <summary>
    /// Arranque de la primera linea del panel. Se publica para que el autotest
    /// busque el encabezado real y no una copia del texto. Sale de la tabla
    /// (<c>hud.log.header</c>) desde el item 572: con la interfaz en ingles el
    /// panel entero seguia en castellano.
    /// </summary>
    internal static string LogHeader => Localization.Get("hud.log.header");

    /// <summary>
    /// Primera linea del panel con el recuento de muestras. La usan el panel y
    /// el autotest de la bitacora, que comprueba el recorte contra el mismo
    /// texto en vez de copiar la composicion.
    /// </summary>
    internal static string LogCountLine(int shown, int total)
        => LogHeader + string.Format(Localization.Get("hud.log.count"), shown, total);

    /// <summary>Primera linea del panel cuando no hay nada que mostrar.</summary>
    internal static string LogEmptyLine => LogHeader + Localization.Get("hud.log.empty");

    /// <summary>
    /// Renglon del historial: tiempo, altura, velocidad y combustible de una
    /// muestra. Las cifras llegan ya redondeadas por
    /// <see cref="TelemetryRecorder.Log"/>; aca solo se elige la unidad de
    /// distancia con <see cref="Distance"/> y se escriben las demas, sin
    /// acentos como el resto del HUD. El orden de las palabras y las unidades
    /// salen de la tabla (<c>hud.log.row</c>), porque el castellano usa las
    /// abreviaturas `altura`, `vel` y `comb` y el ingles no.
    /// </summary>
    internal static string LogLine(TelemetryLogRow row)
        => string.Format(
            Localization.Get("hud.log.row"),
            row.TimeSeconds,
            Distance(row.AltitudeMeters),
            row.SpeedMetersPerSecond,
            row.FuelTonnes);

    /// <summary>
    /// Renglon de un evento: la hora de mision y la frase del tipo. La frase
    /// sale de la tabla (<c>hud.log.event.*</c>); el acople agrega el nombre de
    /// la nave invitada, que es un dato y no se traduce. Todo pasa por el
    /// filtro de acentos del HUD.
    /// </summary>
    internal static string LogEventLine(FlightEvent flightEvent)
    {
        string text = flightEvent.Kind == FlightEventKind.Docked
            ? string.Format(Localization.Get(LogEventKey(flightEvent.Kind)), AccentFree(flightEvent.Detail))
            : Localization.Get(LogEventKey(flightEvent.Kind));

        return string.Format(
            Localization.Get("hud.log.event.line"),
            (int)System.Math.Round(flightEvent.Time),
            text);
    }

    /// <summary>
    /// Clave de la frase de un tipo de evento. El nombre del enum del nucleo es
    /// el que pide la fila (`hud.log.event.<nombre>`), igual que los motivos del
    /// aborto; una clave que falte devuelve la clave y se ve en pantalla.
    /// </summary>
    internal static string LogEventKey(FlightEventKind kind)
    {
        string name = kind.ToString();
        return $"hud.log.event.{char.ToLowerInvariant(name[0])}{name[1..]}";
    }

    /// <summary>
    /// Texto del panel para el historial actual. Sin historial nombra el vacio
    /// en vez de mostrar solo el encabezado; con el buffer lleno avisa que se
    /// descartan las muestras viejas, que es lo que el recorder ya hace.
    /// </summary>
    internal string LogText()
    {
        if (Telemetry is null
            || (Telemetry.Samples.Count == 0 && Telemetry.Events.Count == 0))
        {
            return LogEmptyLine;
        }

        IReadOnlyList<TelemetryLogRow> rows = Telemetry.Log(LogRowLimit);
        string text = LogCountLine(rows.Count, Telemetry.Samples.Count);
        if (rows.Count > 0)
            text += "\n" + Localization.Get("hud.log.reference");

        foreach (TelemetryLogRow row in rows)
        {
            text += "\n" + LogLine(row);
        }

        // Los eventos van despues de las muestras: son pocos y el jugador los
        // busca cuando ya miro las cifras. El encabezado propio dice cuantos
        // hay en total aunque el panel recorte la lista.
        IReadOnlyList<FlightEvent> events = Telemetry.LogEvents(LogEventLimit);

        if (events.Count > 0)
        {
            text += "\n" + string.Format(Localization.Get("hud.log.events"), Telemetry.Events.Count);

            foreach (FlightEvent flightEvent in events)
            {
                text += "\n" + LogEventLine(flightEvent);
            }
        }

        if (Telemetry.IsFull)
        {
            text += "\n" + Localization.Get("hud.log.trimmed");
        }

        return text;
    }

    /// <summary>Indica si el panel esta abierto. La tecla de la tabla alterna este estado.</summary>
    internal bool LogOpen => _log is not null && _log.Visible;
    internal HudFlightTrends? FlightTrends { get; private set; }

    /// <summary>
    /// Abre o cierra el panel y, al abrirlo, refresca su texto en el acto: sin
    /// eso la primera tecla mostraria el historial del fotograma anterior.
    /// </summary>
    internal void SetLogOpen(bool open)
    {
        if (_log is null)
        {
            return;
        }

        _log.Visible = open;
        if (!open && FlightTrends is not null)
            FlightTrends.Hide();

        if (open)
        {
            RefreshLog();
        }
    }

    /// <summary>
    /// Refresca el texto y lo apoya contra el borde derecho. La posicion se
    /// recalcula porque el ancho depende del texto y de la fuente del tema, y
    /// una constante la dejaria cortada al cambiar el historial.
    ///
    /// El texto entra por <see cref="SetText"/>, igual que la telemetria y el
    /// aviso: hasta el item 537 esta etiqueta se escribia a mano y era la unica
    /// del HUD que se saltaba el tope. El renglon del acople inserta el nombre
    /// de la nave invitada, que no escribe el juego, asi que un nombre largo
    /// empujaba el panel fuera de la pantalla y encima de la telemetria; y como
    /// el panel se apoya contra el borde derecho, el ancho lo decide el hueco
    /// que deja la telemetria. Ver <see cref="LogMaxWidth"/>.
    /// </summary>
    internal void RefreshLog()
    {
        if (_log is null)
        {
            return;
        }

        SetText(_log, LogText(), LogMaxWidth());
        _log.Position = LogPosition();
        RefreshFlightTrends();
    }

    private void RefreshFlightTrends()
    {
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        float width = Mathf.Min(320, LogMaxWidth());
        float left = viewport.X - LogRightMargin - width;
        float top = _log.Position.Y + _log.GetMinimumSize().Y + 10;
        bool fits = LogOpen && width >= 275 && top + HudFlightTrends.BoxHeight <= viewport.Y - 14
            && !new Rect2(left, top, width, HudFlightTrends.BoxHeight).Intersects(_strip.GetRect());
        if (!fits)
        {
            FlightTrends?.Hide();
            return;
        }
        if (FlightTrends is null)
        {
            FlightTrends = new HudFlightTrends { MouseFilter = Control.MouseFilterEnum.Ignore };
            AddChild(FlightTrends);
        }
        FlightTrends.Present(Telemetry, new Rect2(left, top, width, HudFlightTrends.BoxHeight));
        FlightTrends.Show();
    }

    /// <summary>
    /// Texto y rectangulo del panel, medidos con la fuente del tema. Lo usa el
    /// autotest del HUD para contar los renglones y comprobar que entra en la
    /// pantalla sin tapar la franja de controles.
    ///
    /// Requiere que el nodo ya este en el arbol: <see cref="_Ready"/> es quien
    /// crea la etiqueta.
    /// </summary>
    internal (string Text, Rect2 Bounds) MeasureLog()
    {
        RefreshLog();
        return (_log.Text, new Rect2(_log.Position, _log.GetMinimumSize()));
    }

    /// <summary>
    /// Ancho, en pixels, que puede ocupar el texto del panel en la ventana
    /// actual.
    ///
    /// Es el mismo tope del resto del HUD (<see cref="MaxTextWidth"/>) con un
    /// techo propio: el panel vive en la columna derecha y se apoya contra el
    /// borde derecho de la vista, asi que la cuota del ancho visible no le dice
    /// nada. Lo que limita es el hueco que deja la telemetria: desde su borde
    /// derecho hasta el margen derecho del panel, menos la separacion entre los
    /// dos. Con el tope global solo, la cuenta daria 990 px de ancho
    /// (0,78 del viewport menos el contorno) y un borde izquierdo en 272, o sea
    /// dentro de la telemetria, que con un nombre largo mide 1008.
    ///
    /// Mide la etiqueta de la telemetria ya escrita, que es la que el jugador
    /// tiene delante: <see cref="_Process"/> la escribe antes de refrescar la
    /// bitacora, y el autotest mide las dos en ese mismo orden.
    /// </summary>
    private float LogMaxWidth()
    {
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        float telemetryRight = _telemetry.Position.X + _telemetry.GetMinimumSize().X;
        float column = viewport.X - LogRightMargin - LogColumnGap - telemetryRight;

        return Mathf.Min(MaxTextWidth(), column);
    }

    /// <summary>
    /// Margen entre el borde derecho del panel y el de la vista, en pixels. Es
    /// el mismo margen con el que se ancla y con el que se calcula su ancho, en
    /// un solo lugar.
    /// </summary>
    private const float LogRightMargin = 18.0f;

    /// <summary>
    /// Separacion entre el borde izquierdo del panel y la telemetria. Las dos
    /// etiquetas dibujan contorno de 4 px, asi que con menos de 8 px los
    /// contornos se tocan aunque las cajas no se crucen; 18 es el margen que el
    /// resto del HUD deja contra los bordes.
    /// </summary>
    private const float LogColumnGap = 18.0f;

    // Keep the first line below the existing top-right Open Map control.
    // The exported HUD probe checks its actual bounds, not this constant.
    private const float LogTopMargin = 52.0f;

    private Vector2 LogPosition()
        => new(GetViewport().GetVisibleRect().Size.X - _log.GetMinimumSize().X - LogRightMargin, LogTopMargin);
}
