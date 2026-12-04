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

// Prueba reversible: se compila sólo en una copia de QA del vuelo.
public partial class WorldRenderer
{
    internal bool PlanetMotionProof { get; set; }
    internal int PlanetMotionBatches { get; set; }
    internal long[] PlanetMotionTicks { get; } = new long[48];
    internal int PlanetMotionFrames { get; set; }

    private static readonly Color FarCloud = new("#7ca5bd");
    private static readonly Color NearCloud = new("#a5c4d2");
    private static readonly Color ShallowFoam = new("#b7d4d7");

    private void PaintEarthMotionClouds(CelestialBody body, double angle, double scale, Vector2[] surface)
    {
        if (!PlanetMotionProof || body.CodeName != "Earth" || Sim.Altitude > Math.Min(body.Radius * .035, 7000)
            || !VisibleHorizon(surface))
            return;

        Vector2 size = GetViewportRect().Size;
        float unit = size.Y / 720;
        double angularScreen = size.X / (scale * body.Radius);
        if (!double.IsFinite(angularScreen) || angularScreen <= 0 || angularScreen >= .12)
            return;

        // Scroll del marco personalizado: sin reloj, sin desplazamiento con
        // cámara quieta. Al igual que scroll_scale, 0 deja una capa fija
        // (estrellas; quedan intactas) y 1 equivale al terreno cercano.
        var yMid = surface[surface.Length / 2].Y;
        float heightFade = Mathf.Clamp((float)(1 - Sim.Altitude / 9000), 0, 1);
        Sheet(FarCloud, yMid - 132 * unit, 13 * unit, .22, 92, .32f * heightFade);
        Sheet(NearCloud, yMid - 82 * unit, 21 * unit, .38, 114, .34f * heightFade);

        void Sheet(Color shade, float y, float thickness, double scrollScale, int frequency, float alpha)
        {
            const int n = 48;
            var middle = new Vector2[n];
            var rim = new Vector2[n];
            var colors = new Color[n];
            for (int i = 0; i < n; i++)
            {
                double x = i / (double)(n - 1);
                double worldAngle = angle + (x - .5) * angularScreen / scrollScale;
                double phase = worldAngle * frequency;
                double lobe = Math.Clamp(.46 + .42 * Math.Cos(phase) + .21 * Math.Cos(3 * phase + 1.7), 0, 1);
                double driftY = .54 * Math.Sin(phase) + .24 * Math.Sin(phase * 2 + 1.6);
                middle[i] = new Vector2((float)(size.X * x), y + (float)(driftY * thickness * .74));
                colors[i] = new Color(shade, (float)(alpha * lobe * lobe));
                rim[i] = new Vector2(0, thickness * (.67f + .61f * (float)lobe));
            }
            Half(-1);
            Half(1);
            void Half(int sign)
            {
                var polygon = new Vector2[n * 2];
                var tinted = new Color[polygon.Length];
                for (int i = 0; i < n; i++)
                {
                    polygon[i] = middle[i];
                    polygon[polygon.Length - 1 - i] = middle[i] + sign * rim[i];
                    tinted[i] = colors[i];
                    tinted[polygon.Length - 1 - i] = new Color(shade, 0);
                }
                DrawPolygon(polygon, tinted);
                PlanetMotionBatches++;
            }
        }
    }

    internal bool PlanetFoamProof { get; set; }
    internal int PlanetFoamBatches { get; set; }
    internal float PlanetFoamVisibleStrength { get; set; }

