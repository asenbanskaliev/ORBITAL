# Diseño de bases planetarias (M7)

Documento de diseño, previo a la implementación. Es el único hueco de mecánica de
todo el plan (`PLAN.md`, sección M7; `TODO.md`, ítem 61). Al momento de escribirlo
no existía módulo, pieza ni prueba: buscar `Station`, `Colony` u `Outpost` sobre
`src/Ors.Core` y `game/Scripts` no devolvía nada *(afirmación histórica: al
29/11/2026 ya existen el módulo de base, la bandera y las reglas de anclaje; ver
§7 y la sección «Estado al 29/11/2026»)*. Lo que sí existía es atraque y fusión de
naves (`Physics/DockingRules.cs`, `Physics/VesselMerge.cs`, `DockingTests`), que
sirve para una estación orbital y **no** para una base sobre la superficie.

Regla de este documento: todo lo que se promete tiene que poder medirse con lo que
el núcleo ya sabe hacer. Lo que no, se nombra como trabajo previo y queda afuera.

> **Este documento no se reescribe: se anota.** El diseño se conserva tal como se
> decidió, porque las decisiones y sus motivos siguen siendo válidos. La
> implementación avanzó y en varios puntos ajustó el texto original. Cada
> corrección está marcada en el lugar con **«Corrección de implementación»** y deja
> visible la afirmación original. Cuando el código contradijo al diseño, ganó el
> código. El estado consolidado, con archivo y línea, está en §7 y en la sección
> final.

## 1. Qué es una base

**Decisión: una base es una nave apoyada que se ancla.** No es un objeto nuevo del
mundo, no es una pieza que se despliega en varias piezas, no es una estructura sin
nave. Es la misma `Vessel` de siempre, en `FlightMode.Landed`, con una bandera
`IsAnchored` encendida y con un módulo de base unido a la estructura.

### Alternativas evaluadas

**A. Un objeto nuevo del mundo (`BaseSite`) con su propio guardado, su propia
colisión y su propio dibujo.** Es lo que hace un juego con bases de verdad. Cuesta
todo lo que P16 midió para partir el cuerpo rígido: el modo rieles asume una
trayectoria por cuerpo, el guardado serializa una nave con su posición y su
actitud, y `VesselFleet` avanza simuladores. Un objeto nuevo obliga a duplicar
posición, actitud, contacto, persistencia y render antes de escribir una regla de
juego. No hay nada en el núcleo que lo sostenga.

**B. Una pieza que se despliega en una estructura de varias piezas.** Requiere que
la nave pueda *crear* piezas en vuelo: hoy la única vía es `Vessel.AddPart`, que
arma una pieza con su definición y su celda, no un despliegue con transición,
consumo ni validación de espacio. Además multiplica el problema de cobertura de
`CoverageRules` y el de masa: una pieza que se convierte en cinco cambia el centro
de masa de un cuerpo apoyado que el simulador da por congelado.

**C. La nave se apoya, se ancla y listo.** Se elige **C**.

La justificación es que el simulador ya tiene, probado, cada eslabón de C:

| Eslabón | Dónde ya existe |
| --- | --- |
| Cuerpo rígido con masa, centro de masa e inercia | `Physics/RigidBody2D.cs`, `Vessel.RecalculateMassProperties` |
| Rejilla de piezas de 1 m con conectividad y validación | `Parts/PartStructure.cs`, `Vessel.Validate` |
| Apoyo sobre el terreno que congela la nave | `FlightSimulator.StepOnce` → `FlightMode.Landed`, velocidad a cero y `Warp.Reset` |
| Cada nave de la flota se guarda y se restaura con su modo | `Persistence/FleetSave.cs`, `SaveGame.Mode` |
| Estado de juego escrito sobre la nave desde la capa de juego | `Vessel.HasControl` (documentado justo así) |

Lo único nuevo es una bandera y una regla; nada de física nueva. Es el mismo
criterio con el que P16 eligió «cuerpo rígido + daño por pieza» en lugar de «un
cuerpo por componente»: no es un atajo, es la parte de A que hace falta.

### Consecuencia de la decisión

Una base ocupa un lugar en la flota, como una nave. Se guarda porque la flota se
guarda. Si no hay flota guardada, no hay base: no existe una base sin nave, y eso
se declara en la sección 4.

## 2. Qué aporta al jugador

Tres aportes, cada uno con su medición. Los tres se pagan con cosas que el núcleo
ya cuenta: toneladas, integridad y unidades de batería.

| Aporte | Qué hace | Cómo se mide |
| --- | --- | --- |
| **Reabastecer** | Mueve combustible de los tanques de la base a los de una nave apoyada cerca, y en el sentido inverso con la misma primitiva. | Toneladas movidas y conservación exacta: lo que pierde un lado lo gana el otro (tolerancia 1e-9). Se rechaza con motivo cuando no hay cercanía, cuando el tanque de origen está vacío o cuando el destino está lleno. |
| **Reparar** | Restaura la `Integrity` de las piezas unidas de la nave visitante, a ritmo fijo, pagando con la batería de la base. | Dos números observables a la vez: integridad antes y después (0 a 1) y unidades de batería gastadas. Sin batería, la integridad no cambia y hay motivo. |
| **Punto de servicio persistente** | La base sigue existiendo, anclada, en el mismo cuerpo y en la misma posición, después de guardar y cargar; y es el ancla de los dos aportes anteriores. | Ida y vuelta por `FleetSaveService`: `IsAnchored` conservado, `Mode` conservado, cuerpo y posición dentro de 1e-6. Y `CanServe` responde verdadero solo dentro del radio. *(La posición y el cuerpo los mide el autotest de escena; `BaseSaveTests` afirma la bandera, el modo, el cuerpo y también el ángulo: `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`.)* |

> **Estado al 29/11/2026.** Los tres aportes están implementados como reglas
> probadas **y los tres se disparan desde el juego**: el Alt + clic sobre el módulo
> de base ofrece anclar, soltar, reabastecer y reparar, y elige una sola de las
> cuatro según el estado de la nave y de la visitante
> (`Parts/ActivationZone.cs:329-352`). La tabla mide el contrato de las reglas; el
> detalle de qué acción ve el jugador y cuándo está en «Qué puede hacer hoy el
> jugador».
>
> *(La redacción anterior de este párrafo decía que ninguno de los tres aportes se
> podía disparar desde el juego y que no existía acción de vuelo de reabastecer ni
> de reparar. Dejó de ser cierto cuando la zona del módulo ganó las dos acciones de
> servicio; se conserva como registro de lo que se creía al cerrar la unidad 7.)*

### Lo que no aporta, y por qué

| Aporte tentador | Estado | Motivo concreto |
| --- | --- | --- |
| **Oxígeno a la tripulación** | **Trabajo previo** | `CrewMember.ConsumeOxygen` solo descuenta cuando `State == OnEva`; adentro, el comentario de `EvaRules.Advance` dice que «el oxígeno lo aporta la cabina», y esa cabina no existe como tanque. `EvaRules.Refuel` repone la mochila **sin descontar nada** de la nave, y lo declara como simplificación a cerrar en la fase de recursos. Una base no puede dar oxígeno sin antes modelar soporte vital por nave: otro diseño, no una línea. |
| **Punto de atraque real en superficie** | **Trabajo previo** | `DockingRules.CanDock` exige que los ejes de los dos cuerpos difieran en π ± 10° y que los puertos estén a 2 m. Dos naves **apoyadas y derechas** tienen ángulos casi iguales, así que nunca cumplen: la regla está pensada para acoplarse morro con morro en órbita. Además `DockingRules.Ports` usa el centro de la pieza y no su orientación, de modo que no hay forma de decir «este puerto mira hacia arriba». Servir a un lander por atraque exige darle orientación al puerto y una regla nueva. No entra. |
| **Ensamblar módulos en la superficie** | **Bloqueado por dos defectos conocidos** | Ver sección 6, riesgos 1 y 2. |

En consecuencia, la base de la v1 **no es un puerto de atraque**: es un punto de
servicio por cercanía. La nave visitante no se fusiona con la base; se le presta
combustible y se la repara desde el suelo. Decirlo así, y no como «atraque», evita
prometer algo que la regla de atraque no puede cumplir en el suelo.

## 3. Cómo se construye

**Se lleva y se apoya.** No hay despliegue, no hay ensamblaje obligatorio y no hay
coste de carrera al anclar.

1. El jugador arma en el editor una nave de descenso que incluye un **módulo de
   base** (`base_core_2x2`), un módulo de mando y, si quiere reparar, una batería.
2. La lleva al cuerpo, la aterriza y la deja apoyada.
3. Toca el módulo de base y elige **Anclar base**. La base queda definida.
   *(Implementado en la unidad 3: el toque es **Alt + clic izquierdo** sobre la
   pieza en la vista de vuelo, gesto que `game/Scripts/Main.cs:441-445` reconoce; la
   zona se busca en `:707`, la acción se ejecuta en `:710` y el motivo se muestra en
   `:712`.)*
4. Una segunda nave aterriza a menos de 5 m y recibe servicio con el mismo Alt +
   clic sobre el módulo: la zona ofrece **«Reparar desde base»** si la visitante
   tiene piezas unidas dañadas y **«Reabastecer desde base»** si está sana
   (corrección de implementación más abajo).

> **Corrección de implementación (confirmada por la unidad 3).** El diseño decía
> solo «la zona ofrecida por el módulo de base». El código agregó una condición
> que el diseño no escribía y que resultó ser la que hace observable el rechazo:
> **la zona se ofrece aunque `BaseRules.CanAnchor` vaya a rechazar la acción**. En
> vuelo, en el agua o sin módulo de mando, el jugador ve «Anclar base» y al
> activarla recibe el motivo exacto de la regla en vez de un silencio. La única
> excepción es el módulo **desprendido o con `Integrity == 0`**, que no ofrece
> zona porque no puede sostener una base. Evidencia:
> `Parts/ActivationZone.cs:329-352` (la zona alterna «Anclar base» / «Soltar base»
> según `Vessel.IsAnchored` y, desde las acciones de servicio, también repara y
> reabastece) y `tests/Ors.Core.Tests/BaseActionTests.cs:104-118`
> (`SinMando_NoSePuedeAnclar`: la zona existe y el motivo es «la estructura no
> tiene módulo de mando»). Las líneas citadas en la primera redacción (`:179-188`)
> ya no identifican la zona: hoy ese tramo, en `ActivationZone.cs`, es el comentario
> del radio del anillo de gravedad, y la zona se arma en `:329-352`.

