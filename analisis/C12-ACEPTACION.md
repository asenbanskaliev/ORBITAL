# C12 - Aceptación final por criterios (ítem 520)

Verificación de solo lectura del candidato integrado. No se integró nada, no se
cambió estado y no se tocó `<repo>` ni el código: el único artefacto es este
archivo. El ítem 577 volvió a medir con la puerta (`tools/verify.ps1`) y con el
script de cobertura; el único artefacto sigue siendo este archivo.

## Referencia

| dato | valor |
| --- | --- |
| `master` de la primera verificación | `37c14ba` (`docs: cerrar el 518 y abrir el 523`), con 517, 518 y 519 ya integrados |
| copia de trabajo | `%TEMP%\c12-acept-b-4b575ea4`, tomada de `<repo>` sin `.git`, `.codegraph`, `bin`, `obj` ni `.godot` |
| worktree de la unidad | `<repo>-worktrees\ors-c12-criterios`, en `5b92802` |
| medición del ítem 577 (01/12/2026) | `master` en `677605c`; worktree `<repo>-worktrees\ors-aceptacion-c12` en `af7b61e` (`feat/aceptacion-c12`) |

**Carrera medida**: `master` avanzó dos veces durante la primera verificación
(`5b92802` a `0cd1f19` a `37c14ba`). La tabla se volvió a medir entera el
01/12/2026 sobre `af7b61e` (ítem 577). Si `master` vuelve a avanzar, se repite
la fila 1.

## Recuento

| veredicto | criterios |
| --- | ---: |
| **aprobado** | **20** |
| **pendiente por C08** | **0** |
| **pendiente por C04** | **0** |
| **pendiente por C07** | **0** |
| **pendiente por documentación** | **0** |
| total | 20 |

El único criterio pendiente es la fila 6 (C07): `127 / 129` suites con auditoría
por mutación, y el ítem 576 es quien lo cierra. Las otras diecinueve filas tienen
evidencia medida y veredicto.

## Criterios

