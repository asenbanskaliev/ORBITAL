# PRE19-E — Evidencias, deuda y automatización (ítem 620, paquete V3.2)

Inventario de solo lectura. Esta unidad **no modificó** código, pruebas, `tools/` ni
documentos existentes: el único archivo escrito es este. No se ejecutó Godot, no se abrió
ninguna escena y no se usó `git` (la vigencia se juzga por documentos y recuentos
estáticos, no por diff; donde el diff era la prueba, se dice).

- **Árbol**: `<repo>-worktrees\ors-pre19-e`. No se tocó `<repo>`.
- **Fecha**: 01/12/2026. Reloj del runtime al cerrar: `2026-12-01T20:24Z`.
- **Lecturas base**: `analisis/CONTRATO-HANDOFF.md`, `analisis/C18QUATER-VALIDACION.md`,
  `analisis/C00A-P1-DUENO.md`, `analisis/COLA-UNIDADES.md`, `TODO.md`.
- **Recuentos propios** (todos estáticos, con `Select-String`, sin compilar):
  `[Fact]` = 1110, `[InlineData]` = 64, suma 1174; `HasFlag("--...")` en `SelfTest.cs` = 25;
  banderas de `game/Scripts/*.cs` = 30 coincidencias / 29 únicas; `Id = "` en `PartCatalog.cs` = 30;
  `GD.Print($"HUDTEST` en `SelfTest.Hud.cs` = 59 líneas en 35 familias + el grupo `FALLIDO`;
  archivos `tests/Ors.Core.Tests/*Tests.cs` = 153.

---

## 1. Mapa de evidencias por ciclo C01-C18

El orden de los ciclos y su evidencia declarada están en `COLA-UNIDADES.md:244-257`
(C01-C12) y `:419-433` (C13-C18). Lo que sigue agrega lo que ese cuadro no dice: **qué SHA
queda auditado** y **si la evidencia envejeció**.

