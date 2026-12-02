using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el cableado entre el catálogo y el vuelo: que la física lea el
/// empuje, el ISP, la masa seca y la capacidad de tanque de la pieza, en vez de
/// usar un número propio.
///
/// Las pruebas de <see cref="PartCatalogDataTests"/> fijan el literal del
/// la referencia, pero eso sólo prueba el dato: si el motor dejara de leer el campo y
/// usara una constante, esas pruebas seguirían verdes. Acá la aserción va del
/// campo del catálogo al efecto en el vuelo, y cada caso usa dos piezas con
/// valores distintos de la referencia, así que ninguna constante única satisface a
/// las dos: cambiar el campo en el catálogo pone la prueba en rojo, y
/// reemplazar la lectura de la física por un número fijo también.
/// </summary>
public class CatalogoAlVueloTests
{
    /// <summary>Altura de banco: fuera de la atmósfera, sin suelo cerca.</summary>
    private const double AlturaDeBanco = 500_000.0;

    /// <summary>
    /// Nave mínima que vuela: motor abajo, un tanque 2×4 lleno encima y la
    /// cápsula como módulo de mando. Es el montaje normal de la pila, así que el
    /// tanque no tapa al motor.
    /// </summary>
    private static Vessel NaveConMotor(string motor)
    {
        PartDefinition engine = PartCatalog.Require(motor);

        var vessel = new Vessel("Banco");
        vessel.AddPart(engine, 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, engine.Height);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, engine.Height + 4);
        vessel.SetEngines(true);
        return vessel;
    }

    private static FlightSimulator EnVuelo(SolarSystem system, CelestialBody body, Vessel vessel)
        => new(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(body.Radius + AlturaDeBanco, 0), Vec2d.Zero));

    /// <summary>
    /// El empuje del catálogo es la fuerza que aplica el paso de vuelo.
    ///
    /// Se corren dos pasos idénticos, uno con el acelerador a fondo y otro con
    /// el acelerador en cero. La gravedad del paso es la misma en los dos, así
    /// que la diferencia de velocidad es exactamente empuje × G0 / masa × dt:
    /// la única fuente es el <c>Thrust</c> de la pieza.
    ///
    /// La masa cargada y el 9,8 que convierten ese salto en empuje son
    /// literales, no la constante que usa el paso: el oráculo no puede dividir
    /// por <see cref="MathUtil.G0"/> mientras el paso multiplica por ella, o un
    /// cambio de G0 queda invisible.
    ///
    /// Hawk: 120 tf de la referencia (fila 155) sobre 3,5 + 2 + 18 + 4 = 27,5 t.
    /// Titan: 400 tf (fila 165) sobre 12 + 2 + 18 + 4 = 36 t. Dos motores
    /// distintos descartan una constante en la física que coincida con uno de
    /// los dos.
    /// </summary>
    [Fact]
    public void ElEmpujeDelCatalogo_EsLaFuerzaQueAplicaElPasoDeVuelo()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        const double dt = 0.05;

        double EmpujeDelPaso(string motor, double masaCargada)
        {
            FlightSimulator acelerado = EnVuelo(system, earth, NaveConMotor(motor));
            FlightSimulator apagado = EnVuelo(system, earth, NaveConMotor(motor));

            acelerado.Throttle = 1.0;

            acelerado.AdvancePhysics(dt);
            apagado.AdvancePhysics(dt);

            double delta = (acelerado.RigidBody.Velocity - apagado.RigidBody.Velocity).Magnitude;

            // El 9,8 es literal a propósito: el paso multiplica por MathUtil.G0 y
            // el oráculo no puede dividir por la misma constante, porque entonces
            // un cambio de G0 se cancela.
            return delta / dt * masaCargada / 9.8;
        }

        Assert.Equal(120.0, EmpujeDelPaso("engine_hawk", 27.5), 9);
        Assert.Equal(400.0, EmpujeDelPaso("engine_titan", 36.0), 9);
    }

    /// <summary>
    /// El ISP del catálogo fija el consumo por segundo del vuelo.
    ///
    /// Un segundo de vuelo a fondo son veinte pasos de 0,05 s y el consumo total
    /// es el flujo másico por el tiempo, o sea empuje / ISP. Hawk: 120 tf sobre
    /// 240 s dan 0,5 t/s. Kolibri: 15 tf sobre 260 s dan 0,0577 t/s. Los dos
    /// ISPs son distintos, así que una constante en el flujo no satisface a los
    /// dos motores.
    /// </summary>
    [Fact]
    public void ElIspDelCatalogo_FijaElConsumoPorSegundoDelVuelo()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        double ConsumoDeUnSegundo(string motor)
        {
            FlightSimulator sim = EnVuelo(system, earth, NaveConMotor(motor));
            double antes = sim.Vessel.FuelMass;
            sim.Throttle = 1.0;
            sim.AdvancePhysics(1.0);
            return antes - sim.Vessel.FuelMass;
        }

        Assert.Equal(120.0 / 240.0, ConsumoDeUnSegundo("engine_hawk"), 9);
        Assert.Equal(15.0 / 260.0, ConsumoDeUnSegundo("engine_kolibri"), 9);
    }

    /// <summary>
    /// La masa seca del catálogo entra en la masa total y en el centro de masa.
    ///
    /// Cohete de la referencia: Hawk 3,5 t en y=0, tanque 2×4 de 2 t secas y 18 t de
    /// combustible en y=2, cápsula de 4 t en y=6. Seca 9,5 t, cargada 27,5 t y
    /// centro de masa en y = (3,5·1 + 20·4 + 4·7) / 27,5.
    ///
    /// Sonda: núcleo de 3 t en y=0 (fila 713, item 398; antes 0,2 t) y tanque 1×2
    /// de 0,5 t secas con 4,5 t de combustible en y=1. Seca 3,5 t, cargada 8,0 t
    /// y centro de masa en y = (3·0,5 + 5·2) / 8. Las dos naves tienen masas secas
    /// distintas: un total fijo en la propiedad <c>DryMass</c> no sirve para las
    /// dos.
    /// </summary>
    [Fact]
    public void LaMasaSecaDelCatalogo_EntraEnLaMasaTotalYEnElCentroDeMasa()
    {
        var cohete = new Vessel("Cohete");
        cohete.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        cohete.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        cohete.AddPart(PartCatalog.Require("capsule_small"), 0, 6);

        Assert.Equal(9.5, cohete.DryMass, 9);
        Assert.Equal(27.5, cohete.TotalMass, 9);
        Assert.Equal((3.5 * 1.0 + 20.0 * 4.0 + 4.0 * 7.0) / 27.5, cohete.CenterOfMass.Y, 9);
        Assert.Equal(1.0, cohete.CenterOfMass.X, 9);

        var sonda = new Vessel("Sonda");
        sonda.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        sonda.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);

        Assert.Equal(3.5, sonda.DryMass, 9);
        Assert.Equal(8.0, sonda.TotalMass, 9);
        Assert.Equal((3.0 * 0.5 + 5.0 * 2.0) / 8.0, sonda.CenterOfMass.Y, 9);
        Assert.Equal(0.5, sonda.CenterOfMass.X, 9);
    }

    /// <summary>
    /// La capacidad de tanque del catálogo es el techo que respeta la
    /// transferencia acoplada.
    ///
    /// El origen lleva un tanque 2×4 lleno y el destino el tanque del caso,
    /// cargado justo por debajo del tope. Pedir 100 t mueve sólo lo que falta
    /// para llegar a la capacidad declarada y deja el tanque en 4,5 t en el 1×2
    /// y en 18 t en el 2×4. Las dos capacidades son distintas, así que un tope
    /// fijo en <see cref="DockedTransfer"/> no sirve para los dos destinos.
    /// </summary>
    [Fact]
    public void LaCapacidadDelTanqueDelCatalogo_EsElTechoDeLaTransferenciaAcoplada()
    {
        static Vessel Origen()
        {
            var vessel = new Vessel("Origen");
            vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
            vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 1);
            return vessel;
        }

        static Vessel Destino(string tanque, double cargado)
        {
            var vessel = new Vessel("Destino");
            vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
            vessel.AddPart(PartCatalog.Require(tanque), 0, 1);

            foreach (PartInstance part in vessel.Parts.Where(p => p.Definition.FuelCapacity > 0))
            {
                part.SetAmount(ResourceId.Fuel, cargado);
            }

            vessel.RecalculateMassProperties();
            return vessel;
        }

        // Tanque 1×2: capacidad 4,5 t. Con 4,25 t dentro, pedir 100 mueve 0,25.
        Vessel chico = Destino("tank_1x2", 4.25);
        TransferResult haciaChico = DockedTransfer.Move(Origen(), chico, ResourceId.Fuel, 100.0);

        Assert.True(haciaChico.Moved > 0, haciaChico.Rejection);
        Assert.Equal(0.25, haciaChico.Moved, 9);
        Assert.Equal(4.5, chico.FuelMass, 9);

        // Tanque 2×4: capacidad 18 t. Con 17 t dentro, pedir 100 mueve 1 t.
        Vessel grande = Destino("tank_2x4", 17.0);
        TransferResult haciaGrande = DockedTransfer.Move(Origen(), grande, ResourceId.Fuel, 100.0);

        Assert.True(haciaGrande.Moved > 0, haciaGrande.Rejection);
        Assert.Equal(1.0, haciaGrande.Moved, 9);
        Assert.Equal(18.0, grande.FuelMass, 9);
    }
}
