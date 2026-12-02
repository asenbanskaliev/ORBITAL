# C18-bis — validación final con otro auditor (ítem 602)

Auditoría independiente: quien escribe **no participó de ninguna unidad de esta fase** —ni del
596, ni del 597, ni del 598, ni del 599, ni del 600, ni del 601— y **no modificó** código,
pruebas, `TODO.md`, `tools/` ni `analisis/c00a/`. Los únicos archivos escritos son este informe y
nada más. Lectura previa obligatoria: `analisis/CONTRATO-HANDOFF.md`,
`analisis/C18-VALIDACION.md` (veredicto del 596 y sus reservas H1/H2/H3) y
`analisis/C00A-P1-DUENO.md` (las once filas P1).

- **Fecha**: 01/12/2026.
- **Entorno**: Windows 11 (`10.0.26200`), Intel Core i7-1165G7,.NET SDK `10.0.301` (proyecto
  `net8.0`), Godot `4.7.2` mono en
  `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\`.
- **Árbol de trabajo**: `<repo>-worktrees\ors-c18bis`, rama `feat/c18bis`.

## 0. SHA auditado, y una diferencia que hay que declarar antes de todo

El encargo dice que el árbol está en **`bf95411`** y que ese commit publica `1152/149/28/149 de
149/452/0`. El worktree **no está en `bf95411`**: está en **`0d1d65b`** (`docs: abrir el 601 y el
602`), tres commits por detrás de `master` (`bf95411` = `docs: cerrar el 601`).

`text
$ git rev-parse HEAD
0d1d65bcaf2d1c4f4008c5b228ebda6cf8006b56
$ git rev-list --count bf95411..HEAD
0
$ git diff --stat bf95411 HEAD
 ARQUITECTURA.md | 2 +-   ESTADO.md | 33 +++---   PLAN.md | 8 ++--
 PRUEBAS.md | 23 +++---   README.md | 6 +--   TODO.md | 2 +-
 analisis/AUDITORIAS-POR-MUTACION.md | 34 +++---
