# Pruebas con dientes: resto 4 (ítem 204)

Cinco suites del **medio** de la lista de riesgo de `AUDITORIAS-POR-MUTACION.md`
(posiciones 16 a 20 de 36, `:186-190`): `VesselDesignTests`, `PartVariantTests`,
`FleetCollisionTests`, `FleetCompatibilityTests` y `BalanceMarginTests`. Ninguna
se salteó: los cinco nombres se buscaron en todo `analisis/` y no aparecen en
ninguna tabla de `PRUEBAS-DIENTES-*.md`, sólo en informes de funcionalidad. Una prueba por
suite, la que declara la regla de mayor daño; no es un barrido.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → compilar y
confirmar verde. **Muerden 5 de 5.** Ninguna quedó sin diente, así que no hay
aserción faltante que proponer.

`text
status: completed
summary: Cinco suites sin auditoría del medio de la lista de riesgo; las cinco pruebas fallan con la mutación directa y vuelven a verde al restaurar. src/ quedó idéntico (mismo agregado SHA-256).
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-4.md: informe de las cinco mutaciones
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Errores" en todas las compilaciones intermedias
  - SHA-256 agregado de src/**/*.cs (89 archivos): DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3, antes y después
  - src/Ors.Core/Persistence/VesselDesignStore.cs:97: Assert.Equal de 9 decimales sobre GridX en VesselDesignTests.cs:28
  - src/Ors.Core/Parts/PartVariant.cs:146: Assert.Equal(2, familias.Count) en PartVariantTests.cs:83
  - src/Ors.Core/Physics/VesselFleet.cs:141: Assert.Equal(Vec2d.Zero, host.RigidBody.Velocity) en FleetCollisionTests.cs:175
  - src/Ors.Core/Persistence/FleetSave.cs:251: FleetSaveException "Version de partida 1 no soportada" en FleetCompatibilityTests.cs:42
  - src/Ors.Core/Parts/PartCatalog.cs:70: estado Failed de challenge_10km en BalanceMarginTests.cs:111
mutation:
  - VesselDesignStore.cs:97 GridX/GridY invertidos: FALLÓ en VesselDesignTests.cs:28
  - PartVariant.cs:146 categoría constante: FALLÓ en PartVariantTests.cs:83
  - VesselFleet.cs:141-149 sin la exclusión de atraque: FALLÓ en FleetCollisionTests.cs:175
  - FleetSave.cs:251-252 versión por igualdad: FALLÓ en FleetCompatibilityTests.cs:42
  - PartCatalog.cs:70 cápsula 4 t → 8 t: FALLÓ en BalanceMarginTests.cs:111
risks:
  - BalanceMarginTests tolera la cápsula en 5 t (margen 11 727 m, verde) y sólo cae al duplicarla: el umbral exacto no se buscó
  - El índice no se tocó: estas cinco suites siguen en la lista de "sin auditar" hasta que la unidad del índice copie las filas
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `VesselDesignTests` | `GuardarYCargar_ConservaTodasLasPiezas` | `src/Ors.Core/Persistence/VesselDesignStore.cs:97`: `AddPart(definition, saved.GridX, saved.GridY, saved.Rotation)` → `AddPart(definition, saved.GridY, saved.GridX, saved.Rotation)` (las coordenadas se cruzan al materializar el plano) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `VesselDesignTests.cs:28`, `Expected: 0`, `Actual: -6` | **muerde** |
| 2 | `PartVariantTests` | `PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo` | `src/Ors.Core/Parts/PartVariant.cs:146`: `var key = (PrefixOf(part.Id), part.Category)` → `(PrefixOf(part.Id), PartCategory.Aerodynamic)` (la categoría deja de discriminar) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `PartVariantTests.cs:83`, `Expected: 2`, `Actual: 1` | **muerde** |
| 3 | `FleetCollisionTests` | `NavesAtracando_NoSeEmpujan` | `src/Ors.Core/Physics/VesselFleet.cs:141-149`: se quita el bloque `if (DockingRules.CanDock(...)) { continue; }` de `ResolveCollisions` (el par que va a atracar recibe impulso de contacto) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `FleetCollisionTests.cs:175`, `Expected: (0, 0)`, `Actual: (0, -0,25)` | **muerde** |
| 4 | `FleetCompatibilityTests` | `UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave` | `src/Ors.Core/Persistence/FleetSave.cs:251-252`: `save.Version < FirstSupportedVersion \|\| save.Version > CurrentVersion` → `save.Version != SaveGameService.CurrentVersion` (vuelve la comparación por igualdad) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `FleetCompatibilityTests.cs:42` | **muerde** |
| 5 | `BalanceMarginTests` | `PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo` | `src/Ors.Core/Parts/PartCatalog.cs:70`: `capsule_small` `DryMass = 4.0` → `8.0` (la carga del jugador duplica su masa seca) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `BalanceMarginTests.cs:111` | **muerde** |

Las cinco corridas mudadas, literales:

`text
FullyQualifiedName~VesselDesignTests.GuardarYCargar_ConservaTodasLasPiezas
Con error Ors.Core.Tests.VesselDesignTests.GuardarYCargar_ConservaTodasLasPiezas [68 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0 (rounded from 0)
Actual:   -6 (rounded from -6)
   at Ors.Core.Tests.VesselDesignTests.GuardarYCargar_ConservaTodasLasPiezas in...\VesselDesignTests.cs:line 28
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 68 ms

FullyQualifiedName~PartVariantTests.PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo
Con error Ors.Core.Tests.PartVariantTests.PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo [8 ms]
  Assert.Equal Failure: Values differ
Expected: 2
Actual:   1
   at Ors.Core.Tests.PartVariantTests.PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo in...\PartVariantTests.cs:line 83
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 8 ms

FullyQualifiedName~FleetCollisionTests.NavesAtracando_NoSeEmpujan
Con error Ors.Core.Tests.FleetCollisionTests.NavesAtracando_NoSeEmpujan [25 ms]
  Assert.Equal Failure: Values differ
Expected: (0, 0)
Actual:   (0, -0,25)
   at Ors.Core.Tests.FleetCollisionTests.NavesAtracando_NoSeEmpujan in...\FleetCollisionTests.cs:line 175
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 25 ms

FullyQualifiedName~FleetCompatibilityTests.UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave
Con error Ors.Core.Tests.FleetCompatibilityTests.UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave [59 ms]
  Mensaje de error:
   Ors.Core.Persistence.FleetSaveException: Version de partida 1 no soportada (se esperaba entre 1 y 2).
   at Ors.Core.Persistence.FleetSaveService.ReadLegacySave(String json) in...\FleetSave.cs:line 253
   at Ors.Core.Persistence.FleetSaveService.FromJson(String json) in...\FleetSave.cs:line 117
   at Ors.Core.Tests.FleetCompatibilityTests.UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave in...\FleetCompatibilityTests.cs:line 42
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 59 ms

FullyQualifiedName~BalanceMarginTests.PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo
 pila mínima: masa seca 9,19 t, masa cargada 13,69 t, delta-v 1016 m/s
 pila mínima: cruce de los 10 000 m a NaN m en NaN s, desafío Failed
 pila mínima: altura máxima 6769 m en 140,0 s, margen sobre 10 000 m -3231 m
Con error Ors.Core.Tests.BalanceMarginTests.PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo [74 ms]
  Mensaje de error:
   la pila mínima no cumplió el desafío de los 10 km: estado Failed, altura máxima 6769 m, delta-v 1016 m/s, masa cargada 13,69 t
   at Ors.Core.Tests.BalanceMarginTests.PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo in...\BalanceMarginTests.cs:line 111
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 74 ms
`

Restauradas las cinco, la tanda vuelve a verde:

`text
FullyQualifiedName~VesselDesignTests.GuardarYCargar_ConservaTodasLasPiezas
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 32 ms
FullyQualifiedName~PartVariantTests.PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 9 ms
FullyQualifiedName~FleetCollisionTests.NavesAtracando_NoSeEmpujan
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 20 ms
FullyQualifiedName~FleetCompatibilityTests.UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 57 ms
FullyQualifiedName~BalanceMarginTests.PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 82 ms
 pila mínima: altura máxima 22872 m en 210,1 s, margen sobre 10 000 m 12872 m
`

## Lo único que quedó corto: el tamaño de la mutación 5

`BalanceMarginTests` imprime que la pila mínima sube a 22 872 m y sobra 12 872 m
sobre los 10 000. Por eso el diente sólo apareció al duplicar la masa de la
cápsula. Con `DryMass = 5.0` (+25 %) la prueba **sigue verde**, con margen
11 727 m:

`text
 pila mínima: altura máxima 21727 m en 208,4 s, margen sobre 10 000 m 11727 m
 La serie de pruebas se ejecutó correctamente.
     Correcto: 1
`

El banco vigila el margen, no el valor de la masa: un ajuste de masa que no coma
más de ~12 km de apogeo pasa sin aviso. No se buscó el umbral exacto entre 5 t y
8 t, y la prueba no se tocó.

## Integridad de `src/`

`text
antes:   files=89 aggregate=DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3
despues: files=89 aggregate=DB39C73AC4BF4AE94383E6152BF275395630690AD95DBF0F31CD24606BAB5EA3
`

`powershell
$lines = Get-ChildItem src -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
  Sort-Object FullName | ForEach-Object { "$([IO.Path]::GetRelativePath((Get-Location).Path,$_.FullName)) $((Get-FileHash $_.FullName -Algorithm SHA256).Hash)" }
"files=$($lines.Count) aggregate=$(([BitConverter]::ToString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes([string]::Join("`n", $lines)))) -replace '-',''))"
`

## Límites

- Una mutación por prueba, la más fina que conserva la forma de la regla. No se
  recorrieron las demás guardas de cada primitiva.
- No se corrió la suite completa: sólo `--filter` de la prueba elegida, una por
  corrida. Sí se compiló el proyecto de pruebas antes de cada corrida.
- En las cinco se repitió la corrida con el filtro de la clase entera al
  restaurar; no se repitió la clase entera con la mutación puesta.
- El índice (`AUDITORIAS-POR-MUTACION.md`) y los demás informes no se tocaron.

## Key Learnings

- Las cinco pruebas del medio muerden con la mutación directa: 5 de 5, contra 3
  de 5 de la primera tanda. En esta zona el problema no es la ausencia de diente
  sino lo lejos que está la mutación del número que la prueba fija.
- La mutación más económica de diseñar es la que la propia prueba documenta:
  `FleetCompatibilityTests` reproduce el bug que su comentario de clase describe
  (versión por igualdad) y `BalanceMarginTests` recibe justo el cambio de masa
  que su docstring declara vigilar.
- Un banco de balance con 12 872 m de margen impreso tolera +25 % de masa en la
  cápsula sin ponerse rojo: el margen es real, pero el diente empieza lejos del
  valor que la prueba dice cuidar.
