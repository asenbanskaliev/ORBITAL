# Pruebas dientes menores (ítem 181)

Cinco suites que no tenían auditoría por mutación. Una mutación mínima por
suite, sobre la prueba más fina, con `dotnet build` y `--filter` a esa sola
prueba. **Muerden 4 de 5**; una de ellas con diente corto.

Las filas 3 y 4 cambiaron después: los ítems 187 y 188 cerraron los huecos que
este informe describe, y el nombre `LosValoresDeFabrica_SonRazonables` ya no
existe. El detalle está en «Corrección del 29/11/2026», al final.

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `RcsTranslationTests` | `ConPropulsores_AceleraEnElEjePedido` | `src/Ors.Core/Parts/Vessel.cs:694` quitar `* authority` del empuje traslacional | FALLÓ, `RcsTranslationTests.cs:79` | muerde |
| 2 | `FuelFeedTests` | `LaEtapaActivaSeConsumePrimero` | `src/Ors.Core/Parts/Vessel.cs:1028` invertir la preferencia de etapa (`? 0: 1` → `? 1: 0`) | FALLÓ, `FuelFeedTests.cs:76` | muerde |
| 3 | `TutorialTests` | `ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido` | `src/Ors.Core/Tutorials/FlightTutorial.cs:77` quitar `tutorial.IsCompleted("altitude") &&` del paso `landed` | SIGUIÓ VERDE | no muerde |
| 4 | `GameSettingsTests` | `LosValoresDeFabrica_SonRazonables` | `src/Ors.Core/Settings/GameSettings.cs:23` default `MaxPhysicsTimewarpIndex` 3 → 4 | FALLÓ, `GameSettingsTests.cs:19` | muerde, **diente corto** |
| 5 | `SoundBankTests` | `ElBeep_TieneLaFrecuenciaPedida` | `src/Ors.Core/Audio/SoundBank.cs:124` `frequency` → `frequency * 1.5` | FALLÓ, `SoundBankTests.cs:123` | muerde |

`SoundBankTests` sí tiene primitivas en el núcleo: el banco vive en
`src/Ors.Core/Audio/SoundBank.cs`, no en `game/`. No hubo que degradar la
auditoría.

## Las que no muerden

**3. `TutorialTests` — falta la aserción del guardián `landed`.** La prueba nunca
llega a evaluar `landed` con `altitude` pendiente: `Evaluate` sólo mira
`tutorial.Current`, y `landed` recién es actual cuando `altitude` ya se
completó (`Tutorial.Current` es el primer paso sin completar). Quitar el
guardián es inobservable por el orden. La aserción que faltaría: construir
`new Tutorial(new[] { new TutorialStep { Id = "launch" }, new TutorialStep { Id = "landed" } })`
—el constructor y el record son públicos— y evaluar contra un simulador en
`FlightMode.Landed`; con el guardián, `landed` sigue pendiente, sin él se
completa. Sin ese caso, el "orden se refuerza de dos formas" del comentario queda
con una sola forma probada.

**4. `GameSettingsTests` — diente corto.** El default 4 se detecta sólo porque
sale de `0..3`; un default equivocado dentro de rango pasa. Observado: `3 → 2`
dejó la prueba **verde**. La aserción que faltaría es el valor literal, por
ejemplo `Assert.Equal(3, GameSettings.Default.MaxPhysicsTimewarpIndex)` (hoy
`UnArchivoRoto_…` y `UnArchivoVacio_…` comparan contra `GameSettings.Default`,
es decir, contra sí mismos).

## Evidencia

