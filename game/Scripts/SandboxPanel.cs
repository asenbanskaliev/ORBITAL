using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Pantalla de trucos en vuelo: las cinco casillas de sandbox y el boton de
/// relleno.
///
/// Es hermana de <see cref="PauseMenu"/> y no de <see cref="SettingsPanel"/>
/// porque los trucos son de la partida y no de la instalacion: la referencia los
/// abre desde el juego (<c>SandboxSettings.main.Open</c>). Cada casilla se
/// aplica al vuelo en el acto, en memoria; el archivo lo escribe <c>F5</c> como
/// el resto de la partida, y el aviso del panel (clave `sandbox.hint`) lo dice.
/// El panel de ajustes tampoco tiene alto: mide 671 de 720 px, asi que un bloque
/// de cinco casillas no entra ahi.
///
/// No conoce el mundo ni el simulador: avisa por eventos lo que el jugador
/// encendio y quien la abre decide donde vive el estado. Los textos salen de
/// <see cref="Localization"/> (claves `sandbox.*`) para que no exista una copia
/// en castellano dentro de la pantalla.
/// </summary>
public partial class SandboxPanel : CanvasLayer
{
    /// <summary>Casillas encendidas o apagadas por el jugador, ya aplicadas.</summary>
    public event System.Action<SandboxOptions>? Changed;

    /// <summary>El jugador pidio rellenar los tanques.</summary>
    public event System.Action? RefillRequested;

    /// <summary>El jugador cerro la pantalla.</summary>
    public event System.Action? Closed;

    private Control _panel = null!;
    private ColorRect _dim = null!;
    private TextureRect _contextFrame = null!;
    private VBoxContainer _column = null!;
    private Button _back = null!;
    private Label _status = null!;