    private void PaintEarthShallowFoam(CelestialBody body, SurfaceProfile profile,
        Vector2[] surface, Vector2[] water, double angle, double span)
    {
        if (!PlanetFoamProof || body.CodeName != "Earth" || span > .10 || profile.WaterRadius is not double sea)
            return;

        var viewport = GetViewportRect().Size;
        float unit = viewport.Y / 720;
        int n = surface.Length;
        if (water[0].X > 0 || water[n - 1].X < viewport.X)
            return;
        for (int i = 1; i < n; i++)
            if (!water[i].IsFinite() || water[i].X <= water[i - 1].X) return;

        // Distancia horizontal al cruce de mar físicamente muestreado. Ni
        // tierra plana ni océano abierto pueden producir una línea de espuma.
        Span<float> coasts = stackalloc float[16];
        int count = 0;
        for (int i = 0; i + 1 < n && count < coasts.Length; i++)
        {
            double a = profile.GroundRadius[i] - sea;
            double b = profile.GroundRadius[i + 1] - sea;
            if ((a < 0) == (b < 0)) continue;
            float x = Mathf.Lerp(water[i].X, water[i + 1].X, (float)(a / (a - b)));
            if (x > -105 * unit && x < viewport.X + 105 * unit)
                coasts[count++] = x;
        }
        if (count == 0) return;

        Span<float> strength = stackalloc float[n];
        strength.Clear();
        for (int i = 0; i < n; i++)
        {
            float depth = surface[i].Y - water[i].Y;
            if (profile.GroundRadius[i] >= sea || depth < .45f * unit || depth > 45 * unit)
                continue;
            float nearest = 105 * unit;
            for (int j = 0; j < count; j++)
                nearest = Math.Min(nearest, Math.Abs(coasts[j] - water[i].X));
            float d = nearest / unit;
            // Cresta rota y desvanecida a los dos lados de su franja; un
            // pequeño cambio de fase sigue el desplazamiento del jugador.
            double phase = profile.Angles[i] * 2850 + angle * 57;
            var streak = (float)Math.Pow(Math.Max(0, .24 + .70 * Math.Cos(phase) + .21 * Math.Sin(2 * phase)), 2);
            float wetFade = Mathf.SmoothStep(.45f * unit, 3 * unit, depth) * (1 - Mathf.SmoothStep(28 * unit, 45 * unit, depth));
            strength[i] = streak * wetFade * (1 - Mathf.SmoothStep(22, 105, d));
        }

        Color foam = ShallowFoam;
        for (int i = 0; i + 1 < n && PlanetFoamBatches < 4; i++)
        {
            if (strength[i] <= .012f)
                continue;
            int first = i;
            while (i + 1 < n && strength[i + 1] > .012f) i++;
            int last = i;
            int length = last - first + 1;
            if (length < 2 || water[last].X - water[first].X < 4 * unit)
                continue;
            var polygon = new Vector2[2 * length];
            var colors = new Color[polygon.Length];
            for (int v = 0; v < length; v++)
            {
                int sample = first + v;
                Vector2 p = water[sample];
                float depth = surface[sample].Y - p.Y;
                polygon[v] = p + new Vector2(0, Math.Min(unit, depth * .21f));
                polygon[polygon.Length - 1 - v] = p + new Vector2(0, Math.Min(4.5f * unit, depth * .81f));
                float amount = strength[sample] * (v == 0 || v == length - 1 ? .35f : 1);
                colors[v] = new Color(foam, amount * .53f);
                if (p.X >= 0 && p.X <= viewport.X)
                    PlanetFoamVisibleStrength += amount;
                colors[polygon.Length - 1 - v] = new Color(foam, 0);
            }
            DrawPolygon(polygon, colors);
            PlanetFoamBatches++;
        }
    }

    private bool ApplyMoonMotionFacets(CelestialBody body, double angle, Vector2[] surface)
    {
        if (!PlanetMotionProof || body.CodeName != "Moon")
            return false;
        Vector2 size = GetViewportRect().Size;
        double angularScreen = size.X / (_flightScale * body.Radius);
        if (!double.IsFinite(angularScreen) || angularScreen <= 0 || angularScreen >= .22)
            return false;

        // Facetas internas al perfil lunar, distribuidas por sector. No se 
        // pinta nada entre el contorno físico y el cielo ni se toca el borde.
        const int slots = 320;
        const double scrollScale = .76;
        double left = (angle - angularScreen / (2 * scrollScale)) * slots / Math.Tau;
        double right = (angle + angularScreen / (2 * scrollScale)) * slots / Math.Tau;
        if (right - left is < 2 or > 12)
            return false;
        float unit = size.Y / 720;
        int segment = 0;
        for (int i = (int)Math.Ceiling(left); i < right; i++)
        {
            int id = (i % slots + slots) % slots;
            float x = (float)((i + .12 - left) / (right - left) * size.X);
            float width = unit * (9 + id * 17 % 13);
            if (x < width || x > size.X - width)
                continue;
            float y = ProfileY(x);
            float depth = unit * (15 + id * 29 % 21);
            // Los vértices laterales se limitan localmente para no pintar 
            // sobre una faceta de relieve muy abrupta.
            float xl = x - width, xr = x + width;
            float spanY = Math.Max(y, Math.Max(ProfileY(xl), ProfileY(xr)));
            Vector2 ridge = new(x, spanY + depth);
            Vector2 edgeLeft = new(xl, spanY + depth * 1.53f);
            Vector2 edgeRight = new(xr, spanY + depth * 1.45f);
            Vector2 lower = new(x + width * .18f, spanY + depth * 2);
            DrawPolygon([edgeLeft, ridge, lower], [new Color(MoonLit, .05f), new Color(MoonLit, .82f), new Color(MoonLit, 0)]);
            DrawPolygon([ridge, edgeRight, lower], [new Color(MoonShade, .75f), new Color(MoonShade, .04f), new Color(MoonShade, 0)]);
            PlanetMotionBatches += 2;
        }
        return true;
        float ProfileY(float x)
        {
            while (segment > 0 && surface[segment].X > x) segment--;
            while (segment < surface.Length - 2 && surface[segment + 1].X < x) segment++;
            Vector2 a = surface[segment], b = surface[segment + 1];
            float t = Mathf.Clamp((x - a.X) / Mathf.Max(b.X - a.X, .01f), 0, 1);
            return Mathf.Lerp(a.Y, b.Y, t);
        }
    }
}

