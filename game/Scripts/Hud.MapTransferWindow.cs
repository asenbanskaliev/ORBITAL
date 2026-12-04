using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Hud
{
    internal readonly record struct MapTransferWindowData(
        string Target, Vector2? Marker, Vector2 Ship, double? Wait, double? Duration, double? DeltaV,
        double? Encounter, bool CanJump, bool CanAssist, bool Arrived, string Reason, string? AssistanceBlock);

    private Func<Vector2, bool, MapTransferWindowData?>? _readMapTransferWindow;
    private Button _mapWindowMarker = null!, _mapWindowFallback = null!, _mapWindowJump = null!,
        _mapWindowAssist = null!, _mapWindowClose = null!;
    private Label _mapWindowCaption = null!, _mapWindowHeader = null!, _mapWindowSummary = null!,
        _mapWindowStatus = null!;
    private PanelContainer _mapWindowCard = null!;
    private bool _mapWindowOpen;
    private string? _mapWindowTargetName;
    private (bool Arrived, double Elapsed)? _mapWindowResult;
    private readonly List<Rect2> _mapWindowSpace = new();

    internal void InstallMapTransferWindow(Func<Vector2, bool, MapTransferWindowData?> read, Action jump, Action assist)
    {
        _readMapTransferWindow = read;
        var markerLayer = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _compactMapControls.AddChild(markerLayer);
        _mapWindowMarker = MapButton(markerLayer, "MapWindowMarker", () => _mapWindowOpen = !_mapWindowOpen);
        _mapWindowMarker.Text = "○";
        _mapWindowMarker.FocusMode = Control.FocusModeEnum.Click;
        _mapWindowMarker.CustomMinimumSize = new Vector2(26, 26);
        _mapWindowMarker.AddThemeFontSizeOverride("font_size", 22);
        foreach (string style in new[] { "normal", "pressed", "hover" })
        {
            var surface = MapSurface(style == "normal" ? Colors.Transparent : new Color(.09f, .15f, .24f, .8f));
            surface.SetBorderWidthAll(0);
            surface.ContentMarginTop = surface.ContentMarginBottom = surface.ContentMarginLeft = surface.ContentMarginRight = 0;
            _mapWindowMarker.AddThemeStyleboxOverride(style, surface);
        }
        _mapWindowMarker.AddThemeColorOverride("font_outline_color", Colors.Black);
        _mapWindowMarker.AddThemeConstantOverride("outline_size", 4);
        _mapWindowCaption = MapLabel("MapWindowCaption");
        _mapWindowCaption.AddThemeColorOverride("font_outline_color", Colors.Black);
        _mapWindowCaption.AddThemeConstantOverride("outline_size", 4);
        _compactMapControls.AddChild(_mapWindowCaption);
        _mapWindowFallback = MapButton(_compactMapMenuActions, "MapWindowAccess",
            () => { _mapWindowOpen = !_mapWindowOpen; _mapMenuOpen = false; });
        _compactMapMenuActions.MoveChild(_mapWindowFallback, _compactMapClearTarget.GetIndex() + 1);

        _mapWindowCard = new PanelContainer { Name = "MapWindowCard", Visible = false };
        _mapWindowCard.AddThemeStyleboxOverride("panel", MapSurface(new Color(.07f, .11f, .175f)));
        _compactMapControls.AddChild(_mapWindowCard);
        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _mapWindowCard.AddChild(rows);
        var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddChild(header);
        _mapWindowHeader = MapLabel("MapWindowHeader");
        _mapWindowHeader.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(_mapWindowHeader);
        _mapWindowClose = MapStepButton(header, "MapWindowClose", "×", () => _mapWindowOpen = false);
        _mapWindowSummary = MapLabel("MapWindowData");
        rows.AddChild(_mapWindowSummary);
        _mapWindowStatus = MapLabel("MapWindowResult");
        rows.AddChild(_mapWindowStatus);
        _mapWindowJump = MapButton(rows, "MapWindowJump", jump);
        _mapWindowAssist = MapButton(rows, "MapWindowAssist", () => { assist(); _mapWindowOpen = false; });
    }

    internal void ShowMapTransferResult(bool arrived, double elapsed) => _mapWindowResult = (arrived, elapsed);

    private void RefreshMapTransferWindow(MapHudView view, Vector2 viewport, bool es, CultureInfo culture)
    {
        if (_readMapTransferWindow is null) return;
        var data = view == MapHudView.Orbital ? _readMapTransferWindow(viewport, _mapWindowOpen) : null;
        _mapWindowFallback.Visible = data is not null;
        if (data is not { } window)
        {
            _mapWindowMarker.GetParent<Control>().Hide();
            _mapWindowCaption.Hide();
            _mapWindowCard.Hide();
            _mapWindowOpen = false;
            _mapWindowTargetName = null;
            _mapWindowResult = null;
            return;
        }
        if (_mapWindowTargetName != window.Target)
        {
            _mapWindowTargetName = window.Target;
            _mapWindowOpen = false;
            _mapWindowResult = null;
        }

        string duration(double seconds)
        {
            seconds = Math.Max(0, Math.Ceiling(seconds));
            if (seconds >= 3600) return $"{Math.Floor(seconds / 3600).ToString("0", culture)} h {Math.Floor(seconds % 3600 / 60).ToString("0", culture)} min";
            return seconds >= 60
                ? $"{Math.Floor(seconds / 60).ToString("0", culture)} min {(seconds % 60).ToString("0", culture)} s"
                : $"{seconds.ToString("0", culture)} s";
        }

        _mapWindowFallback.Text = es ? $"Ventana · {window.Target}" : $"Window · {window.Target}";
        _mapWindowSpace.Clear();
        ReserveMapSpace(_mapWindowSpace, false);
        _mapWindowSpace.Add(new Rect2(window.Ship - new Vector2(21, 21), new Vector2(148, 42)));
        Rect2 screen = new(new Vector2(8, 8), viewport - new Vector2(16, 16));
        bool Fits(Rect2 rect) => screen.Encloses(rect) && !_mapWindowSpace.Exists(reserved => rect.Intersects(reserved.Grow(3)));
        bool showMarker = false, showCaption = false;
        if (window.Marker is { } point && window.Wait is { } wait)
        {
            string caption = (es ? "Salida en " : "Departure in ") + duration(wait);
            var markerLayer = _mapWindowMarker.GetParent<Control>();
            var hit = new Rect2(point - new Vector2(13, 13), new Vector2(26, 26));
            if (Fits(hit))
            {
                markerLayer.Position = hit.Position;
                showMarker = true;
                _mapWindowMarker.TooltipText = caption;
                _mapWindowCaption.Text = caption;
                Vector2 captionSize = _mapWindowCaption.GetMinimumSize();
                foreach (var candidate in new[] { point + new Vector2(17, -10),
                    point - new Vector2(captionSize.X + 17, 10), point + new Vector2(-captionSize.X / 2, 16) })
                {
                    if (!Fits(new Rect2(candidate, captionSize))) continue;
                    _mapWindowCaption.Position = candidate;
                    showCaption = true;
                    break;
                }
                _mapWindowSpace.Add(hit);
                if (showCaption) _mapWindowSpace.Add(_mapWindowCaption.GetGlobalRect());
            }
        }

        _mapWindowMarker.GetParent<Control>().Visible = showMarker;
        _mapWindowCaption.Visible = showCaption;
        if (!_mapWindowOpen)
        {
            _mapWindowCard.Hide();
            return;
        }

        _mapWindowHeader.Text = _mapWindowFallback.Text;
        _mapWindowClose.TooltipText = es ? "Cerrar ficha de ventana" : "Close window card";
        string waitLine = window.Arrived ? (es ? "En la ventana · Tiempo real ×1" : "At the window · Real time ×1")
            : window.Wait is { } seconds ? (es ? "Próxima salida en " : "Next departure in ") + duration(seconds) : "";
        _mapWindowSummary.Text = window.Wait is not null || window.Arrived
            ? waitLine + "\n" + (es ? "Viaje estimado: " : "Estimated flight: ") + duration(window.Duration ?? 0)
                + "\n" + (es ? "Cambio de velocidad (Δv): " : "Change in speed (Δv): ")
                + (window.DeltaV?.ToString("0", culture) ?? "—") + " m/s"
            : "";
        _mapWindowSummary.Visible = _mapWindowSummary.Text.Length > 0;
        string status = window.Reason;
        if (window.Wait is not null || window.Arrived)
        {
            string encounter = window.Encounter is { } encounterTime
                ? (es ? "Encuentro previsto tras " : "Encounter predicted after ") + duration(encounterTime)
                : es ? "Sin encuentro confirmado por la previsión." : "No encounter confirmed by the forecast.";
            status = status.Length == 0 ? encounter : status + "\n" + encounter;
        }
        if (_mapWindowResult is { } result)
        {
            string text = (result.Arrived
                ? (es ? "Avance realizado: " : "Advanced: ")
                : (es ? "Avance interrumpido: " : "Advance interrupted: ")) + duration(result.Elapsed) + " · ×1";
            status = text + (status.Length == 0 ? "" : "\n" + status);
        }
        if (window.AssistanceBlock is { } assistanceBlock)
            status = status.Length == 0 ? assistanceBlock : status + "\n" + assistanceBlock;
        _mapWindowStatus.Text = status;
        _mapWindowJump.Text = es ? "Avanzar hasta la ventana" : "Advance to window";
        string key = KeyMap.Label(KeyAction.Transfer);
        _mapWindowJump.TooltipText = es ? $"Solo adelanta el tiempo (Mayús+{key}); no enciende motores"
            : $"Advances time only (Shift+{key}); does not fire engines";
        _mapWindowJump.Disabled = !window.CanJump;
        _mapWindowAssist.Text = es ? "Iniciar transferencia asistida" : "Start assisted transfer";
        _mapWindowAssist.TooltipText = window.AssistanceBlock ?? (es
            ? $"El piloto toma el control ({key}); es una acción distinta del avance"
            : $"Autopilot takes control ({key}); separate from advancing time");
        _mapWindowAssist.Disabled = !window.CanAssist;
        Vector2 size = _mapWindowCard.GetCombinedMinimumSize();
        foreach (var candidate in new[] { new Vector2(16, 68), new Vector2(viewport.X - size.X - 12, 57),
            new Vector2(16, viewport.Y - size.Y - 48), new Vector2(viewport.X - size.X - 12, viewport.Y - size.Y - 48) })
        {
            if (!Fits(new Rect2(candidate, size))) continue;
            _mapWindowCard.Position = candidate;
            _mapWindowCard.Size = size;
            _mapWindowCard.Show();
            return;
        }
        _mapWindowCard.Hide();
    }

    private void ReserveMapWindowControls(List<Rect2> destination)
    {
        if (_readMapTransferWindow is null) return;
        foreach (var element in new Control[] { _mapWindowMarker, _mapWindowCaption, _mapWindowCard })
            if (element.IsVisibleInTree()) destination.Add(element.GetGlobalRect());
    }
}
