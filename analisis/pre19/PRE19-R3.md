# PRE19-R3 — Tercera revisión independiente (ítem 651)

Revisor independiente: **no consolidó, no corrigió, no revisó antes y no escribió
ninguna de las cinco correcciones del 643**. Árbol de trabajo
`<repo>-worktrees\ors-pre19-r3`, rama `feat/pre19-r3`, HEAD `884dcda`, árbol
limpio. Superficie escrita: este archivo. No se corrigió el inventario, no se tocó
código, pruebas, `TODO.md`, `tools/`, el paquete de `%TEMP%` ni otro informe; se
usó `git` sólo en lectura y no se ejecutó ninguna escena Godot.

**Advertencia de método, medida y no supuesta:** esta rama **no contiene las cinco
correcciones**. El texto corregido vive en el commit `8ca8a12` («las cinco
correcciones con la segunda revisión»), que **no es ancestro de `884dcda`**
(`git merge-base --is-ancestor 8ca8a12 HEAD` → código `1`) y está integrado sólo en
`master` (`906a286`, hoy `45b4335`). Por eso el inventario se auditó sobre el blob
exacto `2e7c5200183559e1603817c0f8779291c1178e92`
(`git rev-parse 906a286:analisis/pre19/PRE19-I.md` = `45b4335:...` = `2e7c520`), y
las citas de línea de `PRE19-I.md` que siguen son de **ese blob** (1198 líneas), no
de la copia de 938 líneas que hay en esta rama. El árbol de esta rama sirve para
las cifras vivas de código y pruebas; no sirve para leer el inventario corregido.

---

## 1. Veredicto

**ACEPTADO CON RESERVAS.** La puerta de PRE19 pasa **para reserva de tareas**, no
para declarar PASS: las cinco correcciones existen, son verificables y ninguna
medición del inventario queda invalidada en el SHA que el propio documento declara
(`sha_destino` `5456f04`). Lo que no está resuelto es lo que la puerta nombra como
firma y como candidato: **0 de 39 criterios aprobados**, una decisión que el
catálogo exige y la tabla del propietario no tiene, un instrumento de `T-N17` que
todavía no existe, y una declaración de reutilización que cubre `5456f04` pero ya
no al candidato.

**C19-C24 quedan habilitados para reserva de tareas** con las condiciones de §8.
Ningún ciclo puede declarar PASS ni cerrar con la reserva: la habilitación permite
encolar y empezar lo independiente, no acreditar resultados.

Tres razones de la reserva, en orden de gravedad:

1. **El artefacto corregido y el árbol revisado son árboles distintos.** La rama
   `feat/pre19-r3` no tiene ninguna de las cinco correcciones (§2, filas 2 y 3). Si
   una unidad se despacha desde esta rama, lee el inventario anterior al 643.
2. **La reutilización no cubre al candidato.** `c2d2de0..5456f04` sí tiene **0
   líneas de producto** (verificado); `5456f04..HEAD` ya no: **38 commits y 503
   líneas** de `src/`, `game/`, `tests/` y `tools/` sobre `master` (`5456f04` →
   `45b4335`). El texto afirma «8 commits» y «sin líneas» (`PRE19-I.md:46-47`),
   cierto donde se escribió (`e92b5e3`), falso donde hoy se lee.
3. **Las firmas y los objetivos siguen pendientes, y uno de ellos sin mecanismo.**
   §6.8 registra los 39 criterios con autor y aprobación, pero **0 aprobaciones** y
   **37 autores que son el paquete, no una persona**; y `presupuesto_resistencia`,
   la decisión que `TAREAS.json` liga a `C21-C`, **no tiene fila en `D-1`…`D-12`**.

---

## 2. Tabla de comprobaciones

