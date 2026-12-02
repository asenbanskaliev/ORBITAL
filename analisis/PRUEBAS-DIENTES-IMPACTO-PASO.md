# Pruebas dientes del paso de impacto

Ítem 429. `ImpactStepTests` (5 pruebas, ítem 414) era la única suite sin fila de
auditoría en `tools/cobertura-mutacion.ps1` (**111 de 112**). Pasa a **6 pruebas**
y con este informe entra al índice: **112 de 112**, la suite completa en **887**
casos y los huecos abiertos siguen en **0**.

Método por fila: (1) una edición de una línea en `src/`; (2)
`dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y
`dotnet test --no-build --filter "FullyQualifiedName~ImpactStepTests"` (el
`-t:Rebuild` es obligatorio: `Copy-Item` devuelve la fecha vieja al archivo
restaurado y MSBuild saltea la compilación); (3) restauración por copia byte a
byte y comparación de SHA-256 contra el archivo leído antes de mutar.
**10 mutaciones distintas, 16 aplicaciones y 16 restauraciones con SHA-256
idéntico.** Las filas se volvieron a correr contra el archivo de prueba final,
así que todas las líneas citadas son las del árbol que queda.

La regla auditada es una sola (`src/Ors.Core/Challenges/ChallengeStep.cs:234-236`):
el paso se cumple cuando el modo es `Landed`, el último impacto registrado es
mayor que cero y no supera la tolerancia. La guarda del constructor
(`:216`) exige una tolerancia positiva.

## Tabla

`rama` es la rama del núcleo que la prueba mira; `corrida` cita la línea de la
aserción que falló, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | ImpactStepTests | `UnContactoPorDebajoDeLaTolerancia_Cumple` | `ChallengeStep.cs:236` la comparación es de techo y no de piso | `:236` `<=` → `>=` | FALLO en `ImpactStepTests.cs:106` y en `:119` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 2 | ImpactStepTests | `UnContactoPorEncimaDeLaTolerancia_NoCumple` | `ChallengeStep.cs:236` una tolerancia menor que la velocidad no se cumple | `:236` `MaximumImpactSpeed` → `MaximumImpactSpeed * 10.0` | FALLO en `:119` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 3 | ImpactStepTests | `UnContactoJustoEnLaTolerancia_Cumple` | `ChallengeStep.cs:236` la igualdad con la tolerancia cuenta como dentro | `:236` `<=` → `<` | FALLO en `:140` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 4 | ImpactStepTests | `SinImpactoRegistrado_NoCumple` | `ChallengeStep.cs:235` un vuelo sin impacto registrado no cumple aunque el modo sea `Landed` | `:235` se elimina `flight.LastImpactSpeed > 0.0 &&` | FALLO en `:169` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 5 | ImpactStepTests | `SinImpactoRegistrado_NoCumple` | `ChallengeStep.cs:235` el cero no es un impacto registrado | `:235` `> 0.0` → `>= 0.0` | FALLO en `:169` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 6 | ImpactStepTests | `Amerizar_NoCumple` | `ChallengeStep.cs:234` el agua no es apoyo sobre el terreno | `:234` `FlightMode.Landed` → `FlightMode.Landed or FlightMode.Splashed` | FALLO en `:185` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 7 | ImpactStepTests | `UnaToleranciaNoPositiva_SeRechaza` | `ChallengeStep.cs:216` la guarda rechaza una tolerancia no positiva | `:216` `<= 0` → `<= -1000.0` | FALLO en `:191` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(System.ArgumentOutOfRangeException)` | muerde |
| 8 | ImpactStepTests | `UnaToleranciaNoPositiva_SeRechaza` | `ChallengeStep.cs:216` el borde cero de la guarda | `:216` `<= 0` → `< 0` | FALLO en `:191` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(System.ArgumentOutOfRangeException)` | muerde |
| 9 | ImpactStepTests | `UnaToleranciaNoPositiva_SeRechaza` | `ChallengeStep.cs:216` el lado negativo de la guarda | `:216` `<= 0` → `<= -1.5` | FALLO en `:191`: el borde cero falla antes de llegar al `-1.0` de `:193` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(System.ArgumentOutOfRangeException)` | muerde |