| ciclo | documento que lo sostiene | SHA / fecha declarados | vigencia | por qué |
|---|---|---|---|---|
| **C00-A** (previo) | `analisis/c00a/` (6 entregables),, `C00A-P1-DUENO.md` (599) | línea base `5baedec`; inventario en `5ad2f65`; `599` sin SHA | **vigente** el mapa de riesgos; **vencida** su línea base | sus `1080` casos son foto del 01/12 y su cobertura se midió sobre `129 / 129` (`C12-ACEPTACION.md:46`); el mapa de 44 riesgos es el que usan C13-C18 y sigue en `matriz-riesgos.csv` |
| **C01** |revio a C13-C18; el inventario de riesgos vivo es `analisis/c00a/` |
| **C02** | `ARQUITECTURA-431.md`, `ARQUITECTURA-C02.md`, `REVISION-455/466.md` | 30/11/2026, **sin SHA** | **envejecida como foto** | 455 y 466 corrigieron sus hallazgos y el guardado volvió a cambiar después (494, 502, 536) |
| **C03** | | 30/11/2026, sin SHA | envejecida en cifras | el veredicto («lo que queda son carencias de C04») no depende de las cifras |
| **C04** | `C04-CIERRE.md`,as filas fuera de alcance se midieron ese día; las 12 divergencias de piezas siguen sin decisión (R09) |
| **C05** | `AUDITORIA-CABLEADO-JUEGO.md`, `AUDITORIA-CABLEADO-JUEGO-2.md`, `ARQUITECTURA-431.md` | **sin SHA** | vigente en su alcance, no re-medida | el HUD y el renderer cambiaron en 612 después del barrido |
| **C06** | `E2E-FISICA-441.md`, `PRUEBAS-DIENTES-FISICA*.md`, `PRUEBAS-DIENTES-C16.md` | C16 declara hash agregado de `src/` (106 `.cs`, `PRUEBAS-DIENTES-C16.md:279-280`); el resto **sin SHA** | **vigente** | la evidencia es la suite (`Property*Tests` + E2E), que corre en cada `dotnet test` |
| **C07** | los 66 informes `PRUEBAS-DIENTES*.md` + `tools/cobertura-mutacion.ps1` | cada informe es foto de su fecha, **sin SHA** | **vigente como índice**, foto por informe | `EVIDENCIAS-VIGENTES.md:66-69` fija la regla: las cifras del informe no se tocan, se corrigen las citas que se usan para decidir |
| **C08** | `C08-VENTANA-RESULTADO.md`, `C08-VERIFICACION-VISUAL.md` | 01/12/2026, **sin SHA**; declara SHA-256 de `Ors.Game.dll` | **parcialmente vencida** | V8 y V13 se volvieron a correr (570, 574) y el HUD cambió en 612; el veredicto de ventana lo rehace `C18QUATER-VALIDACION.md:116-169` |
| **C09** | `TIEMPOS-TANDA.md` | 29/11/2026, unidad 334, **sin SHA** | **vencida** | `COLA-UNIDADES.md:116-119` ya marca como obsoleta la cifra `632` de su tabla; los tiempos son de otra tanda y de otra carga de máquina |
| **C10** | `PERSISTENCIA-434.md` | 30/11/2026, **sin SHA** | **parcialmente vencida** | después llegaron `SaveGame` v5 (536) y la escala persistida (494, 502) |
| **C11** | `REVISION-455/466/479/488/501/509/525/535/553.md`, `REVISION-C11.md` | **sólo 553 declara un rango** (`c8d1061..4193c36`); las otras ocho, sin SHA | **vigente como proceso, trazabilidad débil** | ocho pasadas no dicen sobre qué commit revisaron; `REVISION-525.md:1` se rotula C12 y `REVISION-535.md:1` C13, contra el cuadro de `COLA-UNIDADES.md` que las pone en C11 |
| **C12** | `C12-ACEPTACION.md` (520, re-medida en 577) | `master` `37c14ba`; worktree `5b92802` | **vencida en cifras** | dice **1080 casos, 129 suites, 27 escenas**; hoy son 1174/155/28. Los 20 criterios siguen en pie |
| **C13** | `C13-REVISION.md` | HEAD `0e687e3`, 01/12/2026 | **vigente en sustancia** | sus P0/P1 se corrigieron en 584-607 salvo R20 (B1/B2) y las decisiones; las citas no se revalidaron |
| **C14** | `analisis/cambios/c14-propiedades.md` | 01/12/2026, runner de la unidad = 1105 casos, **sin SHA** | foto | las 25 propiedades siguen en la suite; la cifra es de su momento |
| **C15** | `analisis/cambios/C15-fuzzing.md` | **sin SHA** | **superada** | su propio encabezado remite a C17: los siete defectos y los diez `Skip` están cerrados |
| **C16** | `PRUEBAS-DIENTES-C16.md` | hash agregado de `src/` antes y después | **vigente** | 30 filas con rojo literal; el índice `AUDITORIAS-POR-MUTACION.md` las cuenta |
| **C17** | `cambios/C17-fuzzing.md`, `PRUEBAS-DIENTES-155.md`, `PRUEBAS-DIENTES-GRAVEDAD.md`, ítems 584-607 | **sin SHA** de commit | **vigente** | es el estado actual del código (`155/155` suites auditadas) |
| **C18** | `C18-VALIDACION.md` (596), `C18BIS-VALIDACION.md` (602), `C18TER-VALIDACION.md` (610), `C18QUATER-VALIDACION.md` (614) | `dffb563`, `bf95411` por contenido medido en `0d1d65b`, `6d3e190`, `85d5ae0` | **vigente la cuarta** | el cierre de fase se cita sobre `b175fbb` (`COLA-UNIDADES.md:435`), **posterior** al SHA aceptado `85d5ae0`, y no tiene aceptación propia |

### Lo que el mapa deja a la vista

1. **Sólo la segunda fase fija SHA.** C13-C18 nombran commit; C01-C12 nombran fecha, worktree
   o nada. La aceptación más reciente es la única evidencia que se puede reproducir sin
   adivinar el árbol.
2. **Las cifras de cierre de C01-C12 están todas vencidas** y no por un error de redacción:
   cada unidad posterior cambió el total. `COLA-UNIDADES.md` se contradice a sí mismo entre
   `:253` («26 escenas») y `:436` («28 escenas»), y entre `:116-119` (`632` obsoleto) y `:435`
   (`1174`).
3. **`EVIDENCIAS-VIGENTES.md` es la única medición de vigencia que existe** (ítem 519) y es
   de cuando había `1032` casos: hoy también está vencida, y por diseño (es una foto).

---

## 2. Deuda completa, una fila por ID

