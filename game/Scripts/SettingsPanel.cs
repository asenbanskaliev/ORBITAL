using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Pantalla de ajustes: volumen, silencio, limite de tiempo acelerado,
/// dificultad termica, dificultad de paracaidas, pantalla completa, resolucion,
/// idioma y reasignacion de teclas. Cada control guarda al moverse, sin boton de
/// confirmar, porque nada de esto puede dejar el juego en un estado invalido.
/// </summary>
public partial class SettingsPanel : CanvasLayer
{
    /// <summary>
    /// Idiomas que ofrece el selector, en el orden en que aparecen. La etiqueta
    /// es el nombre del idioma en ese idioma (`language.*`), no el nombre del
    /// idioma activo: el jugador tiene que reconocer el que busca aunque no
    /// entienda el idioma en el que esta la pantalla.
    /// </summary>
    private static readonly (Language Language, string Key)[] OfferedLanguages =
    {
        (Language.Spanish, "language.spanish"),
        (Language.English, "language.english"),
    };

    /// <summary>
    /// Margen minimo, en pixeles, que la columna de ajustes deja arriba y abajo.
    ///
    /// El item 435 lo exige: con la posicion fija de antes (12% del alto) la
    /// columna quedaba a menos de un pixel del borde a 720 y cualquier fila
    /// nueva la empujaba fuera de la pantalla. Centrada con este colchon, la
    /// prueba de escena (`--menu-test`, linea `MENUTEST ajustes`) comprueba que
    /// se respeta y se pone roja si alguien lo baja o agrega filas de mas.
    /// </summary>
    private const float MinimumMargin = 8f;

    private GameSettings _settings = null!;

    private HSlider _volume = null!;
    private HSlider _heat = null!;
    private HSlider _warp = null!;
    private SpinBox _parachute = null!;
    private CheckButton _mute = null!;
    private CheckButton _fullscreen = null!;
    private OptionButton _resolution = null!;
    private OptionButton _language = null!;

    private Label _volumeValue = null!;
    private Label _heatValue = null!;
    private Label _warpValue = null!;
    private Label _videoValue = null!;
    private Label _status = null!;

    /// <summary>
    /// Ventana cuya senal de tamano mantiene al dia la linea del video. Se
    /// guarda para desconectarla al cerrar el panel: la ventana vive mas que la
    /// pantalla.
    /// </summary>
    private Window? _window;

    /// <summary>Clave del texto que muestra la linea de estado.</summary>
    private string _statusKey = "settings.saved";

    /// <summary>
    /// Tecla que el mensaje de estado nombra, si la frase la lleva. Se guarda la
    /// tecla y no el texto: al cambiar de idioma la frase se rearma con el
    /// nombre que la tabla da en el idioma nuevo, igual que el resto de la
    /// pantalla.
    /// </summary>
    private Key? _statusPressed;

    /// <summary>
    /// Filas que la carga del archivo de teclas movio, mientras la linea de
    /// estado las informa. Se guardan las acciones y no la frase armada por la
    /// misma razon que <see cref="_statusPressed"/>: el texto se rearma con la
    /// tabla vigente. Cualquier otro estado la reemplaza.
    ///
    /// La pantalla no decide cuando el aviso deja de valer: <see cref="KeyMap"/>
    /// lo publica solo mientras el mapa sea el que la ultima carga dejo, y aca se
    /// copia al abrir. Reasignar desde esta misma pantalla lo reemplaza por la
    /// frase del cambio, que es lo mismo que ya hizo el mapa.
    /// </summary>
    private System.Collections.Generic.IReadOnlyList<KeyAction>? _statusMoved;

    /// <summary>
    /// Controles con texto fijo y la clave que los alimenta. Se guardan para
    /// reescribirlos cuando el jugador cambia de idioma desde esta misma
    /// pantalla: la eleccion se aplica al instante, sin cerrar y reabrir.
    /// </summary>
    private readonly System.Collections.Generic.List<(Control Control, string Key)> _texts = new();

