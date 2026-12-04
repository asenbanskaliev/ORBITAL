using System;
using Godot;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private FlightAtlasDial _atlasFlightDial = null!;

    private bool CanShowAtlasFlightDial => CanUsePracticeManual && _sim.Mode == FlightMode.Physics
        && _sim.CurrentBody.CodeName == "Moon" && GetViewportRect().Size is { X: >= 960, Y: >= 550 };

    private void InstallAtlasFlightDial()
    {
        _atlasFlightDial = new FlightAtlasDial
        {
            Allowed = () => CanShowAtlasFlightDial,
            Present = SetAtlasPresentation,
            Hold = (input, command, zone) =>
            {
                if (CanShowAtlasFlightDial)
                    _mapBrowser.ManualControls.TryHoldPointer(input, command, zone, atlas: true);
            },
            Cancel = _mapBrowser.ManualControls.Cancel,
            Read = ReadAtlasDirections
        };
        _hud.AddChild(_atlasFlightDial);
    }

    private void SetAtlasPresentation(bool visible)
    {
        _mapBrowser.ManualControls.UseAtlasPresentation(visible);
        _hud.ShowKeyboardHintsWithAtlas(visible);
        // The old separate orientation legend remains available in the fallback.
        _mapBrowser.LunarDeparture.Modulate = visible ? new Color(1, 1, 1, 0) : Colors.White;
    }

    private (double? Motion, double? Preview) ReadAtlasDirections()
    {
        var body = _sim.RigidBody;
        double nose = body.Angle + Math.PI / 2;
        if (!double.IsFinite(nose))
            return (null, null);
        double? motion = body.Velocity.SqrMagnitude > 0 && double.IsFinite(body.Velocity.SqrMagnitude)
            ? body.Velocity.AngleRadians - nose : null;
        var node = _mapBrowser.PracticeCard.ReadLunarFlightReference(_sim);
        double? preview = node is not null && node.Time > _sim.Time && node.BurnDirection.SqrMagnitude > 0
            && double.IsFinite(node.BurnDirection.SqrMagnitude) ? node.BurnDirection.AngleRadians - nose : null;
        return (motion, preview);
    }
}

/// <summary>Presentación del rumbo del mismo mando manual ya conectado a la partida.</summary>
internal partial class FlightAtlasDial : Control
{
    internal Func<bool> Allowed { get; set; } = null!;
    internal Action<bool> Present { get; set; } = null!;
    internal Action<InputEvent, PracticeManualCommand, Control> Hold { get; set; } = null!;
    internal Action Cancel { get; set; } = null!;
    internal Func<(double? Motion, double? Preview)> Read { get; set; } = null!;
    internal Button Left { get; private set; } = null!;
    internal Button Right { get; private set; } = null!;
    internal Label Hint { get; private set; } = null!;
    private bool _shown;
    private (double? Motion, double? Preview) _directions;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(304, 103);
        Left = Rim("AtlasTurnLeft", new Rect2(13, 16, 68, 66), PracticeManualCommand.Left);
        Right = Rim("AtlasTurnRight", new Rect2(223, 16, 68, 66), PracticeManualCommand.Right);
        Hint = new Label { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(57, 67), Size = new Vector2(190, 23) };
        Hint.AddThemeFontSizeOverride("font_size", 14);
        Hint.AddThemeColorOverride("font_color", new Color("#edf6f9"));
        AddChild(Hint);
        Hide();
    }

    private Button Rim(string name, Rect2 box, PracticeManualCommand command)
    {
        var entry = new Button { Name = name, Position = box.Position, Size = box.Size, Flat = true,
            SelfModulate = new Color(1, 1, 1, 0), FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false };
        AddChild(entry);
        entry.GuiInput += input => Hold(input, command, entry);
        return entry;
    }

    public override void _Process(double delta)
    {
        bool shown = Allowed();
        if (_shown != shown)
        {
            if (!shown)
                Cancel();
            _shown = shown;
            Visible = shown;
            Present(shown);
        }
        if (!shown)
            return;
        var viewport = GetViewportRect().Size;
        Position = new Vector2((viewport.X - Size.X) / 2, viewport.Y - 135);
        Hint.Text = LunarPracticeGuide.Text("Mantén un lado para girar", "Hold either side to turn");
        Left.TooltipText = LunarPracticeGuide.Text("Mantén para girar a la izquierda", "Hold to turn left");
        Right.TooltipText = LunarPracticeGuide.Text("Mantén para girar a la derecha", "Hold to turn right");
        Hint.Visible = !GameFlow.Settings.AtlasDialUsed;
        var next = Read();
        if (next != _directions)
        {
            _directions = next;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        Vector2 center = new(152, 52), oval = new(149, 49);
        var white = new Color("#eef8ff");
        var cyan = new Color("#64ebe8");
        var lilac = new Color("#c3a6ef");
        var rim = new Color("#8eaabb");
        DrawColoredPolygon(Arc(center, oval, 0, MathF.Tau, 64, closed: false), new Color("#121f2d"));
        DrawPolyline(Arc(center, oval, 0, MathF.Tau, 64), new Color("#487488"), 1.5f, true);
        DrawPolyline(Arc(center, new Vector2(108, 32), 3.53f, 5.89f, 32), new Color("#2b4c61"), 1.2f, true);
        DrawLine(new Vector2(152, 34), new Vector2(152, 65), new Color("#36566a"), 1);
        DrawColoredPolygon(new[] { new Vector2(152, 14), new Vector2(161, 31), new Vector2(143, 31) }, white);
        if (_directions.Motion is double motion)
        {
            Vector2 p = Pin(motion);
            DrawColoredPolygon(new[] { p + new Vector2(0, -7), p + new Vector2(7, 0),
                p + new Vector2(0, 7), p + new Vector2(-7, 0) }, cyan);
        }
        if (_directions.Preview is double preview)
        {
            Vector2 p = Pin(preview);
            for (int i = 0; i < 4; i++)
                DrawArc(p, 9, i * Mathf.Pi * .5f, i * Mathf.Pi * .5f + .89f, 6, lilac, 1.9f, true);
        }
        DrawPolyline(Arc(center, new Vector2(129, 34), 2.29f, 3.94f, 24), rim, 2.4f, true);
        DrawPolyline(Arc(center, new Vector2(129, 34), -.80f, .85f, 24), rim, 2.4f, true);
        DrawLine(new Vector2(67, 22), new Vector2(58, 26), rim, 2, true);
        DrawLine(new Vector2(58, 26), new Vector2(59, 34), rim, 2, true);
        DrawLine(new Vector2(237, 22), new Vector2(246, 26), rim, 2, true);
        DrawLine(new Vector2(246, 26), new Vector2(245, 34), rim, 2, true);

        static Vector2 Pin(double angle) => new(152 + 55 * (float)Math.Sin(angle), 48 - 13 * (float)Math.Cos(angle));
    }

    private static Vector2[] Arc(Vector2 center, Vector2 radius, float start, float end, int count, bool closed = true)
    {
        var points = new Vector2[count + (closed ? 1 : 0)];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = start + (end - start) * i / count;
            points[i] = center + new Vector2(MathF.Cos(angle) * radius.X, MathF.Sin(angle) * radius.Y);
        }
        return points;
    }
}