Tipo: **defecto** (comportamiento observado incorrecto), **cobertura** (regla sin prueba),
**decisión** (exige elegir producto) o **bloqueo** (depende de otra fila).
Las once filas `R*` figuran como `estado = abierto` en `analisis/c00a/matriz-riesgos.csv`;
`615` está abierta en `TODO.md:743` y `173` en `TODO.md:307`.

| ID | tipo | fuente | impacto | estado | qué la cierra |
|---|---|---|---|---|---|
| **R09** | decisión | `matriz-riesgos.csv` (fila R09); `C00A-P1-DUENO.md:49`;y ninguna guarda lo detecta: el balance puede cambiar sin que la suite lo vea | sin decidir | decidir si se alinea o se aceptan las 12; después **T-C14-07** escribe la guarda |
| **R16** | cobertura | `matriz-riesgos.csv` (R16); `C18QUATER-VALIDACION.md:272`; `C18TER-VALIDACION.md:216` | un salto de rieles puede cruzar la esfera de influencia a la velocidad máxima sin calcular una sola fuerza; `RailsSafetyTests` (6 casos) cubre salto contra atmósfera, terreno y altura de descenso, **no** ese cruce | mitad hecha, sin tarea nueva | extender **T-C14-12** con el cruce de esfera a warp máximo y su oráculo |
| **R18** | decisión | `matriz-riesgos.csv` (R18, **P2**, no P1); `cambios/593-c17-c.md:317`; `C13-REVISION.md:47` | `EvaRules.cs:483` y `FlightSimulator.cs:1038` esquivan el lector de gravedad: con `NoGravity` el tripulante sigue cayendo. Un tercer lector (`Hud.Telemetry.cs:347`, hallazgo A2 **P1** de C13) deja la línea de ruedas mintiendo | sin decidir | decidir si el EVA obedece `NoGravity`; después **T-C13-02** y el tercer lector |
| **R20** | decisión | `matriz-riesgos.csv` (R20, **P0**); `C13-REVISION.md:61-98` | **once lectores** de versión sin política común. C13 midió dos consecuencias concretas: **B1 (P0)** subir `CareerState.CurrentVersion` pierde fondos y desbloqueos de toda carrera v1; **B2 (P1)** una versión de `sistema.json` puede dejar `partida.json` ilegible | sin aplicar (opciones A/B) | decidir la política por archivo; después **T-C13-03**, que además destraba **R44** |
| **R21** | cobertura | `matriz-riesgos.csv` (R21); `C18QUATER-VALIDACION.md:274` | `FleetSaveTests` guarda y relee **dos** naves: la flota grande y el orden no se miden; una nave puede volver en el cuerpo equivocado | mitad hecha, sin tarea nueva | **T-C14-14**: round-trip de flota grande con orden verificado |
| **R25** | decisión | `matriz-riesgos.csv` (R25); `cambios/593-c17-c.md:317`; `C18QUATER-VALIDACION.md:276` | la gravedad del EVA no pasa por el lector único y no hay prueba que lo combine con el sandbox: un EVA puede atravesar el suelo o gastar combustible de la nave | sin decidir, y depende de R18 | decidir R18 primero; **T-C13-04** cierra las dos |
| **R32** | decisión | `matriz-riesgos.csv` (R32, **P0**); `C13-REVISION.md:39-57` | **14 732 líneas de producción** de `game/` sin una sola prueba que corra en `dotnet test` (`C13-REVISION.md:50`); no existe proyecto de pruebas para `Ors.Game` | sin decidir | decidir qué parte se mueve a `Ors.Core` con prueba; **T-C13-05**, que destraba **R34** y **R35** |
| **R34** | bloqueo | `matriz-riesgos.csv` (R34); `C00A-P1-DUENO.md:55` | el ancho de cada línea del HUD sólo se mide con Godot: una línea que exceda el tope se corta en pantalla y el núcleo no lo ve | bloqueada por R32 | **T-C13-07**, después de R32 |
| **R35** | bloqueo | `matriz-riesgos.csv` (R35); `C00A-P1-DUENO.md:56` | el estado del editor no tiene prueba de núcleo: el editor puede aceptar un diseño que `PartStructure` rechaza | bloqueada por R32 | **T-C13-08**, después de R32 |
| **R36** | cobertura | `matriz-riesgos.csv` (R36); `C18QUATER-VALIDACION.md:282`; `cobertura-mutacion.ps1:33-42` | el script informa `704` pruebas sin mutante propio pero **no enumera cuáles**; publica `13` filas no resueltas y `36` sin prueba concreta y no las nombra | mitad hecha, sin tarea nueva | **T-C16-03**: enumerar por suite las pruebas sin fila |
| **R44** | bloqueo | `matriz-riesgos.csv` (R44); `C00A-P1-DUENO.md:58` | no hay tabla de campos obligatorios por archivo y versión: un campo ausente se aplica de fábrica y deja la nave sin combustible o sin control | bloqueada por R20 | **T-C14-20**, después de R20 |
| **615** | defecto (P3) | `TODO.md:743`; `C18QUATER-VALIDACION.md:320-343` | `franja_pixeles` se salta a sí misma en `--headless` (`SelfTest.Hud.cs:3459`, `:3492`): publica `nave_px=0 … tapada=False` **sin medir**, y la puerta lo cuenta verde. La mitad de geometría sí muerde | abierta | medir el criterio de píxeles dentro de la puerta **o** declararlo fuera de ella; la aserción `shipPixels > 0` tampoco detecta ocultación parcial |
| **173** | decisión (aplazada) | `TODO.md:307`; `analisis/173-ANALISIS.md:19-30` | publicación: `LICENSE` ausente, correo personal en `PROGRESO.md:9` y cinco decisiones de `PUBLICAR.md:105-110` que nadie tomó. **No es un defecto de producto** | aplazada por el propietario (29/11/2026); 0 de 5 decisiones | reabrirla el propietario y resolver las cinco; la parte mecánica ya está hecha (`173-ANALISIS.md:52-65`) |

