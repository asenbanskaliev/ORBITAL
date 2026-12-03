using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// An isolated game session: owns a deep copy and has no GameFlow or save entry.
// Engine practice calls the existing per-part flight activation rule with idle throttle.
// Neither mode sends a command to the structural separation system.
internal partial class PracticeVirtualStageFlight : CanvasLayer
{
    private readonly Dictionary<int, int> _assignments = new();
    private readonly HashSet<int> _lamps = new();
    private WorldRenderer _view = null!;
    private Node2D _markers = null!;
    private Label _status = null!;
    private Button _advance = null!;
    private CheckButton _ignition = null!;
    private bool _freeFlight;
    private HSlider? _throttle;
    private Label? _throttleStatus;
    private Vessel _baseline = null!;
    private SolarSystem _world = null!;
    private string? _lastRejection;
    private bool _assignedMode;
    private int _step = -1;
    private string _lastSignals = string.Empty;
    private static readonly Color Lamp = new(0.39f, 0.96f, 0.74f);
    internal FlightSimulator Flight { get; private set; } = null!;
    internal IReadOnlySet<int> Lamps => _lamps;
    internal Action? Exited { get; set; }
    internal int DrawnLampCount { get; private set; }

    internal void Configure(Vessel source, IReadOnlyDictionary<int, int> assignments, bool freeFlight = false)
    {
        _freeFlight = freeFlight;
        _baseline = source.Clone();
        foreach (var part in _baseline.Parts.Where(p => p.Attached && (p.IsEngine || p.Definition.IsDecoupler)))
        {
            int target = assignments[part.Id];
            _assignments.Add(part.Id, target);
            _assignedMode |= target != part.StageIndex;
        }
        _world = DefaultSolarSystem.Create();
        Flight = NewIdleFlight();
    }

