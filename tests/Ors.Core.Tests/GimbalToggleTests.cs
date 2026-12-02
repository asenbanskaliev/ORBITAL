using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Interruptor de la vectorización de los motores: qué motores conmuta, en qué
/// sentido y qué cambia en la física mientras está apagado.
///
/// El dato (<see cref="PartInstance.GimbalOn"/>) y su viaje en el guardado ya
/// existían; lo que se fija acá es la regla que lo conmuta y el efecto que el
/// archivo y la física tienen que seguir viendo.
/// </summary>
public class GimbalToggleTests
{
    [Fact]
    public void SinMotorConCardan_NoCambiaNadaNiCuentaNinguno()
    {
        var sonda = new Vessel("Sonda");
        sonda.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        sonda.AddPart(PartCatalog.Require("booster_solid_1x2"), 0, 1);

        GimbalToggle toque = GimbalRules.Toggle(sonda);

        Assert.Equal(0, toque.Parts);
        Assert.False(toque.On);
        Assert.All(sonda.Parts, part => Assert.True(part.GimbalOn));
    }

    [Fact]
    public void PrimerToque_ApagaTodosLosMotoresConCardanYElSegundoLosEnciende()
    {
        Vessel nave = TestVessels.TwoStage();
        int conCardan = nave.Parts.Count(part => part.Attached && part.Definition.HasGimbal);

        Assert.Equal(2, conCardan);

        GimbalToggle apagado = GimbalRules.Toggle(nave);

        Assert.Equal(2, apagado.Parts);
        Assert.False(apagado.On);
        Assert.All(nave.Parts.Where(part => part.Definition.HasGimbal), part => Assert.False(part.GimbalOn));

        GimbalToggle encendido = GimbalRules.Toggle(nave);

        Assert.Equal(2, encendido.Parts);
        Assert.True(encendido.On);
        Assert.All(nave.Parts.Where(part => part.Definition.HasGimbal), part => Assert.True(part.GimbalOn));
    }

    [Fact]
    public void UnMotorDesprendido_NoCuentaNiCambia()
    {
        Vessel nave = TestVessels.TwoStage();
        PartInstance kolibri = nave.Parts.First(part => part.Definition.Id == "engine_kolibri");
        kolibri.Attached = false;

        GimbalToggle toque = GimbalRules.Toggle(nave);

        Assert.Equal(1, toque.Parts);
        Assert.False(toque.On);
        Assert.True(kolibri.GimbalOn);
        Assert.False(nave.Parts.First(part => part.Definition.Id == "engine_hawk").GimbalOn);
    }

    [Fact]
    public void UnEstadoMezclado_ConvergeAlEncendidoEnUnSoloToque()
    {
        Vessel nave = TestVessels.TwoStage();
        nave.Parts.First(part => part.Definition.Id == "engine_hawk").GimbalOn = false;

        GimbalToggle toque = GimbalRules.Toggle(nave);

        Assert.True(toque.On);
        Assert.All(nave.Parts.Where(part => part.Definition.HasGimbal), part => Assert.True(part.GimbalOn));
    }

    /// <summary>
    /// El sentido del desvío: con el eje de giro pedido, el cardán tiene que
    /// sumar par en el mismo sentido que el mando, no restarlo.
    ///
    /// Las dos cifras se calculan por separado. La del mando sale de la pieza
    /// que lo declara (<see cref="ControlTorqueRules.Torque"/>). La del cardán
    /// sale del empuje del motor (120 t · 9,8), el brazo vertical entre el motor
    /// y el centro de masa, y el seno del rango (4°). El motor empuja hacia +Y
    /// local y está debajo del centro de masa, así que el desvío que gira la
    /// nave hacia el mando es el que inclina la tobera hacia el mismo lado que
    /// el giro y deja la fuerza de reacción del otro: el par del cardán sale
    /// positivo, igual que el del mando.
    /// </summary>
    [Fact]
    public void ConElEjeDeGiroPositivo_ElCardanSumaParEnElSentidoDelMando()
    {
        Vessel nave = TestVessels.SingleStage();
        PartInstance motor = nave.Parts.First(part => part.Definition.Id == "engine_hawk");
        var cuerpo = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = 0,
        };

        double parMando = ControlTorqueRules.Torque(nave, cuerpo.Inertia, turnAxis: 1.0);
        Assert.True(parMando > 0.0, $"el eje positivo tiene que pedir giro positivo, no {parMando}");

