using Ors.Core.Numerics;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la nave ensamblada: masa, centro de masa, inercia, etapas,
/// empuje, consumo de combustible y delta-v. Si esto esta mal, el vuelo entero
/// esta mal aunque las formulas de orbita sean correctas.
/// </summary>
public class VesselTests
{
    [Fact]
    public void MasaTotal_SumaSecasYCombustible()
    {
        var vessel = TestVessels.SingleStage();

        // Hawk 3,5 t + tanque 2×4 seco 2,0 t + cápsula 4,0 t.
        Assert.Equal(9.50, vessel.DryMass, 6);
        Assert.Equal(18.00, vessel.FuelMass, 6);
        Assert.Equal(27.50, vessel.TotalMass, 6);
    }

    [Fact]
    public void CentroDeMasa_EsElPromedioPonderadoPorMasa()
    {
        var vessel = TestVessels.SingleStage();

        // Hawk en y=1 (3,5 t), tanque en y=4 (20,0 t), capsula en y=7 (4,0 t).
        // En X todas las piezas estan centradas en 1 porque miden 2 de ancho.
        double expected = (3.5 * 1.0 + 20.0 * 4.0 + 4.0 * 7.0) / 27.5;

        Assert.Equal(expected, vessel.CenterOfMass.Y, 6);
        Assert.Equal(1.0, vessel.CenterOfMass.X, 6);
    }

    [Fact]
    public void Inercia_EsPositivaYAumentaConLaDistancia()
    {
        var compacta = new Vessel("Compacta");
        compacta.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        compacta.AddPart(PartCatalog.Require("tank_2x4"), 0, 4);

        var alargada = new Vessel("Alargada");
        alargada.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        alargada.AddPart(PartCatalog.Require("tank_2x4"), 0, 12);

        Assert.True(compacta.Inertia > 0);
        Assert.True(alargada.Inertia > compacta.Inertia);
    }

    /// <summary>
    /// La inercia, con el valor escrito a mano.
    ///
    /// La prueba de arriba sólo pide que sea positiva y que crezca con la
    /// distancia: dividir el momento propio por 6, o cambiar <c>w²</c> por
    /// <c>w³</c>, la deja verde. Acá el número sale de la cuenta, no de leer
    /// <see cref="Vessel.Inertia"/>.
    ///
    /// El código (Vessel.cs:502) usa el momento polar de una placa
    /// rectangular, <c>m * (ancho² + alto²) / 12</c>, más el teorema de ejes
    /// paralelos. Es la fórmula clásica del libro para giro en el plano, no
    /// otra cosa.
    ///
    /// Caso A, una sola pieza: tanque 2×4 cargado, 20 t (2 t secas + 18 t de
    /// combustible), 2 m por 4 m. Con una sola pieza el centro de la placa es
    /// el centro de masa de la nave, así que no hay brazo de palanca:
    ///
    ///     20 * (2² + 4²) / 12 = 20 * 20 / 12 = 33,3333 t·m²
    ///
    /// Caso B, dos tanques iguales a 4 m uno del otro: el centro de masa queda
    /// a 4 m de la base y cada placa está a 2 m de él:
    ///
    ///     2 * (33,3333 + 20 * 2²) = 2 * 113,3333 = 226,6667 t·m²
    /// </summary>
    [Fact]
    public void Inercia_DePlacasConocidasDaElMomentoEscritoAMano()
    {
        var placa = new Vessel("Placa");
        placa.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        Assert.Equal(33.3333333333, placa.Inertia, 6);

        var par = new Vessel("Par");
        par.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        par.AddPart(PartCatalog.Require("tank_2x4"), 0, 4);

        Assert.Equal(226.6666666667, par.Inertia, 6);
    }