| # | comprobación | medido | comando o evidencia |
|---|---|---|---|
| 1 | HEAD, rama y estado | `884dcda`, `feat/pre19-r3`, `git status --short` sin líneas | `git rev-parse HEAD`; `git status --short` |
| 2 | ¿Las cinco correcciones están en esta rama? | **NO**: `PRE19-I.md` con 938 líneas y sin `### 6.8`; `8ca8a12` no es ancestro de HEAD | `git merge-base --is-ancestor 8ca8a12 HEAD` → `1`; `git show HEAD:analisis/pre19/PRE19-I.md \| Select-String '^### 6\.'` → sólo 6.1–6.7 |
| 3 | Blob corregido en `master` | `2e7c520`, igual en `906a286` y `45b4335`; 39 filas `6.x` y `### 6.8` presente | `git rev-parse <sha>:analisis/pre19/PRE19-I.md`; conteo de `^\| 6\.` |
| 4 | SHA de C18: las dos instantáneas | `85d5ae0` → `b175fbb`: **6 commits**, **0 líneas** en `src game tests tools`; 498/16 en 5 archivos de documentación | `git rev-list --count 85d5ae0..b175fbb`; `git diff --stat 85d5ae0..b175fbb -- src game tests tools` → vacío |
| 5 | SHA auditado por C18-quater | `85d5ae0f327eca9ba8cbc13a23ed029a7be50002` | `analisis/C18QUATER-VALIDACION.md:8` |
| 6 | `c2d2de0..5456f04` | **6 commits**, **0 líneas** de producto | `git rev-list --count c2d2de0..5456f04`; `git diff --stat c2d2de0..5456f04 -- src game tests tools` → vacío |
| 7 | `5456f04..HEAD` | en `884dcda`: **30 commits, 168 líneas**; en `master` (`45b4335`): **38 commits, 503 inserciones y 13 borrados**, en `PlayerFile.cs`, dos archivos de prueba y `verify.ps1` (344 líneas cambiadas) | `git diff --stat 5456f04..HEAD -- src game tests tools` |
| 8 | Los 39 criterios con autor y aprobación | **39 filas**, **0** con estado distinto de «pendiente»; autores: 37 «paquete V3.2 (`archivo:línea`)» y 2 «`PRE19-I`» | conteo de `^\| 6\.` y de filas sin `pendiente` en `PRE19-I.md:786-818` |
| 9 | Correspondencia §6 → §6.8 | **completa**: 8 + 5 + 5 + 5 + 4 + 6 + 6 = 39; ningún criterio de §6 sin fila | lectura de `PRE19-I.md:600-818` |
| 10 | ¿El instrumento de `T-N17` existe? | **NO**: `FOCUSTEST` → **0 coincidencias** en `.cs`, `.ps1` y `.md` del árbol | `Get-ChildItem -Recurse -Include *.cs,*.ps1,*.md \| Select-String 'FOCUSTEST'` → vacío |
| 11 | ¿`--menu-test` y `--hub-test` corren en la puerta? | **SÍ**: en `master`, `$autotests` `:236` con `--menu-test` `:238`; `$escenasExplicitas` `:275` con `--hub-test` `:280`. En `5456f04`: `:233`/`:235` y `:272`/`:277` | `git show master:tools/verify.ps1 \| Select-String "--menu-test\|--hub-test"` |
| 12 | Evidencia de código de `T-N17` | **exacta**: 3 `_UnhandledInput` (`Editor.cs:1164,2416`, `Main.cs:1005`), **0** `GrabFocus\|ui_accept\|ui_focus`, 4 `.tscn`, **0** `focus_*`; `Menu.cs:107-113` siete botones y `Hub.cs:248-253` cuatro con «Reanudar» deshabilitado sin partida (`:250`); «Construir» → `Editor.tscn` (`:258`) | `Select-String` sobre `game/Scripts` y `game/**/*.tscn` |
| 13 | Cuenta de deduplicación | **58 filas, 58 IDs**; 4 pares declarados → **54** aritmético. **Quinto par no declarado: ninguno.** `R07`/`R41` es excepción declarada (`PRE19-I.md:87-91`) cuya razón («no comparten tarea», `:110`) es **falsa**: `C-12` ejecuta las dos; aplicada la regla sin excepción daría **53** | `Import-Csv analisis\pre19\pre19-matriz.csv`; lectura de `:87-112` y CSV `R41` |
| 14 | ¿Algún P0 sin destino? | **NO**: los tres P0 abiertos (`R07`, `R12`, `R13`) están en §8.1 con tarea y oráculo; `R20`→`D-1`; `R32`→`D-2`; `R19` cerrado. `R33` (P0) se declara «cubierto en escena» sin prueba de núcleo | §8.1 (11 filas, 3 P0 y 8 P1); CSV `R32`,`R33` |
| 15 | Filas de §8 | **24 filas de datos**; §8.1 dice «veinticinco» (`PRE19-I.md:957`). `R15` (P1) **no figura** en §8 | conteo de `^\|` entre §8 y §8.1; `Select-String 'R15'` en §8 → `0` |
| 16 | Criterios sin objetivo, no sólo sin firma | **los tres declarados, verificados**: `6.3-2` sin FPS (`C20.md:6`: «no elegir 60 FPS sin aprobación»; `D-8`); `6.4-3` sin duración (`C21.md:8`) y **sin fila `D-*`**; `6.6-1` sin lista XAG (`C23.md:14` la exige y no existe en `analisis/pre19`) | `TAREAS.json` → `C21-C.decisiones = ["presupuesto_resistencia"]`; `D-1`…`D-12` sin esa decisión |
| 17 | Catálogo del paquete | **29 tareas, ninguna `T-*`**; `C19-B` y `C21-B` existen; `T-C14-14` y `T-N10` son etiquetas internas declaradas | `ConvertFrom-Json plan\TAREAS.json`; `PRE19-I.md:319-357` |
| 18 | Áreas de `INVENTARIO.md:4-15` | `Git` y `Motor` medidas (§10); **`Agentes` parcial**: sin versión OpenCode/Gentle, sin adaptador, sin permisos; `.NET` sin paquetes ni locks (3 `PackageReference`, 0 `packages.lock.json`) | §10; `Select-String 'OpenCode\|Gentle'` en `analisis/pre19` → sólo menciones de paso |
| 19 | Suite del núcleo | **1189**, 0 omitidas | `dotnet test <repo>-worktrees\ors-pre19-r3\tests\Ors.Core.Tests\Ors.Core.Tests.csproj` |
| 20 | Cobertura por mutación | **157** suites, **157 / 157** con auditoría, **485 de 1189** (40,8 %); veredictos **810** (muerde 769, diente corto 8, no muerde 23, sin clasificar 10); **0 huecos abiertos**; 13 no resueltas; 36 sin prueba concreta | `pwsh -NoProfile -File...\tools\cobertura-mutacion.ps1` |
| 21 | `verify.ps1` | **NO_MEDIDO**: opcional en el encargo; `Get-Process Godot*` → ninguno antes; no se ejecutó, así que no hubo proceso después | `Get-Process Godot*` |

