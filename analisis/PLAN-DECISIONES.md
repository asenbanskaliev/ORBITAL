# PLAN-DECISIONES — las 74 filas del dossier, con una recomendación y un valor que se puede firmar

**Naturaleza:** documento de decisión. A diferencia de `DECISIONES-PENDIENTES.md`,
que reúne y **no decide**, este plan **recomienda una salida por decisión** y
escribe el valor concreto que habría que dejar en un archivo. La firma sigue siendo
del propietario: `REGLAS.md:2` prohíbe que un agente apruebe su propia
contribución y `PRE19-I:806-813` registra que los 39 criterios están sin aprobación.

**Qué permite:** aprobar de una sola vez las **74 filas / 66 decisiones** del
dossier, en los cinco bloques que fija el encargo más el bloque F que reúne lo que
no cabe en ellos, y cerrar con una tabla única de firma.

**Árbol:** `<repo>-worktrees\ors-plan-decisiones`, 02/12/2026. Sólo lectura del
producto. **No se ejecutó Godot, ni `dotnet build`, ni `dotnet test`, ni ninguna
exportación.** Toda cifra de este documento está medida y citada de otro documento
o del árbol; no hay ninguna cifra nueva. La única superficie escrita es este
archivo.

**Fuentes y convención de citas.**

- `analisis/…`, `src/…`, `game/…`, `tests/…`, `tools/…`, `TODO.md`: este worktree.
- `control/…`, `ciclos/…`, `plan/TAREAS.json`, `plantillas/…`: paquete V3.2, en
  `%TEMP%\opencode\ORS-V3-2\ORBITAL_C19_C24_V3_2\`. Se citan con su ruta relativa
  al paquete, que es como las citan los demás documentos del repositorio.
- Cuando una cita de un documento tenía la línea corrida en este árbol, se
  conserva la del documento **y** se agrega la de este árbol: por ejemplo
  `PlayerFile.cs:226-239` (documento) es `PlayerFile.cs:264-278` (este árbol).
  Se hace sólo donde este plan volvió a abrir el archivo.

---

## 0. Cómo se lee, y qué ya no está pendiente

### 0.1 Las seis columnas de cada decisión

1. **Requisito exacto** — qué pide el paquete, el criterio o el riesgo, con
   `archivo:línea`.
2. **Alternativas disponibles** — las reales y su consecuencia. Donde una fuente
   escribe menos opciones que otra, se dice (es el defecto §8 del dossier).
3. **Solución recomendada** — una. Si no hay base técnica para elegir, dice
   **«sin recomendación»** y el motivo.
4. **Justificación técnica** — código, hardware o inventario PRE19. No
   preferencias.
5. **Valores concretos propuestos** — números, umbrales, plataformas y cadenas
   exactas, listos para escribir.
6. **Tareas que desbloquea** — los IDs del paquete (`C20-B`, `C21-C`, `C22-B`,
   `C24-B`…).

En el bloque A, cuando la justificación es la misma para varios criterios, se
escribe una vez en el preámbulo del bloque y la celda remite a ella. No se repite
39 veces el mismo texto.

### 0.2 Los cuatro espacios de nombres `D`

`D-1`…`D-12` son las de `PRE19-I` §5; `D-13` es la que numera el dossier
(`DECISIONES-PENDIENTES.md:200-207`). `D1`…`D8` son las de persistencia de
`C21-MATRIZ`. `D-01`…`D-11` son divergencias de especificación de `PRE19-F`, de
las cuales este plan sólo menciona `D-03`, `D-04`, `D-09` y `D-10` porque las
citan `D-6` y `D-7`. `D-C24-*` son las de exportación. No se renumeró ninguna.

### 0.3 Lo que ya no es una pregunta abierta

| pieza | estado real | evidencia |
|---|---|---|
| **`D-10` misiones obligatorias** | **DECIDIDA por el propietario el 02/12/2026** | `DECISIONES-PENDIENTES.md:197` |
| **`D-12` / `641` renderer** | **opción (a) ya aplicada y verificada**: `game/project.godot:17` dice `PackedStringArray("4.7", "C#", "GL Compatibility")`; el motor corre `OpenGL API 3.3.0 … Compatibility … Intel(R) Iris(R) Xe Graphics`; puerta completa en verde con 1220 pruebas | `game/project.godot:17`, `:32`; `analisis/cambios/641-renderer-features.md:33-59` |
| **`641` como ítem de `TODO`** | cerrado `[x]` | `TODO.md:767` |
| **615 píxeles autoomitidos** | resuelto en código (`817072c`); falta la firma de `6.1-5` | `PRE19-I:973`, `:1098-1100` |
| **`N-02` corridas sin registro** | cerrado en `c2d2de0` | `PRE19-I:976` |
| **`N-04` `.bak` sin lector** | cerrado por 626 y 629 | `PRE19-I:978` |

`D-12` es el caso que más cambia lo que se firma: el dossier lo presenta como
pendiente con (a) recomendada, y la medición posterior del 641 muestra que (a)
**no sólo era la recomendación, es lo que el árbol ya hace y ya se verificó**.
Firmarlo ratifica; cambiarlo obliga a re-medir C20 y C23 y a religar el manifiesto
de C24.

### 0.4 Marcas de este documento

- **`EXPLORATORIA — NO CALIFICANTE`**: toda medición que este plan propone correr
  fuera de una campaña aprobada. Se listan en §G con lo que las volvería
  calificantes.
- **«sin recomendación»**: no hay base técnica y decirlo es el resultado.
- **`☐`** en la tabla de firma: el casillero que completa el propietario.

---

## A. Los 39 criterios congelados (`PRE19-I` §6.8)

**Convención del bloque.** Cada criterio no es una opción: es un texto que se
firma o no. Las alternativas son **(a) firmar tal cual** y **(b) no firmar**; en
tres criterios la primera exige declarar antes un valor (`6.3-2`, `6.4-3`,
`6.6-1`) y `6.6.1-1` agrega una tercera salida —no aplicable con la razón
demostrada—, que es la única del bloque. **Recomendación: firmar los 39.** La
justificación común —y por eso no se repite en cada fila— es que sin la firma
`C20`, `C21` y `C23` no pueden declarar PASS aunque midan (`PRE19-I:816-817`), y
`C22` y `C24` heredan la misma puerta por `6.1-1`. Las justificaciones de las
filas agregan sólo lo que es propio de cada una.

**Una tabla por grupo de ciclo**, porque el bloque exige el agrupamiento por ciclo
y una sola tabla de 39 filas con siete columnas no se puede leer.

### A.1 Puerta común a los seis ciclos — 8 criterios (`PRE19-I:631-642`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.1-1` | Requisitos obligatorios, evidencias, revisión de autor distinto y resolución de defectos por ciclo (`ACEPTACION.md:2`) | firmar / no firmar | firmar | Es la puerta que hace válido cualquier PASS; sin ella un ciclo mide y no califica | Se mide: revisión registrada de autor distinto y defectos cerrados. Instrumento: manifiesto por ciclo (`plantillas/MANIFIESTO_FINAL.json:13-68`). Aceptado: **booleano** (cumplido/no cumplido) | `C19-R`…`C24-R` |
| `6.1-2` | La excepción no equivale a PASS y la omisión no es un verde (`ACEPTACION.md:2,17`) | firmar / no firmar | firmar | Sin esta regla `6.5-2` y `6.6-4` se pueden leer al revés | Se mide: **0** omisiones presentadas como verdes. Instrumento: manifiesto (`pruebas.omitidas`, `no_medidas`). Aceptado: `no_medidas = 0` al cierre | `6.5-2`, `6.6-4`, `C21`-`C23` |
| `6.1-3` | P0/P1 confirmados y abiertos impiden el cierre y no se reclasifican (`ACEPTACION.md:2`; `REGLAS.md:5`) | firmar / no firmar | firmar | Obliga a cerrar `R20` y `R32` (P0) antes de cualquier cierre | Se mide: P0/P1 abiertos. Instrumento: `pre19-matriz.csv` + manifiesto. Aceptado: **0** abiertos | `R20`, `R32`, `R18`, `R25`, `R34`, `R35`, `R44` |
| `6.1-4` | `no_medidas = 0`, `suites_pendientes = 0` y los casos auditados más los no auditados cubren el universo (`ACEPTACION.md:22`) | firmar / no firmar | firmar | Hoy choca con `R36`: **2 suites sin auditoría** (`PlayerFileBackupTests`, `PlayerFileQuarantineTests`, `PRE19-I:971`) | Se mide: recuentos de la misma ejecución. Instrumento: `pruebas.suites_total/auditadas/pendientes` + `casos_auditados/no_auditados`. Aceptado: `suites_pendientes = 0` y suma = universo descubierto | `C24-R` |
| `6.1-5` | 615 exige resolución, no excepción (`ACEPTACION.md:22`) | firmar / no firmar | firmar | La sustancia ya está hecha en código (`817072c`); falta la firma | Se mide: la familia declara `NO_MEDIDO` en headless y `nave_px > 0` con ventana. Instrumento: `--hud-test`. Aceptado: **código 0 con ventana**, `NO_MEDIDA` en headless | `C24` (`6.7-5`), `C23` |
| `6.1-6` | Cada corrida registra SHA, entorno, comando, código de salida, inicio y fin UTC, autor y revisor (`REGLAS.md:8`) | firmar / no firmar | firmar | El registro existe desde 622 (`verify.ps1:506-520`) | Se mide: **8 campos** por corrida. Instrumento: `analisis/ejecuciones/<fecha>-<sha>/` (`ejecucion.txt`, `<paso>.stdout.txt`, `<paso>.stderr.txt`). Aceptado: 8/8 presentes | Toda evidencia C19-C24 |
| `6.1-7` | Un exit 0 no prueba el éxito y no se mezclan recuentos de ejecuciones distintas (`REGLAS.md:8`) | firmar / no firmar | firmar | Sin esto un verde de puerta es interpretable de cualquier manera | Se mide: recuentos con un solo `ejecucion_id`. Instrumento: manifiesto (`pruebas.ejecucion_id`, `fuente_recuentos`). Aceptado: **1** `ejecucion_id` por cifra | `C19`-`C24` |
| `6.1-8` | Ningún agente aprueba su propia contribución (`REGLAS.md:2`) | firmar / no firmar | firmar | Es la regla que hace del propietario el único aprobador (`PRE19-I:806-811`) | Se mide: autores distintos de aprobadores. Instrumento: `ciclos.*.autor` / `.revisor` del manifiesto. Aceptado: **0** autoaprobaciones | `PRE19-R` y las seis revisiones |

