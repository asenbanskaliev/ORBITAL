using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// Sólo se compila en una copia de QA; no existe en el juego de producción.
public partial class WorldRenderer
{
    internal bool Planet2DStyle { get; set; }
    internal int Planet2DFrames { get; set; }
    internal long[] Planet2DSubmitTicks { get; } = new long[48];

    private void PaintPlanet2D(CelestialBody body, Vector2[] surface, Vector2[]? water, bool onWater)
    {
        if (!Planet2DStyle || body.CodeName is not ("Earth" or "Moon")
            || (onWater && (water is null || body.CodeName != "Earth")))
            return;

        int n = surface.Length;
        var edge = onWater ? water! : surface;
        // Sólo arcos locales: a grandes distancias se conserva íntegro el disco.
        if (edge[0].X > 0 || edge[n - 1].X < GetViewportRect().Size.X)
            return;
        for (int i = 1; i < n; i++)
            if (edge[i].X < edge[i - 1].X)
                return;

        float unit = GetViewportRect().Size.Y / 720f;
        Vector2[] quad = new Vector2[4];
        bool moon = body.CodeName == "Moon";
        for (int i = 0; i + 1 < n; i += 4)
        {
            int j = Math.Min(i + 4, n - 1);
            Vector2 a = edge[i], b = edge[j];
            if (b.X < 0 || a.X > GetViewportRect().Size.X || a.X == b.X)
                continue;
            if (onWater)
            {
                // Debajo de la línea original y únicamente en agua existente;
                // el pase original de suelo también tapa cualquier solape.
                float clearance = float.MaxValue;
                for (int k = i; k <= j; k++)
                    clearance = Math.Min(clearance, surface[k].Y - edge[k].Y);
                if (clearance < 5f * unit)
                    continue;
                float reach = Math.Min(38 * unit, clearance);
                Band(2 * unit, .55f * reach, new Color(new Color("#76aebd"), .36f));
                Band(.55f * reach, reach, new Color(new Color("#467d9a"), .28f));
                continue;
            }

            // Sombreado de laderas como un pequeño relieve 2D; no altera su contorno.
            float tangent = (b.Y - a.Y) / Math.Max(b.X - a.X, .01f);
            float slope = Mathf.Clamp(tangent * 1.8f, -.7f, .7f);
            float contrast = Mathf.Clamp(.32f + slope * .32f, .11f, .55f);
            float inset = 2 * unit;
            // Elevar el comienzo interno hasta que todo el segmento quede debajo
            // del suelo muestreado incluso entre los extremos de la banda.
            for (int k = i + 1; k < j; k++)
            {
                float t = (edge[k].X - a.X) / (b.X - a.X);
                inset = Math.Max(inset, edge[k].Y - Mathf.Lerp(a.Y, b.Y, t) + 2 * unit);
            }
            float thickness = unit * (moon ? 24 : 18);
            Color lit = moon ? new Color("#aab0bb") : new Color("#758779");
            Color shadow = moon ? new Color("#181c24") : new Color("#202b28");
            Band(inset, inset + thickness, new Color(slope >= 0 ? lit : shadow, contrast));
            Band(inset + thickness, inset + 2.4f * thickness, new Color(shadow, .20f));

            void Band(float from, float to, Color ink)
            {
                if (to <= from)
                    return;
                quad[0] = a + new Vector2(0, from);
                quad[1] = b + new Vector2(0, from);
                quad[2] = b + new Vector2(0, to);
                quad[3] = a + new Vector2(0, to);
                DrawColoredPolygon(quad, ink);
            }
        }
    }

