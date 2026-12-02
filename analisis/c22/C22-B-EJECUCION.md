# C22-B — Ejecución de las misiones obligatorias y los controles negativos

Unidad `C22-B` del paquete ORBITAL_C19_C24_V3_2. Worktree `ors-c22-b`.
Fecha de ejecución: 02/12/2026. No se usó `git`. En la primera pasada no se
editó `src/`, `game/`, `tools/` ni `TODO.md`.

**Cierre posterior:** los siete requisitos que quedaron `NO_MEDIDO` se
instrumentaron en `game/Scripts/SelfTest.C22.cs` (banderas `--c22-test`,
`--c22-drop-test` y `--c22-reopen-test`) y las filas de abajo ya traen su
literal. El resto del informe —las 29 filas que ya estaban medidas— no se tocó.

## Decisión que fija la lista

`D-10` (`analisis/DECISIONES-PENDIENTES.md:197`) quedó **decidida por el
propietario** en la opción (a): **diez pantallas del camino mínimo + tres
desafíos + dos tutoriales (`BuildTutorial`, `FlightTutorial`) + trece controles
negativos. Sin flota ni bases.**

**Discrepancia de registro, con evidencia:** al ejecutar, `analisis/DECISIONES-PENDIENTES.md:197`
todavía termina en `| pendiente |`, no en `DECIDIDA 02/12/2026`. La decisión (a)
llegó por el encargo, no por el archivo de este worktree. Ese archivo está fuera
de la superficie de esta unidad y no se tocó; queda como riesgo para el padre.

## Método

- `dotnet build <repo>-worktrees\ors-c22-b\Ors.slnx` → `Compilación correcta`,
  `Ors.Game -> game\.godot\mono\temp\bin\Debug\Ors.Game.dll`.
- Cada escena se lanzó **una por vez**, en primer plano, con tope de reloj de
  180 s y con un `APPDATA` propio en
  `%TEMP%\opencode\ors-c22b-<bandera>-<guid>`, borrado al terminar cada corrida;
  así `ajustes.json`, `partida.json`, `desafios.json`, `carrera.json` y
  `diseno.json` del jugador real no se tocan. `Get-Process Godot*` antes y
  después: cero procesos vivos al cerrar.
- Escenas sin ventana: `--headless --path <game> [escena] -- --<bandera>`.
  `--hud-test` es la única con ventana real (exige framebuffer), con
  `--quit-after 200000`.
- Las pantallas se miden **por bandera**, no como un recorrido continuo: el
  propio guion deja constancia de que no existe un recorrido punta a punta
  instrumentado (`C22-GUION.md:199-202`).
- Los controles que el arnés de escena no imprime se cubren con pruebas del
  núcleo (`tests/Ors.Core.Tests`) y se pega el nombre de la prueba que pasó.

## 1. Las diez pantallas del camino mínimo

Orden y acción según `PRE19-J.md:16-27` (la tabla de diez pantallas que toma
`D-10`).