### A.2 C19 — precisión física — 5 criterios (`PRE19-I:644-657`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.2-1` | PASS sólo si todos los requisitos físicos obligatorios cumplen el criterio predeclarado y los defectos están resueltos (`C19.md:15`) | firmar / no firmar | firmar | El criterio predeclarado es lo que impide ajustar la tolerancia después de ver el resultado (`INVENTARIO.md:21`) | Se mide: cumplimiento por campaña. Instrumento: `dotnet test` en `C19-B` + revisión. Aceptado: **booleano** + 0 defectos del alcance | `C19-R` |
| `6.2-2` | Tolerancia derivada por campaña: energía `5·T·dt·μ²/rp⁴`, período `ΔT/T ≤ (3/2)·cota/\|ε\|`, álgebra pura `1e-12` relativa (`PRE19-F.md:212-227`) | firmar / no firmar | firmar | Es lo que permite presentar la tolerancia como «congelada **y aprobada**» (`C19.md:15`) | Se mide: error relativo contra oráculo. Instrumento: `dotnet test --filter Property*`. Aceptado: **las tres fórmulas**, sin redondeo posterior; `1e-12` en el álgebra pura | `C19-B`, `C19-R` |
| `6.2-3` | El oráculo externo no copia el integrador ni las constantes; el orden teórico no se exige si hay eventos (`C19.md:6,10`) | firmar / no firmar | firmar | Sin criterio de independencia, dos copias del mismo error se validan entre sí | Se mide: origen del oráculo. Instrumento: revisión de `C19-B`. Aceptado: **0** constantes o pasos copiados; orden no exigido con eventos | `C19-B` |
| `6.2-4` | No es PASS: medir la forma y llamarlo valor; presentar `e = 0` como equivalencia sin fila; tolerar con `AERO-TERMICA` vencido (`PRE19-F.md:235-241`) | firmar / no firmar | firmar | Protege `R15`/`C-08`: separa «valor» de «forma» y «contrato del producto» de «equivalencia» | Se mide: **0** casos de las tres prohibiciones. Instrumento: revisión de `C19-R` + estado de `N-01`. Aceptado: 0/3 | `C19`, `D-7` |
| `6.2-5` | Se reutiliza C14 y no se repiten sus propiedades (`C19.md:15`) | firmar / no firmar | firmar | Fija el alcance de `C19-B` y evita costo duplicado | Se mide: propiedades nuevas que repiten C14. Instrumento: matriz de `C19-A`. Aceptado: **0** repetidas | `C19-B` |

### A.3 C20 — rendimiento y fluidez — 5 criterios (`PRE19-I:659-670`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.3-1` | PASS con objetivo aprobado, condiciones comparables y límites cumplidos, sin extrapolar a hardware no probado (`C20.md:13`) | firmar / no firmar | firmar | Depende de `D-8`: sin objetivo no hay con qué comparar | Se mide: las condiciones de host, renderer, resolución, VSync, energía y SHA del manifiesto. Instrumento: `plantillas/RENDIMIENTO.json` + `C20-PROTOCOLO.md:320-541`. Aceptado: objetivo aprobado y **0** extrapolaciones | `C20-R` |
| `6.3-2` | El presupuesto de fotograma se deriva de `1000/FPS objetivo`; no se elige 60 FPS sin aprobación (`C20.md:6`) | firmar con el FPS de `D-8` / no firmar | firmar con `D-8` | El presupuesto es aritmética, no medición: con 60 FPS son **16,67 ms** y con 30 FPS **33,33 ms** (`C20.md:6`) | Se mide: presupuesto en ms por la fórmula. Instrumento: cálculo declarado en el manifiesto. Aceptado: `1000/60 = 16,67 ms` | `C20-B` |
| `6.3-3` | Tres repeticiones como punto de partida, ampliables; campaña y estadística fijadas antes del resultado (`C20.md:8`) | firmar / no firmar | firmar | El protocolo ya lo llevó a **5 corridas** y a mediana + rango (`C20-PROTOCOLO.md:176-209`) | Se mide: N y dispersión. Instrumento: `--perf-test --perfil` (`C20-PROTOCOLO.md:380-402`). Aceptado: **N ≥ 3** (5 en la práctica) con mediana y rango | `C20-B` |
| `6.3-4` | No se mide con builds, `dotnet` ni Godot ajenos en paralelo (`C20.md:18`) | firmar / no firmar | firmar | El 01/12/2026 la superposición real costó dos archivos del jugador (`CONTRATO-HANDOFF.md:90-98`) | Se mide: procesos ajenos y `LoadPercentage` antes/después. Instrumento: `Get-Process Godot*` + WMI (`C20-PROTOCOLO.md:338-348`). Aceptado: **0** Godot ajenos y **0** builds en paralelo | `C20-B` |
| `6.3-5` | No es PASS un contador no disponible leído como cero, ni una sola corrida presentada como campaña (`C20.md:8,10`) | firmar / no firmar | firmar | En esta máquina los contadores de GPU y de FPS **no existen** (`PRE19-M:109-120`): el riesgo es concreto | Se mide: disponibilidad del contador y N. Instrumento: `C20-PROTOCOLO.md:281-288`. Aceptado: **0** ceros por indisponibilidad; **N ≥ 3** | `C20-B` |

### A.4 C21 — resistencia y recuperación — 5 criterios (`PRE19-I:672-686`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.4-1` | PASS con campaña autorizada completada y todos los criterios de recuperación y estabilidad aprobados, sin P0/P1 abiertos (`C21.md:14`) | firmar / no firmar | firmar | Es la puerta de `C21`; sin ella `C21-B` y `C21-C` miden sin calificar | Se mide: campaña completa + criterios + P0/P1. Instrumento: manifiesto. Aceptado: **campos completos y 0 P0/P1** | `C21-R` |
| `6.4-2` | Antes de provocar fallos: canario de ruta y aislamiento real de `user://`; si no se puede aislar, la campaña se bloquea (`C21.md:6`) | firmar / no firmar | firmar | Hoy no se puede aislar: la prueba de pantallas escribe archivos reales (`PRE19-I:280`, `:977`), así que este criterio **bloquea `C21-B` hasta que `N-03` cierre** | Se mide: directorio aislado y hash del `.bak` del jugador intacto. Instrumento: canario `C1`-`C4` (`C21-MATRIZ:313-346`). Aceptado: **4/4** comparaciones y `.bak` intacto | `C21-B` |
| `6.4-3` | Duración corto → medio → prolongado con presupuesto aprobado; tiempo real y simulado registrados por separado (`C21.md:8`) | firmar con la duración del bloque B / no firmar | firmar con el bloque B | La duración no existe en ningún documento (`PRE19-I:947-948`); el bloque B la propone y la deriva | Se mide: `duracion_real_s` y `duracion_simulada_s`. Instrumento: `plantillas/RESISTENCIA.json:7-8` (**no hay bandera de resistencia en `verify.ps1`**). Aceptado: los seis números del bloque B | `C21-C` |
| `6.4-4` | Atomicidad y durabilidad se declaran por separado; `WriteThrough` no es durabilidad de directorio (`C21.md:11`) | firmar / no firmar | firmar | Medido: `PlayerFile` fuerza el contenido y **no** el directorio (`PlayerFile.cs:226-239` del documento; `:264-278` de este árbol) | Se mide: dos campos separados. Instrumento: `plantillas/RESISTENCIA.json` (`contrato_recuperacion`) + `C21-MATRIZ:205-219`. Aceptado: **2** declaraciones, nunca 1 | `C21-B`, `C21-C` |
| `6.4-5` | Estabilidad de memoria por tendencia tras calentamiento, no por picos; sin C20 en el mismo host (`C21.md:8,14`) | firmar / no firmar | firmar | Una la curva con calentamiento y 1,6-2,1 GB libres (`PRE19-M:26`) hace que el pico no diga nada | Se mide: tendencia post-calentamiento. Instrumento: `tendencia_memoria` de `RESISTENCIA.json`. Aceptado: **tendencia**, no máximo; **0** C20 concurrente | `C21-B` |

### A.5 C22 — misiones completas — 4 criterios (`PRE19-I:688-697`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.5-1` | PASS cuando **cada misión obligatoria declarada** pasa, con recorridos reales con ventana cuando aplican (`C22.md:13`) | firmar / no firmar | firmar | Depende de `D-10`, que ya está decidida: la lista es la del bloque C | Se mide: cada misión declarada. Instrumento: matriz E2E de `C22-B` + `--menu-test`, `--editor-test`, `--hud-test`, `--save-test`, `--career-test` (`PRE19-J:40`). Aceptado: **15/15** misiones (10 pantallas + 3 desafíos + 2 tutoriales) en PASS | `C22-R` |
| `6.5-2` | Un escenario omitido por falta de ventana es bloqueo, no PASS (`C22.md:13`) | firmar / no firmar | firmar | Sin ventana real no hay evidencia de una escena que dibuja | Se mide: escenarios omitidos por ventana. Instrumento: matriz E2E. Aceptado: **0** omisiones que cuenten como verde | `C22-R` |
| `6.5-3` | Una familia autoomitida no acredita ejecución; si la escena requiere dibujo, sólo la ventana real la acredita (`C22.md:17`) | firmar / no firmar | firmar | Es el error que 615 cometía: saltarse a sí mismo y salir en verde | Se mide: origen de la evidencia de cada familia. Instrumento: log por familia. Aceptado: **0** familias autoomitidas acreditando | `C22-B` |
| `6.5-4` | Cada caso fija escena, configuración, seed, entradas, reloj, checkpoints, criterio de éxito y timeout, y verifica que detecta un checkpoint fallido (`C22.md:10`) | firmar / no firmar | firmar | Una matriz sin forma exigible no se puede rechazar | Se mide: **9 campos** por caso + control negativo. Instrumento: `plantillas/MISION.json`. Aceptado: 9/9 por caso y 1 control negativo observado | `C22-A`, `C22-B` |

