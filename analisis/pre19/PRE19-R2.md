# PRE19-R2 — Segunda revisión independiente del inventario (ítem 642)

Revisor independiente: no escribió los cinco inventarios, ni `PRE19-I`, ni la
matriz, ni las correcciones del 635. Árbol
`<repo>-worktrees\ors-pre19-r2`, rama `feat/pre19-r2`, HEAD `5456f04`, árbol
limpio. Superficie escrita: este archivo. No se corrigió el inventario, no se
tocó código, pruebas, `TODO.md`, `tools/` ni otro informe; no se ejecutó ninguna
escena Godot y no se usó `git` para escribir. Se corrieron `dotnet test` y
`tools/cobertura-mutacion.ps1` sin `-Actualizar` (solo imprime) y
`Godot --version`.

---

## 1. Veredicto

**CON RESERVAS.** Las cuatro correcciones del 635 son ciertas y **toda cifra que
este revisor pudo re-medir coincide**: `c2d2de0`, las 53 commits, 27 432 / 13 177
líneas no vacías, las citas `verify.ps1:141`, `:233-281`, `:286`, y 157 suites con
155 auditadas. El área `Git` cubre los siete datos que pide `INVENTARIO.md:6` y el
área `Motor` responde lo que exigen `C20.md:6` y `C24.md:6`. `D-3` ya es una
decisión con opciones y `T-N17` es una tarea real.

La puerta **no se aprueba como PASS** porque quedan tres campos de puerta que el
paquete nombra de forma expresa y que el 635 no cerró:

1. El SHA declarado como destino (`c2d2de0`) no es el del candidato
   (`5456f04`); `ACEPTACION.md:15` («justificar reutilización si el candidato
   cambió») queda sin declaración para el árbol real. La diferencia es **solo
   documental**, así que no invalida ninguna medición.
2. `ACEPTACION.md:15` exige «SHA de C18» y el consolidado no lo declara; el dato
   está en `PRE19-E.md:46`, junto con una discrepancia medida (`85d5ae0` aceptado
   contra `b175fbb` de cierre) que no tiene fila ni tarea.
3. `INVENTARIO.md:21` y `C19.md:15` exigen, por criterio congelado, «autor y
   aprobación»; `PRE19-I.md:495-619` sigue sin ninguno de los dos. Es la objeción
   §8.1 de PRE19-R que el 635 no retomó.

Ninguna tarea de C19-C24 se reserva con este veredicto. Lo único que puede correr
son las cuatro preparaciones `636`-`639`, ya abiertas como `NO CALIFICANTE`
(`COLA-UNIDADES.md:484-492,507-511`).

Lo demás son defectos de forma, todos de una línea y todos listados en §8 con su
gravedad: la cuenta «58 = 55» no se reproduce (son 54), una fila de `T-N17` cita
mal su propio comando, y dos ítems de `TODO.md` que el 635 cerró siguen abiertos.

---

## 2. Comprobaciones

Cada fila dice qué se midió, la cifra observada y el comando. Todas se corrieron
en `<repo>-worktrees\ors-pre19-r2`, en primer plano.

