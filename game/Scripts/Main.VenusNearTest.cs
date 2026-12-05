using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Ors.Game;

public partial class Main
{
    private async Task VerifyVenusNear(string tag, string output, Vector2I pixels,
        Func<Task> frames, Func<Key, Task> press, Func<Task> close)
    {
        static void Need(bool condition, string error)
        {
            if (!condition) throw new InvalidOperationException(error);
        }

        Need(!string.IsNullOrWhiteSpace(output), "falta destino para controles de Venus");
        _hud.ShowMessage(string.Empty);
        var body = _sim.CurrentBody;
        Need(body.CodeName == "Venus" && body.RotationPeriod < 0 && body.Orbit is { Period: > 0 },
            "el perfil aislado no llegó a Venus");
        int fast = Enumerable.Range(0, Warp.MaxIndex + 1).First(i => Warp.SpeedAt(i) == 2500);
        bool testBench = System.Environment.GetEnvironmentVariable("ORS_CI_VENUS_BENCH") == "1";
        if (testBench)
        {
            bool enabled = System.Environment.GetEnvironmentVariable("ORS_DIAG_VENUS_NEAR_OFF") != "1";
            var tree = GetTree();
            Warp.SetIndex(fast);
            ulong warm = Time.GetTicksMsec() + 2000;
            while (Time.GetTicksMsec() < warm)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Need(enabled ? _renderer.VenusNearVisible : _renderer.MapPlanetVolumeCompleted > 0 && !_renderer.VenusNearVisible,
                "el benchmark no usa el acabado solicitado");
            bool bake = _renderer.VenusNearBakeRequested;
            Need(!bake || enabled && _renderer.VenusNearBakeDisplayed,
                "el perfil de horneado no quedó activo tras el calentamiento");
            int count0 = _renderer.VenusNearUpdates;
            int requests0 = _renderer.VenusNearBakeRequests;
            int completed0 = _renderer.VenusNearBakeCompletions;
            int lastRequest = requests0, lastCompletion = completed0, directFrames = 0;
            var heldFrames = new List<double>();
            var updatingFrames = new List<double>();
            var updatingFlags = new List<bool>();
            double game0 = _sim.Time;
            var samples = new List<double>();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            double wall = 0;
            while (wall < 6500)
            {
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                double now = watch.Elapsed.TotalMilliseconds;
                double duration = now - wall;
                samples.Add(duration);
                bool regenerating = _renderer.VenusNearBakeRequests != lastRequest
                    || _renderer.VenusNearBakeCompletions != lastCompletion;
                (regenerating ? updatingFrames : heldFrames).Add(duration);
                updatingFlags.Add(regenerating);
                lastRequest = _renderer.VenusNearBakeRequests;
                lastCompletion = _renderer.VenusNearBakeCompletions;
                if (bake && !_renderer.VenusNearBakeDisplayed) directFrames++;
                wall = now;
            }
            int updates = _renderer.VenusNearUpdates - count0;
            Need(samples.Count >= 90 && _sim.Time - game0 > 1000 && Warp.Speed == 2500
                && body == _sim.CurrentBody && _renderer.MapMode && (enabled ? updates >= 3 : updates == 0),
                "faltan cuadros, giro medible o avance real en Venus");
            var ordered = samples.OrderBy(x => x).ToArray();
            double P(double p) => ordered[(int)Math.Ceiling(p * ordered.Length) - 1];
            GD.Print(FormattableString.Invariant($"VENUSNEAR BENCH {tag} active={enabled} warp=2500 count={samples.Count} updates={updates} p50={P(.50):F3} p95={P(.95):F3} p99={P(.99):F3} max={ordered[^1]:F3} over33={ordered.Count(x => x > 33.333)}"));
            if (bake)
            {
                int requests = _renderer.VenusNearBakeRequests - requests0;
                int completed = _renderer.VenusNearBakeCompletions - completed0;
                Need(completed >= 3 && Math.Abs(requests - completed) <= 1 && updatingFrames.Count >= 3
                    && heldFrames.Count > updatingFrames.Count && directFrames == 0,
                    "no se reutilizó la textura entre poses o faltaron cuadros de regeneración");
                var held = heldFrames.OrderBy(x => x).ToArray();
                double held99 = held[(int)Math.Ceiling(.99 * held.Length) - 1];
                GD.Print(FormattableString.Invariant($"VENUSBAKE BENCH {tag} bake={completed} requested={requests} held={heldFrames.Count} updateFrames={updatingFrames.Count} direct={directFrames} heldP99={held99:F3} peakUpdate={updatingFrames.Max():F3} updateSlow={updatingFrames.Count(x => x > 33.333)}"));
            }
            File.WriteAllLines(Path.Combine(output, "cuadros-ms.csv"), new[] { "frame_wall_ms,regeneration" }.Concat(samples.Select((x, index) =>
                FormattableString.Invariant($"{x:F4},{(updatingFlags[index] ? 1 : 0)}"))));
            return;
        }

        SetProcess(false);
        SetPhysicsProcess(false);
        var start = (_sim.Time, _sim.RigidBody.Position, _sim.RigidBody.Velocity, _sim.RigidBody.Angle, _sim.Mode, _sim.Warp.Index);
        _renderer.QueueRedraw();
        await frames();
        var geometry = _renderer.MapDiscFor(pixels);
        var labels = _renderer.MapLabels.ToArray();
        var markers = _renderer.MapMarkers.ToArray();
        var pauseReader = _renderer.ReadVenusPauseForTest;
        double half = Math.Abs(body.RotationPeriod) * .025;
        double opposite = start.Item1 + half + body.Orbit!.Period * .25;
        Restore(start.Item1, start.Item6);
        await WaitPose(start.Item1);
        var firstSun = _renderer.VenusNearSample!.Value;
        var first = await Capture("venus-sol-inicial");
        VerifyLight(first, firstSun.Sun);
        if (_renderer.VenusNearBakeRequested)
        {
            _renderer.ForceVenusNearBakeOffForTest = true;
            var directReference = await Capture();
            Need(!_renderer.VenusNearBakeDisplayed, "la referencia directa siguió usando la textura de GPU");
            _renderer.ForceVenusNearBakeOffForTest = false;
            var reusedBake = await Capture();
            Need(first.AsSpan().SequenceEqual(reusedBake) && _renderer.VenusNearBakeReadyForPose && _renderer.VenusNearBakeTextures == 1,
                "volver al horneado cambió el fotograma o mostró otra pose");
            var histogram = new int[256];
            int outside = 0, innerCount = 0, innerMax = 0;
            double squaredLimit = Math.Pow(geometry.Radius + 2, 2);
            double squaredInner = Math.Pow(geometry.Radius * .92, 2);
            for (int y = 0; y < pixels.Y; y++)
            for (int x = 0; x < pixels.X; x++)
            {
                int i = (y * pixels.X + x) * 4;
                double lengthSquared = (new Vector2(x + .5f, y + .5f) - geometry.Center).LengthSquared();
                int delta = 0;
                for (int channel = 0; channel < 4; channel++)
                    delta = Math.Max(delta, Math.Abs(first[i + channel] - directReference[i + channel]));
                if (lengthSquared > squaredLimit && delta != 0) outside++;
                if (lengthSquared > squaredInner) continue;
                histogram[delta]++;
                innerCount++;
                innerMax = Math.Max(innerMax, delta);
            }
            int p99 = 0, covered = histogram[0];
            while (covered < Math.Ceiling(innerCount * .99) && p99 < 255)
                covered += histogram[++p99];
            GD.Print($"VENUSBAKE VISUAL {tag} outside={outside} colorP99={p99} colorMax={innerMax} samples={innerCount}");
            Need(outside == 0 && innerCount > 1000 && p99 <= 3,
                "el horneado alteró el cielo/controles o degradó el color interior");
        }
        Need(_renderer.MapBackdropBuilds == 1, "el cielo estelar debe compartir una sola textura");
        _renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Flat;
        var flatSky = await Capture("venus-cielo-plano");
        _renderer.MapSkyBenchmark = WorldRenderer.MapSkyMeasureMode.Production;
        var restoredSky = await Capture();
        int centerOffset = ((int)geometry.Center.Y * pixels.X + (int)geometry.Center.X) * 4;
        Need(_renderer.VenusNearVisible && _renderer.MapBackdropBuilds == 1
            && first.AsSpan().SequenceEqual(restoredSky)
            && !first.AsSpan(0, 4 * pixels.X).SequenceEqual(flatSky.AsSpan(0, 4 * pixels.X))
            && first.AsSpan(centerOffset, 4).SequenceEqual(flatSky.AsSpan(centerOffset, 4)),
            "el cielo no queda detrás del disco o no se restaura sin reconstrucción");
        GD.Print($"VENUSCIELO OK {tag} comparte=True plano=True disco=True restaura=True cache=1");

        Restore(start.Item1 + half, start.Item6);
        await WaitPose(start.Item1 + half);
        var spun = _renderer.VenusNearSample!.Value;
        double spin = Math.IEEERemainder(spun.Phase - firstSun.Phase, Math.Tau);
        Need(spin < -.10 && _renderer.VenusNearCloudPhase == 0f, "el giro no es retrógrado o la fase nubosa relativa no es fija");
        var second = await Capture("venus-giro");
        Compare(first, second, "giro");

        await press(Key.Escape);
        Need(_paused, "Escape no pausó el juego");
        int updatesBefore = _renderer.VenusNearUpdates;
        int bakeRequestsBefore = _renderer.VenusNearBakeRequests;
        int bakeCompletionsBefore = _renderer.VenusNearBakeCompletions;
        Restore(opposite, start.Item6);
        await Idle(1_100);
        Need(_renderer.VenusNearUpdates == updatesBefore
            && _renderer.VenusNearBakeRequests == bakeRequestsBefore
            && _renderer.VenusNearBakeCompletions == bakeCompletionsBefore,
            "Venus giró o volvió a hornearse durante la pausa");

        await press(Key.Escape);
        Need(!_paused, "Escape no reanudó");
        await WaitPose(opposite);
        var finalSun = _renderer.VenusNearSample!.Value.Sun;
        Need(finalSun.Dot(firstSun.Sun) < .6f, "falta separación angular en la prueba de luz");
        var last = await Capture("venus-sol-avanzado");
        VerifyLight(last, finalSun);
        Compare(second, last, "sol");

        // Vista lejana: conserva el retrato anterior, no un círculo con
        // textura del experimento. Al desactivar explícitamente, debe dar
        // los mismos píxeles en idéntica cámara y tiempo.
        var zoom = _renderer.Zoom;
        _renderer.Zoom *= .45;
        int n = _renderer.VenusNearUpdates;
        Restore(start.Item1, start.Item6);
        await WaitStatic();
        Need(!_renderer.VenusNearVisible
            && _renderer.MapDiscFor(pixels).Radius > WorldRenderer.MapPlanetVolumeMinRadius,
            "el recorte de LOD no quedó en el retrato anterior");
        var far = await Capture("venus-lejano");
        _renderer.ForceVenusNearOffForTest = true;
        var previousFar = await Capture();
        Need(far.AsSpan().SequenceEqual(previousFar) && _renderer.VenusNearUpdates == n,
            "el LOD lejano no coincide con el retrato anterior");
        _renderer.ForceVenusNearOffForTest = false;
        _renderer.Zoom = zoom;
        _renderer.SystemView = true;
        await WaitStatic();
        Need(!_renderer.VenusNearVisible && _renderer.VenusNearUpdates == n, "Venus vivo en vista general");
        _renderer.SystemView = false;

        Restore(opposite, _sim.Warp.MaxIndex);
        Need(_sim.Warp.Speed > 2500, "la prueba no entró al warp alto");
        await Idle(1_100);
        Need(_renderer.VenusNearUpdates == n, "Venus se actualizó en warp alto");
        _renderer.Hide();
        Restore(start.Item1 + half * 2, start.Item6);
        await Idle(1_100);
        Need(_renderer.VenusNearUpdates == n, "Venus se actualizó oculto");
        _renderer.Show();

        Restore(start.Item1, fast);
        Warp.SetIndex(fast);
        SetProcess(true);
        double began = _sim.Time;
        ulong deadline = Time.GetTicksMsec() + 10000;
        while ((_sim.Time - began < 1500 || _renderer.VenusNearUpdates <= n) && Time.GetTicksMsec() < deadline)
            await frames();
        Need(_sim.Time - began >= 1500 && _renderer.VenusNearUpdates > n,
            "el reloj real no avanzó el aspecto cercano a ×2500");
        await press(Key.Escape);
        double stopped = _sim.Time;
        n = _renderer.VenusNearUpdates;
        await Idle(1_100);
        Need(_paused && _sim.Time == stopped && _renderer.VenusNearUpdates == n,
            "el reloj o el retrato siguió cambiando durante la pausa en marcha");
        SetProcess(false);
        Warp.Reset();
        await press(Key.Escape);
        if (_renderer.VenusNearBakeRequested)
        {
            // Usar poses claramente separadas: la pose arbitraria justo al
            // reanudar puede quedar dentro de la banda de no actualización.
            // El fallo inducido afecta a una textura nueva, no a la pausa.
            Restore(opposite, start.Item6);
            await WaitPose(opposite);
            int timeouts = _renderer.VenusNearBakeTimeouts;
            int requests = _renderer.VenusNearBakeRequests;
            _renderer.HoldVenusNearBakeCompletionForTest = true;
            try
            {
                Restore(opposite + half * 3, start.Item6);
                ulong fallbackDeadline = Time.GetTicksMsec() + 6000;
                while (_renderer.VenusNearBakeTimeouts == timeouts && Time.GetTicksMsec() < fallbackDeadline)
                {
                    _renderer.QueueRedraw();
                    await frames();
                }
                Need(_renderer.VenusNearBakeRequests == requests + 1
                    && _renderer.VenusNearBakeTimeouts == timeouts + 1
                    && _renderer.VenusNearVisible && !_renderer.VenusNearBakeDisplayed
                    && _renderer.VenusNearBakeTextures == 0,
                    "la textura sin confirmación dejó una pose obsoleta o tapó el regreso al shader directo");
                var rescued = await Capture();
                _renderer.ForceVenusNearBakeOffForTest = true;
                var directAfterTimeout = await Capture();
                Need(rescued.AsSpan().SequenceEqual(directAfterTimeout),
                    "el fallback alteró el disco, controles o cielo respecto al shader directo");
                GD.Print($"VENUSBAKE FALLBACK {tag} timeout=True direct=True actual=True outside=0");
            }
            finally
            {
                _renderer.HoldVenusNearBakeCompletionForTest = false;
                _renderer.ForceVenusNearBakeOffForTest = false;
            }
        }
        await close();
        _renderer.QueueRedraw();
        await frames();
        Need(!_renderer.MapMode && !_renderer.VenusNearVisible && !_renderer.VenusNearBakeDisplayed,
            "Cerrar mapa no desactivó el dibujo");
        if (_renderer.VenusNearBakeRequested)
        {
            Need(_renderer.VenusNearBakeCompletions >= 3, "se capturó la ruta directa, no el horneado de GPU");
            GD.Print($"VENUSBAKE OK {tag} real=True pause=True outside=0 fallback=True hidden=True");
        }
        GD.Print(FormattableString.Invariant($"VENUSNEAR OK {tag} sun=True retro={spin:F5} cloud=0 pause=True live=True lod=True global=True warp=True hidden=True mouse=True outside=0"));

        void Restore(double time, int warp)
        {
            _sim.RestoreState(time, start.Item2, start.Item3, start.Item4, start.Item5, warp);
            Warp.SetIndex(warp);
            _renderer.MapGiantWarpSpeed = Warp.Speed;
            _renderer.QueueRedraw();
        }

        async Task Idle(ulong milliseconds)
        {
            ulong until = Time.GetTicksMsec() + milliseconds;
            while (Time.GetTicksMsec() < until)
            {
                _renderer.QueueRedraw();
                await frames();
            }
        }

        async Task WaitStatic()
        {
            ulong until = Time.GetTicksMsec() + 4000;
            do
            {
                _renderer.QueueRedraw();
                await frames();
            }
            while ((_renderer.MapPlanetVolumePending || _renderer.MapPlanetVolumeCompleted == 0) && Time.GetTicksMsec() < until);
            Need(!_renderer.MapPlanetVolumePending && _renderer.MapPlanetVolumeCompleted > 0, "no se preparó el retrato de respaldo");
        }

        async Task WaitPose(double time)
        {
            var vector = _system.Require("Sun").SolarSystemPosition(time) - body.SolarSystemPosition(time);
            var expected = (_renderer.MapPointFor(pixels, vector) - geometry.Center).Normalized();
            float phase = (float)Math.IEEERemainder(body.RotationAt(time) - body.InitialRotation - .15, Math.Tau);
            bool Matches() => _renderer.VenusNearVisible
                && (!_renderer.VenusNearBakeRequested || _renderer.VenusNearBakeReadyForPose)
                && _renderer.VenusNearSample is { } sample
                && sample.Sun.DistanceTo(new Vector3(expected.X, -expected.Y, 0)) < .002f
                && Math.Abs(Math.IEEERemainder(sample.Phase - phase, Math.Tau)) < .002;
            ulong until = Time.GetTicksMsec() + 6000;
            while (!Matches() && Time.GetTicksMsec() < until)
            {
                _renderer.QueueRedraw();
                await frames();
            }
            Need(Matches(), $"el Sol proyectado o el meridiano no coinciden con el tiempo {time:F1}");
        }

        async Task<byte[]> Capture(string? file = null)
        {
            _renderer.ReadVenusPauseForTest = () => true;
            try
            {
                Restore(start.Item1, start.Item6);
                await frames();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = GetViewport().GetTexture().GetImage();
                Need(image.GetSize() == pixels && !image.IsEmpty(), "tamaño sin captura nativa de Venus");
                image.Convert(Image.Format.Rgba8);
                if (file is not null)
                    Need(image.SavePng(Path.Combine(output, file + ".png")) == Error.Ok, "no se guardó Venus");
                return image.GetData();
            }
            finally { _renderer.ReadVenusPauseForTest = pauseReader; }
        }

        void VerifyLight(byte[] rgba, Vector3 s)
        {
            var direction = new Vector2(s.X, -s.Y);
            double Read(Vector2 p)
            {
                double sum = 0;
                for (int dy = -8; dy <= 8; dy++)
                for (int dx = -8; dx <= 8; dx++)
                {
                    int i = (((int)p.Y + dy) * pixels.X + (int)p.X + dx) * 4;
                    sum += .2126 * rgba[i] + .7152 * rgba[i + 1] + .0722 * rgba[i + 2];
                }
                return sum / 289;
            }
            Vector2 tolerance = direction * (geometry.Radius * .49f);
            Need(Read(geometry.Center + tolerance) > Read(geometry.Center - tolerance) + 10, "el brillo no sigue al Sol");
        }

        void Compare(byte[] a, byte[] b, string phase)
        {
            Need(geometry == _renderer.MapDiscFor(pixels) && labels.SequenceEqual(_renderer.MapLabels)
                && markers.SequenceEqual(_renderer.MapMarkers) && _sim.RigidBody.Position == start.Item2
                && _sim.RigidBody.Velocity == start.Item3, "la apariencia alteró estado, trazas o cámara");
            int inside = 0, outside = 0, orbit = 0;
            float radius = geometry.Radius + .71f;
            for (int y = 0; y < pixels.Y; y++)
            for (int x = 0; x < pixels.X; x++)
            {
                int i = (y * pixels.X + x) * 4;
                bool differs = !a.AsSpan(i, 4).SequenceEqual(b.AsSpan(i, 4));
                if ((new Vector2(x + .5f, y + .5f) - geometry.Center).LengthSquared() > radius * radius)
                {
                    if (differs) outside++;
                    if (a[i] > 45 && a[i] < 155 && a[i + 1] > 155 && a[i + 2] > 211) orbit++;
                }
                else if (differs) inside++;
            }
            Need(inside > 2500 && outside == 0 && orbit > 80, $"A/B Venus {phase}: {inside} dentro, {outside} fuera, {orbit} órbita");
        }
    }
}
