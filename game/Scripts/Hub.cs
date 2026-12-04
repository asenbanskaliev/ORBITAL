using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Hub de carrera: cabecera con el saldo, los tres desafios del catalogo, las
/// seis mejoras agrupadas por sus tres ramas y la barra de acciones.
///
/// El hub <b>lee</b> los tres archivos existentes —<c>carrera.json</c>,
/// <c>mejoras.json</c> y <c>desafios.json</c>— por las mismas puertas que el
/// resto del juego y <b>no escribe ninguno</b>: el unico escritor sigue siendo
/// el editor. Abrir esta pantalla no puede cambiar lo guardado.
///
/// Queda fuera, por alcance medido: astronautas, tutoriales, trucos, fondo 3D y
/// autoguardado. Tampoco compra mejoras: comprar obligaria a escribir el
/// archivo y el hub no es dueno de los guardados.
/// </summary>
public partial class Hub : Control
{
    /// <summary>Carrera leida del archivo; la de fabrica cuando no hay archivo.</summary>
    public CareerState Career { get; private set; } = CareerRules.NewCareer();

    /// <summary>
    /// Indica si existe <c>carrera.json</c>. Una partida sin carrera no es lo
    /// mismo que una carrera nueva: la pantalla lo dice y no inventa un saldo.
    /// </summary>
    public bool HasCareer { get; private set; }

    /// <summary>Progreso de desafios leido; vacio si falta o es ilegible.</summary>
    public ChallengeProgress Challenges { get; private set; } = new();

    /// <summary>Aviso de lectura que la pantalla muestra; vacio si no hay nada que avisar.</summary>
    public string Notice { get; private set; } = string.Empty;

    private VBoxContainer _header = null!;
    private VBoxContainer _challenges = null!;
    private VBoxContainer _upgrades = null!;
    private HBoxContainer _actions = null!;
    private VBoxContainer _headerRows = null!;
    private VBoxContainer _challengeRows = null!;
    private VBoxContainer _upgradeRows = null!;
    private Label _careerTitle = null!;
    private Label _challengeTitle = null!;
    private Label _upgradeTitle = null!;
    private Button _build = null!;
    private Button _resume = null!;
    private Button _settings = null!;
    private Button _back = null!;
    private ColorRect _background = null!;
    private PanelContainer _headerCard = null!, _challengeCard = null!, _upgradeCard = null!;
    private Label _resumeHint = null!, _editorHint = null!;
    private SettingsPanel? _openSettings;
    private Window? _window;

    public override void _Ready()
    {
        // El idioma guardado se aplica antes de armar la primera etiqueta, como
        // en el menu y en el editor: si se aplicara despues, la pantalla quedaria
        // en el idioma anterior hasta el proximo cambio de escena.
        GameFlow.ApplyLanguage(GameFlow.Settings);

        // La prueba redirige los archivos a una carpeta temporal propia antes de
        // que la pantalla lea o escriba nada. La carpeta del jugador se sigue
        // leyendo igual, pero nadie siembra ni borra en ella (item 559).
        bool hubTest = SelfTest.HasFlag("--hub-test");

        if (hubTest)
        {
            SelfTest.PrepareHubTestDataDir();
        }

        _background = new ColorRect
        {
            Color = new Color(.028f, .045f, .078f), MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_background);

        _headerCard = Card("Header", out _header);
        _careerTitle = Title(string.Empty, 29);
        _header.AddChild(_careerTitle);
        _headerRows = Rows();
        _header.AddChild(_headerRows);
        _resume = Action("CareerResume", string.Empty, OnResume, prominent: true);
        _header.AddChild(_resume);
        _resumeHint = Help("CareerResumeHint");
        _header.AddChild(_resumeHint);

        _challengeCard = Card("Challenges", out _challenges);
        _challengeTitle = Title(string.Empty, 20);
        _challenges.AddChild(_challengeTitle);
        _challengeRows = Rows();
        _challenges.AddChild(_challengeRows);

        _upgradeCard = Card("Upgrades", out _upgrades);
        _upgradeTitle = Title(string.Empty, 20);
        _upgrades.AddChild(_upgradeTitle);
        _upgradeRows = Rows();
        _upgrades.AddChild(_upgradeRows);
        _build = Action("CareerBuild", string.Empty, OnBuild, prominent: true);
        _upgrades.AddChild(_build);
        _editorHint = Help("CareerBuildHint");
        _upgrades.AddChild(_editorHint);

        BuildActions();
        AssignFocusOrder();
        Reload();
        _window = GetWindow();
        _window.SizeChanged += RefreshSize;
        CallDeferred(nameof(LayoutCareer));
        CallDeferred(nameof(FocusFirst));

        // La prueba de escena entra por esta misma escena, como la del editor:
        // imprime su linea por bloque y termina el bucle con su veredicto.
        if (hubTest)
        {
            SelfTest.Quit(SelfTest.RunHubTest(this));
        }
    }

