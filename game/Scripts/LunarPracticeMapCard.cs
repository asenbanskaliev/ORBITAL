using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// Sólo presenta el plan ya calculado y la traza ya dibujada; no crea ninguno.
internal partial class LunarPracticeMapCard : PanelContainer
{
    internal Label Proposal { get; private set; } = null!;
    internal Label Forecast { get; private set; } = null!;
    internal Button RealTime { get; private set; } = null!;
    private Label _header = null!;
    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.15f),
            BorderColor = new Color(0.31f, 0.52f, 0.67f),
            BorderWidthLeft = 2,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 7,
            ContentMarginBottom = 8,
        };
        AddThemeStyleboxOverride("panel", style);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        AddChild(col);
        _header = Line(col, new Color(0.72f, 0.87f, 1));
        Proposal = Line(col, new Color(1, 0.84f, 0.59f));
        Forecast = Line(col, new Color(0.71f, 0.97f, 1));
        RealTime = new Button
        {
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 30),
        };
        col.AddChild(RealTime);
    }

    private static Label Line(Container parent, Color ink)
    {
        var label = new Label
        {
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.AddThemeColorOverride("font_color", ink);
        label.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(label);
        return label;
    }

    private static string BodyName(CelestialBody body) => body.CodeName switch
    {
        "Earth" => Text("Tierra", "Earth"),
        "Moon" => Text("Luna", "Moon"),
        _ => body.DisplayName,
    };

    internal void Refresh(FlightSimulator flight, CelestialBody? target, TransferPlan? plan,
        IReadOnlyList<PredictedSegment>? path, bool pathShown)
    {
        _header.Text = Text("PRÁCTICA LUNAR · MAPA", "LUNAR PRACTICE · MAP");
        RealTime.Text = Text("Tiempo real  ×1", "Real time  ×1");

        var current = flight.CurrentBody;
        var moving = flight.Mode is FlightMode.Physics or FlightMode.OnRails;
        bool orbit = moving && flight.CurrentOrbit is { IsClosed: true } conic
            && conic.Periapsis > current.Radius + Math.Max(0, current.AtmosphereHeight);
        if (target is not null && ReferenceEquals(target.Parent, current) && plan is not null && orbit)
            Proposal.Text = Text($"PROPUESTA · {BodyName(target)}\nDisponible. No es el rumbo actual.",
                $"PROPOSAL · {target.DisplayName}\nAvailable. Not the current path.");
        else if (current.CodeName == "Moon")
            Proposal.Text = Text("SIN PROPUESTA A TIERRA\nSalida manual; revisa el pronóstico.",
                "NO EARTH PROPOSAL\nDepart manually; check the forecast.");
        else if (!orbit)
            Proposal.Text = Text("SIN PROPUESTA\nPrimero alcanza una órbita segura.",
                "NO PROPOSAL\nReach a safe orbit first.");
        else if (target is null)
            Proposal.Text = Text("SIN PROPUESTA\nElige Luna y pulsa Fijar destino.",
                "NO PROPOSAL\nPick the Moon and select Set target.");
        else
            Proposal.Text = Text("SIN PROPUESTA\nEl planificador no ofrece una ruta.",
                "NO PROPOSAL\nThe planner has no route.");

        if (!pathShown)
        {
            Forecast.Text = Text("PRONÓSTICO · Abre la vista orbital.", "FORECAST · Open orbital view.");
            return;
        }
        if (!moving)
        {
            Forecast.Text = Text("PRONÓSTICO · No disponible en superficie.",
                "FORECAST · Unavailable on the surface.");
            return;
        }
        if (path is not { Count: > 0 } || !ReferenceEquals(path[0].Body, current)
            || !double.IsFinite(path[0].StartTime) || Math.Abs(path[0].StartTime - flight.Time) > 2.5)
        {
            Forecast.Text = Text("PRONÓSTICO · Esperando la traza actual.",
                "FORECAST · Waiting for current path.");
            return;
        }
        var routeBody = current.CodeName == "Moon" ? current.Parent : target
            ?? flight.World.Bodies.FirstOrDefault(body => body.Parent == current && body.CodeName == "Moon");
        if (routeBody is not null)
        {
            for (int i = 1; i < path.Count; i++)
            {
                var before = path[i - 1];
                var next = path[i];
                double eta = next.StartTime - flight.Time;
                if (!ReferenceEquals(next.Body, routeBody) || !ReferenceEquals(before.NextBody, next.Body)
                    || !double.IsFinite(before.EndTime) || Math.Abs(before.EndTime - next.StartTime) > 0.1
                    || !double.IsFinite(eta) || eta <= 0 || eta > 1e7)
                    continue;
                int minutes = (int)Math.Ceiling(eta / 60);
                string time = minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60:00} min";
                bool escape = ReferenceEquals(current.Parent, routeBody);
                Forecast.Text = escape
                    ? Text($"PRONÓSTICO · Escape a {BodyName(next.Body)}\nEn {time} (reloj de vuelo).",
                        $"FORECAST · Escape to {BodyName(next.Body)}\nIn {time} (flight time).")
                    : Text($"PRONÓSTICO · Encuentro con {BodyName(next.Body)}\nEn {time} (reloj de vuelo).",
                        $"FORECAST · Encounter with {BodyName(next.Body)}\nIn {time} (flight time).");
                return;
            }
        }
        Forecast.Text = Text("PRONÓSTICO · Sin cruce en la traza actual.",
            "FORECAST · No crossing on current path.");
    }
}