### A.6 C23 — jugabilidad, interfaz y accesibilidad — 6 criterios (`PRE19-I:699-785`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.6-1` | PASS automático y heurístico con todos los requisitos obligatorios aprobados (`C23.md:8,14`) | firmar cuando `C23-A` fije la lista XAG / no firmar | firmar con la lista XAG | La lista existe y tiene forma: `X1`…`X34` (`C23-VISUAL.md:156-201`); lo que falta es adoptarla | Se mide: cada fila X. Instrumento: captura + medición por bandera (`C23-VISUAL.md:9-12`). Aceptado: **34/34** filas con veredicto; obligatorias en PASS | `C23-B` |
| `6.6-2` | PASS automático no equivale a jugabilidad validada por personas; la parte humana es PASS real o excepción autorizada con deuda (`C23.md:14`) | firmar / no firmar | firmar | Separa `ciclos.C23.resultado` de `c23_humana` (`ACEPTACION.md:10`) | Se mide: resultado humano. Instrumento: bloque E. Aceptado: PASS humano real o `EXCEPCION_AUTORIZADA`; **nunca PASS ficticio** | `C23-H` |
| `6.6-3` | Puerta gráfica post-render: `nave_px > 0`, `tapada = False`, `mapa_banda = True` y 0 errores del motor (`C23.md:19`) | firmar / no firmar | firmar | Ya hay instrumento y ya hay cifra: `nave_px=32` a 1280×720 (`650-NAVE-PX.md:89-105`); la banda del mapa mide luminancia compuesta **≤ 0,20** (`SelfTest.Hud.cs:3297-3298`) | Se mide: píxeles, oclusión, banda y errores. Instrumento: `HUDTEST franja_pixeles` / `mapa_banda` con ventana. Aceptado: `nave_px > 0` (**32**), `tapada=False`, `mapa_banda=True` (≤ 0,20), **0** `ERROR:` | `C23-B` |
| `6.6-4` | Una ejecución headless o autoomitida es `NO_MEDIDA` (`C23.md:19`) | firmar / no firmar | firmar | Sin framebuffer no hay píxeles que contar; el `NO_MEDIDO` ya está implementado (`PRE19-I:1100`) | Se mide: modo de la corrida. Instrumento: `SelfTest.Hud.cs:3676-3684`. Aceptado: **0** verdes headless | `C23-R` |
| `6.6-5` | Sin C20 concurrente en el mismo host (`C23.md:11`) | firmar / no firmar | firmar | C20 reserva host completo (`C20.md:13`) y C23 compite por la misma ventana | Se mide: procesos concurrentes. Instrumento: `Get-Process` antes/después. Aceptado: **0** C20 en la ventana | `C23-B` |
| `6.6.1-1` | Foco inicial, recorrido completo y activación por teclado en `Menu.tscn` y `Hub.tscn`; hoy `NO_MEDIDO`: el bloque `FOCUSTEST` no existe (0 coincidencias) (`PRE19-I:714-785`) | (a) firmar y construir `T-N17` · (b) firmar como no aplicable con razón demostrada · (c) no firmar | firmar y construir `T-N17` | No hay una sola línea de foco en 37 archivos (`C23-VISUAL.md:130-145`): no es un defecto, es cobertura ausente, y dejarla sin criterio es un hueco de puerta | Se mide: por pantalla y por tecla, `foco_antes/despues`, `pantalla_despues`, `errores`, `foco_ok`. Instrumento: bloque `FOCUSTEST` en `--menu-test` y `--hub-test`. Aceptado: **7** botones del menú y **4** del hub (menos deshabilitados), foco inicial no nulo, recorrido sin repetir, activación con transición declarada, `foco_ok=True`; en headless `NO_MEDIDA` | `C23-B` |

### A.7 C24 — exportación y aceptación final — 6 criterios (`PRE19-I:787-800`)

| ID | Requisito exacto | Alternativas | Recomendación | Justificación técnica | Qué se mide · instrumento · número aceptado | Desbloquea |
|---|---|---|---|---|---|---|
| `6.7-1` | PASS sólo con distribución exacta ejecutada y validada en entorno objetivo limpio, puerta integral y revisión independiente (`ACEPTACION.md:4`) | firmar / no firmar | firmar | No hay preset ni plantillas: hoy la distribución **no se puede producir** (`PRE19-I:1197`) | Se mide: exportación + ejecución limpia + puerta + revisor. Instrumento: bloque D + `scripts/comprobar_cierre.py`. Aceptado: **4/4** con código 0 | `C24-R` |
| `6.7-2` | Sin exportación, ejecución o regresión final no hay PASS; C18 y headless no sustituyen el binario (`C24.md:12`) | firmar / no firmar | firmar | El binario es el único artefacto que prueba la distribución | Se mide: 3 evidencias. Instrumento: `exportaciones[].ejecutado` y `evidencia_ejecucion`. Aceptado: **3/3** presentes | `C24-A` |
| `6.7-3` | Inventario completo de ficheros con SHA256, no sólo el ejecutable; las omitidas nunca se presentan como verdes (`C24.md:9`) | firmar / no firmar | firmar | El paquete enumera 6 clases de archivo (ejecutable, PCK, DLL, runtime, dependencias, licencias) | Se mide: SHA256 por archivo. Instrumento: `Get-FileHash` + `exportaciones[].archivos[]`. Aceptado: **100 %** de los archivos con SHA256; **0** omitidas verdes | `C24-A` |
| `6.7-4` | Regresión integral sobre el SHA exacto, con recuentos generados desde la misma ejecución (`C24.md:9`; `REGLAS.md:8`) | firmar / no firmar | firmar | Mezclar recuentos de corridas distintas es el defecto que `6.1-7` prohíbe | Se mide: SHA y recuentos. Instrumento: `C24-C` + manifiesto. Aceptado: **1** SHA y **1** `ejecucion_id` para todas las cifras | `C24-B`, `C24-C` |
| `6.7-5` | Los P0/P1 confirmados no se exceptúan; cada deuda heredada se resuelve o se acepta explícitamente, 615 incluido (`C24.md:17`; `ACEPTACION.md:22`) | firmar / no firmar | firmar | El manifiesto ya enumera **13** entradas de deuda heredada (`plantillas/MANIFIESTO_FINAL.json:151-229`) | Se mide: estado por deuda. Instrumento: `deuda_heredada[]`. Aceptado: **13/13** en RESUELTA o ACEPTADA_EXPRESAMENTE con autorización | `C24-R` |
| `6.7-6` | Si el SHA cambia, se reabre C24 y las puertas afectadas (`C24.md:12`) | firmar / no firmar | firmar | Es lo que ata el manifiesto al commit final | Se mide: SHA del manifiesto contra HEAD. Instrumento: verificador (`ACEPTACION.md:15`). Aceptado: **iguales** o reapertura declarada | `C24-A`, `C24-R` |

### A.8 Los números que el bloque A pone en juego

- **Tolerancia:** `5·T·dt·μ²/rp⁴` (energía), `ΔT/T ≤ (3/2)·cota/|ε|` (período),
  `1e-12` relativa (álgebra pura) — `6.2-2`.
- **Umbral de píxeles:** `nave_px > 0`; el valor medido es **32** — `6.6-3`.
- **Ancho del HUD:** cuota **0,78** → tope **999 px** sobre 1280; peor medido
  **915 px** (`Hud.cs:679`; `UI-433.md:100-101`) — se usa en `R34`, bloque F.
- **Luminancia de la banda del mapa:** **≤ 0,20** en el peor caso, que es una
  luminancia compuesta y **no** una relación WCAG (`C23-VISUAL.md:55-58`).
- **Duración:** la del bloque B, porque ningún criterio la trae — `6.4-3`.
- **FPS:** el de `D-8`; el presupuesto es `1000/FPS` — `6.3-2`.
- **Resolución:** 1280×720 (lienzo, `project.godot:22-24`) y 1920×1080 como
  segunda resolución calificante — `D-11`, bloque E.

---

## B. El presupuesto de resistencia (`presupuesto_resistencia`, bloque F del dossier)

| Campo | Contenido |
|---|---|
| **Requisito exacto** | `C21-C` está ligada a `presupuesto_resistencia` en `plan/TAREAS.json:268-270` y la exige `6.4-3` (`PRE19-I:841`): «duración corto → medio → prolongado con presupuesto aprobado; tiempo real y simulado registrados por separado». No figura entre `D-1`…`D-12` (`PRE19-I:862-864`) y ningún documento le da valor (`PRE19-I:294`, `:947-948`) |
| **Alternativas disponibles** | (a) presupuesto en **tiempo real** por tramo, con los topes medidos (120 s por escena y capacidad de sesión): acota el reloj y es comparable entre corridas, pero ata el resultado al hardware. (b) presupuesto en **tiempo simulado**: independiente del hardware, pero una máquina lenta convierte «prolongado» en horas de reloj sin que el presupuesto lo limite. (c) **las dos**: cota simulada por tramo más techo de reloj derivado del costo medido; cuesta dos números por tramo y un instrumento repetidor que hoy no existe. (d) no aprobar duración: `C21-C` queda bloqueado, que es el estado actual |
| **Solución recomendada** | **(c)**, con el reloj derivado del único tope medido y el simulado derivado del warp máximo de física |
| **Justificación técnica** | El criterio exige las dos magnitudes por separado (`C21.md:8`), así que una sola no lo satisface. Los únicos límites medidos son **120 s por escena** (`verify.ps1:155`; `PRE19-I:925`) y el costo de sesión: build 10,43 s + suite 3,87-6,24 s + tres `--perf-test` en 1,61 s cada uno caben con holgura (`PRE19-I:922-925`, `:937-938`); la cota superior de la puerta completa es **≈ 56 min** (`PRE19-I:927-929`). El warp máximo de física es **5×** (`TimeWarpController.cs:16`, `PhysicsSpeeds = {1,2,3,5}`; `MaxPhysicsIndex = 3`), y por encima de 5× la nave deja de integrar fuerzas y pasa a rieles (`TimeWarpController.cs:8-11`, `:98-110`), con lo que la resistencia medida ya no sería del integrador. De ahí que el simulado se derive del real × 5 y no se elija aparte |
| **Valores concretos propuestos** | **Corto:** 120 s reales (1 escena, el tope) · 600 s simulados. **Medio:** 600 s reales (5 escenas) · 3 000 s simulados. **Prolongado:** 1 800 s reales (15 escenas, 30 min) · 9 000 s simulados. Se ejecuta a **warp 5× constante**, tramo corto primero y se amplía sólo si supera (`C21.md:8`). Se registran `duracion_real_s` y `duracion_simulada_s` en `plantillas/RESISTENCIA.json:7-8`; el simulado se lee del reloj de la simulación y **no se supone igual** a real × 5. Costo de máquina: 30 min de reloj en el tramo largo, dentro de la cota de 56 min de una sesión (`PRE19-I:927-929`) |
| **Tareas que desbloquea** | `C21-C`, la firma de `6.4-3` y, por `6.4-1`, el cierre de `C21`. Sin aprobación, `C21-C` no tiene mecanismo de desbloqueo y `C24` hereda un ciclo incompleto |

**Lo que hay que construir antes de correr esto.** No existe bandera de
resistencia: `verify.ps1` no tiene ninguna coincidencia de `resisten` ni `soak`
sobre sus 2 470 líneas, y `PRE19-I:946-948` lo declara «falta de instrumento y de
decisión». La unidad repetidora es prerequisito de `C21-C`, no parte de esta
decisión. Cualquier corrida hecha antes de que exista y antes de que el
presupuesto esté firmado es **`EXPLORATORIA — NO CALIFICANTE`** (§G).

---

## C. Las misiones obligatorias (`D-10`)

**Transcripción de la decisión, tal cual está registrada.**

