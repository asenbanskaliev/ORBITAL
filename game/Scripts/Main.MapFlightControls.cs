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
    private readonly List<Rect2> _mapPilotNearbyHud = new();

    internal Rect2? MapPilotReservedSpace => _mapPilot?.VisibleSpace;

    private void InstallMapPilot()
    {
        _mapPilot = new MapFlightControls
        {
            Read = ReadMapPilot,
            FindShipAnchor = FindMapPilotShipAnchor,
            ChangeEngine = SetMapPilotEngine,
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
        if (_mapPilot?.IsContextual != true && MapPilotReservedSpace is { } reserved)
            destination.Add(reserved);
    }

    private Vector2? FindMapPilotShipAnchor(Vector2 viewport, Vector2 size, Vector2? heldPosition)
    {
        if (!_renderer.MapMode || _renderer.SystemView || viewport.X < 600)
            return null;
        var safeViewport = new Rect2(12, 72, viewport.X - 24, Math.Max(0, viewport.Y - 124));
        Vector2 marker = _renderer.MapPointFor(viewport, _sim.RigidBody.Position);
        if (!float.IsFinite(marker.X) || !float.IsFinite(marker.Y) || !safeViewport.HasPoint(marker))
            return null;

        _mapPilotNearbyHud.Clear();
        _hud.CopyMapLabelReservations(_mapPilotNearbyHud);
        Vector2? manoeuvre = _node is { } node ? _renderer.MapPointFor(viewport, node.NodeState.Position) : null;
        bool Fits(Vector2 topLeft)
        {
            var padded = new Rect2(topLeft, size).Grow(5);
            if (!safeViewport.Encloses(padded) || padded.Intersects(KeepClear(marker, 15)))
                return false;
            // Etiquetas de la imagen dibujada; no reservar la pastilla en el
            // colocador para que no desplace sus nombres ni entre en bucle.
            foreach (var label in _renderer.MapLabels)
                if (padded.Intersects(label.Rect)) return false;
            foreach (var other in _renderer.MapMarkers)
                if (!other.Active && padded.Intersects(KeepClear(other.Position, other.Radius + 3)))
                    return false;
            foreach (var blocked in _mapPilotNearbyHud)
                if (padded.Intersects(blocked)) return false;
            return manoeuvre is not { } target || !padded.Intersects(KeepClear(target, 16));
        }

        if (heldPosition is { } held && (held + size * .5f).DistanceTo(marker) < 85 && Fits(held))
            return held;
        Vector2 centered = (marker - new Vector2(size.X * .5f, size.Y + 22)).Round();
        if (Fits(centered)) return centered;
        Vector2 upperLeft = (marker - new Vector2(size.X + 11, size.Y + 12)).Round();
        if (Fits(upperLeft)) return upperLeft;
        // La nave puede estar junto al borde superior o al aviso de misión.
        // Busca un hueco lateral antes de caer al mando inferior.
        Vector2 lowerLeft = (marker + new Vector2(-size.X - 8, 21)).Round();
        if (Fits(lowerLeft)) return lowerLeft;
        Vector2 lowerRight = (marker + new Vector2(17, 21)).Round();
        return Fits(lowerRight) ? lowerRight : null;

        static Rect2 KeepClear(Vector2 point, float radius) =>
            new(point - new Vector2(radius, radius), new Vector2(radius * 2, radius * 2));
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
        return new(_sim, _renderer.MapMode || _renderer.SystemView, block, _throttle, _sim.RigidBody.Angle, engineOn, engineBlock);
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