    /// <summary>
    /// Filas de teclas: el nombre de la accion y el boton de la tecla. No entran
    /// en <see cref="_texts"/> porque su texto no es una clave de la tabla sino
    /// el resultado de <see cref="KeyMap"/>, que consulta las claves
    /// `keys.action.*` y `keys.key.*` de la tabla vigente.
    /// </summary>
    private readonly System.Collections.Generic.List<(Label Name, Button Key, KeyAction Action)> _keyRows = new();

    /// <summary>Accion que espera la proxima tecla, si hay una captura abierta.</summary>
    private KeyAction? _capturing;
    private Button? _captureButton;
    private VBoxContainer _cardColumn = null!;
    private Panel _cardFrame = null!;
    private ScrollContainer _cardBody = null!;
    private ColorRect _modalShield = null!;

    public override void _Ready()
    {
        // El panel edita el ajuste vigente y no una copia: es el mismo objeto que
        // guarda <see cref="GameFlow.SaveSettings"/> y que lee el resto del
        // juego. Con una copia, el proximo guardado de esta pantalla pisaba lo
        // que otro dueno —la tecla de silencio, el selector de dificultad—
        // hubiera escrito mientras la pantalla estaba abierta.
        //
        // Trabajar sobre la instancia no deja nada sin confirmar: cada control
        // guarda al moverse y la pantalla no tiene boton de cancelar, asi que no
        // hay un estado intermedio que una copia fuera a proteger. Los valores
        // estan en rango porque las dos puertas —cargar el archivo y guardar—
        // pasan por `GameSettings.Clamped`.
        _settings = GameFlow.Settings;

        // El título de la pantalla anterior no debe competir con Ajustes.
        // La placa es local; el escudo intercepta ratón y rueda en todo el viewport.
        _modalShield = new ColorRect
        {
            Name = "SettingsShield",
            Color = new Color(.028f, .045f, .078f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            ZIndex = -2,
        };
        AddChild(_modalShield);
        _cardColumn = new VBoxContainer { Name = "SettingsCard", CustomMinimumSize = new Vector2(536, 0) };
        _cardColumn.AddThemeConstantOverride("separation", 6);
        AddChild(_cardColumn);
        _cardFrame = new Panel { Name = "SettingsFrame", MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = -1 };
        _cardFrame.AddThemeStyleboxOverride("panel", Menu.MenuSurface(new Color(.058f, .095f, .155f, 1),
            new Color(.29f, .49f, .69f, .87f)));
        AddChild(_cardFrame);

        var title = new Label
        {
            Name = "SettingsTitle", Text = Localization.Get("settings.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 25);
        Remember(title, "settings.title");
        _cardColumn.AddChild(title);
        _cardColumn.AddChild(new HSeparator());

        _cardBody = new ScrollContainer
        {
            Name = "SettingsBody", FocusMode = Control.FocusModeEnum.None, FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            MouseForcePassScrollEvents = false,
        };
        _cardColumn.AddChild(_cardBody);
        var column = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(520, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        column.AddThemeConstantOverride("separation", 5);
        _cardBody.AddChild(column);

        AddLanguageRow(column);

        _volume = AddSlider(column, "settings.volume", 0, 100, out _volumeValue);
        _mute = new CheckButton { Name = "SettingsMute", Text = Localization.Get("settings.mute") };
        _mute.Toggled += on => { _settings.Muted = on; Persist(); };
        Remember(_mute, "settings.mute");
        column.AddChild(_mute);

        column.AddChild(new HSeparator());
        _heat = AddSlider(column, "settings.heat", 25, 300, out _heatValue);
        _parachute = AddParachuteRow(column);
        _warp = AddSlider(column, "settings.warp", 0, 3, out _warpValue);

        column.AddChild(new HSeparator());

        var videoTitle = new Label { Text = Localization.Get("settings.video") };
        videoTitle.AddThemeFontSizeOverride("font_size", 15);
        Remember(videoTitle, "settings.video");
        column.AddChild(videoTitle);

        var videoRow = new HBoxContainer { CustomMinimumSize = new Vector2(520, 34) };

        // Los nombres van fijos porque el autotest del menu encuentra estos dos
        // controles por nombre: con dos casillas, buscar por tipo ya no dice
        // cual es el silencio y cual la pantalla completa.
        _fullscreen = new CheckButton
        {
            Name = "Fullscreen",
            Text = Localization.Get("settings.fullscreen"),
            CustomMinimumSize = new Vector2(260, 0),
        };
        _fullscreen.AddThemeFontSizeOverride("font_size", 15);
        _fullscreen.Toggled += on =>
        {
            _settings.Fullscreen = on;
            Apply();
            Persist();

            // Persist aplica el modo a la ventana; la linea se reescribe
            // despues para no quedar con el tamano anterior.
            ShowVideoValue();
        };
        Remember(_fullscreen, "settings.fullscreen");
        videoRow.AddChild(_fullscreen);

        _resolution = new OptionButton
        {
            Name = "Resolution",
            CustomMinimumSize = new Vector2(240, 0),
        };
        _resolution.AddThemeFontSizeOverride("font_size", 15);
        Menu.StylePanelButton(_resolution);

        foreach (VideoResolution mode in VideoModes.Supported)
        {
            _resolution.AddItem(mode.ToString());
        }

        _resolution.ItemSelected += index =>
        {
            if (index < 0 || index >= VideoModes.Supported.Count)
            {
                return;
            }

            _settings.Resolution = VideoModes.Supported[(int)index];
            Apply();
            Persist();

            // Persist aplica el tamano a la ventana; la linea se reescribe
            // despues para decir el tamano nuevo y no el que habia al elegir.
            ShowVideoValue();
        };
        videoRow.AddChild(_resolution);

        column.AddChild(videoRow);

        // El valor aplicado no se escribe desde el ajuste: se lee de la ventana,
        // porque un entorno sin ventana aplica lo que puede y no lo que se pidio.
        _videoValue = new Label { Name = "VideoApplied", CustomMinimumSize = new Vector2(520, 20) };
        _videoValue.AddThemeFontSizeOverride("font_size", 12);
        _videoValue.Modulate = new Color(1, 1, 1, 0.6f);
        column.AddChild(_videoValue);

        column.AddChild(new HSeparator());

        var keysTitle = new Label { Text = Localization.Get("settings.keys") };
        keysTitle.AddThemeFontSizeOverride("font_size", 15);
        Remember(keysTitle, "settings.keys");
        column.AddChild(keysTitle);

        // Una sola superficie de desplazamiento evita dejar atrapada la
        // rueda entre dos listas. El pie y Volver permanecen fijos.
        var keysColumn = new VBoxContainer { CustomMinimumSize = new Vector2(500, 0) };
        column.AddChild(keysColumn);

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            AddKeyRow(keysColumn, action);
        }

        _cardColumn.AddChild(new HSeparator());

        var back = new Button { Name = "SettingsBack", Text = Localization.Get("settings.back"), CustomMinimumSize = new Vector2(0, 38) };
        back.AddThemeFontSizeOverride("font_size", 16);
        Menu.StylePanelButton(back);
        back.Pressed += Close;
        Remember(back, "settings.back");
        _cardColumn.AddChild(back);

        _status = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Text = Localization.Get(_statusKey),
            Name = "SettingsSavedNotice", CustomMinimumSize = new Vector2(520, 24),
            Size = new Vector2(536, 24), AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.Modulate = new Color(1, 1, 1, 0.5f);
        _cardColumn.AddChild(_status);

        // El archivo de teclas se lee al arrancar, mucho antes de que exista
        // esta pantalla: el aviso de lo que la carga movio vive en `KeyMap` y
        // se escribe aca, que es donde el jugador ve las teclas.
        ShowLoadNotice();

        Refresh();

        // La ventana confirma el tamano pedido en su propio aviso, que puede
        // llegar despues del guardado del control. Escuchar ese aviso es lo que
        // mantiene la linea del video al dia sin cerrar y reabrir el panel: es
        // el defecto V3 de `analisis/C08-VENTANA-RESULTADO.md`.
        _window = GetWindow();

        if (_window is not null)
        {
            _window.SizeChanged += ShowVideoValue;
            _window.SizeChanged += LayoutSettingsCard;
        }

        LayoutSettingsCard();
        _cardColumn.Resized += FrameSettingsCard;
        CallDeferred(nameof(LayoutSettingsCard));
        ConfigureFocusCycle();
        _language.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void LayoutSettingsCard()
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        _modalShield.Size = size;
        // Cabecera y pie fijos; sólo se reduce el área desplazable.
        _cardBody.CustomMinimumSize = new Vector2(536, Mathf.Clamp(size.Y - 178, 100, 520));
        Vector2 needed = _cardColumn.GetCombinedMinimumSize();
        _cardColumn.Size = needed;
        _cardColumn.Position = new Vector2((size.X - needed.X) * .5f,
            Mathf.Max(MinimumMargin + 6, (size.Y - needed.Y) * .5f));
        FrameSettingsCard();
    }

    private void FrameSettingsCard()
    {
        if (!IsInsideTree()) return;
        _cardFrame.Position = _cardColumn.Position - new Vector2(9, 8);
        _cardFrame.Size = _cardColumn.Size + new Vector2(18, 16);
    }

    private void ConfigureFocusCycle()
    {
        var items = new System.Collections.Generic.List<Control>();
        void Visit(Node node)
        {
            if (node is Control control && control.FocusMode == Control.FocusModeEnum.All && !items.Contains(control))
                items.Add(control);
            if (node is SpinBox spinner && !items.Contains(spinner.GetLineEdit()))
                items.Add(spinner.GetLineEdit());
            foreach (Node child in node.GetChildren())
                Visit(child);
        }
        Visit(_cardColumn);
        for (int i = 0; i < items.Count; i++)
        {
            Control here = items[i];
            here.FocusNext = here.GetPathTo(items[(i + 1) % items.Count]);
            here.FocusPrevious = here.GetPathTo(items[(i + items.Count - 1) % items.Count]);
        }
    }

    /// <summary>
    /// Fila del selector de idioma. Guarda y aplica al elegir: no hay boton de
    /// confirmar, igual que el resto de los ajustes.
    /// </summary>
    private void AddLanguageRow(Container parent)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(520, 34) };

        var name = new Label { Text = Localization.Get("settings.language"), CustomMinimumSize = new Vector2(200, 0) };
        name.AddThemeFontSizeOverride("font_size", 15);
        Remember(name, "settings.language");
        row.AddChild(name);

        _language = new OptionButton
        {
            Name = "Language",
            CustomMinimumSize = new Vector2(240, 0),
        };
        _language.AddThemeFontSizeOverride("font_size", 15);
        Menu.StylePanelButton(_language);

        for (int i = 0; i < OfferedLanguages.Length; i++)
        {
            _language.AddItem(Localization.Get(OfferedLanguages[i].Key));
        }

        _language.ItemSelected += index =>
        {
            if (index < 0 || index >= OfferedLanguages.Length)
            {
                return;
            }

            _settings.UiLanguage = OfferedLanguages[(int)index].Language;

            // Persist guarda el archivo y aplica las tablas antes de reescribir
            // esta pantalla: la eleccion se ve en el acto.
            Persist();
            Retranslate();
            NotifyLanguageChanged();
        };

        row.AddChild(_language);
        parent.AddChild(row);
    }

    /// <summary>
    /// Fila del multiplicador del area de los paracaidas que elige el jugador.
    ///
    /// Mismo rango que la dificultad termica —25 a 300 por ciento, 100 es
    /// normal— y guarda al moverse, como el resto de la pantalla. El valor se
    /// multiplica con el del preset de dificultad en
    /// <see cref="GameSettings.ParachuteMultiplierFor"/>; aca solo se elige el
    /// eje del jugador.
    ///
    /// Es un control numerico y no un deslizador porque el area se elige en
    /// pasos de 5 puntos y el valor se lee de un vistazo, y porque la pantalla
    /// conserva sus tres deslizadores, que es la cuenta que mide la prueba de
    /// escena de los ajustes (`SelfTest.Screens.cs`).
    /// </summary>
    private SpinBox AddParachuteRow(Container parent)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(520, 34) };

