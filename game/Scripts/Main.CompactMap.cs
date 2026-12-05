using Godot;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private void InstallCompactMapHud()
    {
        _renderer.ReadableOrbitalMap = true;
        _renderer.MapLabelReservations = _hud.CopyMapLabelReservations;
        _hud.CanPlaceObjectiveNotice = _renderer.MapObjectiveSlotClear;
        _renderer.ObjectiveGeometryWanted = () => _hud.ObjectivePreviewPending;
        _hud.MapObjectivesLayoutChanged = () => _renderer.QueueRedraw();
        _hud.ConnectCompactMap(
            () => (_paused ? Hud.MapHudView.Flight
                : _renderer.MapMode ? Hud.MapHudView.Orbital
                : _renderer.SystemView ? Hud.MapHudView.System : Hud.MapHudView.Flight,
                _sim.Warp.Speed, _sim.Warp.IsPhysicsMode),
            close: () =>
            {
                if (_paused) return;
                if (_renderer.MapMode) HandleViewKey(FixedKey(KeyBindings.Fixed.Map));
                else if (_renderer.SystemView) HandleViewKey(FixedKey(KeyBindings.Fixed.SystemView));
            },
            realTime: () => { if (!_paused) Warp.Reset(); },
            switchView: () =>
            {
                if (!_paused)
                    HandleViewKey(FixedKey(_renderer.SystemView ? KeyBindings.Fixed.Map : KeyBindings.Fixed.SystemView));
            },
            nextTarget: () =>
            {
                if (!_paused && NextMapTarget(_sim, _target, out var selected, out string message))
                    HandleTargetOutcome(selected, message);
            },
            clearTarget: () =>
            {
                if (!_paused && _target is not null)
                    HandleTargetOutcome(null, Localization.Current == Language.English
                        ? "No destination selected." : "Sin destino seleccionado.");
            },
            apsidesVisible: () => _renderer.ShowOrbitalApsides,
            toggleApsides: () =>
            {
                if (!_paused && _renderer.MapMode)
                    _renderer.ShowOrbitalApsides = !_renderer.ShowOrbitalApsides;
            },
            readWarpChoice: ReadCompactMapWarp,
            selectWarp: SelectCompactMapWarp,
            hasProjectedTrace: () => _renderer.Prediction is { Count: > 1 },
            readWarpStep: ReadCompactMapWarpStep,
            selectWarpStep: SelectCompactMapWarpStep,
            openMap: () => HandleViewKey(FixedKey(KeyBindings.Fixed.Map)),
            canOpenMap: () => !_paused && !(_sandboxPanel?.IsOpen ?? false)
                && !_renderer.MapMode && !_renderer.SystemView,
            readAlarm: () => _fleet?.AlarmTime is double deadline ? deadline - _sim.Time : null,
            setAlarm: seconds =>
            {
                if (_paused || _fleet is null) return;
                if (seconds == 0) _fleet.CancelAlarm();
                else _fleet.TrySetAlarm(seconds);
            });
    }

    // El teclado y el ratón consultan la misma política. Una reducción
    // siempre es segura; una subida rechazada conserva el factor anterior.
    private bool HandleManualWarpKey(Key key)
    {
        var candidate = new TimeWarpController(Warp.MaxPhysicsIndex);
        candidate.SetIndex(Warp.Index);
        if (!ApplyTimeWarpKey(candidate, key)) return false;
        if (candidate.Index <= Warp.Index)
        {
            Warp.SetIndex(candidate.Index);
            return true;
        }

        var choice = ValidateCompactMapWarp(candidate);
        if (choice.Available) Warp.SetIndex(candidate.Index);
        else _hud.ShowMessage(choice.Reason);
        return true;
    }

    private Hud.MapWarpChoice ReadCompactMapWarp(int rate)
        => ValidateCompactMapWarp(FindCompactMapWarp(rate));

    private Hud.MapWarpChoice ReadCompactMapWarpStep(int direction)
    {
        bool es = Localization.Current != Language.English;
        if (CompactMapStep(direction) is not { } target)
            return new(false, direction < 0
                ? (es ? "Ya estás en tiempo real (×1)" : "Already at real time (×1)")
                : (es ? "Ya estás en el último escalón" : "Already at the highest step"));
        return ValidateCompactMapWarp(target);
    }

    private TimeWarpController? CompactMapStep(int direction)
    {
        if (direction is not (-1 or 1)) return null;
        // Se parte del escalón efectivo, no de uno solicitado y rechazado
        // por el simulador, y se conserva la diferencia entre ×5 físico y en rieles.
        int requested = _sim.Warp.Index + direction;
        var candidate = new TimeWarpController(Warp.MaxPhysicsIndex);
        if (requested < 0 || requested > candidate.MaxIndex) return null;
        while (candidate.Index < requested && candidate.Increase()) { }
        return candidate;
    }

    private Hud.MapWarpChoice ValidateCompactMapWarp(TimeWarpController? candidate)
    {
        bool es = Localization.Current != Language.English;
        if (_paused) return new(false, es ? "Vuelo en pausa" : "Flight paused");
        if (candidate is null)
            return new(false, es ? "Factor no disponible" : "Rate unavailable");
        if (candidate.Index == 0) return new(true, string.Empty);
        if (_sim.Mode == FlightMode.Destroyed)
            return new(false, es ? "La nave está destruida" : "The vessel is destroyed");
        if (Piloting) return new(false, es ? "El piloto controla el tiempo" : "The pilot controls time");
        if (candidate.IsPhysicsMode)
            return new(true, string.Empty);

        // Las mismas condiciones que Advance antes de entrar en rieles;
        // la simulación sigue comprobándolas durante cada paso.
        if (_fleet is not null)
        {
            if (!_fleet.IsSynchronized)
                return new(false, es ? "Relojes de flota distintos" : "Fleet clocks differ");
            foreach (var flight in _fleet.Vessels)
            {
                if (flight.Mode == FlightMode.Destroyed) continue;
                if (BlockRails(flight, candidate, es) is { } block)
                    return new(false, block);
            }
        }
        else if (BlockRails(_sim, candidate, es) is { } block)
            return new(false, block);

        return new(true, string.Empty);
    }

    private static string? BlockRails(FlightSimulator flight, TimeWarpController candidate, bool es)
    {
        if (flight.CurrentBody.IsInsideAtmosphere(flight.RigidBody.Position))
            return es ? "No disponible en atmósfera" : "Unavailable in atmosphere";
        if (!candidate.CanWarpAtAltitude(flight.CurrentBody, flight.AltitudeAboveSeaLevel, flight.VerticalSpeed >= 0))
            return es ? "No disponible a esta altura" : "Unavailable at this altitude";
        if (flight.CurrentOrbit is null)
            return es ? "No hay trayectoria válida" : "No valid trajectory";
        return null;
    }

    private TimeWarpController? FindCompactMapWarp(int rate)
    {
        // Si hay dos pasos ×5, prefiere el de física. Se recorre la escalera
        // pública sin fijar el índice ni apurar artificialmente el reloj.
        var candidate = new TimeWarpController(Warp.MaxPhysicsIndex);
        do
        {
            if (candidate.Speed == rate) return candidate;
        } while (candidate.Increase());
        return null;
    }

    private void SelectCompactMapWarp(int rate)
        => ApplyCompactMapWarp(FindCompactMapWarp(rate));

    private void SelectCompactMapWarpStep(int direction)
        => ApplyCompactMapWarp(CompactMapStep(direction));

    private void ApplyCompactMapWarp(TimeWarpController? candidate)
    {
        if (candidate is null || !ValidateCompactMapWarp(candidate).Available) return;
        if (candidate.Index == 0)
        {
            Warp.Reset();
            return;
        }

        while (Warp.Index < candidate.Index && Warp.Increase()) { }
        while (Warp.Index > candidate.Index && Warp.Decrease()) { }
    }
}
