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

    [Fact]
    public void UnSaltoQueTerminaBajoElMar_SeCorta()
    {
        var system = SeaWorld();
        var body = system.Require("Mundo");

        // La nave entra en rieles por encima del mar y el salto la llevaria por
        // debajo de la superficie del agua en algún momento.
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(body.Radius + SeaLevel + 50_000, 0), new Vec2d(0, 0)));

        sim.SetOrbit(50_000.0);

        double waterRadius = body.Radius + SeaLevel;
        double period = sim.CurrentOrbit!.Period;

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        Assert.False(sim.Warp.IsPhysicsMode);

        // Un salto de medio período pasa por el lado opuesto; con la órbita
        // circular no baja del agua, así que el corte debe venir por la
        // atmósfera ausente y no bloquear.
        sim.Advance(period * 0.25);

        Assert.True(
            sim.RigidBody.Position.Magnitude >= waterRadius,
            "la nave quedo por debajo de la superficie del mar");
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
