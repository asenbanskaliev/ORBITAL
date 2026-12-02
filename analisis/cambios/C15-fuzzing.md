# C15 — fuzzing de entradas inesperadas (ítem 583)

> Corregido en C17 (ítem 584): los siete defectos de esta nota tienen su guarda
> y sus diez casos aplazados ya no llevan `Skip`. Ver `C17-fuzzing.md` para el
> código, la evidencia y las filas de `PRUEBAS.md` que reemplazan a las de acá.

Campañas de fuzzing sobre los lectores de archivos del núcleo. Objetivo del
ítem: encontrar excepciones fuera del tipo de validación declarado, bucles sin
salida, estado no finito y pérdida de datos. Lo que se encontró **no se
corrigió**: eso es C17. Cada defecto queda con una prueba reducida y con `Skip`,
y esta nota dice exactamente qué hacer.

## Lectores atacados

| Lector | Archivo de prueba | Campaña |
| --- | --- | --- |
| `SaveGameService.Load` | `tests/Ors.Core.Tests/FuzzSaveGameTests.cs` | 100 casos |
| `SaveGameService.ReadWorld` | idem | 100 casos |
| `SaveGameService.ReadTutorials` | idem | 100 casos |
| `PartLibraryLoader.FromJson` | `FuzzPartLibraryTests.cs` | 100 casos |
| `VesselDesignStore.FromJson` | `FuzzVesselDesignTests.cs` | 100 casos |
| `GameSettingsStore.FromJson` | `FuzzGameSettingsTests.cs` | 100 casos |
| `KeyBindingsStore.FromJson` y `.Load` | `FuzzKeyBindingsTests.cs` | 100 casos |
| `CareerState.FromJson` | `FuzzCareerTests.cs` | 100 casos |
| `CareerUpgrades.FromJson` | idem | 100 casos |
| `ChallengeProgress.FromJson` | `FuzzChallengeProgressTests.cs` | 100 casos |

`FuzzCorpus.cs` es el generador compartido: semilla fija **20261201**, tope de
**1 MiB** por entrada y tope de **30 s** por campaña. Las familias fijas son
válido, vacío, truncado, corrupto, gigante y números no finitos; el resto del
corpus es aleatorio determinista. `NaN` e `Infinity` no son JSON válido y el
lector los rechaza antes de que exista un número, así que el vector real de un
valor no finito es el desbordamiento `1e400`, que sí es JSON válido y desborda a
infinito en `System.Text.Json`.

Duración medida con el runner (el «Duración» de cada clase, una corrida por
clase):

`text
FuzzSaveGameTests            155 ms
FuzzPartLibraryTests          69 ms
FuzzVesselDesignTests         69 ms
FuzzGameSettingsTests         57 ms
FuzzKeyBindingsTests         248 ms
FuzzCareerTests               59 ms
FuzzChallengeProgressTests    46 ms
`

## Sin fallos

Estas campañas no encontraron nada fuera del contrato y quedan verdes:

- `ReadWorld` y `ReadTutorials` (100 casos cada una, solo `SaveGameException`).
- `GameSettingsStore.FromJson`: nunca lanza; el recorte de rango absorbe el
  infinito (`Math.Clamp(∞, 0, 1)` es 1) y los enums fuera de rango caen al de
  fábrica.
- `KeyBindingsStore`: `Clamped` deja todas las acciones con tecla, sin repetidas
  ni reservadas, y la lectura tolerante nunca lanza.
- `CareerState.FromJson` y `CareerUpgrades.FromJson`: fondos, misiones,
  desbloqueos y mejoras quedan válidos en los 200 casos.
- `ChallengeProgress.FromJson`: el orden de los pasos y la marca de completo se
  sostienen en los 100 casos.

## Hallazgos

Los siete están documentados como pruebas con `Skip`. Si el padre prefiere un
archivo aparte, se mueven sin tocar el cuerpo: cada uno es un `[Fact]` con su
texto mínimo pegado. **Recomendación: dejar el `Skip` con el motivo escrito**,
porque la suite sigue verde y C17 solo tiene que quitar la marca cuando corrija.

### C15-1 (R19, P0) — la partida se acepta con el reloj, la posición, la velocidad y la actitud no finitos

