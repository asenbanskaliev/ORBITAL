using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    internal async Task<int> CheckPlayerFlightTimeControls()
    {
        var tree = GetTree();
        int height = System.Environment.GetEnvironmentVariable("ORS_HUD_REFERENCE_HEIGHT") == "1080" ? 1080 : 720;
        string folder = System.Environment.GetEnvironmentVariable("ORS_HUD_REFERENCE_EVIDENCE")
            ?? throw new InvalidOperationException("falta destino de la captura");
        tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
        tree.Root.Size = tree.Root.ContentScaleSize;
        var flight = _sim;
        double throttle = flight.Throttle;
        double fuel = flight.Vessel.FuelMass;
        var panel = _flightClock;
        foreach (var language in new[] { Language.Spanish, Language.English })
        {
            Localization.SetLanguage(language);
            bool es = language == Language.Spanish;
            await C22Wait(tree, 14);
            Rect2 bounds = panel.GetGlobalRect();
            RequireCheckpoint(panel.IsVisibleInTree() && GetViewportRect().Encloses(bounds)
                && !_hud.MeasureControls().Bounds.Intersects(bounds)
                && bounds.Encloses(panel.Down.GetGlobalRect()) && bounds.Encloses(panel.Up.GetGlobalRect())
                && bounds.Encloses(panel.RealTime.GetGlobalRect()), "panel de tiempo cortado o encima de otros controles");
            RequireCheckpoint(Warp.Index == 0 && flight.Warp.Index == 0 && panel.Down.Disabled
                && panel.RealTime.Disabled && !panel.Up.Disabled
                && panel.Details.Text == (es ? "Tiempo real: mínimo de la escala." : "Real time: lowest rate."),
                "el mínimo no se identifica o permite bajar");
            await ClickFlightClock(tree, panel.Down.GetGlobalRect().GetCenter());
            RequireCheckpoint(Warp.Index == 0, "el botón deshabilitado cambió el tiempo");
            await ClickFlightClock(tree, panel.Up.GetGlobalRect().GetCenter());
            RequireCheckpoint(Warp.Index == 1 && flight.Warp.Index == 1 && panel.Heading.Text.Contains("×2"),
                "el ratón no subió exactamente el escalón nativo y su ritmo aplicado");
            var image = tree.Root.GetTexture().GetImage();
            RequireCheckpoint(image is not null && image.GetHeight() == height
                && image.SavePng(Path.Combine(folder, $"{height}p-{language}-clock.png")) == Error.Ok,
                "falta la captura de tiempo en ventana");
            await ClickFlightClock(tree, panel.Down.GetGlobalRect().GetCenter());
            RequireCheckpoint(Warp.Index == 0 && flight.Warp.Index == 0, "el ratón no bajó el escalón");
            await ClickFlightClock(tree, panel.Up.GetGlobalRect().GetCenter());
            await ClickFlightClock(tree, panel.Up.GetGlobalRect().GetCenter());
            RequireCheckpoint(Warp.Index == 2 && flight.Warp.Index == 2, "subir dos veces no preserva la escalera nativa");
            await ClickFlightClock(tree, panel.RealTime.GetGlobalRect().GetCenter());
            RequireCheckpoint(Warp.Index == 0 && flight.Warp.Index == 0 && panel.Heading.Text.StartsWith(es ? "TIEMPO" : "TIME")
                && panel.Heading.Text.Contains("×1"), "×1 no restableció el reloj nativo");
            await ClickFlightClock(tree, _mapBrowser.ToggleButton.GetGlobalRect().GetCenter());
            RequireCheckpoint(_renderer.MapMode && !panel.IsVisibleInTree(), "el mando de vuelo invade el mapa");
            await ClickFlightClock(tree, _mapBrowser.ToggleButton.GetGlobalRect().GetCenter());
            await C22Wait(tree, 14);
            RequireCheckpoint(!_renderer.MapMode && panel.IsVisibleInTree() && ReferenceEquals(_sim, flight)
                && flight.Throttle == throttle && flight.Vessel.FuelMass == fuel,
                "el reloj se mezcló con empuje, consumo o nave activa");
            GD.Print($"FLIGHTCLOCK OK {height}p {language} up=True down=True reset=True blockedMin=True mapSeparate=True noThrust=True");
        }
        return 0;
    }

    private static async Task ClickFlightClock(SceneTree tree, Vector2 center)
    {
        Vector2 point = tree.Root.GetFinalTransform() * center;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
        Input.FlushBufferedEvents();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        foreach (bool pressed in new[] { true, false })
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed,
                ButtonMask = pressed ? MouseButtonMask.Left : 0, Position = point, GlobalPosition = point });
        Input.FlushBufferedEvents();
        await C22Wait(tree, 4);
    }
}
