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
    private HBoxContainer _actions = null!, _top = null!;
    private VBoxContainer _balance = null!;
    private Label _upgradeCount = null!;
    private Button _editorLink = null!;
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
    private Control _background = null!;
    private PanelContainer _headerCard = null!, _challengeCard = null!, _upgradeCard = null!;
    private Label _resumeHint = null!, _editorHint = null!;
    private SettingsPanel? _openSettings;
    private Window? _window;
    private readonly System.Collections.Generic.List<Button> _detailsButtons = new();
    private Control? _openDetail;
    private Button? _detailOwner;

    private enum CareerMaterial { Cabin, Flight, Workshop }

    private static readonly Color FlightInk = new(.53f, .86f, .78f);
    private static readonly Color WorkshopInk = new(.82f, .74f, .96f);
    private static readonly Color NeutralInk = new(.89f, .93f, .97f);
    private static readonly Color QuietInk = new(.70f, .77f, .81f);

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

        _background = CreateCareerBackdrop();
        AddChild(_background);

        _headerCard = Card("Header", CareerMaterial.Cabin, out _header);
        _top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _top.AddThemeConstantOverride("separation", 8);
        _header.AddChild(_top);
        _careerTitle = Title("CareerHeading", 31, NeutralInk, .42f);
        _careerTitle.VerticalAlignment = VerticalAlignment.Center;
        _careerTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _careerTitle.CustomMinimumSize = new Vector2(102, 0);
        _top.AddChild(_careerTitle);
        _resume = Action("CareerResume", string.Empty, OnResume, prominent: true);
        _resume.Icon = Emblem("resume", FlightInk);
        StyleAction(_resume, CareerMaterial.Flight, highlighted: true);
        _top.AddChild(_resume);
        _build = Action("CareerBuild", string.Empty, OnBuild, prominent: true);
        _build.Icon = Emblem("build", WorkshopInk);
        StyleAction(_build, CareerMaterial.Workshop, highlighted: true);
        _top.AddChild(_build);
        var account = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        account.AddThemeStyleboxOverride("panel", Plate(new Color(.087f, .091f, .102f), border: new Color(.39f, .40f, .47f, .65f)));
        _balance = Rows();
        _balance.AddThemeConstantOverride("separation", 0);
        account.AddChild(_balance);
        _top.AddChild(account);
        BuildActions();
        _headerRows = Rows();
        _headerRows.AddThemeConstantOverride("separation", 1);
        _header.AddChild(_headerRows);
        _resumeHint = Help("CareerResumeHint");
        _header.AddChild(_resumeHint);

        _challengeCard = Card("Challenges", CareerMaterial.Flight, out _challenges);
        _challengeTitle = Title("CareerChallengeHeading", 22, FlightInk, .30f);
        SectionHeading(_challenges, _challengeTitle, "section-flight", FlightInk);
        _challengeRows = Rows();
        _challengeRows.AddThemeConstantOverride("separation", 7);
        _challenges.AddChild(_challengeRows);

        _upgradeCard = Card("Upgrades", CareerMaterial.Workshop, out _upgrades);
        _upgradeTitle = Title("CareerUpgradeHeading", 22, WorkshopInk, .30f);
        var heading = SectionHeading(_upgrades, _upgradeTitle, "section-workshop", WorkshopInk);
        _upgradeCount = Help("CareerUpgradeCount");
        _upgradeCount.AutowrapMode = TextServer.AutowrapMode.Off;
        _upgradeCount.VerticalAlignment = VerticalAlignment.Center;
        _upgradeCount.AddThemeColorOverride("font_color", new Color(.83f, .80f, .88f));
        heading.AddChild(_upgradeCount);
        _upgradeRows = Rows();
        _upgrades.AddChild(_upgradeRows);

        var editorBand = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        var editorSurface = Plate(new Color(.115f, .101f, .132f), border: new Color(.44f, .38f, .54f, .66f));
        editorSurface.ContentMarginTop = editorSurface.ContentMarginBottom = 3;
        editorBand.AddThemeStyleboxOverride("panel", editorSurface);
        var editorRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        editorBand.AddChild(editorRow);
        _editorHint = Help("CareerBuildHint");
        _editorHint.AddThemeColorOverride("font_color", new Color(.83f, .80f, .88f));
        _editorHint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _editorHint.VerticalAlignment = VerticalAlignment.Center;
        editorRow.AddChild(_editorHint);
        _editorLink = Action("CareerEditorLink", string.Empty, OnBuild);
        _editorLink.Icon = Emblem("section-workshop", WorkshopInk);
        StyleAction(_editorLink, CareerMaterial.Workshop, highlighted: true);
        editorRow.AddChild(_editorLink);
        _upgrades.AddChild(editorBand);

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

        _detailsButtons.Clear();
        _openDetail = null;
        _detailOwner = null;
        RenderHeader();
        RenderChallenges();
        RenderUpgrades();
        AssignFocusOrder();
        LayoutCareer();
    }

    /// <summary>
    /// Escribe los titulos y las acciones en el idioma activo.
    ///
    /// Se refrescan en <see cref="Reload"/>, que es la puerta que usa la escena
    /// para volver a pintar la pantalla: con las filas ya en la tabla y los
    /// titulos escritos a mano, con el idioma en ingles el hub mostraba
    /// "Carrera" arriba de todo (item 723, fila X25 de C23-B). Las acciones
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
        _resume.Visible = !_resume.Disabled;
        _resumeHint.Visible = _resume.Disabled;
        _resumeHint.Text = Text("Sin partida guardada.", "No saved game.");
        _editorHint.Text = Text("Compras en el editor", "Buy in the editor");
        _editorLink.Text = Text("Ver en el editor", "View in editor");
        _editorLink.TooltipText = _editorHint.Text;
    }

    private void RenderHeader()
    {
        Clear(_headerRows);
        Clear(_balance);
        if (HasCareer)
        {
            var funds = Line(string.Format(Localization.Get("hub.header.funds"), Career.Funds), 15);
            funds.AutowrapMode = TextServer.AutowrapMode.Off;
            funds.AddThemeColorOverride("font_color", new Color(.90f, .91f, .93f));
            funds.AddThemeFontOverride("font", BoldFont);
            _balance.AddChild(funds);
            var missions = Line(string.Format(Localization.Get("hub.header.missions"), Career.CompletedMissions), 11);
            missions.AutowrapMode = TextServer.AutowrapMode.Off;
            _balance.AddChild(missions);
        }
        else
        {
            var noCareer = Line(Localization.Get("hub.noCareer"), 13);
            noCareer.AutowrapMode = TextServer.AutowrapMode.Off;
            _balance.AddChild(noCareer);
            _headerRows.AddChild(Line(Localization.Get("hub.noCareer.body"), 12));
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
        string active = ChallengeCatalog.Active(Challenges).Name;
        var detailArea = Rows();
        int index = 0;
        foreach (Challenge challenge in ChallengeCatalog.Create())
        {
            int steps = Challenges.CompletedSteps(challenge.Id);
            bool completed = Challenges.IsCompleted(challenge.Id);
            bool failed = Challenges.IsFailed(challenge.Id);
            bool isActive = challenge.Name == active;
            string state = Localization.Get(completed ? "hub.challenge.state.completed"
                : failed ? "hub.challenge.state.failed" : "hub.challenge.state.pending");
            Color ink = failed ? new Color(.99f, .68f, .73f) : completed ? FlightInk
                : isActive ? new Color(.68f, .89f, .84f) : QuietInk;
            string visibleState = failed ? Text("Fallido", "Failed") : completed
                ? Text("Cumplido", "Done") : isActive ? Text("Activo", "Active") : Text("Pendiente", "Pending");
            var tile = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            var tileSurface = Plate(isActive ? new Color(.086f, .153f, .148f) : new Color(.062f, .106f, .113f),
                border: new Color(ink.R, ink.G, ink.B, isActive ? .62f : .23f));
            tileSurface.BorderWidthLeft = isActive ? 3 : 1;
            tile.AddThemeStyleboxOverride("panel", tileSurface);
            _challengeRows.AddChild(tile);
            var card = Rows();
            card.AddThemeConstantOverride("separation", 3);
            tile.AddChild(card);
            var strip = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            card.AddChild(strip);
            var detail = DetailPanel(detailArea, CareerMaterial.Flight, out var detailRows);
            var (shortName, emblem) = challenge.Id switch
            {
                "challenge_10km" => (Text("Alcanza 10 km", "Reach 10 km"), "ascent"),
                "challenge_orbit" => (Text("En órbita", "Into orbit"), "orbit"),
                "challenge_return" => (Text("Regreso", "Return"), "return"),
                _ => (challenge.Name, "orbit"),
            };
            var button = DetailButton(strip, $"CareerChallenge{index}", shortName, emblem, ink, detail);
            button.AccessibilityName = challenge.Name;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            string count = $"{steps}/{challenge.Steps.Count}";
            button.AccessibilityDescription = $"{visibleState}. {count}";
            var tally = Line(count, 13);
            tally.AddThemeFontOverride("font", BoldFont);
            tally.AddThemeColorOverride("font_color", NeutralInk);
            tally.CustomMinimumSize = new Vector2(37, 0);
            tally.HorizontalAlignment = HorizontalAlignment.Center;
            tally.VerticalAlignment = VerticalAlignment.Center;
            strip.AddChild(tally);
            // El estado se lee incluso si no se distinguen los colores.
            var badge = Line(visibleState, 12);
            badge.CustomMinimumSize = new Vector2(70, 0);
            badge.VerticalAlignment = VerticalAlignment.Center;
            badge.HorizontalAlignment = HorizontalAlignment.Center;
            badge.AddThemeColorOverride("font_color", ink);
            if (isActive || completed || failed)
                badge.AddThemeFontOverride("font", BoldFont);
            strip.AddChild(badge);
            var progress = new ProgressBar
            {
                Name = "CareerProgress" + challenge.Id, ShowPercentage = false,
                MaxValue = challenge.Steps.Count, Value = steps,
                CustomMinimumSize = new Vector2(0, 4), MouseFilter = MouseFilterEnum.Ignore,
            };
            progress.AddThemeStyleboxOverride("background", Rule(new Color(.17f, .24f, .25f)));
            progress.AddThemeStyleboxOverride("fill", Rule(ink));
            card.AddChild(progress);
            if (isActive)
                detailRows.AddChild(Line(string.Format(Localization.Get("hub.challenge.active"), active), 13));
            detailRows.AddChild(Line(string.Format(Localization.Get("hub.challenge.row"), challenge.Name, state, steps,
                challenge.Steps.Count), 13));
            if (!string.IsNullOrEmpty(challenge.Description))
                detailRows.AddChild(Line(challenge.Description, 13));
            detail.Hide();
            index++;
        }
        _challengeRows.AddChild(detailArea);
    }

    private void RenderUpgrades()
    {
        Clear(_upgradeRows);
        int bought = CareerUpgrades.Ids(Career).Count;
        _upgradeCount.Text = string.Format(Localization.Get("hub.upgrades.bought"), bought, UpgradeTree.All.Count);
        var grid = Rows();
        grid.AddThemeConstantOverride("separation", 5);
        _upgradeRows.AddChild(grid);
        var detailArea = Rows();
        _upgradeRows.AddChild(detailArea);
        CareerUpgrade[] roots = UpgradeTree.All.Where(upgrade => upgrade.Requires is null).ToArray();
        int slot = 0;
        foreach (CareerUpgrade root in roots)
        {
            CareerUpgrade[] branch = UpgradeTree.All.Where(upgrade => ReferenceEquals(RootOf(upgrade), root)).ToArray();
            int branchBought = branch.Count(upgrade => CareerUpgrades.IsPurchased(Career, upgrade.Id));
            var lane = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            lane.AddThemeConstantOverride("separation", 5);
            grid.AddChild(lane);
            foreach (CareerUpgrade upgrade in branch)
            {
                bool owned = CareerUpgrades.IsPurchased(Career, upgrade.Id);
                bool missing = upgrade.Requires is { } requirement && !CareerUpgrades.IsPurchased(Career, requirement);
                string state = Localization.Get(owned ? "hub.upgrades.owned" : "hub.upgrades.notOwned");
                var detail = DetailPanel(detailArea, CareerMaterial.Workshop, out var detailRows);
                // Detalle del precio y de la rama; no contiene una acción de compra.
                detailRows.AddChild(Line(string.Format(Localization.Get("hub.upgrades.branch"), UpgradeText.Name(root),
                    branchBought, branch.Length), 13));
                detailRows.AddChild(Line(string.Format(Localization.Get("hub.upgrades.row"), UpgradeText.Name(upgrade),
                    upgrade.Cost, state), 13));
                if (missing && UpgradeTree.Find(upgrade.Requires!) is { } parent)
                    detailRows.AddChild(Line(Text("Requiere: ", "Requires: ") + UpgradeText.Name(parent), 13));
                detail.Hide();

                var tileFrame = new PanelContainer
                {
                    SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore,
                };
                tileFrame.AddThemeStyleboxOverride("panel", Plate(
                    owned ? new Color(.100f, .136f, .132f) : new Color(.125f, .112f, .144f),
                    border: owned ? new Color(.35f, .48f, .46f, .74f) : new Color(.45f, .39f, .53f, .67f)));
                var tile = Rows();
                tile.AddThemeConstantOverride("separation", 3);
                tileFrame.AddChild(tile);
                if (upgrade.Requires is not null)
                {
                    var arrow = new TextureRect
                    {
                        Texture = Emblem("next", missing ? new Color(.64f, .61f, .70f) : WorkshopInk),
                        CustomMinimumSize = new Vector2(22, 22),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsVertical = SizeFlags.ShrinkCenter,
                        MouseFilter = MouseFilterEnum.Ignore,
                    };
                    lane.AddChild(arrow);
                }
                lane.AddChild(tileFrame);
                var (label, emblem) = upgrade.Id switch
                {
                    "upgrade_rcs" => ("RCS", "upgrade0"),
                    "upgrade_docking" => (Text("Atraque", "Docking"), "upgrade1"),
                    "upgrade_thermal" => (Text("Escudo", "Shield"), "upgrade2"),
                    "upgrade_landing" => (Text("Aterrizaje", "Landing"), "upgrade3"),
                    "upgrade_staging" => (Text("Etapas", "Stages"), "upgrade4"),
                    "upgrade_solar" => ("Solar", "upgrade5"),
                    _ => (UpgradeText.Name(upgrade), "build"),
                };
                var ink = owned ? FlightInk : missing ? WorkshopInk : new Color(.84f, .80f, .89f);
                var button = DetailButton(tile, $"CareerUpgrade{slot}", label, emblem, ink, detail, CareerMaterial.Workshop);
                button.AccessibilityName = UpgradeText.Name(upgrade);
                button.CustomMinimumSize = new Vector2(104, 37);
                string visibleState = owned ? Text("Comprada", "Bought")
                    : missing ? Text("Bloqueada", "Locked") : Text("Sin comprar", "Not bought");
                button.AccessibilityDescription = visibleState + (missing && UpgradeTree.Find(upgrade.Requires!) is { } requirementUpgrade
                    ? Text(". Requiere: ", ". Requires: ") + UpgradeText.Name(requirementUpgrade) : ".");
                var status = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
                status.AddThemeConstantOverride("separation", 3);
                if (owned || missing)
                    status.AddChild(SectionIcon(owned ? "state-check" : "state-lock", ink, 15));
                var badge = Line(visibleState, 12);
                badge.AutowrapMode = TextServer.AutowrapMode.Off;
                badge.AddThemeColorOverride("font_color", ink);
                badge.VerticalAlignment = VerticalAlignment.Center;
                status.AddChild(badge);
                tile.AddChild(status);
                slot++;
            }
        }
    }

    private Button DetailButton(Container row, string name, string label, string glyph, Color ink, Control detail,
        CareerMaterial material = CareerMaterial.Flight)
    {
        Button? button = null;
        button = Action(name, label, () => ShowDetail(detail, button!));
        button.Icon = Emblem(glyph, ink);
        StyleAction(button, material, highlighted: false);
        button.ToggleMode = true;
        button.TooltipText = Text("Mostrar u ocultar detalles", "Show or hide details");
        row.AddChild(button);
        _detailsButtons.Add(button);
        return button;
    }

    private void ShowDetail(Control detail, Button owner)
    {
        bool open = !ReferenceEquals(_openDetail, detail);
        _openDetail?.Hide();
        _detailOwner?.SetPressedNoSignal(false);
        _openDetail = open ? detail : null;
        _detailOwner = open ? owner : null;
        detail.Visible = open;
        owner.SetPressedNoSignal(open);
        LayoutCareer();
        CallDeferred(nameof(LayoutCareer));
    }

    private static readonly System.Collections.Generic.Dictionary<(string, Color), Texture2D> Emblems = new();

    private static Texture2D Emblem(string kind, Color ink)
    {
        if (Emblems.TryGetValue((kind, ink), out var cached)) return cached;
        string strokes = kind switch
        {
            "resume" => "M9 5l13 9L9 23z",
            "section-flight" => "M5 22h18M7 18l5-6 4 3 6-8M19 7h3v3",
            "section-workshop" => "M8 5a5 5 0 0 0 5 7l7 7-2 2-7-7A5 5 0 0 1 4 9l4 2 3-3z",
            "state-check" => "M7 14l5 5 9-10",
            "state-lock" => "M8 12h12v10H8z M10 12V9a4 4 0 0 1 8 0v3 M14 16v2",
            "next" => "M6 14h16m-6-6 6 6-6 6",
            "build" => "M4 13l10-7 10 7v11H4z M10 24v-7h8v7 M14 6V3",
            "ascent" => "M5 22h18M14 20V5m-6 7 6-7 6 7",
            "orbit" => "M4 17c0-6 13-13 18-11 5 4-5 15-12 16-3 1-6-2-6-5z M13 12h2v2h-2z M22 6v3",
            "return" => "M8 16v-3c0-7 12-7 12 0v3z M5 21c3-3 5 3 8 0s5 3 9 0 M11 7l3-4 3 4",
            "upgrade0" => "M10 10h8v8h-8z M3 14h6m10 0h6M14 3v6m0 10v6",
            "upgrade1" => "M4 8h7v12H4z M17 8h7v12h-7z M11 14h6",
            "upgrade2" => "M5 6l9-3 9 3v7c0 5-6 9-9 12-3-3-9-7-9-12z M10 14h8",
            "upgrade3" => "M7 6h14m-7 0v13m-8 3 8-7 8 7M4 24h7m6 0h7",
            "upgrade4" => "M7 4h14v8H7z M7 16h14v8H7z M4 14h20",
            _ => "M4 8h20v13H4z M4 14h20M11 8v13m6-13v13M14 4v2",
        };
        using var img = new Image();
        img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='28' height='28' viewBox='0 0 28 28'><circle cx='14' cy='14' r='13' fill='#{ink.ToHtml(false)}' opacity='.12'/><path d='{strokes}' fill='none' stroke='#{ink.ToHtml(false)}' stroke-width='1.7' stroke-linejoin='round' stroke-linecap='round'/></svg>");
        var generated = ImageTexture.CreateFromImage(img);
        Emblems.Add((kind, ink), generated);
        return generated;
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
        _top.AddChild(_actions);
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
        float width = Mathf.Min(1116, viewport.X - 32);
        float x = (viewport.X - width) * .5f;
        float gap = shortWindow ? 8 : 12;
        float leftWidth = (width - gap) * (5f / 12f);
        float rightWidth = width - leftWidth - gap;
        _headerCard.Position = new Vector2(x, shortWindow ? 12 : 16);
        _headerCard.Size = new Vector2(width, _headerCard.GetCombinedMinimumSize().Y);
        float cardsY = _headerCard.Position.Y + _headerCard.Size.Y + gap;
        _challengeCard.Position = new Vector2(x, cardsY);
        _upgradeCard.Position = new Vector2(x + leftWidth + gap, cardsY);
        _challengeCard.Size = new Vector2(leftWidth, _challengeCard.GetCombinedMinimumSize().Y);
        _upgradeCard.Size = new Vector2(rightWidth, _upgradeCard.GetCombinedMinimumSize().Y);
    }

    private void AssignFocusOrder()
    {
        Button[] controls = (_resume.Disabled ? new[] { _build } : new[] { _resume, _build })
            .Concat(_detailsButtons).Concat(new[] { _editorLink, _settings, _back }).ToArray();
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
        foreach (Button control in new[] { _resume, _build, _editorLink, _settings, _back }.Concat(_detailsButtons))
            control.FocusMode = FocusModeEnum.None;
        panel.TreeExited += OnSettingsClosed;
        AddChild(panel);
    }

    private void OnSettingsClosed()
    {
        _openSettings = null;
        if (IsInsideTree() && !IsQueuedForDeletion())
        {
            foreach (Button control in new[] { _resume, _build, _editorLink, _settings, _back }.Concat(_detailsButtons))
                control.FocusMode = FocusModeEnum.All;
            Reload();
            _settings.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    private void OnBack() => GetTree().ChangeSceneToFile("res://Scenes/Menu.tscn");

    private PanelContainer Card(string name, CareerMaterial material, out VBoxContainer content)
    {
        var card = new PanelContainer { Name = name, MouseFilter = MouseFilterEnum.Ignore };
        var (fill, edge) = material switch
        {
            CareerMaterial.Flight => (new Color(.052f, .096f, .103f, .98f), new Color(.31f, .54f, .51f, .82f)),
            CareerMaterial.Workshop => (new Color(.101f, .093f, .122f, .98f), new Color(.53f, .44f, .66f, .82f)),
            _ => (new Color(.073f, .085f, .105f, .98f), new Color(.37f, .43f, .52f, .84f)),
        };
        var surface = Plate(fill, border: edge);
        surface.SetCornerRadiusAll(11);
        surface.BorderWidthLeft = material == CareerMaterial.Cabin ? 1 : 2;
        surface.ShadowColor = new Color(0, 0, 0, .30f);
        surface.ShadowSize = 9;
        surface.ShadowOffset = new Vector2(0, 3);
        card.AddThemeStyleboxOverride("panel", surface);
        content = Rows();
        content.AddThemeConstantOverride("separation", 5);
        card.AddChild(content);
        AddChild(card);
        return card;
    }

    private static HBoxContainer SectionHeading(VBoxContainer destination, Label heading, string icon, Color ink)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 7);
        destination.AddChild(row);
        row.AddChild(SectionIcon(icon, ink, 25));
        heading.VerticalAlignment = VerticalAlignment.Center;
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(heading);
        return row;
    }

    private static TextureRect SectionIcon(string icon, Color ink, int side)
        => new()
        {
            Texture = Emblem(icon, ink),
            CustomMinimumSize = new Vector2(side, side),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };

    private static PanelContainer DetailPanel(VBoxContainer area, CareerMaterial material, out VBoxContainer rows)
    {
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        bool workshop = material == CareerMaterial.Workshop;
        panel.AddThemeStyleboxOverride("panel", Plate(workshop ? new Color(.126f, .114f, .146f)
                : new Color(.073f, .120f, .122f),
            border: workshop ? new Color(.48f, .42f, .57f) : new Color(.36f, .56f, .53f)));
        rows = Rows();
        rows.AddThemeConstantOverride("separation", 3);
        panel.AddChild(rows);
        area.AddChild(panel);
        return panel;
    }

    private static Control CreateCareerBackdrop()
    {
        bool legacyQa = OS.GetCmdlineUserArgs().Contains("--career-screen-audit")
            && System.Environment.GetEnvironmentVariable("ORS_CAREER_BACKDROP_BEFORE") == "1";
        // La escena headless mide la interfaz, no dibuja el limbo. No solicita las
        // texturas cartográficas al renderizador nulo, que no puede liberarlas al salir.
        if (!legacyQa && DisplayServer.GetName() != "headless")
        {
            var shader = GD.Load<Shader>("res://Shaders/career-earth-limb.gdshader");
            var earth = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-surface.jpg");
            var clouds = GD.Load<Texture2D>("res://Assets/PlanetMaps/earth-detail.jpg");
            if (shader is not null && earth is not null && clouds is not null)
            {
                var material = new ShaderMaterial { Shader = shader };
                material.SetShaderParameter("earth_albedo", earth);
                material.SetShaderParameter("earth_clouds", clouds);
                return new ColorRect
                {
                    Name = "CareerEarthBackdrop",
                    Color = Colors.White,
                    Material = material,
                    MouseFilter = MouseFilterEnum.Ignore,
                };
            }
        }

        // Testigo de comparación nativa y respaldo sin recursos gráficos.
        return new TextureRect
        {
            Name = "CareerLegacyBackdrop",
            Texture = BuildBackdrop(),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private static Texture2D BuildBackdrop()
    {
        // Original de ORBITAL: horizonte suave y órbitas de baja intensidad, independiente de la partida.
        const string backdrop = """
        <svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720" viewBox="0 0 1280 720">
          <defs>
            <linearGradient id="space" x2="0" y2="1">
              <stop stop-color="#08111f"/><stop offset="1" stop-color="#101c33"/>
            </linearGradient>
            <radialGradient id="air">
              <stop stop-color="#294b67"/><stop offset="1" stop-color="#102238"/>
            </radialGradient>
          </defs>
          <rect width="1280" height="720" fill="url(#space)"/>
          <path d="M-120 668Q630 358 1340 625M-120 694Q630 385 1340 650"
                fill="none" stroke="#315675" stroke-opacity=".52"/>
          <path d="M-80 755Q610 499 1370 717V780H-80Z" fill="url(#air)"/>
          <path d="M-80 755Q610 499 1370 717" fill="none" stroke="#48718d" stroke-opacity=".7"/>
          <g fill="#acc6df" fill-opacity=".52">
            <circle cx="74" cy="480" r="1"/><circle cx="186" cy="557" r="1"/>
            <circle cx="368" cy="469" r="1.2"/><circle cx="690" cy="542" r="1"/>
            <circle cx="848" cy="492" r="1.2"/><circle cx="1127" cy="466" r="1.2"/>
            <circle cx="1211" cy="573" r="1"/><circle cx="968" cy="566" r="1.4"/>
          </g>
        </svg>
        """;
        using var img = new Image();
        if (img.LoadSvgFromString(backdrop) != Error.Ok)
        {
            img.SetData(1, 1, false, Image.Format.Rgba8, new byte[] { 8, 17, 31, 255 });
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static VBoxContainer Rows() => new() { MouseFilter = MouseFilterEnum.Ignore };

    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    private static FontVariation? _boldFont;
    private static FontVariation BoldFont => _boldFont ??= new FontVariation
    {
        BaseFont = ThemeDB.FallbackFont,
        VariationEmbolden = .28f,
    };

    private static Label Title(string name, int fontSize, Color ink, float weight)
    {
        var label = Line(string.Empty, fontSize);
        label.Name = name;
        label.AddThemeColorOverride("font_color", ink);
        label.AddThemeFontOverride("font", new FontVariation
        {
            BaseFont = ThemeDB.FallbackFont,
            VariationEmbolden = weight,
        });
        return label;
    }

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
        StyleAction(button, CareerMaterial.Cabin, highlighted: prominent);
        button.Pressed += onPressed;
        return button;
    }

    private static void StyleAction(Button button, CareerMaterial material, bool highlighted)
    {
        var (quiet, strong, hover, pressed, edge, accent) = material switch
        {
            CareerMaterial.Flight => (new Color(.080f, .125f, .134f), new Color(.119f, .265f, .240f),
                new Color(.125f, .224f, .212f), new Color(.150f, .308f, .278f), new Color(.35f, .56f, .52f), FlightInk),
            CareerMaterial.Workshop => (new Color(.145f, .127f, .171f), new Color(.222f, .176f, .278f),
                new Color(.204f, .167f, .247f), new Color(.270f, .213f, .329f), new Color(.54f, .46f, .66f), WorkshopInk),
            _ => (new Color(.120f, .139f, .171f), new Color(.188f, .221f, .269f), new Color(.17f, .20f, .25f),
                new Color(.215f, .253f, .302f), new Color(.42f, .49f, .60f), NeutralInk),
        };
        button.AddThemeColorOverride("font_color", highlighted ? accent.Lightened(.19f) : NeutralInk);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
        button.AddThemeStyleboxOverride("normal", Plate(highlighted ? strong : quiet, border: edge));
        button.AddThemeStyleboxOverride("hover", Plate(hover, border: edge.Lightened(.20f)));
        button.AddThemeStyleboxOverride("pressed", Plate(pressed, border: accent));
        button.AddThemeStyleboxOverride("hover_pressed", Plate(pressed.Lightened(.08f), border: accent));
        button.AddThemeStyleboxOverride("disabled", Plate(new Color(.085f, .095f, .108f), muted: true, border: new Color(edge, .35f)));
        var ring = Plate(Colors.Transparent, border: accent.Lightened(.26f));
        ring.SetBorderWidthAll(2);
        button.AddThemeStyleboxOverride("focus", ring);
    }

    private static StyleBoxFlat Plate(Color fill, bool muted = false, Color? border = null)
    {
        var box = Rule(fill);
        box.BorderColor = border ?? new Color(.29f, .49f, .69f, muted ? .42f : .87f);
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
