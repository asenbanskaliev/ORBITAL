using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Ors.Game;

/// <summary>Maqueta aislada de Atlas de vuelo. No se conecta a una partida.</summary>
public partial class PracticeCabinPreview : Control
{
    private static readonly Color White = new("#edf6f9");
    private static readonly Color Soft = new("#a8c3cf");
    private static readonly Color Cyan = new("#83e0df");
    private static readonly Color Amber = new("#f6ca8b");
    private readonly List<(Control Item, Panel Owner)> _elements = new();
    private readonly List<Panel> _panels = new();
    private readonly List<Button> _mockButtons = new();
    private Panel _dock = null!;
    private Panel _directionStrip = null!;
    private Panel _speed = null!;
    private Panel _height = null!;
    private Panel _map = null!;
    private Panel _thrust = null!;
    private Panel _clock = null!;
    private Label _announcement = null!;
    private Rect2 _shipBounds;
    private bool _es;
    private bool _fits;

    private string Tr(string es, string en) => _es ? es : en;

    public override void _Ready()
    {
        _es = System.Environment.GetEnvironmentVariable("ORS_CABIN_LANG") != "en";
        MouseFilter = MouseFilterEnum.Ignore;
        _announcement = LabelAt(this, Tr("ATLAS DE VUELO  /  MAQUETA", "FLIGHT ATLAS  /  MOCKUP"), 14, Soft,
            new Rect2(0, 0, 326, 23), center: true);
        _speed = Deck();
        Readout(_speed, Tr("VELOCIDAD", "SPEED"), "302 m/s");
        _height = Deck();
        Readout(_height, Tr("ALTURA · SUPERFICIE", "HEIGHT · SURFACE"), Tr("29,70 km", "29.70 km"));
        _map = Deck();
        Inside(_map, Tr("◇  MAPA", "◇  MAP"), 14, White, new Rect2(0, 2, 132, 33), center: true);

        _directionStrip = Deck();
        Direction(0, Tr("MORRO", "NOSE"), White, false);
        Direction(1, Tr("MOVIMIENTO", "MOTION"), Cyan, false);
        Direction(2, Tr("PROPUESTA", "PREVIEW"), Cyan, true);
        _dock = Deck();
        ButtonAt(_dock, Tr("↶   GIRAR IZQ.", "↶   TURN LEFT"), new Rect2(12, 12, 198, 52), "turn");
        ButtonAt(_dock, Tr("GIRO FINO", "FINE TURN"), new Rect2(227, 16, 156, 44), "fine");
        ButtonAt(_dock, Tr("GIRAR DER.   ↷", "TURN RIGHT   ↷"), new Rect2(400, 12, 198, 52), "turn");

        _thrust = Deck();
        Inside(_thrust, Tr("EMPUJE", "THRUST"), 12, Soft, new Rect2(10, 6, 88, 19));
        Inside(_thrust, "0 %", 14, Amber, new Rect2(99, 5, 55, 21), center: true);
        ButtonAt(_thrust, "−", new Rect2(10, 28, 64, 32), "thrust");
        ButtonAt(_thrust, "+", new Rect2(88, 28, 64, 32), "thrust");

        _clock = Deck();
        Inside(_clock, Tr("TIEMPO", "TIME"), 12, Soft, new Rect2(10, 5, 88, 19));
        Inside(_clock, "×1", 23, Cyan, new Rect2(10, 27, 55, 32));
        Inside(_clock, Tr("REAL", "REAL"), 11, Soft, new Rect2(68, 31, 70, 19));

        Resized += Arrange;
        Arrange();
        if (!string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("ORS_CABIN_EVIDENCE")))
            CheckRendered();
    }

    private static StyleBoxFlat Style(string fill, string border, int radius = 11) => new()
    {
        BgColor = new Color(fill), BorderColor = new Color(border),
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius
    };

    private Panel Deck()
    {
        var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", Style("#111e2b", "#394c5d"));
        AddChild(panel);
        _panels.Add(panel);
        return panel;
    }

    private static Label LabelAt(Control owner, string text, int size, Color ink, Rect2 box, bool center = false)
    {
        var item = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left };
        item.AddThemeColorOverride("font_color", ink);
        item.AddThemeFontSizeOverride("font_size", size);
        owner.AddChild(item);
        Place(item, box);
        return item;
    }

    private void Inside(Panel owner, string text, int size, Color ink, Rect2 box, bool center = false)
        => _elements.Add((LabelAt(owner, text, size, ink, box, center), owner));

    private void Readout(Panel owner, string title, string data)
    {
        Inside(owner, title, 12, Soft, new Rect2(10, 5, 151, 19));
        Inside(owner, data, 21, White, new Rect2(10, 25, 151, 32));
    }

    private void ButtonAt(Panel owner, string text, Rect2 box, string group)
    {
        var button = new Button { Text = text, Disabled = true,
            MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None };
        button.AddThemeStyleboxOverride("disabled", group switch
        {
            "fine" => Style("#223d4a", "#447d8c", 8),
            "thrust" => Style("#292725", "#695444", 8),
            _ => Style("#223445", "#49667c", 8)
        });
        button.AddThemeColorOverride("font_disabled_color", group == "thrust" ? Amber : White);
        button.AddThemeFontSizeOverride("font_size", group == "turn" ? 16 : 13);
        owner.AddChild(button);
        Place(button, box);
        _elements.Add((button, owner));
        _mockButtons.Add(button);
    }

    private void Direction(int index, string label, Color color, bool dashed)
    {
        int x = 13 + index * 196;
        Inside(_directionStrip, label, 12, color, new Rect2(x, 5, 125, 28));
        var glyph = new AtlasDirectionGlyph { Ink = color, Dashed = dashed, MouseFilter = MouseFilterEnum.Ignore };
        _directionStrip.AddChild(glyph);
        Place(glyph, new Rect2(x + 128, 6, 48, 26));
        _elements.Add((glyph, _directionStrip));
    }

    private static void Place(Control item, Rect2 box)
    {
        item.Position = box.Position;
        item.Size = box.Size;
    }

    private void Arrange()
    {
        var v = GetViewportRect().Size;
        _fits = v.X >= 1100 && v.Y >= 650;
        foreach (Panel panel in _panels)
            panel.Visible = _fits;
        _announcement.Text = _fits ? Tr("ATLAS DE VUELO  /  MAQUETA · MANDOS INACTIVOS", "FLIGHT ATLAS  /  MOCKUP · CONTROLS INACTIVE")
            : Tr("Amplía la ventana para ver la maqueta", "Enlarge the window to view the mockup");
        Place(_announcement, new Rect2((v.X - 410) / 2, 26, 410, 25));
        if (!_fits)
        {
            QueueRedraw();
            return;
        }

        float middle = v.X / 2;
        float dockTop = v.Y - 108;
        Place(_dock, new Rect2(middle - 305, dockTop, 610, 76));
        Place(_directionStrip, new Rect2(middle - 305, dockTop - 55, 610, 40));
        Place(_speed, new Rect2(38, v.Y * 0.29f, 171, 62));
        Place(_height, new Rect2(38, v.Y * 0.29f + 73, 171, 62));
        Place(_map, new Rect2(v.X - 170, 29, 132, 37));
        Place(_thrust, new Rect2(38, dockTop + 5, 162, 66));
        Place(_clock, new Rect2(v.X - 200, dockTop + 5, 162, 66));
        _shipBounds = new Rect2(middle - 44, v.Y * 0.44f - 66, 88, 132);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 v = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, v), new Color("#070f1b"));
        if (!_fits)
            return;
        // Geometría propia, estática. No simula una nave ni usa un arte externo.
        for (int i = 0; i < 90; i++)
        {
            float xx = (19 + (i * 317) % 1701) / 1730f;
            float yy = (11 + (i * 211) % 929) / 955f;
            DrawCircle(new Vector2(v.X * xx, v.Y * yy), i % 13 == 0 ? 1f : 0.55f, new Color("#526d88"));
        }
        Vector2 c = _shipBounds.GetCenter();
        DrawCircle(c, 66, new Color("#294b61"), false, 1, true);
        DrawColoredPolygon(new[] { c + new Vector2(0, -54), c + new Vector2(15, -30),
            c + new Vector2(15, 38), c + new Vector2(-15, 38), c + new Vector2(-15, -30) }, new Color("#b8cddd"));
        DrawRect(new Rect2(c + new Vector2(-7, -23), new Vector2(14, 13)), new Color("#315d77"));
        DrawRect(new Rect2(c + new Vector2(-14, 39), new Vector2(28, 7)), new Color("#40596f"));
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
            var viewport = GetViewportRect();
            Rect2 dock = _dock.GetGlobalRect(), reference = _directionStrip.GetGlobalRect();
            Require(_fits && viewport.Size == new Vector2(w, h) && viewport.Encloses(_announcement.GetGlobalRect()), "la maqueta no cabe");
            Require(Math.Abs(dock.GetCenter().X - w / 2f) < 1 && Math.Abs(reference.GetCenter().X - w / 2f) < 1
                && h - dock.End.Y is > 24 and < 48 && reference.End.Y + 12 < dock.Position.Y
                && _shipBounds.End.Y < reference.Position.Y, "el muelle o la referencia no están centrados abajo");
            for (int i = 0; i < _panels.Count; i++)
            {
                Rect2 bounds = _panels[i].GetGlobalRect();
                Require(_panels[i].IsVisibleInTree() && viewport.Encloses(bounds) && !bounds.Intersects(_shipBounds),
                    "grupo fuera de pantalla o encima de la nave de ejemplo");
                for (int j = 0; j < i; j++)
                    Require(!bounds.Intersects(_panels[j].GetGlobalRect()), "dos grupos se solapan");
            }
            for (int i = 0; i < _elements.Count; i++)
            {
                var (item, owner) = _elements[i];
                var bounds = item.GetGlobalRect();
                Require(item.IsVisibleInTree() && owner.GetGlobalRect().Encloses(bounds)
                    && item.GetMinimumSize().X <= item.Size.X, "texto cortado o fuera de su grupo");
                for (int j = 0; j < i; j++)
                    if (_elements[j].Owner == owner)
                        Require(!bounds.Intersects(_elements[j].Item.GetGlobalRect()),
                            $"dos elementos se solapan: {Describe(item)} {bounds}, {Describe(_elements[j].Item)} {_elements[j].Item.GetGlobalRect()}");
            }
            Require(_mockButtons.TrueForAll(x => x.Disabled && x.FocusMode == FocusModeEnum.None),
                "la maqueta aparenta recibir mandos");
            var image = tree.Root.GetTexture().GetImage();
            string folder = System.Environment.GetEnvironmentVariable("ORS_CABIN_EVIDENCE")!;
            Require(image is not null && image.GetWidth() == w && image.GetHeight() == h, "falta framebuffer a tamaño real");
            Require(image!.GetPixel((int)dock.Position.X + 5, (int)dock.Position.Y + 30).G > .08f,
                "el muelle no se dibujó");
            Require(image.SavePng(Path.Combine(folder, $"{h}p-{(_es ? "es" : "en")}.png")) == Error.Ok,
                "no se guardó la captura");
            GD.Print($"CABINPROTOTYPE OK {h}p {(_es ? "es" : "en")} bounds=True noOverlap=True static=True rendered=True bottomCentered=True shipClear=True");
            tree.Quit(0);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"CABINPROTOTYPE FAIL {h}p {(_es ? "es" : "en")}: {ex.Message}");
            tree.Quit(1);
        }
    }

    private static string Describe(Control control) => control switch
    {
        Label label => label.Text,
        Button button => button.Text,
        _ => control.GetType().Name
    };

    private static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }
}

internal partial class AtlasDirectionGlyph : Control
{
    internal Color Ink { get; init; }
    internal bool Dashed { get; init; }

    public override void _Draw()
    {
        if (Dashed)
        {
            for (int x = 3; x < 33; x += 9)
                DrawLine(new Vector2(x, 13), new Vector2(x + 5, 13), Ink, 1.8f, true);
        }
        else
            DrawLine(new Vector2(3, 13), new Vector2(33, 13), Ink, 1.8f, true);
        DrawLine(new Vector2(28, 8), new Vector2(34, 13), Ink, 1.8f, true);
        DrawLine(new Vector2(34, 13), new Vector2(28, 18), Ink, 1.8f, true);
    }
}
