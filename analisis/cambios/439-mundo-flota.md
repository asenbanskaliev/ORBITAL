# 439 — el mundo viaja en el sobre de flota

Fragmentos pendientes de aplicar por el padre al cerrar la tanda.

> Requiere aplicar antes `analisis/cambios/436-dificultad-termica.md`: los dos
> tocan las mismas líneas de cifras. Las líneas de abajo ya cuentan los 892
> casos que deja el 436 y suman los 2 de esta unidad.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner el 29/11/2026", línea 23
antes: Total: 892 casos en 113 suites
despues: Total: 894 casos en 113 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila de `FleetSaveTests` (línea 120)
antes: | `FleetSaveTests` | 7 | Guardado de la flota: ida y vuelta de una y de dos naves con tiempo, posición, masa, cuerpo central y combustible, el archivo viejo se lee y los errores dan mensaje claro. |
despues: | `FleetSaveTests` | 9 | Guardado de la flota: ida y vuelta de una y de dos naves con tiempo, posición, masa, cuerpo central y combustible, el mundo viaja en el sobre y se relee (y una flota vieja sin el bloque abre con el mundo de fábrica), el archivo viejo se lee y los errores dan mensaje claro. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites", línea 539
antes: | Casos y suites | 892 casos en 113 suites |
despues: | Casos y suites | 894 casos en 113 suites |
comando: dotnet test --list-tests (el resto de la fila no cambia)
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no", línea 109
antes: **Con prueba ejecutable** (`dotnet test`, 892 casos —`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 894 casos —`dotnet test --list-tests`
comando: dotnet test
`

No cambia la tabla de banderas ni la lista de líneas de `--fleet-test`: la
escena no gana salida nueva, el bloque `World` viaja en el archivo y se verifica
en el núcleo.
