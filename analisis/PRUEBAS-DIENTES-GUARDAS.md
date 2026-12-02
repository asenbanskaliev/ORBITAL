# Pruebas dientes de las tres suites de guardas

Ítem 377. Auditoría por mutación de `FleetGuardTests`, `RevertGuardTests` y
`PrecisionLandingTests`: **22 pruebas, 29 filas** (dos guardas tienen dos bordes
y una mutación de la regla de las patas rompe cuatro pruebas a la vez).
**26 muerden con la suite tal como estaba y 3 no caían.** Las tres se cerraron
con tres aserciones concretas en `PrecisionLandingTests.cs`. **Cero equivalentes
por dominio** en este barrido.

Método por fila: (1) una edición de una línea en `src/`; (2) `dotnet test
tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~<clase>"`;
(3) restauración del archivo con comparación de SHA-256 contra el contenido leído
antes de mutar; (4) la corrida de cierre. La mutación se aplicó siempre sobre el
código de producción, nunca sobre la prueba.

`text
status: completed
summary: Inventario y mutación de las 22 pruebas de FleetGuardTests, RevertGuardTests y PrecisionLandingTests; 29 filas, 26 muerden y las 3 que no caían se cerraron con tres aserciones concretas.
files_changed:
  - tests/Ors.Core.Tests/PrecisionLandingTests.cs: tres aserciones (paracaídas, pata estructural, valor 1.5)
  - analisis/PRUEBAS-DIENTES-GUARDAS.md: este informe
evidencia:
  - dotnet test (las tres clases, línea base): "Correctas! - Con error:     0, Superado:    22, Omitido:     0, Total:    22, Duración: 129 ms"
  - dotnet test (las tres clases, cierre): "Correctas! - Con error:     0, Superado:    22, Omitido:     0, Total:    22, Duración: 58 ms"
  - dotnet test (suite completa, cierre): "Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 1 s"
  - LandingRules.cs:31-32: las dos conjunciones se podían borrar por separado sin que la prueba lo notara
  - PrecisionLandingRules.cs:28: 1.5 no lo fijaba ninguna prueba; la única igualdad era contra la constante
mutation:
  - las 29 filas de la tabla, con su rojo y su línea
risks:
  - El agregado de src no se midió antes de la primera mutación; la identidad se sostiene por el SHA-256 por archivo de las 29 restauraciones.
  - Los guiones del barrido quedan fuera del árbol, en %LOCALAPPDATA%\Temp\opencode\ors377\ (mutate.ps1 … mutate6.ps1, runs.log … runs6.log).
`

## La premisa del ítem

Las tres clases no aparecen **por nombre de clase** en ningún
`analisis/PRUEBAS-DIENTES*.md`, pero eso no significa lo mismo para las tres:

- `FleetGuardTests` y `RevertGuardTests` son las clases de las pruebas que
  `PRUEBAS-DIENTES-PERSISTENCIA.md` auditó por nombre de prueba en el barrido del
  ítem 357: `F01`–`F20` en `:164-183` y `R05`–`R08` en `:193-196`. Las dieciocho
  filas de este informe que caen en esas dos clases vuelven a morder con la misma
  mutación que aquel barrido: el registro existe, el nombre de la clase no.
- `PrecisionLandingTests` sí estaba sin registro propio. El índice
  `AUDITORIAS-POR-MUTACION.md:49-53` le atribuye cinco filas a
  `PRUEBAS-DIENTES-CARRERA.md`, y ese informe no las tiene: los nombres
  `LandingRules_ReconoceSoloLasPatas`, `SinLaMejora_ElMultiplicadorEsNeutro` y
  `ConLaMejoraComprada_LaPataSufreMenosDanoEnElMismoEscenario` no aparecen en
  ningún otro archivo de `analisis/` fuera del índice. De las siete pruebas, tres
  no estaban citadas ni ahí: `ConLaMejora_ElMultiplicadorEscalaLaPata`,
  `ElDefaultDeLaTolerancia_EsNeutroSinTocarLaPropiedad` y
  `ConLaMejora_CrashSpeedEscalaLaUnicaPata`. Dos de los huecos que el índice
  declara (`SinLaMejora` no fija el default; falta `CrashSpeed`) ya están
  cerrados en el archivo actual: `:181` y `:205`.
