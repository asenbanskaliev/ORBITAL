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
                    _mapBrowser.ManualControls.TryHoldPointer(input, command, zone, atlas: command is PracticeManualCommand.Left or PracticeManualCommand.Right);
            },
            Cancel = _mapBrowser.ManualControls.Cancel,
            Read = ReadAtlasDirections,
            ReadFineOwner = () => CanShowAtlasFlightDial
                ? _mapBrowser.PracticeCard.ReadLunarFlightReference(_sim) : null,
            CanToggleFine = () => _mapBrowser.ManualControls.ReadHeld() is null,
            ReadInstruments = () => (_throttle, _sim.Altitude, _sim.RigidBody.Velocity.Magnitude)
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

    private AtlasDirectionSample ReadAtlasDirections()
    {
        var body = _sim.RigidBody;
        double nose = body.Angle + Math.PI / 2;
        if (!double.IsFinite(nose))
            return default;
        double? motion = body.Velocity.SqrMagnitude > 0 && double.IsFinite(body.Velocity.SqrMagnitude)
            ? body.Velocity.AngleRadians - nose : null;
        var node = _mapBrowser.PracticeCard.ReadLunarFlightReference(_sim);
        double? preview = node is not null && node.BurnDirection.SqrMagnitude > 0
            && double.IsFinite(node.BurnDirection.SqrMagnitude) ? node.BurnDirection.AngleRadians - nose : null;
        return new(motion, preview, node is null ? null : node.Time - _sim.Time,
            Math.Abs(_turn) > 0.001, body.AngularVelocity);
    }
}

internal readonly record struct AtlasDirectionSample(double? Motion, double? Preview,
    double? Remaining, bool Held, double Spin);

/// <summary>Presentación del rumbo del mismo mando manual ya conectado a la partida.</summary>
internal partial class FlightAtlasDial : Control
{
    internal Func<bool> Allowed { get; set; } = null!;
    internal Action<bool> Present { get; set; } = null!;
    internal Action<InputEvent, PracticeManualCommand, Control> Hold { get; set; } = null!;
    internal Action Cancel { get; set; } = null!;
    internal Func<AtlasDirectionSample> Read { get; set; } = null!;
    internal Func<object?> ReadFineOwner { get; set; } = null!;
    internal Func<bool> CanToggleFine { get; set; } = null!;
    internal Button FineTurn { get; private set; } = null!;
    private object? _fineOwner;

