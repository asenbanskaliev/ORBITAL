# Pruebas dientes de C19-B, segunda tanda

Ítem 664. Dos campañas nuevas de C19, una por archivo:

| campaña | archivo | riesgo | suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|---|
| C-06 | `tests/Ors.Core.Tests/CampaignC06Tests.cs` | R06 | CampaignC06Tests | `CaidaLibreConAceleracionConstante_SeDesviaDeLaSolucionContinuaEnMedioPaso` | `Physics/RigidBody2D.cs:94-95` el orden del paso: `Velocity += …; Position += …` → `Position += …; Velocity += …` (Euler explícito) | FALLO en `CampaignC06Tests.cs:108`: `posicion discreta 172716,71 m contra 172715,29 m en la 400 pasos de 0,05 s, T=20 s, a=1,42 m/s^2` | SHA-256 `1D614B2E66A4EFDEB1F2F629B6E0E545A8167C87558A21AF0272C207C4301EA2` de `Physics/RigidBody2D.cs` antes y después | muerde |
| C-07 | `tests/Ors.Core.Tests/CampaignC07Tests.cs` | R07 / R08 | CampaignC07Tests | `EmpujeYConsumo_ElDeltaVMedidoCoincideConTsiolkovskyDentroDelErrorDelEsquema` | `Parts/Vessel.cs:751` la conversión tf → m/s²: `direction * (thrust * MathUtil.G0)` → `direction * thrust` | FALLO en `CampaignC07Tests.cs:145`: `aceleracion inicial 4,363636363636 m/s^2 contra 42,763636363636 m/s^2 (empuje 120 tf, g0 9,8, masa 27,5 t)` | SHA-256 `1C438C57523A41837ABC8F64EF8A10986C0502162CC029E014BDC2BE765370D4` de `Parts/Vessel.cs` antes y después | muerde |

Esta tabla es la de **campaña**: cada fila trae la primera mutación que se corrió
para su campaña, con la suite, la prueba y el veredicto en columnas propias para
que `cobertura-mutacion.ps1` la lea como auditoría y no deje la fila sin
clasificar. La tabla de la sección «Tabla» documenta las tres mutaciones (C-07
tiene dos). Ninguna celda lleva un separador de tabla crudo: en markdown hay que
escaparlo como `\|`, porque un pipe sin escapar corta la fila, corre las columnas
y el script la descarta en silencio.

Cada campaña es **una clase y un `[Fact]`**, como pide `C19-CAMPANAS.md:168-172`:
C-06 mide un caso de 400 pasos y C-07 un caso con cinco magnitudes
(aceleración inicial, gasto másico, agotamiento, suma discreta y Tsiolkovsky).
Las dos nacieron verdes: la campaña es la prueba, no hubo TDD artificial.

## Lo que mide cada una

- **C-06** usa `RigidBody2D.Step` directo con `a = 1,42 m/s²` constante —la
  gravedad de la Luna del catálogo (`DefaultSolarSystem.cs:237`)—,
  `dt = 0,05 s`, `N = 400`, `r₀ = 173 000 m` y `v₀ = 0` radial. El oráculo son
  las dos formas cerradas: la discreta de Euler semiimplícito,
  `r_N = r₀ + ½a(T² + T·dt)`, y la continua, `r(t) = r₀ + ½a t²`. La desviación
  `r_N − r(T) = +½aT·dt = 0,71 m` se mide contra una tolerancia de **7,1e-10 m**
  (`1e-9` relativa), que deja 18,6× sobre el piso de redondeo de la resta. El
  explícito da la misma magnitud con el signo cambiado, 1,42 m de separación:
  2e9 veces la tolerancia.
- **C-07** mide el Δv del `SingleStage` (Hawk 120 tf / 240 s, tanque 18 t,
  cápsula 4 t; 27,5 t cargada y 9,5 t seca) contra **Tsiolkovsky**
  `240·9,8·ln(27,5/9,5) = 2499,93 m/s` a **2,5e-3 relativa**. Esa cota cubre el
  error propio del rectángulo izquierdo del esquema —2,34e-3 de cota, 8,10e-4
  medido en la revisión—; el `1e-9` del inventario mide la identidad algebraica
  de `Vessel.DeltaV` contra Simpson (`PropertyIntegratorTests.cs:283`), no el
  esquema de integración. El vuelo se monta sin gravedad
  (`Sandbox.NoGravity`), sin aire y sin cónica, así que la única fuerza es el
  motor. La mitad contra la suma discreta exacta, a `1e-12`, ata el esquema.

