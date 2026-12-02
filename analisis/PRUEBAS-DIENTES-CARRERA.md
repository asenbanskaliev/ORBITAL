# Pruebas dientes de economía y carrera

Ítem 366. Auditoría por mutación de `CareerRules` y `UpgradeTree`, de las puertas
de dinero de `CareerState` que esas dos usan, y de `FlightIncome`, que quedó
inventariado sin mutar porque vive en `game/`. La suite filtrada es la de carrera
y economía: `CareerTests`, `NewPartsCareerTests` y `UpgradeTests`.

Método por fila: (1) una edición de una línea en `src/Ors.Core/Career`, (2)
`dotnet test --filter "FullyQualifiedName~CareerTests|FullyQualifiedName~UpgradeTests"`,
(3) restauración byte a byte del archivo y SHA-256 del archivo igual al de antes
de mutar. Cuarenta y una mutaciones: **29 muerden con la suite original, 6 son
equivalentes por dominio y 6 no caían**; las seis las cierra
`tests/Ors.Core.Tests/CareerEconomyGuardTests.cs`, y la misma mutación vuelve a
rojo. La suite completa pasa de 741 a 746.

## Tabla

«Falla en» cita la prueba y la línea de la aserción que se rompe. Las filas con
«verde 20» se corrieron con la suite original; las que citan
`CareerEconomyGuardTests` se corrieron después de escribir la aserción que les
faltaba.

### `CareerRules.cs`

| # | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|
| C01 | `CareerRules.cs:120` precio = base de categoría + masa | `BasePrice(...) + MassPriceFactor * DryMass` → `-` | `Con error: 4` | `NewPartsCareerTests.cs:64`: `Expected: 420 / Actual: 380` | muerde |
| C02 | `CareerRules.cs:60` factor de masa 10,0 créditos por tonelada | `10.0` → `9.0` | `Con error: 4` | `NewPartsCareerTests.cs:64`: `Expected: 420 / Actual: 418` | muerde |
| C03 | `CareerRules.cs:121` precio redondeado al entero, medio lejos de cero | `(int)System.Math.Round(raw, AwayFromZero)` → `(int)raw` | `Con error: 2` | `CareerTests.cs:203` y `:234`: `Expected: 196 / Actual: 195` | muerde |
| C04 | `CareerRules.cs:150` una pieza ya desbloqueada no se recompra | `if (career.IsUnlocked(part.Id))` → `if (false)` | `Con error: 2` | `CareerTests.cs:161` (`Assert.False Failure`), `:124` | muerde |
| C05 | `CareerRules.cs:158` la pieza de una mejora no se compra suelta | `if (upgrade is not null)` → `if (upgrade is null)` | `Con error: 9` | `NullReferenceException` en `CareerRules.cs:160` | muerde |
| C06 | `CareerRules.cs:166` la compra descuenta y sólo si alcanza | `if (!career.TrySpend(price))` → `if (career.TrySpend(price))` | `Con error: 8` | `CareerTests.cs:84`: `Assert.True Failure` | muerde |
| C07 | `CareerRules.cs:206` el premio promedia las piezas que la carrera no trae | se quita el `!` de `!starter.IsUnlocked` | `Con error: 2` | `CareerTests.cs:202`: `Expected: 196 / Actual: 250` | muerde |
| C08 | `CareerRules.cs:209` catálogo sin piezas pagables → premio cero | `payable.Length == 0` → `!= 0` | `Con error: 2` | `CareerTests.cs:202`: `Expected: 196 / Actual: 0` | muerde |
| C09 | `CareerRules.cs:215` el premio es un promedio, no una suma | `payable.Average(...)` → `payable.Sum(...)` | `Con error: 2` | `CareerTests.cs:202`: `Expected: 196 / Actual: 4888` | muerde |
| C10 | `CareerRules.cs:216` redondeo del premio, medio lejos de cero | `MidpointRounding.AwayFromZero` → `ToZero` | `Con error: 1` | `CareerTests.cs:202`: `Expected: 196 / Actual: 195` | muerde |
| C11 | `CareerRules.cs:229` el premio tiene que ser positivo | `amount <= 0` → `amount < 0` | verde 20 → **no caía** | hueco, ver H1 | hueco → aserción nueva |
| C12 | `CareerRules.cs:235` el premio se acredita | `career.AddFunds(amount)` → `career.AddFunds(-amount)` | `Con error: 1` | `CareerTests.cs:245`: `Assert.True Failure` (la compra ya no entra) | muerde |
| C13 | `CareerRules.cs:236` el premio cuenta una misión | se quita `career.CountMission;` | `Con error: 1` | `CareerTests.cs:255`: `Expected: 1 / Actual: 0` | muerde |
| C14 | `CareerRules.cs:266` la nave se arma sólo con piezas desbloqueadas | se quita el `!` de `!career.IsUnlocked` | `Con error: 3` | `CareerTests.cs:32`: `Not found: "engine_hawk"`; `:52`; `NewPartsCareerTests.cs:136` | muerde |
| C15 | `CareerRules.cs:284` precio base de Command, 500 | `PartCategory.Command => 500` → `501` | `Con error: 1` | `NewPartsCareerTests.cs:64`: `Expected: 540 / Actual: 541` | muerde |
| C16 | `CareerRules.cs:305` pieza sin identificador, motivo propio | `if (string.IsNullOrWhiteSpace(partId))` → `if (false)` | verde 20 → **no caía** | hueco, ver H2 | hueco → aserción nueva |
| C17 | `CareerRules.cs:314` el motivo de catálogo nombra la pieza | `$"la pieza '{partId}' no existe..."` → texto sin el identificador | `Con error: 1` | `CareerTests.cs:176`: `Assert.Contains Failure: Sub-string not found` | muerde |
| C18 | `CareerRules.cs:54` fondos iniciales 1200 | `StartingFunds = 1200.0` → `1201.0` | `Con error: 1` | `CareerTests.cs:236`: `Expected: 4913 / Actual: 4912` | muerde |

