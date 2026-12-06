using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async void RunAutosaveWindowProbe()
    {
        const int fleetSize = 25, tanks = 20, before = 8, after = 24, rounds = 50;
        var tree = GetTree();
        int result = 1;
        try
        {
            string output = OS.GetEnvironment("ORS_AUTOSAVE_PROBE_OUT");
            string profile = OS.GetEnvironment("ORS_AUTOSAVE_PROBE_PROFILE");
            string version = OS.GetEnvironment("ORS_AUTOSAVE_PROBE_VERSION");
            bool asynchronous = version == "candidato";
            Need(Path.IsPathFullyQualified(output) && Path.IsPathFullyQualified(profile) &&
                !Directory.Exists(profile) && (asynchronous || version == "base"), "Perfil o salida de banco inválidos.");
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            Directory.CreateDirectory(profile);
            GameFlow.UseUserDataDir(profile);
            var expectedSize = new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = expectedSize;
            tree.Root.Size = expectedSize;
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
            var body = _system.Require("Earth");
            var list = new List<FlightSimulator>();
            // Mismo diseño, órbitas, orden y cantidades que la sonda de consola de #412.
            for (int i = 0; i < fleetSize; i++)
            {
                var vessel = new Vessel($"Nave {i}");
                vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
                for (int j = 0; j < tanks; j++)
                    vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 3 + j * 2);
                var sim = new FlightSimulator(_system, vessel, body,
                    new OrbitalState(0, new Vec2d(body.Radius + 100_000 + i * 5000, 0), Vec2d.Zero));
                sim.SetOrbit(100_000 + i * 5000);
                list.Add(sim);
            }
            ApplyLoadedFlight(new LoadedSave(list, _system, _world, null));
            GameFlow.Settings.AutoSaveIntervalSeconds = 60;
            var events = new ConcurrentQueue<(string Phase, long Time, int Thread)>();
            AutosaveProbeEvents.Observer = (phase, timestamp, thread) => events.Enqueue((phase, timestamp, thread));
            int renderThread = System.Environment.CurrentManagedThreadId;
            var samples = new List<string> { "disparo,fotograma_relativo,ms" };
            var phases = new List<string> { "disparo,hilo_captura,hilo_escritura,json_ms,validacion_ms,cola_ms,sobre_ms,preparacion_ms,escritura_ms,total_ms,bytes" };
            var trigger = new List<double>();
            var surrounding = new List<double>();
            DateTimeOffset previous = DateTimeOffset.MinValue;
            await Draws(40);
            Need(tree.Root.Size == expectedSize && tree.Root.GetTexture().GetSize() == expectedSize, "Raster o ventana inesperados.");

            string[] expectedPhases = new[] { "captura", "json", "vuelo_validado", "sobre_inicio", "sobre_listo", "escritura", "publicado" };
            for (int round = 0; round <= rounds; round++)
            {
                // La primera generación calienta JIT y prepara la sustitución
                // con respaldo. No se mezcla creación en frío con reemplazos.
                events.Clear();
                var frames = new List<long>();
                for (int i = 0; i <= before + 1; i++) frames.Add(await Draw());
                _autoSaveClock.Reset();
                Need(!_autoSaveClock.Advance(59.999999, GameFlow.Settings.AutoSaveIntervalSeconds),
                    "El banco disparó fuera del Main real.");
                for (int i = 0; i < 600; i++)
                {
                    frames.Add(await Draw());
                    var trace = events.ToArray();
                    if (trace.Length == expectedPhases.Length && frames.Count > frames.FindIndex(t => t >= trace[0].Time) + after
                        && frames[^1] > trace[^1].Time) break;
                }
                var marks = events.ToArray();
                Need(marks.Select(m => m.Phase).SequenceEqual(expectedPhases),
                    "No se observó exactamente una transacción de autoguardado.");
                Need(marks[0].Thread == renderThread && marks[1].Thread == renderThread && marks[2].Thread == renderThread
                    && marks.Skip(3).All(mark => mark.Thread == marks[3].Thread) && (marks[3].Thread != renderThread) == asynchronous,
                    "No se verificó la atribución de captura y escritura a sus hilos.");
                int pivot = frames.FindIndex(t => t >= marks[0].Time);
                Need(pivot > before && frames.Count > pivot + after, "Faltan fotogramas alrededor del disparo.");
                await Draws(12); // fuera de medición: notificación del trabajador
                var slot = FlightArchiveStore.Open(GameFlow.ArchiveDirectory, Guid.Empty);
                var saved = FleetSaveService.Restore(FleetSaveService.FromJson(slot.FlightJson), _system);
                Need(!slot.FromBackup && slot.Summary.Automatic && slot.Summary.SavedAtUtc > previous
                    && saved.Select(v => v.Vessel.Name).SequenceEqual(list.Select(v => v.Vessel.Name))
                    && saved.Sum(v => v.Vessel.Parts.Count) == fleetSize * (tanks + 1), "Generación incompleta o antigua.");
                previous = slot.Summary.SavedAtUtc;
                long bytes = new FileInfo(Path.Combine(GameFlow.ArchiveDirectory, $"{Guid.Empty:N}.json")).Length;
                if (round == 0) { await Draws(20); continue; }
                for (int k = pivot - before; k <= pivot + after; ++k)
                {
                    double frame = Ms(frames[k - 1], frames[k]);
                    int relative = k - pivot;
                    samples.Add(FormattableString.Invariant($"{round},{relative},{frame:F4}"));
                    if (relative == 0) trigger.Add(frame);
                    surrounding.Add(frame);
                }
                phases.Add(FormattableString.Invariant($"{round},{marks[0].Thread},{marks[3].Thread},{Ms(marks[0].Time, marks[1].Time):F4},{Ms(marks[1].Time, marks[2].Time):F4},{Ms(marks[2].Time, marks[3].Time):F4},{Ms(marks[3].Time, marks[4].Time):F4},{Ms(marks[0].Time, marks[asynchronous ? 2 : 4].Time):F4},{Ms(marks[5].Time, marks[6].Time):F4},{Ms(marks[0].Time, marks[6].Time):F4},{bytes}"));
                await Draws(20);
            }
            Directory.CreateDirectory(output);
            File.WriteAllLines(Path.Combine(output, "fotogramas.csv"), samples);
            File.WriteAllLines(Path.Combine(output, "fases.csv"), phases);
            foreach (var group in new[] { (Name: "disparo", Values: trigger), (Name: "alrededor", Values: surrounding) })
            {
                group.Values.Sort();
                GD.Print(FormattableString.Invariant($"AUTOGUARDADO VENTANA {group.Name} n={group.Values.Count} p95_ms={Quantile(group.Values, .95):F3} p99_ms={Quantile(group.Values, .99):F3} peor_ms={group.Values[^1]:F3}"));
            }
            GD.Print($"AUTOGUARDADO VENTANA OK version={version} naves=25 piezas=525 disparos={rounds} raster=1280x720");
            result = 0;
        }
        catch (Exception error) { GD.PushError($"AUTOGUARDADO VENTANA FALLO {error}"); }
        finally
        {
            AutosaveProbeEvents.Observer = null;
            SetProcess(false);
            foreach (var audio in GetChildren().OfType<AudioSystem>())
            foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>()) { player.Stop(); player.Stream = null; }
            var end = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(end).TotalMilliseconds < 100) await Draw();
            tree.Quit(result);
        }

        async Task<long> Draw()
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            return Stopwatch.GetTimestamp();
        }
        async Task Draws(int count) { for (int i = 0; i < count; ++i) await Draw(); }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static double Ms(long a, long b) => Stopwatch.GetElapsedTime(a, b).TotalMilliseconds;
        static double Quantile(List<double> ordered, double p) => ordered[(int)Math.Ceiling(p * ordered.Count) - 1];
    }
}