---

## 3. Las cinco correcciones, una por una

**(a) SHA de C18 — PASA.** No es un argumento: es una medición. `85d5ae0` es
ancestro de `b175fbb`, entre los dos hay **6 commits** y **0 líneas** de `src/`,
`game/`, `tests/` o `tools/`; los 498 cambios están en `ESTADO.md`, `PRUEBAS.md`,
`TODO.md`, `analisis/C18QUATER-VALIDACION.md` y un fragmento. El inventario declara
las dos piezas por separado (`PRE19-I.md:26`, `:1151-1183`) y no le atribuye
aceptación propia a `b175fbb`. El dato de origen es correcto:
`C18QUATER-VALIDACION.md:8` audita `85d5ae0`.

**(b) SHA declarado contra candidato — PASA A MEDIAS.** La primera mitad es cierta
y verificada: `c2d2de0..5456f04` = 6 commits, 0 líneas de producto. La segunda no:
`PRE19-I.md:46-47` afirma `5456f04..HEAD` → 8 y «sin líneas», y eso sólo era cierto
en `e92b5e3`, de donde salió la rama del 643. Donde el documento vive hoy
(`master`), esa distancia es de **38 commits y 503 líneas** de producto, incluidas
**344 líneas de `tools/verify.ps1`**. `ACEPTACION.md:15` pide justificar la
reutilización «si el candidato cambió»: el cambio que importa es ése, y no está
justificado.

**(c) 39 criterios con autor y aprobación — PRESENTE, NO RESUELTO.** Las 39 filas
existen, la correspondencia con §6 es completa y el conteo es correcto. Pero el
resultado que el propio documento publica es **0 aprobaciones**, y el autor de 37
filas es «paquete V3.2 (`archivo:línea`)», no una persona; el documento lo dice
(`PRE19-I.md:770-774`). Las citas del paquete resuelven al contenido que afirman
(se comprobaron `C19.md:15`, `C20.md:6,8`, `C21.md:6,8`, `C23.md:14,19`,
`C24.md:9,12`, `ACEPTACION.md:2,22`). Es decir: la procedencia es creíble,
**la autoría no es personal y la aprobación no existe**. Eso alcanza para no dejar
el campo vacío; no alcanza para que `C19-B` presente la tolerancia como «congelada
y aprobada» (`C19.md:15`).