| # | Pantalla | Instrumento | Literal | Veredicto | Evidencia |
| ---: | --- | --- | --- | --- | --- |
| 1 | Menú principal | `--menu-test` | `MENUTEST OK` | PASA | `MENUTEST botones=7 titulo="ORBITAL ROCKET SIMULATOR" naves=2 idioma_arranque=Spanish lema="Construye. Despega. Explora."`; `MENUTEST aviso … separacion=16 toca=False sin_tocar=True` (`P1`) |
| 2 | Editor, paleta | `--editor-test` | `EDITORTEST OK` | PASA | `EDITORTEST catalogo=30 paleta=30 seleccionadas=30 faltan=ninguna repetidas=0 texto=ok`; `EDITORTEST clics boton="Cápsula pequeña" rect=12,56/222x31 elegida=True piezas_tras_paleta=0 celda=657,602 colocada=True … ok=True` |
| 3 | Editor, barra + `Enter` | `--editor-test` | `EDITORTEST OK` | PASA | estructura y puerta de carrera: `EDITORTEST piezas=10 etapas=1 masa=93,80 valida=True tutorial=completo tutorial_guardado=True`; `EDITORTEST carrera estructura=True bloqueado=True comprada=True permitido=True aviso="No se puede lanzar: la pieza 'engine_hawk' no está desbloqueada."` (la tecla `Enter` no se simula; se mide la puerta que ella invoca) |
| 4 | Vuelo, `Enter` enciende motores + foto | `--mixed-test` | `MIXEDTEST OK` | PASA | `MIXEDTEST 12b lanzar apoyada=True modo=Physics motor=True foto=True vuelve_apoyada=True altura=1505,324/1505,294 m ok=True`; `MIXEDTEST 12 teclas_vuelo separar=True lanzar=True abortar=True trasvasar=True flota=True ok=True` |
| 5 | Vuelo, `W`/`S` acelerador y `A`/`D` giro | `--c22-test` | `C22TEST p5 OK` | PASA | `C22TEST p5 listo=True acelerador=0,000->0,197->0,166 eje=0,197/0,166 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True`. Las teclas entran por `Input.ParseInputEvent` + flush, el mismo motor de entrada de una ventana real, y se mide la acumulación de `Main.cs:876-895` y su copia al simulador en `ApplyManualAxes` (`Main.cs:2041-2044`) |
| 6 | Vuelo, superar 1 000 m arma el despegue | `--career-test` | `CAREERTEST OK` | PASA | `CAREERTEST inicio=1200 plataforma=0 premio=198 … saldo=1398 misiones=1 … salto=0 salto_pico=200 salto_sin_premio=True … pago=True` (un salto de 200 m no paga; el descenso desde 1 100 m sí) |
| 7 | Vuelo, `F` paracaídas + contacto | `--mixed-test` + `--career-test` | `MIXEDTEST OK`, `CAREERTEST OK` | PASA | `MIXEDTEST 13b paracaidas despliega=True aviso="Paracaidas desplegados." area=6,00 m2 otra_tecla=True … ok=True`; `CAREERTEST … impacto=1,03 aterrizo=True suave=True` |
| 8 | HUD, aviso + `carrera.json` | `--career-test` | `CAREERTEST OK` | PASA | `CAREERTEST … premio=198 esperado=198 ancla=True … saldo=1398 misiones=1 … guardado=True visible=True linea=Fondos: 1398 creditos`; `CAREERTEST compra=engine_hawk precio=435 saldo=963 descontado=True`. El texto literal del aviso de 5 s no se imprime; sí la línea de fondos y el archivo |
| 9 | HUD, `F5` guarda `partida.json` y `desafios.json` | `--save-test` + `--c22-test` | `SAVETEST OK`, `C22TEST p9 OK` | PASA | partida: `SAVETEST 3 vuelo guardado=True/True archivo=True … cargado=True/True … ok=True`. Desafíos: `C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True`: `F5` se aprieta por el motor de entrada, el archivo no existía antes, el HUD deja el aviso «Partida guardada en …» y en disco quedó el mismo paso que la escena tenía en memoria (`Main.SaveChallengeProgress`, `Main.cs:4396`) |
| 10 | `PauseMenu`, `Esc` + Menú principal | `--pause-test` + `--mixed-test` | `PAUSATEST OK`, `MIXEDTEST OK` | PASA | `PAUSATEST inicio_cerrado=True … esc_abre=True esc_cierra=True esc_reabre=True esc_cierra_dos=True panel_unico=True … tabla_en=True`; `PAUSATEST es="PAUSA | Continuar | Guardar partida  (F5) | Cargar partida  (F9) | Trucos | Volver al editor | Menu principal"`; `MIXEDTEST 11 teclas pausa=True` (el salto al menú por el botón no se simula; se mide el panel y su etiqueta) |

## 2. Los tres desafíos

`ChallengeCatalog.cs:13-15`: «No llevan precio ni recompensa». El constructor de
`Challenge` no recibe premio (`ChallengeCatalog.cs:92-100`, `:108-116`,
`:124-139`). El desafío **paga cero**; lo que paga es el aterrizaje
(`CAREERTEST … premio=198`).

