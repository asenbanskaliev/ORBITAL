# Revision independiente de la tanda 526-531 (item 535, ciclo C13)

Octava pasada de contexto fresco sobre `ors-revision-batch8`. Alcance: los arreglos
visuales de la tanda (526, 527, 528, 529, 530) y el cierre de documentos (531). No se
ejecuto `dotnet`, Godot ni `git`; no hubo comandos. Cada afirmacion lleva linea.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 1 |
| `deuda` | 11 |
| `correcto` | 6 |
| **total** | **18** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `defecto` | `Hud.Log.cs:171` frente a `Hud.cs:517-524` y `:499-500` | **El tope de ancho tiene dos duenos y la bitacora quedo afuera.** `SetText` recorta cada renglon, pero `RefreshLog` escribe `_log.Text = LogText` directo. El renglon del evento de acople inserta un nombre que no escribe el juego (`Hud.Log.cs:70-80` usa `Detail`) y `LogPosition` ancla el borde derecho (`:189-190`): con un nombre largo el panel se va por la izquierda y encima de la telemetria. La escena mide `logFits` solo con nombres cortos (`SelfTest.Hud.cs:2337-2351`) y el 528 declara el tope "aplicado en un solo lugar" (`analisis/cambios/nombres-largos-hud.md:40`). | `fix(bitacora): la bitacora pasa por el tope de ancho` |
| 2 | `deuda` | `SelfTest.Hud.cs:3801-3804`; `WorldRenderer.cs:785` | **El ancla del mapa se mide contra la constante que deberia vigilar.** `LabelAnchored` exige `gap <= WorldRenderer.MapLabelBodyGap + 0.01`, asi que para cualquier valor entre 0 y 12 la asercion sigue a la constante; el literal 12 (`SelfTest.Hud.cs:3114`) solo muerde por encima de 12. El comentario `:3110-3113` y el 530 (`analisis/cambios/530-etiquetas-mapa.md:12-13`) afirman que "subir `MapLabelBodyGap` no mueve la asercion": es cierto de 12 en adelante, no de 4 a 12. Con `MapLabelBodyGap = 0` el nombre se pega al disco y la linea sale `ok=True`. | `test(mapa): el ancla se mide contra el techo literal` |
| 3 | `deuda` | `SelfTest.Hud.cs:3261-3262`; `Hud.cs:476`, `:484` | **El tope global del ancho es una copia.** La escena re-declara `const double HudWidthShare = 0.78` y no resta `OutlineReserve`: mide 998 contra los 990 que aplica el HUD. El comentario `:3248-3251` dice que el tope "sale del viewport medido, no de un literal del propio archivo", y la linea siguiente es ese literal. Bajar `Hud.HudWidthShare` recorta todas las lineas y la corrida sigue verde. | `test(hud): el tope del ancho sale del HUD` |
| 4 | `deuda` | `SelfTest.Hud.cs:3822-3823`; `WorldRenderer.cs:792`, `:987-988` | **El solape se mide contra el margen con el que se desplaza.** `LabelSeparation` compara con `WorldRenderer.MapLabelMargin`, la misma constante que usa `PlaceMapLabel`: con `MapLabelMargin = 0` las dos etiquetas se tocan y la linea imprime `hueco=0,0 margen=0,0 ok=True`. La sonda muerde la regresion del desplazamiento, no la politica; el `tope=12` del ancla demuestra que el literal separado es posible. | `test(mapa): el margen del solape tiene piso literal` |
| 5 | `deuda` | `analisis/cambios/530-etiquetas-mapa.md:113-118` frente a `nombres-largos-hud.md:22-23`; `PRUEBAS.md:330`, `:502-511` | **El conteo del 530 omite la familia que agrego el 528.** El `despues` del 530 dice 49 lineas y 28 familias y su lista no trae `nombres=1`; el arbol tiene **50 lineas en 29 familias** (las 50 de `GD.Print($"HUDTEST ` en `SelfTest.Hud.cs`). Ademas tres unidades escriben la misma fila de banderas y el mismo parrafo con el mismo `antes` (526:43-44, 528:14-15 y `:22-23`, 530:99-100 y `:107-118`) y ninguna declara conflicto, a diferencia del 527 (`527-aviso-menu.md:62`, `:134`): aplicados en una pasada, uno deja de encajar o duplica `aviso`. | `docs(pruebas): un solo fragmento para la fila y el conteo de --hud-test` |
| 6 | `deuda` | `analisis/cambios/nombres-largos-hud.md` (sin fragmento) frente a `C08-VERIFICACION-VISUAL.md:26`, `:97`, `:206`; `530-etiquetas-mapa.md` frente a `:89` | **El 528 y el 530 no dejan fragmentos para C08.** El 528 cierra R4 y el 530 mide las etiquetas, pero el cuadro de vigencia sigue con R4 **Abierto** (`:26`), la seccion 6 sigue contandolo (`:206`) y V16 sigue sin caso (`:97`). V8 ademas afirma que "el renderer no llama `DrawString` en ningun punto" (`:89`), que es falso desde el 516. El 526 y el 527 si actualizaron sus filas. | `docs(c08): R4, V16 y V8 siguen al arbol` |
| 7 | `deuda` | `Main.cs:3656-3668`; `:4013-4016`; `:4361-4364`; `:3633`; `:818-862` | **`ActivateFlight` no suelta los pilotos y el relevo es el camino que se olvida.** Revertir y cargar limpian `_guidance`, `_burnPilot`, `_transferPilot` y `_node` por fuera de la funcion (cuatro lineas cada uno); el relevo (`:3633`) no limpia ninguno. Con `P` y despues `C`, `_guidance.Update(_sim)` (`:825`) vuela la nave nueva con el plan de la anterior. El comportamiento es previo al 529; lo que falla es la afirmacion del 529 de que "ninguna puede olvidarse de un paso que las otras hacen". | `fix(vuelo): el cambio de nave suelta los pilotos` |
| 8 | `deuda` | `Main.cs:3697-3713`, `:3665`; `SelfTest.Hud.cs:3372-3375` | **El podado de `_logs` no tiene sonda.** Borrar la llamada de `:3665` o el cuerpo de `ForgetLogsOutsideFleet` deja `--hud-test` verde: las dos naves del caso de relevo siguen en la flota y ninguna se poda. El estado imposible que el 529 evita (un historial por nave que ya no existe) no lo delata nada. | `test(bitacora): el relevo poda la bitacora que sale de la flota` |
| 9 | `deuda` | `WorldRenderer.cs:801` frente a `:1349-1350` y `:905-909` | **La marca del destino y su nombre tienen dos duenos.** `MapLabelTargetGap` se documenta como la distancia entre la marca de 4,5 px y el nombre, pero el ancla suma 7 al centro (2,5 px del borde) y el 4,5 es un literal en `DrawTarget`. El nombre de la nave, en cambio, si suma el radio (`ActiveMarkerRadius + MapLabelMarkerGap`, `:908`). Cambiar el radio de la marca mueve una distancia y no la otra. | `refactor(mapa): el ancla del destino sale de la marca` |
| 10 | `deuda` | `SelfTest.Hud.cs:3093-3097` | **El recorte no se mide en la linea del nombre.** `longMarked` exige un `...` en cualquier renglon de la telemetria, asi que la linea del destino puede quedar cortada sin su marca y la prueba pasa porque otra linea (el nombre de la nave) trae los puntos. `longKept` solo exige los primeros 12 caracteres. El aviso de acople si esta atado a su propio texto (`:3094`). | `test(hud): el recorte se mide en la linea del nombre` |
| 11 | `deuda` | `SelfTest.Hud.cs:3119`, `:3124`, `:3150` | **La etiqueta que falta revienta la escena en vez de fallarla.** Los tres casos usan `First(label => label.Text ==...)`: si una regresion deja de escribir el nombre del cuerpo, `--hud-test` termina en `InvalidOperationException`, sin `HUDTEST FALLIDO` y sin liberar el renderer (`Free` viene despues). La linea `mapa` ya informa `cuerpo=<bool>`; el ancla no. | `test(mapa): la etiqueta que falta se informa` |
| 12 | `deuda` | `analisis/cambios/527-aviso-menu.md:24-26` | **La frase del cruce mide el borde equivocado.** Dice "el aviso termina 94 px antes que la columna": 94 px es la separacion del borde **superior** del aviso (492) contra el inferior de la columna (586); el aviso termina en 552, o sea 34 px antes. La cifra es correcta, la palabra no; el fragmento que va a `PRUEBAS.md` no la repite, pero el registro queda mal leido. **Corregido el 01/12/2026 (item 541)**: `527-aviso-menu.md` ya mide el borde superior y nombra los 34 px del borde inferior. | `docs(527): la separacion es del borde superior del aviso` |
| 13 | `correcto` | `Main.cs:1097-1099`, `:3629-3634`, `:3656-3668`; `SelfTest.Hud.cs:3386`, `:3408-3409`, `:3425-3426` | El juego y la escena entran por la misma puerta: `ApplyFleetKey` entrega la nave a `HandleFleetOutcome`, que llama a `ActivateFlight`; la escena aprieta `HandleFleetOutcome` y no una copia. La costura del 529 es la real y el caso prueba las cuatro mitades por separado. | - |
| 14 | `correcto` | `WorldRenderer.cs:834-848`, `:874`, `:1116`; `SelfTest.Hud.cs:3011-3012`, `:3147-3148` | Un solo disco para dibujo, etiquetas y medicion: `MapDiscFor` lo calcula una vez y lo leen `DrawMap`, `BuildMapLabels` y la escena. `PlaceMapLabel` es privado y la escena mide la salida de `BuildMapLabels`, no su formula. | - |
| 15 | `correcto` | `Menu.cs:99`, `:146-151`, `:222-237`; `SelfTest.Hud.cs:1164-1172` | El aviso se apoya sobre el alto que pide la columna y la escena mide los rectangulos reales (banda del contenedor y caja del aviso), no constantes. Con `0,33` la columna arranca en 237,6 y la tagline termina en 216 (`Menu.cs:85`): **21,6 px libres, nada pegado arriba**; margenes 108 arriba y 122 abajo. El unico contacto de la zona alta es el solape de 2 px entre subtitulo (`:73`, 164..194) y tagline (`:85`, 192..216), previo al 527 y sin relacion con el cambio. | - |
| 16 | `correcto` | `Hud.cs:170-175`, `:434-435`, `:446-463`; `SelfTest.Hud.cs:1244-1270`, `:3467-3488` | El aviso se apoya sobre el alto medido de la telemetria en las dos puertas (`ShowMessage` y `_Process`) y la escena mide la misma etiqueta, no una copia; el margen de 8 px es literal de la escena y el HUD lo aplica con `MessageGap`. | - |
| 17 | `correcto` | `Hud.cs:517-565`; `SelfTest.Hud.cs:3090-3103`, `:3883-3884` | El recorte es por renglon, deja igual el que ya entra y marca el corte; el caso usa un nombre de 207 caracteres, que es la entrada que el propio item declara realista. | - |
| 18 | `correcto` | `analisis/PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md:192-233`; `SaveGame.cs:650`, `:658-659`, `:973`, `:986-991`, `:993` | Las citas que re-anclo el 531 estan vivas: `:973` es `PartCatalog.Require`, `:986-991` es la guarda y el mensaje del inventario, y las filas 17 a 24 apuntan a 650, 658, 659, 987, 990 y 993, que son las lineas que declaran. | - |

