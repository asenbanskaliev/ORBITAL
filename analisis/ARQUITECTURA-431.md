# 431 — Arquitectura de lo que cambió el 30/11 (C02 + C05)

Alcance: sólo los frentes que cambiaron después de `ARQUITECTURA-C02.md` —
teclas reconfigurables (`KeyBindings`, `KeyMap`), idioma
(`GameSettings.UiLanguage`, `Localization`), HUD (franja, telemetría, marcas,
fases), barra del editor, enums del núcleo (`AbortRejection`, `TransferBlock`),
guardado (`World`, `GravityRing`, `Crew`, `Tutorials`), `ImpactStep`,
`WorldSettings`, `VideoModes` y `PartColor`.

Método: lectura dirigida de los archivos tocados; barrido de las claves de
`Localization.cs` contra sus lectores en `src/` y `game/` (sin contar
`SelfTest*.cs`); agrupación **sensible a mayúsculas** de los valores repetidos
entre familias; y CodeGraph para el grafo de llamadas. No se ejecutó
`dotnet test` ni Godot: la unidad audita y su único artefacto es este archivo.

Veredictos: `defecto` = rompe algo demostrable · `deuda menor` = hoy compensa o
no se ve, pero dos copias ya pueden divergir · `correcto` = no tocar.

## Recuento

| Gravedad | Cantidad |
|---|---:|
| `defecto` | 2 |
| `deuda menor` | 12 |
| `correcto` | 7 |
| **Total** | **21** |

## Hallazgos, de mayor a menor riesgo

### 1. `defecto` — Seis teclas fijas quedan fuera del mapa y el remapeo las tapa

`KeyAction` (`KeyBindings.cs:11-42`) tiene 29 acciones y ninguna es `P`, `M`,
`V`, `F6`, `F7` ni `F2`: esas seis se despachan a mano en un `switch` que corre
**después** de todas las puertas por tabla. `KeyBindings.TryBind`
(`KeyBindings.cs:124-146`) sólo rechaza la tecla de otra acción, así que el
jugador puede atar, por ejemplo, `Transfer` a `P`. Consecuencia demostrable:
`ApplyTransferKey` (`Main.cs:1906`) consume `P` antes de `case Key.P`
(`Main.cs:769`), y el piloto de ascenso deja de existir; lo mismo pasa con
`M`, `V`, `F6`, `F7` y con `ApplyMuteKey(Key.F2)` (`Main.cs:2627`). La franja
muestra las dos verdades a la vez: `P ascenso automatico` (`Hud.cs:297`) y,
después del remapeo, `P transferir` (`Hud.cs:309`).

El mismo agujero aparece en el otro sentido: `pause.save` y `pause.load` llevan
`(F5)` y `(F9)` dentro del texto de la tabla (`Localization.cs:59-60`, `:362-363`)
y `PauseMenu.cs:67-68` los pinta tal cual, aunque `F5`/`F9` ya pasan por
`KeyMap` (`Main.cs:1664`, `:1689`). Tras reasignar `Save`, el menú sigue
diciendo `F5` y el archivo no se guarda con esa tecla.

Unidad propuesta: una lista `KeyMap.Reserved` (P, M, V, F6, F7, F2 y las
continuas W/S/A/D/flechas) que `KeyMap.TryBind` rechace, y que la franja y los
botones de pausa escriban esas teclas desde esa única lista.

### 2. `defecto` — Una partida nueva se construye con el mundo de la partida guardada

`Main.LoadSolarSystem` (`Main.cs:233-263`) lee `GameFlow.SavePath` siempre que
el archivo exista, sin mirar si se trata de una partida nueva. El camino
"Partida rápida" (`Menu.cs:247`), "nave de ejemplo" (`Menu.cs:191-196`) y la
salida del editor llegan a `Main` con `StartFromSave = false`, pero el mundo se
arma igual con el bloque `World` del archivo viejo (`Main.cs:248-254`). Mientras
tanto el editor escala cada pieza nueva con `GameFlow.Settings.Difficulty`
(`Editor.cs:1960`). Es decir: elegir `Realista` en Ajustes, armar la nave en el
editor y lanzarla deja piezas escaladas con `Realista` dentro de un mundo que
sigue siendo `Normal` porque lo dicta el archivo. La semilla del terreno tampoco
se puede cambiar nunca por la misma razón.