> **Corrección de implementación (pasos 3 y 4, 29/11/2026).** El paso 4 decía que no
> se podía ejecutar desde la interfaz; ya se puede. La zona del módulo resuelve
> **cuatro acciones** con el mismo toque y elige una sola según el estado
> (`Parts/ActivationZone.cs:329-352`): sin anclar ofrece **Anclar base**; anclada y
> con otra nave en el vuelo ofrece **Reparar desde base** si esa nave tiene piezas
> unidas dañadas y **Reabastecer desde base** si está sana; anclada y sin otra nave
> ofrece **Soltar base**. La elección de la visitante y la prioridad entre reparar y
> reabastecer las fija `tests/Ors.Core.Tests/BaseRepairZoneTests.cs` (3 pruebas,
> `:137`, `:166` y `:207`).
>
> El reparto tiene una consecuencia que el diseño no previó: mientras exista una
> segunda nave en la flota, la zona nunca vuelve a ofrecer soltar, ni siquiera si esa
> nave está en otro cuerpo o fuera de alcance. Se corrigió el 29/11/2026: la zona ahora exige una visitante atendible (CanServe) y sin cliente válido vuelve a ofrecer soltar.

### La pieza

Una sola pieza nueva, inerte en vuelo:

| Campo | Valor | Por qué |
| --- | --- | --- |
| `Id` | `base_core_2x2` | Convención de prefijo, como `AbortRules.IsEscapeSystem` y `ActivationZones.IsFairing`. |
| `Category` | `Utility` | Es hardware que no empuja, junto al paracaídas, el globo, la pata y la batería. Evita tocar el enum `PartCategory`. |
| Tamaño | 2×2 | Un hábitat; no cabe en una celda de 1×1 sin volverse un adorno. |
| `DryMass` | 1.8 t | Más pesado que una batería (0.08 t) y más liviano que una cápsula (4 t). |
| `HeatTolerance` | 400 °C | Valor por defecto de la pieza chica del catálogo. |
| `CrashTolerance` | 12.5 m/s | Es la pieza que queda en el suelo: usa el nivel alto, como la pata de aterrizaje. |

Procedencia: la pieza **no existe** en la referencia medida (que no tiene bases),
así que todos los valores son elección declarada y van anotados como tales en el
catálogo, igual que el globo y la tubería.

> **Corrección de implementación.** El diseño decía que el `Id` con prefijo basta
> para reconocer el módulo, como el carenado y el anillo de gravedad. No alcanzó:
> `BaseRules.IsBaseModule` exige **además** `Category == Utility`
> (`src/Ors.Core/Physics/BaseRules.cs:69-75`), para que un identificador con el
> prefijo `base_core_` en otra categoría no se tome por módulo de base. Los
> valores de la tabla quedan fijados por `tests/Ors.Core.Tests/BasePartTests.cs:22-56`.

Precio: `CareerRules.PriceOf` da `100 + 10 × 1.8 = 118` créditos sin tocar el
`switch` de `BasePrice`, porque `Utility` ya tiene base. El enum no cambia y la
compilación no se rompe; es el único camino que no obliga a decidir un precio
nuevo por categoría.

### Coste de carrera

Ninguno al anclar. El coste es la pieza (118 créditos) y el combustible de llevarla
hasta allí. Se descarta cobrar créditos por anclar: obligaría a que la acción de
anclar tuviera acceso al estado de carrera, y hoy `CareerRules` no conoce ni la
nave ni el vuelo. Si más adelante se quiere premiar «primera base», `CareerRules.Award`
ya existe y es una decisión de producto aparte.

### La trampa de `CoverageRules`

`CoverageRules.IsShroud` dice que tapa **toda** pieza que no sea `FuelTank`,
`Engine` o `Separator`. Un módulo `Utility` de 2×2, entonces, tapa la celda de
arriba. La consecuencia real es más angosta de lo que suena: la cobertura solo se
consulta para **motores** (`Vessel.SetEngines` y `ActivationZones.TryStartEngine`).
Un módulo de base encima de un tanque, un separador o una cápsula no rompe nada;
encima de un motor lo deja sin encender.

**Decisión: se conserva el comportamiento y se documenta**, no se exceptúa. Un
módulo sólido de 2×2 encima de una tobera es una tapa de verdad, y agregar una
excepción sería introducir una mentira física para acomodar una mala colocación. Lo
que sí se agrega es **una prueba que fija ese comportamiento** (criterio 6), para
que nadie lo «arregle» por sorpresa y para que el catálogo lo diga con todas las
letras.

### La trampa de `Attached`

`Attached` es un booleano de conectividad, no una relación de alcance: dos piezas
de la misma nave están unidas o no, sin distancia. `DockingRules` hereda esa
estrechez y valida la distancia solo entre puertos, con un radio de 2 m que ignora
la orientación. Por eso el servicio **no** se cuelga de `Attached` ni del atraque:
se cuelga de una regla propia de cercanía en la superficie, con su propio nombre y
su propio motivo, y no copia la de atraque.

### Reglas nuevas, y por qué no hay una segunda copia

`Physics/BaseRules.cs` con tres grupos, siguiendo el estilo de `DockingRules` y
`ParachuteRules` (una clase estática, condiciones explícitas y motivo en lenguaje
del jugador):

**Anclaje.** `CanAnchor`, `Anchor`, `Release`. Se valida primero y se muta después,
como `TransferBetweenTanks`.

| Condición | Rechazo exacto |
| --- | --- |
| `Mode == Landed` | `la nave tiene que estar apoyada en el suelo para anclarse` |
| No estar en el agua | `una base no se ancla en el agua` |
| Al menos un módulo de base unido con `Integrity > 0` | `hace falta un módulo de base unido e intacto` |
| Al menos un módulo de mando unido | `la estructura no tiene módulo de mando` |

> **Corrección de implementación (orden y alcance de `BaseRules`).** El archivo
> (`src/Ors.Core/Physics/BaseRules.cs`) terminó con **cinco grupos**: anclaje
> (`CanAnchor` `:113`, `Anchor` `:165`, `Release` `:185`), el predicado de daño
> (`HasDamagedParts` `:202`), servicio (`CanServe` `:249`), reabastecimiento
> (`Refuel` `:310`) y reparación (`Repair` `:390`), más dos tipos de resultado
> (`AnchorResult` `:17`, `RepairResult` `:28`). Además el orden de evaluación del
> anclaje se invirtió: el código mira el agua (`:123`) antes que el modo (`:129`),
> para que una nave en el agua reciba el motivo del agua y no el del apoyo, como
> explica el propio comentario. Los cuatro textos de rechazo son exactamente los de
> la tabla.
>
> Las líneas se corrieron dos veces: **+17** cuando `AnchorResult` y `RepairResult`
> entraron arriba del archivo, y después **+21** más abajo de `Release` cuando
> `HasDamagedParts` se extrajo como predicado compartido entre `Repair` y la zona
> del módulo de base. Por eso `CanServe` pasó de `:228` a `:249`, `Refuel` de `:289`
> a `:310` y `Repair` de `:369` a `:390`. Las líneas de anclaje (`:113`, `:165`,
> `:185`) siguen valiendo.

**Servicio.** `CanServe(base, visitante)`:

| Condición | Rechazo exacto |
| --- | --- |
| La base está anclada | `la base no está anclada` |
| Mismo cuerpo central | `la nave visitante está en otro cuerpo` |
| La visitante está apoyada | `la nave visitante no está apoyada en el suelo` |
| Distancia entre centros de masa ≤ `MaxServiceDistance` | `está a {d:0.0} m y el máximo es 5 m` |

`MaxServiceDistance = 5.0` m, número de balance declarado como
`DockingRules.MaxDistance`, no una ley. Con las dos naves en `Landed`, las dos
están a `surfaceRadius` de su ángulo, así que la distancia entre centros de masa es
puramente horizontal y equivale a la separación sobre el suelo: el número significa
lo que parece.

**Servicios.** `Refuel` delega en la primitiva de transferencia (ver abajo);
`Repair` restaura integridad y cobra batería.

> **Corrección de implementación (firmas de servicio).** Las tres reglas de servicio
> toman **`FlightSimulator`**, no `Vessel`: `CanServe(FlightSimulator base,
> FlightSimulator visitante, out string reason)`, `Refuel(base, visitante, importe)`
> y `Repair(base, visitante, segundos)`. El motivo es que las cuatro condiciones no
> viven en la nave: el modo (`Landed`), el cuerpo (`CurrentBody`) y el centro de masa
> (`RigidBody.Position`, que ya es el centro de masa y no hay que buscarlo en la
> rejilla) son datos del vuelo. Con `Vessel` habría que pedir el modo y el cuerpo por
> parámetro aparte: la misma información, peor agrupada y con dos formas de
> olvidarse de uno. La consecuencia es que se sirven **dos vuelos**, y que una pieza
> no puede «tener» un cuerpo.
>
> Además `Repair` **no devuelve `out string` sino `RepairResult`**
> (`IntegrityRepaired`, `PowerSpent`, `Rejection`). Una reparación tiene dos
> magnitudes observables a la vez —cuánto subió la integridad y cuánta batería se
> pagó— y un motivo de texto no las puede expresar; el criterio 4 las pide juntas.
> `Refuel` devuelve el `TransferResult` de la primitiva, igual que
> `DockedTransfer.TryTransfer`, para que el rechazo tenga la misma forma en las dos
> entradas.
>
> **Corrección de implementación (dirección del reabastecimiento).** La tabla de §2
> dice que el combustible se mueve «y en el sentido inverso con la misma primitiva».
> La primitiva lo permite (`Move(visitante, base, …)`), pero **la acción de vuelo no**:
> el toque solo reabastece a la visitante desde la base. `BaseRules` no tiene un
> envoltorio para el sentido inverso y lo declara en el comentario de `Refuel`
> (`:302-305`): se agrega cuando una acción del juego lo pida. Hoy el jugador no puede
> cargar combustible en la base desde otra nave.

### Reutilización obligatoria: la primitiva de transferencia

`DockedTransfer.TryTransfer` mezcla dos cosas: la guarda de atraque y la cuenta
entre dos naves. `Vessel.TransferBetweenTanks` no sirve, porque exige las dos
piezas unidas **a la misma** nave. Si la base implementa su propio movimiento de
combustible, el proyecto queda con dos versiones de la misma cuenta, y una de las
dos va a olvidarse de recalcular la masa.

Plan: extraer `DockedTransfer.Move(origen, destino, recurso, cantidad)` —selección
de tanque, cálculo antes de mutar, recálculo de masa en las dos naves— y dejar
`TryTransfer` como `guarda de atraque + Move`. La base usa `Move` con su propia
guarda. Una implementación, dos entradas. Esto es la unidad 4 del plan.

## 4. Qué NO entra en la primera versión

Explícito, para que nadie lo lea como olvido:

1. **Oxígeno, soporte vital y tripulación en la base.** Necesita un modelo de
   cabina; hoy el oxígeno solo corre en EVA.
2. **Atraque real en superficie.** `DockingRules` exige ejes a π; las dos naves
   apoyadas y derechas no lo cumplen. Sin orientación de puerto por pieza, no hay
   acople.