| Desafío | Condición exacta | Literal | Premio | Veredicto |
| --- | --- | --- | --- | --- |
| `challenge_10km` | `step_5km` ≥ 5 000 m; `step_10km` ≥ 10 000 m (`ChallengeCatalog.cs:97-98`) | `CAREERTEST desafios activo=challenge_10km,challenge_orbit,challenge_return,challenge_return sembrado=4 nombra=True`; `CAREERTEST desafios rotacion=True siguiente=challenge_orbit aviso="Desafio Alcanzar 10 km: completado …"` (se cumple a 11 km) | 0 | PASA |
| `challenge_orbit` | `step_40km` ≥ 40 000 m; `step_orbit` órbita cerrada (`OrbitReachedStep`, 1 000 m) (`ChallengeCatalog.cs:113-114`) | `Correctas Ors.Core.Tests.ChallengeTests.LosTresDesafiosDelCatalogoTienenPasosAlcanzables`; órbita cerrada de testigo: `AUTOTEST apoapsis=100141 periapsis=91733 periodo=1678` | 0 | PASA |
| `challenge_return` | `step_takeoff` ≥ 1 000 m; `step_downrange` 2 000 m; `step_landing` en `Earth`; `step_soft_touch` impacto > 0 y ≤ 5 m/s (`ChallengeCatalog.cs:129-137`) | `CAREERTEST llegada suave desde=3 tope=5,00 impacto=1,48 aterrizo=True paso=True cierra=True`; `CAREERTEST llegada dura desde=3 tope=5,00 impacto=6,98 aterrizo=True paso=False cierra=False` | 0 | PASA |

## 3. Los dos tutoriales

| Tutorial | Qué deja | Literal | Veredicto |
| --- | --- | --- | --- |
| `BuildTutorial` | Se completa al armar la nave y deja la marca en el progreso | `EDITORTEST … tutorial=completo tutorial_guardado=True`; `Correctas Ors.Core.Tests.TutorialTests.ElTutorialDeConstruccion_CompletaEnOrden`; `EDITORTEST … ok=True` | PASA |
| `FlightTutorial` | Completa con ascenso y regreso; el progreso viaja en la partida | `Correctas Ors.Core.Tests.TutorialTests.ElTutorialDeVuelo_CompletaConAscensoYRegreso`; `SAVETEST 6 tutorial nuevo=True guardado=True/True releido=True sin_bloque=0 ok=True`; `HUDTEST … Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.` | PASA |

## 4. Los trece controles negativos

