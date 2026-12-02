# Pruebas dientes del cluster de persistencia

Ítem 129. Auditoría por mutación del cluster de persistencia: una prueba por
suite, mutación mínima en `src/Ors.Core/Persistence/SaveGame.cs`, corrida
filtrada, restauración y verde de nuevo. Ninguna prueba se modificó.

Método por fila: (1) edición de una línea en producción, (2)
`dotnet test --filter "FullyQualifiedName=<prueba>"`, (3) restauración y verde.
La suite completa no se ejecutó.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|-------|--------|--------------------------|---------|-----------|
| 1 | SaveAllPartsTests | `GuardarCargarYGuardarOtraVez_ProduceLaMismaPartida` | `SaveGame.cs:468` `AddPart(definition, saved.GridX, saved.GridY, saved.Rotation)` → `..., 0)` (restauración) | `FALLÓ` en `SaveAllPartsTests.cs:255` | muerde |
| 2 | FleetSaveTests | `GuardarYCargar_ConservaElCuerpoCentralDeCadaNave` | `SaveGame.cs:357` `BodyCodeName = simulator.CurrentBody.CodeName` → `"Earth"` (escritura) | `FALLÓ` en `FleetSaveTests.cs:99` | muerde |
| 3 | IntegritySaveTests | `UnaPartidaViejaSinIntegridad_SeLeeIntacta` | `SaveGame.cs:74` `Integrity { get; set; } = 1.0` → `= 0.0` (default de restauración) | `FALLÓ` en `IntegritySaveTests.cs:57` | muerde |
| 4 | ResourceSaveTests | `GuardarYCargar_ConservaElMapaDeRecursos` | `SaveGame.cs:263` `ResourceCapacity(resource) <= 0.0 && amount <= 0.0` → `amount <= 0.0` (escritura) | `FALLÓ` en `ResourceSaveTests.cs:62` | muerde |
| 5 | BalloonSaveTests | `UnGloboAgotado_SeGuardaAgotadoYNoReviveAlCargar` | `SaveGame.cs:386` `IsBalloon(..) ? part.GasRemaining: null` → `IsBalloon(..) && part.GasRemaining > 0.0 ?...` (escritura) | `FALLÓ` en `BalloonSaveTests.cs:105` | muerde |
| 6 | PartStateSaveTests | `UnaCargaFueraDeRango_SeRecortaAlCargar` | `SaveGame.cs:330` `return System.Math.Clamp(power, 0.0, capacity)` → `return power` (restauración) | `FALLÓ` en `PartStateSaveTests.cs:206` | muerde |
| 7 | BaseSaveTests | `LaFlotaConservaElAnclajeDeCadaNave` | `SaveGame.cs:369` `IsAnchored = vessel.IsAnchored ? true: null` → `= true` (escritura) | `FALLÓ` en `BaseSaveTests.cs:188` | muerde |

Siete de siete muerden con la mutación elegida.

## Evidencia literal

`text
#1  at Ors.Core.Tests.SaveAllPartsTests.AssertMismaPartida(SaveGame esperada, SaveGame obtenida) in...\tests\Ors.Core.Tests\SaveAllPartsTests.cs:line 255
#2  Assert.Equal Failure: Strings differ
    Expected: "Moon"
    Actual:   "Earth"...\tests\Ors.Core.Tests\FleetSaveTests.cs:line 99
#3  Expected: 1
    Actual:   0...\tests\Ors.Core.Tests\IntegritySaveTests.cs:line 57
#4  Expected: 0 (rounded from 0)
    Actual:   18 (rounded from 18)...\tests\Ors.Core.Tests\ResourceSaveTests.cs:line 62
#5  Expected: 0 (rounded from 0)
    Actual:   90 (rounded from 90)...\tests\Ors.Core.Tests\BalloonSaveTests.cs:line 105
#6  Expected: 120 (rounded from 120)
    Actual:   999 (rounded from 999)...\tests\Ors.Core.Tests\PartStateSaveTests.cs:line 206
#7  Expected: 1
    Actual:   2...\tests\Ors.Core.Tests\BaseSaveTests.cs:line 188
`

Verde de partida y de cierre, sobre las siete pruebas juntas:

`text
Correctas! - Con error: 0, Superado: 7, Omitido: 0, Total: 7
`

Árbol idéntico antes y después (SHA-256 agregado de los `.cs` de `src/`):