> **`DECIDIDA` 02/12/2026 — opción (a) del propietario**: diez pantallas del
> camino mínimo + tres desafíos + dos tutoriales (`BuildTutorial`,
> `FlightTutorial`) + trece controles negativos. Sin flota ni bases.
> — `analisis/DECISIONES-PENDIENTES.md:197`

| Campo | Contenido |
|---|---|
| **Requisito exacto** | `C22.md:6` prohíbe exigir Luna, alunizaje, estaciones o regreso si no existen; `PRE19-J:42-43` mide que **no hay pantalla de fin de misión** (el cierre es un aviso de 5 s y `Funds +198`). La lista es decisión del propietario porque `plan/TAREAS.json:288-290` la marca como `alcance_misiones` |
| **Alternativas disponibles** | (a) diez pantallas del camino mínimo más tres desafíos y dos tutoriales: cubre todo lo que el juego tiene. (b) sólo el camino mínimo hasta el aterrizaje: más barato, deja desafíos y tutoriales sin E2E. (c) todo lo anterior más flota y bases: agrega flujos que ninguna unidad recorrió |
| **Solución recomendada** | **(a)** — ya decidida. Este plan la transcribe y la enumera; **no la vuelve a proponer** ni la reabre |
| **Justificación técnica** | No incluye nada que el juego no tenga y cubre las dos asimetrías medidas: el amerizaje paga misión y no avanza el desafío (`FlightIncome.cs:79` frente a `ChallengeStep.cs:247`, `:286`), y el paso de desafío sólo se guarda con `F5` (`Main.cs:2307`, `:4507-4510`). La lista es finita y cada ítem tiene `archivo:línea` |
| **Valores concretos propuestos** | `alcance_misiones` = **10 pantallas + 3 desafíos + 2 tutoriales + 13 controles negativos = 15 misiones obligatorias y 13 negativos**. Los IDs de desafío son `challenge_10km`, `challenge_orbit`, `challenge_return`; los de tutorial, `BuildTutorial.TutorialId` y `FlightTutorial.TutorialId` |
| **Tareas que desbloquea** | `C22-B`, `C22-R`, la firma de `6.5-1` y el ítem `TODO.md:823` (699), hoy bloqueado por esta decisión |

### C.1 Las diez pantallas del camino mínimo (`PRE19-J:16-31`)

1. `Menu.tscn` — menú principal, clic en **Construir un cohete** (`menu.build`).
2. `Editor.tscn` — editor, paleta: elegir cápsula, tanque y motor.
3. `Editor.tscn` — barra de estado: estructura válida, con módulo de mando.
4. `Main.tscn` — vuelo y HUD: **`Enter`** enciende motores y toma la foto de reversión.
5. `Main.tscn` — vuelo: **`W`/`S`** acelerador y **`A`/`D`** giro.
6. `Main.tscn` — vuelo: superar **1 000 m** sobre el terreno arma el despegue.
7. `Main.tscn` — vuelo: **`F`** despliega paracaídas; modo `Landed` o `Splashed`.
8. `Main.tscn` — HUD: aviso «Aterrizaje completo: +198 creditos…» y `carrera.json` escrito en el acto.
9. `Main.tscn` — HUD: **`F5`** guarda `partida.json` y `desafios.json`.
10. `Main.tscn` — `PauseMenu`: **`Esc`** y botón **Menú principal**.

`C22-GUION.md:21-35` desdobla estas diez pantallas en **trece filas** más finas
(separa paleta, rejilla y validación). No es otra lista: es la misma secuencia con
más granularidad, y el guion lo declara (`C22-GUION.md:5-12`). Para el E2E se usan
las trece filas; para la firma, las diez pantallas.

### C.2 Los tres desafíos (`C22-GUION.md:53-71`)

1. **`challenge_10km`** — 2 pasos: altura ≥ **5 000 m**, luego ≥ **10 000 m** sobre el terreno. Premio **0** (`ChallengeCatalog.cs:87-101`).
2. **`challenge_orbit`** — 2 pasos: altura ≥ **40 000 m**, luego órbita **cerrada** con periapsis > máx(1 000 m, altura de la atmósfera) (`ChallengeCatalog.cs:103-117`).
3. **`challenge_return`** — 4 pasos: ≥ **1 000 m**; **2 000 m** de arco sobre la superficie; modo `Landed` **sobre `Earth`**; impacto > 0 y ≤ **5 m/s** (`ChallengeCatalog.cs:119-140`).

### C.3 Los dos tutoriales

- **`BuildTutorial`** — se completa al construir en el editor (`Editor.cs:2302-2314`).
- **`FlightTutorial`** — se completa en vuelo (`Main.cs:1925-1958`).

Los dos se persisten en `partida.json` y se validan por id (`TutorialProgress.cs:76-79`).

### C.4 Los trece controles negativos (`C22-GUION.md:174-193`)

| # | Qué debe fallar |
|---|---|
| N1 | `Enter` sin módulo de mando: el editor se queda y nombra el defecto |
| N2 | Piezas desconectadas o solapadas: rechazo con motivo |
| N3 | Pieza bloqueada por carrera: rechazo que **nombra la pieza** |
| N4 | Despegar, no pasar de 1 000 m y volver: **no cobra** |
| N5 | Aterrizar dos veces en el mismo vuelo: cobra **una sola vez** |
| N6 | Empezar apoyado y «aterrizar» sin despegar: no cobra |
| N7 | Destruirse: no cobra y el desafío queda `Failed` |
| N8 | Amerizar: **cobra** la misión y **no** avanza `step_landing` ni `step_soft_touch` |
| N9 | Impactar a más de **5 m/s**: `step_soft_touch` no se cumple |
| N10 | Cumplir pasos fuera de orden: imposible, sólo se evalúa el pendiente más antiguo |
| N11 | `desafios.json` con paso salteado o versión distinta: se rechaza entero y el HUD avisa |
| N12 | `F9` después de cobrar: hoy **paga otra vez** (hallazgo C2 de `C13-REVISION.md:107`) |
| N13 | Cerrar sin `F5` y reabrir: el paso de desafío se pierde, el saldo no |

**Nota de alcance.** Los trece controles negativos son la mitad exigible de la
decisión: un recorrido que no los reproduce probó el camino feliz, no la regla
(`C22-GUION.md:176-177`). N12 reproduce un defecto abierto: entra a `C22-B` como
caso esperado y a `C24` como deuda, no como PASS.

---

## D. La plataforma objetivo y las plantillas de exportación (`C24`)

| Campo | `D-9` / `D-C24-1` | `D-C24-2` | `D-C24-3` | `D-C24-4` |
|---|---|---|---|---|
| **Requisito exacto** | «Confirmar plataforma, arquitectura, preset real, templates de la misma versión Godot.NET» (`C24.md:6`); un identificador por plataforma y prohibición de presentar una como validación de todas (`ACEPTACION.md:12`); renderer registrado (`C24.md:6`) | `C24.md:6` no fija firma; el manifiesto debe inventariar lo que la firma agrega (`C24.md:9`) | Nombre y versión del binario: `C24.md:6` lo deja al manifiesto y `TODO.md:307` congela toda versión publicable | `C24.md:9` exige inventariar licencias y comprobar assets y metadatos; el icono es un metadato del artefacto |
| **Alternativas disponibles** | (a) sólo Windows x86_64: 1 plantilla, 1 preset, 1 corrida limpia. (b) Windows + Linux: 2 de cada y una VM Linux real. (c) + macOS Universal 2: Developer ID, firma y notarización. (d) Web: **bloqueada**, C# no exporta a Web en Godot 4 y `C24.md:6` prohíbe cambiar de motor. `PRE19-I` `D-9` ofrece además «declarar C24 bloqueado», que `D-C24-1` no ofrece: **la unión real es {a, b, c, d, bloquear}** | (a) sin firma. (b) firma Windows (`signtool`/`osslsigncode` + certificado). (c) firma + notarización macOS | (a) nombre sin etiqueta (`OrbitalRocketSimulator.exe`), `config/version="0.1.0"` intacta. (b) nombre + etiqueta nueva: **reabre 173**. (c) nombre + sufijo de SHA o fecha | (a) dejarlo y declararlo. (b) `icon.svg` original + `config/icon`. (c) ICO por resolución |
| **Solución recomendada** | **(a) Windows x86_64** | **(a) sin firma** | **(a) nombre sin etiqueta** | **(a) dejarlo y declararlo** |
| **Justificación técnica** | Es la única plataforma con entorno de ejecución registrado y la única donde se midió la ventana de C08 (`PRE19-I:559-565`). El renderer que se exporta es `gl_compatibility` (`project.godot:32`), que corre sobre **OpenGL 3.3** en la Iris Xe (`cambios/641-renderer-features.md:15`); Forward+ exige RenderingDevice (Vulkan, D3D12 o Metal) y recomienda desktop moderno, mientras Compatibility es la elección para 2D y para el mayor rango de hardware (Godot 4.7, *Overview of renderers*, `docs.godotengine.org/en/stable/tutorials/rendering/renderers.html`) | 173 congela la publicación: hoy no hay distribución, hay verificación (`C24-EXPORTACION.md:280`). La firma no bloquea generar, inventariar ni probar (`C24-EXPORTACION.md:249-251`) y agrega un secreto que el manifiesto no puede contener | El manifiesto identifica por SHA (`C24.md:6`); una etiqueta nueva es exactamente lo que `TODO.md:307` prohíbe sin autorización | No hay icono ni clave `config/icon` en el árbol (0 coincidencias, `C24-EXPORTACION.md:175-176`); agregar arte exige recurso original (regla 1 de `AGENTS.md`) y decisión de licencia |
| **Valores concretos propuestos** | `plataformas_aprobadas = ["windows_x86_64"]`. Preset: `name="Windows Desktop"`, `platform="Windows Desktop"`, `runnable=true`, `export_filter="all_resources"`, `include_filter=""`, `exclude_filter=""`, `[preset.0.options] binary_format/architecture="x86_64"`, `custom_template/debug=""`, `custom_template/release=""`, `export_path=""` (la CLI recibe la ruta absoluta como argumento; «Export All» exigiría una). Plantillas en `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\` (cadena **exacta**, derivada de `4.7.2.stable.mono.official.ed1daf0bf`; se confirma al instalar y se registra el nombre literal). Salida de la corrida de evidencia: `%TEMP%\ors-export\win64\OrbitalRocketSimulator.exe` | `sin_firma = true`; si más adelante se firma: secretos en `.godot/export_credentials.cfg` (ignorado, `.gitignore:9`) o variables `GODOT_WINDOWS_CODESIGN_*`; se inventarian las **6** clases de archivo igual | `OrbitalRocketSimulator.exe`; `config/version="0.1.0"` **sin cambios**; `exportaciones[].preset = "Windows Desktop"` | Sin `icon.svg`, sin `config/icon`; se registra en el manifiesto como hueco cosmético conocido del artefacto |
| **Tareas que desbloquea** | `C24-A`, `T-N06`, `N-05`, y fija cuántas entradas tendrán `plataformas_aprobadas`, `exportaciones` y `validacion_grafica` | `C24-A` (qué se inventaría) y `C24-B` (cómo se prueba el arranque) | `C24-A` (`export_path` y nombre) y la no reapertura de 173 | Nada bloqueante; entra como nota del manifiesto |

### D.1 Lo que el hardware permite y lo que el paquete exige

- **Hardware medido** (`PRE19-M:18-32`): i7-1165G7 @ 2,80 GHz, **4 físicos / 8
  lógicos**, **11,65 GB** de RAM con **1,64-2,14 GB libres**, **Iris Xe
  integrada** sin VRAM dedicada fiable, Windows 11 Home 10.0.26200 de 64 bits,
  Godot **4.7.2.stable.mono.official.ed1daf0bf**,.NET SDK 8.0.404 / 10.0.301.
- **Renderer**: `gl_compatibility`, medido en ejecución como *OpenGL API 3.3.0 —
  Build 31.0.101.5186 — Compatibility — Intel Iris Xe*
  (`cambios/641-renderer-features.md:15`, `:55-56`). Forward+ exige Vulkan,
  Direct3D 12 o Metal y GPU con RenderingDevice (Godot 4.7, *Overview of
  renderers*); cambiar a Forward+ obliga a re-medir C20, C23 y la puerta de
  píxeles y a religar el manifiesto de C24 (`PRE19-I:614`).
- **Corrección de premisa, con evidencia:** **no está medido que la Iris Xe
  carezca de Vulkan.** `PRE19-M` no inventaría drivers ni capacidades Vulkan.
  Lo que está medido es que el proyecto declara `gl_compatibility`, que corre
  sobre OpenGL y que **todas** las mediciones gráficas se hicieron ahí. Elegir
  Forward+ es una decisión de producto, no un requisito de hardware probado.
- **Lo que el paquete exige:** distribución exacta, ejecutada y validada en
  **entorno objetivo limpio**, con puerta integral y revisión independiente
  (`ACEPTACION.md:4`), y **sin excepción de puerta de C24**
  (`ACEPTACION.md:17`: «No se admite excepción de puerta de C24»). Hoy faltan las
  dos piezas que la hacen posible: `export_presets.cfg` (0 en el árbol) y
  plantillas (`%APPDATA%\Godot\export_templates` **vacía**, `PRE19-I:1177-1178`).
- **Cadena de bloqueos** (`C24-EXPORTACION.md:219-236`): B1 decisión de
  plataforma → B2 plantillas → B3 preset → B4 ensamblado (`dotnet build`) → B5
  firma → B6 nombre → B7 exportar a directorio aislado → B8 inventariar y probar
  en perfil limpio. **Sólo B0 está cumplido.**

### D.2 El comando exacto que quedará habilitado

`powershell
dotnet build <repo>-worktrees\ors-plan-decisiones\Ors.slnx
& "$env:LOCALAPPDATA\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" `
  --headless --path "<repo>-worktrees\ors-plan-decisiones\game" `
  --export-release "Windows Desktop" `
  "$env:TEMP\ors-export\win64\OrbitalRocketSimulator.exe"
`

