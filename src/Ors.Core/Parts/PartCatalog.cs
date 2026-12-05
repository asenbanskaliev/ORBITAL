namespace Ors.Core.Parts;

/// <summary>
/// Catálogo de piezas disponibles en el editor.
///
/// Unidades: masa en toneladas, empuje en toneladas-fuerza (kN = tf × 9.8) e
/// ISP en segundos.
///
/// Procedencia de los valores: el empuje, el ISP, la masa húmeda de los tanques
/// y la masa seca de los motores son los dla obra de referencia, transcriptos
/// de
///
///
/// Tolerancias térmicas y de impacto: son las dla obra de referencia, mapeadas
/// pieza por pieza contra
/// `HeatModule` vale 400 / 1000 / 6000 °C y el de impacto de `PolygonCollider`
/// vale 2,5 / 5,5 / 12,5 / 50,5 m/s. Sin `HeatModule` la referencia devuelve
/// 400 °C (Part.HeatTolerance), que es el valor por defecto de
/// <see cref="PartDefinition"/>. Conservan la calibración anterior las piezas
/// que la referencia no tiene (anillo de gravedad y aleta: la mecánica de la
/// aleta existe en <c>modulo de superficie de control</c>, pero no como pieza
/// del catálogo base) y las que, como los cuatro tanques, no declaran
/// colisionador en la referencia: ahí no hay nivel que copiar.
///
/// Capacidades eléctricas, áreas de paracaídas y ángulos de cardán siguen siendo
/// calibración propia: el referencia no los atribuye por pieza.
///
/// El booster sólido es una excepción declarada: la pieza existe en la referencia
/// y su masa y tolerancias son reales, pero el empuje, el ISP y la duración de
/// combustión no están en el referencia, así que son calibración propia y están
/// anotados como tales en la pieza.
/// </summary>
public static class PartCatalog
{
    private static readonly Dictionary<string, PartDefinition> Map = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Todas las piezas, en orden de catálogo.</summary>
    public static IReadOnlyList<PartDefinition> All { get; } = BuildAll();

    /// <summary>
    /// El catálogo expuesto como <see cref="PartLibrary"/>, para que el código
    /// que trabaja con bibliotecas cargadas de archivo tenga el mismo tipo que el
    /// juego de fábrica. Se construye una sola vez: rearmarlo por consulta
    /// repetiría la validación de ids en cada búsqueda. Hoy sólo lo usan las
    /// pruebas; el juego sigue leyendo <see cref="All"/> y <see cref="Find"/>.
    /// </summary>
    public static PartLibrary Default { get; } = new(All);

    public static PartDefinition? Find(string id) => Map.TryGetValue(id, out var part) ? part : null;

    public static PartDefinition Require(string id)
        => Find(id) ?? throw new KeyNotFoundException($"Pieza desconocida: {id}");

    public static IEnumerable<PartDefinition> ByCategory(PartCategory category)
        => All.Where(p => p.Category == category);

