using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class MapBrowser
{
    // Permite comparar el mismo ejecutable con el diseño anterior.
    private readonly bool _compactMapEnabled =
        System.Environment.GetEnvironmentVariable("ORS_DISABLE_COMPACT_MAP") != "1";
    internal bool UsesCompactMap => _compactMapEnabled && !LunarPracticeGuide.Enabled;
    private bool _compactDetailsOpen;
    private bool _compactStyleActive;
    private PanelContainer _compactReadouts = null!;
    private Label _compactAltitude = null!;
    private Label _compactFuel = null!;
    private Label _compactRate = null!;
    private StyleBoxFlat? _panelVisibleStyle;
    internal Button CompactMenuButton { get; private set; } = null!;
    internal Button CompactTimeButton { get; private set; } = null!;
    internal Control CompactReadouts => _compactReadouts;
    internal string CompactAltitude => _compactAltitude.Text;
    internal string CompactFuel => _compactFuel.Text;

    private void InstallCompactMap(VBoxContainer column)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(row);
        ToggleButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(ToggleButton);
        CompactTimeButton = ButtonFor(() =>
        {
            var state = ReadState();
            if (UsesCompactMap && state.Allowed && state.MapOpen)
                ResetTime();
        });
        CompactTimeButton.Name = "MapRealTime";
        CompactTimeButton.Visible = false;
        row.AddChild(CompactTimeButton);
        CompactMenuButton = ButtonFor(() =>
        {
            var state = ReadState();
            if (!UsesCompactMap || !state.Allowed || !state.MapOpen)
                return;
            _compactDetailsOpen = !_compactDetailsOpen;
            Refresh();
        });
        CompactMenuButton.Name = "AtlasMapDetails";
        CompactMenuButton.Visible = false;
        CompactMenuButton.ToggleMode = true;
        row.AddChild(CompactMenuButton);

        _panelVisibleStyle = AtlasSurface(new Color(0.083f, 0.125f, 0.198f, 0.99f));
        _compactReadouts = new PanelContainer { Name = "AtlasMapReadouts", Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        _compactReadouts.AddThemeStyleboxOverride("panel", AtlasSurface(new Color(0.061f, 0.097f, 0.159f, 0.92f)));
        _root.AddChild(_compactReadouts);
        _compactReadouts.Position = new Vector2(16, 12);
        var readings = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        readings.AddThemeConstantOverride("separation", 6);
        _compactReadouts.AddChild(readings);
        _compactAltitude = InstallReading(readings, "Altitude", "map-altitude");
        _compactFuel = InstallReading(readings, "Fuel", "map-fuel");
        _compactRate = new Label { Name = "MapClockReadout", MouseFilter = Control.MouseFilterEnum.Ignore };
        _compactRate.AddThemeColorOverride("font_color", new Color(0.67f, 0.84f, 0.99f));
        readings.AddChild(_compactRate);
        foreach (var b in new[] { CompactTimeButton, CompactMenuButton })
        {
            b.CustomMinimumSize = new Vector2(0, 34);
            b.AddThemeFontSizeOverride("font_size", 14);
            b.AddThemeStyleboxOverride("normal", AtlasSurface(new Color(0.078f, 0.133f, 0.224f)));
            b.AddThemeStyleboxOverride("hover", AtlasSurface(new Color(0.12f, 0.23f, 0.36f)));
            b.AddThemeStyleboxOverride("pressed", AtlasSurface(new Color(0.145f, 0.29f, 0.42f)));
        }
    }

    private static Label InstallReading(HBoxContainer parent, string name, string icon)
    {
        var image = new TextureRect { Name = name + "Icon", Texture = GD.Load<Texture2D>($"res://Assets/UI/{icon}.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(17, 17), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(image);
        var reading = new Label { Name = name + "Value", MouseFilter = Control.MouseFilterEnum.Ignore };
        reading.AddThemeFontSizeOverride("font_size", 15);
        parent.AddChild(reading);
        return reading;
    }

    private void RefreshCompactMap(FlightSimulator sim, bool open)
    {
        bool compact = open && UsesCompactMap;
        CompactMenuButton.Visible = compact;
        CompactTimeButton.Visible = compact;
        _compactReadouts.Visible = compact;
        if (_compactStyleActive != compact)
        {
            _compactStyleActive = compact;
            if (compact)
                _panel.AddThemeStyleboxOverride("panel", _panelVisibleStyle!);
            else
                _panel.RemoveThemeStyleboxOverride("panel");
        }
        if (!compact || sim is null)
            return;
        bool es = Localization.Current == Language.Spanish;
        var culture = CultureInfo.GetCultureInfo(es ? "es-ES" : "en-US");
        static string Number(double value, CultureInfo c)
            => double.IsFinite(value) ? value.ToString("0.#", c) : "—";

        double altitude = sim.Altitude;
        double fuel = sim.Vessel.FuelMass;
        _compactAltitude.Text = Math.Abs(altitude) >= 1_000
            ? Number(altitude / 1_000, culture) + " km"
            : Number(altitude, culture) + " m";
        _compactFuel.Text = fuel >= 0.1
            ? Number(fuel, culture) + " t"
            : Number(fuel * 1_000, culture) + " kg";
        _compactAltitude.TooltipText = es ? "Altura sobre la superficie" : "Height above surface";
        _compactFuel.TooltipText = es ? "Masa de combustible" : "Fuel mass";
        _compactRate.Text = "×" + Number(ReadRequestedClock().Speed, culture);

        CompactTimeButton.Text = es ? "Tiempo real" : "Real time";
        CompactTimeButton.TooltipText = es ? "Volver a ×1 sin reiniciar el reloj" : "Return to ×1 without resetting the clock";
        CompactMenuButton.Text = es ? "⋯ Mapa" : "⋯ Map";
        CompactMenuButton.TooltipText = _compactDetailsOpen
            ? (es ? "Ocultar opciones del mapa" : "Hide map options")
            : (es ? "Mostrar destinos, encuadre y leyenda" : "Show destinations, framing and legend");
        CompactMenuButton.SetPressedNoSignal(_compactDetailsOpen);
    }

    internal IEnumerable<Rect2> CompactMapControlBounds()
    {
        foreach (var item in new Control[] { _compactReadouts, CompactTimeButton, CompactMenuButton })
            if (item.IsVisibleInTree())
                yield return item.GetGlobalRect();
    }

    private static StyleBoxFlat AtlasSurface(Color color)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = new Color(0.29f, 0.49f, 0.69f, 0.85f),
            ShadowColor = new Color(0.02f, 0.035f, 0.07f, 0.82f),
            ShadowSize = 3,
            ShadowOffset = new Vector2(0, 2),
        };
        box.SetCornerRadiusAll(6);
        box.SetBorderWidthAll(1);
        box.ContentMarginLeft = box.ContentMarginRight = 8;
        box.ContentMarginTop = box.ContentMarginBottom = 5;
        return box;
    }
}
