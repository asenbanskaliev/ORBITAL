# Unidad 440 - E2E grupo A: cuatro funciones con el dato y sin puerta

Fragmentos para aplicar en una sola pasada al cerrar la tanda. Las cifras salen
de la corrida del 30/11/2026 en la copia `ors-e2e-acceso`: `dotnet test` informo
**917** casos (la copia traia 892 antes de esta unidad; 25 casos nuevos en
`TerrainSeedTests`, `GimbalToggleTests` y `PartColorPaletteTests`) y
`dotnet test --list-tests` conto **116** suites.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner", linea del total
antes: Total: 886 casos en 112 suites
despues: Total: 917 casos en 116 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila nueva en orden alfabetico antes de `GravityRingTests`
antes: falta la fila
despues: | `GimbalToggleTests` | 5 | Interruptor de la vectorizacion: sin motor con cardan no toca nada, el primer toque apaga todos los motores ligados, el segundo los enciende, un estado mezclado converge al encendido en un solo toque, un motor desprendido no cuenta, y con el cardan apagado el motor no vectoriza ni inclina el empuje (la fuerza lateral del motor inclinado desaparece y el angulo vuelve a cero). |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila nueva en orden alfabetico antes de `PartColorTests`
antes: falta la fila
despues: | `PartColorPaletteTests` | 4 | Paleta de colores propios por pieza: sin color propio el primer toque pinta el primer color, el ciclo recorre la paleta entera y vuelve al color del catalogo, un color que no esta en la lista vuelve al primero, y los colores son distintos entre si y no vacios. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, fila nueva en orden alfabetico antes de `ThermalTests`
antes: falta la fila
despues: | `TerrainSeedTests` | 16 | Semilla del terreno escrita por el jugador: los digitos se leen como el numero escrito (con espacios y ceros a la izquierda), un texto vacio, con letras, con signo, con separadores o de mas de seis cifras se rechaza sin inventar un valor, el rango se recorta a 0..999999, y la semilla elegida cambia el relieve mientras la de fabrica (0) reproduce el terreno de siempre. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: despues de la tabla "Autotest | Lineas" del bloque "Verificacion sin ventana", parrafo nuevo
antes: no existe el parrafo
despues: La unidad 440 agrega cuatro lineas a esa tabla. `--menu-test` suma `MENUTEST semilla campo=4242 elegida=4242 tomada=4242 invalida_conserva=<bool> aleatoria=<bool> alturas_distintas=<n>/360 diferencia=<n> m guardada=<n> terreno_igual=<bool> ok=<bool>`. `--editor-test` suma `EDITORTEST color pintada=#RRGGBB catalogo=#RRGGBB dibujada=<bool> guardada=<bool> deshecha=<bool> ciclos=<n> vacia=<bool> ok=<bool>`. `--mixed-test` suma `MIXEDTEST 18 cardan tecla=<bool> apagado=<bool> motores=<n> aviso="<texto>" otra_tecla=<bool> giro=<n>/<n> rad/s angulo=<n>/<n> guardado=<bool> releidos_apagados=<n> ok=<bool>` y `MIXEDTEST 18a cardan sin_motor=<bool>/<n> aviso="<texto>" releido_giro=<n> ok=<bool>`. `--fleet-test` suma `FLEETTEST 7 sistema naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> vista=<bool> ok=<bool>`.
comando: Godot --headless --path game -- --menu-test (y las otras tres banderas)
`

`text
archivo: docs/MANUAL.md
donde: lista de teclas de vuelo, junto a "Separar etapa"
antes: falta la tecla
despues: Q  conmutar el cardan de los motores (vectorizacion encendida/apagada)
comando: Godot --headless --path game -- --mixed-test
`

`text
archivo: docs/MANUAL.md
donde: editor, lista de atajos, junto a "R rotar" y "X simetria"
antes: falta la tecla
despues: C  pintar la pieza bajo el puntero (recorre la paleta y vuelve al color del catalogo)
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: docs/MANUAL.md
donde: pantalla de partida nueva, junto a la eleccion de dificultad
antes: faltan la semilla y el boton aleatorio
despues: Semilla del terreno, de 0 a 999999; Enter la aplica a la proxima partida nueva y "Aleatoria" genera una. La semilla viaja con la partida guardada.
comando: Godot --headless --path game -- --menu-test
`

## Declarado en el informe de la unidad

- La **eleccion** de la semilla no se guarda en `ajustes.json` a proposito: es
  una decision de la partida que se va a crear y la semilla ya viaja dentro de la
  partida guardada (`WorldSettings.TerrainSeed`). Lo que sobrevive es la semilla
  de la partida, no la seleccion de la pantalla.
- El **color por pieza** no tiene un segundo control para borrarlo: el color de
  catalogo es el ultimo escalon del ciclo de `C`.
- El **cardan** se conmuta por nave y no por pieza.
