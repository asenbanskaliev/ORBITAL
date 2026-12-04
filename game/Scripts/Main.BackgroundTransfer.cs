using System.Collections.Generic;
using System.Linq;
using Ors.Core.Orbital;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Main
{
    // One opt-in transient job. Never resolve a simulator by index or name.
    private sealed record BackgroundTransfer(FlightSimulator Owner, TransferAutopilot Pilot, int Parts);
    private BackgroundTransfer? _backgroundTransfer;
    private bool _delegateCurrentTransfer;
    private Button? _backgroundTransferButton;
    private Label? _backgroundTransferWarning;
    private BackgroundTransfer? _warningJob;
    private double _forecastTakenAt = double.NegativeInfinity;
    private int _forecastReads;
    private double? _predictedEncounter;
    private readonly HashSet<Key> _heldAtHandoff = new();
    private static readonly Key[] HandoffKeys =
        { Key.W, Key.S, Key.A, Key.D, Key.Up, Key.Down, Key.Left, Key.Right };

    private void RememberHeldKeysAtHandoff()
    {
        _heldAtHandoff.Clear();
        foreach (Key key in HandoffKeys)
            if (Input.IsKeyPressed(key)) _heldAtHandoff.Add(key);
    }

    internal bool PilotKeyDown(Key key)
    {
        bool held = Input.IsKeyPressed(key);
        if (!held) _heldAtHandoff.Remove(key);
        return held && !_heldAtHandoff.Contains(key);
    }

    internal bool HandlePlayerWindowKey(Key key, bool shifted, TransferPlan? plan, out string message)
    {
        if (shifted && KeyMap.ActionFor(key) == KeyAction.Transfer &&
            _backgroundTransfer is { } job && !ReferenceEquals(job.Owner, _sim))
        {
            message = DelegationText("Salto no disponible mientras otra nave tiene un vuelo delegado.",
                "Window jump unavailable while another vessel has a delegated flight.");
            return true;
        }

        return ApplyWindowKey(key, shifted, _sim, plan, out _, out message);
    }

    private static string DelegationText(string es, string en)
        => Localization.Current == Language.Spanish ? es : en;

    internal void InstallBackgroundTransferControls()
    {
        var button = new Button
        {
            Name = "BackgroundTransferControl", AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetLeft = -200, OffsetRight = 200, OffsetTop = 42, OffsetBottom = 76,
            FocusMode = Control.FocusModeEnum.None, Visible = false
        };
        _hud.AddChild(button);
        _backgroundTransferButton = button;
        var warning = new Label
        {
            Name = "BackgroundTransferApproachWarning", AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetLeft = -200, OffsetRight = 200, OffsetTop = 78, OffsetBottom = 102,
            HorizontalAlignment = HorizontalAlignment.Center, Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        warning.AddThemeColorOverride("font_color", new Color(1f, 0.93f, 0.66f));
        warning.AddThemeColorOverride("font_outline_color", Colors.Black);
        warning.AddThemeConstantOverride("outline_size", 5);
        _hud.AddChild(warning);
        _backgroundTransferWarning = warning;
        button.Pressed += () =>
        {
            if (!_paused && !_renderer.MapMode && !_renderer.SystemView)
                ToggleTransferDelegation();
        };
        UpdateBackgroundTransferControls();
    }

    private void UpdateBackgroundTransferControls()
    {
        if (_backgroundTransferButton is not Button button) return;
        BackgroundTransfer? job = _backgroundTransfer;
        button.Visible = !_paused && !_renderer.MapMode && !_renderer.SystemView &&
            (job is not null || _transferPilot is { IsFinished: false } && (_fleet?.Vessels.Count ?? 0) > 1);
        button.Text = job is not null
            ? DelegationText($"Cancelar: {job.Owner.Vessel.Name} → {job.Pilot.Target.DisplayName}",
                $"Cancel: {job.Owner.Vessel.Name} → {job.Pilot.Target.DisplayName}")
            : _delegateCurrentTransfer ? DelegationText("No delegar al cambiar de nave", "Do not delegate on switch") :
                DelegationText("Delegar al cambiar de nave", "Delegate on vessel switch");
        button.TooltipText = DelegationText("No cambia el ritmo del juego ni se reanuda al cargar.",
            "Does not change game speed or resume on load.");
        UpdateBackgroundTransferWarning(job, button.Visible);
    }

    private void UpdateBackgroundTransferWarning(BackgroundTransfer? job, bool controlsVisible)
    {
        if (_backgroundTransferWarning is not Label warning) return;
        warning.Visible = false;
        if (!ReferenceEquals(_warningJob, job))
        {
            _warningJob = job;
            _forecastTakenAt = double.NegativeInfinity;
            _forecastReads = 0;
            _predictedEncounter = null;
        }
        if (!controlsVisible || job is null || _fleet is null) return;

        var warp = _fleet.Warp;
        var owner = job.Owner;
        if (job.Pilot.Phase is TransferPhase.Targeting or TransferPhase.Capture &&
            job.Pilot.WarpTargetTime is double nextAction)
        {
            // The pilot is waiting, not commanding real-time controls. Use the
            // existing native clock ladder and make only a player-facing cue.
            // Separate the two thresholds so the cue cannot bounce at one tier.
            double remaining = nextAction - owner.Time;
            if (warp.Index > 0 && remaining <= System.Math.Max(7.0, 2.0 * warp.Speed))
                warning.Text = DelegationText("Captura cerca: reduce el ritmo de tiempo.",
                    "Capture near: slow down game time.");
            else if (warp.Index < warp.MaxIndex &&
                remaining > System.Math.Max(45.0, 6.0 * warp.SpeedAt(warp.Index + 1)))
                warning.Text = DelegationText("En espera: puedes subir un escalón de tiempo.",
                    "Waiting: you can speed up one game-time tier.");
            else
                warning.Text = DelegationText("En espera de captura; conserva el ritmo.",
                    "Waiting for capture; keep this game-time tier.");
            warning.Visible = true;
            return;
        }

        if (job.Pilot.Phase != TransferPhase.Coast || owner.CurrentBody == job.Pilot.Target) return;
        if (owner.Time - _forecastTakenAt >= 600.0)
        {
            // Same prediction as the map, refreshed on a bounded game-time
            // cadence because an encounter may be outside the first horizon.
            // Readout only: no clock or command changes.
            var state = new OrbitalState(owner.Time, owner.RigidBody.Position, owner.RigidBody.Velocity);
            var first = TrajectoryPredictor.Predict(owner.World, owner.CurrentBody, state, maxSegments: 1).FirstOrDefault();
            _predictedEncounter = first is not null && ReferenceEquals(first.NextBody, job.Pilot.Target)
                ? first.EndTime : null;
            _forecastTakenAt = owner.Time;
            _forecastReads++;
        }

        // Give each normal decrement a visible lead at the selected rate.
        // At x1 the player needs no further warning.
        if (_predictedEncounter is not double encounter || _fleet.Warp.Index == 0 ||
            encounter - job.Owner.Time > 2.0 * _fleet.Warp.Speed) return;
        warning.Text = DelegationText("Encuentro cerca: reduce el ritmo de tiempo.",
            "Encounter near: slow down game time.");
        warning.Visible = true;
    }

    internal void ToggleTransferDelegation()
    {
        if (_backgroundTransfer is { } job)
        {
            CancelBackgroundTransfer();
            _hud.ShowMessage($"Vuelo delegado cancelado: {job.Owner.Vessel.Name}.");
            return;
        }

        if (_transferPilot is not { IsFinished: false } || (_fleet?.Vessels.Count ?? 0) < 2) return;
        _delegateCurrentTransfer = !_delegateCurrentTransfer;
        UpdateBackgroundTransferControls();
    }

    private void DelegateTransferOnSwitch(FlightSimulator next)
    {
        if (ReferenceEquals(next, _sim) || !_delegateCurrentTransfer || _backgroundTransfer is not null ||
            _transferPilot is not { IsFinished: false } pilot) return;
        _backgroundTransfer = new BackgroundTransfer(_sim, pilot, _sim.Vessel.Parts.Count);
    }

    private void ResumeDelegatedTransferIfActive()
    {
        if (_backgroundTransfer is not { } job || !ReferenceEquals(job.Owner, _sim)) return;
        _backgroundTransfer = null;
        _transferPilot = job.Pilot;
        _hud.TransferPilot = job.Pilot;
        _delegateCurrentTransfer = true;
    }

    internal void TickBackgroundTransfer(double delta)
    {
        if (_backgroundTransfer is not { } job || delta <= 0) return;
        FlightSimulator owner = job.Owner;
        if (_fleet is null || !_fleet.Vessels.Any(v => ReferenceEquals(v, owner)) ||
            ReferenceEquals(_sim, owner) || owner.Mode is FlightMode.Destroyed or FlightMode.Landed or FlightMode.Splashed ||
            owner.Vessel.Parts.Count != job.Parts)
        {
            CancelBackgroundTransfer();
            _hud.ShowMessage($"Vuelo delegado detenido: {owner.Vessel.Name} ya no puede continuarlo.");
            return;
        }

        // Do not change the shared clock, especially when B is being played.
        // Check before and after Update: it can transition from coasting to a powered phase.
        bool unsafeRate = _fleet.Warp.Index > job.Pilot.SuggestedWarpIndex(owner, delta);
        if (!unsafeRate)
        {
            owner.Drive = 0.0;
            owner.TranslationAxis = Ors.Core.Numerics.Vec2d.Zero;
            job.Pilot.Update(owner);
            unsafeRate = !job.Pilot.IsFinished && _fleet.Warp.Index > job.Pilot.SuggestedWarpIndex(owner, delta);
        }

        if (!unsafeRate && !job.Pilot.IsFinished) return;
        CancelBackgroundTransfer();
        string status = unsafeRate ? "detenido por el ritmo de tiempo" :
            job.Pilot.Phase == TransferPhase.Done ? $"en órbita de {job.Pilot.Target.DisplayName}" : "abortado";
        _hud.ShowMessage($"{owner.Vessel.Name}: vuelo delegado {status}.");
    }

    internal bool HasDelegatedTransferFor(FlightSimulator owner)
        => ReferenceEquals(_backgroundTransfer?.Owner, owner);

    private void CancelBackgroundTransferFor(FlightSimulator owner)
    {
        if (ReferenceEquals(_backgroundTransfer?.Owner, owner)) CancelBackgroundTransfer();
    }

    private void CancelBackgroundTransfer()
    {
        if (_backgroundTransfer is not { } job) return;
        ReleaseManualControl(job.Owner);
        _backgroundTransfer = null;
        UpdateBackgroundTransferControls();
    }
}
