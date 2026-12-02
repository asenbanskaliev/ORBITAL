# Item 572 — las tres cadenas que V13 dejaba en castellano

Estado: **cerrado**. El boton `Carrera` del menu, la bitacora entera y el motivo
de la nave vacia del editor pasan por la tabla (`Localization.cs`), en las dos
tablas y con el espanol identico. Suite **1080/1080**, y `--hud-test`,
`--menu-test`, `--editor-test` y `--mixed-test` en verde; `tools/verify.ps1`
cierra `verificacion COMPLETA en verde: build, suite y 27 verificaciones de
escena`.

## Que se cableo

| Linea observada | Sitio | Autor ahora |
| --- | --- | --- |
| boton `Carrera` | `Menu.cs` `_Ready` | `MakeButton("menu.career", OnCareer)` (`menu.career`) |
| `Bitacora: 8 de 30 muestras` | `Hud.Log.cs` `LogText` | `Hud.LogCountLine` (`hud.log.header`, `hud.log.count`) |
| `Bitacora: sin muestras` | `Hud.Log.cs` `LogText` | `Hud.LogEmptyLine` (`hud.log.empty`) |
| `t 22 s   altura 1,59 km   vel 47 m/s   comb 4,50 t` | `Hud.Log.cs` `LogLine` | `hud.log.row` |
| `se descartan las muestras viejas` | `Hud.Log.cs` `LogText` | `hud.log.trimmed` |
| `La nave no tiene piezas.` | `PartStructure.cs` `Validate` | `editor.structure.empty` |

Los otros tres motivos del mismo metodo (`editor.structure.noCommand`,
`editor.structure.overlap`, `editor.structure.disconnected`) se cablearon en la
misma pasada: son las cuatro lineas que `Editor.cs:2193` imprime tal cual dentro
de la barra, y dejar tres en castellano era el mismo defecto con otra nave.
`Hud.LogHeader` deja de ser una constante y pasa a leer la tabla; el autotest de
la bitacora compone con `Hud.LogCountLine` y `Hud.LogEmptyLine` en vez de copiar
el texto.

## Evidencia

`text
rojo nucleo: Con error! - Con error: 2, Superado: 4, Omitido: 0, Total: 6
                Assert.Equal Failure: Expected: "editor.structure.empty"
                                        Actual:   "La nave no tiene piezas."
                falta menu.career en alguna de las dos tablas
rojo hud: HUDTEST ingles_vuelo lineas=15 restan_espanol=bitacora_cabecera=Bitacora |
                bitacora_renglon=altura | bitacora_vacia=Bitacora | bitacora_llena=muestras
                faltan_ingles=hud.log.header | hud.log.empty | hud.log.trimmed
                datos_cambian=False espanol_igual=foto ok=False
                HUDTEST FALLIDO / exit=1
rojo menu: MENUTEST ingles franja=108 dificultad=15 naves=True carrera=False tabla=True
                halladas="Carrera@naves" ok=False
                MENUTEST pantallas FALLIDO / MENUTEST FALLIDO / exit=1
rojo editor: EDITORTEST ingles_editor medidas=8 restan_espanol=PIEZAS | piezas
                faltan_ingles=editor.structure.empty restaurado_espanol=True motivo_vacio=True ok=False
                EDITORTEST FALLIDO / exit=1
verde nucleo: Correctas! - Con error: 0, Superado: 1080, Omitido: 0, Total: 1080
verde hud: HUDTEST ingles_vuelo lineas=15 restan_espanol=ninguna faltan_ingles=ninguna
                datos_cambian=True espanol_igual=foto ok=True
                texto="... Log: 8 of 30 samples | t 22 s   altitude 1,59 km   speed 47 m/s
                fuel 4,50 t | Log: no samples | old samples are dropped"
                texto_es="... Bitacora: 8 de 30 muestras | t 22 s   altura 1,59 km
                vel 47 m/s   comb 4,50 t | Bitacora: sin muestras | se descartan las
                muestras viejas"
                HUDTEST OK / exit=0
verde menu: MENUTEST ingles franja=108 dificultad=15 naves=True carrera=True
                tabla=True halladas="" ok=True / MENUTEST OK / exit=0
verde editor: EDITORTEST ingles_editor medidas=8 restan_espanol=ninguna
                faltan_ingles=ninguna restaurado_espanol=True motivo_vacio=True ok=True
                motivo_es="ESTRUCTURA INVALIDA: La nave no tiene piezas."
                motivo_en="STRUCTURE INVALID: The ship has no parts."
                EDITORTEST OK / exit=0
mutacion: Hud.Log.cs LogLine vuelve al literal castellano
                HUDTEST ingles_vuelo lineas=15 restan_espanol=bitacora_renglon=altura
                faltan_ingles=fuel datos_cambian=False espanol_igual=foto ok=False
                HUDTEST FALLIDO / exit=1  (restituido con dotnet build Ors.slnx -t:Rebuild)
`

## Lo que se declara, no se traduce

- **La `t` del renglon** (de tiempo) y las unidades `s`, `m/s`, `t` se escriben
  igual en los dos idiomas: son abreviaturas y simbolos, no palabras.
