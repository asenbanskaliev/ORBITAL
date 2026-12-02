namespace Ors.Core.Parts;

/// <summary>
/// Nave de ejemplo que el jugador puede lanzar desde el menu sin pasar por el
/// editor.
/// </summary>
/// <param name="Id">Identificador corto para los autotests y los mensajes.</param>
/// <param name="DisplayName">Nombre que ve el jugador.</param>
/// <param name="Build">Arma la nave con la misma API de piezas que el editor.</param>
public sealed record ExampleShip(string Id, string DisplayName, Func<Vessel> Build);

/// <summary>
/// Constructores de las naves de ejemplo del catalogo.
///
/// El cohete de demostracion (<c>DemoRocket</c>) usa cinco piezas: la
/// capsula, dos tanques 2x4, el Hawk, el Kolibri y el separador. Las demas solo
/// aparecian en autotests, asi que el jugador no tenia ninguna nave armada que
/// mostrara los tanques grandes, los motores grandes, el anillo de gravedad ni
/// el resto de las utilidades.
///
/// Se agrupan por sentido en lugar de una nave por pieza: una nave de servicio
/// que lleva las utilidades y la estructura, y una nave de carga que lleva los
/// tanques y los motores grandes. Las dos se arman con la misma API que usa el
/// editor y se validan antes de lanzarse.
///
/// El armado vive en el nucleo y no en la capa de juego (TODO.md, item 272): el
/// proyecto de pruebas solo referencia <c>Ors.Core</c>, asi que mientras los
/// constructores vivian en <c>game/Scripts/ExampleShips.cs</c> ninguna prueba
/// podia armar la nave que lleva el paracaidas y la torre. El listado del menu
/// —orden y nombres de los botones— sigue en la capa de juego, en
/// <c>ExampleShips</c>. Es el mismo corte de <see cref="SampleVessel"/> (item
/// 255).
/// </summary>
public static class ExampleVessels
{
    /// <summary>Identificador de la nave de servicio para los autotests.</summary>
    public const string ServiceId = "servicio";

    /// <summary>Nombre de la nave de servicio, el que ve el jugador.</summary>
    public const string ServiceName = "Nave de servicio";

    /// <summary>Identificador de la nave de carga para los autotests.</summary>
    public const string HeavyLiftId = "carga";

    /// <summary>Nombre de la nave de carga, el que ve el jugador.</summary>
    public const string HeavyLiftName = "Carga pesada";

    /// <summary>
    /// Nave de servicio: un cuerpo chico con motor, tanque, escudo termico y
    /// capsula, y colgadas de el las piezas de utilidad.
    ///
    /// - Pila central: Kolibri, tanque 1x2, escudo termico y capsula.
    /// - A la izquierda, el anillo de gravedad 4x2 con el RCS en su borde, y
    ///   sobre el anillo la bateria, el nucleo de sonda y el puerto de atraque.
    /// - A la derecha, la estructura 1x4 con el carenado arriba.
    /// - La pata de aterrizaje cuelga del tanque y el cono cierra la capsula.
    ///
    /// El motor queda en la punta de abajo, debajo del tanque: el tanque no
    /// tapa la tobera (<c>CoverageRules</c> solo deja tapar con estructuras,
    /// escudos y aletas), asi que la nave puede despegar.
    /// </summary>
    public static Vessel BuildServiceShip()
    {
        var vessel = new Vessel(ServiceName);

        // Pila central, de abajo hacia arriba.
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0, -1);      // 1×1
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);            // 1×2
        vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), 0, 2);     // 2×1
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 3);       // 2×2

        // Pata y anillo colgados del cuerpo central.
        vessel.AddPart(PartCatalog.Require("landing_leg"), -1, 0);        // 1×2
        vessel.AddPart(PartCatalog.Require("gravity_ring_4x2"), -4, 2);   // 4×2

        // Borde izquierdo del anillo y carga util sobre el.
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), -5, 2);       // 1×1
        vessel.AddPart(PartCatalog.Require("battery_1x1"), -4, 4);        // 1×1
        vessel.AddPart(PartCatalog.Require("probe_core"), -3, 4);         // 1×1
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), -2, 4);   // 1×1

        // Estructura a la derecha, con el carenado como bahia.
        vessel.AddPart(PartCatalog.Require("strut_1x4"), 2, 0);           // 1×4
        vessel.AddPart(PartCatalog.Require("fairing_2x2"), 2, 4);         // 2×2

        // Cono que cierra la capsula.
        vessel.AddPart(PartCatalog.Require("nose_cone_2x2"), 0, 5);       // 2×2

        return vessel;
    }

    /// <summary>
    /// Nave de carga: el Titan de 5x5 abajo, el tanque 4x8 encima, el tanque
    /// 2x8 como etapa superior y la capsula en la punta, con el paracaidas y la
    /// torre de escape.
    ///
    /// Los otros dos motores grandes van colgados del costado del tanque 4x8.
    /// Sobre el Valiant solo queda el Frontier, que es otro motor: un motor no
    /// tapa a otro (<c>CoverageRules</c>), asi que los dos pueden encender.
    ///
    /// La capsula va equipada para volver, que es lo que el camino por defecto
    /// no tenia: el paracaidas de 2x1 sobre su cara superior (la linea
    /// "Paracaidas:" de la telemetria) y la torre de escape de 1x2 encima del
    /// paracaidas, centrada (la linea "Torre:" y el aborto con Retroceso). Las
    /// dos piezas quedan sobre la capsula, asi que el aborto de
    /// <c>AbortRules</c> desprende la torre y se lleva el paracaidas con la
    /// capsula, que es el orden que necesita el descenso (los dos estan por
    /// encima de la base de la capsula y unidos a ella).
    ///
    /// Masa: 154,00 t cargadas antes de las dos piezas, 155,90 t despues. El
    /// tanque 2x8 aporta 50 t (5 secas + 45 de combustible, ítem 400). No
    /// mueve ningun numero vigilado porque el banco de balance vuela la pila
    /// minima y la nave de la partida rapida, no esta.
    /// </summary>
    public static Vessel BuildHeavyLift()
    {
        var vessel = new Vessel(HeavyLiftName);

        // Pila central, de abajo hacia arriba.
        vessel.AddPart(PartCatalog.Require("engine_titan"), 0, -5);       // 5×5
        vessel.AddPart(PartCatalog.Require("tank_4x8"), 0, 0);            // 4×8
        vessel.AddPart(PartCatalog.Require("tank_2x8"), 1, 8);            // 2×8
        vessel.AddPart(PartCatalog.Require("capsule_small"), 1, 16);      // 2×2

        // Recuperacion de la capsula: paracaidas sobre su cara superior y la
        // torre de escape centrada encima del paracaidas.
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 1, 18);      // 2×1
        vessel.AddPart(PartCatalog.Require("escape_tower_1x2"), 1.5, 19); // 1×2

        // Motores laterales, montados sobre el borde derecho del tanque.
        vessel.AddPart(PartCatalog.Require("engine_valiant"), 4, 0);      // 3×3
        vessel.AddPart(PartCatalog.Require("engine_frontier"), 4, 3);     // 2×3

        return vessel;
    }
}
