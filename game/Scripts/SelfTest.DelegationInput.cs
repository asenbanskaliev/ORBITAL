using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async Task ClickDelegationControl(SceneTree tree, Vector2 center)
    {
        Vector2 input = tree.Root.GetFinalTransform() * center;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = input, GlobalPosition = input });
        Input.FlushBufferedEvents();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = pressed,
                ButtonMask = pressed ? MouseButtonMask.Left : 0,
                Position = input, GlobalPosition = input
            });
        }
        Input.FlushBufferedEvents();
        for (int i = 0; i < 3; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static async Task<bool> FleetDelegationInputGuards(SceneTree tree, Node root)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        CelestialBody moon = system.Require("Moon");
        const double height = 200_000.0;
        double radius = earth.Radius + height;
        var a = FleetSim(system, earth, "A", Vec2d.FromAngle(0.6, radius));
        var b = FleetSim(system, earth, "B", Vec2d.FromAngle(1.4, radius));
        if (!Teleport.TryTeleportToOrbit(a, earth, height, true, out _) ||
            !Teleport.TryTeleportToOrbit(b, earth, height + 5_000.0, true, out _))
            return false;

        var fleet = new VesselFleet(system);
        fleet.Adopt(a);
        fleet.Adopt(b);
        fleet.SetActive(0);
        var hud = new Hud { Sim = a, Vessel = a.Vessel, Fleet = fleet.Vessels };
        var layer = new CanvasLayer { Layer = 80 };
        var view = new WorldRenderer { Sim = a, Fleet = fleet.Vessels };
        var scene = new Main();
        root.AddChild(layer);
        layer.AddChild(hud);
        scene.InstallFlightScene(view, hud, fleet, a);

        static void SetKey(Key key, bool pressed)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        try
        {
            var plan = TransferPlanner.TryHohmann(a.CurrentOrbit!, moon.Orbit!, earth.Mass, a.Time);
            Main.ApplyTransferKey(Key.G, a, a.Vessel, moon, plan, out var transfer, out string notice);
            if (transfer is null) return false;
            scene.HandleTransferOutcome(transfer, notice);
            scene.InstallBackgroundTransferControls();
            var button = hud.GetNode<Button>("BackgroundTransferControl");
            int clicks = 0;
            button.Pressed += () => clicks++;
            for (int i = 0; i < 5; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (!button.IsVisibleInTree()) return false;
            await ClickDelegationControl(tree, button.GetGlobalRect().GetCenter());

            SetKey(Key.W, true);
            SetKey(Key.Left, true);
            bool established = Input.IsKeyPressed(Key.W) && Input.IsKeyPressed(Key.Left);
            scene.HandleFleetOutcome(Main.CycleFleetToNext(fleet, a), string.Empty);
            bool isolated = (button.Text.Contains("Cancelar:") || button.Text.Contains("Cancel:")) && scene.HasDelegatedTransferFor(a) && !scene.HasDelegatedTransferFor(b)
                && ReferenceEquals(hud.Sim, b);
            bool held = established && !scene.PilotKeyDown(Key.W) && !scene.PilotKeyDown(Key.Left);
            SetKey(Key.W, false);
            SetKey(Key.Left, false);
            bool neutral = !scene.PilotKeyDown(Key.W) && !scene.PilotKeyDown(Key.Left);
            SetKey(Key.W, true);
            SetKey(Key.Left, true);
            bool repressed = neutral && scene.PilotKeyDown(Key.W) && scene.PilotKeyDown(Key.Left);
            SetKey(Key.W, false);
            SetKey(Key.Left, false);

            var bPlan = TransferPlanner.TryHohmann(b.CurrentOrbit!, moon.Orbit!, earth.Mass, b.Time);
            double aTime = a.Time, bTime = b.Time;
            int warp = fleet.Warp.Index;
            bool blocked = bPlan is not null && scene.HandlePlayerWindowKey(Key.G, true, bPlan, out string reason)
                && (reason.Contains("delegated") || reason.Contains("delegado"))
                && a.Time == aTime && b.Time == bTime && fleet.Warp.Index == warp && scene.HasDelegatedTransferFor(a);

            scene.TickBackgroundTransfer(1.0 / 60.0);
            await ClickDelegationControl(tree, button.GetGlobalRect().GetCenter());
            bool cancelled = clicks == 2 && !scene.HasDelegatedTransferFor(a);
            GD.Print($"FLEETTEST P8 input: held={held} repressed={repressed} jumpBlocked={blocked} clicks={clicks} isolated={isolated} cancel={cancelled}");
            return held && repressed && blocked && isolated && cancelled;
        }
        finally
        {
            SetKey(Key.W, false);
            SetKey(Key.Left, false);
            scene.Free();
            view.Free();
            layer.QueueFree();
        }
    }
}