| # | Qué debe fallar | Literal | Veredicto |
| ---: | --- | --- | --- |
| N1 | `Enter` sin módulo de mando: el editor se queda | `Correctas Ors.Core.Tests.StructureTests.SinModuloDeMando_NoEsVuelable` | PASA |
| N2 | Piezas desconectadas o solapadas: rechazo con motivo | `Correctas Ors.Core.Tests.StructureTests.PiezaFlotante_SeReportaComoDesconectada`; `Correctas Ors.Core.Tests.StructureTests.PiezasSolapadas_InhabilitanLaNave` | PASA |
| N3 | Pieza bloqueada cargada desde disco: el rechazo nombra la pieza | `EDITORTEST carrera estructura=True bloqueado=True comprada=True permitido=True aviso="No se puede lanzar: la pieza 'engine_hawk' no está desbloqueada."`; `Correctas Ors.Core.Tests.CareerTests.UnaPiezaBloqueada_NoDejaConstruir` | PASA |
| N4 | Despegar, no pasar de 1 000 m y volver: no cobra y no avisa | `CAREERTEST … salto=0 salto_pico=200 salto_sin_premio=True` | PASA |
| N5 | Aterrizar otra vez en el mismo vuelo: cobra una sola vez | `CAREERTEST … premio=198 … misiones=1 apoyo_sin_premio=True cambio_sin_premio=True` (miles de `Observe` en el descenso, un solo pago; el re-aterrizaje explícito no está guionado) | PASA |
| N6 | Empezar apoyado y «aterrizar» sin despegar: no cobra | `CAREERTEST … plataforma=0 … apoyo_sin_premio=True cambio_sin_premio=True` | PASA |
| N7 | Destruirse: no cobra y el desafío queda `Failed`; uno cumplido no se arruina | `Correctas Ors.Core.Tests.ChallengeTests.SiLaNaveSeDestruye_ElDesafioFalla` | PASA |
| N8 | Amerizar: **cobra** la misión y **no** avanza `step_landing`/`step_soft_touch` | mitad «no avanza»: `Correctas Ors.Core.Tests.ImpactStepTests.Amerizar_NoCumple`. mitad «cobra»: `C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True` | PASA (el pago entra por el mismo observador de la escena, desde 1 100 m sobre el mar de la Tierra) |
| N9 | Impactar a más de 5 m/s: `step_soft_touch` no se cumple | `Correctas Ors.Core.Tests.ImpactStepTests.UnContactoPorEncimaDeLaTolerancia_NoCumple`; `CAREERTEST llegada dura … impacto=6,98 … paso=False cierra=False` | PASA |
| N10 | Cumplir pasos fuera de orden: imposible | `Correctas Ors.Core.Tests.ChallengeTests.LosPasosSeCumplenEnOrden`; `Correctas Ors.Core.Tests.TutorialTests.NoSePuedeCompletarUnPasoFueraDeOrden` | PASA |
| N11 | `desafios.json` con paso salteado o versión distinta: se rechaza entero | `Correctas Ors.Core.Tests.ChallengeTests.ElProgreso_SeGuardaYCarga` (assert `ChallengeProgress.FromJson` lanza con el paso salteado); `Correctas Ors.Core.Tests.FuzzChallengeProgressTests.CampanaDeDesafios_SoloRechazaConChallengeExceptionYDejaElProgresoCoherente` | PASA |
| N12 | `F9` después de cobrar: hoy paga otra vez | `C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=198 saldo2=1596 vuelve_a_cobrar=True ok=True` | MEDIDO — defecto confirmado: guardar en el aire, aterrizar y cobrar, `F9` sobre la partida anterior al aterrizaje y volver a aterrizar paga dos veces (`C22-GUION.md:149-153`). No se corrigió: la economía vive en `game/` y esta unidad sólo instrumenta |
| N13 | Cerrar sin `F5` y reabrir: el paso de desafío se pierde, el saldo no | `C22TEST n13 cerrar premio=198 saldo=1398 pasos_memoria=2 desafios=False partida=False carrera=True saldo_disco=1398 ok=True`; `C22TEST n13 reabrir pasos=0 desafios=False saldo=1398 esperado=1398 misiones=1 partida=False perdido=True conservado=True ok=True` | PASA (dos procesos con el mismo `APPDATA`: el primero cobra y cumple dos pasos en memoria y cierra sin `F5`; el segundo arranca la escena y encuentra `pasos=0` con `saldo=1398`) |

N12 y N13 se midieron con la instrumentación de `game/Scripts/SelfTest.C22.cs`, que
aprieta las teclas por `Input.ParseInputEvent` y corre los mismos métodos que
corren los fotogramas (`ApplySaveKey`, `AnnounceFlightEvents`,
`AdvanceChallengeState`, `FlightIncome.Observe`). N12 confirma el defecto que el
guion ya declaraba (`C22-GUION.md:149-153`, hallazgo C2 de `C13-REVISION.md:107`):
la economía no se relee al cargar y el segundo aterrizaje paga otra vez. N13 y C7
necesitan dos procesos porque el requisito es un cierre sin `F5` y una reapertura;
las dos corridas comparten el mismo `APPDATA` y ninguna toca la carpeta del jugador.

## 5. Los checkpoints