`text
files=89  aggregate=07b1b022f49c19f7bdb0829e39d4804f415fe65bbaddfd0567bdb78bc37ec3f1
`

## Lo que no muerde

Un caso observado, en la prueba 1. La misma prueba con la mutación del lado de
la **escritura** (`SaveGame.cs:378`, `Rotation = part.Rotation` → `Rotation = 0`)
queda **`SIGUIÓ VERDE`**: la prueba compara dos partidas que produce el mismo
código mutado, así que un defecto de escritura se cancela consigo mismo.

Aserción que falta: comparar contra una partida escrita con anterioridad —o
contra los valores del simulador original—, por ejemplo
`Assert.Equal(original.Parts[i].Rotation, Deserialize(ToJson(Capture(...))).Vessel.Parts[i].Rotation)`.
Hoy esa garantía la sostiene `LasPiezasDelCatalogo_VuelvenTodasTrasGuardarYCargar`
(`SaveAllPartsTests.cs:135`), no la prueba de idempotencia.

## Key Learnings

- Siete de siete muerden: el cluster tiene dientes con la mutación correcta; los
  huecos aparecen al elegir el lado equivocado del par.
- Una prueba de idempotencia sólo vigila la restauración: mutar la escritura
  deja el veredicto verde porque ambos guardados comparten el defecto.
- Los valores que se confunden con ausencia (integridad 1.0, gas 0.0, recurso
  0.0) son justo donde las pruebas fijan la regla más fina y más frágil.

## Corrección del 29/11/2026 (padre)

La aserción que este informe pedía para la prueba 1 **ya existe**: SaveAllPartsTests.LaPartidaGuardada_GuardaElEstadoQueTieneElMundo (`tests/Ors.Core.Tests/SaveAllPartsTests.cs:239`) compara el archivo leído contra el mundo de origen —vuelo, nave y quince campos por pieza—, no contra un segundo guardado.

Muerde con dos mutaciones de escritura distintas: `Rotation = 0` en `SaveGame.cs:378` falla en `:313`, y `Power` escrito como 0 falla en `:337`. La prueba de idempotencia sigue sin detectarlas, como este informe anticipó, y se conserva porque su objeto es otro.

## Ítem 357 — barrido de guardas de la persistencia

El 129 auditó una mutación por suite. Este barrido toma las **59 guardas** de
`SaveGame`, `FleetSave` y `RevertStack` —qué validan y qué devuelven al fallar— y
las muta una por una con el `--filter` de persistencia completo. **23 muerden con
la suite original, 25 no caían y 11 son equivalentes.** De las 25, dos son la
misma guarda de argumento nulo; **22 aserciones nuevas** (`PersistenceGuardTests.cs`)
las cierran y la misma mutación vuelve a rojo. `src/` no cambió neto.

`text
status: completed
summary: Inventario y mutación de las 59 guardas de SaveGame, FleetSave y RevertStack; 23 muerden, 11 son equivalentes y 25 no caían, cerradas con 22 pruebas nuevas que la misma mutación pone en rojo.
files_changed:
  - tests/Ors.Core.Tests/PersistenceGuardTests.cs: nuevo; 22 pruebas para las guardas que no caían
  - analisis/PRUEBAS-DIENTES-PERSISTENCIA.md: esta sección
evidencia:
  - dotnet test (persistencia, línea base): "Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54"
  - dotnet test (persistencia, cierre): "Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76"
  - dotnet test (suite completa, cierre): "Correctas! - Con error:     0, Superado:   740, Omitido:     0, Total:   740"
  - SaveGame.cs:424: la guarda de versión tiene dos bordes; la base solo probaba el de arriba (PersistenceTests.cs:229)
  - FleetSave.cs:133 y:138: la restauración repetía las guardas de lista y de cantidad que ReadFleetFile ya hacía, sin prueba propia
  - RevertStack.cs:101: "ElapsedSeconds + Epsilon >= point.TotalSeconds" no tenía prueba en el borde
mutation:
  - las 59 del plan, con su rojo en la tabla de abajo
risks:
  - El conteo de cierre es 740 y no 718: las 22 pruebas nuevas son la aserción mínima que pidió el ítem.
  - El agregado de src no se midió antes de la primera mutación; la identidad se sostiene por la comparación SHA-256 de cada archivo en las 59 restauraciones.
  - El script del barrido queda fuera del árbol, en %LOCALAPPDATA%\Temp\opencode\ors357\ (mutate.ps1, plan.txt, runs.log).
`

