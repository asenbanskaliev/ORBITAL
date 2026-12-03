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

        var dim = new ColorRect
        {
            Color = new Color(0, 0, 0, 0.65f),
            Size = size,
        };
        _panel.AddChild(dim);

        var column = new VBoxContainer
        {
            Position = new Vector2(size.X * 0.5f - 140, size.Y * 0.28f),
            CustomMinimumSize = new Vector2(280, 0),
        };
        _column = column;
        _panel.AddChild(column);

        var title = new Label
        {
            Text = Localization.Get("pause.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 34);
        column.AddChild(title);

        column.AddChild(MakeButton(Localization.Get("pause.resume"), () => ResumeRequested?.Invoke()));
        column.AddChild(MakeButton(
            ActionLabel(Localization.Get("pause.save"), KeyAction.Save),
            () => SaveRequested?.Invoke()));
        column.AddChild(MakeButton(
            ActionLabel(Localization.Get("pause.load"), KeyAction.Load),
            () => LoadRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.sandbox"), () => SandboxRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.editor"), () => EditorRequested?.Invoke()));
        column.AddChild(MakeButton(Localization.Get("pause.menu"), () => MenuRequested?.Invoke()));

        _info = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(280, 60),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _info.AddThemeFontSizeOverride("font_size", 13);
        _info.Modulate = new Color(1.0f, 0.86f, 0.45f);
        column.AddChild(_info);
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

    /// <summary>La acción se instala sólo en la pausa del vuelo real.</summary>
    internal void AddCheckpointAction(string text, System.Action action)
    {
        Button button = MakeButton(text, action);
        button.Name = "OpenCheckpoints";
        _column.AddChild(button);
        _column.MoveChild(button, _info.GetIndex());
    }

    public void Open(string? info = null)
    {
        _info.Text = info ?? string.Empty;
        _panel.Visible = true;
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

    private static Button MakeButton(string text, System.Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(280, 42),
        };

        button.AddThemeFontSizeOverride("font_size", 17);
        button.Pressed += onPressed;
        return button;
    }
}
