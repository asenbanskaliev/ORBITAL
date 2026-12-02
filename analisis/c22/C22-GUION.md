# C22 — Guion de jugador: camino mínimo, desafíos, checkpoints y controles negativos

Ítem 639 · adelanto de C22-A y C23-A · 01/12/2026 · worktree `ors-c22-guion`.

Unidad **de preparación, no de aceptación**: no califica nada, no modificó código ni
pruebas y **no ejecutó Godot**. Todo lo que sigue sale de leer este árbol o de citar el
documento que lo midió, con su línea.

**Vigencia de las citas.** `PRE19-J.md` leyó `81a5e9c`; este worktree es posterior y sus
líneas se movieron. Ejemplo del corrimiento: el cobro de la misión que `PRE19-J:25` cita
como `Main.cs:1909-1917` está aquí en `Main.cs:1982-1990`. Todas las citas de este
documento son de **este** worktree.

---

## 1. El camino mínimo real

Tres escenas (`Menu` → `Editor` → `Main`) y un panel (`PauseMenu`). La escena principal
es `res://Scenes/Menu.tscn` (`game/project.godot:16`).

| # | Escena | Pantalla | Acción exacta del jugador | Qué deja | Evidencia |
| ---: | --- | --- | --- | --- | --- |
| 1 | `Menu.tscn` | Menú principal | Clic en **Construir un cohete** (`menu.build`) | `Editor.tscn` | `Menu.cs:107`; `Menu.cs:315` |
| 2 | `Editor.tscn` | Editor, paleta | Al abrir ya está elegido `tank_1x2`; no hace falta pulsarlo | Tanque seleccionado | `Editor.cs:122` |
| 3 | `Editor.tscn` | Editor, paleta | Clic en los botones de `capsule_small`, `engine_kolibri` y `parachute_2x1`. Son las piezas con las que arranca una carrera nueva; `fin_small` es opcional | Pieza seleccionada | `CareerRules.cs:66-73`; botón = `DisplayName`, `Editor.cs:1947-1960` |
| 4 | `Editor.tscn` | Editor, rejilla | Clic izquierdo sobre una celda libre y **contigua** a la pieza anterior. `R` rota, `X` activa simetría, clic derecho borra | Nave de cuatro piezas unidas | `Editor.cs:2488-2507`; `Place` `:2530-2556`; `R` `:2445-2449`; `X` `:2451-2455` |
| 5 | `Editor.tscn` | Barra de estado | Comprobar que la estructura es válida: al menos una pieza, sin solapes, todas conectadas y **un módulo de mando** | La barra deja de informar el defecto | `PartStructure.cs:74-78`; comprobaciones `:101-172` |
| 6 | `Editor.tscn` | Editor | **`Enter`** lanza. Si la estructura no es válida o la carrera la rechaza, el editor se queda y escribe el motivo | `diseno.json` y salto a `Main.tscn` | `Editor.cs:2468-2470`; `Launch` `:2635-2661`; rechazo de carrera `:2648-2654` |
| 7 | `Main.tscn` | Vuelo, nave en la plataforma | **`Enter`** enciende los motores y toma la foto de reversión (sólo si la nave está apoyada) | Nave despegando | `Main.cs:1205`; `ApplyLaunchKey` `:2793-2812`; `Launch = Enter`, `src/Ors.Core/Settings/KeyBindings.cs:270` |
| 8 | `Main.tscn` | Vuelo | **`W`/`S`** acelerador (0,8/s), **`A`/`D`** giro | Ascenso | `Main.cs:876-895` |
| 9 | `Main.tscn` | Vuelo | Superar **1 000 m** de altura sobre el terreno arma el despegue | El aterrizaje posterior ya cuenta como vuelo | `FlightIncome.cs:30`, `:74-77` |
| 10 | `Main.tscn` | Vuelo | Descender y pulsar **`F`** para desplegar el paracaídas; al tocar el suelo o el agua, modo `Landed` o `Splashed` | Descenso frenado | `Main.cs:1249-1253`; `Parachute = F`, `KeyBindings.cs:281`; regla `Main.cs:3154-3168` |
| 11 | `Main.tscn` | HUD | Tocar suelo o agua sin destruirse: aviso `Aterrizaje completo: +198 creditos…` durante 5 s | `carrera.json` **en el acto**: `Funds +198`, `CompletedMissions +1` | `Main.cs:1962-1990`; `CareerRules.cs:225-237`; aviso 5 s `Hud.cs:617-622` |
| 12 | `Main.tscn` | HUD | **`F5`** guarda la partida y el progreso de desafíos | `partida.json` y `desafios.json` | `Main.cs:1091-1105`; `ApplySaveKey` `:2278-2317`; `HandleSaveOutcome` `:4494-4511` |
| 13 | `Main.tscn` | `PauseMenu` | **`Esc`** abre la pausa; botón **Menú principal** | `Menu.tscn` | `Main.cs:1040-1052`, `:305`; `PauseMenu.cs:85` |

