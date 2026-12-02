using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campana C-10 (item 668, tercera tanda de C19-B): anillos de gravedad.
///
/// **Riesgo al que sirve.** No es una fila de <c>pre19-matriz.csv</c>: cierra el
/// hueco "anillo de gravedad" de <c>PRE19-F.md</c> 2.3 (<c>:101</c>), que mide
/// que hoy solo hay 18 casos cocinados en <c>ArtificialGravityTests</c> y ninguna
/// propiedad sobre <c>omega^2 * d = g</c> en <c>(g, r)</c> aleatorios. La tabla
/// de cobertura de <c>C19-CAMPANAS.md</c> 4 (<c>:1324-1346</c>) no le asigna
/// fila, y la tarjeta <c>C19-CAMPANAS.md:625-665</c> lo declara en su ultima
/// linea: "Decision del propietario. No."
///
/// **Oraculo independiente.** La ley que el jugador observa, escrita en la
/// prueba y sin pasar por <c>SpinRate</c> ni por la raiz del codigo:
///
/// <code>
/// a(d) = g * d / r     para 0 &lt; d &lt;= r
/// a(r) = g, a(r/2) = g/2, a(0) = 0, a(d &gt; r) = 0
/// </code>
///
/// El giro se mide con <c>AngularVelocity</c> del simulador, que es lo que el HUD
/// muestra, y el perfil se contrasta contra <c>g * d / r</c>, no contra
/// <c>omega^2 * d</c> calculado con el mismo <c>omega</c> del codigo. La rampa es
/// lineal (<c>ArtificialGravity.cs:194-214</c>): a 1,0 s vale la mitad del
/// objetivo y a 2,0 s el objetivo entero.
///
/// **Fixture.** <c>TestVessels.SingleStage</c> con la pieza
/// <c>gravity_ring_4x2</c> y una <c>battery_1x1</c>: sin bateria con carga el
/// giro se rechaza (<c>ArtificialGravity.cs:143-147</c>). Radio interior
/// <c>r = Width/2 = 2 m</c> del catalogo (<c>PartCatalog.cs:341</c>,
/// <c>ActivationZone.cs:170-175</c>). El objetivo <c>g = 9,8</c> lo pasa la
/// prueba a <c>Toggle</c>, asi que no depende de la constante de la zona.
///
/// **Tolerancia.** <c>1e-12</c> relativa (<c>C19-CAMPANAS.md:652-659</c>): la
/// cuenta es una raiz y dos productos (menos de 6 <c>u</c> = 6,6e-16) y la rampa
/// son 40 sumas de <c>dt</c> (4,4e-15). Un <c>omega = g/r</c> en vez de
/// <c>sqrt(g/r)</c> daria <c>a(r) = 4,9</c> en vez de 9,8: un factor 2, doce
/// ordenes por encima de la tolerancia. Los cortes <c>d = 0</c> y <c>d &gt; r</c>
/// son exactos porque son comparaciones, no calculos
/// (<c>ArtificialGravity.cs:114-117</c>).
/// </summary>
public class CampaignC10Tests
{
    /// <summary>Identificador de la pieza de anillo en el catalogo.</summary>
    private const string RingId = "gravity_ring_4x2";

    /// <summary>Ancho de la pieza de anillo, en metros: literal de <c>PartCatalog.cs:341</c>.</summary>
    private const double RingWidth = 4.0;

    /// <summary>Radio interior del anillo, en metros: <c>Width / 2</c>.</summary>
    private const double RingRadius = RingWidth / 2.0;

    /// <summary>Gravedad pedida en el borde, en m/s2: la pasa la prueba a <c>Toggle</c>.</summary>
    private const double TargetGravity = 9.8;

    /// <summary>Paso de la rampa, en segundos: el del vuelo.</summary>
    private const double StepSeconds = 0.05;

    /// <summary>Duracion de la rampa declarada, en segundos (<c>ArtificialGravity.cs:44</c>).</summary>
    private const double SpinUpSeconds = 2.0;

    /// <summary>Pasos que tarda la rampa en llegar al objetivo: 2,0 s / 0,05 s.</summary>
    private const int RampSteps = (int)(SpinUpSeconds / StepSeconds);

    /// <summary>
    /// Tolerancia relativa del perfil y de la rampa: 1e-12, la de la escalera de
    /// algebra pura de <c>C19-CAMPANAS.md</c> 0.3.
    /// </summary>
    private const double Tolerance = 1e-12;

    /// <summary>
    /// Centro del anillo, en metros. No es el origen a proposito: si la medicion
    /// ignorara el centro, el perfil saldria medido desde otro punto y la campana
    /// lo diria en vez de pasar por casualidad.
    /// </summary>
    private static readonly Vec2d Center = new(100.0, -40.0);

