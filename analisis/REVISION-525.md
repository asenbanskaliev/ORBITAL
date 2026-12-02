# Revision independiente de la tanda 511-523 (item 525, ciclo C12)

Septima pasada de contexto fresco sobre `ors-revision-batch7`. Alcance: lo que
cambio despues de `REVISION-509.md` - 511, 512, 513, 514, 515, 516, 517, 523 y
524. No se ejecuto `dotnet`, Godot ni `git`. El unico comando fue un recuento
de lectura sobre `SelfTest.Hud.cs` (`Select-String`, ver #19). Cada afirmacion
lleva linea.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 2 |
| `deuda` | 11 |
| `correcto` | 10 |
| **total** | **23** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `defecto` | `Main.cs:3599-3611` frente a `Main.cs:3901-3910` | **Cambiar de nave inventa eventos en la bitacora.** `HandleFleetOutcome` cambia `_sim` (`:3603`) sin `_telemetry.Clear` y sin resembrar el modo, mientras el revertir hace las dos cosas con el motivo escrito: "sin esto el primer fotograma despues de revertir sonaria como aterrizaje" (`:3901-3910`). Con el 517, `Track` compara el modo de la nave nueva con el de la vieja (`TelemetryRecorder.cs:112-143`): pasar de una nave apoyada a una en orbita escribe "orbita alcanzada", y al reves escribe "aterrizaje". `ApplyFleetKey` no restringe el cambio por modo (`Main.cs:2659-2672`), asi que el caso se alcanza con dos naves, una apoyada y otra en orbita. Las muestras ya se mezclaban desde el 387; los eventos son nuevos. | `fix(bitacora): cambiar de nave reinicia la bitacora` |
| 2 | `defecto` | `WorldRenderer.cs:874-878`, `:796`, `:816-820`; `SelfTest.Hud.cs:2958` | **Las dos etiquetas del mapa se escriben una encima de la otra.** `AddMapLabel` recorta contra el viewport y nada mas: no hay separacion entre etiquetas. El ancla del cuerpo es `bodyRadius + 4` (`:796`) y la de la nave `ActiveMarkerRadius + 3` = 6,5 px (`:816-820`, `:996`), las dos a la misma altura (centro vertical). En el caso verde de la escena (orbita circular a 200 km sobre Tierra, `SelfTest.Hud.cs:2946-2950`) la escala es `720*0,42/max(6,571e6, 8,28e6)` = 3,65e-5 px/m: disco a 232,7 px del centro y nave a 240,0, o sea los textos arrancan a 9,8 px uno del otro y "Nave mapa" (dibujado despues, `:899`) tapa el final de "Tierra". En el arranque real la nave esta sobre la superficie (`Main.cs:700-717`), la escala es 3,39e-5 y la separacion cae a **2,5 px**. La escena mide recuento y encaje (`:2958`, `:2972-2978`) y nunca interseccion. | `fix(mapa): las etiquetas del mapa no se pisan` |
| 3 | `deuda` | `WorldRenderer.cs:992`; `SelfTest.Hud.cs:2955`, `:2966`; `analisis/cambios/516-etiquetas-mapa.md:74-83` | **El dibujo del mapa no esta medido: borrar `DrawMapLabels(size)` deja todo verde.** La escena llama a `BuildMapLabels` directamente sobre un renderer que nunca entra al arbol, asi que `DrawMap` (`:930-993`) no corre en `--hud-test`; las dos mutaciones del 516 viven dentro de `BuildMapLabels`/`AddMapLabel`. Es la misma costura que el 509 #3 cerro para las teclas: se mide la lista, no el cable. `--fleet-test` pinta el mapa de verdad (`516-etiquetas-mapa.md:105-106`) pero nadie afirma que haya texto, y en headless no puede. | `test(mapa): la escena recorre el dibujo del mapa` |
| 4 | `deuda` | `Hud.Log.cs:70-80`, `:114-127`; `SelfTest.Hud.cs:2279-2317`, `:2332`; `TelemetryEventTests.cs:386-438` | **Ninguna escena muestra un evento y el formato de la frase no esta medido.** La bitacora de `--hud-test` solo registra muestras y el recorder del panel se reemplaza por uno vacio, asi que el bloque de eventos (`Hud.Log.cs:119-127`) no se ejecuta en ningun sitio: ni `LogEventLine`, ni `hud.log.events`, ni el tope `LogEventLimit` (`:45`). Las 17 pruebas solo afirman que la clave existe, difiere de la clave y no lleva acentos; **ninguna comprueba el marcador**: si `hud.log.event.docked` (`Localization.cs:308`, `:639`) pierde su `{0}`, el nombre de la nave desaparece del panel y la suite sigue verde. Lo declara el propio 517 (`TelemetryEventTests.cs:440-445`: "la escena del HUD no maneja eventos"). | `test(bitacora): la escena muestra los eventos del vuelo` |
| 5 | `deuda` | `TelemetryRecorder.cs:120-123`; `FlightEvent.cs:18-34`; `TelemetryEventTests.cs:243`; `Main.cs:1744-1747` | **La destruccion por calor no deja ninguna linea y la prueba solo mide la ausencia.** `Crashed` se escribe unicamente con `DestructionCause.Impact` (`:120-122`) y el enum no tiene otro tipo de destruccion (`FlightEvent.cs:18-34`), asi que quemarse en el reingreso no aparece en la bitacora. La prueba afirma `DoesNotContain(Crashed)` (`:243`), que tambien pasa si no se registra nada; el audio, en cambio, suena a choque con cualquier destruccion (`Main.cs:1744-1747`). El 517 declara "la destruccion por calor no escribe choque: usa el nuevo `LastDestruction`" (`cambios/517-bitacora-eventos.md:10-11`), pero la distincion no llega al panel. | `feat(bitacora): la destruccion por calor deja su linea` |
| 6 | `deuda` | `Main.cs:3284`, `:3287`; `SelfTest.Hud.cs:3679-3698`, `:645-672` | **El sumidero de `Main` no esta medido: el hueco del 509 #3 se movio una capa abajo.** La escena ejecuta la tabla contra su propio `FixedKeyProbe`, que implementa los cinco efectos; intercambiar los cuerpos de `IFixedKeySink.ToggleView` y `ToggleAudio` en `Main` deja verdes `cableado=`, `despacho_mapa`, `despacho_sistema` y `despacho_audio`, porque esas tres ultimas aprietan `ApplyViewKey`/`ApplyMuteKey` de forma estatica y no pasan por el sumidero. En el juego, M silenciaria y la vista del mapa quedaria muerta. | `test(teclas): el sumidero medido es el de Main` |
| 7 | `deuda` | `WorldRenderer.cs:874-876`; `SolarSystemLoader.cs:278`; `SelfTest.Hud.cs:2939-2941` | **Un nombre largo se sale del viewport, contra lo que el 516 promete.** El recorte mueve el origen pero no la anchura: con `textSize.X > size.X` el tope es 0, el rectangulo arranca en 0 y termina pasado `size.X`, y `DrawString` no recorta. `DisplayName` sale del archivo de sistema sin limite de largo (`:278`) y la escena solo mide los nombres de fabrica ("Tierra", "Luna"). | `test(mapa): un nombre largo no se sale del viewport` |
| 8 | `deuda` | `WorldRenderer.cs:794` frente a `:939`; `:914-917` | **La escala esta compartida, el ancla no.** `MapScale` se extrajo para que el dibujo y las etiquetas usen los mismos numeros (`:918-928`), pero el origen del cuerpo se vuelve a calcular con `ToScreen(Vec2d.Zero,...)` en `:794` y en `:939`. Mover el origen (un desplazamiento de camara, el mismo cambio que el mapa admite) separa los nombres del disco que nombran, y ninguna medicion compara una etiqueta con su marca: la escena solo mira que entre en pantalla. | `refactor(mapa): el ancla de la etiqueta sale del dibujo` |
| 9 | `deuda` | `TelemetryRecorder.cs:28-31`, `:42`, `:74`, `:181` | **Los eventos no tienen tope y el comentario de la clase dice lo contrario.** "El buffer es circular, asi que una mision larga no crece sin limite" (`:28-31`) vale para `_samples`; `_events` es una lista comun que solo crece (`:74`, `:181`) y `LogEvents` recorta al mostrar (`:300-322`). El panel lo admite (`Hud.Log.cs:40-44`); la clase no. Cada transicion de modo, orbita o atmosfera agrega una entrada que no se descarta nunca. | `fix(bitacora): los eventos tambien tienen tope` |
| 10 | `deuda` | `Hud.Log.cs:87-91`; `TelemetryEventTests.cs:487-491` | **La clave del evento tiene dos derivaciones.** La prueba arma la clave con su propia copia del nombre del enum y contra esa copia comprueba la tabla; si el panel cambia la derivacion (otra caja, otro prefijo), la suite sigue verde y el jugador ve `hud.log.event.landed` en el panel, porque `Localization.Get` devuelve la clave cuando falta. Es el mismo patron del 509 #3, ahora sobre la tabla de textos. | `test(bitacora): la clave del evento sale del panel` |
| 11 | `deuda` | `WorldRenderer.cs:760-766`; `SelfTest.Hud.cs:2955` | **`MapLabels` no tiene lector.** El comentario lo presenta como lo que deja el ultimo pedido (`:760-770`), pero la escena lee el valor de retorno de `BuildMapLabels`, no la propiedad: se escribe en cada `_Draw` (`:780`) y no la lee nadie. | `refactor(mapa): quitar MapLabels o leerlo desde la escena` |
| 12 | `deuda` | `analisis/PRUEBAS-DIENTES-ESCALA-PERSISTIDA.md:68-75`, `:100` frente a `SaveGame.cs:650`, `:658-659`, `:660-672`, `:973`, `:986-991`, `:990`, `:993` | **Las citas de `SaveGame.cs` volvieron a quedar ocho lineas bajas.** El archivo cita `:642` las cifras al capturar, `:650-651` los dos campos del JSON, `:658-664` color/gas/carga/cardan/integridad, `:965` el rechazo por identificador, `:978-983` la guarda, `:982` el identificador del mensaje y `:985` la relectura; las lineas vivas son las de la columna de al lado (+8 exactas en todas). El 513 re-anclo el archivo y su seccion de cierre lo afirma (`:166-177`). La mitad de `ScaledNumbers.cs` y `VesselDesignStore.cs` si quedo viva (#17). | `docs(escala): las filas de SaveGame.cs siguen a la linea viva` |
| 13 | `deuda` | `analisis/MANUAL-VERDAD.md:127`; `Hud.cs:401` | **La fila de al lado de la que arreglo el 524 tambien esta muerta.** `MANUAL-VERDAD.md:127` cita `Hud.cs:307` para `MouseFilter = Ignore`; hoy `:307` es la tecla de destino en la franja (`ControlsText`) y el `MouseFilter` vive en `:401`. El 524 re-anclo la fila 129 de la misma tabla y dejo la 127. | `docs(manual): re-anclar la fila del MouseFilter` |
| 14 | `correcto` | `SelfTest.Hud.cs:645-672`, `:679`, `:719-726`; `KeyBindings.cs:186-213` | El 511 mide el par rol a efecto ejecutando la tabla contra un sumidero y rechaza duplicados y lista vacia; los dos campos nuevos van en la linea `faltan` existente, asi que la cuenta de lineas `HUDTEST` no cambia (contraste con el 516, que suma una). | - |
| 15 | `correcto` | `Main.cs:1157`, `:3102`, `:3185`, `:3391` | El despacho tiene un solo dueno: `_UnhandledInput` solo llama a `DispatchFixedKey`, y las dos vistas y el silencio resuelven por `FixedRoleFor`, sin literales de tecla. | - |
| 16 | `correcto` | `Main.cs:483-515`; `SelfTest.Screens.cs:1749-1816` | El 514 mide la sobrecarga sin parametros por una costura que nombra los mismos cuatro campos que la linea (`:497-499`), y cada una de las tres fuentes medidas tiene su rojo; el `Main` se arma fuera del arbol y no corre `_Ready`. | - |
| 17 | `correcto` | `ScaledNumbers.cs:36-39`, `:41`, `:46`, `:58-66`, `:86-93`; `VesselDesignStore.cs:60`, `:69-70`, `:118`, `:130-134`, `:137` | La mitad `ScaledNumbers`/`VesselDesignStore` del 513 quedo viva: las 24 filas apuntan a la rama que declaran. | - |
| 18 | `correcto` | `KeyBindings.cs:129`, `:160-165`, `:188`, `:190`, `:192`, `:198-207`, `:213`, `:240`, `:252` | Las 15 filas del 515 apuntan a la linea viva y los equivalentes por dominio tienen argumento propio (la caja de las teclas, el tipo de los campos, el orden de los duenos). | - |
| 19 | `correcto` | `analisis/cambios/516-etiquetas-mapa.md:137-143` | La cifra del 516 se sostiene: `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD\.Print\(\$"HUDTEST'` devuelve **45** lineas y el agrupado da **25** familias, con `mapa=1` y las cuatro que el fragmento dice que faltaban (`dificultad_paracaidas`, `ingles_avisos`, `ingles_marcas`, `ingles_nucleo`). | - |
| 20 | `correcto` | `TelemetryRecorder.cs:225-235`; `Main.cs:3910`, `:4236` | `Clear` borra eventos y vuelve a sembrar el modo, y las dos puertas que reemplazan el vuelo -revertir y cargar- la llaman; el 517 no dejo el estado viejo pegado por ahi. La tercera puerta, el cambio de nave, es el #1. | - |
| 21 | `correcto` | `Hud.cs:286-287`; `UI-433.md:249-257` | El 523 corrigio el comentario y lo que dice es cierto: la telemetria y las marcas pasan por la tabla, y los avisos escritos a mano siguen en castellano, con dueno declarado (R6). `Main.cs:3117` es uno de esos avisos. | - |
| 22 | `correcto` | `Editor.cs:1598`, `:846-853`; `Hud.cs:373-379` | Las tres citas que re-anclo el 524 contienen lo que su fila declara: el recuento de textos del editor, la geometria de la paleta y el borrado del aviso a los 5 s. | - |
| 23 | `correcto` | `TelemetryEventTests.cs:144-447`; `analisis/cambios/517-bitacora-eventos.md:13-14` | El 517 tiene exactamente 17 casos (10 hechos, una teoria de 5 tipos, la linea/encabezado y la fuente del panel) y cubre cada transicion con su umbral, incluida la orbita que toca la atmosfera y el acople con nombre. | - |

## Veredicto por item

| item | veredicto |
|---|---|
| 511 | cumplido; deuda #6 (el sumidero de `Main` no se mide) |
| 512 | cumplido; sin hallazgos |
| 513 | **incompleto**: la mitad `SaveGame.cs` volvio a quedar muerta (#12) |
| 514 | cumplido; sin hallazgos |
| 515 | cumplido; sus filas estan vivas (#18). Las cifras globales del archivo (125/125, 363 de 1032) ya no describen el arbol: lo cubre el 522 |
| 516 | cumplido con defecto #2 y deudas #3, #7, #8, #11 |
| 517 | cumplido con defecto #1 y deudas #4, #5, #9, #10 |
| 523 | cumplido |
| 524 | cumplido; la fila vecina quedo muerta (#13) |

## Ya documentado, no reabierto

- Los mensajes escritos a mano en `Main.cs` siguen en castellano: R6, `UI-433.md:249-257`; el 523 lo cita desde `Hud.cs:287`.
- `--hud-test` no ejerce la bitacora de eventos: lo declara el 517 en `TelemetryEventTests.cs:440-445`; este informe mide la consecuencia (#4).
- C07 en 125 de 126 suites y las cifras vencidas de `ESTADO.md`: items 521 y 522, `C12-ACEPTACION.md:102-107`.
- La revision independiente no cubria 515, 516 y 517: riesgo declarado en `C12-ACEPTACION.md:123-126`; esta pasada los cubre.
- El origen del despacho fijo y su septima tecla: `REVISION-479.md` #3, `REVISION-488.md` #10, `REVISION-501.md` #6, `REVISION-509.md` #3 y #4.

## Limites

- Sin `dotnet`, sin Godot y sin `git`: no hay rojo ni verde observado. Los dos `defecto` salen de leer el estado que se conserva (#1) y de la geometria de dos anclas (#2); el #2 no se midio en ventana.
- El comando que fija #2 es `Godot --headless --path game -- --hud-test`, que hoy no imprime interseccion: hay que agregarla antes de que pueda delatarlo.
- El comando que fijaria #4 es el mismo `--hud-test` con un caso que registre eventos en el recorder del panel.
- El comando que fija #12 es leer la linea viva de `SaveGame.cs`; no hace falta compilar.
- No se creo ni modifico ningun otro archivo.

## Key Learnings

- Reemplazar el vuelo es reemplazar el estado del observador: mientras el recorder sea uno por escena, toda puerta que cambie de nave tiene que resembrarlo, y la que se olvide escribe eventos que no ocurrieron.
- Dos anclas calculadas por separado se separan aunque compartan la escala: extraer la cuenta y no el punto deja el nombre flotando lejos del disco que nombra.
- Una prueba que arma su propia expectativa mide la expectativa: la clave del evento y el sumidero de las teclas siguen verdes mientras el panel y el juego hacen otra cosa.