La misión **no tiene pantalla propia**: se cierra con el aviso de 5 s (`Hud.cs:617-622`)
más la línea de fondos del HUD (`Hud.Telemetry.cs:203`). No hay `EndMission` ni nota final
en ninguna escena de este árbol.

**Atajos que ya existen en el menú y saltean el editor** (no son el camino mínimo, pero
un recorrido punta a punta puede cruzarlos):

| Atajo | Qué hace | Evidencia |
| --- | --- | --- |
| **Partida rápida** (`menu.quick`) | Entra a `Main.tscn` sin nave pendiente: la escena arma `DemoRocket.Build` | `Menu.cs:317-323`; `Main.cs:254`; `DemoRocket.cs:19` |
| Botones de **Naves de ejemplo** | Lanzan una nave de `ExampleShips` sin editor | `Menu.cs:131-137`, `:253-255` |
| **Continuar partida** (`menu.continue`) | Sólo si existe `partida.json`; si falta, el menú avisa y no cambia de escena | `Menu.cs:325-338` |
| **Carrera** (`menu.career`) | Abre `Hub.tscn`, que lee y no escribe | `Menu.cs:341`; `Hub.cs:102-135` |

---

## 2. Los tres desafíos

El catálogo tiene tres, en este orden (`ChallengeCatalog.cs:26-41`). **No pagan nada**:
el propio catálogo declara que no llevan precio ni recompensa (`ChallengeCatalog.cs:13-15`).
Lo que paga es el aterrizaje, no el desafío (§1, fila 11).

Cómo se cumplen: la escena llama `AdvanceChallenge` en cada fotograma
(`Main.cs:988`), que actualiza el desafío contra el vuelo (`:1810-1823`), lo anota en el
progreso (`:1849-1878`, `ChallengeProgress.Track` `:161-183`) y rota al primero no
cumplido del catálogo (`ChallengeCatalog.Active` `:69-77`). **Sólo se evalúa el paso
pendiente más antiguo** (`Challenge.cs:120-121`, `:191-224`), así que un paso posterior
no se da por cumplido aunque su condición ya sea cierta. La destrucción se revisa antes
que los pasos y marca el desafío como fallido (`Challenge.cs:200-204`).

| Desafío | Pasos | Condición exacta | Cómo se cumple en vuelo | Premio | Evidencia |
| --- | ---: | --- | --- | ---: | --- |
| `challenge_10km` | 2 | `step_5km`: altura ≥ 5 000 m · `step_10km`: altura ≥ 10 000 m, medidas sobre el **terreno** del cuerpo actual | Despegar y subir con `W` sin apagar el motor | **0** | `ChallengeCatalog.cs:87-101`; `ChallengeStep.cs:76-99` |
| `challenge_orbit` | 2 | `step_40km`: altura ≥ 40 000 m · `step_orbit`: órbita **cerrada** con periapsis > máx(1 000 m, altura de la atmósfera) | 40 km y luego **ganar velocidad horizontal** hasta cerrar la órbita; una trayectoria de escape no cuenta | **0** | `ChallengeCatalog.cs:103-117`; `ChallengeStep.cs:171-202` |
| `challenge_return` | 4 | `step_takeoff`: altura ≥ 1 000 m · `step_downrange`: 2 000 m de **arco sobre la superficie** desde que se ancló el paso · `step_landing`: modo `Landed` **sobre `Earth`** · `step_soft_touch`: impacto > 0 y ≤ 5 m/s | Despegar, inclinar (`A`/`D`) para recorrer 2 km de arco, volver y posarse frenando con `F` | **0** | `ChallengeCatalog.cs:119-140`; `ChallengeStep.cs:116-161`, `:224-289` |