        // La etiqueta sale de la tabla y tiene su propia clave de ajuste: el
        // nombre de la accion de vuelo (`keys.action.*`) no es el de este
        // ajuste, y prestarlo dejaba el mismo texto con dos duenos.
        var name = new Label
        {
            Text = Localization.Get("settings.parachute"),
            CustomMinimumSize = new Vector2(200, 0),
        };
        name.AddThemeFontSizeOverride("font_size", 15);
        Remember(name, "settings.parachute");
        row.AddChild(name);

        var spin = new SpinBox
        {
            Name = "Parachute",
            MinValue = 25,
            MaxValue = 300,
            Step = 5,
            Suffix = "%",
            CustomMinimumSize = new Vector2(240, 0),
        };

        // Guarda al moverse, como el resto: escribe el porcentaje en
        // GameSettings.ParachuteDifficulty al pasar por Apply.
        spin.ValueChanged += _ =>
        {
            Apply();
            Persist();
        };
        row.AddChild(spin);

        parent.AddChild(row);
        return spin;
    }

    private HSlider AddSlider(Container parent, string labelKey, double min, double max, out Label valueLabel)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(520, 34) };

        var name = new Label { Text = Localization.Get(labelKey), CustomMinimumSize = new Vector2(200, 0) };
        name.AddThemeFontSizeOverride("font_size", 15);
        Remember(name, labelKey);
        row.AddChild(name);

        var slider = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = 1,
            CustomMinimumSize = new Vector2(240, 24),
        };
        row.AddChild(slider);

        valueLabel = new Label { Text = "0", CustomMinimumSize = new Vector2(70, 0) };
        valueLabel.AddThemeFontSizeOverride("font_size", 15);
        row.AddChild(valueLabel);

        parent.AddChild(row);

        slider.ValueChanged += _ =>
        {
            Apply();
            Persist();
        };

        return slider;
    }

    /// <summary>
    /// Vuelca los ajustes actuales en los controles, sin emitir ninguna senal.
    ///
    /// Abrir la pantalla no es un cambio del jugador. Cuando cada asignacion
    /// emitia la senal del control, su llamada a <see cref="Apply"/> escribia el
    /// paracaidas con el valor que el `SpinBox` tenia en ese momento —el minimo,
    /// 25— y abrir Ajustes dejaba `ParachuteDifficulty` en 0,25, en memoria y en
    /// el archivo. Es el hallazgo 16 de `analisis/REVISION-455.md`; la sonda de
    /// la unidad 462 lo midio (`antes_ajuste=0,250 control=25,000`) y la prueba
    /// `MENUTEST ajustes_abrir` lo mide ahora.
    ///
    /// Por eso el refresco tampoco llama a <see cref="Apply"/>: poblados los
    /// controles, escribir los ajustes desde ellos seria reescribir lo que se
    /// acaba de leer, y un valor que no cae en el paso del deslizador se
    /// redondearia al abrir. Solo se refrescan las etiquetas de valor.
    ///
    /// Los deslizadores y el `SpinBox` heredan de `Range`, que trae
    /// `SetValueNoSignal`; las casillas lo tienen como `SetPressedNoSignal`, que
    /// este archivo ya usaba para la pantalla completa.
    /// </summary>
    private void Refresh()
    {
        _volume.SetValueNoSignal(System.Math.Round(_settings.MasterVolume * 100.0));
        _heat.SetValueNoSignal(System.Math.Round(_settings.HeatDifficulty * 100.0));
        _parachute.SetValueNoSignal(System.Math.Round(_settings.ParachuteDifficulty * 100.0));
        _warp.SetValueNoSignal(_settings.MaxPhysicsTimewarpIndex);
        _mute.SetPressedNoSignal(_settings.Muted);

        _fullscreen.SetPressedNoSignal(_settings.Fullscreen);
        _resolution.Selected = SupportedIndex(_settings.Resolution);
        _language.Selected = LanguageIndex(_settings.UiLanguage);
        ShowValues();
    }

    /// <summary>Posicion del idioma en la lista ofrecida; 0 si no esta.</summary>
    private static int LanguageIndex(Language language)
    {
        for (int i = 0; i < OfferedLanguages.Length; i++)
        {
            if (OfferedLanguages[i].Language == language)
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>Copia los controles a los ajustes y muestra su valor.</summary>
    private void Apply()
    {
        _settings.MasterVolume = _volume.Value / 100.0;
        _settings.HeatDifficulty = _heat.Value / 100.0;
        _settings.ParachuteDifficulty = _parachute.Value / 100.0;
        _settings.MaxPhysicsTimewarpIndex = (int)_warp.Value;
        _settings.Fullscreen = _fullscreen.ButtonPressed;

        if (_resolution.Selected >= 0 && _resolution.Selected < VideoModes.Supported.Count)
        {
            _settings.Resolution = VideoModes.Supported[_resolution.Selected];
        }

        ShowValues();
    }

    /// <summary>
    /// Escribe el valor de cada control al lado y el video aplicado, sin tocar
    /// los ajustes.
    ///
    /// Va separado de <see cref="Apply"/> porque el refresco de la pantalla
    /// necesita las etiquetas y no un guardado: pintar la pantalla no puede
    /// reescribir lo que se acaba de leer del archivo.
    /// </summary>
    private void ShowValues()
    {
        string[] speeds = { "1x", "2x", "3x", "5x" };
        int index = System.Math.Clamp((int)_warp.Value, 0, 3);

        _volumeValue.Text = $"{_volume.Value:0}%";
        _heatValue.Text = $"x{_heat.Value / 100.0:0.00}";
        _warpValue.Text = speeds[index];

        ShowVideoValue();
    }

    /// <summary>
    /// Escribe el video que la ventana tiene en este momento.
    ///
    /// Va separado de <see cref="ShowValues"/> porque se vuelve a llamar cuando
    /// la ventana confirma un tamano o un modo nuevo. El pedido de resolucion se
    /// aplica despues de que el control guarda —<see cref="Apply"/> corre antes
    /// de <see cref="Persist"/>— y la ventana puede tardar un cuadro en quedar
    /// del tamano pedido: escribir la linea una sola vez al elegir dejaba
    /// `Aplicado: Windowed 1280x720` con la ventana ya en 1920x1080 hasta reabrir
    /// el panel. Es el defecto V3 de `analisis/C08-VENTANA-RESULTADO.md`; lo mide
    /// `MENUTEST ajustes_video`.
    /// </summary>
    private void ShowVideoValue()
    {
        var actualSize = DisplayServer.WindowGetSize();
        bool english = Localization.Current == Language.English;
        string mode = DisplayServer.WindowGetMode() switch
        {
            DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen => Localization.Get("settings.fullscreen"),
            DisplayServer.WindowMode.Maximized => english ? "Maximized" : "Maximizada",
            DisplayServer.WindowMode.Minimized => english ? "Minimized" : "Minimizada",
            _ => english ? "Windowed" : "Ventana",
        };
        _videoValue.Text = $"{Localization.Get("settings.applied")}: {mode} {actualSize.X}x{actualSize.Y}";
    }

    /// <summary>Posicion de la resolucion en la lista ofrecida; 0 si no esta.</summary>
    private static int SupportedIndex(VideoResolution resolution)
    {
        for (int i = 0; i < VideoModes.Supported.Count; i++)
        {
            if (VideoModes.Supported[i] == resolution)
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>
    /// Agrega una fila accion + tecla + restaurar. El boton de la tecla arma la
    /// captura: la proxima pulsacion se ata a esa accion y se guarda.
    /// </summary>
    private void AddKeyRow(Container parent, KeyAction action)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(500, 28) };

        var name = new Label
        {
            Text = KeyMap.ActionName(action),
            CustomMinimumSize = new Vector2(230, 0),
        };
        name.AddThemeFontSizeOverride("font_size", 13);
        row.AddChild(name);

        var key = new Button
        {
            Text = KeyMap.Label(action),
            CustomMinimumSize = new Vector2(110, 0),
        };
        key.AddThemeFontSizeOverride("font_size", 13);
        key.Pressed += () => BeginCapture(action, key);
        row.AddChild(key);

        var reset = new Button
        {
            Text = Localization.Get("settings.reset"),
            CustomMinimumSize = new Vector2(110, 0),
        };
        reset.AddThemeFontSizeOverride("font_size", 13);
        reset.Pressed += () =>
        {
            GameFlow.ResetKey(action);
            key.Text = KeyMap.Label(action);
            SetStatus("settings.done");
        };
        Remember(reset, "settings.reset");
        row.AddChild(reset);

        _keyRows.Add((name, key, action));
        parent.AddChild(row);
    }

    private void BeginCapture(KeyAction action, Button button)
    {
        _capturing = action;
        _captureButton = button;
        button.Text = "...";
        SetStatus("settings.rebind");
    }

    private void StopCapture(KeyAction action)
    {
        _capturing = null;

        if (_captureButton is not null)
        {
            _captureButton.Text = KeyMap.Label(action);
            _captureButton = null;
        }
    }

    /// <summary>
    /// Toma la tecla mientras hay una captura abierta. Consume el evento para
    /// que la tecla no llegue al juego que esta debajo del panel.
    /// </summary>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_capturing is not KeyAction action)
        {
            return;
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        if (key.Keycode == Key.Escape)
        {
            StopCapture(action);
            SetStatus("settings.done");
            return;
        }

        if (!GameFlow.BindKey(action, key.Keycode, out KeyRefusal refusal))
        {
            // El motivo lo clasifica el mapa; la frase la arma la tabla. Un
            // rechazo sin frase propia no puede dejar la linea muda: cae en la
            // del conflicto, que es la que el jugador ya conocia.
            SetStatus(KeyBindings.ReasonKey(refusal) ?? "settings.keyTaken", key.Keycode);
            return;
        }

        StopCapture(action);
        SetStatus("settings.done");
    }

    private void Persist()
    {
        GameFlow.SaveSettings(_settings);
        SetStatus("settings.done");
    }

    /// <summary>
    /// Escribe la linea de estado con una clave de la tabla y, cuando la frase
    /// la nombra, la tecla que se pulso.
    /// </summary>
    private void SetStatus(string key, Key? pressed = null)
    {
        _statusKey = key;
        _statusPressed = pressed;
        _statusMoved = null;
        RenderStatus();
    }

    /// <summary>
    /// Pasa a la linea de estado las filas que la carga del archivo movio.
    ///
    /// El canal es la linea de estado y no una ventana modal porque la pantalla
    /// no tiene ninguna: el unico lugar de texto libre que no altera el layout
    /// es la linea de abajo. Es informativo, no una confirmacion: el mapa ya
    /// quedo asi al cargar y la reparacion no se pregunta.
    ///
    /// <see cref="KeyMap.Moved"/> ya viene vacio cuando el mapa dejo de ser el
    /// de la carga —el jugador lo reasigno o lo guardo—, asi que abrir Ajustes
    /// sobre un mapa tocado no repite un aviso que ya no describe nada.
    /// </summary>
    private void ShowLoadNotice()
    {
        if (KeyMap.Moved.Count == 0)
        {
            return;
        }

        _statusMoved = KeyMap.Moved;
        RenderStatus();
    }

    /// <summary>
    /// Arma el texto de la linea de estado desde la tabla. Se llama al fijar el
    /// estado, al mostrar el aviso de la carga y al cambiar de idioma: el texto
    /// no se guarda ya armado, porque la frase y los nombres de accion y tecla
    /// viven en la tabla y cambian con el idioma.
    /// </summary>
    private void RenderStatus()
    {
        if (_statusMoved is { Count: > 0 } moved)
        {
            // Una sola fila se nombra con su tecla nueva. Varias se cuentan: la
            // linea es una sola y la lista de abajo ya muestra cada tecla, asi
            // que nombrarlas a todas la haria crecer fuera de la pantalla.
            _status.Text = moved.Count == 1
                ? string.Format(
                    Localization.Get("settings.keyMoved"),
                    $"{KeyMap.ActionName(moved[0])} ({KeyMap.Label(moved[0])})")
                : string.Format(Localization.Get("settings.keyMovedMany"), moved.Count);
            return;
        }

        string text = Localization.Get(_statusKey);

        _status.Text = _statusPressed is Key pressed
            ? string.Format(text, KeyMap.KeyLabel(pressed))
            : text;
    }

    /// <summary>Anota un control para reescribirlo cuando cambie el idioma.</summary>
    private void Remember(Control control, string key) => _texts.Add((control, key));

    /// <summary>
    /// Reescribe los textos de la pantalla con la tabla vigente.
    ///
    /// Se llama al elegir idioma: el panel no se cierra ni se reconstruye, asi
    /// que sus etiquetas, su titulo y su linea de estado cambian en el acto. Las
    /// filas de teclas salen de la misma tabla: <see cref="KeyMap.ActionName"/>
    /// lee `keys.action.*` y <see cref="KeyMap.Label"/> lee `keys.key.*`. Se
    /// reescriben sobre los controles que ya estan, sin rearmar la lista, para
    /// que el scroll y el foco no se muevan.
    /// </summary>
    private void Retranslate()
    {
        foreach ((Control control, string key) in _texts)
        {
            string text = Localization.Get(key);

            switch (control)
            {
                case Label label:
                    label.Text = text;
                    break;
                case Button button:
                    button.Text = text;
                    break;
            }
        }

        foreach ((Label name, Button key, KeyAction action) in _keyRows)
        {
            name.Text = KeyMap.ActionName(action);

            // El boton que espera una captura muestra "..." y no la tecla:
            // pisarlo dejaria la pantalla diciendo que la tecla ya esta puesta
            // mientras el panel sigue esperando la nueva.
            if (key != _captureButton)
            {
                key.Text = KeyMap.Label(action);
            }
        }

        // La linea de estado se arma igual que el resto desde la tabla: la frase
        // del rechazo nombra la tecla, y un texto ya formateado se quedaria con
        // el `{0}` o con el nombre de la tecla del idioma anterior. Hoy el
        // selector de idioma guarda y deja `settings.done` en la linea, asi que
        // en la practica se lee "Guardado."; el rearmado es la guarda para
        // cualquier frase con tecla que sobreviva a un cambio de idioma.
        RenderStatus();

        // Solo las etiquetas: cambiar de idioma ya guardo sus valores, y
        // reescribir los ajustes desde los controles volveria a redondear los
        // que no caen en el paso del deslizador.
        ShowValues();
    }

    /// <summary>
    /// Avisa al menu que sigue montado detras del panel: sus etiquetas tambien
    /// tienen que quedar en el idioma nuevo al cerrar los ajustes, y el menu no
    /// se reconstruye al cerrar este panel.
    /// </summary>
    private void NotifyLanguageChanged()
    {
        for (Node? node = GetParent(); node is not null; node = node.GetParent())
        {
            if (node is Menu menu)
            {
                menu.RefreshTexts();
                return;
            }
        }
    }

    private void Close()
    {
        GameFlow.SaveSettings(_settings);
        Visible = false;
        QueueFree();
    }

    /// <summary>
    /// Suelta el aviso de tamano de la ventana. La ventana sobrevive al panel:
    /// sin esto, su senal seguiria llamando a una etiqueta liberada.
    /// </summary>
    public override void _ExitTree()
    {
        if (_window is not null && GodotObject.IsInstanceValid(_window))
        {
            _window.SizeChanged -= ShowVideoValue;
            _window.SizeChanged -= LayoutSettingsCard;
        }

        _window = null;
    }
}
