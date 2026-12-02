using Godot;
using Ors.Core.Career;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Tienda de mejoras del editor: un botón por mejora comprable y el motivo
/// cuando la compra no se puede hacer.
///
/// La tienda no decide nada: pregunta a <see cref="UpgradeTree.Next"/> qué
/// ofrece, compra con <see cref="UpgradeRules.Buy"/> y, cuando la compra se
/// rechaza, pide el motivo a <see cref="UpgradeRules.CanBuy"/>. Así la regla
/// vive en el núcleo y la pantalla sólo la muestra. El núcleo devuelve el
/// motivo como valor (<see cref="UpgradeRefusal"/>) y desde el 727 la frase sale
/// de la tabla: con el juego en inglés la razón también se lee en inglés, y el
/// nombre de la mejora se resuelve por su identificador sin tocar el catálogo.
///
/// La tienda no guarda nada: avisa con <see cref="Purchased"/> y el editor, que
/// es dueño de los archivos, escribe el progreso.
/// </summary>
public partial class UpgradeShop : CanvasLayer
{
    private CareerState? _career;
    private VBoxContainer _offers = null!;
    private Label _title = null!;
    private Label _header = null!;
    private Label _status = null!;
    private Button _close = null!;

    /// <summary>Indica si la tienda está a la vista.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Texto que la tienda está mostrando como aviso de la última compra.</summary>
    public string Notice => _status.Text;

    /// <summary>Se emite después de una compra aceptada, para que el editor guarde.</summary>
    public event System.Action? Purchased;

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;

        Vector2 size = GetViewport().GetVisibleRect().Size;

        // Velo a pantalla completa: mientras la tienda está abierta, el clic no
        // llega al editor y no coloca piezas sin querer.
        AddChild(new ColorRect
        {
            Color = new Color(0.03f, 0.05f, 0.09f, 0.92f),
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Stop,
        });

        var column = new VBoxContainer
        {
            Position = new Vector2(size.X * 0.5f - 320, size.Y * 0.16f),
            CustomMinimumSize = new Vector2(640, 0),
        };
        AddChild(column);