Tres asimetrías verificables, que un recorrido debe encontrar y no confundir con fallos:

1. **El amerizaje cobra la misión y no avanza el desafío de regreso.** `FlightIncome`
   paga con `Landed` **o** `Splashed` (`FlightIncome.cs:79`); `LandingStep` e `ImpactStep`
   exigen `FlightMode.Landed` (`ChallengeStep.cs:247`, `:286`). Un vuelo que termina en el
   agua paga 198 y deja `step_landing` pendiente.
2. **`step_downrange` ancla su origen la primera vez que se evalúa** (`ChallengeStep.cs:143-148`),
   o sea al cumplirse `step_takeoff`, no al despegar. Un giro antes del kilómetro no suma arco.
3. **El impacto se mide contra la superficie, no contra el marco del cuerpo**
   (`FlightSimulator.cs:803`, `SurfaceRelativeVelocity`). La tolerancia de 5 m/s de
   `step_soft_touch` es alcanzable: el defecto 13 de `C08-VENTANA-RESULTADO.md:101-109`
   (47 m/s por co-rotación) ya no se reproduce en este árbol.

### 2.1 Qué archivo hace falta para arrancar en cada desafío

No hay selector de desafío. El activo lo elige el **progreso guardado**: el primero del
catálogo que no esté `Completed` (`ChallengeCatalog.cs:69-77`), y el progreso se lee una
sola vez al arrancar la escena (`Main.cs:325`, `:4368-4387`). Por eso "arrancar en el
desafío N" es **sembrar `desafios.json`**.

La ruta es la carpeta de usuario de Godot (`GameFlow.cs:57`, `:97`):
`%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator\desafios.json`.

| Quiero arrancar en | Archivo necesario | Contenido mínimo | Por qué |
| --- | --- | --- | --- |
| `challenge_10km` | **Ninguno** | — | Sin `desafios.json` el progreso arranca vacío y `Active` devuelve el primero (`Main.cs:4370`; `ChallengeCatalog.cs:75-76`) |
| `challenge_orbit` | `desafios.json` | `challenge_10km` con sus dos pasos y `Completed: true` | `Active` salta lo cumplido; un desafío a medias **no** se salta |
| `challenge_return` | `desafios.json` | `challenge_10km` y `challenge_orbit` completos | Idem |

`json
{
  "Version": 1,
  "Challenges": [
    {
      "ChallengeId": "challenge_10km",
      "CompletedSteps": ["step_5km", "step_10km"],
      "Completed": true,
      "Failed": false
    }
  ]
}
`

El archivo se valida entero antes de tocar nada (`ChallengeProgress.cs:70-124`):
versión exactamente `1` (`:87-91`), identificadores del catálogo (`:185-196`), sin
duplicados (`:114-118`), pasos **como prefijo exacto** (`:239-247`), y `Completed`
coherente con la cantidad de pasos (`:251-261`). Un archivo retocado a mano que adelante
un paso se rechaza entero y el progreso arranca vacío con aviso (`Main.cs:4377-4383`).
Un desafío **fallido** no está cumplido, así que se vuelve a proponer
(`ChallengeCatalog.cs:62`).

---

## 3. Los checkpoints de la misión

**Corrección al encargo, con evidencia: no todo se guarda sólo con `F5`.** El dinero se
guarda solo, en el aterrizaje. Lo que depende de `F5` es la **partida** y el **paso de
desafío**.

