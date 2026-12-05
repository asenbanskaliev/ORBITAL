using System.Collections.Generic;
using Godot;
using Ors.Core.Career;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>
/// Selector de dificultad del menu principal.
///
/// El editor escala cada pieza con
/// <c>DifficultyPresets.For(GameFlow.Settings.Difficulty)</c> al colocarla, asi
/// que la eleccion hecha aca es la que define con que numeros se construye la
/// nave. Las piezas ya colocadas conservan su definicion escalada: cambiar de
/// dificultad no reescribe lo construido.
///
/// Cada boton guarda al elegir, igual que el panel de ajustes, porque ninguna
/// dificultad puede dejar la partida en un estado invalido.
///
/// Lo que se guarda es la preferencia para la proxima partida nueva, no la
/// dificultad de la partida en curso (item 472): el perfil de vuelo se compone
/// con la dificultad del mundo de la partida, que viaja en su archivo, asi que
/// tocar un nivel aca no cambia el calor ni el paracaidas de una partida
/// guardada que se continua. Ver <see cref="Main.ApplyFlightSettings"/>.
/// </summary>
public partial class DifficultySelector : CanvasLayer
{
    /// <summary>
    /// Niveles en el orden en que se muestran: de mas permisivo a mas exigente.
    /// </summary>
    private static readonly Difficulty[] Levels =
    {
        Difficulty.Easy,
        Difficulty.Normal,
        Difficulty.Hard,
        Difficulty.Realistic,
    };

    private readonly Dictionary<Difficulty, Button> _buttons = new();
    private readonly Dictionary<Difficulty, PanelContainer> _cards = new();
    private Label _details = null!;

    private LineEdit _seed = null!;
    private Label _seedNotice = null!;

    private Label _status = null!;

