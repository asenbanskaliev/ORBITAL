# HUD: qué líneas prometen algo que ninguna nave puede producir

Barrido del 29/11/2026. Repasado el mismo día con el trasvase entre etapas y el
salto a superficie (ítem 291): se agregaron las tres frases del trasvase y el
aviso de `F7`, y se repuntaron todas las citas, que se habían desplazado con los
cambios de hoy (`Hud.Telemetry.cs` +16 líneas, `Main.cs` hasta +152). Objeto: cada
línea de `game/Scripts/Hud*.cs` y cada aviso de `ShowMessage` del vuelo. Pregunta:
¿qué promete el HUD que ninguna nave del camino jugable produce?

Naves del camino jugable: **DemoRocket** (`SampleVessel.cs:52-60`, partida rápida),
las dos del menú (`ExampleShips.cs:19-23`), la **sonda de la tecla Y**
(`Main.cs:1605-1608`) y **una nave armada en el editor**. El editor ofrece el
catálogo entero y valida que cada pieza se pueda poner y guardar
(`Editor.cs:285-345`, `Editor.cs:253-283`), así que una condición que sólo pide
una pieza del catálogo **no es inalcanzable**: se alcanza armando esa nave.

Resultado: **0 inalcanzables** de verdad y **7 líneas** que ninguna nave del menú
ni la partida rápida podía producir en el barrido original. Tres de esas siete se
cerraron el 29/11/2026 (ítem 265) agregando cuatro piezas a dos naves de fábrica;
las cuatro restantes quedan declaradas como límite aceptado, con la decisión en la
columna nueva de la tabla de abajo. Los tres textos del trasvase entre etapas y el
aviso del salto a superficie (ítem 291) están cubiertos y no engordan esa lista.

## Inalcanzables (ninguna de las cuatro naves, editor incluido)

**Ninguna.** Las tres que lo parecían y por qué se descartan:

- `[dano:...]` (`Hud.Marks.cs:63-77`, condición `Integrity` < 0,9 en `:66`):
  `FlightSimulator.cs:955` resta `ratio² × 0,7`, así que un golpe moderado deja la
  pieza entre 0 y 0,9 y unida (`:957` sólo desprende con integridad ≤ 0). Cualquier
  nave que aterrice a ~1,1× la tolerancia de su pieza más débil la produce.
- `[anclada]` (`Hud.Marks.cs:33-34`): no la produce ninguna nave de fábrica, pero
  sí una del editor con `base_core_2x2` (`ActivationZone.cs:337` →
  `BaseRules.cs:174`), apoyada en tierra firme (`BaseRules.cs:113-150`). Va en la
  sección siguiente.
- `Anillo: giro... girando` (`Hud.Telemetry.cs:612-614`, zona en `:602-605`): la
  nave de servicio trae `gravity_ring_4x2` y `battery_1x1`
  (`ExampleVessels.cs:74-78`), y `ActivationZone.cs:526-544` la hace girar.

## Sólo con nave del editor: las 7 líneas del barrido y qué se hizo con cada una

Ninguna nave de fábrica traía la pieza que dispara la línea. No son inalcanzables
—el editor arma el catálogo completo (`Editor.cs:253-283`)— pero en el camino por
defecto el jugador nunca las veía. La columna **decisión** es lo que cambió con el
ítem 265: tres líneas se cerraron con cuatro piezas, cuatro quedan como límite
aceptado.

