# Pruebas dientes del calor y del paracaidas por dificultad

Item 445. `DifficultyHeatTests` (4 pruebas, item 436) y `DifficultyParachuteTests`
(6 pruebas, item 442) eran las dos unicas suites sin fila de auditoria en
`tools/cobertura-mutacion.ps1`. Con este informe entran al indice. La suite de
paracaidas suma una prueba (7) para el clamp 0,25-3,0 que el item 442 nombra y
ninguna prueba vigilaba, asi que la suite completa pasa de **916 a 917** casos.

Metodo por fila: (1) una edicion de una linea en `src/`; (2) `dotnet build
tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test --no-build
--filter "FullyQualifiedName~<suite>"` (el `-t:Rebuild` es obligatorio: `Copy-Item`
devuelve la fecha vieja al archivo restaurado y MSBuild saltea la compilacion);
(3) restauracion por copia byte a byte y comparacion de SHA-256 contra el archivo
leido antes de mutar. **14 mutaciones distintas, 20 aplicaciones y 20
restauraciones con SHA-256 identico.** Cuatro filas se volvieron a correr contra
el archivo de prueba final despues de agregar la prueba del clamp (las lineas
citadas son las del arbol que queda).

Las citas de esta tabla son las del arbol del **1/12/2026** (item 489). El item
486 retiro `EffectiveHeatMultiplier` y `EffectiveParachuteMultiplier`: la suite
de calor perdio `ElMultiplicadorEfectivo_NoCambiaElArchivoDeAjustes` y su regla
-que una lectura derivada no llegue al archivo- quedo con dueño unico en
`GameSettingsTests.ElArchivoDeAjustes_GuardaSoloLosCamposGuardables`; la suite de
paracaidas reemplazo la gemela por
`ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer`. Las filas 5 y 12
apuntan a esas dos y su mutacion se re-midio sobre la puerta viva.