### Lo que la tabla deja a la vista

- **Ninguna de las trece es un defecto confirmado y abierto** salvo `615`, que es P3 y de
  alcance acotado. El reparto exacto: **seis decisiones** (R09, R18, R20, R25, R32 y 173),
  **tres bloqueos** (R34, R35, R44), **tres coberturas** con la mitad hecha (R16, R21, R36) y
  **un defecto** (615). Es el mismo reparto que `C18QUATER-VALIDACION.md:420-429` declara.
- **La deuda se encadena en un solo cuello**: R20 (versión) destraba R44; R32 (pruebas de la
  capa de juego) destraba R34 y R35; R18 destraba R25. Tres decisiones abren cinco filas.
- **R18 figura como P2 en la matriz** aunque el encargo la agrupe con las P1. El hallazgo A2
  de C13 —el tercer lector de gravedad en el HUD— **sí es P1** y no tiene fila propia.

---

## 3. Las cifras y su fuente única

Ninguna cifra se escribe a mano sin comando al lado: `ESTADO.md:3-5` lo declara y
`tools/cerrar.ps1` existe para eso. La tabla dice **quién produce hoy cada cifra**, **quién
la copia** y **si la regeneración la cubre**.

| cifra | valor vivo | fuente única | documentos que la copian | ¿la regenera `cerrar.ps1`? |
|---|---|---|---|---|
| **Casos** | **1174** | `dotnet test --list-tests` (`PRUEBAS.md:23`); `cerrar.ps1` imprime `casos=` (`:194`, `:384`) | `ESTADO.md:37`, `PRUEBAS.md:23,30`, `PLAN.md:50-56`, `ARQUITECTURA.md:299`, `analisis/AUDITORIAS-POR-MUTACION.md:115` | **sí**: reescribe las formas de total en los once documentos de `cerrar.ps1:225-237`, con vigilante propio (`:319-341`) |
| **Suites** | **155** | el mismo runner, agrupado por el cuarto segmento del nombre | `ESTADO.md:38`, `PRUEBAS.md:23`, `PLAN.md:50`, `ARQUITECTURA.md:299` | sí, misma pasada (`cerrar.ps1:267-278`) |
| **Pruebas auditadas** | **470 de 1174 (40,0 %)** | `pwsh tools/cobertura-mutacion.ps1` (`C18QUATER-VALIDACION.md:44-50`); el índice en `AUDITORIAS-POR-MUTACION.md:108-160` | `ESTADO.md:44,86-102`; `analisis/AUDITORIAS-POR-MUTACION.md:119`; `PRUEBAS.md:655-663` copia sólo `155 / 155` y `0` | **en parte**: `cerrar.ps1:294-310` reescribe la fila de `ESTADO.md` y el párrafo entre marcadores; el resto va a mano |
| **Filas de auditoría y huecos** | **797 filas, 0 huecos abiertos, 13 no resueltas, 36 sin prueba concreta** | el mismo script | `ESTADO.md:92-102`, `C18QUATER-VALIDACION.md:46-50`, `C18TER-VALIDACION.md:216-219` | sí para el índice (`-Actualizar`, `cobertura-mutacion.ps1:44-51`); no para las citas |
| **Escenas** | **28** | `pwsh tools/verify.ps1 -ListarEscenas` (lista única en `verify.ps1:197-245`: 21 + 1 + 6) | `ESTADO.md:43`, `README.md:63-68,134`, `ARQUITECTURA.md:301`, `PLAN.md`, `C12-ACEPTACION.md` (dice 27), `COLA-UNIDADES.md:253` (dice 26) | **no la reescribe**: `cerrar.ps1:25-33` la lee para `escenas=`; `verify.ps1:1176-1188` **compara** la de `README.md` y pone en rojo si no coincide |
| **Familias de `--hud-test`** | **35 familias, 58 líneas de familia, 59 impresiones** | `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'` (`PRUEBAS.md:567-571`) | `ESTADO.md:56` («treinta y cinco»), `PRUEBAS.md:564-579` y su tabla de 35 filas | **no**: no hay script que cuente familias; se mide a mano (hoy: 35 + `FALLIDO`, 59 líneas, comprobado en esta unidad) |
| **Banderas de autotest** | **29 únicas / 30 coincidencias** | `Select-String... '"--[a-z0-9-]+"' -AllMatches` | `ESTADO.md:41`, `README.md:64-68`, `ARQUITECTURA.md:301` | **no** |
| **Piezas del catálogo** | **30** | `Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'` | `ESTADO.md:42` | **no** |