### `CareerState.cs` (las puertas de dinero que usa `CareerRules`)

| # | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|
| S01 | `CareerState.cs:172` no se gasta un monto negativo | se quita `amount < 0 \|\|` | verde 20 | ninguno | equivalente |
| S02 | `CareerState.cs:172` con los fondos justos alcanza | `Funds < amount` → `Funds <= amount` | `Con error: 1` | `NewPartsCareerTests.cs:120`: `no se pudo comprar booster_solid_1x2 con 420 créditos` | muerde |
| S03 | `CareerState.cs:177` el gasto resta | `Funds -= amount` → `Funds += amount` | `Con error: 5` | `UpgradeTests.cs:54`: `Expected: 950 / Actual: 1450` | muerde |
| S04 | `CareerState.cs:160` el desbloqueo no acumula duplicados | `if (!IsUnlocked(part.Id))` → `if (true)` | verde 20 → **no caía** | hueco, ver H3 | hueco → aserción nueva |

### `UpgradeTree.cs`

| # | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|
| T01 | `UpgradeTree.cs:43` la pieza de una mejora se busca sin distinguir mayúsculas | `StringComparison.OrdinalIgnoreCase` → `Ordinal` | verde 20 → **no caía** | hueco, ver H4 | hueco → aserción nueva |
| T02 | `UpgradeTree.cs:56` no se ofrece una mejora ya comprada | `.Where(upgrade => !IsPurchased(...))` → `=> true` | `Con error: 1` | `UpgradeTests.cs:75`: `Assert.DoesNotContain Failure: Item found` | muerde |
| T03 | `UpgradeTree.cs:57` sólo se ofrece con el requisito satisfecho | `.Where(upgrade => IsRequirementMet(...))` → `=> true` | `Con error: 1` | `UpgradeTests.cs:85`: `Assert.DoesNotContain Failure: Item found` | muerde |
| T04 | `UpgradeTree.cs:58` fondos alcanzables: el borde es «alcanza» | `career.Funds >= upgrade.Cost` → `>` | verde 20 → **no caía** | hueco, ver H5 | hueco → aserción nueva |
| T05 | `UpgradeTree.cs:73` sin requisito, o con el requisito comprado | `Requires is null \|\|` → `is not null \|\|` | `Con error: 6` | `UpgradeTests.cs:49` y `:66`, `:85` | muerde |
| T06 | `UpgradeTree.cs:89` `upgrade_rcs` entrega `rcs_thruster` | lista → `Array.Empty<string>` | `Con error: 3` | `UpgradeTests.cs:57`, `CareerTests.cs:108` y `:234` | muerde |
| T07 | `UpgradeTree.cs:88` costo de la primera mejora, 250 | `Cost = 250` → `251` | `Con error: 1` | `CareerTests.cs:235`: `Expected: 2900 / Actual: 2901` | muerde |
| T08 | `UpgradeTree.cs:119` el atraque exige la mejora RCS | `Requires = "upgrade_rcs"` → `null` | `Con error: 1` | `UpgradeTests.cs:85`: `Assert.DoesNotContain Failure: Item found` | muerde |
| T09 | `UpgradeTree.cs:152` costo no negativo al construir | `upgrade.Cost < 0` → `<= 0` | verde 20 | ninguno | equivalente |
| T10 | `UpgradeTree.cs:147` mejora con identificador al construir | `if (false)` | verde 20 | ninguno | equivalente |
| T11 | `UpgradeTree.cs:157` identificador no duplicado al construir | `if (false)` | verde 20 | ninguno | equivalente |
| T12 | `UpgradeTree.cs:177` el requisito existe en el árbol | `if (false)` | verde 20 | ninguno | equivalente |
| T13 | `UpgradeTree.cs:169` la pieza de la mejora existe en el catálogo | se quita `PartCatalog.Require(partId)` | verde 20 | ninguno | equivalente |