        // El motor solo: sin desvío queda el par de la pieza descentrada, y el
        // desvío agrega encima. La resta deja sólo el par del cardán.
        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 0.0);
        double parSinDesvio = cuerpo.AccumulatedTorque;
        cuerpo.ClearForces();
        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);
        double parCardan = cuerpo.AccumulatedTorque - parSinDesvio;

        double empuje = motor.Definition.Thrust * MathUtil.G0;
        double brazo = System.Math.Abs(motor.LocalCenter.Y - nave.CenterOfMass.Y);
        double esperado = empuje * brazo * System.Math.Sin(motor.Definition.GimbalRange);

        Assert.Equal(esperado, parCardan, 2);
        Assert.True(parCardan > 0.0,
            $"el cardan resta par: {parCardan} contra un mando de {parMando}");
    }

    /// <summary>
    /// El efecto que ve el jugador: con el cardán encendido el empuje se inclina
    /// y aparece una fuerza lateral sobre el motor descentrado; apagado, el
    /// empuje vuelve al eje del motor y la pieza no vectoriza.
    ///
    /// La cuenta no se copia de la salida: con 120 t de empuje y 4° de rango, la
    /// componente lateral es 120 · 9,8 · sen(4°) ≈ 82 kN, y el sentido lo manda
    /// el eje de giro pedido.
    /// </summary>
    [Fact]
    public void ConElCardanApagado_ElMotorNoVectorizaNiInclinaElEmpuje()
    {
        Vessel nave = TestVessels.SingleStage();
        PartInstance motor = nave.Parts.First(part => part.Definition.Id == "engine_hawk");
        var cuerpo = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = 0,
        };

        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);
        double lateralEncendido = cuerpo.AccumulatedForce.X;
        double anguloEncendido = motor.GimbalAngle;

        double esperado = 120.0 * MathUtil.G0 * System.Math.Sin(motor.Definition.GimbalRange);

        // El eje de giro positivo inclina la tobera hacia el lado del mando y la
        // reacción empuja la cola al lado contrario: la fuerza lateral sale
        // positiva en X y el motor, que está debajo del centro de masa, gira la
        // nave en el sentido pedido.
        Assert.Equal(esperado, lateralEncendido, 0);
        Assert.Equal(motor.Definition.GimbalRange, anguloEncendido, 9);

        GimbalRules.Toggle(nave);
        cuerpo.ClearForces();
        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);

        Assert.Equal(0.0, cuerpo.AccumulatedForce.X, 9);
        Assert.Equal(0.0, motor.GimbalAngle, 12);
        Assert.Equal(120.0 * MathUtil.G0, cuerpo.AccumulatedForce.Y, 6);
    }
    /// <summary>
    /// El caso espejo del 452: con el motor por encima del centro de masa el
    /// brazo cambia de signo, así que la tobera tiene que inclinarse al lado
    /// contrario para que el par siga sumando en el sentido del mando.
    ///
    /// La cifra sale de la geometría, no de la salida: 120 t de empuje (1176 kN),
    /// 3,0545 m de brazo y 4° de rango dan 250,58 kN·m, y el signo lo fija el
    /// mando. Un motor arriba sin el cambio de signo restaría el mismo par.
    /// </summary>
    [Fact]
    public void ConElMotorPorEncimaDelCentroDeMasa_ElCardanSumaParEnElSentidoDelMando()
    {
        var nave = new Vessel("Espejo");
        nave.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        PartInstance motor = nave.AddPart(PartCatalog.Require("engine_hawk"), 0, 6);
        nave.SetEngines(true);

        Assert.True(motor.LocalCenter.Y > nave.CenterOfMass.Y,
            $"el montaje tiene que dejar el motor arriba del centro de masa, no en {motor.LocalCenter.Y} contra {nave.CenterOfMass.Y}");

        var cuerpo = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = 0,
        };

        double parMando = ControlTorqueRules.Torque(nave, cuerpo.Inertia, turnAxis: 1.0);
        Assert.True(parMando > 0.0, $"el eje positivo tiene que pedir giro positivo, no {parMando}");

        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 0.0);
        double parSinDesvio = cuerpo.AccumulatedTorque;
        cuerpo.ClearForces();
        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);
        double parCardan = cuerpo.AccumulatedTorque - parSinDesvio;

        double empuje = motor.Definition.Thrust * MathUtil.G0;
        double brazo = System.Math.Abs(motor.LocalCenter.Y - nave.CenterOfMass.Y);
        double esperado = empuje * brazo * System.Math.Sin(motor.Definition.GimbalRange);

        Assert.Equal(esperado, parCardan, 2);
        Assert.True(parCardan > 0.0,
            $"el cardan resta par arriba del centro de masa: {parCardan} contra un mando de {parMando}");

        // El mando contrario tiene que invertir el par, no sólo reducirlo.
        cuerpo.ClearForces();
        nave.ApplyThrust(cuerpo, 1.0, turnAxis: -1.0);
        double parCardanNegativo = cuerpo.AccumulatedTorque - parSinDesvio;

        Assert.Equal(-esperado, parCardanNegativo, 2);
        Assert.True(parCardanNegativo < 0.0,
            $"el cardan no sigue el mando negativo arriba del centro de masa: {parCardanNegativo}");
    }

    /// <summary>
    /// Brazo nulo: un motor a la altura del centro de masa no tiene palanca con
    /// la que girar. La regla declarada es que no desvía, así que el cardán no
    /// aporta par, no aparece una división por cero y la cuenta queda finita.
    ///
    /// El montaje es simétrico alrededor del centro de masa (dos cápsulas a los
    /// lados y un tanque arriba y otro abajo), y el centro del motor cae exacto
    /// sobre el centro de masa. El empuje sigue siendo el declarado: 1176 kN
    /// hacia +Y, sin componente lateral.
    /// </summary>
    [Fact]
    public void ConElMotorALaAlturaDelCentroDeMasa_ElCardanNoAportaParNiRompeLaCuenta()
    {
        var nave = new Vessel("Brazo nulo");
        nave.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        nave.AddPart(PartCatalog.Require("capsule_small"), -2, 0);
        nave.AddPart(PartCatalog.Require("capsule_small"), 2, 0);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, -4);
        nave.SetEngines(true);
        PartInstance motor = nave.Parts.First(part => part.Definition.Id == "engine_hawk");

        Assert.Equal(motor.LocalCenter.Y, nave.CenterOfMass.Y, 9);
        Assert.Equal(motor.LocalCenter.X, nave.CenterOfMass.X, 9);

        var cuerpo = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = 0,
        };

        nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);

        // Sin brazo no hay desvío ni par: el resultado es el de la geometría.
        Assert.Equal(0.0, motor.GimbalAngle, 12);
        Assert.Equal(0.0, cuerpo.AccumulatedTorque, 9);
        Assert.Equal(0.0, cuerpo.AccumulatedForce.X, 9);

        // Ni NaN ni infinito: la cuenta sigue siendo finita.
        Assert.True(MathUtil.IsFinite(cuerpo.AccumulatedForce));
        Assert.True(MathUtil.IsFinite(cuerpo.AccumulatedTorque));
        Assert.Equal(120.0 * MathUtil.G0, cuerpo.AccumulatedForce.Y, 6);
    }

    /// <summary>
    /// Dos motores con brazos distintos: cada uno aporta el par de su propio
    /// brazo, en el sentido del mando, sin que uno cancele al otro.
    ///
    /// El montaje es una pila con un Hawk abajo (brazo 7,8732 m) y otro arriba
    /// (brazo 2,1268 m), los dos sobre el eje del centro de masa. Cada aporte se
    /// mide con el otro motor apagado, y la cifra esperada es empuje por brazo
    /// por seno del rango: 645,87 kN·m abajo y 174,47 kN·m arriba.
    /// </summary>
    [Fact]
    public void ConDosMotoresDeBrazosDistintos_CadaUnoSumaParEnElSentidoDelMando()
    {
        var nave = new Vessel("Dos brazos");
        nave.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, 6);
        nave.AddPart(PartCatalog.Require("engine_hawk"), 0, 10);
        nave.AddPart(PartCatalog.Require("tank_2x4"), 0, 12);
        nave.AddPart(PartCatalog.Require("capsule_small"), 0, 16);
        nave.SetEngines(true);

        var motores = nave.Parts.Where(part => part.IsEngine).OrderBy(part => part.LocalCenter.Y).ToList();
        Assert.Equal(2, motores.Count);
        Assert.True(motores[0].LocalCenter.Y < nave.CenterOfMass.Y);
        Assert.True(motores[1].LocalCenter.Y > nave.CenterOfMass.Y);

        foreach (PartInstance motor in motores)
        {
            // Un solo motor encendido: el aporte del otro no se mezcla.
            foreach (PartInstance otro in motores)
            {
                otro.EngineOn = otro == motor;
            }

            var cuerpo = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
            {
                LocalCenterOfMass = nave.CenterOfMass,
                Angle = 0,
            };

            nave.ApplyThrust(cuerpo, 1.0, turnAxis: 0.0);
            double parSinDesvio = cuerpo.AccumulatedTorque;
            cuerpo.ClearForces();
            nave.ApplyThrust(cuerpo, 1.0, turnAxis: 1.0);
            double aporte = cuerpo.AccumulatedTorque - parSinDesvio;

            double empuje = motor.Definition.Thrust * MathUtil.G0;
            double brazo = System.Math.Abs(motor.LocalCenter.Y - nave.CenterOfMass.Y);
            double esperado = empuje * brazo * System.Math.Sin(motor.Definition.GimbalRange);

            Assert.Equal(esperado, aporte, 2);
            Assert.True(aporte > 0.0,
                $"el motor de {motor.LocalCenter.Y} resta par: {aporte} en vez de {esperado}");

            cuerpo.ClearForces();
            nave.ApplyThrust(cuerpo, 1.0, turnAxis: -1.0);
            double aporteNegativo = cuerpo.AccumulatedTorque - parSinDesvio;

            Assert.Equal(-esperado, aporteNegativo, 2);
        }

        foreach (PartInstance motor in motores)
        {
            motor.EngineOn = true;
        }

        // Con los dos encendidos el par es la suma de los dos aportes.
        var cuerpoTotal = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, nave.TotalMass, nave.Inertia)
        {
            LocalCenterOfMass = nave.CenterOfMass,
            Angle = 0,
        };

        nave.ApplyThrust(cuerpoTotal, 1.0, turnAxis: 1.0);
        double total = cuerpoTotal.AccumulatedTorque;

        Assert.True(total > 820.0 && total < 820.7,
            $"el par de los dos cardanes no es la suma de los brazos: {total}");
    }
}