    /// <summary>
    /// Una nave de 2 m de diametro expone 1 m^2, igual que antes del item 401.
    ///
    /// La cifra no cambia, el motivo si. Antes salia de <c>0,25·2^2</c>, un cuarto
    /// del cuadrado del ancho maximo, que a 2 m coincide con la referencia por
    /// casualidad. Ahora sale de <c>0,5·2</c>: el ancho proyectado de la silueta
    /// expuesta por el coeficiente de forma del cono de 45 grados
    /// (analisis/AERO-TERMICA.md, fila 4; regla en
    /// <see cref="FrontalAreaTests"/>). La prueba queda como preservacion: la nave
    /// de referencia no puede mover su arrastre al cambiar la formula.
    /// </summary>
    [Fact]
    public void AreaFrontal_DeLaNaveDeDosMetros_NoCambia()
    {
        var vessel = TestVessels.SingleStage();

        // Las tres piezas miden 2 m de ancho y estan apiladas: solo la de
        // adelante aporta, 2 m de silueta por 0,5.
        Assert.Equal(1.0, vessel.DragArea, 6);
    }

    [Fact]
    public void Etapas_SeSeparanEnElSeparador()
    {
        var vessel = TestVessels.TwoStage();

        Assert.Equal(2, vessel.Stages.Count);
        Assert.Equal(4, vessel.Stages[0].Parts.Count);
        Assert.Equal(3, vessel.Stages[1].Parts.Count);
        Assert.Equal(0, vessel.ActiveStageIndex);
    }

    /// <summary>
    /// El bietapa de las pruebas conserva su layout y sus masas aunque ahora se
    /// arme en el núcleo, en el mismo origen que la nave de la partida rápida.
    ///
    /// Es la prueba de preservación del cambio de origen (TODO.md, ítem 255):
    /// las suites que vuelan <see cref="TestVessels.TwoStage"/> fijan números
    /// contra 68,40 t cargadas (el separador subió de 0,18 a 0,40 t con el ítem
    /// 398), así que el origen del núcleo tiene que devolver exactamente siete
    /// piezas, sin el puerto de atraque y con los motores encendidos.
    /// </summary>
    [Fact]
    public void BietapaDePruebas_ConservaElLayoutYLasMasas()
    {
        var vessel = TestVessels.TwoStage();

        Assert.Equal("Bietapa", vessel.Name);
        Assert.Equal(
            new[]
            {
                "engine_hawk", "tank_2x4", "tank_2x4", "decoupler_2x1",
                "engine_kolibri", "tank_2x4", "capsule_small",
            },
            vessel.Parts.Select(part => part.Definition.Id));
        Assert.Equal(14.40, vessel.DryMass, 6);
        Assert.Equal(68.40, vessel.TotalMass, 6);
        Assert.Equal(2, vessel.Stages.Count);
        // SetEngines solo toca la etapa activa: el Hawk queda encendido y el
        // Kolibri espera la separacion. Es el estado con el que las suites ya
        // vuelan esta nave, y el origen del nucleo lo tiene que conservar.
        Assert.True(vessel.Stages[0].Parts.Single(part => part.IsEngine).EngineOn);
        Assert.False(vessel.Stages[1].Parts.Single(part => part.IsEngine).EngineOn);
        Assert.DoesNotContain(
            vessel.Parts,
            part => part.Definition.Category == PartCategory.Docking);
    }

    [Fact]
    public void DeltaV_SigueLaEcuacionDelCohete()
    {
        var vessel = TestVessels.SingleStage();
        double expected = 240.0 * MathUtil.G0 * System.Math.Log(27.5 / 9.5);

        Assert.Equal(240.0, vessel.EffectiveIsp, 6);
        Assert.Equal(expected, vessel.DeltaV, 3);
        // El cohete tiene que poder superar la velocidad orbital del juego
        // (unos 1531 m/s a 100 km) y aun asi le sobra margen para las perdidas.
        Assert.True(vessel.DeltaV > 1700, $"delta-v insuficiente: {vessel.DeltaV:0} m/s");
    }

