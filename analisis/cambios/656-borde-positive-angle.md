# Fragmentos del ítem 656 — borde superior abierto de `PositiveAngle`

La tabla de suites se genera con `dotnet test --list-tests` (PRUEBAS.md:61-90);
por eso los fragmentos de abajo dan la fila exacta y la cifra, no una edición a mano.

`text
archivo: PRUEBAS.md
donde: tabla `## Suites existentes`, fila nueva en orden alfabético entre `PlayerFileTests` y `PrecisionLandingTests`
antes: falta la fila
despues: | `PositiveAngleBordeTests` | 4 | Borde del rango de `MathUtil.PositiveAngle`: un ángulo negativo diminuto (-1e-16 y -1e-300) que suma `Tau` y redondea a `Tau` queda dentro de [0, Tau); 0, `Tau` y `-Tau` devuelven cero, y el cero negativo queda en cero. |
comando: dotnet test <repo>-worktrees\ors-positive-angle\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: líneas de cifra de la suite (PRUEBAS.md:23 `Total: 1174 casos en 155 suites`, PRUEBAS.md:30 `Superado: 1174` y PRUEBAS.md:633 que cierra en `1174`)
antes: el texto vigente dice 1174; el runner daba 1189 antes de este cambio (lo reconcilia el ítem 655)
despues: 1193 (1189 + 4 casos nuevos de `PositiveAngleBordeTests`) y 158 suites
comando: dotnet test <repo>-worktrees\ors-positive-angle\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

`text
archivo: analisis/AUDITORIAS-POR-MUTACION.md
donde: tabla de totales, línea 115 (`pruebas del runner (filas de --list-tests) | 1189`)
antes: 1189
despues: 1193
comando: dotnet test --list-tests
`

La auditoría de mutación de ese documento (`analisis/AUDITORIAS-POR-MUTACION.md:119`,
`483 de 1189`) queda desactualizada en el denominador por el mismo motivo; no se
toca porque es un informe de otra unidad.
