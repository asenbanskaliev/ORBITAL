# Revisión independiente del candidato — ciclo C11 (ítem 416)

Auditoría con contexto fresco del código del worktree (el `master` del 30/11/2026).
No se modificó código, pruebas ni escenas: este documento es el único artefacto.

## Alcance y método

Se recorrió el árbol completo (`src/`, `game/`, `tests/`, `tools/`) con los cinco
frentes del encargo, en este orden: cableado fuera de las pruebas, escenas
desconectadas, opciones sin efecto, código huérfano y guardas imposibles.

- **Miembros de `src/Ors.Core`**: se extrajeron 1174 declaraciones
  `public`/`internal` con nombre en la misma línea (de 1195 líneas candidatas;
  las 21 restantes son continuación de firma y quedan cubiertas por el nombre de
  la línea anterior). Para cada nombre se contaron apariciones con comparador
  ordinal en (a) `game/Scripts/` sin `SelfTest*.cs`, (b) `src/` y (c) los
  autotests, descontando la declaración. Resultado: **29 miembros sin ninguna
  referencia de producción**.
- **Cadenas muertas**: el conteo anterior no ve un tipo cuyas puertas de entrada
  sólo se llaman entre sí. Se buscó aparte, por tipo, si el nombre aparece fuera
  de su archivo y fuera de `tests/`/`SelfTest*`.
- **Miembros de `game/Scripts/`**: mismo barrido sobre las clases de producción.
  Resultado: cinco nombres sin llamador de producción, dos de ellos `override`
  de Godot (`_Draw`, `_UnhandledKeyInput`).
- **Escenas**: se cruzaron los tres `.tscn` con `ChangeSceneToFile`, `--path`,
  `project.godot` y `tools/verify.ps1`.
- **Opciones**: se cruzó cada propiedad de `GameSettings`, `KeyBindings`,
  `VesselDesign`, `CareerState`, `CareerUpgrades`, `ChallengeProgress` y
  `TutorialProgress` con sus lectores.
- **Guardas**: lectura dirigida de los `if` que dependen de estado ya
  garantizado por una línea anterior del mismo camino.

Comandos usados (todos de sólo lectura):

`powershell
# huérfanos de producción (por nombre, ordinal, sin la declaración)
$decl =...   # 1174 declaraciones extraídas de src/Ors.Core
$prod = Get-ChildItem game/Scripts -Filter *.cs |
        Where-Object { $_.Name -notlike 'SelfTest*' }
# … conteo con (?<![\w])NOMBRE(?![\w]) y resta de la declaración

# cadena muerta de tutoriales
Get-ChildItem -Recurse -File -Include *.cs | Select-String -CaseSensitive 'TutorialProgress'
Get-ChildItem -Recurse -File -Include *.cs | Select-String -CaseSensitive 'BuildTutorial|FlightTutorial'

# teclas: cada KeyAction contra su despacho
Get-ChildItem -Recurse -File -Include *.cs |
  Select-String -CaseSensitive 'KeyAction\.Pause\b'

# escenas
Get-ChildItem -Recurse -File -Include *.cs,*.ps1,*.tscn |
  Select-String -Pattern 'ChangeSceneToFile|\.tscn|--path|Scenes/'
`

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| crítico | 0 |
| importante | 3 |
| menor | 11 |
| **total** | **14** |

Además: **0 escenas desconectadas** y **1 fila de auditoría desactualizada**
(`CanWarpAtAltitude`), incluida abajo como hallazgo menor porque invalida una
conclusión de `HUERFANOS.md`.

## Hallazgos

La columna «documentado» indica si el defecto ya figuraba en
`analisis/HUERFANOS.md`, `analisis/HUERFANOS-REGLAS.md` o una auditoría previa.
Los defectos ya documentados no se reabren: se citan en «Ya documentado». La
fila 10 no repite un defecto: corrige una fila de auditoría que hoy es falsa.