| Checkpoint | Qué se escribe | Cuándo | Evidencia |
| --- | --- | --- | --- |
| C0 — Menú | Nada | Los botones del camino sólo cambian de escena; Ajustes y Dificultad abren paneles aparte | `Menu.cs:315-341`, `:343-353` |
| C1 — `Enter` en el editor | `diseno.json` (el cohete) | Antes de cambiar de escena, aunque el vuelo salga mal | `Editor.cs:2656-2660`; `SaveDesign` `:2677-2691` |
| C2 — Despegue y 1 000 m | **Nada**: `_airborne` vive en memoria | Sólo en el fotograma | `FlightIncome.cs:74-77` |
| C3 — Aterrizaje que cobra | `carrera.json` | **En el acto**, sin `F5` | `Main.cs:1984-1990`; `SaveCareer` `:4429-4444` |
| C4 — Paso de desafío cumplido | **Nada**: vive en `_challengeProgress` | Sólo en memoria hasta guardar | `Main.cs:1862`; `:4489-4510` |
| C5 — `F5` en vuelo | `partida.json` y, si el guardado salió bien, `desafios.json` | A pedido del jugador | `Main.cs:2307`; `:4507-4510`; `SaveChallengeProgress` `:4396-4406` |
| C6 — Compra o mejora con `F7` en el editor | `carrera.json`, `mejoras.json` **y** `desafios.json` | Al comprar | `Editor.cs:2125-2130`; `:2202` |
| C7 — Cerrar el juego sin `F5` | Se pierde el paso de desafío; **el dinero queda** | — | Consecuencia de C3 frente a C4 |

Dos bordes que este árbol tiene y que un recorrido debe registrar:

- **C6 reescribe `desafios.json` desde el archivo, no desde el vuelo.** El editor lo lee al
  abrir (`Editor.cs:121`) y lo vuelve a escribir en `SaveProgress` (`:2158-2163`, `:2202`).
  Una compra posterior a un vuelo sin `F5` no pierde nada que estuviera en disco, pero
  tampoco incorpora el paso que el vuelo dejó sólo en memoria.
- **`F9` no rehace la economía.** `HandleSaveOutcome` sólo reemplaza el vuelo y los
  tutoriales (`Main.cs:4494-4511`); carrera y desafíos se leyeron una vez al arrancar
  (`:318`, `:325`). Aterrizar, cobrar, `F9` sobre una partida anterior al aterrizaje y
  volver a aterrizar paga dos veces. Es el hallazgo C2 de `C13-REVISION.md:107`, y el
  código de este árbol lo mantiene.

### 3.1 Qué debería verificarse en un recorrido punta a punta

Una sola sesión, desde el menú, con entrada real. Cada punto se afirma contra el archivo
y contra el HUD, no contra la memoria del observador.

| # | Punto | Afirmación verificable | Dónde se mira |
| ---: | --- | --- | --- |
| P1 | Menú | La caja del aviso queda 16 px por debajo de la columna y no la toca | `MENUTEST aviso … toca=False sin_tocar=True` (`Menu.cs:230-238`) |
| P2 | Editor, antes de `Enter` | La barra de estado nombra el defecto cuando falta el módulo de mando | `PartStructure.cs:107-111` |
| P3 | Editor, `Enter` válido | `diseno.json` existe y tiene las cuatro piezas | `Editor.cs:2657` |
| P4 | Vuelo, tras 1 000 m | El HUD no cambia de desafío ni de fondos todavía | `Hud.Telemetry.cs:203` |
| P5 | Aterrizaje | `carrera.json` con `Funds` +198 y `CompletedMissions` +1, **antes** de cualquier `F5` | `Main.cs:1986`; campos en `CareerState.cs:48`, `:57` |
| P6 | Aterrizaje | El aviso dice la cifra y los fondos nuevos, y desaparece a los 5 s | `Main.cs:1987-1989`; `Hud.cs:617-622` |
| P7 | `F5` | `partida.json` y `desafios.json` escritos; el aviso nombra la ruta | `Main.cs:2310` |
| P8 | Reinicio de la escena | El desafío y sus pasos siguen donde quedaron | `Main.cs:4368-4387` |
| P9 | Cierre sin `F5` | El paso de desafío no vuelve; el saldo sí | C3 frente a C4 |

---

## 4. Los controles negativos

Lo que **tiene** que fallar. Un recorrido que no reproduce estos casos no probó la regla:
probó el camino feliz.

