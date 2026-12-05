using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private Label _editorAeroReadout = null!;

    private void BuildAerodynamicReadout(VBoxContainer rows)
    {
        _editorAeroReadout = DeckReadout();
        _editorAeroReadout.Name = "EditorAerodynamicReadout";
        _editorAeroReadout.AddThemeFontSizeOverride("font_size", 12);
        rows.AddChild(_editorAeroReadout);
    }

    private string FormatAerodynamicReadout(Vessel design)
    {
        if (!design.Parts.Any(part => part.Attached))
            return DeckText("Área proyectada: sin piezas.", "Projected area: no parts.");

        CultureInfo numberFormat = CultureInfo.GetCultureInfo(DeckText("es-ES", "en-US"));
        string text = DeckText("Área proyectada del juego", "In-game projected area") + "\n" +
            string.Format(numberFormat,
                DeckText("Frente: {0:0.##} m² · Lado: {1:0.##} m²",
                         "Front: {0:0.##} m² · Side: {1:0.##} m²"),
                design.FrontalArea(Vec2d.Up), design.FrontalArea(Vec2d.Right));
        bool drawsAtAnotherWidth = AdaptationRules.AdaptablePieces(design).Any(part =>
        {
            double logicalWidth = part.Rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;
            return Math.Abs(AdaptationRules.AdaptedWidth(design, part) - logicalWidth) > 1e-6;
        });
        if (drawsAtAnotherWidth)
            text += "\n" + DeckText("El dibujo se adapta; la cobertura física no cambia.",
                                     "The artwork adapts; physical coverage stays the same.");
        return text;
    }

    private bool AerodynamicReadoutIsValid()
    {
        var empty = new Vessel("Banco de lectura");
        string noParts = FormatAerodynamicReadout(empty);
        empty.AddPart(PartCatalog.Require("fairing_2x2"), -1, -2);
        empty.AddPart(PartCatalog.Require("tank_4x8"), -1, 0);
        string adapted = FormatAerodynamicReadout(empty);
        bool readout = _editorAeroReadout.Text == FormatAerodynamicReadout(_vessel)
            && noParts == DeckText("Área proyectada: sin piezas.", "Projected area: no parts.")
            && adapted.Contains(DeckText("Frente: 2 m² · Lado: 5 m²", "Front: 2 m² · Side: 5 m²"), StringComparison.Ordinal)
            && adapted.Contains(DeckText("la cobertura física no cambia", "physical coverage stays the same"), StringComparison.Ordinal);
        GD.Print($"EDITORAERODATOS ok={readout}");
        return readout;
    }
}