### La cifra `707` no existe

El encargo la nombra como cifra viva de casos. Búsqueda sobre todo el árbol (`*.md`, `707`):
**cero coincidencias pertinentes** — las únicas apariciones son números de línea
(`Main.cs:707`, `SaveGame.cs:692-707`, `SettingsPanel.cs:707`). La cifra de casos viva es
**1174**, sostenida por cuatro documentos y por un recuento estático independiente:
`1110 [Fact] + 64 [InlineData] = 1174`. **No hay fuente para `707`**; tomarla como cifra
viva sería exactamente el error que R38 describe.

### Dónde sigue habiendo copia a mano (riesgo R38)

`cerrar.ps1` cubre once documentos (`:227-237`): `PRUEBAS.md`, `ESTADO.md`, `README.md`,
`PLAN.md`, `ARQUITECTURA.md`,
`analisis/PROCEDENCIA.md`. Su propio encabezado dice «ocho documentos» (`:11`): la lista
creció y el comentario no.

Quedan **fuera** de la regeneración y por lo tanto a mano:

1. **`analisis/C12-ACEPTACION.md`**: `1080` casos, `129` suites, `27` escenas.
2. **`PROGRESO.md:1499-1503`**: `1063` casos, `127` suites, `27` escenas.
3. **`analisis/COLA-UNIDADES.md`**: `632` (marcado obsoleto en el propio texto, `:116-119`) y
   `26 escenas` (`:253`), contra `28` en `:436` del mismo archivo.
4. **`analisis/EVIDENCIAS-VIGENTES.md`**: foto de `1032` casos y `363` auditadas.
5. **`README.md`**: su cifra de escenas se **compara** pero no se reescribe; su desglose
   «veintiséis salen de los `HasFlag` de `SelfTest.cs` … más `--menu-test`, `--editor-test` y
   `--hub-test`» (`:64-68`) **no cierra**: son 25 (medido) y `25 + 3 = 28`; escrito como 26
   más tres daría 29.
6. **La tabla por suite de `PRUEBAS.md`**: `cerrar.ps1:343-356` la compara y avisa
   «las filas se corrigen a mano».
7. **Familias de `--hud-test`, banderas únicas y piezas del catálogo**: sin script, sólo
   `Select-String` manual. Son justo las tres cifras que `EVIDENCIAS-VIGENTES.md:78` señala
   como las que más envejecen.
8. **`ESTADO.md:110`** dice `TODO.md` «(676)» y el archivo tiene 748 líneas.

---

## 4. Automatización real

### 4.1 El supervisor