## Veredicto por item

| item | veredicto |
|---|---|
| 526 | cumplido; el aviso se apoya sobre la telemetria medida y la escena mide la misma etiqueta (#16). Sus fragmentos chocan con los del 528 y el 530 (#5) |
| 527 | cumplido; la separacion se mide con rectangulos reales y nada quedo pegado arriba (#15). Deuda #12: la frase del cruce nombra el borde equivocado |
| 528 | **incompleto**: la bitacora queda fuera del tope (#1) y C08 no se actualiza (#6) |
| 529 | cumplido; la puerta es la misma en juego y escena (#13). Deudas #7 (los pilotos) y #8 (el podado sin sonda) |
| 530 | cumplido; el ancla y el solape tienen medicion propia y el disco una sola cuenta (#14). Deudas #2, #4, #9 y #11 |
| 531 | cumplido; las citas re-ancladas son las vivas (#18) |

## Ya documentado, no reabierto

- La bitacora sin eventos medidos: `REVISION-525.md:25` (#4). El 529 ahora muestra un `Landed` real por `LogText` (`SelfTest.Hud.cs:3415`, `:3434`), pero el marcador `{0}` del acople sigue sin medirse: `REVISION-525.md:31` (#10).
- Los eventos del nucleo sin tope: `REVISION-525.md:30` (#9); el 529 no lo toca.
- `MapLabels` sin lector: `REVISION-525.md:32` (#11); sigue igual (`WorldRenderer.cs:764`).
- El dibujo del mapa no medido: `REVISION-525.md:24` (#3); el 530 mide `BuildMapLabels`, no `DrawMap` (`WorldRenderer.cs:1173`).
- El origen del despacho fijo y su septima tecla: `REVISION-525.md:66` remite a `REVISION-479.md` #3, `REVISION-488.md` #10, `REVISION-501.md` #6 y `REVISION-509.md` #3 y #4.
- Los literales de `Main` en castellano con la interfaz en ingles: R6, `UI-433.md:249-257`.

## Limites

- Sin `dotnet`, sin Godot y sin `git`: no hay rojo ni verde observado. El #1 sale de leer la ruta de escritura y la geometria del panel, no de una corrida.
- La cifra 50/29 del #5 sale de contar las lineas `HUDTEST` con una busqueda de lectura sobre `SelfTest.Hud.cs`, no de la corrida documentada con `Select-String`; el agrupado por primer token da las mismas 29 familias que lista el 528 mas `nombres`, `mapa_ancla` y `mapa_solape`.
- El #7 es previo al 529 (el relevo ya cambiaba `_sim` sin limpiar los pilotos); se informa como deuda de la afirmacion del 529, no como defecto introducido.
- No se creo ni modifico ningun otro archivo.

## Key Learnings

- Un tope escrito "en un solo lugar" solo lo es si todos los escritores pasan por ese lugar: `SetText` recorta y `RefreshLog` escribe la etiqueta por su cuenta, y el nombre que llega por el evento de acople no pasa por el tope.
- Una sonda que decide con la constante del codigo mide el contrato, no la politica; el literal separado es lo unico que delata que la constante se movio, y el 530 lo puso en el ancla pero no en el solape.
- El punto unico de cambio de vuelo no esta completo mientras revertir y cargar sigan limpiando por fuera lo que el no limpia: el tercer camino, el relevo, es el que se olvida.
