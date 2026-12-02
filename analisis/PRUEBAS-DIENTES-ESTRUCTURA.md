# Pruebas dientes — Structure, Coverage, FairingSplit, FuelPipe y Power

Ítem 164. Cinco suites sin auditoría por mutación. Se eligió una prueba fina por
suite, se mutó la primitiva en `src/Ors.Core/` y se corrió sólo esa prueba con
`--filter`, previa compilación de la solución.

**Resultado: 5 de 5 muerden.** Ninguna prueba necesita una aserción adicional.

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `StructureTests` | `PiezaFlotante_SeReportaComoDesconectada` | conectividad de `Validate`: `if (bounds[current].Rect.Touches(bounds[i].Rect))` → `if (true)` (`Parts/PartStructure.cs:135`) | FALLÓ — `StructureTests.cs:32` `Assert.False Failure` | MUERDE |
| 2 | `CoverageTests` | `UnMotorConUnaPiezaEncima_EstaCubierto` | `IsShroud` → `false` (`Parts/CoverageRules.cs:129`) | FALLÓ — `CoverageTests.cs:35` `Assert.True Failure` | MUERDE |
| 3 | `FairingSplitTests` | `DesplegarUnCarenado_DesprendeSusPiezas` | `CollectFragments`: `Touches` → `Overlaps` (`Parts/FairingSplit.cs:118`) | FALLÓ — `FairingSplitTests.cs:76` `Assert.Equal Failure: Values differ` | MUERDE |
| 4 | `FuelPipeTests` | `ConTuberia_ElRecorridoAlcanzaElTanqueDelOtroLadoDelHueco` | `Reach`: se eliminó el muro `if (!pipesConduct && IsPipe(...)) continue;` (`Parts/FuelPipeRules.cs:133-136`) | FALLÓ — `FuelPipeTests.cs:98` `Assert.Single Failure: The collection was empty` | MUERDE |
| 5 | `PowerTests` | `LaGeneracion_CargaHastaElTope` | `UpdatePower`: `Math.Min(room, generated)` → `generated` (`Parts/Vessel.cs:930`) | FALLÓ — `PowerTests.cs:62` `Assert.Equal Failure: Values are not within 6 decimal places` | MUERDE |

## Evidencia

`text
baseline src/ (90 archivos.cs/.csproj, SHA-256 agregado): e3f2da0a3f964d46ffddac9700434909a3a039bab19b51dba94d97d74e672ccf

dotnet build Ors.slnx -> Compilación correcta. 0 Advertencia(s) 0 Errores
dotnet test --no-build --filter "FullyQualifiedName~StructureTests.PiezaFlotante_SeReportaComoDesconectada"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 13 ms
dotnet test --no-build --filter "FullyQualifiedName~CoverageTests.UnMotorConUnaPiezaEncima_EstaCubierto"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 13 ms
dotnet test --no-build --filter "FullyQualifiedName~FairingSplitTests.DesplegarUnCarenado_DesprendeSusPiezas"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 17 ms
dotnet test --no-build --filter "FullyQualifiedName~FuelPipeTests.ConTuberia_ElRecorridoAlcanzaElTanqueDelOtroLadoDelHueco"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 14 ms
dotnet test --no-build --filter "FullyQualifiedName~PowerTests.LaGeneracion_CargaHastaElTope"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración:     9 ms

restauración: mismas 90 archivos, agregado e3f2da0a3f964d46ffddac9700434909a3a039bab19b51dba94d97d74e672ccf
`

Mutaciones rojas, literales:

`text
StructureTests:  Assert.False Failure
                 at...StructureTests.cs:line 32
CoverageTests:   Assert.True Failure
                 at...CoverageTests.cs:line 35
FairingSplit:    Assert.Equal Failure: Values differ
                 at...FairingSplitTests.cs:line 76
FuelPipe:        Assert.Single Failure: The collection was empty
                 at...FuelPipeTests.cs:line 98
Power:           Assert.Equal Failure: Values are not within 6 decimal places
                 at...PowerTests.cs:line 62
`

## Key Learnings

- Las cinco suites ya distinguen la regla de su ausencia: la mutación mínima de
  la primitiva las pone en rojo con línea exacta, así que no hay aserciones
  faltantes ni pruebas decorativas en este frente.
- `CoverageTests` no mide rendimiento ni área expuesta: el nombre del encargo
  (`CoverageRules`) es cobertura por celda de rejilla. El área expuesta vive en
  `ThermalModel.ExposedArea` y no la toca esta suite.
- La restauración se verifica con hash agregado, no con el ojo: compilar genera
  `bin/` y `obj/` bajo `src/`, por eso el manifiesto se limita a `.cs`/`.csproj`.