    internal double ReadHeldTurnStrength()
    {
        if (_fineOwner is null)
            return 1;
        if (ReferenceEquals(_fineOwner, ReadFineOwner()))
            return 0.25;
        _fineOwner = null;
        Cancel();
        return 0;
    }
    internal Button Left { get; private set; } = null!;
    internal Button Right { get; private set; } = null!;
    internal Func<(double Throttle, double Altitude, double Speed)> ReadInstruments { get; set; } = null!;
    internal Button ThrustLess { get; private set; } = null!;
    internal Button ThrustMore { get; private set; } = null!;
    private Label _thrust = null!;
    private Label _numbers = null!;
    internal Label Hint { get; private set; } = null!;
    internal Label TurnTitle { get; private set; } = null!;
    private bool _shown;
    private AtlasDirectionSample _directions;
    internal double? VisiblePreview => _directions.Preview;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(304, 103);
        Left = Rim("AtlasTurnLeft", new Rect2(13, 16, 68, 66), PracticeManualCommand.Left);
        Right = Rim("AtlasTurnRight", new Rect2(223, 16, 68, 66), PracticeManualCommand.Right);
        Hint = new Label { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(5, 71), Size = new Vector2(294, 23) };
        Hint.AddThemeFontSizeOverride("font_size", 14);
        Hint.AddThemeColorOverride("font_color", new Color("#edf6f9"));
        AddChild(Hint);
        TurnTitle = InstrumentLabel(new Vector2(87, 33), 130);
        TurnTitle.Name = "AtlasTurnTitle";
        TurnTitle.AddThemeFontSizeOverride("font_size", 17);
        FineTurn = new Button { Name = "AtlasFineTurn", ToggleMode = true,
            Position = new Vector2(213, 74), Size = new Vector2(82, 25),
            MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false };
        FineTurn.AddThemeFontSizeOverride("font_size", 13);
        FineTurn.Pressed += () =>
        {
            if (CanToggleFine() && ReadFineOwner() is { } owner)
                _fineOwner = ReferenceEquals(_fineOwner, owner) ? null : owner;
            FineTurn.SetPressedNoSignal(_fineOwner is not null);
        };
        AddChild(FineTurn);
        _thrust = InstrumentLabel(new Vector2(-208, 8), 188);
        _numbers = InstrumentLabel(new Vector2(-208, 79), 188);
        ThrustLess = ThrustButton("−", -208, PracticeManualCommand.Less);
        ThrustMore = ThrustButton("+", -111, PracticeManualCommand.More);
        Hide();
    }

    private Label InstrumentLabel(Vector2 position, int width)
    {
        var label = new Label { Position = position, Size = new Vector2(width, 24),
            MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeColorOverride("font_color", new Color("#d7ebf1"));
        label.AddThemeFontSizeOverride("font_size", 14);
        AddChild(label);
        return label;
    }

    private Button ThrustButton(string text, float x, PracticeManualCommand command)
    {
        var button = new Button { Text = text, Position = new Vector2(x, 32), Size = new Vector2(91, 44),
            FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false };
        AddChild(button);
        button.GuiInput += input => Hold(input, command, button);
        return button;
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
            {
                Cancel();
                _fineOwner = null;
            }
            _shown = shown;
            Visible = shown;
            Present(shown);
        }
        if (!shown)
            return;
        var viewport = GetViewportRect().Size;
        Position = new Vector2((viewport.X - Size.X) / 2, viewport.Y - 135);
        var (throttle, altitude, speed) = ReadInstruments();
        _thrust.Text = LunarPracticeGuide.Text("EMPUJE ", "THRUST ")
            + PracticeManualControls.ThrottlePercent(throttle).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        _numbers.Text = LunarPracticeGuide.Text("ALT ", "ALT ") + (altitude / 1000).ToString("0.#") + " km · "
            + speed.ToString("0") + " m/s";
        ThrustLess.TooltipText = LunarPracticeGuide.Text("Menos empuje", "Less thrust");
        ThrustMore.TooltipText = LunarPracticeGuide.Text("Más empuje", "More thrust");
        Left.TooltipText = LunarPracticeGuide.Text("Mantén para girar a la izquierda", "Hold to turn left");
        Right.TooltipText = LunarPracticeGuide.Text("Mantén para girar a la derecha", "Hold to turn right");
        var next = Read();
        TurnTitle.Text = LunarPracticeGuide.Text("Giro", "Turn");
        TurnTitle.Visible = next.Preview is null;
        RefreshHint(next);
        var owner = ReadFineOwner();
        if (_fineOwner is not null && !ReferenceEquals(_fineOwner, owner))
        {
            Cancel();
            _fineOwner = null;
        }
        FineTurn.Visible = owner is not null;
        FineTurn.Text = _fineOwner is null ? LunarPracticeGuide.Text("Fino: no", "Fine: off")
            : LunarPracticeGuide.Text("Fino: sí", "Fine: on");
        FineTurn.TooltipText = LunarPracticeGuide.Text("Giro fino al mantener pulsada una flecha",
            "Fine turn while holding an arrow");
        FineTurn.SetPressedNoSignal(_fineOwner is not null);
        Hint.Size = new Vector2(FineTurn.Visible ? 203 : 294, 23);
        Hint.AddThemeFontSizeOverride("font_size", FineTurn.Visible ? 12 : 14);
        if (next.Preview != _directions.Preview
            || (next.Remaining is <= 0) != (_directions.Remaining is <= 0))
            QueueRedraw();
        _directions = next;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && _fineOwner is not null)
        {
            _fineOwner = null;
            Cancel();
        }
    }

    private void RefreshHint(AtlasDirectionSample sample)
    {
        string text;
        if (sample.Remaining is <= 0)
            text = LunarPracticeGuide.Text("Referencia vencida · no aplicada", "Expired reference · not applied");
        else if (sample.Remaining is double remaining && sample.Preview is double preview)
        {
            string alignment = PracticePreviewBearing.AlignedDot((float)Math.Cos(preview))
                ? LunarPracticeGuide.Text("Alineado", "Aligned")
                : LunarPracticeGuide.Text("Sin alinear", "Not aligned");
            string direction = sample.Spin > 0 ? " ↻" : sample.Spin < 0 ? " ↺" : string.Empty;
            string turn = sample.Held ? LunarPracticeGuide.Text("Giro pulsado", "Turn held") + direction
                : !double.IsFinite(sample.Spin) ? LunarPracticeGuide.Text("Giro: —", "Turn: —")
                : sample.Spin == 0 ? LunarPracticeGuide.Text("Sin giro", "Stopped")
                : sample.Spin > 0 ? LunarPracticeGuide.Text("Suelto, gira ↻", "Released, turns ↻")
                : LunarPracticeGuide.Text("Suelto, gira ↺", "Released, turns ↺");
            text = $"{alignment} · {turn} · {Math.Ceiling(remaining):0} s";
        }
        else
            text = GameFlow.Settings.AtlasDialUsed ? string.Empty
                : LunarPracticeGuide.Text("Mantén pulsada una flecha para girar", "Hold an arrow to turn");
        Hint.Text = text;
        Hint.Visible = text.Length != 0;
    }

    public override void _Draw()
    {
        DrawStyleBox(new StyleBoxFlat { BgColor = new Color("#0c1825"), BorderColor = new Color("#35566b"),
            BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = 15, CornerRadiusTopRight = 15, CornerRadiusBottomLeft = 15,
            CornerRadiusBottomRight = 15 }, new Rect2(-220, 0, 758, 103));
        Vector2 center = new(152, 52), oval = new(149, 49);
        var lilac = new Color("#c3a6ef");
        // Caducada: queda como referencia histórica de comparación, no como propuesta vigente.
        var previewInk = _directions.Remaining is <= 0 ? new Color("#817a8a") : lilac;
        var rim = new Color("#8eaabb");
        DrawColoredPolygon(Arc(center, oval, 0, MathF.Tau, 64, closed: false), new Color("#121f2d"));
        DrawPolyline(Arc(center, oval, 0, MathF.Tau, 64), new Color("#487488"), 1.5f, true);
        DrawPolyline(Arc(center, new Vector2(108, 32), 3.53f, 5.89f, 32), new Color("#2b4c61"), 1.2f, true);
        // En vuelo normal sólo quedan los mandos. El mapa conserva la trayectoria.
        // Durante la guía, una marca de referencia se compara con el centro fijo.
        if (_directions.Preview is double preview)
        {
            DrawLine(new Vector2(152, 22), new Vector2(152, 58), new Color("#8eaabb"), 2, true);
            Vector2 p = Pin(preview);
            for (int i = 0; i < 4; i++)
                DrawArc(p, 9, i * Mathf.Pi * .5f, i * Mathf.Pi * .5f + .89f, 6, previewInk, 1.9f, true);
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
