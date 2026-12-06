using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

public sealed class LaunchPadFootprintTests
{
    private static Vessel New() => new("Banco de planta");
    private static void Add(Vessel vessel, string id, int x, int y, int rotation = 0)
        => vessel.AddPart(PartCatalog.Require(id), x, y, rotation);
    private static LaunchPadFootprint Project(Vessel vessel, double angle = 0)
        => LaunchPadFootprint.Project(vessel.Parts, Vec2d.Zero, vessel.CenterOfMass,
            vessel.CenterOfMass.Rotate(angle), Math.PI / 2, angle);

    [Fact]
    public void CascoAnchoYAletaAlta_SeparanApoyoYHolgura()
    {
        var ship = New();
        Add(ship, "tank_4x8", -2, 0);
        Add(ship, "fin_small", 2, 5, 1);
        var foot = Project(ship);
        Assert.Equal(new GridRect(-2, 0, 4, 8), foot.Bounds);
        var low = Assert.Single(foot.LowProjection(0.5));
        Assert.Equal(new PadInterval(-2, 2), low);
    }

    [Fact]
    public void DosSalientesBajos_ConservanElHuecoEntreApoyos()
    {
        var ship = New();
        Add(ship, "tank_4x8", -2, 0);
        // Rectángulos de catálogo, independientes de sus texturas.
        Add(ship, "landing_leg", -2, -2);
        Add(ship, "landing_leg", 1, -2);
        var foot = Project(ship);
        var low = foot.LowProjection(0);
        Assert.Equal(2, low.Count);
        Assert.True(low[0].Max < low[1].Min);
        Assert.True(foot.Bounds!.Value.MinY < 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Math.PI / 2)]
    public void MontajesEspejados_PreservanHolguraConSignoYAltura(double padAngle)
    {
        LaunchPadFootprint Make(int x)
        {
            var ship = New();
            Add(ship, "tank_2x4", -1, 0);
            Add(ship, "fin_small", x, 0, 1);
            Vec2d ground = Vec2d.FromAngle(padAngle + Math.PI / 2) * 600000;
            Vec2d worldCom = ground + ship.CenterOfMass.Rotate(padAngle);
            return LaunchPadFootprint.Project(ship.Parts, ground, ship.CenterOfMass, worldCom, padAngle + Math.PI / 2, padAngle);
        }

        GridRect right = Make(1).Bounds!.Value, left = Make(-3).Bounds!.Value;
        Assert.Equal(right.MinX, -left.MaxX, 8);
        Assert.Equal(right.MaxX, -left.MinX, 8);
        Assert.Equal(right.MinY, left.MinY, 8);
        Assert.Equal(right.MaxY, left.MaxY, 8);
        Assert.Equal(3, right.MaxX, 8);
    }

    [Fact]
    public void CuartoDeVueltaDePiezaYDeNave_NoSeConfunden()
    {
        var ship = New();
        Add(ship, "fin_small", 0, 0, 1);
        var foot = Project(ship, Math.PI / 2);
        GridRect bounds = foot.Bounds!.Value;
        Assert.Equal(-1, bounds.MinX, 8);
        Assert.Equal(0, bounds.MaxX, 8);
        Assert.Equal(0, bounds.MinY, 8);
        Assert.Equal(2, bounds.MaxY, 8);
    }

    [Fact]
    public void BordeDeApoyoPermiteRozar_PeroBloquePenetranteSeDetecta()
    {
        var ship = New();
        Add(ship, "tank_2x4", -1, 0);
        var foot = Project(ship);
        Assert.False(foot.Overlaps(new GridRect(-2, -1, 2, 0)));
        Assert.True(foot.Overlaps(new GridRect(-2, -1, 2, 0.001)));
        Assert.False(foot.Overlaps(new GridRect(1, 0, 2, 4)));
    }

    [Fact]
    public void CajaEnEsquinaVacia_NoConfundeAabbConRectanguloGirado()
    {
        var ship = New();
        Add(ship, "tank_2x4", 0, 0);
        var foot = Project(ship, Math.PI / 4);
        var guard = new GridRect(1.2, 0.1, 1.3, 0.2);
        Assert.True(foot.Bounds!.Value.Overlaps(guard));
        Assert.False(foot.Overlaps(guard));
        Assert.True(foot.Overlaps(new GridRect(0, 1, .2, 1.2)));
        var low = Assert.Single(foot.LowProjection(0.5));
        Assert.Equal(-0.5, low.Min, 8);
        Assert.Equal(0.5, low.Max, 8);
    }

    [Fact]
    public void PiezaSueltaNoCuenta_NiGeneraApoyosFantasma()
    {
        var ship = New();
        Add(ship, "tank_2x4", -1, 0);
        ship.Parts[0].Attached = false;
        var foot = Project(ship);
        Assert.Null(foot.Bounds);
        Assert.Empty(foot.LowProjection(1));
        Assert.False(foot.Overlaps(new GridRect(-2, -1, 2, 2)));
    }
}
