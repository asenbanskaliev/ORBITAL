using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal async Task CheckMapPlanetVolumeProof(SceneTree tree)
    {
        SetProcess(false);
        var renderer = _renderer;
        var ui = _mapBrowser;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        var folder = System.Environment.GetEnvironmentVariable("ORS_CI_MAP_PLANET_VOLUME_OUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        NeedMapUi(renderer.MapPlanetVolumeEnabled && renderer.MapPlanetVolumeRequested == 0,
            "El mapa no inició con su opción por defecto y caché vacía.");
        renderer.TraceMapStrokes = true;
        await MapUiFrames(tree, 8);
        NeedMapUi(!renderer.MapMode && renderer.MapPlanetVolumeRequested == 0, "Se recreó el volumen durante vuelo local.");

        foreach (var size in new[] { new Vector2I(1280,720), new Vector2I(1920,1080) })
        {
            bool spanish = size.Y == 720;
            string resolution = spanish ? "720p-es" : "1080p-en";
            Localization.SetLanguage(spanish ? Language.Spanish : Language.English);
            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            await MapUiFrames(tree, 5);
            await Compare(earth, "earth", resolution, size);
            await Compare(moon, "moon", resolution, size);
        }
        NeedMapUi(renderer.MapPlanetVolumeCompleted == 2 && renderer.MapPlanetVolumeRequested == 2
            && ui.OrbitalPortraitRequested == 0 && !renderer.MapPlanetVolumePending,
            "El mapa no conservó la caché estática de dos retratos o abrió el catálogo.");
        GD.Print("MAPPLANETVOLUME OK pairs=4 cache=2 hiddenIdle=True pausedIdle=True flatFallback=True trajectory=True");

        async Task Compare(CelestialBody body, string name, string resolution, Vector2I size)
        {
            var sim = new FlightSimulator(_system, _sim.Vessel.Clone("Banco visual"),
                body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin);
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { sim },
                _system, _world, null, 0, GameFlow.Tutorials));
            renderer.Zoom = .1;
            if (!renderer.MapMode) await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
            int budget = renderer.MapPlanetVolumeRequested;
            await MapUiFrames(tree, 7);
            Vector2 viewport = new(size.X, size.Y);
            NeedMapUi(renderer.MapMode && !renderer.SystemView
                && tree.Root.GetVisibleRect().Size == viewport && renderer.MapDiscFor(viewport).Radius < WorldRenderer.MapPlanetVolumeMinRadius
                && renderer.MapPlanetVolumeRequested == budget, "El mapa lejano creó volumen o no abrió con el ratón.");

            renderer.MapPlanetVolumeEnabled = false;
            renderer.Zoom = 1;
            renderer.QueueRedraw();
            await MapUiFrames(tree, 7);
            bool earthControl = ReferenceEquals(body, earth);
            if (_target is not null || earthControl)
            {
                if (ui.UsesCompactMap && !ui.Surface.IsVisibleInTree())
                    await MapUiClick(tree, ui.CompactMenuButton.GetGlobalRect().GetCenter());
                NeedMapUi(ui.Surface.IsVisibleInTree(), "No se abrió el panel para usar los mandos de destino.");
                if (_target is not null)
                    await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
                NeedMapUi(_target is null, "No se pudo quitar el destino de la comparación anterior.");
                if (earthControl)
                {
                    await MapUiClick(tree, ui.BodyButton(moon).GetGlobalRect().GetCenter());
                    await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
                    NeedMapUi(ReferenceEquals(_target, moon) && _plan is not null,
                        "No se pudo preparar una propuesta de control con el botón real.");
                }
                if (ui.UsesCompactMap && ui.Surface.IsVisibleInTree())
                    await MapUiClick(tree, ui.CompactMenuButton.GetGlobalRect().GetCenter());
            }
            if (ui.UsesCompactMap)
                NeedMapUi(!ui.Surface.IsVisibleInTree() && ui.CompactReadouts.IsVisibleInTree(),
                    "El A/B debe capturar el mapa compacto plegado, con sus indicadores visibles.");
            UpdatePrediction();
            string stem = resolution + "-" + name;
            byte[] baseline = await Capture(stem + "-flat", size);
            var disc = renderer.MapDiscFor(viewport);
            var labels = renderer.MapLabels.ToArray();
            var markers = renderer.MapMarkers.ToArray();
            var kinds = renderer.LastMapStrokes.ToArray();
            var state = (_sim, _sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity, Warp.Index,
                _target, _plan, renderer.Prediction, _node, renderer.MapCenter, renderer.Zoom, ui.Inspected);
            NeedMapUi(renderer.HitBodyMarker(disc.Center) == body && kinds.Contains(MapStrokeKind.Orbit),
                "Faltan marcador o trayectoria real de control.");

            renderer.MapPlanetVolumeEnabled = true;
            renderer.QueueRedraw();
            await MapUiFrames(tree, 45);
            byte[] volume = await Capture(stem + "-volume", size);
            NeedMapUi(disc.Equals(renderer.MapDiscFor(viewport))
                && labels.SequenceEqual(renderer.MapLabels) && markers.SequenceEqual(renderer.MapMarkers)
                && renderer.LastMapStrokes.SetEquals(kinds) && renderer.HitBodyMarker(disc.Center) == body
                && state.Equals((_sim, _sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity, Warp.Index,
                    _target, _plan, renderer.Prediction, _node, renderer.MapCenter, renderer.Zoom, ui.Inspected)),
                "El relleno modificó marco, selección, trayectoria, propuesta o estado de vuelo.");
            int changed = 0, outside = 0, blueDelta = 0, routeControl = 0;
            float radiusSafe = disc.Radius - 1f;
            for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                int i = (y * size.X + x) * 4;
                bool near = (new Vector2(x + .5f, y + .5f) - disc.Center).LengthSquared() <= radiusSafe * radiusSafe;
                bool different = baseline[i] != volume[i] || baseline[i+1] != volume[i+1] || baseline[i+2] != volume[i+2];
                if (!near)
                {
                    if (different) outside++;
                    if (baseline[i] > 45 && baseline[i] < 155 && baseline[i+1] > 155 && baseline[i+2] > 211)
                        routeControl++;
                }
                else if (different)
                {
                    changed++;
                    if (volume[i+2] - volume[i] > 30 && volume[i+2] - volume[i+1] > 18) blueDelta++;
                }
            }
            bool lunar = ReferenceEquals(body, moon);
            NeedMapUi(outside == 0 && routeControl > 80 && changed > 3500
                && (lunar ? blueDelta < 350 : blueDelta > 450),
                $"Cambió borde o línea, o el cuerpo no se distingue: {stem} fuera={outside} línea={routeControl} color={blueDelta} diferencia={changed}.");

            int ready = renderer.MapPlanetVolumeRequested;
            tree.Paused = true;
            renderer.QueueRedraw();
            await MapUiFrames(tree, 12);
            NeedMapUi(!renderer.MapPlanetVolumePending && ready == renderer.MapPlanetVolumeRequested,
                "La pausa solicitó otro render.");
            tree.Paused = false;
            renderer.MapPlanetVolumeForceUnavailableForTest = true;
            byte[] fallback = await Capture(null, size);
            NeedMapUi(baseline.AsSpan().SequenceEqual(fallback) && ready == renderer.MapPlanetVolumeRequested,
                "No se conserva la imagen plana cuando falta el recurso.");
            renderer.MapPlanetVolumeForceUnavailableForTest = false;
            await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
            await MapUiFrames(tree, 12);
            NeedMapUi(!renderer.MapMode && ready == renderer.MapPlanetVolumeRequested
                && !renderer.MapPlanetVolumePending, "El mapa cerrado solicitó otro render.");
            GD.Print(FormattableString.Invariant($"MAPPLANETVOLUME EVIDENCE {stem} volume={changed} blue={blueDelta} outside={outside} route={routeControl} requested={ready} captureCpuMs={renderer.MapPlanetVolumeLastCpuMs:F2}"));
        }

        async Task<byte[]> Capture(string? file, Vector2I size)
        {
            renderer.QueueRedraw();
            await MapUiFrames(tree, 5);
            var image = tree.Root.GetTexture().GetImage();
            NeedMapUi(image is not null && !image.IsEmpty() && image.GetSize() == size,
                "Falta framebuffer nativo.");
            image!.Convert(Image.Format.Rgba8);
            if (file is not null)
                NeedMapUi(image.SavePng(Path.Combine(folder, file + ".png")) == Error.Ok, "No se guardó evidencia nativa.");
            return image.GetData();
        }
    }
}
