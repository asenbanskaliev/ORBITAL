using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private MapFlightControls? _mapPilot;

    internal Rect2? MapPilotReservedSpace => _mapPilot?.VisibleSpace;

    private void InstallMapPilot()
    {
        _mapPilot = new MapFlightControls
        {
            Read = ReadMapPilot,
            ChangeEngine = SetMapPilotEngine,
            ChangeThrottle = SetMapPilotThrottle,
            CancelTurn = owner =>
            {
                if (!ReferenceEquals(_sim, owner) || Piloting) return;
                _turn = 0;
                _sim.TurnAxis = 0;
            },
        };
        _hud.AddChild(_mapPilot);
        _renderer.MapLabelReservations = CopyMapAndPilotReservations;
    }

    private void CopyMapAndPilotReservations(List<Rect2> destination)
    {
        _hud.CopyMapLabelReservations(destination);
        if (MapPilotReservedSpace is { } reserved)
            destination.Add(reserved);
    }

    private MapFlightControls.Presentation ReadMapPilot()
    {
        string Text(string es, string en) => Localization.Current == Language.English ? en : es;
        string block = _paused || (_sandboxPanel?.IsOpen ?? false) ? Text("En pausa · mandos bloqueados", "Paused · controls locked")
            : _renderer.SystemView ? Text("Vista del sistema · vuelve al mapa orbital", "System view · return to the orbital map")
            : _sim.Mode == FlightMode.Destroyed ? Text("Nave destruida", "Vessel destroyed")
            : Piloting ? Text("El piloto automático tiene el mando", "Autopilot has control")
            : CrewRoster.Of(_vessel).Outside is not null ? Text("Tripulación fuera de la nave", "Crew outside the vessel")
            : !Warp.IsPhysicsMode || !_sim.Warp.IsPhysicsMode || _sim.Mode == FlightMode.OnRails
                ? Text("En rieles · pulsa Tiempo real para pilotar", "On rails · select Real time to pilot")
            : _sim.Mode != FlightMode.Physics ? Text("Disponible en vuelo", "Available in flight")
            : "";
        var stage = _vessel.ActiveStageIndex;
        bool engineOn = _vessel.Parts.Any(p => p.Attached && p.StageIndex == stage && p.IsEngine && !p.Definition.SolidFuel && p.EngineOn);
        string engineBlock = _vessel.Parts.Any(p => p.Attached && p.StageIndex == stage && p.IsEngine && p.Definition.SolidFuel)
            ? Text("Etapa con motor sólido; el panel no lo enciende.", "Solid motor in this stage; this panel does not ignite it.")
            : !_vessel.Parts.Any(p => p.Attached && p.StageIndex == stage && p.IsEngine && !p.Definition.SolidFuel)
                ? Text("Sin motor líquido en la etapa activa.", "No liquid engine in the active stage.")
            : !engineOn && _throttle > 0.0001
                ? Text("Baja el acelerador a cero antes de encender.", "Lower throttle to zero before starting the engine.")
            : "";
        return new(_sim, _renderer.MapMode && !_renderer.SystemView, block, _throttle, _sim.RigidBody.Angle, engineOn, engineBlock);
    }

    private void SetMapPilotEngine(FlightSimulator owner, bool enabled)
    {
        var state = ReadMapPilot();
        if (!ReferenceEquals(state.Flight, owner) || !_renderer.MapMode || state.Block.Length != 0
            || state.EngineBlock.Length != 0 || state.EngineOn == enabled)
            return;
        // SetEngines es la puerta nativa; en este panel no se usa en etapas
        // mixtas, porque SetEngines(true) puede encender un sólido irreversiblemente.
        _vessel.SetEngines(enabled);
    }

    private void SetMapPilotThrottle(FlightSimulator owner, double level)
    {
        var state = ReadMapPilot();
        if (!double.IsFinite(level) || !ReferenceEquals(state.Flight, owner) || !state.Shown || state.Block.Length != 0
            || Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.S))
            return;
        _throttle = Math.Clamp(level, 0, 1);
    }

    private void ApplyMapPilotInput(double delta)
    {
        if (_mapPilot?.CommandFor(_sim) is not { } command)
            return;
        switch (command)
        {
            case MapPilotCommand.Left when !Input.IsKeyPressed(Key.A) && !Input.IsKeyPressed(Key.D):
                _turn = 1;
                break;
            case MapPilotCommand.Right when !Input.IsKeyPressed(Key.A) && !Input.IsKeyPressed(Key.D):
                _turn = -1;
                break;
            case MapPilotCommand.More when !Input.IsKeyPressed(Key.W) && !Input.IsKeyPressed(Key.S):
                _throttle = Math.Min(1, _throttle + delta * 0.8);
                break;
            case MapPilotCommand.Less when !Input.IsKeyPressed(Key.W) && !Input.IsKeyPressed(Key.S):
                _throttle = Math.Max(0, _throttle - delta * 0.8);
                break;
        }
    }
}