- El origen de la cita fantasma se ve en `TODO.md:245`: el ítem 109 se cerró
  afirmando que las cinco pruebas de aterrizaje de precisión ya se habían
  auditado, sin dejar informe. El índice tomó esa afirmación como fila.

## Tabla

`línea prueba` es la línea del método en su archivo (`PersistenceGuardTests.cs`
para las dos suites de persistencia, `PrecisionLandingTests.cs` para la tercera).
`rama vigilada` es la rama del núcleo que la prueba mira.

| # | suite | prueba | línea prueba | rama vigilada (archivo:línea) | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | PrecisionLandingTests | `LandingRules_ReconoceSoloLasPatas` |:96 | `LandingRules.cs:31-32` categoría Utility y prefijo `landing_` | `LandingRules.cs:32` `StartsWith(...)` → `EndsWith(...)` | FALLÓ en `:98` (4 de 7: también `:123`, `:173`, `:218`) | muerde |
| 2 | PrecisionLandingTests | `LandingRules_ReconoceSoloLasPatas` |:96 | `LandingRules.cs:31` la categoría, sola | se borra la conjunción de categoría y queda sólo el prefijo | verde 7 de 7 sin la aserción; con la aserción FALLÓ en `:114` | muerde |
| 3 | PrecisionLandingTests | `LandingRules_ReconoceSoloLasPatas` |:96 | `LandingRules.cs:32` el prefijo, solo | `return definition.Category == PartCategory.Utility;` | verde 7 de 7 sin la aserción; con la aserción FALLÓ en `:106` | muerde |
| 4 | PrecisionLandingTests | `LandingRules_EscalaSoloLaToleranciaDeLasPatas` |:118 | `LandingRules.cs:49-50` la pata se escala | `? definition.CrashTolerance * multiplier` → `? definition.CrashTolerance` | FALLÓ en `:123` (también `:173`, `:218`) | muerde |
| 5 | PrecisionLandingTests | `LandingRules_EscalaSoloLaToleranciaDeLasPatas` |:118 | `LandingRules.cs:51` el resto no se escala | `: definition.CrashTolerance;` → `: definition.CrashTolerance * multiplier;` | FALLÓ en `:125` (también `:177`) | muerde |
| 6 | PrecisionLandingTests | `SinLaMejora_ElMultiplicadorEsNeutro` |:129 | `PrecisionLandingRules.cs:38-40` el ternario de la carrera | `: 1.0;` → `: ToleranceBoost;` | FALLÓ en `:134` (también `:173`) | muerde |
| 7 | PrecisionLandingTests | `ConLaMejora_ElMultiplicadorEscalaLaPata` |:138 | `PrecisionLandingRules.cs:38-39` la rama de la mejora comprada | `? ToleranceBoost` → `? 1.0` | FALLÓ en `:147` (también `:173`) | muerde |
| 8 | PrecisionLandingTests | `ConLaMejoraComprada_LaPataSufreMenosDanoEnElMismoEscenario` |:157 | `FlightSimulator.cs:951-952` el daño por pieza aplica el multiplicador | `part.Definition, LandingToleranceMultiplier)` → `part.Definition, 1.0)` | FALLÓ en `:173` | muerde |
| 9 | PrecisionLandingTests | `ElDefaultDeLaTolerancia_EsNeutroSinTocarLaPropiedad` |:181 | `FlightSimulator.cs:256` el default de la propiedad | `{ get; set; } = 1.0;` → `= 2.0;` | FALLÓ en `:197` (también `:214`) | muerde |
| 10 | PrecisionLandingTests | `ConLaMejora_CrashSpeedEscalaLaUnicaPata` |:205 | `FlightSimulator.cs:1089-1090` el mínimo de tolerancia de la nave | `p.Definition, LandingToleranceMultiplier)` → `p.Definition, 1.0)` | FALLÓ en `:218` | muerde |
| 11 | PrecisionLandingTests | `ConLaMejora_ElMultiplicadorEscalaLaPata` |:138 | `PrecisionLandingRules.cs:28` el valor de balance | `ToleranceBoost = 1.5;` → `= 2.0;` | verde 7 de 7 sin la aserción; con la aserción FALLÓ en `:153` | muerde |
| 12 | FleetGuardTests | `UnTextoVacio_SeRechazaComoFlotaVacia` |:168 | `FleetSave.cs:86-89` texto vacío | `if (string.IsNullOrWhiteSpace(json))` → `... && false)` | FALLÓ en `:172`: `String: "La flota guardada no es JSON valido."` | muerde |
| 13 | FleetGuardTests | `UnDocumentoSinFormaDeFlota_SeRechaza` |:176 | `FleetSave.cs:105-108` la raíz no es objeto | `if (root.ValueKind != JsonValueKind.Object)` → `... && false)` | FALLÓ en `:180`: sale `System.InvalidOperationException` | muerde |
| 14 | FleetGuardTests | `UnDocumentoSinFormaDeFlota_SeRechaza` |:176 | `FleetSave.cs:120` no hay ninguna de las dos formas | `throw new FleetSaveException(...formato...)` → `return new FleetSaveFile;` | FALLÓ en `:183`: `Assert.Throws Failure: No exception was thrown` | muerde |
| 15 | FleetGuardTests | `LaRestauracion_RechazaUnaFlotaSinListaYSinNaves` |:188 | `FleetSave.cs:133-136` lista nula al restaurar | `if (file.Vessels is null)` → `... && false)` | FALLÓ en `:190`: sale `System.NullReferenceException` | muerde |
| 16 | FleetGuardTests | `LaRestauracion_RechazaUnaFlotaSinListaYSinNaves` |:188 | `FleetSave.cs:138-141` cero naves al restaurar | `if (file.Vessels.Count == 0)` → `... && false)` | FALLÓ en `:194`: `No exception was thrown` | muerde |
| 17 | FleetGuardTests | `LaRestauracion_RechazaUnaNaveNula` |:200 | `FleetSave.cs:147-150` hueco en la lista al restaurar | `if (save is null)` → `... && false)` | FALLÓ en `:207`: `Not found: "nave vacia"` | muerde |
| 18 | FleetGuardTests | `LaRestauracion_EnvuelveElErrorDeUnaNave` |:211 | `FleetSave.cs:156-160` el error de una nave se envuelve | `catch (SaveGameException error)` → `... when (false)` | FALLÓ en `:218`: sale `SaveGameException` | muerde |
| 19 | FleetGuardTests | `UnaFlotaConVersionAnterior_SeRechaza` |:224 | `FleetSave.cs:182-186` la versión de flota es exactamente la actual | `if (version != CurrentVersion)` → `if (version > CurrentVersion)` | FALLÓ en `:232`: `No exception was thrown` | muerde |
| 20 | FleetGuardTests | `UnaFlotaConListaNula_SeRechaza` |:238 | `FleetSave.cs:203-206` lista nula en la forma con `Vessels` | `if (file.Vessels is null)` → `... && false)` | FALLÓ en `:240`: sale `System.NullReferenceException` | muerde |
| 21 | FleetGuardTests | `UnArchivoSueltoConVersionFueraDeRango_SeRechaza` |:247 | `FleetSave.cs:251-257` borde inferior del rango | `if (save.Version < FirstSupportedVersion \|\| save.Version > CurrentVersion)` → sólo el borde de arriba | FALLÓ en `:251`: `No exception was thrown` | muerde |
| 22 | FleetGuardTests | `UnArchivoSueltoConVersionFueraDeRango_SeRechaza` |:247 | `FleetSave.cs:251-257` borde superior del rango | se deja sólo `save.Version < FirstSupportedVersion` | FALLÓ en `:255`: `No exception was thrown` | muerde |
| 23 | FleetGuardTests | `UnaFlotaSinCampoDeVersion_SeLeeComoLaActual` |:261 | `FleetSave.cs:180` el fallback de versión al leer | `ReadVersion(root, CurrentVersion)` → `ReadVersion(root, 0)` | FALLÓ en `:269`: `FleetSaveException` desde `FleetSave.cs:184` | muerde |
| 24 | FleetGuardTests | `UnaVersionIlegible_SeRechaza` |:276 | `FleetSave.cs:271-274` versión que no es número | `throw new FleetSaveException(...ilegible...)` → `return fallback;` | FALLÓ en `:283`: `Not found: "ilegible"` | muerde |
| 25 | FleetGuardTests | `LaRestauracion_RechazaArgumentosNulos` |:287 | `FleetSave.cs:130` argumento nulo al restaurar | se comenta `ArgumentNullException.ThrowIfNull(file);` | FALLÓ en `:289`: sale `System.NullReferenceException` | muerde |
| 26 | RevertGuardTests | `UnPasoAntesDelCorte_LaToleranciaHabilitaElPunto` |:314 | `RevertStack.cs:101` la tolerancia de un paso en el corte | `ElapsedSeconds + Epsilon >= point.TotalSeconds` → sin `+ Epsilon` | FALLÓ en `:329`: `Assert.True Failure` | muerde |
| 27 | RevertGuardTests | `SinLanzamiento_VolverAlLanzamiento_SeRechaza` |:333 | `RevertStack.cs:113-116` sin foto no se revierte | `if (_launchJson is null)` → `... && false)` | FALLÓ en `:337`: sale `System.ArgumentNullException` | muerde |
| 28 | RevertGuardTests | `VolverAlLanzamiento_ReiniciaElTiempoTranscurrido` |:343 | `RevertStack.cs:122` el vuelo activo pasa a ser el restaurado | se comenta `_flight = restored;` | FALLÓ en `:356`: `Actual: 5 (rounded from 4,9999999999999902)` | muerde |
| 29 | RevertGuardTests | `RegistrarUnVueloNulo_SeRechaza` |:360 | `RevertStack.cs:74` vuelo nulo al registrar | se comenta `ArgumentNullException.ThrowIfNull(simulator);` | FALLÓ en `:362`: sale `System.NullReferenceException` | muerde |

