using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-13 (riesgo N-06): con las otras dos condiciones holgadas, cada una de las
/// tres condiciones de atraque, por separado, produce el rechazo y el motivo que
/// la regla informa corresponde a la condición que falló.
///
/// **Qué escribe esta campaña y qué no.** Es el test <b>relativo</b> que la
/// tarjeta C-13 de <c>analisis/c19/C19-CAMPANAS.md</c> declara escribible hoy
/// sin decisión del propietario (§3.4). No afirma el valor de ningún umbral: las
/// sondas son la mitad y el doble del número publicado (2 m, 2 m/s y 10°), y se
/// escriben como literales a propósito para que un cambio de constante confronte
/// la prueba (el «diente corto» del ítem 339, que también documenta
/// <c>PRUEBAS-DIENTES-C16.md</c>). Lo que esta prueba fija es la <b>regla de
/// rechazo por condición</b>, no el número.
///
/// **Lo que queda pendiente de firma (`D-13`).** La tabla de bordes de seis
/// puntos no se escribe acá porque congelaría una decisión ajena. El texto
/// exacto que habría que probar, cuando `D-13` se firme, es:
/// <code>
/// distancia  1.99 / 2.01 m     contra MaxDistance = 2.0      (Physics/DockingRules.cs:49)
/// v_rel      1.99 / 2.01 m/s   contra MaxRelativeSpeed = 2.0  (Physics/DockingRules.cs:52)
/// ángulo     9.9° / 10.1°      contra MaxAngleError = 10°     (Physics/DockingRules.cs:55)
/// </code>
/// El ángulo se monta con <c>Angle₁ = 0</c> y <c>Angle₂ = π + θ</c>, porque la
/// comparación es el valor absoluto de la diferencia entre <c>Angle₁</c> y
/// <c>Angle₂ + π</c> (<c>DockingRules.cs:87</c>). Los tres umbrales tienen su
/// motivo en <c>PROCEDENCIA.md:133</c> pero no su firma; los 16
/// <c>DockingTests</c> sólo acotan un rango y no afirman ninguno de los tres
/// valores.
///
/// **Hallazgo del orden de rechazo.** Si dos condiciones fallan a la vez, la
/// regla y el HUD informan cosas distintas, porque el orden no coincide:
/// <list type="bullet">
/// <item><c>DockingRules.CanDock</c> evalúa puertos → velocidad → ángulo →
/// distancia (<c>DockingRules.cs:111-133</c>).</item>
/// <item><c>Hud.Marks.DockingLine</c> evalúa distancia → velocidad → ángulo
/// (<c>Hud.Marks.cs:141-160</c>).</item>
/// </list>
/// Por eso esta prueba hace fallar <b>una sola</b> condición por caso: así el
/// motivo es inequívoco y no depende del orden. La inconsistencia es real y
/// queda registrada, no resuelta: cambiarla sería otra unidad.
///
/// **Fixture.** Dos naves de una sola pieza <c>docking_port_1x1</c>
/// (<c>PartCatalog.cs:648-659</c>). Con una sola pieza el puerto cae
/// exactamente en la posición del cuerpo (<c>DockingRules.cs:151</c>), así que
/// la distancia entre puertos es la distancia entre cuerpos y el ángulo no la
/// contamina. Los cuerpos se construyen con <c>LocalCenterOfMass</c> igual al
/// centro de masa de la nave, que es lo que hace el propio simulador
/// (<c>FlightSimulator.cs:140-146</c>).
/// </summary>
public class CampaignC13Tests
{
    /// <summary>
    /// Distancia holgada: la mitad del umbral publicado (2 m), o sea 1 m. Se
    /// escribe como literal para que un cambio de <c>MaxDistance</c> confronte
    /// la prueba; leer la constante dejaría el número fuera del test.
    /// </summary>
    private const double DistanciaHolgada = 1.0;

    /// <summary>Distancia excedida: el doble del umbral publicado, o sea 4 m.</summary>
    private const double DistanciaExcedida = 4.0;

    /// <summary>Velocidad relativa excedida: el doble del umbral publicado, 4 m/s.</summary>
    private const double VelocidadExcedida = 4.0;

    /// <summary>
    /// Ángulo desalineado: 90°, nueve veces el umbral publicado de 10°. Es un
    /// valor humano y holgado, no un borde.
    /// </summary>
    private const double AnguloDesalineado = System.Math.PI / 2.0;

    /// <summary>
    /// Ángulo alineado: el invitado mira en sentido opuesto al anfitrión. La
    /// regla compara <c>Angle₁</c> con <c>Angle₂ + π</c>
    /// (<c>DockingRules.cs:87</c>), así que el alineado es
    /// <c>Angle₂ = π</c> con <c>Angle₁ = 0</c>.
    /// </summary>
    private const double AnguloAlineado = System.Math.PI;