    private static PartDefinition[] BuildAll()
    {
        var parts = new List<PartDefinition>
        {
            // ---------------------------------------------------------------
            // Módulos de mando
            // ---------------------------------------------------------------
            new()
            {
                Id = "capsule_small",
                DisplayName = "Cápsula pequeña",
                Category = PartCategory.Command,
                Width = 2, Height = 2,
                DryMass = 4.0,
                // Original: Capsule_Name #712. La masa seca es 4 t (fila 712;
                // la 715 también declara 4 y la 853, 5). En la referencia no le
                // asigna masa húmeda, así que no hay combustible que sumar.
                // El cuerpo declara 1000 °C y el 6000 °C de la tabla está en
                // su GameObject de escudo, que acá es la pieza separada
                // heat_shield_2x1. Impacto 12,5 m/s.
                HeatTolerance = 1000,
                CrashTolerance = 12.5,
                CrewCapacity = 1,
                PowerGeneration = 1.0,
            },
            new()
            {
                Id = "probe_core",
                DisplayName = "Núcleo de sonda",
                Category = PartCategory.Command,
                Width = 1, Height = 1,
                // Masa de la referencia: Probe_Name #713, `width * 1.5` con el
                // ancho serializado 2 = 3 t.
                DryMass = 3.0,
                // Original: Probe_Name #713, sin HeatModule (400 °C) e impacto
                // de nivel medio (5,5 m/s).
                HeatTolerance = 400,
                CrashTolerance = 5.5,
                PowerGeneration = 0.5,
            },

            // ---------------------------------------------------------------
            // Tanques de combustible. Masa seca = 10 % de la masa húmeda y
            // combustible = el 90 % restante, que es el `dryMassPercent = 0.1`
            // del modulo de recurso dla obra de referencia. Las masas húmedas
            // de la referencia son 5, 20, 50 y 80 t: Adapter_Name #912,
            // Adapter_Name #823, Fuel_Tank_Name #904 y Fuel_Tank_Name #944.
            // En la referencia no trae dimensiones, así que la familia se asigna
            // por densidad implícita: 2,5 t por celda da 5, 20 y 80 t para
            // 1×2, 2×4 y 4×8, la misma fracción seca del 10 %. El 2×8 es la
            // excepción: el ítem 400 copia las 50 t húmedas y las 45 t netas
            // de #904, que
            // son 3,125 t por celda y no 2,5. Antes tomaba 40 t para igualar
            // la densidad de la familia (propuesta #12 de
            //; la referencia manda.
            //
            // Las cuatro están entre las 14 piezas de la referencia sin
            // `PolygonCollider`: no declaran tolerancia de impacto, y no es un
            // valor cero. Por eso conservan la calibración anterior (9 m/s). El
            // térmico sí es el real: sin `HeatModule` valen 400 °C, no 700.
            // ---------------------------------------------------------------
            new()
            {
                Id = "tank_1x2",
                DisplayName = "Tanque 1×2",
                Category = PartCategory.FuelTank,
                Width = 1, Height = 2,
                DryMass = 0.50,
                FuelCapacity = 4.50,
                HeatTolerance = 400,
                CrashTolerance = 9,
            },
            new()
            {
                Id = "tank_2x4",
                DisplayName = "Tanque 2×4",
                Category = PartCategory.FuelTank,
                Width = 2, Height = 4,
                DryMass = 2.00,
                FuelCapacity = 18.00,
                HeatTolerance = 400,
                CrashTolerance = 9,
            },
            new()
            {
                Id = "tank_2x8",
                DisplayName = "Tanque 2×8",
                Category = PartCategory.FuelTank,
                Width = 2, Height = 8,
                // Masa seca de la referencia: Fuel_Tank_Name #904 con 5 t secas de
                // 50 t humedas y 45 t de combustible neto
                //. El item 398 corrigio la masa seca a 5 t y
                // el item 400 la capacidad a las 45 t de la referencia.
                DryMass = 5.00,
                FuelCapacity = 45.00,
                HeatTolerance = 400,
                CrashTolerance = 9,
            },
            new()
            {
                Id = "tank_4x8",
                DisplayName = "Tanque 4×8",
                Category = PartCategory.FuelTank,
                Width = 4, Height = 8,
                DryMass = 8.00,
                FuelCapacity = 72.00,
                HeatTolerance = 400,
                CrashTolerance = 9,
            },

            // ---------------------------------------------------------------
            // Motores. Empuje en toneladas-fuerza e ISP en segundos del juego
            // de referencia (`modulo de motor`): Kolibri 15/260, Hawk 120/240,
            // Valiant 40/280, Frontier 100/290, Titan 400/240. La masa seca
            // también es la de la referencia, que resolvió la expresión `mass` con
            // `modulo de motor.oldMass`
            // 198 y 165): 0,5 / 3,5 / 2 / 6 / 12 t. El Titan de la categoría
            // `Engines` es el #165 de 12 t; la gemela #753 de 10 t queda
            // fuera porque el jugador recibe la instancia de la categoría.
            //
            // Tolerancias por la misma clave de nombre. Ninguno monta
            // `HeatModule` (400 °C) y todos declaran impacto de nivel medio
            // (5,5 m/s).
            // ---------------------------------------------------------------
            new()
            {
                Id = "engine_kolibri",
                DisplayName = PartDisplayNames.StockSpanish("engine_kolibri"),
                Category = PartCategory.Engine,
                Width = 1, Height = 1,
                DryMass = 0.5,
                Thrust = 15,
                Isp = 260,
                HasGimbal = true,
                GimbalRange = 5.0 * System.Math.PI / 180.0,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "engine_hawk",
                DisplayName = PartDisplayNames.StockSpanish("engine_hawk"),
                Category = PartCategory.Engine,
                Width = 2, Height = 2,
                DryMass = 3.5,
                Thrust = 120,
                Isp = 240,
                HasGimbal = true,
                GimbalRange = 4.0 * System.Math.PI / 180.0,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "engine_valiant",
                DisplayName = PartDisplayNames.StockSpanish("engine_valiant"),
                Category = PartCategory.Engine,
                Width = 3, Height = 3,
                DryMass = 2.0,
                Thrust = 40,
                Isp = 280,
                HasGimbal = true,
                GimbalRange = 3.0 * System.Math.PI / 180.0,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "engine_frontier",
                DisplayName = PartDisplayNames.StockSpanish("engine_frontier"),
                Category = PartCategory.Engine,
                Width = 2, Height = 3,
                DryMass = 6.0,
                Thrust = 100,
                Isp = 290,
                // El Frontier dla obra de referencia declara cardán; sólo el
                // A-7 y el iónico lo tienen deshabilitado.
                HasGimbal = true,
                GimbalRange = 4.0 * System.Math.PI / 180.0,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "engine_titan",
                DisplayName = PartDisplayNames.StockSpanish("engine_titan"),
                Category = PartCategory.Engine,
                Width = 5, Height = 5,
                DryMass = 12.0,
                Thrust = 400,
                Isp = 240,
                HasGimbal = true,
                GimbalRange = 2.0 * System.Math.PI / 180.0,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "rcs_thruster",
                DisplayName = "Propulsor RCS",
                Category = PartCategory.Rcs,
                Width = 1, Height = 1,
                // Masa real (0,05 t, fila 783). El empuje y el ISP también son
                // de la referencia: 1,5 tf y 120 s, con tres toberas y umbrales de
                // 45°/40°.
                DryMass = 0.05,
                Thrust = 1.5,
                Isp = 120,
                // Original: RCS_Thruster_Name #783, sin HeatModule (400 °C) e
                // impacto bajo (2,5 m/s): es la pieza más frágil del catálogo.
                CrashTolerance = 2.5,
            },

            // ---------------------------------------------------------------
            // Booster de combustible sólido. Es la pieza que la referencia llama
            // `Solid_Rocket_Booster` y que en ORS no existía: entrega empuje
            // fijo, no responde al acelerador y no se puede apagar.
            //
            // Masa y tolerancias son de la referencia: `modulo de motor de refuerzo` #829 con
            // 2 t secas y 10 t húmedas (8 t de grano: el 80 % de la masa
            // húmeda, que es lo que deja el `dryMassPercent = 0,2` del módulo),
            // térmico 400 °C por defecto (sin `HeatModule`) e impacto 5,5 m/s en
            // el cuerpo y la falda (12,5 m/s sólo en la tobera).
            //
            // Empuje e ISP son una ELECCIÓN declarada, no un dato de la referencia.
            // La duración NO es un capricho: la referencia la calcula como
            // `FuelMass * ISP / Thrust` (`modulo de motor de refuerzo.ThrustDuration`), y
            // 8 t × 225 s / 60 tf da exactamente los 30 s declarados, así que el
            // flujo de la pieza (8 t / 30 s) coincide con 60 tf / 225 s y la
            // cuenta reproduce la suya en vez de imitarla.
            // Se eligieron para que el booster sea útil como etapa de despegue y
            // no domine el catálogo: 60 tf dan TWR 6 con la pieza cargada.
            // ---------------------------------------------------------------
            new()
            {
                Id = "booster_solid_1x2",
                DisplayName = PartDisplayNames.StockSpanish("booster_solid_1x2"),
                Category = PartCategory.Engine,
                Width = 1, Height = 2,
                DryMass = 2,
                FuelCapacity = 8,
                Thrust = 60,
                Isp = 225,
                SolidFuel = true,
                BurnSeconds = 30,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },

            // ---------------------------------------------------------------
            // Estructura
            // ---------------------------------------------------------------
            new()
            {
                Id = "strut_1x1",
                DisplayName = "Estructura 1×1",
                Category = PartCategory.Structural,
                Width = 1, Height = 1,
                // Masa de la referencia: Structural_Part_Name #714, `size * 0.1`
                // con el `size` serializado 0,5 = 0,05 t
                //.
                DryMass = 0.05,
                // Original: Structural_Part_Name #714 y #719. Las dos declaran
                // impacto alto (12,5 m/s) y ninguna monta HeatModule, así que
                // valen los 400 °C por defecto: las estructuras de la referencia
                // aguantan el golpe pero no el calor.
                CrashTolerance = 12.5,
            },
            new()
            {
                Id = "strut_1x4",
                DisplayName = "Estructura 1×4",
                Category = PartCategory.Structural,
                Width = 1, Height = 4,
                // Masa de la referencia: Structural_Part_Name #719, `size * 0.2` con
                // el `size` serializado 8 = 1,6 t.
                DryMass = 1.6,
                CrashTolerance = 12.5,
            },
            new()
            {
                Id = "gravity_ring_4x2",
                DisplayName = "Anillo de gravedad 4×2",
                Category = PartCategory.Structural,
                Width = 4, Height = 2,
                DryMass = 1.2,
                // La referencia no tiene anillo de gravedad: no hay nivel que
                // mapear, así que conserva la calibración propia.
                HeatTolerance = 800,
                CrashTolerance = 6,
            },
            // ---------------------------------------------------------------
            // Tubería de combustible. Es la pieza que la referencia llama
            // `Fuel_Pipe_Name` y que en ORS no existía. Hoy sólo desempata el
            // orden del drenaje: el motor ya drena todo tanque unido, así que
            // la pieza no extiende el alcance (docs/MANUAL.md §4.7 y TODO.md,
            // ítem 52; volverla obligatoria entre etapas es una decisión de
            // producto no tomada).
            //
            // Es una pieza NUEVA del proyecto, así que sus valores son ELECCIÓN
            // DECLARADA. La referencia tiene dos variantes, #846 con masa
            // `height * 0.2` y #847 con 0,1 t; ninguna de las dos coincide con
            // nuestro id ni con nuestra rejilla, así que se toma 0,10 t, que es
            // la variante de masa fija de la referencia, y tolerancia de impacto
            // media (5,5 m/s) como el resto de las piezas chicas. La categoría
            // Structural la pone en la paleta de estructura, que es donde el
            // jugador la busca. No tiene empuje ni capacidad: sin efecto propio,
            // es una estructural de 1×1 que además reordena el drenaje.
            // ---------------------------------------------------------------
            new()
            {
                Id = "fuel_pipe_1x1",
                DisplayName = "Tubería de combustible 1×1",
                Category = PartCategory.Structural,
                Width = 1, Height = 1,
                DryMass = 0.10,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            // ---------------------------------------------------------------
            // Rueda. Es la pieza que la referencia llama `Rover_Wheel_Name` (#149 y
            // #150, categoría `Part_Pick_Category_Wheels`) y que en ORS no
            // existía.
            //
            // Masa y tolerancias son de la referencia: #149 pesa 0,5 t y no monta
            // `PolygonCollider`, así que valen los 400 °C y los 12 m/s por
            // defecto. La categoría Structural la pone en la paleta de
            // estructura, que es donde el jugador la busca: el catálogo no tiene
            // una categoría de ruedas y agregar una cambiaría el enum que
            // comparte con el editor.
            //
            // La tracción y el consumo eléctrico NO están en el referencia: son
            // ELECCIÓN DECLARADA y viven en TractionRules, junto con la razón de
            // cada valor.
            // ---------------------------------------------------------------
            new()
            {
                Id = "wheel_1x1",
                DisplayName = "Rueda 1×1",
                Category = PartCategory.Structural,
                Width = 1, Height = 1,
                DryMass = 0.5,
                HeatTolerance = 400,
                CrashTolerance = 12.0,
            },
            // ---------------------------------------------------------------
            // Torre de escape. Es la pieza que la referencia llama `LES_Name`
            // (#602, `Part_Pick_Category_Utility`, nombre visible "Launch
            // Escape System") y que en ORS no existía.
            //
            // Masa y tolerancia térmica son de la referencia: 1,5 t secas (la
            // pieza declara `wetMass = 2` con `dryMassPercent = 0.75`, o sea
            // 0,5 t de grano de escape) y 400 °C por defecto, porque no monta
            // `HeatModule`. La referencia no declara `PolygonCollider`, así que
            // no hay tolerancia de impacto que copiar: se conserva la
            // calibración de las otras piezas sin colisionador (9 m/s, la de
            // los cuatro tanques).
            //
            // ELECCIÓN DECLARADA, categoría y dimensiones. La referencia la
            // agrupa en Utility; el enum de este núcleo no cambia, y
            // Structural es donde vive el hardware que no empuja, igual que la
            // rueda y la tubería. El reconocimiento de la torre
            // (AbortRules.IsEscapeSystem) exige justamente esta categoría más
            // el prefijo del id, así que una pieza con el mismo prefijo en
            // otra categoría no se toma por sistema de escape. Las dimensiones
            // no están en el referencia: 1×2 es la torre angosta que se apoya en
            // la cara superior de la cápsula.
            //
            // ELECCIÓN DECLARADA, sin empuje ni capacidad. La referencia le pone
            // un `modulo de motor de refuerzo` (el motor de escape) además del `modulo de escape de lanzamiento`.
            // Acá la torre no declara empuje: si lo declarara sería un motor
            // más del catálogo, y el delta-v y `HasReachableFuel` lo contarían.
            // El impulso de escape no sale de un campo de empuje sino de
            // `AbortRules.EscapeImpulse`, que deriva el grano de esta masa seca
            // (la referencia declara 2 t húmedas y 75 % secas, o sea 0,5 t de
            // grano sobre 1,5 t secas). El grano no se modela como recurso: la
            // masa seca de 1,5 t ya es la de la referencia y no se le suma un
            // tanque que el jugador podría vaciar sin abortar.
            // ---------------------------------------------------------------
            new()
            {
                Id = "escape_tower_1x2",
                DisplayName = "Torre de escape 1×2",
                Category = PartCategory.Structural,
                Width = 1, Height = 2,
                DryMass = 1.5,
                HeatTolerance = 400,
                CrashTolerance = 9,
            },
            new()
            {
                Id = "decoupler_2x1",
                DisplayName = "Separador 2×1",
                Category = PartCategory.Separator,
                Width = 2, Height = 1,
                // Masa de la referencia: Separator_Name #980, `width * 0.2` con el
                // ancho serializado 2 = 0,4 t.
                DryMass = 0.4,
                IsDecoupler = true,
                SeparationImpulse = 2.5,
                // Original: Separator_Name #980, el separador de pila con anillo
                // de colisión (impacto medio, 5,5 m/s). Los otros dos
                // separadores (#514 y #639) no tienen `PolygonCollider`.
                CrashTolerance = 5.5,
            },

            // ---------------------------------------------------------------
            // Aerodinámica
            // ---------------------------------------------------------------
            new()
            {
                Id = "fairing_2x2",
                DisplayName = "Carenado 2×2",
                Category = PartCategory.Aerodynamic,
                Width = 2, Height = 2,
                // Masa de la referencia: Fairing_Name #739, 0,1057 t
                //. Es el mas cercano de los tres
                // carenados (0,3719 / 0,07 / 0,1057 t); el catalogo no tiene una
                // pieza 1:1.
                DryMass = 0.1057,
                // Original: los tres Fairing_Name (#737, #738, #739) declaran
                // impacto medio (5,5 m/s) y no montan HeatModule (400 °C).
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "nose_cone_2x2",
                DisplayName = "Cono aerodinámico 2×2",
                Category = PartCategory.Aerodynamic,
                Width = 2, Height = 2,
                DryMass = 0.10,
                // Original: los tres Aerodynamic_Nose_Cone_Name (#140, #545,
                // #726) coinciden en 400 °C y 5,5 m/s.
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "fin_small",
                DisplayName = "Aleta pequeña",
                Category = PartCategory.Aerodynamic,
                Width = 1, Height = 2,
                DryMass = 0.07,
                // Superficie de control. La referencia tiene la mecánica en
                // modulo de superficie de control, no una pieza del catálogo
                // base: masa, tolerancias y forma siguen siendo calibración
                // propia. El par lo calcula ControlSurfaceRules con la forma del
                // original (densidad por velocidad al cuadrado).
                HeatTolerance = 900,
                CrashTolerance = 8,
            },

            // ---------------------------------------------------------------
            // Utilidades
            // ---------------------------------------------------------------
            new()
            {
                Id = "parachute_2x1",
                DisplayName = "Paracaídas 2×1",
                Category = PartCategory.Utility,
                Width = 2, Height = 1,
                // Masa de la referencia: Parachute_Name #487, 0,4 t
                //; #488 también pesa 0,4 t.
                DryMass = 0.4,
                // El área efectiva se multiplica en DragModel; con 6 m² el
                // descenso con 4 t queda en 5,6 m/s, que es el de la referencia
                // (curva 250 en apertura total).
                ParachuteArea = 6.0,
                // Original: Parachute_Name #487 (400 °C, 5,5 m/s). El #488
                // declara un HeatModule de 1000 °C sobre un soporte extra; los
                // dos tienen la misma masa y el mismo impacto.
                CrashTolerance = 5.5,
            },
            // ---------------------------------------------------------------
            // Globo aerostático. Es la pieza que la referencia llama `Balloon`
            // (`modulo de globo`) y que en ORS no existía:
            // sustenta en atmósfera y no en el vacío.
            //
            // Los valores del módulo de la referencia que sí están en su fuente son
            // los del cálculo, no los de la pieza: `areaToVolume = 20` y
            // `buoyantMultiplier = 0.4` (modulo de globo.cs:19-21) viven en
            // BalloonRules. La masa, las dimensiones y las tolerancias NO están
            // en
            // radio lo guarda un prefab. Son ELECCIÓN DECLARADA: 0,4 t secas y
            // 2×2 de reja, un globo sonda plegado en el tamaño de un tanque
            // chico; el empuje que rinde (unos 2 t con la densidad de superficie
            // de la Tierra del sistema por defecto) supera su propio peso, pero
            // desde el ítem 398 ya no levanta un núcleo de sonda de 3 t ni una
            // cápsula tripulada de 4 t. Térmico e impacto son los
            // valores por defecto de la pieza chica del catálogo (400 °C y
            // 5,5 m/s), igual que la tubería y el puerto de atraque.
            // ---------------------------------------------------------------
            new()
            {
                Id = "balloon_2x2",
                DisplayName = "Globo 2×2",
                Category = PartCategory.Utility,
                Width = 2, Height = 2,
                DryMass = 0.4,
                HeatTolerance = 400,
                CrashTolerance = 5.5,
            },
            new()
            {
                Id = "heat_shield_2x1",
                DisplayName = "Escudo térmico 2×1",
                Category = PartCategory.Utility,
                Width = 2, Height = 1,
                // Masa de la referencia: Heat_Shield_Name #716, `width * 0.25` con
                // el ancho serializado 2 = 0,5 t. La
                // gemela #721 pesa 1,25 t.
                DryMass = 0.5,
                // Original: Heat_Shield_Name #716 y #721: 6000 °C e impacto
                // alto (12,5 m/s). La tolerancia alta es lo que hace que un
                // reingreso sea sobrevivible.
                HeatTolerance = 6000,
                CrashTolerance = 12.5,
            },
            new()
            {
                Id = "landing_leg",
                DisplayName = "Pata de aterrizaje",
                Category = PartCategory.Utility,
                Width = 1, Height = 2,
                // Masa de la referencia: Landing_Leg_Name #481, 0,5 t
                //. La gemela #482 pesa 0,75 t; el
                // catalogo cita la #481.
                DryMass = 0.5,
                // Original: Landing_Leg_Name #481 y #482, impacto alto
                // (12,5 m/s) y sin HeatModule (400 °C). Ya no es la pieza más
                // tolerante: la referencia reparte el nivel alto entre patas,
                // escudos y estructuras.
                CrashTolerance = 12.5,
            },
            new()
            {
                Id = "battery_1x1",
                DisplayName = "Batería 1×1",
                Category = PartCategory.Utility,
                Width = 1, Height = 1,
                // Masa de la referencia: Battery_Name #828, `width * 0.5` con el
                // ancho serializado 1 = 0,5 t.
                DryMass = 0.5,
                // Una bateria almacena; no genera. La generacion viene de la
                // capsula y del nucleo de sonda.
                PowerStorage = 120.0,
                // Original: Battery_Name #827 y #828, impacto medio (5,5 m/s).
                CrashTolerance = 5.5,
            },
            // ---------------------------------------------------------------
            // Módulo de base. Es una pieza NUEVA del proyecto y no existe en el
            // juego de referencia, que no tiene bases: todos sus valores son
            // ELECCIÓN DECLARADA y están anotados como tales, igual que el globo
            // y la tubería. No se copia ningún dato de la referencia porque no hay
            // fila que copiar.
            //
            // La pieza es inerte en vuelo: no empuja, no almacena recursos y no
            // genera energía. Su único efecto es habilitar el anclaje
            // (BaseRules), que la reconoce por el prefijo del id y la categoría
            // Utility, de modo que el enum PartCategory no cambia.
            //
            // Elección de los valores:
            // - 2×2 es un hábitat: en 1×1 no cabe nada que se distinga de un
            //   adorno.
            // - 1,8 t secas queda entre la batería (0,08 t) y la cápsula (4 t):
            //   un módulo pesado que se nota en el descenso, sin dominar la nave.
            // - 400 °C es la tolerancia térmica por defecto de la pieza chica del
            //   catálogo (sin HeatModule en la referencia, según la cabecera).
            // - 12,5 m/s es el nivel de impacto alto, el de la pata de aterrizaje:
            //   es la pieza que queda en el suelo y tiene que aguantar el apoyo.
            //
            // Cobertura: CoverageRules.IsShroud la trata como tapa porque no es
            // tanque, motor ni separador. El comportamiento se conserva a
            // propósito y se fija con una prueba (`BasePartTests`): una pieza
            // sólida de 2×2 encima de una tobera es una tapa de verdad, y sólo
            // los motores consultan la cobertura.
            //
            // Precio: no se toca BasePrice. Utility ya tiene base, así que
            // CareerRules.PriceOf da 100 + 10 × 1,8 = 118 créditos.
            // ---------------------------------------------------------------
            new()
            {
                Id = "base_core_2x2",
                DisplayName = "Módulo de base 2×2",
                Category = PartCategory.Utility,
                Width = 2, Height = 2,
                DryMass = 1.8,
                HeatTolerance = 400,
                CrashTolerance = 12.5,
            },
            new()
            {
                Id = "docking_port_1x1",
                DisplayName = "Puerto de atraque 1×1",
                Category = PartCategory.Docking,
                Width = 1, Height = 1,
                // Masa de la referencia: Docking_Port_Name #132, `width * 0.2` con
                // el ancho serializado 1 = 0,2 t.
                DryMass = 0.2,
                // Original: Docking_Port_Name #132, impacto medio (5,5 m/s).
                CrashTolerance = 5.5,
            },
        };

        // Se añade después de las definiciones existentes para no reordenar sus identificadores.
        parts.Add(CentralRecoveryModule.FromStandard(parts.Single(p => p.Id == "parachute_2x1")));

        foreach (var part in parts)
        {
            if (Map.ContainsKey(part.Id))
            {
                throw new InvalidOperationException($"Id de pieza duplicado en el catálogo: {part.Id}");
            }

            Map[part.Id] = part;
        }

        return parts.ToArray();
    }
}
