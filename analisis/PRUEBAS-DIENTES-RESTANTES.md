# Pruebas con dientes — las cinco primeras sin auditar

Ítem 186. Se tomaron las cinco suites que el índice listaba primeras en riesgo y
sin auditoría, se eligió la prueba más fina de cada una, se mutó la primitiva en
`src/Ors.Core/` y se corrió **sólo** esa prueba con `--filter`, compilando entre
cada paso. **Muerden 3 de 5.**

Antes de elegir hubo que corregir el índice: once suites que figuraban como sin
auditar ya tenían mutación observada en informes del directorio. De las diez
primeras de su lista, cinco ya estaban cubiertas (`TransferTests`,
`DockedTransferTests`, `AbortTests`, `BoosterTests` y `FuelPipeTests`), y otras
seis estaban más abajo (`PowerTests`, `PersistenceTests`, `ChallengeTests`,
`PartLibraryTests`, `StructureTests` y `TelemetryTests`). Esas once se agregaron
a la tabla y se quitaron de la lista; el detalle está en
`AUDITORIAS-POR-MUTACION.md`, sección «Discrepancias». Las cinco auditadas acá
son `AbortImpulseTests`, `RcsTranslationTests`, `SeparationAndRcsTests`,
`FuelFeedTests` y `CrewControlTests`.

`text
status: completed
summary: Se auditaron por mutación cinco suites que el índice daba por no auditadas; tres muerden y dos no. Se corrigió el índice con once suites que ya tenían mutación observada en informes existentes.
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES.md: informe de las cinco mutaciones
  - analisis/AUDITORIAS-POR-MUTACION.md: filas nuevas, lista de riesgo y recuento recalculado
evidencia:
  - dotnet build Ors.slnx: "0 Errores" en las catorce corridas (siete con mutación y siete con el árbol restaurado)
  - SHA-256 agregado de src/**/*.cs (89 archivos): C46FF9CCA9B6ADDE5EB87656FFC8A18FEE5651CADE5A46F49DC6E0AA11A2DC27, antes y después
  - tests/Ors.Core.Tests/SeparationAndRcsTests.cs:64: Assert.Equal de 6 decimales sobre DeltaV
  - tests/Ors.Core.Tests/FuelFeedTests.cs:46: Assert.Equal de 9 decimales del combustible consumido
  - tests/Ors.Core.Tests/CrewControlTests.cs:46: Assert.False(HasControl) de la cápsula vacía
mutation:
  - AbortRules.cs:182 sin DryMass: SIGUIÓ VERDE (1 superada; la suite entera, 4)
  - Vessel.cs:693 sin Rotate(body.Angle): SIGUIÓ VERDE (1 superada; la suite entera, 4)
  - Vessel.cs:1335 sin la razón de masas: FALLÓ en SeparationAndRcsTests.cs:64
  - Vessel.cs:1027 sin (!activeStageOnly ||...): FALLÓ en FuelFeedTests.cs:46
  - CrewControl.cs:47 sin roster.CountInside > 0: FALLÓ en CrewControlTests.cs:46
risks:
  - Vessel.ApplyReactionTranslation no tiene ningún llamador en el árbol (ni en game/): el RCS traslacional existe y sólo lo ejercitan las pruebas
  - AbortImpulseTests no fija el impulso del LES: cualquier valor entre 5 y 100 m/s de delta-v pasa, y el impulso puede dejar de depender de la masa de la torre
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `AbortImpulseTests` | `ElImpulsoEscalaConLaMasaDeLaCapsula` | `src/Ors.Core/Parts/AbortRules.cs:182`: `definition.DryMass * GrainFraction * ExhaustSpeed` → `GrainFraction * ExhaustSpeed` (el impulso deja de depender de la torre) | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1` | **no muerde** (la suite entera también: `Superado: 4`) |
| 2 | `RcsTranslationTests` | `ConPropulsores_AceleraEnElEjePedido` | `src/Ors.Core/Parts/Vessel.cs:693`: `(localAxis / magnitude).Rotate(body.Angle)` → `(localAxis / magnitude)` (el eje local no se lleva al marco del mundo) | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1` | **no muerde** (la suite entera también: `Superado: 4`) |
| 3 | `SeparationAndRcsTests` | `ElImpulso_DependeDeLasMasas` | `src/Ors.Core/Parts/Vessel.cs:1335`: `? separatedMass / remainingMass * separationSpeed` → `? separationSpeed` (se pierde la razón de masas) | `Assert.Equal Failure: Values are not within 6 decimal places` — `SeparationAndRcsTests.cs:64` | **muerde** |
| 4 | `FuelFeedTests` | `UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa` | `src/Ors.Core/Parts/Vessel.cs:1027`: `&& (!activeStageOnly \|\| p.StageIndex == ActiveStageIndex)` → `&& p.StageIndex == ActiveStageIndex` (la etapa vuelve a ser candado) | `Assert.Equal Failure: Values are not within 9 decimal places` — `FuelFeedTests.cs:46` | **muerde** |
| 5 | `CrewControlTests` | `UnaCapsulaSinTripulante_NoTieneControl` | `src/Ors.Core/Crew/CrewControl.cs:47`: `return HasCrewedCommand(vessel) && roster.CountInside > 0;` → `return HasCrewedCommand(vessel);` (el tripulante deja de hacer falta) | `Assert.False Failure` — `CrewControlTests.cs:46` | **muerde** |

Salidas literales de las cinco corridas mudadas:

`text
FullyQualifiedName~AbortImpulseTests.ElImpulsoEscalaConLaMasaDeLaCapsula
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 117 ms

