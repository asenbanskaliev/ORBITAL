using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// La co-rotación tiene una sola cuenta (item 568).
///
/// Antes de esta unidad la fórmula vivía tres veces: en el paso de física, en la
/// regla del paracaídas y en el helper de las escenas. El número tiene que ser el
/// mismo que ya daba cada lector: estas pruebas fijan valores —no llamadas— para
/// que mover la cuenta de lugar no pueda mover la física.
/// </summary>
public class CoRotationTests
{
    /// <summary>Periodo de rotación de la Tierra del sistema por defecto, en segundos.</summary>
    private const double PeriodoTierra = 43_200.0;

    /// <summary>Radio de la Tierra del sistema por defecto, en metros.</summary>
    private const double RadioTierra = 314_970.0;

    /// <summary>
    /// La velocidad del suelo en el ecuador de la Tierra: el número que el
    /// arrastre, el paracaídas y el impacto ya usaban (unos 46 m/s).
    /// </summary>
    [Fact]
    public void EnElEcuadorDeLaTierra_ValeElNumeroDeSiempre()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        Assert.Equal(PeriodoTierra, earth.RotationPeriod, 9);
        Assert.Equal(RadioTierra, earth.Radius, 6);

        Vec2d suelo = CoRotation.VelocityAt(earth, new Vec2d(earth.Radius, 0));

        // La velocidad es tangencial: en el eje X no hay componente, y en el eje
        // Y vale omega por el radio. El literal es el de siempre: si la cuenta
        // cambia de signo, de punto o de cuerpo, esta línea se pone roja.
        Assert.Equal(0.0, suelo.X, 9);
        Assert.Equal(45.8105295417, suelo.Y, 9);
    }

    /// <summary>
    /// Un cuerpo que no gira no arrastra nada: la co-rotación es cero exacto y no
    /// un número muy chico por dividir por un periodo cero.
    /// </summary>
    [Fact]
    public void SinRotacion_LaCoRotacionEsCeroExacto()
    {
        var system = new SolarSystem { Name = "Prueba" };
        var body = system.Add("Quieto", 100_000.0, 9.8);
        system.Seal();

        Vec2d suelo = CoRotation.VelocityAt(body, new Vec2d(100_000.0, 0));

        Assert.Equal(0.0, suelo.X, 12);
        Assert.Equal(0.0, suelo.Y, 12);
        Assert.Equal(Vec2d.Zero, suelo);
    }

    /// <summary>
    /// La velocidad relativa al aire es la del cuerpo rígido menos la co-rotación:
    /// el número que usaban el arrastre y la regla del paracaídas.
    /// </summary>
    [Fact]
    public void LaVelocidadRelativaAlAire_EsLaDelCuerpoMenosLaCoRotacion()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var position = new Vec2d(earth.Radius + 5_000.0, 0);
        var caida = new Vec2d(0, -60.0);

        Vec2d relativa = CoRotation.AirRelativeVelocity(earth, position, caida);

        Assert.Equal(0.0, relativa.X, 9);
        Assert.Equal(-106.5377500634, relativa.Y, 9);

        // Un periodo negativo es rotación retrógrada, no ausencia de rotación:
        // el mismo cuerpo, el mismo punto y el signo cambiado.
        earth.RotationPeriod = -PeriodoTierra;

        Vec2d contraGiro = CoRotation.AirRelativeVelocity(
            earth, new Vec2d(earth.Radius, 0), Vec2d.Zero);

        Assert.Equal(0.0, contraGiro.X, 9);
        Assert.Equal(45.8105295417, contraGiro.Y, 9);
    }

    /// <summary>
    /// El arrastre usa ese mismo marco: una nave que acompaña la rotación del
    /// suelo no siente aire en contra y no pierde velocidad horizontal. Es lo que
    /// el paso de física calculaba antes por su cuenta.
    /// </summary>
    [Fact]
    public void UnaNaveQueAcompanaElSuelo_NoSienteAireEnContra()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        double altura = system.SurfaceRadiusAt(earth, 0.0) + 5_000.0;
        var position = new Vec2d(altura, 0);
        Vec2d suelo = CoRotation.VelocityAt(earth, position);

        var sim = new FlightSimulator(
            system, TestVessels.SingleStage(), earth, new OrbitalState(0, position, suelo));

        Assert.True(sim.AirDensity > ParachuteRules.MinDensity, "el escenario tiene que estar dentro de la atmósfera");

        sim.AdvancePhysics(2.0);

        // La caída libre es radial: en el ecuador va por X y deja intacta la
        // componente Y, que es la que lleva la rotación. Sin aire relativo no hay
        // arrastre lateral, así que esa componente tiene que seguir siendo la del
        // suelo. Con la co-rotación cambiada de signo el aire llega al doble y
        // frena la nave: medido, unos 0,6 m/s en los mismos 2 s.
        Assert.InRange(sim.RigidBody.Velocity.Y, suelo.Y - 0.05, suelo.Y + 0.05);
    }

    /// <summary>
    /// La regla del paracaídas mide contra el mismo aire: el borde de 250 m/s se
    /// alcanza con la velocidad del cuerpo que suma la co-rotación y no con la
    /// del cuerpo rígido.
    /// </summary>
    [Fact]
    public void ElParacaidas_MideContraElMismoAire()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        double radio = system.SurfaceRadiusAt(earth, 0.0) + 5_000.0;
        var position = new Vec2d(radio, 0);
        Vec2d suelo = CoRotation.VelocityAt(earth, position);

        Vessel vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        vessel.SetEngines(true);

        // 250 m/s relativos al aire: el borde todavía despliega (la regla rechaza
        // sólo por encima). El cuerpo rígido lleva, además, los 46 m/s del suelo.
        var justo = new FlightSimulator(
            system, vessel, earth, new OrbitalState(0, position, suelo + new Vec2d(0, -250.0)));
        Assert.True(
            ParachuteRules.CanDeploy(justo).CanDeploy,
            $"a 250 m/s relativos al aire el borde todavía despliega; aire={CoRotation.AirRelativeVelocity(earth, position, justo.RigidBody.Velocity).Magnitude:0.000}");

        // Un milímetro por segundo más y ya no: el número que decide es el mismo
        // que da la cuenta única.
        Vessel otro = TestVessels.SingleStage();
        otro.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        otro.SetEngines(true);
        var pasado = new FlightSimulator(
            system, otro, earth, new OrbitalState(0, position, suelo + new Vec2d(0, -250.001)));
        Assert.False(
            ParachuteRules.CanDeploy(pasado).CanDeploy,
            $"a 250,001 m/s relativos al aire el borde ya rechaza; aire={CoRotation.AirRelativeVelocity(earth, position, pasado.RigidBody.Velocity).Magnitude:0.000}");
    }
}