`F2` y `F3` (`:13` y `:14`) son la misma prueba con dos entradas —raíz que no es
objeto y objeto sin forma—; cada mutación rompe una aserción distinta del mismo
cuerpo. `F10a` y `F10b` (`:21` y `:22`) son los dos bordes del mismo `if`.

## Equivalentes por dominio

**Ninguna.** En este barrido toda mutación que quedó verde tenía un estado
observable detrás; las tres se cerraron con aserción. La razón es que las tres
suites son de guardas: devuelven un tipo de excepción, un mensaje o un valor
concreto, y todo eso se ve desde la interfaz pública. La única rama que se
descarta por inalcanzable sigue siendo la del barrido anterior (`F12`, `F15`,
`R01`, `R03` en `PRUEBAS-DIENTES-PERSISTENCIA.md:205-207`), y no se repitió acá.

## Las tres que no caían y su aserción

| # | prueba | aserción agregada (archivo:línea) | por qué no caía | rojo con la misma mutación | veredicto |
|---|---|---|---|---|---|
| 2 | `LandingRules_ReconoceSoloLasPatas` | una pieza estructural con `Id = "landing_leg"` no es pata, `PrecisionLandingTests.cs:108-114` | ninguna pieza del catálogo lleva el prefijo `landing_` fuera de Utility (`PartCatalog.cs:558-560`), así que borrar la condición de categoría no cambiaba la respuesta de las tres piezas que la prueba miraba | FALLÓ en `:114`: `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 3 | `LandingRules_ReconoceSoloLasPatas` | el paracaídas (`Utility`, sin prefijo) no es pata, `PrecisionLandingTests.cs:106` | la prueba sólo miraba `capsule_small` (Command) y `fin_small` (Fin): ninguna de las dos es Utility, así que borrar la condición del prefijo dejaba las tres respuestas iguales | FALLÓ en `:106`: `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 11 | `ConLaMejora_ElMultiplicadorEscalaLaPata` | `Assert.Equal(1.5, PrecisionLandingRules.ToleranceMultiplier(career), 9)`, `PrecisionLandingTests.cs:153` | la prueba fijaba `assert equal` contra `PrecisionLandingRules.ToleranceBoost`, la constante que vigila: cambiar 1.5 por 2.0 movía los dos lados de la igualdad y las siete pruebas quedaban verdes (`ConLaMejora_CrashSpeedEscalaLaUnicaPata` asigna 1.5 a la propiedad a mano en `:216` y no pasa por la constante) | FALLÓ en `:153`: `Expected: 1,5 (rounded from 1,5)` / `Actual: 2 (rounded from 2)` | muerde |

