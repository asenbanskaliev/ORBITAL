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

    private const float PanelWidth = 906;
    private VBoxContainer _settingsColumn = null!;
    private ColorRect _settingsDim = null!;
    private Label _optionExplanation = null!;
    private Label _savingExplanation = null!;
    private string _focusedHelp = "general";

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
    private string? _statusKey;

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

        Vector2 size = GetViewport().GetVisibleRect().Size;

        var dim = CreateSettingsBackdrop(size);
        AddChild(dim);
        _settingsDim = dim;

        var column = new VBoxContainer
        {
            Position = new Vector2(8, 8),
            CustomMinimumSize = new Vector2(PanelWidth, 0),
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        AddChild(column);
        _settingsColumn = column;
        column.AddThemeConstantOverride("separation", 6);

        var title = new Label { Text = Localization.Get("settings.title"), HorizontalAlignment = HorizontalAlignment.Left };
        MenuTheme.Heading(title, 30);
        Remember(title, "settings.title");
        column.AddChild(title);
        PlaySettingsEntry(title);
        _savingExplanation = new Label { Name = "SettingsSavingExplanation" };
        MenuTheme.Text(_savingExplanation, 13, subdued: true);
        column.AddChild(_savingExplanation);
        var panes = new HBoxContainer { Name = "SettingsPanes" };
        panes.AddThemeConstantOverride("separation", 26);
        column.AddChild(panes);
        var left = new VBoxContainer { Name = "SettingsGeneral", CustomMinimumSize = new Vector2(520, 0) };
        var right = new VBoxContainer { Name = "SettingsControls", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 4);
        right.AddThemeConstantOverride("separation", 7);
        panes.AddChild(left);
        panes.AddChild(right);

        AddCategory(left, "settings.category.general");
        AddLanguageRow(left);

        _volume = AddSlider(left, "settings.volume", 0, 100, out _volumeValue);
        _mute = new CheckButton { Text = Localization.Get("settings.mute") };
        _mute.Toggled += on => { _settings.Muted = on; Persist(); };
        Remember(_mute, "settings.mute");
        left.AddChild(_mute);

        AddCategory(left, "settings.category.flight");
        _heat = AddSlider(left, "settings.heat", 25, 300, out _heatValue);
        _parachute = AddParachuteRow(left);
        _warp = AddSlider(left, "settings.warp", 0, 3, out _warpValue);

        var videoTitle = new Label { Text = Localization.Get("settings.video") };
        MenuTheme.Heading(videoTitle, 16);
        Remember(videoTitle, "settings.video");
        left.AddChild(videoTitle);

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

        left.AddChild(videoRow);

        // El valor aplicado no se escribe desde el ajuste: se lee de la ventana,
        // porque un entorno sin ventana aplica lo que puede y no lo que se pidio.
        _videoValue = new Label { Name = "VideoApplied", CustomMinimumSize = new Vector2(520, 20) };
        MenuTheme.Text(_videoValue, 13, subdued: true);
        left.AddChild(_videoValue);

        var keysTitle = new Label { Text = Localization.Get("settings.keys") };
        MenuTheme.Heading(keysTitle, 16);
        Remember(keysTitle, "settings.keys");
        right.AddChild(keysTitle);

        // La lista de teclas va en una caja con scroll porque son 30 filas y el
        // panel no puede crecer con la ventana: sin scroll la ultima fila y el
        // boton de volver se saldrian de la pantalla.
        var scroll = new ScrollContainer
        {
            Name = "SettingsKeysScroll",
            CustomMinimumSize = new Vector2(0, 236),
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        var keysColumn = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(keysColumn);
        right.AddChild(scroll);
        SettingsControlStyle.Apply(scroll);

        foreach (KeyAction action in System.Enum.GetValues<KeyAction>())
        {
            AddKeyRow(keysColumn, action);
        }

        _optionExplanation = new Label
        {
            Name = "SettingsOptionExplanation",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(332, 42),
        };
        MenuTheme.Text(_optionExplanation, 14, subdued: true);
        right.AddChild(_optionExplanation);
        foreach (var (control, id) in new (Control, string)[]
        {
            (_language, "language"), (_volume, "volume"), (_mute, "mute"),
            (_heat, "heat"), (_parachute.GetLineEdit(), "parachute"), (_warp, "warp"),
            (_fullscreen, "fullscreen"), (_resolution, "resolution"),
        }) Explain(control, id);
        RenderExplanation();

        var footer = new HBoxContainer { Name = "SettingsFooter" };
        footer.AddThemeConstantOverride("separation", MenuTheme.Gap);
        column.AddChild(footer);

        var back = new Button { Text = Localization.Get("settings.back"), CustomMinimumSize = new Vector2(164, 40) };
        back.AddThemeFontSizeOverride("font_size", 16);
        MenuTheme.ApplyButton(back, MenuButtonRole.Primary);
        back.Pressed += Close;
        Remember(back, "settings.back");
        footer.AddChild(back);

        _status = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Name = "SettingsStatus",
            CustomMinimumSize = new Vector2(450, 36),
        };
        MenuTheme.Text(_status, 13, subdued: true);
        footer.AddChild(_status);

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
            _window.SizeChanged += SettingsResized;
        }

        RepositionSettings();
        Callable.From(RepositionSettings).CallDeferred();
        if (!SelfTest.HasFlag("--menu-test")) _language.CallDeferred(Control.MethodName.GrabFocus);
    }

    private static ColorRect CreateSettingsBackdrop(Vector2 size)
    {
        var backdrop = new ColorRect
        {
            Name = "SettingsBackdrop",
            Color = MenuTheme.Backdrop,
            Size = size,
        };
        // Presentación estática. Sin tiempo, animación ni captura de Inicio.
        // Evita cargar texturas cuando no hay renderizador.
        if (DisplayServer.GetName() == "headless") return backdrop;
        var shader = GD.Load<Shader>("res://Shaders/settings-orbital-quiet.gdshader");
        var earth = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-surface.jpg");
        var clouds = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-detail.jpg");
        if (shader is null || earth is null || clouds is null) return backdrop;
        var illustration = new ShaderMaterial { Shader = shader };
        illustration.SetShaderParameter("earth_albedo", earth);
        illustration.SetShaderParameter("earth_clouds", clouds);
        backdrop.Material = illustration;
        return backdrop;
    }

    private void SettingsResized()
    {
        ShowVideoValue();
        RepositionSettings();
        Callable.From(RepositionSettings).CallDeferred();
    }

    private void RepositionSettings()
    {
        if (!IsInsideTree()) return;
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        _settingsDim.Size = viewport;
        var needed = _settingsColumn.GetCombinedMinimumSize();
        _settingsColumn.Size = new Vector2(needed.X, needed.Y);
        _settingsColumn.Position = new Vector2(
            Mathf.Max(MinimumMargin, (viewport.X - needed.X) * .5f),
            Mathf.Max(MinimumMargin, (viewport.Y - needed.Y) * .5f));
    }

    private void AddCategory(Container parent, string key)
    {
        var heading = new Label { Text = Localization.Get(key) };
        MenuTheme.Heading(heading, 16);
        Remember(heading, key);
        parent.AddChild(heading);
    }

    private void Explain(Control control, string id)
    {
        void Activate() { _focusedHelp = id; RenderExplanation(); }
        control.FocusEntered += Activate;
        control.MouseEntered += Activate;
        if (control is OptionButton option) SettingsControlStyle.Apply(option);
        else if (control is Button button) MenuTheme.ApplyButton(button, MenuButtonRole.Selector);
        else MenuTheme.ApplyControlFocus(control);
    }

    private void RenderExplanation()
    {
        if (_optionExplanation is null) return;
        _savingExplanation.Text = Localization.Get("settings.changesSavedImmediately");
        _optionExplanation.Text = Localization.Get("settings.help." + _focusedHelp);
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
            Name = labelKey switch { "settings.volume" => "SettingsVolume", "settings.warp" => "SettingsWarp", _ => "SettingsHeat" },
            MinValue = min,
            MaxValue = max,
            Step = 1,
            CustomMinimumSize = new Vector2(240, 24),
        };
        SettingsControlStyle.Apply(slider, markRealSteps: labelKey == "settings.warp");
        row.AddChild(slider);

        valueLabel = new Label { Text = "0", CustomMinimumSize = new Vector2(70, 0) };
        MenuTheme.Text(valueLabel, 15);
        MenuTheme.ApplyBold(valueLabel);
        valueLabel.HorizontalAlignment = HorizontalAlignment.Right;
        valueLabel.VerticalAlignment = VerticalAlignment.Center;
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
        _videoValue.Text = $"{Localization.Get("settings.applied")}: {GameFlow.ActualVideo()}";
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
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, MenuTheme.TargetHeight) };

        var name = new Label
        {
            Text = KeyMap.ActionName(action),
            CustomMinimumSize = new Vector2(172, 0),
        };
        name.AddThemeFontSizeOverride("font_size", 13);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        row.AddChild(name);

        var key = new Button
        {
            Text = KeyMap.Label(action),
            CustomMinimumSize = new Vector2(73, 0),
        };
        key.AddThemeFontSizeOverride("font_size", 13);
        key.Pressed += () => BeginCapture(action, key);
        row.AddChild(key);
        Explain(key, "key");

        var reset = new Button
        {
            Text = Localization.Get("settings.reset"),
            CustomMinimumSize = new Vector2(73, 0),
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
        Explain(reset, "reset");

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

        string text = _statusKey is null ? string.Empty : Localization.Get(_statusKey);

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
        RenderExplanation();
        Callable.From(RepositionSettings).CallDeferred();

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
            _window.SizeChanged -= SettingsResized;
        }

        _window = null;
    }
}
