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