No hay borrado de la partida en ningún flujo (`File.Delete` sólo aparece en los
autotests). La relación con `ARQUITECTURA-C02.md:150-159` es que aquel hallazgo
describía la divergencia a mitad de partida; este muestra que hoy ocurre ya en
el arranque de una partida nueva.

El progreso de tutoriales sufre el mismo desborde: `GameFlow.Tutorials` se lee
perezosamente de `SavePath` la primera vez que alguien pregunta
(`GameFlow.cs:239-250`) y sólo se relee al cargar (`Main.cs:3345`), así que una
partida nueva arranca con los tutoriales que ya estaban completados en la
partida vieja, aunque su docstring dice que el progreso «vive dentro de la
partida» (`GameFlow.cs:231-238`).

Unidad propuesta: pasar `wantsSave` a `LoadSolarSystem` (leer el mundo del
archivo sólo al continuar) y, en la misma decisión, vaciar o releer el progreso
de tutoriales al empezar una partida nueva. **Requiere decisión del
propietario**: ¿el mundo y el tutorial son de la partida o de la instalación?

### 3. `deuda menor` — La franja de controles nombra acciones desde dos familias

Casi toda la franja sale de `hud.controls.*` (39 etiquetas, contando la línea de
EVA), pero la palabra de EVA sale de `keys.action.eva` (`Hud.cs:328`). La
consecuencia no es cosmética: renombrar `keys.action.eva` cambia la franja, y
renombrar cualquiera de esas 39 no. Además, nueve de esas etiquetas
repiten la palabra de la acción que la lista de ajustes escribe desde
`keys.action.*`: `launch`, `abort`, `target`, `transfer`, `pump`, `revert`,
`log`, `pause` y `timeWarpReset` (en español siete son idénticas byte por byte y
dos cambian sólo la caja; en inglés las nueve cambian la caja). El mismo texto
queda con dos dueños, que es lo que ya pasó con `hud.marks.phase.*`/`hud.phase.*`
y se corrigió en el 428.

Unidad propuesta: agregar `hud.controls.eva` = `EVA` y usarla en `Hud.cs:328`,
de modo que la franja tenga una sola familia; si se prefiere una sola fuente,
usar `KeyMap.ActionName` para todas y ajustar la prueba de ancho, que hoy exige
el texto español actual.

### 4. `deuda menor` — El aviso de aborto arma la frase en el núcleo y duplica la tabla

`AbortRules.RejectionText` (`AbortRules.cs:278-286`) sigue conteniendo las cuatro
frases del rechazo, que ahora también viven en `hud.telemetry.tower.reason.*`
(`Localization.cs:231-234`). Las dos copias **ya divergen**: el núcleo escribe
con tildes (`AbortRules.cs:281`, `:284`) y la tabla sin ellas. `Main.cs:2171`
compone el aviso con la frase del núcleo, así que con el idioma en inglés el HUD
publica el motivo traducido (`Hud.Telemetry.cs:537`) y el aviso de la misma
pulsación sigue en español. El fragmento `analisis/cambios/427-nucleo-textos-hud.md:16-20`
declara que el aviso queda en español, pero no que sea una segunda copia.

Unidad propuesta: que `AbortResult` lleve el `AbortRejection` y que el aviso de
vuelo salga de la tabla, con una clave nueva de tipo `flight.abort.*`.
**Cambia API pública** de `Ors.Core`, que consume `Main.cs:686`; decisión del
propietario.

### 5. `deuda menor` — Los cuatro bloques nuevos del guardado no suben la versión

`SaveGameService.CurrentVersion` sigue en `2` (`SaveGame.cs:411`) y los
docstrings de `World`, `GravityRing`, `Tutorials` y `Crew` justifican no subirla
porque "un lector viejo ignora el campo desconocido" (`SaveGame.cs:218-222`,
`:234-238`, `:249-253`). Eso es cierto, pero una compilación vieja acepta el
archivo —`Load` sólo rechaza `> CurrentVersion` (`SaveGame.cs:877-881`)— y al
volver a guardar lo reescribe sin tripulación, sin giro, sin mundo y sin
tutoriales. El jugador que alterna versiones pierde estado sin ningún aviso.

Unidad propuesta: `CurrentVersion = 3`. Los lectores de 3 siguen aceptando 1 y 2
(`FirstSupportedVersion = 1`, `SaveGame.cs:417`); los de 2 rechazan el archivo
nuevo con el mensaje que ya existe.

### 6. `deuda menor` — Las dos persistencias nuevas no tratan igual el archivo bloqueado