    /// <summary>
    /// Relee los tres archivos y vuelve a pintar los bloques. Es la misma
    /// puerta que usa el arranque de la escena: la prueba de escena la llama
    /// para medir la pantalla con archivos propios.
    /// </summary>
    public void Reload()
    {
        WriteLabels();

        HasCareer = System.IO.File.Exists(GameFlow.CareerPath);

        // Misma puerta que el vuelo y el editor (item 477): carrera y mejoras
        // salen de un solo lector validado, no de un lector nuevo.
        Career = Main.LoadCareerProgress(
            GameFlow.CareerPath, GameFlow.UpgradePath, out string? careerNotice, localizeNotice: true);
        Notice = careerNotice ?? string.Empty;

        Challenges = new ChallengeProgress();

        if (System.IO.File.Exists(GameFlow.ChallengePath))
        {
            try
            {
                // Misma puerta que el vuelo (items 709 y 716): el lector del
                // nucleo abre el respaldo cuando el vivo no valida, y la pantalla
                // recoge si hubo que usarlo para avisarlo.
                Challenges = ChallengeProgress.LoadFile(GameFlow.ChallengePath, out bool fromBackup);
                string? backupNotice = Main.BackupNoticeFor(
                    fromBackup, GameFlow.ChallengePath, localizeNotice: true);

                if (backupNotice is not null)
                {
                    Notice = Notice.Length == 0 ? backupNotice : Notice + " " + backupNotice;
                }
            }
            catch (System.Exception error)
                when (error is ChallengeException or System.IO.IOException
                      or System.UnauthorizedAccessException)
            {
                Challenges = new ChallengeProgress();
                string challengeError = Main.HubReadNotice("hub.notice.challengesRead", error);
                Notice = Notice.Length == 0
                    ? challengeError
                    : Notice + " " + challengeError;
            }
        }

        RenderHeader();
        RenderChallenges();
        RenderUpgrades();
        LayoutCareer();
    }

    /// <summary>
    /// Escribe los titulos y las acciones en el idioma activo.
    ///
    /// Se refrescan en <see cref="Reload"/>, que es la puerta que usa la escena
    /// para volver a pintar la pantalla: con las filas ya en la tabla y los
    /// titulos escritos a mano, con el idioma en ingles el hub mostraba
    /// "CARRERA" arriba de todo (item 723, fila X25 de C23-B). Las acciones
    /// entraron en el mismo refresco con el cuerpo de la pantalla (item 727):
    /// una etiqueta creada en <c>_Ready</c> y nunca reescrita se quedaba en el
    /// idioma de arranque.
    /// </summary>
    private void WriteLabels()
    {
        _careerTitle.Text = Localization.Get("hub.title.career");
        _challengeTitle.Text = Localization.Get("hub.title.challenges");
        _upgradeTitle.Text = Localization.Get("hub.title.upgrades");
        _build.Text = Localization.Get("hub.action.build");
        _resume.Text = Localization.Get("hub.action.resume");
        _settings.Text = Localization.Get("hub.action.settings");
        _back.Text = Localization.Get("hub.action.back");
        _resume.Disabled = !System.IO.File.Exists(GameFlow.SavePath);
        AssignFocusOrder();
        _resumeHint.Text = _resume.Disabled
            ? Text("Todavía no hay una partida guardada.", "No saved game yet.")
            : Text("Vuelve a tu última partida guardada.", "Return to your last saved game.");
        _editorHint.Text = Text("En el editor puedes construir y gestionar mejoras.", "Build and manage upgrades in the editor.");
    }