| # | criterio | comando | línea literal | veredicto |
| ---: | --- | --- | --- | --- |
| 1 | C12 build limpio | `pwsh -File tools/verify.ps1` en el worktree `ors-aceptacion-c12` | `[verde] build OK (codigo 0)` y `Compilación correcta.` con `1 Advertencia(s)` (`TelemetryTests.cs(232,9)`, xUnit2013) y `0 Errores` | aprobado |
| 2 | C12 suite completa | ídem | `linea final: Correctas! - Con error:     0, Superado:  1080, Omitido:     0, Total:  1080, Duración: 2 s - Ors.Core.Tests.dll (net8.0)` | aprobado |
| 3 | C12 las 27 escenas | ídem | `[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.` y `readme: 27 verificaciones sin ventana, coincide con las escenas` | aprobado |
| 4 | C12 recorrido real de jugador | no existe comando headless; la lista está en `analisis/C08-VERIFICACION-VISUAL.md` y el resultado en `analisis/C08-VENTANA-RESULTADO.md` | `16` filas `V1` a `V16` con veredicto y captura en cuatro pasadas (534, 550, 570 y 574); el vacío de bitácora se declara `no ejecutado` en ventana y lo cubre `HUDTEST ingles_vuelo` (`texto="... Log: no samples..."`) | aprobado |
| 5 | C12 revisión independiente | `Get-ChildItem analisis -Filter REVISION-*.md` | `10` archivos: `9` de la serie numerada (455, 466, 479, 488, 501, 509, 525, 535 y 553) más `REVISION-C11.md`; el último veredicto es el `553` (`\| defecto \| 1 \|`) y el ítem 557 lo corrigió (`- [x] 557`) | aprobado |
| 6 | cobertura de auditorías (C07) | `pwsh -File tools/cobertura-mutacion.ps1` (ítem 576, 1/12/2026) | `suites con auditoria: 129 / 129`, `suites sin auditoria: 0`, `== Huecos abiertos (0)` y `397 auditadas + 683 en suites auditadas sin auditar + 0 en suites sin auditar = 1080   [OK]` | aprobado |
| 7 | ítem 173 sin publicar | `git tag -l`; `git rev-parse --short master`; `CHANGELOG.md:5` | `0` etiquetas; `677605c`; `## [Sin publicar]` | aprobado (local) |
| 8 | ítem 517: eventos de bitácora (P8) | `git log --oneline -1 f92b498` y la fila `517` de `TODO.md` | `f92b498 feat(bitacora): los eventos de vuelo tambien se registran`; `- [x] 517` | aprobado |
| 9 | ítem 518: lista visual (C08) | `Test-Path analisis/C08-VERIFICACION-VISUAL.md` | `True`; `185` líneas y filas `V1` a `V16` (`:82-97`) | aprobado |
| 10 | alcance restante de C04 | `analisis/C04-CIERRE.md` (ítem 547, 1/12/2026) y las búsquedas de esa unidad | censo con destino medido: `5` filas cerradas por ítem, `6` declaradas fuera de alcance y `2` con unidad documental; `Landmark` = 0 y `flatZone` = 0 siguen en cero y se declaran fuera de alcance | aprobado |
| 11 | vigencia de las evidencias (ítem 521) | `ESTADO.md:37-43` y `:82-89` contra las filas 2, 3 y 6 | `Casos de prueba \| 1080`; `Suites \| 129`; `28 únicas (29 coincidencias)` (medido: `coincidencias=29 unicas=28`); `27 (24 en SelfTest.cs + --menu-test + --editor-test + --hub-test)`; `127 de 129; sin auditar: CoRotationTests y RelativeImpactTests`; `387 de 1080 (35,8 %)` y `= 1080 [OK]` | aprobado |
| 12 | dos textos vencidos (ítem 523) | `HUDTEST ingles` (escena `--hud-test`) y `game/Scripts/Hud.cs:284-288` | `HUDTEST ingles ancho=895/1280 alto=123/720 lineas=6 entra=True restan_espanol=ninguna faltan_ingles=ninguna restaurado_espanol=True ok=True`; `Hud.cs:286-287` ya no afirma que la telemetría sigue en español: mide la etiqueta (`MeasureTelemetry`) | aprobado |
| 13 | C01 inventario y cobertura | | aprobado |
| 14 | C02 arquitectura y diseño | `analisis/ARQUITECTURA-431.md:1`, `REVISION-455.md`, `REVISION-466.md` y filas `[x]` 437, 438, 458, 459, 464, 470, 472, 473, 476, 481, 482, 495 | `C02 + C05`; `12` filas cerradas | aprobado |
| 15 | C03 implementación funcional | suite de la fila 2 | `Superado: 1080`; lo que restaba eran carencias de C04 y ya tienen destino medido en `analisis/C04-CIERRE.md` | aprobado |
| 16 | C05 cableado funcional | `ARQUITECTURA-431.md` y filas `[x]` 475, 477, 487, 506 | `4` filas cerradas | aprobado |
| 17 | C06 física y precisión | filas `[x]` 392, 393, 401, 403, 452, 456 | `6` filas cerradas | aprobado |
| 18 | C09 rendimiento | `--perf-test` de la fila 3, más `analisis/TIEMPOS-TANDA.md:3` | `PERFTEST veredicto digest=ok presupuesto=ok perfil=no` y `digest=1713c240` con `ok=True` | aprobado |
| 19 | C10 robustez y persistencia | `--save-test`, `--fleet-test` y `--revert-test` de la fila 3, más `analisis/PERSISTENCIA-434.md:1` | `SAVETEST OK`, `FLEETTEST OK` y `REVERTTEST OK` (`codigo=0`); el detalle de la unidad de C10 sigue siendo `SAVETEST 3` en `ok=True`, `FLEETTEST OK` y `REVERTTEST 2` en `ok=True` | aprobado |
| 20 | C11 auditoría independiente | los `10` informes `analisis/REVISION-*` | `REVISION-509.md:11` daba `defecto = 0`; el último, `REVISION-553.md:24`, da `\| defecto \| 1 \|` y el ítem 557 lo corrigió | aprobado |

Notas de lectura de la tabla:

- `perfil=no` en la fila 18 **no es un fallo**: `SelfTest.World.cs:630` define
  `profileDecides = HasFlag("--perfil")`, y sin esa bandera el presupuesto no
  entra en el código de salida (`:636`). Lo que decide es el `digest` y
  `measuredOk`, y ambos dan `ok=True`.
- La fila 7 se apoya en evidencia local. El estado remoto **no se pudo medir**:
  no hay refs de `origin` en el clon, `git log origin/master` falla con
  `fatal: ambiguous argument`, y no hay red autorizada.
