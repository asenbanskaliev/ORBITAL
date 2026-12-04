using Godot;
using System;

namespace Ors.Game;

// Capas ligeras sobre la textura ya resuelta. No actualizan el SubViewport.
public partial class MapBrowser
{
    internal const double OrbitalMotionUpdatesPerSecond = 15.0;
    private Button? _orbitalMotionButton;
    private Shader? _orbitalMotionShader;
    private ShaderMaterial? _orbitalMotionMaterial;
    private PortraitEntry? _orbitalMotionSource;
    private bool _orbitalMotionPlaying;
    private bool _orbitalMotionUnavailable;
    private double _orbitalMotionSeconds;
    private double _orbitalMotionPending;
    private int _orbitalMotionUpdates;

    internal Button? OrbitalMotionButton => _orbitalMotionButton;
    internal bool OrbitalMotionPlaying => _orbitalMotionPlaying;
    internal int OrbitalMotionUpdates => _orbitalMotionUpdates;
    internal double OrbitalMotionSeconds => _orbitalMotionSeconds;

    private void InstallOrbitalMotion(VBoxContainer card)
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EXPERIMENTAL_ORBITAL_PORTRAIT_MOTION") != "1")
            return;
        _orbitalMotionButton = ButtonFor(ToggleOrbitalMotion);
        _orbitalMotionButton.Name = "OrbitalPortraitMotionToggle";
        _orbitalMotionButton.CustomMinimumSize = new Vector2(0, 30);
        card.AddChild(_orbitalMotionButton);
        RefreshOrbitalMotionState();
    }

    private void ToggleOrbitalMotion()
    {
        var state = ReadState();
        if (!state.Allowed || !state.MapOpen || !CatalogOpen || GetTree().Paused
            || _orbitalPortraitDisplayed is not { Ready: true } entry
            || _orbitalPortraitCard is not { Visible: true } || _orbitalPortraitImage is null)
            return;

        if (_orbitalMotionPlaying)
        {
            _orbitalMotionPlaying = false;
            RefreshOrbitalMotionState();
            return;
        }

        if (!ReferenceEquals(_orbitalMotionSource, entry))
        {
            _orbitalMotionShader ??= GD.Load<Shader>("res://Shaders/qa_orbital_portrait_motion.gdshader");
            if (_orbitalMotionShader is null)
            {
                _orbitalMotionUnavailable = true;
                RefreshOrbitalMotionState();
                return;
            }
            _orbitalMotionMaterial = new ShaderMaterial { Shader = _orbitalMotionShader };
            _orbitalMotionMaterial.SetShaderParameter("lunar", _inspected?.CodeName == "Moon");
            _orbitalMotionMaterial.SetShaderParameter("ui_seconds", 0f);
            _orbitalPortraitImage.Material = _orbitalMotionMaterial;
            _orbitalMotionSource = entry;
            _orbitalMotionSeconds = _orbitalMotionPending = 0;
        }
        _orbitalMotionPlaying = true;
        RefreshOrbitalMotionState();
    }

    private void AdvanceOrbitalMotion(double delta)
    {
        if (_orbitalMotionButton is null) return;
        RefreshOrbitalMotionState();
        if (_orbitalPortraitImage is null || _orbitalPortraitCard is not { Visible: true }
            || !ReferenceEquals(_orbitalMotionSource, _orbitalPortraitDisplayed) || _orbitalPortraitDisplayed is not { Ready: true })
        {
            if (_orbitalMotionSource is not null) ResetOrbitalMotion();
            return;
        }
        if (!_orbitalMotionPlaying || _orbitalMotionMaterial is null || GetTree().Paused)
            return;
        _orbitalMotionPending += Math.Clamp(delta, 0, 0.2);
        if (_orbitalMotionPending + 1e-8 < 1 / OrbitalMotionUpdatesPerSecond) return;

        // Un envío a lo sumo por cuadro; sin ráfagas después de una pausa.
        _orbitalMotionSeconds += _orbitalMotionPending;
        _orbitalMotionPending = 0;
        _orbitalMotionMaterial.SetShaderParameter("ui_seconds", (float)_orbitalMotionSeconds);
        _orbitalMotionUpdates++;
    }

    private void RefreshOrbitalMotionState()
    {
        if (_orbitalMotionButton is null) return;
        _orbitalMotionButton.Visible = _orbitalPortraitDisplayed is { Ready: true } && _orbitalPortraitImage is { Visible: true };
        _orbitalMotionButton.Disabled = _orbitalMotionUnavailable;
        SetPortraitText(_orbitalMotionButton, _orbitalMotionPlaying
            ? LunarPracticeGuide.Text("Pausar animación", "Pause animation")
            : LunarPracticeGuide.Text("Animar vista", "Animate preview"));
    }

    private void ResetOrbitalMotion()
    {
        _orbitalMotionPlaying = false;
        _orbitalMotionSource = null;
        _orbitalMotionMaterial = null;
        _orbitalMotionSeconds = _orbitalMotionPending = 0;
        if (_orbitalPortraitImage is not null) _orbitalPortraitImage.Material = null;
        RefreshOrbitalMotionState();
    }
}
