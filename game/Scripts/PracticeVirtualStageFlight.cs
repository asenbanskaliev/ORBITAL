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

// An isolated game session: owns a deep copy, has no GameFlow or save entry,
// and never sends its signals to the simulator, engines or separation system.
internal partial class PracticeVirtualStageFlight : CanvasLayer
{
    private readonly Dictionary<int, int> _assignments = new();
    private readonly HashSet<int> _lamps = new();
    private WorldRenderer _view = null!;
    private Node2D _markers = null!;
    private Label _status = null!;
    private Button _advance = null!;
    private bool _assignedMode;
    private int _step = -1;
    private string _lastSignals = string.Empty;
    private static readonly Color Lamp = new(0.39f, 0.96f, 0.74f);
    internal FlightSimulator Flight { get; private set; } = null!;
    internal IReadOnlySet<int> Lamps => _lamps;
    internal Action? Exited { get; set; }
    internal int DrawnLampCount { get; private set; }

    internal void Configure(Vessel source, IReadOnlyDictionary<int, int> assignments)
    {
        Vessel clone = source.Clone();
        foreach (var part in clone.Parts.Where(p => p.Attached && (p.IsEngine || p.Definition.IsDecoupler)))
        {
            int target = assignments[part.Id];
            _assignments.Add(part.Id, target);
            _assignedMode |= target != part.StageIndex;
        }
        var system = DefaultSolarSystem.Create();
        var body = system.Require("Earth");
        Flight = new FlightSimulator(system, clone, body,
            new OrbitalState(0, new Vec2d(body.Radius + 100_000.0, 0), Vec2d.Zero));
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
        column.AddChild(new Label { Text = Text("Práctica de vuelo · testigos virtuales", "Flight practice · virtual lamps") });
        column.AddChild(new Label
        {
            Name = "PracticeVirtualStageMode",
            Text = _assignedMode ? Text("Orden: propuesta manual", "Order: manual proposal")
                : Text("Orden: automático", "Order: automatic"),
        });
        column.AddChild(new Label
        {
            Text = Text("Sin empuje, separación ni guardado.", "No thrust, separation or save."),
        });
        _status = new Label { Name = "PracticeVirtualStageStatus" };
        _status.AddThemeColorOverride("font_color", Lamp);
        column.AddChild(_status);
        _advance = new Button { Name = "PracticeVirtualStageNext", FocusMode = Control.FocusModeEnum.None };
        _advance.Pressed += AdvanceLamps;
        column.AddChild(_advance);
        var close = new Button
        {
            Name = "PracticeVirtualStageExit", FocusMode = Control.FocusModeEnum.None,
            Text = Text("Volver al editor", "Return to editor"),
        };
        close.Pressed += Exit;
        column.AddChild(close);
        Refresh();
    }

    private void AdvanceLamps()
    {
        if (_step + 1 == Flight.Vessel.Stages.Count)
        {
            _step = -1;
            _lamps.Clear();
            _lastSignals = string.Empty;
        }
        else
        {
            ++_step;
            var targets = Flight.Vessel.Parts
                .Where(p => _assignments.TryGetValue(p.Id, out int step) && step == _step).ToArray();
            foreach (var target in targets)
                _lamps.Add(target.Id);
            _lastSignals = targets.Length == 0 ? Text("sin nuevas señales", "no new signals")
                : string.Join(", ", targets.Take(2).Select(p => p.Definition.DisplayName));
            if (targets.Length > 2)
                _lastSignals += $" (+{targets.Length - 2})";
        }
        Refresh();
    }

    private void Refresh()
    {
        _advance.Text = _step + 1 == Flight.Vessel.Stages.Count
            ? Text("Apagar testigos y reiniciar", "Clear lamps and restart")
            : Text("Avanzar paso de práctica", "Advance practice step");
        _status.Text = _step < 0
            ? Text("Listo. Testigos apagados.", "Ready. Lamps off.")
            : string.Format(Text("Paso {0}: {1} testigos encendidos", "Step {0}: {1} lamps on"), _step + 1, _lamps.Count) + "\n" + _lastSignals;
        _markers.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        // The unpowered game flight runs identically at each control setting;
        // the practice command only changes the independent lamps above.
        Flight.Advance(Math.Min(delta, 0.02));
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