La regla del calor vive en `src/Ors.Core/Settings/GameSettings.cs:76-84`; la del
paracaidas en `:94-102` y su recorte en `:146`, y su llegada al vuelo en
`src/Ors.Core/Physics/FlightSimulator.cs:281` (el producto, consumido en `:569`)
y `DragModel.cs:151`.

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final; `rama` es el
codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| DifficultyHeatTests | `DosDificultades_CalientanEnLaProporcionDelPreset` | `DifficultyHeatTests.cs:74-91` | `GameSettings.cs:82-83` producto con el preset |
| DifficultyHeatTests | `ElAjusteDelJugador_SeMultiplicaConElPreset` | `DifficultyHeatTests.cs:93-115` | `GameSettings.cs:82` eje del jugador y `:82-83` preset |
| DifficultyHeatTests | `EnNormal_ElAjusteDelJugador_LlegaSolo` | `DifficultyHeatTests.cs:117-127` | `DifficultyPreset.cs:333` Normal neutro |
| DifficultyHeatTests | `UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo` | `DifficultyHeatTests.cs:129-141` | `GameSettings.cs:78-80` caida a Normal |
| GameSettingsTests | `ElArchivoDeAjustes_GuardaSoloLosCamposGuardables` | `GameSettingsTests.cs:146-170` | `GameSettingsStore.cs:22` serializa todo campo publico de `GameSettings.cs:15-43` |
| DifficultyParachuteTests | `DosDificultades_ElDescensoTerminalCambiaEnLaProporcionDelPreset` | `DifficultyParachuteTests.cs:87-105` | `GameSettings.cs:100-101` producto con el preset |
| DifficultyParachuteTests | `ElAjusteDelJugador_SeMultiplicaConElPreset` | `DifficultyParachuteTests.cs:107-129` | `GameSettings.cs:100` eje del jugador |
| DifficultyParachuteTests | `EnNormal_ElAjusteDelJugador_LlegaSolo` | `DifficultyParachuteTests.cs:131-141` | `DifficultyPreset.cs:334` Normal neutro |
| DifficultyParachuteTests | `UnAjusteDeParacaidasFueraDeRango_SeRecorta` | `DifficultyParachuteTests.cs:143-153` | `GameSettings.cs:146` clamp 0,25-3,0 |
| DifficultyParachuteTests | `UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo` | `DifficultyParachuteTests.cs:155-167` | `GameSettings.cs:96-98` caida a Normal |
| DifficultyParachuteTests | `ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer` | `DifficultyParachuteTests.cs:169-187` | `GameSettings.cs:146` y `GameSettingsStore.cs:22` el archivo guarda el crudo |
| DifficultyParachuteTests | `ElFactorDeLaAtmosfera_SeMultiplicaNoSeReemplaza` | `DifficultyParachuteTests.cs:189-240` | `DragModel.cs:151` y `FlightSimulator.cs:281` |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que falló, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | DifficultyHeatTests | `DosDificultades_CalientanEnLaProporcionDelPreset` | `GameSettings.cs:82-83` el producto con el termico del preset | `:82-83` se elimina el preset: `return HeatDifficulty;` | FALLO en `DifficultyHeatTests.cs:88` | `dificil=83,417275 esperado=66,73382 normal=83,417275` | muerde |
| 2 | DifficultyHeatTests | `ElAjusteDelJugador_SeMultiplicaConElPreset` | `GameSettings.cs:82` el ajuste del jugador multiplica | `:82` `HeatDifficulty` → `1.0` | FALLO en `DifficultyHeatTests.cs:98` | `Expected: 0,40000000000000002` / `Actual:   0,80000000000000004` | muerde |
| 3 | DifficultyHeatTests | `EnNormal_ElAjusteDelJugador_LlegaSolo` | `DifficultyPreset.cs:333` Normal deja el termico neutro en 1,0 | `:333` `el multiplicador termico = 1.0` → `1.2` | FALLO en `DifficultyHeatTests.cs:122` | `Expected: 1` / `Actual:   1,2` | muerde |
| 4 | DifficultyHeatTests | `UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo` | `GameSettings.cs:78-80` un nivel fuera del enum cae en Normal | `:78-80` el ternario se reemplaza por `Difficulty` | FALLO en `DifficultyHeatTests.cs:140` | `System.ArgumentOutOfRangeException: La dificultad no tiene preset definido. (Parameter 'difficulty')` / `Actual value was 99.` | muerde |
| 5 | GameSettingsTests | `ElArchivoDeAjustes_GuardaSoloLosCamposGuardables` | `GameSettingsStore.cs:22` serializa todo campo publico de `GameSettings.cs:15-43` | se agrega una lectura derivada `public double EffectiveHeat => HeatMultiplierFor(Difficulty);` (el 486 retiro el `[JsonIgnore]` que las sacaba del archivo) | FALLO en `GameSettingsTests.cs:156` | `Assert.Equal Failure: Collections differ` / `Actual:   ["Difficulty", "EffectiveHeat", "Fullscreen", "HeatDifficulty", ···]` | muerde |
| 6 | DifficultyParachuteTests | `DosDificultades_ElDescensoTerminalCambiaEnLaProporcionDelPreset` | `GameSettings.cs:100-101` el producto con el preset | `:100-101` se elimina el preset: `return ParachuteDifficulty;` | FALLO en `DifficultyParachuteTests.cs:102` | `dificil=8,001147 esperado=8,678462 normal=8,001147` | muerde |
| 7 | DifficultyParachuteTests | `ElAjusteDelJugador_SeMultiplicaConElPreset` | `GameSettings.cs:100` el ajuste del jugador multiplica | `:100` `ParachuteDifficulty` → `1.0` | FALLO en `DifficultyParachuteTests.cs:112` | `Expected: 0,42499999999999999` / `Actual:   0,84999999999999998` | muerde |
| 8 | DifficultyParachuteTests | `EnNormal_ElAjusteDelJugador_LlegaSolo` | `DifficultyPreset.cs:334` Normal deja el area neutra en 1,0 | `:334` `ParachuteMultiplier = 1.0` → `1.2` | FALLO en `DifficultyParachuteTests.cs:136` | `Expected: 1` / `Actual:   1,2` | muerde |
| 9 | DifficultyParachuteTests | `UnAjusteDeParacaidasFueraDeRango_SeRecorta` | `GameSettings.cs:146` el clamp 0,25-3,0 del ajuste | `:146` se elimina el clamp: `ParachuteDifficulty = ParachuteDifficulty` | FALLO en `DifficultyParachuteTests.cs:149` | `Expected: 3` / `Actual:   5` | muerde |
| 10 | DifficultyParachuteTests | `UnAjusteDeParacaidasFueraDeRango_SeRecorta` | `GameSettings.cs:146` el borde inferior del clamp | `:146` `0.25` → `0.0` | FALLO en `DifficultyParachuteTests.cs:151` | `Expected: 0,25` / `Actual:   0` | muerde |
| 11 | DifficultyParachuteTests | `UnaDificultadFueraDelEnum_CaeEnNormalSinRomperElVuelo` | `GameSettings.cs:96-98` un nivel fuera del enum cae en Normal | `:96-98` el ternario se reemplaza por `Difficulty` | FALLO en `DifficultyParachuteTests.cs:166` | `System.ArgumentOutOfRangeException: La dificultad no tiene preset definido. (Parameter 'difficulty')` / `Actual value was 99.` | muerde |
| 12 | DifficultyParachuteTests | `ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer` | `GameSettings.cs:146` y `GameSettingsStore.cs:22` el archivo guarda el ajuste crudo, no el producto | `:146` `Clamped` compone el preset antes del clamp (`ParachuteDifficulty * DifficultyPresets.For(Difficulty).ParachuteMultiplier`) | FALLO en `DifficultyParachuteTests.cs:182` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0,5` / `Actual:   0,36125000000000002 (rounded from 0,36124999999999996)` | muerde |
| 13 | DifficultyParachuteTests | `ElFactorDeLaAtmosfera_SeMultiplicaNoSeReemplaza` | `DragModel.cs:151` el multiplicador escala el area del paracaidas | `:151` se quita `* System.Math.Max(el multiplicador de paracaidas, 0.0)` | FALLO en `DifficultyParachuteTests.cs:205` | `Expected: 4,1739935580000003` / `Actual:   5,5999999999999996` | muerde |
| 14 | DifficultyParachuteTests | `ElFactorDeLaAtmosfera_SeMultiplicaNoSeReemplaza` | `FlightSimulator.cs:281` el factor del cuerpo multiplica al del jugador | `:281` se quita `(CurrentBody.Atmosphere?.ParachuteMultiplier ?? 1.0) *` | FALLO en `DifficultyParachuteTests.cs:237` | `medido=9,559173 terminal=7,865752` | muerde |

## Las dos ramas que no caian y su aserción

Dos mutaciones dejaron la suite en verde antes de escribir la aserción:

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 9-10 | `GameSettings.cs:146` el clamp 0,25-3,0 | `DifficultyParachuteTests.cs:143-153` `UnAjusteDeParacaidasFueraDeRango_SeRecorta`: `5.0` recortado a `3.0` y `-1.0` a `0.25` | ninguna prueba tocaba `ParachuteDifficulty` en `Clamped`. `GameSettingsTests.LosValoresFueraDeRango_SeRecortan` (`:68-83`) solo recorta `HeatDifficulty` |
| 14 | `FlightSimulator.cs:281` el factor del cuerpo en el vuelo | `DifficultyParachuteTests.cs:207-239` dentro de `ElFactorDeLaAtmosfera_SeMultiplicaNoSeReemplaza`: un descenso real en Marte (factor 1,8) contra `DragModel.TerminalVelocity` con el mismo factor | `ElFactorDeLaAtmosfera` original solo llamaba a `DragModel.TerminalVelocity`, no al vuelo; con el factor quitado la suite seguia en `Superado: 6`. La Tierra no sirve para verlo: su atmosfera no declara `ParachuteMultiplier` y vale el defecto 1,0 |

Con el clamp quitado y las 6 pruebas de entonces, `DifficultyParachuteTests`
quedaba en `Correctas! - Con error: 0, Superado: 6, Omitido: 0, Total: 6`;
escrita la prueba, la misma mutación da `Assert.Equal Failure` en las lineas
149 y 151. Con el factor del cuerpo quitado, la suite quedaba en `Superado: 6`;
agregada la aserción, la misma mutación da `medido=9,559173 terminal=7,865752`
en la linea 237.

## Equivalentes por dominio

Ninguna. Las 14 mutaciones cambian el resultado observable de al menos una
prueba. Las dos ramas que no caian no son equivalentes: eran huecos, y quedaron
cerradas con aserción.

## Citas re-ancladas (item 489, 1/12/2026)

El 486 retiro `EffectiveHeatMultiplier` y `EffectiveParachuteMultiplier`, y con
ellas se corrieron las lineas de `GameSettings.cs` que esta tabla citaba. Toda
fila que apunta a ese archivo se reescribio contra el arbol de hoy y **diez se
volvieron a medir con la misma mutacion** (1, 2, 4, 6, 7, 9, 10, 11 y las dos que
cambiaron de prueba): el rojo de arriba es el observado hoy, con la linea viva de
la asercion. Las filas 3, 8, 13 y 14 mutan `DifficultyPreset.cs`, `DragModel.cs` y
`FlightSimulator.cs`, fuera de la superficie de esta unidad: conservan el rojo
que se observo en su momento y solo se re-anclo la cita.

Las filas 5 y 12 no podian correr como estaban: la prueba que citaban desaparecio
con el 486. La 12 apunta a su sucesora directa,
`ElArchivoGuardaElAjusteCrudo_LaComposicionSeHaceAlLeer`, y la 5 a
`GameSettingsTests.ElArchivoDeAjustes_GuardaSoloLosCamposGuardables`, la dueña
unica de la regla del formato. En las dos la mutacion se re-midio sobre la puerta
viva porque el `[JsonIgnore]` que se mutaba ya no existe.

`text
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild
  Compilación correcta.  0 Errores
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   989, Omitido:     0, Total:   989
pwsh tools/cobertura-mutacion.ps1
  suites con auditoria: 122 / 122
  == Huecos abiertos (0)
