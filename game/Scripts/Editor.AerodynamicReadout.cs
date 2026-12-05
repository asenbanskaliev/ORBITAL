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
        string text = DeckText("Área para arrastre", "Area used for drag") + "\n" +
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
            text += "\n" + DeckText("Ajuste visual: no cambia la cobertura física.",
                                     "Visual fit: physical coverage stays the same.");
        return text;
    }

    private static Vessel AerodynamicReadoutFixture()
    {
        var fixture = new Vessel("Banco de lectura");
        fixture.AddPart(PartCatalog.Require("fairing_2x2"), -1, -2);
        fixture.AddPart(PartCatalog.Require("tank_4x8"), -1, 0);
        return fixture;
    }

    private async System.Threading.Tasks.Task<bool> CaptureAerodynamicReadout()
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EDITOR_AERO_EVIDENCE") != "1")
            return true;
        var rollback = _vessel;
        _vessel = AerodynamicReadoutFixture();
        try
        {
            // Es un montaje de diagnóstico y nunca se persiste.
            _editorAeroReadout.Text = FormatAerodynamicReadout(_vessel);
            QueueRedraw();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var scroll = (ScrollContainer)_editorDetails.GetChild(0);
            scroll.EnsureControlVisible(_editorAeroReadout);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return scroll.GetGlobalRect().Encloses(_editorAeroReadout.GetGlobalRect())
                && await CaptureEditorDeck("datos-aerodinamicos");
        }
        finally
        {
            _vessel = rollback;
            _editorAeroReadout.Text = FormatAerodynamicReadout(_vessel);
            QueueRedraw();
        }
    }

    private bool AerodynamicReadoutIsValid()
    {
        string noParts = FormatAerodynamicReadout(new Vessel("Banco de lectura"));
        string adapted = FormatAerodynamicReadout(AerodynamicReadoutFixture());
        bool readout = _editorAeroReadout.Text == FormatAerodynamicReadout(_vessel)
            && noParts == DeckText("Área proyectada: sin piezas.", "Projected area: no parts.")
            && adapted.Contains(DeckText("Frente: 2 m² · Lado: 5 m²", "Front: 2 m² · Side: 5 m²"), StringComparison.Ordinal)
            && adapted.Contains(DeckText("no cambia la cobertura física", "physical coverage stays the same"), StringComparison.Ordinal);
        GD.Print($"EDITORAERODATOS ok={readout}");
        return readout;
    }
}