public partial class Main
{
    internal async Task CheckPlanetMotionProof(SceneTree tree)
    {
        SetProcess(false);
        _hud.Hide();
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const double height = 1400, zoom = .4, translation = 1100, foamHeight = 520, foamZoom = .75;
        var size = new Vector2I(1280, 720);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        for (int frame = 0; frame < 5; frame++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y), "Viewport inesperado.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_MOTION_OUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        await Body(earth, 2.02752561, "earth");
        await Body(moon, 0, "moon");
        double coastShot = await FindCoast(earth);
        await Foam(earth, coastShot, "coast", true);
        await Foam(earth, 0, "ocean", false);
        await Foam(moon, 0, "moon", false);
        GD.Print("PLANETMOTION OK color=16 stillExact=True foamConfined=True scope=local-horizon");

        async Task<double> FindCoast(CelestialBody body)
        {
            const int bins = 1024;
            double best = 2.02752561;
            float bestStrength = 0;
            var candidates = new List<double> { best, best - .002, best + .002 };
            for (int i = 0; i < bins; i++)
            {
                double a = Math.Tau * i / bins, b = Math.Tau * (i + 1) / bins;
                bool wet = _system.IsWaterAt(body, a);
                if (_system.IsWaterAt(body, b) == wet) continue;
                for (int j = 0; j < 20; j++)
                {
                    double middle = (a + b) / 2;
                    if (_system.IsWaterAt(body, middle) == wet) a = middle; else b = middle;
                }
                candidates.Add((a + b) / 2);
            }
            foreach (double a in candidates)
            {
                Place(body, a, foamHeight, foamZoom);
                _renderer.PlanetFoamProof = true;
                for (int f = 0; f < 4; f++)
                {
                    _renderer.QueueRedraw();
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
                if (_renderer.PlanetFoamVisibleStrength <= bestStrength) continue;
                best = a;
                bestStrength = _renderer.PlanetFoamVisibleStrength;
            }
            _renderer.PlanetFoamProof = false;
            GD.Print(FormattableString.Invariant($"PLANETMOTION FOAM FRAMING longitude={best:F8} strength={bestStrength:F3} candidates={candidates.Count} height={foamHeight:F0} zoom={foamZoom:F2}"));
            return best;
        }

        async Task Foam(CelestialBody body, double start, string name, bool coast)
        {
            var fixture = Place(body, start, foamHeight, foamZoom);
            _renderer.PlanetFoamProof = false;
            var (stock, cpuStock, _) = await Capture("foam-" + name + "-base", false, fixture);
            _renderer.PlanetFoamProof = true;
            var (treated, cpuFoam, _) = await Capture("foam-" + name + "-style", false, fixture);
            int batches = _renderer.PlanetFoamBatches;
            _renderer.PlanetFoamProof = false;
            int wet = 0, dry = 0;
            for (int i = 0; i < stock.Length; i += 4)
            {
                int delta = Math.Abs(treated[i] - stock[i]) + Math.Abs(treated[i + 1] - stock[i + 1])
                    + Math.Abs(treated[i + 2] - stock[i + 2]);
                if (delta <= 4) continue;
                // El único soporte admisible es la pintura azul del agua
                // anterior, nunca el suelo, cielo u otra pieza de la escena.
                if (stock[i + 2] - stock[i] > 45 && stock[i + 1] - stock[i] > 30)
                    wet++;
                else
                    dry++;
            }
            GD.Print(FormattableString.Invariant($"PLANETMOTION FOAM {name} wetPixels={wet} outside={dry} batches={batches} cpuDeltaUs={cpuFoam-cpuStock:F1}"));
            HorizonVisualAudit.Require(dry == 0 && (coast ? wet >= 5 && batches is > 0 and <= 4 : wet == 0 && batches == 0)
                && cpuFoam <= cpuStock + 600, "Espuma ausente, fuera del mar real o fuera del presupuesto.");
        }

        async Task Body(CelestialBody body, double start, string name)
        {
            double displacement = translation / body.Radius;
            var firstFixture = Place(body, start);
            var (originalA, beforeA, _) = await Capture(name + "-a-stock", false, firstFixture);
            var (styleA, afterA, batchesA) = await Capture(name + "-a-motion", true, firstFixture);
            var (still, _, _) = await Capture(name + "-a-still", true, firstFixture);
            HorizonVisualAudit.Require(styleA.AsSpan().SequenceEqual(still), "La cámara quieta mostró deriva.");
            var nextFixture = Place(body, start + displacement);
            var (originalB, beforeB, _) = await Capture(name + "-b-stock", false, nextFixture);
            var (styleB, afterB, batchesB) = await Capture(name + "-b-motion", true, nextFixture);
            int sky = 0, within = 0, moved = 0;
            bool lunar = body.CodeName == "Moon";
            for (int y = 0; y < size.Y; y += 2)
            for (int x = size.X / 10; x < size.X * 9 / 10; x += 2)
            {
                int i = (size.X * y + x) * 4;
                int a = Luma(styleA, i) - Luma(originalA, i);
                int b = Luma(styleB, i) - Luma(originalB, i);
                // Las estrellas del tercio superior nunca se desplazan,
                // y en la Luna no cambia ni el cielo ni su borde físico.
                bool moonSky = (originalA[i + 2] <= 20 && originalA[i] <= 8 && a != 0)
                    || (originalB[i + 2] <= 20 && originalB[i] <= 8 && b != 0);
                if ((y < 0.19 * size.Y && (a != 0 || b != 0))
                    || (lunar && moonSky)) sky++;
                if (Math.Abs(a) > 4 || Math.Abs(b) > 4) within++;
                if (Math.Abs(a - b) >= 5) moved++;
            }
            double projected = translation * (size.Y * .45 / (height + 14) * zoom);
            GD.Print(FormattableString.Invariant($"PLANETMOTION PIXELS {name} affected={within} moved={moved} upperSky={sky} stillExact=True cameraTranslationM={translation:F0} cameraTranslationPx={projected:F1} batches={batchesA}/{batchesB} cpuDeltaUs={afterA-beforeA:F1}/{afterB-beforeB:F1}"));
            HorizonVisualAudit.Require(sky == 0 && within > 250 && moved > 120,
                "No hay movimiento del acabado o se alteró el cielo.");
            HorizonVisualAudit.Require(batchesA > 0 && batchesB > 0 && batchesA <= 24 && batchesB <= 24
                && afterA <= beforeA + 600 && afterB <= beforeB + 600,
                "Presupuesto visual superado o capa ausente.");
        }

        FlightSimulator Place(CelestialBody body, double angle, double frameHeight = height, double frameZoom = zoom)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + frameHeight);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre visual QA"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude - frameHeight) < .001, "Encuadre inexacto.");
            _renderer.Zoom = frameZoom;
            return fixture;
        }