Criterio de éxito, y nada más: **exit 0**; inventario de **6 clases** de archivo
en el directorio de salida; **SHA256 de cada archivo**; y arranque sin editor en
perfil limpio que complete arranque, navegación, misión básica, guardado
nuevo/recarga, cierre y logs (`C24.md:9`). El nombre literal de la carpeta de
plantillas y el texto del error por plantilla ausente **no se pueden medir aquí**:
la carpeta está vacía y este plan no ejecuta exportaciones
(`C24-EXPORTACION.md:372-386`).

---

## E. La validación de jugabilidad (`C23-H`)

**Alcance de este bloque.** `D-11` es **una sola decisión** con dos facetas
—alcance visual y validación humana— (`DECISIONES-PENDIENTES.md:198`), y
`validacion_humana` es la clave que `plan/TAREAS.json:326-328` asigna a `C23-H`,
**no una decisión nueva**: el dossier la cuenta dentro de `D-11`. Se presentan las
dos facetas por separado porque son dos actos distintos del propietario —aprobar
el alcance y participar o autorizar la excepción—, y se firman en la misma tabla.

| Campo | `D-11` (alcance visual) | `validacion_humana` (`C23-H`) |
|---|---|---|
| **Requisito exacto** | `C23.md:6` exige resoluciones reales objetivo y casos históricos de ventana C08; `D-11` decide cuáles. Medido: **5** resoluciones ofrecidas (`VideoModes.cs:26-34`) y **2** probadas en ventana (`C08-VENTANA-RESULTADO.md:66`) | `C23.md:8`: «Participante real, no agente simulando persona… Si no disponible, dejar parte humana BLOQUEADA o EXCEPCION_AUTORIZADA por propietario; nunca PASS ficticio». `plan/TAREAS.json:314-331` la declara obligatoria con rol `PROPIETARIO_HUMANO` |
| **Alternativas disponibles** | (a) calificar en **1280×720** y **1920×1080** y agregar filas de ventana para hub y tienda; deja fuera 1600×900, 2560×1440 y 3840×2160. (b) exigir las cinco: tres no tienen medición y para 3840 no hay pantalla donde verificarlas. (c) aplazar `C23-B`: bloquea el cierre | (a) prueba humana real con el propietario. (b) `EXCEPCION_AUTORIZADA` con deuda registrada y cierre condicionado. (c) `BLOQUEADA`: nunca PASS ficticio. La opción «un agente simula al jugador» **no es elegible**: `C23.md:8` la prohíbe |
| **Solución recomendada** | **(a)**, con `C23-H` real | **(a)**; si el propietario no puede participar, **(b)**, que deja el cierre global condicionado y la deuda escrita |
| **Justificación técnica** | Las dos resoluciones probadas son las únicas con evidencia de ventana, y la segunda tiene un defecto medido: a 1920×1080 en un escritorio de 1920×1080 la franja inferior queda detrás de la barra de tareas (`C08-VENTANA-RESULTADO.md:66`, `:94-95`). X15 (hub) y la tienda nunca se vieron con ojo humano y hoy sólo tienen veredicto de headless (`C23-VISUAL.md:172`, `:186-188`) | Sin humano no hay validación de jugabilidad: el PASS automático «no equivale a jugabilidad validada por personas» (`C23.md:14`). La excepción no produce PASS: `ACEPTACION.md:10` hace que `ciclos.C23.resultado=PASS` signifique **sólo** la puerta técnica y que el resultado humano viva en `c23_humana`; con excepción, el cierre global es **condicionado** |
| **Valores concretos propuestos** | Resoluciones calificantes: **1280×720** y **1920×1080**; filas de ventana nuevas para **hub** (X15) y **tienda `F7`**; se declaran fuera de alcance 1600×900, 2560×1440 y 3840×2160 con su motivo (`C23-VISUAL.md:180-182`). Idioma: el español como base y el inglés con los cuatro huecos conocidos como **defectos**, no como exclusiones (`C23-VISUAL.md:110-117`) | `c23_humana = { resultado, evidencias[], excepcion }` (`plantillas/MANIFIESTO_FINAL.json:69-73`). **Prueba real:** un participante (el propietario), una sesión, las diez pantallas del bloque C y un aterrizaje; se registran por tarea objetivo sin solución, tiempo, éxito, errores, ayuda, retrocesos, comprensión y observaciones (`plantillas/PRUEBA_HUMANA.md:1-9`). **Excepción:** `resultado = "EXCEPCION_AUTORIZADA"`, `excepcion` con ID único, alcance exacto `C23 humana`, SHA final, autorización verificable y fechas UTC terminadas en `Z` más `vigencia`, y `cierre_condicionado` global (`ACEPTACION.md:17`) |
| **Tareas que desbloquea** | `C23-B` y las filas X15, X17, X18-X20, X24-X27 | `C23-H`, `C23-R` y la forma del cierre global |

### E.1 Qué cubre cada vía

- **Prueba humana real:** cubre comprensión, tiempo, errores, ayuda y retrocesos
  sobre tareas reales; es la única que puede producir `c23_humana.resultado = PASS`.
- **Excepción explícita con deuda:** **no cubre nada medido**. Registra que la
  parte humana no se hizo, obliga a una autorización verificable con alcance
  `C23 humana` y deja el cierre **condicionado**. Su valor es que el hueco queda
  declarado y auditable, no que el hueco desaparezca.
- **Ninguna de las dos sustituye** la puerta automática y heurística: `6.6-2`
  (bloque A) las separa y `ACEPTACION.md:10` las separa otra vez en el manifiesto.
- **Lo que el manifiesto registra:** `ciclos.C23.resultado` (sólo técnica) y
  `c23_humana` (humana), por separado, más `validacion_grafica` con un registro
  por plataforma aprobada (`ACEPTACION.md:22`). Hoy
  `plataformas_aprobadas` está vacío (`MANIFIESTO_FINAL.json:121`), así que ese
  registro tampoco existe.

---

## F. Las decisiones que no caben en los cinco bloques (`D-1`…`D-8`, `D-13`, `D1`…`D8`, `R34`, `R35`, `R44`)

**Por qué existe este bloque.** El encargo fija cinco bloques; **19 de las 66
decisiones no caben en ninguno** (física, producto, alcance, persistencia y las
tres filas derivadas de `R34`/`R35`/`R44`). Dejarlas fuera dejaría la tabla de
aprobación incompleta. Se usa la misma forma de seis campos y no se renumeró
ningún ID. La tabla tiene **20 filas para 19 decisiones**: `D1` es la misma que
`D-1` y se incluye porque su redacción difiere (`DECISIONES-PENDIENTES.md:415-422`).

