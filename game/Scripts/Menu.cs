using System.Collections.Generic;
using System.Linq;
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
        if (System.Environment.GetEnvironmentVariable("ORS_RUNTIME_PILOT") == "1"
            && SelfTest.HasFlag("--menu-test"))
        {
            var target = (System.Runtime.Versioning.TargetFrameworkAttribute?)System.Attribute.GetCustomAttribute(
                typeof(Menu).Assembly, typeof(System.Runtime.Versioning.TargetFrameworkAttribute));
            GD.Print($"RUNTIMEPILOT tfm={target?.FrameworkName} runtime={System.Environment.Version}");
            PrintRuntimePackagingProbe();
        }
        if (SelfTest.TryRun())
        {
            return;
        }

        if (SelfTest.HasFlag("--primer-vuelo-test"))
        {
            string? profile = System.Environment.GetEnvironmentVariable("ORS_FIRST_FLIGHT_PROFILE");
            if (string.IsNullOrEmpty(profile) || !System.IO.Directory.Exists(profile)
                || System.IO.Directory.EnumerateFileSystemEntries(profile).Any())
            {
                GD.PushError("PRIMERVUELO ERROR se requiere un perfil vacío de pruebas.");
                GetTree().Quit(1);
                return;
            }
            GameFlow.UseUserDataDir(profile);
        }

        CareerScreenAudit.Install(this);
        MenuScreenAudit.Install(this);
        GameFlow.EnsureKeyBindingsLoaded();

        // El menu es la escena de arranque, asi que aca se aplica lo guardado:
        // abrir el juego tiene que respetar la pantalla completa y el tamano
        // elegidos en la sesion anterior.
        GameFlow.ApplyVideo(GameFlow.Settings);

        // El idioma va antes que la primera etiqueta: aplicarlo despues dejaria
        // este menu en el idioma de fabrica hasta el proximo cambio de escena.
        GameFlow.ApplyLanguage(GameFlow.Settings);

        var size = GetViewportRect().Size;

        var background = CreateFrontispiece();
        AddChild(background);
        float left = Mathf.Max(30, (size.X - Mathf.Min(size.X - 100, 1460)) * .5f);
        float top = Mathf.Clamp(size.Y * (size.Y < 580 ? .09f : .105f), 42, 105);

        var title = MakeWordmark();
        title.Position = new Vector2(left, top);
        AddChild(title);

        var subtitle = new Label
        {
            Text = "ROCKET SIMULATOR",
            Position = new Vector2(left, top + 72),
            Size = new Vector2(400, 30),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        MenuTheme.Heading(subtitle, 17);
        AddChild(subtitle);

        var tagline = new Label
        {
            Text = Localization.Get("app.slogan"),
            Position = new Vector2(left, top + 96),
            Size = new Vector2(560, 24),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        MenuTheme.Text(tagline, 12, subdued: true);
        Remember(tagline, "app.slogan");
        AddChild(tagline);

        float rowsTop = top + 125;

        var column = new VBoxContainer
        {
            Position = new Vector2(left, rowsTop),
            CustomMinimumSize = new Vector2(260, 0),
        };

        column.AddThemeConstantOverride("separation", 3);
        bool hasSave = GameFlow.HasSavedFlight();
        var primary = MakeButton("menu.continue", OnContinue, hasSave ? MenuButtonRole.Primary : MenuButtonRole.Secondary);
        var build = MakeButton("menu.build", OnBuild, hasSave ? MenuButtonRole.Secondary : MenuButtonRole.Primary);
        column.AddChild(hasSave ? primary : build);
        column.AddChild(hasSave ? build : primary);
        var quick = MakeButton("menu.quick", OnQuickStart);
        if (SelfTest.HasFlag("--primer-vuelo-test"))
            CallDeferred(nameof(RunFirstFlightAudit), quick);
        var career = MakeButton("menu.career", OnCareer);
        column.AddChild(quick);
        column.AddChild(career);
        column.AddChild(MakeButton("menu.settings", OnSettings));
        column.AddChild(MakeButton("menu.difficulty", OnDifficulty));
        column.AddChild(MakeButton("menu.quit", OnQuit));

        AddChild(column);

        // Compañero de «Partida rápida», no de Construir: abrir el
        // catálogo nunca lanza nada; cada opción dice qué va a lanzar.
        var side = new VBoxContainer { CustomMinimumSize = new Vector2(260, 0), Name = "MenuExamplesSide" };
        side.AddThemeConstantOverride("separation", 6);
        AddChild(side);
        var examples = new VBoxContainer { Name = "MenuExampleChoices", Visible = false };
        examples.AddThemeConstantOverride("separation", 3);
        var browse = MakeButton("menu.examples", () => { }, MenuButtonRole.Selector);
        browse.Name = "MenuExamplesToggle";
        browse.ToggleMode = true;
        browse.Icon = MenuTheme.Icon("examples");
        side.AddChild(browse);
        side.AddChild(examples);
        var archives = MakeButton("menu.archives", OnArchives);
        side.AddChild(archives);
        var examplesTitle = new Label { Text = Localization.Get("menu.examples.launchHint") };
        MenuTheme.Text(examplesTitle, 13, subdued: true);
        Remember(examplesTitle, "menu.examples.launchHint");
        examples.AddChild(examplesTitle);

        var choices = new List<Button>();
        foreach (ExampleShip ship in ExampleShips.All)
        {
            var choice = MakeButton(ExampleShips.NameKey(ship.Id), () => LaunchExample(ship));
            choice.Icon = MenuTheme.Icon(ship.Id == "servicio" ? "example-service" : "example-cargo");
            choices.Add(choice);
            examples.AddChild(choice);
        }
        void LinkExamples(bool open)
        {
            examples.Visible = open;
            browse.AccessibilityDescription = Localization.Get(open ? "menu.examples.expanded" : "menu.examples.collapsed");
            quick.FocusNext = quick.GetPathTo(browse);
            browse.FocusPrevious = browse.GetPathTo(quick);
            browse.FocusNext = browse.GetPathTo(open ? choices[0] : archives);
            archives.FocusPrevious = archives.GetPathTo(open ? choices[^1] : browse);
            archives.FocusNext = archives.GetPathTo(career);
            career.FocusPrevious = career.GetPathTo(archives);
            choices[0].FocusPrevious = choices[0].GetPathTo(browse);
            choices[^1].FocusNext = choices[^1].GetPathTo(archives);
        }
        browse.Toggled += LinkExamples;
        LinkExamples(false);
        _exampleToggle = browse;
        _refreshExampleText = () => LinkExamples(browse.ButtonPressed);
        var motion = MakeMotionToggle();
        AddChild(motion);

        // El aviso va debajo de la columna y no en un `y` fijo: en 492,4 caia
        // dentro de la banda de botones (302,4..586,4) y tapaba "Dificultad" y
        // "Salir" al pulsar Continuar sin partida. Se apoya sobre el alto que la
        // columna pide, que es la unica cifra que no envejece si el menu suma un
        // boton, y deja 16 px: 4 px de contorno por cada caja (2 x 4) mas 8 px
        // de aire para que el texto no quede pegado al borde del boton.
        const float statusSeparation = 16;
        _status = new Label
        {
            Position = new Vector2(
                left,
                rowsTop + column.GetCombinedMinimumSize().Y + statusSeparation),
            Size = new Vector2(400, 60),
            HorizontalAlignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        MenuTheme.Text(_status, 14);
        AddChild(_status);
        void Reposition()
        {
            Vector2 frame = GetViewportRect().Size;
            float x = Mathf.Max(30, (frame.X - Mathf.Min(frame.X - 100, 1460)) * .5f);
            float y = Mathf.Clamp(frame.Y * (frame.Y < 580 ? .09f : .105f), 42, 105);
            title.Position = new Vector2(x, y);
            subtitle.Position = new Vector2(x, y + 72);
            tagline.Position = new Vector2(x, y + 96);
            column.Position = new Vector2(x, y + 125);
            side.Position = new Vector2(x + 282, column.Position.Y + 80);
            motion.Position = new Vector2(frame.X - motion.GetCombinedMinimumSize().X - 20, frame.Y - 51);
            _status.Position = new Vector2(x, column.Position.Y + column.GetCombinedMinimumSize().Y + statusSeparation);
        }
        Reposition();
        Resized += Reposition;
        AddMapCreditsLink();
        if (!SelfTest.HasFlag("--menu-test")) (hasSave ? primary : build).CallDeferred(Control.MethodName.GrabFocus);
        if (SelfTest.HasFlag("--creditos-mapa-export-test"))
        {
            Callable.From(TestMapCreditsExport).CallDeferred();
            return;
        }

        // Autotest del menu: comprueba que la escena construye su interfaz y
        // que cada nave de ejemplo se puede armar y lanzar sin error.
        if (SelfTest.HasFlag("--menu-test"))
        {
            // Sin el titulo, que no es un boton.
            int shipButtons = examples.GetChildCount() - 1;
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

            GD.Print($"MENUTEST botones={column.GetChildCount()} titulo=\"{Localization.Get("app.title")}\" naves={shipButtons} " +
                     $"idioma_arranque={Localization.Current} lema=\"{tagline.Text}\"");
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
                .Merge(SelfTest.OccupiedRect(side))
                .Merge(SelfTest.OccupiedRect(_status));
            int menuMargin = SelfTest.SmallestMargin(occupied, viewport);
            bool menuFits = SelfTest.InsideScreen(occupied, viewport);

            GD.Print($"MENUTEST geometria ancho={SelfTest.Measure(occupied.Size.X)}/{SelfTest.Measure(viewport.X)} " +
                     $"alto={SelfTest.Measure(occupied.Size.Y)}/{SelfTest.Measure(viewport.Y)} " +
                     $"margen={menuMargin} entra={menuFits}");

            // El aviso no puede tapar un boton: `menu.noSave` se dibujaba encima
            // de los dos ultimos botones porque estaba en un `y` fijo. Los
            // botones todavia no estan distribuidos dentro de `_Ready` (el
            // contenedor ordena en el frame siguiente), asi que se mide la banda
            // de cada columna: el rectangulo del contenedor cubre sus botones y
            // las separaciones, y cruzarlo de mas es la forma conservadora de
            // cruzar un boton. La linea imprime los rectangulos, la separacion
            // y el veredicto, y no solo un `False`.
            Rect2 statusRect = SelfTest.OccupiedRect(_status);
            Rect2 columnRect = SelfTest.OccupiedRect(column);
            Rect2 examplesRect = SelfTest.OccupiedRect(side);

            // Separacion minima contra la columna: 4 px de contorno por cada
            // caja (2 x 4) mas 8 px de aire real. Con menos, los contornos se
            // tocan aunque las cajas no se crucen.
            const int requiredGap = 16;
            int statusGap = SelfTest.Measure(
                statusRect.Position.Y - (columnRect.Position.Y + columnRect.Size.Y));
            bool statusTouches = statusRect.Intersects(columnRect) || statusRect.Intersects(examplesRect);
            bool statusClear = !statusTouches && statusGap >= requiredGap;

            GD.Print($"MENUTEST aviso {Edges(statusRect)} columna {Edges(columnRect)} " +
                     $"ejemplos {Edges(examplesRect)} separacion={statusGap} " +
                     $"toca={statusTouches} sin_tocar={statusClear}");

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

    private ColorRect CreateFrontispiece()
    {
        var scene = new ColorRect { Color = MenuTheme.Backdrop, MouseFilter = MouseFilterEnum.Ignore };
        scene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (DisplayServer.GetName() == "headless") return scene;
        var earth = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-surface.jpg");
        var cloud = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-detail.jpg");
        var shader = GD.Load<Shader>("res://Shaders/menu-earth.gdshader");
        if (earth is null || cloud is null || shader is null) return scene;
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("earth_albedo", earth);
        material.SetShaderParameter("earth_clouds", cloud);
        scene.Material = material;
        _heroMaterial = material;
        scene.Color = Colors.White;
        return scene;
    }

    private Button MakeButton(string key, System.Action onPressed, MenuButtonRole role = MenuButtonRole.Secondary)
    {
        var button = new Button
        {
            Text = Localization.Get(key),
            CustomMinimumSize = new Vector2(260, 37),
        };

        button.Alignment = HorizontalAlignment.Left;
        button.Icon = MenuTheme.Icon(key switch
        {
            "menu.continue" => "resume",
            "menu.build" => "build",
            "menu.quick" => "flight",
            "menu.career" => "career",
            "menu.archives" => "career",
            "menu.settings" => "settings",
            "menu.difficulty" => "difficulty",
            "menu.quit" => "exit",
            _ => "",
        });
        button.AddThemeFontSizeOverride("font_size", 16);
        MenuTheme.ApplyButton(button, role);
        button.Pressed += onPressed;
        Remember(button, key);
        return button;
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

        _refreshExampleText?.Invoke();
        RefreshMotionText();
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

    private void OnArchives()
    {
        FlightArchivePanel.ShowFor(this, id =>
        {
            GameFlow.PendingArchive = Main.PrepareArchive(id);
            GameFlow.PendingVessel = null;
            GameFlow.StartFromSave = false;
            if (GetTree().ChangeSceneToFile("res://Scenes/Main.tscn") != Error.Ok)
            {
                GameFlow.PendingArchive = null;
                throw new System.IO.IOException("No se pudo abrir la escena de vuelo.");
            }
        }, Main.ArchiveWorld);
    }

    private void OnContinue()
    {
        if (!GameFlow.HasSavedFlight())
        {
            _statusKey = "menu.noSave";
            _status.Text = Localization.Get(_statusKey);
            return;
        }

        GameFlow.StartFromSave = true;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    /// <summary>Abre el hub de carrera, que lee los tres archivos y no los escribe.</summary>
    private void OnCareer() => GetTree().ChangeSceneToFile("res://Scenes/Hub.tscn");

    private void OnSettings()
    {
        Control? returnFocus = GetViewport().GuiGetFocusOwner();
        var panel = new SettingsPanel();
        panel.TreeExited += () =>
        {
            if (IsInsideTree() && IsInstanceValid(returnFocus))
                returnFocus!.CallDeferred(Control.MethodName.GrabFocus);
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