### Guardas de `SaveGame.cs`

Cada fila muta una sola guarda. «Falla en» cita la prueba y la línea de la
aserción que se rompe.

| # | guarda (archivo:línea) | qué valida y qué devuelve al fallar | mutación | corrida | veredicto |
|---|---|---|---|---|---|
| S01 | `SaveGame.cs:414-417` | el texto no es JSON → `SaveGameException` «no es JSON valido» | `catch (JsonException error) when (false)` (deja de traducir) | FALLÓ en `PersistenceTests.cs:181`: `Assert.Throws Failure: Exception type was not an exact match` (sale `JsonException` de `SaveGame.cs:412`) | muerde |
| S02 | `SaveGame.cs:419-422` | la partida es nula → «esta vacia» | `if (save is null && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| S03 | `SaveGame.cs:424-428` borde inferior | `Version < FirstSupportedVersion` → «no soportada» | `if (save.Version > CurrentVersion)` | verde 54 → **no caía** | hueco → aserción nueva |
| S04 | `SaveGame.cs:424-428` borde superior | `Version > CurrentVersion` → «no soportada» | `if (save.Version < FirstSupportedVersion)` | FALLÓ en `PersistenceTests.cs:229`: `Assert.Throws Failure: No exception was thrown` | muerde |
| S05 | `SaveGame.cs:430-431` | el cuerpo guardado no existe → nombra el cuerpo | `?? system.Require("Earth")` | FALLÓ en `PersistenceTests.cs:198`: `Assert.Throws Failure: No exception was thrown` | muerde |
| S06 | `SaveGame.cs:433-436` | no hay nave → «no tiene nave» | `if (save.Vessel is null && false)` | FALLÓ en `PersistenceTests.cs:239`: `Exception type was not an exact match` (NRE en `SaveGame.cs:438`) | muerde |
| S07 | `SaveGame.cs:438-441` | no hay lista de piezas → «no tiene lista de piezas» | `if (save.Vessel.Parts is null && false)` | FALLÓ en `PersistenceTests.cs:250`: `Exception type was not an exact match` (NRE en `SaveGame.cs:445`) | muerde |
| S08 | `SaveGame.cs:447-450` | un hueco en la lista → «tiene una pieza vacia» | `if (saved is null && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| S09 | `SaveGame.cs:452-455` | identificador vacío → «sin identificador» | `if (string.IsNullOrWhiteSpace(...) && false)` | FALLÓ en `PersistenceTests.cs:261`: `Exception type was not an exact match` (`ArgumentNullException` de `PartCatalog.cs:49`) | muerde |
| S10 | `SaveGame.cs:458-466` | la pieza no está en el catálogo → la nombra | `catch (KeyNotFoundException error) when (false)` | FALLÓ en `PersistenceTests.cs:218`: `Exception type was not an exact match` (`KeyNotFoundException` de `PartCatalog.cs:52`) | muerde |
| S11 | `SaveGame.cs:474-478` | el recurso no existe → lo nombra | `if (!TryParseResource(...) && false)` | FALLÓ en `ResourceSaveTests.cs:113`: `Assert.Throws Failure: No exception was thrown` | muerde |
| S12 | `SaveGame.cs:236-245` | la clave se compara por nombre ordinal: «0» no es un recurso | `\|\| int.TryParse(name, out _)` en la comparación | verde 54 → **no caía** | hueco → aserción nueva |
| S13 | `SaveGame.cs:280-284` | cantidad no finita → la nombra | `if (!double.IsFinite(amount) && false)` | verde 54 y 76 | **equivalente** |
| S14 | `SaveGame.cs:286-290` | cantidad negativa → «negativa» | `if (amount < 0.0 && false)` | FALLÓ en `ResourceSaveTests.cs:139`: `Assert.Throws Failure: No exception was thrown` | muerde |
| S15 | `SaveGame.cs:484-489` | partida v1: el combustible sale del escalar heredado | `part.Fuel = 0.0;` | FALLÓ en `ResourceSaveTests.cs:92`: `Values are not within 9 decimal places` | muerde |
| S16 | `SaveGame.cs:39-40` | el alias `Fuel` no lee el mapa ausente de una v1 | `Resources.TryGetValue(...)` sin la guarda de nulo | FALLÓ en `PartStateSaveTests.cs:155` (y `:89`, `:160`): `NullReferenceException` en `SaveGame.cs:40` | muerde |
| S17 | `SaveGame.cs:300-304` | reserva de gas no finita → la rechaza | `if (!double.IsFinite(gas) && false)` | verde 54 y 76 | **equivalente** |
| S18 | `SaveGame.cs:306-310` | reserva de gas negativa → «gas negativa» | `if (gas < 0.0 && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| S19 | `SaveGame.cs:324-328` | carga eléctrica no finita → la rechaza | `if (!double.IsFinite(power) && false)` | verde 54 y 76 | **equivalente** |
| S20 | `SaveGame.cs:330` | carga fuera de rango → recorta a `[0, capacidad]` | `return power;` | FALLÓ en `PartStateSaveTests.cs:206`: `Values are not within 9 decimal places` | muerde |
| S21 | `SaveGame.cs:340-344` | ángulo de cardán no finito → lo rechaza | `if (!double.IsFinite(angle) && false)` | verde 54 y 76 | **equivalente** |
| S22 | `SaveGame.cs:346` | ángulo fuera de rango → recorta a `[-rango, rango]` | `return angle;` | verde 54 → **no caía** | hueco → aserción nueva |
| S23 | `SaveGame.cs:539-541` | modo desconocido → `FlightMode.Physics` | `: FlightMode.Landed;` | verde 54 → **no caía** | hueco → aserción nueva |
| S24 | `SaveGame.cs:500-504` | campo de gas ausente → reserva del constructor | `double gas = saved.GasRemaining ?? 0.0;` sin el `if` | FALLÓ en `BalloonSaveTests.cs:86` y `SaveAllPartsTests.cs:209` | muerde |
| S25 | `SaveGame.cs:508` | `BalloonVented` ausente → globo inflado | `?? true` | FALLÓ en `BalloonSaveTests.cs:87`, `SaveAllPartsTests.cs:210` y `:169` | muerde |
| S26 | `SaveGame.cs:512-515` | `Power` ausente → valor del constructor | `double power = saved.Power ?? 0.0;` sin el `if` | FALLÓ en `PartStateSaveTests.cs:159` | muerde |
| S27 | `SaveGame.cs:517-520` | `GimbalOn` ausente → valor del constructor | `part.GimbalOn = saved.GimbalOn ?? false;` | FALLÓ en `PartStateSaveTests.cs:162` | muerde |
| S28 | `SaveGame.cs:522-525` | `GimbalAngle` ausente → valor del constructor | `double gimbalAngle = saved.GimbalAngle ?? 0.0;` sin el `if` | verde 54 y 76 | **equivalente** |
| S29 | `SaveGame.cs:534` | anclaje ausente → nave sin anclar | `?? true` | FALLÓ en `BaseSaveTests.cs:163` y `:195` | muerde |
| S30 | `SaveGame.cs:563` | no reanclar al mismo cuerpo | `if (contenedor is not null)` sin `!ReferenceEquals` | verde 54 y 76 | **equivalente** |
| S31 | `SaveGame.cs:558-566` | el cuerpo guardado ya no contiene la nave → sube al ancestro | se quita el bloque de reanclaje | FALLÓ en `SaveSphereOfInfluenceTests.cs:82`: `la nave se movio... m al cargar` | muerde |

### Guardas de `FleetSave.cs`

| # | guarda (archivo:línea) | qué valida y qué devuelve al fallar | mutación | corrida | veredicto |
|---|---|---|---|---|---|
| F01 | `FleetSave.cs:86-89` | texto vacío → «La flota guardada esta vacia» | `if (string.IsNullOrWhiteSpace(json) && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| F02 | `FleetSave.cs:92-99` | no es JSON → `FleetSaveException` | se quita el `try/catch` de `JsonDocument.Parse` | FALLÓ en `FleetSaveTests.cs:152`: `Exception type was not an exact match` (sale `JsonException` de `FleetSave.cs:92`) | muerde |
| F03 | `FleetSave.cs:105-108` | la raíz no es objeto → «no tiene un formato reconocido» | `if (root.ValueKind != JsonValueKind.Object && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| F04 | `FleetSave.cs:110-113` | forma actual: tiene `Vessels` | `TryGetProperty("Naves",...)` | FALLÓ en 7 pruebas; `BaseSaveTests.cs:191` y `FleetSaveTests.cs:95`: `FleetSaveException` en `FleetSave.cs:120` | muerde |
| F05 | `FleetSave.cs:115-118` | forma anterior: tiene `BodyCodeName` | `TryGetProperty("Cuerpo",...)` | FALLÓ en `FleetCompatibilityTests.cs:42` y `FleetSaveTests.cs:139`: `FleetSaveException` en `FleetSave.cs:120` | muerde |
| F06 | `FleetSave.cs:120` | ni una forma ni la otra → «formato no reconocido» | `return new FleetSaveFile { Vessels = { new } };` | verde 54 → **no caía** | hueco → aserción nueva |
| F07 | `FleetSave.cs:133-136` | al restaurar, lista nula → «no tiene lista de naves» | se quita la guarda | verde 54 → **no caía** | hueco → aserción nueva |
| F08 | `FleetSave.cs:138-141` | al restaurar, cero naves → «no tiene naves» | se quita la guarda | verde 54 → **no caía** | hueco → aserción nueva |
| F09 | `FleetSave.cs:147-150` | al restaurar, hueco en la lista → «tiene una nave vacia» | se quita la guarda | verde 54 → **no caía** | hueco → aserción nueva |
| F10 | `FleetSave.cs:152-160` | el fallo de una nave se envuelve como `FleetSaveException` | `catch (SaveGameException) { throw; }` | verde 54 → **no caía** | hueco → aserción nueva |
| F11 | `FleetSave.cs:182-186` | la versión de flota es exactamente la actual | `if (version > CurrentVersion)` | verde 54 → **no caía** | hueco → aserción nueva |
| F12 | `FleetSave.cs:198-201` | el archivo deserializado no es nulo | `if (file is null && false)` | verde 54 y 76 | **equivalente** |
| F13 | `FleetSave.cs:203-206` | en la forma actual, lista nula → «no tiene lista» | se quita la guarda | verde 54 → **no caía** | hueco → aserción nueva |
| F14 | `FleetSave.cs:213-219` | hueco en la lista → «tiene una nave vacia» | se quita el `foreach` de control | FALLÓ en `FleetSaveTests.cs:165`: `Assert.Throws Failure: No exception was thrown` | muerde |
| F15 | `FleetSave.cs:243-246` | el archivo suelto deserializado no es nulo | se quita la guarda | verde 54 y 76 | **equivalente** |
| F16 | `FleetSave.cs:251-257` borde inferior | `Version < FirstSupportedVersion` → «no soportada» | `if (save.Version > CurrentVersion)` | verde 54 → **no caía** | hueco → aserción nueva |
| F17 | `FleetSave.cs:251-257` borde superior | `Version > CurrentVersion` → «no soportada» | `if (save.Version < FirstSupportedVersion)` | verde 54 → **no caía** | hueco → aserción nueva |
| F18 | `FleetSave.cs:180` + `:264-269` | sin campo `Version` → la versión actual | `ReadVersion(root, 0)` | verde 54 → **no caía** | hueco → aserción nueva |
| F19 | `FleetSave.cs:271-274` | versión que no es número → «version ilegible» | `return fallback;` | verde 54 → **no caía** | hueco → aserción nueva |
| F20 | `FleetSave.cs:130-131` | argumento nulo → `ArgumentNullException` | se quitan los dos `ThrowIfNull` | verde 54 → **no caía** | hueco → aserción nueva |

### Guardas de `RevertStack.cs`

| # | guarda (archivo:línea) | qué valida y qué devuelve al fallar | mutación | corrida | veredicto |
|---|---|---|---|---|---|
| R01 | `RevertStack.cs:57` | hay foto → `CanRevertToLaunch` | `=> _flight is not null;` | verde 54 y 76 | **equivalente** |
| R02 | `RevertStack.cs:63-64` | tiempo transcurrido nunca negativo (`Max(0, …)`) | se quita el `Max` | verde 54 y 76 | **equivalente** |
| R03 | `RevertStack.cs:91-94` | sin foto y sin vuelo → `false` | `if (_flight is null)` (sin la foto) | verde 54 y 76 | **equivalente** |
| R04 | `RevertStack.cs:96-99` | sólo existen 30 s y 3 min | se quita el bloque | FALLÓ en `RevertTests.cs:97`: `Assert.False Failure` | muerde |
| R05 | `RevertStack.cs:101` | tolerancia de un paso en el corte (`+ Epsilon`) | `return ElapsedSeconds >= point.TotalSeconds;` | verde 54 → **no caía** | hueco → aserción nueva |
| R06 | `RevertStack.cs:113-116` | sin foto → `InvalidOperationException` | `if (_launchJson is null && false)` | verde 54 → **no caía** | hueco → aserción nueva |
| R07 | `RevertStack.cs:122` | el vuelo activo pasa a ser el restaurado | se quita `_flight = restored;` | verde 54 → **no caía** | hueco → aserción nueva |
| R08 | `RevertStack.cs:74` | vuelo nulo → `ArgumentNullException` | se quita el `ThrowIfNull` | verde 54 → **no caía** | hueco → aserción nueva |

### Las 11 equivalentes

| # | guarda | por qué no hay estado que observar |
|---|---|---|
| S13, S17, S19, S21 | `SaveGame.cs:280`, `:300`, `:324`, `:340` (no finitos) | JSON no puede expresar `NaN` ni `±Infinity`: `System.Text.Json` rechaza el archivo antes de llegar a la guarda. Lo declara `ResourceSaveTests.cs:120-123`. La guarda sólo protege objetos armados en memoria, que ninguna ruta pública construye. |
| S28 | `SaveGame.cs:522-525` | `saved.GimbalAngle ?? 0.0` deja el mismo estado que el valor por defecto del constructor: no hay diferencia observable entre ramificar y no ramificar. |
| S30 | `SaveGame.cs:563` | reanclar al cuerpo guardado recalcula `posición + cuerpo − cuerpo` y `velocidad + cuerpo − cuerpo` (`FlightSimulator.EnterSphereOfInfluence`): el mismo estado. Ya estaba medido en `PRUEBAS-DIENTES-CARGA.md:36-43`. |
| F12 | `FleetSave.cs:198-201` | inalcanzable: la raíz ya se comprobó objeto con `Vessels`, y deserializar un objeto nunca devuelve nulo. |
| F15 | `FleetSave.cs:243-246` | inalcanzable por la misma razón, con `BodyCodeName` en la raíz. |
| R01, R03 | `RevertStack.cs:57`, `:91` | `_launchJson` y `_flight` se escriben juntos (`:76-78`) y `RevertToLaunch` exige la foto antes de tocar el vuelo (`:113-122`): no hay estado alcanzable con uno solo de los dos en nulo. |
| R02 | `RevertStack.cs:63-64` | el único escritor del vuelo después de la foto es el vuelo restaurado, cuyo `Time` es `_launchTime`: el transcurrido no puede ser negativo. |

### Las 25 que no caían: aserción mínima y rojo con la misma mutación

Cada aserción vive en `tests/Ors.Core.Tests/PersistenceGuardTests.cs`.

| # | prueba nueva (archivo:línea) | aserción mínima | rojo con la misma mutación |
|---|---|---|---|
| S02 | `UnaPartidaNula_SeRechazaComoVacia` `:27` | `Load("null")` lanza `SaveGameException` con «vacia» | `Exception type was not an exact match` en `:27`; `NullReferenceException` en `SaveGame.cs:424` |
| S03 | `UnaVersionPorDebajoDeLaPrimera_SeRechaza` `:45` | `Version: 0` lanza con «no soportada» | `Assert.Throws Failure: No exception was thrown` en `:45` |
| S08 | `UnaPiezaNula_SeRechazaComoVacia` `:63` | `"Parts": [ null ]` lanza con «vacia» | `Exception type was not an exact match` en `:63` (`SaveGame.cs:452`) |
| S12 | `UnaClaveDeRecursoNumerica_SeRechaza` `:84` | `"Resources": { "0": 1.0 }` lanza con «recurso '0'» | `Assert.Throws Failure: No exception was thrown` en `:84` |
| S18 | `UnaReservaDeGasNegativa_SeRechaza` `:103` | `GasRemaining: -5` lanza con «gas negativa» | `Assert.Throws Failure: No exception was thrown` en `:103` |
| S22 | `UnAnguloDeVectorizacionFueraDeRango_SeRecorta` `:130` | `GimbalAngle: 99` vuelve recortado a `GimbalRange` | `Values are not within 9 decimal places` en `:130` |
| S23 | `UnModoDeVueloDesconocido_SeLeeComoFisica` `:151` | `Mode: "Teletransporte"` → `FlightMode.Physics` | `Assert.Equal Failure: Values differ` en `:151` |
| F01 | `UnTextoVacio_SeRechazaComoFlotaVacia` `:172` | `FromJson("   ")` → «vacia» | `Assert.Contains Failure: Sub-string not found` en `:172` |
| F03 | `UnDocumentoSinFormaDeFlota_SeRechaza` `:180` | raíz `[1, 2]` → «formato» | `Exception type was not an exact match` en `:180` (`FleetSave.cs:110`) |
| F06 | `UnDocumentoSinFormaDeFlota_SeRechaza` `:183` | `{ "Foo": 1 }` → «formato» | `Assert.Throws Failure: No exception was thrown` en `:183` |
| F07 | `LaRestauracion_RechazaUnaFlotaSinListaYSinNaves` `:190` | `Vessels = null` → «lista de naves» | `Exception type was not an exact match` en `:190` (`FleetSave.cs:133`) |
| F08 | `LaRestauracion_RechazaUnaFlotaSinListaYSinNaves` `:194` | flota vacía → «naves» | `Assert.Throws Failure: No exception was thrown` en `:194` |
| F09 | `LaRestauracion_RechazaUnaNaveNula` `:207` | `Vessels = { null }` → «nave vacia» | `Assert.Contains Failure: Sub-string not found` en `:207` |
| F10 | `LaRestauracion_EnvuelveElErrorDeUnaNave` `:218` | cuerpo inexistente → `FleetSaveException` «No se pudo reconstruir» | `Exception type was not an exact match` en `:218` (sale `SaveGameException`) |
| F11 | `UnaFlotaConVersionAnterior_SeRechaza` `:232` | `Version: 1` con `Vessels` → «no soportada» | `Assert.Throws Failure: No exception was thrown` en `:232` |
| F13 | `UnaFlotaConListaNula_SeRechaza` `:240` | `"Vessels": null` → «lista de naves» | `Exception type was not an exact match` en `:240` (`FleetSave.cs:203`) |
| F16 | `UnArchivoSueltoConVersionFueraDeRango_SeRechaza` `:251` | suelto con `Version: 0` → «no soportada» | `Assert.Throws Failure: No exception was thrown` en `:251` |
| F17 | `UnArchivoSueltoConVersionFueraDeRango_SeRechaza` `:255` | suelto con `Version: 99` → «99» | `Assert.Throws Failure: No exception was thrown` en `:255` |
| F18 | `UnaFlotaSinCampoDeVersion_SeLeeComoLaActual` `:269` | sin `Version` se lee como la actual | `FleetSaveException` en `FleetSave.cs:184` desde `:269` |
| F19 | `UnaVersionIlegible_SeRechaza` `:283` | `"Version": "dos"` → «ilegible» | `Assert.Contains Failure: Sub-string not found` en `:283` |
| F20 | `LaRestauracion_RechazaArgumentosNulos` `:289` | `Restore(null)` → `ArgumentNullException` | `Exception type was not an exact match` en `:289` (`FleetSave.cs:132`) |
| R05 | `UnPasoAntesDelCorte_LaToleranciaHabilitaElPunto` `:329` | un instante `1e-9` antes de 30 s habilita el corte | `Assert.True Failure` en `:329` |
| R06 | `SinLanzamiento_VolverAlLanzamiento_SeRechaza` `:337` | sin foto → `InvalidOperationException` con «lanzamiento» | `Exception type was not an exact match` en `:337` (sale `ArgumentNullException` de `SaveGame.cs:412`) |
| R07 | `VolverAlLanzamiento_ReiniciaElTiempoTranscurrido` `:356` | tras revertir, `ElapsedSeconds` es 0 | `Values are not within 6 decimal places` en `:356` (5 s del vuelo abandonado) |
| R08 | `RegistrarUnVueloNulo_SeRechaza` `:362` | `BeginFlight(null)` → `ArgumentNullException` | `Exception type was not an exact match` en `:362` (NRE en `SaveGame.cs:352`) |

`F03/F06`, `F07/F08` y `F16/F17` comparten método: son la misma guarda con dos
entradas y cada mutación rompe una aserción distinta del mismo cuerpo.

### Evidencia literal

`text
línea base, filtro de persistencia (11 clases), antes de mutar:
  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54, Duración: 1 s

# las 23 que ya mordían, con la suite de 54 (una línea por mutación)
S01  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S04  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S05  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S06  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S07  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S09  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S10  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S11  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S14  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S15  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S16  Con error! - Con error:     3, Superado:    51, Omitido:     0, Total:    54
S20  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S24  Con error! - Con error:     2, Superado:    52, Omitido:     0, Total:    54
S25  Con error! - Con error:     3, Superado:    51, Omitido:     0, Total:    54
S26  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S27  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
S29  Con error! - Con error:     2, Superado:    52, Omitido:     0, Total:    54
S31  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
F02  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
F04  Con error! - Con error:     7, Superado:    47, Omitido:     0, Total:    54
F05  Con error! - Con error:     2, Superado:    52, Omitido:     0, Total:    54
F14  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54
R04  Con error! - Con error:     1, Superado:    53, Omitido:     0, Total:    54

# las 25 que no caían, antes de escribir la aserción
S02  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S03  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S08  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S12  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S18  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S22  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
S23  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F01  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F03  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F06  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F07  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F08  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F09  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F10  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F11  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F13  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F16  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F17  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F18  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F19  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
F20  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
R05  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
R06  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
R07  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54
R08  Correctas! - Con error:     0, Superado:    54, Omitido:     0, Total:    54

# las mismas 25, con PersistenceGuardTests.cs escrito (76 pruebas)
S02  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S03  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S08  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S12  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S18  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S22  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
S23  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F01  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F03  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F06  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F07  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F08  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F09  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F10  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F11  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F13  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F16  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F17  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F18  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F19  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
F20  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
R05  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
R06  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
R07  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76
R08  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76

# las 11 equivalentes, con las 76 pruebas escritas: siguen verdes
S13  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
S17  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
S19  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
S21  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
S28  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
S30  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
F12  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
F15  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
R01  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
R02  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76
R03  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76

# cierre, sin mutaciones
dotnet test --filter (persistencia)
  Correctas! - Con error:     0, Superado:    76, Omitido:     0, Total:    76, Duración: 466 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   740, Omitido:     0, Total:   740, Duración: 16 s
`

Un ejemplo completo de rojo, para mostrar la forma que tienen los de arriba:

`text
  Con error Ors.Core.Tests.PersistenceGuardTests.UnaReservaDeGasNegativa_SeRechaza [30 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
  Seguimiento de la pila:
     at Ors.Core.Tests.PersistenceGuardTests.UnaReservaDeGasNegativa_SeRechaza in...\PersistenceGuardTests.cs:line 103
  Con error! - Con error:     1, Superado:    75, Omitido:     0, Total:    76, Duración: 931 ms
`

### `src/` idéntico

`text
src, 91 archivos.cs, SHA-256 agregado al cerrar:                    977120B3E627A5F5CE1A4A6D96366F08EBAA949436B8C7FDCFE77D0224710991
src, 91 archivos.cs, SHA-256 agregado tras recompilar (mismo valor): 977120B3E627A5F5CE1A4A6D96366F08EBAA949436B8C7FDCFE77D0224710991
Ors.Core.dll antes de la recompilación completa:   BEB61F769A7CF5E08434188CD5E80CFFBDBB3CF1BF03EE1321B72E3A997DFBF7
Ors.Core.dll después de la recompilación (-t:Rebuild): BEB61F769A7CF5E08434188CD5E80CFFBDBB3CF1BF03EE1321B72E3A997DFBF7
`

Las 59 corridas restauraron el archivo mutado y compararon su SHA-256 con el
contenido leído antes de mutar: **59 de 59 sin aviso**. La recompilación completa
desde cero devuelve la misma DLL que el cierre del barrido, así que el binario
que quedó no es de una fuente mutada. Los tres `.cs` generados bajo
`src/Ors.Core/obj/Debug/net8.0` quedan fuera del agregado: son salida de
compilación.

### Key Learnings

- El barrido por guarda encuentra lo que la mutación por suite no: 25 de 59
  guardas no tenían prueba, y la mitad de ellas son bordes del **mismo `if`** que
  la suite ya probaba por el otro lado (versión, recurso, gas).
- La guarda que más se repite sin prueba es la de **argumento y hueco de lista**:
  siete `ThrowIfNull` y tres `is null` en la lista se ven como ruido defensivo y
  no como regla, aunque cambien el tipo de excepción que ve quien carga.
- Una mutación que sólo puede hacer daño con un `NaN` no se puede matar desde
  JSON: el lector falla antes. Esas guardas se declaran equivalentes en vez de
  inventarles una prueba que simule un estado que el formato no produce.
