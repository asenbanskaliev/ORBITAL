using Godot;
using Ors.Core.Crew;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private Hud.FlightAscentChoice ReadFlightAscent()
    {
        if (_renderer is null || _paused || (_sandboxPanel?.IsOpen ?? false)
            || _renderer.MapMode || _renderer.SystemView || _sim.Mode != FlightMode.Physics
            || CrewRoster.Of(_vessel).Outside is not null)
        {
            return default;
        }

        // La secuencia de ascenso probada con este perfil es la terrestre.
        // No ofrece el perfil por defecto en otros cuerpos como si estuviera
        // probado allí. Un piloto ya activo siempre se puede cancelar.
        if (_guidance is not null)
            return new(true, true, null);
        if (_sim.CurrentBody.CodeName != "Earth" || _sim.VerticalSpeed <= 0
            || !_sim.Warp.IsPhysicsMode || !Warp.IsPhysicsMode || Piloting
            || _sim.CurrentOrbit is { IsClosed: true } orbit
                && orbit.Periapsis >= _sim.CurrentBody.Radius + _sim.CurrentBody.AtmosphereHeight)
        {
            return default;
        }

        return new(true, false, StageAssistanceBlock() ?? StageEngineBlock());
    }

    private void UseFlightAscent()
    {
        // El estado se vuelve a leer al pulsar: un botón que acaba de perder
        // vigencia no puede entregar el control al piloto.
        var choice = ReadFlightAscent();
        if (!choice.Visible || choice.BlockedReason is not null)
            return;
        ToggleAutopilot();
    }

    private void ReleaseAscentControl()
    {
        _guidance = null;
        _hud.Guidance = null;
        // Devolver el mando no recupera la potencia anterior (que puede ser
        // 100 % tras un despegue de ratón). Quedan armados los motores; no
        // se enciende otro motor ni se toca un sólido ya activo.
        ForgetManualAxes(ref _throttle, ref _turn, ref _drive, ref _translate);
        _sim.Throttle = 0;
        _hud.ShowMessage(StageText("Ascenso cancelado · acelerador a cero.",
            "Ascent cancelled · throttle at zero."));
    }
}
