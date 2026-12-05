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
    public event System.Action? ArchivesRequested;
    public event System.Action? RepeatTutorialRequested;

    /// <summary>
    /// El jugador pidio abrir los trucos. La pantalla vive en
    /// <see cref="SandboxPanel"/> y la abre la escena: este menu sigue sin
    /// conocer al simulador ni el estado de la partida.
    /// </summary>
    public event System.Action? SandboxRequested;

    public event System.Action? EditorRequested;

    public event System.Action? MenuRequested;

    private Control _panel = null!;
    private ColorRect _dim = null!;
    private TextureRect _contextFrame = null!;
    private VBoxContainer _column = null!;
    private Button _continue = null!;
    private Label _info = null!;

    public override void _Ready()
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;

        _panel = new Control
        {
            Visible = false,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        AddChild(_panel);

        _contextFrame = new TextureRect
        {
            Visible = false,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _panel.AddChild(_contextFrame);
        _contextFrame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _dim = new ColorRect
        {
            Color = MenuTheme.Dim,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _panel.AddChild(_dim);
        var plate = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", MenuTheme.Surface(modal: true));
        _panel.AddChild(plate);

        var column = new VBoxContainer
        {
            Position = new Vector2(size.X * 0.5f - 140, size.Y * 0.28f),
            CustomMinimumSize = new Vector2(280, 0),
        };
        _column = column;
        column.AddThemeConstantOverride("separation", 5);
        _panel.AddChild(column);

        var title = new Label
        {
            Text = Localization.Get("pause.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        MenuTheme.Heading(title, 25);
        column.AddChild(title);

        _continue = MakeButton(Localization.Get("pause.resume"), () => ResumeRequested?.Invoke(), MenuButtonRole.Primary);
        column.AddChild(_continue);
        column.AddChild(MakeButton(
            ActionLabel(Localization.Get("pause.save"), KeyAction.Save),
            () => SaveRequested?.Invoke()));
        column.AddChild(MakeButton(
            ActionLabel(Localization.Get("pause.load"), KeyAction.Load),
            () => LoadRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.archives"), () => ArchivesRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.repeat_tutorial"), () => RepeatTutorialRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.sandbox"), () => SandboxRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.editor"), () => EditorRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.menu"), () => MenuRequested?.Invoke(), MenuButtonRole.Danger));

        _info = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(280, 60),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        MenuTheme.Text(_info, 13, subdued: true);
        column.AddChild(_info);
        Layout();
        GetViewport().SizeChanged += Layout;
        TreeExiting += () => GetViewport().SizeChanged -= Layout;

        void Layout()
        {
            Vector2 frame = GetViewport().GetVisibleRect().Size;
            _panel.Size = _dim.Size = frame;
            Vector2 content = column.GetCombinedMinimumSize();
            column.Position = (frame - content) * .5f;
            plate.Position = column.Position - new Vector2(16, 16);
            plate.Size = content + new Vector2(32, 32);
        }
    }

    /// <summary>
    /// Indica si el menu esta abierto. Es el estado que ve el jugador cuando
    /// aprieta <c>Esc</c>, y es lo que afirma la prueba de escena.
    /// </summary>
    public bool IsOpen => _panel.Visible;

    /// <summary>Fotograma del propio juego, congelado mientras esta ventana está abierta.</summary>
    internal Texture2D? ContextFrame => _contextFrame.Texture;

    internal void UseContextFrame(Texture2D? image)
    {
        _contextFrame.Texture = image;
        _contextFrame.Visible = image is not null;
        _dim.Color = image is null ? MenuTheme.Dim : MenuTheme.Gray(.026f, .52f);
    }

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
        _panel.Visible = true;
        _continue.GrabFocus();
    }

    public void Close() => _panel.Visible = false;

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

    private static Button MakeButton(string text, System.Action onPressed,
        MenuButtonRole role = MenuButtonRole.Secondary)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(280, 42),
        };

        button.AddThemeFontSizeOverride("font_size", 17);
        MenuTheme.ApplyButton(button, role);
        button.Pressed += onPressed;
        return button;
    }
}