3. **Ensamblaje de módulos en el suelo.** `VesselMerge` pierde batería, integridad,
   temperatura y gas (ver riesgo 2), y la guarda de atraque tampoco pasa. Una base
   es una nave; dos bases vecinas son dos puntos de servicio, no una base más
   grande.
4. **Minería, ISRU, producción de recursos.** `ResourceId` solo tiene `Fuel` y
   agregar un recurso es el trabajo de P17, no de este.
5. **Colonia, población, crecimiento, contratos y premios por base.**
6. **Apoyo por pieza sobre el terreno.** El apoyo es del centro de masa: las piezas
   que cuelgan por debajo quedan enterradas. Eso ya pasa con cualquier nave
   apoyada y no se corrige acá.
7. **Destrucción de una base.** Dos naves en `Landed` no colisionan
   (`VesselCollision.CanCollide` exige `Physics`) y una nave apoyada no recibe
   calor de reingreso. En la v1 una base anclada es indestructible.
8. **Bases sin flota.** Si la partida no guarda la flota, la base no existe: es una
   nave más de `FleetSaveService`.
9. **Interfaz de base** (panel, lista de bases, marcador en el mapa, menú de acciones
   por pieza). La v1 llega hasta las cuatro acciones de la zona del módulo y las
   reglas; el HUD muestra el nombre de la acción y el motivo del rechazo, y la base no
   tiene un indicador permanente más allá de eso.

## 5. Criterios de aceptación

Seis criterios de núcleo, cada uno con su prueba y su archivo, más un autotest de
escena. Todos se escriben antes de la implementación (rojo primero) salvo el 6,
que fija comportamiento existente.

| # | Criterio | Prueba | Archivo | Estado |
| --- | --- | --- | --- | --- |
| 1 | **Solo se ancla una nave apoyada, con módulo de base y mando.** En vuelo, en el agua o sin módulo, se rechaza con el motivo exacto y no se toca la nave. | `BaseAnchorTests.UnNaveEnVueloNoSeAncla`, `UnaBaseEnElAguaNoSeAncla`, `SinModuloDeBaseNoSeAncla`, `UnaNaveApoyadaConBaseYMandoSeAncla` | `tests/Ors.Core.Tests/BaseAnchorTests.cs` | **Cumplido** (unidad 1). Los cuatro nombres coinciden con el diseño; las pruebas están en `BaseAnchorTests.cs:87`, `:107`, `:124` y `:158` |
| 2 | **El servicio exige cercanía en el mismo cuerpo y con la visitante apoyada.** A 3 m responde verdadero; a 6 m, falso con `está a 6.0 m y el máximo es 5 m`; en otro cuerpo o sin anclar, falso. | `BaseServeTests.SinAnclar_LaBaseNoDaServicio`, `ConBaseAncladaYCercana_SeReabasteceElCliente`, `FueraDeAlcance_NoSeReabastece`, `LaZonaOfreceReabastecerConBaseAncladaYCercana`, `LaNaveVisitanteEnOtroCuerpo_EsRechazada`, `LaNaveVisitanteEnVuelo_EsRechazada`, `SinCombustibleEnLaBase_NoSeMueveNada` | `tests/Ors.Core.Tests/BaseServeTests.cs` | **Cumplido** (unidad 5, cerrado con las acciones de servicio). Doce pruebas en el archivo; las de este criterio están en `:135` (sin anclar), `:160` (a 3 m se reabastece), `:248` (a 6 m, motivo exacto), `:266` (la zona ofrece reabastecer y llena el tanque), `:510` (otro cuerpo), `:545` (visitante en vuelo) y `:584` (base sin combustible). Las dos ramas que faltaban ya tienen prueba y `TODO.md` ítem 68 está cerrado |
| 3 | **Reabastecer conserva la masa y respeta capacidades.** Mover 1 t resta 1 t al origen y suma 1 t al destino (1e-9); pedir de más mueve solo hasta el hueco; sin servicio, no se mueve nada y los dos tanques quedan iguales. | `BaseServeTests.ConBaseAncladaYCercana_SeReabasteceElCliente`, `ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco`, `SinAnclar_LaBaseNoDaServicio`, `SinCombustibleEnLaBase_NoSeMueveNada`, `LaZonaOfreceReabastecerConBaseAncladaYCercana` | `tests/Ors.Core.Tests/BaseServeTests.cs` | **Cumplido** (unidad 5, cerrado con las acciones de servicio). Conservación, recálculo de masa y de centro de masa de las dos naves en `:160`; «sin servicio no se mueve nada» en `:135` y `:248`; origen vacío en `:584`; la acción de la zona llena el tanque hasta la capacidad y deja el motivo de la primitiva cuando ya no hay nada que dar, en `:266`. El recorte al hueco tiene prueba propia y por el borde: `ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco` (`:207`) deja un hueco de 0.1 t en el destino, pide 1 t y afirma que se mueven exactamente 0.1 t sin pasar la capacidad; la primitiva conserva el caso general en `DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` (`:151`). Verificado por mutación: quitar el recorte al hueco en `DockedTransfer.Move` la pone en rojo |
| 4 | **Reparar cuesta batería y no resucita piezas desprendidas.** Con integridad 0.4 y 10 s, queda 0.6 y la batería baja exactamente 2 unidades; una pieza con `Attached = false` sigue rota; sin batería, la integridad no cambia y hay motivo. | `BaseRepairTests.ConBaseAncladaYEnergia_LaPiezaDanadaSeRepara`, `NoSeReparaUnaPiezaDesprendida`, `SinEnergiaEnLaBase_NoSeRepara`, `UnaNaveIntacta_NoConsumeEnergia`, `DosPiezasDanadas_SeReparaPrimeroLaMasDanada` | `tests/Ors.Core.Tests/BaseRepairTests.cs` | **Cumplido** (unidad 6, con el orden de reparación cerrado el 29/11/2026). `:104` (0.4 → 0.6 y 120 → 118 unidades), `:248` (desprendida), `:138` (sin energía), `:162` (intacta) y `:180` (orden entre dos piezas dañadas) |
| 5 | **La base sobrevive guardar y cargar.** Ida y vuelta de una flota base + nave: `IsAnchored`, `Mode = Landed`, cuerpo, posición y ángulo dentro de 1e-6. Un JSON sin el campo carga sin anclar (aditivo, sin subir la versión). | `BaseSaveTests.UnaNaveAnclada_SeGuardaAncladaYSeCargaAnclada`, `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`, `UnaPartidaSinElCampo_AbreConLaNaveSinAnclar`, `LaFlotaConservaElAnclajeDeCadaNave` | `tests/Ors.Core.Tests/BaseSaveTests.cs` | **Cumplido entero** (unidad 2, cerrado el 29/11/2026). `BaseSaveTests` fija bandera, `Mode`, cuerpo y ángulo (`:108` `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`, 0.375 rad con tolerancia 1e-6); la posición la mide el autotest de escena (`SelfTest.Base.cs:135-152`). La prueba del ángulo se verificó por mutación: forzar `Angle = 0` en la carga la pone en rojo |
| 6 | **La pieza entra al catálogo y a la carrera sin tocar el enum, y la cobertura documentada no cambia.** `base_core_2x2` es `Utility` 2×2 de 1.8 t; `PriceOf` = 118; `Buy` rechaza sin fondos y acepta con 1200. Un módulo de base sobre un motor lo deja tapado (comportamiento fijado a propósito). | `BasePartTests.LaPiezaExisteYSePagaComoUtility`, `LaBaseEncimaDeUnMotor_LoDejaSinEncender` | `tests/Ors.Core.Tests/BasePartTests.cs` | **Cumplido** (unidad 1). `BasePartTests.cs:22` y `:59` |

> **Corrección de implementación (criterio 5).** El diseño nombraba dos pruebas de
> persistencia con nombres que se descartaron al escribirlas: `LaBaseSobreviveLaIdaYVuelta`
> y `UnaFlotaSinElCampoNoAnclaNada` **no existen**. La unidad 2 escribió tres pruebas
> y separó los dos casos que el diseño mezclaba: una nave sola (versión 2 intacta y
> campo ausente cuando no está anclada), una partida vieja escrita a mano sin el
> campo, y la flota con una nave anclada y otra suelta. Ver §7, unidad 2.
>
> Además, el criterio pedía cuerpo, posición y ángulo dentro de 1e-6 y, al cerrar la
> unidad 2, la prueba **no afirmaba posición ni ángulo**: afirmaba `Version`,
> `IsAnchored`, `Mode` y, en la partida vieja, el cuerpo (`BaseSaveTests.cs:164`).
> Eso quedó anotado como hueco verificable del criterio 5, no como cumplido entero.
>
> **Corrección de implementación (criterio 5, cerrado el 29/11/2026).** El ángulo ya
> tiene aserción: `BaseSaveTests.UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`
> (`:108`) ancla una nave a 0.375 rad, la guarda y la carga, y compara
> `RigidBody.Angle` con tolerancia 1e-6. El ángulo se guardaba desde antes
> (`SaveGame.cs:362` en `Capture` y `:547` en `Load`); lo que faltaba era la
> aserción. Verificado por mutación: forzar `Angle = 0` en la carga deja la prueba en
> rojo. Con eso el criterio 5 queda cumplido entero, repartido en dos capas: el
> ángulo en `BaseSaveTests` y la posición en el autotest de escena.


Y el cierre de escena:

| # | Criterio | Autotest | Archivo | Estado |
| --- | --- | --- | --- | --- |
| 7 | **De punta a punta.** Un lander con módulo de base, mando y batería aterriza en suelo seco, se ancla, un segundo lander se apoya a 3 m, se reabastece y se repara; imprime los números y termina en `BASETEST OK`. | `RunBaseTest`, bandera `--base-test` | `game/Scripts/SelfTest.cs` | **Cumplido** (unidad 7, ampliado con las acciones de servicio). `RunBaseTest` está en `SelfTest.Base.cs:49` y la bandera en `SelfTest.cs:101-103`; recorre escena → anclaje → guardado → carga → **reparación** → **reabastecimiento** → rechazo por distancia → suelta, y termina en `BASETEST OK` (`SelfTest.Base.cs:322`). El tramo de suelta usaba la variante sin flota, que no es la del jugador: se corrigió el 29/11/2026 y hoy suelta por la variante con flota, contada por `via_flota` (ítem 73 al final) |

