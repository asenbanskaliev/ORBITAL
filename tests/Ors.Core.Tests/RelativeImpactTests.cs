using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// El impacto se mide contra la superficie y no contra el marco del cuerpo.
///
/// La Tierra gira en 43200 s y su suelo se mueve a unos 46 m/s en la superficie.
/// Esa velocidad la lleva el terreno, no la nave: un descenso vertical de 3 m/s
/// llega al contacto a 3 m/s, no a 46. Medir el choque con la velocidad del
/// cuerpo rigido contaba la co-rotacion como golpe y destruia cualquier
/// aterrizaje sobre un cuerpo que gira (item 562).
///
/// Las cuatro filas que fijan la regla: un descenso suave aterriza entero, un
/// golpe fuerte sigue destruyendo, y los cuerpos sin rotacion y los que giran
/// despacio conservan el numero que ya medían.
/// </summary>
public class RelativeImpactTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    /// <summary>
    /// Velocidad con la que la superficie del cuerpo acompaña su rotacion en el
    /// punto dado. Es la misma que el modelo usa para el aire, calculada aca a
    /// partir del periodo del cuerpo para no copiar el resultado del paso.
    /// </summary>
    private static Vec2d SurfaceVelocity(CelestialBody body, double angle, double radius)
    {
        if (body.RotationPeriod == 0)
        {
            return Vec2d.Zero;
        }

        double angular = System.Math.Tau / body.RotationPeriod;
        Vec2d position = Vec2d.FromAngle(angle, radius);
        return new Vec2d(-angular * position.Y, angular * position.X);
    }

    /// <summary>
    /// Suelta la nave a <paramref name="height"/> sobre el suelo del angulo
    /// indicado, acompañando la rotacion del cuerpo y descendiendo a
    /// <paramref name="descentSpeed"/>: es la condicion de un descenso vertical
    /// real sobre un cuerpo que gira.
    /// </summary>
    private static FlightSimulator Descend(
        SolarSystem system,
        CelestialBody body,
        double angle,
        double descentSpeed,
        double height = 0.5)
    {
        double radius = system.SurfaceRadiusAt(body, angle) + height;
        Vec2d position = Vec2d.FromAngle(angle, radius);
        Vec2d velocity = SurfaceVelocity(body, angle, radius) + Vec2d.FromAngle(angle, -descentSpeed);

        return new FlightSimulator(system, TestVessels.SingleStage(), body, new OrbitalState(0, position, velocity));
    }

    /// <summary>Primer angulo del cuerpo que queda debajo del nivel del mar.</summary>
    private static double WetAngle(SolarSystem system, CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;
            if (system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        throw new InvalidOperationException($"El cuerpo '{body.CodeName}' no tiene ningun punto con agua.");
    }

    [Fact]
    public void DescensoSuaveSobreLaTierra_AterrizaEntero()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        var sim = Descend(system, earth, angle, descentSpeed: 3.0);
        Vessel vessel = sim.Vessel;
        double massBefore = vessel.TotalMass;

        var result = sim.AdvancePhysics(5.0);

        Assert.True(
            result.Landed,
            $"un descenso de 3 m/s sobre la Tierra tiene que aterrizar; modo={sim.Mode} impacto={sim.LastImpactSpeed:0.00}");
        Assert.Equal(FlightMode.Landed, sim.Mode);

        // La cifra que decide el impacto es la relativa a la superficie: los
        // 46 m/s de la rotacion no son un golpe.
        Assert.InRange(sim.LastImpactSpeed, 3.0, 5.0);

        // Y la nave llega entera: el daño por pieza se mide en el mismo marco.
        Assert.Equal(massBefore, vessel.TotalMass, 6);
        Assert.All(vessel.Parts, part => Assert.True(part.Attached, $"la pieza '{part.Definition.Id}' se desprendio en un descenso suave"));

        // Apoyada, la nave guarda velocidad cero: el suelo es su marco. El
        // despegue es la unica lectura de esa rama, y tiene que devolverle la
        // co-rotacion del punto donde estaba apoyada (item 562).
        Vec2d posicion = sim.RigidBody.Position;
        Vec2d suelo = SurfaceVelocity(earth, posicion.AngleRadians, posicion.Magnitude);
        sim.Launch();

        Assert.InRange((sim.RigidBody.Velocity - suelo).Magnitude, 0.0, 1.0);
    }

    [Fact]
    public void ImpactoFuerteSobreLaTierra_SigueDestruyendo()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);

        // 40 m/s de descenso relativo supera con holgura el umbral catastrofico
        // de la nave de prueba (5,5 m/s x 4): el arreglo no ablanda el choque.
        var sim = Descend(system, earth, angle, descentSpeed: 40.0);

        var result = sim.AdvancePhysics(5.0);

        Assert.True(result.Crashed, $"un descenso de 40 m/s tiene que destruir; modo={sim.Mode} impacto={sim.LastImpactSpeed:0.00}");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.InRange(sim.LastImpactSpeed, 38.0, 44.0);
    }

    [Fact]
    public void AmerizajeSuaveSobreLaTierra_ConservaLaMasa()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double angle = WetAngle(system, earth);
        var sim = Descend(system, earth, angle, descentSpeed: 3.0);
        Vessel vessel = sim.Vessel;
        double massBefore = vessel.TotalMass;

        var result = sim.AdvancePhysics(5.0);

        Assert.True(result.Splashed, $"un descenso de 3 m/s sobre el mar tiene que amerizar; modo={sim.Mode} impacto={sim.LastImpactSpeed:0.00}");
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        Assert.InRange(sim.LastImpactSpeed, 3.0, 5.0);
        Assert.Equal(massBefore, vessel.TotalMass, 6);
    }

    [Fact]
    public void CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido()
    {
        var system = new SolarSystem { Name = "Prueba" };
        var body = system.Add("Suelo", 100_000.0, 9.8);
        system.Seal();

        double surface = system.SurfaceRadiusAt(body, 0.0);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(surface + 0.5, 0), new Vec2d(0, -40.0)));

        var result = sim.AdvancePhysics(5.0);

        Assert.True(result.Crashed);
        Assert.Equal(0.0, body.RotationPeriod, 9);
        Assert.Equal(sim.RigidBody.Velocity.Magnitude, sim.LastImpactSpeed, 9);
    }

    [Fact]
    public void LaLuna_ConservaSuImpacto()
    {
        var system = Default;
        var moon = system.Require("Moon");
        const double angle = 0.0;
        double surface = system.SurfaceRadiusAt(moon, angle);
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            moon,
            new OrbitalState(0, Vec2d.FromAngle(angle, surface + 0.5), Vec2d.FromAngle(angle, -40.0)));

        var result = sim.AdvancePhysics(5.0);

        Assert.True(result.Crashed);

        // La Luna tarda 27 dias en girar: su suelo se mueve centimetros por
        // segundo y el impacto medido es el mismo que antes del arreglo.
        double correction = System.Math.Abs(sim.LastImpactSpeed - sim.RigidBody.Velocity.Magnitude);
        Assert.True(
            correction < 0.05,
            $"la rotacion de la Luna no puede mover el impacto mas de 5 cm/s; medido={correction:0.000}");
    }
}