    /// <summary>
    /// Las tres condiciones por separado. Con las otras dos holgadas,
    /// <see cref="DockingRules.Evaluate"/> tiene que marcar exactamente una
    /// condición como fallida, <see cref="DockingRules.CanDock"/> tiene que
    /// rechazar y el motivo tiene que nombrar esa condición.
    /// </summary>
    [Fact]
    public void CadaCondicionDeAtraque_Sola_ProduceRechazoConSuMotivo()
    {
        Vessel anfitrion = Puerto();
        Vessel invitado = Puerto();

        // --- Control positivo: las tres holgadas atracan ---------------------
        DockingCheck holgado = Evaluar(
            anfitrion, invitado, DistanciaHolgada, 0.0, AnguloAlineado, out bool puedeHolgado, out string motivoHolgado);

        Assert.True(holgado.HasPorts, "el fixture no tiene puerto de atraque en las dos naves");
        Assert.True(holgado.DistanceOk, $"la distancia holgada {holgado.Distance} m no pasa el umbral {DockingRules.MaxDistance} m");
        Assert.True(holgado.SpeedOk, $"la velocidad holgada {holgado.RelativeSpeed} m/s no pasa el umbral {DockingRules.MaxRelativeSpeed} m/s");
        Assert.True(holgado.AngleOk, $"el ángulo alineado {holgado.AngleError} rad no pasa el umbral {DockingRules.MaxAngleError} rad");
        Assert.True(puedeHolgado, $"las tres condiciones holgadas tienen que atracar: {motivoHolgado}");
        Assert.Equal(string.Empty, motivoHolgado);

        // --- 1. Sólo falla la distancia -------------------------------------
        DockingCheck soloDistancia = Evaluar(
            anfitrion, invitado, DistanciaExcedida, 0.0, AnguloAlineado, out bool puedeDistancia, out string motivoDistancia);

        Assert.True(soloDistancia.HasPorts);
        Assert.False(soloDistancia.DistanceOk, $"la sonda de distancia {DistanciaExcedida} m tendría que exceder el umbral {DockingRules.MaxDistance} m");
        Assert.True(soloDistancia.SpeedOk, $"la velocidad 0 m/s tendría que ser holgada contra {DockingRules.MaxRelativeSpeed} m/s");
        Assert.True(soloDistancia.AngleOk, $"los ejes alineados tendrían que pasar el umbral {DockingRules.MaxAngleError} rad");
        Assert.False(puedeDistancia, "con la distancia excedida y las otras dos holgadas no se atraca");
        Assert.Contains("puertos a", motivoDistancia);

        // --- 2. Sólo falla la velocidad -------------------------------------
        DockingCheck soloVelocidad = Evaluar(
            anfitrion, invitado, DistanciaHolgada, VelocidadExcedida, AnguloAlineado, out bool puedeVelocidad, out string motivoVelocidad);

        Assert.True(soloVelocidad.HasPorts);
        Assert.True(soloVelocidad.DistanceOk, $"la distancia {DistanciaHolgada} m tendría que ser holgada contra {DockingRules.MaxDistance} m");
        Assert.False(soloVelocidad.SpeedOk, $"la sonda de velocidad {VelocidadExcedida} m/s tendría que exceder el umbral {DockingRules.MaxRelativeSpeed} m/s");
        Assert.True(soloVelocidad.AngleOk, $"los ejes alineados tendrían que pasar el umbral {DockingRules.MaxAngleError} rad");
        Assert.False(puedeVelocidad, "con la velocidad excedida y las otras dos holgadas no se atraca");
        Assert.Contains("velocidad relativa", motivoVelocidad);

        // --- 3. Sólo falla el ángulo ----------------------------------------
        DockingCheck soloAngulo = Evaluar(
            anfitrion, invitado, DistanciaHolgada, 0.0, AnguloDesalineado, out bool puedeAngulo, out string motivoAngulo);

        Assert.True(soloAngulo.HasPorts);
        Assert.True(soloAngulo.DistanceOk, $"la distancia {DistanciaHolgada} m tendría que ser holgada contra {DockingRules.MaxDistance} m");
        Assert.True(soloAngulo.SpeedOk, $"la velocidad 0 m/s tendría que ser holgada contra {DockingRules.MaxRelativeSpeed} m/s");
        Assert.False(soloAngulo.AngleOk, $"la sonda de ángulo {AnguloDesalineado * MathUtil.Rad2Deg}° tendría que exceder el umbral {DockingRules.MaxAngleError * MathUtil.Rad2Deg}°");
        Assert.False(puedeAngulo, "con los ejes desalineados y las otras dos holgadas no se atraca");
        Assert.Contains("desalineados", motivoAngulo);
    }

    /// <summary>Nave de una sola pieza de puerto, como pide el fixture de C-13.</summary>
    private static Vessel Puerto()
    {
        var nave = new Vessel("Puerto");
        nave.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 0);
        return nave;
    }

    /// <summary>
    /// Monta el par con el invitado sobre +Y a la distancia pedida, con la
    /// velocidad relativa pedida y con el ángulo del invitado dado. El
    /// anfitrión queda en el origen, sin velocidad y con ángulo cero.
    /// Devuelve la medición de <see cref="DockingRules.Evaluate"/> y, por
    /// separado, el veredicto y el motivo de <see cref="DockingRules.CanDock"/>,
    /// que son las dos interfaces públicas de la regla.
    /// </summary>
    private static DockingCheck Evaluar(
        Vessel anfitrion,
        Vessel invitado,
        double distancia,
        double velocidadRelativa,
        double anguloInvitado,
        out bool puede,
        out string motivo)
    {
        RigidBody2D cuerpoAnfitrion = Cuerpo(anfitrion, Vec2d.Zero, 0.0, Vec2d.Zero);
        RigidBody2D cuerpoInvitado = Cuerpo(
            invitado,
            new Vec2d(0.0, distancia),
            anguloInvitado,
            new Vec2d(0.0, velocidadRelativa));

        puede = DockingRules.CanDock(anfitrion, cuerpoAnfitrion, invitado, cuerpoInvitado, out motivo);
        return DockingRules.Evaluate(anfitrion, cuerpoAnfitrion, invitado, cuerpoInvitado);
    }

    /// <summary>Cuerpo rígido con el centro de masa local de la nave, como el simulador.</summary>
    private static RigidBody2D Cuerpo(Vessel nave, Vec2d posicion, double angulo, Vec2d velocidad)
        => new(posicion, velocidad, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = angulo,
        };
}
