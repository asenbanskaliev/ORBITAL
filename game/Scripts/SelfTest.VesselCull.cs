using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task VerifyVesselCull(SceneTree tree)
    {
        int h = System.Environment.GetEnvironmentVariable("ORS_VESSEL_CULL_HEIGHT") == "1080" ? 1080 : 720;
        tree.Root.ContentScaleSize = new Vector2I(h * 16 / 9, h);
        tree.Root.Size = tree.Root.ContentScaleSize;
        var moon = _system.Require("Moon");
        var model = new Vessel("Banco de dibujo");
        model.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        model.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        model.AddPart(PartCatalog.Require("engine_kolibri"), 0, 4);
        var first = ConicOrbit.Circular(moon.Radius + 30_000, moon.Mass, 0, .3).Origin;
        var active = new FlightSimulator(_system, model, moon, first);
        // Mismo cuerpo, radios, fase y zoom del fallo de #174; no se cambia el caso.
        var distant = new FlightSimulator(_system, model.Clone("Lejana"), moon,
            ConicOrbit.Circular(moon.Radius + 45_000, moon.Mass, 0, .7).Origin);
        var marker = model.Clone("Próxima");
        foreach (var part in marker.Parts)
            part.CustomColor = new PartColor(252, 7, 193);
        var close = new FlightSimulator(_system, marker, moon,
            new OrbitalState(first.Time, first.Position + first.Position.Normalized.Perpendicular * 640, first.Velocity));
        ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { active, distant, close }, _system, _world, null, 0, GameFlow.Tutorials));
        await MapUiFrames(tree, 8);
        for (int i = 0; i < 19; i++)
            C22TapFlightKey(Key.Equal);
        _renderer.QueueRedraw();
        await MapUiFrames(tree, 8);
        NeedMapUi(_renderer.Zoom >= 48 && !_renderer.MapMode && !_renderer.SystemView
            && ReferenceEquals(_sim, active) && _renderer.Fleet?.Count == 3
            && GetViewportRect().Size == new Vector2(h * 16 / 9, h)
            && _renderer.PartMarks.Count != 0, "banco de flota o vista incorrecto");
        var frame = tree.Root.GetTexture().GetImage();
        var pixels = frame.GetData();
        int channels = frame.GetFormat() == Image.Format.Rgb8 ? 3 : 4;
        NeedMapUi(frame.GetFormat() is Image.Format.Rgb8 or Image.Format.Rgba8, $"formato inesperado {frame.GetFormat()}");
        int visible = 0;
        for (int i = 0; i < pixels.Length; i += channels)
        {
            if (pixels[i] == 252 && pixels[i + 1] == 7 && pixels[i + 2] == 193)
                visible++;
        }
        NeedMapUi(visible > 0, "no se dibujó la nave próxima del mismo cuerpo");
        GD.Print($"VESSELCULL OK {h}p visiblePixels={visible}");
    }
}