    /// <summary>
    /// La regla: la aceleracion en el anillo sigue el perfil lineal con el radio
    /// --vale la gravedad pedida en el borde, la mitad a medio radio y cero en el
    /// eje y fuera del anillo-- y la rampa de 2 s llega al objetivo pasando por la
    /// mitad a 1 s.
    /// </summary>
    [Fact]
    public void AnilloDeGravedad_PerfilLinealConElRadioYRampaLlegaAlObjetivo()
    {
        PartDefinition ring = PartCatalog.Require(RingId);

        Assert.True(
            System.Math.Abs(ring.Width - RingWidth) <= Tolerance * RingWidth,
            $"ancho del anillo {ring.Width:0.############} m contra el literal {RingWidth:0.############} m " +
            "del que sale el radio interior");

        Vessel vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
        vessel.AddPart(ring, 0, 8);

        var system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var simulator = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0.0, new Vec2d(earth.Radius + 100_000.0, 0.0), Vec2d.Zero));

        double expectedOmega = System.Math.Sqrt(TargetGravity / RingRadius);

        Assert.True(
            simulator.Vessel.PowerStored > 0.0,
            $"la nave del fixture no tiene bateria con carga: el giro se rechaza y la campana no mediria nada " +
            $"(carga {simulator.Vessel.PowerStored:0.###})");

        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(simulator));

        Assert.Equal(
            SpinSwitch.Started,
            ArtificialGravity.Toggle(simulator, TargetGravity, RingRadius));

        Assert.True(ArtificialGravity.IsEnabled(simulator), "el toque tiene que pedir el giro");

        // Media rampa: 1,0 s de pasos de 0,05 s. La rampa es lineal, asi que a la
        // mitad del tiempo vale la mitad del objetivo.
        for (int i = 0; i < RampSteps / 2; i++)
        {
            ArtificialGravity.Advance(simulator, StepSeconds);
        }

        double halfOmega = ArtificialGravity.AngularVelocity(simulator);
        double halfExpected = expectedOmega / 2.0;

        Assert.True(
            System.Math.Abs(halfOmega - halfExpected) <= Tolerance * expectedOmega,
            $"giro a 1,0 s {halfOmega:0.############} rad/s contra la mitad del objetivo " +
            $"{halfExpected:0.############} rad/s (tolerancia {Tolerance:E1} relativa): g {TargetGravity}, r {RingRadius}");

        // El resto de la rampa, sin tocar nada mas.
        for (int i = RampSteps / 2; i < RampSteps; i++)
        {
            ArtificialGravity.Advance(simulator, StepSeconds);
        }

        double omega = ArtificialGravity.AngularVelocity(simulator);

        Assert.True(
            System.Math.Abs(omega - expectedOmega) <= Tolerance * expectedOmega,
            $"giro a {SpinUpSeconds} s {omega:0.############} rad/s contra " +
            $"sqrt(g/r) = {expectedOmega:0.############} rad/s " +
            $"(tolerancia {Tolerance:E1} relativa): g {TargetGravity}, r {RingRadius}, {RampSteps} pasos de {StepSeconds} s");

        // Perfil: la ley a(d) = g * d / r, con el giro que el simulador muestra.
        AssertAcceleration(omega, RingRadius, TargetGravity);
        AssertAcceleration(omega, RingRadius / 2.0, TargetGravity / 2.0);

        // Cortes exactos: en el eje no hay brazo de giro y fuera del radio el
        // punto no gira con el anillo.
        Assert.Equal(Vec2d.Zero, ArtificialGravity.AccelerationAt(omega, Center, Center, RingRadius));
        Assert.Equal(
            Vec2d.Zero,
            ArtificialGravity.AccelerationAt(omega, Center, Center + new Vec2d(1.01 * RingRadius, 0.0), RingRadius));
    }

    /// <summary>
    /// Contrasta la aceleracion medida a distancia <paramref name="distance"/> del
    /// centro contra la ley <c>g * d / r</c>, en magnitud y en sentido: el vector
    /// tiene que apuntar hacia afuera del anillo.
    /// </summary>
    private static void AssertAcceleration(double omega, double distance, double expected)
    {
        Vec2d point = Center + new Vec2d(distance, 0.0);
        Vec2d acceleration = ArtificialGravity.AccelerationAt(omega, Center, point, RingRadius);
        double tolerance = Tolerance * expected;

        Assert.True(
            System.Math.Abs(acceleration.X - expected) <= tolerance
            && System.Math.Abs(acceleration.Y) <= tolerance,
            $"aceleracion a d = {distance:0.############} m {acceleration} m/s^2 contra la ley " +
            $"g*d/r = {expected:0.############} m/s^2 en la direccion radial hacia afuera " +
            $"(tolerancia {Tolerance:E1} relativa): omega {omega:0.############} rad/s, r {RingRadius}, g {TargetGravity}");
    }
}
