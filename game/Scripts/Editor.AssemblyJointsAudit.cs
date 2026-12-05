using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private async Task RunAssemblyJointsAudit(string output)
    {
        bool detail = System.Environment.GetEnvironmentVariable("ORS_EDITOR_ART_ENGLISH") == "1";
        Vector2I logical = new(1280, 720), native = detail ? new(1920, 1080) : logical;
        GetWindow().ContentScaleSize = logical;
        GetWindow().Size = native;
        Localization.SetLanguage(detail ? Language.English : Language.Spanish);
        var assembly = new Vessel(DeckText("Muestra · tres uniones", "Sample · three joints"));
        var capsule = assembly.AddPart(PartCatalog.Require("capsule_small"), 0, 7);
        var tank = assembly.AddPart(PartCatalog.Require("tank_2x4"), 0, 3);
        var separator = assembly.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 2);
        var hawk = assembly.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        _vessel = assembly;
        UpdateStatus();
        for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _geometryPreview.Refresh(_vessel);
        Need(GetWindow().Size == native && GetViewportRect().Size == (Vector2)logical
            && assembly.Parts.All(p => !_geometryPreview.IsDisconnected(p.Id))
            && TankAssemblyContacts(tank) == 3 && MountedHawkArt() is not null,
            "No se preparó la nave, las piezas o la resolución.");
        var chain = new[] { capsule, tank, separator, hawk };
        var shipRects = chain.Select(GridRect.Of).ToArray();
        for (int i = 0; i < shipRects.Length - 1; i++)
            Need(shipRects[i].MinY == shipRects[i + 1].MaxY
                && shipRects[i].MinX == shipRects[i + 1].MinX
                && shipRects[i].MaxX == shipRects[i + 1].MaxX, "No coinciden las tres huellas de ensamblaje.");
        var oldDesign = VesselDesignStore.ToJson(_vessel);
        var oldMass = _vessel.TotalMass;
        var oldFunds = _career.Funds;
        var icon = _editorPartLabels.Single(p => p.Value.Id == tank.Definition.Id).Key;
        _paletteScroll.EnsureControlVisible(icon);
        MoveMouse(new Vector2(logical.X - 12, logical.Y - 12));

        // Fondo control para medir huecos reales, no comparar el valor de una
        // pieza oscura con el negro. Sólo se usa en el banco; queda restaurado.
        _vessel = new Vessel("Fondo de medida");
        using var back = await CaptureEditorPieceArt("fondo-control");
        _vessel = assembly;
        SetClassic(true);
        using var before = await CaptureEditorPieceArt("conjunto-actual");
        SetClassic(false);
        using var after = await CaptureEditorPieceArt("conjunto-candidato");
        float scale = (float)native.X / logical.X;
        Need(before.GetSize() == native && after.GetSize() == native, "El raster no coincide con la ventana.");
        Rect2 At(Rect2 r) => new(r.Position * scale, r.Size * scale);
        foreach (var piece in chain.Skip(1))
            Need(Changed(before, after, At(Area(piece))) > 210, "Falta arte conjunto de " + piece.Definition.Id);
        Need(Changed(before, after, At(Area(capsule))) == 0
            && Changed(before, after, At(icon.GetGlobalRect())) == 0
            && oldDesign == VesselDesignStore.ToJson(_vessel) && oldMass == _vessel.TotalMass && oldFunds == _career.Funds
            && chain.Select(GridRect.Of).SequenceEqual(shipRects), "Cambió cápsula, miniatura, huella o plano.");
        string[] names = { "capsula-tanque", "tanque-separador", "separador-hawk" };
        for (int j = 0; j < names.Length; j++)
        {
            Vector2 point = ToScreen(1, shipRects[j].MinY) * scale;
            double prior = Gap(before, point), current = Gap(after, point);
            // Conserva la lectura de la cápsula que no se ha retocado. En los
            // dos encuentros nuevos, la junta ya no debe leer como hueco.
            Need(current <= prior + .65 && (j == 0 ? current <= 8 : current <= 3.5 && current < prior),
                $"El hueco visual no se cerró en {names[j]}: {prior:F2}/{current:F2} px lógicos.");
            SaveJoint(before, point, names[j] + "-actual");
            SaveJoint(after, point, names[j] + "-candidato");
            GD.Print(FormattableString.Invariant($"JUNTA {names[j]} actual={prior:F2} candidato={current:F2}"));
        }
        GD.Print($"JUNTASCONJUNTO OK size={native.X}x{native.Y} uniones=3 capsula=True icono=True huella=True plano=True");

        double Gap(Image shot, Vector2 center)
        {
            int range = (int)Math.Ceiling(16 * scale), found = 0;
            int Cy = (int)Math.Round(center.Y), Cx = (int)Math.Round(center.X);
            int total = 0;
            for (int x = Cx - 3; x <= Cx + 3; x++)
            {
                int upper = Cy - range - 1, lower = Cy + range + 1;
                for (int y = Cy - 1; y >= Cy - range; y--)
                    if (Painted(x, y)) { upper = y; break; }
                for (int y = Cy; y <= Cy + range; y++)
                    if (Painted(x, y)) { lower = y; break; }
                Need(upper >= Cy - range && lower <= Cy + range, "Falta uno de los dos frentes visibles.");
                total += Math.Max(0, lower - upper - 1);
                found++;
            }
            return total / (found * (double)scale);

            bool Painted(int x, int y)
            {
                Color a = shot.GetPixel(x, y), b = back.GetPixel(x, y);
                // La rejilla oscurecida por el borde no cuenta como material
                // visible. La diferencia firmada conserva el mismo umbral
                // de luz y evita falsos ceros al cambiar el raster.
                return a.R + a.G + a.B - (b.R + b.G + b.B) > .154f;
            }
        }

        void SetClassic(bool classic)
        {
            _tankVolumeClassicForAudit = classic;
            _separatorClassicForAudit = classic;
            _hawkMountedClassicForAudit = classic;
        }

        void SaveJoint(Image frame, Vector2 p, string name)
        {
            int dx = (int)(42 * scale), dy = (int)(16 * scale);
            var rect = new Rect2I((int)p.X - dx, (int)p.Y - dy, dx * 2, dy * 2);
            using var crop = frame.GetRegion(rect);
            Need(!crop.IsEmpty() && crop.SavePng(Path.Combine(output, name + ".png")) == Error.Ok, "Faltó detalle de la junta.");
        }

        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
