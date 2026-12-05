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
    };

    private static readonly Dictionary<string, Texture2D> AssemblyArtCache = new();
    private static Texture2D? _assemblyTankIcon;

    private static Texture2D? AssemblyTankCatalogArt()
        => _assemblyTankIcon ??= GD.Load<Texture2D>("res://Assets/Editor/Parts/Assembly/tank-2x4-icon.svg");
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

        var buttons = AssemblyProfiles.Keys.ToDictionary(id => id,
            id => _editorPartLabels.Single(x => x.Value.Id == id).Key);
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
        Vector2 cursor = GetViewport().GetFinalTransform() * cell;
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = cursor, GlobalPosition = cursor, ButtonIndex = MouseButton.Right, Pressed = true,
        });
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = cursor, GlobalPosition = cursor, ButtonIndex = MouseButton.Right, Pressed = false,
        });
        Input.FlushBufferedEvents();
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
}