**(d) `T-N17` con instrumento y criterio medible — DISEÑADO, NO EXISTENTE.** La
corrección de la fila es cierta: el patrón correcto es `_UnhandledInput` y da
exactamente las tres líneas que el documento cita; `GrabFocus|ui_accept|ui_focus`
da 0. Las dos banderas **sí corren en la puerta**: `--menu-test` dentro de
`$autotests` y `--hub-test` dentro de `$escenasExplicitas`
(`master:tools/verify.ps1:236,238,275,280`; en `5456f04`: `:233,235,272,277`). El
criterio de tres condiciones es medible en principio, pero **el bloque `FOCUSTEST`
no existe**: 0 coincidencias en todo el árbol. No es un criterio inventado, es un
criterio con instrumento **a construir**; hoy su estado es `NO_MEDIDO`, no verde.
Detalle de anclaje: las citas `verify.ps1:141,235,277` resuelven en `5456f04` y
están **+3** en `master` (`:144,238,280`), porque `ca00b92` agregó tres líneas
arriba.

**(e) Deduplicación, renderer y etiquetas — PARCIAL.** La cuenta **58 − 4 = 54** es
aritméticamente correcta y el cuarto par (`R18`/`R25`) está bien fundado: mismo
bypass `EvaRules.cs:483`, una sola unidad (la de `D-4`). **No hay quinto par sin
declarar.** `D-12` existe y lleva el renderer a la tabla del propietario. Pero la
razón con que se excluye `R07`/`R41` de la resta es falsa: dice que «no comparten
tarea» y en la misma frase afirma que `C-12` ejecuta las dos (`PRE19-I.md:110-112`);
`R41` declara ser «misma deuda que R07 (C-12)» (`pre19-matriz.csv:42`). Aplicada la
regla sin esa excepción, la cifra sería **53**. Y las etiquetas `T-C14-14`/`T-N10`
quedan declaradas internas (`PRE19-I.md:319-357`) con el catálogo intacto —lo
correcto, porque tocarlo rompe dos casos del paquete—, pero eso deja a dos filas
sin destino **de catálogo** (§4).

---

## 4. `TAREAS.json` y el destino de las filas

El catálogo tiene **29 tareas y ninguna `T-*`**; `C19-B` y `C21-B` existen. Las 11
filas de §8.1 se reparten en 9 → `C19-B`, 1 → `T-C14-14` (`R21`) y 1 → `T-N10`
(`R43`). Las dos últimas **no dejan fila sin destino dentro de PRE19**, pero sí
dejan dos filas sin destino en el catálogo: hasta que el padre dé de alta esas dos
unidades (o las pliegue en `C21-B`), `R21` y `R43` sólo tienen un nombre. El 643
declaró el hecho y la razón (dos casos del paquete devuelven
`['T-C14-14','T-N10'] != []`), y eso es correcto; lo que falta es el alta, que es
del padre.

**Ningún P0 queda sin destino:** los tres abiertos están en §8.1 con oráculo,
tolerancia y control negativo. La única inconsistencia de P0 es `R33`: es P0 y se
declara «cubierto en escena» sin prueba de núcleo, mientras `R34`/`R35` (P1) están
**bloqueadas** por esa misma falta. Una de las dos lecturas sobra.

---

## 5. Lo que ninguna revisión anterior cubrió

- **P0 sin destino:** ninguno (§2 fila 14). Lo que hay es un P0 con cierre débil,
  `R33`.
- **Área sin estado conocido:** además de `Git` y `Motor`, que ya están medidas,
  **`Agentes`** sigue sin los cuatro datos que pide `INVENTARIO.md:15`: versión de
  OpenCode/Gentle, adaptador, permisos y presupuestos. Hay supervisor y plazas
  (PRE19-E §4.1, PARALELISMO), no hay versión ni permisos. `.NET`
  (`INVENTARIO.md:9`) tampoco registra paquetes ni locks: hay 3
  `PackageReference` y ningún `packages.lock.json`.
