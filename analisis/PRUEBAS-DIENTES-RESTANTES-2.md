# Pruebas con dientes: resto 2 (ítem 199)

Cinco suites sin auditoría tomadas del principio de la lista de riesgo del
índice (`AUDITORIAS-POR-MUTACION.md:200-204`): los ítems 1 a 5 de R1, en ese
orden. Ninguna se salteó: se buscaron los nombres de las cinco suites en
`analisis/*.md` y sólo aparecen en informes de funcionalidad, no en
una auditoría de mutación. La auditoría de cada suite es de **una** prueba, la
que declara la regla de mayor daño; no es un barrido de la suite.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → compilar y
confirmar verde. No se corrió la suite completa.

## Resultados

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `CrewEvaTests` | `SinOxigeno_ElTripulanteSePierdeYNoVuelve` | `EvaRules.cs:513`: `member.ConsumeOxygen(deltaTime)` → `member.ConsumeOxygen(0.0)` | FALLÓ — `CrewEvaTests.cs:198` | muerde |
| 2 | `EvaAttitudeTests` | `ConPropelente_GiraEnElSentidoPedido` | `EvaRules.cs:420`: `MathUtil.Clamp(angular, -MaxAngularVelocity, MaxAngularVelocity)` → `angular` | FALLÓ — `EvaAttitudeTests.cs:130` | muerde el tope; **diente corto** en el valor |
| 3 | `EvaBackpackTests` | `LaPropulsionSeAgota_YDejaDeEmpujar` | `EvaRules.cs:338`: `double share = consumed / requested;` → `double share = 1.0;` | FALLÓ — `EvaBackpackTests.cs:140` | muerde |
| 4 | `ArtificialGravityTests` | `LaVelocidadAngular_DaLaGravedadPedida` | `ArtificialGravity.cs:113`: `angularVelocity * angularVelocity * distance` → `angularVelocity * distance` | FALLÓ — `ArtificialGravityTests.cs:79` | muerde |
| 5 | `GravityRingTests` | `ActivarElAnillo_LoPoneAGirar` | `ActivationZone.cs:536-540`: se quita la llamada a `ArtificialGravity.Spin` y el método sigue devolviendo `true` | FALLÓ — `GravityRingTests.cs:107` | muerde |

**Cinco de cinco muerden** con la mutación directa. Una de las cinco (la 2) es
diente corto, no diente completo.

## La que no fija el valor: `EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido`

Segunda mutación, sobre la constante y no sobre el recorte:
`EvaRules.cs:77` `MaxAngularVelocity = 2.0` → `4.0`. La prueba **siguió verde**:
`Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1`.

La causa es la aserción de `EvaAttitudeTests.cs:130`, que toma el oráculo de la
misma constante que debería vigilar:

`csharp
Assert.Equal(EvaRules.MaxAngularVelocity, member.AngularVelocity, 9);
`

**Aserción que faltaría** (no se implementa acá): fijar el literal del tope, por
ejemplo `Assert.Equal(2.0, EvaRules.MaxAngularVelocity)` y contrastar la
velocidad angular acumulada contra el literal `2.0` en lugar de contra la
constante. Con `4.0` la velocidad acumulada tras los veinte pasos no llega al
tope, así que hoy la prueba pasa sin haber mirado nunca el número.

## Evidencia literal

Mutación 1 (`EvaRules.cs:513`):

`text
Con error Ors.Core.Tests.CrewEvaTests.SinOxigeno_ElTripulanteSePierdeYNoVuelve [40 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
     at Ors.Core.Tests.CrewEvaTests.SinOxigeno_ElTripulanteSePierdeYNoVuelve in
<repo>-worktrees\ors-restantes2\tests\Ors.Core.Tests\CrewEvaTests.cs:line 198
Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
`

Mutación 2 (`EvaRules.cs:420`, recorte del tope):

