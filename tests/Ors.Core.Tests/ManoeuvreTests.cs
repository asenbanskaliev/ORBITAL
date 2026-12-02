using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los nodos de maniobra: que la orbita resultante sea coherente con el
/// cambio de velocidad pedido y que la duracion de la quema salga de la ecuacion
/// del cohete.
/// </summary>
public class ManoeuvreTests
{
    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;
    private const double ParkingRadius = 314_970.0 + 100_000.0;

    private static ConicOrbit Parking => ConicOrbit.Circular(ParkingRadius, EarthMu);

    [Fact]
    public void NodoNulo_MantieneLaOrbita()
    {
        var orbit = Parking;
        var node = new ManoeuvreNode(orbit, 0, 0, 0);

        Assert.Equal(0.0, node.TotalDeltaV, 9);
        Assert.NotNull(node.ResultingOrbit);
        Assert.Equal(orbit.SemiMajorAxis, node.ResultingOrbit!.SemiMajorAxis, 3);
        Assert.Equal(orbit.Eccentricity, node.ResultingOrbit.Eccentricity, 9);
    }

    [Fact]
    public void QuemaPrograde_SubeElApoapsisYConservaElPeriapsis()
    {
        var orbit = Parking;

        // En una orbita circular, quemar prograde en t=0 convierte ese punto en
        // el periapsis de la nueva orbita.
        var node = new ManoeuvreNode(orbit, 0, 150, 0);

        Assert.NotNull(node.ResultingOrbit);
        Assert.True(node.ResultingOrbit!.Apoapsis > orbit.Apoapsis,
            $"apoapsis nueva {node.ResultingOrbit.Apoapsis:0} vs {orbit.Apoapsis:0}");
        Assert.Equal(orbit.Periapsis, node.ResultingOrbit.Periapsis, 1);
    }

    [Fact]
    public void QuemaRetrograda_BajaElPeriapsis()
    {
        // Orbita eliptica arrancando en el apoapsis.
        var orbit = ConicOrbit.FromElements(ParkingRadius + 200_000, 0.2, 0.0, System.Math.PI, EarthMu);

        var node = new ManoeuvreNode(orbit, 0, -80, 0);

        Assert.NotNull(node.ResultingOrbit);
        Assert.True(node.ResultingOrbit!.Periapsis < orbit.Periapsis,
            $"periapsis nueva {node.ResultingOrbit.Periapsis:0} vs {orbit.Periapsis:0}");
    }

    /// <summary>
    /// Un delta-v negativo puede frenar la nave hasta detenerla. Ahi no hay
    /// conica posible (caida radial pura) y el nodo deja la orbita resultante en
    /// nula, que es lo unico que rechaza; el estado en el instante de la quema
    /// sigue siendo finito para que el HUD pueda mostrar el nodo.
    /// </summary>
    [Fact]
    public void QuemaNegativaQueAnulaLaVelocidad_NoProduceOrbitaResultante()
    {
        var orbit = Parking;
        double circular = orbit.VelocityAt(0).Magnitude;

        var node = new ManoeuvreNode(orbit, 0, -circular, 0);

        Assert.Equal(circular, node.TotalDeltaV, 6);
        Assert.True(MathUtil.IsFinite(node.NodeState.Velocity),
            $"estado en la quema {node.NodeState.Velocity}");
        Assert.Null(node.ResultingOrbit);
    }

    /// <summary>
    /// Un radial extremo no deja numeros rotos. Con 100 km/s hacia adentro la
    /// conica sigue siendo finita; el periapsis queda por debajo del radio del
    /// cuerpo porque una conica no conoce la superficie, y lo que se fija aca es
    /// que el estado sea finito, no que se recorte. Un radial que ni siquiera es
    /// un numero finito se rechaza con orbita nula.
    /// </summary>
    [Fact]
    public void QuemaRadialExtrema_NoProduceUnaOrbitaNoFinita()
    {
        var orbit = Parking;

        var node = new ManoeuvreNode(orbit, 0, 0, -100_000);

        Assert.NotNull(node.ResultingOrbit);
        ConicOrbit result = node.ResultingOrbit!;

        Assert.True(MathUtil.IsFinite(result.Periapsis), $"periapsis {result.Periapsis}");
        Assert.True(result.Periapsis > 0, $"periapsis {result.Periapsis}");
        Assert.True(MathUtil.IsFinite(result.Eccentricity), $"excentricidad {result.Eccentricity}");
        Assert.False(double.IsNaN(result.Apoapsis), $"apoapsis {result.Apoapsis}");

        var burnVelocity = result.VelocityAt(node.Time);
        Assert.True(MathUtil.IsFinite(burnVelocity), $"velocidad en la quema {burnVelocity}");

        var sinLimite = new ManoeuvreNode(orbit, 0, 0, double.PositiveInfinity);

        Assert.Null(sinLimite.ResultingOrbit);
    }

    [Fact]
    public void QuemaProgradeSuficiente_Escapa()
    {
        var orbit = Parking;
        double escape = KeplerSolver.EscapeVelocity(EarthMu, ParkingRadius);

        // La velocidad circular es 1/sqrt(2) de la de escape: con el resto, se escapa.
        var node = new ManoeuvreNode(orbit, 0, escape, 0);

        Assert.NotNull(node.ResultingOrbit);
        Assert.True(node.ResultingOrbit!.IsEscaping);
        Assert.True(node.ResultingOrbit.Eccentricity >= 1.0);
    }

