# 486 — `Effective*` quedó sin lector de juego: se retira

## Decisión

Se retiran `GameSettings.EffectiveHeatMultiplier` y
`GameSettings.EffectiveParachuteMultiplier`.

Una línea de justificación: **no tenían lector de producción y su semántica era
justo la que el 472 sacó del vuelo**, porque componían con `GameSettings.Difficulty`
—la preferencia— en vez de con la dificultad de la partida.

El detalle importa: `Main.ApplyFlightSettings` compone desde el 472 con
`HeatMultiplierFor(difficulty)` y `ParachuteMultiplierFor(difficulty)`
(`Main.cs:494-495`), así que las dos propiedades solo las leían la escena y las
pruebas. Darles «lector real» habría significado volver a componer con la
preferencia en algún punto del juego; eso es exactamente el defecto #1 del
`REVISION-479` (calor y paracaídas de una partida guardada con el nivel que la
pantalla de partida nueva dejó escrito). Queda una sola puerta por magnitud, y la
prueba de que sigue mordiendo es la mutación de abajo.

## Rojo del retiro (los lectores, enumerados por el compilador)

Con las dos propiedades borradas y sin tocar nada más, `dotnet build Ors.slnx`
devuelve **trece** `CS1061` distintos (la salida los repite porque compila dos
veces el proyecto de prueba):

`text
tests/Ors.Core.Tests/DifficultyHeatTests.cs(65,39)    tests/Ors.Core.Tests/DifficultyParachuteTests.cs(79,44)
tests/Ors.Core.Tests/DifficultyHeatTests.cs(98,18)    tests/Ors.Core.Tests/DifficultyParachuteTests.cs(113,18)
tests/Ors.Core.Tests/DifficultyHeatTests.cs(119,48)   tests/Ors.Core.Tests/DifficultyParachuteTests.cs(134,48)
tests/Ors.Core.Tests/DifficultyHeatTests.cs(120,69)   tests/Ors.Core.Tests/DifficultyParachuteTests.cs(137,60)
tests/Ors.Core.Tests/DifficultyHeatTests.cs(134,36)   tests/Ors.Core.Tests/DifficultyParachuteTests.cs(164,36)
tests/Ors.Core.Tests/GameDifficultyTests.cs(32,25)    tests/Ors.Core.Tests/DifficultyParachuteTests.cs(185,14)
tests/Ors.Core.Tests/GameDifficultyTests.cs(36,25)    game/Scripts/SelfTest.Fleet.cs(521,42)
tests/Ors.Core.Tests/GameDifficultyTests.cs(53,25)    game/Scripts/SelfTest.Fleet.cs(522,43)
tests/Ors.Core.Tests/GameDifficultyTests.cs(56,25)    game/Scripts/SelfTest.Hud.cs(778,51)
`

Ninguno es de producción: el hallazgo #7 del `REVISION-479` queda confirmado por
el compilador.

## Verde

Cada lector pasa a la puerta que ya usa la producción:

- `SelfTest.Hud.cs:778` → `GameFlow.Settings.ParachuteMultiplierFor(Difficulty.Hard)`.
  Además se quitó la escritura `GameFlow.Settings.Difficulty = Difficulty.Hard`
  de ese bloque (y su restauración): nada la leía ya, porque la puerta toma el
  nivel por argumento.
- `SelfTest.Fleet.cs:521-522` → `HeatMultiplierFor(Difficulty.Hard)` y
  `ParachuteMultiplierFor(Difficulty.Hard)`. Sólo esas dos líneas.
- Las pruebas de calor y paracaídas escriben el simulador por
  `*MultiplierFor(difficulty)`, la misma llamada que `Main.ApplyFlightSettings`.

`dotnet test`: `Correctas! - Con error: 0, Superado: 987, Omitido: 0, Total: 987`.
El conteo es neutro: se retiró `DifficultyHeatTests.ElMultiplicadorEfectivo_NoCambiaElArchivoDeAjustes`,
se reemplazó la gemela de `DifficultyParachuteTests` por
`ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer` y el guardián del
formato quedó con dueño único en
`GameSettingsTests.ElArchivoDeAjustes_GuardaSoloLosCamposGuardables` (lista
exacta de los nueve campos: un campo derivado nuevo ya no pasa inadvertido).

## Equivalencia en la escena

El bloque 5d imprime la misma línea antes y después del retiro:

`text
antes:  FLEETTEST 5d dificultad preset=Hard calor=x0,96/x0,96 paracaidas=x0,43/x0,43 relevo=Dificil 2 tras_relevo=x0,96/x0,43 ok=True
despues: FLEETTEST 5d dificultad preset=Hard calor=x0,96/x0,96 paracaidas=x0,43/x0,43 relevo=Dificil 2 tras_relevo=x0,96/x0,43 ok=True
`

`FLEETTEST OK` y `HUDTEST OK` (`dificultad_paracaidas escena=x0,85 factor=0,85/1,00
hud=41/38 vuelo=40,6/37,6 ok=True`) y `MIXEDTEST OK`.

## Mutación (post-retiro)

`HeatMultiplierFor` devuelve `DifficultyPresets.For(level).el multiplicador termico`
—se le cae el factor del jugador—. Rojo observado en la puerta que quedó viva:

`text
Con error GameDifficultyTests.PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida
Con error DifficultyHeatTests.EnNormal_ElAjusteDelJugador_LlegaSolo
Con error DifficultyHeatTests.ElAjusteDelJugador_SeMultiplicaConElPreset
Con error DifficultyHeatTests.UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo
Con error! - Con error: 4, Superado: 1, Omitido: 0, Total: 5
`

Restaurada la línea, la misma selección vuelve a `Superado: 5`.

## Prosas corregidas por quedar colgadas

`<see cref="...EffectiveHeatMultiplier"/>` y `<see cref="...EffectiveParachuteMultiplier"/>`
citaban un miembro que ya no existe. `GenerateDocumentationFile` está en `false`,
así que no rompían la compilación, pero afirmaban algo falso sobre quién escribe
la perilla:

- `src/Ors.Core/Physics/FlightSimulator.cs:247-248` y `:257-259` →
  `HeatMultiplierFor` / `ParachuteMultiplierFor` sobre la dificultad de la partida.
- `game/Scripts/SettingsPanel.cs:313` → `ParachuteMultiplierFor`.

## Fragmento de documentación

`PRUEBAS.md` no menciona las propiedades retiradas ni los casos renombrados, así
que no hace falta ningún reemplazo de texto por este ítem. El total del árbol no
se movió (987 antes y después).

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», linea del total (linea 23)
antes: Total: 986 casos en 122 suites
despues: Total: 987 casos en 122 suites
comando: dotnet test --list-tests
nota: la cifra 986 ya estaba vencida por una unidad anterior; este ítem no la mueve (987 en ambos extremos) y solo deja la cifra medida hoy. Aplicar con los demás fragmentos de la tanda: si otro fragmento ya escribe 987, este sobra.
`

## Pendiente fuera de la superficie de esta unidad

`analisis/PRUEBAS-DIENTES-CALOR-PARACAIDAS.md` (filas 5 y 12) y
`analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md` (fila 1) siguen citando
`GameSettings.cs:62/:106` y `:95` con el `[JsonIgnore]` de las propiedades
retiradas, y los nombres de caso que cambiaron. No se tocaron: son `analisis/*.md`
fuera de la superficie autorizada.