src, 102 archivos.cs, SHA-256 agregado antes de la primera mutacion: 2E13CDBA507A8A01F82A2792D5959A2A3A17D6FF99871336B91FE7394C569601
src, 102 archivos.cs, SHA-256 agregado al cerrar:                    2E13CDBA507A8A01F82A2792D5959A2A3A17D6FF99871336B91FE7394C569601
GameSettings.cs antes de la primera mutacion:                         641E2329C4530ACF8E7636F18A292DC18F11EAEF7DB5F1C2E136CA4223490B4A
GameSettings.cs tras la ultima restauracion:                          641E2329C4530ACF8E7636F18A292DC18F11EAEF7DB5F1C2E136CA4223490B4A
`

## Lo que estas pruebas no cubren

- El clamp de `HeatDifficulty` (`GameSettings.cs:145`) no entra en esta
  auditoria: ya lo vigila `GameSettingsTests.LosValoresFueraDeRango_SeRecortan`
  (`GameSettingsTests.cs:82`).
- `ParachuteRules.PhaseOf` usa el factor del cuerpo para la altura de apertura
  total (`ParachuteRules.cs:150`) y tiene su propia suite (`ParachuteTests`); el
  item 442 no lo nombra y no se mutó acá.

## Evidencia literal

Linea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   916, Omitido:     0, Total:   916
pwsh tools/cobertura-mutacion.ps1
   suites con auditoria: 112 / 114
   suites sin auditoria: 2
     1. DifficultyHeatTests (5)
     2. DifficultyParachuteTests (6)
`

