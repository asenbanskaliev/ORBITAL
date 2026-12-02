# Item 543 — las lineas de vuelo con la interfaz en ingles

Estado: **cerrado**. Las siete cadenas que la ventana real mostro en castellano
con la interfaz en ingles (fila V13 de `analisis/C08-VENTANA-RESULTADO.md`) pasan
por la tabla. Suite 1065/1065, y `--hud-test`, `--menu-test` y `--pause-test` en
verde.

## Que se cableo

| Linea observada | Sitio | Autor ahora |
| --- | --- | --- |
| `Tripulacion 1/1 a bordo` | `Main.cs` `AdvanceCrew` | `Hud.CrewLine` / `Hud.CrewName` (`hud.telemetry.crew.*`) |
| `Desafio <nombre>: <paso>` | `Main.cs` `ChallengeLine` | `Hud.ChallengeLine` (`hud.telemetry.challenge.*`) |
| `Tutorial 2/4: <paso> - <ayuda>` | `Main.cs` `AdvanceFlightTutorial` | `Hud.TutorialLine` (`hud.telemetry.tutorial`) |
| `Despegue — listo.` | `Main.cs` `AdvanceFlightTutorial` | `Hud.StepDoneNotice` (`hud.notice.stepDone`) |
| `Audio activado` / `Audio silenciado` | `Main.cs` `HandleAudioKey` | `Hud.AudioMessage` (`hud.notice.audioOn/Off`) |
| `Vista del sistema` / `Vista de vuelo` | `Main.cs` `ApplyViewKey` | `Hud.ViewMessage` (`hud.notice.systemView/flightView`) |
| `Altura 1505 m   velocidad 0 m/s   sin orbita` | `Main.cs` `DescribeStatus` | `Hud.PauseStatusLine` (`hud.pause.status*`) |

`Main.cs` estaba fuera de la superficie del encargo. Se toco igual porque es el
unico sitio que producia las siete cadenas y el contrato de handoff autoriza el
mismo frente (`game/Scripts/`): los seis sitios quedaron en una linea cada uno y
la composicion vive en `Hud.Format.cs`, que es el archivo que ya tiene esa regla
("una regla, un autor, y la escena mide esa misma pieza").

## Lo que se declara, no se fuerza

Tres fragmentos de esas lineas **no son literales de interfaz** y siguen saliendo
del nucleo en los dos idiomas:

- **Nombre y paso del desafio**: `ChallengeCatalog` (`"Alcanzar 10 km"`,
  `"Ascender a 5 km sobre el terreno."`). En ingles la linea queda
  `Challenge Alcanzar 10 km: Ascender a 5 km sobre el terreno.`
- **Titulo y ayuda del paso del tutorial**: `FlightTutorial` (`"Ascenso"`,
  `"Asciende por encima de los 1000 m de altura."`). En ingles queda
  `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.`
- **Titulo del paso en el aviso**: el mismo dato. En ingles queda
  `Despegue — ready.`

La prueba de escena los mide como **datos**: exige que esten iguales en los dos
idiomas (`datos_iguales=True`) y no los cuenta como castellano restante. La frase
que los rodea si vive en la tabla.

## Evidencia

`text
rojo nucleo: Con error! - Con error: 2, Superado: 13, Total: 15
                falta hud.telemetry.crew en alguna de las dos tablas
                Assert.Contains Failure: Not found: ""hud.telemetry.crew""
rojo escena: HUDTEST ingles_vuelo lineas=3 restan_espanol=desafio=Desafio | vista_sistema=Vista del
                faltan_ingles=hud.telemetry.crew |... | hud.pause.status datos_iguales=True espanol_igual=foto ok=False
                HUDTEST FALLIDO / exit=1
verde nucleo: Correctas! - Con error: 0, Superado: 1065, Omitido: 0, Total: 1065
verde escena: HUDTEST ingles_vuelo lineas=11 restan_espanol=ninguna faltan_ingles=ninguna
                datos_iguales=True espanol_igual=foto ok=True
                HUDTEST OK / exit=0
`

La foto en espanol de las once lineas (`texto_es=`) es byte a byte la que mostro
la ventana: `Tripulacion 1/1 a bordo`, `Desafio Alcanzar 10 km: Ascender a 5 km
sobre el terreno.`, `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de
altura.`, `Despegue — listo.`, `Audio silenciado`, `Audio activado`, `Vista del
sistema`, `Vista de vuelo`, `Altura 1505 m   velocidad 0 m/s   sin orbita`.

