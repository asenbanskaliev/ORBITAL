using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private MissionMouseDriver? _missionMouse;

    internal static async void StartMissionMouseRoundTrip()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return;
        Main? scene = null;
        var priorSync = DisplayServer.WindowGetVsyncMode();
        int priorFrameLimit = Engine.MaxFps;
        try
        {
            C22RequireFlight(DisplayServer.GetName() != "headless", "Hace falta una ventana de vuelo real.");
            string folder = OS.GetEnvironment("ORS_MISSION_MOUSE_OUT");
            C22RequireFlight(Directory.Exists(folder), "Hace falta una carpeta de evidencias.");
            bool english = OS.GetEnvironment("ORS_MISSION_MOUSE_ENGLISH") == "1";
            var size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            Localization.SetLanguage(english ? Language.English : Language.Spanish);
            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            tree.Root.GrabFocus();
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
            await C22Wait(tree, 15);
            scene = tree.CurrentScene as Main ?? throw new InvalidOperationException("No se abrió el vuelo normal.");
            scene._missionMouse = new MissionMouseDriver(scene, tree, size, folder);
            await scene.RunMissionAudit(tree);
            tree.Quit(0);
        }
        catch (Exception ex)
        {
            GD.Print($"MISIONRATON FALLO: {ex}");
            tree.Quit(1);
        }
        finally
        {
            scene?._missionMouse?.ReleaseGesture();
            DisplayServer.WindowSetVsyncMode(priorSync);
            Engine.MaxFps = priorFrameLimit;
        }
    }

    private void C22MissionPress(Key key, bool pressed)
    {
        if (_missionMouse is { } mouse)
            mouse.SetDemand(key, pressed);
        else
            C22Press(key, pressed);
    }

    private Task C22MissionWait(SceneTree tree, int frames)
        => _missionMouse is { } mouse ? mouse.Wait(frames) : C22Wait(tree, frames);

    private Task C22MissionHold(SceneTree tree, Key key, int frames)
        => _missionMouse is { } mouse ? mouse.Hold(key, frames) : C22Hold(this, tree, key, frames);

    private Task C22MissionTap(SceneTree tree, Key key)
    {
        if (_missionMouse is { } mouse)
            return mouse.Tap(key);
        C22TapFlightKey(key);
        return Task.CompletedTask;
    }

    private sealed class MissionMouseDriver
    {
        private readonly Main _scene;
        private readonly SceneTree _tree;
        private readonly Vector2I _size;
        private readonly string _folder;
        private readonly MissionMouseKeyWitness _witness;
        private readonly Dictionary<string, int> _uses = new(StringComparer.Ordinal);
        private Key? _turnDemand, _powerDemand, _heldKey;
        private Vector2? _heldAt;
        private bool _turnSlot = true;
        private bool _gestureDebug;
        internal MissionMouseDriver(Main scene, SceneTree tree, Vector2I size, string folder)
        {
            _scene = scene;
            _tree = tree;
            _size = size;
            _folder = folder;
            _witness = new MissionMouseKeyWitness();
            _tree.Root.AddChild(_witness);
            GD.Print($"MISIONRATON INICIO {size.X}x{size.Y} telemetria=solo-lectura plano=preparado");
        }

        internal void SetDemand(Key key, bool on)
        {
            ref Key? demand = ref (key is Key.A or Key.D ? ref _turnDemand : ref _powerDemand);
            if (key is not (Key.A or Key.D or Key.W or Key.S))
                throw new InvalidOperationException($"Eje desconocido en el banco de ratón: {key}");
            if (on)
                demand = key;
            else if (demand == key)
                demand = null;
        }

        internal async Task Wait(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                await ApplyDemand();
                await C22Wait(_tree, 1);
            }
        }

        internal async Task Hold(Key key, int frames)
        {
            SetDemand(key, true);
            try { await Wait(frames); }
            finally { SetDemand(key, false); }
            await Wait(1);
        }

        internal async Task MatchPower(double target)
        {
            await View(true);
            await OpenPilot();
            for (int i = 0; i < 90; i++)
            {
                double error = target - _scene._throttle;
                if (Math.Abs(error) <= .018)
                {
                    GD.Print(FormattableString.Invariant($"MISIONRATON POTENCIA actual={_scene._throttle:F3} solicitada={target:F3}"));
                    return;
                }
                await Hold(error > 0 ? Key.W : Key.S, 1);
            }
            throw Unavailable("MapPilotMore/MapPilotLess", "los botones no alcanzaron la potencia solicitada");
        }

        private async Task ApplyDemand()
        {
            // En rieles no se dispara al teclado ni a la puerta interna. Se
            // libera el gesto y se espera a una solicitud admisible en vuelo.
            if (!_scene.Warp.IsPhysicsMode || _scene._sim.Mode != FlightMode.Physics || _scene.Piloting)
            {
                ReleaseGesture();
                return;
            }
            Key? desired = _turnDemand ?? _powerDemand;
            if (_turnDemand is not null && _powerDemand is not null)
            {
                desired = _turnSlot ? _turnDemand : _powerDemand;
                _turnSlot = !_turnSlot;
            }
            if (desired == _heldKey)
                return;
            ReleaseGesture();
            if (desired is not Key key)
                return;
            await View(true);
            await OpenPilot();
            string name = key switch
            {
                Key.A => "MapPilotLeft",
                Key.D => "MapPilotRight",
                Key.W => "MapPilotMore",
                Key.S => "MapPilotLess",
                _ => throw new InvalidOperationException(),
            };
            var b = ButtonNamed(name);
            if (!Actionable(b))
                throw Unavailable(name, "no se puede mantener pulsado el mando");
            Vector2 point = PointerAt(b);
            Send(point, true);
            _heldAt = point;
            _heldKey = key;
            Count(name);
        }

        internal void ReleaseGesture()
        {
            if (_heldAt is Vector2 point)
                Send(point, false);
            _heldAt = null;
            _heldKey = null;
        }

        internal async Task View(bool map)
        {
            if (_scene._renderer.MapMode == map && !_scene._renderer.SystemView)
                return;
            ReleaseGesture();
            await Click(map ? "FlightOpenMap" : "MapClose");
            if (_scene._renderer.MapMode != map || _scene._renderer.SystemView)
                throw Unavailable(map ? "FlightOpenMap" : "MapClose", "el clic no cambió a la vista esperada");
        }

        private async Task OpenPilot()
        {
            var left = ButtonNamed("MapPilotLeft");
            if (!left.IsVisibleInTree())
                await Click("MapPilotFold");
            if (!left.IsVisibleInTree())
                throw Unavailable("MapPilotFold", "el panel no muestra el giro");
        }

        private async Task Stage(bool lift)
        {
            await View(false);
            string actionName = lift ? "FlightLiftoff" : "FlightSeparateStage";
            if (!ButtonNamed(actionName).IsVisibleInTree())
                await Click("FlightStagingMenu");
            var before = _scene._sim.Vessel.ActiveStageIndex;
            if (lift && _uses.GetValueOrDefault("FlightLiftoff") == 0)
                await Capture("01-plataforma");
            await Click(actionName);
            bool happened = lift ? _scene._sim.Mode == FlightMode.Physics
                : _scene._sim.Vessel.ActiveStageIndex == before + 1;
            if (!happened)
                throw Unavailable(actionName, "el clic no produjo la transición esperada");
            if (ButtonNamed("FlightStagingMenu").IsVisibleInTree()
                && _scene._hud.FindChild("FlightStaging", true, false) is Control tray
                && tray.IsVisibleInTree())
                await Click("FlightStagingMenu");
        }

        internal async Task Tap(Key action)
        {
            ReleaseGesture();
            switch (action)
            {
                case Key.Enter:
                    await Stage(lift: true);
                    break;
                case Key.Space:
                    await Stage(lift: false);
                    break;
                case Key.M:
                    await View(!_scene._renderer.MapMode);
                    break;
                case Key.P:
                    await View(false);
                    await Click("FlightAscentAssist");
                    if (!_scene.Piloting)
                        throw Unavailable("FlightAscentAssist", "el asistente no tomó el mando");
                    break;
                case Key.Tab:
                    await View(true);
                    if (!ButtonNamed("MapNextTarget").IsVisibleInTree())
                        await Click("MapOptions");
                    await Click("MapNextTarget");
                    break;
                case Key.G:
                    await View(true);
                    if (!ButtonNamed("MapWindowAssist").IsVisibleInTree())
                    {
                        if (Actionable(ButtonNamed("MapWindowMarker")))
                            await Click("MapWindowMarker");
                        else
                        {
                            if (!ButtonNamed("MapWindowAccess").IsVisibleInTree())
                                await Click("MapOptions");
                            await Click("MapWindowAccess");
                        }
                    }
                    await Click("MapWindowAssist");
                    if (_scene._transferPilot is null)
                        throw Unavailable("MapWindowAssist", "el asistente de transferencia no tomó el mando");
                    break;
                case Key.T:
                    await View(true);
                    var step = ButtonNamed("MapWarpIncrease");
                    if (Actionable(step))
                        await Click("MapWarpIncrease");
                    else if (!_gestureDebug)
                    {
                        _gestureDebug = true;
                        GD.Print($"MISIONRATON LÍMITE RELOJ cuerpo={_scene._sim.CurrentBody.CodeName} motivo={step.TooltipText}");
                    }
                    break;
                case Key.R:
                    await View(true);
                    await Click("MapRealTime");
                    if (_scene.Warp.Index != 0)
                        throw Unavailable("MapRealTime", "el reloj no regresó a ×1");
                    break;
                case Key.F:
                    await View(false);
                    await Click("FlightParachutes");
                    break;
                default:
                    throw new InvalidOperationException($"No hay traducción a un mando visible para {action}.");
            }
        }

        internal async Task Capture(string label)
        {
            C22RequireFlight(RenderingServer.RenderLoopEnabled, "No se puede capturar con el dibujado desactivado.");
            await _scene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image image = _tree.Root.GetTexture().GetImage();
            if (image.IsEmpty() || image.GetSize() != _size || _tree.Root.Size != _size
                || image.SavePng(Path.Combine(_folder, label + ".png")) != Error.Ok)
                throw new InvalidOperationException($"Falta evidencia de ventana real {_size}: {label}.");
        }

        private Button ButtonNamed(string name)
            => _scene.FindChild(name, true, false) as Button ?? throw Unavailable(name, "no existe un botón");

        private bool Actionable(Button button)
        {
            var view = _tree.Root.GetVisibleRect();
            Rect2 rect = button.GetGlobalRect();
            return button.IsVisibleInTree() && !button.Disabled && rect.Size.X > 0 && rect.Size.Y > 0 && view.Encloses(rect);
        }

        private Vector2 PointerAt(Button button)
        {
            Vector2 point = _tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
            Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
            Input.FlushBufferedEvents();
            return point;
        }

        private static void Send(Vector2 point, bool pressed)
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point,
            });
            Input.FlushBufferedEvents();
        }

        private async Task Click(string name)
        {
            Button button = ButtonNamed(name);
            for (int i = 0; i < 12 && !Actionable(button); i++)
                await C22Wait(_tree, 1);
            if (!Actionable(button))
                throw Unavailable(name, $"visible={button.IsVisibleInTree()} disabled={button.Disabled} motivo={button.TooltipText}");
            if (!RenderingServer.RenderLoopEnabled)
                throw Unavailable(name, "el fotograma del mando no se está dibujando");
            Vector2 point = PointerAt(button);
            Send(point, true);
            Send(point, false);
            Count(name);
            await C22Wait(_tree, 2);
        }

        private void Count(string name)
        {
            int prior = _uses.GetValueOrDefault(name);
            _uses[name] = prior + 1;
            if (prior == 0)
                GD.Print($"MISIONRATON MANDO {name} cuerpo={_scene._sim.CurrentBody.CodeName}");
        }

        private InvalidOperationException Unavailable(string name, string why)
            => new($"Primer mando no accionable: {name}; {why}; cuerpo={_scene._sim.CurrentBody.CodeName}; "
                + $"modo={_scene._sim.Mode}; etapa={_scene._vessel.ActiveStageIndex}; mapa={_scene._renderer.MapMode}.");

        internal void AssertRoute()
        {
            ReleaseGesture();
            string[] mandatory = { "FlightLiftoff", "FlightSeparateStage", "FlightOpenMap", "MapClose",
                "MapPilotLeft", "MapPilotRight", "MapPilotMore", "MapPilotLess", "MapRealTime", "MapWarpIncrease",
                "FlightAscentAssist", "MapNextTarget", "MapWindowAssist", "FlightParachutes" };
            string[] missing = mandatory.Where(n => _uses.GetValueOrDefault(n) == 0).ToArray();
            C22RequireFlight(missing.Length == 0 && _uses.GetValueOrDefault("FlightLiftoff") == 2
                && _uses.GetValueOrDefault("FlightSeparateStage") == 2 && _witness.KeyEvents == 0
                && !File.Exists(GameFlow.SavePath),
                $"Faltan mandos reales o hubo teclado/guardado: {string.Join(", ", missing)}; teclas={_witness.KeyEvents}");
            string counts = string.Join(" ", _uses.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}"));
            GD.Print($"MISIONRATON INPUT OK {counts} teclas=0");
        }
    }
}

// No sintetiza entradas de teclado; solo detecta si llegó alguno al escenario QA.
public partial class MissionMouseKeyWitness : Node
{
    internal int KeyEvents { get; private set; }
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey)
            KeyEvents++;
    }
}