- **La cifra decimal** sigue saliendo de la cultura en curso (`1,59 km`,
  `4,50 t`): la traduccion no mueve los numeros, que es lo que la corrida mide.
- **El nombre de las piezas** (`Tanque 1×2`) y los nombres de cuerpo siguen
  siendo datos del catalogo y del sistema, como ya declaraba `Localization.cs`.

## Fragmentos para los documentos

`text
archivo: PRUEBAS.md
donde: «Qué vigila --hud-test», viñeta «Líneas de vuelo en inglés» (linea 512)
antes: así que se miden las once líneas de vuelo que declara `FlightLineProbes` —tripulación, tripulación afuera, desafío, tutorial, paso listo, audio, vistas y telemetría—.
despues: así que se miden las quince líneas de vuelo que declara `FlightLineProbes` —tripulación, tripulación afuera, desafío, tutorial, paso listo, audio, vistas, telemetría y las cuatro de la bitácora: encabezado, renglón, vacía y descarte (item 572)—.
`

estado: consumido (ítem 575, 1/12/2026); aplicado tal cual en `PRUEBAS.md:515`.

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite --hud-test», fila de `ingles_vuelo` (linea 542)
antes: con las once líneas de vuelo que declara `FlightLineProbes` medidas en inglés y en español
despues: con las quince líneas de vuelo que declara `FlightLineProbes` medidas en inglés y en español (las cuatro últimas son la bitácora del item 572)
`

estado: consumido (ítem 575, 1/12/2026); aplicado en `PRUEBAS.md:545`.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--editor-test`, tokens de `ingles_editor` (linea 326)
antes: `EDITORTEST ingles_editor medidas/restan_espanol/faltan_ingles/restaurado_espanol/ok`, `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`
despues: `EDITORTEST ingles_editor medidas/restan_espanol/faltan_ingles/restaurado_espanol/motivo_vacio/ok`, `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`, `EDITORTEST ingles_editor motivo_es="<motivo de la nave vacia en espanol>" motivo_en="<motivo en ingles>"`
`

estado: consumido (ítem 575, 1/12/2026); aplicado en `PRUEBAS.md:326`, con la corrida del 575 que imprime `EDITORTEST ingles_editor medidas=8 restan_espanol=ninguna faltan_ingles=ninguna restaurado_espanol=True motivo_vacio=True ok=True`, `EDITORTEST ingles_editor motivo_es="ESTRUCTURA INVALIDA: La nave no tiene piezas." motivo_en="STRUCTURE INVALID: The ship has no parts."` y `exit=0`.

`text
archivo: PRUEBAS.md
donde: recuento de casos (lineas 23, 29, 76 y 599)
antes: Total: 1078 casos en 129 suites / el runner informa 1078 / para cerrar en 1078 / | Casos y suites | 1078 casos en 129 suites |
despues: Total: 1080 casos en 129 suites / el runner informa 1080 / para cerrar en 1080 / | Casos y suites | 1080 casos en 129 suites |
comando: dotnet test --list-tests
`

estado: consumido (ítem 575, 1/12/2026); aplicado en `PRUEBAS.md:23`, `:29`, `:76` y `:602`, con `dotnet test --list-tests` del 575 que devolvió `CASOS=1080` y `SUITES=129`.

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», filas «Casos de prueba» y «Suite en verde» (lineas 37 y 39)
antes: | Casos de prueba | 1078 | `dotnet test --list-tests` |
       | Suite en verde | 1078/1078, 0 omitidas | `dotnet test` |
despues: | Casos de prueba | 1080 | `dotnet test --list-tests` |
         | Suite en verde | 1080/1080, 0 omitidas | `dotnet test` |
comando: dotnet test
`

estado: consumido (ítem 575, 1/12/2026); aplicado en `ESTADO.md:37-39`, con la línea del runner `Superado:  1080, Omitido:     0, Total:  1080`.

`text
archivo: ESTADO.md
donde: cierre del recuento de la auditoria por mutacion (linea 89)
antes: «387 auditadas + 681 en suites auditadas sin auditar + 10 en suites sin auditar = 1078 [OK]»
despues: falta la corrida de `tools/cobertura-mutacion.ps1`: con los dos casos nuevos (los dos en `TextosConUnSoloDuenoTests`) la suma tiene que dar 1080, y la cifra vieja queda vencida hasta que ese script se vuelva a correr.
comando: pwsh -File tools/cobertura-mutacion.ps1
`

estado: consumido (ítem 575, 1/12/2026); el bloque se regeneró con `pwsh tools/cobertura-mutacion.ps1 -Actualizar` y `ESTADO.md:82-89` cierra en «387 auditadas + 683 en suites auditadas sin auditar + 10 en suites sin auditar = 1080 [OK]», con `387 de 1080 (35,8 %)`.

## Lo que no se cubre aca

- **`--career-test`** sigue fijando la linea del desafio en castellano (riesgo
  anotado desde el 543): corre antes de que la escena aplique el idioma guardado.
  Esta unidad no lo toca.
- **El motivo de la estructura en la tienda de mejoras** no se mide: la tienda es
  otro bloque de la escena y su texto no cambia con este item.
