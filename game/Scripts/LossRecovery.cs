using Godot;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo presenta acciones. Main decide disponibilidad y aplica las mismas
// rutas que usan las teclas y el menú de pausa.
internal sealed partial class LossRecovery : CanvasLayer
{
    private CenterContainer _root = null!;
    private Label _title = null!;
    private Label _restartReason = null!;
    private Label _loadReason = null!;
    private Label _leave = null!;
    private Label _feedback = null!;
    internal Button RestartButton { get; private set; } = null!;
    internal Button LoadButton { get; private set; } = null!;
    internal Button EditorButton { get; private set; } = null!;
    internal string Feedback => _feedback.Text;
    internal bool IsShowing => _root.Visible;
    internal string RestartReason => _restartReason.Text;
    internal string LoadReason => _loadReason.Text;

    public override void _Ready()
    {
        Layer = 2;
        _root = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(460, 0) };
        _root.AddChild(panel);
        var margin = new MarginContainer();
        foreach (string edge in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + edge, 12);
        panel.AddChild(margin);
        var rows = new VBoxContainer();
        margin.AddChild(rows);
        _title = AddLabel(rows, 24);
        RestartButton = AddButton(rows);
        _restartReason = AddLabel(rows, 15);
        LoadButton = AddButton(rows);
        _loadReason = AddLabel(rows, 15);
        _feedback = AddLabel(rows, 15);
        EditorButton = AddButton(rows);
        _leave = AddLabel(rows, 15);
    }

    internal void UpdateChoices(string? restartReason, bool fileAvailable)
    {
        _title.Text = Localization.Get("loss.title");
        RestartButton.Text = string.Format(Localization.Get("loss.restart"), KeyMap.Label(KeyAction.Revert));
        RestartButton.Disabled = restartReason is not null;
        _restartReason.Text = restartReason is null ? "" : Localization.Get(restartReason);
        _restartReason.Visible = restartReason is not null;
        LoadButton.Text = string.Format(Localization.Get("loss.load"), KeyMap.Label(KeyAction.Load));
        LoadButton.Disabled = !fileAvailable;
        _loadReason.Text = fileAvailable ? "" : Localization.Get("loss.load.absent");
        _loadReason.Visible = !fileAvailable;
        EditorButton.Text = Localization.Get("pause.editor");
        _leave.Text = Localization.Get("loss.leave");
        _root.Show();
    }

    internal void HideChoices(bool clearFeedback)
    {
        _root.Hide();
        if (clearFeedback)
            SetFeedback("");
    }

    internal void SetFeedback(string message)
    {
        _feedback.Text = message;
        _feedback.Visible = message.Length > 0;
    }

    private static Label AddLabel(VBoxContainer rows, int size)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        rows.AddChild(label);
        return label;
    }

    private static Button AddButton(VBoxContainer rows)
    {
        var button = new Button { CustomMinimumSize = new Vector2(0, 40) };
        rows.AddChild(button);
        return button;
    }
}

public partial class Main
{
    private LossRecovery? _lossRecovery;
    private bool _launchRevertWasGenuine;
    private double _lossFileProbeCountdown;

    private void InstallLossRecovery()
    {
        _lossRecovery = new LossRecovery();
        AddChild(_lossRecovery);
        _lossRecovery.RestartButton.Pressed += RequestLaunchRevert;
        _lossRecovery.LoadButton.Pressed += LoadGame;
        _lossRecovery.EditorButton.Pressed += OpenEditorFromFlight;
    }

    private void OpenEditorFromFlight() => GetTree().ChangeSceneToFile("res://Scenes/Editor.tscn");

    private string? LaunchRevertUnavailable()
    {
        if (_fleet is { Vessels.Count: > 1 })
            return "loss.restart.fleet";
        if (!ReferenceEquals(_launchRevertOwner, _sim) || !_revert.CanRevertToLaunch
            || (_sim.Mode == FlightMode.Destroyed && !_launchRevertWasGenuine))
            return "loss.restart.noLaunch";
        return null;
    }

    private void RequestLaunchRevert()
    {
        string? reason = LaunchRevertUnavailable();
        if (reason == "loss.restart.fleet")
        {
            _hud.ShowMessage("No se puede revertir. La foto de F4 no incluye toda la flota.");
            return;
        }
        if (reason is not null)
        {
            ApplyRevertedFlight(null);
            return;
        }
        if (ApplyRevertKey(_revert, KeyMap.KeyFor(KeyAction.Revert), _system, out FlightSimulator? restored))
            ApplyRevertedFlight(restored);
        UpdateLossRecovery(0);
    }

    private void UpdateLossRecovery(double delta)
    {
        if (_lossRecovery is null)
            return;

        bool destroyed = _sim.Mode == FlightMode.Destroyed;
        if (!destroyed || _paused)
        {
            if (_lossRecovery.IsShowing || !destroyed && _lossRecovery.Feedback.Length > 0)
                _lossRecovery.HideChoices(clearFeedback: !destroyed);
            _lossFileProbeCountdown = 0;
            return;
        }

        _lossFileProbeCountdown -= delta;
        if (_lossFileProbeCountdown <= 0 || !_lossRecovery.IsShowing)
        {
            _lossRecovery.UpdateChoices(LaunchRevertUnavailable(), System.IO.File.Exists(GameFlow.SavePath));
            _lossFileProbeCountdown = 0.3;
        }
    }

    private void ShowLossLoadFeedback(string message)
    {
        if (_sim.Mode == FlightMode.Destroyed)
        {
            _lossRecovery?.SetFeedback(message);
            _lossFileProbeCountdown = 0;
        }
        UpdateLossRecovery(0);
    }
}