### `UpgradeRules.cs` (el comprador del árbol, misma tubería de dinero)

| # | rama (archivo:línea) | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|
| U01 | `UpgradeRules.cs:47` con los fondos justos se puede comprar | `career.Funds < canonical.Cost` → `<=` | verde 20 → **no caía** | hueco, ver H5 | hueco → aserción nueva |
| U02 | `UpgradeRules.cs:41` el requisito se exige | `if (!UpgradeTree.IsRequirementMet(...))` → `if (false)` | `Con error: 1` | `UpgradeTests.cs:86`: `Assert.False Failure: Actual: True` | muerde |
| U03 | `UpgradeRules.cs:35` una mejora comprada no se repite | `if (CareerUpgrades.IsPurchased(...))` → `if (false)` | `Con error: 1` | `UpgradeTests.cs:71`: `Assert.False Failure: Actual: True` | muerde |
| U04 | `UpgradeRules.cs:75` la compra descuenta el costo canónico | `if (!career.TrySpend(canonical.Cost))` → sin el `!` | `Con error: 5` | `UpgradeTests.cs:52`: `Assert.True Failure` | muerde |
| U05 | `UpgradeRules.cs:82` la mejora desbloquea sus piezas | `foreach (... canonical.UnlockedParts)` → sin elementos | `Con error: 2` | `UpgradeTests.cs:57`, `CareerTests.cs:118` | muerde |
| U06 | `UpgradeRules.cs:87` la compra queda registrada | se quita `CareerUpgrades.Record(...)` | `Con error: 4` | `UpgradeTests.cs:55`, `:71`, `:94` | muerde |

## Lo que no muerde

### Las 6 equivalentes

| # | rama | por qué no hay estado que observar |
|---|---|---|
| S01 | `CareerState.cs:172` (`amount < 0`) | Ninguna ruta pública produce un monto negativo: `CareerRules.Buy` descuenta `PriceOf`, que es base ≥ 40 más masa ≥ 0; `UpgradeRules.Buy` descuenta `Cost`, validado `>= 0` al construir el árbol (`UpgradeTree.cs:152`). La puerta es `internal` y no hay `InternalsVisibleTo`. |
| T09 | `UpgradeTree.cs:152` | El árbol actual no tiene ninguna mejora de costo cero (`250, 320, 380, 700, 600, 650`): `Cost < 0` y `Cost <= 0` aceptan el mismo dato. |
| T10 | `UpgradeTree.cs:147` | Las seis mejoras tienen identificador no vacío, así que la guarda no se ejecuta con el dato actual. |
| T11 | `UpgradeTree.cs:157` | No hay dos mejoras con el mismo identificador. |
| T12 | `UpgradeTree.cs:177` | Los tres requisitos (`upgrade_rcs`, `upgrade_thermal`, `upgrade_staging`) existen en el mapa. |
| T13 | `UpgradeTree.cs:169` | Las nueve piezas declaradas existen en `PartCatalog`, y `PartCatalog.Require` ya se ejerce por `CareerState.Unlock` en cada compra. |