- **Exclusión sin justificar:** las dos que señaló PRE19-R están cerradas — los
  puertos se excluyen con medición (0 coincidencias en 149 archivos `.cs`,
  `PRE19-I.md:877-878`) y el
  foco/teclado pasó a criterio con tarea (`§6.6.1`). No se encontró otra exclusión
  sin razón.
- **Criterio sin objetivo:** los tres que el 643 declara son ciertos. El tercero
  es peor de lo que dice: `6.4-3` no sólo carece de duración aprobada, sino que
  **no tiene decisión que la apruebe** — `TAREAS.json` liga `C21-C` a
  `presupuesto_resistencia` y `D-1`…`D-12` no la contiene. `6.3-2` sí tiene `D-8`
  y `6.6-1` tiene `C23-A`; `6.4-3` no tiene nada.
- **Cifras vivas contra cifras publicadas:** `PRE19-I.md:220-226` publica
  1187/155/470/797 y hoy son **1189/157/485/810**; `R36` (`:936` y CSV) publica
  «2 suites sin auditoría» y hoy son **0**. La mejora es real y el documento no la
  refleja.

---

## 6. Cifras vivas, literales

`text
Correctas! - Con error:     0, Superado:  1189, Omitido:     0, Total:  1189, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
`

`text
   suites:  157
   pruebas (filas de --list-tests): 1189
   suites con auditoria: 157 / 157
   suites sin auditoria: 0
   pruebas auditadas: 485 de 1189 (40,8 %)
   veredictos (filas): muerde 769 | diente corto 8 | no muerde 23 | sin clasificar 10
   == Huecos abiertos (0)
   485 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditar = 1189   [OK]
   == Filas no resueltas: 13
   == Filas sin prueba concreta (no cuentan): 36
`

`verify.ps1`: **NO_MEDIDO**. Es opcional en el encargo, la puerta de PRE19 no
exige una escena y la ventana es exclusiva de la máquina; `Get-Process Godot*`
devolvió **ninguno** antes de la revisión y no se lanzó nada. Una puerta no
ejecutada no es un PASS.

---

## 7. Lo que queda abierto, con su gravedad

| # | qué falta | evidencia | gravedad |
|---|---|---|---|
| 1 | Que el inventario corregido esté en el árbol del que se despacha: `feat/pre19-r3` (`884dcda`) no tiene el 643; el blob bueno es `2e7c520` en `master` | §2 filas 2–3; `git merge-base --is-ancestor 8ca8a12 HEAD` → `1` | **alta** |
| 2 | Declarar la reutilización contra el candidato real: `5456f04..master` = 38 commits y 503 líneas de producto, no 8 y 0 | `PRE19-I.md:46-47`; `git diff --stat 5456f04..45b4335 -- src game tests tools` | **alta** |
| 3 | Las 39 aprobaciones (hoy 0) y un autor que no sea el propio texto para 37 de 39 | `PRE19-I.md:767-818`; `INVENTARIO.md:21`; `C19.md:15` | **media-alta** |
| 4 | Una decisión `presupuesto_resistencia` (`D-13` o autorización expresa): sin ella `C21-C` no tiene mecanismo de desbloqueo | `PRE19-I.md:276,828`; `TAREAS.json` `C21-C`; `D-1`…`D-12` | **media** |
| 5 | El bloque `FOCUSTEST`: el instrumento de `T-N17` no existe (0 coincidencias) | `PRE19-I.md:717-745`; `Select-String 'FOCUSTEST'` → 0 | **media** |
| 6 | Destino de catálogo para `R21` y `R43`: `T-C14-14` y `T-N10` son etiquetas internas | `PRE19-I.md:319-357`; `pre19-matriz.csv:22,44`; 29 tareas sin `T-*` | **media** |
| 7 | Anclar o re-medir las citas de `verify.ps1`: resuelven en `5456f04` y están +3 en `master` (`:141→:144`, `:235→:238`, `:277→:280`, `:506→:509`) | §2 filas 5–7, 11 | **media** |
| 8 | `R33` (P0) «cubierto en escena» sin prueba de núcleo, mientras `R34`/`R35` están bloqueadas por la misma falta | `pre19-matriz.csv` `R33`, `R34`, `R35` | **media-baja** |
| 9 | La cifra 54 se sostiene en una excepción cuya razón es falsa; sin excepción serían 53 | `PRE19-I.md:87-91,110-112`; CSV `R41` | **baja** |
| 10 | §8.1 dice «veinticinco filas de §8»; §8 tiene 24 | `PRE19-I.md:957`; conteo | **baja** |
| 11 | `R15` (P1) no figura en §8; su bloqueo (`D-6`/`C-08`) está sólo en el estado de la fila | `pre19-matriz.csv:16`; §8 | **baja** |
| 12 | §3.3 y `R36` vencidos en HEAD: 1187/155/470/797 contra 1189/157/485/810, y «2 suites sin auditoría» contra 0 | `PRE19-I.md:220-226,936`; §6 de este informe | **baja** |
| 13 | Área `Agentes` sin versión, adaptador ni permisos; `.NET` sin paquetes/locks | `INVENTARIO.md:9,15`; 0 registros en `analisis/pre19` | **baja** |

