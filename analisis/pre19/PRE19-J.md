# PRE19-J — inventario de misiones, escenas, HUD y piezas

Ítem 619 · paquete V3.2 (previo a C22 y C23) · 01/12/2026 · worktree `ors-pre19-j`.

Unidad **de sólo lectura**: no se modificó código, pruebas ni documentos, y **no se
ejecutó Godot** (hay otras unidades leyendo y una sola ventana por sesión). Todo lo
que sigue sale de leer archivos de este worktree, o se cita del documento que lo
midió, con su línea. Donde no hay medición se dice; no se estima.

---

## 1. Camino mínimo de jugador

### 1.1 La secuencia, pantalla por pantalla

| # | Escena | Pantalla | Acción del jugador | Qué deja |
| ---: | --- | --- | --- | --- |
| 1 | `Menu.tscn` | Menú principal | Arranque: `run/main_scene` es `res://Scenes/Menu.tscn` (`project.godot`). Clic en **Construir un cohete** (`menu.build`, `Menu.cs:107`) | `Editor.tscn` |
| 2 | `Editor.tscn` | Editor | Clic en la paleta: al abrir está elegido `tank_1x2` (`Editor.cs:122`); hay que elegir cápsula y motor. Clic izquierdo sobre la rejilla coloca, clic derecho borra (`Editor.cs:2499-2506`) | Nave con mando, tanque y motor |
| 3 | `Editor.tscn` | Barra de estado | **`Enter`** lanza (`Editor.cs:2468-2470` → `Launch`, `:2635-2661`): exige estructura válida (`Vessel.Validate`) y carrera (`CareerRules.CanBuild`, `:2669-2675`) | Guarda el diseño y pasa a `Main.tscn` |
| 4 | `Main.tscn` | Vuelo + HUD | **`Enter`** enciende los motores en el suelo y toma la foto de reversión (`Main.cs:2720-2738`) | Nave despegando |
| 5 | `Main.tscn` | Vuelo | **`W`/`S`** acelerador, **`A`/`D`** giro (`Main.cs:803-819`); la franja los escribe desde la tabla (`Hud.cs:540`, `Localization.cs:162-164`) | Ascenso |
| 6 | `Main.tscn` | Vuelo | Superar **1 000 m** de altura sobre el terreno arma el despegue (`FlightIncome.cs:30` y `:74-77`) | El aterrizaje posterior pasa a contar como vuelo |
| 7 | `Main.tscn` | Vuelo | Descender; **`F`** despliega paracaídas (`KeyBindings.cs:281` → `Main.cs:1176-1180`) | Modo `Splashed` o `Landed` |
| 8 | `Main.tscn` | HUD | Tocar suelo o agua sin destruirse → aviso `Aterrizaje completo: +198 creditos…` y `carrera.json` escrito (`Main.cs:1909-1917`) | **Misión completada**: `Funds +198`, `CompletedMissions +1` |
| 9 | `Main.tscn` | HUD | **`F5`** guarda `partida.json` y `desafios.json` (`Main.cs:2234` y `:4434-4436`) | El paso de desafío queda en disco |
| 10 | `Main.tscn` | `PauseMenu` | **`Esc`** pausa (`Main.cs:967-979`); botón **Menú principal** (`PauseMenu.cs:85`) | `Menu.tscn` |

**Camino mínimo real: tres escenas (`Menu` → `Editor` → `Main`) y un panel
(`PauseMenu`).** No pasa por el hub, ni por Ajustes, ni por el mapa.

### 1.2 Qué archivo y qué bandera hacen falta

| Cosa | ¿Hace falta? | Evidencia |
| --- | --- | --- |
| Archivo de partida | **No.** Sin `carrera.json` el editor arranca una carrera nueva en memoria: 1 200 créditos y las cinco piezas iniciales (`Editor.cs:2051-2057`, `CareerRules.cs:84-98`) | `CareerRules.cs:54`, `:84-98` |
| `partida.json` | Sólo para **Continuar partida**; sin archivo el menú avisa (`Menu.cs:325-338`) | `Menu.cs:327-337` |
| `carrera.json` | Sólo para que el hub muestre saldo; sin él muestra `Sin carrera iniciada` (`Hub.cs:141-152`) | `Hub.cs:104`, `:141-152` |
| `desafios.json` | Opcional: sin él el progreso arranca vacío (`Main.LoadChallengeProgress`, `:4295-4314`) | `Main.cs:4295-4314` |
| Bandera | **Ninguna** para jugar. La verificación sin ventana del mismo camino se reparte en `--menu-test`, `--editor-test`, `--hud-test`, `--save-test` y `--career-test` | `verify.ps1:197-243` |

La **misión** no tiene pantalla propia: se cierra con un aviso del HUD que dura 5 s
(`Hud.cs:616-624`) más la línea de telemetría. No hay `EndMission` ni nota final.

### 1.3 Lo que este camino no fue medido de punta a punta

Ninguna unidad recorrió **menú → misión completada** de una sola vez con entrada
real. Lo que hay:

- `C08-VENTANA-RESULTADO.md:56` lanzó desde el editor (V15: pintar dos tanques y
  lanzar) y `:62` aterrizó **con `desafios.json` sembrado** (V10).
- `C08-VENTANA-RESULTADO.md:197` aterrizó con **paracaídas sembrado** y la nave ya
  en descenso.
- Las pantallas intermedias se midieron por separado (V1 menú, V4 editor, V5/V6
  HUD, V7 pausa).

La secuencia de §1.1 es la del código, no una corrida observada. Queda como riesgo
de esta unidad, no como defecto del juego.

---