`KeyBindingsStore.Load` atrapa `IOException` y `UnauthorizedAccessException`
(`KeyBindingsStore.cs:100-104`) y devuelve fábrica. Su hermano
`GameSettingsStore.Load` sólo atrapa `IOException` (`GameSettingsStore.cs:65-68`),
así que un `ajustes.json` sin permisos de lectura lanza desde
`GameFlow.Settings` (`GameFlow.cs:110`) y se lleva la escena, mientras el mismo
problema en `teclas.json` sólo pierde el remapeo.

Unidad propuesta: alinear el `catch` de `GameSettingsStore.Load` con el de
`KeyBindingsStore.Load`.

### 7. `deuda menor` — Dos de las cuatro tablas enum→clave caen en vacío, no en «desconocido»

`TowerReasonKey` (`Hud.Telemetry.cs:728-735`) y `TransferBlockKey`
(`Hud.Format.cs:111-120`) devuelven `string.Empty` en el `_`, mientras
`BurnPhaseKey`/`TransferPhaseKey` usan una clave `unknown` explícita
(`Hud.Marks.cs:325`, `:345`). `Localization.Get("")` devuelve cadena vacía
(`Localization.cs:669-677`), de modo que un valor nuevo del enum no se ve como
«desconocido» sino como una frase rota: `Destino Luna: sin plan ` o una tercera
celda vacía en la torre. Hoy `TransferBlock` tiene sus seis valores mapeados y
`AbortRejection.None` no llega a esa ruta, así que la guarda es defensiva; pero
es la misma clase que el HUD ya evita en las fases.

Unidad propuesta: `hud.telemetry.noPlan.unknown` y
`hud.telemetry.tower.reason.unknown`, o reutilizar la política de las fases.

### 8. `deuda menor` — `RestoreCrew` acepta estados que el resto del vuelo no produce

`SaveGameService.RestoreCrew` (`SaveGame.cs:1055-1123`) enrola cada entrada sin
mirar cupo ni coherencia. Tres estados imposibles entran por ahí:

- dos entradas con `State = OnEva`; `CrewRoster.Outside` devuelve sólo la
  primera (`CrewRoster.cs:44`) y la segunda queda afuera, invisible e
  inalcanzable;
- un `OnEva` sin posición: `saved.PositionX ?? 0.0`
  (`SaveGame.cs:1101-1103`) lo deja en el centro del cuerpo, dentro del planeta;
- más tripulantes que `CrewCapacity`, o dos con el mismo nombre: `Add` sólo
  compara por referencia (`CrewRoster.cs:65-74`).

El escritor siempre escribe la posición del que está afuera
(`SaveGame.cs:671-679`), así que estos casos sólo llegan desde un archivo editado
a mano; y el lector sí rechaza otros valores inválidos (enum desconocido,
reservas negativas, no finitos) en el mismo método, de modo que el hueco es
inconsistente con su propio contrato.

Unidad propuesta: validar en `RestoreCrew` un solo `OnEva`, posición obligatoria
para `OnEva`, nombres únicos y cupo ≤ capacidad; o mover esa validación a
`CrewRoster.Add`.

### 9. `deuda menor` — El mismo enum `Difficulty` se persiste de dos formas

`GameSettings.Difficulty` (`GameSettings.cs:36`) se guarda como número, porque
`GameSettingsStore.Options` no tiene `JsonStringEnumConverter`
(`GameSettingsStore.cs:14-17`). El mundo de la partida guarda el mismo enum por
nombre y lo justifica: «un archivo legible que diga `"Hard"` se diagnostica sin
mirar el código» (`SaveGame.cs:263-274`). Dos formatos para el mismo dato: el
ajuste se lee peor a mano y su lector tolerante convierte un texto inválido en
*todos* los valores de fábrica (`GameSettingsStore.cs:42-50`).

Unidad propuesta: una sola convención (texto). **Cambia `ajustes.json`**:
decisión del propietario.

### 10. `deuda menor` — El HUD copia el predicado de carenado y ya no coincide con el núcleo

`Hud.IsFairingPart` (`Hud.Telemetry.cs:766-768`) exige `Category == Aerodynamic`
**y** `Id.StartsWith("fairing")`; la regla privada del núcleo
(`ActivationZone.cs:743-744`) sólo mira el prefijo, con la constante
`FairingIdPrefix = "fairing"` (`ActivationZone.cs:116`). El propio comentario
admite la copia. Hoy coinciden porque el catálogo no tiene carenados que no sean
aerodinámicos, no porque la regla sea la misma; y el literal `"fairing"` está
duplicado. El anillo de gravedad, en el mismo archivo, hace lo contrario y bien:
pregunta a `ActivationZones.GravityRingRadius` (`Hud.Telemetry.cs:680-689`).