> **Estado de los criterios al 29/11/2026:** los siete están cubiertos por prueba.
> 1, 4, 6 y 7 cumplidos enteros; 2 y 3 cumplidos enteros desde que la zona del
> módulo ganó las acciones de servicio (las dos ramas de `CanServe` que faltaban ya
> tienen prueba y `Refuel` se ejerce por la acción del jugador); 5 cumplido entero
> desde el 29/11/2026: el ángulo lo fija
> `UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` y la posición la mide el
> autotest de escena. Los tres huecos de prueba que quedaban declarados —orden de
> reparación, recorte al hueco del destino y ángulo al guardar y cargar— están
> cerrados, cada uno con su prueba y su mutación. Los nombres de prueba escritos en
> este documento son los del plan: la mitad se descartó al implementar y la tabla ya
> cita los nombres reales.
>
> **Corrección de implementación (criterio 7).** El criterio pedía un segundo lander
> a 3 m que se reabasteciera y se reparara. La primera redacción de `RunBaseTest`
> (`game/Scripts/SelfTest.Base.cs:49-325` por entonces) hacía otra cosa, más corta:
> armaba la nave, la dejaba caer en la Luna, anclaba, guardaba y cargaba, y soltaba,
> sin segunda nave ni servicio, porque esas reglas no tenían acción de vuelo y
> llamarlas desde el autotest habría sido el atajo que el criterio quería evitar.
> Eso dejó de ser cierto cuando las acciones de servicio entraron: hoy el autotest
> crea la visitante, la apoya a 3 m, repara por la zona, reabastece por la zona,
> comprueba el rechazo por distancia a 6 m y suelta (`:154-317`). El detalle está
> en §7, unidad 7.

Criterio 3 depende de la unidad 4: la prueba se escribe contra `BaseRules.Refuel` y
falla por ausencia de regla, no por ausencia de primitiva.

## 6. Riesgos y decisiones abiertas

1. **El atraque no sirve en el suelo (riesgo aceptado).** `DockingRules` exige π de
   diferencia de ejes ± 10°. Es una decisión de diseño que necesita respuesta del
   usuario: *¿el puerto gana orientación por pieza (`PartDefinition.PortDirection`)
   para permitir acople en superficie, o la base se queda como punto de servicio por
   cercanía?* Recomendación: quedarse con cercanía en v1; la orientación de puerto es
   un cambio de catálogo y de tres pruebas de atraque a la vez, para un beneficio que
   el reabastecimiento por cercanía ya cubre.
2. **`VesselMerge` pierde estado por pieza (defecto latente, no de este diseño).**
   Solo copia `Fuel`, `EngineOn` y `ParachuteDeployed`; la batería, la integridad, la
   temperatura y el gas del globo se pierden al fusionar. Hoy no se nota porque el
   atraque orbital no se usa para nada que dependa de la carga. Si alguna vez se
   quiere ensamblar en superficie, esto se corrige y se prueba **antes**.
3. **Sin colisión entre naves apoyadas (riesgo aceptado).** `VesselCollision.CanCollide`
   exige `FlightMode.Physics` en las dos, así que un lander puede «aterrizar dentro»
   de la base sin que nada lo note. Mitigación de v1: ninguna; se declara. Mitigación
   futura: resolver contactos entre apoyadas, que es trabajo de P16 ampliado.
4. **Cobertura: la base tapa la celda de arriba.** Se conserva y se prueba. Si el
   usuario prefiere una excepción, el cambio es una línea en `CoverageRules.IsShroud`
   más un caso en el criterio 6, y el costo es que la excepción miente sobre la
   física de una pieza sólida.
5. **El apoyo es del centro de masa.** Una base ancha se entierra visualmente. No se
   corrige acá; depende del contacto por pieza, que P16 resolvió solo para daño.
6. **Una base es indestructible en v1.** Aceptado mientras el aporte sea servicio y
   no combate. Si se quiere riesgo, hace falta contacto entre apoyadas y daño por
   proximidad: otro diseño.
7. **`IsAnchored` vive en `Vessel`, que es modelo físico.** Precedente explícito:
   `HasControl` es una bandera de juego escrita por la capa de juego en la nave. Se
   elige lo mismo por tres razones: `Clone` la copia sin tocar nada, el guardado la
   escribe como campo aditivo de la nave, y la regla que la usa ya tiene el simulador
   a mano. Si algún día una base crece en varias naves, el estado se mueve a un
   `BaseSite` y este campo queda como alias, igual que `Fuel` quedó como alias de P17.
8. **Decisión del usuario sobre el alcance del servicio.** `MaxServiceDistance = 5.0`
   m y la reparación solo de piezas unidas son elecciones de balance. *¿Alcanza con
   reparar lo que sigue unido, o se espera poder volver a montar una pieza
   desprendida?* Lo segundo no se puede sin una capacidad nueva del núcleo (reinsertar
   una pieza en una celda y validar la estructura): recomendación, dejarlo afuera.
9. **Números de balance nuevos.** `MaxServiceDistance = 5.0`,
   `RepairIntegrityPerSecond = 0.02` y `RepairPowerPerIntegrity = 10.0`. Son perillas,
   no leyes, y van documentadas como tales, como `ImpactDamageFactor` o
   `PropulsionBurnRate`. Con un núcleo de sonda (0.5 unidades/s) una base repara
   0.05 de integridad por segundo de generación pura; con batería de 120 unidades,
   12 puntos de integridad antes de esperar.

> **Corrección de implementación (balance de la reparación).** Este párrafo mezcla
> dos cuentas que no cierran entre sí. Manda el criterio 4, que es una aserción
> ejecutable, y la prosa se anota como estimación descartada:
>
> - La prosa deriva **0.05 de integridad por segundo** de dividir la generación que
>   ella misma da para un núcleo de sonda (0.5 unidades/s) por 10 unidades por punto.
>   El criterio 4 pide 0.2 de integridad en 10 s, o sea **0.02 por segundo**. Se
>   implementó **0.02** (`BaseRules.RepairIntegrityPerSecond`, `:337`) y lo fija
>   `BaseRepairTests.ConBaseAncladaYEnergia_LaPiezaDanadaSeRepara` (`:105-127`). El
>   0.05 no existe en el código: era el techo que permitiría la generación durante un
>   servicio continuo, no lo que la base entrega en una llamada.
> - «12 puntos de integridad» con 120 unidades solo se sostiene leído como **12
>   piezas enteras** (120 ÷ 10 unidades por 1.0 de integridad), que es lo que hace
>   `RepairPowerPerIntegrity = 10.0` (`:346`). Leído como doce puntos porcentuales
>   (0.12) contradice el mismo criterio, que cobra 2 unidades por 0.2.
>
> Regla para el próximo ajuste: el número que afirma una prueba es el contrato y la
> prosa de balance es una estimación; si discrepan, se corrige la prosa.
10. **No hay premio de carrera por la primera base.** `CareerRules.Award` existe; ligarlo
    a un evento de base es una decisión de producto que no se toma en este documento.

## 7. Plan de implementación en unidades pequeñas

Cada unidad es una rama, deja `dotnet test` en verde y no depende de la siguiente
para compilar. La primera es la que se puede hacer sola sin tocar nada existente de
forma observable.

| # | Unidad | Archivos | Por qué no rompe nada | Estado al 29/11/2026 |
| --- | --- | --- | --- | --- |
| **1** | **Pieza y anclaje.** `base_core_2x2` en el catálogo; `Vessel.IsAnchored` (con `Clone`); `BaseRules.CanAnchor/Anchor/Release`; criterios 1 y 6. | `Parts/PartCatalog.cs`, `Parts/Vessel.cs`, `Physics/BaseRules.cs`, `tests/Ors.Core.Tests/BasePartTests.cs`, `tests/Ors.Core.Tests/BaseAnchorTests.cs` | Nadie lee `IsAnchored`; la pieza es inerte; `SaveAllPartsTests` fija el tamaño del catálogo en `CatalogSize` y **hay que actualizarlo cuando entra una pieza**, mientras que `PartLibraryTests` compara por `All.Count`. `BasePrice` no cambia: `Utility` ya tiene precio. | **Cerrada** |
| 2 | **Persistencia del anclaje.** `VesselSave.Anchored` (`bool?`, aditivo como `Power`) — *el campo real se llama `IsAnchored`; ver evidencia*; `Capture` y `Load`; criterio 5. | `Persistence/SaveGame.cs`, `tests/Ors.Core.Tests/BaseSaveTests.cs` | Campo opcional: sin él la nave carga sin anclar, que es exactamente lo que era. No sube la versión del formato. | **Cerrada** |
| 3 | **Acción de anclar en vuelo.** `ActivationAction.AnchorBase` y `ReleaseBase`, dos casos en el `switch` de `ActivationZones.TryActivate`, y la zona ofrecida por el módulo de base. | `Parts/ActivationZone.cs`, `tests/Ors.Core.Tests/BaseActionTests.cs` (el plan decía `BaseAnchorTests.cs`) | El `switch` tiene `_ => RejectUnknown`; las zonas de las demás piezas se resuelven antes en la cadena y no cambian. | **Cerrada** |
| 4 | **Extraer la primitiva de transferencia.** `DockedTransfer.Move`; `TryTransfer` = guarda + `Move`. | `Physics/DockedTransfer.cs` | Es un refactor con red: las cinco pruebas de `DockedTransferTests` quedan verdes **sin editarlas**. | **Cerrada** |
| 5 | **Servicio y reabastecimiento.** `BaseRules.CanServe` y `Refuel` (usa `Move`); criterios 2 y 3. | `Physics/BaseRules.cs`, `tests/Ors.Core.Tests/BaseServeTests.cs` (el plan decía `BaseServiceTests.cs` y `BaseRefuelTests.cs`) | Regla nueva y primitiva ya probada; no toca el bucle de simulación. | **Cerrada, con acción de vuelo.** 7 pruebas en `BaseServeTests`; la zona ofrece «Reabastecer desde base» y `ActivationAction.RefuelFromBase` la ejecuta. `TODO.md` ítem 68 está cerrado |
| 6 | **Reparación.** `BaseRules.Repair` con batería; criterio 4. | `Physics/BaseRules.cs`, `tests/Ors.Core.Tests/BaseRepairTests.cs` | Idem: se llama desde la capa de juego, no desde `Advance`. | **Cerrada, con acción de vuelo.** 6 pruebas en `BaseRepairTests` *(decía 4; el archivo tiene seis `[Fact]` al 29/11/2026)* y 3 en `BaseRepairZoneTests`; devuelve `RepairResult`, un toque repara 0.2 y cuesta 2 unidades. `TODO.md` ítem 69 está cerrado |
| 7 | **Cierre de escena y documentación.** `--base-test`; `docs/MANUAL.md` §4.8 y §1.7; `PLAN.md` (M7 y «qué sigue abierto»); `TODO.md` 61; `PRUEBAS.md`; `PROGRESO.md`. | `game/Scripts/SelfTest.cs`, documentación | Solo agrega una bandera de autotest y texto. | **Cerrada en el autotest; la documentación sigue atrasada.** El autotest cubre anclaje, guardado, carga, reparación, reabastecimiento, rechazo por distancia y suelta (esta última usaba la variante sin flota; desde el 29/11/2026 suelta por la variante con flota, ver ítem 73). `PLAN.md`, `MANUAL.md`, `PRUEBAS.md` y `PROGRESO.md` no describen el estado de las unidades 5 a 7 |

