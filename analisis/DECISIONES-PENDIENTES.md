# DECISIONES-PENDIENTES — dossier de las decisiones del propietario (ítem 667)

**Naturaleza:** documento de síntesis. **No decide nada.** Cada fila conserva el
estado `pendiente`, incluidas las que tienen una sola salida razonable: en esos
casos se dice cuál es y por qué, y se deja sin marcar.

**Qué reúne:** las decisiones que hoy viven dispersas en cinco documentos y en el
plan de tareas, y que, por estar repartidas, no se pueden tomar de una vez:

| bloque | fuente | qué aporta |
|---|---|---|
| **A** | `analisis/pre19/PRE19-I.md` §6.8 (`:798-867`) | los **39 criterios congelados** con su autor y su aprobación |
| **B** | `analisis/pre19/PRE19-I.md` §5 (`:373-616`) | las **12 decisiones** de física, producto y alcance (`D-1`…`D-12`) |
| **C** | `analisis/c21/C21-MATRIZ.md` §3 (`:385-457`) | las **8 decisiones de persistencia** (`D1`…`D8`) |
| **D** | `analisis/c24/C24-EXPORTACION.md` §5 (`:259-315`) | las **4 decisiones de exportación** (`D-C24-1`…`D-C24-4`) |
| **E** | `analisis/c00a/matriz-riesgos.csv`, `analisis/pre19/pre19-matriz.csv`, `analisis/173-ANALISIS.md`, `TODO.md:307,767` | las **9 filas heredadas** que exigen decisión (`R20`, `R32`, `R18`, `R25`, `R34`, `R35`, `R44`, `173`, `641`) |
| **F** | `plan/TAREAS.json` (`C21-C`), vía `PRE19-I:863` y `PRE19-R3.md:74`; criterio `6.4-3` (`PRE19-I:841`) | la decisión **`presupuesto_resistencia`**, que el criterio exige y ningún bloque enumera |

**Estado del árbol:** `<repo>-worktrees\ors-decisiones`, 01/12/2026. Sólo
lectura del producto. No se ejecutó `dotnet test` ni Godot, no se tocó código,
pruebas, `game/`, `tools/`, `TODO.md` ni ninguno de los documentos fuente.
La única superficie escrita es este archivo. La revisión del ítem 695 se hizo en
`<repo>-worktrees\ors-opciones-3`, con las mismas condiciones y la misma
superficie.

---

## 0. Cómo se lee este dossier

**Las seis columnas de cada fila.**

1. **ID** — el identificador que ya usa su documento. No se renumeró ninguno.
2. **Qué se decide** — en una línea.
3. **Opciones** — las que el documento propone, con su consecuencia concreta. Si
   el documento no propone ninguna, se dice y se escriben sólo las que existen de
   verdad. En tres filas del bloque E (`R34`, `R35`, `R44`) y en la del bloque F
   (`presupuesto_resistencia`) **ningún documento propone ninguna**: ahí la fila
   dice, además, **de dónde sale cada opción** (`archivo:línea` del código o del
   documento que la sostiene) y qué parte espera a la decisión de la que depende.
4. **Recomendación** — la del documento, con su motivo. **No es una decisión.**
   Donde el documento no recomienda, dice «sin recomendación del documento»; este
   dossier no rellena ese hueco. Que una opción sea la única tomable hoy se
   escribe como **hecho**, no como recomendación.
5. **Qué desbloquea** — el ciclo, la tarea o el PASS que queda habilitado. Para
   los criterios incluye, además, qué pasa si no se firma.
6. **Estado** — `pendiente` en las **74 filas**. Ninguna se marca decidida.

**Cuatro advertencias de lectura, medidas en las fuentes.**

- **Hay cuatro espacios de nombres `D` que se parecen y no son el mismo.**
  `D-1`…`D-12` son las decisiones de `PRE19-I` §5; `D1`…`D8` son las de
  persistencia de `C21-MATRIZ`; `D-01`…`D-11` son divergencias de la
  especificación física inventariadas en `PRE19-F`, de las cuales este dossier
  cita `D-03` en `D-6` y `D-04`, `D-09` y `D-10` en `D-7`; y `D-C24-*` son las de
  exportación. La `D-13` del bloque B **no está en ninguna fuente**: la numera
  este dossier, que lo declara en la nota que sigue a la tabla de ese bloque.
  `D-3` (qué variante de referencia se fija en cuatro piezas) y `D-03` (el
  enfriamiento con aire diverge 2,5×) son decisiones distintas con nombres casi
  iguales. Este dossier conserva el ID de cada fuente y escribe el documento al
  lado en cada fila para que no se confundan.
- **Una misma decisión tiene hasta tres identificadores.** La política de
  versiones es `R20` en la matriz, `D-1` en `PRE19-I` y `D1` en `C21-MATRIZ`.
  Aparece en los tres bloques con su nombre propio, y cada fila remite a las
  otras. Lo mismo pasa con `R32`/`D-2`, `R18`+`R25`/`D-4`, `173`/`D-5`,
  `641`/`D-12` y `D-9`/`D-C24-1`.
- **El CSV `analisis/c00a/matriz-riesgos.csv` está vencido en varias filas.** El
  propio `PRE19-I` §3.1 (`:170-188`) ya corrigió `R20` (nueve → once lectores),
  `R32` (26 179 → 27 432 no vacías, 13 177 de producción), `R34` (la premisa de
  615 ya no es cierta), `R18` (dos bypass → uno), `R36` y `R41`. Las filas del
  bloque E usan la medición de `PRE19-I` §3.1, no la cifra del CSV.
- **`TODO.md` no contiene filas de deuda con esos IDs.** Medido con
  `Select-String -SimpleMatch`: `R20` aparece en `:710,721,746`, `R32` en
  `:710,746`, `R18` y `R25` en `:768,772`, `R34` en `:727,759`, `R35` y `R44` en
  `:727` — todas dentro de ítems ya cerrados o de encargos, **ninguna como fila
  de deuda**. Las filas viven en `matriz-riesgos.csv` y en `pre19-matriz.csv`;
  `TODO.md` sólo aporta `173` (`:307`) y `641` (`:767`).

**Sobre la recomendación de los criterios.** Ningún documento recomienda sobre
los 39 criterios: los registra con autor y deja la aprobación pendiente
(`PRE19-I:806-813`). La columna «Recomendación» de cada criterio dice **firmar** o
**firmar con el objetivo que falta**, y el porqué es el mismo en los 39: sin la
firma, `C20`, `C21` y `C23` no pueden declarar PASS aunque midan
(`PRE19-I:812-813`), y `C22` y `C24` heredan la misma puerta por `6.1-1`. No se
repite el motivo en cada fila.

---

## A. Los 39 criterios congelados (`PRE19-I` §6.8)

**Convención de opciones del bloque A.** Ningún documento propone opciones para
un criterio: cada uno es un texto único que se firma o no. Las salidas reales son
**(a) firmarlo tal cual** y **(b) no firmarlo**. En los tres criterios a los que
les falta el objetivo —`6.3-2`, `6.4-3`, `6.6-1`— la primera salida exige declarar
antes el valor que falta, y se escribe así. Esta convención es del dossier, no de
los documentos, y se declara porque el encargo prohíbe inventar opciones.

### A.1 Puerta común a los seis ciclos — 8 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.1-1` | Un ciclo exige sus requisitos obligatorios, sus evidencias, **revisión de un autor distinto** y resolución de defectos | (a) firmar tal cual · (b) no firmar | firmar | Habilita el cierre de `C19-R`…`C24-R`. Sin firma ningún ciclo puede declarar PASS con revisión válida | `pendiente` |
| `6.1-2` | La excepción no equivale a PASS y la omisión no es un verde | (a) firmar tal cual · (b) no firmar | firmar | Sostiene `6.5-2`, `6.6-4` y toda excepción de C21-C23. Sin firma una omisión se puede presentar como verde | `pendiente` |
| `6.1-3` | P0/P1 confirmados y abiertos impiden el cierre técnico y no se reclasifican | (a) firmar tal cual · (b) no firmar | firmar | Obliga a cerrar `R20` y `R32` (P0) antes de cualquier cierre. Sin firma se puede reclasificar un P1 para cerrar | `pendiente` |
| `6.1-4` | Al cierre `no_medidas = 0` y `suites_pendientes = 0`, y los casos auditados más los no auditados cubren el universo | (a) firmar tal cual · (b) no firmar | firmar | Habilita el cierre de C24. Hoy choca con `R36` (2 suites sin auditoría, `PRE19-I:243-247`) y con `6.6.1-1`, que está `NO_MEDIDO` | `pendiente` |
| `6.1-5` | 615 exige resolución, no excepción | (a) firmar tal cual · (b) no firmar | firmar | Desbloquea `C24` (`6.7-5`) y `C23`. La resolución ya está en código (`817072c`, `PRE19-I:1084-1086`): falta sólo la firma | `pendiente` |
| `6.1-6` | Cada corrida registra SHA, entorno, comando, código de salida, inicio y fin UTC, autor y revisor | (a) firmar tal cual · (b) no firmar | firmar | Es la precondición de toda evidencia de C19-C24. El registro existe desde 622 (`verify.ps1:506-520`) | `pendiente` |
| `6.1-7` | Un exit 0 no prueba el éxito y no se mezclan recuentos de ejecuciones distintas | (a) firmar tal cual · (b) no firmar | firmar | Da validez a cualquier campaña. Sin firma un verde de puerta es interpretable de cualquier manera | `pendiente` |
| `6.1-8` | Ningún agente aprueba su propia contribución | (a) firmar tal cual · (b) no firmar | firmar | Habilita `PRE19-R` y las seis revisiones. Es la regla que hace del propietario el único aprobador (`PRE19-I:806-811`) | `pendiente` |

