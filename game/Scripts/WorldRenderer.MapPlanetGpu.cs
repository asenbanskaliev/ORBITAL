using System;
using System.Diagnostics;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Se conservan ambos targets: el que se está dibujando no se modifica
    // hasta que el otro presenta un fotograma completo. El mapa toma en ambos
    // casos la misma llamada DrawTextureRect y el mismo margen del disco.
    private sealed record MarsGpuBuffer(SubViewport View, ShaderMaterial Material, int Size);
    private readonly MarsGpuBuffer?[] _marsGpuBuffers = new MarsGpuBuffer?[2];
    private int _marsGpuFront = -1;
    private string? _gpuFocusCode;
    private readonly System.Collections.Generic.HashSet<string> _motionGpuUnavailable = new(StringComparer.Ordinal);

    private Texture2D? MarsGpuTexture(string code)
        => _gpuFocusCode == code && _marsGpuFront >= 0 && _marsGpuBuffers[_marsGpuFront] is { } buffer
            && GodotObject.IsInstanceValid(buffer.View) ? buffer.View.GetTexture() : null;

    private async void UpdateMarsGpu(MapPlanetPaint paint, MarsMotionFrame sample)
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            if (_motionGpuUnavailable.Contains(sample.Code) || !CanAnimateMars(sample.Code))
                return;
            // Sólo dos buffers globales para el foco. Al cambiar de cuerpo
            // se presenta el estático del nuevo cuerpo mientras se preparan.
            if (_gpuFocusCode != sample.Code)
            {
                _gpuFocusCode = sample.Code;
                _marsGpuFront = -1;
                for (int i = 0; i < _marsGpuBuffers.Length; i++)
                {
                    if (_marsGpuBuffers[i] is { } old)
                        old.View.QueueFree();
                    _marsGpuBuffers[i] = null;
                }
            }
            int next = _marsGpuFront == 0 ? 1 : 0;
            int size = MotionTextureSize(sample.Code);
            if (_marsGpuBuffers[next] is { } reused && reused.Size != size)
            {
                reused.View.QueueFree();
                _marsGpuBuffers[next] = null;
            }
            if (_marsGpuBuffers[next] is null)
            {
                Shader? shader = GD.Load<Shader>(paint.ShaderPath);
                Texture2D? surface = GD.Load<Texture2D>(paint.SurfacePath);
                if (shader is null || surface is null)
                {
                    _motionGpuUnavailable.Add(sample.Code);
                    return;
                }
                var view = CreateMapPlanetViewport(sample.Slot, shader, size, surface, null,
                    out ShaderMaterial material);
                _marsGpuBuffers[next] = new MarsGpuBuffer(view, material, size);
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
            if (!CanAnimateMars(sample.Code))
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
                _motionGpuUnavailable.Add(sample.Code);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(this))
            {
                _mapPlanetPending[sample.Slot] = false;
                if (IsInsideTree() && MapMode)
                    QueueRedraw();
            }
        }
    }
}