    private readonly Dictionary<string, CheckButton> _boxes = new(System.StringComparer.Ordinal);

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
            Position = new Vector2(size.X * 0.5f - 200, 0),
            CustomMinimumSize = new Vector2(400, 0),
        };
        _column = column;
        column.AddThemeConstantOverride("separation", 5);
        _panel.AddChild(column);

        var title = new Label
        {
            Text = Localization.Get("sandbox.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        MenuTheme.Heading(title, 25);
        column.AddChild(title);

        var hint = new Label
        {
            Text = Localization.Get("sandbox.hint"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        MenuTheme.Text(hint, 13, subdued: true);
        column.AddChild(hint);

        foreach (SandboxFlag flag in SandboxFlags.All)
        {
            var box = new CheckButton
            {
                Name = flag.Name,
                Text = Localization.Get(flag.Key),
                CustomMinimumSize = new Vector2(400, 34),
            };
            box.AddThemeFontSizeOverride("font_size", 15);
            MenuTheme.ApplyControlFocus(box);

            // La casilla se aplica al vuelo en el acto: el panel avisa y la
            // escena lo escribe en la partida en memoria. No escribe archivo:
            // el disco lo toca `F5`, como cualquier otro cambio en vuelo.
            box.Toggled += _ => Changed?.Invoke(Current);

            column.AddChild(box);
            _boxes[flag.Name] = box;
        }

        var refill = new Button
        {
            Name = "RefillButton",
            Text = Localization.Get("sandbox.refill"),
            CustomMinimumSize = new Vector2(400, 42),
        };
        MenuTheme.ApplyButton(refill);
        refill.Pressed += () => RefillRequested?.Invoke();
        column.AddChild(refill);

        var back = new Button
        {
            Name = "BackButton",
            Text = Localization.Get("sandbox.back"),
            CustomMinimumSize = new Vector2(400, 42),
        };
        MenuTheme.ApplyButton(back, MenuButtonRole.Primary);
        back.Pressed += Close;
        column.AddChild(back);
        _back = back;

        _status = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(400, 24),
        };
        MenuTheme.Text(_status, 13, subdued: true);
        column.AddChild(_status);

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

    /// <summary>Indica si la pantalla esta abierta.</summary>
    public bool IsOpen => _panel.Visible;

    /// <summary>Fotograma del propio juego, congelado mientras esta ventana está abierta.</summary>
    internal Texture2D? ContextFrame => _contextFrame.Texture;

    internal void UseContextFrame(Texture2D? image)
    {
        _contextFrame.Texture = image;
        _contextFrame.Visible = image is not null;
        _dim.Color = image is null ? MenuTheme.Dim : MenuTheme.Gray(.026f, .52f);
    }

    /// <summary>Panel raiz: el nodo que el jugador ve al abrir los trucos.</summary>
    public Control PanelRoot => _panel;

    /// <summary>Columna que apila titulo, casillas, botones y aviso.</summary>
    public Control PanelColumn => _column;

    /// <summary>
    /// Casillas tal como estan en pantalla. Es el estado que la pantalla publica
    /// al jugador; el estado de la partida lo guarda quien escucha
    /// <see cref="Changed"/>.
    /// </summary>
    public SandboxOptions Current => new(
        InfiniteFuel: _boxes["InfiniteFuel"].ButtonPressed,
        NoGravity: _boxes["NoGravity"].ButtonPressed,
        NoAtmosphericDrag: _boxes["NoAtmosphericDrag"].ButtonPressed,
        UnbreakableParts: _boxes["UnbreakableParts"].ButtonPressed,
        NoHeatDamage: _boxes["NoHeatDamage"].ButtonPressed);

    /// <summary>Muestra la pantalla con las casillas de la partida.</summary>
    public void Open(SandboxOptions options)
    {
        foreach (SandboxFlag flag in SandboxFlags.All)
        {
            // Sin señal: abrir no es un cambio del jugador, y una cascada de
            // `Toggled` escribiria el estado de la partida al abrir la pantalla.
            _boxes[flag.Name].SetPressedNoSignal(flag.IsOn(options));
        }

        _status.Text = string.Empty;
        _panel.Visible = true;
        _back.GrabFocus();
    }

    public void Close()
    {
        // Cerrar dos veces no avisa dos veces: la escena responde al aviso
        // reanudando el vuelo, y una cascada de cierres la volveria a llamar.
        if (!_panel.Visible)
        {
            return;
        }

        _panel.Visible = false;
        Closed?.Invoke();
    }

    /// <summary>Alterna la pantalla con `Esc` y avisa si consumio la tecla.</summary>
    public bool ToggleOnKey(Key keycode, SandboxOptions options)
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
            Open(options);
        }

        return true;
    }

    /// <summary>
    /// Aviso del resultado del relleno. El numero lo cuenta el nucleo
    /// (<see cref="SandboxOptions.Refill"/>); la pantalla solo elige la frase.
    /// </summary>
    public void ShowRefillResult(int tanks)
    {
        _status.Text = tanks > 0
            ? string.Format(Localization.Get("sandbox.refilled"), tanks)
            : Localization.Get("sandbox.refilledNone");
    }
}

/// <summary>
/// Una casilla de sandbox: su nombre de nodo, su clave de tabla y la lectura del
/// estado de la partida.
///
/// La lista existe una sola vez porque la usan dos pantallas: el panel arma sus
/// cinco casillas con ella y el HUD arma la linea de trucos activos. Con dos
/// listas, agregar una casilla al panel dejaba al indicador sin nombrarla.
/// </summary>
internal sealed record SandboxFlag(string Name, string Key, System.Func<SandboxOptions, bool> IsOn);

/// <summary>Las cinco casillas con efecto, en el orden en que las muestra la pantalla.</summary>
internal static class SandboxFlags
{
    internal static readonly SandboxFlag[] All =
    {
        new("InfiniteFuel", "sandbox.infiniteFuel", options => options.InfiniteFuel),
        new("NoGravity", "sandbox.noGravity", options => options.NoGravity),
        new("NoAtmosphericDrag", "sandbox.noAtmosphericDrag", options => options.NoAtmosphericDrag),
        new("UnbreakableParts", "sandbox.unbreakableParts", options => options.UnbreakableParts),
        new("NoHeatDamage", "sandbox.noHeatDamage", options => options.NoHeatDamage),
    };

    /// <summary>
    /// Nombres de las casillas encendidas, separados por coma, o cadena vacia si
    /// no hay ninguna: el HUD oculta la linea cuando no queda nada que decir,
    /// igual que el panel de trucos de la referencia.
    /// </summary>
    internal static string ActiveNames(SandboxOptions options)
        => string.Join(", ", All.Where(flag => flag.IsOn(options)).Select(flag => Localization.Get(flag.Key)));
}