| linea o aviso | condición | la cumple alguna nave | qué faltaba | decisión (ítem 265) |
|---|---|---|---|---|
| `Paracaidas:` (`Hud.Telemetry.cs:415` y `:434`) | alguna pieza unida con `HasParachute` (`:394`) | Carga pesada, desde el ítem 265 (`ExampleVessels.cs:126`) | la pieza en una nave de fábrica. DemoRocket (`SampleVessel.cs:67-76`), servicio (`ExampleVessels.cs:62-90`) y la sonda Y (`Main.cs:1605-1608`) no la llevaban | **agregada** en la Carga pesada (`parachute_2x1` sobre la cápsula). En la Demo se probó y se descartó: delta-v 5071 m/s contra 5114,4 vigilado, desvío −43,4 fuera de ±25 |
| `Torre:` (`Hud.Telemetry.cs:474` y `:486`) | `AbortRules.IsEscapeSystem` (`:454`) | Carga pesada, desde el ítem 265 (`ExampleVessels.cs:127`) | la pieza | **agregada** en la Carga pesada (`escape_tower_1x2` encima del paracaídas, centrada). `AbortRules.Abort` desprende la torre y deja el paracaídas con la cápsula |
| `Booster solido` (`Hud.Telemetry.cs:248`) | `Definition.SolidFuel` (`:226`) | Sólo editor (`booster_solid_1x2`) | la pieza en la etapa de abajo | **límite aceptado**: en la Demo mueve el delta-v vigilado de 5114,4 a 5247 m/s, desvío +132,6 fuera de ±25. La pieza entra en el vehículo; el número que la bloquea es el del banco, no la masa del cohete |
| `Globo:` (`Hud.Telemetry.cs:280`) | `BalloonRules.IsBalloon` (`:259`) | Sólo editor (`balloon_2x2`) | la pieza | **límite aceptado**: 0,4 t de una mecánica que no enseña a sobrevivir ni cambia el vuelo del cohete; el globo sustenta 2,01 t y ya no levanta una sonda de 3 t (ítem 398), mucho menos una cápsula de 4 t (`PartCatalog.cs:515-541`)
`

`text |
| `Ruedas:` (`Hud.Telemetry.cs:344`) | `TractionRules.IsWheel` (`:309`) | Sólo editor (`wheel_1x1`) | la pieza, más una batería para poder salir de «sin energia» (`:335-336`, `PowerStored` sólo suma `battery_1x1`, `PartCatalog.cs:571-580`, `Vessel.cs:923-939`) | **límite aceptado**: 0,5 t de rueda más 0,08 t de batería en un cohete de despegue no tienen dónde rodar, y sobre la Demo la masa ya no entra en la banda |
| `Aletas:` (`Hud.Telemetry.cs:377`) | `ControlSurfaceRules.IsControlSurface` (`:357`) | Demostracion, desde el ítem 265 (`SampleVessel.cs:113`) | la pieza | **agregada** en la Demostracion (`fin_small` a los dos lados del tanque de abajo). 0,14 t y 5 m/s: 5109 m/s contra 5114,4 vigilado, dentro de ±25 |
| `[anclada]` (`Hud.Marks.cs:33-34`) | `Vessel.IsAnchored` (`:34`) | Sólo editor (`base_core_2x2`) | el módulo de base y el toque de anclaje (`ActivationZone.cs:337`) | **límite aceptado**: 1,8 t de módulo de base y un anclaje que pide apoyo en tierra firme no son mecánica de un cohete que despega |

Contraejemplo: `Energia:` (`Hud.Telemetry.cs:293-294`), `Sonda:` (`:553`), `RCS:`
(`:589-591`), `Anillo:` (`:614`) y `Carenado:` (`:522-527`) sí aparecen con la nave
de servicio, que trae batería, núcleo de sonda, RCS, anillo y carenado
(`ExampleVessels.cs:74-84`).

## Trasvase entre etapas y salto a superficie: las 4 frases del ítem 291

Las tres primeras nacieron con el trasvase entre etapas (tecla `O`, `Main.cs:625-626`)
y la última con el salto a superficie (tecla `F7`, `Main.cs:653-654`). Ninguna es
inalcanzable y ninguna necesitó una pieza de fábrica: las cuatro las produce una
nave del camino jugable.

