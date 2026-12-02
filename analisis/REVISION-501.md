# Revision independiente de la tanda 486-498 (item 501, ciclo C11)

Revision de contexto fresco sobre el worktree. No se ejecuto ningun comando (`dotnet`,
Godot, `git`): cada veredicto sale de lectura, con linea. El revisor no escribio este
archivo por su rol de solo lectura; el padre transcribe su informe sin cambios.

Alcance: lo que cambio despues de `REVISION-488.md`. Sin linea base ejecutable: no hay
rojo ni verde observado.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 1 |
| `deuda` | 7 |
| `correcto` | 10 |
| **total** | **18** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `defecto` | `SaveGame.cs:149-150` frente a `:434-438`, `:440`; `VesselDesignStore.cs:18-22`, `:24` | **El 494 agrega datos a un formato cuya propia regla prohibe hacerlo sin subir la version.** El mismo archivo dice que «la version existe para negarse, no para adivinar»: una compilacion anterior lee la partida v3, entrega las piezas con las cifras del catalogo y **al guardar borra los dos campos**, asi que la nave Realista se vuelve Normal — la perdida que el 494 corrigio. Mismo patron en el plano. La reproduccion con dos compilaciones no se ejecuto. | `fix(guardado): los datos por pieza suben la version del formato` |
| 2 | `deuda` | `KeyMap.cs:41`, `:47`, `:63-78`; `SettingsPanel.cs:637-643` | **El aviso de la fila movida nunca se retira**: `_moved` solo se escribe en `Load` y se limpia en `ResetAll`, asi que reasignar a mano o guardar el mapa deja el aviso vivo y cada apertura de Ajustes repite «se movio Guardar partida (F5)» sobre un mapa que ya no es ese. | `fix(teclas): el aviso se retira cuando el mapa deja de ser el de la carga` |
| 3 | `deuda` | `ScaledNumbers.cs:41-46` frente a `:33-34` | **Se escriben las dos cifras cuando difiere una**: en Realista el tanque da `Isp = 0`, igual al catalogo, y `Of` devuelve el par porque compara el par; el archivo escribe `"Isp": 0` por tanque y el texto afirma lo contrario. | `refactor(guardado): cada cifra propia se escribe por separado` |
| 4 | `deuda` | `WorldSettings.cs:78`; `SaveGame.cs:803-807`; `SolarSystemLoader.cs:427` | **`DifficultyScalesBodies` no tiene lector y no sobrevive al guardado**: `WorldOf` reconstruye con dificultad y semilla y nada mas, asi que el discriminador del 493 se pierde en la puerta donde se necesitaba. | `fix(mundo): el mundo guardado conserva si su dificultad escalaba` |
| 5 | `deuda` | `FleetSave.cs:384`; `FleetSaveTests.cs:297` | **El 498 no esta implementado**: el literal sigue siendo `const` y no hay prueba por hash. (Estado del padre: el 498 esta en vuelo, sin escrituras todavia.) | Item 498 |
| 6 | `deuda` | `Main.cs:1092-1105`, `:3149-3158`; `KeyBindings.cs:157-166` | **Una septima tecla fija quedaria reservada y sin despacho, en silencio**: el `switch` no tiene `default` y atiende 3 de los 6 roles; las seis se enumeran a mano en tres lugares y ninguna prueba exige la misma cantidad. | `refactor(teclas): el despacho de las fijas se recorre, no se escribe` |
| 7 | `deuda` | `Editor.cs:2307-2310` | El comentario de `Scaled` sigue afirmando que la copia escalada no viaja al archivo, falso desde el 494; el reemplazo existe como fragmento. | Se cierra al aplicar el fragmento |
| 8 | `deuda` | `ScaledNumbers.cs:81`; `SaveGame.cs:962-966` | La rama «no finito» no llega desde un archivo: `System.Text.Json` rechaza `NaN` e `Infinity` antes del chequeo, asi que el mensaje prometido es inalcanzable. | `test(guardado)`: no prometer un mensaje inalcanzable |
| 9 | `correcto` | `ScaledNumbers.cs:54-68`; `EscalaPersistidaTests.cs:180-240` | El archivo viejo abre: sin cifras propias devuelve el catalogo tal cual. | — |
| 10 | `correcto` | `ScaledNumbers.cs:41-46` | La ida y vuelta es estable y una nave mixta conserva las cifras de cada pieza. | — |
| 11 | `correcto` | `Editor.cs:2313`; `Menu.cs:213` | `Apply` sobre piezas tiene un solo llamador de produccion. | — |
| 12 | `correcto` | `KeyBindings.cs:228-229`; `KeyMap.cs:47` | `Moved` no se escribe y la segunda pasada de `Clamped` lo deja vacio. | — |
| 13 | `correcto` | `Main.cs:3193-3204`; `KeyBindings.cs:157-159` | `FixedRoleFor` es la unica traduccion tecla a rol y las tres puertas la consultan. | — |
| 14 | `correcto` | `SelfTest.Hud.cs:625-637` | La escena exige que las seis resuelvan su rol. | — |
| 15 | `correcto` | `SelfTest.Screens.cs:98-179` | La guarda del 495 cierra el modo de falla: el `finally` no puede lanzar y el codigo de salida depende del veredicto. | — |
| 16 | `correcto` | `GameFlow.cs:161-164` | Si falla la escritura de la restauracion, la memoria ya quedo restaurada. | — |
| 17 | `correcto` | `KeyBindings.cs:262`; `KeyMap.cs:63` | Una sola puerta por capa; no queda variante silenciosa. | — |
| 18 | `correcto` | `GameSettings.cs:82`; `SelfTest.Fleet.cs:544` | En el 5d la expectativa sale de una instancia distinta de la que viaja como argumento. | — |

## Veredicto por item

| item | veredicto |
|---|---|
| 486 | cumplido |
| 487 | cumplido con deuda (#6) |
| 489 | cumplido |
| 491 | cumplido con deuda (#7) |
| 492 | cumplido con deuda (#2) |
| 493 | cumplido con deuda (#4) |
| 494 | **cumplido con defecto (#1)** y deuda (#3, #8) |
| 495 | cumplido |
| 496 | cumplido |
| 497 | cumplido |
| 498 | **no implementado** (#5) segun el estado del worktree al revisar; en vuelo |

## Ya documentado, no reabierto

- `ApplySettings` sin medicion: cerrado por el 499.
- `EscalaPersistidaTests` sin fila: item 500, en curso.
- `Main.IsFleetSave` repite la forma: `REVISION-455.md:26`.
- `Effective*` retiradas: cerrado por el 486.
- Dificultad de piezas Normal frente a Dificil: cerrado por el 491.

## Limites

- Sin `dotnet test`, sin Godot y sin segunda compilacion: el defecto #1 esta probado por
  lectura de la regla y del codigo, no por ejecucion.

## Key Learnings

- Un archivo que documenta por que su version «existe para negarse» y despues agrega campos sin subirla se contradice a si mismo: el lector viejo no solo ignora el campo, lo borra en el siguiente guardado.
- Guardar el aviso aparte del mapa lo hace sobrevivir a la carga, pero nadie le ensena cuando deja de ser cierto: un aviso historico sin retiro se vuelve mentira en la segunda pantalla.
- Tres enumeraciones a mano de la misma lista de seis no fallan al crecer; fallan en silencio, y lo unico que las ata es una prueba que exija el conjunto completo.