Unidad propuesta: `internal static bool IsFairing(PartDefinition)` en `Parts`,
usado por `ActivationZone` y por el HUD.

### 11. `deuda menor` — El predicado «mando tripulado» tiene una tercera copia en `AbortRules`

`ARQUITECTURA-C02.md:168-174` documentó dos copias del filtro
(`CrewControl.HasCrewedCommand`, `CrewControl.cs:68-71`, y `EvaRules.HatchOf`,
`EvaRules.cs:543-547`). `AbortRules.CapsuleOf` (`AbortRules.cs:392-400`) agrega
la tercera con el mismo `Attached && Category == Command && CrewCapacity > 0`
(`:394-396`), y es la que decide el rechazo nuevo `NoCapsule` del 427. La
variante de `AbortRules` además cae a cualquier pieza de mando si no hay
tripulada, lo que la vuelve una cuarta variante del criterio.

Unidad propuesta: extender la unidad 7 de C02 —
`CrewControl.CrewedCommand(Vessel)`— y usarla también en
`AbortRules.CapsuleOf` (con el respaldo explícito documentado donde corresponde).

### 12. `deuda menor` — Tres rastros documentales que hoy dicen lo contrario del código

- `Localization.Has` lleva la remark «hoy sólo la llama `LocalizationTests`»
  (`Localization.cs:680-682`), pero `KeyMap.ActionName` la llama en producción
  (`KeyMap.cs:82`). La remark de `MissingKeys` (`:684-686`) sigue siendo cierta.
- `analisis/HUERFANOS.md:108` repite la misma fila («0 llamadores»), igual que
  la fila falsa de `CanWarpAtAltitude` que señaló `REVISION-C11.md:86`.
- El fragmento pendiente `analisis/cambios/tutorial-progreso.md:60-64` propone
  escribir en `ESTADO.md` que el progreso «no se persiste todavía». Ya se
  persiste: `SaveGame.cs:260`, `:618`, `:628-639` y `GameFlow.cs:239-258`. Si el
  padre aplica ese fragmento al cerrar la tanda, `ESTADO.md` queda falso.

No hace falta código: corregir la remark, actualizar la fila de `HUERFANOS.md` y
**no aplicar** ese fragmento (o reescribirlo con el estado real).

### 13. `deuda menor` — La caché de la franja no evita el trabajo que declara

El comentario de `_controlsText` dice que se guarda «para no volver a dar forma
a la etiqueta en cada fotograma: el texto sólo cambia cuando el tripulante sale o
vuelve» (`Hud.cs:107-112`). Pero `_Process` llama `UpdateControls` en cada
fotograma (`Hud.cs:360`), y `UpdateControls` vuelve a llamar `ControlsText`
antes de comparar (`Hud.cs:151-162`): se arman las seis líneas, con 39 llamadas a
`Localization` y 30 a `KeyMap.Label` (cada una con su búsqueda en el
diccionario), para descubrir que el texto es el mismo. Lo que se ahorra es
asignar `Label.Text` y recolocar, no el formateo.

Unidad propuesta: recalcular sólo cuando cambian las teclas o el estado EVA (por
evento), o al menos guardar las teclas resueltas y no volver a resolverlas.

### 14. `deuda menor` — El panel repite la escalera de tiempo acelerado

`SettingsPanel` escribe las etiquetas de la escalera a mano y recorta contra el
mismo literal que el núcleo: `string[] speeds = { "1x", "2x", "3x", "5x" }` y
`Math.Clamp(..., 0, 3)` (`SettingsPanel.cs:332-333`), con el deslizador limitado
a `3` (`:102`). `ARQUITECTURA-C02.md:104-115` documentó las copias del núcleo
(`TimeWarpController`, `GameSettings.Clamped`, `WindowJump`) y no pudo ver esta,
que vive en `game/`. Si la escalera gana un escalón, el panel mostrará una
etiqueta que no corresponde al índice.

Unidad propuesta: exponer las etiquetas de `TimeWarpController` y usarlas en el
panel.

## Correcto (no tocar)