| # | comprobación | medido | comando |
|---|---|---|---|
| 1 | HEAD y estado del árbol revisado | `5456f0457bdf…`, rama `feat/pre19-r2`, `git status --short` sin líneas | `git rev-parse HEAD`; `git status --short` |
| 2 | `c2d2de0` existe, es ancestro y son 53 commits | `53`; `merge-base --is-ancestor` → 0; `c2d2de0..HEAD` → `6` | `git rev-list --count 81a5e9c..c2d2de0` |
| 3 | qué cambió después de `c2d2de0` | `TODO.md` (+6) y 3 archivos de `analisis/`; **0** líneas en `src/`, `game/`, `tests/`, `tools/` | `git diff --stat c2d2de0..HEAD --. ':(exclude)analisis'` |
| 4 | `game/Scripts` | 37 archivos, 31 618 líneas, **27 432** no vacías; producción (22 archivos) **13 177**; `SelfTest.*` (15) 14 255 | `Get-ChildItem game\Scripts -Recurse -Filter *.cs` + líneas no vacías |
| 5 | tope por escena | `verify.ps1:141` → `$limiteSegundos = 120` | lectura de `tools/verify.ps1` |
| 6 | lista de escenas | `:233` `$autotests` (21), `:264` `$perfiles` (1), `:272` `$escenasExplicitas` (6), `:281` `$banderasEscena`; `:286` `if ($ListarEscenas)` | ídem |
| 7 | citas del registro por corrida | `:402-410` `Get-ShaDeCorrida` (`rev-parse HEAD` en `:408`); `:506-520` abre carpeta y escribe manifiesto; `:734` la invoca antes del build; `:1307-1324` comprueba `sha:` y `paso:` | ídem |
| 8 | suites y auditoría | **157**; con auditoría **155**; sin auditoría **2** (`PlayerFileBackupTests` 8 casos, `PlayerFileQuarantineTests` 5); 470/1187 (39,6 %); 797 filas 756/8/23/10; 0 huecos abiertos; 13 no resueltas; 36 sin prueba | `pwsh tools/cobertura-mutacion.ps1` |
| 9 | casos de la suite | `Superado: 1187, Omitido: 0, Total: 1187` | `dotnet test <repo>-worktrees\ors-pre19-r2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj` |
| 10 | versión del motor | `4.7.2.stable.mono.official.ed1daf0bf` | `Godot_v4.7.2-stable_mono_win64_console.exe --version` |
| 11 | renderer contra `features` | `project.godot:32` `gl_compatibility`; `:17` `PackedStringArray("4.7","C#","Forward Plus")`: se contradicen | lectura de `game/project.godot` |
| 12 | preset y plantillas | `export_presets.cfg`: **0**; `%APPDATA%\Godot\export_templates`: existe con **0** elementos; **4** `.tscn` | `Get-ChildItem -Recurse` |
| 13 | área `Git`: siete datos | raíz, SHA, rama, estado, worktrees, submódulos (no hay `.gitmodules`), LFS (no hay `.gitattributes`); **worktrees hoy 6, no 2**; `master` ya no comparte SHA con el inventariado | `git worktree list --porcelain` → 6; `git ls-files` → 617 |
| 14 | pares duplicados declarados | los tres son ciertos; **falta uno** de la misma clase (`R18`/`R25`) | `pre19-matriz.csv:19,26`; `PRE19-E.md:76`; `PRE19-I.md:714` |
| 15 | 58 filas y 55 hallazgos | 58 filas, **58 IDs únicos**; con la regla del propio documento son **54** | `Import-Csv analisis\pre19\pre19-matriz.csv` |
| 16 | `T-N17`: instrumento y criterio | tarea real con línea base medida; **sin instrumento y sin criterio medible**; una fila cita mal su comando | `Select-String` sobre `game/Scripts` |
| 17 | `D-3` | opciones (a)(b)(c), consecuencia por opción, recomendación (a), «la consolidación no la toma» | `PRE19-I.md:357-366` |
| 18 | SHA de C18 | `PRE19-E.md:46`: aceptado `85d5ae0`; cierre citado en `b175fbb` (+6 commits, solo docs); **ausente de `PRE19-I` y de la matriz** | `git rev-list --count 85d5ae0..b175fbb` → 6 |
| 19 | criterios congelados con autor y aprobación | **sin autor y sin aprobación** en los siete bloques de §6 | `PRE19-I.md:495-619` contra `INVENTARIO.md:21` |
| 20 | cola de `TODO.md` | `632` y `633` siguen `[ ]` aunque el 635 cerró su contenido; `640` y `641` abiertos | `TODO.md:759,760,766,767` |

---

## 3. Las cuatro correcciones del 635: verdaderas

No hay ninguna cifra falsa en el refresco. Lo que hay es una distancia de 6
commits con el candidato, y esa distancia está medida en la fila 3 de §2: toca
`TODO.md` y `analisis/`, y **ninguna** línea de `src/`, `game/`, `tests/` ni
`tools/`. Por eso todas las cifras de código, pruebas y herramientas medidas en
`c2d2de0` valen igual en `5456f04`, y este revisor las re-midió en `5456f04`.