| dato | valor | fuente |
|---|---|---|
| identificador | `aut_23178bef3001BabKtXJMejhDdp` | `COLA-UNIDADES.md:400` |
| nombre | `ORS - supervisor unico (5 min)` | `COLA-UNIDADES.md:364` |
| frecuencia | **`5 min` en el nombre y en la tabla de plazas** (`:364`); **«cada 6 minutos»** en la regla de activación (`:205-207`) | contradicción no resuelta en el propio documento |
| estado declarado | **pausado** desde el 01/12/2026 13:55, por su propia regla al cerrar C01-C12 | `COLA-UNIDADES.md:397-401,449-450` |
| última pasada declarada | 01/12/2026 **14:52**, «activos 2/5, plazas libres 3 bloqueadas por la puerta del inventario» | `COLA-UNIDADES.md:376-378` |
| qué lee | el estado real por artefacto en disco: `git -C <worktree> status --porcelain` y la marca de tiempo del último archivo; `git worktree list` y `TODO.md` abierto; informes de los ciclos | `COLA-UNIDADES.md:210-211,382-385` |
| qué **no** hace | no decide producto (R09, R20, R32, R18/R25, 173); no ejecuta la verificación ni las escenas por sí mismo; no repara una fila de deuda que exija decisión | `COLA-UNIDADES.md:225-232,441-450` |

**Estado real, medido fuera del documento**: `automation.list` del runtime, a las
`2026-12-01T20:24Z`, devuelve `automations: []` — **no hay ninguna automatización
registrada** para el proyecto de esta sesión. Eso deja tres lecturas, y no se puede elegir
entre ellas desde el repositorio:

1. el supervisor se borró después de pausarlo;
2. la lista está acotada al proyecto de **este** worktree (`ors-pre19-e`) y el supervisor vive
   en el proyecto de `<repo>`;
3. el documento describe un estado que ya no existe.

Lo único verificable es que **el repositorio no guarda ni el identificador ni el estado en
ningún artefacto consultable**: `aut_` aparece una sola vez en todo el árbol, en
`COLA-UNIDADES.md:400`. Un supervisor cuyo estado sólo vive en la prosa de un documento no
es auditable.

Además, el registro se contradice: la pausa es a las **13:55** y la última pasada a las
**14:52**, casi una hora después. O la pausa se aplicó más tarde, o la tabla de plazas no se
volvió a escribir.

### 4.2 Las tres piezas que sí corren

| pieza | qué automatiza | qué **no** |
|---|---|---|
| **`tools/verify.ps1`** (la puerta) | build, suite y las **28** verificaciones de escena con 120 s por escena; tres códigos de salida (0 verde, 1 fallo del código, 2 fallo del arnés) con `-AutopruebaCodigos`; rojo por `ERROR:`/`USER ERROR:`/`SCRIPT ERROR:` y por fugas `were leaked` aunque el código sea 0; cruce de secciones `MIXEDTEST` contra `PRUEBAS.md` y de la cifra de escenas contra `README.md` | no persiste la salida de la suite (`verify.ps1:824-825` la guarda sólo en memoria con `Tee-Object -Variable`); no corre la verificación de ventana (todo va en `--headless`); no audita por mutación; no decide por calidad de la prueba, sólo por rojo |
| **`tools/cerrar.ps1`** | build + suite + conteo por suite + reescritura de las cifras de once documentos + índice de auditorías + escenas, e imprime `casos= suites= escenas=` | no reescribe la tabla por suite (avisa y deja a mano); no toca `C12-ACEPTACION.md`, `PROGRESO.md`, `COLA-UNIDADES.md`, `EVIDENCIAS-VIGENTES.md`; no corrige los recuentos de familias, banderas ni piezas |
| **`tools/cobertura-mutacion.ps1`** | cruza los 66 informes `PRUEBAS-DIENTES*.md` contra `--list-tests`; clasifica cada fila (`muerde` / `diente corto` / `no muerde` / `sin clasificar`); separa huecos abiertos de cerrados; `-Actualizar` reescribe tres bloques del índice | **no ejecuta una sola mutación**: los rojos son transcripciones; no enumera qué pruebas quedan sin fila (R36) |

### 4.3 Lo que no está automatizado

1. **La mordida de las mutaciones.** 797 filas se leen, no se reproducen. Reproducirlas exige
   mutar `src/`, recompilar y restaurar 797 veces.
2. **La verificación de ventana.** La puerta corre en `--headless`. La familia de píxeles se
   salta a sí misma ahí (ítem 615), así que «verde de puerta» y «verde de ventana» no son la
   misma prueba (`C18QUATER-VALIDACION.md:320-343`, `:464-465`).
