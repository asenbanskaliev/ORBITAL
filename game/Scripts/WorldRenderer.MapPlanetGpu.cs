using System;
using System.Diagnostics;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Se conservan ambos targets: el que se está dibujando no se modifica
    // hasta que el otro presenta un fotograma completo. El mapa toma en ambos
    // casos la misma llamada DrawTextureRect y el mismo margen del disco.
    private sealed record MarsGpuBuffer(SubViewport View, ShaderMaterial Material);
    private readonly MarsGpuBuffer?[] _marsGpuBuffers = new MarsGpuBuffer?[2];
    private int _marsGpuFront = -1;
    private bool _marsGpuUnavailable;

    private Texture2D? MarsGpuTexture
        => _marsGpuFront >= 0 && _marsGpuBuffers[_marsGpuFront] is { } buffer
            && GodotObject.IsInstanceValid(buffer.View) ? buffer.View.GetTexture() : null;

    private async void UpdateMarsGpu(MapPlanetPaint paint, MarsMotionFrame sample)
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            if (_marsGpuUnavailable || !CanAnimateMars())
                return;
            int next = _marsGpuFront == 0 ? 1 : 0;
            if (_marsGpuBuffers[next] is null)
            {
                Shader? shader = GD.Load<Shader>(paint.ShaderPath);
                Texture2D? surface = GD.Load<Texture2D>(paint.SurfacePath);
                if (shader is null || surface is null)
                {
                    _marsGpuUnavailable = true;
                    return;
                }
                var view = CreateMapPlanetViewport(MarsMotionSlot, shader, MarsMotionTextureSize, surface, null,
                    out ShaderMaterial material);
                _marsGpuBuffers[next] = new MarsGpuBuffer(view, material);
            }

            var target = _marsGpuBuffers[next]!;
            target.Material.SetShaderParameter("sun_direction", sample.Sun);
            target.Material.SetShaderParameter("surface_longitude", sample.Longitude);
            target.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            MapPlanetVolumeRequested++;
            double submitMs = StampMs(start);
            long waiting = Stopwatch.GetTimestamp();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            double frameWaitMs = StampMs(waiting);
            if (!GodotObject.IsInstanceValid(this) || !GodotObject.IsInstanceValid(target.View))
                return;
            target.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            if (!CanAnimateMars())
                return;

            long publishStart = Stopwatch.GetTimestamp();
            // Se enlaza la textura existente del viewport al Canvas; aquí no
            // hay GetImage, máscara de píxeles, recodificación ni upload.
            _marsGpuFront = next;
            double publishMs = StampMs(publishStart);
            MapPlanetVolumeCompleted++;
            MapPlanetVolumeLastCpuMs = submitMs + publishMs;
            CommitMarsMotion(sample, MapPlanetVolumeLastCpuMs);
            if (MapMarsMotionMeasure)
                RecordMarsMotionCost(submitMs, frameWaitMs, 0, 0, 0);
        }
        catch (Exception)
        {
            if (GodotObject.IsInstanceValid(this))
                _marsGpuUnavailable = true;
        }
        finally
        {
            if (GodotObject.IsInstanceValid(this))
            {
                _mapPlanetPending[MarsMotionSlot] = false;
                if (IsInsideTree() && MapMode)
                    QueueRedraw();
            }
        }
    }
}