    private void RenderHeader()
    {
        Clear(_headerRows);

        if (HasCareer)
        {
            var stats = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            stats.AddThemeConstantOverride("separation", 13);
            var funds = Line(string.Format(Localization.Get("hub.header.funds"), Career.Funds), 18);
            funds.CustomMinimumSize = new Vector2(192, 0);
            var missions = Line(string.Format(Localization.Get("hub.header.missions"), Career.CompletedMissions), 14);
            missions.CustomMinimumSize = new Vector2(188, 0);
            missions.VerticalAlignment = VerticalAlignment.Center;
            stats.AddChild(funds);
            stats.AddChild(missions);
            _headerRows.AddChild(stats);
        }
        else
        {
            // Sin carrera no se inventa un saldo: la carrera de fabrica existe
            // para que el juego arranque, pero aca no hay partida que mostrar.
            _headerRows.AddChild(Line(Localization.Get("hub.noCareer"), 18));
            _headerRows.AddChild(Line(Localization.Get("hub.noCareer.body"), 13));
        }

        if (Notice.Length > 0)
        {
            // El aviso puede ser largo: se ajusta al ancho del bloque para que
            // no empuje la cabecera fuera del viewport.
            var notice = new Label
            {
                Text = Notice,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(420, 0),
                Size = new Vector2(540, 20),
            };
            notice.AddThemeFontSizeOverride("font_size", 12);
            _headerRows.AddChild(notice);
        }
    }

    private void RenderChallenges()
    {
        Clear(_challengeRows);

        // El activo lo elige el mismo camino que el vuelo: el primer desafio
        // del catalogo que el progreso guardado no da por cumplido.
        _challengeRows.AddChild(Line(
            string.Format(
                Localization.Get("hub.challenge.active"),
                ChallengeCatalog.Active(Challenges).Name), 13));

        foreach (Challenge challenge in ChallengeCatalog.Create())
        {
            int steps = Challenges.CompletedSteps(challenge.Id);
            string state = Localization.Get(
                Challenges.IsCompleted(challenge.Id) ? "hub.challenge.state.completed"
                : Challenges.IsFailed(challenge.Id) ? "hub.challenge.state.failed"
                : "hub.challenge.state.pending");

            _challengeRows.AddChild(Line(
                string.Format(
                    Localization.Get("hub.challenge.row"),
                    challenge.Name,
                    state,
                    steps,
                    challenge.Steps.Count), 14));
            var progress = new ProgressBar
            {
                Name = "CareerProgress" + challenge.Id, ShowPercentage = false,
                MaxValue = challenge.Steps.Count, Value = steps,
                CustomMinimumSize = new Vector2(0, 4), MouseFilter = MouseFilterEnum.Ignore,
            };
            progress.AddThemeStyleboxOverride("background", Rule(new Color(.16f, .24f, .35f)));
            progress.AddThemeStyleboxOverride("fill", Rule(new Color(.46f, .74f, .94f)));
            _challengeRows.AddChild(progress);
        }
    }

    private void RenderUpgrades()
    {
        Clear(_upgradeRows);

        CareerUpgrade[] roots = UpgradeTree.All
            .Where(upgrade => upgrade.Requires is null)
            .ToArray();

        int bought = CareerUpgrades.Ids(Career).Count;
        _upgradeRows.AddChild(Line(
            string.Format(Localization.Get("hub.upgrades.bought"), bought, UpgradeTree.All.Count), 13));

        foreach (CareerUpgrade root in roots)
        {
            // La rama sale del requisito, que es el unico dato de arbol que el
            // catalogo expone: cada raiz reune su segunda capa.
            CareerUpgrade[] branch = UpgradeTree.All
                .Where(upgrade => ReferenceEquals(RootOf(upgrade), root))
                .ToArray();

            _upgradeRows.AddChild(new HSeparator());
            int branchBought = branch.Count(upgrade => CareerUpgrades.IsPurchased(Career, upgrade.Id));
            _upgradeRows.AddChild(Line(
                string.Format(
                    Localization.Get("hub.upgrades.branch"),
                    UpgradeText.Name(root),
                    branchBought,
                    branch.Length), 15));

            foreach (CareerUpgrade upgrade in branch)
            {
                string state = Localization.Get(
                    CareerUpgrades.IsPurchased(Career, upgrade.Id)
                        ? "hub.upgrades.owned"
                        : "hub.upgrades.notOwned");

                _upgradeRows.AddChild(Line(
                    string.Format(
                        Localization.Get("hub.upgrades.row"),
                        UpgradeText.Name(upgrade),
                        upgrade.Cost,
                        state), 14));
            }
        }
    }

