# Pruebas con dientes — impacto, térmicas y escombros

Auditoría por mutación del ítem 153. Una mutación mínima por regla, `dotnet build`
y `--filter` de una sola prueba. Base: `dotnet test` de las cinco pruebas elegidas
en verde antes de empezar.

Nota de alcance: en este árbol **no existe `ImpactTests.cs`**. La suite de impacto
es `PartIntegrityTests.cs`, que contiene las pruebas de daño por pieza y de umbral
catastrófico. Se auditó esa.

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | PartIntegrityTests | `DosGolpesSuaves_RompenLoQueUnoFuerte` | `ImpactDamageFactor 0.7 → 0.4` (`src/Ors.Core/Physics/FlightSimulator.cs:87`) | `PartIntegrityTests.cs:148` — «dos golpes suaves sueltan lo que uno solo no» | **FALLÓ** |
| 2 | PartIntegrityTests | `UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | `CatastrophicImpactFactor 4.0 → 5.0` (`FlightSimulator.cs:94`) | `PartIntegrityTests.cs:216` — «el golpe tiene que pasar el umbral: 22,96 contra 27,50» | **FALLÓ** (solo al alza; ver 2b) |
| 2b | PartIntegrityTests | idem | `CatastrophicImpactFactor 4.0 → 3.0` (`FlightSimulator.cs:94`) | verde | **SIGUIÓ VERDE** — el test deriva su umbral de la misma constante |
| 3 | ThermalTests | `Temperatura_CalientaRapidoYEnfriaLento` | `HeatingTau 4.0 → 40.0` (`src/Ors.Core/Physics/ThermalModel.cs:49`) | `ThermalTests.cs:135` — «caliente=25» | **FALLÓ** |
| 4 | ThermalTests | `EnElVacio_ElEnfriamientoSigueLaConstanteDeTiempoDeclarada` | `VacuumCoolingTau 150 → 200` (`ThermalModel.cs:66`) | `ThermalTests.cs:377` — expected 16,484… actual 44,808… | **FALLÓ** |
| 5 | DebrisTests | `MasEscombrosQueElTope_DescartanLosMasViejos` | `MaxDebris 32 → 16` (`FlightSimulator.cs:73`) | verde | **SIGUIÓ VERDE** |
| 6 | DebrisTests | `MasEscombrosQueElTope_DescartanLosMasViejos` | `_debris.RemoveAt(0) → RemoveAt(_debris.Count - 1)` (`FlightSimulator.cs:995`) | `DebrisTests.cs:255` — `Assert.NotSame` Failure: Values are the same instance | **FALLÓ** |

## Las que no muerden

**#5 — tope de escombros (`MaxDebris`).** La prueba arma `MaxDebris + 1` aletas y
afirma `sim.Debris.Count == FlightSimulator.MaxDebris`: el fixture crece junto con
la constante, así que cualquier valor del tope la deja verde. Para morder falta
anclar el número y usar una cantidad fija mayor que el tope:

`csharp
// La prueba tiene que fijar el tope, no leerlo.
Assert.Equal(32, FlightSimulator.MaxDebris);

// Fixture de tamaño literal, independiente de la constante.
for (int i = 0; i < 40; i++) { fins.Add(vessel.AddPart(PartCatalog.Require("fin_small"), i, 0)); }...
Assert.Equal(32, sim.Debris.Count);
Assert.Same(fins[8], sim.Debris[0]);   // se descartaron los 8 más viejos
Assert.Same(fins[^1], sim.Debris[^1]);
`

**#2b — factor catastrófico a la baja.** `...:212` calcula
`catastrophicSpeed = sim.CrashSpeed * FlightSimulator.CatastrophicImpactFactor`,
de modo que el umbral esperado se mueve con la constante. Al subirla (4 → 5) el
impacto real (22,96 m/s) queda corto y la prueba falla; al bajarla (4 → 3) tanto el
umbral como el resultado acompañan y la prueba no distingue. Falta una aserción con
el literal, por ejemplo `Assert.Equal(4.0, FlightSimulator.CatastrophicImpactFactor)`
o una caída calibrada contra `5.5 * 4` escrito a mano.

## Superficie restaurada

SHA-256 agregado sobre los 89 `.cs` de `src/` (excluye `obj/` y `bin/`, generados
por `dotnet build`):

`text
antes:  36f8cb0abd46e49832e27a3928676868424f439feed7b6ad06771e2ea15b18cf
despues:36f8cb0abd46e49832e27a3928676868424f439feed7b6ad06771e2ea15b18cf
IDENTICO=True
`

Sin recuento de mutaciones pendientes. Pruebas elegidas tras restaurar: 5/5 en
verde.

`text
status: completed
summary: Cinco de seis reglas muerden. El tope de escombros no muerde porque el test lee la misma constante que muta.
files_changed:
  - analisis/PRUEBAS-DIENTES-IMPACTO.md: informe de la auditoría por mutación (ítem 153)
evidencia:
  - dotnet test --filter (base, el prefijo tambien captura WaterTests): Correctas! - Con error: 0, Superado: 6, Total: 6
  - dotnet test --filter (5 elegidas), tras restaurar: Correctas! - Con error: 0, Superado: 5, Total: 5
  - src/ hash agregado: 36f8cb0abd46e49832e27a3928676868424f439feed7b6ad06771e2ea15b18cf (antes) = 36f8cb0abd46e49832e27a3928676868424f439feed7b6ad06771e2ea15b18cf (después)
mutation:
  - ImpactDamageFactor 0.7→0.4: rojo en PartIntegrityTests.cs:148
  - CatastrophicImpactFactor 4.0→5.0: rojo en PartIntegrityTests.cs:216; 4.0→3.0: verde (ciega a la baja)
  - HeatingTau 4.0→40.0: rojo en ThermalTests.cs:135
  - VacuumCoolingTau 150→200: rojo en ThermalTests.cs:377
  - MaxDebris 32→16: verde (no muerde)
  - RemoveAt(0)→RemoveAt(Count-1): rojo en DebrisTests.cs:255
risks:
  - No existe ImpactTests.cs; se auditó PartIntegrityTests.cs como suite de impacto.
  - La prueba del tope de escombros (#5) queda ciega a cualquier valor de MaxDebris; la aserción que falta está en este informe, sin aplicar.
  - La prueba del umbral catastrófico (#2) solo detecta cambios al alza: deriva el umbral de la misma constante (PartIntegrityTests.cs:212).
`

## Key Learnings

- El patrón peligroso es la prueba que **lee del código la misma constante que verifica**: `MaxDebris` y `CatastrophicImpactFactor` quedan ciegos a la baja porque el fixture y el umbral se recalculan con la constante mutada.
- La prueba de `VacuumCoolingTau` sí muerde porque escribe `150` a mano y compara contra `900·e^(-600/150)`: anclar el literal es lo que convierte una prueba en diente.
- El factor de daño y las constantes térmicas están bien sujetos: mutaciones de ±10× producen rojo inmediato en la línea esperada.

## Corrección del 29/11/2026 (padre)

Los ítems 160 y 161 aplicaron las dos aserciones que este informe pedía. Hoy `MaxDebris` a 16 falla en `DebrisTests.cs:258` (`Expected: 32 / Actual: 16`) y `CatastrophicImpactFactor` a 3.0 y a 5.0 fallan en `PartIntegrityTests.cs:219` (`Expected: 22 / Actual: 16,5` y `27,5`). Las filas 5 y 2b quedan como registro de la auditoría original.
