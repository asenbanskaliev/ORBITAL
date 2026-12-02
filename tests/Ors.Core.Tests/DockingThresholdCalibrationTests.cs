using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// D-13: calibración de los tres umbrales de atraque de
/// <see cref="DockingRules"/> contra un oráculo que no es el propio umbral.
///
/// Cada prueba mide el umbral publicado con una cuenta independiente y decide
/// si cae dentro de la banda que el oráculo permite. El valor publicado se
/// escribe como literal en la prueba (2 m, 2 m/s, 10°): si alguien lo cambia en
/// el código, la aserción de comportamiento lo delata; si alguien lo cambia acá
/// para que pase, la cuenta impresa del mensaje lo delata.
///
/// <list type="bullet">
/// <item><b>Distancia</b>: geometría del catálogo. La rejilla mide 1 m por celda
/// (<see cref="PartInstance.LocalCenter"/> suma <c>Width</c> y <c>Height</c>
/// como metros), el único puerto del catálogo es 1×1 y
/// <see cref="VesselCollision"/> impide que dos cajas se solapen, así que dos
/// puertos no pueden quedar a menos de <c>1,0 m</c> (las caras tocándose). Una
/// celda vacía entre las caras es un hueco visible, no un acople: el techo es
/// <c>2,0 m</c>.</item>
/// <item><b>Velocidad relativa</b>: dinámica del paso. El salto de velocidad de
/// un paso de física a empuje pleno con el motor más débil del catálogo sobre
/// la nave más liviana que puede atracar y empujar es el piso de control; la
/// tolerancia de impacto de la pieza más frágil de esa nave es el techo, porque
/// por encima de ella el catálogo llama choque a lo que la regla llamaría
/// atraque.</item>
/// <item><b>Ángulo</b>: geometría del puerto. Si los ejes están a <c>θ</c> y los
/// puertos a la máxima distancia que la regla acepta, el eje de uno se desplaza
/// lateralmente <c>d·sin θ</c>; cuando ese desplazamiento supera el semiancho de
/// la cara del puerto, el eje pasa al lado y los puertos no encajan.</item>
/// </list>
///
/// Las tres pruebas hacen, además, dos comprobaciones de comportamiento sobre
/// <see cref="DockingRules.CanDock"/>: el borde congelado al ±1 % del valor
/// publicado (<c>PropertyLimitsTests.cs:57-60</c>) y los extremos geométricos de
/// la banda. Son las que atan la calibración al código de producción.
/// </summary>
public class DockingThresholdCalibrationTests
{
    /// <summary>Distancia publicada por la especificación, en metros.</summary>
    private const double DistanciaPublicada = 2.0;

    /// <summary>Velocidad relativa publicada por la especificación, en m/s.</summary>
    private const double VelocidadPublicada = 2.0;

    /// <summary>Error angular publicado por la especificación, en grados.</summary>
    private const double AnguloPublicadoGrados = 10.0;

    /// <summary>
    /// Margen del borde: 1 % del valor publicado, 0,5 % a cada lado. Es el mismo
    /// de <c>PropertyLimitsTests.cs:57-60</c> y el que la tarjeta C-13 publica.
    /// </summary>
    private const double MargenDelBorde = 0.01;

    /// <summary>
    /// Autoridad de giro por defecto del simulador, en rad/s²
    /// (<c>FlightSimulator.cs:209</c>). Con <c>torque = eje·autoridad·inercia</c>
    /// (<c>Vessel.cs:784</c>) la aceleración angular de un paso a tope es esta.
    /// </summary>
    private const double AutoridadDeGiro = 2.5;