## 2. Misiones y desafíos

### 2.1 Los tres desafíos del catálogo

| Id | Pasos | Condición exacta de cada paso | Fuente |
| --- | ---: | --- | --- |
| `challenge_10km` | 2 | `step_5km`: altura ≥ 5 000 m · `step_10km`: altura ≥ 10 000 m (sobre el terreno del cuerpo actual) | `ChallengeCatalog.cs:87-101` |
| `challenge_orbit` | 2 | `step_40km`: altura ≥ 40 000 m · `step_orbit`: órbita **cerrada** con periapsis ≥ máx(1 000 m, altura de la atmósfera) | `ChallengeCatalog.cs:103-117`; `ChallengeStep.cs` (`OrbitReachedStep`) |
| `challenge_return` | 4 | `step_takeoff`: altura ≥ 1 000 m · `step_downrange`: 2 000 m de arco sobre la superficie · `step_landing`: **apoyado en `Earth`** (amerizar no cuenta: `ChallengeStep.cs:259`, `:286-287`) · `step_soft_touch`: impacto > 0 y ≤ 5 m/s, también con modo `Landed` (`:243-249`) | `ChallengeCatalog.cs:119-140`; `ChallengeStep.cs:224-289` |

Cómo se cumplen: la escena llama `AdvanceChallenge` en cada fotograma
(`Main.cs:1737-1750`), que actualiza el desafío contra el vuelo y anota el avance
con `ChallengeProgress.Track` (`:1776-1790`, `ChallengeProgress.cs:161`). El orden
lo impone `Challenge`: sólo se evalúa el paso pendiente más antiguo. Al completarse,
rota al primer desafío no cumplido del catálogo (`ChallengeCatalog.Active`,
`:69-77`; `Main.cs:1792-1804`). Con los tres cumplidos, el activo sigue siendo el
último.

Asimetría verificable: **el premio de misión cuenta el amerizaje y los pasos de
aterrizaje del desafío no**. `FlightIncome` paga con `Landed` **o** `Splashed`
(`FlightIncome.cs:79`), mientras `LandingStep` e `ImpactStep` exigen `FlightMode.Landed`
(`ChallengeStep.cs:247`, `:286`). Un vuelo que termina en el agua cobra la misión y no
avanza el desafío de regreso.

### 2.2 Qué premia cada cosa

| Fuente de crédito | Cuándo | Cuánto | Dónde se guarda |
| --- | --- | --- | --- |
| **Aterrizaje tras despegue real** | Modo `Landed`/`Splashed`, con al menos 1 000 m de altura alcanzada antes (`FlightIncome.cs:74-94`) | **198 créditos** y `CompletedMissions +1` (`CareerRules.cs:225-237`; cifra fijada en `CareerTests.cs:205`) | `carrera.json` **en el acto**, al aterrizar (`Main.cs:1913`) |
| **Desafío cumplido** | Cualquiera de los tres | **0.** El catálogo declara que no lleva precio ni recompensa (`ChallengeCatalog.cs:13-15`) | `desafios.json`, **sólo al guardar con `F5`** (`Main.cs:4434-4436`) |
| Mejora comprada | `F7` en el editor | Gasto (coste de la mejora), no ingreso | `carrera.json`/`mejoras.json` desde el editor (`Editor.cs:2078-2088`, `:2107-2126`) |

El premio no es una constante: es el **promedio de los precios de las piezas que una
carrera nueva todavía no tiene** (`CareerRules.cs:200-218`), y el precio hereda la
masa seca (10 créditos por tonelada, `:117-122`). Por eso el valor se movió al
corregirse masas: `CareerTests.cs:189-191` lo dice (`eran 196 antes del ítem 398`).
El comentario de `CareerRules.cs:183-192` **sigue diciendo 196, 6 113 y 26 vuelos**,
mientras la prueba fija **198, 6 122 y 25 vuelos** (`CareerTests.cs:205`, `:238-241`).
Es una cifra vencida en un comentario, no en el código.

### 2.3 Tutoriales

| Tutorial | Id | Pasos | Condición de cada paso | Se evalúa en | Se guarda en |
| --- | --- | --- | --- | --- | --- |
| Construcción | `build` | 5 | `command`, `tank`, `engine`, `parachute` (pieza unida con `HasParachute`), `valid` (estructura válida) | `BuildTutorial.cs:20-58`; `Editor.cs:2300-2310` | `partida.json` (`TutorialSave`), vía `GameFlow.Tutorials` (`GameFlow.cs:307-326`) |
| Vuelo | `flight` | 4 | `launch` (modo ≠ `Landed`), `altitude` (> 1 000 m), `stage` (etapa activa > 0), `landed` (apoyado o amerizado) | `FlightTutorial.cs:22-57`; `Main.cs:1852-1886` | Ídem |

Los dos tutoriales avanzan solos: no hay botón, menú ni forma de reiniciarlos
salvo `Delete` en el editor (que rehace la nave y el tutorial de construcción,
`Editor.cs:2461-2466`) o empezar partida nueva.

### 2.4 Qué está cableado y qué no

**Cableado**

- Los tres desafíos existen, se eligen por progreso guardado y avanzan en vuelo
  (`ChallengeCatalog.cs:40-77`, `Main.cs:1737-1804`).
- El desafío activo, sus pasos cumplidos y el estado se ven en el HUD
  (`Main.cs:1749` → `Hud.Format.cs:202-218`) y en el hub (`Hub.cs:169-188`).
- El progreso se persiste en `desafios.json` (lectura `Main.cs:4295-4314`,
  escritura `:4323-4327`).
