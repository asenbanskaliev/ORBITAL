# C18 — validación final del paquete V2 (ítem 596)

Auditoría independiente: quien escribe **no participó** de C13, C14, C15, C16 ni C17 y
no modificó código, pruebas, `TODO.md`, `tools/` ni `analisis/c00a/` en esta unidad.
Los únicos archivos escritos son este informe y `analisis/cambios/596-c18-validacion.md`.

- **SHA auditado**: `dffb5633a0f24c132127e61088782c1b77bb2d03` (`docs: abrir C18`).
- **Árbol de trabajo**: `<repo>-worktrees\ors-c18-validacion` (worktree del 596).
- **Fecha**: 01/12/2026.
- **Entorno**: Windows 11 (`10.0.26200`), Intel Core i7-1165G7 (8 hilos), 11,6 GiB de RAM,.NET SDK `10.0.301` (también `8.0.404` y `10.0.100`), Godot `4.7.2` mono en
  `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\`.
- **Estado del árbol al empezar y al terminar**: limpio (`git status --short` sin líneas
  antes de escribir este informe).

Documentos leídos: `analisis/CONTRATO-HANDOFF.md`, `planes/CICLOS.md` §C18 y §C13–C17,
`planes/INVENTARIO.md`, `analisis/c00a/matriz-riesgos.csv`, `plan-tareas.json`,
`propiedades.md`, `C13-REVISION.md`, `C15-fuzzing.md`, `C17-fuzzing.md`, `589`, `591`,
`593`, `588`, `TODO.md` 578–596, y los informes de dientes que cada fila cita.

---

## 1. Línea base completa (SHA `dffb563`)

Cada comando se ejecutó **una vez, en primer plano**, con rutas absolutas al `.csproj` del
worktree (nunca al árbol principal).

| # | comando | resultado literal | duración |
|---|---|---|---|
| 1 | `dotnet build <repo>-worktrees\ors-c18-validacion\Ors.slnx` | `Compilación correcta.` / `1 Advertencia(s)` / `0 Errores` (`warning xUnit2013` en `TelemetryTests.cs(232,9)`) | 3,61 s |
| 2 | `dotnet test C:\...\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build` | `Correctas! - Con error:     0, Superado:  1148, Omitido:     0, Total:  1148, Duración: 2 s - Ors.Core.Tests.dll (net8.0)` | 4,21 s (reloj de pared) |
| 3 | ídem `--list-tests` | **1148** líneas de caso; agrupadas por el cuarto segmento, **149** suites | 1,18 s |
| 4 | `pwsh -NoProfile -File C:\...\tools\verify.ps1` | `[verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.` (código 0); las 28 filas de la tabla `OK / 0`; `readme: 28 verificaciones sin ventana, coincide con las escenas`; `mixedtest: 35 secciones prometidas y todas impresas` | 24,65 s |
| 5 | `pwsh -NoProfile -File C:\...\tools\cobertura-mutacion.ps1 -ListaTests <captura del punto 3>` | `suites:  149` / `pruebas (filas de --list-tests): 1148` / `suites con auditoria: 148 / 149` / `suites sin auditoria: 1` / `pruebas auditadas: 449 de 1148 (39,1 %)` / `filas de hueco: 41  ->  abiertas 0 | cerradas despues 41` / `449 auditadas + 696 en suites auditadas sin auditar + 3 en suites sin auditar = 1148   [OK]` (código 0) | 7,32 s |

**Omitidas**: `0`. La corrida del punto 2 no tiene ningún `Skip`; los diez de C15 se
levantaron en el 584 y desde entonces pasan.

**Escenas**: 28 de 28 en verde, sin `ERROR:` ni fugas. El build del punto 1 dejó
`game/.godot/mono/temp/bin/Debug/Ors.Game.dll` presente, que es la precondición que
`CONTRATO-HANDOFF.md:80-86` marca como obligatoria.

**La suite de la puerta no es la misma que la del runner.** Los 28 autotests de escena
necesitan Godot; `dotnet test` no los ve (`Ors.Core.Tests.csproj:18` referencia solo
`src/Ors.Core`). Un verde de `verify.ps1` cubre las dos mitades; un verde de `dotnet test`
cubre una sola.

### La frase que el plan pide decir con estas palabras

**`148/148` suites no es lo mismo que `449/1145` pruebas.** La primera cifra dice que cada
suite tiene *al menos una* fila de mutación; la segunda, que sólo 449 de las 1145 pruebas
tienen un mutante que las pone en rojo. Hoy, medidas, son **`148/149` suites** y
**`449/1148` pruebas (39,1 %)**: la suite que quedó sin auditar es
`GravedadDeContactoTests` (3 casos, nacida en el 593), y el 593 agregó también los tres
casos que llevan el total de 1145 a 1148.

---

## 2. Campañas extensas (propiedades C14 y fuzzing C15)

Los topes de casos son constantes **compiladas** (`FuzzCorpus.CasesPerCampaign = 100`,
`private const int Samples = 100` en cada `Property*Tests`), no parámetros de ejecución.
Para subirlos **sin tocar el árbol auditado** se copió el worktree a
`%TEMP%\opencode\c18-plan\campaña` (sin `.git`, `.godot`, `bin`, `obj`) y se editó **sólo
la copia**: `Samples` 100 → 1000 en las siete suites que lo declaran, `InteriorPoints`
400 → 1000 en `PropertyAtmosphereTests`, el bucle de 100 → 1000 en
`PropertyThermalTests`, y `CasesPerCampaign` 100 → 1000. **Las semillas no se tocaron.**
El árbol del worktree no cambió (verificado con `git status --short`).

Propiedades (1000 muestras por propiedad; `PropertyGravityTests` no muestrea: recorre los
40 cuerpos del sistema por defecto con 5 ángulos y 3 distancias, así que no tiene tope que
subir):

| suite | semilla | casos | duración medida | resultado |
|---|---|---|---|---|
| `PropertyOrbitTests` | 20261201 / 20261202 | 1000 | 52 ms | verde (2 casos) |
| `PropertyIntegratorTests` | 20261203 / 20261204 / 20261205 | 1000 | 96 ms | verde (3) |
| `PropertyGravityTests` | — (dominio exhaustivo) | 40 cuerpos × 5 × 3 | 15 ms | verde (2) |
| `PropertyAtmosphereTests` | — (malla) | 1000 puntos | 20 ms | verde (2) |
| `PropertyCoRotationTests` | 20261206 | 1000 | 19 ms | verde (2) |
| `PropertyAeroTests` | 20261207 / 20261208 | 1000 | 21 ms | verde (3) |
| `PropertyThermalTests` | 20261211 | 1000 (bucle de umbral) | 8 ms | verde (3) |
| `PropertyInertiaTests` | 20261209 | 1000 | 1 s | verde (3) |
| `PropertyLimitsTests` | 20261210 / 20261212 | 1000 | 12 ms | verde (3) |
| `PropertyTransferTests` | 20261213 | 1000 | 30 ms | verde (2) |

Entradas (1000 casos por campaña, semilla 20261201, tope de 1 MiB y 30 s por campaña):

| suite | casos | duración medida | resultado |
|---|---|---|---|
| `FuzzSaveGameTests` (Load, ReadWorld, ReadTutorials + 5 reducidas) | 1000 × 3 campañas | 383 ms | verde (10) |
| `FuzzPartLibraryTests` | 1000 | 172 ms | verde (4) |
| `FuzzVesselDesignTests` | 1000 | 177 ms | verde (4) |
| `FuzzCareerTests` | 1000 × 2 lectores | 107 ms | verde (3) |
| `FuzzKeyBindingsTests` | 1000 | 5 s | verde (2) |
| `FuzzChallengeProgressTests` | 1000 | 101 ms | verde (2) |
| `FuzzGameSettingsTests` | 1000 | 88 ms | verde (2) |

**Ninguna falló.** No hubo que bajar casos: el coste medido de las diecisiete suites a 1000
casos es de ~7,3 s de CPU de pruebas (≈22 s de reloj de pared sumando los diecisiete
arranques del runner), muy por debajo del presupuesto, y el tope de 30 s por campaña se
respetó (el peor caso, `FuzzKeyBindingsTests`, 5 s). Los números de la línea base de 100
casos que C15 registró (`FuzzSaveGameTests 155 ms`, `FuzzKeyBindingsTests 248 ms`) escalan
de forma consistente.

**Campaña que el plan pedía y no existe**: no hay ninguna campaña de fuzzing contra
`SolarSystemLoader` (T-C15-01 / R06) ni contra `PartStructure` (T-C15-02 / R10). Ver §4.

---

## 3. Comprobaciones reales de ventana

Cuatro sesiones con ventana real (sin `--headless`), `--quit-after 200000`, **una escena
por vez** salvo el solapamiento que se declara en §7. Capturas en
`%TEMP%\opencode\c18-plan\shots\` (fuera del árbol, no se commitean). Entrada real por
`SendKeys` y clics con `SetCursorPos`/`mouse_event` sobre el rectángulo de cliente
(1280×720 en (320,150), proceso marcado *DPI aware* antes de medir).

Antes del primer lanzamiento `Get-Process Godot*` estaba vacío; al terminar la última
sesión, **0** procesos (el solapamiento de la tercera y la cuarta se declara en §7). Cierre
por `Quit` del menú, nunca `Stop-Process`.

| comprobación | escena y estado | veredicto | literal observado | captura |
|---|---|---|---|---|
| **Aterrizaje en tierra seca** | `Main.tscn` con `partida.json` sembrado: la nave activa desciende con paracaídas desplegado, 300 m sobre la posición apoyada, 9 m/s relativos a la superficie, en el ángulo 0,52 rad | **aprobado** | Al tocar: `Mode landed`, `Altitude 0,0 m`, `Speed 0 m/s (vertical 0 horizontal 0)`, `Fuel 4,50 t mass 9,40 t`, `[damage: Tanque 1×2 16%]`, `Parachutes: 1 deployed effective area 6,00 m2 full deployment`, **sin** línea `IMPACT`, nave dibujada en pantalla | `u1-inicio.png`, `u2-medio.png`, `u3-final.png` |
| **Amerizaje (control)** | misma siembra en el ángulo −3,05 rad (agua) | **aprobado** (control) | `Mode splashed`, `Speed 3 m/s`, `[damage: Motor Kolibri 76%]`, sin `IMPACT`: el mismo descenso de 10 m/s no destruye la nave sobre agua | `l1-inicio.png`, `l3-contacto.png` |
| **Guardado con respaldo (F5 dos veces)** | `Main.tscn`, partida rápida, `F5`, `T`, `F5` | **aprobado** | 1.º: el vivo pasa de `A3FAD192868E574D` (6211 B, sobre de flota de tres naves) a `A4A968DE21FDC5CA` (4154 B, partida individual) y `partida.json.bak` = `A3FAD192868E…`; 2.º: vivo `5C148D9BB875AD47`, `bak` = `A4A968DE21FDC5CA`. `respaldo_es_el_primero=True`, `vivo_distinto=True`. Aviso en pantalla: `Partida guardada en %USERPROFILE%/AppData/Roaming/Godot/app_userdata/Orbital Rocket Simulator/partida.json` | `g1-f5.png`, `g2-f5-dos.png` |

El guardado ejerció además la rama de formato del 591 en la dirección que C1 dejó sin
probar: **una** nave en vuelo produce partida individual (4154 B) y no el sobre. La otra
dirección (`> 1` nave) sólo está cubierta por `SAVETEST 10b` en headless.

Archivos del jugador: se apartaron a `%TEMP%\opencode\c18-plan\respaldo-jugador\` antes de
la primera sesión y se devolvieron al terminar con hash idéntico:

`
ajustes.json      1209D06B3CD60F79…   ajustes.json.bak  02857CC57623ED95…
carrera.json      C9EEEFA527B18ED6…   desafios.json     3735EEF0E426F237…
partida.json      CBA20AFB298A62CA…   sistema.json      094A45BFC1B3F555…
sistema.json.bak  094A45BFC1B3F555…
`

Dos `.bak` que crearon las sesiones (`partida.json.bak`, `desafios.json.bak`) **no existían
antes**; se apartaron a `%TEMP%\opencode\c18-plan\artefactos-sesion\` en vez de borrarlos,
para que ningún estado del jugador cambie sin dejar rastro.

---

## 4. Contraste de cobertura por riesgo (P0/P1 del inventario)

Criterio del plan (`INVENTARIO.md:17`): **cada riesgo P0/P1 tiene tarea cerrada o bloqueo
explícito**. Se contrastaron las 33 filas P0/P1 de `matriz-riesgos.csv` (7 P0 + 26 P1)
contra lo que la fase produjo realmente (informes `PRUEBAS-DIENTES-*.md`, `C13-REVISION.md`,
`589`/`591`/`593`, `TODO.md` 578–596) y contra el árbol de hoy.

### P0 (7)

| id | regla en riesgo | tarea | estado | evidencia |
|---|---|---|---|---|
| R07 | inercia: una sola fórmula, crece con la distancia | T-C14-06 | **cerrada** | `PropertyInertiaTests` (muta `Vessel.cs:551/553` y la copia `FlightSimulator.cs:1228`; filas 26–31 de `PRUEBAS-DIENTES-PROPIEDADES.md`) |
| R12 | orden del integrador (semi-implícito) | T-C14-09 | **cerrada** | `PropertyIntegratorTests` filas 4, 5 y 7 (posición antes de velocidad ⇒ rojo) |
| R13 | el paso no depende del warp | T-C16-02 | **cerrada** | C16 filas 1–14: mutar `MaxPhysicsStep` a 0,5 pone en rojo **14 pruebas de 11 suites** |
| R19 | guardar/cargar preserva y rechaza sin estado parcial | T-C15-03 | **cerrada** | `FuzzSaveGameTests` (3 campañas × 1000 casos, §2) + las cinco guardas de C15-1…C15-5 del 584 |
| R20 | cada archivo con su versión y su rango | T-C13-03 | **abierta — decisión del propietario** | `593` §5: once lectores medidos, dos opciones (A/B), **ninguna aplicada** |
| R32 | `game/` sin pruebas de `dotnet test` | T-C13-05 | **abierta — sin decisión** | `593` §6 mide la superficie; el `--f9-test` cubre la reconstrucción de sesión, no la capa |
| R33 | guardar y cargar sólo se prueba con Godot | T-C13-06 | **cerrada** | `591` (`SAVETEST 10a/10b`, respaldo y formatos por la misma tabla) + `593` §6 + `--f9-test` (C3) |

### P1 (26)

| id | tarea | estado | evidencia / motivo |
|---|---|---|---|
| R02 | T-C14-02 | cerrada | `PropertyOrbitTests` filas 1–3 (residuo de Kepler ≤ 1e-11) |
| R03 | T-C14-03 | cerrada | `PropertyOrbitTests` fila 1 (momento angular específico) |
| R04 | T-C14-04 | cerrada | `PropertyGravityTests` filas 8–10 (los 40 cuerpos) |
| R05 | T-C14-05 | cerrada | `PropertyAtmosphereTests` filas 11–13 (borde exacto y monotonía) |
| **R06** | T-C15-01 | **abierta — sin dueño** | **no existe** campaña de fuzzing de `SolarSystemLoader` (no hay `Fuzz*System*Tests`; el corpus de C15 no lo incluye) |
| R08 | T-C16-01 | cerrada | `PropertyIntegratorTests` fila 6 (delta-v contra la integral de la aceleración) |
| **R09** | T-C14-07 | **abierta — sin dueño** | ninguna prueba lee la tabla de referencia; `PartCatalogDataTests` es una lista escrita a mano |
| **R10** | T-C15-02 | **abierta — sin dueño** | **no existe** campaña de generación aleatoria de rejillas ni propiedad sobre el recorte al componente conexo |
| **R11** | T-C14-08 | **abierta — sin dueño** | la matriz completa estado × acción no está cubierta; siguen los casos que eligió el autor |
| R14 | T-C14-10 | cerrada | `PropertyAeroTests` filas 17–21 (forma cuadrática, terminal, marco del aire) |
| R15 | T-C14-11 | cerrada | `PropertyThermalTests` filas 22–25 (exponentes, umbral 250 m/s) |
| **R16** | T-C14-12 | **abierta (parcial)** | hay `PhysicsTests.NoSeAceleraEnRielesDentroDeLaAtmosfera` y `RailsSafetyTests.ElSaltoEnRieles_NoAtraviesaLaAtmosfera`; el cruce de esfera de influencia a la velocidad de rieles máxima sigue sin prueba |
| **R17** | T-C14-13 | **abierta — sin dueño** | la conservación del momento tiene fila; la **restitution** como constante declarada no se afirma con un valor independiente |
| **R21** | T-C14-14 | **abierta (parcial)** | `FleetSaveTests` cubre cantidad, tiempo, posición, masa, cuerpo y combustible de dos naves; la flota grande y el orden de las naves siguen sin medirse |
| **R23** | T-C14-16 | **abierta — sin dueño** | `CareerEconomyGuardTests` cubre los rechazos; no hay propiedad de conservación de fondos entre premio y gasto |
| **R25** | T-C13-04 | **abierta — decisión del propietario** | depende de R18 (`T-C13-02`, P2): `ContactGravityMagnitudeAt` documenta que **no** aplica `NoGravity`; el día que se decida, se cambia en un solo lugar |
| R27 | T-C15-04 | cerrada | `FuzzGameSettingsTests` (1000 casos) |
| R28 | T-C15-05 | cerrada | `FuzzKeyBindingsTests` (1000 casos, 5 s) |
| **R29** | T-C14-18 | **abierta (parcial)** | `TextosConUnSoloDuenoTests` fija seis familias nombradas y `GravedadDeContactoTests` barre `game/Scripts` para una sola lectura; **no** se cruzan todas las claves usadas en `game/` contra la tabla |
| **R34** | T-C13-07 | **abierta — sin dueño** | el ancho del HUD sólo se mide con Godot; `--hud-test` no entra en `--list-tests` |
| **R35** | T-C13-08 | **abierta — sin dueño** | el estado del editor sigue sin equivalente en el núcleo |
| **R36** | T-C16-03 | **abierta (parcial)** | el 594 hizo viva la cifra de suites sin auditar y el reparto cierra; el script **no** imprime qué pruebas faltan por suite |
| **R37** | T-C16-04 | **abierta — sin dueño** | ninguna prueba del propio `verify.ps1`; su contrato se sostiene por revisión |
| **R38** | T-C13-09 | **reabierta por la fase** | el 586/593 la cerraron; hoy las cifras publicadas vuelven a no coincidir con su comando (§5, H3) |
| R43 | T-C15-06 | cerrada | `Fuzz*` de ajustes, teclas, carrera, mejoras y desafíos + las guardas del 584 |
| **R44** | T-C14-20 | **abierta — sin dueño** | no existe tabla de campos obligatorios por archivo y versión; `PersistenceGuardTests` cubre campos sueltos |

### Los P0/P1 sin dueño ni bloqueo (lista corta)

`R06`, `R09`, `R10`, `R11`, `R17`, `R23`, `R29` (parcial), `R34`, `R35`, `R37`, `R44`, y
`R16`/`R21`/`R36` en su mitad declarada. Con **bloqueo explícito de decisión**: `R20` y
`R25`/`R18`; con **bloqueo estructural declarado**: `R32`. Con **regresión de cifras**:
`R38`.

De las 33 filas, **15 están cerradas con artefacto verificable** (5 P0 y 10 P1) y **18 no**:
11 P1 sin dueño, 3 P1 con el hueco a medias (`R16`, `R21`, `R36`), 1 P1 esperando decisión
(`R25`), 1 P0 esperando decisión (`R20`), 1 P0 estructural (`R32`) y 1 P1 reabierta (`R38`).

---

## 5. Revisión adversarial del SHA final

Se revisó lo que cambió en la fase —`PlayerFile`, `SaveSlotService`,
`ContactGravityMagnitudeAt`, `PartCell` y las validaciones de `SaveGame`— con lectura
línea a línea y sondas ejecutables sobre la copia de campaña (no sobre el árbol).

### H1 · P2 · La nave no se dibuja en vuelo y el motor registra un `ERROR:` por pieza y por fotograma

`game/Scripts/WorldRenderer.cs:472` (`DrawColoredPolygon(corners, color)`), llamada desde
`DrawFlight` (`:189` y `:200`). Cuando la escala deja la pieza por debajo del píxel, el
cuadrilátero degenera y Godot responde `Invalid polygon data, triangulation failed.`
(`canvas_item_add_polygon`), con la traza `DrawVessel ← DrawFlight ← _Draw`.

Medido en ventana, partida rápida limpia (sin siembra):

`
antes de F6 (nave apoyada):        0 líneas de error
F6 "jump to orbit 100 km" + 3 s:   1054 líneas  (~350 por segundo)
sesión de descenso completa:       22378 líneas
`

Consecuencia: la nave no se dibuja (no aparece en `q3-orbita.png` ni en `l1-inicio.png`) y
la bitácora del motor se llena de errores. **No
introducido en esta fase**: `WorldRenderer.cs` no cambió desde `f0f4264`, anterior a C13.
**Invisible para la puerta**: `verify.ps1` sólo busca `ERROR:` en las corridas `--headless`,
y en headless no se dibuja nada; por eso las 28 escenas pasan con este defecto vivo.

### H2 · P1 · Una celda finita pero enorme deja la inercia en infinito y la partida se acepta

`src/Ors.Core/Parts/PartCell.cs:24-31` rechaza sólo lo no finito. Una celda **finita**
como `1e160` pasa; `Vessel.RecalculateMassProperties` (`src/Ors.Core/Parts/Vessel.cs:534-553`)
eleva la distancia al cuadrado y desborda: la nave queda con `Inertia = ∞`.

Sonda ejecutada sobre la copia de campaña:

`
CeldaFinitaEnorme_DejaLaInerciaNoFinita(gridX: 1E+160)  [FAIL]  inercia=∞
Cargada_LaNaveAceptaElEstado_YNoGira                   [FAIL]  inercia=∞ masa=4,5
`

La sonda 2 muestra el alcance exacto: tras 200 pasos de simulación la posición y la
velocidad angular siguen finitas y **la partida se vuelve a guardar sin error**; lo que se
pierde es la autoridad de giro (todo par dividido por ∞ da 0). Es la misma familia que
C15-2 (que el 584 cerró como P0 para el caso no finito), pero con una entrada **finita**:
el guarda cubre la puerta y no el desbordamiento que la puerta produce.

Clasificación: **P1**, no P0, porque el archivo se puede volver a guardar y el estado
sigue finito —el criterio con el que C15-1 se calificó P0 («se abre y no se cierra») no se
cumple—. Si el propietario prefiere la doctrina de C15-2 al pie de la letra, esta fila
sube a P0 y el veredicto de §6 cambia con ella.

### H3 · P1 · Las cifras vivas volvieron a vencer con el propio cierre de la fase

La corrida de hoy da **1148 casos en 149 suites** y **148 de 149** suites auditadas. Los
documentos vivos publican otra cosa, cada uno con la línea a la vista:

| documento | dice | medido hoy |
|---|---|---|
| `ESTADO.md:37` / `PRUEBAS.md:23` / `README.md:115` / `PLAN.md:50` / `ARQUITECTURA.md:299` | `1145` casos | **1148** |
| `ESTADO.md:38` / `PRUEBAS.md:23` | `148` suites | **149** |
| `ESTADO.md:44` y `:86-98` / `PRUEBAS.md:641` | `148 de 148`, `449 de 1145 (39,2 %)`, `0` sin auditar | **148 de 149**, **449 de 1148 (39,1 %)**, **1** sin auditar (`GravedadDeContactoTests`) |
| `ESTADO.md:42` y `:122-126` | `27` autotests de escena, `27 de 27` | **28** (`verify.ps1 -ListarEscenas`, 28 líneas) |

Causa: el 593 agregó tres casos y una suite **después** de que el 594 regenerara el bloque,
y el 595 sumó la escena 28 sin tocar `ESTADO.md`. Es la familia de R38 (P1) y de los ítems
546/588/590/594: la cifra se publica en cinco documentos y se recalcula en uno.

El script, además, sigue sin poder atribuir **13 filas** (pipes sin escapar, nombres de
prueba que ya no existen, una suite que no está en `--list-tests`) y **36 filas sin prueba
concreta**. Las 49 quedan fuera del recuento: es el hueco que la fila R36 declara
(«no imprime qué pruebas faltan por suite») y no cambia el veredicto de cobertura, pero
significa que **`449` es un piso, no un techo**.

### H4 · P3 · El aviso de guardado no está en la tabla de textos

Con la interfaz en inglés (`UiLanguage 1`), pulsar `F5` muestra
`Partida guardada en C:/…/partida.json`. La cadena se arma en `game/Scripts/Main.cs:2237`
y su hermana sin partida en `:2249` (`Todavia no hay ninguna partida guardada (F5 para
guardar).`); ninguna pasa por `Localization`. La prueba de escena **fija el literal en
castellano**: `SelfTest.Save.cs:450`, `:482`, `:701-726` comparan contra
`$"Partida guardada en {path}"`, así que hoy traducirla pone rojo el autotest. No es nuevo
de esta fase (C08 midió `F5` en castellano y la pasada en inglés no lo revisitó).

### Lo que se revisó y no tiene defecto

- `PlayerFile.Write` (`src/Ors.Core/Persistence/PlayerFile.cs:51-74`): temporal en el mismo
  directorio, `WriteThrough` + `Flush(flushToDisk)`, `File.Replace` con respaldo, salida
  sin reemplazo atómico con el anterior apartado **antes** de mover el temporal y
  restitución si el segundo `Move` falla; el temporal se descarta en el `catch` sin tapar
  la excepción. UTF-8 sin marca de orden: los bytes no cambian por pasar por la puerta.
- `SaveSlotService` (`:26-49`): la frontera `> 1` es una sola función y la usa también la
  prueba (`SaveSlotTests`); la escena ya no decide el formato (`Main.cs:2234`).
- `SaveGame` (`:1094-1143`, `:1185-1192`): la celda se valida antes de `AddPart`; la etapa
  se acota **antes** de asignarla, así que el caso de 300 000 se rechaza sin reservar; la
  temperatura y la integridad pasan por `RequireFinite`; una nave sin ninguna pieza unida
  se rechaza antes de reconstruir etapas.
- `ContactGravityMagnitudeAt`: devuelve `CurrentBody.GravityAt(...).Magnitude`, el mismo
  número de antes; no hay cambio de física ni de balance.

Observación de diente corto (no defecto): `GravedadDeContactoTests.ElJuego_NoLeeLaGravedadDelCuerpoPorSuCuenta`
busca el literal `.GravityAt(` y salta los archivos que empiezan con `SelfTest`. Una
llamada con espacio (`.GravityAt, otro lector (`GravityAtRadius`) o un archivo de
producción llamado `SelfTest*` se escapan. La mitad numérica (`LaCargaPorRueda_…`) sí ata
el paso de rodadura.

---

## 6. Veredicto

**Aprobado con reservas.** La línea base está en verde y es reproducible, las campañas
extensas no encontraron ninguna regresión, los P0 del inventario tienen artefacto (salvo
R20, que espera decisión) y las guardas nuevas del 584/589/591/593 se sostienen en la
revisión independiente. No se aprueba sin reservas porque **el criterio literal del plan
—«que no queden P0/P1 confirmados y abiertos»— no se cumple**: hay un P1 nuevo (H2), uno
reabierto (H3/R38) y once filas P1 sin dueño más tres con el hueco a medias, y el plan sólo
admite pendientes menores con decisión explícita del propietario.

Lo que impide el «aprobado» liso, en orden:

1. **H2 (P1)**: `PartCell` no rechaza el desbordamiento de la inercia; la partida se acepta
   con giro imposible. No se corrige acá (reabriría C17): necesita guarda en el lector y
   prueba reducida.
2. **H3 (P1, R38)**: cinco documentos publican `1145/148/148 de 148/27` y la medición da
   `1148/149/148 de 149/28`. Se deja el fragmento en `analisis/cambios/596-c18-validacion.md`.
3. **Cobertura por riesgo**: `R06`, `R09`, `R10`, `R11`, `R17`, `R23`, `R34`, `R35`, `R37`,
   `R44` (y las mitades de `R16`, `R21`, `R29`, `R36`) no tienen tarea cerrada ni bloqueo
   escrito. **`148/149` suites no dice nada sobre `449/1148` pruebas**: 699 pruebas de
   suites auditadas no tienen mutante propio.
4. **H1 (P2)**: la nave deja de dibujarse en vuelo y el motor registra ~350 `ERROR:` por
   segundo. Ninguna puerta lo ve porque la puerta mira el `ERROR:` sólo en headless.

### Lo que queda para el propietario

| decisión | estado | documento |
|---|---|---|
| **B2** — la versión de `sistema.json` puede romper una `partida.json` legible | sin decidir (tres opciones A/B/C) | `593` §3 |
| **C2** — F9 no rebobina carrera ni desafíos: el premio se puede cobrar dos veces | sin decidir (tres opciones A/B/C) | `593` §4 |
| **R20** — política de versión por archivo (once lectores) | sin aplicar (opciones A/B) | `593` §5 |
| **173** — el ítem aplazado | sin cerrar, análisis entregado | `analisis/173-ANALISIS.md`, `TODO.md` 579 |
| **R18 / R25** — ¿el EVA obedece `NoGravity`? | sin decidir (una línea en `ContactGravityMagnitudeAt`) | `593` §1, nota de la puerta |

---

## 7. Pruebas no ejecutadas y por qué

1. **Campaña de mutación de C16 (587)**: no se repitió. Es un procedimiento destructivo
   sobre `src/` (mutar, recompilar, restaurar) que esta unidad no puede hacer sin tocar el
   árbol auditado; el registro del 587/592 ya trae 42 mutaciones con el SHA de restitución.
   Lo que sí se verificó es que sus filas siguen citando pruebas que hoy existen.
2. **Las 28 escenas en ventana**: sólo se corrieron las dos que el encargo exige
   (aterrizaje y guardado con respaldo) más dos de control. Las otras 26 sólo están
   medidas en `--headless`.
3. **`tools/cerrar.ps1`**: no se ejecutó; reescribe documentos y esta unidad no puede
   tocarlos. El fragmento queda para la pasada única del padre.
4. **`verify.ps1 -Perfil`**: se corrió sin `-Perfil`, como el propio script documenta: el
   digest decide siempre y los techos de tiempo sólo deciden con la bandera. El digest dio
   `PERFTEST veredicto digest=ok presupuesto=ok perfil=no`.
5. **Campañas extendidas sobre el árbol real**: se corrieron sobre una **copia** en
   `%TEMP%` con los topes subidos, porque los topes son constantes compiladas y la
   superficie de esta unidad excluye `tests/`. Las semillas son las del árbol; lo único
   distinto es la cantidad de casos.
6. **`SolarSystemLoader` y `PartStructure` bajo fuzzing**: no existen (R06, R10); no se
   inventaron campañas nuevas porque esta unidad no escribe pruebas.
7. **Recuperación real tras un corte de energía** (el escenario que motiva `PlayerFile`):
   no se provocó. Se verificó la cadena de respaldos en ventana y las mutaciones del 592
   sobre la puerta.
8. **Solapamiento declarado**: dos sesiones de ventana (la del ángulo 0,52 y la siembra
   anterior) quedaron vivas a la vez durante ~2 minutos por un cierre que no verifiqué
   antes de lanzar la siguiente. Es exactamente lo que `CONTRATO-HANDOFF.md:90-98` prohíbe.
   No hay evidencia de daño: los siete archivos del jugador quedaron con el hash inicial,
   el `godot.log` de la última sesión no registra `IOException`, y los dos `.bak` que
   sobraron se apartaron. Queda como riesgo del método, no como defecto del producto.

---

## Key Learnings

- La ventana sigue encontrando lo que ninguna escena ve: un `ERROR:` por pieza y por
  fotograma que sólo aparece cuando la nave se encoge a menos de un píxel, y que la puerta
  no puede detectar porque busca `ERROR:` únicamente en las corridas `headless`.
- Un guarda que valida la **entrada** y no la magnitud **derivada** deja pasar el mismo
  defecto que cerró: la celda no finita se rechaza, la celda finita de `1e160` desborda la
  inercia y la partida se acepta igual.
- La cifra de suites volvió a vencer en la última unidad de la fase, no en la primera: el
  cierre se apoyó en un recuento que la unidad siguiente invalidó, y cinco documentos
  siguen publicándolo.
