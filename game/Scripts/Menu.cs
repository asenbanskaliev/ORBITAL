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
        bool fleetRestartWrite = SelfTest.HasFlag(Main.FleetRestartWriteFlag);
        bool fleetRestartRead = SelfTest.HasFlag(FleetRestartReadFlag);
        if ((fleetRestartWrite || fleetRestartRead) && !FleetRestartProbe.CheckProfile(GetTree(), write: fleetRestartWrite))
            return;

        if (SelfTest.TryRun())
        {
            return;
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
            CustomMinimumSize = new Vector2(260, 0),
        };

        column.AddChild(MakeButton("menu.build", OnBuild));
        column.AddChild(MakeButton("menu.quick", OnQuickStart));
        column.AddChild(MakeButton("menu.continue", OnContinue));
        column.AddChild(MakeButton("menu.career", OnCareer));
        column.AddChild(MakeButton("menu.settings", OnSettings));
        column.AddChild(MakeButton("menu.difficulty", OnDifficulty));
        column.AddChild(MakeButton("menu.quit", OnQuit));

        AddChild(column);

        // Naves de ejemplo: se lanzan sin pasar por el editor. Van en una
        // columna aparte para no alargar el menu principal.
        var examples = new VBoxContainer
        {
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
        }

        var baseExample = MakeButton("menu.exampleBase", OnBaseVisitorExample);
        baseExample.Disabled = System.IO.File.Exists(GameFlow.SystemPath);
        if (baseExample.Disabled)
            baseExample.TooltipText = Localization.Get("menu.exampleBaseStockOnly");
        examples.AddChild(baseExample);
        var dockExample = MakeButton("menu.exampleDock", OnDockStationExample);
        dockExample.Disabled = baseExample.Disabled;
        if (dockExample.Disabled)
            dockExample.TooltipText = Localization.Get("menu.exampleBaseStockOnly");
        examples.AddChild(dockExample);
        examples.AddChild(MakeButton("menu.worldLab", OpenWorldLaboratory));
        AddChild(examples);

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
                size.X * 0.5f - 200,
                rowsTop + column.GetCombinedMinimumSize().Y + statusSeparation),
            Size = new Vector2(400, 60),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _status.AddThemeFontSizeOverride("font_size", 14);
        _status.Modulate = new Color(1.0f, 0.85f, 0.5f);
        AddChild(_status);

        if (fleetRestartWrite || fleetRestartRead)
        {
            ClickFleetRestartMenu(write: fleetRestartWrite);
            return;
        }

        if (SelfTest.HasFlag("--c21-future-backup-ui"))
        {
            RunC21739Ui();
            return;
        }

        if (SelfTest.HasFlag("--lunar-practice-test"))
        {
            RunLunarPracticeUiTest();
            return;
        }

        if (SelfTest.HasFlag("--p8-stock-arrival"))
        {
            RunStockDelegatedArrival();
            return;
        }

        if (SelfTest.HasFlag("--stock-career-challenge-test"))
        {
            RunStockCareerChallenge();
            return;
        }

        if (SelfTest.HasFlag("--c22-challenge-reopen"))
        {
            RunC22ChallengeReopen();
            return;
        }

        if (SelfTest.HasFlag("--c22-purchase-test"))
        {
            RunC22Purchase();
            return;
        }

        if (SelfTest.HasFlag("--c22-invalid-challenge-test"))
        {
            RunC22InvalidChallengeStartup();
            return;
        }

        if (SelfTest.HasFlag("--world-lab-window-test"))
        {
            RunWorldLabProbe();
            return;
        }

        if (SelfTest.HasFlag("--local-workshop-window-test"))
        {
            RunWorkshopMenuProbe();
            return;
        }

        if (SelfTest.HasFlag("--dock-station-window-test"))
        {
            RunDockStationWindow();
            return;
        }

        if (SelfTest.HasFlag("--base-visitor-window-test"))
        {
            RunBaseVisitorWindow();
            return;
        }

        if (SelfTest.HasFlag("--ordinary-recovery-test"))
        {
            RunOrdinaryRecovery();
            return;
        }

        if (SelfTest.HasFlag("--ordinary-recovery-test"))
        {
            RunOrdinaryRecovery();
            return;
        }

        if (SelfTest.HasFlag("--c22-landing-replay-resume"))
        {
            RunC22LandingReplayResume();
            return;
        }

        if (SelfTest.HasFlag("--c22-editor-rejections"))
        {
            RunC22EditorRejections();
            return;
        }

        if (SelfTest.HasFlag("--c22-build-tutorial"))
        {
            RunC22BuildTutorial();
            return;
        }

        if (SelfTest.HasFlag("--c22-flight-tutorial"))
        {
            RunC22FlightTutorial();
            return;
        }

        if (SelfTest.HasFlag("--c22-order-negative"))
        {
            RunC22OrderNegative();
            return;
        }

        // Autotest del menu: comprueba que la escena construye su interfaz y
        // que cada nave de ejemplo se puede armar y lanzar sin error.
        if (SelfTest.HasFlag("--menu-test"))
        {
            // Sin el titulo, que no es un boton.
            int shipButtons = examples.GetChildCount() - 4;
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

            GD.Print($"MENUTEST botones={column.GetChildCount()} titulo=\"{title.Text}\" naves={shipButtons} " +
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
                .Merge(SelfTest.OccupiedRect(examples))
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
            Rect2 examplesRect = SelfTest.OccupiedRect(examples);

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

    private Button MakeButton(string key, System.Action onPressed)
    {
        var button = new Button
        {
            Text = Localization.Get(key),
            CustomMinimumSize = new Vector2(260, 44),
        };

        button.AddThemeFontSizeOverride("font_size", 18);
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

    private void OpenWorldLaboratory()
    {
        if (FindChild("WorldLaboratory", true, false) is null)
            AddChild(new WorldLaboratory { Name = "WorldLaboratory" });
    }

    private void OnBuild() => GetTree().ChangeSceneToFile("res://Scenes/Editor.tscn");

    private void OnBaseVisitorExample() => OnPracticeExample(dock: false);

    private void OnDockStationExample() => OnPracticeExample(dock: true);

    private void OnPracticeExample(bool dock)
    {
        if (System.IO.File.Exists(GameFlow.SystemPath))
            return;
        GameFlow.PendingVessel = null;
        GameFlow.StartFromSave = false;
        BaseVisitorTemplate.Pending = !dock;
        DockStationTemplate.Pending = dock;
        if (GetTree().ChangeSceneToFile("res://Scenes/Main.tscn") != Error.Ok)
        {
            BaseVisitorTemplate.Pending = false;
            DockStationTemplate.Pending = false;
        }
    }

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
            return;
        }

        GameFlow.StartFromSave = true;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    /// <summary>Abre el hub de carrera, que lee los tres archivos y no los escribe.</summary>
    private void OnCareer() => GetTree().ChangeSceneToFile("res://Scenes/Hub.tscn");

    private void OnSettings()
    {
        var panel = new SettingsPanel();
        AddChild(panel);
    }

    private void OnDifficulty()
    {
        var panel = new DifficultySelector();
        AddChild(panel);
    }

    private void OnQuit() => GetTree().Quit();
}
