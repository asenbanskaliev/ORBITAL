using System.Collections.Generic;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Menu principal.
///
/// Es la puerta de entrada al juego y el unico lugar desde el que se elige que
/// hacer: construir, volar una nave de ejemplo o continuar una partida. Sin
/// esto, el jugador caia directo en una nave y tenia que descubrir el flujo
/// leyendo la linea de controles.
/// </summary>
public partial class Menu : Control
{
    private Label _status = null!;
    private Button _settingsButton = null!;
    private SettingsPanel? _openSettings;

    /// <summary>Clave del aviso que muestra la linea de estado, si hay uno.</summary>
    private string? _statusKey;

    /// <summary>
    /// Etiquetas y botones del menu con la clave de la tabla que los alimenta.
    ///
    /// Se guardan para poder reescribirlos cuando el jugador cambia de idioma en
    /// los ajustes: el menu sigue montado detras del panel, y sin esto volveria
    /// a la vista con los textos del idioma anterior.
    /// </summary>
    private readonly List<(Control Control, string Key)> _texts = new();

    public override void _Ready()
    {
        if (SelfTest.TryRun())
        {
            return;
        }

        // El banco se activa exclusivamente con su argumento y un perfil aislado.
        switch (System.Environment.GetEnvironmentVariable("ORS_SCREEN_CASE"))
        {
            case "cabina": CockpitScreenAudit.Install(this); break;
            case "menu": MenuScreenAudit.Install(this); break;
            case "pausa": PauseScreenAudit.Install(this); break;
            case "carrera": VisualScreenAudit.Install(this); break;
        }
        GameFlow.EnsureKeyBindingsLoaded();

        // El menu es la escena de arranque, asi que aca se aplica lo guardado:
        // abrir el juego tiene que respetar la pantalla completa y el tamano
        // elegidos en la sesion anterior.
        GameFlow.ApplyVideo(GameFlow.Settings);

        // El idioma va antes que la primera etiqueta: aplicarlo despues dejaria
        // este menu en el idioma de fabrica hasta el proximo cambio de escena.
        GameFlow.ApplyLanguage(GameFlow.Settings);

        var size = GetViewportRect().Size;

        var background = new ColorRect
        {
            Color = new Color(0.04f, 0.06f, 0.10f),
            Size = size,
        };
        AddChild(background);

        var title = new Label
        {
            Text = Localization.Get("app.title"),
            Position = new Vector2(size.X * 0.5f - 330, size.Y * 0.15f),
            Size = new Vector2(660, 60),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 42);
        title.AddThemeColorOverride("font_color", new Color(0.85f, 0.92f, 1.0f));
        Remember(title, "app.title");
        AddChild(title);

        var subtitle = new Label
        {
            Text = Localization.Get("app.slogan"),
            Position = new Vector2(size.X * 0.5f - 200, size.Y * 0.15f + 56),
            Size = new Vector2(400, 30),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        subtitle.AddThemeFontSizeOverride("font_size", 19);
        subtitle.Modulate = new Color(1, 1, 1, 0.65f);
        Remember(subtitle, "app.slogan");
        AddChild(subtitle);

        var tagline = new Label
        {
            Text = Localization.Get("app.tagline"),
            Position = new Vector2(size.X * 0.5f - 280, size.Y * 0.15f + 84),
            Size = new Vector2(560, 24),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        tagline.AddThemeFontSizeOverride("font_size", 12);
        tagline.Modulate = new Color(0.55f, 0.75f, 1.0f, 0.55f);
        Remember(tagline, "app.tagline");
        AddChild(tagline);

        // Las dos columnas arrancan a 0,33 del alto y no a 0,42: el aviso se
        // apoya debajo de la columna de botones y necesita 60 px propios mas la
        // separacion. Con las columnas en 0,42 el aviso caia en 594 y el margen
        // inferior bajaba a 57 px; desde 0,33 el bloque entra con el mismo
        // margen minimo de 108 px (el de arriba) y sobran 122 px abajo.
        float rowsTop = size.Y * 0.33f;

        var column = new VBoxContainer
        {
            Position = new Vector2(size.X * 0.5f - 130, rowsTop),
            Name = "MenuMainActions",
            CustomMinimumSize = new Vector2(260, 0),
        };
        column.AddThemeConstantOverride("separation", 5);

        column.AddChild(MakeButton("menu.build", OnBuild));
        column.AddChild(MakeButton("menu.quick", OnQuickStart));
        var resume = MakeButton("menu.continue", OnContinue);
        resume.Name = "MenuContinue";
        column.AddChild(resume);
        _status = new Label
        {
            Name = "MenuContinueNotice", Visible = false, MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(260, 0),
        };
        _status.AddThemeFontSizeOverride("font_size", 14);
        _status.AddThemeColorOverride("font_color", new Color(1f, .84f, .53f));
        _status.AddThemeStyleboxOverride("normal", MenuSurface(new Color(.107f, .121f, .142f), new Color(.57f, .48f, .30f), 7, 5));
        column.AddChild(_status);
        column.AddChild(MakeButton("menu.career", OnCareer));
        _settingsButton = MakeButton("menu.settings", OnSettings);
        _settingsButton.Name = "MenuOpenSettings";
        column.AddChild(_settingsButton);
        column.AddChild(MakeButton("menu.difficulty", OnDifficulty));
        column.AddChild(MakeButton("menu.quit", OnQuit));

        AddChild(column);

        // Naves de ejemplo: se lanzan sin pasar por el editor. Van en una
        // columna aparte para no alargar el menu principal.
        var examples = new VBoxContainer
        {
            Name = "MenuExampleActions",
            Position = new Vector2(size.X * 0.5f + 150, rowsTop),
            CustomMinimumSize = new Vector2(260, 0),
        };

        var examplesTitle = new Label { Text = Localization.Get("menu.examples") };
        examplesTitle.AddThemeFontSizeOverride("font_size", 14);
        examplesTitle.Modulate = new Color(0.55f, 0.75f, 1.0f, 0.75f);
        Remember(examplesTitle, "menu.examples");
        examples.AddChild(examplesTitle);

        foreach (ExampleShip ship in ExampleShips.All)
        {
            // El nombre del boton sale de la tabla y no de `DisplayName`: el
            // jugador lo lee y tiene que seguir el idioma, que es lo que
            // `Remember` logra al reescribirlo cuando se cambia en los ajustes.
            examples.AddChild(MakeButton(ExampleShips.NameKey(ship.Id), () => LaunchExample(ship)));
            if (ship.Id == ExampleVessels.ServiceId)
            {
                const string noteKey = "ship.service.purpose";
                var note = new Label
                {
                    Text = Localization.Get(noteKey),
                    CustomMinimumSize = new Vector2(260, 0),
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                note.AddThemeFontSizeOverride("font_size", 13);
                note.Modulate = new Color(.73f, .8f, .89f);
                Remember(note, noteKey);
                examples.AddChild(note);
            }
        }

        AddChild(examples);

        examples.AddThemeConstantOverride("separation", 5);

        void LayoutMenu()
        {
            Vector2 view = GetViewportRect().Size;
            background.Size = view;
            bool shortWindow = view.Y < 620;
            float top = shortWindow ? 32 : view.Y * .15f;
            float safeRows = shortWindow ? 144 : view.Y * .33f;
            title.Position = new Vector2(view.X * .5f - 330, top);
            subtitle.Position = new Vector2(view.X * .5f - 200, top + 56);
            tagline.Position = new Vector2(view.X * .5f - 280, top + 84);
            column.Position = new Vector2(view.X * .5f - 130, safeRows);
            examples.Position = new Vector2(view.X * .5f + 150, safeRows);
        }
        GetViewport().SizeChanged += LayoutMenu;
        TreeExiting += () => GetViewport().SizeChanged -= LayoutMenu;
        LayoutMenu();

        AddMapCreditsLink();
        if (SelfTest.HasFlag("--creditos-mapa-export-test"))
        {
            Callable.From(TestMapCreditsExport).CallDeferred();
            return;
        }

        // Autotest del menu: comprueba que la escena construye su interfaz y
        // que cada nave de ejemplo se puede armar y lanzar sin error.
        if (SelfTest.HasFlag("--menu-test"))
        {
            int shipButtons = 0;
            foreach (Node child in examples.GetChildren())
                if (child is Button) shipButtons++;
            bool examplesOk = shipButtons == ExampleShips.All.Count;

            // Composicion esperada de cada nave, escrita aca a mano y no leida
            // de ExampleShips: un conteo tomado de la misma lista que arma la
            // nave no compara nada. Perder una punta no invalida la estructura,
            // asi que el numero tiene que estar exigido en algun lado y este es
            // el unico lugar que ve el resultado.
            var expectedParts = new Dictionary<string, int>
            {
                ["servicio"] = 13,
                ["carga"] = 8,
            };

            var shipReports = new List<string>();
            foreach (ExampleShip ship in ExampleShips.All)
            {
                var vessel = ship.Build();
                var structure = vessel.Validate();
                int expected = expectedParts.GetValueOrDefault(ship.Id);
                bool piecesOk = expected > 0 && vessel.Parts.Count == expected;
                examplesOk &= structure.IsValid && piecesOk;
                shipReports.Add($"{ship.Id}={vessel.Parts.Count}/{structure.IsValid} " +
                                $"esperadas={expected} piezas_ok={piecesOk}");
            }

            GD.Print($"MENUTEST botones={column.GetChildCount() - 1} titulo=\"{title.Text}\" naves={shipButtons} " +
                     $"idioma_arranque={Localization.Current} lema=\"{subtitle.Text}\"");
            GD.Print($"MENUTEST naves_ejemplo={string.Join(",", shipReports)}");

            // Geometria de lo que el menu ocupa. El menu es un Control del
            // tamano del lienzo, asi que medirlo entero siempre "entra": se mide
            // el rectangulo que cubren el titulo, las dos columnas y el aviso
            // contra el viewport real. Antes no se imprimia ninguna medida y un
            // menu que se saliera del lienzo pasaba en verde.
            Vector2 viewport = GetViewport().GetVisibleRect().Size;
            Rect2 occupied = SelfTest.OccupiedRect(title)
                .Merge(SelfTest.OccupiedRect(subtitle))
                .Merge(SelfTest.OccupiedRect(tagline))
                .Merge(SelfTest.OccupiedRect(column))
                .Merge(SelfTest.OccupiedRect(examples));
            int menuMargin = SelfTest.SmallestMargin(occupied, viewport);
            bool menuFits = SelfTest.InsideScreen(occupied, viewport);

            GD.Print($"MENUTEST geometria ancho={SelfTest.Measure(occupied.Size.X)}/{SelfTest.Measure(viewport.X)} " +
                     $"alto={SelfTest.Measure(occupied.Size.Y)}/{SelfTest.Measure(viewport.Y)} " +
                     $"margen={menuMargin} entra={menuFits}");

            // El contenedor coloca el aviso inmediatamente después de su
            // control, antes de Carrera. La prueba nativa mide los rectángulos
            // tras dibujar; aquí se verifica también la relación estructural.
            bool statusInitiallyHidden = !_status.Visible;
            var career = _texts.Find(entry => entry.Key == "menu.career").Control;
            bool statusClear = ReferenceEquals(_status.GetParent(), column) && statusInitiallyHidden
                && _status.GetIndex() == resume.GetIndex() + 1
                && career.GetIndex() == _status.GetIndex() + 1;
            GD.Print($"MENUTEST aviso contiguo={statusClear} sin_tocar={statusClear}");

            // Las dos pantallas de estado del menu se abren por el mismo camino
            // que el boton del jugador y se manejan desde la escena. Dejan el
            // archivo de preferencias como estaba.
            bool screensOk = SelfTest.RunScreensTest(this);
            bool menuOk = examplesOk && menuFits && statusClear;
            GD.Print(screensOk ? "MENUTEST pantallas OK" : "MENUTEST pantallas FALLIDO");
            GD.Print(menuOk && screensOk ? "MENUTEST OK" : "MENUTEST FALLIDO");

            SelfTest.Quit(menuOk && screensOk ? 0 : 1);
        }
    }

    /// <summary>Lanza una nave de ejemplo sin pasar por el editor.</summary>
    private void LaunchExample(ExampleShip ship)
    {
        GameFlow.PendingVessel = ship.Build();
        GameFlow.StartFromSave = false;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    private Button MakeButton(string key, System.Action onPressed)
    {
        var button = new Button
        {
            Text = Localization.Get(key),
            CustomMinimumSize = new Vector2(260, 40),
        };

        button.AddThemeFontSizeOverride("font_size", 16);
        StylePanelButton(button);
        button.Pressed += onPressed;
        Remember(button, key);
        return button;
    }

    // Variantes locales de las placas de mapa/editor; no se instala un tema.
    internal static StyleBoxFlat MenuSurface(Color color, Color border, int horizontal = 9, int vertical = 5)
    {
        var box = new StyleBoxFlat { BgColor = color, BorderColor = border };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = horizontal;
        box.ContentMarginTop = box.ContentMarginBottom = vertical;
        return box;
    }

    internal static void StylePanelButton(Button button)
    {
        var edge = new Color(.29f, .49f, .69f, .87f);
        button.AddThemeStyleboxOverride("normal", MenuSurface(new Color(.077f, .13f, .22f), edge));
        button.AddThemeStyleboxOverride("hover", MenuSurface(new Color(.12f, .23f, .36f), edge));
        button.AddThemeStyleboxOverride("pressed", MenuSurface(new Color(.15f, .29f, .42f), edge));
        var ring = MenuSurface(Colors.Transparent, new Color(.69f, .85f, 1f), 0, 0);
        ring.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", ring);
    }

    /// <summary>Anota un control para reescribirlo cuando cambie el idioma.</summary>
    private void Remember(Control control, string key) => _texts.Add((control, key));

    /// <summary>
    /// Rectangulo en pixeles enteros, con el origen y el borde inferior, para
    /// que las dos coordenadas de un cruce se lean como las de la auditoria.
    /// </summary>
    private static string Edges(Rect2 rect)
        => $"x={(int)rect.Position.X}..{(int)(rect.Position.X + rect.Size.X)} " +
           $"y={(int)rect.Position.Y}..{(int)(rect.Position.Y + rect.Size.Y)}";

    /// <summary>
    /// Reescribe las etiquetas del menu con la tabla vigente.
    ///
    /// La pantalla de ajustes la llama al cambiar de idioma: el menu sigue
    /// montado detras del panel, y al cerrarlo el jugador tiene que encontrar el
    /// menu en el idioma que acaba de elegir, no en el anterior.
    /// </summary>
    public void RefreshTexts()
    {
        RefreshMapCreditsLink();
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

        if (_statusKey is not null)
        {
            _status.Text = Localization.Get(_statusKey);
        }
    }

    private void OnBuild() => GetTree().ChangeSceneToFile("res://Scenes/Editor.tscn");

    private void OnQuickStart()
    {
        // Una partida nueva no puede seguir la petición de continuar que dejó
        // otra pantalla: el vuelo decide con esta bandera qué lee del archivo.
        GameFlow.StartFromSave = false;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    private void OnContinue()
    {
        string path = GameFlow.SavePath;

        if (!System.IO.File.Exists(path))
        {
            _statusKey = "menu.noSave";
            _status.Text = Localization.Get(_statusKey);
            _status.Show();
            return;
        }

        GameFlow.StartFromSave = true;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    /// <summary>Abre el hub de carrera, que lee los tres archivos y no los escribe.</summary>
    private void OnCareer() => GetTree().ChangeSceneToFile("res://Scenes/Hub.tscn");

    private void OnSettings()
    {
        if (_openSettings is not null) return;
        var panel = new SettingsPanel();
        _openSettings = panel;
        foreach (var (control, _) in _texts)
            if (control is Button button) button.FocusMode = FocusModeEnum.None;
        panel.TreeExited += () =>
        {
            _openSettings = null;
            if (!IsInsideTree() || IsQueuedForDeletion()) return;
            foreach (var (control, _) in _texts)
                if (control is Button button) button.FocusMode = FocusModeEnum.All;
            _settingsButton.CallDeferred(Control.MethodName.GrabFocus);
        };
        AddChild(panel);
    }

    private void OnDifficulty()
    {
        var panel = new DifficultySelector();
        AddChild(panel);
    }

    private void OnQuit() => GetTree().Quit();
}