`text
# Baseline (antes de mutar), las cinco:
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1

# 1  Vessel.cs:694 "double thrust = ratedThrust * MathUtil.G0 * authority;" → "* MathUtil.G0;"
  Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0,013301 (rounded from 0,013300760043431054)
Actual:   0,026602000000000001 (rounded from 0,026601520086862108)
     at Ors.Core.Tests.RcsTranslationTests.ConPropulsores_AceleraEnElEjePedido... RcsTranslationTests.cs:line 79
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 2  Vessel.cs:1028 "? 0: 1" → "? 1: 0"
  Assert.Equal Failure: Values are not within 9 decimal places
Expected: 31 (rounded from 31)
Actual:   36 (rounded from 36)
     at Ors.Core.Tests.FuelFeedTests.LaEtapaActivaSeConsumePrimero... FuelFeedTests.cs:line 76
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 3  FlightTutorial.cs:77 "landed" sin el guardián de altitude
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1

# 4  GameSettings.cs:23 default 3 → 4
  Assert.InRange Failure: Value not in range
Range:  (0 - 3)
Actual: 4
     at Ors.Core.Tests.GameSettingsTests.LosValoresDeFabrica_SonRazonables... GameSettingsTests.cs:line 19
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# 4b GameSettings.cs:23 default 3 → 2 (mutación fina, mismo rango)
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1

# 5  SoundBank.cs:124 "frequency * t" → "frequency * 1.5 * t"
  Assert.InRange Failure: Value not in range
Range:  (396 - 484,00000000000006)
Actual: 657,5
     at Ors.Core.Tests.SoundBankTests.ElBeep_TieneLaFrecuenciaPedida... SoundBankTests.cs:line 123
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

## Identidad de `src/` (sin `bin/` ni `obj/`)

`text
antes:   FILES=90  AGG=23c8f2b35d5de4588e70369db77c96a92ae9490282bd52381a8dc696719afd98
después: FILES=90  AGG=23c8f2b35d5de4588e70369db77c96a92ae9490282bd52381a8dc696719afd98
git status --short -- src: (vacío)
`

## Corrección del 29/11/2026

La tabla y las conclusiones de arriba quedan como las escribió el auditor: son el
estado del ítem 181 y no se borran. Después, los ítems 187 y 188 de `TODO.md`
cerraron dos de los huecos denunciados, así que las filas 3 y 4 ya no describen
el código de hoy. Las líneas que se citan acá se volvieron a leer en este árbol;
la mutación no se reejecutó en esta corrección, de modo que lo que sigue es la
aserción que existe hoy, no un rojo observado hoy.

### Fila 3 — `TutorialTests`

- **Qué se hizo:** el ítem 187 agregó el escenario que este informe pedía, sin
  tocar la prueba que se había mutado.
- **Con qué prueba:** `ElTutorialDeVuelo_NoDaPorAterrizadoSinElPasoDeAlturaCompletado`
  (`tests/Ors.Core.Tests/TutorialTests.cs:140`). Arma a mano un tutorial de dos
  pasos, `launch` y `landed`, sin `altitude` (`TutorialTests.cs:149`–`153`), deja
  la nave a 500 m en modo `Physics` y después la apoya en el suelo.
- **La línea real:** `Assert.False(tutorial.IsCompleted("landed"));`
  (`TutorialTests.cs:172`), seguida de `Assert.False(tutorial.IsComplete);`
  (`TutorialTests.cs:173`). Es la aserción que depende del guardián de
  `src/Ors.Core/Tutorials/FlightTutorial.cs:77`
  (`"landed" => tutorial.IsCompleted("altitude")`): con el guardián, `landed`
  sigue pendiente cuando la nave toca el suelo sin haber subido; sin él, el bucle
  de `Evaluate` completa `landed` en esa misma evaluación y la línea 172 falla.
- **Lo que la fila sigue diciendo:** el veredicto de la fila 3 se midió sobre la
  prueba que se mutó, `ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido`
  (`TutorialTests.cs:111`), que siguió verde con el guardián quitado porque en el
  tutorial publicado `landed` nunca es el paso actual mientras `altitude` esté
  pendiente.

### Fila 3 — frontera declarada

El guardián que la fila mutó ya no está en el código. `FlightTutorial.IsSatisfied`
(`src/Ors.Core/Tutorials/FlightTutorial.cs:70-78`) no consulta `IsCompleted`: el
paso `landed` sólo mira el modo del simulador (`:76`), y el orden lo impone
`Tutorial.TryComplete` (`src/Ors.Core/Tutorials/Tutorial.cs:77-80`), que completa
únicamente el paso actual. Se quitó a propósito: un tutorial que no publica
`altitude` quedaba imposible de terminar, y eso lo fija
`ElTutorialDeVuelo_SinPasoDeAltura_TerminaAlAterrizar`
(`tests/Ors.Core.Tests/TutorialTests.cs:141`).

La regla se refuerza dos veces, así que ninguna de las dos guardas por separado es
distinguible por la prueba nombrada. Medido en este árbol con `dotnet build` y
`--filter FullyQualifiedName~TutorialTests.ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido`:

`text
FlightTutorial.Evaluate: el bucle sobre Current → recorrido de todos los pasos
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1