    /// <summary>
    /// El delta-v de la nave de referencia, con el número escrito a mano.
    ///
    /// La prueba de arriba arma su expectativa con <see cref="MathUtil.G0"/> y
    /// <see cref="Vessel.EffectiveIsp"/>, que son exactamente las dos piezas que
    /// multiplica <see cref="Vessel.DeltaV"/>: cambiar la gravedad estándar mueve
    /// la expectativa y el resultado a la vez y la igualdad se sostiene. Acá la
    /// cuenta queda cerrada con los valores de la nave, sin leer ninguna
    /// constante del núcleo: 240 s de ISP por 9,8 m/s² de gravedad estándar por
    /// el logaritmo del cociente de masas 27,5 / 9,5:
    ///
    ///     240 * 9,8 = 2352        ln(27,5 / 9,5) = 1,062894206
    ///     2352 * 1,062894206 = 2499,927 m/s
    ///
    /// Subir `G0` a 9,80665 da 2501,624 m/s, así que esta prueba se pone en rojo.
    /// </summary>
    [Fact]
    public void DeltaV_ConLaGravedadEstandarDaUnNumeroFijo()
    {
        var vessel = TestVessels.SingleStage();

        Assert.Equal(2499.9271726673, vessel.DeltaV, 4);
    }

    [Fact]
    public void RelacionEmpujePeso_UsaToneladasFuerza()
    {
        var vessel = TestVessels.SingleStage();

        // 120 t de empuje sobre 27,5 t de masa en gravedad 9.8 => 4.364.
        Assert.Equal(120.0 / 27.5, vessel.ThrustToWeight(9.8), 6);
    }

    [Fact]
    public void ConsumoDeCombustible_BajaLaMasaAlRitmoDelFlujoMasico()
    {
        var vessel = TestVessels.SingleStage();
        double flow = vessel.MassFlow;

        Assert.Equal(120.0 / 240.0, flow, 9);

        double consumed = vessel.ConsumeFuel(1.0, 1.0);

        Assert.Equal(flow, consumed, 9);
        Assert.Equal(18.00 - flow, vessel.FuelMass, 9);
        Assert.Equal(27.50 - flow, vessel.TotalMass, 9);
    }

    [Fact]
    public void SinCombustible_LosMotoresNoEmpujan()
    {
        var vessel = TestVessels.SingleStage();
        foreach (var part in vessel.Parts.Where(p => p.Fuel > 0))
        {
            part.Fuel = 0;
        }

        Assert.False(vessel.HasFuelInActiveStage);
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);