| # | gravedad | archivo:línea | hallazgo | cómo se comprobó | evidencia literal | documentado |
|---|---|---|---|---|---|---|
| 1 | importante | `src/Ors.Core/Tutorials/TutorialProgress.cs:27` | El subsistema de progreso de tutoriales no tiene ninguna puerta de entrada en el juego: ni `GameFlow` declara una ruta de tutoriales ni nadie llama a `FromJson`/`ToJson`/`Complete`/`IsCompleted`. El tutorial se muestra de nuevo en cada partida, contra lo que afirma `ESTADO.md:59`. | `Select-String 'TutorialProgress'` sobre todo el repo devuelve sólo su archivo y `TutorialTests`; `GameFlow` declara rutas para partida, diseño, sistema, ajustes, carrera, mejoras, desafíos y teclas, ninguna para tutoriales. | `src/Ors.Core/Tutorials/TutorialProgress.cs:59: public static TutorialProgress FromJson(string json)` · `game/Scripts/GameFlow.cs:48: public static string ChallengePath =>...` (no existe `TutorialPath`) · `TutorialTests.cs:211: var progress = new TutorialProgress;` (único constructor externo) · `ESTADO.md:59: - **Tutorial**: construcción y vuelo, con progreso guardado - \`TutorialTests\`.` | no |
| 2 | importante | `game/Scripts/AudioSystem.cs:116` | Dos escritores independientes del silencio: `F2` mutea el bus 0 sin tocar `GameSettings.Muted`; mover cualquier control de ajustes reaplica `_settings.Muted` y **desmutea en silencio**. Además el silencio de `F2` no se guarda. | Lectura cruzada de `ToggleMute`, `Main` (F2), `SettingsPanel` (estado inicial y `Persist`) y `GameFlow.ApplyAudio`. | `AudioSystem.cs:116: AudioServer.SetBusMute(0, _muted);` · `Main.cs:753: _hud.ShowMessage(_audio.ToggleMute ? "Audio silenciado": "Audio activado");` · `SettingsPanel.cs:210: _mute.ButtonPressed = _settings.Muted;` · `GameFlow.cs:121: AudioServer.SetBusMute(0, settings.Muted);` | no |
| 3 | importante | `game/Scripts/PauseMenu.cs:117` | `PauseMenu.ToggleOnKey` fija `Key.Escape` a mano y **su único llamador es `SelfTest.Pause`**. El camino del jugador (`Main.ApplyPauseKey` → `KeyMap.ActionFor`) respeta el remapeo; la prueba ejerce otro camino, así que una regresión del real pasaría inadvertida. | `Select-String 'ToggleOnKey'` devuelve sólo la declaración y `SelfTest.Pause.cs:87-95`; `Main` abre y cierra el panel con `_pause.Open`/`_pause.Close`. | `PauseMenu.cs:117: if (keycode != Key.Escape)` · `Main.cs:521: if (ApplyPauseKey(key.Keycode, _paused, out bool pausedAfter))` · `SelfTest.Pause.cs:87: bool escOpens = menu.ToggleOnKey(Key.Escape) && menu.IsOpen;` · `KeyBindings.cs:70: [KeyAction.Pause] = "Escape",` | no |
| 4 | menor | `game/Scripts/Main.cs:2238` | `NodePlan.ToNode` sólo lo llama `SelfTest.Flight`; producción repite el cuerpo inline en `RebuildManoeuvreNode`. Es el patrón de `CanWarpAtAltitude`: la prueba fija un método que el juego no usa. | `Select-String 'ToNode'` devuelve la declaración y `SelfTest.Flight.cs:1776`; `Main.HandleNodeOutcome` copia campos y `RebuildManoeuvreNode` construye el nodo a mano. | `Main.cs:2238: public ManoeuvreNode? ToNode` · `Main.cs:2863: ApplyNode(new ManoeuvreNode(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial));` · `SelfTest.Flight.cs:1776: ManoeuvreNode? createdNode = createdPlan.ToNode;` | no |
| 5 | menor | `game/Scripts/KeyMap.cs:23` | `KeyMap.Bindings` es público y no tiene ningún lector (ni el juego ni los autotests). | `Select-String '\.Bindings\b'` devuelve sólo `tests/Ors.Core.Tests/KeyBindingsTests.cs:238-239`, sobre un objeto `KeyBindings`, no sobre `KeyMap`. | `KeyMap.cs:23: public static KeyBindings Bindings => _bindings;` | no |
| 6 | menor | `game/Scripts/GameFlow.cs:98` | La cadena «restaurar todas las teclas» no tiene llamador: `GameFlow.ResetAllKeys` → `KeyMap.ResetAll` → `KeyBindings.ResetAll`. El panel de ajustes sólo ofrece «Restaurar» por fila. | `Select-String 'ResetAllKeys'` devuelve sólo la declaración; `ResetAll` sólo lo llaman `GameFlow` y `SelfTest.Flight.cs:2021,2039,2046`. | `GameFlow.cs:98: public static void ResetAllKeys` · `KeyMap.cs:56: public static void ResetAll => Set(KeyBindings.Default);` · `KeyBindings.cs:159: public void ResetAll => Bindings = Defaults;` | no |
| 7 | menor | `src/Ors.Core/Settings/GameSettings.cs:12` | `GameSettings.CurrentVersion` no se lee en ningún lado: el archivo de ajustes no lleva campo de versión ni el lector lo valida, a diferencia de las otras siete persistencias. | `Select-String 'GameSettings\.CurrentVersion'` no devuelve ninguna línea; `GameSettings` no declara `Version`; `GameSettingsStore` no lo consulta. | `GameSettings.cs:12: public const int CurrentVersion = 1;` · `GameSettingsStore.cs:44: GameSettings? settings = JsonSerializer.Deserialize<GameSettings>(json, Options);` (sin control de versión) | no |
| 8 | menor | `src/Ors.Core/Settings/KeyBindings.cs:108` | `DefaultKeyFor` sólo lo usan las pruebas; el juego obtiene la tecla por `KeyFor`, que ya cae a la fábrica. | `Select-String 'DefaultKeyFor'` devuelve la declaración y `KeyBindingsTests.cs:54-55`; el único documento que lo nombra lo hace como línea mutada. | `KeyBindings.cs:108: public static string DefaultKeyFor(KeyAction action) => Factory[action];` · `tests/.../KeyBindingsTests.cs:54: Assert.Equal("T", KeyBindings.DefaultKeyFor(KeyAction.TimeWarpUp));` | parcial: `PRUEBAS-DIENTES-TECLAS-COLOR.md:75` sólo lo cita como mutante |
| 9 | menor | `src/Ors.Core/Parts/PartInstance.cs:60` | El color propio se persiste y se pinta, pero el editor no tiene ningún control que lo asigne: sólo se puede usar editando `diseno.json`/`partida.json` a mano. | `Select-String 'CustomColor'` en `game/` devuelve sólo el renderer y `SelfTest.Color`; `Editor.cs` no asigna el campo y no hay `ColorPicker`. | `PartInstance.cs:60: public PartColor? CustomColor { get; set; }` · `WorldRenderer.cs:561: => part.CustomColor is PartColor own` · `SelfTest.Color.cs:74: first.CustomColor = BlueMark;` (único escritor) | parcial: `TODO.md:541` (ítem 408) pidió persistencia y pintado, no interfaz |
| 10 | menor | `analisis/HUERFANOS.md:100` | Fila desactualizada: `CanWarpAtAltitude` figura con «0 llamadores» y «la cadena sigue muerta», pero `FlightSimulator` ya la llama en los dos cortes de timewarp. Quien lea la auditoría concluye un defecto que ya no existe. | Lectura de la fila y de su resumen, y búsqueda del símbolo en `src/`. | `HUERFANOS.md:100: \| \`CanWarpAtAltitude\` \|... \| 0 \| (d) \| documentado \|` · `FlightSimulator.cs:334: && !Warp.CanWarpAtAltitude(CurrentBody, AltitudeAboveSeaLevel, VerticalSpeed >= 0.0))` · `FlightSimulator.cs:1184: return !Warp.CanWarpAtAltitude(CurrentBody, radius - CurrentBody.Radius, ascending);` | sí, pero la fila es falsa hoy |
| 11 | menor | `src/Ors.Core/Parts/FairingSplit.cs:59` | Guarda imposible: `CollectFragments` encola siempre el carenado y lo agrega antes de mirar vecinos, así que la lista no puede volver vacía. | Lectura del método: `queue.Enqueue(fairing)` en `:102` y `fragments.Add(current)` en el primer ciclo de `:107`. | `FairingSplit.cs:59: if (fragments.Count == 0)` · `FairingSplit.cs:102: queue.Enqueue(fairing);` · `FairingSplit.cs:107: fragments.Add(current);` | no |
| 12 | menor | `game/Scripts/UpgradeShop.cs:156` | Guarda inalcanzable en el camino de envío: `Editor` siempre llama `Initialize` (que exige carrera no nula) antes de que exista un botón que llame `Buy`; lo mismo en `Refresh` (`:185`). | Lectura de `Editor.CreateShop` (crear, `AddChild`, `Initialize`) y del único origen de botones (`Refresh`). | `UpgradeShop.cs:156: if (_career is null)` · `UpgradeShop.cs:185: if (_career is null)` · `Editor.cs:1348: _shop.Initialize(_career);` | no |
| 13 | menor | `game/Scripts/SettingsPanel.cs:227` | Guarda inalcanzable: `_resolution.Selected` lo fijan `Refresh` (`SupportedIndex`, 0..4) y `ItemSelected` (0..4); el `OptionButton` se llena con `VideoModes.Supported`. Ni `-1` ni `>= Count` ocurren antes de `Apply`. | Lectura de `_Ready` (llenado), `Refresh` (`:215`), `ItemSelected` (`:107-117`) y `Apply` (`:227`). | `SettingsPanel.cs:227: if (_resolution.Selected >= 0 && _resolution.Selected < VideoModes.Supported.Count)` · `SettingsPanel.cs:215: _resolution.Selected = SupportedIndex(_settings.Resolution);` · `SettingsPanel.cs:256: return 0;` (fin de `SupportedIndex`) | no |
| 14 | menor | `src/Ors.Core/World/CelestialBody.cs:294` | Guarda prácticamente inalcanzable: para `height > 0` (ya filtrado en `:288`), `10^floor(log10(height/2))/2` es positivo. Sólo sería cero con una altura positiva denormal (`≲1e-323`), que exigiría un `sistema.json` editado a mano (el loader no valida `TimewarpHeight`). Se declara como guarda defensiva, no como imposible estricta. | Lectura del método y búsqueda de validación de `TimewarpHeight`: el loader lo asigna sin rango (`SolarSystemLoader.cs:249`). | `CelestialBody.cs:293: double step = System.Math.Pow(10.0, System.Math.Floor(System.Math.Log10(height / 2.0))) / 2.0;` · `CelestialBody.cs:294: return step <= 0 ? height: System.Math.Round(...)` | no |

