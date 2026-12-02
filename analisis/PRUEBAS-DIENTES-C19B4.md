# Pruebas dientes de C19-B, cuarta tanda

Ítem 669. Tres campañas nuevas de C19, una por archivo. La tabla declara la
mutación y el rojo de cada una:

| # | campaña | archivo | riesgo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|---|
| 1 | C-15 | `tests/Ors.Core.Tests/CampaignC15Tests.cs` | R01 | CampaignC15Tests | `NormalizacionAngular_ConservaElAnguloHastaMilMillonesDeRadianesYDeclaraSuRango` | `CampaignC15Tests.cs` `AngleTolerance`: `1e-7` → `1e-9` (aprieta la cota de seno/coseno) | FALLO en `CampaignC15Tests.cs:140`: `NormalizeAngle: \|sin(r)-sin(x)\| = 3,266E-008 con r=0,5773954624831035, x=1000000000 (tolerancia 1,0E-009; cota de modelo 3.90e-8 en \|x\|=1e9)` | `src/` sin tocar; el texto de la prueba vuelve a su original | muerde |
| 2 | C-17 | `tests/Ors.Core.Tests/CampaignC17Tests.cs` | R22 | CampaignC17Tests | `RevertirAlLanzamiento_DevuelveExactamenteLaFotoYLaFotoSobreviveAOtraReversion` | **de producción**, en el paso que ejecuta `RevertToLaunch` (`RevertStack.cs:118` → `SaveGameService.Load`): `SaveGame.cs:1250` restaura el vuelo con `0.0` en lugar de `angle`, así que la foto vuelve con el ángulo a cero | FALLO en `CampaignC17Tests.cs:151` (el `Assert.Fail` del ayudante `AssertSameText`; la llamada está en `CampaignC17Tests.cs:115`): `primera reversión: la foto restaurada difiere en la línea 9 de 123: esperada '  "Angle": 0.375,' medida '  "Angle": 0,'` | `SaveGame.cs` restituido byte a byte (SHA-256 `3C14683D38776638FE38D95B9141A6D229518081C21295CF202BBE7F07B54038`, el de partida), `dotnet build -t:Rebuild` y el filtro de la campaña en verde | muerde |
| 3 | C-18 | `tests/Ors.Core.Tests/CampaignC18Tests.cs` | R42 | CampaignC18Tests | `ToDefinition_ReproduceLosVeinteValoresPorDefectoDePartDefinition` | `CampaignC18Tests.cs` `defaults`: `new PartDefinition { Id = "p", DisplayName = "p" }` → `{ …, HeatTolerance = 401.0 }` | FALLO en `CampaignC18Tests.cs` (grupo 1): `pieza mínima: HeatTolerance: esperado 401 medido 400` | `src/` sin tocar; el texto de la prueba vuelve a su original | muerde |

Cada campaña es **una clase y un `[Fact]`**, como pide `C19-CAMPANAS.md:168-172`.
Las tres nacieron verdes: son campañas de conformidad sobre comportamiento ya
existente, no implementan código nuevo.

## Lo que mide cada una

- **C-15** recorre 1032 valores (doce bordes, `±10^k` con `k = −12…−4`, `±1e9` y
  1000 valores del LCG de semilla `0x0C190015`) y afirma el rango de las dos
  rutas de normalización, `sin²(r) + cos²(r) = 1` a `4e-15`, la coincidencia de
  `sin`/`cos` con el ángulo original a `1e-7`, y la antisimetría exacta de
  `AngleDifference`. **La tarjeta estaba vencida en el borde de
  `PositiveAngle`**: el ítem 656 cerró el rango a `[0, Tau)`, así que
  `PositiveAngle(-1e-16) = 0` y no `Tau`. La campaña fija el valor real medido;
  la corrección y los literales están en `analisis/c19/C19-B4-RESULTADOS.md` §1.
- **C-17** enriquece un `TwoStage` antes de la foto (5 s de empuje,
  `RestoreState(…, 0,375, Physics, 2)`, una pieza con `Temperature`/`Integrity`
  fuera de fábrica) y compara el texto de 123 líneas de la foto del lanzamiento
  contra `ToJson(Capture(revertido))`, dos veces. Cero exacto: igualdad de
  cadenas.
- **C-18** compara la definición que produce `FromJson` contra
  `new PartDefinition { Id = "p", DisplayName = "p" }` en tres grupos: la pieza
  mínima (los 22 campos de una vez por igualdad de `record`), veinte archivos con
  un campo ausente y el resto en valores distintos del default, y la ida y vuelta
  del catálogo por archivo. Cero exacto: no hay aritmética que difiera.

## Qué demuestra cada fila

**Las filas 1 y 3 mutan del lado de la prueba** —el oráculo o el fixture—, que es
el mismo recurso que usó C19-B1 para su «mutación del oráculo»; prueban que la
comparación está viva y que el rojo nombra el valor. **La fila 2 muta producción**
(ítem 692): la mutación descrita por la primera versión de esta tabla
—`restored.RestoreState(…)` dentro de la prueba— ya no existe, porque el punto se
extrajo al ayudante `AssertSameText`. Cada mutación se aplicó sola, se corrió el
filtro de la campaña y se restauró la referencia antes de la siguiente.

La fila 1 mide el error real de la afirmación 3 en el peor punto: `3,2662e-8`
en `x = 1e9`, por debajo de la cota de modelo `3.90e-8` y de la tolerancia
`1e-7`. La fila 2 demuestra que la prueba lee el texto del simulador restaurado:
si la carga que ejecuta la reversión pierde un campo, el rojo nombra la línea del
JSON y el valor, y la reversión no puede devolver otra cosa que la foto. La fila
3 demuestra que el rojo de C-18 nombra el campo de la tabla.

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 3 | 3 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **3** | **3** |