## Tabla

`rama` es el código mutado; `corrida` cita la línea de la aserción que falló.
Cada mutación se aplicó sola, se compiló con el `.csproj` absoluto, se corrió el
filtro de la campaña y se restauró el texto original antes de la siguiente.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | CampaignC06Tests | `CaidaLibreConAceleracionConstante_SeDesviaDeLaSolucionContinuaEnMedioPaso` | `Physics/RigidBody2D.cs:94-95` el orden del paso | `Velocity += …; Position += …` → `Position += …; Velocity += …` (Euler explícito) | FALLO en `CampaignC06Tests.cs:108` | `posicion discreta 172716,71 m contra 172715,29 m en la 400 pasos de 0,05 s, T=20 s, a=1,42 m/s^2` | muerde |
| 2 | CampaignC07Tests | `EmpujeYConsumo_ElDeltaVMedidoCoincideConTsiolkovskyDentroDelErrorDelEsquema` | `Parts/Vessel.cs:751` la conversión tf → m/s² | `direction * (thrust * MathUtil.G0)` → `direction * thrust` | FALLO en `CampaignC07Tests.cs:145` | `aceleracion inicial 4,363636363636 m/s^2 contra 42,763636363636 m/s^2 (empuje 120 tf, g0 9,8, masa 27,5 t)` | muerde |
| 3 | CampaignC07Tests | `EmpujeYConsumo_ElDeltaVMedidoCoincideConTsiolkovskyDentroDelErrorDelEsquema` | `Parts/PartDefinition.cs:166` el gasto másico | `Thrust / Isp` → `Thrust / Isp * 1.1` | FALLO en `CampaignC07Tests.cs:150` | `gasto masico 0,55 t/s contra 0,5 t/s (empuje 120 / ISP 240)` | muerde |

La fila 1 es el discriminador de C-06: el rojo cae en la mitad discreta con
1,42 m de diferencia. La fila 2 ataca la escala del empuje (R08) y la fila 3 el
gasto `empuje / ISP`; con la fila 3 sola, la mitad contra Tsiolkovsky no llega a
evaluarse porque el gasto se afirma antes, que es el orden correcto: si el gasto
no es el de la ley, el Δv no tiene sentido medirlo.

## Evidencia literal

Campañas verdes (filtro de las dos, `.csproj` absoluto):

`text
dotnet test <repo>-worktrees\ors-c19-b2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --filter "FullyQualifiedName~CampaignC06Tests|FullyQualifiedName~CampaignC07Tests"
  Correctas! - Con error:     0, Superado:     2, Omitido:     0, Total:     2, Duración: 60 ms - Ors.Core.Tests.dll (net8.0)
`

Cada una por separado, antes de las mutaciones:

`text
--filter "FullyQualifiedName~CampaignC06Tests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 185 ms - Ors.Core.Tests.dll (net8.0)

--filter "FullyQualifiedName~CampaignC07Tests"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 42 ms - Ors.Core.Tests.dll (net8.0)
`

Suite completa al cerrar (1195 = 1193 de línea base + los dos `[Fact]` nuevos):

`text
dotnet test <repo>-worktrees\ors-c19-b2\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1195, Omitido:     0, Total:  1195, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
`

Verificación completa, con `Get-Process Godot*` en 0 antes y después:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c19-b2\tools\verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  VERIFY_EXIT=0
  Godot antes: 0
  Godot despues: 0
`

## `src/` idéntico

Las tres mutaciones se revirtieron escribiendo de vuelta el texto original. El
SHA-256 de cada archivo es el mismo antes de la primera y después de la última:

`text
Physics/RigidBody2D.cs    1D614B2E66A4EFDEB1F2F629B6E0E545A8167C87558A21AF0272C207C4301EA2
Parts/Vessel.cs           1C438C57523A41837ABC8F64EF8A10986C0502162CC029E014BDC2BE765370D4
Parts/PartDefinition.cs   88783210D035137134D706CAABD255B55728F87439B81004B8D05FCC15742D8B
`

## Recuento

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 3 | 3 |
| supervivientes | 0 | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **3** | **3** |

Las dos suites nuevas quedan con al menos una fila de auditoría, así que el
índice de suites auditadas no pierde el `158 / 158` que recuperó el ítem 659.