| ID | Requisito exacto | Alternativas y consecuencia | Recomendación | Justificación técnica | Valores concretos a escribir | Desbloquea |
|---|---|---|---|---|---|---|
| `D-1` / `R20` | Política de versiones de los **11** lectores: 7 por igualdad, 2 por rango, 1 heredado, 1 sin control (`PRE19-I:380-399`; `PRE19-P:36`) | (a) rango con piso inmóvil: ningún archivo deja de abrirse; exige lectura del formato viejo en 7 lectores. (b) igualdad: cada subida rompe; el `.bak` recupera pero sigue siendo rotura. (c) por archivo + tabla + 3 bordes: no cambia el contrato hoy y no impide B1/B2 | **(c) con la regla de `PRE19-I:395-399`**: piso inmóvil obligatorio en la próxima subida de cada archivo | B1 y B2 están reproducidos (`PRE19-P:177-182`); migrar hoy cuesta 7 lectores y arriesga las partidas que (a) quiere proteger. La regla hace que la asimetría sea transitoria, no permanente | Tabla de **11** filas: `SaveGame` 1..5 (`SaveGame.cs:511,517`), `FleetSave` 1..5 heredado, `VesselDesign` 1..2 (`:31,:37`), `SolarSystem`/`PartLibrary`/`KeyBindings`/`CareerState`/`CareerUpgrades`/`ChallengeProgress`/`TutorialProgress` = 1, `GameSettings` sin control. **3 bordes por lector con mensaje exacto** | `R20` (P0), `C21-A`, `C21-B`; después `R44` |
| `D1` (= `D-1`) | Doctrina de versión (`C21-MATRIZ:391-399`), que **no recomienda** | Mismas tres, con redacción distinta: aquí (c) deja la asimetría «para siempre» | **Se firma una sola vez, con la redacción de `D-1`** | Es el defecto §8.1 del dossier: firmar «(c)» sin decir cuál redacción firma otra cosa | — (cubierto por `D-1`) | `C21-A`, `C21-B` |
| `D-2` / `R32` | Qué parte de `game/` se prueba sin motor: 27 432 líneas no vacías, 13 177 de producción; 8 decisiones de persistencia y carrera sin prueba ejecutable (`PRE19-I:401-420`) | (a) `Ors.Game.Tests` con `Godot.NET.Sdk`: prueba las 8 y mete el SDK en cada corrida. (b) mover las decisiones puras a `Ors.Core`: prueba donde ya se prueba todo; **cambia API pública**. (c) sólo escena: deja `R34`/`R35` bloqueadas | **(b), por fases y sólo las 8 puras**: `LoadCareerProgress`, `LoadChallengeProgress`, `WorldForStart`, `LoadSolarSystem`, `TutorialsForStart`, `Hub.Reload`, `FlightIncome.Observe`, `SpawnState` | Es la única que desbloquea `R34` y `R35` sin arrastrar Godot a `dotnet test` (`PRE19-I:415-420`). La firma **autoriza el cambio de API** que `CONTRATO-HANDOFF.md:45-50` exige consultar | Las **8** decisiones movidas, una por unidad; `game/` queda como cableado; lo que depende del framebuffer o del árbol de nodos se queda en escena | `R32` (P0), `R34`, `R35`, persistencia de `C22` |
| `D-3` / `R09` | Fila de referencia en las 4 piezas con variantes (`landing_leg`, `heat_shield_2x1`, `fairing_2x2`, `strut_1x4`) (`PRE19-I:422-468`) | (a) fijar la variante que el catálogo ya usa. (b) la más liviana de la referencia: cambia 4 masas y con ellas el premio y la cuenta de vuelos. (c) sin fila, sólo rango: la guarda no distingue variante de error | **(a)** | Ningún cambio de masa: el premio es 198 créditos y el catálogo se cubre en 25 vuelos (`CareerTests.cs:189-191`, `:238-241`); toda masa mueve el premio (`CareerRules.cs:117-122`) | `landing_leg` **0,5 t** (`PartCatalog.cs:585`), `heat_shield_2x1` **0,5 t** (`:569`), `fairing_2x2` **0,1057 t** (`:476`), `strut_1x4` **1,6 t** (`:333`) | `R09` del todo y la guarda `T-N12` |
| `D-4` / `R18`,`R25` | El EVA esquiva el lector único: único bypass en `EvaRules.cs:483`; con `NoGravity` el tripulante sigue cayendo (`PRE19-I:470-485`) | (a) el EVA obedece `NoGravity`: una sola ley; hay que decidir qué pasa sin suelo. (b) inmune por diseño y documentado: la casilla sigue mintiendo. (c) no tocar: `R25` (P1) no se puede cerrar | **(a)** | Una sola ley y una sola prueba; el resto del motor ya pasa por el lector (`FlightSimulator.cs:408-419`) y el contacto con el suelo está declarado fuera por diseño (`:432-436`) | `EvaRules.cs:483` pasa a `ContactGravityMagnitudeAt`/lector único; con la casilla activa la gravedad del tripulante es **0** y sin suelo no acelera; prueba que combina EVA y `NoGravity` | `R18`, `R25` (P1), `C19` |
| `D-5` / `173` | Publicación, aplazada el 29/11/2026; las cinco preguntas quedaron congeladas (`PRE19-I:487-492`; `TODO.md:307`) | (a) mantener aplazada (vigente). (b) autorización expresa y reabrir. **No hay tercera** | **mantener aplazada** | No falta información: falta autorización (`173-ANALISIS.md:32-39`) | `unidad_173 = "APLAZADA"` con fecha 29/11/2026 en `cola` (`MANIFIESTO_FINAL.json:114-120`) | Evita que C24 la cuente como deuda nueva; bloquea `D-C24-3(b)` |
| `D-6` / `D-03` | El enfriamiento con aire diverge 2,5×: ORS suma una exponencial con `CoolingTau = 30` (`ThermalModel.cs:116`, `:422-424`; `PRE19-F:147-150`) | (a) alinear con la referencia: cambia el balance térmico en vuelo. (b) conservarla y declararla divergencia deliberada. (c) dejarlo: documento y código se contradicen | **(b)** | El **valor** `C-08a` no depende de esta decisión: `ThermalModel.Equilibrium` (`ThermalModel.cs:313-368`) no usa `CoolingTau`, que sólo entra en `Approach` (`:422`). Lo bloqueado es la **trayectoria** `C-08b` | Fila de-08b` (`C19-CAMPANAS.md:252-253`) |
| `D-7` / `D-04`,`D-09`,`D-10` | Tres reglas físicas sin fila: descuento de ascenso 2,5, restitución `e = 0`, contacto sin rebote (`PRE19-I:513-531`) | (a) escribir la fila con el comportamiento actual. (b) cambiar el código para igualar al original: toca calor y choque. (c) sin fila: C19 no puede presentar `e = 0` como equivalencia | **(a)** | El código ya lo hace (`ThermalModel.cs:333-348`; `VesselCollision.cs:130-139`; `FlightSimulator.cs:851-854`); la fila separa «contrato del producto» de «equivalencia» | Fila con: descuento `min(v_y·2,5, v·0,5)`; `e = 0`; velocidad anulada al aterrizar | `T-N07` y `6.2-4` |
| `D-8` | Objetivo de hardware y presupuesto de fotograma; `C20.md:6` prohíbe elegir 60 FPS sin aprobación (`PRE19-I:533-549`) | (a) este equipo como referencia y C20 como baseline etiquetado: **no hay PASS**. (b) aprobar hardware y FPS y construir el instrumento: única vía a PASS. (c) no ejecutar C20: bloquea C24 | **(b)**, con este equipo declarado como equipo objetivo | El costo de simulación medido deja el presupuesto casi intacto: `fisica=1,1 µs/paso` (`PRE19-M:195`) con paso máximo 0,05 s (`FlightSimulator.cs:82`) da **≈0,37 µs por fotograma a 60 FPS y 1×** (0,002 % de 16,67 ms) y **≈1,8 µs a 5×**. Eso no descarta 60 FPS, pero tampoco lo confirma: no hay captura de fotograma (`PRE19-M:114-116`), así que el número es producto, no medición | Equipo objetivo: **i7-1165G7, 4/8, 11,65 GB, Iris Xe, Windows 11 10.0.26200**, renderer `gl_compatibility`, **1280×720**, VSync y límite de FPS declarados. **FPS objetivo = 60 → presupuesto 16,67 ms** (alternativa 30 → 33,33 ms). **El número de FPS queda sin recomendación técnica**; el procedimiento sí se recomienda | `C20-B`, `C20-R`, `6.3-2` |
| `D-13` | Aprobar como **contrato de producto** los tres umbrales de atraque: `MaxDistance = 2.0` m, `MaxRelativeSpeed = 2.0` m/s, `MaxAngleError = 10°` (`DockingRules.cs:49-55`) | (a) firmar los tres literales: `C-13` congela seis puntos de borde y el número queda atado por prueba. (b) no firmarlos: sólo test relativo; `C-13` no cierra como tabla de bordes. **Alinear con la referencia no es una salida**: el valor de la referencia no existe | **Firmarlos como contrato ORS.** «Sin recomendación» sobre **el número** —es calibración, no ley física—; lo recomendado es firmar lo que ya se publica | Los tres valores están en código, con motivo (`PROCEDENCIA.md:133`), declarados divergencia y publicados al jugador (`MANUAL.md:246`, `:475`); los 16 `DockingTests` sólo acotan un rango (`:105`, `:120`, `:150`). Firmarlos agrega la tabla de bordes y no cambia el juego | `2,0 m` / `2,0 m/s` / `10°`; seis bordes: **1,99 / 2,01 m**, **1,99 / 2,01 m/s**, **9,9° / 10,1°** | `C-13` y la fila §2 de `C19-CAMPANAS.md` |
| `D2` | Alcance de la recuperación automática: hoy sólo `partida.json` recupera; 8 archivos degradan (`C21-MATRIZ:402-408`) | (a) sólo `partida.json`: carrera y desafíos se pierden aunque exista `.bak`. (b) los 9 con lector: 8 llamadores nuevos y aviso en editor y hub. (c) sólo los que no se pueden reconstruir | **(c)**: carrera, mejoras, desafíos, diseño y sistema | `ajustes.json` y `teclas.json` pueden volver a fábrica por decisión, no por olvido; `partida.json` ya recupera (4 lectores, `C21-MATRIZ:485`). (b) duplica avisos donde el estado no vale nada | Los **5** archivos que ganan lector de respaldo: `carrera.json`, `mejoras.json`, `desafios.json`, `diseno.json`, `sistema.json`; los otros **2** quedan en fábrica por contrato | `C21-B` y el canario de `C21-MATRIZ:369-382` |
| `D3` | Política de anuncio y reescritura tras recuperar (`C21-MATRIZ:410-416`) | (a) silenciosa: el jugador no sabe. (b) avisada sin reescribir (hoy): sabe, y el vivo sigue roto. (c) avisada y reescrita: decide qué se escribe y puede perder el rastro del daño | **(b)**, hoy, y **medida** con el canario | Recuperar no toca el disco (`PlayerFile.cs:111-115`): el vivo roto es la evidencia del incidente. Reescribir el valor recuperado deja el `.bak` como única copia sana y, si el guardado falla, borra el rastro | `aviso_re recuperacion = "avisar, no reescribir"`; el aviso se repite hasta que el jugador guarde | `C21-B`, canario `C1`-`C4` |
| `D4` | Retención de copias, incluido si `.danado` se conserva siempre (`C21-MATRIZ:418-426`) | (a) una generación (hoy). (b) N generaciones: más disco y poda inexistente. (c) diario/append-only: cambia el formato | **(a) una generación, con `.danado` conservado** | `.danado` se escribe con nombre fijo y `overwrite: true` (`PlayerFile.cs:301`), así que es **una** por archivo y no crece sin límite; la copia previa al incidente sobrevive un guardado y no dos (`PlayerFileQuarantineTests.cs:132-154`) | `generaciones = 1`; `danado = "conservar, 1 por archivo"` | `C21-MATRIZ:320,333-338` y la prueba de rotación |
| `D5` | Instancia única: no hay árbitro, el temporal tiene nombre fijo y `FileShare.None` no cubre la ventana entre cierre e intercambio (`C21-MATRIZ:428-434`) | (a) instancia única con mutex o archivo de bloqueo: hay que elegir qué hace el segundo proceso. (b) temporal único por proceso: no evita pisarse en el `.bak`. (c) concurrencia declarada «gana el último»: el incidente puede repetirse | **(a)**, y el segundo proceso **avisa y no arranca** | Es el único incidente con registro real y sin reproducción (`CONTRATO-HANDOFF.md:90-98`). Esperar no sirve: dos ventanas siguen compartiendo `user://`; negarse a arrancar elimina la causa | Mutex `Local\Ors.SaveData`; segundo proceso: aviso y salida con código distinto de 0 | `C21-B`, escenario de dos instancias |
| `D6` | Tope de tamaño de archivo: hoy no hay tope y todos los lectores cargan el archivo entero (`C21-MATRIZ:436-442`) | (a) tope duro y rechazo: hay que elegir N y el mensaje. (b) lectura acotada por stream: cambia la firma de los lectores. (c) sin tope: OOM proporcional, y el OOM no se recupera | **(a)**, con **8 MiB** por archivo | La máquina mide **1,64-2,14 GB libres** (`PRE19-M:26`) y un archivo de 2 GB se intenta leer igual (`C21-MATRIZ:154-155`); el tope protege el arranque con un número que ningún guardado legítimo alcanza | `max_bytes = 8 MiB` (8 388 608); mensaje: `El archivo supera el maximo de 8 MiB.` | `C21-B` (familia «gigante») |
| `D7` | `ajustes.json` sin campo `Version` y tolerante a miembros desconocidos (`C21-MATRIZ:444-450`) | (a) `Version` y rechazo: las preferencias vuelven a fábrica (pérdida visible y barata). (b) tolerante (hoy): el formato no evoluciona. (c) tolerante con aviso: ruido en cada arranque | **(a)** | Las preferencias ya caen a fábrica ante cualquier error (`GameSettingsStore.cs:46-49`): el rechazo no agrega una pérdida nueva, la vuelve determinista y probable | `Version = 1` en `ajustes.json`; rechazo de versión desconocida → `Default` + 1 línea de aviso | Cierra la tabla de `D1`; `R20` pasa a 11 lectores con control |
| `D8` | `piezas.json` tiene lector y escritor y **ningún** llamador de producción (`C21-MATRIZ:452-457`) | (a) retirarlo (y su fila de `R20`). (b) conservarlo como formato de intercambio. `T-N16` agrega «declararlo formato sin ruta viva» o «conectarlo»: **la unión real es {retirar, declarar, conectar}** | **Declararlo formato de intercambio sin ruta viva y conservarlo** | Tiene lector, escritor y pruebas (`PartLibraryTests.cs:242`); retirarlo borra código probado y conectar una ruta que nadie pide agrega superficie. Declararlo cierra `N-10` sin cambiar datos | `piezas_json = "formato de intercambio, sin ruta viva"`; `R20` se queda en **11** lectores | `N-10`/`T-N16`; conteo de `R20` |
| `R34` (P1) | El ancho de cada línea del HUD cabe en el lienzo lógico de 1280 px y hoy sólo se mide con la fuente real (`PRE19-I:969`; `pre19-matriz.csv:35`) | (a) aceptar la medición de escena como evidencia. (b) medir en núcleo: no alcanza, el ancho sale de `GetThemeFont`/`GetStringSize`. (c) `Ors.Game.Tests`: conserva la fuente y saca la medición de la escena. (d) política declarada sin medición por línea | **(a)** | `--hud-test` corre **con ventana** en la puerta (`verify.ps1:261`), es la única medición con la fuente real y ya publica el peor ancho: **915/1280**, tope **999**, margen **84** (`UI-433.md:100-101`); incluye el caso de nombre largo recortado con `...` (`SelfTest.Hud.cs:3200-3204`). En este árbol el comentario de `Hud.cs:668-669` también dice 915: la cifra vieja del dossier (826) ya no aplica | Cuota **0,78** → tope **999 px**; aceptado **≤ 999** con el caso de recorte; canvas **1280×720** (`project.godot:22-24`) | Cierra `R34` sin `R32`; `C23` |
| `R35` (P1) | El editor acepta lo que el núcleo rechaza: coloca sin consultar, guarda con `F5` y carga sin validar; sólo `Enter` llama a `Validate` (`PRE19-I:969`; `Editor.cs:2530-2560`) | (a) cerrar en la carga: `Restore` valida y lanza. (b) cerrar en el editor: `F5` y `Enter` exigen `Validate`; espera `R32`. (c) declarar la divergencia: colocar y guardar son borrador, validar es del lanzamiento | **(c)** | El único consumidor de `diseno.json` es el **editor** (`Editor.cs:2709`): lo cargado vuelve al editor para seguir editando, no al vuelo. `Restore` ya valida versión, piezas, celdas, colores e inercia (`VesselDesignStore.cs:86-183`), pero **no** la estructura; validar al cargar no protege ningún camino de vuelo y **rompe el borrador**. El contrato correcto es el que ya se cumple en el lanzamiento | Contrato escrito: «colocar y `F5` son borrador; `Enter` valida»; medición en escena con `--editor-test` (`EDITORTEST … valida=`); sin cambio de código de núcleo | Cierra `R35` sin `R32`; `C22` |
| `R44` (P1) | Qué campos son obligatorios por archivo y versión y qué hace el lector cuando falta uno: hoy la ausencia la resuelve el inicializador (`SaveGame.cs:227`, `:41-43`, `:71`, `:79-85`, `:309`) | (a) tabla con el comportamiento actual: un archivo que pierda `Resources` sigue abriendo con 0 de combustible. (b) rechazar la ausencia desde la versión en que nació: exige el piso de `D-1`. (c) dos niveles: obligatorio donde el default miente, fábrica declarada donde el default **es** fábrica | **(c)** | Las tres clases ya existen en el código: ausente legal con fábrica (`Integrity` 1, `Attached` true, `Difficulty` normal), ausente legal con default de código (`Resources` → 0) y ausente indetectable (`Version`). (c) cierra el agujero de `PRE19-E:81` con la menor rotura y sólo toma de `D-1` la columna de versión | Obligatorios: **`Resources`** (si falta y la versión lo declara, se rechaza) y **`Version`** (deja de valer `CurrentVersion` por defecto). Fábrica declarada: `Integrity = 1`, `Attached = true`, `Difficulty = Normal`, `TerrainSeed = 0` | `R44`; `C21-A`/`C21-B` |