- El premio de misión y el contador de misiones se escriben en `carrera.json`
  (`Main.cs:1909-1917`, `:4356-4369`).
- Los dos tutoriales se evalúan y se marcan (`Editor.cs:2310`, `Main.cs:1885`).

**No cableado**

- **Premio por desafío**: cero por diseño declarado (`ChallengeCatalog.cs:13-15`).
- **Pantalla de fin de misión / de desafío**: no existe; el cierre es un aviso de
  5 s (`Hud.cs:616-624`).
- **Lista de desafíos con detalle y agrupación por cuerpo**: el hub lista tres
  líneas planas y el estado en castellano (`Hub.cs:176`, `:182-186`); `Challenge`
  no tiene campo de planeta.
- **Tutoriales como pantalla**: no hay puerta común; se disparan dentro de las
  escenas.
- **Persistencia del paso de desafío y del tutorial al completarse**: ambos viven
  en memoria hasta un `F5` (`Main.cs:4434-4436`) o hasta guardar desde el editor;
  cerrar el juego sin guardar pierde el paso recién cumplido.
- **Recarga al cargar**: `F9` no vuelve a leer carrera ni desafíos
  (`C13-REVISION.md:107`), así que aterrizar, cobrar, `F9` y volver a aterrizar
  paga dos veces por el mismo vuelo.

---

## 3. Escenas y las 28 banderas

### 3.1 Escenas y pantallas

| Escena `.tscn` | Script | Qué es |
| --- | --- | --- |
| `Menu.tscn` | `Menu.cs` | Menú principal: 7 botones + 2 naves de ejemplo (`Menu.cs:107-113`, `:131-137`); monta `SettingsPanel` y `DifficultySelector` como paneles (`:343-353`) |
| `Hub.tscn` | `Hub.cs` | Hub de carrera: cabecera, 3 desafíos, 6 mejoras, 4 acciones (`Hub.cs:67-85`) |
| `Editor.tscn` | `Editor.cs` | Editor: paleta, rejilla, barra de estado, tienda `F7` |
| `Main.tscn` | `Main.cs` | Vuelo: renderer, HUD, `PauseMenu`, `SandboxPanel` |

Cuatro `.tscn` en total, y cinco pantallas se construyen
por código, sin escena propia: `SettingsPanel`, `DifficultySelector`, `PauseMenu`,
`SandboxPanel` y `UpgradeShop`.

### 3.2 Las 28 banderas

Medido: `21` en `$autotests` + `--perf-test` + `6` en `$escenasExplicitas`
(`tools/verify.ps1:197-243`). `--perfil` no es una bandera de escena: es el
modificador de `--perf-test` (`SelfTest.World.cs:629`), y por eso el mismo barrido
encuentra **29 coincidencias y 28 únicas**.

| # | Bandera | Escena que la corre | Qué corre | Headless |
| ---: | --- | --- | --- | --- |
| 1 | `--autotest` | `Menu.tscn` (principal) | `RunFlightTest` (`SelfTest.cs:41`) | sí |
| 2 | `--menu-test` | `Menu.tscn` | `Menu._Ready` (`Menu.cs:163`): botones, naves, geometría, aviso, pantallas | sí |
| 3 | `--pause-test` | `Menu.tscn` | `RunPauseTest` (`SelfTest.cs:191`), incluye trucos (`SelfTest.Pause.cs:234-240`) | sí |
| 4 | `--burn-test` | `Menu.tscn` | `RunBurnTest` (`:65`) | sí |
| 5 | `--moon-test` | `Menu.tscn` | `RunMoonTest` (`:83`) | sí |
| 6 | `--node-test` | `Menu.tscn` | `RunNodeTest` (`:47`) | sí |
| 7 | `--band-test` | `Menu.tscn` | `RunBandTest` (`:53`) | sí |
| 8 | `--transfer-test` | `Menu.tscn` | `RunTransferTest` (`:59`) | sí |
| 9 | `--system-test` | `Menu.tscn` | `RunSystemTest` (`:89`) | sí |
| 10 | `--design-test` | `Menu.tscn` | `RunDesignTest` (`:101`) | sí |
| 11 | `--abort-test` | `Menu.tscn` | `RunAbortTest` (`:71`) | sí |
| 12 | `--eva-test` | `Menu.tscn` | `RunEvaTest` (`:77`) | sí |
| 13 | `--mixed-test` | `Menu.tscn` | `RunMixedTest` (`:95`) | sí |
| 14 | `--hud-test` | `Menu.tscn` | `StartHudSelfTest` (`:116`) | **parcial**: la fila de píxeles se saltea |
| 15 | `--revert-test` | `Menu.tscn` | `RunRevertTest` (`:161`) | sí |
| 16 | `--teleport-test` | `Menu.tscn` | `RunTeleportSurfaceTest` (`:185`) | sí |
| 17 | `--base-test` | `Menu.tscn` | `RunBaseTest` (`:122`) | sí |
| 18 | `--save-test` | `Menu.tscn` | `RunSaveTest` (`:128`) | sí |
| 19 | `--fleet-test` | `Menu.tscn` | `StartFleetSelfTest` (`:146`) | sí |
| 20 | `--mar-test` | `Menu.tscn` | `RunWaterOrderTest` (`:173`) | sí |
| 21 | `--career-test` | `Menu.tscn` | `RunCareerTest` (`:107`) | sí |
| 22 | `--perf-test` | `Menu.tscn` | `RunPerformanceTest` (`:167`) | sí, **cifra dependiente de la máquina** (`verify.ps1:221-230`) |
| 23 | `--editor-test` | `res://Scenes/Editor.tscn` | `RunEditorSelfTest` (`Editor.cs:150`), incluye la tienda (`:1010`) | sí |
| 24 | `--click-test` | `res://Scenes/Main.tscn` | `StartClickSelfTest` (`SelfTest.cs:35`) | sí |
| 25 | `--color-test` | `res://Scenes/Main.tscn` | `StartColorSelfTest` (`:155`) | sí (mide marcas de `_Draw`, no píxeles: `SelfTest.Color.cs:167-195`) |
| 26 | `--world-test` | `res://Scenes/Main.tscn` | `RunWorldTest` (`:179`) | sí |
| 27 | `--hub-test` | `res://Scenes/Hub.tscn` | `Hub._Ready` → `RunHubTest` (`Hub.cs:93`) | sí |
| 28 | `--f9-test` | `res://Scenes/Main.tscn` | `StartLoadApplySelfTest` (`:137`) | sí |