    private FlightSimulator NewIdleFlight()
    {
        var body = _world.Require("Earth");
        return new FlightSimulator(_world, _baseline.Clone(), body,
            new OrbitalState(0, new Vec2d(body.Radius + 100_000.0, 0), Vec2d.Zero)) { Throttle = 0 };
    }

    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    public override void _Ready()
    {
        Layer = 40;
        var backdrop = new ColorRect
        {
            Color = new Color(0.03f, 0.05f, 0.10f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _view = new WorldRenderer { Sim = Flight, Zoom = 4400 };
        AddChild(_view);
        _markers = new Node2D();
        _markers.Draw += DrawLamps;
        AddChild(_markers);

        var panel = new PanelContainer
        {
            Position = new Vector2(18, 18),
            CustomMinimumSize = new Vector2(350, 0),
            MouseForcePassScrollEvents = false,
        };
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.16f, 0.99f),
            BorderColor = Lamp, BorderWidthLeft = 3,
            ContentMarginLeft = 12, ContentMarginTop = 10, ContentMarginRight = 12, ContentMarginBottom = 10,
        };
        panel.AddThemeStyleboxOverride("panel", style);
        AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);
        column.AddChild(new Label
        {
            Text = _freeFlight ? Text("Vuelo libre sin guardar", "Free flight without saves")
                : Text("Práctica de vuelo por etapas", "Staged flight practice"),
        });
        column.AddChild(new Label
        {
            Name = "PracticeVirtualStageMode",
            Text = _assignedMode ? Text("Orden: propuesta manual", "Order: manual proposal")
                : Text("Orden: automático", "Order: automatic"),
        });
        column.AddChild(new Label
        {
            Text = _freeFlight ? Text("Sin carrera ni separación.", "No career or separation.")
                : Text("Sin empuje, separación ni guardado.", "No thrust, separation or save."),
        });
        _ignition = new CheckButton
        {
            Name = "PracticeIgnitionOptIn",
            Visible = !_freeFlight,
            FocusMode = Control.FocusModeEnum.None,
            Text = Text("Encender motores por etapas", "Start engines by step"),
            Disabled = !_baseline.Parts.Any(p => p.Attached && p.IsEngine),
        };
        column.AddChild(_ignition);
        _ignition.Toggled += _ => Refresh();
        _status = new Label
        {
            Name = "PracticeVirtualStageStatus",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(335, 0),
        };
        _status.AddThemeColorOverride("font_color", Lamp);
        column.AddChild(_status);
        _advance = new Button { Name = "PracticeVirtualStageNext", FocusMode = Control.FocusModeEnum.None };
        _advance.Pressed += AdvanceLamps;
        column.AddChild(_advance);
        if (_freeFlight)
        {
            _throttleStatus = new Label { Name = "FreeFlightThrottleStatus" };
            column.AddChild(_throttleStatus);
            _throttle = new HSlider
            {
                Name = "FreeFlightThrottle",
                FocusMode = Control.FocusModeEnum.None,
                MaxValue = 1,
                Step = 0.02,
                CustomMinimumSize = new Vector2(335, 30),
            };
            _throttle.ValueChanged += amount =>
            {
                if (Flight.Mode == FlightMode.Destroyed)
                    return;
                Flight.Throttle = amount;
                RefreshThrottle();
            };
            column.AddChild(_throttle);
            RefreshThrottle();
        }
        var close = new Button
        {
            Name = "PracticeVirtualStageExit", FocusMode = Control.FocusModeEnum.None,
            Text = Text("Volver al editor", "Return to editor"),
        };
        close.Pressed += Exit;
        column.AddChild(close);
        Refresh();
    }

    private void RefreshThrottle()
    {
        if (_throttleStatus is not null)
            _throttleStatus.Text = string.Format(Text("Acelerador: {0:0} %", "Throttle: {0:0} %"), Flight.Throttle * 100);
    }

    private void AdvanceLamps()
    {
        bool ignition = _freeFlight || _ignition.ButtonPressed;
        _lastRejection = null;
        if (Flight.Mode == FlightMode.Destroyed || _step + 1 == Flight.Vessel.Stages.Count)
        {
            _step = -1;
            _lamps.Clear();
            _lastSignals = string.Empty;
            if (ignition || Flight.Mode == FlightMode.Destroyed)
            {
                Flight = NewIdleFlight();
                _view.Sim = Flight;
                if (_throttle is not null)
                {
                    _throttle.Value = 0;
                    RefreshThrottle();
                }
            }
        }
        else
        {
            ++_step;
            var targets = Flight.Vessel.Parts.Where(p => p.Attached &&
                (!ignition || p.IsEngine) && _assignments.TryGetValue(p.Id, out int step) && step == _step);
            var completed = new List<string>();
            foreach (var target in targets)
            {
                // Engines are the only opt-in action. A separator must never
                // go through the flight-dispatch path, even if assigned here.
                if (ignition)
                {
                    if (target.EngineOn)
                        continue;
                    var zone = ActivationZones.Zones(Flight.Vessel).FirstOrDefault(z => ReferenceEquals(z.Part, target));
                    if (zone?.Action != ActivationAction.ToggleEngine)
                        continue;
                    if (!ActivationZones.TryActivate(Flight.Vessel, target, Flight, out string reason))
                    {
                        _lastRejection ??= reason;
                        continue;
                    }
                }
                _lamps.Add(target.Id);
                completed.Add(target.Definition.DisplayName);
            }
            _lastSignals = completed.Count == 0
                ? Text(ignition ? "sin nuevos encendidos" : "sin nuevas señales", ignition ? "no new engine starts" : "no new signals")
                : string.Join(", ", completed.Take(2));
            if (completed.Count > 2)
                _lastSignals += $" (+{completed.Count - 2})";
        }
        Refresh();
    }

    private void Refresh()
    {
        bool ignition = _freeFlight || _ignition.ButtonPressed;
        _ignition.Disabled = _step >= 0 || !_baseline.Parts.Any(p => p.Attached && p.IsEngine);
        if (_throttle is not null)
            _throttle.Editable = Flight.Mode != FlightMode.Destroyed;
        _advance.Text = _freeFlight
            ? Flight.Mode == FlightMode.Destroyed || _step + 1 == Flight.Vessel.Stages.Count
                ? Text("Reiniciar vuelo libre", "Restart free flight")
                : Text("Ejecutar acciones del paso", "Run step actions")
            : Flight.Mode == FlightMode.Destroyed
            ? Text("Reiniciar vuelo de práctica", "Restart practice flight")
            : _step + 1 == Flight.Vessel.Stages.Count
            ? ignition ? Text("Reiniciar vuelo de práctica", "Restart practice flight")
                : Text("Apagar testigos y reiniciar", "Clear lamps and restart")
            : Text("Avanzar paso de práctica", "Advance practice step");
        string result = ignition ? Text("Paso {0} · motores encendidos: {1}", "Step {0} · engines on: {1}")
            : Text("Paso {0}: {1} testigos encendidos", "Step {0}: {1} lamps on");
        int count = ignition ? Flight.Vessel.Parts.Count(p => p.Attached && p.IsEngine && p.EngineOn) : _lamps.Count;
        _status.Text = _step < 0
            ? _freeFlight ? Text("Listo. Avanza y ajusta el acelerador.", "Ready. Advance and set the throttle.")
                : ignition ? Text("Listo. Encendido sin empuje.", "Ready. Ignition at idle.")
                : Text("Listo. Testigos apagados.", "Ready. Lamps off.")
            : string.Format(result, _step + 1, count) + "\n" + _lastSignals;
        if (_lastRejection is not null)
            _status.Text += "\n" + Text("No se pudo encender: ", "Could not start: ") + _lastRejection;
        _markers.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        // The practice stays at idle. Free flight sends only the player's
        // throttle value to the same simulator; step actions never write it.
        bool destroyed = Flight.Mode == FlightMode.Destroyed;
        Flight.Advance(Math.Min(delta, 0.02));
        if (!destroyed && Flight.Mode == FlightMode.Destroyed)
            Refresh();
        _view.QueueRedraw();
        _markers.QueueRedraw();
    }

    private void DrawLamps()
    {
        DrawnLampCount = 0;
        foreach (var mark in _view.PartMarks)
        {
            if (!_lamps.Contains(mark.PartId))
                continue;
            var center = (mark.Corners[0] + mark.Corners[2]) * 0.5f;
            _markers.DrawCircle(center, 9.0f, new Color(0.04f, 0.12f, 0.16f));
            _markers.DrawCircle(center, 5.0f, Lamp);
            ++DrawnLampCount;
        }
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Exit();
        }
    }

    private void Exit()
    {
        if (IsQueuedForDeletion())
            return;
        QueueFree();
        Exited?.Invoke();
    }
}