    [Fact]
    public void DeltaVTotal_EsLaHipotenusaDeSusComponentes()
    {
        var node = new ManoeuvreNode(Parking, 0, 30, 40);

        Assert.Equal(50.0, node.TotalDeltaV, 6);
    }

    [Fact]
    public void DireccionDeQuema_SeReparteSegunLasComponentes()
    {
        var node = new ManoeuvreNode(Parking, 0, 30, 40);

        Assert.Equal(1.0, node.BurnDirection.Magnitude, 9);
        Assert.Equal(0.6, Vec2d.Dot(node.BurnDirection, node.ProgradeDirection), 6);
        Assert.Equal(0.8, Vec2d.Dot(node.BurnDirection, node.RadialDirection), 6);
    }

    [Fact]
    public void QuemaSoloRadial_ConservaLaPosicionYSubeLaVelocidad()
    {
        var orbit = Parking;
        var node = new ManoeuvreNode(orbit, 0, 0, 100);

        Assert.True(node.ResultingOrbit is not null);
        // La velocidad total en el punto crece aunque la energia cambie de forma.
        double before = node.NodeState.Speed;
        double after = node.NodeState.WithVelocity(
            node.NodeState.Velocity + node.RadialDirection * 100).Speed;

        Assert.True(after > before);
        Assert.True(node.ResultingOrbit!.SemiMajorAxis > orbit.SemiMajorAxis);
    }

    [Fact]
    public void OrbitaResultante_PasaPorElPuntoDeEncendido()
    {
        var orbit = ConicOrbit.FromElements(ParkingRadius + 150_000, 0.15, 0.4, 1.2, EarthMu);
        double nodeTime = orbit.Period * 0.3;

        var node = new ManoeuvreNode(orbit, nodeTime, 90, 20);

        Assert.NotNull(node.ResultingOrbit);

        Vec2d position = node.ResultingOrbit!.PositionAt(nodeTime);
        Assert.True(position.IsApproximately(node.NodeState.Position, 1.0),
            $"({position}) vs ({node.NodeState.Position})");
    }

    [Fact]
    public void DuracionDeQuema_SigueLaEcuacionDelCohete()
    {
        const double deltaV = 100;
        const double isp = 285;
        const double initialMass = 4.7;
        double massFlow = 25.0 / 285.0;

        var node = new ManoeuvreNode(Parking, 0, deltaV, 0);

        double finalMass = initialMass / System.Math.Exp(deltaV / (isp * MathUtil.G0));
        double expected = (initialMass - finalMass) / massFlow;

        Assert.Equal(expected, node.BurnDuration(isp, massFlow, initialMass), 6);
        Assert.Equal(initialMass - finalMass, node.FuelRequired(isp, initialMass), 6);

        // La cifra que imprime `--node-test` para la nave de la partida rapida,
        // 400 m/s con la etapa 0 encendida: Hawk de 120 tf y 240 s sobre 68,74 t
        // cargadas (el separador paso de 0,18 a 0,40 t y el puerto de atraque de
        // 0,10 a 0,20 t, item 398). La masa final es
        // 68,74 / e^(400 / (240 * 9,8)) = 57,99 t, se queman 10,75 t a 0,5 t/s y
        // salen 21,5 s. Esta clavada aca porque el texto de PROGRESO.md decia
        // 15,6 s para la misma quema.
        Vessel demo = SampleVessel.Demo();
        demo.SetEngines(true);
        var burnNode = new ManoeuvreNode(Parking, 0, 400, 0);

        Assert.Equal(68.74, demo.TotalMass, 2);
        Assert.Equal(240.0, demo.EffectiveIsp, 6);
        Assert.Equal(0.5, demo.MassFlow, 6);
        Assert.Equal(21.5, burnNode.BurnDuration(demo.EffectiveIsp, demo.MassFlow, demo.TotalMass), 1);
    }

    [Fact]
    public void SinMotor_LaQuemaEsInfinita()
    {
        var node = new ManoeuvreNode(Parking, 0, 100, 0);

        Assert.True(double.IsPositiveInfinity(node.BurnDuration(0, 0, 4.7)));
        Assert.True(double.IsPositiveInfinity(node.FuelRequired(0, 4.7)));
    }

    [Fact]
    public void ManiobraNula_NoConsumeTiempoNiCombustible()
    {
        var node = new ManoeuvreNode(Parking, 0, 0, 0);

        Assert.Equal(0.0, node.BurnDuration(285, 0.08, 4.7), 9);
        Assert.Equal(0.0, node.FuelRequired(285, 4.7), 9);
    }

    /// <summary>
    /// Un nodo nulo no pide tiempo aunque la nave no tenga motor encendido: la
    /// guarda de delta-v cero tiene que ganarle a la de motor apagado, o el HUD
    /// imprime "sin motor encendido" en una maniobra que no quema nada.
    /// </summary>
    [Fact]
    public void ManiobraNula_SinMotor_TampocoConsumeTiempo()
    {
        var node = new ManoeuvreNode(Parking, 0, 0, 0);

        Assert.Equal(0.0, node.BurnDuration(0, 0, 4.7), 9);
    }

    [Fact]
    public void TiempoHastaElNodo_EsLaDiferenciaConElAhora()
    {
        var node = new ManoeuvreNode(Parking, 500, 10, 0);

        Assert.Equal(200.0, node.TimeUntil(300), 9);
        Assert.Equal(-100.0, node.TimeUntil(600), 9);
    }
}
