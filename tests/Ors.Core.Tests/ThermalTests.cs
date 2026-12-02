using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el calentamiento de reingreso: la nave sin proteccion se destruye,
/// la que lleva escudo adelante sobrevive, el descenso lento no calienta y el
/// ascenso no se confunde con un reingreso. Ancla ademas los datos de la Tierra
/// que usan estas pruebas.
/// </summary>
public class ThermalTests
{
    private static SolarSystem World => DefaultSolarSystem.Create();

    /// <summary>
    /// Nave de reingreso: tanque y capsula, opcionalmente con escudo termico
    /// adelante. Sin motores, para que nada interfiera con el calor.
    /// </summary>
    private static Vessel ReentryVessel(bool withShield)
    {
        var vessel = new Vessel(withShield ? "Con escudo" : "Sin escudo");
        double y = 0;

        if (withShield)
        {
            vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, 0);
            y = 1;
        }

        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, y);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, y + 4);
        vessel.SetEngines(false);
        return vessel;
    }

    private static FlightSimulator Reentry(Vessel vessel, Vec2d velocity, double altitude)
    {
        var world = World;
        var earth = world.Require("Earth");
        var sim = new FlightSimulator(
            world,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + altitude, 0), velocity));

        // Marco local alineado con el mundo: el frente de la nave mira en el
        // sentido del avance.
        sim.RigidBody.Angle = 0;
        return sim;
    }

    [Fact]
    public void Equilibrio_SinAtmosfera_EsCero()
    {
        Assert.Equal(0.0, ThermalModel.Equilibrium(new Vec2d(2000, 0), new Vec2d(1e6, 0), density: 0), 9);
    }

    [Fact]
    public void Equilibrio_CreceConLaVelocidad()
    {
        var position = new Vec2d(314_970 + 10_000, 0);
        const double density = 1e-4;

        double slow = ThermalModel.Equilibrium(new Vec2d(0, -400), position, density);
        double fast = ThermalModel.Equilibrium(new Vec2d(0, -900), position, density);
        double veryFast = ThermalModel.Equilibrium(new Vec2d(0, -1400), position, density);

        Assert.True(fast > slow, $"lento={slow:0} rapido={fast:0}");
        Assert.True(veryFast > fast, $"rapido={fast:0} muy rapido={veryFast:0}");
    }

    [Fact]
    public void Equilibrio_AscenderCalientaMenosQueDescender()
    {
        // El ascenso es radial: la velocidad va en el mismo sentido que la
        // posicion. Una velocidad tangencial no asciende nada.
        var position = new Vec2d(314_970 + 10_000, 0);
        const double density = 1e-4;

        double descending = ThermalModel.Equilibrium(new Vec2d(-900, 0), position, density);
        double ascending = ThermalModel.Equilibrium(new Vec2d(900, 0), position, density);

        Assert.True(ascending < descending, $"ascenso={ascending:0} descenso={descending:0}");
    }

    [Fact]
    public void Equilibrio_DescensoLento_NoCalienta()
    {
        var position = new Vec2d(314_970 + 10_000, 0);

        // 200 m/s esta por debajo de la velocidad minima de calentamiento.
        double temperature = ThermalModel.Equilibrium(new Vec2d(0, -200), position, density: 1e-4);

        Assert.Equal(0.0, temperature, 9);
    }

    [Fact]
    public void Equilibrio_AnclaLasConstantesDelOriginal()
    {
        // Ancla de la formula dla obra de referencia (analisis/AERO-TERMICA.md
        // filas 7 y 8): T = v^1,85 · rho^(1/2,2) / 1,47 − 500·0,2. La densidad
        // entra como raiz 2,2, no como raiz cubica, y el termino constante
        // RESTA 100 grados en vez de sumarlos. A 600 m/s y rho = 1e-4 la curva
        // queda por debajo de 2000 °C, asi que no entra el suavizado de la
        // fila 9 y el ancla no mezcla constantes.
        var velocity = new Vec2d(0, -600);
        var position = new Vec2d(314_970 + 10_000, 0);

        double esperado = System.Math.Pow(600.0, 1.85)
                          * System.Math.Pow(1e-4, 1.0 / 2.2)
                          / 1.47
                          - 500.0 * 0.2;

        Assert.Equal(esperado, ThermalModel.Equilibrium(velocity, position, density: 1e-4), 6);
    }

    [Fact]
    public void Equilibrio_PuntoDelInforme_A500MetrosPorSegundoA10km()
    {
        // Punto de equilibrio publicado en analisis/AERO-TERMICA.md, fila
        // 7: a 10 km y 500 m/s la referencia da 2,7 veces la curva anterior. La
        // densidad se escribe a mano con los datos publicados de la Tierra
        // : (e^(-10·h/30 000) − e^-10)·0,005.
        double density =
            (System.Math.Exp(-10.0 * 10_000.0 / 30_000.0) - System.Math.Exp(-10.0)) * 0.005;
        var velocity = new Vec2d(0, -500);
        var position = new Vec2d(314_970 + 10_000, 0);

        double original = System.Math.Pow(500.0, 1.85)
                          * System.Math.Pow(density, 1.0 / 2.2)
                          / 1.47
                          - 500.0 * 0.2;
        double anterior = System.Math.Pow(500.0, 3.0)
                          * System.Math.Pow(density, 1.0 / 3.0)
                          / 20_000.0
                          + 500.0 * 0.2;

        // La relacion 2,7 del informe, y el valor absoluto de la formula nueva.
        Assert.Equal(2.7, original / anterior, 1);
        Assert.Equal(original, ThermalModel.Equilibrium(velocity, position, density), 6);
    }

    [Fact]
    public void Absorcion_UsaLaConstanteDeTiempoDelOriginal()
    {
        // analisis/AERO-TERMICA.md, fila 11: la absorcion acumula
        // 0,02·(1 + log10(L+1)) por segundo, con L la longitud de contorno
        // expuesta en metros. Para L de 1 a 2 m eso es una constante de tiempo de
        // 34 a 38 segundos, no la exponencial de 4 s que tenia el modelo anterior.
        Assert.Equal(38.43, 1.0 / ThermalModel.AbsorptionRate(1.0), 2);
        Assert.Equal(33.85, 1.0 / ThermalModel.AbsorptionRate(2.0), 2);

        // El enunciado del item: 8-10 veces mas lento que la exponencial de 4 s.
        Assert.True(
            1.0 / ThermalModel.AbsorptionRate(2.0) > 8.0 * 4.0,
            $"tau={1.0 / ThermalModel.AbsorptionRate(2.0):0.##} s");
    }

    [Fact]
    public void Absorcion_CruzaDe400A700GradosEnElTiempoDelOriginal()
    {
        // analisis/AERO-TERMICA.md, filas 1 y 11: 400 -> 700 °C a 700 m/s
        // y 10 km. Con L = 2 m (el ancho del tanque 2x4, ExposedLength) la tasa
        // es 0,0295/s y el objetivo queda en 2 244 °C —la misma cifra de la fila
        // 7—, asi que dT arranca en 1 844: por encima del umbral de 1000 de la
        // fila 11 manda el tramo cuadratico, 1/dT crece lineal con k/1000 y el
        // cruce vale (1000/0,0295)·(1/1544 - 1/1844) = 3,58 s.
        //
        // El 6,7 s de la fila 1 es la extrapolacion de la exponencial de 35 s al
        // tramo cuadratico: con la formula citada, el cruce mas lento posible
        // es 5,26 s, el de L -> 0. Por eso la prueba fija 3,4-3,7 s.
        double density =
            (System.Math.Exp(-10.0 * 10_000.0 / 30_000.0) - System.Math.Exp(-10.0)) * 0.005;
        double target = ThermalModel.Equilibrium(
            new Vec2d(0, -700), new Vec2d(314_970 + 10_000, 0), density);

        double temperature = 400;
        double time = 0;
        const double step = 0.02;
        while (temperature < 700 && time < 60)
        {
            temperature = ThermalModel.Approach(temperature, target, 2.0, step);
            time += step;
        }

        Assert.True(temperature >= 700, $"no cruzo 700 °C: quedo en {temperature:0}");
        Assert.InRange(time, 3.4, 3.7);
    }

    [Fact]
    public void Temperatura_AcumulaLaAbsorcionYEnfriaConLaExponencial()
    {
        // La absorcion acumula, no converge con una exponencial de 4 s: un
        // segundo hacia 1000 °C con L = 2 m deja 1000·(1 - e^(-0,0295·1)) = 29 °C.
        // El modelo anterior dejaba 220 °C en el mismo segundo.
        double caliente = 0;
        for (int i = 0; i < 20; i++)
        {
            caliente = ThermalModel.Approach(caliente, 1000, 2.0, 0.05);
        }

        Assert.InRange(caliente, 28.0, 30.0);

        // Enfriar sigue siendo la exponencial de 30 s mas el 10 + 1 %/s del
        // original (fila 12, que este item no toca): un segundo desde 900 °C
        // deja 900·e^(-1/30) - 19 = 851,5 °C.
        double frio = ThermalModel.Approach(900, 0, 2.0, 1.0);

        Assert.Equal(851.5, frio, 1);
    }

    [Fact]
    public void MasSuperficieExpuesta_CalientaMasRapido()
    {
        // Dos cascos de la misma familia, distinta cara al aire: el tanque de
        // 2x4 expone 2 m de ancho y el de 4x8, 4 m. La superficie entra en la
        // tasa de absorcion (fila 11), no en la temperatura de equilibrio: el
        // ancho absorbe mas rapido y llega al mismo objetivo.
        var narrow = new Vessel("Angosta");
        narrow.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        var wide = new Vessel("Ancha");
        wide.AddPart(PartCatalog.Require("tank_4x8"), 0, 0);

        var flow = new Vec2d(0, -1);
        double narrowLength = ThermalModel.ExposedLength(narrow, flow);
        double wideLength = ThermalModel.ExposedLength(wide, flow);

        Assert.Equal(2.0, narrowLength, 6);
        Assert.Equal(4.0, wideLength, 6);
        Assert.True(
            ThermalModel.AbsorptionRate(wideLength) > ThermalModel.AbsorptionRate(narrowLength),
            $"ancha={ThermalModel.AbsorptionRate(wideLength):0.####} angosta={ThermalModel.AbsorptionRate(narrowLength):0.####}");

        // Diez segundos partiendo de cero hacia 1000 °C: la ancha va adelante.
        double angosta = 0;
        double ancha = 0;
        for (int i = 0; i < 500; i++)
        {
            angosta = ThermalModel.Approach(angosta, 1000, narrowLength, 0.02);
            ancha = ThermalModel.Approach(ancha, 1000, wideLength, 0.02);
        }

        Assert.True(ancha > angosta, $"ancha={ancha:0} angosta={angosta:0}");
    }

    [Fact]
    public void UnaPiezaTapadaNoAportaSuperficie()
    {
        // El tanque va adelante y la capsula detras: la capsula no ve el aire,
        // asi que solo cuenta la cara del tanque (2x4), 2 m de ancho.
        var vessel = new Vessel("Tapada");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);

        double deFrente = ThermalModel.ExposedLength(vessel, new Vec2d(0, -1));

        Assert.Equal(2.0, deFrente, 6);

        // De costado las dos piezas dan al aire y las dos aportan: 4 m de
        // tanque y 2 m de capsula.
        double deCostado = ThermalModel.ExposedLength(vessel, new Vec2d(-1, 0));

        Assert.Equal(6.0, deCostado, 6);
    }

    [Fact]
    public void LaPerdidaDeCalor_CreceConLaTemperatura()
    {
        const double dt = 0.01;

        double desdeTibio = 1000 - ThermalModel.Approach(1000, 0, 2.0, dt);
        double desdeCaliente = 2000 - ThermalModel.Approach(2000, 0, 2.0, dt);

        // La referencia suma 10 grados por segundo mas un 1 % de la temperatura
        // actual: a mas calor, la pieza pierde mas grados por segundo.
        Assert.True(desdeCaliente > desdeTibio, $"caliente={desdeCaliente:0.###} tibio={desdeTibio:0.###}");

        // Y ese termino aditivo esta presente en el paso, no solo el
        // enfriamiento exponencial por constante de tiempo.
        Assert.True(
            desdeTibio >= (10.0 + 0.01 * 1000.0) * dt,
            $"tibio={desdeTibio:0.###} minimo={(10.0 + 0.01 * 1000.0) * dt:0.###}");
        Assert.True(
            desdeCaliente >= (10.0 + 0.01 * 2000.0) * dt,
            $"caliente={desdeCaliente:0.###} minimo={(10.0 + 0.01 * 2000.0) * dt:0.###}");
    }

    [Fact]
    public void ReingresoSinEscudo_PierdeLaColaAntesDePerderse()
    {
        var sim = Reentry(ReentryVessel(withShield: false), new Vec2d(0, -1200), altitude: 20_000);

        // El danio es parcial: primero se va el tanque y la capsula sigue viva
        // un rato. Se busca ese instante en vez de mirar solo el final.
        bool sawPartialDamage = false;

        for (int i = 0; i < 2_000 && !sawPartialDamage; i++)
        {
            sim.AdvancePhysics(0.02);

            if (sim.Vessel.BurnedOffCount > 0 && sim.Mode != FlightMode.Destroyed)
            {
                sawPartialDamage = true;
            }
        }

        Assert.True(sawPartialDamage, "deberia existir un instante con la cola quemada y la nave viva");
    }

    [Fact]
    public void ReingresoSinEscudo_SinProteccionLaCapsulaTambienSeQuema()
    {
        var sim = Reentry(ReentryVessel(withShield: false), new Vec2d(0, -1200), altitude: 20_000);

        var result = sim.AdvancePhysics(40.0);

        // Sin escudo, la capsula queda expuesta y termina cediendo.
        Assert.True(result.Overheated, $"modo {sim.Mode}, pico {sim.PeakTemperature:0}");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
    }

    [Fact]
    public void ReingresoConEscudo_Sobrevive()
    {
        var sim = Reentry(ReentryVessel(withShield: true), new Vec2d(0, -1200), altitude: 20_000);

        var result = sim.AdvancePhysics(10.0);

        Assert.False(result.Overheated, $"el escudo deberia aguantar; pico={sim.PeakTemperature:0}");
        Assert.NotEqual(FlightMode.Destroyed, sim.Mode);
        Assert.True(sim.PeakTemperature > 200, "el escudo tiene que haberse calentado");
    }

    [Fact]
    public void AscensoRapido_NoSeConfundeConReingreso()
    {
        var sim = Reentry(ReentryVessel(withShield: false), new Vec2d(800, 0), altitude: 10_000);

        var result = sim.AdvancePhysics(10.0);

        Assert.False(result.Overheated, $"el ascenso no debe sobrecalentar; pico={sim.PeakTemperature:0}");
        Assert.True(sim.PeakTemperature < 700, $"pico={sim.PeakTemperature:0}");
    }

    [Fact]
    public void DescensoLento_NoCalientaLaNave()
    {
        var sim = Reentry(ReentryVessel(withShield: false), new Vec2d(0, -200), altitude: 10_000);

        var result = sim.AdvancePhysics(5.0);

        Assert.False(result.Overheated);
        Assert.Equal(0.0, sim.PeakTemperature, 6);
    }

    [Fact]
    public void Calor_SoloAfectaALaCaraFrontal()
    {
        var vessel = ReentryVessel(withShield: true);

        // Aire viniendo de abajo: el escudo (y entre 0 y 1) es el frente. La
        // absorcion acumula (fila 11): 30 s en un solo paso con 2 m de ancho y
        // dT = 1000 dejan 0,02·(1+log10 3)·30·1000 = 886 °C, no los 999 de la
        // exponencial de 4 s anterior.
        vessel.ApplyHeating(1000, new Vec2d(0, -1), ThermalModel.ExposedLength(vessel, new Vec2d(0, -1)), 30.0);

        var shield = vessel.Parts.First(p => p.Definition.Id == "heat_shield_2x1");
        var tank = vessel.Parts.First(p => p.Definition.Id == "tank_2x4");

        Assert.True(shield.Temperature > 800, $"escudo={shield.Temperature:0}");
        Assert.True(tank.Temperature < 50, $"tanque={tank.Temperature:0}");
    }

    [Fact]
    public void Calor_LaFranjaExpuesta_SaleDeLaSiluetaTapada()
    {
        // La banda de 0,5 m preguntaba "¿está cerca de la punta?" y no "¿el
        // aire le llega?". Con un morro de 1 m de ancho y un tanque de 2 m
        // detrás, el metro que asoma de costado recibe el aire aunque su cara
        // frontal quede 2 m atrás: la exposición tiene que salir de la silueta
        // que las piezas de adelante dejan libre, no de una constante.
        var vessel = new Vessel("Morro angosto");
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);

        var axis = new Vec2d(0, -1);
        vessel.ApplyHeating(1000, axis, ThermalModel.ExposedLength(vessel, axis), 30.0);

        var narrow = vessel.Parts.First(p => p.Definition.Id == "tank_1x2");
        var wide = vessel.Parts.First(p => p.Definition.Id == "tank_2x4");

        // El tanque angosto ocupa todo el frente: objetivo entero.
        Assert.True(narrow.Temperature > 800, $"angosto={narrow.Temperature:0}");

        // El ancho asoma 1 m de sus 2 m de franja: la mitad del equilibrio,
        // 0,02·(1+log10 3)·500·30 = 443 °C. Con la banda fija quedaba en 0.
        Assert.True(
            wide.Temperature > 400 && wide.Temperature < 480,
            $"ancho={wide.Temperature:0}");
    }

    [Fact]
    public void Calor_UnaPiezaFueraDeTolerancia_InvalidaLaNave()
    {
        // Ajustado el 30/11/2026 (ítem 393): el umbral lleva el margen del
        // original, tolerancia·1,03 (analisis/AERO-TERMICA.md, fila 15),
        // así que "tolerancia + 1" ya no se desprende. La prueba sigue
        // midiendo lo mismo —una pieza pasada de banda invalida la nave— con
        // la temperatura del otro lado del umbral.
        var vessel = ReentryVessel(withShield: false);
        var tank = vessel.Parts.First(p => p.Definition.Id == "tank_2x4");

        Assert.Null(vessel.OverheatedPart());

        tank.Temperature = tank.Definition.HeatTolerance * 1.03 + 1;

        Assert.Same(tank, vessel.OverheatedPart());
    }

    [Fact]
    public void Calor_ElDesprendimiento_AguantaUn3PorCientoSobreLaTolerancia()
    {
        // analisis/AERO-TERMICA.md, fila 15: la referencia desprende la
        // pieza con T > tolerancia·1,03 (gestor termico::ApplyHeat, 
        // ), no con T > tolerancia. Para el tanque 2x4 la
        // tolerancia es 400 °C, así que la banda son 12 grados: 402 y 412
        // siguen unidas, 412,00000000000006 —el valor representable
        // siguiente— ya se desprende.
        var vessel = ReentryVessel(withShield: false);
        var tank = vessel.Parts.First(p => p.Definition.Id == "tank_2x4");
        double tolerance = tank.Definition.HeatTolerance;

        Assert.Equal(400.0, tolerance, 9);

        // Por encima de la tolerancia nominal y dentro de la banda: unida.
        tank.Temperature = tolerance * 1.02;
        Assert.Null(vessel.OverheatedPart());

        // Exactamente el 3 %: la referencia compara con "mayor que", así que
        // el borde todavía aguanta.
        tank.Temperature = tolerance * 1.03;
        Assert.Null(vessel.OverheatedPart());

        // El valor representable siguiente ya la desprende.
        tank.Temperature = System.Math.BitIncrement(tolerance * 1.03);
        Assert.Same(tank, vessel.OverheatedPart());
    }

    [Fact]
    public void EnElVacio_LaPerdidaPorSegundoEsLaDelOriginal()
    {
        // analisis/AERO-TERMICA.md, filas 12 y 13: la disipación del
        // original corre en todos los cuadros, con aire o sin él
        // (modulo aerodynamic::FixedUpdate,   y 370-382 llaman a
        // DissipateHeat fuera del "if" de atmósfera), y pierde
        // Δt·(10 + 0,01·T) ( , 12 , 86-92). A 800 °C
        // eso son 10 + 0,01·800 = 18 °C/s. La exponencial de 150 s que había
        // antes perdía 800·(1 − e^(−1/150)) = 5,31 °C/s, 3,4 veces menos.
        Assert.Equal(18.0, 800.0 - ThermalModel.CoolInVacuum(800.0, 1.0), 6);

        // La pérdida es lineal en el paso, no exponencial: diez segundos
        // quitan exactamente diez veces lo que quita uno.
        Assert.Equal(180.0, 800.0 - ThermalModel.CoolInVacuum(800.0, 10.0), 6);

        // Un paso más largo que el tiempo que tarda en llegar al ambiente la
        // deja en cero, nunca por debajo: la referencia saca la pieza de la
        // lista al cruzar el cero ( el valor -Infinity).
        Assert.Equal(0.0, ThermalModel.CoolInVacuum(800.0, 600.0), 9);
    }

    [Fact]
    public void EnElVacio_UnaPiezaCalienteSeEnfria()
    {
        // Una pieza que salió caliente del reingreso no puede quedar caliente
        // para siempre: la referencia la disipa también en el vacío, con el
        // mismo 10 + 1 %/s del aire (fila 13). Se la deja a 900 °C en órbita y
        // se la sigue diez minutos, congelando la posición para que la caída
        // libre no la devuelva a la atmósfera.
        var vessel = ReentryVessel(withShield: true);
        var shield = vessel.Parts.First(p => p.Definition.Id == "heat_shield_2x1");
        shield.Temperature = 900;

        var sim = Reentry(vessel, Vec2d.Zero, altitude: 60_000);
        var start = sim.RigidBody.Position;
        double previous = shield.Temperature;

        for (int i = 0; i < 60; i++)
        {
            sim.AdvancePhysics(10.0);

            // Baja siempre: sin oscilaciones alrededor de ningún valor. La ley
            // de la referencia llega al ambiente en 100·ln(1,9) = 64,2 s desde
            // 900 °C, así que la comparación es no creciente: a partir de ahí
            // la pieza se queda en cero en vez de seguir bajando.
            Assert.True(
                shield.Temperature <= previous,
                $"paso {i}: {shield.Temperature:0.##} subió desde {previous:0.##}");
            Assert.True(
                shield.Temperature >= 0,
                $"paso {i}: {shield.Temperature:0.##} cruzó el ambiente");
            previous = shield.Temperature;

            // El tramo entero tiene que seguir en el vacío.
            Assert.Equal(0.0, sim.AirDensity, 12);

            sim.RigidBody.Position = start;
            sim.RigidBody.Velocity = Vec2d.Zero;
        }

        // Y converge al ambiente: diez minutos de la ley de la referencia vacían
        // la pieza entera. (La exponencial de 150 s que había antes dejaba
        // 16,48 °C; ver analisis/AERO-TERMICA.md, fila 13.)
        Assert.Equal(0.0, shield.Temperature, 9);

        // El vacío no puede enfriar más rápido de lo que el aire calienta ni
        // más rápido que la atmósfera: si lo hiciera, el escudo térmico
        // dejaría de tener sentido en un reingreso. Las dos tasas se miden a
        // 800 °C, la temperatura del informe.
        double enVacio = 800.0 - ThermalModel.CoolInVacuum(800.0, 1.0);
        double enAire = 800.0 - ThermalModel.Approach(800.0, 0.0, 2.0, 1.0);
        double calentando = ThermalModel.AbsorptionRate(2.0) * 1000.0;

        Assert.True(enVacio <= enAire, $"vacío={enVacio:0.##} aire={enAire:0.##}");
        Assert.True(enVacio < calentando, $"vacío={enVacio:0.##} calentando={calentando:0.##}");
    }

    [Fact]
    public void EnElVacio_LaPerdidaAcumuladaSigueLaLeyDelOriginal()
    {
        // Ajustado el 30/11/2026 (ítem 393): la exponencial de 150 s se
        // reemplazó por la ley de la referencia, Δt·(10 + 0,01·T) (fila 12),
        // aplicada también en el vacío (fila 13). Que es una recta en T y no
        // una constante de tiempo lo fija
        // EnElVacio_LaPerdidaPorSegundoEsLaDelOriginal; acá se mide la corrida
        // real: desde 900 °C, la solución T(t) = 1900·e^(-0,01·t) − 1000 vale
        // 1900·e^(-0,6) − 1000 = 42,57 °C a los 60 s y toca el ambiente en
        // 100·ln(1,9) = 64,2 s. Con la exponencial de 150 s, a los 60 s la
        // pieza todavía estaría en 603 °C: la prueba discrimina la ley, no la
        // constante.
        var vessel = ReentryVessel(withShield: true);
        var shield = vessel.Parts.First(p => p.Definition.Id == "heat_shield_2x1");
        shield.Temperature = 900;

        var sim = Reentry(vessel, Vec2d.Zero, altitude: 60_000);
        var start = sim.RigidBody.Position;

        for (int i = 0; i < 6; i++)
        {
            sim.AdvancePhysics(10.0);

            // Congelada la posición, el tramo entero sigue en el vacío y el
            // único mecanismo que toca la temperatura es la disipación.
            sim.RigidBody.Position = start;
            sim.RigidBody.Velocity = Vec2d.Zero;
        }

        Assert.Equal(0.0, sim.AirDensity, 12);

        // El integrador avanza en pasos de 0,05 s (MaxPhysicsStep), no en
        // tiempo continuo: la solución exacta da 42,74 °C y el paso discreto
        // 42,59. La tolerancia de medio grado cubre esa diferencia.
        Assert.Equal(1900.0 * System.Math.Exp(-0.6) - 1000.0, shield.Temperature, 0);

        sim.AdvancePhysics(10.0);

        Assert.Equal(0.0, shield.Temperature, 9);
    }

    [Fact]
    public void EnElVacio_UnaPiezaFriaNoSeCalienta()
    {
        // Regresión: el enfriamiento del vacío no puede calentar nada. Con la
        // nave fría, cualquier paso deja todas las piezas en cero.
        var vessel = ReentryVessel(withShield: true);
        var sim = Reentry(vessel, Vec2d.Zero, altitude: 60_000);
        var start = sim.RigidBody.Position;

        for (int i = 0; i < 40; i++)
        {
            sim.AdvancePhysics(10.0);

            foreach (var part in sim.Vessel.Parts)
            {
                Assert.Equal(0.0, part.Temperature, 9);
            }

            sim.RigidBody.Position = start;
            sim.RigidBody.Velocity = Vec2d.Zero;
        }

        Assert.Equal(0.0, sim.PeakTemperature, 9);
    }

    [Fact]
    public void EnLaAtmosfera_ElEnfriamientoNoSeCuentaDosVeces()
    {
        // Con aire el modelo de calor ya enfría, con su constante de 30 s y su
        // término disipativo. Aire a 200 m/s (por debajo del mínimo de
        // calentamiento) deja el equilibrio en cero: la pieza solo pierde
        // calor, y tiene que perderlo exactamente como dicta Approach. El
        // ancho expuesto no interviene: por debajo del equilibrio la rama es
        // la del enfriamiento.
        var vessel = ReentryVessel(withShield: true);
        var shield = vessel.Parts.First(p => p.Definition.Id == "heat_shield_2x1");
        shield.Temperature = 900;

        var sim = Reentry(vessel, new Vec2d(0, -200), altitude: 5_000);

        Assert.True(sim.AirDensity > 0, "la prueba necesita densidad");

        sim.AdvancePhysics(0.05);

        double esperado = ThermalModel.Approach(900, 0, 2.0, 0.05);
        Assert.Equal(esperado, shield.Temperature, 9);

        // Y no es el resultado de enfriar dos veces con el mismo paso.
        double duplicado = ThermalModel.Approach(esperado, 0, 2.0, 0.05);
        Assert.True(
            shield.Temperature > duplicado,
            $"se enfrió dos veces: {shield.Temperature:0.####} contra {duplicado:0.####}");
    }

    [Fact]
    public void ToleranciasTermicas_AnclanLosNivelesDelVolcado()
    {
        //
        // 0/1/2 y vale 400 / 1000 / 6000 °C; sin HeatModule la pieza hereda
        // Part.HeatTolerance, el nivel bajo de 400 °C. La prueba anterior usa
        // tolerancia + 1, así que verifica la comparación pero no el dato: si el
        // catálogo cambiara los niveles, seguiría verde. Esta los ancla.

        // Nivel por defecto: las estructuras no montan HeatModule y el referencia
        // las marca «400 (defecto)» (filas 714 y 719, Structural_Part_Name).
        Assert.Equal(400.0, PartCatalog.Require("strut_1x1").HeatTolerance, 9);

        // El nivel bajo vive en la definición, no en una excepción del catálogo:
        // una pieza sin el campo declarado también devuelve 400 °C.
        var sinModulo = new PartDefinition
        {
            Id = "sin_heat_module",
            DisplayName = "Sin módulo térmico",
        };
        Assert.Equal(400.0, sinModulo.HeatTolerance, 9);

        // Nivel medio: la cápsula declara 1000 °C en el cuerpo (fila 712,
        // Capsule_Name, «1000 [Body]»).
        Assert.Equal(1000.0, PartCatalog.Require("capsule_small").HeatTolerance, 9);

        // Nivel alto: el escudo térmico declara 6000 °C (filas 716 y 721,
        // Heat_Shield_Name, «6000 [Shield]» / «6000 [Front]»).
        Assert.Equal(6000.0, PartCatalog.Require("heat_shield_2x1").HeatTolerance, 9);
    }

    [Fact]
    public void LaTierra_UsaElRadioYLaGravedadDelJuego()
    {
        // Datos publicados por la obra de referencia en la plantilla de planetas
        // ("Custom Solar Systems/Example/Planet Data"), documentados en
        // World/DefaultSolarSystem.cs: Tierra 314970.0 m y 9.8 m/s².
        // Esos numeros son la unica fuente externa disponible: el juego no
        // declara masa para ningun cuerpo (ver
        // "Ningun cuerpo declara mass"), asi que no hay un mu del juego con el
        // que comparar.
        const double publishedRadius = 314_970.0;
        const double publishedGravity = 9.8;

        var earth = World.Require("Earth");

        Assert.Equal(publishedRadius, earth.Radius, 6);
        Assert.Equal(publishedGravity, earth.SurfaceGravity, 6);
    }

    /// <summary>
    /// El mu del simulador, que no viene del juego, se deriva como g·r². Esta
    /// prueba no compara contra el juego: comprueba la relacion interna que si
    /// se puede verificar, que la masa usada al integrar devuelva la gravedad de
    /// superficie publicada a la distancia del radio del cuerpo. Si cambia la
    /// formula de la masa o alguno de los dos datos, se cae.
    /// </summary>
    [Fact]
    public void LaMasaDelCuerpo_DevuelveLaGravedadDeSuperficieAlRadioDelCuerpo()
    {
        const double publishedRadius = 314_970.0;
        const double publishedGravity = 9.8;

        var earth = World.Require("Earth");

        Assert.Equal(publishedGravity, earth.GravityAtRadius(publishedRadius), 6);
        Assert.Equal(publishedGravity * publishedRadius * publishedRadius, earth.Mass, 0);
    }
}