    /// <summary>
    /// Distancia: la banda sale de la rejilla del catálogo y del contacto entre
    /// cajas, no de <see cref="DockingRules.MaxDistance"/>.
    /// </summary>
    [Fact]
    public void DistanciaDeAtraque_CalibradaContraLaGeometriaDelPuerto()
    {
        PartDefinition puerto = PartCatalog.Require("docking_port_1x1");

        // La celda mide 1 m: LocalCenter = Grid + (Width/2, Height/2) con esos
        // literales en metros (PartInstance.cs:136-149).
        double ancho = puerto.Width;
        double medioAncho = ancho / 2.0;

        // Dos cajas de 1×1 con las caras tocándose dejan sus centros a un ancho.
        double contacto = medioAncho + medioAncho;

        // Una celda vacía entre las dos caras: el hueco ya se ve, no es un
        // acople. Dos celdas de hueco (o más) quedan fuera de toda duda.
        double techo = contacto + ancho;

        string cuenta =
            $"cuenta: medio ancho {medioAncho} m; contacto {contacto} m; " +
            $"techo = contacto + una celda {ancho} m = {techo} m; publicado {DistanciaPublicada} m";

        Assert.True(contacto < techo, cuenta);
        Assert.True(
            DistanciaPublicada >= contacto,
            $"la distancia publicada queda por debajo del contacto entre puertos. {cuenta}");
        Assert.True(
            DistanciaPublicada <= techo,
            $"la distancia publicada deja más de una celda de hueco visible. {cuenta}");
        Assert.InRange(DockingRules.MaxDistance, contacto, techo);

        // Borde congelado: 1,99 pasa, 2,01 no, con velocidad y ángulo holgados.
        double dentro = DistanciaPublicada * (1.0 - MargenDelBorde);
        double fuera = DistanciaPublicada * (1.0 + MargenDelBorde);

        DockingCheck acerca = MedirYAtracar(dentro, 0.0, System.Math.PI, out bool puedeCerca, out string motivoCerca);
        Assert.Equal(dentro, acerca.Distance, 12);
        Assert.True(acerca.SpeedOk && acerca.AngleOk, $"las otras dos condiciones tienen que estar holgadas. {cuenta}");
        Assert.True(puedeCerca, $"a {dentro} m, dentro del umbral publicado, tiene que atracar: {motivoCerca}");
        Assert.Equal(string.Empty, motivoCerca);

        DockingCheck lejos = MedirYAtracar(fuera, 0.0, System.Math.PI, out bool puedeLejos, out string motivoLejos);
        Assert.False(lejos.DistanceOk, $"a {fuera} m la distancia ya excede el umbral publicado. {cuenta}");
        Assert.False(puedeLejos, $"a {fuera} m no se atraca");
        Assert.Contains("puertos a", motivoLejos);

        // Extremos de la banda geométrica, atados al código y no al literal.
        MedirYAtracar(contacto, 0.0, System.Math.PI, out bool puedeContacto, out string motivoContacto);
        Assert.True(
            puedeContacto,
            $"con las caras de los puertos tocándose ({contacto} m) el acople tiene que ser posible: {motivoContacto}. {cuenta}");

        double demasiadoLejos = techo + ancho;
        MedirYAtracar(demasiadoLejos, 0.0, System.Math.PI, out bool puedeDemasiadoLejos, out _);
        Assert.False(
            puedeDemasiadoLejos,
            $"a {demasiadoLejos} m hay dos celdas de hueco y no es un acople. {cuenta}");
    }