    /// <summary>Mejora raiz de la rama a la que pertenece una mejora.</summary>
    private static CareerUpgrade RootOf(CareerUpgrade upgrade)
    {
        CareerUpgrade current = upgrade;

        while (current.Requires is not null)
        {
            current = UpgradeTree.Find(current.Requires)!;
        }

        return current;
    }

    private void BuildActions()
    {
        _actions = new HBoxContainer { Name = "Actions" };
        _actions.AddThemeConstantOverride("separation", 6);
        _settings = Action("CareerSettings", string.Empty, OnSettings);
        _back = Action("CareerBack", string.Empty, OnBack);
        _actions.AddChild(_settings);
        _actions.AddChild(_back);
        AddChild(_actions);
    }

    private void RefreshSize() => CallDeferred(nameof(LayoutCareer));

    private void LayoutCareer()
    {
        if (!IsInsideTree()) return;
        Vector2 viewport = GetViewport().GetVisibleRect().Size;
        bool shortWindow = viewport.Y < 620;
        _upgradeRows.AddThemeConstantOverride("separation", shortWindow ? 1 : 3);
        _upgrades.AddThemeConstantOverride("separation", shortWindow ? 4 : 5);
        _header.AddThemeConstantOverride("separation", shortWindow ? 3 : 5);
        _background.Size = viewport;
        float width = Mathf.Min(970, viewport.X - 30);
        float x = (viewport.X - width) * .5f;
        float gap = shortWindow ? 8 : 12;
        float leftWidth = width * .45f;
        float rightWidth = width - leftWidth - gap;
        _headerCard.Position = new Vector2(x, shortWindow ? 12 : 16);
        _headerCard.Size = new Vector2(width, _headerCard.GetCombinedMinimumSize().Y);
        _actions.Size = _actions.GetCombinedMinimumSize();
        _actions.Position = new Vector2(x + width - _actions.Size.X - 11, _headerCard.Position.Y + 9);
        float cardsY = _headerCard.Position.Y + _headerCard.Size.Y + gap;
        _challengeCard.Position = new Vector2(x, cardsY);
        _upgradeCard.Position = new Vector2(x + leftWidth + gap, cardsY);
        _challengeCard.Size = new Vector2(leftWidth, _challengeCard.GetCombinedMinimumSize().Y);
        _upgradeCard.Size = new Vector2(rightWidth, _upgradeCard.GetCombinedMinimumSize().Y);
    }

    private void AssignFocusOrder()
    {
        Button[] controls = _resume.Disabled ? new[] { _build, _settings, _back }
            : new[] { _resume, _build, _settings, _back };
        for (int i = 0; i < controls.Length; i++)
        {
            Button button = controls[i];
            button.FocusPrevious = button.GetPathTo(controls[(i + controls.Length - 1) % controls.Length]);
            button.FocusNext = button.GetPathTo(controls[(i + 1) % controls.Length]);
        }
    }

    private void FocusFirst() => (_resume.Disabled ? _build : _resume).GrabFocus();

    public override void _ExitTree()
    {
        if (_window is not null && GodotObject.IsInstanceValid(_window))
            _window.SizeChanged -= RefreshSize;
    }

    private void OnBuild() => GetTree().ChangeSceneToFile("res://Scenes/Editor.tscn");