**Nota de `D-2`.** La recomendación (b) **cambia API pública** que `game/` consume
y el contrato exige consulta (`CONTRATO-HANDOFF.md:45-50`). La firma de esta fila
**es** esa consulta; sin ella la unidad no puede empezar.

**Nota de `D-1`/`D1`.** El dossier detecta que la opción (c) no significa lo mismo
en las dos fuentes (`DECISIONES-PENDIENTES.md:415-422`). Se firma **una vez** y con
la redacción de `PRE19-I` —la que agrega la regla del piso inmóvil—, porque es la
única que convierte la asimetría en transitoria.

---

## G. Mediciones exploratorias — `EXPLORATORIA — NO CALIFICANTE`

Ninguna de estas corridas se ejecutó. Se listan para que nadie las confunda con
evidencia calificante.

| Medición propuesta | Por qué no califica | Qué la volvería calificante |
|---|---|---|
| `--perf-test --perfil` 5× en este equipo, antes de firmar `D-8` | Sin objetivo aprobado no hay contra qué comparar (`C20.md:6`): produce baseline etiquetado | `D-8` firmada + ventana limpia con `LoadPercentage` antes/después + N ≥ 3 según `C20-PROTOCOLO.md:281-288` |
| Repetir `--hud-test` para confirmar 915/1280 | Es una re-medición de una cifra ya publicada, sin campaña | Aprobación de `R34` como evidencia de cierre y corrida con ventana registrada en `analisis/ejecuciones/` |
| Un tramo de resistencia de cualquier duración | No hay bandera de resistencia en `verify.ps1` (0 coincidencias de `resisten`/`soak`) ni presupuesto aprobado | Instrumento repetidor + bloque B firmado + `duracion_real_s`/`duracion_simulada_s` del mismo `ejecucion_id` |
| Medir 1600×900, 2560×1440 y 3840×2160 | `D-11` las deja fuera de alcance y para 3840 no hay pantalla donde verificarlas (`C23-VISUAL.md:180-182`) | Que el propietario las incorpore a `alcance_visual` y aporte la pantalla |
| Exportar sin instalar plantillas | `--export-release` no puede producir nada con `export_templates` vacía (`PRE19-I:1197`) | Instalar `4.7.2.stable.mono` y crear el preset del bloque D; el error literal se captura en la primera corrida real |
| Cualquier veredicto humano simulado | `C23.md:8` lo prohíbe expresamente | Un participante real, o `EXCEPCION_AUTORIZADA` con deuda |

**Regla de etiqueta.** Una corrida exploratoria se publica con la carga declarada
y **no** puede sostener PASS ni FAIL (`C20-PROTOCOLO.md:303-310`). Si se repite en
ventana limpia con el presupuesto aprobado, deja de ser exploratoria y pasa a ser
la evidencia de la campaña.

---

## H. Tabla de aprobación en bloque

**40 firmas cubren las 66 decisiones y las 74 filas.** Los 39 criterios se firman
por grupo (una firma por grupo equivale a firmar sus criterios tal cual). Las filas
que el dossier repite bajo dos IDs se firman una sola vez: `R20` va con `D-1`,
`D-C24-1` con `D-9`, `173` con `D-5`, `641` con `D-12`, `R32` con `D-2` y
`R18`/`R25` con `D-4`. `D1` conserva fila propia porque su redacción difiere
(`DECISIONES-PENDIENTES.md:415-422`) y remite a `D-1`. `☐` es el casillero del
propietario.