Las tres aserciones usan un valor concreto —`"parachute_2x1"`, `"landing_leg"`
con `PartCategory.Structural`, `1.5`— y ninguna usa la constante o el catálogo
como espejo de sí mismo.

## Evidencia literal

Línea base de las tres clases juntas, antes de mutar:

`text
Correctas! - Con error:     0, Superado:    22, Omitido:     0, Total:    22, Duración: 129 ms - Ors.Core.Tests.dll (net8.0)
`

Resumen por mutación, con el total de su clase (7, 11 y 4 pruebas):

`text
# PrecisionLandingTests
P1a  Con error! - Con error:     4, Superado:     3, Omitido:     0, Total:     7
P1b  Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7   (sin la aserción)
P1c  Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7   (sin la aserción)
P2a  Con error! - Con error:     3, Superado:     4, Omitido:     0, Total:     7
P2b  Con error! - Con error:     2, Superado:     5, Omitido:     0, Total:     7
P3   Con error! - Con error:     2, Superado:     5, Omitido:     0, Total:     7
P4   Con error! - Con error:     2, Superado:     5, Omitido:     0, Total:     7
P5   Con error! - Con error:     1, Superado:     6, Omitido:     0, Total:     7
P6   Con error! - Con error:     2, Superado:     5, Omitido:     0, Total:     7
P7   Con error! - Con error:     1, Superado:     6, Omitido:     0, Total:     7
P8   Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7   (sin la aserción)

# FleetGuardTests
F1   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F2   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F3   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F4   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F5   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F6   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F7   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F8   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F9   Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F10a Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F10b Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F11  Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F12  Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11
F13  Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11

# RevertGuardTests
R1   Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4
R2   Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4
R3   Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4
R4   Con error! - Con error:     1, Superado:     3, Omitido:     0, Total:     4
`