## Frente 2: escenas — sin hallazgos

Los tres `.tscn` del proyecto están abiertos por al menos una ruta de producción y
por la verificación:

| escena | rutas que la abren |
|---|---|
| `Menu.tscn` | `project.godot` (`run/main_scene`), `Main.cs:182`, `Editor.cs:1582`, `Menu.cs` (menú) |
| `Main.tscn` | `Menu.cs:173`, `:191`, `:204`; `Editor.cs:1698`; `verify.ps1:195-197` (`--click-test`, `--color-test`, `--world-test`) |
| `Editor.tscn` | `Menu.cs:189`; `Main.cs:181`, `:746` (`ApplyEditorKey`, `Main.cs:2578`); `verify.ps1:194` |

Evidencia literal:

`text
game/Scripts/Editor.cs:1582: GetTree.ChangeSceneToFile("res://Scenes/Menu.tscn");
game/Scripts/Editor.cs:1698: GetTree.ChangeSceneToFile("res://Scenes/Main.tscn");
game/Scripts/Main.cs:181: _pause.EditorRequested +=  => GetTree.ChangeSceneToFile("res://Scenes/Editor.tscn");
game/Scripts/Menu.cs:173: GetTree.ChangeSceneToFile("res://Scenes/Main.tscn");
game/Scripts/Menu.cs:189: private void OnBuild => GetTree.ChangeSceneToFile("res://Scenes/Editor.tscn");
game/Scripts/Menu.cs:191: private void OnQuickStart => GetTree.ChangeSceneToFile("res://Scenes/Main.tscn");
tools/verify.ps1:194: [pscustomobject]@{ Bandera = '--editor-test'; Escena = 'res://Scenes/Editor.tscn' },
tools/verify.ps1:195: [pscustomobject]@{ Bandera = '--click-test'; Escena = 'res://Scenes/Main.tscn' },
`