Las citas de `verify.ps1` resuelven todas al contenido que el 635 afirma, con el
número de línea exacto (filas 5 a 7). La tabla §3.3 de `PRE19-I.md:162-183` es
correcta y las viejas citas `:121`, `:197-243`, `:199` y `:824-825` ya no
resuelven: la comprobación del §3.3 se sostiene.

**Salvedad de forma:** los cinco inventarios no se corrigieron. `PRE19-E.md:189`
y `:236` siguen afirmando que `verify.ps1` «no persiste la salida de la suite»
con la cita `:824-825`, y `PRE19-J.md:40` y `:164` siguen citando `:197-243`.
Hoy las tres afirmaciones son falsas: 622 cerró la primera y el bloque de escenas
está en `:233-281`. El consolidado lo dice y lo mapea; el informe que un lector
abriría primero, no.

---

## 4. Las dos áreas nuevas

### 4.1 `Git` (`INVENTARIO.md:6`): completa para el SHA en que se midió

Los siete datos exigidos están, más el remoto: raíz y `.git` común
(`PRE19-I.md:866`), SHA (`:867`), rama y `master` (`:868`), estado con no
versionados y 617 archivos (`:869`), worktrees (`:870`), submódulos (`:871`), LFS
(`:872`) y remoto sin referencias (`:873`). El anexo de qué se versiona y qué no
(`:875-887`) cubre lo que `INVENTARIO.md:22` pide sobre `.godot`, `bin/obj` y
salidas. Contra el candidato quedan dos datos vencidos: **worktrees 2 → 6** y
**`master` ya no está en el SHA inventariado**. El conjunto nuevo son las cuatro
preparaciones `636`-`639`, permitidas por `COLA-UNIDADES.md:484-492`; no son una
violación, pero el área que sirve para «no escribir con estado desconocido» debe
nombrarlas.

### 4.2 `Motor` (`INVENTARIO.md:8`): responde C20 y C24

C20 pide registrar el renderer (`C20.md:6`) y el área lo registra
(`PRE19-I.md:901`), incluida la contradicción con `:17` (`:907-914`). C24 pide
preset real y plantillas de la misma versión (`C24.md:6`) y el área mide las dos
ausencias (`:902-903`), más las banderas de `--help` (`:905,922`). Verificado
aquí: versión exacta, `gl_compatibility`, 0 presets, 0 plantillas, 4 escenas.

**Lo que falta, y es medible:** la contradicción de `project.godot` es una
decisión de producto que cambia C20 y C23 enteros, y vive solo en el texto
(`PRE19-I.md:907-914`) y en `TODO.md:767` (ítem 641, con opciones a/b). No está
en la tabla de decisiones `D-1`…`D-11` ni en la matriz. `INVENTARIO.md:25` exige
«decisiones aprobadas/pendientes» en la salida de PRE19 y `INVENTARIO.md:30`
exige registrarlas con ámbito exacto; un ítem de `TODO.md` es el registro más
débil posible y no es el que la puerta lee.

---

## 5. Duplicados: tres declarados, uno sin declarar, y la cuenta no cuadra

Los tres pares de `PRE19-I.md:60-64` son correctos:

- `R37` ↔ `N-02`: el mismo defecto, las dos cerradas por 622
  (`verify.ps1:506-520`, `TODO.md:750`).
- `R17` ↔ `N-06`: se solapan en `D-09` y solo ahí (`PRE19-F.md:181-187`).
- `R43` ↔ `N-09`: literal en las dos, una sola tarea, `T-N10`
  (`GameSettingsStore.cs:64`: `catch (IOException)`, verificado).

**Falta un cuarto par, de la misma clase que `R17`/`N-06`.** `R18`
(`pre19-matriz.csv:19`) nombra el bypass en `EvaRules.cs:483`; `R25` (`:26`)
declara como faltante «la gravedad del EVA no pasa por el lector único (R18)».
`PRE19-E.md:76` dice que `T-C13-04` «cierra las dos» y `PRE19-I.md:714` les
asigna **una sola unidad de reparación**. Es exactamente el tratamiento que se
usó para descontar `R17`/`N-06`, y no está en la tabla de §1.

Consecuencia aritmética: 58 filas y 58 IDs únicos se confirman, pero
`PRE19-I.md:66-69` publica **55** hallazgos distintos; aplicando su propia regla
al par que falta, son **54**. La fila `R33` (`:34`, «cubierto en escena; deuda de
R32») tampoco figura en la relación `R32`→`R34`/`R35` que §1 declara, aunque su
propio estado nombra a `R32`.

