# Fragmentos de documentación — ítem 488, hallazgo 10

Unidad: `refactor(flota): el literal se lee, no se incrusta`.

## PRUEBAS.md — fila de `FleetSaveTests` (tabla de suites, línea 120)

`text
archivo: PRUEBAS.md
donde: fila de `FleetSaveTests` en la tabla de suites, linea 120, columna de casos
antes: | `FleetSaveTests` | 9 |
despues: | `FleetSaveTests` | 15 |
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~FleetSaveTests"
`

La celda de descripción de esa misma fila suma, al final de la frase existente:

`text
Ademas, el literal viejo de la flota no es una constante incrustable (`static readonly`) y sus bytes estan clavados por SHA-256, asi que editarlo enciende una prueba aunque el ensamblado del juego sea viejo.
`

## PRUEBAS.md — total contado con el runner (línea 23)

`text
archivo: PRUEBAS.md
donde: linea 23, "Total contado con el runner el 29/11/2026:"
antes: Total: 986 casos en 122 suites
despues: Total: 1000 casos en 122 suites
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
`

El conteo de suites no cambia; sólo suben los casos, de 998 a 1000 con las dos
aserciones nuevas (la cifra 986 de la línea ya estaba vieja antes de esta
unidad).

## analisis/REVISION-488.md — fila 10 de la tabla de hallazgos (línea 32)

`text
archivo: analisis/REVISION-488.md
donde: fila 10 de la tabla de hallazgos, linea 32
antes: | 10 | `deuda` | `FleetSave.cs:384`; `SelfTest.Fleet.cs:432` | **El literal del 484 es `const` en otro ensamblado**: con un `Ors.Game.dll` viejo la escena escribe los bytes viejos y el testigo vive en el mismo ensamblado viejo, asi que coincide. `static readonly` cierra la ventana. | `refactor(flota): el literal se lee, no se incrusta` |
despues: | 10 | `cerrado` | `FleetSave.cs:389`; `SelfTest.Fleet.cs:432` | **El literal del 484 ya no es `const`**: es `static readonly` y se lee del nucleo cargado, asi que un `Ors.Game.dll` viejo escribe sus bytes viejos pero no los compara contra si mismo. `FleetSaveTests` clava ademas el SHA-256 de los bytes normalizados a LF. | `refactor(flota): el literal se lee, no se incrusta` |
comando: dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~FleetSaveTests"
`

El cambio de línea (`:384` → `:389`) es por el párrafo de comentario que explica
por qué el campo es `static readonly` y no `const`.