Las 21 primeras corren sobre la escena principal porque `SelfTest.TryRun` se llama
desde `Menu._Ready` (`Menu.cs:33`) y desde `Main._Ready` (`Main.cs:213`); las seis
explícitas necesitan su escena (`verify.ps1:232-243`).

### 3.3 Qué exige ventana de verdad

**Ninguna de las 28 exige ventana para correr**: `verify.ps1` las lanza todas con
`--headless` (`:888-890`, `:951-953`, `:1036`). Lo que sí cambia:

| Bandera | Qué no se mide sin ventana | Línea |
| --- | --- | --- |
| `--hud-test` | La fila que cuenta píxeles de la nave y mide la banda contra el framebuffer: sin ventana imprime `imagen=sin_ventana nave_px=0` y da la comprobación por buena | `SelfTest.Hud.cs:3448-3492` (`:3492`: `DisplayServer.GetName == "headless" \|\| shipPixels > 0`) |
| `--perf-test` | Nada de dibujo, pero el presupuesto de tiempos depende de la máquina y por eso sólo decide con `--perfil` | `verify.ps1:221-230` |

Y las **16 filas V1–V16 de C08** no son banderas: son la medición con ventana que
cubre lo que ninguna escena mide. `C08-VERIFICACION-VISUAL.md:169-181` declara las
cinco cosas que sólo ve un observador: contraste, tamaño efectivo de fuente,
respuesta a la entrada real, orden de capas y aspecto de estirado.

### 3.4 Qué pantallas nunca se vieron con ojo humano

Las 16 filas de C08 cubren menú, dificultad, ajustes, editor, telemetría, franja y
bitácora, pausa, mapa, vista del sistema, HUD de carrera, Alt+clic, teclas, idioma,
resolución, color y agua, y nombres largos. **No hay fila para**:

| Pantalla | Estado | Evidencia |
| --- | --- | --- |
| **Hub de carrera** (`Carrera`) | Verificado sólo en headless (`HUBTEST`, `SelfTest.Hub.cs`) | `C08-VENTANA-RESULTADO.md` no tiene fila de hub; `C12-ACEPTACION.md:105` lo da por cerrado por el ítem 540 |
| **Tienda de mejoras** (`F7` en el editor) | Verificado en headless (`RunShopStatesTest`, `Editor.cs:1010`); el paso 4 de C08 lo nombra pero la fila V4 sólo describe paleta y estado | `C08-VERIFICACION-VISUAL.md:142`; `C08-VENTANA-RESULTADO.md:195` |
| **Trucos** (`Cheats`) | Sólo se vio el botón de la pausa (`C08-VENTANA-RESULTADO.md:196`); el panel no | `SelfTest.Pause.cs:234-240` lo cubre sin ventana |
| Hub en estado **sin carrera** (`Sin carrera iniciada`) | Nunca | `Hub.cs:146-152` |
| **Vacío de la bitácora** | Declarado **no ejecutado**: no es alcanzable en un vuelo real | `C08-VENTANA-RESULTADO.md:279-293` |
| Resoluciones 1600x900, 2560x1440 y 3840x2160 | Nunca: sólo 1280x720 y 1920x1080, más 960x540 por arrastre | `C08-VENTANA-RESULTADO.md:66`; `VideoModes.cs:27-34` |

---

## 4. R09 — las doce divergencias de piezas

**Advertencia de vigencia, antes de la tabla:**
**anterior a los ítems 398 y 400**. El catálogo de este worktree ya está corregido en
las doce filas, y el propio código lo declara: `PartCatalog.cs:148-149` (`El item 398
corrigio la masa seca a 5 t y el item 400 la capacidad a las 45 t`) y `:545`
(`desde el item 398 ya no levanta un nucleo de sonda de 3 t`). La prueba del catálogo
fija el efecto agregado: el premio pasó de 196 a 198 créditos y el catálogo se cubre
en 25 vuelos (`CareerTests.cs:189-191`, `:238-241`). Se presentan las doce filas tal
como el documento las midió, con el valor del catálogo hoy al lado. **No se decide
nada**: si el documento debe reescribirse o el catálogo revertirse, es otra unidad.