## Evidencia literal

Campañas verdes (filtro de las tres, `.csproj` absoluto):

`text
dotnet test <repo>-worktrees\ors-c19-b4\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC15|FullyQualifiedName~CampaignC17|FullyQualifiedName~CampaignC18"
  Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 124 ms - Ors.Core.Tests.dll (net8.0)
`

Cada una por separado, antes de las mutaciones:

`text
--filter "FullyQualifiedName~CampaignC15"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 122 ms - Ors.Core.Tests.dll (net8.0)

--filter "FullyQualifiedName~CampaignC17"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 197 ms - Ors.Core.Tests.dll (net8.0)

--filter "FullyQualifiedName~CampaignC18"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 47 ms - Ors.Core.Tests.dll (net8.0)
`

Rojo de la fila 2 con la mutación de producción aplicada (ítem 692):

`text
dotnet test <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC17"
[xUnit.net 00:00:00.49]     Ors.Core.Tests.CampaignC17Tests.RevertirAlLanzamiento_DevuelveExactamenteLaFotoYLaFotoSobreviveAOtraReversion [FAIL]
  Mensaje de error:
   primera reversión: la foto restaurada difiere en la línea 9 de 123: esperada '  "Angle": 0.375,' medida '  "Angle": 0,'
  Seguimiento de la pila:
     at Ors.Core.Tests.CampaignC17Tests.AssertSameText(String expected, String actual, String which) in <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\CampaignC17Tests.cs:line 151
   at Ors.Core.Tests.CampaignC17Tests.RevertirAlLanzamiento_DevuelveExactamenteLaFotoYLaFotoSobreviveAOtraReversion in <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\CampaignC17Tests.cs:line 115
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 105 ms - Ors.Core.Tests.dll (net8.0)
`

Restitución de la fila 2, con compilación forzada:

`text
Get-FileHash -Algorithm SHA256 <repo>-worktrees\ors-c17-cita\src\Ors.Core\Persistence\SaveGame.cs
  Hash: 3C14683D38776638FE38D95B9141A6D229518081C21295CF202BBE7F07B54038

dotnet build <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\Ors.Core.Tests.csproj -t:Rebuild
  Compilación correcta.   0 Errores

dotnet test <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC17"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 162 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa al cerrar de la unidad original (worktree `ors-c19-b4`, cifra de
esa tanda: **1208** = base **1205** + los tres `[Fact]` nuevos):

`text
dotnet test <repo>-worktrees\ors-c19-b4\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1208, Omitido:     0, Total:  1208, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa, con `Get-Process Godot*` en 0 antes y después:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c19-b4\tools\verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  id de la corrida: 20261201T225503Z-ab2c4cb4
  Godot antes: 0
  Godot después: 0
`

## `src/`: dos mutaciones del oráculo y una de producción

Las filas 1 y 3 se aplicaron y revirtieron **sólo** en los archivos de prueba
nuevos. La fila 2, reescrita por el ítem 692, muta `SaveGame.cs:1250`: es el
único cambio de producción de esta tanda, duró una corrida del filtro y se
restituyó byte a byte, con el `SHA-256` de partida verificado y compilación
forzada. `game/` y las pruebas existentes no se tocaron; `C19CatalogoCongelado.cs`
tampoco.

## Corrección del 2/12/2026

El ítem 692 midió que la fila 2 citaba puntos que ya no existen: `:117` es hoy un
comentario (`// Afirmación 3: la foto sigue disponible después de revertir.`), y
la mutación descrita (`restored.RestoreState` dentro de la prueba) se extrajo al
ayudante `AssertSameText`. El rojo real, reproducido con una mutación que existe
hoy, es `CampaignC17Tests.cs:151` —el `Assert.Fail` del ayudante— desde la
llamada en `CampaignC17Tests.cs:115`. El `:152` de la medición del 691 es el
literal del mensaje interpolado: el runner ubicó el rojo en el `Assert.Fail`, que
abre en `:151`.

## Cierre del 2/12/2026: suite y cobertura

Suite completa de este worktree, después de restituir `SaveGame.cs`:

`text
dotnet test <repo>-worktrees\ors-c17-cita\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1218, Omitido:     0, Total:  1218, Duración: 5 s - Ors.Core.Tests.dll (net8.0)
`

`pwsh -NoProfile -File tools/cobertura-mutacion.ps1`, extracto literal:

`text
== Auditoria
   suites con auditoria: 176 / 176
   suites sin auditoria: 0
   pruebas auditadas: 507 de 1218 (41,6 %)
   veredictos (filas): muerde 805 | diente corto 8 | no muerde 23 | sin clasificar 10

== Huecos declarados (filas con veredicto distinto de 'muerde'): 41
   coincide con las filas de veredicto flojo de la tabla: SI (41 esperadas)

== Huecos abiertos (0)

== Aviso de formato: tablas de indice sin veredicto (0 tablas, 0 filas, no cuentan)
   Una tabla con columna de prueba y sin veredicto no es una tabla de auditoria:
   es un indice. Sus filas no cuentan como prueba auditada ni como hueco de
   cobertura; se informan aca. El formato completo pide suite, prueba, mutacion,
   rojo observado, restitucion y veredicto.
   Ninguna: toda tabla con columna de prueba declara veredicto.
`

La fila 2 no abrió ningún hueco ni aviso de formato: sigue clasificada `muerde` y
la tabla de diez columnas la lee completa el script.
