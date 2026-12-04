using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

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
            long startup = Stopwatch.GetTimestamp();
            var earth = AddPlanet(shader, false, new Vector2(88, 140) * u, (int)Math.Round(464 * u));
            var moon = AddPlanet(shader, true, new Vector2(728, 140) * u, (int)Math.Round(464 * u));
            AddLabel("TIERRA", new Vector2(96, 618) * u, 22, _ink, u);
            AddLabel("Océano · nubosidad · borde atmosférico", new Vector2(96, 653) * u, 15, _muted, u);
            AddLabel("LUNA", new Vector2(736, 618) * u, 22, _ink, u);
            AddLabel("Superficie seca · cráteres · sin atmósfera", new Vector2(736, 653) * u, 15, _muted, u);

            // Tiempo de pared, incluye sincronización/loop. No es perfil GPU ni FPS de vuelo.
            await AfterDraw();
            SetMode(SubViewport.UpdateMode.Disabled);
            if (earth.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled || moon.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)
                throw new InvalidOperationException("No se aislaron los dos viewports de la composición");
            string earthFirst = Fingerprint(earth), moonFirst = Fingerprint(moon);
            double firstMs = ElapsedMs(startup);

            await AfterDraw();
            var cached = await MeasureFrames(40);
            RequireImages(earthFirst, moonFirst, "caché sin actualización");
            SetMode(SubViewport.UpdateMode.Always);
            for (int i = 0; i < 10; i++) await AfterDraw();
            var live = await MeasureFrames(40);
            RequireImages(earthFirst, moonFirst, "render en vivo");
            SetMode(SubViewport.UpdateMode.Disabled);
            // Desafío de caché: el cambio de material no debe aparecer mientras
            // los viewports están deshabilitados, pero sí tras solicitar un cuadro.
            var earthMaterial = (ShaderMaterial)earth.GetChild<MeshInstance3D>(0).MaterialOverride!;
            var moonMaterial = (ShaderMaterial)moon.GetChild<MeshInstance3D>(0).MaterialOverride!;
            var refresh = new double[8];
            for (int i = 0; i < refresh.Length; i++)
            {
                bool dim = i % 2 == 0;
                var factor = dim ? 0.72f : 1f;
                earthMaterial.SetShaderParameter("qa_tint", factor);
                moonMaterial.SetShaderParameter("qa_tint", factor);
                await AfterDraw();
                if (i == 0) RequireImages(earthFirst, moonFirst, "material nuevo con caché deshabilitada");

                long requested = Stopwatch.GetTimestamp();
                SetMode(SubViewport.UpdateMode.Once);
                await AfterDraw();
                var earthRead = GetImage(earth);
                var moonRead = GetImage(moon);
                refresh[i] = ElapsedMs(requested); // comprende lectura de ambas texturas para sincronizar la evidencia.
                SetMode(SubViewport.UpdateMode.Disabled);
                bool earthOriginal = FingerprintImage(earthRead) == earthFirst;
                bool moonOriginal = FingerprintImage(moonRead) == moonFirst;
                if (earthOriginal == dim || moonOriginal == dim)
                    throw new InvalidOperationException($"La actualización {i + 1} no cambió o restauró los dos discos como debía");
            }
            RequireImages(earthFirst, moonFirst, "revalidación y restauración bajo demanda");
            await AfterDraw();

            var e = GetImage(earth);
            var m = GetImage(moon);
            int earthBlue = 0, moonBlue = 0, earthSeen = 0, moonSeen = 0;
            var size = e.GetSize();
            for (int y = 0; y < size.Y; y += 4)
            for (int x = 0; x < size.X; x += 4)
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
                $"PLANET25D OK {w}x{h} earthVisible={earthSeen} moonVisible={moonSeen} earthBlue={earthBlue} moonBlue={moonBlue} identical=True verifiedRefreshes={refresh.Length} firstMs={firstMs:0.00}"));
            GD.Print(Stats("cached_composition", cached));
            GD.Print(Stats("live_viewports", live));
            GD.Print(Stats("requested_refresh_readback", refresh));
            GD.Print($"PLANET25D DIGEST earth={earthFirst} moon={moonFirst}");
            GetTree().Quit();

            void SetMode(SubViewport.UpdateMode mode)
            {
                earth.RenderTargetUpdateMode = mode;
                moon.RenderTargetUpdateMode = mode;
            }

            void RequireImages(string ea, string ma, string pass)
            {
                if (Fingerprint(earth) != ea || Fingerprint(moon) != ma)
                    throw new InvalidOperationException($"La imagen cambió sin cambiar cámara, luz o material en {pass}");
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"PLANET25D FAIL {ex}");
            GetTree().Quit(1);
        }
    }

    private SignalAwaiter AfterDraw() => ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

    private async System.Threading.Tasks.Task<double[]> MeasureFrames(int count)
    {
        var samples = new double[count];
        long previous = Stopwatch.GetTimestamp();
        for (int i = 0; i < samples.Length; i++)
        {
            await AfterDraw();
            long now = Stopwatch.GetTimestamp();
            samples[i] = (now - previous) * 1000.0 / Stopwatch.Frequency;
            previous = now;
        }
        return samples;
    }

    private static double ElapsedMs(long start) =>
        (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

    private static string Stats(string stage, double[] times)
    {
        Array.Sort(times);
        return FormattableString.Invariant(
            $"PLANET25D PERF {stage} frames={times.Length} medianMs={times[times.Length / 2]:0.00} p95Ms={times[(int)Math.Ceiling(times.Length * 0.95) - 1]:0.00}");
    }

    private static Image GetImage(SubViewport view)
    {
        var image = view.GetTexture().GetImage();
        if (image is null || image.IsEmpty()) throw new InvalidOperationException("Viewport sin imagen");
        return image;
    }

    private static string Fingerprint(SubViewport view) => FingerprintImage(GetImage(view));
    private static string FingerprintImage(Image image) => Convert.ToHexString(SHA256.HashData(image.GetData()));

    private SubViewport AddPlanet(Shader shader, bool lunar, Vector2 position, int px)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(px, px),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa2X,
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
