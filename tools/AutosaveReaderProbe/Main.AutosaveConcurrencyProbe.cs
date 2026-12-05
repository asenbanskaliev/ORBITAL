using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async void RunAutosaveConcurrencyProbe()
    {
        var tree = GetTree();
        int status = 1;
        using var atReplace = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var closing = new ManualResetEventSlim();
        bool selector = false;
        int reads = 0, workers = 0, exited = 0, deniedWrites = 0;
        int uiThread = System.Environment.CurrentManagedThreadId;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            Need(OperatingSystem.IsWindows(), "La prueba de compartición exige Windows.");
            string profile = OS.GetEnvironment("ORS_AUTOSAVE_RACE_PROFILE");
            Need(Path.IsPathFullyQualified(profile) && !Directory.Exists(profile), "El perfil no está aislado.");
            Directory.CreateDirectory(profile);
            GameFlow.UseUserDataDir(profile);
            GameFlow.Settings.AutoSaveIntervalSeconds = 60;
            bool fixedReader = OS.GetEnvironment("ORS_AUTOSAVE_RACE_EXPECT") == "arreglo";
            var earth = _system.Require("Earth");
            var largeFleet = new List<FlightSimulator>();
            for (int i = 0; i < 25; ++i)
            {
                var vessel = new Vessel($"Nave {i}");
                vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
                for (int j = 0; j < 20; ++j) vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 3 + j * 2);
                var sim = new FlightSimulator(_system, vessel, earth,
                    new OrbitalState(0, new Vec2d(earth.Radius + 100_000 + i * 5000, 0), Vec2d.Zero));
                sim.SetOrbit(100_000 + i * 5000);
                largeFleet.Add(sim);
            }
            ApplyLoadedFlight(new LoadedSave(largeFleet, _system, _world, null));
            await Frames(10);
            GD.Print("AUTOGUARDADO LECTURAS banco=25_naves_525_piezas");
            string directory = GameFlow.ArchiveDirectory;
            string primary = Path.Combine(directory, $"{Guid.Empty:N}.json");
            string backup = primary + PlayerFile.BackupSuffix;

            _sim.Vessel.Name = "Anterior";
            FlightArchiveStore.SaveAutomatic(directory, _sim, _fleet, GameFlow.Tutorials);
            byte[] earlier = File.ReadAllBytes(primary);
            Need(ReadName() == "Anterior", "No se preparó la generación previa.");
            ArchiveRaceEvents.Observer = phase =>
            {
                if (phase == "replace")
                {
                    Need(System.Environment.CurrentManagedThreadId != uiThread, "No se publicó en trabajador.");
                    Interlocked.Increment(ref workers);
                    atReplace.Set();
                    AwaitGate(release, "liberación de escritura");
                }
                else if (phase == "finish") finished.Set();
                else if (phase == "selector" && selector)
                {
                    Need(System.Environment.CurrentManagedThreadId == uiThread, "No es el lector del selector.");
                    Interlocked.Increment(ref reads);
                    try
                    {
                        using var forbidden = new FileStream(primary, FileMode.Open, System.IO.FileAccess.Write,
                            FileShare.Read | FileShare.Write | FileShare.Delete);
                    }
                    catch (IOException error) when ((error.HResult & 0xFFFF) == 32)
                    { Interlocked.Increment(ref deniedWrites); }
                    // El FileStream del selector ya está abierto y permanece
                    // abierto hasta que el SO haya aceptado o rechazado rotar.
                    release.Set();
                    AwaitGate(finished, "resultado de File.Replace con lector activo");
                }
                else if (phase == "close-enter") closing.Set();
                else if (phase == "close-leave") Interlocked.Increment(ref exited);
            };

            _sim.Vessel.Name = "Segunda";
            PrimeAutosave();
            await Until(atReplace);
            var competing = _pendingAutoSave ?? throw new InvalidOperationException("No se observó escritura activa.");
            string busyExport = Path.Combine(profile, "intento-exportar.json");
            var duringOpen = Timed(() => FlightArchiveStore.Open(directory, Guid.Empty));
            var duringExport = Timed(() => FlightArchiveStore.Export(directory, Guid.Empty, busyExport));
            Need(duringOpen.Busy == fixedReader && duringExport.Busy == fixedReader
                && (!fixedReader || !File.Exists(busyExport)), "Abrir/exportar no responde al escritor activo como corresponde.");
            if (fixedReader)
                Need(duringOpen.Milliseconds < 120 && duringExport.Milliseconds < 120,
                    "Abrir/exportar esperaron al escritor en vez de pedir reintento.");
            GD.Print(FormattableString.Invariant($"AUTOGUARDADO LECTURAS ACTIVO reintento={fixedReader} abrirMs={duringOpen.Milliseconds:F2} exportarMs={duringExport.Milliseconds:F2}"));
            if (fixedReader)
            {
                Localization.SetLanguage(Language.Spanish);
                OpenFlightArchives();
                var busyPanel = GetChildren().OfType<FlightArchivePanel>().Single();
                var load = busyPanel.FindChildren("*", "Button", recursive: true, owned: false)
                    .OfType<Button>().Single(b => b.Text == "Abrir");
                load.EmitSignal(BaseButton.SignalName.Pressed);
                load.EmitSignal(BaseButton.SignalName.Pressed);
                var notice = busyPanel.FindChild("FlightArchiveNotice", true, false) as Label;
                Need(notice?.Text.Contains("Vuelve a intentarlo", StringComparison.Ordinal) == true,
                    "El selector no avisa al jugador de que debe reintentar.");
                busyPanel.QueueFree();
                await Frames(2);
            }
            selector = true;
            OpenFlightArchives();
            selector = false;
            var panel = GetChildren().OfType<FlightArchivePanel>().Single();
            var items = panel.FindChild("FlightArchiveList", true, false) as ItemList
                ?? throw new InvalidOperationException("No está la lista real del selector.");
            Need(reads == 1 && deniedWrites == 1 && items.ItemCount == 1, "No hubo una única lectura concurrente o se perdió la ranura.");
            panel.QueueFree();
            bool collided = false;
            int errorCode = 0;
            try { await competing; }
            catch (IOException error) { collided = true; errorCode = error.HResult; }
            Need(fixedReader ? !collided : collided && (errorCode & 0xFFFF) == 32,
                "No se reprodujo el rojo esperado o la corrección sigue chocando al reemplazar.");
            if (collided)
                Need(File.ReadAllBytes(primary).SequenceEqual(earlier) && ReadName() == "Anterior",
                    "Tras el conflicto dejó de ser legible la generación exacta anterior.");
            else
                Need(ReadName() == "Segunda" && File.ReadAllBytes(backup).SequenceEqual(earlier),
                    "Tras rotar con lector, se perdió una generación.");
            GD.Print($"AUTOGUARDADO SELECTOR OK concurrencia=True ranura=True conflicto={collided} hresult=0x{errorCode:X8} generacionIntegra=True escrituraSobreHandleNegada=True");

            await Frames(4);
            var beforeRetry = File.ReadAllBytes(primary);
            atReplace.Reset(); release.Set(); finished.Reset();
            _sim.Vessel.Name = "Reintento";
            PrimeAutosave();
            await Until(finished);
            await Frames(4);
            Need(ReadName() == "Reintento" && File.ReadAllBytes(backup).SequenceEqual(beforeRetry),
                "El reintento no publicó ni conservó el respaldo byte a byte.");
            GD.Print("AUTOGUARDADO RECUPERACION OK reintento=True respaldoExacto=True");
            string exported = Path.Combine(profile, "exportacion-validada.json");
            var readyOpen = Timed(() => Need(ReadName() == "Reintento", "Abrir no devolvió la última generación."));
            var readyExport = Timed(() => FlightArchiveStore.Export(directory, Guid.Empty, exported));
            Need(!readyOpen.Busy && !readyExport.Busy && File.ReadAllBytes(primary).SequenceEqual(File.ReadAllBytes(exported)),
                "La exportación no coincide byte a byte con la generación publicada.");
            GD.Print(FormattableString.Invariant($"AUTOGUARDADO LECTURAS LIBRES abrirMs={readyOpen.Milliseconds:F2} exportarMs={readyExport.Milliseconds:F2} bytesExactos=True"));

            var beforeExit = File.ReadAllBytes(primary);
            atReplace.Reset(); release.Reset(); finished.Reset();
            _sim.Vessel.Name = "Al salir";
            PrimeAutosave();
            await Until(atReplace);
            Need(_pendingAutoSave is { IsCompleted: false }, "No había trabajo pendiente al cerrar.");
            foreach (var audio in GetChildren().OfType<AudioSystem>())
            foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>()) { player.Stop(); player.Stream = null; }
            SetProcess(false);
            await Frames(12);
            var releaser = Task.Run(() =>
            {
                AwaitGate(closing, "entrada real en _ExitTree");
                Thread.Sleep(125); // bloqueo artificial; no es una medición de rendimiento
                release.Set();
            });
            long start = Stopwatch.GetTimestamp();
            tree.Root.RemoveChild(this);
            double waitMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            await releaser;
            Need(exited == 1 && finished.IsSet && waitMs >= 100 && workers == 3,
                "Salir de Main no esperó el trabajo retenido.");
            Need(ReadName() == "Al salir" && File.ReadAllBytes(backup).SequenceEqual(beforeExit),
                "Salir no publicó la generación final o su respaldo no coincide.");
            GD.Print(FormattableString.Invariant($"AUTOGUARDADO CIERRE OK esperaForzada=125 esperaMedida={waitMs:F2} generacionIntegra=True respaldoExacto=True"));
            QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            status = 0;
        }
        catch (Exception error) { GD.PushError($"AUTOGUARDADO CONCURRENCIA FALLO {error}"); }
        finally
        {
            release.Set();
            ArchiveRaceEvents.Observer = null;
            tree.Quit(status);
        }

        string ReadName()
        {
            var archive = FlightArchiveStore.Open(GameFlow.ArchiveDirectory, Guid.Empty);
            Need(!archive.FromBackup, "Se recuperó mediante backup en vez de leer vivo válido.");
            var restored = FleetSaveService.Restore(FleetSaveService.FromJson(archive.FlightJson), _system);
            Need(restored.Count == 25 && restored.Sum(v => v.Vessel.Parts.Count) == 525, "La flota quedó incompleta.");
            return restored[0].Vessel.Name;
        }
        void PrimeAutosave()
        {
            _autoSaveClock.Reset();
            Need(!_autoSaveClock.Advance(59.999999, 60), "El banco no debe disparar el guardado.");
        }
        async Task Frames(int n) { for (var i = 0; i < n; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); }
        async Task Until(ManualResetEventSlim gate)
        {
            var start = Stopwatch.GetTimestamp();
            while (!gate.IsSet && Stopwatch.GetElapsedTime(start).TotalSeconds < 10) await Frames(1);
            Need(gate.IsSet, "No avanzó el protocolo de semáforos.");
        }
        static (bool Busy, double Milliseconds) Timed(Action action)
        {
            long start = Stopwatch.GetTimestamp();
            bool busy = false;
            try { action(); }
            catch (IOException error) when (error.GetType().Name == "FlightArchiveBusyException") { busy = true; }
            return (busy, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        static void AwaitGate(ManualResetEventSlim gate, string why)
            => Need(gate.Wait(TimeSpan.FromSeconds(10)), "Tiempo agotado: " + why);
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