### A.2 C19 — precisión física — 5 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.2-1` | PASS sólo si todos los requisitos físicos obligatorios cumplen el criterio predeclarado y los defectos están resueltos | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C19-R`. Sin firma C19 mide y no puede calificar | `pendiente` |
| `6.2-2` | Tolerancia derivada por campaña: `5·T·dt·μ²/rp⁴` para la energía, `ΔT/T ≤ (3/2)·cota/\|ε\|` para el período, `1e-12` relativa en el álgebra pura | (a) firmar tal cual · (b) no firmar | firmar | Es lo que permite presentar la tolerancia como «congelada **y aprobada**» (`C19.md:15`). Sin firma `C19-B` puede correr pero no calificar | `pendiente` |
| `6.2-3` | El oráculo externo no copia el integrador ni las constantes; el orden teórico no se exige si hay eventos | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C19-B` y `C19-R`. Sin firma no hay criterio de independencia del oráculo | `pendiente` |
| `6.2-4` | No es PASS: medir la forma y llamarlo valor; presentar `e = 0` como equivalencia sin fila; tolerar con `AERO-TERMICA` vencido | (a) firmar tal cual · (b) no firmar | firmar | Protege `R15`/`C-08`: prohíbe presentar la forma medida como valor. El valor (`C-08a`) se mide sin decisión (`ThermalModel.cs:313-368`); lo que espera a `D-6`/`D-7` es la trayectoria `C-08b` (`C19-CAMPANAS.md:253`). Sin firma C19 puede publicar un verde que el paquete prohíbe | `pendiente` |
| `6.2-5` | Se reutiliza C14 y no se repiten sus propiedades | (a) firmar tal cual · (b) no firmar | firmar | Fija el alcance de `C19-B`. Sin firma se repiten campañas ya hechas y se duplica el costo | `pendiente` |

### A.3 C20 — rendimiento y fluidez — 5 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.3-1` | PASS con objetivo aprobado, condiciones comparables y límites cumplidos, sin extrapolar a hardware no probado | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C20-R`, y depende de `D-8`. Sin firma C20 no puede calificar | `pendiente` |
| `6.3-2` | El presupuesto de fotograma se deriva de `1000/FPS objetivo`; no se elige 60 FPS sin aprobación | (a) firmar con el FPS que declare `D-8` · (b) no firmar | firmar con `D-8` resuelta | Sin FPS objetivo no hay presupuesto y `C20-B` no puede correr (`PRE19-I:857-863`) | `pendiente` |
| `6.3-3` | Tres repeticiones como punto de partida, ampliables si la dispersión impide concluir; campaña y estadística fijadas antes del resultado calificante | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C20-B`. Sin firma no hay regla de repetición ni de predeclaración | `pendiente` |
| `6.3-4` | No se mide con builds, `dotnet` ni Godot ajenos en paralelo | (a) firmar tal cual · (b) no firmar | firmar | Da validez a `C20-B`. El 01/12/2026 la superposición real costó dos archivos del jugador (`CONTRATO-HANDOFF.md:90-98`) | `pendiente` |
| `6.3-5` | No es PASS un contador no disponible leído como cero, ni una sola corrida presentada como campaña | (a) firmar tal cual · (b) no firmar | firmar | Protege el instrumento de `C20-B`. Sin firma un cero de instrumento pasa por verde | `pendiente` |

### A.4 C21 — resistencia y recuperación — 5 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.4-1` | PASS con campaña autorizada completada y todos los criterios de recuperación y estabilidad aprobados, sin P0/P1 abiertos | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C21-R`. Sin firma `C21-B` y `C21-C` miden sin poder calificar | `pendiente` |
| `6.4-2` | Antes de provocar fallos: canario de ruta y aislamiento real de `user://`; si no se puede aislar, la campaña se bloquea | (a) firmar tal cual · (b) no firmar | firmar | Desbloquea `C21-B`. Hoy `N-03`/623 impide aislar: la prueba de pantallas escribe archivos reales (`PRE19-I:280`) | `pendiente` |
| `6.4-3` | Duración corto → medio → prolongado con presupuesto aprobado; tiempo real y simulado registrados por separado | (a) firmar con la duración que declare `presupuesto_resistencia` · (b) no firmar | firmar con la duración declarada | Desbloquea `C21-C`. La duración no existe en ningún documento y no figura entre `D-1`…`D-12` (`PRE19-I:857-863`; ver §6 de este dossier) | `pendiente` |
| `6.4-4` | Atomicidad y durabilidad se declaran por separado; `WriteThrough` no es durabilidad de directorio | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C21-B`/`C21-C` y sostiene `D3` y `D4`. Sin firma se afirma durabilidad simulando terminación de proceso | `pendiente` |
| `6.4-5` | Estabilidad de memoria por tendencia tras calentamiento, no por picos; sin C20 en el mismo host | (a) firmar tal cual · (b) no firmar | firmar | Da validez a `C21-B`. Sin firma la estabilidad se mide por picos, que no dice nada | `pendiente` |

### A.5 C22 — misiones completas — 4 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.5-1` | PASS cuando **cada misión obligatoria declarada** pasa, con recorridos reales con ventana cuando aplican | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C22-R`; depende de `D-10`. Sin firma no se sabe qué misiones hay que pasar | `pendiente` |
| `6.5-2` | Un escenario omitido por falta de ventana es bloqueo, no PASS | (a) firmar tal cual · (b) no firmar | firmar | Protege `C22-R`. Sin firma una omisión se lee como verde | `pendiente` |
| `6.5-3` | Una familia autoomitida no acredita ejecución; si la escena requiere dibujo, sólo la ventana real la acredita | (a) firmar tal cual · (b) no firmar | firmar | Da validez a `C22-B` y sostiene `6.6-4`. Sin firma una familia que se saltea acredita ejecución | `pendiente` |
| `6.5-4` | Cada caso fija escena, configuración, seed, entradas, reloj, checkpoints, criterio de éxito y timeout, y verifica que detecta un checkpoint fallido | (a) firmar tal cual · (b) no firmar | firmar | Es la forma exigible de la matriz E2E (`C22-A`/`C22-B`). Sin firma la matriz no tiene forma que se pueda rechazar | `pendiente` |

### A.6 C23 — jugabilidad, interfaz y accesibilidad — 6 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.6-1` | PASS automático y heurístico con todos los requisitos obligatorios aprobados | (a) firmar cuando `C23-A` escriba la lista XAG · (b) no firmar | firmar con la lista XAG | Desbloquea `C23-B`. Sin la lista no se puede enumerar «los requisitos obligatorios aprobados» (`PRE19-I:860-861`) | `pendiente` |
| `6.6-2` | PASS automático no equivale a jugabilidad validada por personas; la parte humana es PASS real o excepción autorizada con deuda | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C23-H`. Sin firma un verde automático se presenta como validación humana | `pendiente` |
| `6.6-3` | Puerta gráfica post-render: `nave_px > 0`, `tapada = False`, `mapa_banda = True` y 0 errores del motor en los escenarios aprobados | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C23-B` y sostiene la resolución de 615. Sin firma «sólo 0 ERROR» pasa por verde | `pendiente` |
| `6.6-4` | Una ejecución headless o autoomitida es `NO_MEDIDA` | (a) firmar tal cual · (b) no firmar | firmar | Protege `C23-R`. Sin firma el headless pasa por verde, que es el error que 615 cometía | `pendiente` |
| `6.6-5` | Sin C20 concurrente en el mismo host | (a) firmar tal cual · (b) no firmar | firmar | Da validez a `C23-B` y a la ventana exclusiva (`PRE19-I:884-896`) | `pendiente` |
| `6.6.1-1` | Foco inicial, recorrido completo y activación por teclado en `Menu.tscn` y `Hub.tscn`. **Hoy `NO_MEDIDO`: el bloque `FOCUSTEST` no existe (0 coincidencias en `src/`, `game/`, `tests/` y `tools/`)** | (a) firmar y construir el instrumento (`T-N17`) · (b) firmar como no aplicable con la razón demostrada · (c) no firmar | firmar y construir `T-N17` | Desbloquea `C23-B` y el criterio medible de `PRE19-I:756-781`. Sin firma el criterio queda sin instrumento; sin `T-N17` no hay línea que medir | `pendiente` |

### A.7 C24 — exportación y aceptación final — 6 criterios

