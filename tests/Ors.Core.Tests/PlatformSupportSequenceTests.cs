using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class PlatformSupportSequenceTests
{
    private static PlatformSupportInput Clear => new(
        PlatformSupportCommand.None, Ready: true, SweepClear: true,
        OpeningComplete: true, SaveInProgress: false, RealTime: true);

    [Fact]
    public void LaSecuenciaNoSaltaEstadosNiEmiteDosLiberaciones()
    {
        var ignition = PlatformSupportSequence.Advance(PlatformSupportState.Captured,
            Clear with { Command = PlatformSupportCommand.RequestIgnition });
        Assert.Equal(PlatformSupportState.IgnitionRequested, ignition.State);
        Assert.Equal(PlatformSupportEvent.IgnitionRequested, ignition.Event);

        var opening = PlatformSupportSequence.Advance(ignition.State, Clear);
        Assert.Equal(PlatformSupportState.Opening, opening.State);
        Assert.Equal(PlatformSupportEvent.OpeningStarted, opening.Event);

        var released = PlatformSupportSequence.Advance(opening.State, Clear);
        Assert.Equal(PlatformSupportState.Released, released.State);
        Assert.Equal(PlatformSupportEvent.Released, released.Event);
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Released, PlatformSupportEvent.None),
            PlatformSupportSequence.Advance(released.State, Clear));
    }

    [Fact]
    public void SinOrdenOConLecturasIncompletasNoSeLibera()
    {
        var captured = PlatformSupportSequence.Advance(PlatformSupportState.Captured, Clear);
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.None), captured);
        var wait = PlatformSupportSequence.Advance(PlatformSupportState.IgnitionRequested,
            Clear with { Ready = false });
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.IgnitionRequested, PlatformSupportEvent.None), wait);
        var opening = PlatformSupportSequence.Advance(PlatformSupportState.Opening,
            Clear with { OpeningComplete = false });
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Opening, PlatformSupportEvent.None), opening);
    }

    [Theory]
    [InlineData(PlatformSupportState.IgnitionRequested)]
    [InlineData(PlatformSupportState.Opening)]
    public void CorteOBloqueoDelBarridoAnulaAntesDeSoltar(PlatformSupportState state)
    {
        var aborted = new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.Aborted);
        Assert.Equal(aborted, PlatformSupportSequence.Advance(state,
            Clear with { Command = PlatformSupportCommand.Cut }));
        Assert.Equal(aborted, PlatformSupportSequence.Advance(state, Clear with { SweepClear = false }));
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.None),
            PlatformSupportSequence.Advance(aborted.State, Clear));
    }

    [Fact]
    public void PerderLaCondicionDeSalidaDuranteLaAperturaNoSueltaLaNave()
    {
        var result = PlatformSupportSequence.Advance(PlatformSupportState.Opening, Clear with { Ready = false });
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.Aborted), result);
    }

    [Fact]
    public void NoSeSolicitaEncendidoConBarridoBloqueado()
    {
        Assert.Equal(new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.None),
            PlatformSupportSequence.Advance(PlatformSupportState.Captured,
                Clear with { Command = PlatformSupportCommand.RequestIgnition, SweepClear = false }));
    }

    [Fact]
    public void BloqueosDeGuardadoYTiempoNoPermitenEmpezarNiSoltar()
    {
        var request = Clear with { Command = PlatformSupportCommand.RequestIgnition };
        var unchanged = new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.None);
        var aborted = new PlatformSupportResult(PlatformSupportState.Captured, PlatformSupportEvent.Aborted);
        Assert.Equal(unchanged, PlatformSupportSequence.Advance(PlatformSupportState.Captured,
            request with { SaveInProgress = true }));
        Assert.Equal(unchanged, PlatformSupportSequence.Advance(PlatformSupportState.Captured,
            request with { RealTime = false }));
        foreach (var active in new[] { PlatformSupportState.IgnitionRequested, PlatformSupportState.Opening })
        {
            Assert.Equal(aborted, PlatformSupportSequence.Advance(active, Clear with { SaveInProgress = true }));
            Assert.Equal(aborted, PlatformSupportSequence.Advance(active, Clear with { RealTime = false }));
        }
    }

    [Theory]
    [InlineData(PlatformSupportState.Captured, true, false)]
    [InlineData(PlatformSupportState.IgnitionRequested, false, false)]
    [InlineData(PlatformSupportState.Opening, false, false)]
    [InlineData(PlatformSupportState.Released, true, true)]
    public void SoloLosEstadosEstablesSeGuardanYLaNaveCapturadaNoAceleraTiempo(
        PlatformSupportState state, bool canSave, bool canAccelerateTime)
    {
        Assert.Equal(canSave, PlatformSupportSequence.CanSave(state));
        Assert.Equal(canAccelerateTime, PlatformSupportSequence.CanAccelerateTime(state));
    }

    [Fact]
    public void CortarTrasSoltarNuncaVuelveACapturar()
    {
        var released = new PlatformSupportResult(PlatformSupportState.Released, PlatformSupportEvent.None);
        Assert.Equal(released, PlatformSupportSequence.Advance(PlatformSupportState.Released,
            new(PlatformSupportCommand.Cut, false, false, false, true, false)));
        Assert.Equal(released, PlatformSupportSequence.Advance(PlatformSupportState.Released,
            Clear with { Command = PlatformSupportCommand.RequestIgnition }));
    }

    [Fact]
    public void EnumeracionDeLecturasSoloLiberaDesdeAperturaYConTodasLasConfirmaciones()
    {
        // Explora todas las lecturas booleanas, órdenes y estados válidos.
        foreach (var state in Enum.GetValues<PlatformSupportState>())
        foreach (var command in Enum.GetValues<PlatformSupportCommand>())
        for (int mask = 0; mask < 32; mask++)
        {
            var input = new PlatformSupportInput(command, (mask & 1) != 0, (mask & 2) != 0,
                (mask & 4) != 0, (mask & 8) != 0, (mask & 16) != 0);
            var result = PlatformSupportSequence.Advance(state, input);
            bool release = state == PlatformSupportState.Opening && command != PlatformSupportCommand.Cut
                && input.Ready && input.SweepClear && input.OpeningComplete && !input.SaveInProgress && input.RealTime;
            Assert.Equal(release, result.Event == PlatformSupportEvent.Released);
            Assert.Equal(release || state == PlatformSupportState.Released,
                result.State == PlatformSupportState.Released);
        }
    }
}