        async Task<(byte[] Pixels, double MedianUs, int Batches)> Capture(string name, bool enabled, FlightSimulator fixture)
        {
            _renderer.PlanetMotionProof = enabled;
            _renderer.PlanetMotionFrames = 0;
            Array.Clear(_renderer.PlanetMotionTicks);
            var state = (fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time, _renderer.Zoom);
            for (int f = 0; f < _renderer.PlanetMotionTicks.Length + 4; f++)
            {
                _renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            HorizonVisualAudit.Require(_renderer.PlanetMotionFrames == _renderer.PlanetMotionTicks.Length,
                "Faltan muestras de dibujo.");
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture)
                && state.Equals((fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time, _renderer.Zoom)),
                "El acabado cambió el estado de vuelo o el encuadre.");
            long[] times = _renderer.PlanetMotionTicks.Skip(8).Order().ToArray();
            double median = times[times.Length / 2] * 1e6 / Stopwatch.Frequency;
            var image = tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty() && image.GetSize() == size,
                "Falta framebuffer nativo.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se guardó PNG.");
            return (image.GetData(), median, _renderer.PlanetMotionBatches);
        }

        static int Luma(byte[] pixels, int i) => (54 * pixels[i] + 183 * pixels[i + 1] + 19 * pixels[i + 2]) / 256;
    }
}