### Evidencia por unidad

**Unidad 1 — cerrada.** Pieza `base_core_2x2` en `src/Ors.Core/Parts/PartCatalog.cs:613-622`
(`Utility`, 2×2, 1,8 t, 400 °C, 12,5 m/s; `CareerRules.PriceOf` = 118 porque
`StartingFunds = 1200`, `Career/CareerRules.cs:52`). Bandera `Vessel.IsAnchored`
en `src/Ors.Core/Parts/Vessel.cs:70`, copiada por `Clone` en `:1517`. Reglas en
`src/Ors.Core/Physics/BaseRules.cs`: `IdPrefix` `:62`, `IsBaseModule` `:69`,
`HasIntactBaseModule` `:83`, `CanAnchor` `:113`, `Anchor` `:165`, `Release` `:185`
(las líneas se corrieron +17 al entrar `AnchorResult` y `RepairResult` arriba del
archivo; los números de la primera redacción ya no sirven).
Pruebas: `tests/Ors.Core.Tests/BasePartTests.cs` (2: `:22`, `:59`) y
`tests/Ors.Core.Tests/BaseAnchorTests.cs` (4: `:87`, `:107`, `:124`, `:158`).

> **Corrección de implementación (el catálogo creció).** La advertencia del diseño
> sobre `SaveAllPartsTests` era correcta y se cumplió: el catálogo pasó a **30
> piezas** y `CatalogSize` se actualizó a `30` en
> `tests/Ors.Core.Tests/SaveAllPartsTests.cs:34`, que lo usa en cuatro aserciones
> (`:103`, `:106`, `:122` y `:304`). `PartLibraryTests` no necesitó cambios porque compara
> por `All.Count`. Consecuencia para quien agregue la próxima pieza: si no toca
> `CatalogSize`, `SaveAllPartsTests` falla con un número y no con una pista; el
> arreglo es una línea, y esa línea es intencional.

**Unidad 2 — cerrada.** El campo se llama **`VesselSave.IsAnchored`**
(`src/Ors.Core/Persistence/SaveGame.cs:149`), no `Anchored` como decía el plan:
es `bool?` aditivo y se llama igual que la bandera de `Vessel`. Se escribe solo
cuando la nave está anclada (`Capture`, `:369`, `vessel.IsAnchored ? true: null`)
y se lee con `?? false` (`Load`, `:534`). La versión del formato sigue en 2.
Pruebas: `tests/Ors.Core.Tests/BaseSaveTests.cs` (4: `:70`, `:108`, `:133`, `:167`).

> **Corrección de implementación (lo que la prueba 2 no fija).** El criterio 5 pedía
> posición y ángulo dentro de 1e-6; las tres pruebas no las afirmaban. Afirman la
> bandera, `Mode = Landed` y el cuerpo (`BaseSaveTests.cs:164`). La posición y el
> ángulo viajan por el camino de guardado que ya existía, pero eso es una
> expectativa, no una medición de esta unidad: quien cerrara el criterio 5 tenía que
> agregar esa aserción.
>
> Al 29/11/2026 la expectativa tiene una medición, aunque en otra capa: el autotest
> de escena compara la posición del centro de masa tras guardar y cargar
> (error `< 1e-6`) y el cuerpo (`game/Scripts/SelfTest.Base.cs:135-152`). El **ángulo**
> quedó cubierto después por `BaseSaveTests.UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`
> (`:108`), y con eso el criterio 5 se cerró entero.

**Unidad 3 — cerrada.** `ActivationAction.AnchorBase` y `ReleaseBase` en
`src/Ors.Core/Parts/ActivationZone.cs:35` y `:38` *(el docstring está en `:34` y
`:37`)*; la zona del módulo alterna «Anclar base» / «Soltar base» según la bandera y,
desde las acciones de servicio, también repara y reabastece (`:329-352`); el `switch`
resuelve las cuatro acciones (`:435-438`) delegando en `BaseRules` (`:575` y `:588`
para el anclaje). En la capa de juego entra por Alt + clic izquierdo
(`game/Scripts/Main.cs:441-445`), que busca la zona (`:707`), activa (`:710`) y muestra
el motivo tal cual lo devuelve el núcleo (`:712`).

> **Corrección de implementación (unidad 3, archivos de prueba).** El plan ponía
> las pruebas de esta unidad en `BaseAnchorTests.cs`. No fue así: `BaseAnchorTests.cs`
> quedó con las 4 pruebas de la unidad 1 y la acción de vuelo se probó en un archivo
> nuevo, `tests/Ors.Core.Tests/BaseActionTests.cs`, con 4 pruebas
> (`:67` `ConBaseSinAnclar_LaZonaOfreceAnclar`, `:87` `AlAnclar_LaNaveQuedaAncladaYLaZonaOfreceSoltar`,
> `:104` `SinMando_NoSePuedeAnclar`, `:121` `AlSoltar_LaNaveDejaDeEstarAnclada`).
> El motivo es de diseño, no de estilo: la unidad 1 prueba la regla y la 3 prueba la
> interfaz de vuelo; separarlas deja ver de un vistazo que la regla y la acción no
> comparten código más allá de la delegación.

**Unidad 4 — cerrada.** `DockedTransfer.Move(Vessel, Vessel, ResourceId, double)`
en `src/Ors.Core/Physics/DockedTransfer.cs:77`: elige el tanque de origen con menor
`GridY` que tenga algo que dar y el de destino con menor `GridY` que tenga hueco
(`:96-115`), recorta la cantidad al origen y al hueco (`:117-118`) y recalcula la
masa de las dos naves (`:128-129`). `TryTransfer` (`:28`) quedó como guarda de
atraque más `Move` (`:56`). La red se cumplió: las cinco pruebas que ya existían
siguen sin editarse y la primitiva sumó dos
(`DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` `:151` y
`Move_RecalculaLaMasaDeLasDosNaves` `:180`; siete `[Fact]` en el archivo).

> **Corrección de implementación (unidad 4).** El diseño decía que `TryTransfer`
> quedaría como «guarda de atraque + `Move`» y así quedó, pero `Move` **repite dos
> guardas** que `TryTransfer` ya hizo: nave contra sí misma y cantidad positiva
> (`:86-94`). No es un descuido: `TryTransfer` tiene que responderlas **antes** que la
> de atraque para que el motivo que lee el jugador no cambie, y `Move` es pública y
> se llama sola. La duplicación es de validación, no de cuenta; el cálculo de masa
> sigue en un solo lugar.

**Unidad 5 — cerrada (regla; la acción de vuelo entró después).**
`BaseRules.MaxServiceDistance = 5.0` (`:223`), `CanServe` (`:249`) y `Refuel`
(`:310`), que valida y delega en `DockedTransfer.Move` (`:323`). Los cuatro motivos
son los del diseño y el de distancia se formatea con cultura invariante (`:283-284`),
para que diga `está a 6.0 m y el máximo es 5 m` también en un sistema en español.
Pruebas en `tests/Ors.Core.Tests/BaseServeTests.cs`, cuatro:
`:115` `SinAnclar_LaBaseNoDaServicio`, `:140`
`ConBaseAncladaYCercana_SeReabasteceElCliente` (1 t de ida y vuelta con masa y
centro de masa recalculados en las dos naves), `:187` `FueraDeAlcance_NoSeReabastece`
(6 m, motivo exacto) y `:205` `SinCombustibleEnLaBase_NoSeMueveNada`.
*(Las líneas de las pruebas son las de la primera redacción: hoy son `:135`, `:160`,
`:248` y `:584`; el archivo tiene 12 pruebas desde las acciones de servicio y el
recorte al hueco. Las de `BaseRules` también se corrieron y están corregidas arriba,
en 「orden y alcance de `BaseRules`」.)*

> **Corrección de implementación (unidad 5).** El plan preveía dos archivos,
> `BaseServiceTests.cs` y `BaseRefuelTests.cs`. Quedó **uno solo**, porque los dos
> criterios comparten el montaje completo (`DryWorld`, `LandedAt`, `AngleFor`,
> `Served`): partirlos obligaba a duplicar ese montaje en dos copias iguales para las
> dos mitades del mismo flujo. Consecuencia: no existen `BaseServiceTests.cs` ni
> `BaseRefuelTests.cs`, y los nombres de prueba del diseño que hacían referencia a
> ellos no son evidencia.
>
> Dos ramas de `CanServe` **no tenían prueba** en la primera redacción: «la nave
> visitante está en otro cuerpo» y «la nave visitante no está apoyada en el suelo».
> Ya la tienen (ver la corrección siguiente), así que esta nota quedó superada.

> **Corrección de implementación (unidad 5, cerrada con las acciones de servicio).**
> El archivo creció a **12 pruebas**: `:135` `SinAnclar_LaBaseNoDaServicio`, `:160`
> `ConBaseAncladaYCercana_SeReabasteceElCliente`, `:207`
> `ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco`, `:248`
> `FueraDeAlcance_NoSeReabastece`, `:266`
> `LaZonaOfreceReabastecerConBaseAncladaYCercana`, `:316`
> `ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar`, `:351`
> `ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar`, `:391`
> `ConLaVisitanteEnAlcance_LaZonaOfreceServicio`, `:451`
> `LaZonaEligeLaVisitanteServibleYNoLaMasCercana`, `:510`
> `LaNaveVisitanteEnOtroCuerpo_EsRechazada`, `:545`
> `LaNaveVisitanteEnVuelo_EsRechazada` y `:584` `SinCombustibleEnLaBase_NoSeMueveNada`.
> Las dos ramas que faltaban quedaron
> fijadas con el motivo exacto («la nave visitante está en otro cuerpo» y «la nave
> visitante no está apoyada en el suelo»), y la última prueba fija además que la zona
> se ofrece igual y el rechazo llega al jugador en lugar de un silencio.
>
> La unidad 5 tampoco quedó «sin acción de vuelo»: `ActivationAction.RefuelFromBase`
> y `TryRefuelFromBase` existen (`Parts/ActivationZone.cs:44` y `:617`), la zona pide
> la capacidad entera de la visitante y `TODO.md` ítem 68 está cerrado.