        _title = new Label
        {
            Text = Localization.Get("shop.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(640, 40),
        };
        _title.AddThemeFontSizeOverride("font_size", 26);
        column.AddChild(_title);

        _header = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(640, 26),
        };
        _header.AddThemeFontSizeOverride("font_size", 14);
        _header.Modulate = new Color(0.80f, 0.88f, 1.0f, 0.95f);
        column.AddChild(_header);

        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(640, 330) };
        _offers = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) };
        scroll.AddChild(_offers);
        column.AddChild(scroll);

        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });

        _status = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(640, 44),
        };
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        _status.AddThemeConstantOverride("outline_size", 3);
        column.AddChild(_status);

        _close = new Button
        {
            Text = Localization.Get("shop.close"),
            CustomMinimumSize = new Vector2(640, 38),
        };
        _close.AddThemeFontSizeOverride("font_size", 16);
        _close.Pressed += Close;
        column.AddChild(_close);
    }

    /// <summary>
    /// Ata la tienda a un estado de carrera. Se puede llamar de nuevo cuando el
    /// estado cambia: la tienda siempre compra sobre la carrera que se le da.
    /// </summary>
    public void Initialize(CareerState career)
    {
        System.ArgumentNullException.ThrowIfNull(career);

        _career = career;
        Refresh();
    }

    /// <summary>Muestra la tienda con la lista fresca de mejoras comprables.</summary>
    private void Open()
    {
        Visible = true;
        IsOpen = true;

        // El titulo, el boton de cerrar y la ayuda se escriben al abrir, no solo
        // en `_Ready`: la tienda se abre con F7 desde el editor y con el idioma
        // cambiado en los ajustes el bloque no puede quedar en el idioma anterior
        // (item 723, fila X26 de C23-B). El resto del cuerpo lo pinta `Refresh`,
        // que es lo que la compra y la apertura comparten (item 727).
        _title.Text = Localization.Get("shop.title");
        _close.Text = Localization.Get("shop.close");
        _status.Text = Localization.Get("shop.hint");
        Refresh();
    }

    /// <summary>Oculta la tienda sin tocar la carrera.</summary>
    public void Close()
    {
        Visible = false;
        IsOpen = false;
    }

    /// <summary>Abre la tienda si estaba cerrada y la cierra si estaba abierta.</summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>
    /// Intenta comprar una mejora ofrecida. Es el mismo camino que usa el botón:
    /// la compra va por <see cref="UpgradeRules.Buy"/> y, si se rechaza, el
    /// motivo sale de <see cref="UpgradeRules.CanBuy"/> y queda a la vista.
    /// Devuelve si la compra se concretó.
    /// </summary>
    public bool Buy(CareerUpgrade upgrade)
    {
        System.ArgumentNullException.ThrowIfNull(upgrade);

        if (_career is null)
        {
            _status.Text = Localization.Get("shop.noCareer");
            return false;
        }

        if (!UpgradeRules.Buy(_career, upgrade))
        {
            UpgradeRules.CanBuy(_career, upgrade, out UpgradeRefusal refusal, out _);

            Refresh();
            _status.Text = string.Format(
                Localization.Get("shop.buyFailed"),
                UpgradeText.Name(upgrade),
                RefusalText(refusal, upgrade, _career));
            return false;
        }

        Purchased?.Invoke();

        Refresh();
        _status.Text = string.Format(
            Localization.Get("shop.bought"), UpgradeText.Name(upgrade), upgrade.Cost);
        return true;
    }

    /// <summary>
    /// Vuelca el estado actual en la cabecera y en la lista de ofertas. La lista
    /// se rehace entera porque comprar una mejora puede habilitar la siguiente
    /// de su rama.
    /// </summary>
    private void Refresh()
    {
        if (_career is null)
        {
            return;
        }

        int bought = CareerUpgrades.Ids(_career).Count;
        _header.Text = string.Format(
            Localization.Get("shop.header"), _career.Funds, bought, UpgradeTree.All.Count);

        foreach (Node child in _offers.GetChildren())
        {
            // Se desengancha antes de liberar para que la lista quede limpia en
            // el mismo cuadro y no se dibujen ofertas ya compradas.
            _offers.RemoveChild(child);
            child.QueueFree();
        }

        System.Collections.Generic.IReadOnlyList<CareerUpgrade> offers = UpgradeTree.Next(_career);

        if (offers.Count == 0)
        {
            var empty = new Label
            {
                Text = Localization.Get("shop.empty"),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(600, 40),
            };
            empty.AddThemeFontSizeOverride("font_size", 13);
            empty.Modulate = new Color(1, 1, 1, 0.6f);
            _offers.AddChild(empty);
            return;
        }

        foreach (CareerUpgrade upgrade in offers)
        {
            _offers.AddChild(OfferButton(upgrade));
        }
    }

    /// <summary>Botón de una mejora: el nombre, el costo y, al pulsarlo, la compra.</summary>
    private Button OfferButton(CareerUpgrade upgrade)
    {
        var button = new Button
        {
            Text = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(upgrade), upgrade.Cost),
            TooltipText = UpgradeText.Description(upgrade),
            CustomMinimumSize = new Vector2(610, 34),
            Alignment = HorizontalAlignment.Left,
        };

        button.AddThemeFontSizeOverride("font_size", 15);
        button.Pressed += () =>
        {
            Buy(upgrade);
        };

        return button;
    }

    /// <summary>
    /// Motivo del rechazo en el idioma activo. El nucleo decide el motivo
    /// (<see cref="UpgradeRefusal"/>); la tabla pone las palabras y los datos
    /// —identificador, requisito, costo y fondos— salen del catálogo y de la
    /// carrera, no del texto que el nucleo devolvió.
    /// </summary>
    private static string RefusalText(
        UpgradeRefusal refusal, CareerUpgrade upgrade, CareerState career)
    {
        // La instancia canónica es la que manda el costo y el requisito: un
        // objeto armado por el llamador no puede cambiar la frase.
        CareerUpgrade canonical = UpgradeTree.Find(upgrade.Id) ?? upgrade;

        return refusal switch
        {
            UpgradeRefusal.AlreadyOwned => string.Format(
                Localization.Get("shop.refusal.owned"), canonical.Id),
            UpgradeRefusal.RequirementMissing => string.Format(
                Localization.Get("shop.refusal.requirement"),
                canonical.Id,
                canonical.Requires ?? string.Empty),
            UpgradeRefusal.NotEnoughFunds => string.Format(
                Localization.Get("shop.refusal.funds"),
                canonical.Id,
                canonical.Cost,
                career.Funds),
            _ => string.Format(Localization.Get("shop.refusal.unknown"), upgrade.Id),
        };
    }
}