    public override void _Ready()
    {
        var dim = new ColorRect { Color = MenuTheme.Dim };
        AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var plate = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", MenuTheme.Surface(modal: true));
        AddChild(plate);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) };
        column.AddThemeConstantOverride("separation", MenuTheme.Gap);
        AddChild(column);

        var title = new Label { Text = Localization.Get("difficulty.title") };
        MenuTheme.Heading(title, 24);
        column.AddChild(title);
        var help = new Label
        {
            Text = Localization.Get("difficulty.help"),
            Size = new Vector2(600, 20),
            CustomMinimumSize = new Vector2(440, 0),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        MenuTheme.Text(help, 14, subdued: true);
        column.AddChild(help);

        var choices = new GridContainer { Columns = 2 };
        choices.AddThemeConstantOverride("h_separation", MenuTheme.Gap);
        choices.AddThemeConstantOverride("v_separation", MenuTheme.Gap);
        column.AddChild(choices);
        foreach (Difficulty level in Levels)
            AddLevel(choices, level);

        var details = new Button
        {
            Name = "DifficultyDetails",
            Text = Localization.Get("difficulty.details"),
            ToggleMode = true,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            CustomMinimumSize = new Vector2(115, 32),
        };
        MenuTheme.ApplyButton(details);
        column.AddChild(details);
        _details = new Label
        {
            Name = "DifficultyDetailsText",
            Size = new Vector2(600, 22),
            CustomMinimumSize = new Vector2(440, 0),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
        };
        MenuTheme.Text(_details, 13, subdued: true);
        column.AddChild(_details);
        details.Toggled += opened =>
        {
            _details.Visible = opened;
            Refresh();
        };

        AddSeedRow(column);

        var back = new Button
        {
            Text = Localization.Get("settings.back"),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            CustomMinimumSize = new Vector2(112, MenuTheme.TargetHeight),
        };
        MenuTheme.ApplyButton(back);
        back.Pressed += Close;
        column.AddChild(back);
        _status = new Label
        {
            Name = "Status",
            Text = Localization.Get(OwnSystem ? "difficulty.statusOwn" : "difficulty.status"),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Size = new Vector2(600, 22),
            CustomMinimumSize = new Vector2(440, 22),
        };
        MenuTheme.Text(_status, 13, subdued: true);
        column.AddChild(_status);

        void Reframe()
        {
            Vector2 size = GetViewport().GetVisibleRect().Size;
            float width = Mathf.Clamp(size.X - 68, 440, 620);
            column.CustomMinimumSize = new Vector2(width, 0);
            Vector2 actual = column.GetCombinedMinimumSize();
            column.Size = actual;
            column.Position = new((size.X - actual.X) * .5f, Mathf.Max(24, (size.Y - actual.Y) * .5f));
            plate.Position = column.Position - new Vector2(16, 16);
            plate.Size = actual + new Vector2(32, 32);
        }

        GetViewport().SizeChanged += Reframe;
        TreeExiting += () => GetViewport().SizeChanged -= Reframe;
        column.MinimumSizeChanged += Reframe;
        Reframe();
        Refresh();
    }

    /// <summary>Agrega el boton de un nivel y la linea que explica que cambia.</summary>
    private void AddLevel(Container parent, Difficulty level)
    {
        var card = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(156, 0),
        };
        _cards[level] = card;
        parent.AddChild(card);
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 3);
        card.AddChild(body);
        var button = new Button
        {
            Text = DisplayName(level),
            Icon = DifficultyIcon(level.ToString()),
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = new Vector2(0, MenuTheme.TargetHeight),
        };
        button.Pressed += () => Choose(level);
        body.AddChild(button);
        _buttons[level] = button;

        var detail = new Label
        {
            Text = Localization.Get(level switch
            {
                Difficulty.Easy => "difficulty.summary.easy",
                Difficulty.Normal => "difficulty.summary.normal",
                Difficulty.Hard => "difficulty.summary.hard",
                _ => "difficulty.summary.realistic",
            }),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Size = new Vector2(254, 38),
            CustomMinimumSize = new Vector2(200, 38),
        };
        MenuTheme.Text(detail, 13, subdued: true);
        body.AddChild(detail);
    }

    /// <summary>
    /// Marca la dificultad vigente y relee <c>GameFlow.Settings</c> porque
    /// guardar reemplaza la instancia.
    /// </summary>
    private void Refresh()
    {
        Difficulty current = GameFlow.Settings.Difficulty;

        foreach (Difficulty level in Levels)
        {
            MenuTheme.ApplyButton(_buttons[level], level == current ? MenuButtonRole.Primary : MenuButtonRole.Selector);
            _buttons[level].Text = level == current
                ? $"{DisplayName(level)}{Localization.Get("difficulty.marked")}"
                : DisplayName(level);
            _buttons[level].AccessibilityName = _buttons[level].Text;
            var edge = MenuTheme.Surface();
            edge.ContentMarginTop = edge.ContentMarginBottom = 6;
            edge.BorderWidthLeft = level == current ? 3 : 1;
            if (level == current) edge.BorderColor = MenuTheme.Ink;
            _cards[level].AddThemeStyleboxOverride("panel", edge);
        }
        _details.Text = Describe(current);
    }

    private static Texture2D? DifficultyIcon(string id)
    {
        if (DisplayServer.GetName() == "headless") return null;
        string geometry = id switch
        {
            "Easy" => "<path d='M4 13c4-5 8-5 12 0'/><circle cx='10' cy='7' r='2'/>",
            "Normal" => "<circle cx='10' cy='10' r='5'/><circle cx='10' cy='10' r='1'/>",
            "Hard" => "<path d='M3 16 8 6l3 5 2-3 4 8Z'/><path d='m6 11 2 1 1-2'/>",
            "Realistic" => "<circle cx='10' cy='10' r='3'/><ellipse cx='10' cy='10' rx='8' ry='4' transform='rotate(-28 10 10)'/>",
            _ => "<path d='M4 15h12M6 13l2-2 2 2m0-4 2-2 2 2'/>",
        };
        using var img = new Image();
        return img.LoadSvgFromString($"""
            <svg xmlns="http://www.w3.org/2000/svg" width="17" height="17" viewBox="0 0 20 20">
                <g fill="none" stroke="white" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">{geometry}</g>
            </svg>
            """) == Error.Ok ? ImageTexture.CreateFromImage(img) : null;
    }


    /// <summary>
    /// Fila de la semilla del terreno: el campo donde el jugador la escribe y el
    /// boton que genera una al azar.
    ///
    /// La semilla se elige aca y no en Ajustes porque pertenece a la partida que
    /// se va a crear, no a la preferencia del jugador: viaja con la partida
    /// guardada (<c>WorldSettings.TerrainSeed</c>) y la elige el vuelo al
    /// arrancar desde <see cref="GameFlow.TakeTerrainSeed"/>. La eleccion se
    /// aplica al confirmar con Enter o al tocar "Aleatoria"; escribirla no cambia
    /// nada hasta entonces, asi que un numero a medio escribir no crea un mundo.
    ///
    /// La validacion es <see cref="TerrainSeeds.TryParse"/>, la misma que prueba
    /// el nucleo: el campo no inventa un valor ni recorta en silencio lo que el
    /// jugador escribio. El largo del campo sale de
    /// <see cref="TerrainSeeds.MaximumDigits"/>, que lo deriva del tope, asi que
    /// subir el rango no deja el campo cortando la semilla nueva. El nombre del
    /// nodo lo usa el autotest para encontrar el campo, igual que las casillas del
    /// panel de ajustes.
    /// </summary>
    private void AddSeedRow(Container parent)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, MenuTheme.TargetHeight) };
        row.AddThemeConstantOverride("separation", MenuTheme.Gap);

        Texture2D? seedArt = DifficultyIcon("Seed");
        if (seedArt is not null)
        {
            var seedIcon = new TextureRect { Texture = seedArt, MouseFilter = Control.MouseFilterEnum.Ignore,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(19, 0) };
            row.AddChild(seedIcon);
        }
        var label = new Label
        {
            Text = Localization.Get("difficulty.seed"),
            CustomMinimumSize = new Vector2(200, 0),
        };
        MenuTheme.Text(label, 14);
        row.AddChild(label);
        label.TooltipText = Localization.Get("difficulty.seedHelp");

        _seed = new LineEdit
        {
            Name = "Seed",
            TooltipText = Localization.Get("difficulty.seedHelp"),
            AccessibilityName = Localization.Get("difficulty.seed"),
            Text = TerrainSeeds.Format(GameFlow.PendingTerrainSeed ?? WorldSettings.Default.TerrainSeed),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(124, 0),
            MaxLength = TerrainSeeds.MaximumDigits,
        };
        _seed.AddThemeFontSizeOverride("font_size", 15);
        _seed.AddThemeStyleboxOverride("normal", MenuTheme.Plate(MenuTheme.Backdrop, MenuTheme.QuietInk));
        MenuTheme.ApplyControlFocus(_seed);
        _seed.TextSubmitted += _ => ApplySeed();
        _seed.FocusExited += ApplySeed;
        row.AddChild(_seed);

        var random = new Button
        {
            Text = Localization.Get("difficulty.seedRandom"),
            CustomMinimumSize = new Vector2(140, 0),
        };
        MenuTheme.ApplyButton(random);
        random.Pressed += () =>
        {
            _seed.Text = TerrainSeeds.Format(RandomSeed());
            ApplySeed();
        };
        row.AddChild(random);

        parent.AddChild(row);

        _seedNotice = new Label
        {
            Text = string.Empty,
            CustomMinimumSize = new Vector2(0, 20),
        };
        MenuTheme.Text(_seedNotice, 13, subdued: true);
        parent.AddChild(_seedNotice);
    }

    /// <summary>
    /// Lee el campo y guarda la semilla para la proxima partida nueva. Un texto
    /// invalido no cambia la eleccion anterior y el aviso dice el rango.
    /// </summary>
    private void ApplySeed()
    {
        if (!TerrainSeeds.TryParse(_seed.Text, out int seed))
        {
            _seedNotice.Text = string.Format(Localization.Get("difficulty.seedInvalid"), TerrainSeeds.Maximum);
            return;
        }

        GameFlow.PendingTerrainSeed = seed;
        _seedNotice.Text = string.Format(Localization.Get("difficulty.seedChosen"), seed);
    }

    /// <summary>
    /// Semilla al azar dentro del rango que acepta el campo. El generador es el
    /// del motor, que ya lo usa el resto del juego para lo que no necesita
    /// reproducirse; la semilla que sale de aca si se guarda y se reproduce.
    /// </summary>
    private static int RandomSeed()
        => (int)(GD.Randi() % (uint)(TerrainSeeds.Maximum + 1));

    /// <summary>
    /// Guarda la dificultad elegida como preferencia para la proxima partida
    /// nueva y vuelve a marcar los botones. Una partida ya guardada conserva la
    /// suya: el mundo y el perfil de vuelo la leen del archivo (item 472).
    /// </summary>
    private void Choose(Difficulty level)
    {
        GameFlow.Settings.Difficulty = level;
        GameFlow.SaveSettings(GameFlow.Settings);

        Refresh();
        _status.Text = string.Format(
            Localization.Get(OwnSystem ? "difficulty.chosenOwn" : "difficulty.chosen"),
            DisplayName(level));
    }

    /// <summary>
    /// Indica si el jugador tiene un sistema solar propio en disco.
    ///
    /// Cambia lo que la pantalla promete (item 467): con un <c>sistema.json</c>
    /// el mundo son los cuerpos que declara ese archivo, con sus radios y
    /// órbitas tal cual, así que el preset de dificultad no lo escala. La semilla
    /// sí llega al terreno, porque el archivo no la declara. Sin el aviso, la
    /// pantalla prometía escalar un mundo que no se toca.
    /// </summary>
    private static bool OwnSystem => System.IO.File.Exists(GameFlow.SystemPath);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
            return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Close()
    {
        Visible = false;
        QueueFree();
    }

    /// <summary>Nombre de pantalla del nivel.</summary>
    private static string DisplayName(Difficulty level) => level switch
    {
        Difficulty.Easy => Localization.Get("difficulty.easy"),
        Difficulty.Normal => Localization.Get("difficulty.normal"),
        Difficulty.Hard => Localization.Get("difficulty.hard"),
        Difficulty.Realistic => Localization.Get("difficulty.realistic"),
        _ => level.ToString(),
    };

    /// <summary>
    /// Linea de que cambia, armada desde el preset del nucleo: si un
    /// multiplicador es neutro no se menciona, y si no queda ninguno se dice que
    /// la tabla de piezas se usa tal cual. Asi el texto no puede separarse de los
    /// numeros reales.
    /// </summary>
    private static string Describe(Difficulty level)
    {
        DifficultyPreset preset = DifficultyPresets.For(level);
        var changes = new List<string>();

        // El ISP no lleva clave: "ISP ×1.5" se escribe igual en los dos idiomas.
        if (preset.IspMultiplier != 1.0)
        {
            changes.Add($"ISP ×{preset.IspMultiplier:0.##}");
        }

        AddChange(changes, preset.DryMassMultiplier, "difficulty.dryMass");
        AddChange(changes, preset.EngineMassMultiplier, "difficulty.engineMass");
        AddChange(changes, preset.HeatVelocityMultiplier, "difficulty.reentryHeat");
        AddChange(changes, preset.ParachuteMultiplier, "difficulty.parachute");
        AddChange(changes, preset.SystemScale, "difficulty.system");

        return changes.Count == 0
            ? string.Format(Localization.Get("difficulty.noChanges"), DisplayName(level))
            : $"{DisplayName(level)}: {string.Join(", ", changes)}.";
    }

    /// <summary>Suma una linea de cambio si el multiplicador del preset no es neutro.</summary>
    private static void AddChange(List<string> changes, double multiplier, string key)
    {
        if (multiplier != 1.0)
        {
            changes.Add(string.Format(Localization.Get(key), multiplier));
        }
    }
}
