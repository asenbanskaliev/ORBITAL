using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Sólo diagnóstico exportado. No marca, desplaza ni altera la trayectoria.
public partial class SaturnOrbitContrastAudit : Node
{
    public override async void _Ready()
    {
        try { await Run(GetTree()); GetTree().Quit(); }
        catch (Exception e) { GD.PrintErr("CONTRASTE SATURNO ERROR " + e); GetTree().Quit(1); }
    }

    private async Task Run(SceneTree tree)
    {
        Need(DisplayServer.GetName() != "headless", "Hace falta framebuffer nativo.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_GIANT_AUDIT_DIR") ?? "";
        Need(Path.IsPathFullyQualified(folder), "La evidencia necesita una ruta absoluta.");
        Directory.CreateDirectory(folder);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 120;

        var system = DefaultSolarSystem.Create();
        FlightSimulator Seed(string code)
        {
            var body = system.Require(code);
            return new(system, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, 1.99).Origin);
        }
        var root = tree.Root;
        var flight = Seed("Saturn");
        var renderer = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = flight, Fleet = new[] { flight } };
        AddChild(renderer);
        var cadenceFailures = new List<string>();
        foreach (var size in new[] { new Vector2I(1280,720), new Vector2I(1920,1080) })
        {
            string name = size.Y == 720 ? "720p-es" : "1080p-en";
            Localization.SetLanguage(size.Y == 720 ? Language.Spanish : Language.English);
            root.ContentScaleSize = size;
            root.Size = size;
            flight = Seed("Saturn");
            renderer.Sim = flight;
            renderer.Fleet = new[] {flight};
            renderer.SaturnRingOrbitContrastEnabled = false;
            // Estabilizar el tamaño nativo antes de solicitar el SubViewport cercano.
            renderer.Visible = false;
            renderer.Zoom = .1;
            await Draw(4);
            renderer.Visible = true;
            await Draw(4);
            int cachedBefore = renderer.MapPlanetVolumeCompleted;
            int ringLoadsBefore = renderer.SaturnRingLoadAttempts;
            var warmup = Stopwatch.StartNew();
            renderer.SaturnRingEnabled = false;
            renderer.Zoom = 1;
            await Draw(48);
            // En el primer tamaño la caché debe hornearse en esta fase. En el
            // segundo el mismo renderer ya conserva la textura de Saturno.
            if (size.Y == 720)
            {
                Need(cachedBefore == 0 && ringLoadsBefore == 0,
                    "Saturno no debe hornearse ni solicitar anillos mientras está oculto o lejano.");
                while (renderer.MapPlanetVolumeCompleted == 0 && warmup.Elapsed < TimeSpan.FromSeconds(8))
                    await Draw(1);
                Need(renderer.MapPlanetVolumeRequested == 1 && renderer.MapPlanetVolumeCompleted == 1,
                    $"Saturno no inicializó la textura antes del A/B: solicitadas={renderer.MapPlanetVolumeRequested} listas={renderer.MapPlanetVolumeCompleted} pendiente={renderer.MapPlanetVolumePending}.");
            }
            else
                Need(renderer.MapPlanetVolumeCompleted == cachedBefore && cachedBefore > 0,
                    "La caché de Saturno debe conservarse al cambiar de tamaño.");
            renderer.SaturnRingEnabled = true;
            await Draw(3);
            Need(renderer.SaturnRingLoadAttempts == 1, "No se prepararon los anillos antes del A/B.");
            GD.Print($"CONTRASTE SATURNO CACHE {name} solicitadas={renderer.MapPlanetVolumeRequested} listas={renderer.MapPlanetVolumeCompleted}");
            if (size.Y == 720)
                Need(renderer.SaturnRingCropSourceBoundsMatchForTest(), "Los límites alfa no coinciden con los WebP decodificados.");
            await EqualRingCrop();
            var baseline = await Capture(name+"-antes", size);
            var view = new Vector2(size.X,size.Y);
            var disc = renderer.MapDiscFor(view);
            var state = Snapshot();
            var markers = renderer.MapMarkers.ToArray();
            var labels = renderer.MapLabels.ToArray();
            var marker = markers.Single(m => m.Active).Position;
            int ship = ((int)marker.Y * size.X + (int)marker.X) * 4;
            Need(renderer.SaturnRingOrbitContrastOrdersInCurrentDraw == 0, "El control no debe emitir el contorno.");
            int outlines = renderer.SaturnRingOrbitContrastDraws;
            renderer.SaturnRingOrbitContrastEnabled = true;
            var outlined = await Capture(name+"-despues", size);
            // Godot puede redibujar el elemento por su cuenta entre los cinco fotogramas
            // del framebuffer. Medimos órdenes por dibujo, no por intervalo de captura.
            int drawn = renderer.SaturnRingOrbitContrastDraws - outlines;
            int orders = renderer.SaturnRingOrbitContrastOrdersInCurrentDraw;
            Need(drawn > 0 && orders == 1, $"Debe ser exactamente una orden añadida por dibujo: órdenes={orders} total={drawn}.");
            Need(state.Equals(Snapshot()) && disc.Equals(renderer.MapDiscFor(view))
                && labels.SequenceEqual(renderer.MapLabels) && markers.SequenceEqual(renderer.MapMarkers)
                && baseline.AsSpan(ship,4).SequenceEqual(outlined.AsSpan(ship,4)),
                "Cambió la geometría, rótulos o marcador bajo la misma cámara.");
            int inside = 0, outside = 0, darker = 0, brighter = 0, blueCore = 0, originalCore = 0;
            double projectedOrbit = disc.Scale * flight.CurrentOrbit!.SemiMajorAxis;
            for (int y=0;y<size.Y;y++)
            for (int x=0;x<size.X;x++)
            {
                int i = (y*size.X+x)*4;
                int lumA = 3*baseline[i] + 6*baseline[i+1] + baseline[i+2];
                int lumB = 3*outlined[i] + 6*outlined[i+1] + outlined[i+2];
                bool isEqual = baseline.AsSpan(i,4).SequenceEqual(outlined.AsSpan(i,4));
                // El azul opaco RGB(115,217,255) es el original intocable.
                // Sus píxeles limítrofes con cobertura parcial sí mezclan el filete.
                bool opaqueBlue = baseline[i] == 115 && baseline[i+1] == 217 && baseline[i+2] == 255;
                if (opaqueBlue)
                {
                    originalCore++;
                    if (isEqual) blueCore++;
                }
                if (isEqual) continue;
                var point = (new Vector2(x+.5f,y+.5f)-disc.Center);
                double tolerance = 9.0/disc.Radius;
                var p = WorldRenderer.SaturnRingProjection(point/disc.Radius);
                if (p.Radius < 1.2-tolerance || p.Radius > 2.3+tolerance
                    || p.Depth < -tolerance || Math.Abs(point.Length()-projectedOrbit) > 4.5)
                    outside++;
                else inside++;
                if (lumB < lumA - 40) darker++;
                if (lumB > lumA + 20) brighter++;
            }
            Need(inside > 160 && outside == 0 && darker > .4 * inside && brighter == 0
                && originalCore > 50 && blueCore == originalCore,
                $"Revisar máscara, línea original o contraste: dentro={inside} fuera={outside} oscurece={darker} aclara={brighter} núcleo={blueCore}/{originalCore}.");

            await EqualMeshes("normal", outlined);
            renderer.Zoom = 1.125;
            await Draw(4);
            await EqualMeshes("zoom", await Capture(null, size));
            renderer.Zoom = 1;
            await Draw(4);

            renderer.SaturnRingEnabled = false;
            await EqualSwitch("Saturno sin corona");
            renderer.SaturnRingEnabled = true;
            renderer.Zoom = .1;
            await EqualSwitch("Saturno lejano");
            renderer.Zoom = 1;
            renderer.SystemView = true;
            await EqualSwitch("mapa de sistema");
            renderer.SystemView = false;
            foreach (string code in new[] {"Earth","Moon","Io","Europa"})
            {
                var control = Seed(code);
                renderer.Sim = control;
                renderer.Fleet = new[] {control};
                await Draw(45);
                await EqualSwitch(code);
            }
            renderer.Sim = flight;
            renderer.Fleet = new[] {flight};

            // Un mismo ejecutable con orden ABBA: control A/A, sin filete,
            // filete histórico y compacto. Un cruce aísla el coste del cielo.
            await MeasureFrames("A/A", (false,0), (false,0));
            await MeasureFrames("plano", (false,0), (false,1));
            var skyFrames = await MeasureFrames("estelar", (true,0), (true,1));
            await MeasureFrames("solo-cielo", (false,1), (true,1));
            await MeasureFrames("histórico-plano", (false,2), (false,1));
            await MeasureFrames("histórico-estelar", (true,2), (true,1));
            await MeasureFrames("A/A íntegro", (true,1), (true,1), true, true, compareCrop: true);
            var cropFrames = await MeasureFrames("íntegro/recorte", (true,1), (true,1), true, false, compareCrop: true);
            if (cropFrames.B > cropFrames.A+2 || cropFrames.SlowB > cropFrames.SlowA+2)
                cadenceFailures.Add($"recorte {name}: p95 {cropFrames.A:F2}→{cropFrames.B:F2} ms, lentos {cropFrames.SlowA}→{cropFrames.SlowB}");
            renderer.SaturnRingForceFullSpriteForTest = false;
            renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Production;
            renderer.SaturnRingOrbitContrastDenseForAudit = false;
            GD.Print($"CONTRASTE SATURNO A/B {name} dentro={inside} fuera={outside} oscuro={darker} azul={blueCore} nave=True global=True cuadro150 p95A={skyFrames.A:F2}ms p95B={skyFrames.B:F2}ms lentosA={skyFrames.SlowA} lentosB={skyFrames.SlowB}");
            if (skyFrames.B > skyFrames.A+2 || skyFrames.SlowB > skyFrames.SlowA+2)
                cadenceFailures.Add($"{name}: p95 {skyFrames.A:F2}→{skyFrames.B:F2} ms, lentos {skyFrames.SlowA}→{skyFrames.SlowB}");

            async Task EqualRingCrop()
            {
                var originalFilter = renderer.TextureFilter;
                var originalZoom = renderer.Zoom;
                try
                {
                    foreach (var filter in new[] { CanvasItem.TextureFilterEnum.Linear, CanvasItem.TextureFilterEnum.Nearest })
                    foreach (float scale in new[] { 1f, 1.125f })
                    {
                        renderer.TextureFilter = filter;
                        renderer.Zoom = originalZoom * scale;
                        renderer.SaturnRingEnabled = false;
                        var bare = await Capture(null, size);
                        renderer.SaturnRingEnabled = true;
                        renderer.SaturnRingForceFullSpriteForTest = true;
                        int prior = renderer.SaturnRingSpriteCrops;
                        var full = await Capture(null, size);
                        Need(prior == renderer.SaturnRingSpriteCrops, "La referencia completa envió una región recortada.");
                        renderer.SaturnRingForceFullSpriteForTest = false;
                        var cropped = await Capture(null, size);
                        int calls = renderer.SaturnRingSpriteCrops - prior;
                        int changed = 0, outside = 0, removed = 0, coverage = 0, max = 0;
                        for (int i = 0; i < full.Length; i += 4)
                        {
                            bool before = !full.AsSpan(i, 4).SequenceEqual(bare.AsSpan(i, 4));
                            bool after = !cropped.AsSpan(i, 4).SequenceEqual(bare.AsSpan(i, 4));
                            if (before) coverage++;
                            if (after && !before) outside++;
                            if (before && !after) removed++;
                            int delta = 0;
                            for (int c = 0; c < 4; c++)
                                delta = Math.Max(delta, Math.Abs(full[i + c] - cropped[i + c]));
                            if (delta == 0) continue;
                            changed++;
                            max = Math.Max(max, delta);
                        }
                        string camera = scale == 1f ? "normal" : "zoom";
                        GD.Print($"RECORTE SATURNO VISUAL {name} {filter} {camera} cambia={changed} fuera={outside} pierde={removed} cobertura={coverage} maxCanal={max} regiones={calls}");
                        if (coverage < 1000 || calls < 3 || changed != 0 || outside != 0 || removed != 0)
                            cadenceFailures.Add($"recorte visual {name}/{filter}/{camera}: cambia={changed} fuera={outside} pierde={removed}");
                    }
                }
                finally
                {
                    renderer.TextureFilter = originalFilter;
                    renderer.Zoom = originalZoom;
                    renderer.SaturnRingEnabled = true;
                    renderer.SaturnRingForceFullSpriteForTest = false;
                }
            }

            async Task EqualMeshes(string camera, byte[] compact)
            {
                int sparseVertices = renderer.SaturnRingOrbitContrastVertices;
                int sparseTriangles = renderer.SaturnRingOrbitContrastTriangles;
                int hits = renderer.SaturnRingOrbitContrastCacheHits;
                renderer.SaturnRingOrbitContrastDenseForAudit = true;
                var dense = await Capture(null, size);
                int denseVertices = renderer.SaturnRingOrbitContrastVertices;
                int denseTriangles = renderer.SaturnRingOrbitContrastTriangles;
                renderer.SaturnRingOrbitContrastDenseForAudit = false;
                var reused = await Capture(null, size);
                Need(compact.AsSpan().SequenceEqual(dense) && compact.AsSpan().SequenceEqual(reused)
                    && renderer.SaturnRingOrbitContrastOrdersInCurrentDraw == 1
                    && renderer.SaturnRingOrbitContrastCacheHits > hits
                    && denseVertices == 1536 && denseTriangles == 2040
                    && sparseVertices > 0 && sparseVertices < denseVertices
                    && sparseTriangles > 0 && sparseTriangles < denseTriangles,
                    $"La malla compacta cambió píxeles, no reduce geometría o no se reutiliza en {name}/{camera}.");
                GD.Print($"CONTRASTE SATURNO MALLA {name} {camera} pixeles=True cache=True "
                    + $"vertices={denseVertices}->{sparseVertices} triangulos={denseTriangles}->{sparseTriangles}");
                // Sólo evidencia: la ruta de juego conserva la malla compacta
                // con colores float, incluso si el recurso nativo es equivalente.
                renderer.SaturnRingOrbitContrastNativeForAudit = true;
                var native = await Capture(null, size);
                renderer.SaturnRingOrbitContrastNativeForAudit = false;
                int changed = 0, outside = 0, alteredBlue = 0, maximum = 0;
                var cameraDisc = renderer.MapDiscFor(view);
                double orbitPx = cameraDisc.Scale * flight.CurrentOrbit!.SemiMajorAxis;
                for (int i = 0; i < native.Length; i += 4)
                {
                    int d = 0;
                    for (int c = 0; c < 4; c++)
                        d = Math.Max(d, Math.Abs(native[i + c] - compact[i + c]));
                    if (d == 0) continue;
                    changed++;
                    maximum = Math.Max(maximum, d);
                    if (compact[i] == 115 && compact[i+1] == 217 && compact[i+2] == 255)
                        alteredBlue++;
                    int px = i / 4;
                    var point = new Vector2(px % size.X + .5f, px / size.X + .5f) - cameraDisc.Center;
                    var projected = WorldRenderer.SaturnRingProjection(point / cameraDisc.Radius);
                    double tol = 9.0 / cameraDisc.Radius;
                    if (projected.Radius < 1.2 - tol || projected.Radius > 2.3 + tol
                        || projected.Depth < -tol || Math.Abs(point.Length() - orbitPx) > 4.5)
                        outside++;
                }
                GD.Print($"CONTRASTE SATURNO NATIVO DIAG {name} {camera} cambios={changed} fuera={outside} maxCanal={maximum} azulAlterado={alteredBlue} admisible={maximum <= 1 && outside == 0 && alteredBlue == 0}");
            }

            async Task<(double A, double B, int SlowA, int SlowB)> MeasureFrames(
                string label, (bool Sky, int Outline) a, (bool Sky, int Outline) b,
                bool fullA = false, bool fullB = false, bool compareCrop = false)
            {
                var times = new[] {new List<double>(), new List<double>()};
                foreach (int side in new[] {0,1,1,0})
                {
                    var mode = side == 0 ? a : b;
                    renderer.SaturnRingForceFullSpriteForTest = side == 0 ? fullA : fullB;
                    renderer.MapSkyBenchmark = mode.Sky ? WorldRenderer.MapSkyMeasureMode.Replace
                        : WorldRenderer.MapSkyMeasureMode.Flat;
                    renderer.SaturnRingOrbitContrastEnabled = mode.Outline != 0;
                    renderer.SaturnRingOrbitContrastDenseForAudit = mode.Outline == 2;
                    await Draw(12);
                    var w = Stopwatch.StartNew();
                    double prev = 0;
                    for (int i=0;i<76;i++)
                    {
                        renderer.QueueRedraw();
                        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                        double ms = w.Elapsed.TotalMilliseconds;
                        if (i>0) times[side].Add(ms-prev);
                        prev = ms;
                    }
                }
                var p95 = times.Select(series => series.Order().ElementAt((int)(.95*series.Count))).ToArray();
                var slow = times.Select(series => series.Count(x=>x>33)).ToArray();
                string prefix = compareCrop ? "RECORTE SATURNO MATRIZ" : "CONTRASTE SATURNO MATRIZ";
                GD.Print($"{prefix} {name} {label} muestras=150 p95A={p95[0]:F2}ms p95B={p95[1]:F2}ms lentosA={slow[0]} lentosB={slow[1]}");
                return (p95[0],p95[1],slow[0],slow[1]);
            }

            async Task EqualSwitch(string test)
            {
                int count = renderer.SaturnRingOrbitContrastDraws;
                renderer.SaturnRingOrbitContrastEnabled = false;
                var a = await Capture(null,size);
                renderer.SaturnRingOrbitContrastEnabled = true;
                var b = await Capture(null,size);
                Need(a.AsSpan().SequenceEqual(b) && count == renderer.SaturnRingOrbitContrastDraws,
                    "Se aplicó el contorno en " + test);
            }
        }
        Need(cadenceFailures.Count == 0, "Regresión pareada de cuadro: " + string.Join("; ", cadenceFailures));
        GD.Print("CONTRASTE SATURNO OK pares=2 fuera=0 ruta=True nave=True rotulos=True lejos=True tierra=True luna=True io=True europa=True");

        (CelestialBody, double, Ors.Core.Numerics.Vec2d, Ors.Core.Numerics.Vec2d) Snapshot()
            => (flight.CurrentBody, flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity);
        async Task Draw(int frames)
        {
            renderer.QueueRedraw();
            for (int i=0;i<frames;i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        async Task<byte[]> Capture(string? file, Vector2I size)
        {
            await Draw(5);
            using Image image = root.GetTexture().GetImage();
            Need(image is not null && !image.IsEmpty() && image.GetSize()==size, "Framebuffer incorrecto.");
            image!.Convert(Image.Format.Rgba8);
            if (file is not null) Need(image.SavePng(Path.Combine(folder,file+".png"))==Error.Ok, "No se guardó " + file);
            return image.GetData();
        }
    }

    private static void Need(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }
}