---

## 6. `T-N17` y `D-3`

**`T-N17` es una tarea real, no un renglón, pero no tiene instrumento ni
criterio.** La línea base está medida y este revisor la reprodujo: ni `Menu.cs`
ni `Hub.cs` definen `_Input`, `_UnhandledInput` ni `_GuiInput` (**0**
coincidencias en los dos archivos) y no hay `focus_neighbor`, `focus_mode` ni
`shortcut` en las 4 escenas (**0**). El destino es una tarea con ciclo y
dependencia (`PRE19-I.md:264`) y el criterio es «el menú y el hub responden a
teclado» (`:735`), que no es medible: no dice tecla, transición esperada ni
observable, y no nombra instrumento. `INVENTARIO.md:21` pide métrica, unidad,
objetivo, condiciones, fuente y aprobación por criterio congelado; esto no llega
a criterio. Cierra el hueco de la puerta —ya no es un requisito sin criterio ni
exclusión— pero deja el instrumento a C23.

**Defecto concreto en la evidencia de `T-N17`:** `PRE19-I.md:597` titula «foco
por código» y cita `Editor.cs:1164`, `:2416` y `Main.cs:1005` como resultado del
patrón `GrabFocus|ui_accept|ui_focus`. Ese patrón devuelve **0** coincidencias en
los 37 archivos de `game/Scripts`; las tres líneas citadas son
`_UnhandledInput` (`Editor.cs:1164` es `PressKey`, `:2416` y `Main.cs:1005` son
los dos handlers). La conclusión es aún más fuerte de lo que dice la fila —no hay
foco por código en ninguna parte—, pero la fila no corresponde a su comando.

**`D-3` ya no ocupa el lugar del propietario.** Tiene tres opciones con
consecuencia cada una (`PRE19-I.md:357-361`), recomendación (a) (`:363`) y dice
expresamente «el propietario puede subir la elección a sus decisiones; la
consolidación no la toma» (`:365-366`). `R09` queda cerrada por medición y la
elección de variante queda abierta como decisión. Cumple.

---

## 7. Las dos suites sin auditoría: criterio del paquete, no del revisor

Medido: 157 suites, 155 auditadas, 2 pendientes, 13 casos
(`PlayerFileBackupTests` 8, `PlayerFileQuarantineTests` 5). El 635 lo declara
(`PRE19-I.md:184-188`) y le da dueño: `R36`, `T-C16-03` (`:719`) y `TODO.md:766`
(ítem 640).

`ACEPTACION.md:22` pone `suites_pendientes` en **0** dentro de los campos de
`pruebas` del manifiesto de cierre; `ACEPTACION.md:15`, que es la puerta de
`pre19`, pide «PASS independiente, SHA inventariado y SHA de C18». Son cláusulas
distintas. Por el texto del paquete:

- **No impide aprobar PRE19**: la puerta de PRE19 no incluye ese campo.
- **Impide declarar PASS de C24** mientras valga 2, y `C24.md:9` prohíbe
  presentar omitidas como verdes.
- **Es deuda aceptable en este punto solo porque está registrada con dueño, cifra
  y tarea.** Una suite sin auditar que no estuviera declarada sería un hueco, no
  una deuda.

No se puede aprobar la puerta *por* este punto; tampoco rechazarla *por* este
punto. Es el único de los temas abiertos que ya está correctamente tratado.

---

## 8. Lo que queda abierto, con su gravedad

