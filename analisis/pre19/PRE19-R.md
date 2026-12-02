# PRE19-R — Revisión independiente del inventario (ítem 628)

Revisor independiente: no escribió `PRE19-F/M/P/J/E` ni `PRE19-I`. Árbol
`<repo>-worktrees\ors-pre19-r`, rama `feat/pre19-r`, HEAD `354131f`, árbol
limpio. Superficie escrita: este archivo. No se corrigió el inventario, no se
tocó código, pruebas, `TODO.md`, `tools/` ni otro informe; no se ejecutó ninguna
escena Godot (una ventana por sesión) ni se usó `git` para escribir.

Fuentes: `analisis/CONTRATO-HANDOFF.md`; los seis documentos de `analisis/pre19/`
y `pre19-matriz.csv`; del paquete `preparacion/INVENTARIO.md`,
`control/ACEPTACION.md`, `control/REGLAS.md`, `plan/PARALELISMO.md`,
`plan/TAREAS.json`, `ciclos/C19.md`…`C24.md`.

---

## 1. Veredicto

**CON RESERVAS.** El inventario es correcto para el árbol en que se leyó
(`81a5e9c` los cinco, `3ab884f` la consolidación) y **no es aprobable para el
candidato actual `354131f`**. No hay ninguna afirmación falsa *en su propio SHA*;
el fallo es que la foto ya no corresponde al árbol de `master`, y el paquete
exige lo contrario: `ACEPTACION.md:15` («SHA inventariado y SHA de C18;
justificar reutilización si el candidato cambió»).

La puerta **no se aprueba**: **ninguna tarea de C19-C23 queda habilitada para
reserva**. Las cuatro condiciones para levantarla están en §8.

Motivos, en una línea cada uno:

1. Los cinco inventarios leyeron `81a5e9c`; `master` está en `354131f`, con
   `tools/verify.ps1` (+656/−19) y `game/Scripts/SelfTest.Hud.cs` (+32/−10)
   modificados en medio. Dos filas que la matriz publica abiertas ya están
   cerradas en `354131f` (`N-02`→622 y la premisa de `R34`/615).
2. **El área `Git` del inventario no tiene estado conocido** en ninguno de los
   seis documentos, y es justo la que `ACEPTACION.md:15` exige. El área `Motor`
   tampoco: el renderer se lee en `game/project.godot:32` y no aparece en ningún
   informe.
3. Once filas P0/P1 no tienen tarea ni bloqueo declarado (§6).
4. Tres pares de filas describen el mismo código sin declararse duplicados (§5),
   y las doce nuevas se dejaron sin clasificar contra lo que pide
   `INVENTARIO.md:20` (§4 las clasifica).

Lo que sí se sostiene: las 58 filas son 58 IDs únicos, las tres correcciones de
datos del consolidado son ciertas (§3), las nueve decisiones de producto reales
tienen opciones, consecuencia y recomendación y **ninguna está tomada** (§7), y
la línea base se reproduce (§9).

---

## 2. Tabla de comprobaciones