**Unidad 6 — cerrada (regla; la acción de vuelo entró después).**
`RepairResult` (`:28`), `RepairIntegrityPerSecond = 0.02` (`:337`),
`RepairPowerPerIntegrity = 10.0` (`:346`) y `Repair` (`:390`). El reparto está en
`:418-449`: de la pieza más dañada a la menos dañada, desempate por
`PartInstance.Id` (`:419-420`), sólo piezas `Attached`, presupuesto
`0.02 × segundos` recortado por la batería (`PowerStored / 10`) y por la integridad
que falta (`:429-431`), y el cobro con `Vessel.DrainPower` (`:435`) antes de
entregar. Pruebas en `tests/Ors.Core.Tests/BaseRepairTests.cs`, seis: `:104`
`ConBaseAncladaYEnergia_LaPiezaDanadaSeRepara` (0.4 → 0.6 y 120 → 118 unidades),
`:138` `SinEnergiaEnLaBase_NoSeRepara`, `:162` `UnaNaveIntacta_NoConsumeEnergia`,
`:248` `NoSeReparaUnaPiezaDesprendida`, `:180`
`DosPiezasDanadas_SeReparaPrimeroLaMasDanada` y `:211`
`DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor`.
*(Decía «cinco» y no listaba la sexta; corregido el 29/11/2026. El archivo tiene seis
`[Fact]`, y `:211` es el `[Fact]` de la prueba que fija el desempate —el método
empieza en `:212`—.)*

> **Corrección de implementación (unidad 6).** El diseño hablaba de «cobrar batería
> y devolver el motivo»; la implementación devuelve **`RepairResult`** con tres
> campos (integridad devuelta, batería pagada y motivo) porque una reparación no se
> describe con un número y un texto: el criterio 4 pide las dos magnitudes a la vez.
> Ver «Corrección de implementación (firmas de servicio)» en §3.
>
> Quedaba un hueco de prueba: el orden «de la más dañada a la menos dañada» estaba en
> el código y ninguna prueba tenía **dos piezas unidas dañadas**, así que el orden
> no estaba fijado por una aserción. Se cerró el 29/11/2026; ver la corrección al
> final de esta unidad.

> **Corrección de implementación (unidad 6, cerrada con las acciones de servicio).**
> La unidad ya no está «sin acción de vuelo»: `ActivationAction.RepairFromBase` y
> `TryRepairFromBase` existen (`Parts/ActivationZone.cs:51` y `:668`), y el toque
> repara un tramo de 10 s por activación (`RepairServiceSeconds`, `:175`), o sea 0.2
> de integridad y 2 unidades de batería. `tests/Ors.Core.Tests/BaseRepairZoneTests.cs`
> fija el camino completo con 3 pruebas: la zona elige reparar con la visitante
> dañada y vuelve a ofrecer reabastecer cuando está sana (`:137`), un toque lleva la
> integridad de 0.4 a 0.6 y la batería de 120 a 118 sin tocar el anclaje (`:166`), y
> sin batería el motivo «la base no tiene energía» llega tal cual y no se repara nada.
>
> **Corrección de implementación (unidad 6, hueco del orden cerrado el 29/11/2026).**
> `BaseRepairTests.DosPiezasDanadas_SeReparaPrimeroLaMasDanada` (`:180`) pone dos
> piezas unidas dañadas con un presupuesto que alcanza para una sola (tanque a 0.8,
> le faltan 0.2; mando a 0.95, le faltan 0.05) y afirma que el tanque queda en 1.0 y
> el mando sigue exactamente en 0.95: el presupuesto se gastó en la más dañada y no
> se repartió. Afirma además la integridad devuelta (0.2) y la batería cobrada
> (2 unidades, 118 restantes). Verificado por mutación: invertir el orden de
> `Repair` la pone en rojo. Esa prueba usa daños distintos a
> propósito.
>
> *(Este párrafo cerraba con «El desempate por `PartInstance.Id` cuando dos piezas
> están igual de dañadas sigue sin aserción». Dejó de ser cierto el 29/11/2026:
> `BaseRepairTests.DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor` (`BaseRepairTests.cs:211`)
> deja las dos piezas unidas en 0.7 —misma integridad, sin daño que desempate—, pide
> 15 s de servicio, que dan 0.3 de integridad y alcanzan para una sola, y afirma que
> sube a 1.0 la del `Id` menor mientras la otra sigue en 0.7, con 3 unidades cobradas
> y 117 restantes. `BaseRules.cs:419-420` conserva el `OrderBy(part => part.Integrity)`
> y el `ThenBy(part => part.Id)` que deciden el empate.)*

**Unidad 7 — cerrada en el autotest; la documentación sigue atrasada.** La bandera
`--base-test` entra en `game/Scripts/SelfTest.cs:101-105` y `RunBaseTest` está hoy en
`SelfTest.Base.cs:49-325` *(en la primera redacción era `:1250-1371`)*: arma `base_core_2x2` +
`capsule_small`, la deja caer en la Luna con `AdvancePhysics` hasta `Landed`,
imprime la línea `BASETEST escena`, ancla por `ActivationZones.TryActivate`, guarda
y carga por `SaveGameService` en una carpeta temporal que borra en el `finally`
(`:110-133`), comprueba `"IsAnchored": true` en el archivo, la bandera al volver,
el modo, el cuerpo y el error de posición (`< 1e-6`), suelta por la misma acción e
imprime `BASETEST OK` (`:322`).
>
> **Corrección de implementación (unidad 7).** El criterio 7 del diseño pedía un
> segundo lander a 3 m, reabastecido y reparado. En la primera versión el autotest
> **no lo hacía**: no creaba la segunda nave ni llamaba a `Refuel` ni a `Repair`,
> porque esas reglas no tenían acción de vuelo y llamarlas desde el autotest sería el
> atajo que el criterio quería evitar. Lo que sí cerró, de paso, es parte del hueco
> del criterio 5: la posición del centro de masa y el cuerpo se comparan con
> tolerancia (1e-6), cosa que `BaseSaveTests` no hacía. El ángulo quedó cubierto
> después por `BaseSaveTests.UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar`
> (`:108`).
>
> La mitad documental de la unidad **no estaba hecha**: `PLAN.md:250-268` seguía
> diciendo que faltaban las unidades 2 a 7 y `docs/MANUAL.md:356` afirmaba que el
> anclaje «no tiene tecla ni acción de vuelo»; `PRUEBAS.md` y `PROGRESO.md` no tenían
> fila para `BaseServeTests`, `BaseRepairTests` ni `BaseRepairZoneTests`. Eran
> afirmaciones falsas desde la unidad 3 y quedaban como deuda de documentación, no de
> código. *(Estado al 29/11/2026: `PLAN.md:247-250` ya da las siete unidades por
> implementadas y `docs/MANUAL.md:342` y `:413-433` describen el Alt + clic sobre el
> módulo de base, así que esas dos citas —`PLAN.md:250-268` y `MANUAL.md:356`— ya no
> muestran el estado que este párrafo describe.)*

> **Corrección de implementación (unidad 7, 29/11/2026).** El bloque anterior quedó
> superado: cuando la zona del módulo ganó las acciones de servicio, el autotest pasó
> a cubrir el tramo de servicio sin llamar a las reglas, que era la condición del
> criterio. Hoy crea la visitante (cápsula y tanque), la apoya a 3 m del centro de
> masa de la base, repara por la zona hasta que queda sana, reabastece por la zona
> comprobando que el combustible y la masa del par se conservan, la reubica a 6 m con
> `RestoreState`, comprueba que el toque devuelve el motivo de distancia y no mueve
> ningún tanque, y suelta (`:154-317`).
>
> Dos precisiones honestas: la visitante llega dañada por el **impacto del descenso**
> (cae desde 0,5 m y `ApplyImpactDamage` le resta integridad), no por una línea que
> la dañe a mano; y el último paso, la suelta, usa la variante **sin flota** de
> `ActivationZones.TryActivate` (`:303` por entonces; hoy esa línea es la suelta
> con flota), que no es la que ejecuta el Alt + clic
> (`Main.cs:707-710` pasa la flota). Con la visitante todavía en la flota, la zona ofrece
servicio y no soltar: se corrigió el 29/11/2026 al exigir una visitante atendible.
>
> **Corrección (29/11/2026).** La segunda precisión ya no vale: la suelta pasó a la
> variante **con flota**, que es la del Alt + clic (`Main.cs:707-710`). El paso 5 del
> autotest envuelve `ActivationZones.TryActivate` con flota en el delegado
> `FleetActivation` (`SelfTest.Base.cs:294-300`), cuenta la invocación (`:304`) y la
> exige en `releaseOk` junto con las zonas «Soltar base» antes y «Anclar base»
> después (`:308-313`); la línea la imprime como `via_flota` (`:315`). Si el paso
> vuelve a la variante sin flota, la cuenta queda en cero y el autotest falla.

**Primera unidad implementable:** la 1. Entrega la decisión central del diseño —una
base es una nave apoyada que se ancla— con dos criterios verificables, sin cambiar
ningún comportamiento existente: nada lee la bandera todavía, la pieza nueva es
inerte, el precio sale de la tabla que ya existe y la cobertura documentada se fija
con una prueba en lugar de quedar latente. Si se abandona después de la unidad 1,
el proyecto queda igual que hoy más una pieza y una bandera sin uso; si se sigue, es
la base sobre la que se cuelgan las otras seis.

*(Ese párrafo describe el punto de partida. Ya ocurrió: la unidad 1 se cerró y la
bandera dejó de estar sin lector cuando entró la unidad 3. El orden de las siete
unidades se mantuvo; lo que cambió es lo que cada una encontró al escribirla.)*

## Estado al 29/11/2026

**Cerradas: las siete unidades, las cuatro acciones de vuelo del módulo de base y los
tres huecos de prueba declarados.** Treinta y cinco pruebas `[Fact]` en siete
archivos propios de bases, más las siete de `DockedTransferTests` (cinco previas y dos
de la primitiva), y un autotest de escena que no es xUnit. Las cifras se verificaron
sin ejecutar la suite: `dotnet test Ors.slnx --list-tests` da **1049 casos**; el
catálogo tiene **30 piezas** (`SaveAllPartsTests.CatalogSize`) y `game/Scripts/*.cs`
define **21 autotests** de escena (banderas únicas):

| Unidad | Qué quedó | Pruebas |
| --- | --- | --- |
| 1 — pieza y anclaje | `base_core_2x2` en el catálogo (30 piezas), `Vessel.IsAnchored` con `Clone` y `BaseRules.CanAnchor/Anchor/Release` | `BasePartTests` (2) + `BaseAnchorTests` (4) |
| 2 — persistencia | `VesselSave.IsAnchored` aditivo, sin subir la versión del formato; criterio 5 entero, incluida la aserción de ángulo | `BaseSaveTests` (4) |
| 3 — acción de vuelo | `ActivationAction.AnchorBase`/`ReleaseBase`, zona que alterna «Anclar base»/«Soltar base» por Alt + clic | `BaseActionTests` (4) |
| 4 — primitiva de transferencia | `DockedTransfer.Move` con recorte y recálculo de masa; `TryTransfer` = guarda + `Move`, con las cinco pruebas viejas sin editar | `DockedTransferTests` (7: 5 previas + `Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino`, `Move_RecalculaLaMasaDeLasDosNaves`) |
| 5 — servicio y reabastecimiento | `BaseRules.CanServe` (anclada, mismo cuerpo, visitante apoyada, ≤ 5 m) y `Refuel` sobre `Move`, con `ActivationAction.RefuelFromBase` en vuelo; `TODO.md` 68 cerrado | `BaseServeTests` (12) |
| 6 — reparación | `BaseRules.Repair` con `RepairResult` (0.02 de integridad por segundo, 10 unidades de batería por punto, de la pieza más dañada a la menos dañada, sin tocar desprendidas), con `ActivationAction.RepairFromBase` en vuelo y la prioridad reparar/reabastecer; `TODO.md` 69 cerrado | `BaseRepairTests` (6) + `BaseRepairZoneTests` (3) |
| 7 — autotest de escena | `--base-test`: arma la nave, la apoya en la Luna, ancla por la acción real, guarda y carga por `SaveGameService`, repara y reabastece por la zona, comprueba el rechazo por distancia y suelta (desde el 29/11/2026 por la variante con flota, contada con `via_flota`); termina en `BASETEST OK` | `RunBaseTest` (una corrida, no xUnit) |