| linea o aviso | condición | la cumple alguna nave | qué faltaba | decisión |
|---|---|---|---|---|
| `Trasvasados n t a la etapa de arriba.` (`Main.cs:1669`) | `PumpActiveStageUp` con `Moved > 0` (`Main.cs:1664`): tanque no sólido en la etapa activa y otro con hueco encima (`Main.cs:1544-1576`) | Sí: DemoRocket, con un camino largo | — | **cubierta**. El tanque de arriba arranca lleno (`PartInstance.cs:22-28`), así que el primer `O` en la Demo contesta `El destino ya está lleno.` (`Vessel.cs:1235-1238`). Para que entre algo hay que dejarle hueco: quemar la activa seca (el motor sigue con el tanque de arriba, `Vessel.cs:1122-1124`), atracar el módulo de `Y` y reabastecer abajo con `U` (`DockedTransfer.cs:66-67`) |
| `No se pudo trasvasar: la etapa activa no tiene tanque` (`Main.cs:1673`, motivo en `Main.cs:1555`) | ninguna pieza unida, no sólida y con capacidad de combustible en la etapa activa (`Main.cs:1544-1556`) | Sí: nave del editor con motor líquido seco y un `booster_solid_1x2`, que el editor da por «Listo para lanzar» (`Editor.cs:757-765`) | — | **cubierta**: el booster no cuenta como tanque (`Main.cs:1546`) y esa nave se lanza igual, porque el editor sólo mira la estructura y la carrera (`Editor.cs:1520-1539`) |
| `No se pudo trasvasar: no hay un tanque arriba de la etapa activa` (`Main.cs:1673`, motivo en `Main.cs:1569`) | hay tanque en la activa y ninguno en una etapa de arriba (`Main.cs:1558-1570`) | Sí: sonda de la tecla Y, una sola etapa (`Main.cs:1605-1608`), y la DemoRocket en la última etapa | — | **cubierta** |
| `En superficie de {cuerpo}.` (`Main.cs:2008`) | `Teleport.TryTeleportToSurface` acepta (`Main.cs:1984`, `Teleport.cs:37-73`) | Sí: todas, desde el vuelo | — | **cubierta** |

## Alcanzables

