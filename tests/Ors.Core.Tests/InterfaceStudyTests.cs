using Ors.Core.Telemetry;
using Xunit;

namespace Ors.Core.Tests;

public sealed class InterfaceStudyTests
{
    [Fact]
    public void LaSecuenciaSeConservaYElBufferNoCrece()
    {
        var study = new InterfaceStudyRecorder(3);
        Assert.True(study.Record(InterfaceAction.FlightOpened, 0));
        Assert.True(study.Record(InterfaceAction.OrbitalMapOpened, 2));
        Assert.True(study.Record(InterfaceAction.PauseOpened, 4));
        Assert.True(study.Record(InterfaceAction.Resumed, 8));
        Assert.Equal(new[] { InterfaceAction.OrbitalMapOpened, InterfaceAction.PauseOpened,
            InterfaceAction.Resumed }, study.Snapshot().Select(x => x.Action));
        Assert.Equal(new[] { 2d, 4d, 8d }, study.Snapshot().Select(x => x.ElapsedSeconds));
        var copy = study.Snapshot();
        copy[0] = default;
        Assert.Equal(InterfaceAction.OrbitalMapOpened, study.Snapshot()[0].Action);
    }

    [Fact]
    public void RechazaTiemposInvalidosYEventosFueraDelCatalogo()
    {
        var study = new InterfaceStudyRecorder();
        Assert.True(study.Record(InterfaceAction.LogOpened, 2));
        Assert.False(study.Record(InterfaceAction.LogClosed, 1));
        Assert.False(study.Record(InterfaceAction.LogClosed, double.NaN));
        Assert.False(study.Record(InterfaceAction.LogClosed, double.PositiveInfinity));
        Assert.False(study.Record((InterfaceAction)999, 3));
        Assert.Single(study.Snapshot());
        Assert.True(study.Record(InterfaceAction.LogClosed, 2));
        Assert.Equal(2, study.Snapshot().Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4097)]
    public void RechazaCapacidadFueraDeLimites(int capacity)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new InterfaceStudyRecorder(capacity));
}