| ID | Qué mide / qué se decide | Opciones | Recomendación | Qué desbloquea · si no se firma | Estado |
|---|---|---|---|---|---|
| `6.7-1` | PASS sólo con distribución exacta ejecutada y validada en entorno objetivo limpio, puerta integral y revisión independiente | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C24-R`. Sin firma C24 no puede declarar PASS | `pendiente` |
| `6.7-2` | Sin exportación, ejecución o regresión final no hay PASS; C18 y headless no sustituyen el binario | (a) firmar tal cual · (b) no firmar | firmar | Impide cerrar C24 con evidencia de C18. Sin firma el sustituto pasa por distribución | `pendiente` |
| `6.7-3` | Inventario completo de ficheros con SHA256, no sólo el ejecutable; las omitidas nunca se presentan como verdes | (a) firmar tal cual · (b) no firmar | firmar | Da forma al manifiesto de `C24-A`. Sin firma el hash del `.exe` alcanza | `pendiente` |
| `6.7-4` | Regresión integral sobre el SHA exacto, con recuentos generados desde la misma ejecución | (a) firmar tal cual · (b) no firmar | firmar | Habilita `C24-B`/`C24-C`. Sin firma se mezclan recuentos de corridas distintas | `pendiente` |
| `6.7-5` | Los P0/P1 confirmados no se exceptúan; cada deuda heredada se resuelve o se acepta explícitamente, 615 incluido | (a) firmar tal cual · (b) no firmar | firmar | Cierra la deuda heredada de C24. Sin firma un P0 abierto puede quedar fuera del cierre | `pendiente` |
| `6.7-6` | Si el SHA cambia, se reabre C24 y las puertas afectadas | (a) firmar tal cual · (b) no firmar | firmar | Fija la relación entre el manifiesto y el commit final (`C24.md:12`). Sin firma un manifiesto viejo acredita un árbol que ya no existe | `pendiente` |

**Subtotal A: 39 criterios — 8 de puerta común, 5 de C19, 5 de C20, 5 de C21,
4 de C22, 6 de C23, 6 de C24.**

---

## B. Las de física, producto y alcance (`PRE19-I` §5, `D-1`…`D-12`; `D-13` es de este dossier)

**13 decisiones.** Las doce de `PRE19-I` §5 más `D-13`, que abre este dossier con
la cita que faltaba (ver la nota que sigue a la tabla). Once de las doce traen
opciones y recomendación en el documento de origen; la recomendación se transcribe
y **no se marca como tomada**. `D-5` es la excepción: el documento dice que no hay
nada que decidir y las únicas salidas están en `TODO.md:307` y `PUBLICAR.md`. Seis
de las doce son la misma decisión que una fila del bloque C, D o E, y se indica en
la fila.

| ID | Qué se decide | Opciones | Recomendación | Qué desbloquea | Estado |
|---|---|---|---|---|---|
| `D-1` (`R20`; `C21-MATRIZ` `D1`) | Política de versiones de los once lectores: 7 por igualdad, 2 por rango, 1 heredado y 1 sin control; subir `CurrentVersion` rompe el archivo viejo por diseño | (a) unificar en la doctrina de `SaveGame` (rango con piso inmóvil): ningún archivo del jugador deja de abrirse; exige escribir la lectura del formato viejo en siete lectores · (b) unificar en igualdad: cada subida es una rotura declarada; la recuperación depende del `.bak`, que desde 626 tiene lector con cuarentena, así que deja de ser pérdida pero sigue siendo rotura · (c) dejarlo por archivo y exigir la tabla y los tres bordes probados: cierra la documentación y el hueco de prueba; no impide B1/B2 si alguien sube una versión | (c) como contrato inmediato, más una regla que convierte (a) en obligación en la próxima subida de cada archivo. No migra nada hoy, no rompe partidas y deja B1/B2 impedidos por regla y por prueba; cuesta siete pruebas de borde y una tabla, que es `C21-A`/`C21-B` (`PRE19-I:395-399`) | `R20` (P0), `C21-A`, `C21-B`; después `R44` | `pendiente` |
| `D-2` (`R32`) | Qué parte de `game/` se prueba sin motor: 8 decisiones de persistencia y carrera viven en `game/` sin prueba ejecutable, 4 `internal static` y 4 `private` | (a) proyecto `Ors.Game.Tests` con `Godot.NET.Sdk` e `InternalsVisibleTo`: prueba las ocho sin motor; mete el SDK de Godot en la suite y en cada corrida · (b) mover a `Ors.Core` las decisiones puras y probarlas donde ya se prueba todo: `game/` queda como cableado; **cambia API pública** que `game/` consume y el contrato exige consulta · (c) aceptar que la persistencia de `game/` se pruebe sólo en escena: cuesta una escena por vez y deja `R34`/`R35` bloqueadas | (b), por fases y sólo con las decisiones puras (`LoadCareerProgress`, `LoadChallengeProgress`, `WorldForStart`, `LoadSolarSystem`, `TutorialsForStart`, `Hub.Reload`, `FlightIncome.Observe`, `SpawnState`); lo que depende del framebuffer o del árbol de nodos se queda en escena. Es la única opción que desbloquea `R34` y `R35` sin arrastrar el SDK de Godot a `dotnet test` (`PRE19-I:415-420`) | `R32` (P0), `R34`, `R35` y la porción de persistencia de `C22` | `pendiente` |
| `D-3` (`R09`, elección menor) | Cuál es la fila de referencia en las cuatro piezas donde la referencia ofrece variantes: `landing_leg` (0,5 o 0,75), `heat_shield_2x1`, `fairing_2x2` (tres tamaños) y la correspondencia de `strut_1x4`. `R09` ya está cerrada por medición: el catálogo coincide 12 de 12 | (a) fijar la variante que el catálogo ya usa y declararla en la guarda: no cambia ninguna masa ni el premio (198 créditos, 25 vuelos) · (b) fijar la variante más liviana de la referencia: cambia la masa de cuatro piezas y con ella el premio y la cuenta de vuelos; obliga a re-medir `CareerTests` y `COBERTURA-PIEZAS.md` · (c) dejar las cuatro sin fila de referencia y guardar sólo el rango: la guarda no distingue una variante elegida de una masa mal escrita | (a): no toca masas —todo cambio de masa mueve el premio (`CareerRules.cs:117-122`)—, cierra `R09` del todo y deja la guarda de `T-N12` con una fila verificable (`PRE19-I:465-468`) | `R09` del todo y la guarda `T-N12` | `pendiente` |
| `D-4` (`R18` + `R25`) | El EVA y `NoGravity`: el lector único aplica `NoGravity` a la nave, la flotación y los escombros, y el único punto que lo esquiva es `EvaRules.cs:483`; con la gravedad apagada el tripulante sigue cayendo | (a) el EVA obedece `NoGravity`: una sola ley; hay que decidir qué pasa cuando el tripulante no tiene suelo debajo · (b) el EVA es inmune por diseño y se documenta: la casilla sigue mintiendo a medias y el diseño queda escrito · (c) no tocar: `R25` no se puede cerrar y el paquete no admite P1 abierto al cierre | (a), con prueba que combine EVA y `NoGravity`, que hoy no existe. `R25` se cierra con la misma unidad (`PRE19-I:484-485`) | `R18` y `R25` con una sola unidad de reparación; `C19` | `pendiente` |
| `D-5` (`173`) | Publicación. Aplazada por el propietario el 29/11/2026; las cinco preguntas originales son rama principal, licencia, qué documentos suben, el correo de `PROGRESO.md:9` y remoto/visibilidad/nombre (`PUBLICAR.md:105-110`, vía `173-ANALISIS.md:28-30`). **Las cinco quedaron congeladas** | El documento de origen dice que **no hay nada que decidir aquí** (`PRE19-I:487-492`). Las únicas salidas documentadas son (a) mantenerla aplazada, que es el estado vigente (`TODO.md:307`) · (b) aportar autorización expresa y reabrirla. **No hay una tercera opción escrita en ninguna fuente** | mantenerla aplazada; `TODO.md:307` y `ACEPTACION.md:16` piden APLAZADA o autorización. Se deja escrita para que el cierre de C24 no la trate como deuda nueva | Nada por sí misma; evita que `C24` la cuente como deuda nueva. Su reapertura desbloquearía las cinco preguntas de publicación y `D-C24-3(b)` | `pendiente` |
| `D-6` (`D-03`) | El enfriamiento con aire diverge 2,5×: la referencia sólo resta `Δt·(10 + 0,01·T)`; ORS suma además una exponencial de `CoolingTau = 30` | (a) alinear con la referencia (quitar la exponencial): cambia el balance térmico en vuelo; es una decisión de producto, no una corrección · (b) conservarla y declararla divergencia deliberada: el documento deja de afirmar equivalencia; C19 puede medir el valor sin llamarlo desvío · (c) dejarlo como está: el documento y el código siguen contradiciéndose | (b): no cambia el juego y cierra la contradicción documental; habilita la trayectoria `C-08b` (`C19-CAMPANAS.md:253`). El valor de `C-08a` no depende de esta decisión (`ThermalModel.Equilibrium`, `ThermalModel.cs:313-368`, no usa `CoolingTau`; `PRE19-I:506-511`) | La trayectoria de `R15`/`C-08b`, hoy bloqueada. El valor de `C-08a` no depende de esta decisión: `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`) no usa `CoolingTau`, que sólo entra en `Approach` (`ThermalModel.cs:422`); `pre19-matriz.csv:16` y `PRE19-I.md:1023` quedan con esa lectura | `pendiente` |
| `D-7` (`D-04`, `D-09`, `D-10`) | Tres reglas físicas sin fila de especificación: descuento de ascenso 2,5 (`D-04`), restitución `e = 0` (`D-09`) y contacto sin rebote (`D-10`) | (a) escribir la fila que falta con el comportamiento actual: el contrato queda declarado y C19 mide contra él, no contra una equivalencia inventada · (b) cambiar el código para igualar la referencia: toca balance de calor y de choque; es decisión de producto · (c) dejarlo sin fila: C19 no puede presentar la restitución como equivalencia | (a): C19 puede fijar `e = 0` como contrato del producto, pero no como equivalencia; la fila es lo que separa una cosa de la otra (`PRE19-I:526-527`). El documento las agrupa en una sola decisión y no fija si se firman juntas o por separado | `T-N07` y la fila de especificación de C19 (`6.2-4`) | `pendiente` |
| `D-8` (C20) | Objetivo de hardware y presupuesto de fotograma: `C20.md:6` prohíbe elegir 60 FPS sin aprobación; hoy no hay objetivo escrito ni instrumento de fotograma | (a) declarar este equipo como referencia y C20 como baseline etiquetado: no se puede declarar PASS de C20; el cierre queda condicionado y hay que registrar la deuda · (b) aprobar hardware objetivo y FPS, y construir el instrumento de fotograma: es la única vía a PASS de C20; exige una unidad de instrumentación y un equipo · (c) no ejecutar C20: el ciclo queda incompleto y bloquea C24 | (b) si el propietario puede nombrar equipo y FPS; si no, (a) con la deuda escrita, porque (a) no produce PASS y el paquete no admite PASS ficticio (`PRE19-I:543-545`) | `C20-B`, `C20-R` y el criterio `6.3-2`; sin objetivo, C24 hereda un ciclo incompleto | `pendiente` |
| `D-9` (C24) | Plataformas aprobadas y preset real: en el árbol no hay `export_presets.cfg` (0 coincidencias) y no hay plantillas de exportación | (a) Windows x86_64 únicamente: una exportación, un entorno limpio, evidencia acotada · (b) Windows y Linux: dos exportaciones y dos entornos limpios; no se puede presentar una como validación de la otra · (c) declarar C24 bloqueado: no hay cierre | (a), con el preset creado y las plantillas verificadas antes de congelar el candidato; es la plataforma donde se midió la ventana de C08 (`PRE19-I:559-561`) | `C24-A` y `T-N06`. **Ojo: `C24-EXPORTACION.md` propone otro conjunto de opciones para la misma decisión** (ver §8, contradicción 2) | `pendiente` |
| `D-10` (C22) | Qué misiones son obligatorias: `C22.md:6` prohíbe exigir Luna, alunizaje o regreso si no existen; no hay pantalla de fin de misión | (a) las diez pantallas del camino mínimo más los tres desafíos y los dos tutoriales: cubre todo lo que el juego tiene y obliga a ventana real en tres escenas · (b) sólo el camino mínimo hasta el aterrizaje: más barato; deja desafíos y tutoriales sin E2E · (c) todo lo anterior más flota y bases: agrega flujos que ninguna unidad recorrió nunca | (a): no incluye nada que el juego no tenga y cubre las dos asimetrías medidas —el amerizaje paga misión y no avanza el desafío, y el paso de desafío sólo se guarda con `F5` (`PRE19-I:575-577`) | `C22-B` y el criterio `6.5-1` | **`DECIDIDA` 02/12/2026 — opción (a) del propietario**: diez pantallas del camino mínimo + tres desafíos + dos tutoriales (`BuildTutorial`, `FlightTutorial`) + trece controles negativos. Sin flota ni bases.** |
| `D-11` (C23) | Alcance visual y validación humana: 5 resoluciones ofrecidas y 2 probadas en ventana; el hub, la tienda y el hub sin carrera nunca se vieron con ojo humano | (a) calificar en 1280x720 y 1920x1080, y agregar filas de ventana para hub y tienda: usa lo que ya tiene medición y deja 1600x900, 2560x1440 y 3840x2160 fuera · (b) exigir las cinco resoluciones: tres no tienen medición ni, para 3840, pantalla donde verificarlas · (c) aplazar `C23-B`: bloquea el cierre | (a), más `C23-H` con el propietario como participante real; si no está disponible, excepción expresa con deuda y **sin PASS** (`PRE19-I:591-593`) | `C23-B` y `C23-H` | `pendiente` |
| `D-12` (`641`) | Qué renderer describe el proyecto: `project.godot:17` declara `Forward Plus` en `config/features` y `:32` declara `renderer/rendering_method="gl_compatibility"`; las dos líneas no describen el mismo motor | (a) dejar `gl_compatibility` y corregir la lista `features`: no mueve ninguna medición; es el método con el que se midió la ventana de C08 y el que corre sobre la Iris Xe; el cambio es una línea y una prueba de arranque · (b) pasar a Forward Plus y corregir el método: cambia el backend de toda medición gráfica; C20, C23 y la puerta de píxeles se re-miden en una GPU integrada sin VRAM fiable, y C24 vuelve a ligar su manifiesto · (c) dejarlo sin decidir: C20 no puede registrar el renderer entre las condiciones de su medición y C24 hereda la contradicción | (a): no toca `game/Scripts` ni ninguna cifra; sólo deja la lista `features` describiendo el método que el proyecto usa (`PRE19-I:613-616`). **`TODO.md:767` propone sólo (a) y (b)**: la opción (c) es de `PRE19-I` (ver §8, contradicción 3) | Las condiciones de medición de C20, la puerta de píxeles de C23 y el manifiesto de C24; cierra `641` | **`APLICADA Y VERIFICADA` 02/12/2026 (item 641)**: `project.godot:17` dice `"GL Compatibility"` y el motor corre OpenGL 3.3.0; la puerta cerro en verde con 1220 pruebas. **No hay nada que firmar.** |
| `D-13` (**ID de este dossier**) | Aprobar como **contrato de producto** de ORS los tres umbrales de atraque: `MaxDistance = 2.0` m (`DockingRules.cs:49`), `MaxRelativeSpeed = 2.0` m/s (`:52`) y `MaxAngleError = 10°` (`:55`). Los tres ya están implementados, descritos **con su motivo** como calibración propia (`PROCEDENCIA.md:133`), declarados divergencia de la referencia y publicados al jugador (`MANUAL.md:246`, `:475`); lo que no existe es la firma que los vuelve contrato ni una prueba que afirme alguno. No son dato de la referencia: el referencia nombra el campo `dockDistance` sin fijar valor y el código los declara perilla de balance, no ley física (`BaseRules.cs:217`) | (a) firmar los tres literales: `C-13` congela `2 m / 2 m/s / 10°` en seis puntos de borde —1.99/2.01 m, 1.99/2.01 m/s, 9.9°/10.1°, `C19-CAMPANAS.md:939-943`— y el número queda atado por prueba; el contrato se declara como **ORS, no como equivalencia**, que es lo que ya dice la fila de diferencias; cambiar un umbral pasa a exigir cambiar la fila · (b) no firmarlos: sólo se escribe el test **relativo** (lo que está a la mitad del umbral atraca y lo que está al doble no), que muerde ante un cambio de constante pero no afirma el valor (`C19-CAMPANAS.md:1459-1463`); `C-13` no puede cerrarse como tabla de bordes y las tres descripciones siguen sin prueba que las ate. **No hay una tercera opción escrita**: alinear con la referencia no es una salida porque el valor de la referencia no existe en ningún documento de `analisis/` | **sin recomendación del documento.** `C19-CAMPANAS.md` §2 enuncia las dos consecuencias y no elige (`:1366-1369`); §3.4 llama al test relativo «salida interina» (`:1459-1463`), que es la (b) y no decide el número. `PROCEDENCIA.md:133` da el motivo de cada valor, no una recomendación de firmarlo | `C-13` (la tabla de seis puntos) y la fila de §2 de `C19-CAMPANAS.md`, que por `:1592-1593` se cierra con esta decisión; además, la única prueba que ataría los tres números que ya publican `PROCEDENCIA.md:133`, `MANUAL.md:246`/`:475` y el HUD (`Hud.Marks.cs:141-160`). **No** cubre `N-06`: esa fila enumera otras tres reglas (`pre19-matriz.csv:53`) y vive en `D-7` | `pendiente` |

**Nota de `D-13` — qué decide de verdad `C-13`, y qué no.** Ningún documento
fuente numera esta decisión: `PRE19-I` §5 termina en `D-12`, y
`pre19-matriz.csv:53` describe la falta sólo como `N-06`, que enumera `D-04`,
`D-09` y `D-10` —las tres de `D-7`— y no los umbrales de atraque. El dossier usa
`D-13` porque es el siguiente libre de la serie de §5 y no colisiona con
`D1`…`D8`, `D-01`…`D-11` ni `D-C24-*`; no renumera ninguna otra fila.

Una precisión que cambia lo que se firma: **los tres números no faltan, y tampoco
les falta la fila.** Están en el código (`DockingRules.cs:49-55`), con su motivo
en una fila de calibración propia (`PROCEDENCIA.md:133`: «2 m, 2 m/s y 10°»,
justificado con el choque entre naves y con «dos celdas adyacentes con margen»),
declarados divergencia y publicados al jugador
(`MANUAL.md:246`, `:475`). Lo que no existe es (i) la firma que convierte esa
calibración en contrato y (ii) una prueba que afirme alguno de los tres: los 16
`DockingTests` sólo acotan un rango —pasa a 1 m (`DockingTests.cs:105`), falla a
50 m/s (`:120`) y a un error de ángulo de `π` (`:150`)—. Por eso `C-13` no es
«falta de trabajo disfrazada de espera» en el sentido de que falte el contenido:
falta la firma, y falta el test. El test relativo se puede escribir hoy; el
número no se puede afirmar sin la firma. **Estado propuesto para la tarjeta**
(`C19-CAMPANAS.md:258`, que no se edita desde aquí): «sin escribir — el test
relativo no depende de decisión; la tabla de bordes depende de `D-13`», en lugar
de «bloqueada por decisión».

**Subtotal B: 13 decisiones — `D-13` la agrega este dossier.**

**Nota de la corrección (ítem 684): el alcance de `D-6` es la trayectoria, no el
valor.** El **valor** del equilibrio es la mitad `C-08a` de la campaña de calor y
no depende de esta decisión: `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`)
no usa `CoolingTau`, que sólo entra en `ThermalModel.Approach`
(`ThermalModel.cs:422`). La tarjeta ya parte la campaña así
(`C19-CAMPANAS.md:252-253`) y lo dice en `C19-CAMPANAS.md:696-708`. `D-6` bloquea
`C-08b`; `PRE19-I.md:1023` y `pre19-matriz.csv:16` quedan corregidos con esta
lectura.

---

## C. Las de persistencia (`C21-MATRIZ` §3, `D1`…`D8`)

**8 decisiones.** El documento declara que **no recomienda**: «van con opciones y
consecuencia, no con recomendación» (`C21-MATRIZ.md:387-389`). Este dossier
tampoco recomienda: son decisiones de contrato de datos y el encargo prohíbe
tomarlas. Donde `PRE19-I` sí recomienda sobre la misma decisión, se dice en la
fila.

| ID | Qué se decide | Opciones | Recomendación | Qué desbloquea | Estado |
|---|---|---|---|---|---|
| `D1` (= `D-1` = `R20`) | Doctrina de versión para los once lectores | (a) unificar en rango con piso inmóvil: toda versión entre 1 y la actual; cada subida futura obliga a que el lector nuevo siga abriendo el archivo viejo; el formato no se puede romper nunca · (b) unificar en igualdad: sólo la versión actual; cada subida invalida los archivos viejos por diseño; la única recuperación es el `.bak`, de una generación y manual en nueve de once lectores · (c) dejar por archivo y exigir tabla más tres bordes probados: no cambia el contrato hoy, pero deja la asimetría para siempre y el jugador no puede predecir qué sobrevive a una actualización | **sin recomendación del documento** (`C21-MATRIZ:387-389`). `PRE19-I` recomienda (c) con una regla adicional que aquí no figura (ver §8, contradicción 1) | `C21-A`/`C21-B` y `R20` (P0); después `R44` | `pendiente` |
| `D2` | Alcance de la recuperación automática: hoy sólo `partida.json` recupera del `.bak`; otros ocho archivos degradan a fábrica o a estado nuevo | (a) sólo `partida.json` (hoy): naves, mundo y tutoriales; el resto sigue degradando con aviso; la carrera y los desafíos se pierden aunque exista `.bak` sano · (b) los nueve archivos con lector: todo lo que tenga `.bak` válido; exige llamadores nuevos que avisen, y el aviso tiene que alcanzar al editor y al hub · (c) sólo los archivos cuyo estado no se puede reconstruir: carrera, mejoras, desafíos, diseño y sistema; menos avisos; `ajustes.json` y `teclas.json` se quedan en fábrica por decisión | **sin recomendación del documento** | `C21-B` y el canario de §2.5.1 (`C21-MATRIZ:369-382`); decide qué archivos ganan lector de respaldo | `pendiente` |
| `D3` | Política de anuncio y reescritura tras recuperar | (a) silenciosa y sin reescribir: cada arranque vuelve a recuperar del `.bak`; la copia sana queda a un guardado de distancia · (b) avisada y sin reescribir (hoy): el jugador sabe, pero el vivo sigue roto y el aviso se repite hasta que guarde · (c) avisada y reescrita: hay que decidir qué se escribe; si se escribe el valor recuperado, la próxima lectura ya no recupera y el `.bak` queda como única copia sana; si el guardado falla, se pierde el rastro del daño | **sin recomendación del documento** | Da sentido a C1/C2 del canario (`C21-MATRIZ:313-354`) y fija el comportamiento de `C21-B` | `pendiente` |
| `D4` | Retención de copias, incluido si `.danado` se conserva para siempre (`PlayerFile.cs:263`) | (a) una generación (hoy): la versión inmediatamente anterior; dos guardados después de un incidente y la copia previa ya no existe · (b) N generaciones: más disco por archivo y una política de poda que hoy no existe · (c) diario o append-only: todo; el formato de archivo cambia y el costo de escritura crece | **sin recomendación del documento** | Decide si C4 del canario es exigible (`C21-MATRIZ:320,333-338`) y la prueba de rotación de `PlayerFileQuarantineTests.cs:132-154` | `pendiente` |
| `D5` | Instancia única: hoy no hay árbitro, el temporal tiene nombre fijo y `FileShare.None` no cubre la ventana entre cierre e intercambio | (a) instancia única con mutex o archivo de bloqueo: hay que elegir el comportamiento del segundo proceso —esperar, avisar o negarse a arrancar · (b) temporal de nombre único por proceso: varias instancias escriben sin compartir temporal; no evita que dos guardados se pisen en el `.bak`; el último gana y el otro no se entera · (c) permitir concurrencia y declarar «gana el último»: el incidente del 01/12 puede repetirse y el contrato tiene que decir que la pérdida es aceptable | **sin recomendación del documento** | Habilita el escenario de dos instancias de `C21-MATRIZ:378-382`, el único incidente con registro real y sin reproducción | `pendiente` |
| `D6` | Tope de tamaño de archivo: hoy no hay tope en producción y todos los lectores cargan el archivo entero en memoria antes de validar | (a) tope duro y rechazo: un archivo legítimamente grande deja de abrirse; hay que elegir N y su mensaje · (b) lectura acotada con stream: validación sin cargar todo; cambia la firma de los lectores (hoy reciben `string`) y toca la API pública que consume `game/` · (c) sin tope (hoy): un archivo gigante consume memoria proporcional y el OOM no se recupera | **sin recomendación del documento** | Habilita la familia «gigante» del canario (`C21-MATRIZ:138-155`). (b) cruza el mismo límite de API pública que `D-2` | `pendiente` |
| `D7` | `ajustes.json` sin versión: el archivo no lleva campo `Version` y las opciones no prohíben miembros desconocidos | (a) agregar `Version` y rechazar desconocidas: un `.bak` o un archivo de una compilación más nueva deja de abrirse; las preferencias vuelven a fábrica (barato, pero es una pérdida visible) · (b) dejar tolerante (hoy): una clave `Version` futura se ignora en silencio; el formato no puede evolucionar con seguridad · (c) tolerante con aviso: no cambia datos; agrega ruido en cada arranque si el jugador vuelve a una versión anterior | **sin recomendación del documento** | Completa la tabla de `D1` y el conteo de `R20`; `ajustes.json` es el único lector sin control de versión | `pendiente` |
| `D8` | `piezas.json`: lector y escritor, ningún llamador de producción | (a) retirarlo (y con él su fila de `R20`) · (b) conservarlo como formato de intercambio. El documento no fija una tercera. `T-N16` propone además «declararlo formato sin ruta viva o conectarlo» (`PRE19-I:329,980`), que **no es la misma lista** (ver §8, contradicción 5) | **sin recomendación del documento** | Cambia el conteo de lectores de `R20` y la tabla de versiones de `C21-A`; cierra o confirma `N-10`/`T-N16` | `pendiente` |

**Subtotal C: 8 decisiones — `D1` es la misma que `D-1` y `R20`.**

---

## D. Las de exportación (`C24-EXPORTACION` §5)

**4 decisiones.** El documento trae su propia columna de recomendación y avisa que
«la recomendación no es una decisión» (`C24-EXPORTACION.md:261-262`).

| ID | Qué se decide | Opciones | Recomendación | Qué desbloquea | Estado |
|---|---|---|---|---|---|
| `D-C24-1` (= `D-9`) | Plataforma(s) objetivo y arquitectura | (a) sólo Windows x86_64: 1 plantilla, 1 preset, 1 corrida en perfil limpio, 1 entrada en `plataformas_aprobadas` y `validacion_grafica` · (b) Windows + Linux x86_64: 2 plantillas, 2 presets, 2 corridas limpias (una necesita VM Linux real, no WSL), 2 registros gráficos · (c) + macOS Universal 2: suma Apple Developer ID, firma y notarización; `rcodesign` desde Windows o un Mac para `.dmg`; binario más pesado · (d) Web: **bloqueada hoy**, C# no exporta a Web en Godot 4; salir de ahí exige otro lenguaje o cambiar de motor, y `C24.md:6` prohíbe cambiar motor | (a) como primer alcance: es la única plataforma donde el proyecto ya tiene un entorno de ejecución registrado (Windows) (`C24-EXPORTACION.md:264-274`) | B1 (decisión) → B2 (plantillas) y B3 (preset), y con ellos `C24-A` y `T-N06`. Fija cuántas entradas tendrá el manifiesto (`ACEPTACION.md:12`) | `pendiente` |
| `D-C24-2` | Firma de código | (a) sin firma: Windows muestra aviso de SmartScreen; macOS bloquea por Gatekeeper si se descarga; Linux sin efecto. No impide generar, inventariar ni probar · (b) firma Windows: requiere Windows SDK o `osslsigncode` y un certificado; los secretos van a `.godot/export_credentials.cfg` o a variables `GODOT_WINDOWS_CODESIGN_*` · (c) firma + notarización macOS: Apple Developer ID, `rcodesign`/`notarytool`, staple del ticket; sin esto el `.app` no abre en destino | (a) para la puerta técnica, porque 173 congela la publicación: hoy no hay distribución, hay verificación (`C24-EXPORTACION.md:276-286`) | B5; cambia qué archivos hay que inventariar (`C24.md:9`) y cómo se prueba el arranque, no el comando de exportación | `pendiente` |
| `D-C24-3` | Nombre y versión del binario | (a) nombre sin etiqueta de versión (por ejemplo `OrbitalRocketSimulator.exe`), manteniendo `config/version="0.1.0"`: el manifiesto identifica por SHA y no se crea versión publicable · (b) nombre + etiqueta nueva (por ejemplo `0.2.0`): crea una versión, que es lo que `TODO.md:307` prohíbe sin autorización; es una decisión aparte de C24 y exige reabrir 173 · (c) nombre + sufijo de SHA o fecha: trazabilidad visible, pero el SHA ya va en el manifiesto y el nombre deja de ser estable | (a): cumple 173 y no adelanta una decisión de producto (`C24-EXPORTACION.md:288-297`) | B6 y el `export_path`; decide si 173 se reabre. **Tensión con `D-5`/`173`**: (b) exige el acto que 173 prohíbe sin autorización (ver §8, contradicción 4) | `pendiente` |
| `D-C24-4` | `icon.svg` y metadatos | (a) dejarlo como está y declararlo: el binario sale con el icono por defecto del motor; el manifiesto lo registra como hueco cosmético conocido · (b) agregar un `icon.svg` original y `config/icon`: requiere un recurso original (regla 1 de `AGENTS.md`) y una decisión de licencia · (c) ICO propio por resolución: control fino en Windows, pero hay que mantener un binario más y macOS usa otro formato | (a) para la puerta técnica: no bloquea exportar, ejecutar ni medir (`C24-EXPORTACION.md:299-315`) | Nada bloqueante; entra como nota del manifiesto. (b) desbloquearía un artefacto presentable | `pendiente` |

**Subtotal D: 4 decisiones — `D-C24-1` es la misma que `D-9`.**

---

## E. Las heredadas (`R20`, `R32`, `R18`, `R25`, `R34`, `R35`, `R44`, `173`, `641`)

**9 filas.** Seis son la misma decisión que una fila de B o C y se resuelven allí.
Las tres restantes (`R34`, `R35`, `R44`) **no tienen opciones escritas en ninguna
fuente**: ni `PRE19-E.md:78-81`, ni `pre19-matriz.csv:35-36,45`, ni `PRE19-I` §5
las enuncian, y la versión anterior de este dossier se limitaba a decirlo. Desde el
ítem 695 este dossier **las deriva del código y de los documentos** y lo declara en
la nota que sigue a la tabla: la forma de la decisión sale de lo que el código ya
hace, y lo que sigue faltando es **el valor** —el tope de ancho, la conducta ante
un plano inválido y la lista de campos obligatorios—, que ninguna fuente escribe.
La prioridad y el estado son los de `analisis/pre19/pre19-matriz.csv`, corregidos
por `PRE19-I` §3.1.

| ID | Qué se decide | Opciones | Recomendación | Qué desbloquea | Estado |
|---|---|---|---|---|---|
| `R20` (P0) | Política de versiones de los once lectores, con la tabla única y los tres bordes por lector | las mismas tres de `D-1` / `D1` (`PRE19-I:389-393`; `C21-MATRIZ:393-397`). El CSV publica «nueve archivos»; la medición vigente es **once** (`PRE19-I:187`; `C21-MATRIZ:162-174`) | ver `D-1`; `C21-MATRIZ` no recomienda | `C21-A`, `C21-B`, y `R44` después; es P0 y `6.1-3` impide cerrar con él abierto | `pendiente` |
| `R32` (P0) | Qué parte de `game/` se prueba sin motor; 27 432 líneas no vacías en 37 archivos, 13 177 de producción en `c2d2de0` | las mismas tres de `D-2` (`PRE19-I:409-413`) | ver `D-2` | `R34`, `R35` y la porción de persistencia de `C22`; P0 bajo `6.1-3` | `pendiente` |
| `R18` (P2) | El EVA esquiva el lector único de gravedad: único bypass en `EvaRules.cs:483`. El CSV y `PRE19-E.md:73` citan también `FlightSimulator.cs:1038`, que es `if (!CanRoll)`; el código prevalece (`PRE19-I:1090-1094`) | las mismas tres de `D-4` (`PRE19-I:478-482`). `R18` y `R25` son **una sola unidad de reparación** | ver `D-4` | Se cierra con `R25` en la unidad de `D-4`; hoy es P2 y `6.1-3` no lo bloquea, pero `R25` es P1 y sí | `pendiente` |
| `R25` (P1) | La gravedad del EVA no pasa por el lector único, y no hay prueba que la combine con el sandbox | las mismas tres de `D-4`; el CSV lo declara dependiente de `R18` (`pre19-matriz.csv`) | ver `D-4` | P1: impide el cierre de C19 por `6.1-3` mientras `D-4` no se resuelva | `pendiente` |
| `R34` (P1) | El ancho de cada línea del HUD cabe en el canvas lógico de 1280 px y hoy sólo se mide con la fuente real de Godot. **De `R32` depende un solo punto: dónde vive la medición**; el tope y el recorte ya están escritos (`Hud.cs:679`, `:694`) y el canvas de 1280 está fijado en `game/project.godot:22-24` | **(a)** aceptar la medición de escena como evidencia de cierre: `--hud-test` es la única escena que la puerta corre con ventana (`verify.ps1:1253`), imprime el peor ancho medido —la única corrida publicada, `HUDTEST ancho peor=915/1280 tope=999 cuota=0,78 margen=84 libre=281 ok=True`, `UI-433.md:281-282`, con la salvedad de que el comentario del código todavía dice 826 y `UI-433.md:278-286` mide que ese número no cierra— e incluye un caso de nombre largo que se recorta con `...` (`SelfTest.Hud.cs:3200-3204`); cierra sin prueba de núcleo y la regla no muerde en `dotnet test` · **(b)** medir en núcleo: mover el formato (`Hud.Format.cs:26-33`) no alcanza, porque el ancho real sale de `GetThemeFont`/`GetStringSize` (`Hud.cs:767-779`) y una estimación contradice el instrumento declarado («no una estimacion», `SelfTest.Hud.cs:494-496`) · **(c)** proyecto `Ors.Game.Tests` con `Godot.NET.Sdk` (`D-2(a)`, `PRE19-I:409-413`): conserva la fuente real y saca la medición de la escena; mete el SDK en cada corrida de `dotnet test` · **(d)** cerrar como política declarada sin medición por línea: quedan la cuota del 78 % (`Hud.cs:679`) y el recorte con `...` (`:694`), pero la evidencia esperada es «ancho por línea medido» (`PRE19-I:969`) | **sin recomendación del documento para `R34`**: `PRE19-I:219` sólo corrige la premisa de 615 y `PRE19-I:413` sólo dice que `D-2(c)` deja `R34` bloqueada. Hecho, no recomendación: **(a) y (d) se pueden tomar hoy**; (b) y (c) heredan el destino de `D-2` | La fila se cierra con (a) o (d) sin `R32`; (b) y (c) esperan `D-2`. Sin cierre sigue P1 bajo `6.1-3` | `pendiente` |
| `R35` (P1) | Qué se hace con la divergencia entre lo que el editor acepta y lo que el núcleo rechaza: coloca sin consultar (`Editor.cs:2530-2560` sobre `Vessel.cs:497-504`), guarda cualquier diseño con `F5` (`Editor.cs:2472-2473`), carga sin validar (`VesselDesignStore.cs:86-186`, que termina en `return vessel` en `:185`) y sólo `Enter` llama a `Validate` (`Editor.cs:2635-2642` sobre `PartStructure.cs:96-173`). **De `R32` depende la prueba del estado del editor**, no la conducta | **(a)** cerrar en la carga: `Restore` valida y lanza `DesignException` cuando `PartStructure.Validate` falla; un plano inválido deja de abrirse y `F9` informa el motivo por `editor.notice.designLoadFailed` (`Editor.cs:2715-2719`); es núcleo y ya tiene suite (`EscalaPersistidaTests.cs:53`) · **(b)** cerrar en el editor: `F5` y `Enter` exigen `Validate`; el plano inválido se puede cargar y corregir; la prueba es de estado del editor, que es lo que `R32` deja sin medir (`PRE19-E:79`) · **(c)** declarar la divergencia: colocar y guardar son borrador y validar es del lanzamiento; se escribe el contrato y se mide en escena con `--editor-test` (`verify.ps1:287`; `EDITORTEST... valida=`, `Editor.cs:248-249`); no hay prueba de núcleo · **(d)** dejarlo como está: la divergencia queda sin declarar y la fila abierta | **sin recomendación del documento.** `PRE19-E:79` describe el riesgo y no elige; `PRE19-I:969` sólo fija la evidencia esperada. Hecho, no recomendación: **(a) y (c) se pueden tomar hoy**; (b) espera `R32` | Se cierra con (a), (c) o (d) sin `R32`, y con (b) después de `D-2`. Sin cierre sigue P1 bajo `6.1-3` | `pendiente` |
| `R44` (P1) | Qué campos son obligatorios por archivo y versión, y qué hace el lector cuando falta uno. Hoy la ausencia la resuelve el inicializador: `SaveGame.Version` vale `CurrentVersion` si el archivo no lo trae (`SaveGame.cs:227`) y `VesselDesign.Version` igual (`VesselDesign.cs:79`); `PartSave.Resources` nulo deja `Fuel` en 0 (`SaveGame.cs:41-43`), que es la nave sin combustible de `PRE19-E:81`; `Integrity` ausente vale 1 (`:85`), `Attached` ausente vale `true` (`:71`) y `Difficulty` ausente vale `Normal` (`:309`). **De `R20` depende la columna «por versión»** | **(a)** tabla declarativa por archivo y versión con el comportamiento actual: cada campo se clasifica en las tres clases que el código ya usa —ausente legal con valor de fábrica (`Integrity`, `:79-85`; `Difficulty`, `:309`), ausente legal con default de código (`Resources`, `:27-31`) y ausente que hoy no se puede detectar (`Version`, `:227`)—; cierra la evidencia de `PRE19-I:970` sin tocar lectores; un archivo que pierda `Resources` sigue abriendo con 0 de combustible · **(b)** rechazar la ausencia de los campos obligatorios desde la versión en que nacieron: cada lector lanza `SaveGameException`/`DesignException` como ya hace `Restore` (`VesselDesignStore.cs:90-99`); exige fijar el nacimiento por campo —los comentarios ya lo registran: `Resources` v2 (`:27-31`), `Integrity` P16 (`:79-85`), `GasRemaining` y `BalloonVented` v3 (`:99-119`), `Tutorials` v3 (`:284-288`)— y sin el piso de `D-1` esa columna no se puede escribir · **(c)** dos niveles: obligatorio sólo donde el default miente (`Resources`→0, `Version`→la actual) y fábrica declarada donde el default **es** el estado de fábrica (`Integrity`, `Attached`, `Difficulty` —`WorldSettings.Default`, `SaveGame.cs:834-837`—, `TerrainSeed` —0 reproduce el terreno de siempre, `analisis/cambios/440-e2e-acceso.md:37`—); cierra el agujero de `PRE19-E:81` con la menor rotura y de `D-1` sólo toma la columna de versión · **(d)** dejarlo abierto: sin tabla no se puede declarar `T-N11` (`PRE19-I:324`) | **sin recomendación del documento**: lo único escrito es la evidencia esperada, «tabla de campos por archivo y versión» (`PRE19-I:970`), y `PRE19-E:81` describe el daño sin elegir salida. Hecho, no recomendación: **(a) y (c) se pueden tomar hoy**; (b) espera `R20` | Se cierra con (a) o (c) sin `R20` y con (b) después de `D-1`; habilita la tabla que `T-N11` necesita (`PRE19-I:324`). Sin cierre sigue P1 bajo `6.1-3` | `pendiente` |
| `173` | Publicación, aplazada el 29/11/2026 | ver `D-5`: (a) mantener aplazada · (b) aportar autorización y reabrir. Las cinco preguntas originales quedaron congeladas por `TODO.md:307` | mantener aplazada | Evita que C24 la cuente como deuda nueva; su reapertura habilita `D-C24-3(b)` | `pendiente` |
| `641` | `project.godot` se contradice: `features` pide Forward Plus (`:17`) y el renderer es `gl_compatibility` (`:32`) | `TODO.md:767` propone sólo (a) dejar `gl_compatibility` y corregir `features` · (b) pasar a Forward Plus y medir en la Iris Xe. `D-12` agrega (c) dejarlo sin decidir (`PRE19-I:607-611`) | ver `D-12`: (a) | Las condiciones de medición de C20, la puerta de píxeles de C23 y el manifiesto de C24 | **`APLICADA Y VERIFICADA` 02/12/2026 (item 641)**: `project.godot:17` dice `"GL Compatibility"` y el motor corre OpenGL 3.3.0; la puerta cerro en verde con 1220 pruebas. **No hay nada que firmar.** |

**Subtotal E: 9 filas — 6 son la misma decisión que una fila de B o C.**

### Nota de las tres filas derivadas (ítem 695)

`R34`, `R35` y `R44` no tenían opciones en ninguna fuente. Las de la tabla salen
del código y de los documentos, en este orden: la regla que el código ya aplica,
el bloqueo que la fila declara y la evidencia que `PRE19-I` §8 espera. El reparto
entre lo que espera al bloqueo y lo que se puede decidir hoy es este:

| fila | depende de | qué parte espera al bloqueo | qué se puede decidir ya |
|---|---|---|---|
| `R34` | `R32` (`pre19-matriz.csv:35`) | el **lugar** de la medición: núcleo o proyecto con SDK, o sea (b) y (c) | la evidencia y el tope —(a) o (d)—, porque la cuota del 78 % (`Hud.cs:679`), el recorte (`:694`) y el canvas de 1280 (`game/project.godot:22-24`) ya existen |
| `R35` | `R32` (`pre19-matriz.csv:36`) | la **prueba del estado del editor**, o sea (b) | la conducta de la carga —(a)—, que vive en `VesselDesignStore.cs:86-186`, y la declaración —(c)— |
| `R44` | `R20` (`pre19-matriz.csv:45`) | la **columna «por versión»**, y con ella (b): sin política no se sabe qué versiones existen ni si el piso se mueve (`SaveGame.cs:511-517`, `:1031-1035`) | la lista de obligatorios de la versión actual y la conducta ante la ausencia —(a) o (c)— |

**Lo que no se pudo derivar.** En las tres el hueco es el **contenido**, no la
forma: (i) ningún documento fija un tope de ancho distinto de la cuota del 78 %, y
el único número que existe —999 px— es el que esa cuota produce sobre 1280
(`SelfTest.Hud.cs:3613-3615`); (ii) ningún documento dice si un plano
estructuralmente inválido debe dejar de abrirse; (iii) ningún documento enumera
los campos obligatorios: `PRE19-I:970` sólo pide la tabla. Por eso las opciones de
arriba son formas de decidir y **el valor lo tiene que poner el propietario** o
elegir la opción que lo evita. Ninguna queda marcada como tomada.

---

## F. La que ningún documento enumera (`presupuesto_resistencia`)

**1 fila.** `C21-C` está ligada a esta decisión en `plan/TAREAS.json`
(`PRE19-I:863`; `PRE19-R3.md:74` la transcribe como
`C21-C.decisiones = ["presupuesto_resistencia"]`) y la exige el criterio `6.4-3`
(`PRE19-I:841`): «duración corto → medio → prolongado con presupuesto aprobado;
tiempo real y simulado registrados por separado». No figura entre `D-1`…`D-12`
(`PRE19-I:862-864`) ni en el bloque C —`D4` decide retención de copias, no
duración de campaña—, y ningún documento le da valor (`PRE19-I:294`, `:947-948`).
No se le inventa número de serie `D-*`: el ID es el nombre que ya usa
`TAREAS.json`. La prioridad no está en `pre19-matriz.csv`; el bloqueo sí
(`PRE19-I:294`).

| ID | Qué se decide | Opciones | Recomendación | Qué desbloquea · si no se aprueba | Estado |
|---|---|---|---|---|---|
| `presupuesto_resistencia` (`C21-C`) | Qué duración tiene cada tramo —corto, medio, prolongado— y en qué unidad se aprueba el presupuesto: tiempo real, tiempo simulado o los dos. Hoy no hay bandera de resistencia entre las que enumera `verify.ps1:249-291`, así que tampoco hay instrumento que la mida | **(a)** presupuesto en **tiempo real** por tramo, con los únicos topes medidos que existen: 120 s por escena (`PRE19-I:925`) y la capacidad de sesión medida (`PRE19-I:937-947`); el costo queda acotado en reloj y comparable entre corridas, pero el resultado queda atado al hardware —que es lo que `6.3-4` prohíbe compartir y `C21` mide en un solo host (`PRE19-I:895-898`)— · **(b)** presupuesto en **tiempo simulado** por tramo: independiente del hardware, y el real queda como dato porque el criterio ya lo exige por separado (`PRE19-I:841`); una máquina lenta convierte el tramo «prolongado» en horas de reloj sin que el presupuesto lo limite · **(c)** **las dos cosas**: cota de tiempo simulado por tramo más techo de reloj derivado del costo medido por escena (`PRE19-I:925`); es la única que acota las dos magnitudes, y cuesta dos números por tramo y un instrumento repetidor que hoy no existe (`verify.ps1:249-291`) · **(d)** no aprobar duración: `C21-C` queda bloqueado, que es el estado actual (`PRE19-I:294`) | **sin recomendación del documento.** No hay valor ni unidad en ninguna fuente; `PRE19-I:947-948` declara que no se puede presupuestar «por falta de instrumento y de decisión» y `PRE19-R3.md:218` registra el hueco sin elegir. (a) y (b) cumplen el texto del criterio; (c) es la única que acota las dos magnitudes. Ninguna se marca tomada | `C21-C` y la firma de `6.4-3` (`PRE19-I:841`), de la que cuelga el cierre de `C21` por `6.4-1` (`PRE19-I:839`). Sin aprobación, `C21-C` no tiene mecanismo de desbloqueo (`PRE19-R3.md:218`) y `C24` hereda un ciclo incompleto | `pendiente` |

**Subtotal F: 1 fila — es la única que ningún otro bloque cuenta.**

---

## 6. Totales

| bloque | filas | decisiones distintas que aporta | fuente |
|---|---:|---:|---|
| **A. Criterios congelados** | **39** | **39** | `PRE19-I` §6.8 |
| **B. Física, producto y alcance** | **13** | **13** | `PRE19-I` §5 y `D-13`, que abre este dossier |
| **C. Persistencia** | **8** | **7** (`D1` = `D-1`) | `C21-MATRIZ` §3 |
| **D. Exportación** | **4** | **3** (`D-C24-1` = `D-9`) | `C24-EXPORTACION` §5 |
| **E. Heredadas** | **9** | **3** (`R34`, `R35`, `R44`; las otras seis ya están en B o C) | CSV, `pre19-matriz`, `173-ANALISIS`, `TODO.md` |
| **F. `presupuesto_resistencia`** | **1** | **1** | `plan/TAREAS.json` (`C21-C`) vía `PRE19-I:863` y `PRE19-R3.md:74`; criterio `6.4-3` |
| **TOTAL** | **74** | **66** | |

**Cómo se llega a 66.** Hay ocho filas que repiten una decisión ya contada:
`R20`+`D-1`+`D1` (una decisión, tres filas → dos repetidas), `R32`+`D-2` (una →
una), `R18`+`R25`+`D-4` (una → dos), `173`+`D-5` (una → una),
`641`+`D-12` (una → una), `D-9`+`D-C24-1` (una → una). `74 − 8 = 66`.

**El «~52» del ítem 667 no se reproduce con ninguna suma de las fuentes.** La
propia enumeración de ese ítem —39 criterios, `D-1`…`D-12`, 8 de persistencia, 4
de exportación y `641`— suma `39 + 12 + 8 + 4 + 1 = 64`, no 52; y esa suma todavía
no incluye las nueve filas heredadas del bloque E ni la `D-13` del bloque B. La
cuenta verificable es la de la tabla: **74 filas, 66 decisiones distintas**.

**La que ningún documento enumera, ya con fila.** `C21-C` está ligada en
`plan/TAREAS.json` a `presupuesto_resistencia` (`PRE19-I:863`;
`PRE19-R3.md:74`), y la decisión **no figura entre `D-1`…`D-12`** (`PRE19-I:863`)
ni el bloque C la cubre: `D4` decide retención de copias, no duración de campaña.
El criterio `6.4-3` la necesita para poder firmarse (`PRE19-I:841`). Desde el
ítem 695 **tiene fila propia en el bloque F y está contada en los 66**: antes se
registraba como hueco sin fila. No se le puso número `D-*` porque no pertenece a
esa serie: el ID es el nombre que ya usa `TAREAS.json`. La `D-13` del bloque B sí
lleva ID de la serie, y allí se declara que el ID es de este documento, no de una
fuente.

---

## 7. Las que tienen una sola salida viable

Se dice cuál es y por qué, y **no se marcan decididas**. Los dos primeros puntos
son decisiones con una sola salida; los dos últimos son restricciones que sacan
opciones del tablero y conviene no confundir con alternativas.

1. **`173` / `D-5`.** Mientras no haya autorización expresa, la única acción
   admitida es mantenerlo aplazado: `TODO.md:307` congela las cinco preguntas y
   `173-ANALISIS.md:32-39` mide que lo que falta es autorización, no información
   (el aplazamiento es «una decisión ya ejercida una vez», no una pregunta
   abierta). Reabrirlo sin esa autorización contradice el propio registro. Es una
   sola salida porque «decidir publicar» no es una opción del árbol hoy.
2. **La firma de los 39 criterios.** Hay **un solo aprobador admitido**: el
   propietario. `REGLAS.md:2` prohíbe que un agente apruebe su propia contribución
   y los autores registrados son agentes o el texto del paquete
   (`PRE19-I:806-811`). No existe una segunda vía de firma que se pueda delegar.
3. **`6.1-5` (615 se resuelve, no se exceptúa).** La sustancia ya está hecha en
   código (`817072c`, `PRE19-I:1084-1086`) y `ACEPTACION.md:22` prevalece sobre la
   excepción general de `REGLAS.md:5` (`PRE19-I:1081-1086`). Lo único que queda es
   firmar; no hay una alternativa de excepción que siga viva.
4. **La opción (d) de `D-C24-1` (Web) no es elegible.** No es una decisión
   abierta: Godot 4 no exporta C# a Web y `C24.md:6` prohíbe cambiar de motor
   (`C24-EXPORTACION.md:152,271`). Es una opción imposible, no una alternativa.

---

## 8. Contradicciones y defectos encontrados en las fuentes

Se citan porque cada una cambia lo que el propietario estaría firmando.

1. **La misma decisión, una fuente recomienda y la otra se niega a recomendar.**
   `PRE19-I` recomienda (c) para la política de versiones y agrega una regla
   (`D-1`, `:395-399`); `C21-MATRIZ` enumera las mismas tres opciones y declara
   expresamente que no recomienda (`:387-389`). Además la opción (c) **no es la
   misma cosa en los dos textos**: en `PRE19-I` incluye la regla que vuelve
   obligatorio el piso inmóvil en la próxima subida, de modo que la asimetría es
   transitoria; en `C21-MATRIZ` la asimetría «queda para siempre». Firmar «(c)»
   sin decir cuál de las dos redacciones se firma deja el contrato ambiguo.
2. **La decisión de plataformas tiene dos conjuntos de opciones distintos.**
   `PRE19-I` `D-9` (`:553-558`) ofrece (a) Windows, (b) Windows + Linux y (c)
   **declarar C24 bloqueado**. `C24-EXPORTACION` `D-C24-1` (`:266-271`) ofrece (a)
   Windows, (b) Windows + Linux, (c) **+ macOS** y (d) **Web**, y **no** ofrece
   «bloquear C24». La recomendación coincide en (a), pero las dos listas no son
   la misma: una decisión no puede firmarse contra las dos.
3. **`641` y `D-12` no ofrecen el mismo conjunto.** `TODO.md:767` propone (a) y
   (b); `PRE19-I:607-611` agrega (c) «dejarlo sin decidir», con la consecuencia
   declarada de que C20 no puede registrar el renderer entre las condiciones de su
   medición. La recomendación coincide en (a).
4. **`173` congelado contra `D-C24-3(b)`.** `TODO.md:307` dice que no se vuelven a
   pedir las cinco decisiones y `D-5` que no hay nada que decidir
   (`PRE19-I:487-492`); `D-C24-3` opción (b) exige una etiqueta de versión y la
   declara «una decisión aparte de C24» que implica reabrir 173
   (`C24-EXPORTACION.md:292-293`). No es contradicción de hechos —las tres piezas
   coinciden en que está congelado— sino de consecuencia: una opción de C24 sólo
   es viable reabriendo lo que el registro prohíbe reabrir sin autorización.
5. **`piezas.json` tiene tres salidas propuestas y ninguna lista las tres.**
   `C21-MATRIZ` `D8` (`:452-457`) ofrece retirarlo o conservarlo como formato de
   intercambio; `T-N16` (`PRE19-I:329,980`) ofrece declarar el formato sin ruta
   viva o conectarlo. La unión real es {retirar, declarar sin conectar, conectar}
   y **ningún documento enumera las tres**: firmar cualquiera de las dos listas
   deja una salida sin considerar.
6. **`R18`: el CSV publica dos bypass; la medición encuentra uno.** El CSV cita
   `EvaRules.cs:483` y `FlightSimulator.cs:1038`; `PRE19-I` §9.7 (`:1090-1094`)
   mide que `:1038` es `if (!CanRoll)` y que la rodadura pasa por
   `ContactGravityMagnitudeAt`. Prevalece el código, pero **la fila del CSV sigue
   publicando `:1038`** y quien la lea creerá que hay dos puntos que reparar.
7. **`R20`: nueve contra once lectores.** El CSV publica nueve
   (`matriz-riesgos.csv`, fila `R20`); `PRE19-P` y `C21-MATRIZ` miden once
   (`C21-MATRIZ:162-174`) y `PRE19-I` §3.1 lo corrige (`:187`). Prevalece once.
   Con `piezas.json` sin llamador (`D8`) el número puede volver a diez.
8. **Dos cifras internas de `C21-MATRIZ` no cierran con su propia medición.**
   `D2(b)` promete «nueve llamadores nuevos» (`:407`) cuando §5 mide **ocho**
   archivos sin recuperación y el noveno es `partida.json`, que ya la tiene
   (`:486`). Es una cifra de consecuencia, no de contrato, pero se leería como
   compromiso de nueve unidades.
9. **Una cita de `C24-EXPORTACION` apunta a la línea equivocada.**
   `D-C24-1(a)` justifica la recomendación con «un entorno de ejecución registrado
   (Windows, `PRE19-I.md:920`)» (`C24-EXPORTACION.md:268`); la línea 920 de
   `PRE19-I` es la fila del costo de `--perf-test` (1,61 s). El dato de Windows
   está en `PRE19-I:880` (SO Windows 11, 64 bits). La conclusión no cambia; la
   cita sí.
10. **La tarjeta de `C-13` dice que los umbrales no tienen fila, y tienen una
    con motivo.** `C19-CAMPANAS.md:961-964` afirma que los tres números no tienen
    fila de especificación; `PROCEDENCIA.md:133` los declara como **calibración
    propia** con motivo («2 m, 2 m/s y 10°»; «2 m son dos celdas adyacentes con
    margen»),
    `MANUAL.md:246`/`:475` los publica al jugador. Esa última fila cita como
    evidencia `DockingTests, 16`, y esos 16 no afirman ninguno de los tres números
    (`DockingTests.cs:105`, `:120`, `:150` acotan un rango). No invalida la
    decisión —una fila de calibración describe el binario y su motivo, no lo
    aprueba—, pero el propietario no debería leer «no tienen fila» cuando tiene
    tres descripciones y ninguna prueba. Además

**Decisiones que una fuente da por tomadas y este dossier deja en `pendiente`
porque no lo están:** ninguna. Las únicas que se leen como «ya decididas» son
`173` (aplazada, no decidida) y `615` (resuelta en código, sin firma del
criterio); las dos quedan arriba con su estado real.

11. **Tres filas P1 no tenían opciones en ninguna fuente, y una decisión de la
    puerta no tenía fila.** `R34`, `R35` y `R44` figuran sin opciones en
    `PRE19-E.md:78-81`, en `pre19-matriz.csv:35-36,45` y en la versión anterior de
    este dossier, que se limitaba a decir «el documento no fija opciones». Una fila
    de decisión sin opciones no se puede contestar: el propietario tendría que
    escribir él la pregunta. Las del bloque E se derivan ahora del código y quedan
    declaradas en la nota de ese bloque; el hueco que subsiste es el **valor**, no
    la forma. `presupuesto_resistencia` corre la suerte inversa: la exigencia está
    escrita (`PRE19-I:863`) y la decisión no tenía fila; ahora tiene la del bloque
    F y está contada en los totales. Además, la cita de la evidencia esperada de
    `R44` era `PRE19-I:966` —la fila de `R09`— y es `:970`.

---

## Key Learnings

- **La dispersión no era el problema, era el síntoma: hay decisiones con hasta
  tres identificadores y dos redacciones distintas de la misma opción.** `(c)` en
  la política de versiones no significa lo mismo en `PRE19-I` que en
  `C21-MATRIZ`, y `D-9` y `D-C24-1` no ofrecen el mismo conjunto de plataformas.
  Firmar por nombre de opción, sin la redacción al lado, firmaría otra cosa.
- **66 decisiones distintas caben en un solo documento, pero 39 de ellas no son
  opciones: son textos que se firman o no.** El bloque A no necesita discusión,
  necesita una firma por bloque; el trabajo real de decisión está en las 27
  restantes, y las tres que no tenían opciones escritas (`R34`, `R35`, `R44`) las
  tuvieron que derivar el código y los documentos: lo que falta en ellas es el
  valor, no la alternativa.
- **Una decisión de la puerta no está en ninguna lista:** la duración de C21-C
  (`presupuesto_resistencia`) la exige `TAREAS.json` y `6.4-3`, y no figura entre
  `D-1`…`D-12` ni en el bloque de persistencia. Reunir las decisiones también
  sirve para ver la que falta; darle fila la vuelve contestable.