| # | Comprobación | Resultado | Evidencia |
|---|---|---|---|
| 1 | SHA de los cinco worktrees | **NO VERIFICABLE en origen; SUSTITUIDO por linaje** | los cinco directorios no existen (§3) |
| 2 | ¿El inventario corresponde a `master`? | **NO** | §3: `81a5e9c`/`3ab884f` contra `354131f` |
| 3 | 58 filas, ¿alguna duplica un riesgo existente? | **PARCIAL**: 58 IDs únicos, **3 pares sin declarar** | §5 |
| 4 | Las 12 nuevas, ¿bien clasificadas? | **PENDIENTE por diseño; clasificadas aquí** | §4 |
| 5 | Las 11 decisiones, ¿opciones + consecuencia + recomendación? | **PARCIAL: 9 de 11** | §7: `D-3` y `D-5` no son decisiones |
| 6 | ¿Alguna decisión tomada de hecho? | **NO** en las nueve; **sí** en `R09` (retirada del propietario por medición) | §7 |
| 7 | Criterios congelados, ¿medibles? | **SÍ**, con una excepción | §8.1 |
| 8 | ¿Algún umbral inventado? | **NO**, pero «tres repeticiones» se publica congelado cuando `C20.md:8` lo llama «Propuesta experimental» | §8.1 |
| 9 | `--screens-test` no existe | **CONFIRMADO** | `0` coincidencias en `game/Scripts`; corre en `--menu-test` (`Menu.cs:163,243,248`) |
| 10 | No hay `export_presets.cfg` | **CONFIRMADO** | `0` archivos en el árbol |
| 11 | `game/` 27 064 y no 26 179 | **CONFIRMADO en `81a5e9c`; vencido en `354131f`** | `81a5e9c`: 31 196 / **27 064**; `354131f`: 31 218 / **27 085** |
| 12 | ¿Qué módulo NO tiene estado conocido? | **DOS: `Git` y `Motor`** | §8.2 |
| 13 | ¿Qué exclusión no está justificada? | **foco/teclado/entrada real** (C23) | §8.3 |
| 14 | ¿Cada P0/P1 con tarea o bloqueo? | **NO: 11 filas sin tarea ni bloqueo** | §6 |
| 15 | Línea base reproducible | **SÍ** | §9: 1174/0/0 y 155/155 con las cifras del script |

---

## 3. Los SHA: qué se puede y qué no se puede comprobar

### 3.1 El comando que pedía el encargo ya no tiene destino

`text
$ git -C <repo>-worktrees\ors-pre19-f rev-parse --short HEAD
fatal: cannot change to '<repo>-worktrees\ors-pre19-f': No such file or directory
`

Los cinco worktrees `ors-pre19-f/m/p/j/e` y `ors-pre19-i` **fueron borrados
después de integrarse**; también sus ramas. `git worktree list --porcelain`
devuelve hoy cuatro: `<repo>`, `ors-bak-lector`, `ors-pre19-r`,
`ors-premio-627`. Un `rev-parse` no se puede correr sobre un directorio que no
existe, y no se restaura para leer un SHA.

### 3.2 Lo que sí se puede comprobar: el linaje

Los cinco commits de inventario tienen **el mismo padre**, `81a5e9c`:

| commit | rama | padre |
|---|---|---|
| `b229fad` (PRE19-M) | `feat/pre19-m` | `81a5e9c` |
| `6302ab4` (PRE19-F) | `feat/pre19-f` | `81a5e9c` |
| `9e05fcf` (PRE19-E) | `feat/pre19-e` | `81a5e9c` |
| `b016c7e` (PRE19-P) | `feat/pre19-p` | `81a5e9c` |
| `f04f16f` (PRE19-J) | `feat/pre19-j` | `81a5e9c` |
| `eb35970` (PRE19-I) | `feat/pre19-i` | `3ab884f` |

Conclusión: **la igualdad de árbol entre los cinco sí queda demostrada**, por
padre común y no por `rev-parse`. Lo que el consolidado declaró no verificado es
verificable, y el resultado es afirmativo.

### 3.3 Pero el inventario NO corresponde al árbol de `master`

`git diff --stat 81a5e9c..HEAD` (nada de `analisis/`):

`text
 game/Scripts/SelfTest.Hud.cs |  42 ++-
 tools/verify.ps1             | 656 +++++++++++++++++++++++++++++++++++++++++--.gitignore                   |   6 +
 3 files changed, 670 insertions(+), 34 deletions(-)
`

`git log --first-parent 81a5e9c..HEAD` tiene **22 commits** y cinco cierres que
mueven filas de la matriz:

