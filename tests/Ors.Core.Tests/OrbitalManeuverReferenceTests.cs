using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

public sealed class OrbitalManeuverReferenceTests
{
    private const double Mu = 3.986004418e14;

    private static ConicOrbit Circle(double radius, double angle, int direction)
    {
        Vec2d p = Vec2d.FromAngle(angle, radius);
        return ConicOrbit.TryCreate(new OrbitalState(0, p,
            p.Normalized.Perpendicular * (direction * Math.Sqrt(Mu / radius))), Mu)!;
    }

    [Theory]
    [InlineData(7e6, 12e6, 1, 1)]
    [InlineData(12e6, 7e6, 1, 1)]
    [InlineData(7e6, 12e6, -1, -1)]
    [InlineData(12e6, 7e6, -1, -1)]
    [InlineData(7e6, 12e6, 1, -1)]
    [InlineData(7e6, 12e6, -1, 1)]
    [InlineData(7e6, 7e6, 1, -1)]
    public void Hohmann_EncuentraElObjetivoYConservaInvariantes(double from, double to, int own, int other)
    {
        var ship = Circle(from, .7, own);
        var target = Circle(to, -1.2, other);
        var plan = TransferPlanner.TryHohmann(ship, target, Mu, 100)!;
        Assert.NotNull(plan);
        Assert.True(plan.HasWindow);
        double departure = plan.NextWindowTime;
        double arrival = departure + plan.TransferTime;
        var before = ship.StateAt(departure);
        var start = plan.TransferOrbit.StateAt(departure);
        var end = plan.TransferOrbit.StateAt(arrival);
        var goal = target.StateAt(arrival);
        Assert.InRange((start.Position - before.Position).Magnitude / from, 0, 1e-8);
        Assert.InRange((end.Position - goal.Position).Magnitude / to, 0, 1e-8);
        Assert.InRange(Math.Abs((start.Velocity - before.Velocity).Magnitude - Math.Abs(plan.DepartureDeltaV)), 0, 1e-5);
        Assert.InRange(Math.Abs((goal.Velocity - end.Velocity).Magnitude - Math.Abs(plan.ArrivalDeltaV)), 0, 1e-5);

        // Contraste independiente: integración RK4 de la ley de gravitación,
        // sin llamar a KeplerSolver ni propagar la cónica durante los pasos.
        Vec2d p = start.Position, v = start.Velocity;
        double dt = plan.TransferTime / 4096;
        double energy = v.SqrMagnitude / 2 - Mu / p.Magnitude;
        double angular = Vec2d.Cross(p, v);
        for (int i = 0; i < 4096; i++)
        {
            Vec2d Accel(Vec2d q) => q.Normalized * (-Mu / q.SqrMagnitude);
            Vec2d a = Accel(p), b = Accel(p + v * (dt / 2));
            Vec2d c = Accel(p + (v + a * (dt / 2)) * (dt / 2));
            Vec2d d = Accel(p + (v + b * (dt / 2)) * dt);
            p += (v + (v + a * (dt / 2)) * 2 + (v + b * (dt / 2)) * 2 + v + c * dt) * (dt / 6);
            v += (a + b * 2 + c * 2 + d) * (dt / 6);
        }
        Assert.InRange((p - goal.Position).Magnitude / to, 0, 1e-7);
        Assert.InRange((v - end.Velocity).Magnitude / end.Speed, 0, 1e-7);
        Assert.InRange(Math.Abs((v.SqrMagnitude / 2 - Mu / p.Magnitude - energy) / energy), 0, 1e-8);
        Assert.InRange(Math.Abs((Vec2d.Cross(p, v) - angular) / angular), 0, 1e-8);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Captura_LigeramenteTardia_EliminaVelocidadRadial(int direction)
    {
        var approach = ConicOrbit.FromElements(-8e6, 1.9, .4, 0, Mu, 0, direction);
        var node = CapturePlanner.PlanCircularization(approach, .5);
        Assert.NotNull(node);
        var circular = node!.ResultingOrbit!;
        Assert.True(circular.IsClosed);
        Assert.InRange(circular.Eccentricity, 0, 1e-8);
        Assert.Equal(direction, circular.Direction);
    }

    [Fact]
    public void Captura_RechazaRadioInalcanzableYParametrosNoFinitos()
    {
        var approach = ConicOrbit.FromElements(-8e6, 1.9, .4, -.4, Mu);
        Assert.Null(CapturePlanner.PlanPeriapsisTargeting(approach, 0, approach.Origin.Radius * 2));
        Assert.Null(CapturePlanner.PlanPeriapsisTargeting(approach, 0, double.NaN));
        Assert.Null(CapturePlanner.PlanPeriapsisTargeting(approach, 0, 8e6, double.PositiveInfinity));
        Assert.Null(CapturePlanner.PlanCircularization(approach, double.NaN));
    }
}
