using Godot;
using System;
using System.Diagnostics;
using System.IO;

namespace Ors.Game;

// Escena autónoma de QA: no se abre desde el menú ni lee el modelo de vuelo.
public partial class QaPlanetLook : Control
{
    private static readonly Color _ink = new("#f0f5ff");
    private static Color _muted = new("#a5b6d4");

    public override async void _Ready()
    {
        try
        {
            string? output = System.Environment.GetEnvironmentVariable("ORS_QA_PLANETS_3D_PNG");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathFullyQualified(output))
                throw new InvalidOperationException("Falta destino absoluto del PNG QA");
            int h = System.Environment.GetEnvironmentVariable("ORS_QA_PLANETS_HEIGHT") == "1080" ? 1080 : 720;
            int w = h * 16 / 9;
            GetTree().Root.Size = new Vector2I(w, h);
            GetTree().Root.ContentScaleSize = new Vector2I(w, h);
            var shader = GD.Load<Shader>("res://Shaders/qa_planet_look.gdshader");
            if (shader is null) throw new InvalidOperationException("No se cargó el shader QA");

            float u = h / 720f;
            AddBox(new Rect2(0, 0, w, h), new Color("#0a101e"));
            AddBox(new Rect2(48 * u, 113 * u, 1184 * u, u), new Color("#405371"));
            AddBox(new Rect2(640 * u, 142 * u, u, 494 * u), new Color("#263752"));
            AddLabel("ORBITAL  /  ESTUDIO DE PLANETAS", new Vector2(48, 43) * u, 27, _ink, u);
            AddLabel("Prototipo 2.5D · cámara, tamaño aparente y luz idénticos", new Vector2(48, 81) * u, 16, _muted, u);
            var earth = AddPlanet(shader, false, new Vector2(88, 140) * u, (int)Math.Round(464 * u));
            var moon = AddPlanet(shader, true, new Vector2(728, 140) * u, (int)Math.Round(464 * u));
            AddLabel("TIERRA", new Vector2(96, 618) * u, 22, _ink, u);
            AddLabel("Océano · nubosidad · borde atmosférico", new Vector2(96, 653) * u, 15, _muted, u);
            AddLabel("LUNA", new Vector2(736, 618) * u, 22, _ink, u);
            AddLabel("Superficie seca · cráteres · sin atmósfera", new Vector2(736, 653) * u, 15, _muted, u);

            // Medición orientativa de esta escena/renderizador, no FPS del juego.
            for (int i = 0; i < 10; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var times = new double[40];
            long previous = Stopwatch.GetTimestamp();
            for (int i = 0; i < times.Length; i++)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                long now = Stopwatch.GetTimestamp();
                times[i] = (now - previous) * 1000.0 / Stopwatch.Frequency;
                previous = now;
            }
            Array.Sort(times);

            var e = earth.GetTexture().GetImage();
            var m = moon.GetTexture().GetImage();
            if (e is null || m is null || e.IsEmpty() || m.IsEmpty())
                throw new InvalidOperationException("Los viewports no produjeron imagen");
            int earthBlue = 0, moonBlue = 0, earthSeen = 0, moonSeen = 0;
            for (int y = 0; y < e.GetHeight(); y += 4)
            for (int x = 0; x < e.GetWidth(); x += 4)
            {
                Color ec = e.GetPixel(x, y), mc = m.GetPixel(x, y);
                if (ec.A > 0.9f) { earthSeen++; if (ec.B > ec.R * 1.33f && ec.B > 0.16f) earthBlue++; }
                if (mc.A > 0.9f) { moonSeen++; if (mc.B > mc.R * 1.33f && mc.B > 0.16f) moonBlue++; }
            }
            if (earthSeen < 500 || moonSeen < 500 || Math.Abs(earthSeen - moonSeen) > earthSeen * 0.03
                || earthBlue < 50 || moonBlue > earthBlue * 0.20)
                throw new InvalidOperationException($"Lectura inesperada: Tierra {earthSeen}/{earthBlue}, Luna {moonSeen}/{moonBlue}");

            var frame = GetViewport().GetTexture().GetImage();
            if (frame is null || frame.GetSize() != new Vector2I(w, h) || frame.SavePng(output) != Error.Ok)
                throw new InvalidOperationException("No se obtuvo el PNG nativo a resolución exacta");
            GD.Print(FormattableString.Invariant(
                $"PLANET25D OK {w}x{h} earthVisible={earthSeen} moonVisible={moonSeen} earthBlue={earthBlue} moonBlue={moonBlue} frames={times.Length} medianMs={times[times.Length / 2]:0.00} p95Ms={times[(int)Math.Ceiling(times.Length * 0.95) - 1]:0.00}"));
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError($"PLANET25D FAIL {ex}");
            GetTree().Quit(1);
        }
    }

    private SubViewport AddPlanet(Shader shader, bool lunar, Vector2 position, int px)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(px, px),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        AddChild(world);
        var sphere = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 96, Rings = 64 },
            MaterialOverride = new ShaderMaterial { Shader = shader },
        };
        ((ShaderMaterial)sphere.MaterialOverride).SetShaderParameter("lunar", lunar);
        world.AddChild(sphere);
        world.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.37f,
            Position = new Vector3(0, 0, 4), Current = true,
        });

        AddChild(new TextureRect
        {
            Texture = world.GetTexture(), Position = position, Size = new Vector2(px, px),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
        });
        return world;
    }

    private void AddBox(Rect2 area, Color color) =>
        AddChild(new ColorRect { Color = color, Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore });

    private void AddLabel(string text, Vector2 position, int font, Color ink, float scale)
    {
        var label = new Label { Text = text, Position = position, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", (int)Math.Round(font * scale));
        label.AddThemeColorOverride("font_color", ink);
        AddChild(label);
    }
}