### Las 6 que no caían: aserción mínima y rojo con la misma mutación

Cada aserción vive en `tests/Ors.Core.Tests/CareerEconomyGuardTests.cs`.

| # | prueba nueva (archivo:línea) | aserción mínima | rojo con la misma mutación |
|---|---|---|---|
| H1 (C11) | `UnPremioQueNoEsPositivoYFinito_SeRechazaSinTocarElEstado` `:32` | `Award(career, 0.0)` lanza `ArgumentOutOfRangeException`; fondos y misiones intactos | `CareerEconomyGuardTests.cs:39`: `Assert.Throws Failure: No exception was thrown` |
| H2 (C16) | `UnaPiezaSinIdentificador_SeRechazaConSuPropioMotivo` `:53` | `Buy(career, "   ")` y `CanBuild(..., "   ")` rechazan con «identificador» | `CareerEconomyGuardTests.cs:62`: `Assert.Contains Failure: Sub-string not found` |
| H3 (S04) | `UnDesbloqueoRepetidoEnElArchivo_SeLeeUnaSolaVez` `:76` | un archivo con `capsule_small` dos veces carga una sola entrada | `CareerEconomyGuardTests.cs:89`: `Assert.Single Failure: The collection contained 2 items` |
| H4 (T01) | `LaPiezaDeUnaMejora_SeReconoceSinDistinguirMayusculas` `:101` | `UpgradeForPart("RCS_Thruster")` es `upgrade_rcs` | `CareerEconomyGuardTests.cs:108`: `Assert.NotNull Failure: Value is null` |
| H5 (T04 y U01) | `UnaMejoraConLosFondosJustos_SeOfreceYSeCompra` `:119` | con `Funds == Cost` la mejora aparece en `Next` y `Buy` la deja en cero | `CareerEconomyGuardTests.cs:128`: `Assert.Contains Failure: Item not found in collection` (T04) y `:129`: `Assert.True Failure` (U01) |

H5 cubre dos mutaciones con una prueba porque es la misma regla vista por los dos
lados: `Next` decide qué ofrecer (`UpgradeTree.cs:58`) y `CanBuy` decide qué
cobrar (`UpgradeRules.cs:47`).

## `FlightIncome`: inventario sin mutación

`FlightIncome` vive en `game/Scripts/FlightIncome.cs`, fuera de la superficie de
esta unidad (`src/Ors.Core`, `tests/` y `analisis/`); no se mutó. Sus ramas y la
cobertura que hoy tienen:

| rama (archivo:línea) | qué decide | dónde se ejerce hoy |
|---|---|---|
| `FlightIncome.cs:61` | cambiar de nave reinicia el seguimiento | `SelfTest.World.cs:857` (`switchReward == 0`) |
| `FlightIncome.cs:68` | la nave que se toma apoyada no arma premio | `SelfTest.World.cs:821` (`padReward == 0`) |
| `FlightIncome.cs:74` | `Altitude >= TakeoffAltitude` (1000 m) arma el vuelo | `SelfTest.World.cs:976` sólo por el lado del salto corto (200 m) |
| `FlightIncome.cs:79` | apoyado o amerizado es aterrizaje | `SelfTest.World.cs:892` |
| `FlightIncome.cs:82` | `landed && !_wasLanded && _airborne` | `SelfTest.World.cs:888` (aterrizaje real) y `:821` (apoyo sin vuelo) |
| `FlightIncome.cs:84` | el premio es `CareerRules.MissionReward` | `SelfTest.World.cs:915-919` (196 anclado a mano) |
| `FlightIncome.cs:88` | un premio no positivo no se acredita | ninguna: el catálogo actual siempre da 196 |
| `FlightIncome.cs:93` | el aterrizaje desarma el vuelo | `SelfTest.World.cs:971-978` (después aterriza otra vez) |

Ese self-test es una bandera de `game/`, así que no la ejecuta `dotnet test`; se
corre con Godot y queda fuera de esta unidad.

## Evidencia literal

Línea base de la suite filtrada, antes de mutar:

`text
Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

Una línea por mutación, tal como la imprimió `dotnet test`. Las de `Total: 25`
corrieron con `CareerEconomyGuardTests.cs` ya escrito; las de `Total: 20` con la
suite original.

`text
CR1   Con error! - Con error:     4, Superado:    16, Omitido:     0, Total:    20, Duración: 243 ms
CR2   Con error! - Con error:     4, Superado:    16, Omitido:     0, Total:    20, Duración: 629 ms
CR3   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 493 ms
CR4   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 214 ms
CR5   Con error! - Con error:     9, Superado:    11, Omitido:     0, Total:    20, Duración: 568 ms
CR6   Con error! - Con error:     8, Superado:    12, Omitido:     0, Total:    20, Duración: 225 ms
CR7   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 203 ms
CR8   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 241 ms
CR9   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 452 ms
CR10  Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 479 ms
CR11  Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 518 ms
CR12  Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 1 s
CR13  Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 534 ms
CR14  Con error! - Con error:     3, Superado:    17, Omitido:     0, Total:    20, Duración: 218 ms
CR15  Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 1 s
CR16  Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 1 s
CR17  Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 616 ms
CR18  Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 222 ms
CS1   Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 456 ms
CS2   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 1 s
CS3   Con error! - Con error:     5, Superado:    15, Omitido:     0, Total:    20, Duración: 233 ms
CS4   Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 539 ms
UT1   Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 516 ms
UT2   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 486 ms
UT3   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 1 s
UT4   Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 576 ms
UT5   Con error! - Con error:     6, Superado:    14, Omitido:     0, Total:    20, Duración: 232 ms
UT6   Con error! - Con error:     3, Superado:    17, Omitido:     0, Total:    20, Duración: 258 ms
UT7   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 261 ms
UT8   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 214 ms
UT9   Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 201 ms
UT10  Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 209 ms
UT11  Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 229 ms
UT12  Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 231 ms
UT13  Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 207 ms
UR1   Con error! - Con error:     1, Superado:    24, Omitido:     0, Total:    25, Duración: 267 ms
UR2   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 259 ms
UR3   Con error! - Con error:     1, Superado:    19, Omitido:     0, Total:    20, Duración: 1 s
UR4   Con error! - Con error:     5, Superado:    15, Omitido:     0, Total:    20, Duración: 278 ms
UR5   Con error! - Con error:     2, Superado:    18, Omitido:     0, Total:    20, Duración: 211 ms
UR6   Con error! - Con error:     4, Superado:    16, Omitido:     0, Total:    20, Duración: 213 ms
`

Rojo completo de dos filas, para mostrar la forma. C11, el premio no positivo:

`text
  Con error Ors.Core.Tests.CareerEconomyGuardTests.UnPremioQueNoEsPositivoYFinito_SeRechazaSinTocarElEstado [39 ms]
  Mensaje de error:
   Assert.Throws Failure: No exception was thrown
  Expected: typeof(System.ArgumentOutOfRangeException)
  Seguimiento de la pila:
     at Ors.Core.Tests.CareerEconomyGuardTests.UnPremioQueNoEsPositivoYFinito_SeRechazaSinTocarElEstado in...\CareerEconomyGuardTests.cs:line 39
`

C05, la pieza de una mejora comprada suelta:

`text
  Con error Ors.Core.Tests.CareerTests.ComprarConFondos_DescuentaYDesbloquea [7 ms]
  Mensaje de error:
   System.NullReferenceException: Object reference not set to an instance of an object.
  Seguimiento de la pila:
     at Ors.Core.Career.CareerRules.Buy(CareerState career, String partId) in...\src\Ors.Core\Career\CareerRules.cs:line 160
   at Ors.Core.Tests.CareerTests.ComprarConFondos_DescuentaYDesbloquea in...\CareerTests.cs:line 82
`

Cierre, sin mutaciones:

`text
dotnet test --filter (carrera y economía)
  Correctas! - Con error:     0, Superado:    25, Omitido:     0, Total:    25, Duración: 217 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   746, Omitido:     0, Total:   746, Duración: 15 s
