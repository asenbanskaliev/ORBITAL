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
            if (System.Environment.GetEnvironmentVariable("ORS_SATURNO_TONOS_AUDIT") == "1")
            {
                await AuditTints(name, size, renderer, Snapshot, Capture, Draw);
                continue;
            }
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

            // Tres cruces pareados del mismo ejecutable: un control sin cambios,
            // el coste del contorno sin cielo y el coste real con cielo.
            await MeasureFrames("A/A", (false,false), (false,false));
            await MeasureFrames("plano", (false,false), (false,true));
            var skyFrames = await MeasureFrames("estelar", (true,false), (true,true));
            // Medición complementaria que varía sólo el cielo, con el contorno activo.
            await MeasureFrames("solo-cielo", (false,true), (true,true));
            renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Production;
            GD.Print($"CONTRASTE SATURNO A/B {name} dentro={inside} fuera={outside} oscuro={darker} azul={blueCore} nave=True global=True cuadro150 p95A={skyFrames.A:F2}ms p95B={skyFrames.B:F2}ms lentosA={skyFrames.SlowA} lentosB={skyFrames.SlowB}");
            Need(skyFrames.B <= skyFrames.A+2 && skyFrames.SlowB <= skyFrames.SlowA+2,
                "Regresión pareada de cuadro.");

            async Task<(double A, double B, int SlowA, int SlowB)> MeasureFrames(
                string label, (bool Sky, bool Outline) a, (bool Sky, bool Outline) b)
            {
                var times = new[] {new List<double>(), new List<double>()};
                foreach (int side in new[] {0,1,1,0})
                {
                    var mode = side == 0 ? a : b;
                    renderer.MapSkyBenchmark = mode.Sky ? WorldRenderer.MapSkyMeasureMode.Replace
                        : WorldRenderer.MapSkyMeasureMode.Flat;
                    renderer.SaturnRingOrbitContrastEnabled = mode.Outline;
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
                GD.Print($"CONTRASTE SATURNO MATRIZ {name} {label} muestras=150 p95A={p95[0]:F2}ms p95B={p95[1]:F2}ms lentosA={slow[0]} lentosB={slow[1]}");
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
        if (System.Environment.GetEnvironmentVariable("ORS_SATURNO_TONOS_AUDIT") == "1")
        {
            Need(!_tintCadenceFailed, "La cadencia de tonos no supera la puerta o el control A/A no es comparable.");
            GD.Print("SATURNO TONOS OK pares=2 mismoBinario=True");
            return;
        }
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

    private async Task AuditTints(string name, Vector2I size, WorldRenderer renderer,
        Func<(CelestialBody, double, Ors.Core.Numerics.Vec2d, Ors.Core.Numerics.Vec2d)> snapshot,
        Func<string?, Vector2I, Task<byte[]>> capture, Func<int, Task> draw)
    {
        const string prefix = "res://Diagnostics/SaturnTonePrior/";
        var far = ResourceLoader.Load<Texture2D>(prefix + "anillo-lejano.webp");
        var near = ResourceLoader.Load<Texture2D>(prefix + "anillo-cercano.webp");
        Need(far is not null && near is not null, "Falta el retrato anterior de diagnóstico.");
        renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Replace;
        renderer.SaturnRingOrbitContrastEnabled = true;
        await draw(12);
        var state = snapshot();
        var disc = renderer.MapDiscFor(size);
        var markers = renderer.MapMarkers.ToArray();
        var labels = renderer.MapLabels.ToArray();
        int silhouette = renderer.SaturnRingOrbitContrastDraws;
        Need(silhouette > 0 && markers.Any(x => x.Active) && labels.Length > 0,
            "Sin filete, nave o rótulos: no se puede comparar la misma escena.");
        var replacement = renderer.SwapSaturnRingTintsForAudit(far!, near!);
        var previous = await capture(name + "-tono-anterior", size);
        renderer.SwapSaturnRingTintsForAudit(replacement.Far, replacement.Near);
        var current = await capture(name + "-tono-nuevo", size);
        renderer.SwapSaturnRingTintsForAudit(far!, near!);
        var previousAgain = await capture(null, size);
        Need(previous.AsSpan().SequenceEqual(previousAgain),
            "Cambiar la textura y volver alteró píxeles de la referencia.");
        int outside = 0, changed = 0;
        double tolerance = 3.2 / disc.Radius;
        for (int y=0;y<size.Y;y++)
        for (int x=0;x<size.X;x++)
        {
            int offset = (y*size.X+x)*4;
            if (previous.AsSpan(offset,4).SequenceEqual(current.AsSpan(offset,4))) continue;
            changed++;
            var point = (new Vector2(x+.5f,y+.5f)-disc.Center)/disc.Radius;
            var (radius, depth, _, _, _) = WorldRenderer.SaturnRingProjection(point);
            if (radius < 1.2-tolerance || radius > 2.3+tolerance
                || (point.Length() < 1-tolerance && depth < -tolerance))
                outside++;
        }
        var ship = markers.First(x=>x.Active).Position;
        int shipOffset = ((int)ship.Y*size.X+(int)ship.X)*4;
        Need(changed > 1000 && outside == 0 && state.Equals(snapshot()) && disc == renderer.MapDiscFor(size)
            && markers.SequenceEqual(renderer.MapMarkers) && labels.SequenceEqual(renderer.MapLabels)
            && previous.AsSpan(shipOffset,4).SequenceEqual(current.AsSpan(shipOffset,4)),
            $"Tonos {name}: cambios={changed}, fuera={outside}, o mapa/nave alterados.");
        GD.Print($"SATURNO TONOS VISUAL {name} cambia={changed} fuera={outside} nave=True geometria=True filete=True");
        var same = await Measure("A/A", false);
        var abba = await Measure("A/B", true);
        renderer.SwapSaturnRingTintsForAudit(replacement.Far, replacement.Near);
        bool hostComparable = Math.Abs(same.A-same.B) <= 2 && Math.Abs(same.SlowA-same.SlowB) <= 2;
        bool withinBudget = abba.B <= abba.A+2 && abba.SlowB <= abba.SlowA+2;
        GD.Print($"SATURNO TONOS PUERTA {name} anfitrion={hostComparable} presupuesto={withinBudget}");
        if (!hostComparable || !withinBudget)
            _tintCadenceFailed = true;

        async Task<(double A,double B,int SlowA,int SlowB)> Measure(string mode, bool newTint)
        {
            var times = new[] {new List<double>(), new List<double>()};
            foreach (int side in new[] {0,1,1,0})
            {
                bool newSide = side == 1 && newTint;
                renderer.SwapSaturnRingTintsForAudit(
                    newSide ? replacement.Far : far!, newSide ? replacement.Near : near!);
                await draw(12);
                var w = Stopwatch.StartNew();
                double prev = 0;
                for (int i=0;i<76;i++)
                {
                    renderer.QueueRedraw();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    double ms = w.Elapsed.TotalMilliseconds;
                    if (i>0) times[side].Add(ms-prev);
                    prev = ms;
                }
            }
            var p95 = times.Select(series => series.Order().ElementAt((int)(.95*series.Count))).ToArray();
            var slow = times.Select(series => series.Count(x=>x>33)).ToArray();
            GD.Print(FormattableString.Invariant($"SATURNO TONOS CADENCIA {name} {mode} muestras=150 p95A={p95[0]:F2}ms p95B={p95[1]:F2}ms lentosA={slow[0]} lentosB={slow[1]}"));
            return (p95[0],p95[1],slow[0],slow[1]);
        }
    }

    private bool _tintCadenceFailed;

    private static void Need(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }
}
