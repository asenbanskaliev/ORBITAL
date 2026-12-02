# C17 — corrección de los siete defectos de C15 (ítem 584)

C15 dejó siete defectos con su prueba reducida en `Skip`. Esta unidad quita los
diez `Skip` (siete reducidas y tres campañas de contrato incompleto), corrige
cada defecto con una validación explícita en el lector y deja las diez pruebas
en verde. Ninguna prueba se debilitó ni se cambió de umbral: la única edición en
las pruebas es quitar el `Skip` y actualizar el comentario que describía el
hallazgo.

## Las siete guardas

| # | Lector | Guarda | Archivo |
| --- | --- | --- | --- |
| C15-1 | partida | `RequireFinite` sobre `Time`, `PositionX`, `PositionY`, `VelocityX`, `VelocityY` y `Angle` antes de construir el simulador | `src/Ors.Core/Persistence/SaveGame.cs:1210` |
| C15-2 | partida | `PartCell.ErrorOf` antes de `AddPart` | `src/Ors.Core/Persistence/SaveGame.cs:1096` |
| C15-3 | partida | `RequireFinite` sobre `Temperature` e `Integrity` de cada pieza | `src/Ors.Core/Persistence/SaveGame.cs:1144` |
| C15-4 | partida | rechazo si no queda ninguna pieza unida, antes de reconstruir etapas | `src/Ors.Core/Persistence/SaveGame.cs:1189` |
| C15-5 | partida | `StageIndex` en `0..Vessel.MaxStages-1`, comprobado antes de asignarlo y de reservar etapas | `src/Ors.Core/Persistence/SaveGame.cs:1132` |
| C15-6 | diseños | `PartCell.ErrorOf` antes de `AddPart` | `src/Ors.Core/Persistence/VesselDesignStore.cs:140` |
| C15-7 | catálogo | `RequireNonNegative` sobre las diez magnitudes de la pieza | `src/Ors.Core/Parts/PartLibraryFile.cs:195` |

Reglas nuevas, una sola vez cada una:

- `src/Ors.Core/Parts/PartCell.cs` — regla compartida de la celda entre el plano
  y la partida (mismo patrón que `ScaledNumbers.ErrorOf`: el motivo lo traduce
  cada lector a su excepción). Evita que una ruta corrija la celda y la otra no.
- `Vessel.MaxStages = 64` (`src/Ors.Core/Parts/Vessel.cs:47`) — cota con nombre
  y motivo escrito. No se puede acotar por la cantidad de piezas: las etapas ya
  separadas siguen contando para el índice de las que quedan, así que un cohete
  de tres etapas del que solo queda la cápsula declara la etapa 2 con una pieza.
  La guarda corre antes de `RebuildStagesFromParts`, de modo que el caso de
  300 000 se rechaza **sin reservar** las etapas.
- `PartLibraryFile.cs:299` y `:308` — `RequireNonNegative` para `double?` e
  `int?`, con la misma forma que las dimensiones (`!(x >= 0)`).

C15-7 cubre además `CrashTolerance`, que C15 no enumeraba: es una tolerancia de
la misma familia y ya estaba en la lista de finitud de `RequireFinite`. El
catálogo de fábrica no tiene ningún valor negativo, así que no cambia ninguna
pieza existente.

## Evidencia

Reproducción previa (los diez `Skip` quitados, antes de la corrección):

`text
Con error FuzzSaveGameTests.UnTiempoNoFinito_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.SaveGameException)
Con error FuzzSaveGameTests.UnaCeldaNoFinita_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.SaveGameException)
Con error FuzzSaveGameTests.UnaTemperaturaNoFinita_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.SaveGameException)
Con error FuzzSaveGameTests.UnaPartidaSinPiezasUnidas_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.SaveGameException)
Con error FuzzSaveGameTests.UnIndiceDeEtapaDesmedido_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.SaveGameException)
Con error FuzzVesselDesignTests.UnaCeldaNoFinita_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Persistence.DesignException)
Con error FuzzPartLibraryTests.UnaTripulacionNegativa_SeRechaza
  Assert.Throws Failure: No exception was thrown  Expected: typeof(Ors.Core.Parts.PartLibraryException)
Con error FuzzSaveGameTests.CampanaDePartidas_DejaEstadoFinito
  SaveGameService.Load: 35 caso(s) fuera del contrato (semilla 20261201, 100 casos).
  no-finito-Time: 2 problema(s); muestra: no-finito-Time: el tiempo cargado no es finito (∞)
Con error FuzzVesselDesignTests.CampanaDeDisenos_DejaLaNaveFinita
  VesselDesignStore.FromJson: 10 caso(s) fuera del contrato (semilla 20261201, 100 casos).
  no-finito-GridX: 5 problema(s); muestra: no-finito-GridX: la nave quedó con inercia NaN
Con error FuzzPartLibraryTests.CampanaDeCatalogos_DejaCifrasValidas
  PartLibraryLoader.FromJson: 2 caso(s) fuera del contrato (semilla 20261201, 100 casos).
  creados-negativos: 2 problema(s); muestra:... quedó con masa 1,5, combustible 0 o tripulación -1
`