$ git diff --stat bf95411 HEAD -- src tests game tools
(vacío)
`

La diferencia son **siete documentos**: código, pruebas, `game/` y `tools/` son **byte a byte los
mismos** en los dos commits. Por eso la línea base se midió en el worktree (`0d1d65b`) y las cifras
publicadas se compararon contra los documentos de `bf95411`, leídos con `git show` (solo lectura).
**Consecuencia práctica**: el `TODO.md` de este worktree todavía tiene el 601 en `[ ]` y publica
`1049/126` en su bloque de verificación; el de `bf95411` lo tiene en `[x]` y queda con **una sola
fila abierta, la 602**. No es un defecto del producto: es el estado de la rama, y se declara porque
quien lea este informe en el worktree va a encontrar los documentos viejos.

## 1. Línea base (SHA por contenido `bf95411`, medido en `0d1d65b`)

Cada comando, una vez, en primer plano, con ruta absoluta al `.csproj`/`.slnx` del worktree.

| # | comando | resultado literal | duración |
|---|---|---|---|
| 1 | `dotnet build <repo>-worktrees\ors-c18bis\Ors.slnx` | `Compilación correcta.` / `1 Advertencia(s)` / `0 Errores` (`warning xUnit2013` en `TelemetryTests.cs(232,9)`); deja `game\.godot\mono\temp\bin\Debug\Ors.Game.dll` (628 736 B) | 3,94 s |
| 2 | `dotnet test C:\...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build` | `Correctas! - Con error:     0, Superado:  1152, Omitido:     0, Total:  1152, Duración: 1 s - Ors.Core.Tests.dll (net8.0)` | 4,07 s |
| 3 | ídem `--list-tests` | **1152** líneas de caso; agrupadas por el cuarto segmento, **149** suites | 1,35 s |
| 4 | `pwsh -NoProfile -File C:\...\tools\verify.ps1` | `[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.` (código 0); 28 filas `OK / 0`; `readme: 28 verificaciones sin ventana, coincide con las escenas`; `mixedtest: 35 secciones prometidas y todas impresas` | 24,92 s |
| 5 | `pwsh -NoProfile -File C:\...\tools\cobertura-mutacion.ps1 -ListaTests <captura del punto 3>` | `suites:  149` / `pruebas (filas de --list-tests): 1152` / `suites con auditoria: 149 / 149` / `suites sin auditoria: 0` / `pruebas auditadas: 452 de 1152 (39,2 %)` / `filas de hueco: 41  ->  abiertas 0 | cerradas despues 41` / `452 auditadas + 700 en suites auditadas sin auditar + 0 en suites sin auditar = 1152   [OK]` (código 0) | 8,21 s |
| 6 | `pwsh -NoProfile -File C:\...\tools\verify.ps1 -ListarEscenas` | **28** líneas, de `--autotest` a `--f9-test` | 0,7 s |

**Omitidas: 0.** Ningún `Skip` en la corrida. Las seis cifras del encargo —1152 casos, 149 suites,
28 escenas, `149/149` suites auditadas, `452/1152` (39,2 %), 0 huecos— **coinciden con el runner**.

## 2. Los tres hallazgos del 596

| hallazgo | qué pedía | qué se hizo | verificación de este auditor | veredicto |
|---|---|---|---|---|
| **H1** (P2) la nave no se dibuja y hay `ERROR:` de triangulación | umbral sub-píxel en el renderer y una comprobación que lo delate | `598`: `MinPartSidePixels = 1.0f`, punto de 3 px y `DRAWTEST` dentro de `--color-test` | **Diferencial en ventana real**, misma escena y misma tecla `F6`: código anterior (`f9c4a34`, copia en `%TEMP%`) → **6680** líneas `ERROR: Invalid polygon data, triangulation failed.` con traza `WorldRenderer.DrawFlight` (`:189`) ← `_Draw` (`:161`) y **la nave no aparece** en `32-prefix-orbita.png`; código de hoy → **0** líneas de `ERROR:` en `log-file` y en `stdout`, y **la nave se ve como punto** (`31-orbita-stdout.png`, altura 98,45 km; y en la puerta `orbita_centrado=True`). `DRAWTEST` de la puerta: `orbita_piezas=0 orbita_puntos=1 orbita_centrado=True lado_minimo=1... ok=True` | **cerrado** |
| **H2** (P1) celda finita `1e160` → inercia `∞` | que la celda no solo sea finita: su cuadrado y el producto con la masa | `597`: `PartCell.MaxCoordinate = 1e150` y `ErrorOf(x, y, masa)` que además comprueba `masa * (x²+y²)` | **Reproducción ejecutable** del caso del 596: `H2 1e160 (informe 596): RECHAZADA  La pieza 'engine_hawk' tiene una celda cuyo cuadrado ya no es un numero finito.` Una celda de `1e150` sola se acepta con inercia `2,98e300` (finita: la regla es representabilidad, no realismo) | **cerrado para el caso del informe**; queda un residuo de la misma familia → §5 |
| **H3** (P1) cifras vencidas | que las cifras vivas coincidan con su comando | `601`: `ESTADO.md`, `PRUEBAS.md`, `PLAN.md`, `README.md`, `ARQUITECTURA.md` y `analisis/AUDITORIAS-POR-MUTACION.md` | Las cinco cifras medidas en esta corrida coinciden con los documentos de `bf95411`: `ESTADO.md:37,39,43,44`, `PRUEBAS.md:23,30,671`, `README.md:115`, `PLAN.md:50,53,447`, `ARQUITECTURA.md:299`, `AUDITORIAS-POR-MUTACION.md:114,115,117,119`. En los cinco documentos de cifras ya no queda ningún `1148/148/27`; lo que queda con esas cifras son registros fechados (ítems 594/599/601 de `TODO.md`, `C18-VALIDACION.md`, `analisis/cambios/*`) y el material de `analisis/c00a/` (§6.3) | **cerrado** |

## 3. Las once filas P1 del 599

`analisis/C00A-P1-DUENO.md:44-58` tiene una fila por cada una y una decisión explícita. Se cruzó
cada destino contra `analisis/c00a/plan-tareas.json` (46 tareas):

| riesgo | destino escrito en el 599 | comprobación contra el plan | estado real hoy |
|---|---|---|---|
| **R06** | tarea `T-C15-01` (fuzz de `sistema.json`) | existe, `tecnica=fuzz`, `dependencias=[]` → accionable | **abierta**: no existe la campaña |
| **R09** | decisión del propietario; después `T-C14-07` | existe (`tecnica=dato`, sin dependencias) | **abierta**: espera decisión sobre las 12 divergencias |
| **R10** | tarea `T-C15-02` (rejillas aleatorias) | existe, sin dependencias | **abierta**: no existe la campaña |
| **R11** | tarea `T-C14-08` (matriz estado × acción) | existe, sin dependencias | **abierta** |
| **R17** | tarea `T-C14-13` (momento y restitución) | existe, sin dependencias | **abierta** |
| **R23** | tarea `T-C14-16` (conservación de fondos) | existe, sin dependencias | **abierta** |
| **R29** | tarea `T-C14-18` (claves de `game/` contra la tabla) | existe, sin dependencias | **abierta** |
| **R34** | bloqueo por `T-C13-05 / R32` | `T-C13-07` declara `dependencias=[T-C13-05]` | **bloqueo real** |
| **R35** | bloqueo por `T-C13-05 / R32` | `T-C13-08` declara `dependencias=[T-C13-05]` | **bloqueo real** |
| **R37** | tarea `T-C16-04` (pruebas del propio `verify.ps1`) | existe, sin dependencias | **abierta** |
| **R44** | bloqueo por `T-C13-03 / R20` | `T-C14-20` declara `dependencias=[T-C13-03]` | **bloqueo real** |

**Las once tienen destino y los tres bloqueos citan su dependencia real** (`R34`/`R35` tras
`T-C13-05`, que es `R32`; `R44` tras `T-C13-03`, que es `R20`). Lo que esto **no** hace es cerrar
siete de ellas: su destino es una tarea **candidata** (`estado=candidata`) que nadie ejecutó, así
que el hueco que describen sigue existiendo hoy. Se declara en el veredicto.

## 4. Campañas a 500 casos (semillas fijas)

Los topes son constantes compiladas, así que se copió el árbol a
`%TEMP%\opencode\c18bis-campana` (sin `.git`, `bin`, `obj`, `.godot`) y se editó **solo la copia**:
`Samples` 100 → 500 en las ocho suites que lo declaran, `InteriorPoints` 400 → 500 en
`PropertyAtmosphereTests`, el bucle de umbral `i < 100` → `i < 500` en `PropertyThermalTests` y
`CasesPerCampaign` 100 → 500 en `FuzzCorpus`. **Las semillas no se tocaron.** El worktree quedó
sin cambios por las campañas (lo único nuevo es este informe). Build de la copia: `0 Errores`, 3,35 s.

Propiedades:

| suite | semilla | casos | duración del runner | resultado |
|---|---|---|---|---|
| `PropertyOrbitTests` | 20261201 / 20261202 | 500 | 185 ms | verde (2) |
| `PropertyIntegratorTests` | 20261203 / 20261204 / 20261205 | 500 + 20 derivas × 4000 pasos | 89 ms | verde (3) |
| `PropertyGravityTests` | — (dominio exhaustivo) | 40 cuerpos × 5 × 3 | 16 ms | verde (2) |
| `PropertyAtmosphereTests` | — (malla) | 500 puntos | 20 ms | verde (2) |
| `PropertyCoRotationTests` | 20261206 | 500 | 20 ms | verde (2) |
| `PropertyAeroTests` | 20261207 / 20261208 (y `ShapeSeed + 1` = 20261208) | 500 | 20 ms | verde (3) |
| `PropertyThermalTests` | — (bucle de umbral) | 500 | 10 ms | verde (3) |
| `PropertyInertiaTests` | 20261209 / 20261210 | 500 | 840 ms | verde (3) |
| `PropertyLimitsTests` | 20261210 / 20261212 | 500 | 11 ms | verde (3) |
| `PropertyTransferTests` | 20261213 | 500 | 25 ms | verde (2) |

Entradas (semilla 20261201, `CasesPerCampaign = 500`, tope de 1 MiB por caso):

| suite | casos | duración | resultado |
|---|---|---|---|
| `FuzzSaveGameTests` | 500 × 3 campañas | 332 ms | verde (12) |
| `FuzzPartLibraryTests` | 500 | 148 ms | verde (4) |
| `FuzzVesselDesignTests` | 500 | 124 ms | verde (6) |
| `FuzzCareerTests` | 500 × 2 lectores | 95 ms | verde (3) |
| `FuzzKeyBindingsTests` | 500 | 2 s | verde (2) |
| `FuzzChallengeProgressTests` | 500 | 74 ms | verde (2) |
| `FuzzGameSettingsTests` | 500 | 80 ms | verde (2) |

**Ninguna falló**: 17 suites, `Con error: 0` en todas. **No hay P0 por campañas.** Coste total de
reloj de pared de las diecisiete corridas: ~31 s (peor caso `FuzzKeyBindingsTests`, 3,95 s).

## 5. Pasada de ventana real

Tres sesiones, **una escena por vez en toda la máquina** (`Get-Process Godot*` vacío antes de cada
una y vacío al terminar); ninguna `--headless`; todas con tope (`--quit-after`). Los archivos del
jugador se apartaron con hash antes de la primera y se devolvieron al final.

**Sesión A — descenso, aterrizaje y guardado con respaldo (una sola sesión).** Menú → *Continuar
partida* con una `partida.json` sembrada (cápsula + 3 paracaídas, 300 m sobre suelo seco, 9 m/s
relativos a la superficie). Sin entrada alguna el vuelo baja solo:

`text
inicio:  Altura 289,7 m · Descenso 4 m/s terminal 4 m/s · Paracaidas: 3 desplegados area efectiva 18,00 m2 apertura total
final:   Altura 0,0 m · Velocidad 0 m/s (vertical 0 horizontal 0) · Modo apoyada · Combustible 0,00 t masa 5,20 t
         sin linea IMPACT · nave dibujada en pantalla (capsula y campana del paracaidas)
`

Guardado con respaldo (`F5`, `T` —subir el warp—, `F5`):

`text
tras F5 (1):   partida.json 1904 B 66F46C4CFEC54CFD 18:38:02 | partida.json.bak 1715 B 763E4DD947D255A2 18:36:06
tras F5 (2):   partida.json 1904 B E82C8851FB2B5E33 18:38:08 | partida.json.bak 1904 B 66F46C4CFEC54CFD 18:38:02
`

El respaldo es **la versión inmediatamente anterior** y el vivo es distinto: la cadena funciona.
Después, `F6` (salto a órbita de 100 km) en la misma sesión: la nave pasa a **punto visible en el
centro** (altura 98,43 km, órbita circular 100 × 100 km).

**Sesión B — instrumento de `ERROR:` en ventana.** `Godot_…_console.exe` (sin `--headless`) sobre
`res://Scenes/Main.tscn`, `--quit-after 1200`, `--log-file`: `F6` a los 6 s. Resultado:
`lineas_logfile=3`, `lineas_ERROR_logfile=0`, `lineas_triangulacion=0`, y captura con el punto de
la nave. (Godot no escribe el log de juego en la ventana salvo con `--log-file`; el `godot.log`
normal solo tiene las tres líneas de arranque, así que **ese archivo no sirve como instrumento** y
no se usó como prueba.)

**Sesión C — el mismo instrumento contra el código anterior** (`f9c4a34`, padre del `598`, en una
copia de `git archive` en `%TEMP%`, compilada aparte): misma escena, mismo `F6`, mismo tope →
`lineas_logfile=80163`, `lineas_ERROR_logfile=6680`, `lineas_triangulacion=6680`, y la captura
**sin nave**. Esto es lo que convierte el «0» de la sesión B en evidencia: el instrumento ve el
defecto cuando está y no ve nada cuando no está.

Archivos del jugador, restaurados con hash verificado (los siete iguales al respaldo inicial):

`text
ajustes.json D364B66D8C0C24E9   ajustes.json.bak 6E34526EB15BBCBF   carrera.json C9EEEFA527B18ED6
desafios.json 3735EEF0E426F237  partida.json CBA20AFB298A62CA       sistema.json 2A9B166EE4308917
sistema.json.bak 2A9B166EE4308917
`

Dos artefactos que crearon las sesiones (`partida.json.bak` y `desafios.json.bak`) **no
existían antes**; se apartaron a `%TEMP%\opencode\c18bis-artefactos-sesion\` en vez de borrarlos.
`Get-Process Godot*` al cerrar: **0 procesos**.

## 6. Revisión adversarial de lo que cambió en la fase

### 6.1 Hallazgo nuevo · P1 · La guarda de la celda acota cada término de la inercia, no la suma

`PartCell.ErrorOf` (`src/Ors.Core/Parts/PartCell.cs:68-73`) comprueba que **el producto de una
pieza** `masa * (x² + y²)` sea finito. La inercia que se guarda es **la suma** de esos términos
(`src/Ors.Core/Parts/Vessel.cs:553`: `inertia += own + m * distanceSqr;`), y la distancia que
multiplica es la del **centro de masa** (`:552`), no la de la celda contra el origen que la guarda
mide. Con dos piezas en celdas opuestas cada término pasa la puerta y la suma desborda.

Sonda ejecutable contra `Ors.Core` del árbol auditado (proyecto de scratch en
`%TEMP%\opencode\c18bis-probe`, `ProjectReference` absoluto):

`text
H2 1e160 (informe 596): RECHAZADA... cuyo cuadrado ya no es un numero finito.
Resta: +-1e150 masa 1e8: ACEPTADA  masa=200000018 inercia=∞
    inercia finita=False masa finita=True
    reguardada: 1202 bytes
Resta: +-1e150 masa 1e9: RECHAZADA... con la masa de la pieza, desborda la inercia
`

Es la misma familia que H2 y por eso se califica igual: **P1**, no P0, porque el estado sigue
finito y el archivo se vuelve a guardar. La entrada es un archivo fabricado (`DryMass = 1e8` pasa
`ScaledNumbers.ErrorOf`, que solo exige finito y no negativo; dos celdas `±1e150` pasan
`PartCell`), no un diseño real. **No se corrige acá**: se declara, y mueve el veredicto.

### 6.2 Lo que se revisó y no tiene defecto

- `WorldRenderer` (`game/Scripts/WorldRenderer.cs:521-561`, `:641-649`, `:670-676`): el umbral se
  mide con el lado menor real del cuadrilátero (`ShortSideOf` toma 0-1 y 0-3, y el cuadrilátero es
  un rectángulo), el `continue` está antes de `DrawColoredPolygon` y el punto se dibuja una vez por
  nave con `shrunk` local. El escombro sigue el mismo umbral. `_partMarks` y `_vesselDots` se
  limpian solo en la nave activa, así que una nave de la flota no pisa lo que ve el jugador.
- `PartCell` (`:54-76`) y sus dos llamadores (`SaveGame.cs:1121`, `VesselDesignStore.cs:151`): un
  solo dueño para las dos rutas, y la comprobación ocurre **después** de cargar el combustible
  (`part.CurrentMass`), que es la masa que la inercia multiplica. La cota `1e150` sale del rango de
  `double` (√`1,797e308` = `1,34e154`), no de un número de juego.
- `PlayerFile.Write` (`src/Ors.Core/Persistence/PlayerFile.cs:51-135`): temporal en el mismo
  directorio, `WriteThrough` + `Flush(flushToDisk)`, `File.Replace` con respaldo, rama sin
  reemplazo atómico que aparta el anterior **antes** de mover el temporal y lo restituye si el
  segundo `Move` falla; el temporal se descarta sin tapar la excepción; UTF-8 sin BOM.
- `SaveSlotService` (`src/Ors.Core/Persistence/SaveSlotService.cs:26-49`): la frontera `> 1` es una
  sola función, la usan la escena y `SaveSlotTests`, y la sesión A la ejerció en la dirección de
  una nave (partida individual de 1904 B, no el sobre).

### 6.3 Observaciones menores (no defecto de producto)

- `analisis/c00a/herramientas.md:19,135` y
  hablando de **27 autotests de escena**. Es material del paquete C00a, fuera de la superficie de
  esta unidad; las cifras vivas del juego están bien. Se reporta para la pasada del padre.
- `analisis/C00A-P1-DUENO.md:18-25` publica `1148/149/148 de 149/449` porque describe el árbol de
  su unidad. Es un registro fechado, no una cifra viva.

## 7. Veredicto

**Aprobado con reservas.** No es «aprobado» porque **queda al menos un P1 confirmado y abierto**,
que es exactamente lo que el criterio literal de C18 excluye:

1. **P1 nuevo — la inercia puede quedar en `∞` aunque cada pieza pase la guarda**:
   `PartCell.cs:68-73` contra `Vessel.cs:552-553`. Sonda reproducible en §6.1. Es el mismo efecto
   que calificó H2 como P1 (estado finito, archivo re-guardable, autoridad de giro perdida).
2. **Siete P1 con destino de tarea, no con tarea cerrada**: `R06`, `R10`, `R11`, `R17`, `R23`,
   `R29` y `R37` tienen su `T-Cxx-yy` escrito y accionable (§3), pero la campaña o la prueba **no
   existe**: el hueco sigue vivo. Bajo el criterio literal, están confirmados y abiertos.
3. **Un P0 esperando decisión**: `R20` (política de versión por archivo), con `R44` bloqueada por
   él; `R25`/`R18` esperan la misma clase de decisión y `R32` es bloqueo estructural.

Lo que sí está cerrado y con evidencia ejecutable: los tres hallazgos del 596 (§2) —H1 con
diferencial en ventana real (6680 `ERROR:` antes, 0 después, nave visible como punto), H2 con el
caso del informe rechazado, H3 con las cinco cifras coincidiendo con el runner—; la línea base
completa en verde y reproducible; las campañas a 500 casos con semillas fijas sin un solo rojo; y
el guardado con respaldo ejercido en ventana con hashes.

**No se corrigió nada**: la superficie de esta unidad es el informe. El defecto de §6.1 y las siete
filas sin cerrar quedan declarados para que el propietario decida.

## 8. Lo que no se ejecutó, y por qué

1. **La campaña de mutación del 587/592** no se repitió: es un procedimiento destructivo sobre
   `src/` (mutar, recompilar, restaurar) que esta unidad no puede hacer sin tocar el árbol
   auditado. El registro del 592 ya trae sus mutaciones con SHA de restitución.
2. **La recuperación real tras un corte de energía** (el escenario que motiva `PlayerFile`) no se
   provocó. Se verificó la cadena de respaldos en la sesión A y se leyó la rama sin reemplazo
   atómico.
3. **Las 28 escenas en ventana**: se corrieron las tres que el encargo pide (descenso/aterrizaje,
   guardado y el salto a órbita) más la sesión de control contra el código anterior. Las otras 25
   solo están medidas en `--headless` dentro de `verify.ps1`.
4. **`tools/cerrar.ps1`** no se ejecutó: reescribe documentos y esta unidad no puede tocarlos.
5. **Campañas de 500 casos sobre el árbol real**: se corrieron sobre una **copia** en `%TEMP%`
   porque los topes son constantes compiladas y la superficie excluye `tests/`. Semillas idénticas;
   lo único distinto es la cantidad de casos.
6. **`FuzzSaveGameTests` con el sobre de flota** en ventana: la sesión A guardó una nave. La rama
   `> 1` nave solo está cubierta por `SAVETEST 10b` en headless.
7. **Las filas P1 del §3**: verificar que tengan destino no es ejecutarlas; ninguna de las siete
   tareas se ejecutó (no es el alcance de este ítem).
8. **Directorio de scratch que queda en disco** (fuera del worktree, lo retira el padre cuando
   quiera): `%TEMP%\opencode\c18bis-probe` (sondas), `c18bis-campana` (campañas),
   `c18bis-prefix` (copia del código anterior), `c18bis-shots` (capturas), `c18bis-jugador`
   (respaldo del jugador), `c18bis-artefactos-sesion` (dos `.bak` de sesión) y los `.ps1` de
   automatización de ventana.

## Key Learnings

- Una guarda que mide **cada término** de una magnitud derivada no cierra la puerta mientras la
  magnitud sea una **suma**: H2 se cerró para una pieza y sigue abierto para `±1e150` con masa
  grande, porque el producto individual es finito y la suma no.
- El `0` de «no hay `ERROR:`» solo es verde si se midió el mismo instrumento contra el código
  anterior: 6680 líneas antes, 0 después, misma escena y misma tecla.
- Las once filas P1 ganaron destino, no solución: siete de ellas siguen abiertas con una tarea
  candidata, y el veredicto tiene que decir esa diferencia en vez de contarla como cierre.