    /// <summary>
    /// Velocidad relativa: la banda sale del paso de física y del motor más
    /// débil del catálogo, no de <see cref="DockingRules.MaxRelativeSpeed"/>.
    /// </summary>
    [Fact]
    public void VelocidadDeAtraque_CalibradaContraElEmpujeMinimoYElPasoDeFisica()
    {
        PartDefinition sonda = PartCatalog.Require("probe_core");
        PartDefinition motor = PartCatalog.Require("engine_kolibri");
        PartDefinition tanque = PartCatalog.Require("tank_1x2");
        PartDefinition puerto = PartCatalog.Require("docking_port_1x1");
        PartDefinition rcs = PartCatalog.Require("rcs_thruster");

        // La nave más liviana que puede atracar (mando + motor + tanque + puerto)
        // y maniobrar con RCS. Su masa seca es el peor caso de aceleración.
        double masaSeca = sonda.DryMass + motor.DryMass + tanque.DryMass + puerto.DryMass + rcs.DryMass;

        // Un paso de física: RigidBody2D.Step suma a·dt, con a = empuje·G0/masa.
        double dt = FlightSimulator.MaxPhysicsStep;
        double saltoDelMotor = motor.Thrust * MathUtil.G0 / masaSeca * dt;
        double saltoDelRcs = rcs.Thrust * MathUtil.G0 / masaSeca * dt;

        // El salto más grueso es el que fija el piso de control: por debajo de
        // él, un solo paso a empuje pleno saltaría el umbral.
        double piso = System.Math.Max(saltoDelMotor, saltoDelRcs);

        // La pieza más frágil de esa nave define el techo: por encima de su
        // tolerancia de impacto, el catálogo dice choque.
        double techo = System.Math.Min(
            System.Math.Min(sonda.CrashTolerance, motor.CrashTolerance),
            System.Math.Min(System.Math.Min(tanque.CrashTolerance, puerto.CrashTolerance), rcs.CrashTolerance));

        string cuenta =
            $"cuenta: masa seca {masaSeca} t; paso {dt} s; " +
            $"salto del motor {saltoDelMotor} m/s; salto del RCS {saltoDelRcs} m/s; " +
            $"piso {piso} m/s; techo {techo} m/s (tolerancia más frágil); publicado {VelocidadPublicada} m/s";

        Assert.True(piso < techo, cuenta);
        Assert.True(
            VelocidadPublicada >= piso,
            $"la velocidad publicada está por debajo del salto de un paso de empuje: no se puede maniobrar dentro de la ventana. {cuenta}");
        Assert.True(
            VelocidadPublicada <= techo,
            $"la velocidad publicada supera la tolerancia de impacto de una pieza de la nave que atraca. {cuenta}");
        Assert.InRange(DockingRules.MaxRelativeSpeed, piso, techo);

        // Borde congelado: 1,99 pasa, 2,01 no, con distancia y ángulo holgados.
        double dentro = VelocidadPublicada * (1.0 - MargenDelBorde);
        double fuera = VelocidadPublicada * (1.0 + MargenDelBorde);

        DockingCheck lento = MedirYAtracar(1.0, dentro, System.Math.PI, out bool puedeLento, out string motivoLento);
        Assert.Equal(dentro, lento.RelativeSpeed, 12);
        Assert.True(lento.DistanceOk && lento.AngleOk, $"las otras dos condiciones tienen que estar holgadas. {cuenta}");
        Assert.True(puedeLento, $"a {dentro} m/s, dentro del umbral publicado, tiene que atracar: {motivoLento}");
        Assert.Equal(string.Empty, motivoLento);

        DockingCheck rapido = MedirYAtracar(1.0, fuera, System.Math.PI, out bool puedeRapido, out string motivoRapido);
        Assert.False(rapido.SpeedOk, $"a {fuera} m/s la velocidad ya excede el umbral publicado. {cuenta}");
        Assert.False(puedeRapido, $"a {fuera} m/s no se atraca");
        Assert.Contains("velocidad relativa", motivoRapido);

        // Extremos de la banda: un paso de empuje por debajo del piso no puede
        // ser un acople; por encima del techo, es un choque.
        MedirYAtracar(1.0, piso, System.Math.PI, out bool puedePiso, out string motivoPiso);
        Assert.True(puedePiso, $"a {piso} m/s, el salto de un paso, todavía tiene que atracar: {motivoPiso}. {cuenta}");

        double choque = techo + dt;
        MedirYAtracar(1.0, choque, System.Math.PI, out bool puedeChoque, out _);
        Assert.False(puedeChoque, $"a {choque} m/s, por encima del techo, no se atraca. {cuenta}");
    }