3. **La vigencia de las evidencias.** Nadie compara el SHA que declara un informe contra el
   árbol; `EVIDENCIAS-VIGENTES.md` fue una unidad manual (519) y ya está vencida.
4. **Los recuentos de familias, banderas y piezas.** Sólo `Select-String` a mano.
5. **La tabla por suite** de `PRUEBAS.md`.
6. **La captura de un fallo intermitente** (§5).
7. **La publicación** (173) y las cuatro decisiones de producto (R09, R20, R32, R18/R25).
8. **El propio supervisor**: verificado que no hay automatización registrada en este runtime;
   su frecuencia está escrita de dos formas y su estado sólo vive en prosa.

---

## 5. El fallo intermitente que el 599 reportó sin log

**No reproducido y sin registro.** Lo que se buscó y lo que se encontró:

- `analisis/C00A-P1-DUENO.md` —el artefacto del 599— **no menciona ningún fallo
  intermitente**: sus secciones son cifras medidas, la lectura de cada decisión, las once
  filas y «fuera de esta tabla». Sus cifras (`1148` casos, `149` suites, `449` auditadas)
  coinciden con la corrida del `596` (`C18-VALIDACION.md:31`, `:34`); después el runner subió
  a `1152` en el `602` (`C18BIS-VALIDACION.md:50`) y a `1174` en el `610` y el `614`, con
  `0` errores y `0` omitidas en las cuatro.
- Búsqueda en todo el árbol de `intermitente`, `no reproducid*`, `sin log`, `a veces`,
  `ocasional`, `flaky`, `esporádic*`, `reintent*`, `falló una vez`, `rojo aislado`: **una sola
  coincidencia relevante**, y es lo contrario de un fallo: el comentario de
  `tests/Ors.Core.Tests/FlightPropertyTests.cs:167-172` explica que **no** se afirma un
  umbral de tiempo justamente para no crear una prueba intermitente.
- No hay archivo de log en el árbol ni rastro de una corrida roja aislada en `analisis/`.

**Impacto.** Un fallo intermitente sin registro no se puede distinguir de una regresión que
aparece una vez y se pierde. Si existió, pudo ser: (a) ruido de la máquina —las campañas
comparten CPU y `FuzzKeyBindingsTests` midió 3,97 s de reloj para 2 s de prueba
(`C18QUATER-VALIDACION.md:233-234`)—; (b) una prueba sensible al orden o al paralelismo —la
suite corre las clases en paralelo (`FlightPropertyTests.cs:170-171`)—; o (c) un defecto real
de una sola semilla. Sin la línea de salida no se puede saber cuál.

**Qué haría falta para capturarlo.** Hoy la puerta imprime la salida de `dotnet test` y no la
guarda (`verify.ps1:824-825`, `Tee-Object -Variable salidaTest`); las escenas sí dejan
archivos temporales (`verify.ps1:411-412`). Para que un fallo intermitente deje evidencia
hace falta, en este orden:

1. **Persistir la salida de la suite** en un archivo por corrida (o al menos cuando el código
   de salida no sea 0), con fecha, total y nombre de la prueba que falló.
2. **Registrar la carga de la máquina y la duración** de la corrida: es lo que separa el ruido
   del defecto.
3. **Repetir la corrida completa un mínimo de veces** (la campaña de 500 casos ya se hizo en
   596/602/610/614) y anotar semilla cuando la prueba la use.
4. **Declararlo en `TODO.md` con su línea**, para que la próxima aceptación lo pueda cerrar o
   descartar en vez de heredarlo.

Sin los puntos 1 y 4, cualquier fallo intermitente futuro vuelve a perderse igual.

---

## Key Learnings

- **La evidencia sin SHA no se puede revalidar.** C13-C18 fijan commit y se reproducen; C01-C12
  fijan fecha o worktree, y sus cifras ya estaban vencidas cuando se cerró la fase siguiente.
- **La automatización cubre las cifras de totales y ninguna de las de forma.** `cerrar.ps1`
  reescribe `casos`, `suites` y el párrafo de auditorías; familias, banderas, piezas y la tabla
  por suite siguen a mano, y son las que envejecen primero.
- **Una cifra sin comando es una hipótesis.** `707` no existe en el árbol; el desglose del
  `README` no suma; el supervisor tiene dos frecuencias y una sola mención de su identificador.