Lo que falta ya no es el reparto de acciones ni la cobertura de los tres huecos: los
tres se cerraron el 29/11/2026. Queda la documentación de las unidades 4 a 7 en
`PLAN.md`, `MANUAL.md`, `PRUEBAS.md` y `PROGRESO.md`.
*(Este párrafo agregaba «y un hueco menor: el desempate por `PartInstance.Id` cuando
dos piezas unidas están igual de dañadas, que ninguna prueba fija (la prueba del orden
usa daños distintos a propósito)». Dejó de ser un hueco el 29/11/2026: lo fija
`BaseRepairTests.DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor`
(`BaseRepairTests.cs:211`).)*

### Huecos de prueba cerrados el 29/11/2026

Los tres huecos que este documento declaraba abiertos se cerraron con una prueba cada
uno. Cada una se verificó por mutación: se rompió el comportamiento a propósito, la
prueba se puso en rojo y se revirtió la mutación, así que la rama no conserva el
cambio.

| Hueco declarado | Prueba que lo cierra | Mutación que la pone en rojo |
| --- | --- | --- |
| Orden de reparación: no había prueba con dos piezas unidas dañadas | `BaseRepairTests.DosPiezasDanadas_SeReparaPrimeroLaMasDanada` (`BaseRepairTests.cs:180`): presupuesto para una sola pieza; las aserciones que discriminan el orden son las de cada integridad, porque el total reparado (0.2) coincide en los dos órdenes | invertir el orden de `BaseRules.Repair` |
| Recorte al hueco del destino: se apoyaba en la primitiva y no en una prueba de base | `BaseServeTests.ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco` (`BaseServeTests.cs:207`): hueco de 0.1 t en el destino y pedido de 1 t | quitar el recorte al hueco en `DockedTransfer.Move` |
| Ángulo al guardar y cargar: ninguna capa lo comparaba | `BaseSaveTests.UnaNaveAnclada_ConservaElAnguloAlGuardarYCargar` (`BaseSaveTests.cs:108`): 0.375 rad, tolerancia 1e-6 | forzar `Angle = 0` en la carga de `SaveGame` |

Los tres son pruebas por el borde y no por el caso feliz: la de reparación usa un
presupuesto que alcanza para una sola pieza, la de reabastecimiento pide más de lo que
cabe y la del ángulo usa una actitud distinta de cero. El ángulo ya se guardaba
(`SaveGame.cs:362` en `Capture` y `:547` en `Load`): lo que faltaba era la aserción,
no el código.

### Qué puede hacer hoy el jugador

El módulo de base ofrece **una sola zona a la vez**, y esa zona es una de **cuatro
acciones**. El Alt + clic izquierdo sobre la pieza ejecuta la que corresponde al
estado; el HUD responde con el nombre de la acción («Módulo de base 2×2: …») o con el
motivo exacto del rechazo. La zona de servicio se ofrece solo cuando hay una visitante
**atendible** (`BaseRules.CanServe`: mismo cuerpo, apoyada y a menos de 5 m); sin
ninguna, el módulo vuelve a ofrecer «Soltar base».

1. **Anclar.** Sin anclar, y con el módulo unido e intacto, la zona dice
   **«Anclar base»**. Apoyada en suelo seco, con módulo de mando, la acción ancla. En
   vuelo, en el agua o sin mando la zona se ofrece igual y el intento devuelve el
   motivo exacto sin tocar la nave: «la nave tiene que estar apoyada en el suelo para
   anclarse», «una base no se ancla en el agua» o «la estructura no tiene módulo de
   mando». La única excepción es el módulo desprendido o con integridad cero: ese no
   ofrece zona, porque no puede sostener una base, y por eso el cuarto motivo de la
   regla («hace falta un módulo de base unido e intacto») no se puede leer desde el
   Alt + clic: pertenece a la regla, no al camino del jugador.
2. **Reparar.** Anclada y con una visitante atendible que tenga piezas unidas dañadas,
   la zona dice **«Reparar desde base»**. Cada toque es un tramo de 10 s: devuelve
   hasta 0.2 de integridad, empezando por la pieza más dañada, y cobra 10 unidades de
   batería por cada punto de integridad entregado, o sea 2 unidades por un tramo
   completo de 0.2. Con una batería `battery_1x1` (120 unidades) alcanza para 12
   puntos de integridad, es decir 60 tramos de 0.2. Sin batería no se repara nada y el
   jugador lee «la base no tiene energía». *(El comentario de `RepairServiceSeconds`
   (`Parts/ActivationZone.cs:168-174`) decía «alcanza para 12 toques» y confundía
   puntos con tramos; al 29/11/2026 ya dice «alcanza para 60 toques», que es la
   cuenta de 12 puntos y 60 tramos.)*
3. **Reabastecer.** Anclada y con una visitante atendible sana, la zona dice **«Reabastecer desde
   base»**. Cada toque pide la capacidad entera de los tanques de la visitante; la
   primitiva mueve solo lo que hay en la base y lo que cabe en el destino, y la masa
   de las dos naves se recalcula. Cuando ya no hay nada que mover, el toque devuelve
   el motivo de la primitiva («la nave de origen no tiene ese recurso», «la nave de
   destino no tiene espacio para ese recurso») en lugar de un silencio.
4. **Soltar.** Anclada y **sin ninguna visitante atendible**, la zona dice
   **«Soltar base»**. Soltar no mueve la nave ni la saca del apoyo: solo apaga la
   bandera y la zona vuelve a ofrecer «Anclar base».

Además, **guardar y cargar** conserva el anclaje, el cuerpo, la posición y el ángulo
(el ángulo en `BaseSaveTests`, la posición en el autotest de escena), y el campo
no aparece en el archivo de una nave que no está anclada. No hay indicador permanente
de «anclada» en el HUD más allá del nombre de la zona y del mensaje del Alt + clic, y
no hay menú de acciones: la pieza ofrece una sola, elegida por estado.

### La limitación de soltar (ítem 73, cerrado el 29/11/2026)

> **Cerrado el 29/11/2026.** Lo de abajo describe el defecto tal como estaba
> escrito entonces, y se conserva como registro del razonamiento. La zona ahora
> pregunta si hay una visitante **atendible** (`BaseRules.CanServe`), así que sin
> cliente válido vuelve a ofrecer «Soltar base»; el precio es que el Alt+clic ya
> no muestra los motivos de distancia ni de otro cuerpo sobre el módulo.

**Escrito como es.** La zona decide entre servicio y soltar por una sola pregunta:
*¿hay otra nave en la flota?*, no *¿hay otra nave que la base pueda atender?*. Si hay
una segunda nave, la zona ofrece servicio aunque esa nave esté en otro cuerpo, en
vuelo o a 6 m; por eso **la base nunca vuelve a ofrecer «Soltar base» mientras exista
una segunda nave en la flota**, y alejar a la visitante no la devuelve. No es que el
código ignore distancia y cuerpo: `ClosestVisitor`
(`Parts/ActivationZone.cs:679-718` por entonces; hoy ese método ya no existe y la
elección la hace `ServableVisitor`, `:712-734`) los usa para elegir *cuál* nave es la visitante y
*qué* motivo mostrar (primero la más cercana que `CanServe` acepte, después la más
cercana del mismo cuerpo, después la más cercana de todas). Lo que no hace es devolver
«no hay visitante» cuando ninguna es atendible: siempre devuelve alguna mientras haya
otra nave.

**Ninguna ruta verificada para evitarlo.** El único camino del código que saca una
nave de la flota es fusionarla (`Main.cs:1293-1299`), y `DockingRules.CanDock` exige
que los ejes difieran en π ± 10°, cosa que dos naves apoyadas y derechas no cumplen
(§6, riesgo 1). En la práctica, en cuanto la flota tiene dos naves, esa base ya no
ofrece soltar en esa sesión. La variante `ActivationZones.Zones(vessel)` sin flota sí
lo ofrece, pero el Alt + clic usa siempre la variante con flota (`Main.cs:707-710`).
El autotest era el único llamador que usaba la variante sin flota: la usaba para anclar
(`SelfTest.Base.cs:98`), para leer la zona con `ZoneName` (`SelfTest.Base.cs:347-349`) y para soltar
(`:303` por entonces; hoy esa línea es la suelta con flota). En los dos primeros casos da lo mismo, porque la flota todavía tiene una
sola nave; en el último ya no, porque la visitante sigue en la flota.
*(Corregido el 29/11/2026 por dos motivos. Primero, la suelta ya no usa esa variante:
el paso 5 suelta por la variante con flota, envuelta en el delegado `FleetActivation`
(`SelfTest.Base.cs:294-300`), y la invocación se cuenta y se exige como `via_flota`
(`:304`, `:308-313`, `:315`). Segundo, la variante sin flota nunca fue exclusiva del
autotest: el HUD la usa para reconocer el anillo del giro
(`Hud.Telemetry.cs:586-587`). Sin flota le quedan al autotest el anclaje (`:98`) y
`ZoneName` sin vuelo (`:347-349`).)*

**Qué cambiaría si el 73 se resuelve.** `TODO.md` ítem 73 pide dos pruebas: con la
visitante fuera de alcance la zona vuelve a ofrecer soltar, y con la visitante en
alcance sigue ofreciendo servicio. Resolverlo significa que `BaseZone` consulte «¿hay
una visitante atendible?» en lugar de «¿hay otra nave?», y trae tres consecuencias:

- **Vuelve a estar alcanzable soltar** con una base anclada y una segunda nave fuera
  del vuelo, sin necesitar un menú. El autotest podría soltar por el mismo camino que
  el jugador y dejar de usar la variante sin flota.
