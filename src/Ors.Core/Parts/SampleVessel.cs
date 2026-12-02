namespace Ors.Core.Parts;

/// <summary>
/// Constructor del cohete de dos etapas del juego, en un solo lugar.
///
/// La partida rapida, el autotest y el banco de balance tienen que volar el
/// mismo vehiculo. Si el layout viviera dos veces, un ajuste en la nave del
/// jugador dejaria al banco midiendo una copia y el cambio pasaria inadvertido
/// (TODO.md, item 255). Por eso el armado vive aca, en el nucleo, y lo consumen
/// la capa de juego (<c>DemoRocket</c>) y las pruebas.
///
/// Las dos naves salen de la misma pila: <see cref="TwoStage"/> es el vehiculo
/// de referencia sin puerto de atraque y <see cref="Demo"/> es la nave de la
/// partida rapida, que agrega el puerto sobre el morro y el par de aletas de la
/// etapa de abajo. Las unicas diferencias de masa entre las dos son las de esas
/// piezas.
/// </summary>
public static class SampleVessel
{
    /// <summary>Nombre de la nave de la partida rapida.</summary>
    public const string DemoName = "Demostracion";

    /// <summary>Nombre del vehiculo de referencia del banco y de las pruebas.</summary>
    public const string ReferenceName = "Bietapa";

    /// <summary>
    /// Pila de dos etapas sin puerto de atraque y con los motores encendidos:
    /// es el vehiculo de referencia del banco de balance y de las pruebas del
    /// nucleo.
    ///
    /// Etapa 0: Hawk 2x2, dos tanques 2x4 y el separador 2x1. Etapa 1: Kolibri
    /// 1x1, tanque 2x4 y capsula 2x2. Masa seca 14,40 t, masa cargada 68,40 t,
    /// empuje de despegue 120 t (TWR 1,76). Las masas subieron con el item 398
    /// (separador 0,18 a 0,40 t).
    /// </summary>
    public static Vessel TwoStage()
    {
        var vessel = new Vessel(ReferenceName);
        AddStack(vessel);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Nave de la partida rapida: la misma pila de <see cref="TwoStage"/> mas
    /// el puerto de atraque sobre el morro y las dos aletas de la etapa de
    /// abajo, con la etapa activa apagada para que el motor lo encienda el
    /// jugador.
    ///
    /// El estado no cambia la masa ni el delta-v, que no dependen del encendido
    /// para el banco de balance.
    /// </summary>
    public static Vessel Demo()
    {
        var vessel = new Vessel(DemoName);
        AddStack(vessel);
        AddFins(vessel);
        AddDockingPort(vessel);
        vessel.SetEngines(false);
        return vessel;
    }

    /// <summary>
    /// Pila comun de las dos naves, de abajo hacia arriba. Es el unico lugar
    /// donde se escribe el layout: cualquier cambio entra a la partida rapida y
    /// al banco de balance a la vez.
    /// </summary>
    private static void AddStack(Vessel vessel)
    {
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, -6);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, -4);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 4);
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0.5, 5);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 6);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 10);
    }

    /// <summary>
    /// Puerto de atraque sobre el morro de la pila.
    ///
    /// La pila ocupa una sola columna de x = 0 a 2 y va de y = -6 a y = 12:
    /// Hawk 2x2 en -6 (dos celdas), tanques 2x4 en -4 y en 0 (cuatro cada uno),
    /// separador 2x1 en 4 (una), Kolibri 1x1 en 5 (una), tanque 2x4 en 6
    /// (cuatro) y capsula 2x2 en 10 (dos). El unico borde libre es la cara del
    /// morro, y = 12, y la columna se centra en x = 1. El puerto mide 1x1, asi
    /// que en x = 0,5 queda centrado (0,5 a 1,5) y apoyado sobre la capsula
    /// (10 a 12): toca sin solapar, que es lo que exige PartStructure.
    ///
    /// Sin el, la linea "Acople:" no puede aparecer nunca en la partida rapida:
    /// el modulo de la tecla Y si trae puerto y su aviso invita a atracar, pero
    /// DockingRules exige puerto en las dos naves.
    /// </summary>
    private static void AddDockingPort(Vessel vessel)
        => vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0.5, 12);

    /// <summary>
    /// Par de aletas en la etapa de abajo, una por lado del primer tanque.
    ///
    /// Van en la etapa 0 y no en la de arriba por dos motivos: la aleta es
    /// superficie de control para el aire y el aire esta en el ascenso, y lo que
    /// la etapa 0 suelta deja de arrastrarse en la etapa 1. El tanque 2x4 de
    /// abajo ocupa x = 0 a 2, y = -4 a 0, y la aleta mide 1x2: en x = -1 y en
    /// x = 2 queda apoyada en las dos caras laterales, de y = -3 a y = -1.
    ///
    /// El par pesa 0,14 t y le cuesta al delta-v vigilado 5 m/s (5114 a 5109),
    /// que entra en la banda de 25 m/s de <c>BalanceMarginTests</c>. Es la unica
    /// pieza de la lista de <c>analisis/HUD-INALCANZABLE.md</c> que el banco de
    /// balance acepta sobre esta nave: el paracaidas son 39 m/s y el booster
    /// solido 133 m/s, los dos fuera de la banda. La linea "Aletas:" de la
    /// telemetria no aparecia en la partida rapida porque ninguna nave de
    /// fabrica llevaba <c>fin_small</c>.
    /// </summary>
    private static void AddFins(Vessel vessel)
    {
        vessel.AddPart(PartCatalog.Require("fin_small"), -1, -3);
        vessel.AddPart(PartCatalog.Require("fin_small"), 2, -3);
    }
}