| Decisión | Valor propuesto | Desbloquea | sí / no |
|---|---|---|---|
| **A-1** los 8 criterios de la puerta común (`6.1-1`…`6.1-8`) | firmar tal cual; `no_medidas = 0`, `suites_pendientes = 0`, 8 campos por corrida | `C19-R`…`C24-R` | ☐ |
| **A-2** los 5 de C19 (`6.2-1`…`6.2-5`) | firmar; tolerancias `5·T·dt·μ²/rp⁴`, `ΔT/T`, `1e-12` | `C19-B`, `C19-R` | ☐ |
| **A-3** los 5 de C20 (`6.3-1`…`6.3-5`) | firmar; 3 repeticiones (5 en la práctica), mediana y rango | `C20-B`, `C20-R` | ☐ |
| **A-4** los 5 de C21 (`6.4-1`…`6.4-5`) | firmar; canario, duración del bloque B, atomicidad ≠ durabilidad | `C21-B`, `C21-C`, `C21-R` | ☐ |
| **A-5** los 4 de C22 (`6.5-1`…`6.5-4`) | firmar; 15 misiones y 9 campos por caso | `C22-A`, `C22-B`, `C22-R` | ☐ |
| **A-6** los 6 de C23 (`6.6-1`…`6.6-5`) | firmar; `nave_px > 0`, `tapada=False`, `mapa_banda=True`, ≤ 0,20, 0 errores | `C23-B`, `C23-R` | ☐ |
| **A-7** los 6 de C24 (`6.7-1`…`6.7-6`) | firmar; inventario con SHA256, 13 deudas resueltas o aceptadas | `C24-A`, `C24-B`, `C24-C`, `C24-R` | ☐ |
| `6.3-2` (FPS) | `1000/60 = 16,67 ms` | `C20-B` | ☐ |
| `6.4-3` (duración) | 120/600/1 800 s reales; 600/3 000/9 000 s simulados | `C21-C` | ☐ |
| `6.6-1` (lista XAG) | adoptar `X1`…`X34` de `C23-VISUAL.md` | `C23-B` | ☐ |
| `6.6.1-1` (foco) | firmar y construir `T-N17`; 7 + 4 botones; `foco_ok=True` | `C23-B` | ☐ |
| **B** `presupuesto_resistencia` | (c): 120/600/1 800 s reales y 600/3 000/9 000 s simulados a 5× | `C21-C`, `C21-R` | ☐ |
| **C** `D-10` | **ya decidida:** 10 pantallas + 3 desafíos + 2 tutoriales + 13 negativos | `C22-B`, `C22-R`, 699 | ☐ |
| `D-9` / `D-C24-1` | Windows `x86_64`; preset `"Windows Desktop"`; plantillas `4.7.2.stable.mono` | `C24-A`, `T-N06` | ☐ |
| `D-C24-2` | sin firma | `C24-A`, `C24-B` | ☐ |
| `D-C24-3` | `OrbitalRocketSimulator.exe`; `config/version="0.1.0"` sin cambios | `C24-A` | ☐ |
| `D-C24-4` | sin icono; hueco cosmético declarado | manifiesto | ☐ |
| `D-12` / `641` | `gl_compatibility` (ya aplicado y verificado); `features` = `"GL Compatibility"` | C20, C23, C24 | ☐ |
| `D-11` | 1280×720 y 1920×1080; filas de ventana para hub y tienda; fuera 1600/2560/3840 | `C23-B` | ☐ |
| `C23-H` / `validacion_humana` | prueba real del propietario; alternativa `EXCEPCION_AUTORIZADA` con cierre condicionado | `C23-H`, `C23-R` | ☐ |
| `D-1` / `R20` | (c) con la regla del piso inmóvil; tabla de 11 lectores y 3 bordes | `R20`, `C21-A`, `C21-B` | ☐ |
| `D1` (= `D-1`) | se firma en `D-1`; redacción de `PRE19-I` | `C21-A`, `C21-B` | ☐ |
| `D-2` / `R32` | (b) por fases: las 8 decisiones puras a `Ors.Core`; autoriza cambio de API | `R32`, `R34`, `R35` | ☐ |
| `D-3` / `R09` | (a): 0,5 / 0,5 / 0,1057 / 1,6 t | `R09`, `T-N12` | ☐ |
| `D-4` / `R18`,`R25` | (a): el EVA obedece `NoGravity` | `R18`, `R25`, `C19` | ☐ |
| `D-5` / `173` | mantener APLAZADA (29/11/2026) | forma del cierre de C24 | ☐ |
| `D-6` / `D-03` | (b): divergencia deliberada, `CoolingTau = 30` | `C-08b` | ☐ |
| `D-7` / `D-04`,`D-09`,`D-10` | (a): fila con el comportamiento actual (`min(v_y·2,5, v·0,5)`, `e = 0`, velocidad anulada) | `T-N07`, `6.2-4` | ☐ |
| `D-8` | (b): este equipo como objetivo, 60 FPS → 16,67 ms | `C20-B`, `C20-R` | ☐ |
| `D-13` | firmar `2,0 m` / `2,0 m/s` / `10°` como contrato ORS | `C-13` | ☐ |
| `D2` | (c): 5 archivos ganan lector de respaldo; 2 quedan en fábrica | `C21-B` | ☐ |
| `D3` | (b): avisar y no reescribir | `C21-B` | ☐ |
| `D4` | (a): 1 generación; `.danado` conservado, 1 por archivo | `C21` (rotación) | ☐ |
| `D5` | (a): mutex `Local\Ors.SaveData`; el segundo proceso avisa y no arranca | `C21-B` | ☐ |
| `D6` | (a): tope 8 MiB con rechazo | `C21-B` | ☐ |
| `D7` | (a): `Version = 1` y rechazo de desconocidas | tabla de `D1`, `R20` | ☐ |
| `D8` | formato de intercambio sin ruta viva; `R20` = 11 lectores | `N-10`/`T-N16` | ☐ |
| `R34` | (a): escena como evidencia; tope 999 px, peor 915/1280 | `R34`, `C23` | ☐ |
| `R35` | (c): borrador en editor, validación en lanzamiento | `R35`, `C22` | ☐ |
| `R44` | (c): obligatorios `Resources` y `Version`; fábrica declarada el resto | `R44`, `C21` | ☐ |

---

## I. Lo que quedó «sin recomendación», y por qué

1. **El número de FPS de `D-8`.** No hay captura de fotograma ni contador de GPU
   en el repositorio (`PRE19-M:109-120`): cualquier número es preferencia de
   producto. Se recomienda el **procedimiento** (b) y se propone 60 FPS porque el
   costo de simulación medido lo deja intacto, no porque esté medido el render.
   Se vuelve recomendable cuando exista instrumento de fotograma y tres corridas
   limpias.
2. **Los tres números de atraque (`D-13`).** Son calibración propia, no ley
   física ni dato de la referencia. Se recomienda
   **firmarlos como contrato ORS** —es lo que ya corre y se publica—, pero el
   valor en sí no tiene una recomendación técnica: otra calibración sería igual
   de defendible si el propietario quisiera cambiarla, a costa de re-medir el
   atraque.
3. **El tope de 8 MiB de `D6`.** El valor es una propuesta derivada de la RAM
   libre medida (`PRE19-M:26`), no un número que ninguna fuente fije: cualquier N
   entre 1 y 64 MiB cumple la misma función. Se elige 8 MiB porque ningún
   guardado legítimo se acerca y porque el tope de las campañas de fuzz ya es
   1 MiB (`FuzzCorpus.cs:30`).
4. **La duración del bloque B.** Ninguna fuente la trae (`PRE19-I:947-948`); los
   seis números se derivan de dos topes medidos y del warp máximo, y son una
   propuesta, no una lectura.

Las cuatro son **valores** sin recomendación técnica dentro de decisiones cuya
opción sí se recomienda. **Ninguna de las 66 decisiones queda sin opción
recomendada**: lo que falta en esas cuatro es la derivación del número, no la
salida.

---

## J. Lo que la firma no arregla

Se enumera para que la aprobación en bloque no se lea como cierre:

- **`R36`:** 2 suites sin auditoría (`PlayerFileBackupTests`,
  `PlayerFileQuarantineTests`, `PRE19-I:971`) chocan con `6.1-4`; hay que
  auditarlas antes del cierre.
- **`N-03`:** la prueba de pantallas escribe archivos reales (`PRE19-I:280`,
  `:977`); mientras siga así, `6.4-2` **bloquea `C21-B`**.
- **`C21-C` no tiene instrumento:** `verify.ps1` no tiene bandera de resistencia.
- **`C20` no tiene instrumento de fotograma** y `C23` no tiene `FOCUSTEST`.
- **No hay preset ni plantillas de exportación:** `C24-A` sigue bloqueado por
  `T-N06` aunque la plataforma esté firmada.
- **`D-10` está decidida en el dossier y pendiente en el `TODO`:**
  `TODO.md:823` (699) todavía dice «Necesita que el propietario elija `D-10`»,
  mientras `DECISIONES-PENDIENTES.md:197` la registra DECIDIDA. El verificador
  lee el `TODO` real (`ACEPTACION.md:16`), así que la fila del `TODO` hay que
  actualizarla al aplicar esta firma. **No se edita desde aquí.**
- **N12 es un defecto abierto:** `F9` después de cobrar paga otra vez
  (`C22-GUION.md:192`); entra a `C24` como deuda, no como PASS.
- **`C19` no cierra por firmas:** `TODO.md:821` (697) deja el cierre de `C19-R`
  condicionado a revisión independiente.

---

## Key Learnings

- **Una de las 66 decisiones ya estaba aplicada y el dossier la daba por
  pendiente.** `D-12`/`641` no es una elección por hacer: `project.godot:17` ya
  dice `"GL Compatibility"`, el motor corre *OpenGL 3.3.0 … Iris Xe* y la puerta
  salió en verde con 1220 pruebas (`cambios/641-renderer-features.md:33-59`). Un
  plan de decisiones tiene que leer el árbol, no sólo el dossier, o pide firmar lo
  que ya se hizo.
- **La premisa «Iris Xe no soporta Vulkan» no está medida y no se puede usar.**
  Lo medido es otra cosa: el proyecto declara `gl_compatibility`, corre sobre
  OpenGL y todas las mediciones gráficas se hicieron ahí. Forward+ exige
  RenderingDevice (Vulkan/D3D12/Metal) según la documentación de Godot 4.7; eso
  alcanza para recomendar (a) y **no** autoriza a inventar una limitación de
  hardware.
- **Cuatro valores no tenían origen en ninguna fuente y no se pueden deducir; sí
  se pueden acotar.** `presupuesto_resistencia` se deriva de dos topes medidos
  (120 s por escena y warp 5×) y `D6` de la RAM libre; el FPS y los tres umbrales
  de atraque no tienen derivación posible. Distinguir «derivado» de «elegido» es
  lo que evita que la tabla de firma parezca toda del mismo origen.