`SaveGameService.Load` valida la finitud de las cantidades por recurso, del gas,
de la carga, del ángulo de vectorización, de la tripulación y del anillo de
gravedad, pero **no** la del estado del vuelo que copia en
`FlightSimulator.RestoreState` (`src/Ors.Core/Persistence/SaveGame.cs:1168-1189`).
Consecuencia medible: la partida se carga con `Time = ∞` y **no se puede volver a
guardar**, porque el escritor se niega a escribir un infinito
(`ArgumentException:.NET number values such as positive and negative infinity
cannot be written as valid JSON`). Es pérdida de datos: se abre y no se cierra.

Caso mínimo (`FuzzSaveGameTests.UnTiempoNoFinito_SeRechaza`):

`json
{
  "Version": 5,
  "Time": 1e400,
  "BodyCodeName": "Earth",
  "Vessel": { "Name": "Prueba", "Parts": [ { "DefinitionId": "capsule_small", "GridX": 0, "GridY": 0, "Rotation": 0 } ] }
}
`

Alcanza también a `PositionX`, `PositionY`, `VelocityX`, `VelocityY`, `Angle`,
`Temperature`, `Integrity`, `GridX` y `GridY` (familias del corpus con esos
nombres).

### C15-2 (R19, P0) — una celda no finita deja la nave con inercia NaN

`Vessel.AddPart` acepta una celda infinita y `RecalculateMassProperties`
(`src/Ors.Core/Parts/Vessel.cs:490-539`) promedia posiciones sin comprobar que
sean finitas: el centro de masa y la inercia salen NaN y la nave cargada no se
puede volar. Caso mínimo (`FuzzSaveGameTests.UnaCeldaNoFinita_SeRechaza`): la
partida anterior con `"GridX": 1e400`.

### C15-3 (R19, P1) — temperatura e integridad sin validar

`src/Ors.Core/Persistence/SaveGame.cs:1114-1119` copia `Temperature` e
`Integrity` tal cual, cuando el gas, la carga y el ángulo de vectorización de la
misma pieza sí se validan. Caso mínimo
(`FuzzSaveGameTests.UnaTemperaturaNoFinita_SeRechaza`): la partida mínima con
`"Temperature": 1e400` en la pieza.

### C15-4 (R19, P1) — una partida sin ninguna pieza unida se acepta con masa 0

`Attached` sale del archivo y `RebuildStagesFromParts` no exige que quede alguna
pieza unida: la nave cargada tiene masa 0 y el simulador la acepta. Caso mínimo
(`FuzzSaveGameTests.UnaPartidaSinPiezasUnidas_SeRechaza`): la partida mínima con
`"Attached": false`.

### C15-5 (R19, P0) — el índice de etapa es una orden de reserva de memoria

`Vessel.RebuildStagesFromParts` (`src/Ors.Core/Parts/Vessel.cs:1577-1599`)
reserva una `VesselStage` por cada índice hasta `max(StageIndex)`, sin acotarlo
contra la cantidad de piezas. Con `"StageIndex": 2147483647` la carga no termina
y agota la memoria del proceso: es el «bucle sin salida» que el ítem pide cazar.
El caso reducido usa **300 000**, que es la misma regla con un costo medible y
sin matar al runner (`FuzzSaveGameTests.UnIndiceDeEtapaDesmedido_SeRechaza`).

### C15-6 (R43, P1) — el plano acepta una celda no finita

Mismo hueco que C15-2 en el otro lector:
`VesselDesignStore.Restore` (`src/Ors.Core/Persistence/VesselDesignStore.cs:136-140`)
no valida `GridX`/`GridY`, y la nave vuelve con inercia NaN. Caso mínimo
(`FuzzVesselDesignTests.UnaCeldaNoFinita_SeRechaza`):

`json
{
  "Version": 2,
  "Name": "Prueba",
  "Parts": [ { "DefinitionId": "capsule_small", "GridX": 1e400, "GridY": 0, "Rotation": 0 } ]
}
`

### C15-7 (R43, P1) — el catálogo de piezas acepta magnitudes negativas