---

## 8. Condiciones de la habilitación

**C19-C24 quedan habilitados para reserva de tareas.** La reserva no acredita
nada; estas son las condiciones con las que se habilita y lo que sigue bloqueado
para ejecutar:

1. **Artefacto de registro:** el inventario que se lee es el blob `2e7c520`
   (`8ca8a12`, integrado en `master`). Ninguna unidad se despacha desde `884dcda`
   sin releerlo de `master`; esta rama es un desvío, no la fuente.
2. **Ningún PASS de ciclo antes de la firma:** los 39 criterios de §6.8, o el
   subconjunto que use cada ciclo, requieren aprobación del propietario. Hasta
   entonces, `C19-B`, `C20`, `C21-C` y `C23` pueden medir, no calificar.
3. **Antes de la corrida calificante de `C19-B`:** tolerancia derivada aprobada
   (`C19.md:15`) y los tres P0 de §8.1 con su control negativo observado.
4. **Antes de `C20-B`:** `D-8` (hardware y FPS objetivo) y el instrumento de
   fotograma, que no existe.
5. **Antes de `C21-C`:** una decisión de duración; hoy no hay fila que la
   apruebe. `C21-B` sigue además esperando `623` (aislamiento del test de
   pantallas).
6. **Antes de `C23-B`/`C23-H`:** `D-11` y una persona real; `T-N17` se ejecuta
   como `NO_MEDIDO` hasta que exista `FOCUSTEST`.
7. **Antes de `C24-A`:** preset real y plantillas de 4.7.2, que no existen.
8. **Religazón:** cualquier reutilización se vuelve a medir sobre el SHA final
   (`C24.md:12`); hoy esa distancia es de 38 commits y 503 líneas de producto.
9. **Alta de unidades:** `T-C14-14` y `T-N10` las crea el padre o se pliegan en
   `C21-B`; el catálogo no se edita desde un informe.

---

## 9. Qué no se verificó

1. **`verify.ps1`** y toda cifra de escena: `NO_MEDIDO` (§6).
2. **Las cifras de hardware** de `PRE19-M §1`: se citan, no se re-midieron.
3. **Las nueve filas de `R09`** que no se citan en §5: se aceptan del inventario.
4. **La suite en `5456f04`**: no se puede correr sin escribir un checkout; la
   cifra 1187 del documento se acepta con la evidencia de su autor, y la de hoy se
   midió en `884dcda`.
5. **El estado histórico de `master`**: el repositorio se movió durante la
   revisión (`906a286` → `45b4335`, dos merges más). El blob del inventario no
   cambió (`2e7c520`); el producto sí.

---

## Key Learnings

- **La corrección se escribió en otra rama que el árbol que se lee.** El 643 vive
  en `8ca8a12`, no en `884dcda`; aceptar «las cinco correcciones» sin comprobar
  qué ancestro las contiene habría aprobado un texto que el revisor nunca vio en
  su árbol.
- **Un SHA declarado no basta si la distancia se mide «hasta HEAD».** `sin
  impacto` era verdad en `e92b5e3`, y el mismo párrafo, ya en `master`, describe
  38 commits y 503 líneas que no existen en su frase; la distancia hay que
  medirla entre SHAs nombrados, nunca contra `HEAD`.
- **Registrar la ausencia de una firma no es la firma.** El 643 hizo lo correcto
  al poner «pendiente — propietario» en 39 filas; la puerta, en cambio, sigue sin
  poder declarar PASS, y `6.4-3` ni siquiera tiene una fila donde el propietario
  pueda firmar.
