using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.World;

namespace Ors.Game;

public partial class Menu
{
    private async void RunStockDelegatedArrival()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            string save = GameFlow.SavePath;
            if (File.Exists(save)) throw new InvalidOperationException("temporary fixture already has a save");
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var a = new FlightSimulator(system, DemoRocket.Build(), earth,
                new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
            a.Vessel.Name = "A";
            a.SetOrbit(100_000);

            var b = new FlightSimulator(system, DemoRocket.Build(), earth,
                new OrbitalState(0, Vec2d.FromAngle(1.4, earth.Radius + 170_000), Vec2d.Zero));
            b.Vessel.Name = "B";
            if (!Teleport.TryTeleportToOrbit(b, earth, 170_000, true, out _))
                throw new InvalidOperationException("cannot construct initial B orbit");
            b.Vessel.SetEngines(false);
            var fleet = new VesselFleet(system);
            fleet.Adopt(a);
            fleet.Adopt(b);
            fleet.SetActive(0);
            Directory.CreateDirectory(Path.GetDirectoryName(save)!);
            FleetSaveService.Save(fleet, save);
            GD.Print("P8STOCK SETUP Earth parking A/B in disposable save; simulator state is now immutable to test");

            await StockFrames(tree, 5);
            C22ClickMenuButton("menu.continue");
            for (int i = 0; i < 180 && tree.CurrentScene is not Main; i++)
                await StockFrames(tree, 1);
            if (tree.CurrentScene is not Main flight)
                throw new InvalidOperationException("Continue did not enter stock flight");
            await flight.PlayDelegatedArrival(tree);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"P8STOCK BLOCKED {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    internal async Task PlayDelegatedArrival(SceneTree tree)
    {
        static void SetKey(Key key, bool pressed)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        static void Tap(Key key)
        {
            SetKey(key, true);
            SetKey(key, false);
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        VesselFleet fleet = _fleet ?? throw new InvalidOperationException("Continue did not restore fleet");
        FlightSimulator a = fleet.Vessels.Single(x => x.Vessel.Name == "A");
        FlightSimulator b = fleet.Vessels.Single(x => x.Vessel.Name == "B");
        Need(ReferenceEquals(_sim, a), "Continue did not select A");
        Tap(KeyMap.KeyFor(KeyAction.Target));
        await Frames(2);
        Need(_hud.Target?.CodeName == "Moon" && _hud.Transfer is not null, "stock target button did not select the Moon");
        Tap(KeyMap.KeyFor(KeyAction.Transfer));
        Tap(Key.M); // Map closes so the stock delegation button is available.
        await Frames(5);

        var pilot = _hud.TransferPilot;
        Button button = _hud.GetNode<Button>("BackgroundTransferControl");
        Need(pilot is not null && button.IsVisibleInTree(), "stock transfer or delegate control unavailable");
        int clicks = 0;
        button.Pressed += () => clicks++;
        await MapUiClick(tree, button.GetGlobalRect().GetCenter());
        Need(clicks == 1 && (button.Text.Contains("Do not") || button.Text.Contains("No delegar")),
            "stock click did not arm delegation");
        GD.Print($"P8STOCK START phase={pilot!.Phase} target={pilot.Target.CodeName}");

        // Watch A's foreground pilot through departure. No test-owned warp,
        // rewrite, orbit injection, or timer jumps. Only stock key presses below.
        var wall = System.Diagnostics.Stopwatch.StartNew();
        while (pilot.Phase is not TransferPhase.Coast && !pilot.IsFinished && wall.Elapsed.TotalSeconds < 55)
            await Frames(1);
        Need(pilot.Phase == TransferPhase.Coast, $"foreground stock departure phase={pilot.Phase} t={a.Time:0}");

        Tap(KeyMap.KeyFor(KeyAction.TimeWarpReset));
        Tap(Key.C);
        await Frames(2);
        Need(ReferenceEquals(_sim, b) && HasDelegatedTransferFor(a) && !Piloting, "stock C failed to delegate A and give B manual control");

        SetKey(Key.A, true);
        await Frames(10);
        bool manualA = b.TurnAxis > 0 && ReferenceEquals(_sim, b);
        SetKey(Key.A, false);
        await Frames(3);
        SetKey(Key.D, true);
        await Frames(10);
        bool manualD = b.TurnAxis < 0 && ReferenceEquals(_sim, b);
        SetKey(Key.D, false);
        await Frames(3);
        Need(manualA && manualD && b.TurnAxis == 0 && Warp.Index == 0, "B did not respond to both native turn inputs and release at x1");
        GD.Print($"P8STOCK B manual=true release=true body={b.CurrentBody.CodeName}; A phase={pilot.Phase} body={a.CurrentBody.CodeName}");

        // Ordinary player-selected coast rate: no hidden nearest-event
        // thresholds or automatic adjustments. This tests the UI as shipped.
        int taps = 0;
        while (Warp.Speed < 1000 && taps++ < 15)
        {
            Tap(KeyMap.KeyFor(KeyAction.TimeWarpUp));
            await Frames(1);
        }
        Need(Warp.Speed >= 1000 && HasDelegatedTransferFor(a),
            $"stock coast rate not reached with delegation intact: x{Warp.Speed:0}; HUD={_hud.MessageText}");
        GD.Print($"P8STOCK RATE actual stock selection x{Warp.Speed:0} after {taps} taps");
        var lastPhase = pilot.Phase;
        var lastBody = a.CurrentBody;
        Label warning = _hud.GetNode<Label>("BackgroundTransferApproachWarning");
        int warnedReductions = 0;
        int suggestedIncreases = 0;
        int forecastReads = 0;
        bool forecastSeen = false;
        const int observationBudgetSeconds = 150;
        while (HasDelegatedTransferFor(a) && wall.Elapsed.TotalSeconds < observationBudgetSeconds)
        {
            await Frames(1);
            Need(ReferenceEquals(_sim, b), "lost B control before A finished");
            forecastReads = System.Math.Max(forecastReads, _forecastReads);
            forecastSeen |= _predictedEncounter.HasValue; // Diagnostic only; inputs read the visible label.
            if (warning.IsVisibleInTree() &&
                (warning.Text.Contains("reduce") || warning.Text.Contains("slow down")))
            {
                Need(Warp.Index > 0, "advance warning did not offer normal time control");
                double priorSpeed = Warp.Speed;
                int priorTier = Warp.Index;
                Tap(KeyMap.KeyFor(KeyAction.TimeWarpDown));
                // The native ladder includes x5 rails and x5 physics back-to-back.
                Need(Warp.Index < priorTier && HasDelegatedTransferFor(a),
                    $"normal time-down did not reduce tier {priorTier} at x{priorSpeed:0} with delegation intact");
                warnedReductions++;
                GD.Print($"P8STOCK WARNING normal input x{priorSpeed:0} → x{Warp.Speed:0}; focused={_sim.Vessel.Name}");
            }
            else if (warning.IsVisibleInTree() &&
                (warning.Text.Contains("puedes subir") || warning.Text.Contains("can speed up")))
            {
                int priorTier = Warp.Index;
                double priorSpeed = Warp.Speed;
                Tap(KeyMap.KeyFor(KeyAction.TimeWarpUp));
                Need(Warp.Index > priorTier && HasDelegatedTransferFor(a),
                    $"normal time-up did not advance tier {priorTier} at x{priorSpeed:0} with delegation intact");
                suggestedIncreases++;
                GD.Print($"P8STOCK WAIT CUE normal input x{priorSpeed:0} → x{Warp.Speed:0}; focused={_sim.Vessel.Name}");
            }
            if (pilot.Phase != lastPhase || a.CurrentBody != lastBody)
            {
                GD.Print($"P8STOCK PROGRESS phase={pilot.Phase} body={a.CurrentBody.CodeName} warp={Warp.Speed:0} t={a.Time:0}");
                lastPhase = pilot.Phase;
                lastBody = a.CurrentBody;
            }
        }

        string outcome = $"phase={pilot.Phase} body={a.CurrentBody.CodeName} closed={a.CurrentOrbit?.IsClosed == true} " +
                         $"A_t={a.Time:0} B_t={b.Time:0} focused={_sim.Vessel.Name} warp={Warp.Speed:0} HUD={_hud.MessageText}";
        var gameActionTime = pilot.WarpTargetTime;
        var pendingGameSeconds = gameActionTime.HasValue ? $"{gameActionTime.Value - a.Time:0.0}" : "none";
        GD.Print($"P8STOCK ARRIVAL warnings={warnedReductions} increases={suggestedIncreases} forecastReads={forecastReads} forecastSeen={forecastSeen} " +
            $"elapsedWallS={wall.Elapsed.TotalSeconds:0.0} budgetS={observationBudgetSeconds} " +
            $"waitGameS={pendingGameSeconds} needsRealTime={pilot.WantsRealtime} {outcome}");
        Need(warnedReductions > 0 && suggestedIncreases > 0 && !HasDelegatedTransferFor(a) && ReferenceEquals(_sim, b) && pilot.Phase == TransferPhase.Done &&
            a.CurrentBody.CodeName == "Moon" && a.CurrentOrbit?.IsClosed == true &&
            a.Mode != FlightMode.Destroyed && b.Mode != FlightMode.Destroyed, outcome);
        GD.Print("P8STOCK PASS natural-arrival while B remained selected after manual input");
    }
}