Un rojo completo por suite, con la línea de la aserción:

`text
  Con error Ors.Core.Tests.PrecisionLandingTests.LandingRules_EscalaSoloLaToleranciaDeLasPatas [5 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 18,75 (rounded from 18,75)
  Actual:   12,5 (rounded from 12,5)
  Seguimiento de la pila:
     at Ors.Core.Tests.PrecisionLandingTests.LandingRules_EscalaSoloLaToleranciaDeLasPatas in...\tests\Ors.Core.Tests\PrecisionLandingTests.cs:line 123

  Con error Ors.Core.Tests.FleetGuardTests.UnaVersionIlegible_SeRechaza [3 ms]
  Mensaje de error:
   Assert.Contains Failure: Sub-string not found
  String:    "La flota guardada no es JSON valido."
  Not found: "ilegible"
  Seguimiento de la pila:
     at Ors.Core.Tests.FleetGuardTests.UnaVersionIlegible_SeRechaza in...\tests\Ors.Core.Tests\PersistenceGuardTests.cs:line 283

  Con error Ors.Core.Tests.RevertGuardTests.VolverAlLanzamiento_ReiniciaElTiempoTranscurrido [18 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
  Expected: 0 (rounded from 0)
  Actual:   5 (rounded from 4,9999999999999902)
  Seguimiento de la pila:
     at Ors.Core.Tests.RevertGuardTests.VolverAlLanzamiento_ReiniciaElTiempoTranscurrido in...\tests\Ors.Core.Tests\PersistenceGuardTests.cs:line 356
`