| commit | qué cerró | efecto sobre el inventario |
|---|---|---|
| `2d7d6e5` + `817072c` | 615 | `SelfTest.Hud.cs:3448-3497` ya **no** se autosaltea: declara `NO_MEDIDO`. La premisa de `R34` y de la fila `615` («la puerta lo cuenta verde») ya no es cierta. `TODO.md:743` = `[x]` |
| `d2474db` | 621 | `N-01` cerrado |
| `5e5087f` + `fddb97d` | 622 | `verify.ps1` **sí** persiste por corrida: `:70-71` (carpeta en `analisis/ejecuciones/`), `:404-410` (`git rev-parse HEAD`), `:506-564` (`New-RegistroEvidencia`). `N-02` y `R37` cerrados. `TODO.md:750` = `[x]` |
| `7f8a3fe` | 625 | `R09` documental cerrado |

Y las citas de `verify.ps1` se corrieron con el cambio de 622: el tope por
escena ya no está en `:121` sino en **`:141`** (`$limiteSegundos = 120`), y la
lista de escenas ya no está en `:197-243` sino en **`:233-279`** (`$autotests`,
`$perfiles`, `$escenasExplicitas`). El inventario cita `verify.ps1:121,197-243`
en `PRE19-I:548` y `:618`, y `:197-243` en `PRE19-E:110` y `PRE19-J:40,164`. En
`354131f` esas líneas son un comentario y el principio de la lista: la cita no
resuelve al contenido que afirma. Lo mismo con `verify.ps1:824-825`
(`N-02`, `PRE19-I:95`): en `354131f` esa zona ya es el registro por corrida, y
el `Tee-Object -Variable` que `N-02` describe desapareció.

**Esto es lo que la reserva significa:** el inventario es honesto en su foto y
está vencido en el candidato, y `ACEPTACION.md:15` no admite esa distancia sin
declaración de reutilización con `sha_origen` y `sha_destino` (que tampoco
existe: `PRE19-I §4.2` lo deja como condición pendiente).

---

## 4. Las doce filas nuevas, clasificadas

El consolidado las dejó en `s/clasificar` y delegó la clasificación a PRE19-R y
al propietario citando `REGLAS.md:4`. `REGLAS.md:4` define P0-P3 y prohíbe
clasificar por facilidad de corregir; **no** difiere la clasificación al
propietario, y `INVENTARIO.md:20` pide que la matriz de PRE19 ya esté clasificada
(obligatorio / opcional / no aplicable / bloqueado). Clasifico yo; la severidad
P0-P3 queda propuesta y el propietario puede subirla, no ignorarla.

