using System;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task CaptureAtlasAfterNaturalLiftoff(SceneTree tree, FlightSimulator flight, string path)
    {
        // El mismo vuelo que acaba de alunizar. Mantener el encuadre normal del
        // jugador; no escribir modo, altura, rumbo, combustible ni zoom.
        await C22Wait(tree, 6);
        var viewport = GetViewportRect();
        var dial = _atlasFlightDial;
        var clock = _flightClock;
        var controls = _mapBrowser.ManualControls;
        bool Fitted(Control control) => control.IsVisibleInTree() && viewport.Encloses(control.GetGlobalRect());
        C22RequireFlight(ReferenceEquals(_sim, flight) && flight.Mode == FlightMode.Physics
            && flight.CurrentBody.CodeName == "Moon" && flight.Altitude >= 0 && Warp.Index == 0
            && Math.Abs(_renderer.Zoom - 1) < 0.00001 && !_hud.AtlasLegacyVisible
            && Fitted(dial) && Fitted(dial.ThrustMore) && Fitted(clock) && Fitted(_hud.AtlasDetails)
            && Fitted(_mapBrowser.ToggleButton) && !controls.IsVisibleInTree(),
            "No hay una cabina Atlas activa y completa tras el despegue natural");
        var image = tree.Root.GetTexture().GetImage();
        C22RequireFlight(image is not null && image.GetWidth() >= 1024 && image.GetHeight() >= 576
            && image.SavePng(path) == Error.Ok, "No se pudo capturar el cuadro real desde el juego");
        GD.Print($"ATLASSTOCK OK lunarLift=True realClock=True atlas=True oldHud=False nativeZoom=True {image!.GetWidth()}x{image.GetHeight()}");
    }
}
