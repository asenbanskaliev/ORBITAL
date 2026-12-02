using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    internal async Task C22CheckPlayerFlightControls(SceneTree tree)
    {
        FlightSimulator launched = _sim;
        // Main inicia en Physics medio metro sobre el suelo. Esperar el primer
        // contacto real, sin forzar modo ni tocar los recursos de la nave.
        for (int frames = 0; frames < 180 && launched.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        PartInstance engine = launched.Vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri");
        PartInstance tank = launched.Vessel.Parts.Single(p => p.Definition.Id == "tank_1x2");
        C22RequireFlight(launched.Mode == FlightMode.Landed && !engine.EngineOn && !_paused && !Piloting
            && launched.Time > 0 && tank.Fuel > 0,
            $"La nave no quedo en suelo bajo control manual: modo={launched.Mode}, motor={engine.EngineOn}, pausa={_paused}, piloto={Piloting}, t={launched.Time}");

        // La foto de Main es Physics a t=0. Este contacto natural da un estado
        // Landed posterior y permite detectar si Enter omitiera la nueva foto.
        double landedFuel = tank.Fuel;
        double launchTime = launched.Time;
        var launchPosition = launched.RigidBody.Position;
        GD.Print(FormattableString.Invariant($"C22FLIGHTTST PAD mode={launched.Mode} time={launchTime:F6}"));
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(_sim == launched && launched.Mode == FlightMode.Physics && engine.EngineOn
            && _revert.CanRevertToLaunch, "Enter no activo el motor y no puso la nave en fisica");
        GD.Print("C22FLIGHTTST LAUNCH OK");

        double start = _throttle;
        C22Sample up = await C22Hold(this, tree, Key.W, 12);
        await C22Wait(tree, 2);
        C22RequireFlight(!Input.IsKeyPressed(Key.W) && up.Throttle > start && up.Throttle < 1
            && C22Near(up.SimThrottle, up.Throttle) && C22Near(_throttle, up.Throttle)
            && C22Near(_sim.Throttle, _throttle),
            "W no subio el acelerador o siguio cambiandolo al soltarlo");
        C22Sample down = await C22Hold(this, tree, Key.S, 4);
        await C22Wait(tree, 2);
        C22RequireFlight(!Input.IsKeyPressed(Key.S) && down.Throttle > 0 && down.Throttle < up.Throttle
            && C22Near(down.SimThrottle, down.Throttle) && C22Near(_throttle, down.Throttle)
            && C22Near(_sim.Throttle, _throttle),
            "S no bajo el acelerador o siguio cambiandolo al soltarlo");

        C22Sample left = await C22Hold(this, tree, Key.A, 3);
        await C22Wait(tree, 2);
        C22RequireFlight(C22Near(left.Turn, 1) && C22Near(left.SimTurn, 1)
            && !Input.IsKeyPressed(Key.A) && C22Near(_turn, 0) && C22Near(_sim.TurnAxis, 0),
            "El mando A no llego al simulador o quedo pegado");
        C22Sample right = await C22Hold(this, tree, Key.D, 3);
        await C22Wait(tree, 2);
        C22RequireFlight(C22Near(right.Turn, -1) && C22Near(right.SimTurn, -1)
            && !Input.IsKeyPressed(Key.D) && C22Near(_turn, 0) && C22Near(_sim.TurnAxis, 0),
            "El mando D no llego al simulador o quedo pegado");
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTST AXES throttle={start:F3}->{up.Throttle:F3}->{down.Throttle:F3} sim={up.SimThrottle:F3}/{down.SimThrottle:F3} turn={left.SimTurn:F0}/{right.SimTurn:F0} released=0"));
        GD.Print("C22FLIGHTTST CONTROLS OK");

        C22TapFlightKey(Key.F4);
        C22RequireFlight(_sim != launched && _sim.Mode == FlightMode.Landed
            && C22Near(_sim.Time, launchTime) && (_sim.RigidBody.Position - launchPosition).SqrMagnitude < 1e-8
            && !_sim.Vessel.Parts.Single(p => p.Definition.Id == "engine_kolibri").EngineOn
            && C22Near(_sim.Vessel.Parts.Single(p => p.Definition.Id == "tank_1x2").Fuel, landedFuel),
            "F4 no restauro la foto nueva de Enter, la posicion o el combustible al contacto");
        GD.Print("C22FLIGHTTST REVERT OK");
    }

    private static void C22TapFlightKey(Key key)
    {
        GD.Print($"C22FLIGHTTST INPUT {key}");
        C22Press(key, true);
        C22Press(key, false);
    }

    private static void C22RequireFlight(bool condition, string detail)
    {
        if (!condition)
            throw new InvalidOperationException(detail);
    }
}