`text
Con error Ors.Core.Tests.EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido [48 ms]
     at Ors.Core.Tests.EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido in
<repo>-worktrees\ors-restantes2\tests\Ors.Core.Tests\EvaAttitudeTests.cs:line 130
Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
`

Mutación 3 (`EvaRules.cs:338`):

`text
Con error Ors.Core.Tests.EvaBackpackTests.LaPropulsionSeAgota_YDejaDeEmpujar [24 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
     at Ors.Core.Tests.EvaBackpackTests.LaPropulsionSeAgota_YDejaDeEmpujar in
<repo>-worktrees\ors-restantes2\tests\Ors.Core.Tests\EvaBackpackTests.cs:line 140
Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
`

Mutación 4 (`ArtificialGravity.cs:113`):

`text
Con error Ors.Core.Tests.ArtificialGravityTests.LaVelocidadAngular_DaLaGravedadPedida [3 ms]
  Assert.Equal Failure: Values are not within 6 decimal places
     at Ors.Core.Tests.ArtificialGravityTests.LaVelocidadAngular_DaLaGravedadPedida in
<repo>-worktrees\ors-restantes2\tests\Ors.Core.Tests\ArtificialGravityTests.cs:line 79
Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
`

Mutación 5 (`ActivationZone.cs:536-540`):

`text
Con error Ors.Core.Tests.GravityRingTests.ActivarElAnillo_LoPoneAGirar [26 ms]
     at Ors.Core.Tests.GravityRingTests.ActivarElAnillo_LoPoneAGirar in
<repo>-worktrees\ors-restantes2\tests\Ors.Core.Tests\GravityRingTests.cs:line 107
Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
`

Restauración, las cinco en verde:

`text
FullyQualifiedName~CrewEvaTests.SinOxigeno_ElTripulanteSePierdeYNoVuelve
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~EvaBackpackTests.LaPropulsionSeAgota_YDejaDeEmpujar
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~ArtificialGravityTests.LaVelocidadAngular_DaLaGravedadPedida
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~GravityRingTests.ActivarElAnillo_LoPoneAGirar
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
`

## Integridad de `src/`

Huella de los **89** archivos `.cs` de `src/` (excluye `obj/` y `bin/`),
tomada antes de la primera mutación y después de la última restauración. El
agregado es el SHA-256 de la concatenación ordenada de los hashes por archivo.

`text
archivos de fuente: 89 -> 89
SIN DIFERENCIAS
agregado antes:   72FF24208183289D13DDB7413C8CAF331FC13C65014E9DECB7C93EFFA4B0DD63
agregado despues: 72FF24208183289D13DDB7413C8CAF331FC13C65014E9DECB7C93EFFA4B0DD63
`

El `dotnet build` generó tres `.cs` en `src/Ors.Core/obj/` (artefactos de
compilación, fuera del conteo y de la superficie de escritura).

## Lo que no se auditó

La auditoría es una prueba por suite, como el resto del índice. Quedan sin
mutación observada, dentro de estas cinco suites, 20 pruebas: las otras 7 de
`CrewEvaTests`, las otras 3 de `EvaAttitudeTests`, las otras 3 de
`EvaBackpackTests`, las otras 3 de `ArtificialGravityTests` y las otras 4 de
`GravityRingTests`. El índice no se tocó: lo mantiene la unidad del ítem 190.

## Key Learnings

- Las cinco primeras suites de riesgo muerden con la mutación directa; el
  problema de esta tanda no es la ausencia de dientes sino su longitud.
- El patrón del diente corto es siempre el mismo: el oráculo de la aserción es
  la constante de producción que la prueba debería vigilar (`EvaAttitudeTests.cs:130`
  contra `EvaRules.MaxAngularVelocity`), y por eso un cambio de valor pasa verde.
- `EvaRules.Advance` es el punto único de la muerte del tripulante: neutralizar
  la llamada a `ConsumeOxygen` no rompe la compilación ni la lógica de estado y
  la prueba lo detecta en la primera aserción de oxígeno.
