using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private static readonly IReadOnlyDictionary<string, string> AssemblyProfiles = new Dictionary<string, string>
    {
        ["capsule_small"] = "capsule-small",
        ["tank_2x4"] = "tank-2x4",
        ["decoupler_2x1"] = "decoupler-2x1",
        ["engine_hawk"] = "engine-hawk",
        ["tank_1x2"] = "tank-1x2",
        ["engine_kolibri"] = "engine-kolibri",
        ["strut_1x1"] = "strut-1x1",
        ["tank_2x8"] = "tank-2x8",
        ["tank_4x8"] = "tank-4x8",
    };

    private static readonly Dictionary<string, Texture2D> AssemblyArtCache = new();
    private static readonly Dictionary<string, Texture2D> AssemblyTankIconCache = new();

    private static Texture2D? AssemblyTankCatalogArt(string id)
    {
        if (AssemblyTankIconCache.TryGetValue(id, out var cached))
            return cached;
        if (GD.Load<Texture2D>($"res://Assets/Editor/Parts/Assembly/{AssemblyProfiles[id]}-icon.svg") is not Texture2D icon)
            return null;
        AssemblyTankIconCache.Add(id, icon);
        return icon;
    }

    // Cambia solo en la prueba para comparar las dos versiones en el mismo ejecutable.
    private bool _showPreviousAssemblyArt;

    private bool UsesAssemblyProfile(string id)
        => !_showPreviousAssemblyArt && AssemblyArtCache.ContainsKey(id);

    private Texture2D? AssemblyPieceArt(string id)
    {
        if (_showPreviousAssemblyArt || !AssemblyProfiles.TryGetValue(id, out string? name))
            return null;
        if (AssemblyArtCache.TryGetValue(id, out var cached))
            return cached;
        if (GD.Load<Texture2D>($"res://Assets/Editor/Parts/Assembly/{name}.svg") is not Texture2D art)
            return null;
        AssemblyArtCache.Add(id, art);
        return art;
    }

    private async Task RunAssemblyGeometryAudit()
    {
        if (DisplayServer.GetName() == "headless")
            throw new InvalidOperationException("Hace falta una ventana real para la comparación.");
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        RefreshEditorPaletteLanguage();

        _vessel = new Vessel(DeckText("Pila demostradora", "Demonstration stack"));
        var stack = new[]
        {
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0),
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2),
            _vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 6),
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 7),
            _vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 11),
        };
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size && _vessel.Validate().IsValid,
            "No se pudo preparar la pila o el tamaño exacto.");

        var buttons = new[] { "capsule_small", "tank_2x4", "decoupler_2x1", "engine_hawk" }
            .ToDictionary(id => id, id => _editorPartLabels.Single(x => x.Value.Id == id).Key);
        foreach (var (id, button) in buttons)
        {
            var definition = PartCatalog.Require(id);
            Texture2D? art = AssemblyPieceArt(id);
            Require(art is not null && art.GetWidth() == definition.Width * 64 && art.GetHeight() == definition.Height * 64,
                "La resolución del perfil no respeta la huella de " + id);
            using Image profile = art!.GetImage();
            if (id != "capsule_small") CheckBand(0);
            if (id != "engine_hawk") CheckBand(profile.GetHeight() - 1);

            void CheckBand(int y)
            {
                Require(profile.GetPixel(10, y).A >= .95f && profile.GetPixel(117, y).A >= .95f
                     && profile.GetPixel(9, y).A <= .05f && profile.GetPixel(118, y).A <= .05f,
                    "La brida no conserva ancho y eje compartidos: " + id);
            }
            Require(button.Icon is not null, "Falta el icono del catálogo de " + id);
        }

        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        int stages = _vessel.Stages.Count;

        // El catálogo conserva los botones y su tamaño. Se recorre cada familia
        // porque no caben todas visibles a 720p sin desplazar el catálogo.
        foreach (var (id, button) in buttons)
        {
            _paletteScroll.EnsureControlVisible(button);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            SetArtPreview(true);
            using Image before = await CaptureEditorPieceArt("antes-" + id);
            Rect2 buttonBounds = button.GetGlobalRect();
            var previousIcon = button.Icon;
            SetArtPreview(false);
            using Image after = await CaptureEditorPieceArt("despues-" + id);
            int iconChanged = Changed(before, after, buttonBounds.Intersection(_paletteScroll.GetGlobalRect()));
            GD.Print($"EDITORGEOMETRIA ICONO id={id} cambiado={iconChanged} tamañoAntes={buttonBounds.Size} tamañoDespues={button.GetGlobalRect().Size}");
            Require(before.GetSize() == size && after.GetSize() == size
                && buttonBounds == button.GetGlobalRect()
                && _paletteScroll.GetGlobalRect().Intersects(buttonBounds)
                && previousIcon is not null && button.Icon is not null && !ReferenceEquals(previousIcon, button.Icon)
                && iconChanged >= 12,
                "No se verificó la miniatura en el catálogo: " + id);

            foreach (var part in stack)
                Require(Changed(before, after, Area(part)) >= 120,
                    "No se dibujó el perfil dentro de la huella: " + part.Definition.Id);

            // Comprueba franjas del fondo sustituidas en todos los planos.
            // Verifica señal visible de la brida (probada en alfa arriba) a
            // ambos lados de la coordenada en la captura ya compuesta.
            foreach (int gridY in new[] { 2, 6, 7, 11 })
            {
                int y = Mathf.RoundToInt(ToScreen(0, gridY).Y);
                int x = Mathf.RoundToInt(ToScreen(0, gridY).X);
                Color centerAbove = after.GetPixel(x, y - 2);
                Color centerBelow = after.GetPixel(x, y + 2);
                Require(centerAbove.V > .18f && centerBelow.V > .18f, "Junta central oscura o abierta.");
            }
        }

        Require(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds
            && mass == _vessel.TotalMass && stages == _vessel.Stages.Count,
            "La comparación alteró datos de la nave o la carrera.");
        var reopened = VesselDesignStore.FromJson(design);
        Require(reopened.Validate().IsValid && reopened.Parts.Count == stack.Length,
            "El plano no se puede restaurar con las mismas piezas.");

        // Ensaya el manejo real de una pieza nueva en un perfil temporal.
        // La tecla R cambia la orientación de la pieza que se va a colocar.
        const string tankId = "tank_2x4";
        Require(CareerRules.IsUnlocked(_career, tankId) || CareerRules.Buy(_career, tankId).Success,
            "No se pudo preparar el depósito para la prueba aislada.");
        var tank = buttons[tankId];
        _paletteScroll.EnsureControlVisible(tank);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Click(tank.GetGlobalRect().GetCenter());
        Require(_selected.Id == tankId, "El clic de catálogo no eligió el depósito.");
        // La simetría arranca activada; la prueba monta una sola pieza.
        if (_symmetry)
            PressKey(Key.X);
        Require(!_symmetry, "La prueba necesita colocación sin simetría.");
        PressKey(Key.R);
        Vector2 cell = ToScreen(1.5, 3.5);
        var ids = _vessel.Parts.Select(p => p.Id).ToHashSet();
        Click(cell);
        var placed = _vessel.Parts.Where(p => !ids.Contains(p.Id)).ToArray();
        Require(placed.Length == 1 && placed[0].Definition.Id == tankId && placed[0].Rotation == 1
            && placed[0].GridX == 1 && placed[0].GridY == 3 && _vessel.Validate().IsValid,
            "Falló el clic de colocación del depósito girado.");
        using Image rotated = await CaptureEditorPieceArt("deposito-girado");
        AssemblyRemoveClick(cell);
        Require(_vessel.Parts.Count == stack.Length && VesselDesignStore.ToJson(_vessel) == design,
            "Quitar la pieza no restituyó el montaje.");
        GD.Print($"EDITORGEOMETRIA OK size={size.X}x{size.Y} piezas=4 juntas=4 catalogo=True plano=True giro=True retirada=True");

        void SetArtPreview(bool previous)
        {
            _showPreviousAssemblyArt = previous;
            foreach (var (id, button) in buttons)
                ApplyEditorPieceIcon(button, id);
        }
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
    }

    // Placa alojada en el margen visible del depósito, sin alterar su caja de
    // colisión. Solo aparece en caras donde el diseño ya tiene un puntal real.
    private System.Collections.Generic.IEnumerable<Rect2> AssemblySaddles(PartInstance part)
    {
        if (part.Definition.Id is not ("tank_1x2" or "tank_2x4" or "tank_2x8" or "tank_4x8") || (part.Rotation & 1) != 0)
            yield break;
        GridRect tank = GridRect.Of(part);
        const double faceTolerance = 1e-6;
        foreach (var connector in _vessel.Parts)
        {
            if (!connector.Attached || connector.Definition.Id != "strut_1x1" || (connector.Rotation & 1) != 0)
                continue;
            GridRect strut = GridRect.Of(connector);
            bool onLeft = System.Math.Abs(strut.MaxX - tank.MinX) <= faceTolerance;
            bool onRight = System.Math.Abs(strut.MinX - tank.MaxX) <= faceTolerance;
            if (!(onLeft || onRight))
                continue;
            double low = System.Math.Max(strut.MinY, tank.MinY);
            double high = System.Math.Min(strut.MaxY, tank.MaxY);
            if (high - low <= faceTolerance || System.Math.Abs(
                AdaptationRules.AdaptedWidth(_vessel, connector) - (strut.MaxX - strut.MinX)) > faceTolerance)
                continue;
            double middle = (strut.MinY + strut.MaxY) * .5;
            // Coincide con los extremos y=21…43 del dibujo del puntal.
            low = System.Math.Max(middle - 11.0 / 64.0, low);
            high = System.Math.Min(middle + 11.0 / 64.0, high);
            if (high - low <= faceTolerance)
                continue;
            double saddleWidth = (tank.MaxX - tank.MinX) * (11.0 / 128.0);
            double start = onLeft ? tank.MinX : tank.MaxX - saddleWidth;
            Vector2 a = ToScreen(start, high);
            yield return new Rect2(a, ToScreen(start + saddleWidth, low) - a);
        }
    }

    private void DrawAssemblySaddles(PartInstance part)
    {
        foreach (Rect2 saddle in AssemblySaddles(part))
        {
            DrawRect(saddle, new Color(.30f, .37f, .42f));
            DrawLine(saddle.Position, saddle.Position + new Vector2(saddle.Size.X, 0), new Color(.57f, .65f, .65f), .8f);
        }
    }

    private void AssemblyRemoveClick(Vector2 location)
    {
        Vector2 cursor = GetViewport().GetFinalTransform() * location;
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = cursor, GlobalPosition = cursor, ButtonIndex = MouseButton.Right, Pressed = true,
        });
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = cursor, GlobalPosition = cursor, ButtonIndex = MouseButton.Right, Pressed = false,
        });
        Input.FlushBufferedEvents();
    }

    private async Task RunLateralAssemblyGeometryAudit()
    {
        if (DisplayServer.GetName() == "headless")
            throw new InvalidOperationException("Hace falta una ventana real para la comparación.");
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        RefreshEditorPaletteLanguage();

        _vessel = new Vessel(DeckText("Pila con módulos laterales", "Stack with side pods"));
        Add("engine_hawk", -1, 0);
        Add("tank_2x4", -1, 2);
        Add("decoupler_2x1", -1, 6);
        Add("tank_2x4", -1, 7);
        Add("capsule_small", -1, 11);
        foreach (int side in new[] { -3, 2 })
        {
            Add("engine_kolibri", side, 1);
            Add("tank_1x2", side, 2);
            Add("tank_1x2", side, 4);
        }
        foreach (int side in new[] { -2, 1 })
        {
            Add("strut_1x1", side, 3);
            Add("strut_1x1", side, 5);
        }
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size
            && _vessel.Validate().IsValid && _vessel.Parts.Count == 15, "Montaje lateral incompleto.");

        var art = AssemblyProfiles.Keys.ToDictionary(id => id, id => _editorPartLabels.Single(x => x.Value.Id == id).Key);
        foreach (string id in new[] { "tank_1x2", "engine_kolibri", "strut_1x1" })
        {
            var def = PartCatalog.Require(id);
            Require(AssemblyPieceArt(id) is Texture2D pic
                && pic.GetWidth() == def.Width * 64 && pic.GetHeight() == def.Height * 64,
                "La pieza lateral no respeta su huella: " + id);
        }

        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        int stages = _vessel.Stages.Count;
        var pads = _vessel.Parts.SelectMany(AssemblySaddles).ToArray();
        Require(pads.Length == 8, "Deben existir ocho apoyos de cara positiva para los cuatro puntales.");
        Button focused = art["strut_1x1"];
        _paletteScroll.EnsureControlVisible(focused);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));
        SetArtPreview(true);
        using Image before = await CaptureEditorPieceArt("laterales-antes");
        SetArtPreview(false);
        using Image after = await CaptureEditorPieceArt("laterales-despues");
        foreach (Rect2 saddle in pads)
            Require(Changed(before, after, saddle) >= 5, "Un apoyo lateral no se ve en la captura.");

        // Entre ambos puntales se conserva el hueco; no se añadió una piel
        // que fusione visualmente los cuerpos o invente un separador lateral.
        foreach (int airX in new[] { -2, 1 })
        {
            Vector2 a = ToScreen(airX + .2, 4.8);
            Rect2 air = new(a, ToScreen(airX + .8, 4.2) - a);
            Require(Changed(before, after, air) == 0, "Se cerró el aire entre los módulos.");
        }
        Require(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds
            && mass == _vessel.TotalMass && stages == _vessel.Stages.Count, "Cambió la lógica por dibujar los apoyos.");

        AssemblyRemoveClick(ToScreen(1.5, 5.5));
        Require(_vessel.Parts.Count == 14 && _vessel.Validate().IsValid
            && _vessel.Parts.SelectMany(AssemblySaddles).Count() == 6,
            "Retirar un puntal no quitó exactamente sus dos apoyos.");
        using Image removed = await CaptureEditorPieceArt("lateral-sin-puntal");
        GD.Print($"EDITORGEOMETRIA LATERAL OK size={size.X}x{size.Y} huecos=2 apoyos=8 retirada=True plano=True");

        void SetArtPreview(bool previous)
        {
            _showPreviousAssemblyArt = previous;
            foreach (var (id, button) in art)
                ApplyEditorPieceIcon(button, id);
        }
        PartInstance Add(string id, int x, int y) => _vessel.AddPart(PartCatalog.Require(id), x, y);
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
    }

    private async Task RunLongTankGeometryAudit()
    {
        if (DisplayServer.GetName() == "headless")
            throw new InvalidOperationException("Hace falta una ventana real para la comparación.");
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        RefreshEditorPaletteLanguage();

        _vessel = new Vessel(DeckText("Variantes cilíndricas", "Cylindrical variants"));
        PartInstance wide = Add("tank_4x8", -3, 0);
        Add("tank_2x4", -2, 8);
        Add("capsule_small", -2, 12);
        // Une ambas cajas por su cara; el puntal no adapta el diámetro.
        Add("strut_1x1", 1, 4);
        PartInstance longTank = Add("tank_2x8", 2, 0);
        Add("tank_2x4", 2, 8);
        Add("capsule_small", 2, 12);
        UpdateStatus();
        for (int i = 0; i < 10; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(GetWindow().Size == size && GetViewportRect().Size == (Vector2)size
            && _vessel.Validate().IsValid && _vessel.Parts.Count == 7, "Muestra de depósitos inválida.");

        var art = AssemblyProfiles.Keys.ToDictionary(id => id, id => _editorPartLabels.Single(x => x.Value.Id == id).Key);
        string design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        int stages = _vessel.Stages.Count;

        foreach (PartInstance part in new[] { wide, longTank })
        {
            string id = part.Definition.Id;
            Texture2D? texture = AssemblyPieceArt(id);
            int w = part == wide ? 256 : 128;
            Require(texture is not null && texture.GetWidth() == w && texture.GetHeight() == 512,
                "Resolución de un depósito incorrecta: " + id);
            using Image image = texture!.GetImage();
            int lip = w / 128 * 10;
            foreach (int y in new[] { 0, image.GetHeight() - 1 })
                Require(image.GetPixel(lip - 1, y).A <= .05f && image.GetPixel(lip, y).A >= .95f
                    && image.GetPixel(w - lip - 1, y).A >= .95f && image.GetPixel(w - lip, y).A <= .05f,
                    "La brida no respeta el diámetro: " + id);

            Button button = art[id];
            _paletteScroll.EnsureControlVisible(button);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            MoveMouse(new Vector2(size.X - 12, size.Y - 12));
            SetArtPreview(true);
            using Image before = await CaptureEditorPieceArt("depositos-antes-" + id);
            Rect2 bounds = button.GetGlobalRect();
            SetArtPreview(false);
            using Image after = await CaptureEditorPieceArt("depositos-despues-" + id);
            Require(bounds == button.GetGlobalRect() && Changed(before, after, bounds.Intersection(_paletteScroll.GetGlobalRect())) >= 12,
                "El icono no cambió sin variar la fila: " + id);
            Require(Changed(before, after, Area(wide)) >= 1200 && Changed(before, after, Area(longTank)) >= 700,
                "No se ven las dos variantes recalculadas.");
            // Igual diámetro a la derecha: la camisa llega al mismo ancho en
            // ambas caras. A la izquierda existe el hombro real, sin adaptador.
            foreach (double x in new[] { 2.45, 3.55 })
            {
                var joint = ToScreen(x, 8);
                Require(after.GetPixel((int)joint.X, (int)joint.Y - 2).V > .18f
                    && after.GetPixel((int)joint.X, (int)joint.Y + 2).V > .18f,
                    "Se abrió una junta entre depósitos del mismo diámetro.");
            }
        }
        Require(design == VesselDesignStore.ToJson(_vessel) && funds == _career.Funds
            && mass == _vessel.TotalMass && stages == _vessel.Stages.Count
            && VesselDesignStore.FromJson(design).Validate().IsValid,
            "El arte de depósitos cambió la propuesta o invalidó el plano.");

        GD.Print($"EDITORGEOMETRIA DEPOSITOS OK size={size.X}x{size.Y} tanques=2 junta=True catalogo=True plano=True");
        void SetArtPreview(bool previous)
        {
            _showPreviousAssemblyArt = previous;
            foreach (var (id, button) in art)
                ApplyEditorPieceIcon(button, id);
        }
        PartInstance Add(string id, int x, int y) => _vessel.AddPart(PartCatalog.Require(id), x, y);
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }
    }
}
