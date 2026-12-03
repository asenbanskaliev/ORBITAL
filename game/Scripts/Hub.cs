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

        Vector2 size = GetViewportRect().Size;

        AddChild(new ColorRect
        {
            Color = new Color(0.04f, 0.06f, 0.10f),
            Size = size,
        });

        _header = Block("Header", new Vector2(40, 24), new Vector2(1200, 0));
        _careerTitle = Title(string.Empty, 30);
        _header.AddChild(_careerTitle);
        _headerRows = Rows();
        _header.AddChild(_headerRows);
        AddChild(_header);

        _challenges = Block("Challenges", new Vector2(40, 150), new Vector2(540, 0));
        _challengeTitle = Title(string.Empty, 20);
        _challenges.AddChild(_challengeTitle);
        _challengeRows = Rows();
        _challenges.AddChild(_challengeRows);
        BuildLunarPracticeCard();
        AddChild(_challenges);

        _upgrades = Block("Upgrades", new Vector2(620, 150), new Vector2(620, 0));
        _upgradeTitle = Title(string.Empty, 20);
        _upgrades.AddChild(_upgradeTitle);
        _upgradeRows = Rows();
        _upgrades.AddChild(_upgradeRows);
        AddChild(_upgrades);

        BuildActions(size);

        Reload();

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
        RefreshLunarPracticeCard();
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
    }

    private void RenderHeader()
    {
        Clear(_headerRows);

        if (HasCareer)
        {
            _headerRows.AddChild(Line(
                string.Format(Localization.Get("hub.header.funds"), Career.Funds), 18));
            _headerRows.AddChild(Line(
                string.Format(Localization.Get("hub.header.missions"), Career.CompletedMissions), 14));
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
                CustomMinimumSize = new Vector2(1180, 0),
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

    private void BuildActions(Vector2 size)
    {
        _actions = new HBoxContainer
        {
            Name = "Actions",
            Position = new Vector2(40, size.Y - 88),
        };

        _actions.AddThemeConstantOverride("separation", 8);

        _build = Action(Localization.Get("hub.action.build"), OnBuild);
        _actions.AddChild(_build);
        _resume = Action(Localization.Get("hub.action.resume"), OnResume);
        _resume.Disabled = !System.IO.File.Exists(GameFlow.SavePath);
        _actions.AddChild(_resume);
        _settings = Action(Localization.Get("hub.action.settings"), OnSettings);
        _actions.AddChild(_settings);
        _back = Action(Localization.Get("hub.action.back"), OnBack);
        _actions.AddChild(_back);

        AddChild(_actions);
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
        var panel = new SettingsPanel();
        panel.TreeExited += OnSettingsClosed;
        AddChild(panel);
    }

    private void OnSettingsClosed()
    {
        if (IsInsideTree())
        {
            Reload();
        }
    }

    private void OnBack() => GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");

    /// <summary>Contenedor de un bloque con nombre, posicion y ancho propios.</summary>
    private static VBoxContainer Block(string name, Vector2 position, Vector2 minimum) => new()
    {
        Name = name,
        Position = position,
        CustomMinimumSize = minimum,
    };

    private static VBoxContainer Rows() => new();

    private static Label Title(string text, int fontSize)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private static Label Line(string text, int fontSize)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private static Button Action(string text, System.Action onPressed)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(210, 40),
        };

        button.AddThemeFontSizeOverride("font_size", 16);
        button.Pressed += onPressed;
        return button;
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