## Fragmentos para los documentos

`text
archivo: PRUEBAS.md
donde: «Fuentes de verdad», fila «Casos y suites» (linea 582)
antes: | Casos y suites | 1049 casos en 126 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 1065 casos en 127 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de autotests (linea 330)
antes: `ingles_avisos`, `ingles_marcas`, `piloto`
despues: `ingles_avisos`, `ingles_marcas`, `ingles_vuelo`, `piloto`
`

`text
archivo: PRUEBAS.md
donde: «Qué emite --hud-test», recuento (lineas 506-517)
antes: Las 51 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta familias,... que devuelve 51 líneas;... devuelve treinta familias:... ingles_telemetria=2,... la escena emite 50 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 51 del archivo.
despues: Las 53 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta y una familias,... que devuelve 53 líneas;... devuelve treinta y una familias:... ingles_telemetria=2, ingles_vuelo=2,... la escena emite 52 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 53 del archivo.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite --hud-test», fila nueva después de `ingles_marcas` (linea 527)
antes: falta la fila
despues: | `ingles_vuelo` | 2 | `lineas=<n> restan_espanol=<literales> faltan_ingles=<claves> datos_iguales=<bool> espanol_igual=<foto\|nombres> ok=<bool>`; y `texto="<texto>" texto_es="<texto>"` |
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila --hud-test», viñeta nueva después de la de la franja de controles (linea 479)
antes: falta la viñeta
despues: - Líneas de vuelo: la tripulación, el desafío, el tutorial, el aviso del paso cumplido, los avisos de audio y de vista y la línea de estado de la pausa se miden en los dos idiomas sobre el mismo dato (ítem 543). En español tienen que ser exactamente el texto que mostró la ventana real, para que cablear la tabla no cambie lo que el jugador ya leía; en inglés no puede quedar ninguna de las trece palabras castellanas que delatan esas líneas ni faltar el arranque que declara la tabla, y el nombre y el paso del desafío y el título y la ayuda del tutorial —datos de `ChallengeCatalog` y `FlightTutorial`— tienen que estar iguales en los dos idiomas. Antes de este ítem las siete estaban escritas a mano en `Main.cs`.
`

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», filas «Casos de prueba», «Suites» y «Suite en verde» (lineas 37-39)
antes: | Casos de prueba | 1049 | `dotnet test --list-tests` |
       | Suites | 126 | ídem, agrupando por el cuarto segmento del nombre completo |
       | Suite en verde | 1049/1049, 0 omitidas | `dotnet test` |
despues: | Casos de prueba | 1065 | `dotnet test --list-tests` |
         | Suites | 127 | ídem, agrupando por el cuarto segmento del nombre completo |
         | Suite en verde | 1065/1065, 0 omitidas | `dotnet test` |
comando: dotnet test --list-tests
`

## Lo que no se cubre aca

- **Las cadenas de datos siguen en castellano**: el nombre y el paso de cada
  desafío y los textos de los pasos del tutorial son datos del núcleo, no de la
  tabla (lo dice el comentario de `Localization.cs` desde el 427). Traducirlos es
  otro frente: toca `ChallengeCatalog`, `FlightTutorial` y `BuildTutorial`.
- **`SelfTest.Fleet.cs` y `SelfTest.World.cs`**: la primera comparaba el aviso de
  la vista contra el literal castellano y desde este ítem el aviso sigue al
  idioma; `--fleet-test` corre después de `_Ready`, con el idioma que guarda
  `ajustes.json`, así que en una partida en inglés fallaba. Ahora compara contra
  `Localization.Get("hud.notice.systemView"/"flightView")`. `--career-test` sigue
  fijando la línea del desafío en castellano y pasa porque `TryRun` lo despacha
  antes de que la escena aplique el idioma guardado; queda anotado como riesgo.
- **`--click-test`** no corre en esta unidad: pide la escena `Main.tscn` como
  escena actual y en `--headless` imprime `CLICTEST FALLIDO: se necesita la
  escena Main.tscn.` antes de medir nada. Es previo a este ítem.