Tutorial.TryComplete: completa cualquier paso, no sólo el actual
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1

las dos mutaciones juntas
   Assert.False Failure
     at Ors.Core.Tests.TutorialTests.ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido... TutorialTests.cs:line 135
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

Con las dos guardas el regreso no se da antes de subir; con una sola mutada, la
otra lo impide. Queda como **frontera declarada**: no hay un mutante de un solo
punto que esta prueba pueda distinguir, y el único mutante que sí la pone en rojo
necesita quitar las dos guardas, que es una reescritura y no una mutación de una
regla. La guarda de `TryComplete` tiene además su propia prueba directa,
`NoSePuedeCompletarUnPasoFueraDeOrden` (`TutorialTests.cs:99`).

### Fila 4 — `GameSettingsTests`

- **Qué se hizo:** el ítem 188 reemplazó el rango por literales escritos a mano y
  renombró la prueba. El nombre `LosValoresDeFabrica_SonRazonables`, que aparece
  en la tabla y en la evidencia de arriba, ya no existe, y la prueba tampoco
  conserva ningún `Assert.InRange`.
- **Con qué prueba:** `LosValoresDeFabrica_SonLosEscritos`
  (`tests/Ors.Core.Tests/GameSettingsTests.cs:14`).
- **La línea real:** `Assert.Equal(3, settings.MaxPhysicsTimewarpIndex);`
  (`GameSettingsTests.cs:25`), junto con
  `GameSettingsTests.cs:23` `Assert.Equal(0.8, settings.MasterVolume, 9);`,
  `:24` `Assert.False(settings.Muted);`,
  `:26` `Assert.Equal(1.0, settings.HeatDifficulty, 9);` y
  `:27` `Assert.Equal(Difficulty.Normal, settings.Difficulty);`.
- **Lo que cambia:** la mutación de
  `src/Ors.Core/Settings/GameSettings.cs:23`
  (`public int MaxPhysicsTimewarpIndex { get; set; } = 3;`) de 3 a 4 ya no falla
  por rango, sino por igualdad contra `GameSettingsTests.cs:25`. Y la mutación
  fina de 3 a 2, la que dejaba la prueba verde, choca contra ese mismo `:25`:
  fijado el literal, un default equivocado dentro de rango deja de pasar y el
  «diente corto» de la fila 4 queda cerrado.

### Fila 5 — `SoundBankTests`

- **Qué se hizo:** nada; la fila sigue válida y el veredicto se mantiene.
- **Con qué prueba:** `ElBeep_TieneLaFrecuenciaPedida`
  (`tests/Ors.Core.Tests/SoundBankTests.cs:107`).
- **La línea real:** `Assert.InRange(measured, frequency * 0.9, frequency * 1.1);`
  (`SoundBankTests.cs:123`), contra la señal de
  `samples[i] = (float)(System.Math.Sin(System.Math.Tau * frequency * t) * envelope);`
  (`src/Ors.Core/Audio/SoundBank.cs:124`). El rango 396–484 enfrentado a 657,5
  que figura en la evidencia de arriba sale de esas dos líneas con
  `frequency * 1.5` en lugar de `frequency`.

### Filas 1 y 2

- Intactas. `src/Ors.Core/Parts/Vessel.cs:694` sigue siendo
  `double thrust = ratedThrust * MathUtil.G0 * authority;`, y
  `Vessel.cs:1028`,
  `.OrderBy(p => p.StageIndex == ActiveStageIndex ? 0: 1)`.
- El conteo de suites coincide con el de hoy: `RcsTranslationTests` 4,
  `FuelFeedTests` 4, `TutorialTests` 7, `GameSettingsTests` 10 y
  `SoundBankTests` 10, todos de `dotnet test --list-tests`.

## Key Learnings

- La prueba del tutorial confirma el orden del bucket, no el guardián que dice
  verificar: `Evaluate` nunca evalúa un paso que no sea el actual. (El ítem 187
  agregó el escenario que sí lo evalúa; ver «Corrección del 29/11/2026».)
- El default de `GameSettings` sólo está acotado por rango; un valor plausible
  pero equivocado (3 → 2) sigue verde y la prueba no lo ve. (El ítem 188 fijó los
  literales y cerró el hueco; ver «Corrección del 29/11/2026».)
- `SoundBank` vive en el núcleo, así que una constante de tono tiene diente real
  y no hace falta auditar `game/` para el audio sintetizado.
