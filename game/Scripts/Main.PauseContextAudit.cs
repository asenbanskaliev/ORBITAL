using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async void RunPauseContextAudit()
    {
        int exitCode = 0;
        var tree = GetTree();
        try
        {
            string mode = System.Environment.GetEnvironmentVariable("ORS_QA_WINDOW_MODE") ?? "960es";
            string folder = System.Environment.GetEnvironmentVariable("ORS_QA_WINDOW_OUT")
                ?? throw new InvalidOperationException("Falta carpeta de evidencias.");
            var raster = mode == "960es" ? new Vector2I(960, 540) : new Vector2I(1280, 720);
            Localization.SetLanguage(Language.Spanish);
            tree.Root.ContentScaleSize = tree.Root.Size = raster;
            await Frames(5);
            await Press(FixedKey(KeyBindings.Fixed.OrbitJump));
            await Frames(4);
            Check(_sim.CurrentOrbit is { IsClosed: true }, "No se preparó un vuelo visible.");
            string? beforeFlight = await VerifyAndCapture("vuelo");
            await Press(FixedKey(KeyBindings.Fixed.Map));
            Check(_renderer.MapMode && !_renderer.SystemView, "No se abrió el mapa real.");
            string? beforeMap = await VerifyAndCapture("mapa");
            Check(DisplayServer.GetName() == "headless" || beforeFlight != beforeMap,
                "La pausa de vuelo y mapa usaron el mismo fondo.");
            if (DisplayServer.GetName() != "headless")
            {
                Button options = FindChild("MapOptions", true, false) as Button
                    ?? throw new InvalidOperationException("Falta menú del mapa tras reanudar.");
                await Click(options);
                Button next = FindChild("MapNextTarget", true, false) as Button
                    ?? throw new InvalidOperationException("Falta selector de destino tras reanudar.");
                Check(next.IsVisibleInTree(), "El menú al reanudar no muestra selector.");
                await Click(next);
                Check(_target is not null, "Pausa dejó bloqueada la selección del mapa.");
            }
            GD.Print($"PAUSACONTEXTO OK {mode} vuelo=True mapa=True relojCongelado=True foco=True sinEntrada=True");
            async Task<string?> VerifyAndCapture(string route)
            {
                bool wasMap = _renderer.MapMode;
                string? previous = null;
                if (DisplayServer.GetName() != "headless")
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    using Image rawView = tree.Root.GetTexture().GetImage();
                    previous = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(rawView.GetData()));
                }
                await Press(Key.Escape);
                Check(_paused && _pause.IsOpen && _renderer.MapPlanetMotionPaused, "Esc no abrió la pausa real.");
                double time = _sim.Time, camera = _renderer.Zoom;
                var position = _sim.RigidBody.Position;
                var captured = _pause.ContextFrame;
                string? hash = null;
                if (DisplayServer.GetName() != "headless")
                {
                    Check(captured is not null, "Falta el fotograma del juego.");
                    using Image context = captured!.GetImage();
                    Check(!context.IsEmpty() && context.GetSize() == raster, "Fondo congelado con encuadre incorrecto.");
                    hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(context.GetData()));
                    Check(previous == hash, "El fondo no es la imagen anterior al modal.");
                }
                Check(_pause.PanelColumn.GetViewport().GuiGetFocusOwner() is Button b
                    && b.Text == Localization.Get("pause.resume"), "El foco no quedó en Continuar.");

                await Press(FixedKey(KeyBindings.Fixed.Map));
                var point = new Vector2(raster.X - 30, raster.Y - 36);
                Input.ParseInputEvent(new InputEventMouseButton { Position = point, GlobalPosition = point,
                    Pressed = true, ButtonIndex = MouseButton.WheelUp });
                Input.FlushBufferedEvents();
                await Frames(8);
                Check(_renderer.MapMode == wasMap && _renderer.Zoom == camera && _sim.Time == time
                    && _sim.RigidBody.Position == position && ReferenceEquals(captured, _pause.ContextFrame),
                    "Cambió la cámara, la vista o el reloj durante la pausa.");
                if (DisplayServer.GetName() != "headless")
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    using Image photo = tree.Root.GetTexture().GetImage();
                    Check(photo.GetSize() == raster && photo.SavePng(Path.Combine(folder, mode + "-pausa-" + route + ".png")) == Error.Ok,
                        "No se pudo guardar captura real.");
                }
                await Press(Key.Escape);
                await Frames(5);
                Check(!_paused && !_pause.IsOpen && !_renderer.MapPlanetMotionPaused
                    && _pause.ContextFrame is null && _sandboxPanel.ContextFrame is null
                    && _renderer.MapMode == wasMap && _renderer.Zoom == camera && _sim.Time > time,
                    "No retomó exactamente la misma vista y sesión al cerrar la pausa.");
                return hash;
            }

            async Task Click(Control source)
            {
                Vector2 pos = GetViewport().GetFinalTransform() * source.GetGlobalRect().GetCenter();
                Input.ParseInputEvent(new InputEventMouseMotion { Position = pos, GlobalPosition = pos });
                Input.ParseInputEvent(new InputEventMouseButton { Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Left, Pressed = true });
                Input.ParseInputEvent(new InputEventMouseButton { Position = pos, GlobalPosition = pos, ButtonIndex = MouseButton.Left, Pressed = false });
                Input.FlushBufferedEvents();
                await Frames(3);
            }
            async Task Press(Key key)
            {
                Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
                Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
                Input.FlushBufferedEvents();
                await Frames(2);
            }
            async Task Frames(int n)
            {
                for (int i = 0; i < n; i++)
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            exitCode = 1;
        }
        SetProcess(false);
        foreach (var audio in GetChildren().OfType<AudioSystem>())
        foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>())
        {
            player.Stop();
            player.Stream = null;
        }
        ulong deadline = Time.GetTicksMsec() + 100;
        do await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        while (Time.GetTicksMsec() < deadline);
        tree.Quit(exitCode);

        static void Check(bool state, string description)
        {
            if (!state) throw new InvalidOperationException(description);
        }
    }
}