| # | qué falta | evidencia | gravedad |
|---|---|---|---|
| 1 | Declarar el SHA de C18 en el consolidado y resolver la discrepancia `85d5ae0` (aceptado) contra `b175fbb` (cierre, +6 commits solo docs, sin aceptación propia) | `ACEPTACION.md:15`; `PRE19-E.md:46`; `C18QUATER-VALIDACION.md:8`; `COLA-UNIDADES.md:435`; ausente de `PRE19-I` y de `pre19-matriz.csv` | **alta**: es un campo nombrado de la puerta y no existe fila ni tarea |
| 2 | Declarar `sha_destino` = `5456f04` con la reutilización justificada (`sin_impacto`), o devolver el árbol a `c2d2de0` | `ACEPTACION.md:15`; `git diff --stat c2d2de0..HEAD` | **media**: nada medido cambia; la declaración falta |
| 3 | Autor y aprobación por criterio congelado, o declararlos bloqueados uno por uno | `INVENTARIO.md:21`; `C19.md:15`; `PRE19-I.md:495-619` | **media**: sin esto C19-B no puede declarar tolerancia «congelada y aprobada» |
| 4 | Instrumento y criterio medible de `T-N17`; corregir la fila `:597` | `PRE19-I.md:597,735,264`; 0 coincidencias de `GrabFocus\|ui_accept\|ui_focus` | **media**: requisito obligatorio de `C23.md:6-7` sin métrica |
| 5 | Declarar el par `R18`/`R25` y corregir la cuenta 55 → 54 | `pre19-matriz.csv:19,26`; `PRE19-E.md:76`; `PRE19-I.md:66-69,714` | **baja**: no cambia ninguna medición |
| 6 | Llevar la decisión del renderer a la tabla `D-*` (hoy solo `TODO.md:767`) | `PRE19-I.md:907-914`; `project.godot:17,32` | **baja**: el registro existe, en el lugar equivocado |
| 7 | Cerrar `632` y `633` en `TODO.md`, o declararlos absorbidos por el 635 | `TODO.md:759,760`; `ACEPTACION.md:16` | **baja**: la cola muestra dos unidades vivas ya hechas |
| 8 | Sustituir las citas vencidas de `PRE19-E.md:189,236` y `PRE19-J.md:40,164` | afirman que no hay registro por corrida; 622 lo cerró | **baja**: el consolidado lo mapea |
| 9 | `T-N10` y `T-C14-14` no existen en `plan/TAREAS.json` (29 IDs, ninguno `T-*`), aunque `PRE19-I.md:750` diga «que ya existen» | contradice `:244` («son propuestas… el padre las renumera») | **baja**: es una palabra, no un plan |
| 10 | Las 2 suites sin auditoría | §7 | **no bloquea PRE19; bloquea C24** |

Las cuatro correcciones que el 635 declara, más `D-3` y las dos áreas, quedan
**cerradas**. Lo que la puerta necesita para pasar son los ítems 1, 2 y 3, más el
4; los ítems 5 a 9 se pueden corregir en la misma pasada.

---

## 9. Qué no se verificó

1. **Las cifras que dependen de una escena** (`--perf-test`, ventana, FPS,
   `digest=1713c240`, las 28 escenas): prohibido en este encargo.
2. **Las cifras de hardware** de `PRE19-M §1`: se citan, no se re-midieron.
3. **Las nueve filas restantes de `R09`**: se verificaron `PartCatalog.cs:90`
   (3.0), `:150`/`:151` (5.00/45.00), `:318` (0.05) y `:196`/`:205` de
   `CelestialBody.cs`; las otras se aceptan del inventario.
4. **La lectura completa de `C18QUATER-VALIDACION.md`**: se leyó su encabezado
   (SHA auditado `85d5ae0`) y el conteo de commits, no el informe entero.
5. **El estado histórico de worktrees y de `git status` en `c2d2de0`**: git no
   guarda esa información; se midió el estado de hoy.

---

## Key Learnings

- **El 635 acertó en todo lo que se puede medir y falló en lo que no se mide.**
  Las cifras, las citas y las dos áreas nuevas se reproducen exactamente; lo que
  falta son campos de puerta (`SHA de C18`, autor y aprobación de criterios) y no
  lecturas del árbol.
- **Una distancia entre SHAs no es un defecto por sí misma; lo es la declaración
  que falta.** Seis commits de documentación no mueven una línea de `game/`, pero
  `ACEPTACION.md:15` pide el SHA del candidato, no el del vecino.
- **La regla de deduplicación se aplicó a un par y se olvidó en otro idéntico.**
  `R17`/`N-06` se descontó por solaparse en `D-09`; `R18`/`R25` se solapa en
  `EvaRules.cs:483`, comparte unidad y no se descontó, así que la cuenta publicada
  no cierra.
