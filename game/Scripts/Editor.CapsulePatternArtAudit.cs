using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo QA. La exportación del banco añade temporalmente los tres SVG exactos
// de la base; el juego normal no incluye ningún duplicado del catálogo.
public partial class Editor
{
    private Dictionary<string, Texture2D>? _piecePatternAuditBaseline;

    private async Task RunCapsulePatternArtAudit(string output)
    {
        bool english = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        GetWindow().ContentScaleSize = size;
        GetWindow().Size = size;
        Localization.SetLanguage(english ? Language.English : Language.Spanish);
        _vessel = new Vessel(DeckText("Muestra del patrón de cápsula", "Capsule-pattern sample"));
        var capsule = _vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 7);
        var parts = new[]
        {
            _vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 3),
            _vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 2),
            _vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0)
        };
        var baseline = parts.ToDictionary(p => p.Definition.Id, p => GD.Load<Texture2D>(
            $"res://Diagnostics/PatronCapsulaBase/{p.Definition.Id.Replace('_', '-')}.svg"));
        foreach (var p in parts)
        {
            var id = p.Definition.Id;
            Texture2D? old = baseline[id], current = EditorPieceArt(id);
            if (old is null || current is null || old.GetSize() != current.GetSize())
                throw new InvalidOperationException("Falta el SVG base o cambió el lienzo: " + id);
        }

        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        if (GetWindow().Size != size || GetViewportRect().Size != (Vector2)size
            || parts.Any(p => _geometryPreview.IsDisconnected(p.Id)))
            throw new InvalidOperationException("La muestra no se montó en la ventana exacta.");
        var design = VesselDesignStore.ToJson(_vessel);
        double funds = _career.Funds, mass = _vessel.TotalMass;
        MoveMouse(new Vector2(size.X - 12, size.Y - 12));

        var buttons = parts.ToDictionary(p => p, p => _editorPartLabels.Single(x => x.Value.Id == p.Definition.Id).Key);
        Choose(true);
        using var before = await CaptureEditorPieceArt("conjunto-antes");
        Choose(false);
        using var after = await CaptureEditorPieceArt("conjunto-despues");
        if (Changed(before, after, Area(capsule)) != 0)
            throw new InvalidOperationException("Cambió la cápsula patrón.");
        foreach (var p in parts)
        {
            string id = p.Definition.Id;
            Rect2 piece = Area(p).Grow(2);
            if (Changed(before, after, piece) < 70)
                throw new InvalidOperationException("No se ve la diferencia en el montaje: " + id);
            SaveRegion(before, piece, id + "-pieza-antes");
            SaveRegion(after, piece, id + "-pieza-despues");

            Button button = buttons[p];
            _paletteScroll.EnsureControlVisible(button);
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Rect2 mark = button.GetGlobalRect();
            if (!_paletteScroll.GetGlobalRect().Intersects(mark))
                throw new InvalidOperationException("No se ve la miniatura: " + id);
            Choose(true);
            using var thumbA = await CaptureEditorPieceArt(id + "-catalogo-antes");
            Choose(false);
            using var thumbB = await CaptureEditorPieceArt(id + "-catalogo-despues");
            if (mark != button.GetGlobalRect() || Changed(thumbA, thumbB, mark) < 4)
                throw new InvalidOperationException("Cambió el tamaño de la miniatura o no se distingue el nuevo dibujo: " + id);
            SaveRegion(thumbA, mark, id + "-miniatura-antes");
            SaveRegion(thumbB, mark, id + "-miniatura-despues");
        }
        if (design != VesselDesignStore.ToJson(_vessel) || funds != _career.Funds || mass != _vessel.TotalMass)
            throw new InvalidOperationException("El arte modificó montaje, economía o masa.");
        GD.Print($"EDITORPATRON OK size={size.X}x{size.Y} piezas=3 miniaturas=3 capsula=identica montaje=identico");

        void Choose(bool original)
        {
            _piecePatternAuditBaseline = original ? baseline : null;
            foreach (var (part, button) in buttons) ApplyEditorPieceIcon(button, part.Definition.Id);
        }

        void SaveRegion(Image source, Rect2 region, string name)
        {
            var min = new Vector2I(Mathf.FloorToInt(region.Position.X), Mathf.FloorToInt(region.Position.Y));
            var end = new Vector2I(Mathf.CeilToInt(region.End.X), Mathf.CeilToInt(region.End.Y));
            var rect = new Rect2I(min, end - min).Intersection(new Rect2I(0, 0, source.GetWidth(), source.GetHeight()));
            using var crop = source.GetRegion(rect);
            if (crop.IsEmpty() || crop.SavePng(Path.Combine(output, name + ".png")) != Error.Ok)
                throw new InvalidOperationException("No guardó el recorte nativo: " + name);
        }
    }
}