| fila | clase | prio | motivo de la clasificación |
|---|---|---|---|
| `N-01` | defecto (documental) | **P1** |tes del producto y ese documento es la fuente de tolerancias (`PRE19-F §4.4`): usarlo hoy invalida C19 |
| `N-02` | automatización | **P1** | `REGLAS.md:8` exige registro por corrida (SHA, entorno, código, horas, autor, revisor). Sin eso ninguna evidencia de C19-C24 es admisible. **En `354131f` ya está cerrado por 622** |
| `N-03` | defecto | **P1** | escribe los tres archivos reales del jugador y restituye con `File.WriteAllText` (`SelfTest.Screens.cs:146,780,1974`). `C21.md:6` exige aislamiento real antes de provocar fallos: **bloquea `C21-B`** |
| `N-04` | cobertura | **P1** | `.bak` de una generación y **cero** lectores (`PlayerFile.cs:39,112,121,131`; sólo existen comprobaciones en `Editor.cs:1117-1119`, `:1247` y `SelfTest.Save.cs:582`). «Recuperable» es manual; `ACEPTACION.md:22` no admite deuda sin resolver o aceptar |
| `N-05` | **bloqueo** | **P1** | `C24.md:6` exige «preset real»; el árbol no tiene `export_presets.cfg`. `C24-A` no puede empezar |
| `N-06` | decisión | **P1** | C19 no puede presentar `e = 0` como equivalencia sin fila (`PRE19-F §4`, bloqueo 2). **Solapa con `R17`** (§5) |
| `N-07` | defecto | **P2** | `CelestialBody.cs:196` divide por `r²` sin la guarda de `:205-208`. No alcanza al paso (usa `GravityAt`, `FlightSimulator.cs:419`): sólo la consulta suelta |
| `N-08` | cobertura | **P2** | `partida.json` con versión futura aplica mundo y tutoriales antes del rechazo (`SaveGame.cs:843,944`; `Main.cs:229,232,241-247`). No hay pérdida de datos |
| `N-09` | defecto | **P2** | `GameSettingsStore.cs:64` sólo atrapa `IOException`. `UnauthorizedAccessException` sale del arranque (`GameFlow.cs:169`), pero exige un estado de permisos anómalo: si se reproduce en una instalación normal, sube a **P1** por «bloqueo de flujo esencial» (`REGLAS.md:4`) |
| `N-10` | decisión | **P3** | `piezas.json` con lector, escritor y ningún llamador de producción. Es higiene de formato, sin comportamiento observable |
| `N-11` | deuda heredada | **P1** | `ACEPTACION.md:22` exige `RESUELTA` con evidencia o `ACEPTADA_EXPRESAMENTE` con autorización; hoy no hay ni registro de la corrida. **Bloquea el cierre de C24** |
| `N-12` | automatización | **P1** | `ACEPTACION.md:8` exige pausar el supervisor y registrar ID y forma de reanudar; `automation.list` devuelve vacío y el `aut_` sólo aparece en `COLA-UNIDADES.md:400`. **Bloquea el cierre de C24** |

Reparto propuesto: **8 P1, 3 P2, 1 P3**; ninguna P0 (ninguna implica pérdida de
datos ya ocurrida ni bloqueo de un flujo que hoy se ejerza en producción).

---

## 5. Duplicados que el consolidado no declaró

Su regla de deduplicación (`PRE19-I:40-44`) declara dos pares: `R07`/`R41` y
`R32`/`R34`-`R35`. Hay tres más, y uno de ellos se cita a sí mismo:

| par | por qué es el mismo código | evidencia |
|---|---|---|
| `R37` ↔ `N-02` | `R37` dice «falta persistir cada corrida (**T-N02**)» y `N-02` es esa misma falta. Dos filas, dos tareas, un defecto | `pre19-matriz.csv:38` contra `:49` |
| `R17` ↔ `N-06` | la restitución `e = 0` sin fila de especificación es `D-09`, y `N-06` la enumera junto a `D-04` y `D-10` | `:18` contra `:53`; `PRE19-F.md:181-187` |
| `R43` ↔ `N-09` | «`Load` no atrapa `UnauthorizedAccessException`» es literal en las dos | `:44` contra `:56`; `PRE19-P.md:132,315` |

Los tres son de la misma clase que el par que ya se declaró; no invalidan la
matriz, pero **la cuenta de «58 filas» no es 58 deudas**. Si se acepta, quedan
55 hallazgos distintos (44 `R` + `615` + `173` + 12 `N` − 3 duplicados).

---

## 6. Riesgos P0/P1 sin tarea ni bloqueo

El paquete exige, para cada fila P0/P1, una tarea o un bloqueo. La tabla de
trazabilidad `PRE19-I §8` cubre `R09`, `R16`, `R18`, `R25`, `R20`, `R32`,
`R34`, `R35`, `R44`, `R36`, `R38`, `615`, `173` y las doce `N`. **Once filas
P0/P1 quedan fuera:**

