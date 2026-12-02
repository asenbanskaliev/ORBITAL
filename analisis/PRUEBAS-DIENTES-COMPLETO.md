# Pruebas con dientes — tanda sobre suites ya auditadas (ítem 220)

Cinco pruebas de `Ors.Core.Tests` que no aparecían en ninguna tabla de
`analisis/PRUEBAS-DIENTES-*.md` ni en `analisis/PRUEBAS-DIENTES.md`, elegidas por
el daño de un falso verde: dos fijan números del balance (masas), dos fijan
guardas de seguridad (sin energía, sobrecalentamiento) y una fija la
persistencia de un campo que se guarda y se restaura.

Método por prueba: mutación mínima en `src/`, `dotnet build`, corrida filtrada
con `--filter`, restauración del archivo, recompilación y corrida filtrada de
control. No se ejecutó la suite completa en ningún momento. Los 89 archivos
`.cs` de `src/` quedaron idénticos por SHA-256 antes y después de la tanda.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `PartCatalogDataTests` | `LosMotores_TienenLaMasaSecaDelVolcado` | `engine_titan`: `DryMass = 12.0` → `11.0` (`src/Ors.Core/Parts/PartCatalog.cs:242`) | `FALLÓ`: `Expected: 12 / Actual: 11`, `PartCatalogDataTests.cs:56`; `Superado: 4` de 5 | **muerde** |
| 2 | `VesselTests` | `MasaTotal_SumaSecasYCombustible` | `tank_2x4`: `DryMass = 2.00` → `2.50` (`src/Ors.Core/Parts/PartCatalog.cs:132`) | `FALLÓ`: `Expected: 9,5 / Actual: 10`, `VesselTests.cs:20` | **muerde** |
| 3 | `PowerTests` | `SinEnergia_ElRcsNoGira` | `DrainReactionControl`: se quita `\|\| PowerStored <= 0` y el retorno por `DrainPower(...) <= 0` (`src/Ors.Core/Parts/Vessel.cs:853-862`) | `FALLÓ`: `Expected: 0 / Actual: 0,00625`, `PowerTests.cs:89` (consume propelente sin batería) | **muerde** |
| 4 | `ThermalTests` | `ReingresoSinEscudo_SinProteccionLaCapsulaTambienSeQuema` | `AdvancePhysics`: `var overheated = _vessel.OverheatedPart;` → `PartInstance? overheated = null;` (`src/Ors.Core/Physics/FlightSimulator.cs:566`) | `FALLÓ`: `modo Physics, pico 2526`, `ThermalTests.cs:237` (`Assert.True(result.Overheated)`) | **muerde** |
| 5 | `PartStateSaveTests` | `UnaBateriaDrenada_SeGuardaDrenadaYNoReviveAlCargar` | `Load`: `ClampPower(..., power)` → `ClampPower(..., part.Definition.PowerStorage)` (`src/Ors.Core/Persistence/SaveGame.cs:514`) | `FALLÓ`: `Expected: 25 / Actual: 120`, `PartStateSaveTests.cs:66` (la batería revive llena al cargar) | **muerde** |

Las cinco fallaron con la mutación aplicada y volvieron a verde con el archivo
restaurado y recompilado (`Superado: 1` en las filas 2 a 5, `Superado: 5` en la
fila 1).

## Pipes escapados (29/11/2026)

La fila 3 escapó los dos pipes de la guarda `DrainReactionControl`: hoy la celda
los escribe como  `\|\| PowerStored <= 0`  y antes los tenía crudos. Es lo
mismo que ya hace `PRUEBAS-DIENTES-TRANSFERENCIA.md:41`, y el motivo es el mismo
en los dos casos: un pipe crudo corta la celda, así que
`tools/cobertura-mutacion.ps1` leía como veredicto el texto `PowerStored <= 0` y
clasificaba la fila `sin clasificar`, cuando la corrida dice `FALLÓ` y el
veredicto escrito es `muerde`. La mutación, el rojo y el veredicto no cambian.

## Aserciones que faltarían

Ninguna de las cinco quedó verde con la regla neutralizada: no hay aserción
faltante que agregar en esta tanda.

## Notas de las mutaciones

- **Fila 1.** La prueba lee el catálogo de producción, así que el dato mutado es
  el mismo que vigila; el veredicto no depende de una constante compartida con
  el oráculo. El `[Theory]` cubre las cinco masas secas de motor y la mutación
  se aplicó sólo a la quinta.
- **Fila 3.** La guarda de "sin energía" está duplicada en producción:
  `Vessel.cs:853` (`PowerStored <= 0`) y `Vessel.cs:859` (`DrainPower(...) <= 0`).
  Neutralizar una sola deja la prueba en verde, porque la otra devuelve cero;
  la mutación que la mata tiene que tocar las dos. La prueba no distingue cuál
  de las dos guardas actúa.
- **Fila 4.** El `null` elimina la cadena entera (sobrecalentamiento →
  desprendimiento → pérdida del mando). La prueba fija los dos extremos: el
  indicador `Overheated` y `FlightMode.Destroyed`.
- **Fila 5.** La mutación conserva la forma de la restauración (llama a
  `ClampPower` con la firma intacta) y sólo reemplaza el valor leído del archivo
  por la capacidad. La prueba muere en la igualdad del valor, no en la
  presencia de la clave en el JSON.

## Descartada antes de la tabla

`ThermalTests.Calor_UnaPiezaFueraDeTolerancia_InvalidaLaNave` se había elegido
como guarda de sobrecalentamiento. Se descartó porque **ya tiene fila de
auditoría**: `analisis/PRUEBAS-DIENTES.md:37` (ítem 48) la auditó mutando la
comparación a la constante global `6000.0`. El índice no la cita porque
`tools/cobertura-mutacion.ps1` lee `analisis/PRUEBAS-DIENTES-*.md`, no
`analisis/PRUEBAS-DIENTES.md`; la prueba no es un hueco.

Antes de descartarla se midió una mutación fina, que el informe del ítem 48 no
registra: `Vessel.OverheatedPart` con
`part.Temperature > part.Definition.HeatTolerance * 2`
(`src/Ors.Core/Parts/Vessel.cs:299`) da `FALLÓ` en `Assert.Same`,
`ThermalTests.cs:300`, con `Expected: tank_2x4#1@(0,0) / Actual: null`. La prueba
acota la tolerancia a un factor de 2 sobre el valor de la pieza, no sólo a "hay
algún umbral".

## Cobertura de la tanda

Cinco pruebas nuevas con mutación observada. El grupo "en suite auditada, sin
mutación" baja de 508 a 503; el total de pruebas con mutación observada pasaría
de 126 a 131 de 646. El índice y el script no se tocaron.

## Key Learnings

- Las cinco mordieron porque escriben el número a mano: masa del motor, masa de
  la nave, saldo de energía y carga restaurada. Las que no muerden en este
  repositorio son, sin excepción, las que derivan su expectativa de la misma
  constante que vigilan.
- La guarda de "sin energía" del RCS está escrita dos veces (`Vessel.cs:853` y
  `Vessel.cs:859`) y esa redundancia oculta el aporte de cada una: una mutación
  de un solo punto sigue verde.
- El recuento del índice se queda corto por el patrón de archivo: `PRUEBAS-DIENTES.md`
  (el informe original del ítem 48) queda fuera del glob
  `PRUEBAS-DIENTES-*.md`, así que sus seis filas no se cuentan aunque existan.