    /// <summary>
    /// Reanudar espeja a <see cref="Menu"/>: con partida guardada la carga, y
    /// sin archivo el boton esta deshabilitado. Un boton habilitado que solo
    /// avisa seria una puerta que miente.
    /// </summary>
    private void OnResume()
    {
        if (!System.IO.File.Exists(GameFlow.SavePath))
        {
            _resume.Disabled = true;
            return;
        }

        GameFlow.StartFromSave = true;
        GetTree().ChangeSceneToFile("res://Scenes/Main.tscn");
    }

    /// <summary>
    /// Abre los ajustes y vuelve a pintar el hub al cerrarlos.
    ///
    /// El panel puede cambiar el idioma y esta pantalla no se reconstruye al
    /// cerrarlo: sin reengancharse a su salida, el cuerpo quedaria en el idioma
    /// anterior hasta el proximo cambio de escena (item 727).
    /// </summary>
    private void OnSettings()
    {
        if (_openSettings is not null) return;
        var panel = new SettingsPanel();
        _openSettings = panel;
        foreach (Button control in new[] { _resume, _build, _settings, _back })
            control.FocusMode = FocusModeEnum.None;
        panel.TreeExited += OnSettingsClosed;
        AddChild(panel);
    }

    private void OnSettingsClosed()
    {
        _openSettings = null;
        if (IsInsideTree() && !IsQueuedForDeletion())
        {
            foreach (Button control in new[] { _resume, _build, _settings, _back })
                control.FocusMode = FocusModeEnum.All;
            Reload();
            _settings.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    private void OnBack() => GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");

    private PanelContainer Card(string name, out VBoxContainer content)
    {
        var card = new PanelContainer { Name = name, MouseFilter = MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", Plate(new Color(.058f, .095f, .155f)));
        content = Rows();
        content.AddThemeConstantOverride("separation", 5);
        card.AddChild(content);
        AddChild(card);
        return card;
    }

    private static VBoxContainer Rows() => new() { MouseFilter = MouseFilterEnum.Ignore };

    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    private static Label Title(string text, int fontSize) => Line(text, fontSize);

    private static Label Line(string text, int fontSize)
    {
        var label = new Label
        {
            Text = text, MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Size = new Vector2(380, 20),
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private static Label Help(string name)
    {
        var label = Line(string.Empty, 13);
        label.Name = name;
        label.AddThemeColorOverride("font_color", new Color(.75f, .82f, .91f));
        return label;
    }

    private static Button Action(string name, string text, System.Action onPressed, bool prominent = false)
    {
        var button = new Button
        {
            Name = name, Text = text, CustomMinimumSize = new Vector2(prominent ? 140 : 96, 36),
            SizeFlagsHorizontal = prominent ? SizeFlags.ShrinkBegin : SizeFlags.Fill,
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.AddThemeStyleboxOverride("normal", Plate(prominent ? new Color(.13f, .26f, .40f) : new Color(.077f, .13f, .22f)));
        button.AddThemeStyleboxOverride("hover", Plate(new Color(.12f, .23f, .36f)));
        button.AddThemeStyleboxOverride("pressed", Plate(new Color(.15f, .29f, .42f)));
        button.AddThemeStyleboxOverride("disabled", Plate(new Color(.061f, .086f, .13f), muted: true));
        var ring = Plate(Colors.Transparent);
        ring.BorderColor = new Color(.69f, .85f, 1);
        ring.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", ring);
        button.Pressed += onPressed;
        return button;
    }

    private static StyleBoxFlat Plate(Color fill, bool muted = false)
    {
        var box = Rule(fill);
        box.BorderColor = new Color(.29f, .49f, .69f, muted ? .42f : .87f);
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        box.ContentMarginTop = box.ContentMarginBottom = 6;
        return box;
    }

    private static StyleBoxFlat Rule(Color color)
    {
        var box = new StyleBoxFlat { BgColor = color };
        box.SetCornerRadiusAll(2);
        return box;
    }

    /// <summary>
    /// Saca las filas antes de liberarlas: la lista queda limpia en el mismo
    /// cuadro y no se dibujan filas de la lectura anterior.
    /// </summary>
    private static void Clear(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }
}
