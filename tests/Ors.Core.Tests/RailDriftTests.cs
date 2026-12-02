using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que un tramo largo de tiempo acelerado no acumule deriva.
///
/// Sobre rieles la nave no se integra: se propaga con la ecuacion de Kepler
/// desde la conica congelada al entrar, asi que la unica magnitud que se
/// acumula fotograma a fotograma es el tiempo simulado, y el error de esa suma
/// se convierte en fase orbital y despues en posicion. Un tramo de 10^6 s a
/// 2500x dura veinticuatro mil fotogramas a 60 por segundo: es la escalera que
/// usa el juego, no un salto unico, y por eso expone lo que diez segundos (un
/// solo paso) no puede exponer.
///
/// La tolerancia sale de la medicion, no de la costumbre: hoy la deriva es de
/// 3,45e-7 s y 4,34e-4 m. Un solo fotograma, que a 2500x son 41,667 s
/// simulados, da 9,9e-9 m: por eso la prueba usa el tramo largo y no el corto.
/// La geometria no es la terrestre sino la de la Tierra por defecto: radio de
/// 314.970 m, orbita circular a 614.970 m, 1257,3 m/s y 2,04e-3 rad/s. El
/// centimetro exigido son 1,63e-8 rad de fase, once veces los 1,5e-9 rad que
/// daria el radio real de 6,7e6 m, asi que la prueba muerde con cualquier
/// yerro real: redondear la anomalia verdadera a tres decimales da 82 m de
/// deriva, y perder una millonesima de cada salto corre el reloj un segundo.
/// </summary>
public class RailDriftTests
{
    /// <summary>
    /// Tolerancia del tiempo simulado, en segundos. La suma medida sobre
    /// veinticuatro mil fotogramas de 41,666 s se desvia 3,45e-7 s del valor
    /// exacto; 1e-5 s deja treinta veces de margen y sigue siendo una parte en
    /// 10^11 del tramo.
    /// </summary>
    private const double TimeTolerance = 1e-5;

    /// <summary>
    /// Tolerancia de la posicion, en metros. La deriva medida es 4,34e-4 m, un
    /// orden de magnitud y medio por debajo del centimetro que se exige; un
    /// centimetro sobre los 614.970 m de radio orbital son 1,63e-8 rad, que a
    /// 1257,3 m/s valen 7,95e-6 s de reloj.
    /// </summary>
    private const double PositionTolerance = 0.01;

    [Fact]
    public void UnTramoDeUnMillonDeSegundosEnRieles_NoAcumulaDeriva()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var orbit = ConicOrbit.Circular(earth.Radius + 300_000, earth.Mass);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));

        // 2500x es el escalon de rieles de la escalera del juego, no el tope:
        // el tope hace el tramo en una docena de fotogramas y no acumula nada.
        sim.Warp.SetIndex(8);
        Assert.False(sim.Warp.IsPhysicsMode);

        const double frame = 1.0 / 60.0;
        const int frames = 24_000;

        for (int i = 0; i < frames; i++)
        {
            sim.Advance(frame);
        }

        // Referencia: la misma conica, evaluada una sola vez en el instante
        // exacto. Si la propagacion volviera a integrar paso a paso, la
        // diferencia creceria con el tramo y no con el redondeo.
        double expectedTime = frames * frame * sim.Warp.Speed;
        OrbitalState reference = orbit.StateAt(expectedTime);
        double drift = (sim.RigidBody.Position - reference.Position).Magnitude;

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.True(
            System.Math.Abs(sim.Time - expectedTime) <= TimeTolerance,
            $"el tiempo simulado se corrio {sim.Time - expectedTime:E3} s en {frames} fotogramas " +
            $"(tolerancia {TimeTolerance:E1} s)");
        Assert.True(
            drift <= PositionTolerance,
            $"la nave derivo {drift:E3} m en 10^6 s de rieles (tolerancia {PositionTolerance:E3} m)");
    }
}