| # | Pieza | Magnitud | Original | ORS en el documento | ORS hoy | Efecto en el juego |
| ---: | --- | --- | --- | --- | --- | --- |
| 1 | `probe_core` | Masa seca | 3 t (`PR:58`, `PC:91`) | **0,2 t (15× menos)** | **3,0** (`PartCatalog.cs:90`) | Es el mando de toda nave no tripulada. Con 0,2 t una sonda pesaba como un paracaídas; con 3 t el globo (2,01 t de sustentación) ya no la levanta |
| 2 | `tank_2x8` | Masa seca | 5 t (`PC:112`) | **4,00 t (1,25×)** | **5,00** (`:150`) | Junto con la fila 12, es el mayor delta absoluto: −10 t de propelente en la pieza más grande del catálogo |
| 3 | `tank_2x8` | Capacidad | 50 t húmedas / 45 netas (`PR:79`, `PC:112`) | **40,00 / 36,00 (1,25×)** | **45,00** (`:151`) | −10 t de combustible y Δv inalterado (misma fracción seca); era la única capacidad divergente |
| 4 | `strut_1x4` | Masa seca | 1,6 t (`PC:129`, con `size = 8`) | **0,20 t (8×)** | **1,6** (`:333`) | Las estructuras se apilan: tres tramos eran 4,2 t de diferencia en una segunda etapa. La correspondencia geométrica sigue discutida: la referencia resuelve `size * 0.2` con `size = 8`, no con cuatro celdas |
| 5 | `battery_1x1` | Masa seca | 0,5 t (`PR:109`, `PC:78`) | **0,08 t (6,25×)** | **0,5** (`:600`) | Se usa en múltiplos: cuatro baterías eran 1,68 t de diferencia |
| 6 | `landing_leg` | Masa seca | 0,5 t (#481) o 0,75 t (#482) (`PC:116-117`) | **0,10 t (5× y 7,5×)** | **0,5** (`:585`) | Un aterrizador de cuatro patas dejaba 1,6 a 2,6 t en la mesa; hoy pesa como la variante #481 |
| 7 | `parachute_2x1` | Masa seca | 0,4 t (`PR:85`, `PC:118`) | **0,12 t (3,33×)** | **0,4** (`:521`) | El área ya estaba cerrada en 166,7 m² efectivos; lo que faltaba era la masa de la pieza que frena el descenso |
| 8 | `heat_shield_2x1` | Masa seca | 0,5 t (#716) o 1,25 t (#721) (`PC:114-115`) | **0,35 t (1,43× y 3,57×)** | **0,5** (`:569`) | Un escudo más liviano favorece el reingreso; hoy coincide con la variante cuyas tolerancias cita el catálogo |
| 9 | `decoupler_2x1` | Masa seca | 0,4 t (`PR:94`, `PC:127`) | **0,18 t (2,22×)** | **0,4** (`:454`) | Va en toda nave de dos etapas. La corrección se ve en la propia prueba de la nave: `TwoStage` pasó de las 14,18 t secas que cita el documento a **14,40 t** (`VesselTests.cs:147`), y esa nave aparece en decenas de aserciones |
| 10 | `docking_port_1x1` | Masa seca | 0,2 t (`PR:61`, `PC:94`) | **0,10 t (2×)** | **0,2** (`:656`) | Cada puerto de atraque pesaba la mitad; se usa en pares |
| 11 | `fairing_2x2` | Masa seca | 0,07 / 0,1057 / 0,3719 t (`PR:74-76`, `PC:107-109`) | **0,15 t** (sin pieza 1:1) | **0,1057** (`:476`) | No hay correspondencia 1:1: la referencia tiene tres carenados por tamaño. Hoy coincide con el #739, el más cercano |
| 12 | `strut_1x1` | Masa seca | 0,05 t (`PC:128`, `size = 0,5`) | **0,06 t (1,2×, la única más pesada)** | **0,05** (`:318`) | Diferencia cosmética; rompía la lectura «todas las derivas van en la misma dirección» |

Lectura de estado, sin decidir: **12 de 12 coinciden hoy con la fila de la referencia que
el documento cita.** Cuatro de ellas (`landing_leg`, `heat_shield`, `fairing`,
`strut_1x4`) eligen una variante o toleran una correspondencia geométrica discutida;
eso queda anotado en la propia tabla del documento y no cambió.

Lo que el barrido no cubre y sigue sin cubrir: no mide física en vuelo, no compara
categoría, precio ni dimensiones, y **todo cambio de masa mueve el precio de carrera**
(`CareerRules.cs:117-122`) y con él el premio de misión (`:200-218`), que es
exactamente el 196 → 198 documentado en `CareerTests.cs:189-191`.

---

## 5. R32 — qué lógica de `game/` se podría probar sin motor

`Ors.Core.Tests` referencia **sólo** `src/Ors.Core` (`Ors.Core.Tests.csproj:18`): nada
de `game/` compila a `tests/`. Quedan tres caminos: **mover la lógica al núcleo**
(§5.1), **la técnica de fuente** que ya se usa (§5.3) y **lo que sólo se ve con motor
o ventana** (§5.2).

### 5.1 Lógica que no necesita motor

De las nueve filas, **una ya está cerrada** en el núcleo con prueba propia
(`SaveSlotService`); las ocho restantes siguen en `game/` sin prueba ejecutable.

| Lógica | Archivo:línea | Por qué no necesita motor | Cómo se probaría |
| --- | --- | --- | --- |
| **Economía del vuelo** (`Observe`: umbral de despegue, pestillo `_airborne`, `_wasLanded`, pago) | `game/Scripts/FlightIncome.cs:57-98`, `:30` | Máquina de estado pura sobre `CareerState` y `FlightSimulator`; no toca un solo tipo de Godot | Moverla a `Ors.Core.Career`: aterrizar sin despegar no paga; despegar, aterrizar y volver a aterrizar paga una vez por vuelo (`C13-REVISION.md:46`) |
| **Política de aparición** (`SpawnState`: 720 muestras hasta el primer tramo sin agua, altura `Radius + terreno + 0,5`) | `game/Scripts/Main.cs:751-774`, usado en `:253` | Aritmética determinista sobre `SolarSystem`, sin nodos | Probar que una partida nueva aparece en tierra firme y que el ángulo barrido no cambia de paso sin querer (`C13-REVISION.md:49`) |
| **Rotación de desafíos** (`AdvanceChallengeState`, `ActiveChallenge`) | `game/Scripts/Main.cs:1776-1805`, `:1817-1829` | Sólo `Challenge`, `ChallengeProgress` y `FlightSimulator`; ya es `internal static` justamente para que la pruebe la escena | Probar los tres desafíos en orden, el fallido que se vuelve a proponer y el cuarto que no existe (`:1763-1768`) |
| **Colocación y carrera del editor** (`Place`: `Math.Floor` de la celda, `IsUnlocked`, aviso de mejora) y `CareerLaunchRejection` | `game/Scripts/Editor.cs:2530-2560`, `:2669-2675` | La decisión es de núcleo (`CareerRules`, `Vessel.Add`); la escena sólo redondea y redacta | Probar en el núcleo el encaje de rejilla y el rechazo por pieza bloqueada; la mitad barata del editor no tiene prueba (`C13-REVISION.md:56`) |
| **Formato con que se guarda `partida.json`** | `src/Ors.Core/Persistence/SaveSlotService.cs:19-50` | **Ya está en el núcleo y ya es probable**: la regla `Count > 1` salió de `Main.ApplySaveKey` y vive en `WritesFleetEnvelope` (`:26-27`), con prueba propia (`SaveSlotTests.cs:139-158`) | Cerrado: era el hallazgo C1 de C13 y ya no aplica |
| **Progreso de tutoriales al arrancar** (`TutorialsForStart`: nueva partida en fábrica, continuar relee, archivo roto en fábrica) | `game/Scripts/GameFlow.cs:336-352` | Policy pura sobre `SaveGameService.ReadTutorials` | Probar los tres casos con textos de `partida.json`, sin escena |
| **Lectura del hub** (`Reload`: carrera por `Main.LoadCareerProgress`, desafíos con reserva ante archivo roto, aviso combinado) | `game/Scripts/Hub.cs:102-135` | Es I/O de archivos y tipos de núcleo; el hub no escribe | Probar los cuatro casos: sin archivo, archivo válido, archivo ilegible y aviso concatenado |
| **Nombres y etiquetas de teclas** (`ActionName`, `ActionKey`, `KeyLabel`) | `game/Scripts/KeyMap.cs:152-185` | Cadenas y `Localization`; no hay nodo | Probar que cada `KeyAction` tiene clave y que la derivación de `ActionKey` coincide con la que re-deriva `LocalizationTests.cs:755-762` — hoy no coinciden por construcción: la prueba la copia |
| **Formato de las líneas del HUD** (17 funciones puras) | `game/Scripts/Hud.Format.cs:32-265` | Reciben números y tipos de núcleo; devuelven cadenas | Moverlas a `Ors.Core.Text` o duplicar la tabla de textos; hoy sólo se comprueba, por fuente, que las claves existan |

### 5.2 Lógica que exige motor o ventana

| Lógica | Archivo:línea | Por qué |
| --- | --- | --- |
| Reconstrucción de la sesión al cargar (`HandleSaveOutcome`, `ApplyLoadedFlight`: flota, renderer, HUD, perfil, ancla de F4) | `game/Scripts/Main.cs:4421-4540` | Reemplaza nodos vivos; sin árbol no hay qué reemplazar (y ninguna prueba lo apela, `C13-REVISION.md:108`) |
| Medición en píxeles del HUD | `game/Scripts/SelfTest.Hud.cs:3448-3492` | Sin framebuffer no hay imagen que contar |
| Oclusión, foco, entrada real, aspecto | — | Ninguna escena imprime orden de capas ni respuesta a entrada real (`C08-VERIFICACION-VISUAL.md:179-181`) |
| Resolución de una tecla fija a un rol (`FixedRoleFor`, `FixedDispatch`) | `game/Scripts/Main.cs:3453-3549` | Depende del enum `Key` de Godot y de `KeyBindings.Fixed` a la vez |
| Dibujo del mundo y del mapa | `game/Scripts/WorldRenderer.cs` | Geometría de `_Draw`; corre headless pero se mide por marcas (`SelfTest.Color.cs:167-195`), no por imagen |

### 5.3 Qué cubre hoy la técnica de fuente

`Ors.Core.Tests` lee `game/Scripts/*.cs` como texto y afirma invariantes de cableado.
Es la única forma de tocar `game/` desde `dotnet test`:

| Prueba | Qué afirma |
| --- | --- |
| `ClavesUsadasEnElJuegoTests.cs:63-90` | Toda clave literal del juego existe en las dos tablas y no se traduce a sí misma; barre los 37 archivos (`:178`) |
| `GravedadDeContactoTests.cs:31-59` | Ningún archivo de producción de `game/` lee `body.GravityAt(...)`; sólo los `SelfTest.*` (`:43-53`) |
| `GravedadDeContactoTests.cs:61-79` | El HUD consulta la puerta del simulador (`Sim.ContactGravityMagnitudeAt |
| `LocalizationTests.cs:471-472` | `Main.cs` y `Hud.Format.cs` no escriben texto suelto |
| `LocalizationTests.cs:133`, `:193` | `SandboxPanel.cs` y `PauseMenu.cs` toman sus textos de la tabla |
| `TextosConUnSoloDuenoTests.cs:151` | `Hud.cs` no duplica textos |
| `TelemetryEventTests.cs:482` | Forma de los renglones de `Hud.Log.cs` |
| `TerrainSeedTests.cs:131-132` | `DifficultySelector` no inventa la semilla: la lee del núcleo |

Lo que la técnica **no** puede: ejecutar la lógica, y por eso los ocho puntos
abiertos de §5.1 siguen ciegos aunque su texto se lea.

### 5.4 Cifras de la capa, medidas en este worktree

| Medida | Valor | Comando |
| --- | ---: | --- |
| Archivos en `game/Scripts` | 37 | `Get-ChildItem game\Scripts\*.cs` |
| Líneas totales | 31 196 | `(Get-Content $_.FullName).Count` sumado por archivo |
| Líneas no vacías | 27 064 | `Get-Content \| Measure-Object -Line` |
| `SelfTest.*`: archivos / líneas totales / no vacías | 15 / 16 140 / 13 959 | idem, filtrado por nombre |
| Producción: archivos / líneas totales / no vacías | 22 / 15 056 / 13 105 | idem, sin `SelfTest*` |

`C13-REVISION.md:50` publicó `30 190` totales y `26 179` no vacías, con `15 458` en
`SelfTest.*` y `14 732` de producción; esos dos últimos **suman 30 190**, o sea que
C13 los contó también como líneas totales. Con la misma vara: hoy `SelfTest.*` tiene
16 140 y la producción 15 056, ambas por encima de C13, y el total sube a 31 196.
La comparación cierra con el worktree, que sumó `Hub.cs` y `SelfTest.Hub.cs` y
reacomodó varios `SelfTest.*`.

Lo que sí se sostiene: **más de la mitad de las líneas de `game/Scripts` son
`SelfTest.*`** (16 140 de 31 196), así que «capa sin pruebas» describe mejor a las
15 056 líneas de producción que al total.

---

## 6. Accesibilidad y legibilidad

### 6.1 Resoluciones

| Dato | Valor | Fuente |
| --- | --- | --- |
| Resoluciones ofrecidas | **5**: 1280x720, 1600x900, 1920x1080, 2560x1440, 3840x2160 | `VideoModes.cs:27-34` |
| Base del lienzo | 1280x720 | `project.godot` (`viewport_width`/`viewport_height`) |
| Escalado | `canvas_items`: todo crece o se achica con el lienzo | `project.godot` (`window/stretch/mode`) |
| Medido en ventana | 1280x720 (1:1), 1920x1080 (1,5×) y 960x540 (0,75×, por arrastre de borde) | `C08-VENTANA-RESULTADO.md:66` |
| Aspecto no 16:9 | Barras negras a los costados, sin estirado | `C08-VENTANA-RESULTADO.md:66` |
| Ventana en 1920x1080 sobre escritorio 1920x1080 | No se recoloca: la franja inferior queda detrás de la barra de tareas | `C08-VENTANA-RESULTADO.md:66` |

**No medido:** 1600x900, 2560x1440, 3840x2160; comportamiento en pantalla completa
más allá de lo que informa el rótulo `Aplicado:` (`C08-VENTANA-RESULTADO.md:194`).

### 6.2 Idiomas

| Dato | Valor |
| --- | --- |
| Idiomas ofrecidos | **2**: español e inglés (`SettingsPanel.cs:21-25`) |
| Texto visible | Tabla `Localization` con dos columnas. `Menu` y `Editor` aplican el idioma al abrir la escena (`Menu.cs:47`, `Editor.cs:119`); el hub **no** lo aplica ni pasa por la tabla |

Huecos concretos, medidos en este worktree:

- **El hub no pasa por la tabla**: `CARRERA`, `DESAFIOS`, `MEJORAS`, `Saldo`,
  `Misiones completadas`, `Desafio activo`, `cumplido/pendiente/fallido`,
  `Rama`, `comprada`, `Construir`, `Reanudar`, `Ajustes`, `Volver` están escritos a
  mano (`Hub.cs:68`, `:74`, `:80`, `:143-151`, `:176`, `:182-186`, `:200`,
  `:211-220`, `:248-253`). El autotest lo confirma: busca el botón por el literal
  `"Reanudar"` (`SelfTest.Hub.cs:246`).
- **La tienda de mejoras tampoco**: `Cerrar (F7)` y la ayuda de compra son literales
  (`UpgradeShop.cs:97`, `:122`).
- **Los avisos que `Main.cs` escribe a mano siguen en castellano**, incluido el de
  la misión cobrada (`Hud.cs:531`; `Main.cs:1914-1916`).
- **Acentos inconsistentes en castellano**: `Fácil`, `Difícil` y `Dificultad
  térmica` llevan acento; `Menu principal`, `Espanol`, `Dificultad de paracaidas` y
  `Fisica hasta` no (`C08-VENTANA-RESULTADO.md:96-98`).
- La bitácora ya está traducida (`C08-VENTANA-RESULTADO.md:275`), pero su estado
  vacío nunca se vio en ventana (`:279-293`).
- **Las teclas fijas no se pueden reasignar**: `P`, `M`, `V`, `F2`, `F6` y `F7`
  están reservadas por diseño, y las continuas (`W`/`S`, `A`/`D`, las flechas y
  `Shift`) también (`KeyBindings.cs:239-249`); sólo las 30 acciones del mapa se
  reasignan (`:255-291`).

### 6.3 Tamaños de texto

| Pantalla | Tamaños declarados (px lógicos) | Fuente |
| --- | --- | --- |
| HUD: telemetría / franja de controles / bitácora | 17 / 13 / 13 | `Hud.cs:152-164` |
| Menú: título / lema / tagline / botones | 42 / 19 / 12 / 18 | `Menu.cs:65`, `:77`, `:89`, `:268` |
| Ajustes: títulos / filas / valor aplicado | 30 / 15 / 12 | `SettingsPanel.cs:138`, `:409`, `:222` |
| Hub: títulos de bloque / saldo / filas | 30 / 18 / 15, 14, 13, 12 | `Hub.cs:68-83`, `:143-151` |
| Pausa: título / botones / estado | 34 / 17 / 13 | `PauseMenu.cs:73`, `:181`, `:93` |
| Hub (aviso de lectura) | 12 | `Hub.cs:164` |

Efecto del escalado medido: la franja de 13 px queda en **9,75 px** a 960x540 y sigue
legible según el observador (`C08-VENTANA-RESULTADO.md:58`); el tagline de 12 px con
alfa 0,55 es «lo más débil del menú: legible pero al límite» (`:53`).

**No medido:** tamaño físico, DPI del sistema, rasterizado del glifo. `C08` lo
declara: se mide el rectángulo con la fuente del tema, no el glifo
(`C08-VERIFICACION-VISUAL.md:178`). **No existe** opción de tamaño de texto ni
escala de interfaz: los tamaños son constantes en el código.

### 6.4 Contraste

Lo único medido es cualitativo, y sale de C08:

| Elemento | Observación | Fuente |
| --- | --- | --- |
| Telemetría sobre cielo y terreno | Contraste correcto | `C08-VENTANA-RESULTADO.md:57` |
| Banda opaca detrás de la telemetría | Píxel `#000000` dentro de la banda y `#72ADFF` justo afuera: el corte es real | `:193` |
| Franja de controles | Alfa 0,65 sobre el fondo; legible a R-A y R-C | `Hud.cs:160`; `:58` |
| Etiquetas del mapa sobre el azul del cuerpo | Se leían sólo por el contorno negro: contraste bajo, resuelto después con la banda | `:60` |
| Tagline del menú | 12 px, alfa 0,55: el texto más débil | `:53` |

**No medido en ningún documento:** relación de contraste numérica, daltonismo,
brillo de pantalla, modo de alto contraste. `C08-VERIFICACION-VISUAL.md:177` lo
declara fuera de alcance y **no se va a inventar aquí**.

### 6.5 Resumen: medido y no medido

| Aspecto | Medido | No medido |
| --- | --- | --- |
| Resolución | 2 de 5 en ventana (1280x720 y 1920x1080) más 960x540 por arrastre | 1600x900, 2560x1440, 3840x2160 |
| Escalado | 0,75× / 1× / 1,5× y barras negras | Legibilidad de cada pantalla a 960x540 salvo menú, franja y vista del sistema |
| Idioma | ES y EN en menú, ajustes, dificultad, HUD, pausa, editor, bitácora | Hub y tienda (sin tabla); avisos de `Main`; acentos |
| Tamaño de texto | Rectángulos con la fuente del tema | Glifo rasterizado, DPI, tamaño físico |
| Contraste | Observación de observador en cinco filas | Cifra, daltonismo, brillo |
| Entrada | 15 teclas y Alt+clic con teclado y ratón reales | Navegación por teclado en menú y hub (no hay manejo explícito: `Menu.cs` y `Hub.cs` no implementan `_Input`), gamepad, IME, repetición de tecla |
| Capas / oclusión | Pausa sobre HUD sobre renderer, aviso sobre el mundo | z-order automatizado |

---

## 7. Comandos usados para las cifras propias

`powershell
# 28 banderas de escena (21 + 1 de perfil + 6 explícitas)
Select-String -Path game\Scripts\*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches |
  ForEach-Object { $_.Matches.Value } | Sort-Object -Unique     # 29 coincidencias, 28 únicas

# tamaño de la capa de juego
$f = Get-ChildItem game\Scripts\*.cs
($f | ForEach-Object { (Get-Content $_.FullName).Count } | Measure-Object -Sum).Sum   # 31196
($f | ForEach-Object { (Get-Content $_.FullName | Measure-Object -Line).Lines } | Measure-Object -Sum).Sum  # 27064

# valores vigentes del catálogo (las doce filas de R09)
Select-String -Path src\Ors.Core\Parts\PartCatalog.cs -Pattern 'Id = "|DryMass|FuelCapacity'
`

No se ejecutó Godot ni `dotnet test`: esta unidad no cambió código y otras cuatro
unidades estaban leyendo el mismo worktree.

---

## Key Learnings

1. **La misión no tiene pantalla: tiene un cobro.** El camino mínimo termina en un
   aviso de cinco segundos y un `Funds +198` escrito en `carrera.json`; lo que el
   jugador percibe como «misión» es el aterrizaje, y el desafío que lo motivó no
   paga nada y sólo se guarda con `F5`. Cualquier inventario que pida «pantalla de
   misión» está pidiendo algo que el juego no tiene.
2. **La ventana dejó de ser necesaria para verificar y sigue siendo necesaria para
   saber.** Las 28 banderas corren en headless; exactamente una fila de una de ellas
   (`--hud-test`) se saltea sin framebuffer. Lo que ninguna bandera cubre son
   contraste, tamaño efectivo de fuente, oclusión y entrada real, y por eso C08
   sigue siendo la única evidencia de esas cuatro cosas.
3. **R09 ya no es una lista de deudas: es una lista vencida.** El catálogo coincide
   hoy con la referencia en las doce filas y el propio `PartCatalog` cita los ítems
   398 y 400; el documento sigue presentándolas como abiertas y hasta calcula el
   premio con el valor anterior (196 contra los 198 que fija la prueba). Un informe
   que copie
   que no existen.