- **Se pierde el motivo en el toque.** Hoy los rechazos «la nave visitante está en
  otro cuerpo» y «la nave visitante no está apoyada en el suelo» llegan al jugador
  porque la zona ofrece servicio aunque la regla vaya a rechazar; con el 73 resuelto,
  en esos estados la zona ofrecería soltar y el motivo ya no tendría quién lo muestre.
  Las dos pruebas de zona que entonces fijaban ese comportamiento
  (`BaseServeTests:276` y `:313` por entonces; hoy esas dos líneas son tramos de
  `LaZonaOfreceReabastecerConBaseAncladaYCercana`) ya se invirtieron al cerrar el 73:
  hoy el filtro por `CanServe` lo fijan
  `ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar` (`:316`) y
  `ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar` (`:351`); las pruebas de la regla
  (`CanServe` y `TryActivate` con un cliente explícito) siguen valiendo.
- **La disyuntiva es de producto, no de código.** Una pieza ofrece una sola zona a la
  vez (`TODO.md` ítem 71), así que «soltar cuando no hay a quién servir» y «mostrar el
  motivo del servicio rechazado» son excluyentes en el mismo toque. La salida que el
  ítem 71 ya nombra es un **menú de acciones por pieza** en la capa de juego, que
  permitiría las dos; sin menú hay que elegir cuál de las dos se pierde.

### Estado de las citas al 29/11/2026

Barrido de las **215 referencias `archivo:línea`** que el documento tenía antes de este
pase (contando repeticiones; al cerrar son 250, porque cada corrección agrega su destino
nuevo) contra los archivos del árbol de trabajo: **166 resolvían a la línea que dice lo citado** y quedaron
como estaban, **40 se corrigieron** —**32 repuntadas** a la línea que hoy dice lo citado y
**8 anotadas como históricas** porque el código citado ya no existe o la línea hoy dice lo
contrario (`:179-188` en la zona del módulo, `PLAN.md:250-268`, `docs/MANUAL.md:356`, el
`:303` de dos pasajes de la limitación de soltar, `ClosestVisitor` en `:679-718`, y
`BaseServeTests:276` y `:313`)—, y **7 son números de la primera redacción** que el texto
ya declara como tales y que no afirman nada sobre el archivo de hoy (`:228`, `:289` y
`:369`, y `:115`, `:140`, `:187` y `:205`). Los dos casos del ítem 147 son el Alt + clic,
hoy en `Main.cs:707` (zona), `:710` (activación) y `:712` (motivo), con el gesto
reconocido en `:441-445`; y el bloque de la primera redacción de la unidad 7, cuyos
`:1328-1341` y `:1507` no existían en un archivo de 364 líneas: el guardado con carpeta
temporal vive en `SelfTest.Base.cs:110-133` y el `BASETEST OK` en `:322`. **Quedan sin
resolver 2**, y ninguna es una corrección pendiente sino una reconstrucción imposible sin
historial de Git: qué citaba la primera redacción con `:179-188` (hoy, el comentario del
radio del anillo de gravedad) y a qué versión de `RunBaseTest` correspondía `:1250-1371`,
que el propio documento ya declara de la primera redacción.


## Key Learnings

- El simulador no tiene sitio para «una base»: tiene sitio para **una nave apoyada**.
  Elegir eso convierte un sistema nuevo en una bandera, una regla y un campo de
  guardado, y reutiliza cuerpo rígido, rejilla, apoyo, flota y persistencia tal como
  están probados.
- `DockingRules` no es un mecanismo de atraque genérico: su condición de ejes a π la
  vuelve inaplicable a dos naves derechas sobre el suelo. Confundir «hay puertos y
  están cerca» con «se pueden acoplar» habría producido un aporte que nunca ocurre.
- El oxígeno no es una línea de código: `ConsumeOxygen` solo corre en EVA y la cabina
  que lo aportaría no existe. Es el ejemplo más claro de que un aporte sin modelo
  previo se promete como texto y no se puede medir.
- `CoverageRules` convierte toda pieza nueva que no sea tanque, motor o separador en
  tapa, pero solo los motores consultan la cobertura: la trampa es real y acotada a la
  vez. Conservarla y **fijarla con una prueba** es más honesto que abrirle una
  excepción a la física.
- `VesselMerge` copia combustible, motor y paracaídas y pierde batería, integridad,
  temperatura y gas: cualquier plan de ensamblar módulos en superficie se apoya en un
  defecto que nadie midió todavía.
- Una transferencia entre naves que no sea la de `DockedTransfer` es una segunda
  copia esperando a olvidarse del recálculo de masa; extraer `Move` y dejar
  `TryTransfer` como guarda + primitiva mantiene una sola cuenta.

### Lo que confirmó la implementación (29/11/2026)

- **Ofrecer la acción aunque la regla vaya a rechazar es una decisión, no un
  descuido.** Si la zona del módulo se ocultara en vuelo o en el agua, el motivo de
  `CanAnchor` quedaría escrito en el núcleo y mudo en pantalla. El jugador tiene que
  poder *intentar* para leer por qué no. La única condición para no ofrecer la zona
  es la que no se arregla desde donde está parado: el módulo desprendido o con
  integridad cero. Lo fija `BaseActionTests.SinMando_NoSePuedeAnclar`.
- **Un campo aditivo de guardado hereda el nombre de la bandera que salva.**
  `VesselSave.IsAnchored`, no `Anchored`: dos nombres para el mismo dato agregan una
  traducción que hay que recordar en `Capture` y en `Load`, que es exactamente donde
  se olvida.
- **El conteo del catálogo en `SaveAllPartsTests` es una prueba deliberada y no
  burocracia.** Funciona mientras el número signifique «entró una pieza y alguien lo
  dijo». Actualizarlo sin mirar lo convertiría en un trámite; por eso la pieza nueva
  se fija además por sus valores en `BasePartTests`.
- **La regla y la acción se prueban en archivos distintos.** `BaseAnchorTests`
  verifica qué decide `BaseRules`; `BaseActionTests` verifica qué ve y toca el
  jugador. Mezclarlas habría escondido que la acción delega y no reimplementa.
- **Una reparación no cabe en un motivo.** `out string` describe un rechazo, no un
  servicio: hacían falta la integridad devuelta y la batería pagada en el mismo
  resultado, porque el criterio las pide juntas. Un rechazo y un servicio con
  magnitud son dos formas distintas y forzar una sola obliga al llamador a adivinar.
  *(Cuando el servicio no tenía acción de vuelo, además, el resultado era la única
  forma de verificarlo; hoy también se verifica por el toque, en
  `BaseRepairZoneTests`.)*
- **El número que afirma una prueba vence a la prosa de balance.** La estimación
  escrita daba 0.05 de integridad por segundo y el criterio 4 pide 0.2 en 10 s, que
  es 0.02. Quedó 0.02. Cuando la prosa y la aserción discrepan, la aserción es el
  contrato y la prosa se corrige: al revés, el documento manda sobre lo que el código
  hace y nadie lo nota hasta que alguien «arregla» el código para que coincida.
- **Si la condición vive en el vuelo, el parámetro es el vuelo.** Modo, cuerpo y
  centro de masa no están en `Vessel`, así que `CanServe`, `Refuel` y `Repair` piden
  `FlightSimulator`. Con `Vessel` habría que pasar cuerpo y modo por fuera: la misma
  información suelta y dos oportunidades de olvidarla.
- **Extraer una primitiva unifica la cuenta, no las guardas.** `Move` repite la
  guarda de nave contra sí misma y la de cantidad positiva porque `TryTransfer`
  necesita responderlas antes que la de atraque y `Move` se llama sola. Lo que quedó
  en un solo lugar es el cálculo y el recálculo de masa, que es lo que se olvidaba.
- **Dos ramas de rechazo sin prueba son medio contrato.** `CanServe` rechazaba por
  otro cuerpo y por visitante en vuelo, y nada lo fijaba; el motivo existía en el
  código y se podía romper sin que una prueba avisara. Se anotó en `TODO.md` ítem 68
  en lugar de darlo por cubierto, y se cerró con
  `LaNaveVisitanteEnOtroCuerpo_EsRechazada` y `LaNaveVisitanteEnVuelo_EsRechazada`.
- **Un autotest de escena sirve si recorre el camino del jugador, no si llama a la
  regla.** `RunBaseTest` ancla por `ActivationZones.TryActivate` y guarda por
  `SaveGameService`; habría sido más corto llamar a `BaseRules.Anchor`, y habría
  probado la regla por segunda vez. El tramo de servicio entró por la misma puerta
  cuando la puerta existió: repara y reabastece pidiendo la zona con la flota, no
  llamando a `BaseRules.Repair`. El último paso dejó de ser la excepción el
  29/11/2026: hoy suelta por la variante con flota, la misma del Alt + clic
  (`Main.cs:707-710`), y la cuenta `via_flota` impide la vuelta atrás
  (`SelfTest.Base.cs:294-317`).
- **Un hueco de prueba se cierra por el borde, y la mutación lo demuestra.** Las tres
  pruebas que cerraron los huecos declarados no recorren el caso feliz: la reparación
  usa un presupuesto que alcanza para una sola pieza, el reabastecimiento pide más de
  lo que cabe y el guardado usa una actitud distinta de cero. Romper el comportamiento
  a propósito —invertir el orden, quitar el recorte, forzar `Angle = 0`— las pone en
  rojo; sin esa comprobación, una prueba puede pasar por el mismo camino que el código
  y no fijar nada.

### Lo que sigue abierto (29/11/2026)

- **Con una zona por pieza se elige entre soltar y mostrar el motivo.** El reparto por
  estado funciona y está probado, pero al filtrar el servicio por `CanServe` (ítem 71,
  cerrado el 29/11/2026) el Alt + clic ya no devuelve «está a N m y el máximo es 5 m»
  ni «la nave visitante está en otro cuerpo»; los motivos siguen disponibles para quien
  llame a la regla directamente. La salida completa es un menú de acciones por pieza,
  que sigue siendo trabajo futuro.
- **La documentación de las unidades 4 a 7 sigue atrasada** en `PLAN.md`,
  `MANUAL.md`, `PRUEBAS.md` y `PROGRESO.md`. El código y este documento dicen una
  cosa; esos cuatro archivos, otra.
- **El desempate por `Id` en la reparación tiene aserción desde el 29/11/2026.** *(Este
  punto decía: «El desempate por `Id` en la reparación no tiene aserción. El orden «de
  la más dañada a la menos dañada» sí la tiene (`DosPiezasDanadas_SeReparaPrimeroLaMasDanada`);
  la prueba usa daños distintos, así que el desempate cuando dos piezas unidas están
  igual de dañadas sigue sólo en el código (`BaseRules.cs:419-420`)». Se conserva como
  registro.)* Lo fija `BaseRepairTests.DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor`
  (`BaseRepairTests.cs:211`): dos piezas unidas a 0.7, 15 s de servicio y la del `Id`
  menor sube a 1.0. El orden «de la más dañada a la menos dañada» lo sigue fijando
  `DosPiezasDanadas_SeReparaPrimeroLaMasDanada` (`:180`), que usa daños distintos a
  propósito. El código que desempata sigue en `BaseRules.cs:419-420`.

