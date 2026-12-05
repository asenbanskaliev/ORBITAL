using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el corte de tiempo acelerado mida contra la superficie que
/// incluye el agua. Antes medía contra el terreno, así que un salto que
/// terminaba sobre el mar no se cortaba y la nave atravesaba el océano.
/// </summary>
public class RailsWaterTests
{
    private const double Radius = 100_000.0;

    private const double SeaLevel = 400.0;

    /// <summary>Cuerpo con mar y sin atmósfera: el único corte posible es el agua.</summary>
    private static SolarSystem SeaWorld()
    {
        var system = new SolarSystem { Name = "Mar" };
        system.Add("Mundo", Radius, 9.8);
        system.Seal();

        CelestialBody body = system.Require("Mundo");
        body.SeaLevel = SeaLevel;

        return system;
    }

    [Theory]
    [InlineData(1.37)]
    [InlineData(3.43)]
    [InlineData(8.13)]
    public void PasoRasanteSobreElMar_NoSaltaLaPrimeraEntrada(double revolutions)
    {
        var system = SeaWorld();
        var body = system.Require("Mundo");
        body.TimewarpHeight = 0;
        body.MaxTerrainHeight = 0;
        double waterRadius = body.Radius + SeaLevel;
        double apoapsis = body.Radius + 2_000_000;
        double periapsis = waterRadius - 1;
        double semiMajor = (apoapsis + periapsis) * 0.5;
        double speed = System.Math.Sqrt(body.Mass * (2.0 / apoapsis - 1.0 / semiMajor));
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), body,
            new OrbitalState(0, new Vec2d(apoapsis, 0), new Vec2d(0, speed)));
        double period = sim.CurrentOrbit!.Period;

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        sim.Advance(period * revolutions / sim.Warp.Speed);

        // Debe cortar antes del primer periapsis, aunque el salto abarque varias vueltas.
        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.Equal(0, sim.Warp.Index);
        Assert.InRange(sim.Time, 0, period * .5);
        Assert.InRange(sim.RigidBody.Position.Magnitude, waterRadius - .1, waterRadius + .1);
        Assert.True(sim.VerticalSpeed < 0);
    }

    [Fact]
    public void OrbitaCircularSobreElMar_NoSeFrena()
    {
        var system = SeaWorld();
        var body = system.Require("Mundo");
        body.TimewarpHeight = 0;
        body.MaxTerrainHeight = 0;
        var orbit = ConicOrbit.Circular(body.Radius + SeaLevel + 50_000, body.Mass);
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), body,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        double duration = orbit.Period * 3.25;
        sim.Advance(duration / sim.Warp.Speed);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.InRange(sim.Time, duration - 1e-6, duration + 1e-6);
        Assert.InRange((sim.RigidBody.Position - orbit.PositionAt(duration)).Magnitude, 0, .01);
    }

    [Fact]
    public void RadioDeDescenso_IncluyeElMarSinReducirOtrosLimites()
    {
        var body = SeaWorld().Require("Mundo");
        body.TimewarpHeight = 0;
        body.MaxTerrainHeight = 0;
        Assert.Equal(body.Radius + SeaLevel, body.TimewarpRadiusDescend);
        body.MaxTerrainHeight = 800;
        Assert.Equal(body.Radius + 800, body.TimewarpRadiusDescend);
        body.TimewarpHeight = 1200;
        Assert.Equal(body.Radius + 1200, body.TimewarpRadiusDescend);
        body.SeaLevel = null;
        Assert.Equal(body.Radius + 1200, body.TimewarpRadiusDescend);
    }

    /// <summary>
    /// Angulo que el simulador declara con agua (o sin agua) y que lleva el
    /// fondo al extremo: el mas bajo bajo el agua, el mas alto en seco. Elegir
    /// el extremo deja la mayor distancia entre la superficie esperada y la del
    /// escenario contrario, y buscar en cada corrida evita fijar un angulo que
    /// el generador de relieve podria cambiar.
    /// </summary>
    private static double AnguloExtremo(SolarSystem system, CelestialBody body, bool conAgua)
    {
        double elegido = double.NaN;
        double extremo = conAgua ? double.PositiveInfinity : double.NegativeInfinity;

        for (int i = 0; i < 3600; i++)
        {
            double angle = i * System.Math.PI / 1800.0;
            if (system.IsWaterAt(body, angle) != conAgua)
            {
                continue;
            }

            double fondo = system.TerrainHeightAt(body, angle);
            if ((conAgua && fondo < extremo) || (!conAgua && fondo > extremo))
            {
                elegido = angle;
                extremo = fondo;
            }
        }

        if (double.IsNaN(elegido))
        {
            throw new InvalidOperationException(
                conAgua
                    ? "el mundo de prueba no tiene ningun angulo cubierto por agua"
                    : "el mundo de prueba no tiene ningun angulo seco");
        }

        return elegido;
    }

    [Fact]
    public void LaSuperficieDelMar_EstaSobreElNivelDelTerreno()
    {
        var system = SeaWorld();
        var body = system.Require("Mundo");

        // El angulo y la altura esperada salen de la API del simulador, no de
        // repetir la cuenta: IsWaterAt declara agua cuando el fondo queda por
        // debajo del nivel del mar y, ahi, la superficie es el mar.
        double mojado = AnguloExtremo(system, body, conAgua: true);
        double seco = AnguloExtremo(system, body, conAgua: false);

        Assert.True(
            system.TerrainHeightAt(body, mojado) < SeaLevel,
            "el angulo mojado tiene que tener el fondo bajo el nivel del mar");

        double superficieMojada = system.SurfaceRadiusAt(body, mojado);
        Assert.Equal(body.Radius + SeaLevel, superficieMojada, 6);
        Assert.True(
            superficieMojada > body.Radius + system.TerrainHeightAt(body, mojado),
            "el agua tapa el fondo");

        // Fuera del agua la superficie es el terreno: el mar no inunda la costa.
        Assert.Equal(body.Radius + system.TerrainHeightAt(body, seco), system.SurfaceRadiusAt(body, seco), 6);
    }
}