Cierre, sin mutaciones y tras `-t:Rebuild`:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   917, Omitido:     0, Total:   917, Duración: 3 s
pwsh tools/cobertura-mutacion.ps1
   informes leidos: 54
   tablas de auditoria: 59
   suites con auditoria: 114 / 114
   suites sin auditoria: 0
   pruebas auditadas: 318 de 917 (34,7 %)
   veredictos (filas): muerde 450 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   318 auditadas + 599 en suites auditadas sin auditar + 0 en suites sin auditar = 917   [OK]

== Huecos abiertos (0)
`

## `src/` idéntico

`text
src, 101 archivos.cs, SHA-256 agregado antes de la primera mutación: 4B71F72CFEAF1673D802E138F9741B7D96865D271DF3EA1F4382C890F4C3C99B
src, 101 archivos.cs, SHA-256 agregado al cerrar:                    4B71F72CFEAF1673D802E138F9741B7D96865D271DF3EA1F4382C890F4C3C99B
Ors.Core.dll antes de la primera mutación:                            B89249D0412C97CC6A2D3A8DC4539A18243CB3B330DACEE40644DADF7042E0F2
Ors.Core.dll tras -t:Rebuild (y con la suite en 917):                 B89249D0412C97CC6A2D3A8DC4539A18243CB3B330DACEE40644DADF7042E0F2
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las 20
restauraciones compararon ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 20 identicas. La DLL recompilada desde cero
coincide con la de antes de la primera mutacion.

## Key Learnings

- El factor del cuerpo de la Tierra vale 1,0 por defecto: una prueba de vuelo
  contra la Tierra no puede ver si el vuelo lo aplica. Hay que usar Marte (1,8).
- Una lectura derivada con `[JsonIgnore]` se audita quitando el atributo, no
  cambiando la formula: el archivo de ajustes es la interfaz observable.
- El clamp de un ajuste necesita su propia aserción por borde: recortar el calor
  no dice nada del paracaidas, y `0.25` contra `0.0` es una mutación de un digito.