Las «26 escenas» del ciclo C08 son 26 banderas de autotest (`verify.ps1:154-198`),
no 26 archivos de escena: el proyecto tiene tres escenas y todas se ejecutan.

## Ya documentado (no se reabre)

| tema | dónde |
|---|---|
| `HasWater`, `GravityAtRadius`, `CircularVelocityAt`, `EscapeVelocity`, `NormalAtAngle`, `PathToRoot`, `CoveredEngines`, `HasControlTorque`, `HasOwnPosition`, `IsFailed`, `IsEscaping`, `IsSynchronized`, `AccumulatedForce/Torque`, `Latest`, `Has`, `MissingKeys`, `Capacity`, `Heights`, `TerrainChunkCount`, `WheelMass`, `LerpAngle`, `SmoothStep`, `RoundToMultiple`, `IsApproximately`, `GetHashCode`, `LegacyFuel` | `analisis/HUERFANOS.md` (tablas «Reliquia», «Tapados por nombre», «Segunda/tercera pasada») y `analisis/HUERFANOS-REGLAS.md` |
| `SetLanguage` (0 llamadores de juego, 2 en `SelfTest.Pause.cs:115,125`, 10 en `LocalizationTests`) y `RotationAt` (11 apariciones, todas en `WorldTests`; `FlightSimulator.cs:1096` lee `RotationPeriod` directo) | `HUERFANOS.md:53`, `:61`, `:268-271`; verificado de nuevo, sigue abierto |
| `PartDefinition.PowerConsumption` sin consumidor | `AUDITORIA-COMENTARIOS.md:182-185` |
| `PartLibraryLoader` sólo en pruebas | `AUDITORIA-COMENTARIOS.md:171` |
| `RevertTo` como límite declarado | `HUERFANOS.md:54` |

