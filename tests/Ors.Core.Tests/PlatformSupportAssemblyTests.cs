using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class PlatformSupportAssemblyTests
{
    private static readonly SupportStroke Left = new(new GridRect(-2, 1, -1, 2), new Vec2d(-1, 0));
    private static readonly SupportStroke Right = new(new GridRect(1, 1, 2, 2), new Vec2d(1, 0));

    private static SupportPositions ClearPositions => new(Left.Open, Right.Open);

    private static PlatformSupportAssembly Make(SupportStroke? left = null, SupportStroke? right = null,
        bool attached = true)
    {
        var hull = new Vessel("Banco de conjunto");
        hull.AddPart(PartCatalog.Require("tank_2x4"), -1, 0).Attached = attached;
        var footprint = LaunchPadFootprint.Project(hull.Parts, Vec2d.Zero, hull.CenterOfMass,
            hull.CenterOfMass, Math.PI / 2);
        return new PlatformSupportAssembly(footprint, left ?? Left, right ?? Right);
    }

    private static PlatformOpening Begin(PlatformSupportAssembly assembly)
    {
        Assert.Equal(PlatformSupportEvent.IgnitionRequested,
            assembly.Advance(PlatformSupportCommand.RequestIgnition, ready: true).Event);
        Assert.Equal(PlatformSupportEvent.OpeningStarted,
            assembly.Advance(PlatformSupportCommand.None, ready: true).Event);
        return Assert.IsType<PlatformOpening>(assembly.Opening);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UnApoyoPorSiSoloNoLibera_YLaSueltaSoloSucedeUnaVez(bool leftFirst)
    {
        var a = Make();
        var opening = Begin(a);
        var left = new SupportReceipt(opening, SupportSide.Left, Left.Open);
        var right = new SupportReceipt(opening, SupportSide.Right, Right.Open);
        var first = leftFirst ? left : right;
        var last = leftFirst ? right : left;
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true, first).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true, first).State);
        Assert.Equal(PlatformSupportEvent.Released, a.Advance(PlatformSupportCommand.None, true, last, currentPositions: ClearPositions).Event);
        Assert.Equal(PlatformSupportEvent.None, a.Advance(PlatformSupportCommand.None, true, last).Event);
    }

    [Fact]
    public void UnAcuseAntiguoODeOtraRampaNoCompletaElIntentoActual()
    {
        var a = Make();
        var old = Begin(a);
        var wrongRamp = Begin(Make());
        Assert.Equal(PlatformSupportEvent.Aborted, a.Advance(PlatformSupportCommand.Cut, true).Event);
        var current = Begin(a);
        Assert.NotSame(old, current);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(old, SupportSide.Left, Left.Open)).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(wrongRamp, SupportSide.Left, Left.Open)).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(current, SupportSide.Right, Right.Open)).State);
        Assert.Equal(PlatformSupportEvent.Released, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(current, SupportSide.Left, Left.Open), currentPositions: ClearPositions).Event);
    }

    [Fact]
    public void UnApoyoNoConfirmaSiTodaviaNoLlegoASuPosicionFinal()
    {
        var a = Make();
        var opening = Begin(a);
        var far = new SupportReceipt(opening, SupportSide.Left, Left.Closed);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true, far).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(opening, SupportSide.Right, Right.Open)).State);
        Assert.Equal(PlatformSupportEvent.Released, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(opening, SupportSide.Left, Left.Open), currentPositions: ClearPositions).Event);
    }

    [Fact]
    public void CortarEnElMismoPasoQueElUltimoAcuseNoLibera()
    {
        var a = Make();
        var opening = Begin(a);
        _ = a.Advance(PlatformSupportCommand.None, true, new SupportReceipt(opening, SupportSide.Left, Left.Open));
        var last = new SupportReceipt(opening, SupportSide.Right, Right.Open);
        Assert.Equal(PlatformSupportEvent.Aborted, a.Advance(PlatformSupportCommand.Cut, true, last, currentPositions: ClearPositions).Event);
        Assert.Null(a.Opening);
        Assert.Equal(PlatformSupportState.Captured, a.Advance(PlatformSupportCommand.None, true, last).State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SiUnApoyoInvadeElCascoSeBloqueaTodoElConjunto(bool leftFails)
    {
        var a = leftFails
            ? Make(left: Left with { Closed = new GridRect(-2, 1, -0.5, 2) })
            : Make(right: Right with { Closed = new GridRect(0.5, 1, 2, 2) });
        Assert.Equal(!leftFails, a.LeftClear);
        Assert.Equal(leftFails, a.RightClear);
        Assert.Equal(PlatformSupportState.Captured, a.Advance(PlatformSupportCommand.RequestIgnition, true).State);
        Assert.Null(a.Opening);
    }

    [Fact]
    public void SiCambiaLaGeometriaDuranteAperturaNoSeAceptaElUltimoAcuse()
    {
        var a = Make();
        var opening = Begin(a);
        _ = a.Advance(PlatformSupportCommand.None, true, new SupportReceipt(opening, SupportSide.Left, Left.Open));
        var last = new SupportReceipt(opening, SupportSide.Right, Right.Open);
        Assert.Equal(PlatformSupportEvent.Aborted,
            a.Advance(PlatformSupportCommand.None, true, last, layoutStillValid: false, currentPositions: ClearPositions).Event);
    }

    [Fact]
    public void SinCascoUnidoONumerosFinitosNoHayApoyoVerificado()
    {
        var command = PlatformSupportCommand.RequestIgnition;
        Assert.Equal(PlatformSupportState.Captured, Make(attached: false).Advance(command, true).State);
        var invalid = Right with { Displacement = new Vec2d(double.NaN, 0) };
        Assert.Equal(PlatformSupportState.Captured, Make(right: invalid).Advance(command, true).State);
    }
    [Fact]
    public void SeparadoDelBastidorNoCuentaComoApoyoAunqueEstariaLibre()
    {
        var a = Make(left: Left with { Closed = new GridRect(-3, 1, -2, 2) });
        Assert.False(a.LeftClear);
        Assert.True(a.RightClear);
        Assert.Equal(PlatformSupportEvent.None, a.Advance(PlatformSupportCommand.RequestIgnition, true).Event);
    }

    [Fact]
    public void NoSeGuardaDuranteElMovimientoNiSeAceleraElTiempoAntesDeSoltar()
    {
        var a = Make();
        Assert.True(a.CanSave);
        Assert.False(a.CanAccelerateTime);
        var opening = Begin(a);
        Assert.False(a.CanSave);
        Assert.False(a.CanAccelerateTime);
        var receipt = new SupportReceipt(opening, SupportSide.Right, Right.Open);
        Assert.Equal(PlatformSupportEvent.Aborted,
            a.Advance(PlatformSupportCommand.None, true, receipt, saveInProgress: true).Event);
        Assert.True(a.CanSave);
        Assert.False(a.CanAccelerateTime);
    }
    [Fact]
    public void DosAcusesPasadosNoBastanSinLosDosApoyosAbiertosEnElMismoPaso()
    {
        var a = Make();
        var opening = Begin(a);
        var left = new SupportReceipt(opening, SupportSide.Left, Left.Open);
        var right = new SupportReceipt(opening, SupportSide.Right, Right.Open);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true, left).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true, right,
            currentPositions: new SupportPositions(Left.Closed, Right.Open)).State);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true).State);
        Assert.Equal(PlatformSupportEvent.Released,
            a.Advance(PlatformSupportCommand.None, true, currentPositions: ClearPositions).Event);
    }
    [Fact]
    public void MontajeAsimetricoNoObligaAUsarDosCarrerasIguales()
    {
        var hull = new Vessel("Banco asimétrico");
        hull.AddPart(PartCatalog.Require("tank_4x8"), -2, 0);
        hull.AddPart(PartCatalog.Require("fin_small"), -4, 1, 1);
        var foot = LaunchPadFootprint.Project(hull.Parts, Vec2d.Zero, hull.CenterOfMass,
            hull.CenterOfMass, Math.PI / 2);
        var left = new SupportStroke(new GridRect(-5, 1.1, -4, 1.6), new Vec2d(-1.5, 0));
        var right = new SupportStroke(new GridRect(2, 1.1, 3, 1.6), new Vec2d(0.75, 0));
        var a = new PlatformSupportAssembly(foot, left, right);
        Assert.True(a.LeftClear);
        Assert.True(a.RightClear);
        var cycle = Begin(a);
        Assert.Equal(PlatformSupportState.Opening, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(cycle, SupportSide.Right, right.Open)).State);
        Assert.Equal(PlatformSupportEvent.Released, a.Advance(PlatformSupportCommand.None, true,
            new SupportReceipt(cycle, SupportSide.Left, left.Open),
            currentPositions: new SupportPositions(left.Open, right.Open)).Event);
    }
}
