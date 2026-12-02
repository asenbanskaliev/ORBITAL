using Godot;

namespace Ors.Game;

public partial class Main
{
    // El lanzador debe proporcionar y comprobar el aislamiento antes de iniciar
    // Godot; esta comprobacion no sustituye al canario ni certifica una campaña.
    internal static bool StartC21Instrument()
    {
        string? durationText = C21Argument("--c21-duration=");
        string? intervalText = C21Argument("--c21-sample-seconds=");
        string? warpText = C21Argument("--c21-warp-index=");
        string? orbitText = C21Argument("--c21-orbit-altitude-m=");
        string? isolated = System.Environment.GetEnvironmentVariable("ORS_C21_ISOLATED_APPDATA");
        string? appData = System.Environment.GetEnvironmentVariable("APPDATA");

        double orbitAltitude = 0;
        if (!int.TryParse(durationText, out int duration) || (duration != 120 && duration != 600 && duration != 1800)
            || !double.TryParse(intervalText, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double interval)
            || !double.IsFinite(interval) || interval <= 0
            || !int.TryParse(warpText, out int warpIndex) || warpIndex < 0 || warpIndex > 3
            || (orbitText is not null && (!double.TryParse(orbitText, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out orbitAltitude)
                || !double.IsFinite(orbitAltitude) || orbitAltitude <= 0))
            || string.IsNullOrWhiteSpace(isolated) || string.IsNullOrWhiteSpace(appData)
            || !System.IO.Path.IsPathFullyQualified(isolated)
            || !System.String.Equals(System.IO.Path.GetFullPath(isolated).TrimEnd('\\', '/'),
                System.IO.Path.GetFullPath(appData).TrimEnd('\\', '/'), System.StringComparison.OrdinalIgnoreCase))
        {
            GD.Print("C21INSTRUMENT ERROR: requiere duracion 120/600/1800, intervalo positivo, indice warp 0..3, altura orbital opcional positiva y APPDATA aislado declarado por ORS_C21_ISOLATED_APPDATA.");
            SelfTest.Quit(1);
            return true;
        }

        C21Run(duration, interval, warpIndex, orbitText is null ? null : orbitAltitude);
        return false;
    }

    private static string? C21Argument(string prefix)
    {
        foreach (string arg in OS.GetCmdlineArgs())
            if (arg.StartsWith(prefix, System.StringComparison.Ordinal))
                return arg.Substring(prefix.Length);
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith(prefix, System.StringComparison.Ordinal))
                return arg.Substring(prefix.Length);
        return null;
    }

    private static async void C21Run(int duration, double interval, int warpIndex, double? orbitAltitude)
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Main scene)
            {
                GD.Print("C21INSTRUMENT ERROR: se necesita Main.tscn.");
                SelfTest.Quit(1);
                return;
            }

            if (orbitAltitude is double altitude)
            {
                var body = scene._sim.CurrentBody;
                if (altitude <= System.Math.Max(body.MaxTerrainHeight, body.AtmosphereHeight))
                {
                    GD.Print("C21INSTRUMENT NO_MEDIDO: la altura orbital debe superar el terreno maximo y la atmosfera.");
                    SelfTest.Quit(1);
                    return;
                }

                // La orbita es una configuracion exploratoria, no un presupuesto aprobado.
                GD.Print($"C21INSTRUMENT orbita_configurada cuerpo={body.CodeName} altura_m={altitude.ToString(System.Globalization.CultureInfo.InvariantCulture)} modo_anterior={scene._sim.Mode}");
                scene._sim.SetOrbit(altitude);
            }

            scene.Warp.SetIndex(warpIndex);
            ulong start = Time.GetTicksUsec();
            double simStart = scene._sim.Time;
            double nextSample = 0;
            double? previousSim = null;
            bool continuousAdvance = true;
            bool physicsFlight = true;
            GD.Print($"C21INSTRUMENT exploratoria_no_calificante duracion_s={duration} intervalo_s={interval.ToString(System.Globalization.CultureInfo.InvariantCulture)} warp_solicitado={warpIndex} configuracion={(orbitAltitude.HasValue ? "orbita_explicita" : "estado_existente")} calentamiento=no_definido aislamiento=responsabilidad_del_lanzador");

            while (true)
            {
                double elapsed = (Time.GetTicksUsec() - start) / 1_000_000.0;
                if (elapsed >= nextSample || elapsed >= duration)
                {
                    using var process = System.Diagnostics.Process.GetCurrentProcess();
                    process.Refresh();
                    double simTime = scene._sim.Time;
                    bool? advanced = previousSim.HasValue ? simTime > previousSim.Value : null;
                    if (advanced == false)
                        continuousAdvance = false;
                    if (scene._sim.Mode != Ors.Core.Physics.FlightMode.Physics || scene._paused
                        || scene._fleet is null || scene._renderer is null || !scene.Warp.IsPhysicsMode)
                        physicsFlight = false;
                    GD.Print("C21INSTRUMENT " + System.Text.Json.JsonSerializer.Serialize(new
                    {
                        real_seconds = elapsed,
                        sim_time = simTime,
                        sim_elapsed_seconds = simTime - simStart,
                        sim_advanced_since_previous_sample = advanced,
                        flight_mode = scene._sim.Mode.ToString(),
                        destruction_cause = scene._sim.LastDestruction?.ToString(),
                        scene_paused = scene._paused,
                        fleet_present = scene._fleet is not null,
                        renderer_present = scene._renderer is not null,
                        warp_index = scene.Warp.Index,
                        warp_physics = scene.Warp.IsPhysicsMode,
                        warp_speed = scene.Warp.Speed,
                        managed_bytes = System.GC.GetTotalMemory(false),
                        private_bytes = process.PrivateMemorySize64,
                        working_set_bytes = process.WorkingSet64
                    }));
                    previousSim = simTime;
                    nextSample = elapsed + interval;
                }

                if (elapsed >= duration)
                    break;
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            bool flightMeasured = orbitAltitude.HasValue && continuousAdvance && physicsFlight
                && scene._sim.Time > simStart;
            GD.Print($"C21INSTRUMENT FIN exploratoria_no_calificante vuelo={(flightMeasured ? "observado" : "NO_MEDIDO")}");
            SelfTest.Quit(0);
        }
        catch (System.Exception error)
        {
            GD.Print($"C21INSTRUMENT ERROR: {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }
}