## La rama que no caía y su aserción

Una mutación dejó la suite en verde antes de escribir la aserción, con las 5
pruebas de entonces:

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 3 | `ChallengeStep.cs:236` el borde de la tolerancia | `ImpactStepTests.cs:128-141` `UnContactoJustoEnLaTolerancia_Cumple`: la caída suave con `sim.LastImpactSpeed` como tolerancia | ninguna prueba dejaba la velocidad exactamente en el borde: la de abajo usa 5,0 contra 4,4 medidos y la de arriba `LastImpactSpeed + 0,5` |

Con `<=` cambiado por `<` la suite quedó en
`Correctas! - Con error: 0, Superado: 5, Omitido: 0, Total: 5`; escrita la
aserción, la misma mutación da `Assert.True Failure` en `ImpactStepTests.cs:140`
y, restaurado el núcleo, `Correctas! - Con error: 0, Superado: 6, Omitido: 0,
Total: 6`.

## Equivalentes por dominio

Ninguna. Las diez mutaciones probadas cambian el resultado observable de al menos
una prueba, así que no hay una que se pueda descartar por el dominio.

## Lo que estas pruebas no cubren

- `ArgumentNullException.ThrowIfNull(flight)` (`ChallengeStep.cs:232`) no se
  audita: ninguna prueba de paso del núcleo llama `IsMet(null)`. Quitada la línea,
  `ImpactStepTests` sigue en
  `Correctas! - Con error: 0, Superado: 6, Omitido: 0, Total: 6`. Es la guarda del
  BCL que comparten todos los pasos y queda fuera de las cinco ramas que nombra el
  ítem; agregarla sólo a esta suite sería una convención de una sola clase.
- `ImpactStepTests.cs:193` (la tolerancia `-1,0`) no agrega dientes: cualquier
  guarda que rechace `0` rechaza `-1`, y una mutación que deje pasar el cero falla
  antes en `:191` (fila 9). La aserción documenta el caso, no lo vigila.
- `LandingStep.IsMet` (`ChallengeStep.cs:269-275`) mira el mismo modo y no entra
  en esta auditoría: tiene su propia suite.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   886, Omitido:     0, Total:   886, Duración: 1 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 111 / 112
   suites sin auditoria: 1
     1. ImpactStepTests (5)
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   887, Omitido:     0, Total:   887, Duración: 3 s
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 112 / 112
   suites sin auditoria: 0
   pruebas auditadas: 306 de 887 (34,5 %)
   veredictos (filas): muerde 436 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  306 auditadas + 581 en suites auditadas sin auditar + 0 en suites sin auditar = 887   [OK]

== Huecos abiertos (0)
`

## `src/` idéntico

`text
src, 98 archivos.cs, SHA-256 agregado antes de la primera mutación: E8EC579A7DA09B380E7F0B1577EFC457966DDC560FACBB3CC59AF4B49705B694
src, 98 archivos.cs, SHA-256 agregado al cerrar:                     E8EC579A7DA09B380E7F0B1577EFC457966DDC560FACBB3CC59AF4B49705B694
Ors.Core.dll antes de la primera mutación:                           B4028C3A8A8A34179797B4A19F3299CDB80D801D68A9CFD03466A34A1F6FFD8A
Ors.Core.dll tras -t:Rebuild (y con la suite en 887):                B4028C3A8A8A34179797B4A19F3299CDB80D801D68A9CFD03466A34A1F6FFD8A
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 16
restauraciones compararon además el SHA-256 del archivo restaurado contra el
contenido leído antes de mutar: 16 idénticas. La DLL recompilada desde cero
coincide con la de antes de la primera mutación.

## Key Learnings

- El borde de una comparación no lo vigila ninguna prueba de ida y vuelta: la
  tolerancia sólo se fijó cuando la velocidad medida se usó como tolerancia.
- El cero tiene que tener su propia fila: `> 0.0` → `>= 0.0` es una mutación de
  un carácter que deja pasar un vuelo apoyado sin golpe.
- Una guarda sin prueba no es una guarda: quitar `ThrowIfNull` no mueve la suite,
  y la razón es que ninguna prueba pasa `null`.