| linea o aviso | condición | la cumple alguna nave | qué falta |
|---|---|---|---|
| `Altura...` (`Hud.Telemetry.cs:148`) | ninguna | Sí: todas | — |
| `Velocidad... (vertical/horizontal)` (`:149`) | ninguna | Sí: todas | — |
| `Descenso:... terminal...` (`:150`, `Hud.Marks.cs:225-268`) | modo distinto de apoyada/amerizada/destruida, `AirDensity > MinDensity`, terminal finita (`Hud.Marks.cs:227-251`) | Sí: todas en la Tierra | — |
| `sin orbita` / `apoapsis... periapsis...` (`:33-39`) | `CurrentOrbit` nulo o no (`:34`) | Sí: DemoRocket despega (la primera variante) y llega a órbita con P (`Main.cs:786-796`) | — |
| `Combustible... masa... delta-v` (`:152-153`) | ninguna | Sí: todas | — |
| `Etapa n/N... empuje max... empuje/peso` (`:160-162`) | ninguna | Sí: todas | — |
| `Modo... tiempo x...` (`:167`) | ninguna | Sí: todas | — |
| `[piloto automatico]` (`Hud.Marks.cs:22-23`) | `Guidance` no nulo y `!OrbitReached` | Sí: todas (tecla P, `Main.cs:559-561`) | — |
| `Temperatura... / tolerancia...` (`:65-66`) | `PeakTemperature > 1` (`:57`) | Sí: todas al acelerar en aire | — |
| `Energia:` (`:293-294`) | `PowerCapacity > 0` (`:291`, sólo `battery_1x1` da almacenamiento, `PartCatalog.cs:571-580`) | Sí: nave de servicio (`ExampleVessels.cs:78`) | — |
| `Sonda:` (`:553`) | `Category == Command && CrewCapacity == 0 && PowerGeneration > 0` (`:634-637`) | Sí: nave de servicio (`ExampleVessels.cs:79`) y sonda Y (`Main.cs:1606`) | — |
| `RCS:` (`:589-591`) | `Category == Rcs` (`:566`) | Sí: nave de servicio (`ExampleVessels.cs:77`) | — |
| `Acople:` (`:170`, `Hud.Marks.cs:127-150`) | puerto propio + otra nave del mismo cuerpo a < 50 m con puerto (`Hud.Marks.cs:176-211`) | Sí: DemoRocket (puerto en `SampleVessel.cs:93-94`) + sonda Y (`Main.cs:1607`); también nave de servicio (`ExampleVessels.cs:80`) | — |
| `EVA {nombre}: propelente... rumbo` (`:622-623`) | `CrewRoster.Of(Vessel).Outside` no nulo (`:619`) | Sí: todas las que llevan cápsula (tecla H, `Main.cs:541-543`) | — |
| `Nodo en... s: prograde... quema...` (`:83-85`) | `Node` no nulo (`:77`) | Sí: todas en órbita (tecla N, `Main.cs:578-580`) | — |
| `Destino...: dv... viaje... ventana...` (`:96-98`) | `Transfer` y `Target` no nulos (`:90`) | Sí: todas en órbita sobre la Tierra (Tab + G, `Main.cs:633-639`) | — |
| `Destino...: sin plan (...)` (`:116-118`) | `Target` no nulo y `Transfer` nulo (`:100`) | Sí: todas, con Tab desde el suelo | — |
| `Piloto...:... error de punteria` (`:125-127`) | `Burn` no nulo (`:123`) | Sí: todas (tecla X, `Main.cs:629-631`) | — |
| `Transferencia {destino}: {fase}` (`:133-134`) | `TransferPilot` no nulo (`:131`) | Sí: todas (tecla G, `Main.cs:633-635`) | — |
| `Mision: altura max...` (`:141-144`) | `Telemetry.Samples.Count > 1` (`:139`) | Sí: todas, al segundo registro (`Main.cs:448`) | — |
| `SOBRECALENTAMIENTO:... supero su tolerancia` (`:51`) | `Mode == Destroyed` y `OverheatedPart` no nulo (`:48-51`) | Sí: reingreso (el mando se quema, `FlightSimulator.cs:566-582`) | — |
| `IMPACTO A n m/s: la nave se destruyo` (`:52`) | `Mode == Destroyed` sin `OverheatedPart` (`:48-52`) | Sí: todas, impacto catastrófico (`FlightSimulator.cs:614-624`) | — |
| `Tripulacion n/m a bordo...` (`:175`, `Main.cs:1144-1147`) | `roster.Count > 0` (`Main.cs:1144`) | Sí: todas las que llevan cápsula | — |
| `Desafio {nombre}: {paso, completado, fallido}` (`:176`, `Main.cs:1171-1183`) | siempre (desafío `challenge_10km`, `ChallengeCatalog.cs:56-65`) | Sí: todas (10 km con P; «fallido» destruyéndose, `Challenge.cs:189-192`) | — |
| `Fondos: n creditos` (`:177`, `Hud.Telemetry.cs:188`) | `_income` no nulo; `LoadCareer` siempre lo crea (`Main.cs:2091-2110`), y el texto se refresca cada fotograma (`Main.cs:444`) | Sí: todas | — |
| `Tutorial n/N:...` (`:178`, `Main.cs:1207-1210`) | tutorial sin completar (`Main.cs:1193`) | Sí: todas (4 pasos, `FlightTutorial.cs:22-48`) | — |
| Franja de controles (`Hud.cs:224-244`) | ninguna | Sí: todas; la línea EVA (`Hud.cs:238-241`) sólo con tripulante afuera. `U trasvasar` y `O trasvasar arriba` (`Hud.cs:233-234`) tienen fila propia en la sección del ítem 291, y `F7 salto a superficie` (`Hud.cs:235`) también | — |
| `Audio silenciado` / `Audio activado` (`Main.cs:538`) | ninguna | Sí: todas (F2) | — |
| `Vista del sistema` / `Vista de vuelo` (`Main.cs:575`) | ninguna | Sí: todas (V) | — |
| `Paracaidas desplegados.` (`Main.cs:605`) | `TryDeployParachutes` acepta (`:603`) | Sí: editor con `parachute_2x1`, y la Carga pesada desde el ítem 265 | — |
| `No se puede desplegar: {motivo}` (`Main.cs:609`) | rechazo del núcleo | Sí: DemoRocket y nave de servicio (ninguna lleva paracaídas) | — |
| `No se puede abortar: {motivo}` (`Main.cs:686`) | `AbortResult.Aborted` falso (`:684`) | Sí: DemoRocket (sin torre, `AbortRules.cs:215-221`) | — |
| `Aborto: la capsula se separo...` (`Main.cs:692-693`) | aborto aceptado | Sí: editor con `escape_tower_1x2` y cápsula (`AbortRules.cs:211-237`), y la Carga pesada desde el ítem 265 | — |
| `Las piezas se activan en la vista de vuelo.` (`Main.cs:708`) | `SystemView` o `MapMode` (`:706`) | Sí: todas (M o V, después Alt+clic) | — |
| `No hay ninguna pieza de la nave en ese punto.` (`Main.cs:742`) | clic a más de 1,5 m de toda pieza (`:718-737`) | Sí: todas | — |
| `{pieza}: {motivo}` (`Main.cs:756`) | `ActivationZones.TryActivate` falso (`:754`) | Sí: todas | — |
| `{pieza}: {acción}.` (`Main.cs:762`) | activación consumada | Sí: todas | — |
| `Ascenso completado: orbita con periapsis...` (`Main.cs:813-814`) | `Guidance.OrbitReached` (`:385`) | Sí: todas (P, `Main.cs:786`) | — |
| `Para planificar hace falta estar en una orbita.` (`Main.cs:827`) | `CurrentOrbit` nulo (`:824`) | Sí: todas apoyadas | — |
| `Nodo eliminado.` (`Main.cs:869`) | ninguna | Sí: todas (B) | — |
| `No hay ningun nodo planificado (N para crear uno).` (`Main.cs:880`) | `_node` nulo (`:878`) | Sí: todas (X sin nodo) | — |
| `Sin motor en la etapa activa no hay quema posible.` (`Main.cs:889`) | `BurnDuration` infinito (`:886-887`) | Sí: etapa sin motor (nave del editor) | — |
| `Ejecutando n m/s: quema de...` (`Main.cs:899`) | nodo y motor válidos | Sí: todas | — |
| `Maniobra completada:...` (`Main.cs:915`) | `BurnPhase.Done` (`:905`) | Sí: todas | — |
| `Maniobra abortada: sin combustible o sin motor.` (`Main.cs:919`) | fase distinta de `Done` | Sí: todas (quemar hasta agotar) | — |
| `Elegi un destino con Tab y estate en orbita para transferir.` (`Main.cs:931`) | `_target` o `_plan` nulos (`:929`) | Sí: todas al pulsar G sin destino | — |
| `Hace falta estar en orbita para transferir.` (`Main.cs:938`) | `CurrentOrbit` nulo (`:935`) | Sí: todas apoyadas con destino elegido | — |
| `Transferencia a {destino} iniciada.` (`Main.cs:950`) | plan válido | Sí: todas desde órbita terrestre | — |
| `{motivo del mando}` (`Main.cs:974` y `:1116`) | transición de `HasControl` a falso (`:972`, `:1114`) | Sí: cápsula sin tripulante / sin mando (`CrewControl.WhyNoControl`) | — |
| `No puede volver: {motivo}` (`Main.cs:982`) | `EvaRules.CanReturn` falso (`:980`) | Sí: todas con tripulante afuera | — |
| `{nombre} volvio a bordo.` (`Main.cs:987`) | `Outside` no nulo y retorno aceptado | Sí: todas (H dos veces) | — |
| `No queda tripulacion a bordo.` (`Main.cs:995`) | sin miembros dentro (`:991-993`) | Sí: nave sin cápsula (servicio tras salir el tripulante) | — |
| `No se puede salir: {motivo}` (`Main.cs:1001`) | `EvaRules.CanExit` falso (`:999`) | Sí: todas | — |
| `{nombre} salio de la nave.` (`Main.cs:1014`) | salida aceptada (`:1005`) | Sí: todas con cápsula (H) | — |
| `{motivo de traccion/mochila}` (`Main.cs:1099`) | `AnnounceRejection` con motivo no vacío (`:1088-1101`) | Sí: todas con ruedas o con tripulante afuera | — |
| `{nombre} se quedo sin oxigeno.` (`Main.cs:1140`) | `CrewState.Lost` (`:1138`) | Sí: todas con EVA prolongado | — |
| `{paso} — listo.` (`Main.cs:1203`) | cambio de paso del tutorial (`:1201`) | Sí: todas | — |
| `Aterrizaje completo: +n creditos....` (`Main.cs:1238-1240`) | `reward > 0` y `_income` (`:1233-1235`; `FlightIncome.cs:84-90`) | Sí: todas, despegando y volviendo a aterrizar | — |
| `No hay otras naves en vuelo (Y suelta un modulo de prueba).` (`Main.cs:1584`) | flota con menos de 2 naves (`:1582`) | Sí: todas antes de Y | — |
| `Nave activa: {nombre}` (`Main.cs:1594`) | 2 o más naves | Sí: todas después de Y (C) | — |
| `Modulo soltado a 25 m. Acercate despacio y atraca.` (`Main.cs:1617`) | ninguna | Sí: todas (Y) | — |
| `No hay otra nave cerca para trasvasar.` (`Main.cs:1628`) | flota con menos de 2 (`:1626`) | Sí: todas antes de Y | — |
| `Trasvasados n t de combustible.` (`Main.cs:1644`) | `Moved > 0` tras acoplar (`:1641-1643`) | Sí: DemoRocket + sonda Y, acoplados | — |
| `No se pudo trasvasar: {motivo}` (`Main.cs:1650` y `:1673`) | rechazo de `DockedTransfer.TryTransfer` (`DockedTransfer.cs:51-54`) o de `Vessel.TransferBetweenTanks` (`Vessel.cs:1193-1238`) | Sí: dos naves sin acoplar (Y y después U); con `O`, la activa sin tanque o sin tanque arriba (`Main.cs:1555`, `:1569`) | — |
| `Acople con {nombre}: masa n t.` (`Main.cs:1711`, `Hud.Marks.cs:164-165`) | `VesselMerge.TryMerge` consumado (`Main.cs:1696`) | Sí: DemoRocket + sonda Y | — |
| `Llegada a {destino} en orbita.` (`Main.cs:1726`) | `TransferPhase.Done` (`:1719`) | Sí: todas (G) | — |
| `Transferencia a {destino} abortada.` (`Main.cs:1733`) | fase distinta de `Done` | Sí: todas | — |
| `Nodo: n m/s en... s (...)` (`Main.cs:1759-1761`) | nodo nuevo (`:1748`) | Sí: todas en órbita | — |
| `{cuerpo} no tiene destinos en orbita.` (`Main.cs:1780`) | cuerpo sin hijos (`:1772-1775`) | Sí: todas desde la Luna | — |
| `Sin destino seleccionado.` (`Main.cs:1791`) | fin del ciclo de Tab (`:1786`) | Sí: todas | — |
| `Destino: {nombre}...` (`Main.cs:1802-1805`) | destino elegido | Sí: todas | — |
| `No hay un lanzamiento guardado para revertir.` (`Main.cs:1882`) | `CanRevertToLaunch` falso (`:1880`) | Sí: todas (F4 tras despegar) | — |
| `Vuelo revertido al lanzamiento.` (`Main.cs:1935`) | reversión aceptada | Sí: todas (F4 en plataforma) | — |
| `No se pudo teletransportar: {motivo}` (`Main.cs:1947` y `:1986`) | `TryTeleportToOrbit` / `TryTeleportToSurface` falso (`:1945`, `:1984`) | Sí: todas con la nave destruida (`Teleport.cs:163-167`), que es el único rechazo alcanzable desde la escena | — |
| `En orbita de 100 km sobre {cuerpo}.` (`Main.cs:1965`) | teletransporte a órbita aceptado | Sí: todas (F6) | — |
| `Sistema propio invalido... / No se pudo cargar la partida... / desafios... / carrera...` (`Main.cs:190-206`, `:210`) | archivo de disco roto | Sí: no depende de la nave | — |
| `La partida se guardo, pero no el progreso de desafios:...` (`Main.cs:2080`) | fallo de escritura (`:2078`) | Sí: no depende de la nave | — |
| `El premio se acredito, pero no se pudo guardar la carrera:...` (`Main.cs:2137`) | fallo de escritura (`:2135`) | Sí: no depende de la nave | — |
| `Partida guardada en...` / `No se pudo guardar:...` (`Main.cs:2156`, `:2160`) | F5, con o sin error | Sí: todas | — |
| `Todavia no hay ninguna partida guardada (F5 para guardar).` (`Main.cs:2174`) | archivo ausente (`:2172`) | Sí: todas (F9 sin guardado) | — |
| `La partida no tiene ninguna nave.` (`Main.cs:2184`) | guardado vacío (`:2182`) | Sí: archivo con flota vacía | — |
| `Partida cargada.` / `No se pudo cargar:...` (`Main.cs:2241`, `:2245`) | F9 | Sí: todas | — |

