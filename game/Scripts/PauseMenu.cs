using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Menu de pausa en vuelo.
///
/// Existe porque <c>Esc</c> cerraba el juego sin avisar: un toque accidental y
/// se perdia el vuelo entero. Ahora pausa y ofrece continuar, guardar, cargar,
/// abrir los trucos de la partida, volver al editor o salir al menu principal.
///
/// No conoce al simulador: solo avisa por eventos lo que el jugador eligio.
/// Las etiquetas salen de <see cref="Localization"/> (claves `pause.*`) para que
/// el texto no viva en dos lugares.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    public event System.Action? ResumeRequested;

    public event System.Action? SaveRequested;

    public event System.Action? LoadRequested;

    /// <summary>
    /// El jugador pidio abrir los trucos. La pantalla vive en
    /// <see cref="SandboxPanel"/> y la abre la escena: este menu sigue sin
    /// conocer al simulador ni el estado de la partida.
    /// </summary>
    public event System.Action? SandboxRequested;

    public event System.Action? EditorRequested;

    public event System.Action? MenuRequested;

    private Control _panel = null!;
    private VBoxContainer _column = null!;
    private Label _info = null!;
    private Label _result = null!;
    private ColorRect _dim = null!;
    private Panel _frame = null!;
    private Button _resume = null!;
    private Window? _window;

    public override void _Ready()
    {
        _panel = new Control
        {
            Name = "PauseShield", Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop, MouseForcePassScrollEvents = false,
        };
        AddChild(_panel);
        _dim = new ColorRect
        {
            Color = new Color(.02f, .036f, .063f, .82f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _panel.AddChild(_dim);
        _frame = new Panel { Name = "PauseFrame", MouseFilter = Control.MouseFilterEnum.Ignore };
        _frame.AddThemeStyleboxOverride("panel", PauseSurface(new Color(.058f, .095f, .155f),
            new Color(.29f, .49f, .69f, .87f)));
        _panel.AddChild(_frame);

        var column = new VBoxContainer { Name = "PauseCard", CustomMinimumSize = new Vector2(322, 0) };
        _column = column;
        _column.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(column);
        var title = new Label
        {
            Text = Localization.Get("pause.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 25);
        column.AddChild(title);

        _info = PauseNote("PauseStatus", new Color(.77f, .84f, .94f));
        column.AddChild(_info);
        _resume = MakeButton("PauseResume", Localization.Get("pause.resume"), () => ResumeRequested?.Invoke(),
            new Color(.13f, .26f, .40f));
        column.AddChild(_resume);

        var files = new HBoxContainer { Name = "PauseFiles" };
        files.AddThemeConstantOverride("separation", 5);
        column.AddChild(files);
        files.AddChild(MakeButton("PauseSave", ActionLabel(Localization.Get("pause.save"), KeyAction.Save),
            () => SaveRequested?.Invoke()));
        files.AddChild(MakeButton("PauseLoad", ActionLabel(Localization.Get("pause.load"), KeyAction.Load),
            () => LoadRequested?.Invoke()));
        _result = PauseNote("PauseFileResult", new Color(.75f, .88f, .98f));
        _result.AddThemeStyleboxOverride("normal", PauseSurface(new Color(.085f, .144f, .22f),
            new Color(.33f, .47f, .60f), 7, 5));
        column.AddChild(_result);
        column.AddChild(MakeButton("PauseSandbox", Localization.Get("pause.sandbox"), () => SandboxRequested?.Invoke()));

        column.AddChild(new HSeparator { Name = "PauseDepartureDivider" });
        var departures = new HBoxContainer { Name = "PauseDepartures" };
        departures.AddThemeConstantOverride("separation", 5);
        column.AddChild(departures);
        departures.AddChild(MakeButton("PauseEditor", Localization.Get("pause.editor"), () => EditorRequested?.Invoke(),
            new Color(.115f, .116f, .15f)));
        departures.AddChild(MakeButton("PauseMenu", Localization.Get("pause.menu"), () => MenuRequested?.Invoke(),
            new Color(.115f, .116f, .15f)));
        _window = GetWindow();
        _window.SizeChanged += Layout;
        _column.Resized += Frame;
        Layout();
    }

    private static Label PauseNote(string name, Color color)
    {
        var label = new Label
        {
            Name = name, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Size = new Vector2(322, 22), CustomMinimumSize = new Vector2(322, 0),
        };
        label.AddThemeFontSizeOverride("font_size", 13);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private void Layout()
    {
        Vector2 scene = GetViewport().GetVisibleRect().Size;
        _panel.Size = _dim.Size = scene;
        _column.Size = _column.GetCombinedMinimumSize();
        Frame();
    }

    private void Frame()
    {
        if (!IsInsideTree()) return;
        Vector2 scene = GetViewport().GetVisibleRect().Size;
        _column.Position = (scene - _column.Size) * .5f;
        _frame.Position = _column.Position - new Vector2(12, 12);
        _frame.Size = _column.Size + new Vector2(24, 24);
    }

    /// <summary>
    /// Indica si el menu esta abierto. Es el estado que ve el jugador cuando
    /// aprieta <c>Esc</c>, y es lo que afirma la prueba de escena.
    /// </summary>
    public bool IsOpen => _panel.Visible;

    /// <summary>
    /// Panel raiz: el nodo que el jugador ve al pausar.
    ///
    /// Es publico para que la prueba de escena recorra los nodos de verdad, con
    /// sus etiquetas y sus botones, en vez de comparar una lista armada al
    /// lado: una lista paralela puede coincidir con la tabla de
    /// <see cref="Localization"/> aunque el menu muestre otra cosa.
    /// </summary>
    public Control PanelRoot => _panel;

    /// <summary>
    /// Columna que apila el titulo, los seis botones y el aviso.
    ///
    /// <see cref="PanelRoot"/> ocupa el viewport entero y por eso siempre
    /// "entra": medirlo no dice nada. La columna si tiene un alto y un ancho
    /// propios, y es la que se sale si el menu crece. Es publica para que la
    /// prueba de escena mida el rectangulo real contra el viewport, igual que
    /// los ajustes.
    /// </summary>
    public Control PanelColumn => _column;

    public void Open(string? info = null)
    {
        _info.Text = info ?? string.Empty;
        _info.Visible = _info.Text.Length > 0;
        _result.Text = string.Empty;
        _result.Hide();
        _panel.Visible = true;
        Layout();
        CallDeferred(nameof(FocusResume));
    }

    private void FocusResume()
    {
        if (IsOpen) _resume.GrabFocus();
    }

    public void Close() => _panel.Visible = false;

    internal void ShowFileResult(string message, bool ok, string status)
    {
        if (!IsOpen) return;
        _info.Text = status;
        _info.Visible = status.Length > 0;
        _result.Text = message;
        _result.AddThemeColorOverride("font_color", ok ? new Color(.75f, .88f, .98f) : new Color(1f, .84f, .53f));
        _result.Visible = message.Length > 0;
        Layout();
    }

    public override void _ExitTree()
    {
        if (_window is not null && GodotObject.IsInstanceValid(_window))
            _window.SizeChanged -= Layout;
        _window = null;
    }

    /// <summary>
    /// Alterna el menu con la tecla de pausa y avisa si la consume.
    ///
    /// Es el contrato de la tecla para el menu: en vuelo, `Esc` abre y cierra
    /// (<c>Main.cs:490-502</c>), y la tecla es una sola para los dos sentidos.
    /// Devuelve false sin tocar nada cuando la tecla es otra, para que el
    /// llamador sepa que no la consumio.
    /// </summary>
    public bool ToggleOnKey(Key keycode)
    {
        if (keycode != Key.Escape)
        {
            return false;
        }

        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }

        return true;
    }

    /// <summary>
    /// Etiqueta de una fila cuya tecla es una accion del mapa (`Save`, `Load`).
    ///
    /// La frase la da la tabla y la tecla la da la accion vigente: son dos
    /// duenos distintos a proposito. `pause.save` y `pause.load` guardan el
    /// hueco `{0}` porque `F5` y `F9` no son teclas fijas de
    /// <see cref="KeyBindings.Reserved"/>, son las de fabrica de dos acciones
    /// que el jugador reasigna; escribir la tecla dentro de la frase dejaba el
    /// menu diciendo `F5` despues de mover la accion.
    /// </summary>
    private static string ActionLabel(string label, KeyAction action)
        => string.Format(label, KeyMap.Label(action));

    private static Button MakeButton(string name, string text, System.Action onPressed, Color? color = null)
    {
        var button = new Button
        {
            Name = name, Text = text, CustomMinimumSize = new Vector2(0, 40),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        var border = new Color(.29f, .49f, .69f, .87f);
        button.AddThemeFontSizeOverride("font_size", 15);
        button.AddThemeStyleboxOverride("normal", PauseSurface(color ?? new Color(.077f, .13f, .22f), border));
        button.AddThemeStyleboxOverride("hover", PauseSurface(new Color(.12f, .23f, .36f), border));
        button.AddThemeStyleboxOverride("pressed", PauseSurface(new Color(.15f, .29f, .42f), border));
        var ring = PauseSurface(Colors.Transparent, new Color(.69f, .85f, 1));
        ring.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", ring);
        button.Pressed += onPressed;
        return button;
    }

    // Paleta local de mapa/editor, no importa el tema global ni Ajustes.
    private static StyleBoxFlat PauseSurface(Color fill, Color border, int horizontal = 9, int vertical = 5)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = horizontal;
        box.ContentMarginTop = box.ContentMarginBottom = vertical;
        return box;
    }
}