| # | Qué se escribe | Cuándo | Literal | Veredicto |
| ---: | --- | --- | --- | --- |
| C0 | Nada | Los botones del menú sólo cambian de escena | `MENUTEST OK`; la corrida usó `APPDATA` scratch | PASA |
| C1 | `diseno.json` | `Enter` en el editor | `EDITORTEST diseno piezas=30/30 archivo=True igual=True valida=True aviso="Diseno cargado (30 piezas)."` | PASA |
| C2 | Nada (`_airborne` en memoria) | Despegue y 1 000 m | `CAREERTEST … salto_pico=200 salto_sin_premio=True` (el umbral vive en el pago) | PASA |
| C3 | `carrera.json` | Al aterrizar, sin `F5` | `CAREERTEST … premio=198 … saldo=1398 misiones=1 … guardado=True … pago=True` | PASA |
| C4 | Nada (paso en `_challengeProgress`) | Paso de desafío cumplido | `CAREERTEST desafios rotacion=True siguiente=challenge_orbit …` (progreso en memoria) | PASA |
| C5 | `partida.json` y `desafios.json` | `F5` en vuelo | partida: `SAVETEST 3 vuelo guardado=True/True archivo=True …`; desafíos: `C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True` (el archivo no existía antes de la tecla, el HUD deja «Partida guardada en …» y en disco quedó el paso que la escena tenía en memoria) | PASA |
| C6 | `carrera.json`, `mejoras.json` y `desafios.json` | Compra/mejora con `F7` | `EDITORTEST tienda abierta=True cerrada=True compradas=6/6 archivo=True releidas=6 … respaldos=True`; `EDITORTEST desafios archivo=True pasos=1 … respaldo=True` | PASA |
| C7 | Nada nuevo | Cerrar sin `F5` | `C22TEST n13 cerrar … desafios=False partida=False carrera=True saldo_disco=1398 ok=True`; `C22TEST n13 reabrir pasos=0 … desafios=False … partida=False perdido=True conservado=True ok=True` (cerrar sin `F5` no escribió nada nuevo; el paso se perdió y el saldo quedó) | PASA |

## Resumen

**36 medidos: 35 pasan, 0 fallan, 1 confirma el defecto documentado** (36 filas:
10 pantallas + 3 desafíos + 2 tutoriales + 13 controles + 8 checkpoints). **0 no
medidos.**

- Los siete que C22-B había dejado sin instrumento se midieron con
  `game/Scripts/SelfTest.C22.cs`, añadido en esta unidad. La instrumentación sólo
  imprime: aprieta las mismas teclas por `Input.ParseInputEvent` y su flush y
  corre los mismos métodos que corren los fotogramas.
- N12 no es un fallo nuevo ni una regresión: confirma con un literal el defecto
  que el guion ya declaraba (`C22-GUION.md:149-153`). `ok=True` porque la línea
  afirma lo documentado, no lo deseable.
- Ninguna escena falló: las escenas de la puerta cerraron en `OK` y la suite
  completa del núcleo cerró `Con error: 0, Superado: 1220`.

### Cómo se corren los siete

Las tres banderas nuevas no se agregaron a `tools/verify.ps1` porque `tools/` está
fuera de la superficie de esta unidad, así que la puerta no las ejecuta todavía.
Se corren a mano, **una escena por vez** y con `APPDATA` propio (borrado al
terminar), sobre `res://Scenes/Main.tscn`:

`powershell
$ap = Join-Path $env:TEMP ('ors-c22-' + [guid]::NewGuid.ToString('N'))
$env:APPDATA = $ap; New-Item -ItemType Directory -Path $ap -Force | Out-Null
$godot = "$env:LOCALAPPDATA\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
& $godot --headless --path <worktree>\game res://Scenes/Main.tscn --quit-after 200000 -- --c22-test
& $godot --headless --path <worktree>\game res://Scenes/Main.tscn --quit-after 200000 -- --c22-drop-test
& $godot --headless --path <worktree>\game res://Scenes/Main.tscn --quit-after 200000 -- --c22-reopen-test
`

`--c22-drop-test` y `--c22-reopen-test` comparten el mismo `APPDATA` a propósito:
la primera cierra sin `F5` y la segunda reabre la escena, que es el requisito.

## Key Learnings

1. `Input.ParseInputEvent` con `Input.FlushBufferedEvents` no sólo actualiza
   `Input.IsKeyPressed` (lo que ya usaba `SelfTest.Flight`): también despacha el
   evento a `_UnhandledInput`. Así se miden las teclas continuas de `_Process` y
   `F5`/`F9` sin tocar un solo campo privado del acumulador.
2. El desafío paga **cero** por diseño declarado (`ChallengeCatalog.cs:13-15`);
   el único premio medido es el aterrizaje (`premio=198`), así que un guion que
   espere «premio de desafío» no lo va a encontrar.
3. Cerrar sin `F5` y reabrir exige dos procesos con el mismo `APPDATA`: en un
   solo proceso la reapertura se simula y deja de ser la prueba del requisito.