## Dudas

1. **`sin ventana proxima`** (`Hud.Telemetry.cs:94`). Necesita un plan con
   `NextWindowTime` infinito (`TransferPlanner.cs:74`), que `FindNextWindow` sólo
   devuelve si un período es ≤ 0 (`:202-205`, excluido por `:116`) o si no
   encuentra cruce en tres períodos del más lento (`:291`). Con períodos casi
   iguales al del destino la ventana puede caer fuera del horizonte, pero no lo
   comprobé en vuelo: lo dejo como duda, no como alcanzable.
2. **`SOBRECALENTAMIENTO:... supero su tolerancia`** (`Hud.Telemetry.cs:51`).
   Requiere que se queme el módulo de mando (`FlightSimulator.cs:566-582`). El
   camino existe; no medí si un reingreso alcanza los 1000 °C de la cápsula
   (`PartCatalog.cs:77`).
3. **`No se pudo acoplar: {motivo}`** (`Main.cs:1698`). Pide `CanDock` verdadero y
   `VesselMerge.TryMerge` falso, que hoy sólo ocurre por solape
   (`VesselMerge.cs:54`). Posible en una aproximación que encime las piezas, no
   lo verifiqué.
4. **`Todavia no hay una vista de vuelo para ubicar el clic.`** (`Main.cs:714`).
   Sólo falla `TryToWorld` sin fotograma de vuelo dibujado
   (`WorldRenderer.cs:893`), o sea en el primer fotograma. Alcanzable en
   teoría, no lo comprobé.

