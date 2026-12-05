using System;
using System.Linq;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private FlightPilotControls? _flightPilot;

    private bool CanUseFlightCockpit()
        => _renderer is not null && !_paused && !(_sandboxPanel?.IsOpen ?? false)
            && !_renderer.MapMode && !_renderer.SystemView;

    private void InstallFlightCockpit()
    {
        _hud.InstallCompactFlight(CanUseFlightCockpit, ReadCompactMapWarpStep,
            direction =>
            {
                if (CanUseFlightCockpit() && !Piloting) SelectCompactMapWarpStep(direction);
            },
            () =>
            {
                if (CanUseFlightCockpit() && !Piloting) Warp.Reset();
            });
        _flightPilot = new FlightPilotControls
        {
            Read = ReadFlightPilot,
            ChangeEngine = HandleFlightPilotEngine,
            CancelTurn = owner =>
            {
                if (!ReferenceEquals(_sim, owner) || Piloting) return;
                _turn = 0;
                _sim.TurnAxis = 0;
            },
        };
        _hud.AddChild(_flightPilot);
    }

    private FlightPilotControls.Presentation ReadFlightPilot()
    {
        string T(string es, string en) => Localization.Current == Language.English ? en : es;
        bool launching = _sim.Mode == FlightMode.Landed;
        string block = _sim.Mode == FlightMode.Destroyed ? T("Nave destruida", "Vessel destroyed")
            : Piloting ? T("Piloto automático al mando", "Autopilot has control")
            : CrewRoster.Of(_vessel).Outside is not null ? T("Tripulación fuera de la nave", "Crew outside the vessel")
            : !_vessel.HasControl ? T("Sin control de la nave", "No vessel control")
            : !Warp.IsPhysicsMode || !_sim.Warp.IsPhysicsMode || _sim.Mode == FlightMode.OnRails
                ? T("En rieles · vuelve a Tiempo real", "On rails · return to Real time")
            : _sim.Mode is FlightMode.Physics or FlightMode.Landed ? ""
            : T("Mandos no disponibles en este estado", "Controls unavailable in this state");

        int stage = _vessel.ActiveStageIndex;
        bool ThrustPart(PartInstance p) => p.Attached && p.StageIndex == stage && p.IsEngine
            && p.Definition.Category == PartCategory.Engine;
        bool solid = _vessel.Parts.Any(p => ThrustPart(p) && p.Definition.SolidFuel);
        bool liquid = _vessel.Parts.Any(p => ThrustPart(p) && !p.Definition.SolidFuel);
        bool on = liquid && _vessel.Parts.Any(p => ThrustPart(p) && !p.Definition.SolidFuel && p.EngineOn);
        string engineBlock = launching && !solid && !liquid
            ? T("No hay motor en la etapa activa.", "No engine in the active stage.")
            : !launching && solid
                ? T("Los sólidos se gobiernan por etapa, no con este botón.", "Solid motors are controlled by staging, not this button.")
            : !launching && !liquid
                ? T("No hay motor líquido en la etapa activa.", "No liquid engine in the active stage.")
            : !launching && !on && _throttle > .0001
                ? T("Baja el acelerador a cero antes de encender.", "Lower throttle to zero before ignition.")
            : "";

        double course = _sim.Speed > .1 ? _sim.RigidBody.Velocity.AngleRadians : double.NaN;
        return new(_sim, CanUseFlightCockpit(), block, _throttle, _sim.RigidBody.Angle,
            on, engineBlock, stage, launching, course);
    }

    private void HandleFlightPilotEngine(FlightSimulator owner, bool enabled)
    {
        var state = ReadFlightPilot();
        if (!ReferenceEquals(state.Flight, owner) || !state.Shown || state.Block.Length != 0
            || state.EngineBlock.Length != 0)
            return;
        if (state.Launching)
        {
            // El despegue de ratón reutiliza el caso de uso de la tecla y su punto
            // de retorno (sin depender de que una tecla tenga asignada la acción).
            LaunchConfiguredVessel(_sim, _vessel, _revert);
            return;
        }
        if (state.EngineOn != enabled)
            _vessel.SetEngines(enabled);
    }

    private void ApplyFlightPilotInput(double delta)
    {
        if (_flightPilot?.CommandFor(_sim) is not { } command)
            return;
        switch (command)
        {
            case FlightPilotCommand.Left when !Input.IsKeyPressed(Key.A) && !Input.IsKeyPressed(Key.D):
                _turn = 1;
                break;
            case FlightPilotCommand.Right when !Input.IsKeyPressed(Key.A) && !Input.IsKeyPressed(Key.D):
                _turn = -1;
                break;
            case FlightPilotCommand.More when !Input.IsKeyPressed(Key.W) && !Input.IsKeyPressed(Key.S):
                _throttle = Math.Min(1, _throttle + delta * .8);
                break;
            case FlightPilotCommand.Less when !Input.IsKeyPressed(Key.W) && !Input.IsKeyPressed(Key.S):
                _throttle = Math.Max(0, _throttle - delta * .8);
                break;
        }
    }
}