`

### `src/` idéntico y DLL

El agregado es SHA-256 por archivo, ordenado por ruta relativa, en minúsculas y
una línea por archivo, y después SHA-256 de ese texto en UTF-8. Se excluyen
`obj/` y `bin/`.

`text
src, 91 archivos.cs, SHA-256 agregado antes de la primera mutación: 3bf3c7a6a36d26adf3ce20fe5869574c2f6d1e6bfcde002f4f5d76321127e96b
src, 91 archivos.cs, SHA-256 agregado al cerrar:                    3bf3c7a6a36d26adf3ce20fe5869574c2f6d1e6bfcde002f4f5d76321127e96b
Ors.Core.dll al cerrar las mutaciones (compilada de fuente mutada):  75510D5F9EEE00FE70395E5118620B4F1DF1DF1F90370178B36BF494391B4193
Ors.Core.dll tras `-t:Rebuild` sobre la fuente restaurada (#1):      CCE89C4494E254AFC2B20956F145209B3D2FE202C1168652334FAE6D4926D0DD
Ors.Core.dll tras un segundo `-t:Rebuild` (mismo valor, #2):         CCE89C4494E254AFC2B20956F145209B3D2FE202C1168652334FAE6D4926D0DD
`

Las 46 corridas (41 mutaciones; las seis que no caían se repitieron con la
aserción nueva y C15 se corrigió de número de línea) restauraron el archivo
mutado byte a byte y compararon su SHA-256 con el de antes de mutar: **46 de 46
sin aviso**. La DLL que quedó compilada desde cero coincide consigo misma en dos
recompilaciones y **no** coincide con la que dejó la última mutación, así que el
binario entregado no viene de fuente mutada.

## Informe

`text
status: completed
summary: Inventario y mutación de las ramas de CareerRules, UpgradeTree y las puertas de dinero de CareerState, más el inventario de FlightIncome; 29 muerden, 6 son equivalentes por dominio y 6 no caían, cerradas con 5 pruebas nuevas que la misma mutación pone en rojo.
files_changed:
  - tests/Ors.Core.Tests/CareerEconomyGuardTests.cs: nuevo; 5 pruebas para las 6 ramas que no caían
  - analisis/PRUEBAS-DIENTES-CARRERA.md: este informe
evidencia:
  - dotnet test (carrera y economía, línea base): "Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20"
  - dotnet test (carrera y economía, cierre): "Correctas! - Con error:     0, Superado:    25, Omitido:     0, Total:    25"
  - dotnet test (suite completa, cierre): "Correctas! - Con error:     0, Superado:   746, Omitido:     0, Total:   746"
  - CareerRules.cs:121 y:216: el redondeo, del precio y del premio, mueve la cifra que fija CareerTests.cs:203 (196 → 195)
  - CareerRules.cs:206 y:215: el premio sale del promedio de las piezas que la carrera no trae, no de la suma (4888) ni de todas (250)
  - UpgradeTree.cs:88: el costo de una mejora lo fija CareerTests.cs:235 (2900), no la propia mejora
  - CareerState.cs:160: el desbloqueo repetido sólo se puede provocar por archivo (CareerState.FromJson)
mutation:
  - las 41 del plan, con su rojo en la tabla de arriba
risks:
  - FlightIncome vive en game/Scripts/FlightIncome.cs, fuera de la superficie de esta unidad; no se mutó. Su cobertura es la bandera de game/Scripts/SelfTest.World.cs:782-989, que no corre con dotnet test.
  - El borde exacto de FlightIncome.cs:74 (Altitude == 1000) no lo ejerce ninguna de las dos ramas del self-test: el salto corto mide 200 m y el aterrizaje real empieza a 1100 m.
  - El guion del barrido queda fuera del árbol, en %LOCALAPPDATA%\Temp\opencode\ors366\ (mutate.ps1, hash.ps1, backup\).
  - Una corrida temprana del guion se ejecutó con el directorio de trabajo equivocado y restauró y compiló <repo>\bin y \obj; ningún archivo de fuente de ese repositorio se tocó.
`

## Key Learnings

- La fórmula tenía dientes y el borde no: las seis ramas que no caían son las que
  parecen ruido defensivo —el monto no positivo, el identificador en blanco, el
  desbloqueo repetido, la búsqueda sin distinguir mayúsculas y los dos lados de
  «alcanza».
- El redondeo no era decorativo: hay precios con medio crédito (`DryMass` 0,05 t
  por el factor 10) y el premio no es entero, así que `AwayFromZero` → `ToZero` y
  `Round` → `(int)` mueven la cifra que fija `CareerTests.cs:203`.
- Las cinco validaciones del constructor de `UpgradeTree` son equivalentes por el
  dato actual: prueban el catálogo, no la regla, y ninguna mutación puede
  observarlas sin cambiar la tabla.