| fila | prio | qué tiene hoy | qué le falta |
|---|---|---|---|
| `R02` | P1 | campaña `C-05` | la campaña **no es una tarea**: `TAREAS.json` tiene 29 IDs y ninguno es `C-xx` |
| `R03` | P1 | campaña `C-04` | ídem |
| `R04` | P1 | campaña `C-03` | ídem |
| `R05` | P1 | campaña `C-09` | ídem |
| `R07` | **P0** | campaña `C-12` | ídem. **Un P0 con una etiqueta de campaña y nada más** |
| `R08` | P1 | campaña `C-07` | ídem |
| `R12` | **P0** | «oráculo documentado» | no dice qué se hace ni cuándo |
| `R13` | **P0** | «oráculo documentado» | ídem |
| `R14` | P1 | «oráculo documentado» | ídem |
| `R21` | P1 | `T-C14-14` existe en `PRE19-E:75` | no figura en `§8`; la traza se rompe entre dos documentos |
| `R43` | P1 | **nada** | sin tarea, sin bloqueo, sin campaña |

`REGLAS.md:5` («No permitir P0/P1 abiertos al cierre») hace de esto una condición
de cierre, no una preferencia de formato.

---

## 7. Las once decisiones

`D-1`…`D-11` son once secciones. **Nueve son decisiones** con tabla de opciones y
consecuencias, y todas con `**Recomendación:**`: `D-1`, `D-2`, `D-4`, `D-6`,
`D-7`, `D-8`, `D-9`, `D-10`, `D-11`. **Ninguna está marcada como tomada**, y la
recomendación no se presenta como decisión: eso cumple el paquete.

Dos no son decisiones:

- **`D-3`** (`PRE19-I:247-282`) no tiene opciones ni consecuencias porque su
  contenido es un **hallazgo verificado**, no una elección: el catálogo coincide
  12/12. Comprobado aquí en tres de las doce filas: `PartCatalog.cs:90`
  (`probe_core` 3.0), `:150`/`:151` (`tank_2x8` 5.00/45.00), `:318`
  (`strut_1x1` 0.05). El hallazgo es correcto. Pero al cerrar `R09` «por
  medición» **retira del propietario una decisión que estaba en su tabla**
  (`R09` es clase `decision` y pasa a `cerrada por medicion`), y la decisión
  residual que sí queda —qué fila de referencia en las cuatro piezas con
  variantes— se entrega **sólo como recomendación, sin opciones ni
  consecuencias**. Es el único punto donde el informe ocupa el lugar del
  propietario, y es de forma, no de fondo: la variante que el catálogo ya usa es
  verificable y no cambia masas.
- **`D-5`** (`:301-306`) declara «No hay nada que decidir aquí» y mantiene 173
  APLAZADA, que es lo que pide el propietario (`TODO.md:307`,
  `ACEPTACION.md:16`). Correcto, pero no es una decisión.

Efecto neto sobre la cuenta: **el inventario no tiene once decisiones, tiene
nueve**, y una de ellas (`D-3`) necesita volver a la tabla del propietario como
elección menor explícita si se quiere conservar la trazabilidad de `R09`.

---

## 8. Huecos y exclusiones

### 8.1 Criterios congelados: medibles, sin aprobación

Los siete bloques (`§6.1`…`§6.7`) son medibles: cada uno tiene condición, unidad
implícita y fuente. **No hay ningún umbral inventado**: `120 s` por escena sale
de `verify.ps1:141`; `1000/FPS` de `C20.md:6`; `nave_px > 0`, `tapada=False`,
`mapa_banda=True` de `C23.md:19`; el reparto de opciones de `D-1` de
`PRE19-P.md:36`. Las dos objeciones son de forma:

1. **`INVENTARIO.md:21` exige, por criterio congelado, «métrica, unidad,
   objetivo/tolerancia, condiciones, justificación, fuente, autor y
   aprobación».** Las tablas de `§6` tienen fuente y justificación; **no tienen
   autor ni aprobación**, y `C19.md:15` pide la tolerancia «congelada y
   aprobada». Están congeladas, no aprobadas.
2. **«Tres repeticiones» se publica como criterio congelado** (`§6.3`) y
   `C20.md:8` lo rotula **«Propuesta experimental: tres repeticiones como punto
   de partida, ampliar si dispersión impide concluir»**. Presentar una propuesta
   experimental como criterio congelado es la única elevación de rango del
   documento; el texto del ciclo no fija ese número como umbral.