`PartLibraryLoader.FromFile` (`src/Ors.Core/Parts/PartLibraryFile.cs:169-204`)
comprueba la finitud de los quince campos numéricos y el signo de la masa seca y
del combustible, pero no el de las demás magnitudes. Una `CrewCapacity` negativa
se acepta; el mismo hueco alcanza a `HeatTolerance`, `GimbalRange`,
`SeparationImpulse`, `ParachuteArea`, `BurnSeconds`, `PowerStorage`,
`PowerGeneration` y `PowerConsumption`. Caso mínimo
(`FuzzPartLibraryTests.UnaTripulacionNegativa_SeRechaza`):

`json
{
  "Version": 1,
  "Name": "Prueba",
  "Parts": [ { "Id": "capsula_prueba", "Category": "Command", "CrewCapacity": -1 } ]
}
`

## Qué hacer con las pruebas

Cada lector tiene dos campañas cuando su contrato tiene dos mitades:

1. **La que se cumple hoy** (verde): solo se acepta el tipo de excepción
   declarado como rechazo y la campaña no supera el tope de tiempo.
2. **La que documenta el hallazgo** (`Skip`): exige además estado finito y
   partida reescribible. Se enciende cuando C17 corrija; el motivo del `Skip`
   nombra el archivo y la línea.

Las siete pruebas reducidas siguen la misma regla: contienen el texto mínimo y
el `Skip` dice qué corregir. Total aplazado: **10** casos (7 reducidos y 3
campañas de contrato incompleto).

## Fragmentos para PRUEBAS.md

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», línea del total
antes: Total: 1080 casos en 129 suites
despues: Total: 1107 casos en 136 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: párrafo que explica el conteo («Salió de dotnet test --list-tests...»)
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1080. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1107. La
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: párrafo «El conteo sale de dotnet test --list-tests...»
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1080 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1107 (el
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», después de la fila `FuelPipeTests` y antes de `GameDifficultyTests`
antes: falta la fila
despues: | `FuzzCareerTests` | 3 | Campaña de 100 entradas por lector de carrera (`CareerState.FromJson` y `CareerUpgrades.FromJson`) con semilla 20261201: válidas, truncadas, corruptas, vacías, gigantes y con números no finitos; solo `CareerException` vale como rechazo y un estado aceptado no deja fondos no finitos ni desbloqueos que no existan. |
despues: | `FuzzChallengeProgressTests` | 2 | Campaña de 100 entradas de progreso de desafíos: el orden de los pasos es un prefijo exacto, la marca de completo coincide con los pasos y ninguna entrada se repite. |
despues: | `FuzzGameSettingsTests` | 2 | Campaña de 100 entradas de ajustes: la lectura tolerante nunca lanza y todo valor vuelve dentro de rango, con enums definidos y una resolución soportada; el infinito del desbordamiento `1e400` se recorta. |
despues: | `FuzzKeyBindingsTests` | 2 | Campaña de 100 entradas de teclas: solo `KeyBindingsException` vale como rechazo, y un mapa aceptado tiene todas las acciones, sin teclas repetidas, reservadas ni en blanco; la lectura tolerante nunca lanza. |
despues: | `FuzzPartLibraryTests` | 4 | Campaña de 100 catalogos de piezas: solo `PartLibraryException` vale como rechazo y ninguna pieza aceptada conserva un número no finito. Un hallazgo aplazado documenta que las magnitudes negativas fuera de masa y combustible se aceptan (C15-7). |
despues: | `FuzzSaveGameTests` | 10 | Campañas de fuzzing de la partida guardada (riesgo R19): 100 entradas para `Load`, 100 para `ReadWorld` y 100 para `ReadTutorials`, con semilla 20261201 y tope de 1 MiB y 30 s. Cinco hallazgos aplazados: estado del vuelo no finito, celda no finita, temperatura e integridad sin validar, nave de masa cero e índice de etapa desmedido. |
despues: | `FuzzVesselDesignTests` | 4 | Campaña de 100 planos: solo `DesignException` vale como rechazo y un plano aceptado deja masa, inercia y celdas finitas. Un hallazgo aplazado documenta que una celda no finita deja la inercia en NaN (C15-6). |
comando: dotnet test --list-tests
`