FullyQualifiedName~AbortImpulseTests            (sonda: toda la suite con la mutación 1)
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4

FullyQualifiedName~RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 12 ms

FullyQualifiedName~RcsTranslationTests          (sonda: toda la suite con la mutación 2)
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4

FullyQualifiedName~SeparationAndRcsTests.ElImpulso_DependeDeLasMasas
  Con error Ors.Core.Tests.SeparationAndRcsTests.ElImpulso_DependeDeLasMasas [23 ms]
  Assert.Equal Failure: Values are not within 6 decimal places
   at Ors.Core.Tests.SeparationAndRcsTests.ElImpulso_DependeDeLasMasas in...SeparationAndRcsTests.cs:line 64
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

FullyQualifiedName~FuelFeedTests.UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa
  Con error Ors.Core.Tests.FuelFeedTests.UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa [25 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
   at Ors.Core.Tests.FuelFeedTests.UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa in...FuelFeedTests.cs:line 46
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

FullyQualifiedName~CrewControlTests.UnaCapsulaSinTripulante_NoTieneControl
  Con error Ors.Core.Tests.CrewControlTests.UnaCapsulaSinTripulante_NoTieneControl [8 ms]
  Assert.False Failure
   at Ors.Core.Tests.CrewControlTests.UnaCapsulaSinTripulante_NoTieneControl in...CrewControlTests.cs:line 46
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

Restaurada cada mutación, las cinco pruebas vuelven a verde:

`text
ElImpulsoEscalaConLaMasaDeLaCapsula        => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
AbortImpulseTests (clase)                  => Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4
ConPropulsores_AceleraEnElEjePedido        => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
RcsTranslationTests (clase)                => Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4
ElImpulso_DependeDeLasMasas                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
UnaCapsulaSinTripulante_NoTieneControl     => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
`

## Las dos que no muerden

### 1. `AbortImpulseTests` — el impulso del LES no está fijado

La primitiva es `AbortRules.EscapeImpulse` (`Parts/AbortRules.cs:173-183`):

`csharp
return definition.DryMass * GrainFraction * ExhaustSpeed;
`

Se quitó `DryMass`: el impulso pasa a ser `GrainFraction * ExhaustSpeed` ≈ 13,33
t·m/s para toda torre, tenga la masa que tenga. Las cuatro pruebas siguieron
verdes (`Superado: 4`). El motivo es que ninguna de las cuatro escribe el número:

- `ElAbortoAplicaImpulsoHaciaAfuera` (`AbortImpulseTests.cs:95-97`) sólo pide
  `EscapeDeltaV > 5.0 && < 100.0`; con la cápsula de 1 t el valor mutado es
  13,33, adentro del rango.
- `ElImpulsoEscalaConLaMasaDeLaCapsula` (`:129-132`) compara el momento de las
  dos naves contra sí mismo: `light * 1.0 == heavy * 4.0`. Con impulso constante
  la igualdad se cumple igual, porque el momento **es** el impulso.
- `SinTorreDeEscape_NoHayImpulso` y `ElImpulsoNoAlteraElEmpujeDeLosMotores` no
  tocan la magnitud.

**Aserción que faltaría** (no aplicada), en `ElImpulsoEscalaConLaMasaDeLaCapsula`,
después de las dos líneas 120-121:

`csharp
// El impulso es la calibración declarada: 20 t·m/s sobre la cápsula de 4 t.
Assert.Equal(5.0, heavyAbort.EscapeDeltaV, 6);
`

Con la mutación puesta el valor sería 13,33 / 4 = 3,33 m/s (aritmética sobre
`AbortRules.cs:113`, `:126` y `:120-124`; no medido). La prueba quedaría atada a
la cifra que el comentario de la clase ya declara, y no a una comparación
relativa.

### 2. `RcsTranslationTests` — el eje local no se lleva al mundo

La primitiva es `Vessel.ApplyReactionTranslation` (`Parts/Vessel.cs:672-700`):

`csharp
Vec2d direction = (localAxis / magnitude).Rotate(body.Angle);
`

Se quitó `.Rotate(body.Angle)`: la fuerza sale en el marco local aunque la nave
esté girada. Las cuatro pruebas siguieron verdes (`Superado: 4`), porque todas
arman el cuerpo con `new RigidBody2D(Vec2d.Zero, Vec2d.Zero,...)`
(`RcsTranslationTests.cs:19-23`) y ninguna escribe `Angle`, que queda en cero.

**Aserción que faltaría** (no aplicada), al final de
`ConPropulsores_AceleraEnElEjePedido`:

`csharp
// La nave girada pide el mismo eje local: la fuerza tiene que salir girada.
var turned = WithThrusters;
var turnedBody = Body(turned);
turnedBody.Angle = System.Math.PI / 2.0;
turned.ApplyReactionTranslation(turnedBody, Vec2d.Right, 1.0, 0.05);
turnedBody.Step(0.05, Vec2d.Zero);

Assert.Equal(0.0, turnedBody.Velocity.X, 6);
Assert.Equal(expected, turnedBody.Velocity.Y, 6);
`

**Riesgo aparte, más grande que el diente.** `ApplyReactionTranslation` no tiene
ningún llamador en el árbol: la búsqueda de `ApplyReactionTranslation` en los
`.cs` de `src/`, `tests/` y `game/` devuelve sólo su definición
(`Vessel.cs:672`) y las seis llamadas de la prueba. `FlightSimulator` llama
únicamente a `ApplyReactionControl` (`Physics/FlightSimulator.cs:446`), que es el
giro. Es decir: el RCS traslacional existe como API del núcleo y ninguna capa lo
usa, así que el jugador no lo puede accionar hoy.

## Integridad del árbol

Hash SHA-256 agregado de los `.cs` de `src/` (ruta relativa + hash por archivo,
concatenados en orden y hasheados), antes y después de la tanda:

`text
antes:   files=89 aggregate=C46FF9CCA9B6ADDE5EB87656FFC8A18FEE5651CADE5A46F49DC6E0AA11A2DC27
despues: files=89 aggregate=C46FF9CCA9B6ADDE5EB87656FFC8A18FEE5651CADE5A46F49DC6E0AA11A2DC27
`

Comando (PowerShell, desde la raíz del árbol):

`powershell
$lines = Get-ChildItem src -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
  Sort-Object FullName | ForEach-Object { "$([IO.Path]::GetRelativePath((Get-Location).Path,$_.FullName)) $((Get-FileHash $_.FullName -Algorithm SHA256).Hash)" }
"files=$($lines.Count) aggregate=$(([BitConverter]::ToString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes([string]::Join("`n", $lines)))) -replace '-',''))"
`

## Límites de esta auditoría

- Una mutación por prueba, la más fina que conserva la forma de la regla. No se
  recorrieron las demás guardas de cada primitiva.
- En las dos suites que no muerden se repitió la corrida con el filtro de la
  clase entera para descartar que otra prueba de la misma suite atajara la
  mutación. No se hizo lo mismo en las tres que muerden.
- Las dos aserciones propuestas no se aplicaron: el encargo pide no arreglar.

## Corrección del 29/11/2026

La fila 2 quedó cerrada. `RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido`
(`tests/Ors.Core.Tests/RcsTranslationTests.cs:68`) aplica ahora la aserción que
este informe proponía y no había aplicado, al final del método
(`RcsTranslationTests.cs:105-107`):

`csharp
Assert.Equal(0.0, turnedBody.Velocity.X, 6);
Assert.Equal(expected, turnedBody.Velocity.Y, 6);
`

Medido en este árbol, con `dotnet build` y
`--filter FullyQualifiedName~RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido`:

`text
Vessel.cs:695 "(localAxis / magnitude).Rotate(body.Angle)" → "(localAxis / magnitude)"
  Assert.Equal Failure: Values are not within 6 decimal places
   at Ors.Core.Tests.RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido... RcsTranslationTests.cs:line 105
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

Restaurado `Vessel.cs` y recompilado, la prueba vuelve a verde
(`Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1`) y la suite entera
da `Superado: 8`, no las 4 que tenía el día de la auditoría.

El riesgo de la sección anterior también cambió, y conviene registrarlo:
`ApplyReactionTranslation` ya tiene llamador de producción,
`FlightSimulator.AdvancePhysics` lo invoca en
`src/Ors.Core/Physics/FlightSimulator.cs:468` con el eje del piloto.

## Key Learnings

- Un delta-v "razonable" no es una medición: la única aserción numérica de
  `AbortImpulseTests` es un rango de 5 a 100 m/s, y la prueba que promete escalar
  con la masa del pasajero compara el impulso consigo mismo, así que el impulso
  puede volverse constante sin que nada se ponga rojo.
- Un cuerpo de prueba con `Angle = 0` hace invisible toda conversión de marco: la
  mitad local→mundo del RCS traslacional no tiene una sola aserción, y encima la
  primitiva no tiene llamador fuera de las pruebas.
- El índice no era una fuente de verdad: once de las cincuenta suites que
  listaba como sin auditar ya tenían mutación observada en informes que existían
  en el directorio. Contar suites con un comando, y no con la lista escrita a
  mano, es lo que destapó la diferencia.