## Texto que miente (no es inalcanzable, mismo origen)

`Destino {nombre}: sin plan (hace falta estar en orbita)` (`Hud.Telemetry.cs:116-118`)
también se muestra estando en órbita, cuando el plan es nulo porque el destino no
tiene órbita o los radios coinciden (`Main.cs:1802-1804`,
`TransferPlanner.cs:116-125`). La condición que nombra no es la que falló.

## Recuento

`
renglones que imprime Hud*.cs                   41   (Select-String -Path game/Scripts/Hud*.cs
                                                      -Pattern '\\n' → 41 lineas; 5 son las
                                                      fisicas de la franja, que son 2 renglones:
                                                      la franja y su linea de EVA)
avisos de ShowMessage en Main.cs                64   (Select-String -Path game/Scripts/Main.cs
                                                      -Pattern '_hud\.ShowMessage')
total                                          105
filas de las tres tablas                        92   (Select-String -Path
                                                      analisis/HUD-INALCANZABLE.md -Pattern '^\| `')
inalcanzables (ninguna nave, editor incluido)    0
solo con nave armada en el editor                4   (Booster solido, Globo, Ruedas,
                                                      [anclada]) — limite aceptado
cerradas con piezas de fabrica                   3   (Paracaidas y Torre en la Carga
                                                      pesada; Aletas en la Demostracion)
