using Ors.Core.World;
using Xunit;
using Xunit.Abstractions;

namespace Ors.Core.Tests;

public sealed class FuzzPlatformSupportSequenceTests(ITestOutputHelper trace)
{
    [Theory]
    [InlineData(22103)]
    [InlineData(31907)]
    [InlineData(47421)]
    [InlineData(60181)]
    public void LaSecuenciaNoLiberaPorRepeticionOCorteEnTrazasReproducibles(int seed)
    {
        const int sessions = 1024;
        const int steps = 96;
        var random = new Random(seed);
        int releases = 0, aborts = 0, postRelease = 0, repeatedRequests = 0;

        for (int session = 0; session < sessions; session++)
        {
            var state = PlatformSupportState.Captured;
            int requests = 0, opens = 0, abortsInSession = 0, releasesInSession = 0;
            for (int step = 0; step < steps; step++)
            {
                var old = state;
                var input = Sample(random, step);
                var actual = PlatformSupportSequence.Advance(old, input);
                state = actual.State;
                requests += actual.Event == PlatformSupportEvent.IgnitionRequested ? 1 : 0;
                opens += actual.Event == PlatformSupportEvent.OpeningStarted ? 1 : 0;
                abortsInSession += actual.Event == PlatformSupportEvent.Aborted ? 1 : 0;
                releasesInSession += actual.Event == PlatformSupportEvent.Released ? 1 : 0;

                void Need(bool condition, string rule)
                {
                    if (!condition)
                        Assert.Fail(
                            $"semilla={seed}; traza={session}; paso={step}; previo={old}; lectura={input}; resultado={actual}; regla={rule}");
                }

                // El saldo representa si existe un intento vivo; no depende del
                // código que decide una transición ni de un orden de animación.
                int outstanding = requests - abortsInSession - releasesInSession;
                Need(outstanding is 0 or 1, "el adaptador no puede recibir dos encendidos pendientes");
                Need(opens <= requests && releasesInSession <= opens && releasesInSession <= 1,
                    "debe existir un inicio de apertura antes de la única suelta");
                Need((outstanding == 1) == (state is PlatformSupportState.IgnitionRequested or PlatformSupportState.Opening),
                    "el estado y los eventos de borde deben contar lo mismo");
                Need((state == PlatformSupportState.Released) == (releasesInSession == 1),
                    "la suelta permanece irreversible");

                if (old == PlatformSupportState.Released)
                {
                    postRelease++;
                    Need(actual.Event == PlatformSupportEvent.None, "ningún evento tras la suelta");
                }
                if (input.Command == PlatformSupportCommand.RequestIgnition && old != PlatformSupportState.Captured)
                {
                    repeatedRequests++;
                    Need(actual.Event != PlatformSupportEvent.IgnitionRequested, "una orden repetida no enciende dos veces");
                }
                if (input.Command == PlatformSupportCommand.Cut || input.SaveInProgress || !input.RealTime || !input.SweepClear)
                    Need(actual.Event != PlatformSupportEvent.Released, "un bloqueo gana incluso al último paso de apertura");
            }

            releases += releasesInSession;
            aborts += abortsInSession;
        }

        Assert.True(releases > 0 && aborts > 0 && postRelease > 0 && repeatedRequests > 0,
            $"La campaña {seed} no alcanzó todas las familias de transiciones.");
        trace.WriteLine($"semilla={seed} trazas={sessions} pasos={sessions * steps} sueltas={releases} abortos={aborts} pasosTrasSoltar={postRelease} ordenRepetida={repeatedRequests}");
    }

    private static PlatformSupportInput Sample(Random random, int step)
    {
        // Alterna ráfagas estables que permiten llegar a la suelta y ráfagas
        // ruidosas que fuerzan cortes, bloqueos y reinicios durante la apertura.
        bool stable = (step % 24) >= 16;
        int command = random.Next(8);
        return new(
            command < 3 ? PlatformSupportCommand.RequestIgnition
                : command == 7 ? PlatformSupportCommand.Cut : PlatformSupportCommand.None,
            Ready: random.Next(8) < (stable ? 7 : 4),
            SweepClear: random.Next(8) < (stable ? 7 : 6),
            OpeningComplete: random.Next(8) < 3,
            SaveInProgress: random.Next(stable ? 16 : 5) == 0,
            RealTime: random.Next(stable ? 16 : 6) != 0);
    }
}