        var body = new Ors.Core.Physics.RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(body, 1.0);
        Assert.Equal(0.0, body.AccumulatedForce.Magnitude, 9);
    }

    [Fact]
    public void Empuje_ApuntaEnElEjeLocalDeLaNave()
    {
        var vessel = TestVessels.SingleStage();
        var body = new Ors.Core.Physics.RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
            Angle = 0,
        };

        vessel.ApplyThrust(body, 1.0);

        // Con angulo 0 el empuje va hacia +Y y vale 120 t * 9.8 = 1176 kN.
        Assert.Equal(0.0, body.AccumulatedForce.X, 6);
        Assert.Equal(120.0 * MathUtil.G0, body.AccumulatedForce.Y, 6);
    }

    [Fact]
    public void SepararEtapa_DescartaLasPiezasYEnciendeLaSiguiente()
    {
        var vessel = TestVessels.TwoStage();
        double massBefore = vessel.TotalMass;

        var jettisoned = vessel.AdvanceStage();

        Assert.Equal(4, jettisoned.Count);
        Assert.Equal(1, vessel.ActiveStageIndex);
        Assert.True(vessel.TotalMass < massBefore);

        // El Kolibri de la etapa superior queda encendido automaticamente.
        var kolibri = vessel.Parts.First(p => p.Definition.Id == "engine_kolibri");
        Assert.True(kolibri.EngineOn);
        Assert.True(vessel.HasFuelInActiveStage);
        Assert.Equal(15.0, vessel.ActiveThrust, 6);
    }

    [Fact]
    public void NaveEsVuelable_ConMotorYTanque()
    {
        Assert.True(TestVessels.SingleStage().IsFlyable);

        var vacia = new Vessel("Vacia");
        vacia.AddPart(PartCatalog.Require("strut_1x1"), 0, 0);
        Assert.False(vacia.IsFlyable);
    }

    /// <summary>
    /// El motor liquido sin liquido alcanzable se informa aparte de si la nave
    /// vuela: con un booster cargado la nave despega y, aun asi, el motor
    /// liquido quedo seco. <see cref="Vessel.HasDryLiquidEngine"/> responde esa
    /// pregunta, que <see cref="Vessel.IsFlyable"/> no puede responder.
    /// </summary>
    [Fact]
    public void MotorLiquidoSinCombustibleAlcanzable_SeInformaSeco()
    {
        var seco = new Vessel("Liquido con grano ajeno");
        seco.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
        seco.AddPart(PartCatalog.Require("booster_solid_1x2"), 0, 1);

        // El motor liquido no tiene nada que bombear, aunque la nave vuele.
        Assert.True(seco.HasDryLiquidEngine);
        Assert.True(seco.IsFlyable);

        // Con un tanque alcanzable el motor liquido deja de estar seco.
        Assert.False(TestVessels.SingleStage().HasDryLiquidEngine);

        // Un cohete de solo booster no tiene motor liquido que quedar seco.
        var soloBooster = new Vessel("Solo booster");
        soloBooster.AddPart(PartCatalog.Require("booster_solid_1x2"), 0, 0);
        Assert.False(soloBooster.HasDryLiquidEngine);
    }

    /// <summary>
    /// Un motor liquido alimentado solo por un booster no aporta nada al vuelo,
    /// pero la nave despega igual: el booster quema su propia carga y empuja.
    ///
    /// Es el caso del item 267, con el dato que decide: el liquido no toma masa
    /// (<see cref="Vessel.MassFlow"/> queda en cero) y el empuje es exactamente
    /// el del booster, no el del booster mas los 15 tf del Kolibri. Por eso
    /// <see cref="Vessel.IsFlyable"/> no miente sobre la nave: la nave vuela.
    /// Lo que falta es avisar en el editor que el motor liquido no tiene
    /// combustible, y eso no lo puede decir ninguna de las dos consultas.
    /// </summary>
    [Fact]
    public void MotorLiquidoConSoloBooster_LaNaveVuelaConElBooster()
    {
        var vessel = new Vessel("Liquido con grano ajeno");
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, 0);
        var booster = vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 0, 1);
        double empujeBooster = booster.Definition.Thrust;

        // El grano esta cargado y no se puede bombear a un motor liquido.
        Assert.True(booster.Fuel > 0);
        Assert.False(vessel.HasReachableFuel);

        vessel.SetEngines(true);

        // El liquido no toma masa ni aporta empuje: el unico motor que trabaja
        // es el booster.
        Assert.Equal(0.0, vessel.MassFlow, 9);
        Assert.Equal(empujeBooster, vessel.CurrentThrust(1.0), 9);

        var body = new Ors.Core.Physics.RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(body, 1.0);
        Assert.Equal(empujeBooster * MathUtil.G0, body.AccumulatedForce.Magnitude, 6);

        // Con 60 tf sobre 10,5 t el cohete despega, asi que el aviso de
        // lanzamiento tiene que seguir diciendo que vuela.
        Assert.True(vessel.IsFlyable);
        Assert.True(vessel.HasFuel);
    }

    [Fact]
    public void Catalogo_NoTieneIdentificadoresDuplicados()
    {
        var ids = PartCatalog.All.Select(p => p.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(PartCatalog.All, p => Assert.False(string.IsNullOrWhiteSpace(p.DisplayName)));
    }

    [Fact]
    public void Catalogo_BuscaSinDistinguirMayusculas()
    {
        Assert.NotNull(PartCatalog.Find("ENGINE_HAWK"));
        Assert.Null(PartCatalog.Find("no_existe"));
        Assert.Throws<KeyNotFoundException>(() => PartCatalog.Require("no_existe"));
    }

    [Fact]
    public void Catalogo_TodoMotorTieneIspYEmpuje()
    {
        foreach (var engine in PartCatalog.ByCategory(PartCategory.Engine))
        {
            Assert.True(engine.Thrust > 0, engine.Id);
            Assert.True(engine.Isp > 0, engine.Id);
            Assert.True(engine.MaxMassFlow > 0, engine.Id);
        }
    }
}