cubiertas en el item 291                         4   (Trasvasados a la etapa de arriba y los
                                                      dos rechazos del trasvase, con O;
                                                      En superficie, con F7)
dudosas (existe el camino, no lo vi en vuelo)    4   (sin ventana proxima, Main.cs:714,
                                                      Main.cs:1698, SOBRECALENTAMIENTO)
alcanzables confirmadas                         81   (filas de la tabla de Alcanzables)
`

La cifra de 36 que declaraba este bloque era de antes del repaso: contaba sólo
los renglones de `Hud.Telemetry.cs` y `Hud.Marks.cs` como 34 y la franja como 2, y
ni siquiera coincidía con el código de su fecha. Los 60 avisos de `Main.cs` son
hoy 64: los cuatro nuevos son los dos sitios del trasvase entre etapas
(`Main.cs:1669` y `:1673`) y los dos del salto a superficie (`Main.cs:1986` y
`:2008`).

## Key Learnings

- El editor es la llave de casi todo el HUD: `Editor.cs:285-345` prueba que las 30
  piezas del catálogo se pueden poner y guardar, así que una línea condicionada
  por una pieza nunca es inalcanzable. Lo que faltaba era que alguna nave de
  fábrica trajera la pieza.
- El delta-v vigilado de `BalanceMarginTests` (±25 m/s sobre 5114,4) es el que
  decide qué pieza entra en la nave de la partida rápida: un par de aletas de
  0,14 t cuesta 5 m/s y entra, un paracaídas de 0,12 t cuesta 39 m/s y no. Por
  eso el paracaídas fue al menú y no a la partida rápida.
- Un texto del HUD puede ser falso sin ser inalcanzable: `Hud.Telemetry.cs:116-118`
  nombra una causa («hace falta estar en orbita») que no es la que anuló el plan.
