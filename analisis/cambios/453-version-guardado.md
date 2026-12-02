# 453 — la versión del guardado distingue los bloques nuevos

`SaveGameService.CurrentVersion` pasa de 2 a 3. El lector ya aceptaba un rango
(`SaveGame.cs:877`), así que subir la versión **no deja ilegible ninguna partida**:
v1 y v2 siguen abriendo con los bloques faltantes en valores de fábrica, y una v2
que ya traía `World`/`Crew`/`Tutorials` los conserva. Se sube porque la
compatibilidad es asimétrica: una compilación que sólo conoce la 2 acepta el
archivo y al volver a guardar lo reescribe sin esos bloques.

Cifra medida en este árbol al cerrar la unidad: **954 casos en 119 suites**
(`dotnet test --list-tests`, agrupado por clase). Reemplaza las cifras de los
fragmentos de la tanda que proponían 921/922/947: el árbol ya traía esas unidades
y el runner cuenta 954.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner", línea del total (hoy dice 916)
antes: Total: 916 casos en 114 suites
despues: Total: 954 casos en 119 suites
comando: dotnet test --list-tests (agrupado por clase, comando de "Suites existentes")
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites"
antes: | Casos y suites | 916 casos en 114 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 954 casos en 119 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila nueva después de `RevertTests` y antes de `SaveAllPartsTests`
antes: falta la fila
despues: | `SaveVersionTests` | 4 | Versión del formato de partida: la partida escrita por esta compilación declara la 3 y se relee entera, una partida v2 sin los bloques nuevos (`World`, `GravityRing`, `Crew`, `Tutorials`) sigue abriendo con los valores de fábrica, una v2 que ya trae esos bloques los conserva, y un archivo de la versión nueva sin bloques opcionales se abre. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", fila de `BaseSaveTests`, primera frase
antes: una nave anclada escribe `IsAnchored` como campo aditivo de la versión 2 y vuelve anclada
despues: una nave anclada escribe `IsAnchored` como campo aditivo de la versión 3 y vuelve anclada
comando: dotnet test --filter "FullyQualifiedName~BaseSaveTests"
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Casos de prueba"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 954 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 954/954, 0 omitidas | `dotnet test` |
comando: dotnet test
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no", línea de los casos
antes: **Con prueba ejecutable** (`dotnet test`, 916 casos
despues: **Con prueba ejecutable** (`dotnet test`, 954 casos
comando: dotnet test --list-tests
`

No cambian las banderas ni las escenas: `--save-test`, `--fleet-test` y
`--revert-test` siguen con las mismas líneas (0 salida nueva). No se toca
`FleetSaveService.CurrentVersion`, que es otro contador: el sobre de flota sigue
en 2 y valida por igualdad, y una flota nueva lleva naves con versión 3.
