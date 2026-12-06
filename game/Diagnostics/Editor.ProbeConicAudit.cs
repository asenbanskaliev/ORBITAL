using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Game;

public partial class Editor
{
    internal async Task RunConicProbeAudit(string output, bool english)
    {
        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        Need(DisplayServer.GetName() != "headless", "Hace falta un framebuffer gráfico.");
        var native = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
        float scale = native.X / 1280f;
        Texture2D original = EditorPieceArt("probe_core")
            ?? throw new InvalidOperationException("No se encontró el arte de la sonda.");
        using var source = original.GetImage();
        using var patched = EditorProbeConicShadow(original).GetImage();
        Need(!source.IsEmpty() && source.GetSize() == patched.GetSize(), "Cambió el tamaño del recurso.");
        source.Convert(Image.Format.Rgba8);
        patched.Convert(Image.Format.Rgba8);
        byte[] left = source.GetData(), right = patched.GetData();
        int artDiff = 0;
        for (int i = 0; i < left.Length; i += 4)
        {
            Need(left[i + 3] == right[i + 3], "Cambió el alfa del recurso.");
            Need(right[i] <= left[i] && right[i + 1] <= left[i + 1] && right[i + 2] <= left[i + 2],
                "La sombra aclaró una componente de la paleta.");
            if (left[i] != right[i] || left[i + 1] != right[i + 1] || left[i + 2] != right[i + 2]) artDiff++;
        }
        Need(artDiff > 40, "El recurso cónico no sombrea la sonda.");
        Need(ReferenceEquals(EditorProbeConicShadow(original), EditorProbeConicShadow(original)),
            "No se reutilizó la textura de la sonda.");

        MoveMouse(new Vector2(32, 24));
        var button = _editorPartLabels.Single(x => x.Value.Id == "probe_core").Key;
        _paletteScroll.EnsureControlVisible(button);
        _vessel = new Vessel(english ? "Probe shadow audit" : "Prueba de sombra de sonda");
        var tank = _vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 3);
        var probe = _vessel.AddPart(PartCatalog.Require("probe_core"), -.5, 7);
        var geometry = GridRect.Of(probe);
        var tankRect = GridRect.Of(tank);
        Need(DesignPlacement.Assess(new[] { tankRect }, geometry, null) == DesignPlacementReason.Fits,
            "La sonda no comparte unión con el tanque de control.");
        UpdateStatus(allowTutorialRecord: false);
        string plan = VesselDesignStore.ToJson(_vessel);
        Rect2 area = Area(probe);
        var mask = new Rect2I((Vector2I)(area.Position * scale).Floor(),
            (Vector2I)((area.End * scale).Ceil() - (area.Position * scale).Floor()));
        Need(new Rect2I(Vector2I.Zero, native).Encloses(mask), "La pieza no quedó dentro de la ventana.");
        ConicProbeShadowForAudit = false;
        using var before = await Frame();
        ConicProbeShadowForAudit = true;
        using var after = await Frame();
        using var stable = await Frame();
        ConicProbeShadowForAudit = false;
        using var reset = await Frame();
        byte[] a = before.GetData(), b = after.GetData();
        int inside = 0, outside = 0;
        for (int i = 0; i < a.Length; i += 4)
        {
            if (a[i] == b[i] && a[i + 1] == b[i + 1] && a[i + 2] == b[i + 2] && a[i + 3] == b[i + 3]) continue;
            int pixel = i / 4;
            if (mask.HasPoint(new Vector2I(pixel % native.X, pixel / native.X))) inside++;
            else outside++;
        }
        Need(inside > 0 && outside == 0, $"Diferencia localizada inválida: dentro={inside} fuera={outside}.");
        Need(b.SequenceEqual(stable.GetData()) && a.SequenceEqual(reset.GetData()), "El A/B/A no es repetible.");
        Need(geometry.Equals(GridRect.Of(probe)) && plan == VesselDesignStore.ToJson(_vessel)
            && ReferenceEquals(button.Icon, original), "Cambió el plano, la huella o el icono del catálogo.");

        Save(before, "sonda-antes"); Save(after, "sonda-despues");
        Rect2I crop = new(mask.Position - new Vector2I(20, 20), mask.Size + new Vector2I(40, 100));
        if (new Rect2I(Vector2I.Zero, native).Encloses(crop))
        {
            using var closeBefore = before.GetRegion(crop);
            using var closeAfter = after.GetRegion(crop);
            Save(closeBefore, "sonda-antes-detalle"); Save(closeAfter, "sonda-despues-detalle");
        }
        GD.Print($"SONDACONICA OK raster={native.X}x{native.Y} conico=True alfaIgual=True giro={probe.Rotation} huellaIgual=True exterior={outside} interior={inside} textura={artDiff} iconoIgual=True aba=True");

        async Task<Image> Frame()
        {
            QueueRedraw();
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var shot = GetViewport().GetTexture().GetImage();
            Need(shot.GetSize() == native, "El raster no coincide con el tamaño nativo.");
            shot.Convert(Image.Format.Rgba8);
            return shot;
        }

        void Save(Image image, string name) =>
            Need(image.SavePng(Path.Combine(output, name + ".png")) == Error.Ok, "No se pudo guardar " + name);
    }
}