### 8.2 Módulos sin estado conocido: `Git` y `Motor`

`INVENTARIO.md:4-15` fija diez áreas con evidencia obligatoria. Ocho tienen
estado medido en los seis documentos. Dos no:

| área | qué exige `INVENTARIO.md` | qué hay |
|---|---|---|
| **Git** (`:6`) | «raíz, SHA, rama, estado, worktrees, submódulos y LFS» | **nada**: ningún documento registra `rev-parse --show-toplevel`, `HEAD`, `branch`, `status`, `worktree list` ni `ls-files`. `PRE19-E:5` declara explícitamente que no se usó `git`; `PRE19-I:17-21` admite que el SHA no se verificó. Es el área que `ACEPTACION.md:15` exige para PRE19 |
| **Motor** (`:8`) | «ejecutable Godot, edición.NET, versión, project.godot, renderer, presets/templates» | versión (`4.7.2 mono console`, leída de una ruta, no de `godot --version`), ausencia de preset (`N-05`). **Falta el renderer**: `game/project.godot:32` declara `renderer/rendering_method="gl_compatibility"` y ningún informe lo dice. **Faltan las plantillas** de exportación de la misma versión, que `C24.md:6` exige confirmar. No hay salida de `godot --version` ni de `--help` en ninguno de los seis documentos (`0` coincidencias) |

Consecuencia concreta: `C20.md:6` ordena «Registrar … renderer» y hoy no está
registrado; `C24.md:6` exige «templates de la misma versión Godot.NET» y hoy no
está verificado. `gl_compatibility` no es un detalle: es el backend de
compatibilidad, y condiciona cualquier expectativa de GPU en C20 y C23 sobre una
Iris Xe integrada (`PRE19-M.md:27-29`).

### 8.3 La exclusión sin justificar

**Foco, navegación por teclado y entrada real.** `C23.md:6` los pone en la capa
**automática** («recorridos UI, **foco/teclado**, botones…») y `C23.md:7` los
repite en la heurística XAG («foco, navegación, input»). `PRE19-J.md:440` mide
que no se probaron («Navegación por teclado en menú y hub (no hay manejo
explícito: `Menu.cs` y `Hub.cs` no implementan `_Input`), gamepad, IME,
repetición de tecla»). `PRE19-I §6.6` **no los convierte en requisito ni los
excluye con razón**: simplemente no aparecen. Un requisito obligatorio de C23
que no es ni criterio ni exclusión justificada es un hueco de la puerta, no una
omisión menor.

Segunda exclusión incompleta, de menor rango: `INVENTARIO.md:22` manda «validar
aislamiento de worktrees, `.godot`, `bin/obj`, temporales, `user://`, **puertos**
y salidas». `§7.2` cubre `user://` y la ventana exclusiva; `bin/obj`, `.godot` y
**puertos** no se mencionan ni se excluyen.

---

## 9. Línea base reproducida

Ejecutado desde `<repo>-worktrees\ors-pre19-r`, con ruta absoluta al
`.csproj`, en primer plano, sin Godot vivo antes ni después
(`Get-Process Godot*` → `0`).

### 9.1 Suite del núcleo

`text
$ dotnet test <repo>-worktrees\ors-pre19-r\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Ors.Core.Tests -> <repo>-worktrees\ors-pre19-r\tests\Ors.Core.Tests\bin\Debug\net8.0\Ors.Core.Tests.dll
Correctas! - Con error:     0, Superado:  1174, Omitido:     0, Total:  1174, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Coincide con la cifra del inventario (1174 casos, 0 omitidas) y con el
`warning xUnit2013` preexistente que declara `PRE19-M.md:172`
(`TelemetryTests.cs(232,9)`).

### 9.2 Cobertura por mutación

`text
$ pwsh -NoProfile -File <repo>-worktrees\ors-pre19-r\tools\cobertura-mutacion.ps1
   suites:  155
   pruebas (filas de --list-tests): 1174
   suites con auditoria: 155 / 155
   suites sin auditoria: 0
   pruebas auditadas: 470 de 1174 (40,0 %)
   veredictos (filas): muerde 756 | diente corto 8 | no muerde 23 | sin clasificar 10