| # | Evidencia | Por qué |
|---|---|---|
| 15 | `VideoModes.Supported` (`VideoModes.cs:26-34`) es la única lista: la usa `GameSettings.Clamped` (`GameSettings.cs:84-86`), el panel (`SettingsPanel.cs:139-142`) y `ApplyVideo` (`GameFlow.cs:169-199`). | Una fuente para ofrecer, recortar y aplicar. |
| 16 | `PartColor.TryParse`/`ToHex` (`PartColor.cs:19-52`) es el único parseo y formato; el guardado lo usa para rechazar (`SaveGame.cs:549-558`) y el renderizador para pintar (`WorldRenderer.cs:560-563`). | Cuantizado a 8 bits, validado al cargar, sin segunda conversión. |
| 17 | `ImpactStep` (`ChallengeStep.cs:211-238`) hereda `ChallengeStep` y está en el catálogo (`ChallengeCatalog.cs:119`). | No es un huérfano ni una regla nueva: reutiliza el contrato y la puerta existentes. |
| 18 | El giro del anillo viaja: `CaptureGravityRing` (`SaveGame.cs:692-707`), `RestoreState` (`:1018-1021`), `ArtificialGravity.CaptureState/RestoreState` (`ArtificialGravity.cs:375-417`). La tripulación: `CaptureCrew` (`SaveGame.cs:649-685`), `RestoreCrew` (`:1055-1123`). | **Cierra** los hallazgos 1 y 2 de `ARQUITECTURA-C02.md`; el estado en tablas estáticas sigue, pero el guardado ya no lo pierde. |
| 19 | El idioma de producción tiene un solo escritor: `GameFlow.SaveSettings` → `ApplyLanguage` (`GameFlow.cs:113-130`), llamado desde `Menu.cs:47` y `Editor.cs:94`; el resto de `Localization.SetLanguage` vive en los autotests (`SelfTest*.cs` y el cuerpo de `RunEditorSelfTestBody`, `Editor.cs:138-1280`). | No repite el defecto del silencio (dos escritores). El estado en memoria y el guardado coinciden por construcción. |
| 20 | `Settings → Text` es la única arista nueva entre áreas: `GameSettings.cs:59`, `:93`, y `Text` no importa ninguna otra área (barrido de `using`). | Una sola dirección y sin ciclo. **Deja desactualizada** la frase de `ARQUITECTURA-C02.md:279-281` («`Text` sólo se consume desde la capa de juego»): ahora lo consume `Settings`. |
| 21 | `hud.marks.phase.*` ya no existe: quedan 28 entradas `hud.phase.*` (14 por idioma) y una sola por frase. | La duplicación que el 428 corrigió no volvió a aparecer. |

## Dependencias nuevas y su dirección

