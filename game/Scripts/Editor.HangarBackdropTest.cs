using System.IO;
using Godot;

namespace Ors.Game;

public partial class Editor
{
    private async System.Threading.Tasks.Task AuditAppliedHangar(SceneTree tree, Vector2I native, string output, bool enabled)
    {
        CheckCornerTest(UseEditorHangar(GetViewportRect().Size) == enabled &&
            (!enabled || _editorHangar is not null), "Aplicación de fondo inesperada en tamaño nativo.");
        await QaMeasureHangar(tree);

        var reduced = new Vector2I(960, 540);
        tree.Root.ContentScaleSize = reduced;
        tree.Root.Size = reduced;
        for (int i = 0; i < 10; ++i)
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        CheckCornerTest(tree.Root.Size == reduced && !UseEditorHangar(GetViewportRect().Size),
            "Una ventana pequeña debe usar el fondo plano.");
        using var reducedImage = tree.Root.GetTexture().GetImage();
        CheckCornerTest(reducedImage.GetSize() == reduced &&
            reducedImage.SavePng(Path.Combine(output, $"{native.Y}-reduced.png")) == Error.Ok,
            "Captura de ventana reducida inválida.");
        GD.Print($"HANGAR REDUCED OK {native.Y} 960x540");
        tree.Root.ContentScaleSize = native;
        tree.Root.Size = native;
        for (int i = 0; i < 10; ++i)
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        CheckCornerTest(UseEditorHangar(GetViewportRect().Size) == enabled,
            "Al restaurar ventana no volvió al fondo apropiado.");
    }

    private static async System.Threading.Tasks.Task QaMeasureHangar(SceneTree tree)
    {
        for (int i = 0; i < 12; ++i)
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

        var samples = new double[120];
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < samples.Length; ++i)
        {
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            samples[i] = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
        }
        System.Array.Sort(samples);
        GD.Print(System.FormattableString.Invariant(
            $"HANGAR PERF p50_ms={samples[59]:F3} p95_ms={samples[113]:F3} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"));
    }
}
