using Godot;
using Ors.Core.Crew;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private bool CanUsePracticeManual => LunarPracticeGuide.Enabled && CanUseMapBrowser
        && !_renderer.MapMode && !_renderer.SystemView && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_hud.LogOpen && !Piloting && CrewRoster.Of(_vessel).Outside is null
        && _sim.Mode is FlightMode.Landed or FlightMode.Physics;

    private void PollManualTurnAndThrust(double delta)
    {
        // El ratón aporta una orden a los mismos cuatro mandos que las teclas.
        // Soltar mantiene el ajuste de empuje, pero nunca deja un giro latente.
        var pointer = _mapBrowser?.ManualControls.ReadHeld();
        if (Input.IsKeyPressed(Key.W) || pointer == PracticeManualCommand.More)
            _throttle = System.Math.Min(1.0, _throttle + delta * 0.8);
        if (Input.IsKeyPressed(Key.S) || pointer == PracticeManualCommand.Less)
            _throttle = System.Math.Max(0.0, _throttle - delta * 0.8);

        _turn = 0;
        double strength = _mapBrowser?.ManualControls.PointerTurnStrength ?? 1;
        if (Input.IsKeyPressed(Key.A))
            _turn += 1;
        else if (pointer == PracticeManualCommand.Left)
            _turn += strength;
        if (Input.IsKeyPressed(Key.D))
            _turn -= 1;
        else if (pointer == PracticeManualCommand.Right)
            _turn -= strength;

        if (MathMatchesAtlasTurn())
            GameFlow.MarkAtlasDialUsed();

        bool MathMatchesAtlasTurn()
            => _atlasFlightDial is { Visible: true } && _sim.Mode == FlightMode.Physics
            && _mapBrowser.ManualControls.HeldOnAtlas
            && !Input.IsKeyPressed(Key.A) && !Input.IsKeyPressed(Key.D)
            && ((pointer == PracticeManualCommand.Left && _turn > 0)
                || (pointer == PracticeManualCommand.Right && _turn < 0));
    }
}
