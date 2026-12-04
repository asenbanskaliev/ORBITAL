using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    // Fixture fotográfico; no reubica naves del jugador ni añade un control.
    private async Task CaptureSystemEvidence(string code)
    {
        if (code is not ("Sun" or "Saturn")) throw new InvalidOperationException("Foco de evidencia desconocido.");
        string? output = System.Environment.GetEnvironmentVariable("ORS_QA_SYSTEM_OUT");
        if (!Path.IsPathFullyQualified(output ?? "")) throw new InvalidOperationException("Falta ruta de evidencia.");
        Directory.CreateDirectory(output!);

        var tree = GetTree();
        var size = new Vector2I(1280, 720);
        Localization.SetLanguage(Language.Spanish);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        tree.Root.GrabFocus();
        var body = _system.Require(code);
        var fixture = new FlightSimulator(_system, _sim.Vessel, body,
            ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin);
        _fleet!.Clear();
        _fleet.Adopt(fixture);
        ActivateFlight(fixture);
        Warp.Reset();
        await Frames();

        // Entrada del jugador: mapa normal y clic en su opción Vista del sistema.
        var key = FixedKey(KeyBindings.Fixed.Map);
        foreach (bool down in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = down });
            Input.FlushBufferedEvents();
            await Frames();
        }
        NeedEvidence(_renderer.MapMode && !_renderer.SystemView, "La tecla no abrió el mapa orbital.");
        var options = FindButton("MapOptions");
        var system = FindButton("MapSwitchView");
        await Click(options);
        NeedEvidence(system.Text == "Vista del sistema", "La acción visible no coincide con la del jugador.");
        await Click(system);
        NeedEvidence(_renderer.SystemView && !_renderer.MapMode && ReferenceEquals(_sim, fixture),
            "La opción no abrió la vista del sistema de la misma nave de prueba.");
        if (options.ButtonPressed) await Click(options);
        _hud.ShowMessage(string.Empty);
        await Frames();

        var frame = new SystemMapFrame(fixture.World, fixture.Time, size.X, size.Y, focus: fixture.CurrentBody);
        var children = fixture.World.Bodies.Where(child => child.Parent == body && child.Orbit is not null).ToArray();
        NeedEvidence(frame.Focus == body && children.Length > 0, "Foco o nivel de jerarquía incorrecto.");
        if (code == "Sun")
        {
            string[] planets = { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };
            NeedEvidence(planets.All(planet => children.Any(child => child.CodeName == planet)),
                "La vista heliocéntrica no abarca los ocho planetas.");
        }
        else
            NeedEvidence(children.Any(child => child.CodeName == "Titan"), "El foco local no muestra las lunas de Saturno.");

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var img = GetViewport().GetTexture().GetImage();
        string file = code == "Sun" ? "sistema-heliocentrico.png" : "sistema-saturno.png";
        NeedEvidence(img is not null && img.GetSize() == size
            && img.SavePng(Path.Combine(output!, file)) == Error.Ok, "No se pudo guardar el PNG nativo.");
        GD.Print($"SYSTEMEVIDENCE OK focus={code} children={children.Length} size=1280x720 lang=es fixture=True mouse=True sameFlight=True");
        tree.Quit(0);

        Button FindButton(string name) => _hud.FindChild(name, true, false) as Button
            ?? throw new InvalidOperationException("Mando no encontrado: " + name);

        async Task Frames()
        {
            for (int i = 0; i < 5; i++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        async Task Click(Button button)
        {
            NeedEvidence(button.IsVisibleInTree() && !button.Disabled, "Mando no visible: " + button.Name);
            Vector2 point = GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames();
            }
        }

        static void NeedEvidence(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
