using Ors.Core.Numerics;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-06 (item 664): la desviacion acumulada de la caida libre con aceleracion
/// constante contra las dos formas cerradas de libro.
///
/// El oraculo no es el codigo. Con aceleracion constante <c>a</c>, <c>N</c>
/// pasos de <c>dt</c> y velocidad inicial nula, Euler semiimplicito --el que
/// ejecuta <see cref="RigidBody2D.Step"/>-- deja
///
/// <code>
/// r_N = r_0 + v_0 T + a dt^2 N(N+1)/2 = r_0 + v_0 T + (a/2)(T^2 + T dt)
/// </code>
///
/// mientras que la solucion continua es <c>r(t) = r_0 + v_0 t + (a/2) t^2</c>.
/// La diferencia, que es lo que esta campana mide, vale <c>(a/2) T dt</c> con el
/// signo de la caida; el explicito da la misma magnitud con el signo cambiado.
/// Con <c>a = 1,42 m/s^2</c>, <c>T = 20 s</c> y <c>dt = 0,05 s</c> son
/// <b>0,71 m</b>, y el explicito daria <b>-0,71 m</b>: invertir el orden separa
/// las dos predicciones en 1,42 m, 2e9 veces la tolerancia.
///
/// Fixture (C19-CAMPANAS.md:413-456): <c>RigidBody2D.Step</c> directo, con la
/// aceleracion escrita en la prueba; <c>r_0 = 173 000 m</c> sobre el centro
/// lunar (dos radios, fuera del terreno), <c>v_0 = 0</c> radial y
/// <c>N = 400</c> pasos. <c>1,42 m/s^2</c> es la gravedad de la Luna del
/// catalogo (<c>DefaultSolarSystem.cs:237</c>).
/// </summary>
public class CampaignC06Tests
{
    /// <summary>Aceleracion constante de la campana, en m/s^2: gravedad lunar del catalogo.</summary>
    private const double ConstantAcceleration = 1.42;

    /// <summary>Paso de integracion, en segundos: el paso documentado del vuelo.</summary>
    private const double StepSeconds = 0.05;

    /// <summary>Pasos medidos: 400 pasos de 0,05 s son 20 s simulados.</summary>
    private const int Steps = 400;

    /// <summary>Radio inicial sobre el centro lunar, en metros: dos radios.</summary>
    private const double InitialRadius = 2.0 * 86_500.0;

    /// <summary>Tiempo simulado del tramo, en segundos: <c>N dt</c>.</summary>
    private const double TotalSeconds = Steps * StepSeconds;

    /// <summary>
    /// Tolerancia contra la forma discreta cerrada: 1e-12 relativa a
    /// <c>|r_0| + (a/2) T^2</c>. Es la derivacion de
    /// <c>PropertyIntegratorTests.cs:78-90</c>: tres terminos con un producto
    /// cada uno, o sea ~1e-16 relativo, y cuatro ordenes de margen.
    /// </summary>
    private const double DiscreteTolerance = 1e-12;

    /// <summary>
    /// Tolerancia de la desviacion contra <c>(a/2) T dt</c>: 1e-9 relativa a
    /// 0,71 m, o sea 7,1e-10 m (C19-CAMPANAS.md:440-449). La desviacion se
    /// obtiene restando dos numeros de ~173 285 m, asi que el piso de redondeo
    /// de esa resta es <c>2 |r| u = 3,8e-11 m</c> y la tolerancia deja 18,6x.
    /// </summary>
    private const double DeviationTolerance = 1e-9;

    /// <summary>Desviacion esperada, en metros: <c>(a/2) T dt</c>.</summary>
    private const double ExpectedDeviation = 0.5 * ConstantAcceleration * TotalSeconds * StepSeconds;

    /// <summary>Caida continua, en metros: <c>(a/2) T^2</c>.</summary>
    private const double ContinuousDrop = 0.5 * ConstantAcceleration * TotalSeconds * TotalSeconds;

    /// <summary>Caida discreta, en metros: <c>(a/2)(T^2 + T dt)</c>.</summary>
    private const double DiscreteDrop = ContinuousDrop + ExpectedDeviation;

    /// <summary>
    /// La regla: tras 400 pasos de 0,05 s con <c>a = 1,42 m/s^2</c>, el estado
    /// coincide con la forma discreta cerrada de Euler semiimplicito y su
    /// desviacion de la solucion continua vale <c>(a/2) T dt = 0,71 m</c> dentro
    /// de 7,1e-10 m.
    /// </summary>
    [Fact]
    public void CaidaLibreConAceleracionConstante_SeDesviaDeLaSolucionContinuaEnMedioPaso()
    {
        var initialPosition = new Vec2d(0.0, InitialRadius);
        var acceleration = new Vec2d(0.0, -ConstantAcceleration);

        var body = new RigidBody2D(initialPosition, Vec2d.Zero, mass: 10.0, inertia: 1.0);

        for (int step = 0; step < Steps; step++)
        {
            body.Step(StepSeconds, acceleration);
        }

        string where =
            $"{Steps} pasos de {StepSeconds} s, T={TotalSeconds} s, a={ConstantAcceleration} m/s^2";

        // Solucion discreta cerrada de Euler semiimplicito: v_N = a T y
        // r_N = r_0 + (a/2)(T^2 + T dt), medida sobre la componente radial.
        double measuredSpeed = body.Velocity.Magnitude;
        double expectedSpeed = ConstantAcceleration * TotalSeconds;

        Assert.True(
            System.Math.Abs(measuredSpeed - expectedSpeed) <= DiscreteTolerance * expectedSpeed,
            $"velocidad {measuredSpeed:0.############} m/s contra {expectedSpeed:0.############} m/s en la {where}");

        double expectedDiscretePosition = InitialRadius - DiscreteDrop;
        double measuredPosition = body.Position.Y;

        Assert.True(
            System.Math.Abs(measuredPosition - expectedDiscretePosition) <= DiscreteTolerance * InitialRadius,
            $"posicion discreta {measuredPosition:0.############} m contra {expectedDiscretePosition:0.############} m en la {where}");

        // La desviacion contra la forma continua, con su signo: la caida medida
        // menos la caida de libro. Debe valer +(a/2) T dt; el explicito daria
        // la misma magnitud con el signo cambiado.
        double measuredDrop = InitialRadius - measuredPosition;
        double measuredDeviation = measuredDrop - ContinuousDrop;

        Assert.True(
            System.Math.Abs(measuredDeviation - ExpectedDeviation) <= DeviationTolerance * ExpectedDeviation,
            $"desviacion medida {measuredDeviation:E6} m contra {ExpectedDeviation:E6} m " +
            $"(tolerancia {DeviationTolerance:E3} relativo = {DeviationTolerance * ExpectedDeviation:E3} m) en la {where}; " +
            $"posicion discreta {measuredPosition:0.############} m, esperada {expectedDiscretePosition:0.############} m");
    }
}