Después:

`text
Correctas! - Con error: 0, Superado: 18, Omitido: 0, Total: 18, Duración: 107 ms - Ors.Core.Tests.dll (net8.0)
Correctas! - Con error: 0, Superado: 1107, Omitido: 0, Total: 1107, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.
`

## Mutación de cada guarda

Cada guarda se quitó, se corrió su prueba reducida y se observó el rojo; después
se restituyó con `dotnet build -t:Rebuild` y la suite completa volvió a 1107.

| Mutación aplicada | Rojo observado |
| --- | --- |
| C15-1: `RequireFinite` del estado del vuelo reemplazado por asignación directa | `UnTiempoNoFinito_SeRechaza`: `Con error: 1, Superado: 0` |
| C15-2: `PartCell.ErrorOf` reemplazado por `string.Empty` en la partida | `FuzzSaveGameTests.UnaCeldaNoFinita_SeRechaza`: `Con error: 1` |
| C15-3: `Temperature`/`Integrity` asignados sin `RequireFinite` | `UnaTemperaturaNoFinita_SeRechaza`: `Con error: 1` |
| C15-4: condición de pieza unida forzada a falsa | `UnaPartidaSinPiezasUnidas_SeRechaza`: `Con error: 1` |
| C15-5: `\|\|` cambiado por `&&` en el rango de etapa | `UnIndiceDeEtapaDesmedido_SeRechaza`: `Con error: 1` |
| C15-6: `PartCell.ErrorOf` reemplazado por `string.Empty` en el plano | `FuzzVesselDesignTests.UnaCeldaNoFinita_SeRechaza`: `Con error: 1` |
| C15-7: las diez llamadas a `RequireNonNegative` quitadas | `UnaTripulacionNegativa_SeRechaza`: `Con error: 1` |

## Fragmentos para PRUEBAS.md

Los tres primeros reemplazan las filas equivalentes de `C15-fuzzing.md`, que
hablan de «hallazgos aplazados» y ya no son ciertas. El total no cambia: los
diez casos aplazados pasan a superados y siguen siendo 1107 en 136 suites
(`dotnet test --list-tests`, agrupando por clase).

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», fila `FuzzPartLibraryTests`
antes: | `FuzzPartLibraryTests` | 4 | Campaña de 100 catalogos de piezas: solo `PartLibraryException` vale como rechazo y ninguna pieza aceptada conserva un número no finito. Un hallazgo aplazado documenta que las magnitudes negativas fuera de masa y combustible se aceptan (C15-7). |
despues: | `FuzzPartLibraryTests` | 4 | Campaña de 100 catálogos de piezas: solo `PartLibraryException` vale como rechazo y una pieza aceptada deja todos sus números finitos y sus magnitudes no negativas: masa, combustible, tripulación, tolerancias, impulso de separación, área de paracaídas, duración de combustión y las tres cifras de energía. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», fila `FuzzSaveGameTests`
antes: | `FuzzSaveGameTests` | 10 | Campañas de fuzzing de la partida guardada (riesgo R19): 100 entradas para `Load`, 100 para `ReadWorld` y 100 para `ReadTutorials`, con semilla 20261201 y tope de 1 MiB y 30 s. Cinco hallazgos aplazados: estado del vuelo no finito, celda no finita, temperatura e integridad sin validar, nave de masa cero e índice de etapa desmedido. |
despues: | `FuzzSaveGameTests` | 10 | Campañas de fuzzing de la partida guardada (riesgo R19): 100 entradas para `Load`, 100 para `ReadWorld` y 100 para `ReadTutorials`, con semilla 20261201 y tope de 1 MiB y 30 s, más las cinco pruebas reducidas de C15 en este lector. Una partida aceptada deja el vuelo y cada pieza con números finitos, la nave con masa positiva, los índices de etapa en rango y se vuelve a escribir. |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», fila `FuzzVesselDesignTests`
antes: | `FuzzVesselDesignTests` | 4 | Campaña de 100 planos: solo `DesignException` vale como rechazo y un plano aceptado deja masa, inercia y celdas finitas. Un hallazgo aplazado documenta que una celda no finita deja la inercia en NaN (C15-6). |
despues: | `FuzzVesselDesignTests` | 4 | Campaña de 100 planos: solo `DesignException` vale como rechazo y un plano aceptado deja masa, inercia, centro de masa y celdas finitas. |
comando: dotnet test --list-tests
`