- Sobre `af7b61e`, `TODO.md` tiene abiertas dos filas y ninguna más: `576` (las
  dos suites sin auditoría por mutación) y `577` (esta unidad).

## Lo que dependía de C08

**Cerrado por los ítems 534, 550, 570 y 574.** El ítem 518 fijó la lista:
`analisis/C08-VERIFICACION-VISUAL.md` (hoy `185` líneas) numera `V1` a `V16` y
declara que quien haga la ventana responde aprobado o fallido por fila. Las
cuatro pasadas de `analisis/C08-VENTANA-RESULTADO.md` dan veredicto y captura a
las dieciséis filas. El único elemento que la ventana no pudo mostrar —el vacío
de la bitácora— queda **`no ejecutado`** y lo cubre `HUDTEST ingles_vuelo`
(`texto="... Log: no samples..."`).

De los siete `R#` que ese documento lista en `:24-30`, las pasadas descartan
`R1` y `R3`, corrigen `R7`, confirman `R8` y miden `R4` en V16 (la línea se
recorta con `...` y entra en el lienzo); `R6` y `R9` no tienen medición propia.
Lo que sigue abierto y no bloquea la fila 4: la lista de teclas de Ajustes corta
una fila, el doble valor de `Altura` entre telemetría y pausa y los acentos
inconsistentes del castellano (`C08-VENTANA-RESULTADO.md:299-302`).

Lo ya medido en headless: `--system-test`, `--hud-test`, `--design-test`,
`--menu-test` y `--pause-test` en verde (fila 3), geometría de cinco pantallas
(435) e inglés completo en HUD, menú y pausa.

## Lo que dependía de C04

**Cerrado por el ítem 547.**
de entonces: 10 cerradas, 13 declaradas, **14 sin dueño**, 9 fuera de alcance y 2
sin determinar. El ítem 547 midió esas catorce filas el 1/12/2026 y el detalle,
con su búsqueda, está en `analisis/C04-CIERRE.md`. Cinco ya están cerradas, y sus
anclas vivas no son las que citaba el censo: **A3** por el 436 (`Main.cs:668`
pasa `settings.HeatMultiplierFor(difficulty)` al vuelo), **P4** por el 516
(`DrawString` en `WorldRenderer.cs:1086`), **P8** por el 517
(`FlightEvent.cs:18-34`), **P12** por el 536 (`SandboxOptions.cs:26-34`) y
**P16** por el 540 (`Hub.cs:21`).

Las nueve restantes quedaron así:

| fila | estado medido el 1/12/2026 | destino |
| --- | --- | --- |
| Etiquetas de superficie (P3) | `Landmark` = 0: el 516 rotuló los nombres del mapa, no la superficie | declarada fuera de alcance: contenido (31 cuerpos con nombre y ángulo) |
| Zonas planas de terreno (W2) | `flatZone` = 0; el relieve es ruido puro (`TerrainGenerator.cs:48-57`) | declarada fuera de alcance: contenido de terreno |
| Menú de objeto del mapa (P2) | `PopupMenu`/`ContextMenu`/`TrySelect` = 0; el clic del vuelo es `Alt + izquierdo` (`Main.cs:940`) | declarada fuera de alcance: interfaz |
| M3 (`MultiStepToggleSequenceModule`) | 0 apariciones; no hay menú de pieza ni estado animado | declarada fuera de alcance: misma raíz que `ToggleModule` |
| M7 (cuatro detalles) | cardán conmutable por el 440 (`PartInstance.cs:108`) y separación tapada declarada por el 443; `overwriteOnStage` y `seats` = 0 | cerrada 2/4; los otros dos, fuera de alcance |
| E1 (arrastre) |290`) | unidad nueva de documentación |
| P18 (tutoriales) | la función existe (`BuildTutorial.cs:14`, `FlightTutorial.cs:16`); `tutorial` = 0 en
| Música | `music` = 0 y ningún archivo de audio; cinco sonidos sintetizados (`AudioSystem.cs:11`) | declarada fuera de alcance: contenido |
| Traducción externa | dos idiomas en tabla compilada, 330 claves cada uno (`Localization.cs:51`, `:395`) | declarada fuera de alcance: formato nuevo |

Lo que queda de C04 no es código: son dos filas de
P18), con unidad documental. La tabla de arriba reemplaza al punto 5 de la lista
de cierre anterior, que todavía nombraba cuatro carencias de producto.

## Lo que falta para cerrar C12

**No queda ningun item abierto.** El item 576 cerro la ultima fila el 01/12/2026: cobertura-mutacion.ps1 da 129 / 129 suites auditadas,   sin auditar,   huecos abiertos y 397 auditadas + 683 + 0 = 1080 [OK]. Las dieciseis mutaciones de PRUEBAS-DIENTES-COROTACION-IMPACTO.md y las dos aserciones que cerraron las ramas verdes son la evidencia.

Cerrado desde la foto anterior:

- ~~Ítem 522 (C07)~~: la cobertura ya no está en `125 / 126`; el ítem 545 la
  llevó a `127 / 127` y las dos suites nuevas de la tanda la dejaron en
  `127 / 129`. Lo que resta es el ítem 576.
- ~~Ítem 521 (documentación)~~: `ESTADO.md` publica hoy `1080` casos, `129`
  suites, `28 únicas (29 coincidencias)` banderas, `27` autotests y `127 de 129`
  suites auditadas (`ESTADO.md:37-43` y `:82-89`).
- ~~Ítem 523 (textos)~~: `Hud.cs:286-287` ya no afirma que la telemetría sigue en
  español y `HUDTEST ingles` da `restan_espanol=ninguna`; el ítem 524 re-ancló
  las dos citas desplazadas.
- ~~Recorrido real con ventana (C08)~~: las cuatro pasadas de los ítems 534, 550,
  570 y 574 dan veredicto y captura a las dieciséis filas `V1` a `V16`.
- ~~Decisión de alcance del propietario (C04)~~: `analisis/C04-CIERRE.md` (ítem
  547) asigna destino medido a las catorce filas sin dueño.
- ~~Repetir la fila 1 sobre el candidato final~~: la tabla se volvió a medir
  entera el 01/12/2026 sobre `af7b61e` (ítem 577).

## Riesgos

- **La tabla es una foto de `af7b61e`.** `master` pasó por `5b92802`,
  `0cd1f19`, `37c14ba` y `1c1dc65`, y hoy está en `677605c`. La fila 1 vale para
  el worktree medido, no para el árbol posterior.
- **La revisión independiente no cubre lo último.** El informe más nuevo es el
  `553`, que mira el diff `c8d1061..4193c36` y deja fuera `Localization.cs` y
  `Hud*.cs` porque el 543 los iba a reescribir; lo que entró después (555 a 575)
  no tiene pasada fresca.
- **C07 no cierra hasta el ítem 576.** `127 / 129`: `CoRotationTests` (5) y
  `RelativeImpactTests` (5) nacieron en 568 y 562 sin fila de auditoría por
  mutación.
- **La ventana aprobó las dieciséis filas con defectos anotados.** `R8` (la lista
  de teclas de Ajustes corta una fila), el doble valor de `Altura` entre
  telemetría y pausa y los acentos inconsistentes del castellano siguen abiertos
  y no tienen fila en `TODO.md` (`C08-VENTANA-RESULTADO.md:299-302`).

## Estado posterior observado

El candidato siguió moviéndose después de la foto original: `master` pasó de
`37c14ba` a `1c1dc65` (`docs: cerrar el 523 y abrir el 524`) y hoy está en
`677605c`. Los ítems 524 (dos citas desplazadas) y 575 (cifras tras el 572 y el
573) quedaron cerrados. Sobre `af7b61e` sólo quedan abiertos `576` y `577`; el
`577` es esta unidad, así que el único frente abierto de C12 es el `576`.

## Key Learnings

- **Una tabla de aceptación vence por la misma razón que una cifra.** Cada
  unidad nueva mueve casos, suites y escenas: el 577 no aprobó nada nuevo, volvió
  a medir las veinte filas con la puerta y el script de cobertura.
- **Un criterio puede aprobar con un caso que nadie vio.** El vacío de la
  bitácora dura menos de un fotograma: la ventana lo declara `no ejecutado` y el
  `HUDTEST ingles_vuelo` lo mide en headless, sin que eso convierta la fila en
  aprobada por deducción.
- **C07 es el único criterio que no se cierra leyendo.** `127 / 129` no se
  arregla corrigiendo la tabla: se cierra escribiendo las filas de mutación de
  `CoRotationTests` y `RelativeImpactTests` (ítem 576).