    /// <summary>
    /// Ángulo: la banda sale del semiancho de la cara del puerto y de la máxima
    /// distancia de acople, no de <see cref="DockingRules.MaxAngleError"/>.
    /// </summary>
    [Fact]
    public void AnguloDeAtraque_CalibradoContraLaGeometriaDelPuerto()
    {
        PartDefinition puerto = PartCatalog.Require("docking_port_1x1");

        // El puerto es 1×1: su cara tiene un semiancho de media celda.
        double radio = puerto.Width / 2.0;

        // Peor caso: los puertos a la máxima distancia que la regla acepta. El
        // eje del otro puerto se desplaza lateralmente d·sin(θ); si supera el
        // semiancho de la cara, el eje pasa al lado y no encajan.
        double distanciaPeor = DistanciaPublicada;
        double techoRad = System.Math.Asin(radio / distanciaPeor);
        double techoGrados = techoRad * MathUtil.Rad2Deg;

        // Piso de control: un paso de giro a autoridad plena desde el reposo.
        double pasoAngularRad = AutoridadDeGiro * FlightSimulator.MaxPhysicsStep * FlightSimulator.MaxPhysicsStep;
        double pisoGrados = pasoAngularRad * MathUtil.Rad2Deg;

        string cuenta =
            $"cuenta: semiancho {radio} m; distancia peor {distanciaPeor} m; " +
            $"techo asin({radio}/{distanciaPeor}) = {techoGrados}°; piso de un paso {pisoGrados}°; " +
            $"publicado {AnguloPublicadoGrados}°";

        Assert.True(pisoGrados < techoGrados, cuenta);
        Assert.True(
            AnguloPublicadoGrados >= pisoGrados,
            $"el ángulo publicado es menor que el giro de un paso de física. {cuenta}");
        Assert.True(
            AnguloPublicadoGrados <= techoGrados,
            $"el ángulo publicado desalinea los ejes más de lo que la cara del puerto admite. {cuenta}");
        Assert.InRange(DockingRules.MaxAngleError, pisoGrados * MathUtil.Deg2Rad, techoRad);

        // Borde congelado: 9,9° pasa, 10,1° no, con distancia y velocidad holgadas.
        double dentroGrados = AnguloPublicadoGrados * (1.0 - MargenDelBorde);
        double fueraGrados = AnguloPublicadoGrados * (1.0 + MargenDelBorde);
        double alineado = System.Math.PI;

        DockingCheck alineadoCerca = MedirYAtracar(
            1.0, 0.0, alineado + dentroGrados * MathUtil.Deg2Rad, out bool puedeCerca, out string motivoCerca);
        Assert.Equal(dentroGrados * MathUtil.Deg2Rad, alineadoCerca.AngleError, 12);
        Assert.True(alineadoCerca.DistanceOk && alineadoCerca.SpeedOk, $"las otras dos condiciones tienen que estar holgadas. {cuenta}");
        Assert.True(puedeCerca, $"a {dentroGrados}°, dentro del umbral publicado, tiene que atracar: {motivoCerca}");
        Assert.Equal(string.Empty, motivoCerca);

        DockingCheck desalineado = MedirYAtracar(
            1.0, 0.0, alineado + fueraGrados * MathUtil.Deg2Rad, out bool puedeLejos, out string motivoLejos);
        Assert.False(desalineado.AngleOk, $"a {fueraGrados}° el ángulo ya excede el umbral publicado. {cuenta}");
        Assert.False(puedeLejos, $"a {fueraGrados}° no se atraca");
        Assert.Contains("desalineados", motivoLejos);

        // Extremos de la banda geométrica.
        MedirYAtracar(1.0, 0.0, alineado + pisoGrados * MathUtil.Deg2Rad, out bool puedePiso, out string motivoPiso);
        Assert.True(puedePiso, $"a {pisoGrados}°, el giro de un paso, todavía tiene que atracar: {motivoPiso}. {cuenta}");

        double fueraDeLaCara = techoGrados + 1.0;
        MedirYAtracar(1.0, 0.0, alineado + fueraDeLaCara * MathUtil.Deg2Rad, out bool puedeFuera, out _);
        Assert.False(puedeFuera, $"a {fueraDeLaCara}°, por encima del techo geométrico, no se atraca. {cuenta}");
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
    /// velocidad relativa pedida y con el ángulo del invitado dado. El anfitrión
    /// queda en el origen, sin velocidad y con ángulo cero. Devuelve la medición
    /// de <see cref="DockingRules.Evaluate"/> y, por separado, el veredicto y el
    /// motivo de <see cref="DockingRules.CanDock"/>.
    /// </summary>
    private static DockingCheck MedirYAtracar(
        double distancia,
        double velocidadRelativa,
        double anguloInvitado,
        out bool puede,
        out string motivo)
    {
        Vessel anfitrion = Puerto();
        Vessel invitado = Puerto();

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