| # | Control | Qué debe pasar | Evidencia |
| ---: | --- | --- | --- |
| N1 | `Enter` sin módulo de mando | El editor se queda y la barra dice que falta el mando; no hay cambio de escena | `PartStructure.cs:107-111`; `Editor.cs:2637-2642` |
| N2 | `Enter` con piezas desconectadas o solapadas | Rechazo con el motivo; no se lanza | `PartStructure.cs:115-170` |
| N3 | `Enter` con una pieza bloqueada cargada desde disco | Rechazo que **nombra la pieza**, no un "no se puede" | `Editor.cs:2648-2654`; `CareerRules.cs:266-270` |
| N4 | Despegar, no pasar de 1 000 m y volver a tocar el suelo | **No cobra y no muestra aviso**: `reward` queda en 0 y el aviso sólo se emite con premio | `FlightIncome.cs:74-83`; `Main.cs:1984-1990` |
| N5 | Aterrizar dos veces en el mismo vuelo | Cobra **una sola vez**: `Observe` sólo paga en el salto a apoyado | `FlightIncome.cs:79-83` |
| N6 | Empezar apoyado y "aterrizar" sin despegar | No cobra: la nave arranca con `_wasLanded = true` | `FlightIncome.cs:68` |
| N7 | Destruirse | No cobra y el desafío queda `Failed`; un desafío ya cumplido no se arruina | `Challenge.cs:200-204`, `:195-198`; `Main.cs:1964-1970` |
| N8 | Amerizar | **Cobra** la misión y **no** avanza `step_landing` ni `step_soft_touch` | `FlightIncome.cs:79` frente a `ChallengeStep.cs:247`, `:286` |
| N9 | Impactar a más de 5 m/s | `step_soft_touch` no se cumple; con el casco más frágil el golpe destruye la nave | `ChallengeStep.cs:247-249`; `ChallengeCatalog.cs:132-137` |
| N10 | Cumplir pasos fuera de orden | Imposible en vuelo: sólo se evalúa el paso pendiente más antiguo | `Challenge.cs:120-121`, `:208-216` |
| N11 | `desafios.json` con un paso salteado o versión distinta | El archivo se rechaza entero, el progreso arranca vacío y el HUD avisa | `ChallengeProgress.cs:87-91`, `:239-247`; `Main.cs:4377-4383` |
| N12 | `F9` después de cobrar | **Hoy paga otra vez**: la economía no se relee al cargar | `Main.cs:4494-4511`; `C13-REVISION.md:107` |
| N13 | Cerrar sin `F5` y reabrir | El paso de desafío se perdió; el saldo no | §3, C3 frente a C4 |

---

## 5. Lo que este guion no cubre

1. **No hay corrida observada.** La secuencia de §1 sale del código. Ningún documento de
   este árbol recorrió menú → misión completada de una sola vez con entrada real; lo más
   cercano son las filas V10 y V11 de `C08-VENTANA-RESULTADO.md:62-63`, que arrancan en
   el editor o con datos sembrados.
2. **No califica.** Aceptar o rechazar C22 es otra unidad; esto fija qué mirar y qué
   archivo sostiene cada afirmación.
3. **La pantalla de misión no existe** y no se propone acá: el cierre es el aviso de 5 s.

---

## Key Learnings

1. **La misión se cobra al aterrizar, no al completar el desafío.** `carrera.json` se
   escribe en el acto (`Main.cs:1986`) y el desafío paga cero por diseño declarado
   (`ChallengeCatalog.cs:13-15`); un guion que espere "premio de desafío" no va a
   encontrarlo.
2. **"Arrancar en el desafío N" es sembrar `desafios.json`, no elegir una pantalla.** No
   hay selector: el activo es el primer desafío no cumplido (`ChallengeCatalog.cs:69-77`)
   y el archivo se valida como prefijo exacto (`ChallengeProgress.cs:239-247`).
3. **El estado de la misión vive en tres archivos con tres ritmos.** `carrera.json` en el
   aterrizaje, `diseno.json` en cada lanzamiento, `partida.json` y `desafios.json` sólo con
   `F5` o al comprar en el editor (`Editor.cs:2125-2130`); confundirlos es la fuente de
   los falsos positivos de un recorrido punta a punta.
