# C18-quater — cuarta aceptación independiente (ítem 614)

Auditoría independiente: quien escribe **no participó de ninguna unidad de esta fase** —ni del 596,
ni del 602, ni del 610, ni del 611, ni del 612, ni del 613— y **no modificó** código, pruebas,
`TODO.md`, `tools/` ni `analisis/c00a/`. Los únicos archivos escritos son este informe y el script de
captura y las copias de scratch, todos fuera del repositorio (`%TEMP%\opencode\c18quater\`).

- **SHA auditado**: `85d5ae0f327eca9ba8cbc13a23ed029a7be50002` (`docs: abrir el 613 y el 614`).

> **Nota del ítem 650 (02/12/2026).** Las cifras `nave_px=97` y `nave_px=0` de
> este informe se midieron con la captura del viewport raíz, que en esta máquina
> devuelve el primer cuadro pintado y no se actualiza: el `97` era texto del menú
> de arranque, no píxeles de la nave. Desde el 650 la familia captura en un
> `SubViewport` propio y publica `nave_px=32` a 1280x720 y también a 1920x1080.
> Los literales de abajo se conservan como registro de aquella corrida; lo
> medido hoy está en `analisis/650-NAVE-PX.md`.
  Árbol limpio al empezar y al terminar (`git status --short` sin líneas en las dos puntas).
- **Árbol de trabajo**: `<repo>-worktrees\ors-c18quater` (worktree del 614). No se tocó
  `<repo>`.
- **Fecha**: 01/12/2026.
- **Entorno**: Windows 11 (`10.0.26200`),.NET SDK `10.0.301` (proyecto `net8.0`), Godot `4.7.2`
  mono en `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\`.

Lectura previa: `analisis/CONTRATO-HANDOFF.md`, `analisis/C18TER-VALIDACION.md` (610),
`analisis/C00A-P1-DUENO.md` (599), `analisis/C18-VALIDACION.md` (596), `analisis/cambios/612-franja-nave.md`
y `analisis/PRUEBAS-DIENTES-155.md`.

**Qué cambió desde el 610** (`git log 2e78414..HEAD`): `fc34a61` las cifras a mano de R38,
`12449e7` el recorte de la franja del HUD, `fa2a602` el cierre del 612, `85d5ae0` la apertura del
613 y del 614, y los dos merges. Diff acumulado: `ESTADO.md`, `PRUEBAS.md`, `TODO.md`,
`analisis/cambios/612-franja-nave.md`, `game/Scripts/Hud.cs`, `game/Scripts/SelfTest.Hud.cs`,
`game/Scripts/SelfTest.cs`.

---

## 1. Línea base (SHA `85d5ae0`)

Cada comando, una vez, en primer plano, con ruta absoluta al `.slnx`/`.csproj` del worktree.

| # | comando | resultado literal | duración |
|---|---|---|---|
| 1 | `dotnet build <repo>-worktrees\ors-c18quater\Ors.slnx` | `Compilación correcta.` · `1 Advertencia(s)` · `0 Errores` (`warning xUnit2013` en `TelemetryTests.cs(232,9)`) | 3,95 s (reloj de pared) |
| 2 | `dotnet test C:\...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build` | `Correctas! - Con error:     0, Superado:  1174, Omitido:     0, Total:  1174, Duración: 1 s - Ors.Core.Tests.dll (net8.0)` | 4,32 s |
| 3 | ídem `--list-tests` | `CASOS=1174`, `SUITES=155` (agrupando por el cuarto segmento del nombre completo) | no medida (recuento con `Select-String`) |
| 4 | `pwsh -NoProfile -File C:\...\tools\verify.ps1` | `[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.` (código 0); 28 filas `OK / 0`; `readme: 28 verificaciones sin ventana, coincide con las escenas`; `mixedtest: 35 secciones prometidas y todas impresas` | 32,95 s |
| 5 | `pwsh -NoProfile -File C:\...\tools\cobertura-mutacion.ps1 -ListaTests <captura del punto 3>` | ver el bloque de abajo (código 0) | 9,16 s |

`text
   suites:  155
   pruebas (filas de --list-tests): 1174
   suites con auditoria: 155 / 155
   suites sin auditoria: 0
   pruebas auditadas: 470 de 1174 (40,0 %)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   470 auditadas + 704 en suites auditadas sin auditar + 0 en suites sin auditar = 1174   [OK]
Filas de auditoría: 797 sobre 470 pruebas auditadas. Un mismo
== Filas no resueltas: 13
== Filas sin prueba concreta (no cuentan): 36
`

**Omitidas: 0.** Las seis cifras del encargo —1174 casos, 155 suites, 28 escenas, `155/155`,
`470/1174` (40,0 %), 0 huecos— coinciden con el runner de este árbol. Las dos líneas de cola
(`13` filas no resueltas y `36` sin prueba concreta) son las mismas que el 596, el 602 y el 610
midieron: no empeoraron, y son la mitad declarada de R36.

**Precondición de escena**: el build del punto 1 dejó
`game/.godot/mono/temp/bin/Debug/Ors.Game.dll` (`Test-Path` → `True`), que es lo que
`CONTRATO-HANDOFF.md:80-86` marca como obligatorio antes de lanzar Godot.

---

## 2. R38: las cifras a mano contra el script (ítem 611)

El script (§1) y los párrafos escritos a mano ahora dicen lo mismo. Cada cifra, contrastada una por
una, y **cada suma cerrada**:

| documento:línea | dice | el script / la medición | ¿coincide? |
|---|---|---|---|
| `ESTADO.md:44` | `155 de 155` · «las 155 suites tienen al menos una fila» · `470 de 1174` · `40,0 %` | `suites con auditoria: 155 / 155` · `suites sin auditoria: 0` · `470 de 1174 (40,0 %)` | sí |
| `ESTADO.md:86-91` | `155 de 155` es amplitud y `470 de 1174` (40,0 %) es profundidad; `704` sin fila propia | `470 + 704 = 1174`; el script informa las dos cifras | sí |
| `ESTADO.md:92-97` | las seis suites del 608 «ya tienen su fila: hoy no queda ninguna suite sin auditoría»; `797` filas sobre `470` pruebas; `0` huecos | `suites sin auditoria: 0` · `Filas de auditoría: 797 sobre 470 pruebas auditadas` · `abiertas 0` | sí |
| `ESTADO.md:100-102` | `suites sin auditoria: 0` y `470 auditadas + 704 … + 0 … = 1174 [OK]` | idéntico, literal | sí |
| `PRUEBAS.md:646-654` | «las diez viven en tres suites `Fuzz*` —`FuzzSaveGameTests` (6), `FuzzVesselDesignTests` (2), `FuzzPartLibraryTests` (2)—»; `155 / 155`; `suites sin auditoria: 0` | la tabla de `PRUEBAS.md:635-644` tiene exactamente 6+2+2 = 10 filas; el script da `155 / 155` y `0` | sí |
| `PRUEBAS.md:650-654` | las seis suites del 608 «tienen su fila en `analisis/PRUEBAS-DIENTES-155.md`» | `Select-String` sobre ese archivo: `FuzzSolarSystemTests=15`, `FuzzStructureTests=5`, `PropertyActivationZoneTests=9`, `PropertyCollisionTests=6`, `PropertyCareerFundsTests=6`, `ClavesUsadasEnElJuegoTests=6` | sí |

**Las sumas que el 610 encontró rotas, hoy cerradas:**

`text
470 + 704 + 0 = 1174      [el 610 leyó 470 + 704 + 18 = 1192]
6 + 2 + 2 = 10            [las diez pruebas aplazadas y sus tres suites]
1174 casos = 1174 superadas + 0 omitidas   (dotnet test)
28 = 25 en SelfTest.cs + --menu-test + --editor-test + --hub-test
     (Select-String 'HasFlag("--' en SelfTest.cs → 25; verify.ps1 -ListarEscenas → 28)
29 banderas únicas = 30 coincidencias - 1 repetida
     (Select-String '"--[a-z0-9-]+"' -AllMatches → 30 coincidencias, 29 únicas)
30 piezas de catálogo (Select-String '^\s+Id = "' en PartCatalog.cs → 30)
`

No queda ninguna cifra de `ESTADO.md` ni de `PRUEBAS.md` que contradiga a su comando: `38,5 %`,
`452`, `775`, `suites sin auditoria: 6` y la suma de 1192 desaparecieron del texto. **R38 queda
cerrada** por medición, no por reescritura.

**La única cifra vencida que queda en `PRUEBAS.md` es de otro ítem y ya está declarada abierta.**
`PRUEBAS.md:613` sigue diciendo «la tabla tiene 33 filas … y suma las 55 líneas de las 33 familias»,
cuando el archivo emite hoy `35` familias y `59` líneas de `HUDTEST`:

`text
Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD\.Print\(\$"HUDTEST'  → 59
familias distintas (sin contar la línea de excepción)                              → 35
`

Eso es exactamente lo que el ítem 613 tiene abierto (`TODO.md:741`, `[ ]`), con su fragmento en
`analisis/cambios/612-franja-nave.md`. Se declara **en corrección**, no como reserva de este
informe, según el encargo.

---

## 3. El P3 de la franja: la nave en el centro y el defecto del 563 (ítem 612)

**Una escena por vez en toda la máquina.** `Get-Process Godot*` estaba vacío antes de la primera
sesión y vacío después de cada una. Los siete archivos del jugador se apartaron con hash antes de la
primera corrida y se comprobaron al final (§6.4).

### 3.1 Comprobación 1 — la nave se ve en el centro de cámara, en ventana real

`--hud-test` **sin** `--headless` (framebuffer real; en `--headless` la misma familia publica
`imagen=sin_ventana`, §6.1):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-c18quater\game
  --quit-after 200000 -- --hud-test
cierre por sí sola en 2,0 s · código 0 · 0 procesos Godot antes y después

HUDTEST franja_centro ventana=1582x853 lienzo=1336x720 banda=10,6 643x445 borde_x=653 borde_y=451 centro=668,360 texto=627x429 fuera=True cubre=True
HUDTEST franja_centro ventana=1920x991 lienzo=1395x720 banda=10,6 678x445 borde_x=688 borde_y=451 centro=698,360 texto=662x429 fuera=True cubre=True
HUDTEST franja_pixeles imagen=1920x1080 caja=41 nave_px=97 banda=10,6 622x445 centro=640,360 tapada=False
HUDTEST franja_centro halo=4 ok=True
HUDTEST OK
`

Lectura: la banda **sí** baja hasta la fila del centro (`borde_y=451` contra `centro=360`), y su
borde derecho queda `668-653 = 15` px a la izquierda de la columna del centro. En la ventana viva
(1920) el borde derecho cae en `10+622 = 632` y el centro en `640`: **8 px exactos** de holgura, la
constante `CameraClearance` (`Hud.cs:236`). Los `97` píxeles de nave en la caja de 41x41 medidos
sobre la captura del viewport dicen que la nave del centro **no está tapada**.

Y en la escena real, no sólo en el autotest (`res://Scenes/Main.tscn`, ventana 1280x720 en (320,150),
captura del área de cliente):

`text
estado en la plataforma (sin teclas):   caja central 51x51 con 12 px brillantes (>180)
tras F6 (salto a órbita 100 km):        caja central 51x51 con 32 px brillantes
`

### 3.2 Comprobación 2 — el defecto del 563 no vuelve

El 563 puso la banda negra opaca detrás de la telemetría para que el disco del mapa no cruzara el
texto. Con la banda acotada, la pregunta es si el disco vuelve a pasar por debajo del texto. Dos
mediciones, las dos en ventana real:

`text
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
`

y, sobre las capturas de `Main.tscn`, el rectángulo de negro puro (`0,0,0`) que dibuja la banda:

`text
plataforma:  x 10..581   y 6..315   (texto en 18,14 + StripPadding 8 → 10,6)
órbita:      x 10..833   y 6..342
`

El disco del mapa cruza la columna en las dos (`cruce=378x137`), y la banda lo tapa: **dentro del
rectángulo de la banda no hay ni un píxel del fondo** (`10,15,25` → `0` en las dos capturas), así que
todo lo que no es negro puro es texto o su antialiasing; y el borde superior izquierdo del rectángulo
cae exactamente en `(18−8, 14−8) = (10, 6)`, que es la posición del texto menos `StripPadding`. La
banda sigue siendo **opaca** (`StripColor = Color(0,0,0)`, `Hud.cs:215`) y sigue **cubriendo el
texto** (`cubre=True` en las dos ventanas del 610). **El 563 no vuelve.**

### 3.3 El diente de la escena, verificado con mutación

El 610 midió el defecto en ventana; esta unidad comprobó que la guarda nueva **muerde**, en una copia
del árbol fuera del repositorio (`%TEMP%\opencode\c18quater\mutacion`), anulando sólo el recorte:

`text
mutación: se borra el `if (StripReachesCameraRow(viewport)) { SetText(...) }` de Hud.cs:298-301
build de la copia: 0 Errores, 4,43 s

--headless:
HUDTEST franja_centro ventana=1582x853 lienzo=1336x720 banda=10,6 800x445 borde_x=810 borde_y=451 centro=668,360 texto=784x429 fuera=False cubre=True
HUDTEST franja_centro ventana=1920x991 lienzo=1395x720 banda=10,6 800x445 borde_x=810 borde_y=451 centro=698,360 texto=784x429 fuera=False cubre=True
HUDTEST franja_centro halo=4 ok=False
HUDTEST FALLIDO                       (código 1)

con ventana:
HUDTEST franja_pixeles imagen=1920x1080 caja=41 nave_px=0 banda=10,6 800x445 centro=640,360 tapada=True
HUDTEST FALLIDO                       (código 1)
`

Sin el recorte, la banda mide 800 px de ancho y su borde derecho (810) pasa la columna del centro
(668): `fuera=False` en las dos ventanas y `nave_px=0` con `tapada=True` en la captura real. Con el
recorte, `fuera=True` y `nave_px=97`. **La guarda de geometría muerde en `--headless`** —o sea,
dentro de la puerta— y la de píxeles muerde en ventana.

---

## 4. Campañas a 500 casos (semillas fijas, ítem 4 del encargo)

Los topes son constantes **compiladas**, así que se copió el árbol a
`%TEMP%\opencode\c18quater\campana` (sin `.git`, `bin`, `obj`, `.godot`, `.codegraph`) y se editó
**sólo la copia**: `Samples` 100 → 500 en las nueve suites que lo declaran, `InteriorPoints` 400 →
500 en `PropertyAtmosphereTests`, el bucle `i < 100` → `i < 500` en `PropertyThermalTests:185` y
`CasesPerCampaign` 100 → 500 en `FuzzCorpus:27`. **Las semillas no se tocaron.** Build de la copia:
`0 Errores`, 4,04 s. El worktree quedó sin cambios (`git status --short` vacío).

| suite | semilla (en el archivo) | casos | duración del runner | resultado |
|---|---|---|---|---|
| `PropertyOrbitTests` | 20261201 / 20261202 | 500 | 108 ms | verde (2) |
| `PropertyIntegratorTests` | 20261203 / 20261204 / 20261205 | 500 | 79 ms | verde (3) |
| `PropertyGravityTests` | — (dominio exhaustivo) | 40 cuerpos × 5 ángulos | 14 ms | verde (2) |
| `PropertyAtmosphereTests` | — (malla) | 500 puntos | 18 ms | verde (2) |
| `PropertyCoRotationTests` | 20261206 | 500 | 17 ms | verde (2) |
| `PropertyAeroTests` | 20261207 / 20261208 | 500 | 18 ms | verde (3) |
| `PropertyThermalTests` | 20261211 (bucle de umbral) | 500 | 7 ms | verde (3) |
| `PropertyInertiaTests` | 20261209 | 500 | 698 ms | verde (3) |
| `PropertyLimitsTests` | 20261210 / 20261212 | 500 | 10 ms | verde (3) |
| `PropertyTransferTests` | 20261213 | 500 | 24 ms | verde (2) |
| `PropertyActivationZoneTests` | — (tabla completa, sin muestreo) | 24 celdas | 39 ms | verde (3) |
| `PropertyCollisionTests` | 20261207 | 500 | 29 ms | verde (2) |
| `PropertyCareerFundsTests` | 20261209 | 500 | 19 ms | verde (2) |
| `FuzzSaveGameTests` | 20261201 (`FuzzCorpus.Seed`) | 500 × 3 campañas | 294 ms | verde (15) |
| `FuzzPartLibraryTests` | 20261201 | 500 | 146 ms | verde (4) |
| `FuzzVesselDesignTests` | 20261201 | 500 | 170 ms | verde (7) |
| `FuzzCareerTests` | 20261201 | 500 × 2 lectores | 97 ms | verde (3) |
| `FuzzKeyBindingsTests` | 20261201 | 500 | 2 s | verde (2) |
| `FuzzChallengeProgressTests` | 20261201 | 500 | 66 ms | verde (2) |
| `FuzzGameSettingsTests` | 20261201 | 500 | 69 ms | verde (2) |
| `FuzzSolarSystemTests` | 20261201 | 500 | 130 ms | verde (7) |
| `FuzzStructureTests` | 20261201 | 500 | 87 ms | verde (2) |

**Ninguna falló**: `Con error: 0` y `Omitido: 0` en las veintidós. Reloj de pared de las veintidós
corridas: 35 s; el peor caso sigue siendo `FuzzKeyBindingsTests` (3,97 s de reloj para 2 s de
prueba). Las cifras son las mismas que el 610 midió a 500 casos, salvo el ruido normal del runner.

---

## 5. Los P0/P1, fila por fila (`analisis/c00a/matriz-riesgos.csv`)

El inventario tiene **44 filas: 7 P0, 26 P1, 9 P2 y 2 P3**. Se recorrieron las **33 P0/P1** y se
buscó, para cada una, **prueba ejecutable, tarea cerrada o decisión del propietario nombrada**.
Evidencia de prueba: los casos existen hoy en `tests/Ors.Core.Tests/` y son parte de los `1174/155`
del §1.

### P0 (7)

| id | qué lo sostiene | evidencia |
|---|---|---|
| R07 | `PropertyInertiaTests`, 3 casos | `PropertyInertiaTests.cs:72`, `:145`, `:206` |
| R12 | `PropertyIntegratorTests`, orden del semi-implícito | `PropertyIntegratorTests.cs:102` |
| R13 | filas de C16 sobre `MaxPhysicsStep` (mutarlo pone en rojo 14 pruebas de 11 suites) | `analisis/PRUEBAS-DIENTES-C16.md:26-39` |
| R19 | `FuzzSaveGameTests` (15 casos) + las guardas del 584 | `FuzzSaveGameTests.cs:281-450`; campaña a 500 (§4) |
| **R20** | **decisión del propietario** — política de versión por archivo, opciones A/B, ninguna aplicada | `analisis/C13-REVISION.md:61-99` |
| **R32** | **decisión del propietario** — qué parte de `game/` se mueve a `Ors.Core` con prueba | `analisis/C13-REVISION.md:39-58` |
| R33 | `SAVETEST 10a/10b` + `--f9-test` (puerta, `OK / 0`) | `analisis/cambios/591-c17b-juego.md:15`; `verify.ps1` (§1) |

### P1 (26)

| id | qué lo sostiene | evidencia |
|---|---|---|
| R02 | `PropertyOrbitTests`, residuo de Kepler | `PropertyOrbitTests.cs:114` |
| R03 | `PropertyOrbitTests`, momento angular | `PropertyOrbitTests.cs:205` |
| R04 | `PropertyGravityTests`, los 40 cuerpos | `PropertyGravityTests.cs:38` |
| R05 | `PropertyAtmosphereTests`, borde y monotonía | `PropertyAtmosphereTests.cs:35` |
| R06 | `FuzzSolarSystemTests` (7) + campaña a 500 | `FuzzSolarSystemTests.cs:139-440` |
| R08 | `PropertyIntegratorTests`, delta-v contra la integral | `PropertyIntegratorTests.cs:240` |
| **R09** | **decisión del propietario** — ¿el catálogo se alinea o se aceptan las 12 divergencias? | `C00A-P1-DUENO.md:49` |
| R10 | `FuzzStructureTests` (2) + campaña a 500 | `FuzzStructureTests.cs:122` |
| R11 | `PropertyActivationZoneTests` (3), matriz estado × acción | `PropertyActivationZoneTests.cs:294` |
| R14 | `PropertyAeroTests` (3) | `PropertyAeroTests.cs:68` |
| R15 | `PropertyThermalTests` (3) | `PropertyThermalTests.cs:85` |
| **R16** | **resto declarado, sin prueba**: `RailsSafetyTests` (6 casos) cubre el salto contra atmósfera, terreno y altura de descenso, **no** el cruce de esfera de influencia a velocidad de rieles | `RailsSafetyTests.cs:37`, `:60`, `:81`, `:159`, `:198`; `C18TER-VALIDACION.md:216-219` |
| R17 | `PropertyCollisionTests` (2), restitución con oráculo propio | `PropertyCollisionTests.cs:142` |
| **R21** | **resto declarado, sin prueba**: `FleetSaveTests` guarda y relee **dos** naves; la flota grande y el orden siguen sin medirse | `FleetSaveTests.cs:44`, `:83` |
| R23 | `PropertyCareerFundsTests` (2) | `PropertyCareerFundsTests.cs:112` |
| **R25** | **decisión del propietario** (depende de R18: ¿el EVA obedece `NoGravity`?) | `analisis/cambios/593-c17-c.md:317` |
| R27 | `FuzzGameSettingsTests` (2) + campaña a 500 | `FuzzGameSettingsTests.cs:46` |
| R28 | `FuzzKeyBindingsTests` (2) + campaña a 500 | `FuzzKeyBindingsTests.cs:73` |
| R29 | `ClavesUsadasEnElJuegoTests` (2), 324 literales de `game/Scripts` | `ClavesUsadasEnElJuegoTests.cs:64` |
| **R34** | **bloqueo declarado**: depende de T-C13-05 / R32 | `C00A-P1-DUENO.md:55` |
| **R35** | **bloqueo declarado**: mismo motivo | `C00A-P1-DUENO.md:56` |
| **R36** | **resto declarado, sin prueba**: el script informa `704` pruebas sin mutante propio pero **no enumera cuáles**; sigue imprimiendo sólo los conteos y las 49 filas no atribuibles | `cobertura-mutacion.ps1:934-1018`; §1 |
| R37 | `verify.ps1` con tres códigos + `-AutopruebaCodigos` (diente corto en el `exit 1`) | `C18TER-VALIDACION.md:289-295` |
| R38 | **cerrada hoy** con medición (§2) | `ESTADO.md:44,86-102`; `PRUEBAS.md:646-654` |
| R43 | `FuzzCareerTests` (carrera y mejoras), `FuzzChallengeProgressTests`, `FuzzGameSettingsTests`, `FuzzKeyBindingsTests` + campañas a 500 | `FuzzCareerTests.cs:75`, `:114` |
| **R44** | **bloqueo declarado**: depende de T-C13-03 / R20 | `C00A-P1-DUENO.md:58` |

### Las que no tienen prueba, tarea cerrada ni decisión del propietario

**Tres, y ninguna es un defecto confirmado:**

1. **R16** — el cruce de esfera de influencia a la velocidad de rieles máxima.
2. **R21** — la flota grande y el orden de las naves.
3. **R36** — el script no enumera qué pruebas quedan sin mutante propio.

Las tres son **huecos de cobertura con la mitad hecha**: el 596 las declaró «parciales», el 610
comprobó que no empeoraron y esta unidad mide lo mismo (`13` filas no resueltas, `36` sin prueba
concreta, `704` pruebas sin mutante). Ninguna tiene un comportamiento observado incorrecto. No
reciben tarea nueva en este informe: no hay evidencia de defecto, y asignarla es decisión del padre.

### Las decisiones del propietario (no son defectos)

| decisión | estado | qué desbloquea |
|---|---|---|
| **R09** — ¿el catálogo se alinea con
| **R20** — política de versión por archivo (once lectores) | sin aplicar (A/B) | `T-C13-03`, y con ella **R44** |
| **R32** — ¿qué parte de `game/` se mueve a `Ors.Core` con prueba? | sin decidir | `T-C13-05`, y con ella **R34** y **R35** |
| **R18 / R25** — ¿el EVA obedece `NoGravity`? | sin decidir | `T-C13-04` |
| **173** — el ítem aplazado, con análisis entregado | sin cerrar | — |

---

## 6. Revisión adversarial de lo que cambió desde el 610

Lectura línea a línea de `Hud.cs` (`WriteTelemetry`, `StripReachesCameraRow`, `CameraColumnCap`,
`StripRectFor`, `FitText`, `_Process`), de `SelfTest.Hud.cs` (`StartHudSelfTest`, la familia
`franja_centro`, la familia `franja_pixeles`, `CountShipPixels`) y de `SelfTest.cs:110-118`, más los
cinco documentos de cifras y las campañas.

### 6.1 Defecto potencial · P3 · la familia de píxeles no mide nada en la puerta

`game/Scripts/SelfTest.Hud.cs:3459` envuelve toda la medición en
`if (DisplayServer.GetName != "headless")`, y `:3492` declara
`bool shipVisible = DisplayServer.GetName == "headless" || shipPixels > 0;`.

Consecuencia medida: en `--headless` —la forma en que `verify.ps1` corre las 28 escenas— la familia
publica `nave_px=0 … tapada=False` y **pasa**, sin haber contado un píxel:

`text
HUDTEST franja_pixeles imagen=sin_ventana caja=41 nave_px=0 banda=0,0 0x0 centro=640,360 tapada=False
`

Es la misma forma del diente corto de R37 (`C18TER-VALIDACION.md:289-295`): la puerta ejecuta
`--hud-test` y el renglón que debería delatar la nave tapada dice `tapada=False` sin medir. La
mitad que **sí** muerde en la puerta es la de geometría (lo demuestra la mutación de §3.3), así que
el defecto del 612 no puede volver sin que la puerta se ponga roja. Lo que queda sin diente es el
criterio de píxeles: sólo se ejerce a mano, en ventana.

Segundo borde, del mismo sitio: la aserción es `shipPixels > 0`. Un solo píxel blanco en la caja de
41x41 la satisface, así que una ocultación **parcial** de la nave (el recorte deja
`CameraClearance = 8` px libres a la derecha de la banda, `Hud.cs:236`, y la nave se dibuja centrada
en `WorldRenderer.cs:222`) no la pone en rojo. La regla que el código declara —«el centro de cámara
quede fuera de la banda»— sí se cumple; la silueta entera, no se mide.

### 6.2 Revisión de `Hud.cs`: lo que se miró y no tiene defecto

- **`CameraColumnCap` (`:325-328`)**: `viewport.X/2 - CameraClearance - StripPadding - posición.X`.
  El borde derecho de la banda es `posición.X + ancho_del_texto + StripPadding`, así que la cuenta
  deja exactamente `CameraClearance` px entre la banda y la columna del centro. Comprobado con los
  números vivos: `632 = 10 + 622` contra `640`, 8 px (§3.1). No hay error de un lado ni del otro.
- **`StripReachesCameraRow` (`:311-315`)** usa `>=` sobre el borde inferior: si la banda cae justo
  sobre la fila del centro, el recorte se aplica. Es el lado seguro.
- **No hay oscilación.** El recorte es horizontal línea por línea (`FitText`, `:760-817`) y no
  cambia la cantidad de renglones, así que el alto de la banda no depende del ancho: el disparador
  `borde inferior >= fila del centro` no puede encenderse y apagarse entre fotogramas.
- **Una sola cuenta de la banda.** `StripRectFor` (`:272-276`) es el único lugar que suma el
  relleno, y lo usan el fotograma (`PlaceStrip`), la medición (`MeasureTelemetryStripFor`) y el
  disparador. `WriteTelemetry` (`:291-302`) es el único que aplica los dos topes de ancho.
  `_Process` (`:628-633`) escribe el texto **antes** de apoyar aviso y banda, que es el orden que
  necesita. Escribir dos veces cuando el recorte muerde cuesta una consulta de fuente por renglón;
  no hay trabajo por fotograma nuevo cuando la banda no llega a la fila.
- **El aviso y la franja de controles** no cambiaron: el recorte es sólo de la telemetría.
- **`StartHudSelfTest` (`SelfTest.Hud.cs:535-549`)** difiere el autotest después de `_Ready` y
  atrapa la excepción con `Quit(1)`, que es lo que evita una escena colgada sin veredicto
  (`CONTRATO-HANDOFF.md:80-86`). Ejercitado de verdad: la corrida en ventana cierra en 2,0 s con
  código 0 (§3.1).

### 6.3 Documentos

- **`analisis/cambios/612-franja-nave.md` §1, §3 y §4** describen exactamente lo que emite la
  escena: las dos familias nuevas, los dos recuentos (`59` y `35`), el formato de cada línea y las
  cifras (`banda=10,6 643x445 … fuera=True cubre=True`, `nave_px=97 … tapada=False`, y el caso
  revertido `nave_px=0 … tapada=True`). Reproducidas una por una en §3.1 y §3.3: coinciden.
- **`analisis/cambios/612-franja-nave.md:61-64`** (la nota al pie) tiene una cuenta que no cierra:
  dice «el archivo tiene **56** líneas de familia que no son de esta unidad y **59** con las tres
  nuevas». Medido: `59` coincidencias de `GD.Print($"HUDTEST` **incluyen** la línea de excepción
  (`:545`), así que las de familia son `58`, y las que no son de esta unidad son `58 − 3 = 55` —el
  número que publica `PRUEBAS.md:613`—. `56 + 3 = 59` sólo sale contando la línea de excepción como
  si fuera de familia. Es texto de la misma familia que el ítem 613 tiene abierto: **en corrección**,
  no reserva.
- **`ESTADO.md` y `PRUEBAS.md`**: sin cifras que contradigan su comando (§2), salvo la de 613.

### 6.4 Los archivos del jugador, restaurados con hash

Se apartaron a `%TEMP%\opencode\c18quater\jugador` antes de la primera escena y se comprobaron al
terminar las cinco corridas de ventana (menú, `Main.tscn` dos veces, `--hud-test` y la copia mutada):

`text
ajustes.json      D364B66D8C0C24E9   ajustes.json.bak  6E34526EB15BBCBF
carrera.json      C9EEEFA527B18ED6   desafios.json     3735EEF0E426F237
partida.json      CBA20AFB298A62CA   sistema.json      2A9B166EE4308917
sistema.json.bak  2A9B166EE4308917
`

Los siete hashes son idénticos a los del respaldo inicial y a los que el 610 dejó publicados. No se
creó ningún `.bak` nuevo. `Get-Process Godot*` al cerrar cada sesión: **0**.

---

## 7. Veredicto

**Aprobado.**

El criterio —**ningún P0/P1 confirmado y abierto**— **se cumple**. Los dos motivos que el 610 dejó
abiertos están cerrados con medición:

1. **R38 (P1) cerrada.** `ESTADO.md` y `PRUEBAS.md` dicen lo que dice el script y **cada suma
   cierra**: `470 + 704 + 0 = 1174`, `6 + 2 + 2 = 10`, `28 = 25 + 3`, `30 − 1 = 29` (§2). La
   contradicción de `38,5 % / 452 / 775 / «sin auditoria: 6» / 1192` no existe en el árbol.
2. **El P3 de la franja (612) cerrado como defecto.** En ventana real la nave se ve en el centro
   (`nave_px=97`, `tapada=False`, y `32` px brillantes en la caja central de `Main.tscn` en órbita)
   y la banda sigue tapando el disco del mapa (`cubre=True`, negro puro dentro de su rectángulo). La
   guarda muerde: anular el recorte en una copia da `fuera=False` en las dos ventanas, `nave_px=0`,
   `tapada=True` y `HUDTEST FALLIDO` con código 1 (§3.3).

Ningún defecto nuevo de producto: la línea base está en verde (1174 casos, 155 suites, 28 escenas),
las campañas a 500 casos no encontraron una sola regresión, y las veintidós pruebas de campaña
siguen verdes con las semillas de fábrica.

### Lo que no impide el aprobado, y se nombra

- **Tres P1 con el hueco declarado y la mitad hecha** —R16, R21 y R36 (§5)—: sin prueba para su
  mitad, sin tarea nueva y sin decisión del propietario. No hay comportamiento incorrecto observado;
  son cobertura. Se nombran para que el padre decida si abre unidad.
- **El diente corto de la familia de píxeles** (§6.1): en `--headless` publica `tapada=False` sin
  medir. La mitad de geometría sí muerde en la puerta.
- **El ítem 613, en corrección**: `PRUEBAS.md:613` sigue en `33/55` cuando la escena emite `35/59`.
  Declarado abierto en `TODO.md:741`; no cuenta como reserva por encargo.
- **Las cinco decisiones del propietario** (§5): R09, R20, R32, R18/R25 y 173. Ninguna es un defecto.

---

## 8. Lo que no se ejecutó, y por qué

1. **El código 1 de `verify.ps1` de verdad**: provocarlo exige romper el build o una escena, y esta
   unidad no toca el árbol. El 0 se ejerció con la puerta completa (§1) y el 1 se ejerció **en la
   copia de mutación** con `--hud-test` (§3.3), no con `verify.ps1`.
2. **Las 28 escenas en ventana**: se corrieron en ventana `--hud-test` (§3) y `Main.tscn` en dos
   estados (§3.1); las otras sólo están medidas en `--headless` por la puerta del §1.
3. **La campaña de mutación destructiva del 587/592** no se repitió: mutar `src/`, recompilar y
   restaurar no entra en la superficie de esta unidad. No hizo falta: el script cuenta `155/155` y
   las filas del 608 se leen hoy.
4. **El descenso con paracaídas en ventana real**, que es el estado exacto donde el 610 vio la nave
   tapada, no se reprodujo sembrando una `partida.json`: la medición de ese estado la hace la familia
   `franja_centro` con la telemetría rica, y su mutación demuestra que muerde. La nave del juego se
   comprobó en ventana en la plataforma y en órbita (§3.1).
5. **La recuperación real tras un corte de energía** (el escenario que motiva `PlayerFile`) no se
   provocó: es el mismo límite que declararon el 596 y el 610.
6. **`tools/cerrar.ps1`** no se ejecutó: reescribe documentos y esta unidad no puede tocarlos.
7. **Directorios de scratch que quedan en disco**, todos fuera del worktree y a disposición del padre
   para retirarlos: `%TEMP%\opencode\c18quater\` con `jugador\` (respaldo del jugador), `campana\`
   (campañas a 500), `mutacion\` (la copia mutada), `captura*.ps1`, `hud-window.*`, `hud-headless.*`,
   `mut-window.out`, `mut-headless.out`, `main-*.png`, `f9-*.png`, `real-*.png`, `ventana*.*`,
   `lista-tests.txt`, `mutacion.txt`.
8. **Solapamiento de escenas**: ninguno. `Get-Process Godot*` estaba vacío antes de la primera
   corrida y vacío después de cada una; las escenas se corrieron **secuencialmente**.

## Key Learnings

- La cifra escrita a mano se vence por la **suma**, no por el número suelto: `470 + 704 + 0` cierra y
  `470 + 704 + 18` no, y esa resta es la que delata que los tres sumandos venían de dos mediciones.
- Un recorte que acota el **punto** del centro de cámara no acota la **silueta** de la nave: la
  guarda de geometría (8 px de holgura) es la que muerde, y la de píxeles sólo exige que quede uno.
- Una familia de escena que se salta a sí misma en `--headless` publica su veredicto sin medir: el
  verde de la puerta y el verde de la ventana no son la misma prueba.