| Arista | Dónde | Veredicto |
|---|---|---|
| `Settings → Text` | `GameSettings.cs:59`, `:93` | Una sola dirección; el enum `Language` es un valor, no una regla. Correcto. |
| `World → Career` | `WorldSettings.cs:1`, `:38`; ya existía en `DefaultSolarSystem.cs:1` y `SolarSystem.cs:1`. `Career` no importa `World`. | Sin ciclo. El constructor del mundo depende del módulo de carrera por `Difficulty`; es la otra cara del hallazgo 11 de C02, no un ciclo nuevo. |
| `Persistence → Physics/Crew` | `SaveGame.cs:694`, `:1020`, `:651`, `:1062` | Nueva en el sentido de que la persistencia ahora conoce las tablas estáticas de `ArtificialGravity` y `CrewRoster`. Es el precio de no perder estado (C02 #1/#2); correcto mientras no crezca. |
| `SettingsPanel → Menu` | `SettingsPanel.cs:522-532` recorre los padres y llama `Menu.RefreshTexts`. | El hijo conoce el tipo del padre. Hoy funciona y está documentado; una señal de Godot lo evitaría. Deuda menor sin unidad propuesta. |

## Ya documentado (no se repite)

| Tema | Dónde | Estado hoy |
|---|---|---|
| El giro del anillo no viajaba | `ARQUITECTURA-C02.md:26-38` | **Corregido**: `SaveGame.cs:617`, `:1018`; ver hallazgo 18. |
| La tripulación fuera se perdía | `ARQUITECTURA-C02.md:40-49` | **Corregido**: `SaveGame.cs:651`, `:1062`; ver hallazgo 18. |
| Estado por objeto en tablas estáticas | `ARQUITECTURA-C02.md:67-78` | Sigue el patrón (`ArtificialGravity.cs:58`, `CrewRoster.cs:20`); el guardado lo puentea. |
| El techo de warp duplicado | `ARQUITECTURA-C02.md:104-115` | Sigue en el núcleo (`GameSettings.cs:70`); la copia del panel es el hallazgo 14. |
| La dificultad tiene dos dueños | `ARQUITECTURA-C02.md:150-159` | Sigue abierto; el hallazgo 2 es su consecuencia en una partida nueva. |
| `GravityRingGravity = 9.8` | `ARQUITECTURA-C02.md:176-183` | Sigue: `ActivationZone.cs:133`, `:539`. |
| `TutorialProgress` sin puerta de entrada | `REVISION-C11.md:77` | **Corregido después de C11**: `GameFlow.cs:239-258`, `Editor.cs:1761`, `Main.cs:1373`. El fragmento de `tutorial-progreso.md` quedó atrás (hallazgo 12). |
| `PauseMenu.ToggleOnKey` sólo de autotest | `REVISION-C11.md:79` | Sigue: única llamada en `SelfTest.Pause.cs:87-95`. |
| `KeyMap.Bindings` sin lector | `REVISION-C11.md:81` | Sigue: sólo `KeyBindingsTests.cs:238-239`. |
| `ResetAllKeys` sin llamador | `REVISION-C11.md:82` | Sigue: sólo la declaración (`GameFlow.cs:101`). |
| `GameSettings.CurrentVersion` sin lectores | `REVISION-C11.md:83` | Sigue: cero apariciones fuera de su declaración. |
| Fila falsa de `CanWarpAtAltitude` | `REVISION-C11.md:86` | Sigue la fila de `HUERFANOS.md:100`. |
| Guarda inalcanzable de resolución | `REVISION-C11.md:89` | Sigue en `SettingsPanel.cs:327`; el selector de idioma repite la forma en `:238` (misma clase, no se reabre). |

## Unidades propuestas

| # | Cambio | Riesgo |
|---|---|---|
| 1 | `KeyMap.Reserved` + rechazo en `KeyMap.TryBind`; franja y pausa escriben las teclas fijas desde esa lista | Bajo: no cambia ninguna tecla de fábrica |
| 2 | Pasar `wantsSave` a `LoadSolarSystem` y vaciar/releer el progreso de tutoriales al empezar una nueva | **Decisión del propietario**: alcance del mundo y del tutorial |
| 3 | La franja toma también EVA de `hud.controls.*` (o todas de `KeyMap.ActionName`, con la prueba de ancho ajustada) | Bajo: `EVA` se escribe igual en los dos idiomas |
| 4 | `AbortResult` lleva `AbortRejection`; el aviso sale de la tabla | **Cambia API pública** de `Ors.Core` |
| 5 | `SaveGameService.CurrentVersion = 3` | Bajo: los lectores nuevos siguen leyendo 1 y 2 |
| 6 | Alinear el `catch` de `GameSettingsStore.Load` | Nulo |
| 7 | Clave `unknown` en las dos tablas enum→clave | Nulo |
| 8 | Validar coherencia de tripulación en `RestoreCrew` | Bajo: sólo archivos editados a mano |
| 9 | Un solo formato (texto) para `Difficulty` | **Cambia `ajustes.json`** |
| 10 | `Parts.IsFairing` compartido por núcleo y HUD | Bajo: mismo prefijo |
| 11 | Extender la unidad 7 de C02 a `AbortRules.CapsuleOf` | Bajo: mismo filtro, con el respaldo explícito |
| 12 | Corregir la remark de `Localization.Has`, la fila de `HUERFANOS.md` y no aplicar el fragmento de tutoriales | Nulo |
| 13 | Recalcular la franja por evento | Bajo: mismo texto |
| 14 | Etiquetas de la escalera desde `TimeWarpController` | Bajo: mismos literales |

## Key Learnings

- Las teclas reconfigurables destaparon el patrón de siempre: un valor que el
  mapa no conoce (P/M/V/F6/F7/F2) y un texto que lo repite (`pause.save`). La
  regla no está en el remapeo, está en quién es dueño de la tecla.
- El guardado aditivo sin subir la versión protege al lector nuevo, no al
  archivo: una compilación vieja lo acepta y lo reescribe sin los bloques que no
  entiende. La versión existe para negarse, no para adivinar.
- Las duplicaciones que quedan ya no son de fórmula sino de *predicado*
  (carenado, mando tripulado) y de *texto de interfaz* (franja contra ajustes):
  son las que ninguna prueba de física va a delatar.