    internal record struct Planet2DShotScore(double Water, double Land, double Shore, double Facet);
    internal static Planet2DShotScore ScorePlanet2DShot(SolarSystem world, CelestialBody body,
        double angle, double height, double zoom, Vector2 size)
    {
        var ship = Vec2d.FromAngle(angle, world.SurfaceRadiusAt(body, angle) + height);
        double scale = Math.Clamp(size.Y * .45 / (height + 14) * zoom, .00002, 400);
        double span = Math.Min(Math.PI, size.X / (2 * scale) / body.Radius * 1.25 + .002);
        var profile = SampleSurface(world, body, angle, span, 220);
        double wet = 0, dry = 0, shore = 0, facet = 0;
        bool? lastWet = null;
        Vector2 previous = default;
        for (int i = 0; i < profile.Angles.Count; i++)
        {
            var a = profile.Angles[i];
            var ground = ToScreen(Vec2d.FromAngle(a, profile.GroundRadius[i]), ship, size / 2, scale, angle);
            var active = ground;
            bool submerged = false;
            if (profile.WaterRadius is double water && profile.GroundRadius[i] < water)
            {
                active = ToScreen(Vec2d.FromAngle(a, water), ship, size / 2, scale, angle);
                submerged = ground.Y > active.Y;
            }
            // Se evalúa superficie real visible, no la coordenada del mar
            // hipotético sobre sectores terrestres. El intervalo sigue siendo
            // mutuamente idéntico para comparar Tierra y Luna.
            if (active.X < .08f * size.X || active.X > .92f * size.X
                || active.Y < .25f * size.Y || active.Y > .88f * size.Y)
            {
                lastWet = null;
                continue;
            }
            if (submerged && ground.Y - active.Y >= 5 * size.Y / 720)
                wet++;
            if (!submerged)
                dry++;
            if (lastWet is bool previousWet)
            {
                if (submerged != previousWet && active.X > size.X * .25f && active.X < size.X * .75f)
                    shore++;
                if (!submerged && !previousWet && Math.Abs(active.Y - previous.Y) >= .5f * size.Y / 720)
                    facet += Math.Abs(active.Y - previous.Y);
            }
            lastWet = submerged;
            previous = active;
        }
        return new(wet, dry, shore, facet);
    }
}

public partial class Main
{
    internal async Task CheckPlanet2DStyle(SceneTree tree)
    {
        SetProcess(false);
        _hud.Hide();
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const int bins = 1024;
        var size = new Vector2I(1280, 720);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        for (int frame = 0; frame < 5; frame++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y), "Viewport inesperado.");
        var angles = Enumerable.Range(0, bins).Select(i => i * Math.Tau / bins).ToArray();
        var coast = new List<double>();
        for (int i = 0; i < angles.Length; i++)
        {
            double lo = angles[i], hi = lo + Math.Tau / bins;
            bool wet = _system.IsWaterAt(earth, lo);
            if (wet == _system.IsWaterAt(earth, hi))
                continue;
            for (int step = 0; step < 20; step++)
            {
                double mid = (lo + hi) / 2;
                if (_system.IsWaterAt(earth, mid) == wet) lo = mid; else hi = mid;
            }
            coast.Add((lo + hi) / 2);
        }
        double height = 0, zoom = 0, coastAngle = 0, oceanAngle = 0, moonAngle = 0;
        foreach (var trial in new[] { (1400.0, .66), (2200.0, .64), (900.0, .70), (2800.0, .78), (4400.0, .72) })
        {
            var coastShots = coast.Select(a => (Angle: a, Score: Score(earth, a, trial)))
                .Where(x => x.Score.Shore > 0 && x.Score.Water >= 12 && x.Score.Land >= 16)
                .OrderByDescending(x => Math.Min(x.Score.Land, x.Score.Water)).ToArray();
            if (coastShots.Length == 0) continue;
            var oceans = angles.Where((a, i) => i % 8 == 0 && _system.IsWaterAt(earth, a))
                .Select(a => (Angle: a, Score: Score(earth, a, trial)))
                .Where(x => x.Score.Land == 0 && x.Score.Water >= 30)
                .OrderByDescending(x => x.Score.Water).ToArray();
            var lunars = angles.Where((_, i) => i % 8 == 0)
                .Select(a => (Angle: a, Score: Score(moon, a, trial)))
                .Where(x => x.Score.Land >= 45 && x.Score.Water == 0)
                .OrderByDescending(x => x.Score.Facet).ToArray();
            if (oceans.Length == 0 || lunars.Length == 0) continue;
            (height, zoom) = trial;
            coastAngle = coastShots[0].Angle;
            oceanAngle = oceans[0].Angle;
            moonAngle = lunars[0].Angle;
            GD.Print(FormattableString.Invariant($"PLANET2D FRAMING height={height} zoom={zoom:F2} coast={coastAngle:F8} ocean={oceanAngle:F8} moon={moonAngle:F8} coastSamples={coastShots[0].Score.Water}/{coastShots[0].Score.Land} lunarSlope={lunars[0].Score.Facet:F1}"));
            break;
        }
        HorizonVisualAudit.Require(height > 0, "No hay encuadre homogéneo de costa, mar y relieve.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_2D_OUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        await Shot(earth, coastAngle, "earth-coast");
        await Shot(earth, oceanAngle, "earth-ocean");
        await Shot(moon, moonAngle, "moon-relief");
        GD.Print("PLANET2D OK color=6 gray=6 physicsUnchanged=True scope=local-horizon");

        WorldRenderer.Planet2DShotScore Score(CelestialBody body, double a, (double Height, double Zoom) trial)
            => WorldRenderer.ScorePlanet2DShot(_system, body, a, trial.Height, trial.Zoom, new Vector2(size.X, size.Y));

        async Task Shot(CelestialBody body, double a, string name)
        {
            var position = Vec2d.FromAngle(a, _system.SurfaceRadiusAt(body, a) + height);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre visual QA"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = a - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude - height) < .001, "Encuadre inexacto.");
            _renderer.Zoom = zoom;
            var state = (fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time);
            var before = await Capture(name + "-base", false);
            var after = await Capture(name + "-style", true);
            int sky = 0, changed = 0, grayscale = 0, ground = 0, water = 0;
            for (int y = 0; y < size.Y; y += 2)
            for (int x = size.X / 10; x < size.X * 9 / 10; x += 2)
            {
                int i = (size.X * y + x) * 4;
                if (y > size.Y * .40 && before[i + 2] > before[i] + 45 && before[i + 2] > 80) water++;
                if (y > size.Y * .40 && before[i + 2] < before[i] + 35 && before[i] >= 22) ground++;
                int delta = Math.Abs(after[i] - before[i]) + Math.Abs(after[i + 1] - before[i + 1]) + Math.Abs(after[i + 2] - before[i + 2]);
                if (delta <= 9) continue;
                changed++;
                if (y < size.Y * .24) sky++;
                if (Math.Abs(Luma(after, i) - Luma(before, i)) >= 8) grayscale++;
            }
            GD.Print($"PLANET2D PIXELS {name} visibleWater={water} visibleGround={ground} changed={changed} grayChanged={grayscale} upperSkyChanged={sky}");
            HorizonVisualAudit.Require(changed >= 200 && grayscale >= 75 && sky == 0
                && (name != "earth-coast" || (water > 300 && ground > 300))
                && (name != "earth-ocean" || water > 900)
                && (name != "moon-relief" || ground > 900), "Captura sin la evidencia de materiales o contraste.");
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && _renderer.Zoom == zoom
                && state.Equals((fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time)),
                "Cambió la geometría de encuadre o el estado de vuelo.");
        }