Cierre, sin mutaciones:

`text
dotnet test --filter (las tres clases)
  Correctas! - Con error:     0, Superado:    22, Omitido:     0, Total:    22, Duración: 58 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 1 s
`

## `src/` idéntico

`text
src, 91 archivos.cs, SHA-256 agregado al cerrar:                     DCBA4CBAC6BC57C2507E35B7B725F76F972CD16492A71B2741F7EDF94832B303
src, 91 archivos.cs, SHA-256 agregado tras recompilar:               DCBA4CBAC6BC57C2507E35B7B725F76F972CD16492A71B2741F7EDF94832B303
Ors.Core.dll antes de la recompilación completa:   980DE863448B96A884AA45D888D55C2AF17C476A36088BDA1C3CB6BE22737159
Ors.Core.dll después de la recompilación (-t:Rebuild): 980DE863448B96A884AA45D888D55C2AF17C476A36088BDA1C3CB6BE22737159
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 40
aplicaciones de mutación —las 29 filas más las repeticiones contra el archivo de
prueba ya corregido— compararon el SHA-256 del archivo mutado contra el contenido
leído antes de mutar: **40 de 40 sin aviso**. La recompilación completa desde cero
devuelve la misma DLL que quedó al cerrar, así que el binario no es de una fuente
mutada.

## Lo que estas suites no cubren

- `FleetSave.cs:72`, la guarda de argumento nulo de `ToJson(file)`, no la ejerce
  ninguna prueba de `FleetGuardTests`: la clase sólo pasa `null` a `Restore`.
- `FleetSave.cs:131`, el `ThrowIfNull(system)` de `Restore`, tampoco: la prueba
  de argumentos nulos pasa `null` en el primer parámetro.
- La tolerancia del corte largo de `RevertStack` (3 min) no tiene mutación
  propia acá; la cubre `RevertTests` con la guarda de los dos cortes
  (`R05` en `PRUEBAS-DIENTES-PERSISTENCIA.md:193`).

## Cierre del índice

`pwsh tools/cobertura-mutacion.ps1`, sin `-Actualizar`, al cerrar:

`text
   suites con auditoria: 100 / 103
   pruebas auditadas: 191 de 751 (25,4 %)
   veredictos (filas): muerde 239 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

El bloque de huecos abiertos, tal como lo imprime el script:

`text
<!-- inicio huecos abiertos -->
> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:
> sale de las filas de `analisis/PRUEBAS-DIENTES*.md` cuyo veredicto no es
Ninguna de las 41 filas flojas quedó abierta: todas tienen
corrección posterior o ítem cerrado. Ver el bloque siguiente.
<!-- fin huecos abiertos -->
`

Las tres suites que quedan sin auditoría son otras: `CareerEconomyGuardTests`
(5 pruebas), `CareerTests` (11) y `PersistenceGuardTests` (7). Este informe no
las toca.

## Key Learnings

- El nombre de la clase no es el registro: dieciocho de las veintinueve filas ya
  estaban auditadas en `PRUEBAS-DIENTES-PERSISTENCIA.md` bajo el nombre de la
  prueba, y la única suite sin registro real era la que el índice citaba con un
  informe que no la contiene (`AUDITORIAS-POR-MUTACION.md:49-53`).
- Una guarda de dos conjunciones se audita por mitades: `LandingRules.IsLandingGear`
  pasó de verde a rojo sólo cuando la prueba miró un `Utility` sin prefijo y una
  pieza con el prefijo en otra categoría. Con tres piezas elegidas por comodidad
  las dos mitades se podían borrar sin consecuencias.
- Un `assert equal` contra la constante que se vigila no fija el número: `1.5` de
  `ToleranceBoost` vivía sólo en el lado derecho de una igualdad consigo mismo y
  sobrevivió a valer 2.0 en las siete pruebas hasta que se escribió el literal.
