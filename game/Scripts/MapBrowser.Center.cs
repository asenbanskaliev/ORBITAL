using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo selecciona cómo se dibuja el mapa; no designa un destino.
internal enum OrbitalMapCenter { Normal, Ship, Earth, Moon }

public partial class MapBrowser
{
    internal Func<OrbitalMapCenter> ReadMapCenter { get; set; } = null!;
    internal Action<OrbitalMapCenter> ChangeMapCenter { get; set; } = null!;
    private HBoxContainer _mapCenterRow = null!;
    private readonly Dictionary<OrbitalMapCenter, Button> _mapCenterButtons = new();
    private Language? _mapCenterLanguage;
    internal Button MapCenterButton(OrbitalMapCenter center) => _mapCenterButtons[center];

    private void InstallMapCenterControls(VBoxContainer parent)
    {
        _mapCenterRow = new HBoxContainer
        {
            Name = "OrbitalMapCenterControls",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        _mapCenterRow.AddThemeConstantOverride("separation", 3);
        parent.AddChild(_mapCenterRow);

        foreach (var center in Enum.GetValues<OrbitalMapCenter>())
        {
            var button = ButtonFor(() =>
            {
                var state = ReadState();
                if (state.MapOpen && !state.SystemView && state.Allowed
                    && WorldRenderer.CanCenterMap(state.Sim, center))
                    ChangeMapCenter(center);
                RefreshMapCenterControls(state.MapOpen && !state.SystemView);
            });
            button.Name = "CenterMap" + center;
            button.ToggleMode = true;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.AddThemeFontSizeOverride("font_size", 14);
            _mapCenterButtons.Add(center, button);
            _mapCenterRow.AddChild(button);
        }
    }

    private void RefreshMapCenterControls(bool show)
    {
        if (_mapCenterRow.Visible != show)
        {
            _mapCenterRow.Visible = show;
            // Recupera la altura de una fila para que el catálogo siga
            // cabiendo con el retrato voluntario en un visor de 720p.
            ContentScroll.CustomMinimumSize = new Vector2(0, show ? 76 : 108);
        }

        var sim = ReadState().Sim;
        var active = ReadMapCenter();
        if (active != OrbitalMapCenter.Normal && (!show || !WorldRenderer.CanCenterMap(sim, active)))
        {
            ChangeMapCenter(OrbitalMapCenter.Normal);
            active = OrbitalMapCenter.Normal;
        }
        if (!show)
            return;

        if (_mapCenterLanguage != Localization.Current)
        {
            _mapCenterLanguage = Localization.Current;
            bool es = Localization.Current == Language.Spanish;
            Label(OrbitalMapCenter.Normal, es ? "Normal" : "Default",
                es ? "Restaurar el encuadre normal del mapa" : "Restore the default map framing");
            Label(OrbitalMapCenter.Ship, es ? "Nave" : "Ship",
                es ? "Centrar la vista en la nave activa" : "Center the view on the active ship");
            Label(OrbitalMapCenter.Earth, es ? "Tierra" : "Earth",
                es ? "Centrar la vista en la Tierra (no fija destino)" : "Center the view on Earth (does not set destination)");
            Label(OrbitalMapCenter.Moon, es ? "Luna" : "Moon",
                es ? "Centrar la vista en la Luna (no fija destino)" : "Center the view on the Moon (does not set destination)");
        }

        foreach (var (center, button) in _mapCenterButtons)
        {
            button.Disabled = !WorldRenderer.CanCenterMap(sim, center);
            button.SetPressedNoSignal(center == active);
        }

        void Label(OrbitalMapCenter center, string text, string help)
        {
            _mapCenterButtons[center].Text = text;
            _mapCenterButtons[center].TooltipText = help;
        }
    }
}
