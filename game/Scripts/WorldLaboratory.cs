using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Read-only map snapshot. No GameFlow state, flight input, file access or
// simulation advance is reachable from this panel.
internal partial class WorldLaboratory : CanvasLayer
{
    private Control _root = null!;
    private HBoxContainer _layout = null!;
    private TextEdit _json = null!;
    private Label _message = null!;
    private Label _selectedName = null!;
    private VBoxContainer _bodies = null!;
    private Node2D _nameOverlay = null!;
    private ScrollContainer _sidebar = null!;
    internal WorldRenderer Map { get; private set; } = null!;
    internal SolarSystem? World { get; private set; }
    internal CelestialBody? Selected { get; private set; }
    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    public override void _Ready()
    {
        Layer = 42;
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(_root);
        _layout = new HBoxContainer();
        _layout.AddThemeConstantOverride("separation", 0);
        _root.AddChild(_layout);
        var sidebarPanel = new PanelContainer { CustomMinimumSize = new Vector2(365, 0) };
        sidebarPanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.11f, 0.17f),
            ContentMarginLeft = 12, ContentMarginTop = 12, ContentMarginRight = 12, ContentMarginBottom = 12,
        });
        _layout.AddChild(sidebarPanel);
        _sidebar = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        sidebarPanel.AddChild(_sidebar);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(325, 0) };
        column.AddThemeConstantOverride("separation", 8);
        _sidebar.AddChild(column);
        column.AddChild(new Label { Text = Text("Laboratorio de mundos", "World laboratory") });
        column.AddChild(new Label
        {
            Name = "WorldLabScope",
            Text = Text("Vista local de solo lectura. No es el sistema de carrera. No sustituye sistema.json.",
                "Read-only local view. Not the career system. Does not replace sistema.json."),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        _json = new TextEdit
        {
            Name = "WorldLabJson",
            PlaceholderText = Text("Pega JSON Version 1 con una raíz y hasta 5 cuerpos hijos.", "Paste Version 1 JSON with a root and up to 5 direct children."),
            CustomMinimumSize = new Vector2(0, 170),
        };
        column.AddChild(_json);
        var sample = CreateButton("WorldLabExample", Text("Cargar ejemplo", "Load example"), () =>
        {
            _json.Text = ExampleJson;
            _message.Text = Text("Ejemplo listo para validar.", "Example ready to validate.");
        });
        column.AddChild(sample);
        column.AddChild(CreateButton("WorldLabValidate", Text("Validar y mostrar", "Validate and show map"), Import));
        _message = new Label { Name = "WorldLabMessage", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_message);
        _selectedName = new Label { Name = "WorldLabSelected", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_selectedName);
        _bodies = new VBoxContainer();
        column.AddChild(_bodies);
        column.AddChild(CreateButton("WorldLabClose", Text("Volver al menú", "Return to menu"), QueueFree));

        var surface = new SubViewportContainer { Stretch = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _layout.AddChild(surface);
        var view = new SubViewport
        {
            World2D = new World2D(),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        surface.AddChild(view);
        Map = new WorldRenderer { Name = "WorldLabMap", MapMode = true, SystemView = true };
        view.AddChild(Map);
        _nameOverlay = new Node2D();
        _nameOverlay.Draw += DrawBodyNames;
        view.AddChild(_nameOverlay);
        Layout();
        GetViewport().SizeChanged += Layout;
    }

    private void Layout()
    {
        if (_root is null)
            return;
        _root.Size = GetViewport().GetVisibleRect().Size;
        _layout.Size = _root.Size;
        Map.QueueRedraw();
        _nameOverlay.QueueRedraw();
    }

    private static Button CreateButton(string name, string text, Action action)
    {
        var button = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 31) };
        button.Pressed += action;
        return button;
    }

    private void Import()
    {
        try
        {
            SolarSystem world = ReadSnapshot(_json.Text);
            CelestialBody focus = world.Bodies.Single(b => b.Parent is null);
            // Existing map rendering expects a reference flight. Its inert
            // placeholder lies outside this bounded map and is never advanced.
            var placeholder = new Vessel("WorldLab");
            placeholder.AddPart(PartCatalog.Require("probe_core"), 0, 0);
            Map.Sim = new FlightSimulator(world, placeholder, focus,
                new OrbitalState(0, new Vec2d(100_000_000_000, 0), Vec2d.Zero));
            World = world;
            _message.Text = Text($"Mapa local: {world.Name}. Nada se ha guardado.", $"Local map: {world.Name}. Nothing was saved.");
            foreach (Node child in _bodies.GetChildren())
                child.QueueFree();
            for (int i = 0; i < world.Bodies.Count; i++)
            {
                CelestialBody body = world.Bodies[i];
                _bodies.AddChild(CreateButton($"WorldLabBody{i}", body.DisplayName, () => Select(body)));
            }
            Select(focus);
        }
        catch (Exception error) when (error is JsonException or SolarSystemException)
        {
            _message.Text = Text("No se aceptó el sistema: ", "System rejected: ") +
                (error is JsonException ? Text("JSON inválido.", "Invalid JSON.") : error.Message) +
                (World is null ? "" : Text(" Se conserva el mapa anterior.", " The previous map is unchanged."));
        }
    }

    private void Select(CelestialBody body)
    {
        Selected = body;
        Map.Target = body;
        _selectedName.Text = Text($"Seleccionado: {body.DisplayName}", $"Selected: {body.DisplayName}");
        Map.QueueRedraw();
        _nameOverlay.QueueRedraw();
    }

    private void DrawBodyNames()
    {
        if (World is null)
            return;
        var font = ThemeDB.FallbackFont;
        foreach (var mark in Map.LastBodyMarkers)
            _nameOverlay.DrawString(font, mark.Center + new Vector2(mark.Radius + 8, 3), mark.Body.DisplayName,
                HorizontalAlignment.Left, -1, 16, Colors.White);
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            QueueFree();
        }
    }

    private static SolarSystem ReadSnapshot(string json)
    {
        if (json.Length is < 2 or > 8192)
            throw new SolarSystemException(Text("Pega JSON de hasta 8192 caracteres.", "Paste JSON up to 8192 characters."));
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!Fields(root, "Version", "Name", "Bodies") ||
            !root.TryGetProperty("Version", out var version) || version.ValueKind != JsonValueKind.Number ||
            !version.TryGetInt32(out int v) || v != 1 ||
            !root.TryGetProperty("Bodies", out var entries) || entries.ValueKind != JsonValueKind.Array ||
            entries.GetArrayLength() is < 1 or > 6 || !Name(root, "Name", 40))
            throw new SolarSystemException(Text("Usa Version 1, Name y entre 1 y 6 cuerpos en Bodies.",
                "Use Version 1, Name, and between 1 and 6 bodies in Bodies."));

        foreach (var body in entries.EnumerateArray())
        {
            if (!Fields(body, "Code", "DisplayName", "Parent", "Radius", "Gravity", "SemiMajorAxis",
                    "Eccentricity", "ArgumentOfPeriapsis", "Direction", "Color") ||
                !Name(body, "Code", 28) || !Name(body, "DisplayName", 36) ||
                !body.TryGetProperty("Code", out var code) || code.GetString() is not { } id ||
                !id.StartsWith("lab_", StringComparison.Ordinal) || id.Length < 5 ||
                id.Any(c => !(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_')) ||
                !Number(body, "Radius", 1, 10_000_000, required: true) ||
                !Number(body, "Gravity", 0, 100, required: true) ||
                !Number(body, "SemiMajorAxis", 0, 100_000_000) ||
                !Number(body, "Eccentricity", 0, 0.8) ||
                !Number(body, "ArgumentOfPeriapsis", -360, 360) ||
                (body.TryGetProperty("Color", out var color) &&
                    (color.ValueKind != JsonValueKind.String || !PartColor.TryParse(color.GetString() ?? "", out _))) ||
                (body.TryGetProperty("Direction", out var direction) &&
                    (direction.ValueKind != JsonValueKind.Number || !direction.TryGetInt32(out int sign) || sign is not (-1 or 1))))
                throw new SolarSystemException(Text("Revisa los campos del cuerpo: ID lab_, nombre y valores acotados. No se admiten rutas, scripts ni campos desconocidos.",
                    "Check body fields: lab_ ID, name and bounded values. Paths, scripts and unknown fields are not allowed."));
        }

        // Reuse the game's canonical system.json parser for parent links,
        // duplicate codes, orbit semantics and colour handling.
        SolarSystem world = SolarSystemLoader.FromJson(json);
        var roots = world.Bodies.Where(b => b.Parent is null).ToArray();
        if (roots.Length != 1 || world.Bodies.Any(b => b != roots[0] && b.Parent != roots[0]))
            throw new SolarSystemException(Text("Este mapa muestra una sola raíz y sus hijos directos.",
                "This map shows one root and its direct children."));
        return world;

        static bool Fields(JsonElement item, params string[] allowed)
        {
            if (item.ValueKind != JsonValueKind.Object)
                return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return item.EnumerateObject().All(p => allowed.Contains(p.Name, StringComparer.Ordinal) && seen.Add(p.Name));
        }

        static bool Name(JsonElement item, string key, int limit) =>
            item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String &&
            value.GetString() is { } text && text.Length <= limit && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);

        static bool Number(JsonElement item, string key, double min, double max, bool required = false)
        {
            if (!item.TryGetProperty(key, out var v))
                return !required;
            return v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out double n) && double.IsFinite(n) && n >= min && n <= max;
        }
    }

    private const string ExampleJson = """
        {
          "Version": 1,
          "Name": "Atlas local",
          "Bodies": [
            {"Code":"lab_primaria","DisplayName":"Ámbar","Radius":8500,"Gravity":4.2,"Color":"#f5a45c"},
            {"Code":"lab_visitante","DisplayName":"Prisma","Parent":"lab_primaria","Radius":720,"Gravity":0.4,"SemiMajorAxis":45000,"Color":"#83daff"}
          ]
        }
        """;
}
