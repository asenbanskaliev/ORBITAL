using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo se instala en la exportación de esta rama de auditoría.
public partial class CareerScreenAudit : Node
{
    private string? _out;
    private Vector2I _expected;
    private bool _english;
    private readonly List<string> _manifest = new();
    internal static void Install(Menu menu)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--career-screen-audit")) return;
        var root = menu.GetTree().Root;
        if (root.GetNodeOrNull<CareerScreenAudit>("OrsCareerAudit") is not null) return;
        var audit = new CareerScreenAudit { Name = "OrsCareerAudit" };
        audit.Prepare(root);
        root.CallDeferred(Node.MethodName.AddChild, audit);
    }

    private void Prepare(Window root)
    {
        _out = System.Environment.GetEnvironmentVariable("ORS_SCREEN_OUT");
        _english = System.Environment.GetEnvironmentVariable("ORS_SCREEN_ENGLISH") == "1";
        _expected = _english ? new(1920, 1080) : new(1280, 720);
        string? profile = System.Environment.GetEnvironmentVariable("ORS_SCREEN_PROFILE");
        if (string.IsNullOrWhiteSpace(_out) || string.IsNullOrWhiteSpace(profile)
            || Directory.EnumerateFileSystemEntries(profile).Any())
            throw new InvalidOperationException("La auditoría exige directorio de salida y perfil aislado vacío.");
        GameFlow.UseUserDataDir(profile);
        GameSettingsStore.Save(new GameSettings
        {
            UiLanguage = _english ? Language.English : Language.Spanish,
            Resolution = new VideoResolution(_expected.X, _expected.Y),
        }, Path.Combine(profile, "ajustes.json"));
        root.ContentScaleSize = _expected;
    }

    public override void _Ready()
    {
        if (_out is not null) CallDeferred(nameof(Run));
    }

    private async void Run()
    {
        try
        {
            GetTree().Root.GrabFocus();
            await Screen<Menu>();
            Need(GetViewport().GetVisibleRect().Size == new Vector2(_expected.X, _expected.Y)
                && Localization.Current == (_english ? Language.English : Language.Spanish),
                "ventana o idioma inicial incorrectos");
            await Click("menu.career");
            var hub = await Screen<Hub>();
            bool backdropCheck = System.Environment.GetEnvironmentVariable("ORS_CAREER_BACKDROP_CHECK") == "1";
            bool legacyBackdrop = System.Environment.GetEnvironmentVariable("ORS_CAREER_BACKDROP_BEFORE") == "1";
            if (backdropCheck)
            {
                var plane = hub.FindChild(legacyBackdrop ? "CareerLegacyBackdrop" : "CareerEarthBackdrop",
                    true, false) as Control;
                Need(plane is not null && plane.IsVisibleInTree()
                    && (legacyBackdrop ? plane is TextureRect
                        : plane.Material is ShaderMaterial { Shader.ResourcePath: "res://Shaders/career-earth-limb.gdshader" }),
                    "El fondo nativo no es el que corresponde al caso de comparación.");
                GD.Print($"CAREERBACKDROP variante={(legacyBackdrop ? "antes" : "despues")}");
            }
            var resume = hub.FindChild("CareerResume", true, false) as Button
                ?? throw new InvalidOperationException("Falta Reanudar en la escena real.");
            var build = FindNamed<Button>("CareerBuild");
            Need(!hub.HasCareer && string.IsNullOrEmpty(hub.Notice) && resume.Disabled && !resume.IsVisibleInTree()
                && GetViewport().GuiGetFocusOwner() == build, "la carrera vacía propone reanudar o no destaca Construir");
            Need(!File.Exists(GameFlow.CareerPath) && !File.Exists(GameFlow.UpgradePath)
                && !File.Exists(GameFlow.ChallengePath), "entrar a Carrera escribió en un perfil sin progreso");
            Need(Controls<ProgressBar>(hub).Count() == 3 && Controls<ProgressBar>(hub).All(p => p.Value == 0),
                "el perfil vacío muestra barras con progreso no guardado");
            await Capture("04-centro-carrera", "Carrera real sin progreso; Reanudar oculto si no hay guardado y Construir con foco.");
            await Click("hub.action.back");
            await Screen<Menu>();
            await Click("menu.quick");
            var flight = await Screen<Main>();
            await KeyPress(Enum.Parse<Key>(KeyBindings.Fixed.OrbitJump));
            Need(flight.CareerAuditAltitude > 90_000, "no se preparó la nave de prueba para guardar");
            await KeyPress(KeyMap.KeyFor(KeyAction.Save));
            Need(File.Exists(GameFlow.SavePath), "no se creó un guardado real en el perfil QA");
            await KeyPress(KeyMap.KeyFor(KeyAction.Pause));
            await Click("pause.menu");
            await Screen<Menu>();

            // Progreso sembrado sólo en el perfil desechable. Se distingue
            // del guardado de vuelo, que sí se produjo con la tecla del juego.
            File.WriteAllText(GameFlow.CareerPath,
                "{\"Version\":1,\"Funds\":4321,\"UnlockedParts\":[],\"CompletedMissions\":3}");
            File.WriteAllText(GameFlow.UpgradePath, "{\"Version\":1,\"PurchasedUpgrades\":[\"upgrade_rcs\"]}");
            File.WriteAllText(GameFlow.ChallengePath,
                "{\"Version\":1,\"Challenges\":[{\"ChallengeId\":\"challenge_10km\",\"CompletedSteps\":[\"step_5km\",\"step_10km\"],\"Completed\":true,\"Failed\":false}]}");
            string[] paths = { GameFlow.CareerPath, GameFlow.UpgradePath, GameFlow.ChallengePath, GameFlow.SavePath };
            string[] fingerprints = paths.Select(path => Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))).ToArray();
            await Click("menu.career");
            hub = await Screen<Hub>();
            resume = FindNamed<Button>("CareerResume");
            build = FindNamed<Button>("CareerBuild");
            Need(hub.HasCareer && hub.Career.Funds == 4321 && hub.Career.CompletedMissions == 3
                && hub.Challenges.IsCompleted("challenge_10km") && !resume.Disabled
                && GetViewport().GuiGetFocusOwner() == resume,
                "la carrera con guardado no lee los datos o no prioriza Reanudar");
            var altitude = FindNamed<ProgressBar>("CareerProgresschallenge_10km");
            Need(altitude.Value == 2 && altitude.MaxValue == 2, "la barra no publica los dos pasos reales");
            Need(FindNamed<PanelContainer>("Header").GetGlobalRect().Encloses(resume.GetGlobalRect())
                && FindNamed<PanelContainer>("Header").GetGlobalRect().Encloses(build.GetGlobalRect()),
                "las acciones no quedaron asociadas a sus bloques");
            await KeyPress(Key.Tab);
            Need(GetViewport().GuiGetFocusOwner() == build && SameFiles(),
                "Tab no llegó a Construir o se escribieron los datos al abrir");
            var challengeCard = FindNamed<PanelContainer>("Challenges");
            var upgradesCard = FindNamed<PanelContainer>("Upgrades");
            var details = Controls<Button>(Current)
                .Where(button => button.Name.ToString().StartsWith("CareerChallenge", StringComparison.Ordinal)
                    || button.Name.ToString().StartsWith("CareerUpgrade", StringComparison.Ordinal)).ToArray();
            Need(details.Length == 9 && details.All(button => button.Icon is not null
                && button.Size.X >= 90 && button.Size.Y >= 36
                && GetViewport().GetVisibleRect().Encloses(button.GetGlobalRect())),
                "faltan pictogramas o la zona enlazada es demasiado pequeña");
            var labels = Controls<Label>(challengeCard).Concat(Controls<Label>(upgradesCard)).ToArray();
            int rows = labels.Sum(label => label.GetLineCount());
            int chars = labels.Sum(label => label.Text.Length) + details.Sum(button => button.Text.Length);
            Need(rows <= 16 && chars <= 380 && !Controls<Label>(upgradesCard)
                .Any(label => label.Text.Contains("250", StringComparison.Ordinal)),
                $"la vista plegada vuelve a mostrar texto de detalle: {rows} líneas, {chars} caracteres");
            GD.Print($"CAREERCARDS visibleLabelLines={rows} visibleChars={chars} targets={details.Length} minTarget={details.Min(b => b.Size.X):0}x{details.Min(b => b.Size.Y):0}");
            bool materialCheck = System.Environment.GetEnvironmentVariable("ORS_CAREER_MATERIAL_CHECK") == "1";
            if (materialCheck)
            {
                var careerHeading = FindNamed<Label>("CareerHeading");
                var flightHeading = FindNamed<Label>("CareerChallengeHeading");
                var shopHeading = FindNamed<Label>("CareerUpgradeHeading");
                var header = FindNamed<PanelContainer>("Header");
                var editorAction = FindNamed<Button>("CareerEditorLink");
                var flightSkin = (StyleBoxFlat)challengeCard.GetThemeStylebox("panel");
                var shopSkin = (StyleBoxFlat)upgradesCard.GetThemeStylebox("panel");
                var headerSkin = (StyleBoxFlat)header.GetThemeStylebox("panel");
                var editorSkin = (StyleBoxFlat)editorAction.GetThemeStylebox("normal");
                double minimum = new[]
                {
                    Contrast(careerHeading.GetThemeColor("font_color"), headerSkin.BgColor),
                    Contrast(flightHeading.GetThemeColor("font_color"), flightSkin.BgColor),
                    Contrast(shopHeading.GetThemeColor("font_color"), shopSkin.BgColor),
                    Contrast(editorAction.GetThemeColor("font_color"), editorSkin.BgColor),
                }.Min();
                Need(careerHeading.GetThemeFontSize("font_size") > flightHeading.GetThemeFontSize("font_size")
                    && careerHeading.GetThemeFontSize("font_size") > shopHeading.GetThemeFontSize("font_size")
                    && flightHeading.Text == (_english ? "Challenges" : "Desafíos")
                    && shopHeading.Text == (_english ? "Upgrades" : "Mejoras")
                    && flightSkin.BgColor.G > flightSkin.BgColor.R
                    && shopSkin.BgColor.B > shopSkin.BgColor.R && shopSkin.BgColor.R > shopSkin.BgColor.G
                    && shopSkin.BgColor.B - shopSkin.BgColor.G <= .05f
                    && editorSkin.BgColor.B > editorSkin.BgColor.R
                    && Controls<Label>(header).Any(label => label.Text.Contains(
                        _english ? "credits" : "créditos", StringComparison.Ordinal))
                    && minimum >= 4.5,
                    $"No se preservó jerarquía, color o contraste de secciones ({minimum:F2}:1).");
                Need(details.All(b => !string.IsNullOrWhiteSpace(b.AccessibilityName)
                        && !string.IsNullOrWhiteSpace(b.AccessibilityDescription)
                        && b.GetThemeStylebox("focus") is StyleBoxFlat { BorderWidthLeft: >= 2 })
                    && editorAction.Icon is not null
                    && ((StyleBoxFlat)editorAction.GetThemeStylebox("pressed")).BgColor != editorSkin.BgColor
                    && labels.Any(label => label.Text == (_english ? "Locked" : "Bloqueada")),
                    "Las tarjetas perdieron los estados textuales, el foco visible o la acción del editor.");
                GD.Print($"CAREERMATERIAL contrasteMin={minimum:F2} jerarquia=True estados=True foco=True editor=True");
            }

            if (backdropCheck)
            {
                var fields = Controls<Control>(hub)
                    .Where(c => c is Button or Label || c.Name == "Header" || c.Name == "Challenges" || c.Name == "Upgrades")
                    .Select(c => $"{c.Name}|{c.GetGlobalRect()}|{(c as Label)?.Text}|{(c as Button)?.Text}")
                    .OrderBy(row => row, StringComparer.Ordinal);
                string hudSnapshot = string.Join("\n", fields);
                GD.Print("CAREERHUD sha=" + Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(hudSnapshot))));
            }
            await Capture("05-carrera-con-progreso", $"Guardado real de vuelo; progreso y 4321 créditos sembrados. {rows} líneas de etiqueta, {chars} caracteres en tarjetas.");
            await KeyPress(Key.Tab);
            Need(GetViewport().GuiGetFocusOwner() == FindNamed<Button>("CareerChallenge0"), "el teclado no alcanza la primera tarjeta");
            await KeyPress(Key.Enter);
            Need(Controls<Label>(challengeCard).Any(label => label.Text.Contains(_english ? "of 2 steps" : "de 2 pasos")),
                "el detalle de desafío no se abre desde teclado");
            await Capture("08-desafio-detalle", "Primer desafío abierto con teclado; el porcentaje visual corresponde a los pasos guardados.");
            await ClickPoint(FindNamed<Button>("CareerUpgrade0").GetGlobalRect().GetCenter());
            Need(Controls<Label>(upgradesCard).Any(label => label.Text.Contains("250", StringComparison.Ordinal))
                && !Controls<Label>(challengeCard).Any(label => label.Text.Contains(_english ? "of 2 steps" : "de 2 pasos"))
                && SameFiles(), "la mejora no muestra su costo bajo demanda, no cerró el otro detalle o escribió");
            await Capture("09-mejora-detalle", "Mejora abierta por ratón; muestra precio y estado real, sin ofrecer comprar aquí.");
            await ClickPoint(FindNamed<Button>("CareerUpgrade0").GetGlobalRect().GetCenter());
            await Click("hub.action.build");
            var editor = await Screen<Editor>();
            await ClickPoint(FindNamed<Button>("EditorMenu").GetGlobalRect().GetCenter());
            await ClickPoint(FindNamed<Button>("MenuUpgrades").GetGlobalRect().GetCenter());
            var shop = editor.GetChildren().OfType<UpgradeShop>().Single();
            Need(shop.IsOpen && SameFiles(), "abrir mejoras no conservó la misma carrera, compras y guardado");
            await Capture("06-editor-mejoras-sin-compra", "Ruta real: Carrera → Construir → Mejoras del editor; sin comprar ni gastar.");
            await KeyPress(Key.Escape);
            await KeyPress(Key.Escape);
            await Screen<Menu>();
            await Click("menu.career");
            await Screen<Hub>();
            var small = new Vector2I(960, 540);
            GetTree().Root.ContentScaleSize = small;
            GetTree().Root.Size = small;
            await Frames(12);
            await Capture("07-carrera-960x540", "Carrera con progreso a 960×540, sin recortar acciones.", small);
            var viewport = GetViewport().GetVisibleRect();
            var cards = new[] { "Header", "Challenges", "Upgrades" }
                .Select(name => FindNamed<PanelContainer>(name).GetGlobalRect()).ToArray();
            Need(viewport.Size == new Vector2(960, 540) && cards.All(viewport.Encloses)
                && viewport.Encloses(FindNamed<Button>("CareerBuild").GetGlobalRect()),
                $"placas fuera en ventana reducida {viewport}: {string.Join(" | ", cards)}");
            Need(SameFiles(), "se escribió al navegar entre Carrera y el editor");
            await Click("hub.action.resume");
            var resumed = await Screen<Main>();
            Need(resumed.CareerAuditAltitude > 90_000, "Reanudar no cargó el vuelo realmente guardado");
            GD.Print($"CAREERVISUAL OK {_expected.X}x{_expected.Y} lang={(_english ? "en" : "es")} captures={_manifest.Count} empty=True populated=True progress=True focus=True saveResume=True editorShop=True noSpend=True narrow=True thumbnails=True disclosures=True");

            bool SameFiles() => paths.Select(path => Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))).SequenceEqual(fingerprints);
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"CAREERVISUAL FAIL {ex.Message}");
            GetTree().Quit(1);
        }
    }

    private T FindNamed<T>(string name) where T : Control => Controls<T>(Current).Single(c => c.Name == name);

    private Node Current => GetTree().CurrentScene ?? throw new InvalidOperationException("No hay escena actual.");
    private static double Contrast(Color a, Color b)
    {
        static double Linear(double channel) => channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        static double Luma(Color colour) => .2126 * Linear(colour.R) + .7152 * Linear(colour.G) + .0722 * Linear(colour.B);
        double x = Luma(a), y = Luma(b);
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private async Task<T> Screen<T>() where T : Node
    {
        for (int i = 0; i < 90; i++)
        {
            if (GetTree().CurrentScene is T scene)
            {
                await Frames(4);
                return scene;
            }
            await Frames(1);
        }
        throw new InvalidOperationException($"No se abrió la escena {typeof(T).Name}.");
    }

    private static IEnumerable<T> Controls<T>(Node root) where T : Control
    {
        if (root is T item && item.IsVisibleInTree()) yield return item;
        foreach (Node child in root.GetChildren())
            foreach (T control in Controls<T>(child))
                yield return control;
    }

    private async Task Frames(int n = 4)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Click(string key)
    {
        string label = Localization.Get(key);
        var button = Controls<Button>(Current).SingleOrDefault(b => b.Text == label && !b.Disabled);
        Need(button is not null, $"No hay un botón único y habilitado para {key}: {label}.");
        await ClickPoint(button!.GetGlobalRect().GetCenter());
    }
    private async Task ClickPoint(Vector2 point)
    {
        Need(GetViewport().GetVisibleRect().HasPoint(point), $"Punto de clic fuera de ventana: {point}");
        Vector2 native = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = native, GlobalPosition = native });
        Input.FlushBufferedEvents();
        await Frames(2);
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = native, GlobalPosition = native });
            Input.FlushBufferedEvents();
            await Frames(2);
        }
    }

    private static void KeyEvent(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }

    private async Task KeyPress(Key key)
    {
        KeyEvent(key, true);
        await Frames();
        KeyEvent(key, false);
        await Frames();
    }

    private async Task Capture(string key, string observation, Vector2I? actual = null)
    {
        await Frames(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetTree().Root.GetTexture().GetImage();
        string file = key + ".png";
        Need(image is not null && image.GetSize() == (actual ?? _expected) && image.SavePng(Path.Combine(_out!, file)) == Error.Ok,
            $"No se pudo guardar la captura nativa de {key}");
        if (key == "05-carrera-con-progreso"
            && System.Environment.GetEnvironmentVariable("ORS_CAREER_BACKDROP_CHECK") == "1")
        {
            var colours = new HashSet<(int R, int G, int B)>();
            int width = image!.GetWidth();
            int height = image.GetHeight();
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 42; x++)
            {
                Color pixel = image.GetPixel((int)(width * (.30 + x * .40 / 41)),
                    (int)(height * (.72 + y * .265 / 23)));
                colours.Add(((int)(pixel.R * 255), (int)(pixel.G * 255), (int)(pixel.B * 255)));
            }
            bool before = System.Environment.GetEnvironmentVariable("ORS_CAREER_BACKDROP_BEFORE") == "1";
            Need(before || colours.Count >= 60, "El limbo no muestra variación de superficie visible.");
            GD.Print($"CAREERLIMB tonos={colours.Count}");
        }
        Vector2I seen = actual ?? _expected;
        _manifest.Add($"{file}\t{seen.X}x{seen.Y}\t{Current.SceneFilePath}\t{observation}");
        File.WriteAllLines(Path.Combine(_out!, Path.ChangeExtension("casos", "tsv")), new[] { "archivo\tresolución\tescena\tcondición" }.Concat(_manifest));
    }
}

public partial class Main
{
    // Lectura usada únicamente en el banco de Carrera.
    internal double CareerAuditAltitude => _sim.AltitudeAboveSeaLevel;
}