La búsqueda no repitió esas filas: cada una se verificó por separado y sólo se
cita la que sigue abierta o la que cambió de estado (fila 10).

## Límites de esta revisión

- El conteo es por nombre y receptor, con comparador ordinal. Un homónimo de otro
  tipo podría tapar un huérfano; los nombres nuevos de este informe son largos y
  cada uno se leyó en su contexto.
- El barrido de miembros cuenta como «uso» una llamada desde otra parte del mismo
  tipo. Por eso `TutorialProgress` no aparece como huérfano en ese barrido: se
  detectó con una comprobación aparte de puertas de entrada por archivo.
- No se ejecutó `dotnet test` ni Godot: el ciclo audita y no valida el candidato.
  Las cifras de suites y escenas citadas son las que imprimen `tools/cerrar.ps1`
  y `tools/verify.ps1 -ListarEscenas`, no mediciones de este documento.
- `game/Scripts/SelfTest*.cs` se trató como prueba, no como juego, siguiendo la
  regla del ítem 330 (`HUERFANOS.md:186-192`).

## Key Learnings

- Las pruebas verdes no cubren el cableado: `TutorialProgress` pasa su suite y el
  juego no guarda un solo tutorial; la afirmación de `ESTADO.md:59` («con
  progreso guardado») es falsa.
- El patrón de `CanWarpAtAltitude` sigue vivo en la capa de juego:
  `PauseMenu.ToggleOnKey` y `NodePlan.ToNode` existen sólo para el autotest,
  mientras producción usa otra copia del mismo camino.
- Dos escritores del mismo estado (`F2` y el panel de ajustes sobre el bus de
  audio) producen defectos que ninguna prueba ve, porque cada uno se prueba por
  separado.
