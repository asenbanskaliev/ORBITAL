using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class StageSpatialContinuityTests
{
    private static readonly SolarSystem System = DefaultSolarSystem.Create();

    private static FlightSimulator EnOrbita()
    {
        var earth = System.Require("Earth");
        var sim = new FlightSimulator(System, TestVessels.TwoStage(), earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), Vec2d.Zero));
        sim.SetOrbit(200_000, phase: 0.41);
        sim.RigidBody.Angle = 0.67;
        return sim;
    }

    private static Vec2d CentroDePieza(RigidBody2D body, PartInstance part)
        => body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass);

    private static void Cerca(Vec2d a, Vec2d b, double margen, string etiqueta)
    {
        double distancia = (a - b).Magnitude;
        Assert.True(distancia <= margen, $"{etiqueta}: salto={distancia:F9}; límite={margen:G}");
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.63, false)]
    [InlineData(-0.41, true)]
    public void LasPiezasNoSaltanAlSeparar(double giro, bool encendidoSiguiente)
    {
        FlightSimulator sim = EnOrbita();
        var body = sim.RigidBody;
        body.AngularVelocity = giro;
        var anteriores = sim.Vessel.Parts.ToDictionary(p => p.Id, p =>
        {
            Vec2d centro = CentroDePieza(body, p);
            return (Centro: centro, Velocidad: body.VelocityAtPoint(centro));
        });
        double tiempo = sim.Time;
        double angulo = body.Angle;
        double combustible = sim.Vessel.Stages[1].Parts.Sum(p => p.Fuel);
        StageSeparation separacion = sim.SeparateStage(encendidoSiguiente);
        Assert.True(separacion.Separated);
        Assert.NotEmpty(separacion.Parts);
        Assert.Equal(tiempo, sim.Time);
        Assert.Equal(giro, body.AngularVelocity);
        Assert.Equal(angulo, body.Angle);
        Assert.Equal(separacion.RemainingMass, body.Mass, 9);
        Vec2d impulso = Vec2d.FromAngle(angulo + Math.PI / 2) * separacion.DeltaV;
        Assert.Equal(encendidoSiguiente, sim.Vessel.ActiveThrust > 0);
        Assert.Equal(combustible, sim.Vessel.Stages[1].Parts.Sum(p => p.Fuel), 9);

        foreach (var part in sim.Vessel.Parts.Where(p => p.Attached))
        {
            var antes = anteriores[part.Id];
            Vec2d centro = CentroDePieza(body, part);
            Cerca(antes.Centro, centro, 1e-8, $"posición de la pieza conservada {part.Id}");
            Cerca(antes.Velocidad + impulso, body.VelocityAtPoint(centro), 1e-8,
                $"velocidad de la pieza conservada {part.Id}");
        }

        Assert.Equal(separacion.Parts.Count, sim.Debris.Count);
        foreach (var debris in sim.Debris)
        {
            var antes = anteriores[debris.Part.Id];
            Cerca(antes.Centro, debris.Body.Position, 1e-8,
                $"posición de la pieza separada {debris.Part.Id}");
            Cerca(antes.Velocidad, debris.Body.Velocity, 1e-8,
                $"velocidad de la pieza separada {debris.Part.Id}");
            Assert.Equal(giro, debris.Body.AngularVelocity);
        }
    }

    [Fact]
    public void GuardarYCargarElDesacople_NoMueveLasPiezasRestantes()
    {
        var sim = EnOrbita();
        Assert.True(sim.SeparateStage(false).Separated);
        string datos = SaveGameService.ToJson(SaveGameService.Capture(sim));
        FlightSimulator loaded = SaveGameService.Load(datos, System);
        var actuales = sim.Vessel.Parts.Where(p => p.Attached).ToDictionary(p => p.Id);
        Assert.Equal(actuales.Count, loaded.Vessel.Parts.Count(p => p.Attached));
        foreach (var part in loaded.Vessel.Parts.Where(p => p.Attached))
        {
            Cerca(CentroDePieza(sim.RigidBody, actuales[part.Id]), CentroDePieza(loaded.RigidBody, part),
                1e-8, $"posición restaurada {part.Id}");
        }
    }

    [Fact]
    public void SobreRieles_LaPropagacionConservaElNuevoOrigenYElImpulso()
    {
        var sim = EnOrbita();
        var body = sim.RigidBody;
        sim.RestoreState(sim.Time, body.Position, body.Velocity, body.Angle, FlightMode.OnRails, 3);
        var anterior = sim.RailsOrbit;
        Assert.NotNull(anterior);
        Assert.True(sim.SeparateStage(false).Separated);
        var nueva = sim.RailsOrbit;
        Assert.NotNull(nueva);
        Assert.NotSame(anterior, nueva);
        var calculado = nueva.StateAt(sim.Time);
        Cerca(body.Position, calculado.Position, 1e-7, "posición de la órbita en el instante del desacople");
        Cerca(body.Velocity, calculado.Velocity, 1e-7, "velocidad de la órbita en el instante del desacople");
    }
}
