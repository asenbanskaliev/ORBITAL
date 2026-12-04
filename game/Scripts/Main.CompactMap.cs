using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private void InstallCompactMapHud()
    {
        _hud.ConnectCompactMap(
            () => (_paused ? Hud.MapHudView.Flight
                : _renderer.MapMode ? Hud.MapHudView.Orbital
                : _renderer.SystemView ? Hud.MapHudView.System : Hud.MapHudView.Flight, Warp.Speed),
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
            });
    }
}