        async Task<byte[]> Capture(string name, bool enabled)
        {
            _renderer.Planet2DStyle = enabled;
            _renderer.Planet2DFrames = 0;
            Array.Clear(_renderer.Planet2DSubmitTicks);
            for (int f = 0; f < _renderer.Planet2DSubmitTicks.Length + 4; f++)
            {
                _renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            HorizonVisualAudit.Require(_renderer.Planet2DFrames == _renderer.Planet2DSubmitTicks.Length,
                "Faltan muestras de dibujo.");
            long[] times = _renderer.Planet2DSubmitTicks.Skip(8).Order().ToArray();
            GD.Print(FormattableString.Invariant($"PLANET2D CPU {name} submitMedianUs={times[times.Length / 2] * 1e6 / Stopwatch.Frequency:F2} n={times.Length} gpuTiming=False"));
            var image = tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty() && image.GetSize() == size,
                "Falta framebuffer nativo.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se guardó PNG.");
            byte[] data = image.GetData();
            byte[] gray = (byte[])data.Clone();
            for (int i = 0; i < gray.Length; i += 4)
                gray[i] = gray[i + 1] = gray[i + 2] = (byte)Luma(gray, i);
            var mono = Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgba8, gray);
            HorizonVisualAudit.Require(mono.SavePng(Path.Combine(folder, name + "-gray.png")) == Error.Ok,
                "No se guardó derivación en gris.");
            return data;
        }

        static int Luma(byte[] pixels, int i) => (54 * pixels[i] + 183 * pixels[i + 1] + 19 * pixels[i + 2]) / 256;
    }
}
