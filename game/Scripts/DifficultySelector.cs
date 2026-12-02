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

    private LineEdit _seed = null!;
    private Label _seedNotice = null!;

    private Label _status = null!;

    public override void _Ready()
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;

        var dim = new ColorRect
        {
            Color = new Color(0.03f, 0.05f, 0.09f, 0.96f),
            Size = size,
        };
        AddChild(dim);

        var column = new VBoxContainer
        {
            Position = new Vector2(size.X * 0.5f - 280, size.Y * 0.14f),
            CustomMinimumSize = new Vector2(560, 0),
        };
        AddChild(column);

        var title = new Label
        {
            Text = Localization.Get("difficulty.title"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 30);
        column.AddChild(title);

        var help = new Label
        {
            Text = Localization.Get("difficulty.help"),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(560, 0),
        };
        help.AddThemeFontSizeOverride("font_size", 13);
        help.Modulate = new Color(1, 1, 1, 0.6f);
        column.AddChild(help);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });

        foreach (Difficulty level in Levels)
        {
            AddLevel(column, level);
        }

        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        AddSeedRow(column);

        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 22) });

        var back = new Button
        {
            Text = Localization.Get("settings.back"),
            CustomMinimumSize = new Vector2(560, 40),
        };
        back.AddThemeFontSizeOverride("font_size", 17);
        back.Pressed += Close;
        column.AddChild(back);

        _status = new Label
        {
            // El nombre lo usa el autotest para leer la linea de estado, igual que
            // el campo Seed: el aviso del sistema propio se mide sobre lo que ve
            // el jugador (item 467).
            Name = "Status",
            HorizontalAlignment = HorizontalAlignment.Center,
            Text = Localization.Get(OwnSystem ? "difficulty.statusOwn" : "difficulty.status"),
            CustomMinimumSize = new Vector2(560, 24),
        };
        _status.AddThemeFontSizeOverride("font_size", 13);
        _status.Modulate = new Color(1, 1, 1, 0.5f);
        column.AddChild(_status);

        Refresh();
    }

    /// <summary>Agrega el boton de un nivel y la linea que explica que cambia.</summary>
    private void AddLevel(Container parent, Difficulty level)
    {
        var button = new Button
        {
            Text = DisplayName(level),
            CustomMinimumSize = new Vector2(560, 40),
        };
        button.AddThemeFontSizeOverride("font_size", 17);
        button.Pressed += () => Choose(level);
        parent.AddChild(button);
        _buttons[level] = button;

        var detail = new Label
        {
            Text = Describe(level),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(560, 0),
        };
        detail.AddThemeFontSizeOverride("font_size", 12);
        detail.Modulate = new Color(1, 1, 1, 0.6f);
        parent.AddChild(detail);

        parent.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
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
            _buttons[level].Text = level == current
                ? $"{DisplayName(level)}{Localization.Get("difficulty.marked")}"
                : DisplayName(level);
        }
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
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(560, 34) };

        var label = new Label
        {
            Text = Localization.Get("difficulty.seed"),
            CustomMinimumSize = new Vector2(200, 0),
        };
        label.AddThemeFontSizeOverride("font_size", 15);
        row.AddChild(label);

        _seed = new LineEdit
        {
            Name = "Seed",
            Text = TerrainSeeds.Format(GameFlow.PendingTerrainSeed ?? WorldSettings.Default.TerrainSeed),
            CustomMinimumSize = new Vector2(160, 0),
            MaxLength = TerrainSeeds.MaximumDigits,
        };
        _seed.AddThemeFontSizeOverride("font_size", 15);
        _seed.TextSubmitted += _ => ApplySeed();
        _seed.FocusExited += ApplySeed;
        row.AddChild(_seed);

        var random = new Button
        {
            Text = Localization.Get("difficulty.seedRandom"),
            CustomMinimumSize = new Vector2(240, 0),
        };
        random.AddThemeFontSizeOverride("font_size", 15);
        random.Pressed += () =>
        {
            _seed.Text = TerrainSeeds.Format(RandomSeed());
            ApplySeed();
        };
        row.AddChild(random);

        parent.AddChild(row);

        _seedNotice = new Label
        {
            Text = Localization.Get("difficulty.status"),
            CustomMinimumSize = new Vector2(560, 20),
        };
        _seedNotice.AddThemeFontSizeOverride("font_size", 12);
        _seedNotice.Modulate = new Color(1, 1, 1, 0.6f);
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
