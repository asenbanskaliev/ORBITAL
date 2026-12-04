using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Ors.Game;

/// <summary>Maqueta aislada de Atlas de vuelo. No se conecta al juego ni recibe mandos.</summary>
public partial class PracticeCabinPreview : Control
{
    private const float Margin = 20;
    private const float CardHeight = 406;
    private static readonly Color White = new("#eef5f4");
    private static readonly Color Soft = new("#acbec8");
    private static readonly Color Cyan = new("#83e0df");
    private readonly List<Control> _readables = new();
    private readonly List<Button> _mockButtons = new();
    private Panel _card = null!;
    private Label _heading = null!;
    private Label _warning = null!;
    private Label _speed = null!;
    private Label _height = null!;
    private Label _speedValue = null!;
    private Label _heightValue = null!;
    private Label _turn = null!;
    private Label _fine = null!;
    private Label _status = null!;
    private Label _thrust = null!;
    private Label _thrustValue = null!;
    private Label _clock = null!;
    private Label _clockValue = null!;
    private Label _footnote = null!;
    private bool _es;

    public override void _Ready()
    {
        _es = System.Environment.GetEnvironmentVariable("ORS_CABIN_LANG") != "en";
        MouseFilter = MouseFilterEnum.Ignore;
        _card = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        _card.AddThemeStyleboxOverride("panel", Style("#10202c", "#365662"));
        AddChild(_card);
        _heading = Readable("ATLAS DE VUELO", "FLIGHT ATLAS", 19, White);
        _warning = Readable("MAQUETA · MANDOS SIN EFECTO", "MOCKUP · CONTROLS INACTIVE", 11, Cyan);
        _speed = Readable("VELOCIDAD", "SPEED", 12, Soft);
        _height = Readable("ALTURA · SUPERFICIE", "HEIGHT · SURFACE", 12, Soft);
        _speedValue = Readable("302 m/s", "302 m/s", 21, White);
        _heightValue = Readable("29,70 km", "29.70 km", 21, White);
        _turn = Readable("GIRO", "ROTATION", 12, Soft);
        MockButton("↶   IZQUIERDA", "↶   LEFT");
        MockButton("DERECHA   ↷", "RIGHT   ↷");
        _fine = Readable("Giro fino: no", "Fine turn: off", 13, Soft);
        _status = Readable("Giro: estable · morro: sin alinear", "Rotation: stable · nose: not aligned", 13, White);
        _thrust = Readable("EMPUJE", "THRUST", 12, Soft);
        _thrustValue = Readable("0 %", "0 %", 17, White);
        MockButton("−   BAJAR", "−   DECREASE");
        MockButton("+   SUBIR", "+   INCREASE");
        _clock = Readable("TIEMPO", "TIME", 12, Soft);
        _clockValue = Readable("×1", "×1", 17, Cyan);
        _footnote = Readable("Valores ficticios de ejemplo", "Fictional example readings", 11, Soft);
        Resized += Arrange;
        Arrange();
        if (!string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("ORS_CABIN_EVIDENCE")))
            CheckRendered();
    }

    private static StyleBoxFlat Style(string fill, string border) => new()
    {
        BgColor = new Color(fill), BorderColor = new Color(border),
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7
    };

    private Label Readable(string es, string en, int size, Color color)
    {
        var label = new Label { Text = _es ? es : en, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", size);
        _card.AddChild(label);
        _readables.Add(label);
        return label;
    }

    private void MockButton(string es, string en)
    {
        var button = new Button { Text = _es ? es : en, Disabled = true,
            MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None };
        button.AddThemeStyleboxOverride("disabled", Style("#1e3745", "#426778"));
        button.AddThemeColorOverride("font_disabled_color", White);
        button.AddThemeFontSizeOverride("font_size", 14);
        _card.AddChild(button);
        _mockButtons.Add(button);
    }

    private void Arrange()
    {
        Vector2 viewport = GetViewportRect().Size;
        if (viewport.X < 440 || viewport.Y < 480)
        {
            _card.Hide();
            QueueRedraw();
            return;
        }

        float w = Mathf.Min(332, viewport.X - 2 * Margin);
        float half = (w - 36) / 2;
        _card.Show();
        _card.Position = new Vector2(viewport.X - w - Margin, Margin);
        _card.Size = new Vector2(w, CardHeight);
        Pos(_heading, 14, 9, w - 28, 27);
        Pos(_warning, 14, 38, w - 28, 19);
        Pos(_speed, 14, 68, half, 16);
        Pos(_height, 22 + half, 68, half, 16);
        Pos(_speedValue, 14, 86, half, 28);
        Pos(_heightValue, 22 + half, 86, half, 28);
        Pos(_turn, 14, 125, half, 18);
        Pos(_mockButtons[0], 14, 145, half, 40);
        Pos(_mockButtons[1], 22 + half, 145, half, 40);
        Pos(_fine, 14, 190, w - 28, 18);
        Pos(_status, 14, 214, w - 28, 21);
        Pos(_thrust, 14, 248, half, 18);
        Pos(_thrustValue, 22 + half, 244, half, 23);
        Pos(_mockButtons[2], 14, 270, half, 40);
        Pos(_mockButtons[3], 22 + half, 270, half, 40);
        Pos(_clock, 14, 333, half, 20);
        Pos(_clockValue, 22 + half, 329, half, 24);
        Pos(_footnote, 14, 369, w - 28, 20);
        QueueRedraw();
    }

    private static void Pos(Control control, float x, float y, float w, float h)
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(w, h);
    }

    public override void _Draw()
    {
        Vector2 s = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, s), new Color("#080f19"));
        if (!_card.Visible)
        {
            DrawString(GetThemeDefaultFont(), new Vector2(20, 38),
                _es ? "Amplía la ventana para ver la maqueta" : "Enlarge the window to view the mockup",
                HorizontalAlignment.Left, -1, 16, White);
            return;
        }
        // Una vista neutra, no una nave ni elementos tomados de otro juego.
        Vector2 centre = s * new Vector2(0.42f, 0.49f);
        DrawCircle(centre, 48, new Color("#294d60"), false, 1, true);
        DrawLine(centre + new Vector2(-70, 0), centre + new Vector2(70, 0), new Color("#355c6c"), 1);
        DrawLine(centre + new Vector2(0, -70), centre + new Vector2(0, 70), new Color("#355c6c"), 1);
        DrawString(GetThemeDefaultFont(), centre + new Vector2(-54, 88),
            _es ? "VISTA DE EJEMPLO" : "EXAMPLE VIEW", HorizontalAlignment.Left, -1, 12, Soft);
    }

    private async void CheckRendered()
    {
        var tree = GetTree();
        int h = System.Environment.GetEnvironmentVariable("ORS_CABIN_HEIGHT") == "1080" ? 1080 : 720;
        int w = h * 16 / 9;
        try
        {
            tree.Root.ContentScaleSize = new Vector2I(w, h);
            tree.Root.Size = tree.Root.ContentScaleSize;
            for (int i = 0; i < 7; i++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var box = _card.GetGlobalRect();
            var viewport = GetViewportRect();
            Require(viewport.Size == new Vector2(w, h) && viewport.Encloses(box) && _card.IsVisibleInTree(), "la maqueta no cabe");
            var all = new List<Control>(_readables);
            all.AddRange(_mockButtons);
            for (int i = 0; i < all.Count; i++)
            {
                var control = all[i];
                var bounds = control.GetGlobalRect();
                Require(control.IsVisibleInTree() && box.Encloses(bounds) && control.GetMinimumSize().X <= control.Size.X,
                    "cadena cortada o fuera de la tarjeta");
                for (int j = 0; j < i; j++)
                    Require(!bounds.Intersects(all[j].GetGlobalRect()), "dos elementos se solapan");
            }
            Require(_mockButtons.TrueForAll(x => x.Disabled && x.FocusMode == FocusModeEnum.None)
                && _speedValue.Text == "302 m/s" && _clockValue.Text == "×1", "la maqueta aparenta recibir mandos");
            var image = tree.Root.GetTexture().GetImage();
            string folder = System.Environment.GetEnvironmentVariable("ORS_CABIN_EVIDENCE")!;
            Require(image is not null && image.GetWidth() == w && image.GetHeight() == h, "falta framebuffer a tamaño real");
            Require(image!.GetPixel((int)box.Position.X + 9, (int)box.Position.Y + 9).G > .07f,
                "la tarjeta no se dibujó");
            Require(image.SavePng(Path.Combine(folder, $"{h}p-{(_es ? "es" : "en")}.png")) == Error.Ok,
                "no se guardó la captura");
            GD.Print($"CABINPROTOTYPE OK {h}p {(_es ? "es" : "en")} bounds=True noOverlap=True static=True rendered=True");
            tree.Quit(0);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"CABINPROTOTYPE FAIL {h}p {(_es ? "es" : "en")}: {ex.Message}");
            tree.Quit(1);
        }
    }

    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }
}
