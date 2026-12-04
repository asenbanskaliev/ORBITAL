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
    private AtlasOrientationMock _disk = null!;
    private Label _hint = null!;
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

        _disk = new AtlasOrientationMock {
            ProposalShown = System.Environment.GetEnvironmentVariable("ORS_DISK_PROPOSAL") != "0",
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_disk);
        _hint = LabelAt(this, Tr("Mantén un lado para girar", "Hold either side to turn"), 14, White,
            new Rect2(0, 0, 270, 23), center: true);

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

    private static void Place(Control item, Rect2 box)
    {
        item.Position = box.Position;
        item.Size = box.Size;
    }

    private void Arrange()
    {
        var v = GetViewportRect().Size;
        _fits = v.X >= 960 && v.Y >= 550;
        _disk.Visible = _fits;
        _hint.Visible = _fits;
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
        float readingTop = v.Y < 650 ? 91 : v.Y * 0.28f;
        Place(_speed, new Rect2(38, readingTop, 171, 62));
        Place(_height, new Rect2(38, readingTop + 73, 171, 62));
        Place(_map, new Rect2(v.X - 170, 29, 132, 37));
        Place(_disk, new Rect2(middle - 92, v.Y - 228, 184, 184));
        Place(_hint, new Rect2(middle - 135, v.Y - 35, 270, 23));
        Place(_thrust, new Rect2(38, v.Y - 103, 162, 66));
        Place(_clock, new Rect2(v.X - 200, v.Y - 103, 162, 66));
        _shipBounds = new Rect2(middle - 44, v.Y * 0.41f - 66, 88, 132);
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
        int h = System.Environment.GetEnvironmentVariable("ORS_CABIN_HEIGHT") switch
        {
            "1080" => 1080,
            "576" => 576,
            _ => 720
        };
        int w = h * 16 / 9;
        try
        {
            tree.Root.ContentScaleSize = new Vector2I(w, h);
            tree.Root.Size = tree.Root.ContentScaleSize;
            for (int i = 0; i < 7; i++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var viewport = GetViewportRect();
            Rect2 disk = _disk.GetGlobalRect(), hint = _hint.GetGlobalRect();
            Require(_fits && viewport.Size == new Vector2(w, h) && viewport.Encloses(_announcement.GetGlobalRect()), "la maqueta no cabe");
            Require(viewport.Encloses(disk) && _disk.IsVisibleInTree() && viewport.Encloses(hint)
                && Math.Abs(disk.GetCenter().X - w / 2f) < 1 && h - disk.End.Y is > 32 and < 50
                && disk.End.Y + 5 < hint.Position.Y && _shipBounds.End.Y < disk.Position.Y,
                "el disco no está centrado abajo o tapa la nave");
            var left = _disk.LeftRim;
            var right = _disk.RightRim;
            Require(left.Size.X >= 52 && left.Size.Y >= 80 && right.Size == left.Size && !left.Intersects(right)
                && _hint.Text == Tr("Mantén un lado para girar", "Hold either side to turn"),
                "las zonas o el aviso no comunican la acción");
            for (int i = 0; i < _panels.Count; i++)
            {
                Rect2 bounds = _panels[i].GetGlobalRect();
                Require(_panels[i].IsVisibleInTree() && viewport.Encloses(bounds) && !bounds.Intersects(_shipBounds) && !bounds.Intersects(disk) && !bounds.Intersects(hint),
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
            Require(CountInk(image!, disk, new Rect2(78, 18, 30, 26), 0) > 8
                && CountInk(image, disk, new Rect2(117, 44, 35, 31), 1) > 8,
                "morro o movimiento no aparece en la captura");
            int proposedInk = CountInk(image, disk, new Rect2(35, 38, 32, 31), 2);
            Require(_disk.ProposalShown ? proposedInk > 5 : proposedInk == 0,
                "la propuesta no se distingue o se dibuja sin estar presente");
            string mode = _disk.ProposalShown ? "with-preview" : "without-preview";
            Require(image.SavePng(Path.Combine(folder, $"{h}p-{(_es ? "es" : "en")}-{mode}.png")) == Error.Ok,
                "no se guardó la captura");
            GD.Print($"CABINPROTOTYPE OK {h}p {(_es ? "es" : "en")} bounds=True noOverlap=True static=True rendered=True bottomCentered=True shipClear=True disk=True rim=True preview={mode}");
            tree.Quit(0);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"CABINPROTOTYPE FAIL {h}p {(_es ? "es" : "en")}: {ex.Message}");
            tree.Quit(1);
        }
    }

    private static int CountInk(Image image, Rect2 disk, Rect2 local, int kind)
    {
        int count = 0;
        int x0 = (int)(disk.Position.X + local.Position.X), y0 = (int)(disk.Position.Y + local.Position.Y);
        for (int y = y0; y < y0 + (int)local.Size.Y; y++)
        for (int x = x0; x < x0 + (int)local.Size.X; x++)
        {
            Color p = image.GetPixel(x, y);
            bool match = kind switch
            {
                0 => p.R > .78f && p.G > .82f && p.B > .85f,
                1 => p.R < .52f && p.G > .70f && p.B > .70f,
                _ => p.R > .65f && p.G < .68f && p.B > .78f
            };
            if (match) count++;
        }
        return count;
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

// Dibujo deliberadamente estático; las áreas indican la interacción propuesta.
// No se procesa entrada ni se consulta una nave.
internal partial class AtlasOrientationMock : Control
{
    internal bool ProposalShown { get; init; }
    internal Rect2 LeftRim => new(3, 52, 52, 80);
    internal Rect2 RightRim => new(129, 52, 52, 80);

    public override void _Draw()
    {
        var center = new Vector2(92, 92);
        var white = new Color("#eef8ff");
        var cyan = new Color("#64ebe8");
        var lilac = new Color("#c3a6ef");
        var rim = new Color("#8eaabb");
        DrawCircle(center, 89, new Color("#121f2d"), true, -1, true);
        DrawCircle(center, 87, new Color("#365568"), false, 1.5f, true);
        DrawCircle(center, 56, new Color("#294459"), false, 1.1f, true);
        DrawLine(new Vector2(36, 92), new Vector2(148, 92), new Color("#2e4c5d"), 1);
        DrawLine(new Vector2(92, 36), new Vector2(92, 148), new Color("#2e4c5d"), 1);

        // Morro fijo arriba; movimiento en rombo cian; propuesta hueca y segmentada.
        DrawColoredPolygon(new[] { new Vector2(92, 18), new Vector2(100, 33), new Vector2(84, 33) }, white);
        Vector2 movement = new(133, 59);
        DrawColoredPolygon(new[] { movement + new Vector2(0, -8), movement + new Vector2(8, 0),
            movement + new Vector2(0, 8), movement + new Vector2(-8, 0) }, cyan);
        if (ProposalShown)
        {
            Vector2 proposed = new(51, 51);
            for (int k = 0; k < 4; k++)
            {
                float angle = k * Mathf.Pi * .5f;
                DrawArc(proposed, 9, angle, angle + .89f, 6, lilac, 1.9f, true);
            }
            DrawLine(proposed + new Vector2(-3, 10), proposed + new Vector2(3, 10), lilac, 1, true);
        }

        DrawArc(center, 79, 2.55f, 3.75f, 18, rim, 2.4f, true);
        DrawArc(center, 79, -.62f, .59f, 18, rim, 2.4f, true);
        DrawLine(new Vector2(28, 67), new Vector2(23, 71), rim, 2, true);
        DrawLine(new Vector2(23, 71), new Vector2(25, 78), rim, 2, true);
        DrawLine(new Vector2(156, 67), new Vector2(161, 71), rim, 2, true);
        DrawLine(new Vector2(161, 71), new Vector2(159, 78), rim, 2, true);
        DrawCircle(center, 4, new Color("#8eacb9"), false, 1.1f, true);
    }
}