== Huecos declarados (filas con veredicto distinto de 'muerde'): 41
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
== Huecos abiertos (0)
   470 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditoria = 1174   [OK]
== Filas no resueltas: 13
== Filas sin prueba concreta (no cuentan): 36
`

Coincide exactamente con la fila `R36` de la matriz y con `PRE19-E:109`: **797
filas** (756+8+23+10), 0 huecos abiertos, 13 no resueltas, 36 sin prueba
concreta. Las cifras del inventario que dependen del script **se reproducen**;
las que dependen de una escena no se corrieron (§10).

### 9.3 Conteo de `game/Scripts`

`text
81a5e9c files=37 total=31196 nonempty=27064
354131f files=37 total=31218 nonempty=27085
`

El consolidado corrigió bien la cifra para `81a5e9c` y la cifra ya venció para
`354131f` (21 líneas no vacías de `817072c`). La cita de `R32` hay que mudarla a
`27 085` o a «27 064 en `81a5e9c`».

---

## 10. Qué no se pudo verificar

1. **El SHA de los cinco worktrees por `rev-parse`.** Los directorios no existen
   (§3.1). Sustituido por padre común `81a5e9c`, que demuestra lo que se quería
   demostrar para los cinco, y **no** demuestra nada sobre `master`.
2. **El SHA aceptado de C18.** `PRE19-E:46` dice `85d5ae0` y que el cierre se
   cita sobre `b175fbb`; no abrí `C18QUATER-VALIDACION.md` ni verifiqué el
   linaje de esa aceptación. `ACEPTACION.md:15` pide «SHA inventariado y SHA de
   C18»: el segundo sigue sin comprobar en esta revisión.
3. **`--perf-test`.** Prohibido en este encargo (una ventana por sesión). No se
   verificaron el `1,61 s`, el `digest=1713c240` ni las nueve métricas de
   `PRE19-M §5`.
4. **Las cifras de hardware de `PRE19-M §1`.** No se consultó WMI; se citan, no
   se re-midieron.
5. **Las doce filas de `R09`.** Verifiqué tres (`PartCatalog.cs:90,150,151,318`);
   las otras nueve se aceptan del inventario.
6. **La medición de ventana de C08** y todo lo que dependa de observación humana:
   no es reproducible desde este árbol.
7. **El cronómetro de `dotnet test`.** El inventario declara 3,87-6,24 s de reloj
   en tres corridas; hice una sola, sin cronometrar el proceso: lo que reproduje
   es el recuento (1174/0/0), no la dispersión.

---

## Key Learnings

- **El inventario es verdadero y ya está vencido.** Cinco cierres posteriores a
  la consolidación (`615`, `621`, `622`, `625`) cerraron filas que la matriz
  publica abiertas; el defecto no es de lectura sino de no fijar el SHA antes de
  leer, que es exactamente lo que `ACEPTACION.md:15` pide y lo único que el
  consolidado admitió no haber hecho.
- **La auditoría encontró antes el árbol que los números.** `game/` pasó de
  27 064 a 27 085 líneas no vacías, y `verify.ps1` movió sus citas de `:121` a
  `:141` y de `:197-243` a `:233-279`: una cita de línea sin SHA no es evidencia,
  es una fecha.
- **Las dos áreas sin estado son las que gobiernan la puerta.** Sin área `Git` no
  hay SHA inventariado (`ACEPTACION.md:15`); sin renderer ni plantillas no hay
  C20 ni C24 (`C20.md:6`, `C24.md:6`). El inventario midió lo difícil y dejó sin
  medir lo que se resuelve con dos comandos.
